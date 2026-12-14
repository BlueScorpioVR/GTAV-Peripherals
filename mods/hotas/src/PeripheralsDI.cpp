// PeripheralsDI.cpp - Shared DirectInput8 x64 bridge DLL for GTAVPeripheralsManager
// Reuses hotas_common.h so live device polling and Plane/Heli axis math match GTAV_HOTAS.asi.

#include "hotas_common.h"
#include "../../peripherals_core/FreeformCore.h"

#include <cmath>
#include <memory>
#include <mutex>
#include <string>
#include <thread>
#include <vector>

#ifdef _WIN32
#define PDI_API __declspec(dllexport)
#else
#define PDI_API
#endif

#pragma pack(push, 4)
struct PDI_DeviceInfo {
    char productName[128];
    char instanceName[128];
    char guidStr[64];
    int numButtons;
    int numPovs;
    int axisMask;
    int connected;
    int hasFfb;
    int ffbAxisMask;
};

struct PDI_DeviceState {
    int valid;
    int raw65k[8];
    float norm[8];
    unsigned char buttons[128];
    unsigned int pov[4];
};

struct PDI_HotasPreview {
    // Plane outputs
    float pitch;
    float roll;
    float yaw;
    float stickXSrc;
    float twistSrc;
    float rockerSrc;
    float pedalSrc;
    float clutchSrc;
    float gasSrc;
    int pitchTarget;
    int stickXTarget;
    int twistTarget;
    int rockerTarget;
    int pedalsTarget;

    // Throttle outputs
    float throttleLever;
    float planeThrust;
    float planeBrake;
    float heliAscend;
    float heliDescend;

    // Heli outputs
    float heliPitch;
    float heliRoll;
    float heliYaw;
    float heliStickXSrc;
    float heliTwistSrc;
    float heliRockerSrc;
    float heliPedalSrc;
    float heliClutchSrc;
    float heliGasSrc;
    int heliPitchTarget;
    int heliStickXTarget;
    int heliTwistTarget;
    int heliRockerTarget;
    int heliPedalsTarget;
};

struct PDI_VehicleEval {
    int valid;
    unsigned int boundAxisMask;
    unsigned int activeAxisMask;
    float steer;
    float throttle;
    float brake;
    float clutch;
    float handbrake;
    float pitch;
    float roll;
    float yaw;
    float flightLever;
    float thrustUp;
    float brakeDown;
    float leanPitch;
    float bowTrim;
    float subAscend;
    float subDescend;
    float utilityPitch;
    float slots[16];
    unsigned long long boundActionsLo;
    unsigned long long boundActionsHi;
    unsigned long long activeActionsLo;
    unsigned long long activeActionsHi;
    float steerRaw;
    float pumpLeft;
    float pumpRight;
    float pumpPedalOut;
    float pumpCadenceHz;
    int pumpSprint;
};
#pragma pack(pop)

namespace {

using namespace hotas;

std::mutex g_mtx;
IDirectInput8A* g_di = nullptr;
HWND g_hwnd = nullptr;
HMODULE g_mod = nullptr;

struct ManagedDev {
    DIDEVICEINSTANCEA inst{};
    std::unique_ptr<DIDevice> dev;
    bool connected = false;
    bool hasFfb = false;
    int ffbAxisMask = 0;
};
std::vector<ManagedDev> g_devs;

BOOL CALLBACK EnumFfbActuatorCb(LPCDIDEVICEOBJECTINSTANCEA obj, LPVOID pvRef) {
    if (!obj || !pvRef) return DIENUM_CONTINUE;
    if ((obj->dwType & DIDFT_FFACTUATOR) == 0) return DIENUM_CONTINUE;
    int* mask = static_cast<int*>(pvRef);
    if (obj->guidType == GUID_XAxis) *mask |= (1 << 0);
    else if (obj->guidType == GUID_YAxis) *mask |= (1 << 1);
    else if (obj->guidType == GUID_ZAxis) *mask |= (1 << 2);
    else if (obj->guidType == GUID_RxAxis) *mask |= (1 << 3);
    else if (obj->guidType == GUID_RyAxis) *mask |= (1 << 4);
    else if (obj->guidType == GUID_RzAxis) *mask |= (1 << 5);
    else if (obj->guidType == GUID_Slider) *mask |= (1 << 6);
    return DIENUM_CONTINUE;
}

// Cached GTAV_HOTAS.ini for legacy preview
std::string g_cachedIniPath;
FILETIME g_cachedIniStamp{};
bool g_haveCachedIni = false;
Config g_cachedCfg;

// Cached GTAV_Peripherals.ini for freeform vehicle evaluation
std::string g_cachedGpIniPath;
FILETIME g_cachedGpIniStamp{};
bool g_haveCachedGpIni = false;
gp::PeripheralsConfig g_cachedGpCfg;
uint32_t g_testHudSeq = 1;

void CopyStr(char* dst, size_t dstSz, const std::string& src) {
    if (dstSz == 0) return;
    size_t n = std::min(src.size(), dstSz - 1);
    std::memcpy(dst, src.data(), n);
    dst[n] = '\0';
}

void WriteAxisRaw10k(DIJOYSTATE2& js, Axis a, LONG val) {
    switch (a) {
        case Axis::X: js.lX = val; break;
        case Axis::Y: js.lY = val; break;
        case Axis::Z: js.lZ = val; break;
        case Axis::RX: js.lRx = val; break;
        case Axis::RY: js.lRy = val; break;
        case Axis::RZ: js.lRz = val; break;
        case Axis::Slider0: js.rglSlider[0] = val; break;
        case Axis::Slider1: js.rglSlider[1] = val; break;
        default: break;
    }
}

DIJOYSTATE2 Convert65kTo10k(const DIDevice& d) {
    DIJOYSTATE2 out = d.state;
    for (int a = 0; a < static_cast<int>(Axis::Count); ++a) {
        Axis ax = static_cast<Axis>(a);
        if (!d.hasAxis[a]) {
            WriteAxisRaw10k(out, ax, 0);
            continue;
        }
        LONG r65 = Clamp(static_cast<float>(ReadAxisRaw(d.state, ax)), 0.f, 65535.f) == 0.f
                       ? 0
                       : static_cast<LONG>(Clamp(static_cast<float>(ReadAxisRaw(d.state, ax)), 0.f, 65535.f));
        LONG r10 = static_cast<LONG>(std::lround((static_cast<double>(r65) / 65535.0) * 20000.0 - 10000.0));
        WriteAxisRaw10k(out, ax, r10);
    }
    return out;
}

int RescanLocked() {
    g_devs.clear();
    if (!g_di) return 0;
    auto list = EnumGameControllers(g_di);
    for (const auto& inst : list) {
        ManagedDev md;
        md.inst = inst;
        md.dev = std::make_unique<DIDevice>();
        std::string err;
        // Open in Gears native [0, 65535] range so calibration and preview are exact
        md.connected = md.dev->Open(g_di, inst, g_hwnd, &err, 0, 65535);
        if (md.connected && md.dev && md.dev->dev) {
            DIDEVCAPS caps{};
            caps.dwSize = sizeof(DIDEVCAPS);
            if (SUCCEEDED(md.dev->dev->GetCapabilities(&caps))) {
                md.hasFfb = (caps.dwFlags & DIDC_FORCEFEEDBACK) != 0;
            }
            int ffbMask = 0;
            md.dev->dev->EnumObjects(EnumFfbActuatorCb, &ffbMask, DIDFT_AXIS | DIDFT_FFACTUATOR);
            md.ffbAxisMask = ffbMask;
            if (ffbMask != 0) md.hasFfb = true;
        }
        g_devs.push_back(std::move(md));
    }
    return static_cast<int>(g_devs.size());
}

void EnsureIniLoaded(const char* iniPath) {
    if (!iniPath || !iniPath[0]) {
        g_cachedCfg = Config();
        g_cachedIniPath.clear();
        g_haveCachedIni = false;
        return;
    }
    std::string p(iniPath);
    WIN32_FILE_ATTRIBUTE_DATA fad{};
    bool exists = GetFileAttributesExA(p.c_str(), GetFileExInfoStandard, &fad) != 0;
    if (!exists) {
        g_cachedCfg = Config();
        g_cachedIniPath = p;
        g_haveCachedIni = false;
        return;
    }
    if (g_haveCachedIni && g_cachedIniPath == p &&
        CompareFileTime(&fad.ftLastWriteTime, &g_cachedIniStamp) == 0) {
        return;
    }
    Config c;
    if (LoadConfig(p, c)) {
        g_cachedCfg = c;
        g_cachedIniPath = p;
        g_cachedIniStamp = fad.ftLastWriteTime;
        g_haveCachedIni = true;
    }
}

void EnsureGpIniLoaded(const char* iniPath) {
    if (!iniPath || !iniPath[0]) {
        g_cachedGpCfg = gp::PeripheralsConfig{};
        g_cachedGpIniPath.clear();
        g_haveCachedGpIni = false;
        return;
    }
    std::string p(iniPath);
    WIN32_FILE_ATTRIBUTE_DATA fad{};
    bool exists = GetFileAttributesExA(p.c_str(), GetFileExInfoStandard, &fad) != 0;
    if (!exists) {
        g_cachedGpCfg = gp::PeripheralsConfig{};
        g_cachedGpIniPath = p;
        g_haveCachedGpIni = false;
        return;
    }
    if (g_haveCachedGpIni && g_cachedGpIniPath == p &&
        CompareFileTime(&fad.ftLastWriteTime, &g_cachedGpIniStamp) == 0) {
        return;
    }
    gp::PeripheralsConfig c{};
    if (gp::LoadPeripheralsConfig(p, c)) {
        g_cachedGpCfg = std::move(c);
        g_cachedGpIniPath = p;
        g_cachedGpIniStamp = fad.ftLastWriteTime;
        g_haveCachedGpIni = true;
    }
}

void CopyCstr(char* dst, size_t dstSz, const char* src) {
    if (!dst || dstSz == 0) return;
    if (!src) { dst[0] = '\0'; return; }
    std::snprintf(dst, dstSz, "%s", src);
}

}  // namespace

extern "C" {

PDI_API int PDI_Init() {
    std::lock_guard<std::mutex> lk(g_mtx);
    if (g_di) return 1;
    HINSTANCE inst = g_mod ? g_mod : GetModuleHandleA(nullptr);
    HRESULT hr = DirectInput8Create(inst, DIRECTINPUT_VERSION, IID_IDirectInput8A, reinterpret_cast<void**>(&g_di), nullptr);
    if (FAILED(hr) || !g_di) {
        g_di = nullptr;
        return 0;
    }
    g_hwnd = CreateHiddenDIWindow(inst, "PeripheralsDI_HiddenWindow");
    RescanLocked();
    return 1;
}

PDI_API void PDI_Shutdown() {
    std::lock_guard<std::mutex> lk(g_mtx);
    g_devs.clear();
    if (g_di) {
        g_di->Release();
        g_di = nullptr;
    }
    if (g_hwnd) {
        DestroyWindow(g_hwnd);
        g_hwnd = nullptr;
    }
}

PDI_API int PDI_Rescan() {
    std::lock_guard<std::mutex> lk(g_mtx);
    if (!g_di) return 0;
    return RescanLocked();
}

PDI_API int PDI_GetDeviceCount() {
    std::lock_guard<std::mutex> lk(g_mtx);
    return static_cast<int>(g_devs.size());
}

PDI_API int PDI_GetDeviceInfo(int idx, PDI_DeviceInfo* out) {
    if (!out) return 0;
    std::memset(out, 0, sizeof(*out));
    std::lock_guard<std::mutex> lk(g_mtx);
    if (idx < 0 || idx >= static_cast<int>(g_devs.size())) return 0;
    const auto& md = g_devs[idx];
    CopyStr(out->productName, sizeof(out->productName), md.inst.tszProductName);
    CopyStr(out->instanceName, sizeof(out->instanceName), md.inst.tszInstanceName);
    CopyStr(out->guidStr, sizeof(out->guidStr), FormatGuidUpper(md.inst.guidInstance));
    if (md.dev) {
        out->numButtons = static_cast<int>(md.dev->numButtons);
        out->numPovs = static_cast<int>(md.dev->numPovs);
        int mask = 0;
        for (int a = 0; a < static_cast<int>(Axis::Count); ++a)
            if (md.dev->hasAxis[a]) mask |= (1 << a);
        out->axisMask = mask;
        out->connected = md.connected && md.dev->IsOpen() ? 1 : 0;
        out->hasFfb = md.hasFfb ? 1 : 0;
        out->ffbAxisMask = md.ffbAxisMask;
    }
    return 1;
}

// Plays a gentle 350ms Left -> Right constant-force verification kick on any DirectInput FFB wheel.
// Requires the top-level foreground HWND of the Manager window for DISCL_EXCLUSIVE | DISCL_FOREGROUND.
PDI_API int PDI_TestFfbPulse(void* hwndPtr, int idx, int axisIndex, int invert) {
    GUID targetGuid{};
    IDirectInput8A* di = nullptr;
    {
        std::lock_guard<std::mutex> lk(g_mtx);
        if (!g_di || idx < 0 || idx >= static_cast<int>(g_devs.size())) return 0;
        targetGuid = g_devs[idx].inst.guidInstance;
        di = g_di;
        di->AddRef();
    }

    HWND fgHwnd = static_cast<HWND>(hwndPtr);
    if (!fgHwnd || !IsWindow(fgHwnd)) fgHwnd = GetForegroundWindow();
    if (!fgHwnd) { di->Release(); return 0; }

    IDirectInputDevice8A* ffbDev = nullptr;
    if (FAILED(di->CreateDevice(targetGuid, &ffbDev, nullptr)) || !ffbDev) {
        di->Release();
        return 0;
    }
    if (FAILED(ffbDev->SetDataFormat(&c_dfDIJoystick2)) ||
        FAILED(ffbDev->SetCooperativeLevel(fgHwnd, DISCL_EXCLUSIVE | DISCL_FOREGROUND))) {
        ffbDev->Release();
        di->Release();
        return 0;
    }

    DIPROPDWORD autoCenter{};
    autoCenter.diph.dwSize = sizeof(DIPROPDWORD);
    autoCenter.diph.dwHeaderSize = sizeof(DIPROPHEADER);
    autoCenter.diph.dwObj = 0;
    autoCenter.diph.dwHow = DIPH_DEVICE;
    autoCenter.dwData = DIPROPAUTOCENTER_OFF;
    ffbDev->SetProperty(DIPROP_AUTOCENTER, &autoCenter.diph);

    if (FAILED(ffbDev->Acquire())) {
        ffbDev->Release();
        di->Release();
        return 0;
    }

    DWORD axisOfs = DIJOFS_X;
    switch (axisIndex) {
        case 0: axisOfs = DIJOFS_X; break;
        case 1: axisOfs = DIJOFS_Y; break;
        case 2: axisOfs = DIJOFS_Z; break;
        case 3: axisOfs = DIJOFS_RX; break;
        case 4: axisOfs = DIJOFS_RY; break;
        case 5: axisOfs = DIJOFS_RZ; break;
        default: axisOfs = DIJOFS_X; break;
    }

    DWORD rgdwAxes[1] = { axisOfs };
    LONG rglDir[1] = { 0 };
    DICONSTANTFORCE cf{ 0 };
    DIEFFECT eff{};
    eff.dwSize = sizeof(DIEFFECT);
    eff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    eff.dwDuration = INFINITE;
    eff.dwGain = DI_FFNOMINALMAX;
    eff.dwTriggerButton = DIEB_NOTRIGGER;
    eff.cAxes = 1;
    eff.rgdwAxes = rgdwAxes;
    eff.rglDirection = rglDir;
    eff.cbTypeSpecificParams = sizeof(DICONSTANTFORCE);
    eff.lpvTypeSpecificParams = &cf;

    IDirectInputEffect* diEff = nullptr;
    if (FAILED(ffbDev->CreateEffect(GUID_ConstantForce, &eff, &diEff, nullptr)) || !diEff) {
        ffbDev->Unacquire();
        ffbDev->Release();
        di->Release();
        return 0;
    }

    int sign = invert ? -1 : 1;
    std::thread([di, ffbDev, diEff, axisOfs, sign]() {
        auto setMag = [&](LONG mag) {
            DWORD ax[1] = { axisOfs };
            LONG dir[1] = { 0 };
            DICONSTANTFORCE p{ mag };
            DIEFFECT e{};
            e.dwSize = sizeof(DIEFFECT);
            e.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
            e.cAxes = 1;
            e.rgdwAxes = ax;
            e.rglDirection = dir;
            e.cbTypeSpecificParams = sizeof(DICONSTANTFORCE);
            e.lpvTypeSpecificParams = &p;
            diEff->SetParameters(&e, DIEP_DIRECTION | DIEP_TYPESPECIFICPARAMS | DIEP_START);
        };
        setMag(4200 * sign);   // Pull left first
        Sleep(170);
        setMag(0);
        Sleep(50);
        setMag(-4200 * sign);  // Pull right second
        Sleep(170);
        setMag(0);
        diEff->Stop();
        diEff->Release();
        ffbDev->Unacquire();
        ffbDev->Release();
        di->Release();
    }).detach();

    return 1;
}

PDI_API int PDI_PollAll() {
    std::lock_guard<std::mutex> lk(g_mtx);
    MSG msg;
    while (g_hwnd && PeekMessageA(&msg, g_hwnd, 0, 0, PM_REMOVE)) DispatchMessageA(&msg);

    int healthy = 0;
    for (auto& md : g_devs) {
        if (!md.dev || !md.dev->IsOpen()) {
            md.connected = false;
            continue;
        }
        if (md.dev->Poll()) {
            md.connected = true;
            if (md.dev->valid) ++healthy;
        } else {
            md.connected = false;
            md.dev->Release();
        }
    }
    return healthy;
}

PDI_API int PDI_GetDeviceState(int idx, PDI_DeviceState* out) {
    if (!out) return 0;
    std::memset(out, 0, sizeof(*out));
    std::lock_guard<std::mutex> lk(g_mtx);
    if (idx < 0 || idx >= static_cast<int>(g_devs.size())) return 0;
    const auto& md = g_devs[idx];
    if (!md.dev || !md.dev->IsOpen() || !md.dev->valid) return 0;

    out->valid = 1;
    for (int a = 0; a < static_cast<int>(Axis::Count); ++a) {
        if (!md.dev->hasAxis[a]) {
            out->raw65k[a] = 0;
            out->norm[a] = 0.f;
            continue;
        }
        LONG raw = ReadAxisRaw(md.dev->state, static_cast<Axis>(a));
        if (raw < 0) raw = 0;
        if (raw > 65535) raw = 65535;
        out->raw65k[a] = static_cast<int>(raw);
        out->norm[a] = Clamp(static_cast<float>(raw) / 32767.5f - 1.0f, -1.f, 1.f);
    }
    for (int b = 0; b < 128; ++b) out->buttons[b] = (md.dev->state.rgbButtons[b] & 0x80) ? 1 : 0;
    for (int p = 0; p < 4; ++p) out->pov[p] = md.dev->state.rgdwPOV[p];
    return 1;
}

PDI_API int PDI_EvalHotasPreviewEx(const char* iniPath, int hotasIdx, int throttleIdx, int wheelIdx, PDI_HotasPreview* out) {
    if (!out) return 0;
    std::memset(out, 0, sizeof(*out));
    std::lock_guard<std::mutex> lk(g_mtx);
    EnsureIniLoaded(iniPath);
    const Config& c = g_cachedCfg;

    if (hotasIdx < 0) {
        for (int i = 0; i < static_cast<int>(g_devs.size()); ++i) {
            if (MatchesDeviceFilter(g_devs[i].inst, c.hotasGuid, c.hotasName)) {
                hotasIdx = i;
                break;
            }
        }
    }
    if (throttleIdx < 0 && (!c.throttleGuid.empty() || !c.throttleName.empty())) {
        for (int i = 0; i < static_cast<int>(g_devs.size()); ++i) {
            if (i != hotasIdx && MatchesDeviceFilter(g_devs[i].inst, c.throttleGuid, c.throttleName)) {
                throttleIdx = i;
                break;
            }
        }
    }
    if (wheelIdx < 0) {
        for (int i = 0; i < static_cast<int>(g_devs.size()); ++i) {
            if (i != hotasIdx && i != throttleIdx && MatchesDeviceFilter(g_devs[i].inst, c.pedalsGuid, c.wheelName)) {
                wheelIdx = i;
                break;
            }
        }
    }

    bool hv = false, tv = false, wv = false;
    DIJOYSTATE2 hState{}, tState{}, wState{};
    if (hotasIdx >= 0 && hotasIdx < static_cast<int>(g_devs.size()) && g_devs[hotasIdx].dev && g_devs[hotasIdx].dev->valid) {
        hv = true;
        hState = Convert65kTo10k(*g_devs[hotasIdx].dev);
    }
    if (throttleIdx >= 0 && throttleIdx < static_cast<int>(g_devs.size()) && g_devs[throttleIdx].dev && g_devs[throttleIdx].dev->valid) {
        tv = true;
        tState = Convert65kTo10k(*g_devs[throttleIdx].dev);
    }
    if (wheelIdx >= 0 && wheelIdx < static_cast<int>(g_devs.size()) && g_devs[wheelIdx].dev && g_devs[wheelIdx].dev->valid) {
        wv = true;
        wState = Convert65kTo10k(*g_devs[wheelIdx].dev);
    }

    FlightAxesOut pOut = ComputeFlightAxes(c.plane, hv, hState, tv, tState, wv, wState);
    FlightAxesOut hOut = ComputeFlightAxes(c.heli, hv, hState, tv, tState, wv, wState);

    out->pitch = pOut.pitch;
    out->roll = pOut.roll;
    out->yaw = pOut.yaw;
    out->stickXSrc = pOut.stickXSrc;
    out->twistSrc = pOut.twistSrc;
    out->rockerSrc = pOut.rockerSrc;
    out->pedalSrc = pOut.pedalSrc;
    out->clutchSrc = pOut.clutchSrc;
    out->gasSrc = pOut.gasSrc;
    out->pitchTarget = static_cast<int>(c.plane.pitchTarget);
    out->stickXTarget = static_cast<int>(c.plane.stickXTarget);
    out->twistTarget = static_cast<int>(c.plane.twistTarget);
    out->rockerTarget = static_cast<int>(c.plane.rockerTarget);
    out->pedalsTarget = static_cast<int>(c.plane.pedalsEnabled ? c.plane.pedalsTarget : FlightTarget::None);

    out->heliPitch = hOut.pitch;
    out->heliRoll = hOut.roll;
    out->heliYaw = hOut.yaw;
    out->heliStickXSrc = hOut.stickXSrc;
    out->heliTwistSrc = hOut.twistSrc;
    out->heliRockerSrc = hOut.rockerSrc;
    out->heliPedalSrc = hOut.pedalSrc;
    out->heliClutchSrc = hOut.clutchSrc;
    out->heliGasSrc = hOut.gasSrc;
    out->heliPitchTarget = static_cast<int>(c.heli.pitchTarget);
    out->heliStickXTarget = static_cast<int>(c.heli.stickXTarget);
    out->heliTwistTarget = static_cast<int>(c.heli.twistTarget);
    out->heliRockerTarget = static_cast<int>(c.heli.rockerTarget);
    out->heliPedalsTarget = static_cast<int>(c.heli.pedalsEnabled ? c.heli.pedalsTarget : FlightTarget::None);

    if ((tv || hv) && c.throttle.axis != Axis::None) {
        const DIJOYSTATE2& thrState = tv ? tState : hState;
        float thr = ShapeUnipolar(NormAxis(ReadAxisRaw(thrState, c.throttle.axis)), c.throttle);
        out->throttleLever = thr;
        float lo = std::max(0.f, c.planeIdleThreshold - c.planeIdleBand);
        float hi = std::min(0.99f, c.planeIdleThreshold + c.planeIdleBand);
        if (thr > hi)
            out->planeThrust = ApplyCurve((thr - hi) / (1.f - hi), c.planeThrustCurve);
        else if (thr < lo && lo > 0.f && c.planeBrakeEnabled)
            out->planeBrake = ApplyCurve((lo - thr) / lo, c.planeBrakeCurve) * c.planeBrakeMax;

        float hlo = c.heliCenter - c.heliCenterDeadzone;
        float hhi = c.heliCenter + c.heliCenterDeadzone;
        if (thr > hhi && hhi < 1.f)
            out->heliAscend = ApplyCurve((thr - hhi) / (1.f - hhi), c.heliCurve);
        else if (thr < hlo && hlo > 0.f)
            out->heliDescend = ApplyCurve((hlo - thr) / hlo, c.heliCurve);
    }

    return 1;
}

PDI_API int PDI_EvalHotasPreview(const char* iniPath, int hotasIdx, int wheelIdx, PDI_HotasPreview* out) {
    return PDI_EvalHotasPreviewEx(iniPath, hotasIdx, -1, wheelIdx, out);
}

PDI_API int PDI_EvalVehicleProfile(const char* iniPath, int vehicleKind, int stateMode, int vtolHover, PDI_VehicleEval* out) {
    if (!out) return 0;
    std::memset(out, 0, sizeof(*out));
    std::lock_guard<std::mutex> lk(g_mtx);
    EnsureGpIniLoaded(iniPath);
    if (vehicleKind < 0 || vehicleKind >= static_cast<int>(gp::VehicleKind::Count)) {
        return 0;
    }

    const gp::PeripheralsConfig& cfg = g_cachedGpCfg;
    const gp::VehicleKind vk = static_cast<gp::VehicleKind>(vehicleKind);
    const gp::AxisStateMode sm = (stateMode >= 0 && stateMode <= 3)
        ? static_cast<gp::AxisStateMode>(stateMode)
        : gp::AxisStateMode::Always;

    gp::DeviceSnapshot snaps[gp::kMaxDevices]{};
    std::vector<bool> used(g_devs.size(), false);
    for (int s = 0; s < gp::kMaxDevices; ++s) {
        const std::string g = gp::Trim(cfg.devices[s].guid);
        const std::string n = gp::Trim(cfg.devices[s].name);
        int match = -1;
        if (!g.empty()) {
            for (size_t i = 0; i < g_devs.size(); ++i) {
                if (used[i] || !g_devs[i].connected) continue;
                if (gp::Lower(gp::FormatGuidUpper(g_devs[i].inst.guidInstance)) == gp::Lower(g)) {
                    match = static_cast<int>(i);
                    break;
                }
            }
        }
        if (match < 0 && !n.empty()) {
            for (size_t i = 0; i < g_devs.size(); ++i) {
                if (used[i] || !g_devs[i].connected) continue;
                if (gp::ContainsCI(g_devs[i].inst.tszProductName, n) ||
                    gp::ContainsCI(g_devs[i].inst.tszInstanceName, n)) {
                    match = static_cast<int>(i);
                    break;
                }
            }
        }
        if (match < 0 && g.empty() && n.empty() && s < static_cast<int>(g_devs.size()) && !used[s] && g_devs[s].connected) {
            match = s;
        }
        if (match >= 0 && g_devs[match].dev && g_devs[match].dev->valid) {
            used[match] = true;
            snaps[s].valid = true;
            snaps[s].state = g_devs[match].dev->state;
        }
    }

    const auto& vp = cfg.vehicles[vehicleKind];
    bool actDown[gp::A_Count]{};
    gp::EvaluateActionChords(snaps, gp::kMaxDevices, vp.buttons, actDown, gp::A_Count, cfg.povDiagonalsTriggerCardinals);

    float extraBrk = (actDown[gp::A_FrontBrake] || actDown[gp::A_RearBrake]) ? 1.f : 0.f;

    gp::VehicleEval ev{};
    static gp::BicyclePumpTracker s_diBikePump{};
    gp::EvaluateVehicle(cfg, vk, sm, vtolHover != 0, snaps, gp::kMaxDevices, ev,
                        (vk == gp::VehicleKind::Bicycle) ? &s_diBikePump : nullptr, GetTickCount64(), extraBrk);

    out->valid = 1;
    for (int s = 0; s < gp::AS_Count; ++s) {
        bool anyBound = false, anyActive = false;
        for (const auto& ab : vp.axes[s]) {
            if (ab.IsBound()) anyBound = true;
            if (ab.IsActiveFor(sm)) anyActive = true;
        }
        if (anyBound) out->boundAxisMask |= (1u << s);
        if (anyActive) out->activeAxisMask |= (1u << s);
        out->slots[s] = ev.slots[s];
    }
    out->steer = ev.steer;
    out->steerRaw = ev.steerRaw;
    out->throttle = ev.throttle;
    out->brake = ev.brake;
    out->clutch = ev.clutch;
    out->handbrake = ev.handbrake;
    out->pitch = ev.pitch;
    out->roll = ev.roll;
    out->yaw = ev.yaw;
    out->flightLever = ev.flightLever;
    out->thrustUp = ev.thrustUp;
    out->brakeDown = ev.brakeDown;
    out->leanPitch = ev.leanPitch;
    out->bowTrim = ev.bowTrim;
    out->subAscend = ev.subAscend;
    out->subDescend = ev.subDescend;
    out->utilityPitch = ev.utilityPitch;
    out->pumpLeft = ev.pumpLeftVal;
    out->pumpRight = ev.pumpRightVal;
    out->pumpPedalOut = ev.pumpPedalOut;
    out->pumpCadenceHz = ev.pumpCadenceHz;
    out->pumpSprint = ev.pumpSprint ? 1 : 0;

    for (int a = 0; a < gp::A_Count; ++a) {
        if (!vp.buttons[a].empty()) {
            if (a < 64) out->boundActionsLo |= (1ull << a);
            else out->boundActionsHi |= (1ull << (a - 64));
        }
        if (actDown[a]) {
            if (a < 64) out->activeActionsLo |= (1ull << a);
            else out->activeActionsHi |= (1ull << (a - 64));
        }
    }
    return 1;
}

PDI_API int PDI_PublishTestHud(const char* exitTitle, const char* exitSub,
                               const char* toastTitle, const char* toastValue,
                               unsigned int accentRgb, float progress, int exitState,
                               float exitHoldSec, float hudVerticalPos, float hudScale,
                               int vrOverlayEnabled, int visible) {
    static HANDLE s_map = nullptr;
    static gp::PeripheralsHudState* s_view = nullptr;
    if (!s_view) {
        s_map = CreateFileMappingA(INVALID_HANDLE_VALUE, nullptr, PAGE_READWRITE, 0,
                                   sizeof(gp::PeripheralsHudState), gp::kHudMapName);
        if (s_map) {
            s_view = static_cast<gp::PeripheralsHudState*>(
                MapViewOfFile(s_map, FILE_MAP_WRITE, 0, 0, sizeof(gp::PeripheralsHudState)));
            if (s_view) std::memset(s_view, 0, sizeof(*s_view));
        }
    }
    if (!s_view) return 0;

    s_view->magic = gp::kHudMagic;
    s_view->version = 1;
    s_view->seq = ++g_testHudSeq;
    s_view->tickMs = GetTickCount64();
    s_view->exitVisible = (visible != 0 && exitState != 0) ? 1 : 0;
    s_view->exitState = static_cast<uint8_t>(exitState);
    s_view->toastVisible = (visible != 0 && toastTitle && toastTitle[0]) ? 1 : 0;
    s_view->vrOverlayEnabled = vrOverlayEnabled != 0 ? 1 : 0;
    s_view->exitProgress = gp::Clamp(progress, 0.f, 1.f);
    s_view->exitHoldSec = exitHoldSec;
    s_view->hudVerticalPos = hudVerticalPos;
    s_view->hudScale = hudScale;
    s_view->toastAccentRgb = accentRgb;
    CopyCstr(s_view->exitTitle, sizeof(s_view->exitTitle), exitTitle);
    CopyCstr(s_view->exitSub, sizeof(s_view->exitSub), exitSub);
    CopyCstr(s_view->toastTitle, sizeof(s_view->toastTitle), toastTitle);
    CopyCstr(s_view->toastValue, sizeof(s_view->toastValue), toastValue);
    return 1;
}

}  // extern "C"

BOOL APIENTRY DllMain(HMODULE hModule, DWORD reason, LPVOID) {
    if (reason == DLL_PROCESS_ATTACH) {
        g_mod = hModule;
        DisableThreadLibraryCalls(hModule);
    }
    return TRUE;
}
