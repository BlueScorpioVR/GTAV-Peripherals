#include "WheelDirectInput.hpp"
#include "DirectInputError.h"

#include "../Util/Logger.hpp"
#include "../Util/Strings.hpp"
#include "../Util/GUID.h"
#include "../Util/MathExt.h"

#ifdef _DEBUG
#include "../Dump.h"
#endif

#include "../Util/Paths.h"
#include "../FreeformEngine.hpp"
#include <winerror.h>

#include <algorithm>
#include <cctype>
#include <chrono>
#include <filesystem>
#include <vector>

#pragma comment(lib, "dinput8.lib")
#pragma comment(lib, "dxguid.lib")

#define SAFE_RELEASE(p) { if(p) { (p)->Release(); (p)=nullptr; } }

// 0 - 10000 (inclusive)
constexpr uint32_t outputLutSize = 10001;
HWND g_windowHandle;

WheelDirectInput::WheelDirectInput() = default;
WheelDirectInput::~WheelDirectInput() = default;

void WheelDirectInput::StopAllEffects() {
    ffbEffectInfo.Direction[0] = 0;
    if (ffbEffectInfo.ConstantForceEffectInterface) {
        ffbEffectInfo.ConstantForceParams.lMagnitude = 0;
        ffbEffectInfo.ConstantForceEffect.rgdwAxes = ffbEffectInfo.AxisOffset;
        ffbEffectInfo.ConstantForceEffect.rglDirection = ffbEffectInfo.Direction;
        ffbEffectInfo.ConstantForceEffectInterface->SetParameters(
            &ffbEffectInfo.ConstantForceEffect,
            DIEP_TYPESPECIFICPARAMS);
        ffbEffectInfo.ConstantForceEffectInterface->Stop();
    }
    if (ffbEffectInfo.DamperEffectInterface) {
        ffbEffectInfo.DamperParams.lPositiveCoefficient = 0;
        ffbEffectInfo.DamperParams.lNegativeCoefficient = 0;
        ffbEffectInfo.DamperEffect.rgdwAxes = ffbEffectInfo.AxisOffset;
        ffbEffectInfo.DamperEffect.rglDirection = ffbEffectInfo.Direction;
        ffbEffectInfo.DamperEffectInterface->SetParameters(
            &ffbEffectInfo.DamperEffect,
            DIEP_TYPESPECIFICPARAMS);
        ffbEffectInfo.DamperEffectInterface->Stop();
    }
    if (ffbEffectInfo.CollisionEffectInterface) {
        ffbEffectInfo.CollisionParams.dwMagnitude = 0;
        ffbEffectInfo.CollisionEffect.rgdwAxes = ffbEffectInfo.AxisOffset;
        ffbEffectInfo.CollisionEffect.rglDirection = ffbEffectInfo.Direction;
        ffbEffectInfo.CollisionEffectInterface->SetParameters(
            &ffbEffectInfo.CollisionEffect,
            DIEP_TYPESPECIFICPARAMS);
        ffbEffectInfo.CollisionEffectInterface->Stop();
    }
    for (auto& instance : mDirectInputDeviceInstances) {
        if (instance.second.Device && (instance.second.DeviceCapabilities.dwFlags & DIDC_FORCEFEEDBACK)) {
            instance.second.Device->SendForceFeedbackCommand(DISFFC_STOPALL);
            instance.second.Device->SendForceFeedbackCommand(DISFFC_RESET);
        }
    }
}

namespace {

void LaunchStopWheelWatchdogOnce() {
    static bool s_launched = false;
    if (s_launched) return;
    s_launched = true;

    std::filesystem::path exePath;
    HMODULE selfMod = nullptr;
    if (GetModuleHandleExW(
            GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
            reinterpret_cast<LPCWSTR>(&LaunchStopWheelWatchdogOnce),
            &selfMod) && selfMod) {
        wchar_t modBuf[MAX_PATH]{};
        DWORD len = GetModuleFileNameW(selfMod, modBuf, MAX_PATH);
        if (len > 0 && len < MAX_PATH) {
            auto candidate = std::filesystem::path(modBuf).parent_path() / L"ManualTransmission" / L"StopWheelFFB.exe";
            if (std::filesystem::exists(candidate)) {
                exePath = candidate;
            }
        }
    }
    if (exePath.empty()) {
        auto candidate = std::filesystem::path(Paths::GetModPath()) / L"StopWheelFFB.exe";
        if (std::filesystem::exists(candidate)) {
            exePath = candidate;
        }
    }
    if (exePath.empty()) {
        logger.Write(WARN, "[Wheel] StopWheelFFB.exe not found; skipping exit watchdog");
        return;
    }

    // Stage the watchdog in %TEMP% and set lpCurrentDirectory there so GTAVXR Suite
    // can delete ManualTransmission\StopWheelFFB.exe immediately on game exit.
    std::filesystem::path launchPath = exePath;
    std::filesystem::path launchDir;
    wchar_t tempBuf[MAX_PATH]{};
    DWORD tempLen = GetTempPathW(MAX_PATH, tempBuf);
    if (tempLen > 0 && tempLen < MAX_PATH) {
        std::filesystem::path tempDir(tempBuf);
        auto stagedExe = tempDir / L"gtavxr_StopWheelFFB.exe";
        if (CopyFileW(exePath.c_str(), stagedExe.c_str(), FALSE)) {
            launchPath = stagedExe;
            launchDir = tempDir;
        } else if (std::filesystem::exists(stagedExe)) {
            launchPath = stagedExe;
            launchDir = tempDir;
        }
    }

    wchar_t cmdBuf[MAX_PATH + 64]{};
    swprintf_s(cmdBuf, L"\"%ls\" %lu", launchPath.c_str(), GetCurrentProcessId());

    STARTUPINFOW si{};
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi{};
    if (CreateProcessW(launchPath.c_str(), cmdBuf, nullptr, nullptr, FALSE,
                       DETACHED_PROCESS | CREATE_NO_WINDOW, nullptr,
                       launchDir.empty() ? nullptr : launchDir.c_str(), &si, &pi)) {
        CloseHandle(pi.hThread);
        CloseHandle(pi.hProcess);
        logger.Write(INFO, "[Wheel] Launched exit FFB watchdog for pid=%lu", GetCurrentProcessId());
    } else {
        logger.Write(WARN, "[Wheel] Failed to launch StopWheelFFB.exe (err=%lu)", GetLastError());
    }
}

} // namespace

void WheelDirectInput::FreeDirectInput() {
    StopAllEffects();
    // GTAV.exe does not close cleanly if INFINITE DirectInput effects are Released during unload;
    // stopping/resetting FFB first silences the wheel immediately while avoiding the unload hang.
    return;

    // Here, have some unreachable code.

    logger.Write(DEBUG, "[Wheel] Freeing DirectInput");
    for (auto& instance : mDirectInputDeviceInstances) {
        logger.Write(DEBUG, "[Wheel] Processing %s", GUID2String(instance.first).c_str());
        logger.Write(DEBUG, "[Wheel] Sending FFB Reset");
        instance.second.Device->SendForceFeedbackCommand(DISFFC_RESET);
        logger.Write(DEBUG, "[Wheel] Unacquire device");
        instance.second.Device->Unacquire();
    }

    logger.Write(DEBUG, "[Wheel] Releasing ConstantForceEffect");
    SAFE_RELEASE(ffbEffectInfo.ConstantForceEffectInterface);
    logger.Write(DEBUG, "[Wheel] Releasing DamperEffect");
    SAFE_RELEASE(ffbEffectInfo.DamperEffectInterface);
    logger.Write(DEBUG, "[Wheel] Releasing CollisionEffect");
    SAFE_RELEASE(ffbEffectInfo.CollisionEffectInterface);

    for (auto& instance : mDirectInputDeviceInstances) {
        logger.Write(DEBUG, "[Wheel] Releasing %s", GUID2String(instance.first).c_str());
        SAFE_RELEASE(instance.second.Device);
    }

    logger.Write(DEBUG, "[Wheel] Clearing mDirectInputDeviceInstances");
    mDirectInputDeviceInstances.clear();

    logger.Write(DEBUG, "[Wheel] Releasing mDirectInput");
    SAFE_RELEASE(mDirectInput);

    logger.Write(DEBUG, "[Wheel] Finished freeing DirectInput resources");
}

void WheelDirectInput::ClearLut() {
    mLut.clear();
}

void WheelDirectInput::AssignLut(const std::map<float, float>& rawLut) {
    ClearLut();

    if (rawLut.size() == 0) {
        logger.Write(WARN, "[Wheel] Empty LUT, skipping");
        return;
    }

    if (!Math::Near(rawLut.begin()->second, 0.0f, 0.01f)) {
        logger.Write(WARN, "[Wheel] LUT[0] is %f, should be 0.0, skipping", rawLut.begin()->second);
        return;
    }

    if (!Math::Near(rawLut.rbegin()->second, 1.0f, 0.01f)) {
        logger.Write(WARN, "[Wheel] LUT[back] is %f, should be 1.0, skipping", rawLut.begin()->second);
        return;
    }

    mLut = std::vector<int>(outputLutSize);

    for (const auto& [inputRaw, outputRaw] : rawLut) {
        uint32_t input = (int)(inputRaw * 10000.0f);
        int output = (int)(outputRaw * 10000.0f);
        mLut[input] = output;
    }

    uint32_t prevNonZeroIdx = 0;
    for (uint32_t i = 1; i < outputLutSize; ++i) {
        if (mLut[i] != 0) {
            prevNonZeroIdx = i;
        }
        if (mLut[i] == 0) {
            int prevVal = mLut[prevNonZeroIdx];

            // Find next non-zero value
            uint32_t nextIndex = i + 1;
            for (; nextIndex < outputLutSize; ++nextIndex) {
                if (mLut[nextIndex] != 0) {
                    break;
                }
            }
            int nextVal = mLut[nextIndex];
            mLut[i] = static_cast<int>(
                map(static_cast<float>(i),
                    static_cast<float>(prevNonZeroIdx),
                    static_cast<float>(nextIndex),
                    static_cast<float>(prevVal),
                    static_cast<float>(nextVal)));
        }
    }

    logger.Write(DEBUG, "[Wheel] Expanded LUT with %d values to %d values", rawLut.size(), outputLutSize);
}

DirectInputDeviceInfo* WheelDirectInput::GetDeviceInfo(GUID guid) {
    if (guid == GUID())
        return nullptr;

    auto it = mDirectInputDeviceInstances.find(guid);

    if (it != mDirectInputDeviceInstances.end())
        return &it->second;

    return nullptr;
}

const std::unordered_map<GUID, DirectInputDeviceInfo>& WheelDirectInput::GetDevices() {
    return mDirectInputDeviceInstances;
}

bool WheelDirectInput::InitWheel() {
    logger.Write(INFO, "[Wheel] Initializing input devices"); 
    logger.Write(INFO, "[Wheel] Setting up DirectInput interface");

    if (!initDirectInput()) {
        return false;
    }

    enumerateDevices();
    logger.Write(INFO, "[Wheel] Found %d device(s)", mDirectInputDeviceInstances.size());

    if (mDirectInputDeviceInstances.size() < 1) {
        logger.Write(INFO, "[Wheel] No devices detected");
        return false;
    }

    rgbPressTime.clear();
    rgbReleaseTime.clear();
    rgbButtonCurr.clear();
    rgbButtonPrev.clear();
    povPressTime.clear();
    povReleaseTime.clear();
    povButtonCurr.clear();
    povButtonPrev.clear();

    for (const auto& [guid, device] : mDirectInputDeviceInstances) {
        std::string devName = device.DeviceInstance.tszInstanceName;
        
        logger.Write(INFO, "[Wheel]     Name:   %s", devName.c_str());
        logger.Write(INFO, "[Wheel]     GUID:   %s", GUID2String(guid).c_str());

        rgbPressTime.insert(	std::pair<GUID, std::array<__int64, MAX_RGBBUTTONS>>(guid, {}));
        rgbReleaseTime.insert(	std::pair<GUID, std::array<__int64, MAX_RGBBUTTONS>>(guid, {}));
        rgbButtonCurr.insert(	std::pair<GUID, std::array<bool,	MAX_RGBBUTTONS>>(guid, {}));
        rgbButtonPrev.insert(	std::pair<GUID, std::array<bool,	MAX_RGBBUTTONS>>(guid, {}));
        povPressTime.insert(	std::pair<GUID, std::array<__int64, POVDIRECTIONS>>(guid, {}));
        povReleaseTime.insert(	std::pair<GUID, std::array<__int64, POVDIRECTIONS>>(guid, {}));
        povButtonCurr.insert(	std::pair<GUID, std::array<bool, POVDIRECTIONS>>(guid, {}));
        povButtonPrev.insert(	std::pair<GUID, std::array<bool, POVDIRECTIONS>>(guid, {}));
    }
    logger.Write(INFO, "[Wheel] Devices initialized");
    return true;
}

namespace {
BOOL CALLBACK EnumWheelFfbAxesCb(LPCDIDEVICEOBJECTINSTANCEA obj, LPVOID pvRef) {
    if (!obj || !pvRef) return DIENUM_CONTINUE;
    if ((obj->dwType & DIDFT_FFACTUATOR) == 0) return DIENUM_CONTINUE;
    auto* mask = static_cast<int*>(pvRef);
    if (obj->guidType == GUID_XAxis) *mask |= (1 << 0);
    else if (obj->guidType == GUID_YAxis) *mask |= (1 << 1);
    else if (obj->guidType == GUID_ZAxis) *mask |= (1 << 2);
    else if (obj->guidType == GUID_RxAxis) *mask |= (1 << 3);
    else if (obj->guidType == GUID_RyAxis) *mask |= (1 << 4);
    else if (obj->guidType == GUID_RzAxis) *mask |= (1 << 5);
    return DIENUM_CONTINUE;
}

bool ContainsCaseInsensitive(const std::string& hay, const std::string& needle) {
    if (needle.empty()) return false;
    auto it = std::search(hay.begin(), hay.end(), needle.begin(), needle.end(),
        [](unsigned char a, unsigned char b) { return std::tolower(a) == std::tolower(b); });
    return it != hay.end();
}
}  // namespace

bool WheelDirectInput::InitFFB(GUID guid, DIAxis ffAxis) {
    // Allow FreeformEngine (GTAV_Peripherals.ini) to override or auto-resolve the FFB wheel & axis
    std::string prefGuid, prefName, prefAxis;
    bool prefInv = false;
    if (FreeformEngine::GetPreferredFfbTarget(prefGuid, prefName, prefAxis, prefInv)) {
        if (!prefAxis.empty()) {
            DIAxis parsedAx = StringToAxis(prefAxis);
            if (parsedAx < UNKNOWN_AXIS) ffAxis = parsedAx;
        }
        if (!prefGuid.empty()) {
            for (const auto& [candGuid, candDev] : mDirectInputDeviceInstances) {
                if (ContainsCaseInsensitive(GUID2String(candGuid), prefGuid)) {
                    guid = candGuid;
                    break;
                }
            }
        }
    }

    // Universal wheel auto-fallback: if saved GUID0 is missing (different USB port or another user's wheel),
    // automatically match by product/instance name or pick the first connected DirectInput wheel with FFB actuators.
    if (!GetDeviceInfo(guid)) {
        GUID bestGuid = GUID_NULL;
        GUID firstFfbGuid = GUID_NULL;
        for (const auto& [candGuid, candDev] : mDirectInputDeviceInstances) {
            if (!candDev.Device) continue;
            DIDEVCAPS caps{};
            caps.dwSize = sizeof(DIDEVCAPS);
            bool hasFfb = SUCCEEDED(candDev.Device->GetCapabilities(&caps)) && ((caps.dwFlags & DIDC_FORCEFEEDBACK) != 0);
            int axMask = 0;
            candDev.Device->EnumObjects(EnumWheelFfbAxesCb, &axMask, DIDFT_AXIS | DIDFT_FFACTUATOR);
            if (axMask != 0) hasFfb = true;
            if (!hasFfb) continue;

            if (firstFfbGuid == GUID_NULL) firstFfbGuid = candGuid;
            std::string pName = candDev.DeviceInstance.tszProductName;
            std::string iName = candDev.DeviceInstance.tszInstanceName;
            if (!prefName.empty() && (ContainsCaseInsensitive(pName, prefName) || ContainsCaseInsensitive(iName, prefName))) {
                bestGuid = candGuid;
                break;
            }
        }
        GUID chosen = (bestGuid != GUID_NULL) ? bestGuid : firstFfbGuid;
        if (chosen != GUID_NULL) {
            logger.Write(INFO, "[Wheel] Auto-resolved FFB device to %s", GUID2String(chosen).c_str());
            guid = chosen;
        }
    }

    auto eCheck = GetDeviceInfo(guid);
    if (eCheck && eCheck->Device) {
        int axMask = 0;
        eCheck->Device->EnumObjects(EnumWheelFfbAxesCb, &axMask, DIDFT_AXIS | DIDFT_FFACTUATOR);
        auto axisBit = [](DIAxis a) -> int {
            switch (a) {
                case lX: return 0; case lY: return 1; case lZ: return 2;
                case lRx: return 3; case lRy: return 4; case lRz: return 5;
                default: return -1;
            }
        };
        int curBit = axisBit(ffAxis);
        if (axMask != 0 && (curBit < 0 || (axMask & (1 << curBit)) == 0)) {
            const DIAxis kOrder[] = { lX, lY, lZ, lRx, lRy, lRz };
            for (int b = 0; b < 6; ++b) {
                if (axMask & (1 << b)) {
                    ffAxis = kOrder[b];
                    logger.Write(INFO, "[Wheel] Auto-selected hardware FFB actuator axis: %s", DIAxisHelper[ffAxis].c_str());
                    break;
                }
            }
        } else if (ffAxis >= UNKNOWN_AXIS) {
            ffAxis = lX;
        }
    }

    if (ffbDevice == guid && ffbAxis == ffAxis) {
        logger.Write(DEBUG, "[Wheel] FFB already initialized");
        logger.Write(INFO, "    GUID: %s", GUID2String(guid).c_str());

        if (ffAxis >= UNKNOWN_AXIS) {
            logger.Write(ERROR, "    But axis is unknown? Axis: %d", ffAxis);
            ffbEffectInfo = FFBEffects();
            return false;
        }

        logger.Write(INFO, "    Axis: %s", DIAxisHelper[ffAxis].c_str());
        return true;
    }
    else {
        ffbEffectInfo = FFBEffects();
        if (ffbDevice == GUID_NULL) {
            logger.Write(INFO, "[Wheel] Initializing force feedback");
        }
        else {
            logger.Write(INFO, "[Wheel] Reinitializing force feedback on another device");
        }
    }
    logger.Write(INFO, "    GUID: %s", GUID2String(guid).c_str());

    if (ffAxis >= UNKNOWN_AXIS) {
        logger.Write(ERROR, "[Wheel] Skipping FFB initialization (unknown axis: %d)", ffAxis);
        return false;
    }

    logger.Write(INFO, "    Axis: %s", DIAxisHelper[ffAxis].c_str());

    auto e = GetDeviceInfo(guid);
    
    if (!e) {
        logger.Write(WARN, "[Wheel] Device assigned to FFB not found (%s)", GUID2String(guid).c_str());
        return false;
    }

    // Disable vendor OS auto-centering spring so Logitech / Thrustmaster / Moza / Fanatec drivers don't fight GTA V FFB
    if (e->Device) {
        DIPROPDWORD autoCenter{};
        autoCenter.diph.dwSize = sizeof(DIPROPDWORD);
        autoCenter.diph.dwHeaderSize = sizeof(DIPROPHEADER);
        autoCenter.diph.dwObj = 0;
        autoCenter.diph.dwHow = DIPH_DEVICE;
        autoCenter.dwData = DIPROPAUTOCENTER_OFF;
        e->Device->SetProperty(DIPROP_AUTOCENTER, &autoCenter.diph);
    }

    logger.Write(INFO, "[Wheel] Initializing FFB effects");
    if (!createEffects(guid, ffAxis)) {
        logger.Write(ERROR, "[Wheel] FFB effect initialization failed");
        return false;
    }
    LaunchStopWheelWatchdogOnce();
    logger.Write(INFO, "[Wheel] Initializing force feedback success");

    ffbDevice = guid;
    ffbAxis = ffAxis;
    return true;
}

void WheelDirectInput::Acquire() {
    std::string guidcppStr = GUID2String(ffbDevice);
    const char* guidStr = guidcppStr.c_str();
    if (ffbDevice == GUID_NULL) {
        logger.Write(DEBUG, "[Wheel] No FFB device registered to re-acquire");
        return;
    }
    else {
        logger.Write(DEBUG, "[Wheel] Re-acquiring FFB device %s", guidStr);
    }

    DirectInputDeviceInfo* e = GetDeviceInfo(ffbDevice);
    if (!e) {
        logger.Write(ERROR, "[Wheel] FFB device %s not found", guidStr);
        return;
    }

    HRESULT hr = e->Device->Unacquire();
    if (FAILED(hr)) {
        logger.Write(ERROR, "[Wheel] Unacquire failed with %x for %s", hr, guidStr);
    }
    else {
        logger.Write(DEBUG, "[Wheel] Unacquire success for %s", guidStr);
    }

    logger.Write(DEBUG, "[Wheel] Getting GetDeviceState before acquiring");
    
    hr = e->Device->GetDeviceState(sizeof(DIJOYSTATE2), &e->Joystate);
    if (FAILED(hr)) {
        logger.Write(DEBUG, "[Wheel] Failed GetDeviceState: %x %s", hr, GetDIError(hr).c_str());

        /*HRESULT */hr = e->Device->Acquire();
        if (hr == DI_OK) {
            logger.Write(DEBUG, "[Wheel] Re-acquired %s", guidStr);
        }
        else if (hr == S_FALSE) {
            logger.Write(DEBUG, "[Wheel] Re-acquired %s (already acquired)", guidStr);
        }
        else {
            logger.Write(ERROR, "[Wheel] Re-acquire failed with %x (%s) for %s", hr, GetDIError(hr).c_str(), guidStr);
        }

        if (ffbEffectInfo.CollisionEffectInterface)
            ffbEffectInfo.CollisionEffectInterface->Start(1, 0);

        if (ffbEffectInfo.DamperEffectInterface)
            ffbEffectInfo.DamperEffectInterface->Start(1, 0);

        if (ffbEffectInfo.ConstantForceEffectInterface)
            ffbEffectInfo.ConstantForceEffectInterface->Start(1, 0);
    }
    else {
        logger.Write(DEBUG, "[Wheel] No need to reacquire %s", guidStr);
    }
}

void WheelDirectInput::Update() {
    for (auto& [guid, device] : mDirectInputDeviceInstances) {
        if (FAILED(device.Device->Poll())) {
            HRESULT hr = device.Device->Acquire();
            for (int attempt = 0; attempt < 3 && hr == DIERR_INPUTLOST; ++attempt) {
                hr = device.Device->Acquire();
            }
        }
        else {
            device.Device->GetDeviceState(sizeof(DIJOYSTATE2), &device.Joystate);
        }
    }
    updateAxisSpeed();
}

bool WheelDirectInput::IsConnected(GUID device) {
    return GetDeviceInfo(device) != nullptr;
}

bool WheelDirectInput::IsButtonPressed(int buttonType, GUID device) {
    auto e = GetDeviceInfo(device);
    if (!e) {
        return false;
    }

    if (buttonType >= MAX_RGBBUTTONS) {
        switch (buttonType) {
            case N:
                if (e->Joystate.rgdwPOV[0] == 0) {
                    return true;
                }
            case NE:
            case E:
            case SE:
            case S:
            case SW:
            case W:
            case NW:
                if (buttonType == e->Joystate.rgdwPOV[0])
                    return true;
            default:
                return false;
        }
    }
    return e->Joystate.rgbButtons[buttonType] != 0;
}

bool WheelDirectInput::IsButtonJustPressed(int buttonType, GUID device) {
    if (buttonType >= MAX_RGBBUTTONS) { // POV
        int povIndex = povDirectionToIndex(buttonType);
        if (povIndex == -1) return false;
        povButtonCurr[device][povIndex] = IsButtonPressed(buttonType,device);

        // raising edge
        return povButtonCurr[device][povIndex] && !povButtonPrev[device][povIndex];
    }
    rgbButtonCurr[device][buttonType] = IsButtonPressed(buttonType,device);

    // raising edge
    return rgbButtonCurr[device][buttonType] && !rgbButtonPrev[device][buttonType];
}

bool WheelDirectInput::IsButtonJustReleased(int buttonType, GUID device) {
    if (buttonType >= MAX_RGBBUTTONS) { // POV
        int povIndex = povDirectionToIndex(buttonType);
        if (povIndex == -1) return false;
        povButtonCurr[device][povIndex] = IsButtonPressed(buttonType,device);

        // falling edge
        return !povButtonCurr[device][povIndex] && povButtonPrev[device][povIndex];
    }
    rgbButtonCurr[device][buttonType] = IsButtonPressed(buttonType,device);

    // falling edge
    return !rgbButtonCurr[device][buttonType] && rgbButtonPrev[device][buttonType];
}

bool WheelDirectInput::WasButtonHeldForMs(int buttonType, GUID device, int millis) {
    if (buttonType >= MAX_RGBBUTTONS) { // POV
        int povIndex = povDirectionToIndex(buttonType);
        if (povIndex == -1) return false;
        if (IsButtonJustPressed(buttonType,device)) {
            povPressTime[device][povIndex] = GetTickCount64();
        }
        if (IsButtonJustReleased(buttonType,device)) {
            povReleaseTime[device][povIndex] = GetTickCount64();
        }

        if ((povReleaseTime[device][povIndex] - povPressTime[device][povIndex]) >= millis) {
            povPressTime[device][povIndex] = 0;
            povReleaseTime[device][povIndex] = 0;
            return true;
        }
        return false;
    }
    if (IsButtonJustPressed(buttonType,device)) {
        rgbPressTime[device][buttonType] = GetTickCount64();
    }
    if (IsButtonJustReleased(buttonType,device)) {
        rgbReleaseTime[device][buttonType] = GetTickCount64();
    }

    if ((rgbReleaseTime[device][buttonType] - rgbPressTime[device][buttonType]) >= millis) {
        rgbPressTime[device][buttonType] = 0;
        rgbReleaseTime[device][buttonType] = 0;
        return true;
    }
    return false;
}

void WheelDirectInput::UpdateButtonChangeStates() {
    for (const auto& [guid, device] : mDirectInputDeviceInstances) {
        for (int i = 0; i < MAX_RGBBUTTONS; i++) {
            rgbButtonPrev[guid][i] = rgbButtonCurr[guid][i];
        }
        for (auto pov : POVDirections) {
            int povIndex = povDirectionToIndex(pov);
            if (povIndex == -1) continue;
            povButtonPrev[guid][povIndex] = povButtonCurr[guid][povIndex];
        }
    }
}

int filterException(int code, PEXCEPTION_POINTERS ex) {
    logger.Write(FATAL, "[Wheel] Caught exception 0x%X", code);
    logger.Write(FATAL, "[Wheel]     Exception address 0x%p", ex->ExceptionRecord->ExceptionAddress);
#ifdef _DEBUG
    DumpStackTrace(ex);
#endif
    return EXCEPTION_EXECUTE_HANDLER;
}

void WheelDirectInput::createConstantForceEffect(GUID device, DIAxis axis, DWORD rawAxis) {
    ffbEffectInfo.AxisOffset[0] = rawAxis;
    ffbEffectInfo.Direction[0] = 0;

    ffbEffectInfo.ConstantForceParams.lMagnitude = 0;

    auto& diEffect = ffbEffectInfo.ConstantForceEffect;
    ZeroMemory(&diEffect, sizeof(diEffect));
    diEffect.dwSize = sizeof(DIEFFECT);
    diEffect.rgdwAxes = ffbEffectInfo.AxisOffset;
    diEffect.rglDirection = ffbEffectInfo.Direction;
    diEffect.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    diEffect.dwDuration = INFINITE;
    diEffect.dwSamplePeriod = 0;
    diEffect.dwGain = DI_FFNOMINALMAX;
    diEffect.dwTriggerButton = DIEB_NOTRIGGER;
    diEffect.dwTriggerRepeatInterval = 0;

    diEffect.cAxes = 1;
    diEffect.lpEnvelope = nullptr;
    diEffect.cbTypeSpecificParams = 1 * sizeof(DICONSTANTFORCE);
    diEffect.lpvTypeSpecificParams = &ffbEffectInfo.ConstantForceParams;
    diEffect.dwStartDelay = 0;
}

void WheelDirectInput::createDamperEffect(GUID device, DIAxis axis, DWORD rawAxis) {
    ffbEffectInfo.AxisOffset[0] = rawAxis;
    ffbEffectInfo.Direction[0] = 0;

    auto& damperParams = ffbEffectInfo.DamperParams;
    damperParams.lDeadBand = 0;
    damperParams.lOffset = 0;
    damperParams.lPositiveCoefficient = 0;
    damperParams.lNegativeCoefficient = 0;
    damperParams.dwPositiveSaturation = DI_FFNOMINALMAX;
    damperParams.dwNegativeSaturation = DI_FFNOMINALMAX;

    auto& diEffect = ffbEffectInfo.DamperEffect;
    ZeroMemory(&diEffect, sizeof(diEffect));
    diEffect.dwSize = sizeof(DIEFFECT);
    diEffect.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    diEffect.dwDuration = INFINITE;
    diEffect.dwSamplePeriod = 0;
    diEffect.dwGain = DI_FFNOMINALMAX;
    diEffect.dwTriggerButton = DIEB_NOTRIGGER;
    diEffect.dwTriggerRepeatInterval = 0;

    diEffect.cAxes = 1;
    diEffect.rgdwAxes = ffbEffectInfo.AxisOffset;
    diEffect.rglDirection = ffbEffectInfo.Direction;
    diEffect.lpEnvelope = nullptr;
    diEffect.cbTypeSpecificParams = sizeof(DICONDITION);
    diEffect.lpvTypeSpecificParams = &ffbEffectInfo.DamperParams;
}

void WheelDirectInput::createCollisionEffect(GUID device, DIAxis axis, DWORD rawAxis) {
    ffbEffectInfo.AxisOffset[0] = rawAxis;
    ffbEffectInfo.Direction[0] = 0;

    auto& collisionParams = ffbEffectInfo.CollisionParams;
    collisionParams.dwMagnitude = 0;
    collisionParams.dwPeriod = static_cast<DWORD>(0.100 * DI_SECONDS);
    collisionParams.dwPhase = 0;
    collisionParams.lOffset = 0;

    auto& diEffect = ffbEffectInfo.CollisionEffect;
    ZeroMemory(&diEffect, sizeof(diEffect));
    diEffect.dwSize = sizeof(DIEFFECT);
    diEffect.rgdwAxes = ffbEffectInfo.AxisOffset;
    diEffect.rglDirection = ffbEffectInfo.Direction;
    diEffect.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    diEffect.dwSamplePeriod = 0;
    diEffect.dwGain = DI_FFNOMINALMAX;
    diEffect.dwTriggerButton = DIEB_NOTRIGGER;
    diEffect.dwTriggerRepeatInterval = 0;

    diEffect.cAxes = 1;
    diEffect.dwDuration = static_cast<ULONG>(200 * 1000);
    diEffect.lpEnvelope = nullptr;
    diEffect.cbTypeSpecificParams = ffbEffectInfo.CollisionEffect.cAxes * sizeof(DIPERIODIC);
    diEffect.lpvTypeSpecificParams = &ffbEffectInfo.CollisionParams;
}

/*
 * Deal with stl stuff in __try
 */
std::string currentEffectAttempt = "";
void logCreateEffectException(const DirectInputDeviceInfo& e) {
    logger.Write(FATAL, "[Wheel] CreateEffect (%s) caused an exception!", currentEffectAttempt.c_str());
    logger.Write(FATAL, "[Wheel]     GUID: %s", GUID2String(e.DeviceInstance.guidInstance).c_str());
}

/*
 * Deal with stl stuff in __try
 */
void logCreateEffectError(HRESULT hr, const char *which) {
    logger.Write(ERROR, "[Wheel] CreateEffect failed: [0x%08X] %s (%s)", hr, GetDIError(hr).c_str(), which);
}

bool WheelDirectInput::createEffects(GUID device, DIAxis ffAxis) {
    int createdEffects = 0;
    auto e = GetDeviceInfo(device);

    if (!e) {
        logger.Write(ERROR, "[Wheel] No force feedback device while creating effects");
        return false;
    }

    DWORD axisOffset;
    switch (ffAxis) {
        case lX : axisOffset = DIJOFS_X;  break;
        case lY : axisOffset = DIJOFS_Y;  break;
        case lZ : axisOffset = DIJOFS_Z;  break;
        case lRx: axisOffset = DIJOFS_RX; break;
        case lRy: axisOffset = DIJOFS_RY; break;
        case lRz: axisOffset = DIJOFS_RZ; break;
        default: {
            logger.Write(ERROR, "[Wheel] Invalix axis %d, bailing out", ffAxis);
            return false;
        }
    }

    createConstantForceEffect(device, ffAxis, axisOffset);
    logger.Write(DEBUG, "[Wheel] Created Constant Force Effect struct");

    createDamperEffect(device, ffAxis, axisOffset);
    logger.Write(DEBUG, "[Wheel] Created Damper Effect struct");

    createCollisionEffect(device, ffAxis, axisOffset);
    logger.Write(DEBUG, "[Wheel] Created Collision Effect struct");

    // Call to this crashes? (G920 + SHVDN)
    __try {
        currentEffectAttempt = "constant force";
        HRESULT hr = e->Device->CreateEffect(
            GUID_ConstantForce,
            &ffbEffectInfo.ConstantForceEffect,
            &ffbEffectInfo.ConstantForceEffectInterface,
            nullptr);

        if (FAILED(hr) || !ffbEffectInfo.ConstantForceEffectInterface) {
            logCreateEffectError(hr, "constant force");
        }
        else {
            createdEffects++;
            logger.Write(DEBUG, "[Wheel] Created Constant Force Effect on device");
        }

        currentEffectAttempt = "damper";
        hr = e->Device->CreateEffect(
            GUID_Friction,
            &ffbEffectInfo.DamperEffect,
            &ffbEffectInfo.DamperEffectInterface,
            nullptr);
        if (FAILED(hr) || !ffbEffectInfo.DamperEffectInterface) {
            // Fallback to GUID_Damper for wheels (DFGT, Thrustmaster, Moza, Simagic) that expose Damper instead of Friction
            hr = e->Device->CreateEffect(
                GUID_Damper,
                &ffbEffectInfo.DamperEffect,
                &ffbEffectInfo.DamperEffectInterface,
                nullptr);
        }
        if (FAILED(hr) || !ffbEffectInfo.DamperEffectInterface) {
            logCreateEffectError(hr, "damper");
        }
        else {
            createdEffects++;
            logger.Write(DEBUG, "[Wheel] Created Damper Effect on device");
        }
        
        currentEffectAttempt = "collision";
        hr = e->Device->CreateEffect(
            GUID_Square,
            &ffbEffectInfo.CollisionEffect,
            &ffbEffectInfo.CollisionEffectInterface,
            nullptr);
        if (FAILED(hr) || !ffbEffectInfo.CollisionEffectInterface) {
            // Fallback to GUID_Sine if Square periodic effect is unsupported on the wheel driver
            hr = e->Device->CreateEffect(
                GUID_Sine,
                &ffbEffectInfo.CollisionEffect,
                &ffbEffectInfo.CollisionEffectInterface,
                nullptr);
        }
        if (FAILED(hr) || !ffbEffectInfo.CollisionEffectInterface) {
            logCreateEffectError(hr, "collision");
        }
        else {
            createdEffects++;
            logger.Write(DEBUG, "[Wheel] Created Collision Effect on device");
        }

        currentEffectAttempt = "";
    }
    __except (filterException(GetExceptionCode(), GetExceptionInformation())) {
        logCreateEffectException(*e);
        currentEffectAttempt = "";
        return false;
    }

    return createdEffects != 0;
}

void WheelDirectInput::SetConstantForce(GUID device, DIAxis ffAxis, int force) {
    if (ffAxis >= UNKNOWN_AXIS)
        ffAxis = ffbAxis;
    if (ffAxis >= UNKNOWN_AXIS ||
        !ffbEffectInfo.ConstantForceEffectInterface)
        return;

    if (FreeformEngine::IsFfbInverted()) {
        force = -force;
    }
    force = std::clamp(force, -10000, 10000);

    if (mLut.size() == outputLutSize) {
        force = mLut[abs(force)] * sgn(force);
    }

    ffbEffectInfo.Direction[0] = 0;
    ffbEffectInfo.ConstantForceParams.lMagnitude = force;

    auto& effect = ffbEffectInfo.ConstantForceEffect;
    effect.dwSize = sizeof(DIEFFECT);
    effect.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    effect.cAxes = 1;
    effect.rgdwAxes = ffbEffectInfo.AxisOffset;
    effect.rglDirection = ffbEffectInfo.Direction;
    effect.lpEnvelope = nullptr;
    effect.cbTypeSpecificParams = sizeof(DICONSTANTFORCE);
    effect.lpvTypeSpecificParams = &ffbEffectInfo.ConstantForceParams;
    effect.dwStartDelay = 0;

    __try {
        ffbEffectInfo.ConstantForceEffectInterface->SetParameters(
            &ffbEffectInfo.ConstantForceEffect,
            DIEP_DIRECTION | DIEP_TYPESPECIFICPARAMS | DIEP_START);
    }
    __except (EXCEPTION_EXECUTE_HANDLER) {
    }
}

void WheelDirectInput::SetDamper(GUID device, DIAxis ffAxis, int force) {
    if (ffAxis >= UNKNOWN_AXIS)
        ffAxis = ffbAxis;
    if (ffAxis >= UNKNOWN_AXIS ||
        !ffbEffectInfo.DamperEffectInterface)
        return;

    ffbEffectInfo.Direction[0] = 0;
    ffbEffectInfo.DamperParams.lPositiveCoefficient = force;
    ffbEffectInfo.DamperParams.lNegativeCoefficient = force;

    auto& effect = ffbEffectInfo.DamperEffect;
    effect.dwSize = sizeof(DIEFFECT);
    effect.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    effect.cAxes = 1;
    effect.rgdwAxes = ffbEffectInfo.AxisOffset;
    effect.rglDirection = ffbEffectInfo.Direction;
    effect.lpEnvelope = nullptr;
    effect.cbTypeSpecificParams = sizeof(DICONDITION);
    effect.lpvTypeSpecificParams = &ffbEffectInfo.DamperParams;
    effect.dwStartDelay = 0;

    __try {
        ffbEffectInfo.DamperEffectInterface->SetParameters(
            &ffbEffectInfo.DamperEffect,
            DIEP_DIRECTION | DIEP_TYPESPECIFICPARAMS | DIEP_START);
    }
    __except (EXCEPTION_EXECUTE_HANDLER) {
    }
}

void WheelDirectInput::SetCollision(GUID device, DIAxis ffAxis, int force) {
    if (ffAxis >= UNKNOWN_AXIS)
        ffAxis = ffbAxis;
    if (ffAxis >= UNKNOWN_AXIS ||
        !ffbEffectInfo.CollisionEffectInterface)
        return;

    ffbEffectInfo.Direction[0] = 0;
    ffbEffectInfo.CollisionParams.dwMagnitude = force;

    auto& effect = ffbEffectInfo.CollisionEffect;
    effect.dwSize = sizeof(DIEFFECT);
    effect.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    effect.cAxes = 1;
    effect.rgdwAxes = ffbEffectInfo.AxisOffset;
    effect.rglDirection = ffbEffectInfo.Direction;
    effect.lpEnvelope = nullptr;
    effect.cbTypeSpecificParams = sizeof(DIPERIODIC);
    effect.lpvTypeSpecificParams = &ffbEffectInfo.CollisionParams;
    effect.dwStartDelay = 0;

    __try {
        ffbEffectInfo.CollisionEffectInterface->SetParameters(
            &ffbEffectInfo.CollisionEffect,
            DIEP_DIRECTION | DIEP_TYPESPECIFICPARAMS | DIEP_START);
    }
    __except (EXCEPTION_EXECUTE_HANDLER) {
    }
}

WheelDirectInput::DIAxis WheelDirectInput::StringToAxis(std::string &axisString) {
    for (int i = 0; i < SIZEOF_DIAxis; i++) {
        if (axisString == DIAxisHelper[i]) {
            return static_cast<DIAxis>(i);
        }
    }
    return UNKNOWN_AXIS;
}

// -1 means device not accessible
int WheelDirectInput::GetAxisValue(DIAxis axis, GUID device) {
    if (!IsConnected(device)) {
        return -1;
    }
    auto e = GetDeviceInfo(device);
    if (!e)
        return -1;
    switch (axis) {
        case lX: return  e->Joystate.lX;
        case lY: return  e->Joystate.lY;
        case lZ: return  e->Joystate.lZ;
        case lRx: return e->Joystate.lRx;
        case lRy: return e->Joystate.lRy;
        case lRz: return e->Joystate.lRz;
        case rglSlider0: return e->Joystate.rglSlider[0];
        case rglSlider1: return e->Joystate.rglSlider[1];
        default: return 0;
    }
}

bool WheelDirectInput::initDirectInput() {
    if (isDirectInputInitialized()) {
        logger.Write(DEBUG, "[Wheel] DirectInput interface already exists");
        return true;
    }
    
    // Create HWND for SetCooperativeMode for force feedback
    g_windowHandle = CreateWindowA("STATIC", "FFB Window", 0, 0, 0, 0, 0, NULL, NULL, NULL, NULL);

    HRESULT result = DirectInput8Create(GetModuleHandle(nullptr), DIRECTINPUT_VERSION,
        IID_IDirectInput8, reinterpret_cast<void**>(&mDirectInput), nullptr);

    if (FAILED(result)) {
        logger.Write(ERROR, "[Wheel] Failed setting up DirectInput interface");
        return false;
    }

    return true;
}

bool WheelDirectInput::isDirectInputInitialized() {
    return mDirectInput != nullptr;
}

bool WheelDirectInput::enumerateDevices() {
    if (!isDirectInputInitialized()) {
        logger.Write(DEBUG, "[Wheel] DirectInput interface not ready for enumeration");
        return false;
    }
    const DWORD devType = DI8DEVCLASS_GAMECTRL;
    const DWORD flags = DIEDFL_ATTACHEDONLY;

    mDirectInputDeviceInstancesNew.clear();
    HRESULT result = mDirectInput->EnumDevices(devType, enumerateDevicesCallbackS,
        this, flags);

    if (FAILED(result)) {
        logger.Write(ERROR, "[Wheel] Failed to enumerate devices");
        return false;
    }

#if __cplusplus > 201703L
    std::erase_if(mDirectInputDeviceInstances, [&](const auto& instanceOld) {
        auto it = std::find_if(mDirectInputDeviceInstancesNew.begin(), mDirectInputDeviceInstancesNew.end(), [&](const auto& instanceNew) {
            return instanceNew.first == instanceOld.first;
            });

        if (it == mDirectInputDeviceInstancesNew.end()) {
            // TODO: De-init and release associated FFB?
            logger.Write(DEBUG, "[Wheel] Removing stale device with GUID %s",
                GUID2String(instanceOld.first).c_str());
        }

        return it == mDirectInputDeviceInstancesNew.end();
        });
#else
    auto pred = [&](const auto& instanceOld) {
            auto it = std::find_if(mDirectInputDeviceInstancesNew.begin(), mDirectInputDeviceInstancesNew.end(), [&](const auto& instanceNew) 
            { return instanceNew.first == instanceOld.first; });

            if (it == mDirectInputDeviceInstancesNew.end()) {
                // TODO: De-init and release associated FFB?
                logger.Write(DEBUG, "[Wheel] Removing stale device with GUID %s", GUID2String(instanceOld.first).c_str());
            }

            return it == mDirectInputDeviceInstancesNew.end();
        };

    for (auto i = mDirectInputDeviceInstances.begin(), last = mDirectInputDeviceInstances.end(); i != last;) {
        if (pred(*i)) {
            i = mDirectInputDeviceInstances.erase(i);
        } else {
            ++i;
        }
    }
#endif

    for (auto& instanceNew : mDirectInputDeviceInstancesNew) {
        auto existingInstanceIt = std::find_if(mDirectInputDeviceInstances.begin(), mDirectInputDeviceInstances.end(),
            [&](const auto& instanceOld) {
                return instanceNew.first == instanceOld.first;
            });

        if (existingInstanceIt == mDirectInputDeviceInstances.end()) {
            auto hr = mDirectInput->CreateDevice(
                instanceNew.first,
                reinterpret_cast<LPDIRECTINPUTDEVICE*>(&instanceNew.second.Device),
                nullptr);

            if (FAILED(hr)) {
                logger.Write(ERROR, "[Wheel] Failed to create device with GUID %s",
                    GUID2String(instanceNew.first).c_str());
                continue;
            }

            hr = instanceNew.second.Device->SetDataFormat(&c_dfDIJoystick2);

            if (FAILED(hr)) {
                logger.Write(ERROR, "[Wheel] Failed to set data format for device with GUID %s",
                    GUID2String(instanceNew.first).c_str());
                SAFE_RELEASE(instanceNew.second.Device);
                continue;
            }

            hr = instanceNew.second.Device->SetCooperativeLevel(g_windowHandle, DISCL_EXCLUSIVE | DISCL_BACKGROUND);
            if (FAILED(hr)) {
                HWND gtaWnd = FindWindowA("grcWindow", nullptr);
                if (gtaWnd && IsWindow(gtaWnd)) {
                    logger.Write(WARN, "[Wheel] SetCooperativeLevel(EXCLUSIVE|BACKGROUND) failed (0x%X), retrying EXCLUSIVE|FOREGROUND on grcWindow=%p",
                        hr, gtaWnd);
                    hr = instanceNew.second.Device->SetCooperativeLevel(gtaWnd, DISCL_EXCLUSIVE | DISCL_FOREGROUND);
                }
            }
            if (FAILED(hr)) {
                logger.Write(WARN, "[Wheel] Exclusive SetCooperativeLevel failed (0x%X), falling back to NONEXCLUSIVE|BACKGROUND",
                    hr);
                hr = instanceNew.second.Device->SetCooperativeLevel(g_windowHandle, DISCL_NONEXCLUSIVE | DISCL_BACKGROUND);
            }
            if (FAILED(hr)) {
                logger.Write(ERROR, "[Wheel] SetCooperativeLevel failed for device %s (HRESULT=%s, ERRCODE=0x%X, HWND=%p); skipping device",
                    GUID2String(instanceNew.first).c_str(), GetDIError(hr).c_str(), hr, g_windowHandle);
                SAFE_RELEASE(instanceNew.second.Device);
                continue;
            }

            mDirectInputDeviceInstances.emplace(instanceNew);
            logger.Write(DEBUG, "[Wheel] Added new device with GUID %s",
                GUID2String(instanceNew.first).c_str());
        }
    }

    return true;
}

BOOL WheelDirectInput::enumerateDevicesCallbackS(const DIDEVICEINSTANCE* instance, VOID* context) {
    return reinterpret_cast<WheelDirectInput*>(context)->enumerateDevicesCallback(instance, context);
}

BOOL WheelDirectInput::enumerateDevicesCallback(const DIDEVICEINSTANCE* instance, VOID* context) {
    DirectInputDeviceInfo deviceInfo{};
    deviceInfo.DeviceInstance = *instance;
    deviceInfo.DeviceCapabilities.dwSize = sizeof(deviceInfo.DeviceCapabilities);
    mDirectInputDeviceInstancesNew.emplace(instance->guidInstance, deviceInfo);
    return DIENUM_CONTINUE;
}

void WheelDirectInput::updateAxisSpeed() {
    for (auto& [guid, device] : mDirectInputDeviceInstances) {
        for (int i = 0; i < SIZEOF_DIAxis; i++) {
            DIAxis axis = static_cast<DIAxis>(i);

            auto time = std::chrono::steady_clock::now().time_since_epoch().count(); // 1ns
            auto position = GetAxisValue(axis, guid);
            auto result = (position - prevPosition[guid][i]) / ((time - prevTime[guid][i]) / 1e9f);

            prevTime[guid][i] = time;
            prevPosition[guid][i] = position;

            samples[guid][i][averageIndex[guid][i]] = result;
            averageIndex[guid][i] = (averageIndex[guid][i] + 1) % (AVGSAMPLES - 1);
        }
    }
}

// Returns in units/s
float WheelDirectInput::GetAxisSpeed(DIAxis axis, GUID device) {
    auto sum = 0.0f;
    for (auto i = 0; i < AVGSAMPLES; i++) {
        sum += samples[device][axis][i];
    }
    return sum / AVGSAMPLES;
}

CONST DWORD ESCAPE_COMMAND_LEDS = 0;
CONST DWORD LEDS_VERSION_NUMBER = 0x00000001;

struct LedsRpmData {
    FLOAT currentRPM;
    FLOAT rpmFirstLedTurnsOn;
    FLOAT rpmRedLine;
};

struct WheelData {
    DWORD size;
    DWORD versionNbr;
    LedsRpmData rpmData;
};

void WheelDirectInput::PlayLedsDInput(GUID guid, float currentRPM, float rpmFirstLedTurnsOn, float rpmRedLine) {
    auto e = GetDeviceInfo(guid);
    if (!e && ffbDevice != GUID_NULL)
        e = GetDeviceInfo(ffbDevice);

    if (!e)
        return;
    
    WheelData wheelData_{};
    ZeroMemory(&wheelData_, sizeof(wheelData_));

    float rpm = std::clamp(currentRPM, rpmFirstLedTurnsOn, 1.0f);

    wheelData_.size = sizeof(WheelData);
    wheelData_.versionNbr = LEDS_VERSION_NUMBER;
    wheelData_.rpmData.currentRPM = rpm;
    wheelData_.rpmData.rpmFirstLedTurnsOn = rpmFirstLedTurnsOn;
    wheelData_.rpmData.rpmRedLine = rpmRedLine;

    DIEFFESCAPE data_;
    ZeroMemory(&data_, sizeof(data_));

    data_.dwSize = sizeof(DIEFFESCAPE);
    data_.dwCommand = ESCAPE_COMMAND_LEDS;
    data_.lpvInBuffer = &wheelData_;
    data_.cbInBuffer = sizeof(wheelData_);

    e->Device->Escape(&data_);
}

int WheelDirectInput::povDirectionToIndex(int povDirection) {
    switch (povDirection) {
        case N:		return 0;
        case NE:	return 1;
        case E:		return 2;
        case SE:	return 3;
        case S:		return 4;
        case SW:	return 5;
        case W:		return 6;
        case NW:	return 7;
        default:
            return -1;
    }
}

bool operator < (const GUID &guid1, const GUID &guid2) {
    if (guid1.Data1 != guid2.Data1) {
        return guid1.Data1 < guid2.Data1;
    }
    if (guid1.Data2 != guid2.Data2) {
        return guid1.Data2 < guid2.Data2;
    }
    if (guid1.Data3 != guid2.Data3) {
        return guid1.Data3 < guid2.Data3;
    }
    for (int i = 0; i<8; i++) {
        if (guid1.Data4[i] != guid2.Data4[i]) {
            return guid1.Data4[i] < guid2.Data4[i];
        }
    }
    return false;
}

bool isSupportedDrivingDevice(DWORD dwDevType) {
    switch (GET_DIDEVICE_TYPE(dwDevType)) {
        case DI8DEVTYPE_DRIVING: // Wheels
        case DI8DEVTYPE_SUPPLEMENTAL: // Pedal sets, shifters, etc
        case DI8DEVTYPE_FLIGHT: // Yay HOTAS
            return true;
        default:
            return false;
    }
}
