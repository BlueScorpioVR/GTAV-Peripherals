// HOTAS_InputTester.cpp - DirectInput diagnostic console for GTAV_HOTAS.asi
// Lists every attached DirectInput game controller and shows live:
//   * button numbers (1-indexed, exactly as used in GTAV_HOTAS.ini) + bound action
//   * POV hat angle + direction name (HatUp, HatRight, ...) + bound action
//   * raw axis names/values (X, Y, Z, RX, RY, RZ, SLIDER0, SLIDER1)
//   * the processed flight values GTAV_HOTAS.asi would inject
//
// Usage:  HOTAS_InputTester.exe            (live view; Q/Esc quit, R rescan, C clear log)
//         HOTAS_InputTester.exe --list     (print devices once and exit)
//         HOTAS_InputTester.exe --snapshot (print one full reading and exit)

#include "hotas_common.h"

#include <conio.h>

#include <deque>
#include <memory>

using namespace hotas;

namespace {

struct TesterDevice {
    DIDEVICEINSTANCEA inst{};
    std::unique_ptr<DIDevice> dev;
    DIJOYSTATE2 prev{};
    bool havePrev = false;
    float lastReported[static_cast<int>(Axis::Count)] = {};
    bool lost = false;
};

Config g_cfg;
bool g_iniFound = false;
std::string g_iniPath;
FILETIME g_iniStamp{};
std::deque<std::string> g_events;

void AddEvent(const std::string& e) {
    SYSTEMTIME st;
    GetLocalTime(&st);
    char ts[32];
    snprintf(ts, sizeof(ts), "%02u:%02u:%02u  ", st.wHour, st.wMinute, st.wSecond);
    g_events.push_front(ts + e);
    while (g_events.size() > 10) g_events.pop_back();
}

void ReloadIni(bool force) {
    WIN32_FILE_ATTRIBUTE_DATA fad;
    bool found = GetFileAttributesExA(g_iniPath.c_str(), GetFileExInfoStandard, &fad) != 0;
    if (!force && found == g_iniFound && (!found || CompareFileTime(&fad.ftLastWriteTime, &g_iniStamp) == 0)) return;
    g_iniFound = found;
    if (found) g_iniStamp = fad.ftLastWriteTime;
    Config c;
    if (found && LoadConfig(g_iniPath, c)) {
        g_cfg = c;
        if (!force) AddEvent("GTAV_HOTAS.ini reloaded");
    } else {
        g_cfg = Config();
    }
}

bool IsHotas(const DIDEVICEINSTANCEA& inst) {
    return MatchesDeviceFilter(inst, g_cfg.hotasGuid, g_cfg.hotasName);
}
bool IsThrottle(const DIDEVICEINSTANCEA& inst) {
    return !IsHotas(inst) && MatchesDeviceFilter(inst, g_cfg.throttleGuid, g_cfg.throttleName);
}
bool IsWheel(const DIDEVICEINSTANCEA& inst) {
    return !IsHotas(inst) && !IsThrottle(inst) && MatchesDeviceFilter(inst, g_cfg.pedalsGuid, g_cfg.wheelName);
}

std::string Role(const DIDEVICEINSTANCEA& inst) {
    if (IsHotas(inst)) return "HOTAS STICK (Primary)";
    if (IsThrottle(inst)) return "HOTAS THROTTLE (Separate USB)";
    if (IsWheel(inst))
        return DIDevice::Fmt("PEDALS / WHEEL (%s, Plane: %s, Heli: %s)",
                             PedalsModeName(g_cfg.plane.pedalsMode),
                             g_cfg.plane.pedalsEnabled ? TargetName(g_cfg.plane.pedalsTarget) : "OFF",
                             g_cfg.heli.pedalsEnabled ? TargetName(g_cfg.heli.pedalsTarget) : "OFF");
    return "not used by GTAV_HOTAS";
}

std::string GuidSig(const std::vector<DIDEVICEINSTANCEA>& list) {
    std::string s;
    char b[64];
    for (auto& d : list) {
        snprintf(b, sizeof(b), "%08lX-%04X-%04X|", d.guidInstance.Data1, d.guidInstance.Data2, d.guidInstance.Data3);
        s += b;
    }
    return s;
}

void OpenAll(IDirectInput8A* di, HWND hwnd, std::vector<TesterDevice>& devs, std::string& sig) {
    devs.clear();
    auto list = EnumGameControllers(di);
    sig = GuidSig(list);
    for (auto& inst : list) {
        TesterDevice td;
        td.inst = inst;
        td.dev = std::make_unique<DIDevice>();
        std::string err;
        if (!td.dev->Open(di, inst, hwnd, &err)) {
            AddEvent(std::string("Could not open '") + inst.tszProductName + "': " + err);
            td.lost = true;
        }
        devs.push_back(std::move(td));
    }
    AddEvent("Scanned devices: " + std::to_string(devs.size()) + " game controller(s) attached");
}

void Line(std::string& out, const std::string& s, int width) {
    std::string l = s.size() > static_cast<size_t>(width - 1) ? s.substr(0, width - 1) : s;
    l.resize(width - 1, ' ');
    out += l;
    out += '\n';
}

std::string Fmt(const char* fmt, ...) {
    char buf[1024];
    va_list ap;
    va_start(ap, fmt);
    vsnprintf(buf, sizeof(buf), fmt, ap);
    va_end(ap);
    return buf;
}

std::string Bar(float v01, int len) {
    int n = static_cast<int>(Clamp(v01, 0.f, 1.f) * len + 0.5f);
    return std::string(n, '#') + std::string(len - n, '.');
}

void DetectEvents(TesterDevice& td) {
    if (!td.dev || !td.dev->valid) return;
    const DIJOYSTATE2& s = td.dev->state;
    std::string tag = std::string("[") + td.inst.tszProductName + "] ";
    bool hotas = IsHotas(td.inst);
    bool thr = IsThrottle(td.inst);
    bool wheel = IsWheel(td.inst);
    if (!td.havePrev) {
        td.prev = s;
        td.havePrev = true;
        for (int a = 0; a < static_cast<int>(Axis::Count); ++a)
            td.lastReported[a] = NormAxis(ReadAxisRaw(s, static_cast<Axis>(a)));
        return;
    }
    for (int i = 0; i < 128; ++i) {
        bool now = (s.rgbButtons[i] & 0x80) != 0, was = (td.prev.rgbButtons[i] & 0x80) != 0;
        if (now && !was) {
            int vCode = hotas ? (i + 1) : (thr ? (kThrottleBtnBase + i) : (wheel ? (kPedalsBtnBase + i) : 0));
            std::string acts = vCode > 0 ? ActionsForButton(g_cfg, vCode) : "";
            AddEvent(tag + "Button " + std::to_string(i + 1) + " PRESSED" + (acts.empty() ? "" : "  -> " + acts));
        }
    }
    for (DWORD p = 0; p < td.dev->numPovs && p < 4; ++p) {
        int d = PovToDir(s.rgdwPOV[p]), w = PovToDir(td.prev.rgdwPOV[p]);
        if (d != w && d >= 0) {
            std::string acts = (hotas && static_cast<int>(p) == g_cfg.hatIndex) ? ActionsForHat(g_cfg, d) : "";
            AddEvent(tag + Fmt("POV%lu %s (%lu)", p, HatKey(d), s.rgdwPOV[p]) + (acts.empty() ? "" : "  -> " + acts));
        }
    }
    for (int a = 0; a < static_cast<int>(Axis::Count); ++a) {
        if (!td.dev->hasAxis[a]) continue;
        float v = NormAxis(ReadAxisRaw(s, static_cast<Axis>(a)));
        if (std::fabs(v - td.lastReported[a]) >= 0.35f) {
            td.lastReported[a] = v;
            AddEvent(tag + Fmt("Axis %s moved -> raw %+6ld (%+.2f)", AxisName(static_cast<Axis>(a)),
                               ReadAxisRaw(s, static_cast<Axis>(a)), v));
        }
    }
    td.prev = s;
}

void RenderDevice(std::string& out, int width, size_t idx, TesterDevice& td) {
    Line(out, Fmt("[%zu] %s   (instance: %s)", idx + 1, td.inst.tszProductName, td.inst.tszInstanceName), width);
    Line(out, "    Role: " + Role(td.inst), width);
    if (!td.dev || !td.dev->IsOpen() || !td.dev->valid) {
        Line(out, td.lost ? "    ** DEVICE LOST / NOT ACQUIRED - waiting for reconnect (auto rescan every 3 s) **"
                          : "    (waiting for first poll...)",
             width);
        Line(out, "", width);
        return;
    }
    const DIJOYSTATE2& s = td.dev->state;
    Line(out, Fmt("    Buttons: %lu   POV hats: %lu", td.dev->numButtons, td.dev->numPovs), width);
    Line(out, "    Axis      raw(-10000..10000)  centred   lever%", width);
    for (int a = 0; a < static_cast<int>(Axis::Count); ++a) {
        Axis ax = static_cast<Axis>(a);
        if (!td.dev->hasAxis[a]) {
            Line(out, Fmt("    %-8s       (not present)", AxisName(ax)), width);
            continue;
        }
        LONG raw = ReadAxisRaw(s, ax);
        float n = NormAxis(raw);
        float pct = (n + 1.f) * 50.f;
        Line(out, Fmt("    %-8s  %+7ld             %+.3f   %5.1f%%  [%s]", AxisName(ax), raw, n, pct,
                      Bar(pct / 100.f, 20).c_str()),
             width);
    }
    for (DWORD p = 0; p < td.dev->numPovs && p < 4; ++p) {
        DWORD pov = s.rgdwPOV[p];
        int d = PovToDir(pov);
        std::string acts = (IsHotas(td.inst) && static_cast<int>(p) == g_cfg.hatIndex) ? ActionsForHat(g_cfg, d) : "";
        if (d < 0)
            Line(out, Fmt("    POV%lu: centred", p), width);
        else
            Line(out, Fmt("    POV%lu: %5lu (%6.2f deg) = %-12s %s", p, pov, pov / 100.0, HatKey(d),
                          acts.empty() ? "" : ("-> " + acts).c_str()),
                 width);
    }
    std::string held;
    for (int i = 0; i < 128; ++i)
        if (s.rgbButtons[i] & 0x80) {
            held += std::to_string(i + 1);
            if (IsHotas(td.inst)) {
                std::string acts = ActionsForButton(g_cfg, i + 1);
                if (!acts.empty()) held += "(" + acts + ")";
            }
            held += "  ";
        }
    Line(out, "    Buttons held (1-indexed): " + (held.empty() ? std::string("none") : held), width);

    // What GTAV_HOTAS.asi would compute from this device
    const Config& c = g_cfg;
    DIJOYSTATE2 empty{};
    if (IsHotas(td.inst)) {
        auto rd = [&](const AxisCfg& ac) { return ac.axis == Axis::None ? 0.f : NormAxis(ReadAxisRaw(s, ac.axis)); };
        FlightAxesOut pOut = ComputeFlightAxes(c.plane, true, s, false, empty);
        FlightAxesOut hOut = ComputeFlightAxes(c.heli, true, s, false, empty);
        float thr = c.throttle.axis != Axis::None ? ShapeUnipolar(rd(c.throttle), c.throttle) : 0.f;
        // plane throttle
        float lo = std::max(0.f, c.planeIdleThreshold - c.planeIdleBand);
        float hi = std::min(0.99f, c.planeIdleThreshold + c.planeIdleBand);
        float pUp = 0, pDn = 0;
        if (thr > hi) pUp = ApplyCurve((thr - hi) / (1.f - hi), c.planeThrustCurve);
        else if (thr < lo && lo > 0.f && c.planeBrakeEnabled) pDn = ApplyCurve((lo - thr) / lo, c.planeBrakeCurve) * c.planeBrakeMax;
        // heli throttle
        float hlo = c.heliCenter - c.heliCenterDeadzone, hhi = c.heliCenter + c.heliCenterDeadzone;
        float hUp = 0, hDn = 0;
        if (thr > hhi) hUp = ApplyCurve((thr - hhi) / (1.f - hhi), c.heliCurve);
        else if (thr < hlo && hlo > 0.f) hDn = ApplyCurve((hlo - thr) / hlo, c.heliCurve);
        Line(out, Fmt("    => PLANE: Pitch %+.2f  Roll %+.2f  Yaw %+.2f  (StickX->%s %+.2f  Twist->%s %+.2f  Rocker->%s %+.2f)",
                      pOut.pitch, pOut.roll, pOut.yaw, TargetName(c.plane.stickXTarget), pOut.stickXSrc,
                      TargetName(c.plane.twistTarget), pOut.twistSrc, TargetName(c.plane.rockerTarget), pOut.rockerSrc),
             width);
        Line(out, Fmt("    => HELI : Pitch %+.2f  Roll %+.2f  Yaw %+.2f  (StickX->%s %+.2f  Twist->%s %+.2f  Rocker->%s %+.2f)",
                      hOut.pitch, hOut.roll, hOut.yaw, TargetName(c.heli.stickXTarget), hOut.stickXSrc,
                      TargetName(c.heli.twistTarget), hOut.twistSrc, TargetName(c.heli.rockerTarget), hOut.rockerSrc),
             width);
        Line(out, Fmt("    => Throttle lever %5.1f%%   PLANE: thrust %.2f / airbrake %.2f   HELI: ascend %.2f / descend %.2f",
                      thr * 100.f, pUp, pDn, hUp, hDn),
             width);
    } else if (IsThrottle(td.inst)) {
        float thr = c.throttle.axis != Axis::None
            ? ShapeUnipolar(NormAxis(ReadAxisRaw(s, c.throttle.axis)), c.throttle)
            : 0.f;
        Line(out, Fmt("    => SEPARATE THROTTLE (%s): lever %5.1f%%", AxisName(c.throttle.axis), thr * 100.f), width);
    } else if (IsWheel(td.inst)) {
        FlightAxesOut pOut = ComputeFlightAxes(c.plane, false, empty, true, s);
        FlightAxesOut hOut = ComputeFlightAxes(c.heli, false, empty, true, s);
        Line(out, Fmt("    => PLANE pedals -> %-4s: Clutch(%s)=%.2f  Gas(%s)=%.2f  net %+.2f %s",
                      TargetName(c.plane.pedalsTarget), AxisName(c.plane.clutch.axis), pOut.clutchSrc,
                      AxisName(c.plane.gas.axis), pOut.gasSrc, pOut.pedalSrc,
                      c.plane.pedalsEnabled ? "" : "(disabled)"),
             width);
        Line(out, Fmt("    => HELI  pedals -> %-4s: Clutch(%s)=%.2f  Gas(%s)=%.2f  net %+.2f %s",
                      TargetName(c.heli.pedalsTarget), AxisName(c.heli.clutch.axis), hOut.clutchSrc,
                      AxisName(c.heli.gas.axis), hOut.gasSrc, hOut.pedalSrc,
                      c.heli.pedalsEnabled ? "" : "(disabled)"),
             width);
    }
    Line(out, "", width);
}

}  // namespace

int main(int argc, char** argv) {
    bool listOnly = false, snapshot = false;
    for (int i = 1; i < argc; ++i) {
        std::string a = Lower(argv[i]);
        if (a == "--list" || a == "-l" || a == "/list") listOnly = true;
        if (a == "--snapshot" || a == "-s" || a == "/snapshot") snapshot = true;
    }

    g_iniPath = ModuleDir(nullptr) + "\\GTAV_HOTAS.ini";
    ReloadIni(true);

    IDirectInput8A* di = nullptr;
    HRESULT hr = DirectInput8Create(GetModuleHandleA(nullptr), DIRECTINPUT_VERSION, IID_IDirectInput8A,
                                    reinterpret_cast<void**>(&di), nullptr);
    if (FAILED(hr) || !di) {
        printf("DirectInput8Create failed: 0x%08lX\n", hr);
        return 1;
    }
    HWND hwnd = CreateHiddenDIWindow(GetModuleHandleA(nullptr), "HOTAS_InputTester_DIWindow");

    printf("HOTAS_InputTester - GTAV_HOTAS DirectInput diagnostic\n");
    printf("INI: %s %s\n\n", g_iniPath.c_str(), g_iniFound ? "(loaded)" : "(not found - using built-in defaults)");

    if (listOnly) {
        auto list = EnumGameControllers(di);
        printf("Attached DirectInput game controllers: %zu\n", list.size());
        for (size_t i = 0; i < list.size(); ++i) {
            DIDevice d;
            d.Open(di, list[i], hwnd);
            std::string axes;
            for (int a = 0; a < static_cast<int>(Axis::Count); ++a)
                if (d.hasAxis[a]) axes += std::string(AxisName(static_cast<Axis>(a))) + " ";
            printf("  [%zu] %s  (instance: %s)\n      Role: %s\n      Buttons: %lu  POVs: %lu  Axes: %s\n", i + 1,
                   list[i].tszProductName, list[i].tszInstanceName, Role(list[i]).c_str(), d.numButtons, d.numPovs,
                   axes.c_str());
        }
        di->Release();
        return 0;
    }

    std::vector<TesterDevice> devs;
    std::string sig;
    OpenAll(di, hwnd, devs, sig);

    HANDLE con = GetStdHandle(STD_OUTPUT_HANDLE);
    CONSOLE_CURSOR_INFO cci{1, FALSE};
    if (!snapshot) {
        SetConsoleCursorInfo(con, &cci);
        SetConsoleTitleA("HOTAS_InputTester - GTAV_HOTAS");
        system("cls");
    }

    ULONGLONG lastScan = GetTickCount64(), lastIni = GetTickCount64();
    size_t lastLines = 0;
    int frames = 0;
    while (true) {
        if (!snapshot && _kbhit()) {
            int ch = _getch();
            if (ch == 'q' || ch == 'Q' || ch == 27) break;
            if (ch == 'r' || ch == 'R') {
                OpenAll(di, hwnd, devs, sig);
                system("cls");
            }
            if (ch == 'c' || ch == 'C') g_events.clear();
        }
        MSG msg;
        while (hwnd && PeekMessageA(&msg, hwnd, 0, 0, PM_REMOVE)) DispatchMessageA(&msg);

        ULONGLONG now = GetTickCount64();
        if (now - lastIni >= 2000) {
            lastIni = now;
            ReloadIni(false);
        }
        if (now - lastScan >= 3000) {
            lastScan = now;
            auto list = EnumGameControllers(di);
            bool anyLost = false;
            for (auto& d : devs) anyLost |= d.lost;
            if (GuidSig(list) != sig || anyLost) {
                AddEvent("Device change detected - reconnecting");
                OpenAll(di, hwnd, devs, sig);
                system("cls");
            }
        }

        for (auto& td : devs) {
            if (!td.dev || !td.dev->IsOpen()) continue;
            if (!td.dev->Poll()) {
                td.lost = true;
                td.dev->Release();
                AddEvent(std::string("[") + td.inst.tszProductName + "] disconnected / input lost");
                continue;
            }
            DetectEvents(td);
        }

        int width = 140;
        CONSOLE_SCREEN_BUFFER_INFO csbi;
        if (!snapshot && GetConsoleScreenBufferInfo(con, &csbi)) width = std::max(60, static_cast<int>(csbi.dwSize.X));

        std::string out;
        Line(out, "HOTAS_InputTester  |  Q/Esc = quit   R = rescan   C = clear log  |  button numbers are 1-indexed (same as GTAV_HOTAS.ini)", width);
        Line(out, "INI: " + g_iniPath + (g_iniFound ? "  (loaded, live-reloads)" : "  (NOT FOUND - built-in defaults)"), width);
        Line(out, Fmt("Attached game controllers: %zu", devs.size()), width);
        Line(out, "", width);
        if (devs.empty()) {
            Line(out, "  No DirectInput game controllers found. Is the T.Flight HOTAS One switched to PC mode", width);
            Line(out, "  (the PC/Xbox mode switch on the base) and plugged in? Rescanning every 3 s...", width);
            Line(out, "", width);
        }
        for (size_t i = 0; i < devs.size(); ++i) RenderDevice(out, width, i, devs[i]);
        Line(out, "Recent events (press any HOTAS button / move any axis to identify it):", width);
        for (auto& e : g_events) Line(out, "  " + e, width);

        if (snapshot) {
            if (++frames >= 5) {  // let devices deliver a few polls first
                fputs(out.c_str(), stdout);
                break;
            }
            Sleep(30);
            continue;
        }

        size_t lines = static_cast<size_t>(std::count(out.begin(), out.end(), '\n'));
        for (size_t i = lines; i < lastLines; ++i) Line(out, "", width);  // erase leftovers
        lastLines = lines;
        SetConsoleCursorPosition(con, COORD{0, 0});
        DWORD written;
        WriteConsoleA(con, out.data(), static_cast<DWORD>(out.size()), &written, nullptr);
        Sleep(33);
    }

    devs.clear();
    di->Release();
    if (!snapshot) {
        cci.bVisible = TRUE;
        SetConsoleCursorInfo(con, &cci);
    }
    return 0;
}
