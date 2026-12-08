#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#define DIRECTINPUT_VERSION 0x0800
#include <Windows.h>
#include <dinput.h>
#include <cwchar>
#include <vector>

#pragma comment(lib, "dinput8.lib")
#pragma comment(lib, "dxguid.lib")
#pragma comment(lib, "user32.lib")

namespace {

struct EnumCtx {
    LPDIRECTINPUT8 di = nullptr;
    HWND hwnd = nullptr;
};

void StopDeviceFFB(LPDIRECTINPUTDEVICE8 dev) {
    if (!dev) return;
    dev->Acquire();
    dev->SendForceFeedbackCommand(DISFFC_STOPALL);
    dev->SendForceFeedbackCommand(DISFFC_RESET);
    dev->SendForceFeedbackCommand(DISFFC_SETACTUATORSOFF);
    Sleep(30);
    dev->SendForceFeedbackCommand(DISFFC_SETACTUATORSON);
    dev->SendForceFeedbackCommand(DISFFC_STOPALL);
    dev->Unacquire();
}

BOOL CALLBACK EnumFFBDevicesCb(const DIDEVICEINSTANCEW* inst, VOID* rawCtx) {
    auto* ctx = static_cast<EnumCtx*>(rawCtx);
    if (!ctx || !ctx->di || !inst) return DIENUM_CONTINUE;

    LPDIRECTINPUTDEVICE8W dev = nullptr;
    if (FAILED(ctx->di->CreateDevice(inst->guidInstance, &dev, nullptr)) || !dev) {
        return DIENUM_CONTINUE;
    }

    dev->SetDataFormat(&c_dfDIJoystick2);
    HRESULT hr = dev->SetCooperativeLevel(ctx->hwnd, DISCL_BACKGROUND | DISCL_EXCLUSIVE);
    if (FAILED(hr)) {
        dev->SetCooperativeLevel(ctx->hwnd, DISCL_BACKGROUND | DISCL_NONEXCLUSIVE);
    }

    StopDeviceFFB(dev);
    dev->Release();
    return DIENUM_CONTINUE;
}

void ResetAllWheels() {
    WNDCLASSW wc{};
    wc.lpfnWndProc = DefWindowProcW;
    wc.hInstance = GetModuleHandleW(nullptr);
    wc.lpszClassName = L"StopWheelFFBWnd";
    RegisterClassW(&wc);

    HWND hwnd = CreateWindowExW(
        0, wc.lpszClassName, L"StopWheelFFB", 0,
        0, 0, 0, 0, HWND_MESSAGE, nullptr, wc.hInstance, nullptr);
    if (!hwnd) {
        hwnd = GetDesktopWindow();
    }

    LPDIRECTINPUT8W di = nullptr;
    if (SUCCEEDED(DirectInput8Create(wc.hInstance, DIRECTINPUT_VERSION, IID_IDirectInput8W,
                                     reinterpret_cast<void**>(&di), nullptr)) && di) {
        EnumCtx ctx{ di, hwnd };
        di->EnumDevices(DI8DEVCLASS_GAMECTRL, EnumFFBDevicesCb, &ctx,
                        DIEDFL_ATTACHEDONLY | DIEDFL_FORCEFEEDBACK);
        di->Release();
    }

    if (hwnd && hwnd != GetDesktopWindow()) {
        DestroyWindow(hwnd);
    }
}

} // namespace

int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR cmdLine, int) {
    if (cmdLine && cmdLine[0] != L'\0') {
        const DWORD pid = static_cast<DWORD>(std::wcstoul(cmdLine, nullptr, 10));
        if (pid != 0) {
            HANDLE proc = OpenProcess(SYNCHRONIZE, FALSE, pid);
            if (proc) {
                WaitForSingleObject(proc, INFINITE);
                CloseHandle(proc);
                // Give Windows/G HUB a brief moment to release the closed game's exclusive DI handle.
                Sleep(200);
            }
        }
    }

    ResetAllWheels();
    return 0;
}
