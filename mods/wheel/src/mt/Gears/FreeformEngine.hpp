#pragma once

#include <cstdint>
#include <string>

namespace FreeformEngine {

// Per-category Force Feedback tuning (automatically inherits Car settings for Flying/Sub cars in Ground mode)
struct FreeformFfbProfile {
    bool  enabled   = true;
    float intensity = 1.0f;
    float grip      = 1.0f;
    float skid      = 1.0f;
    float idle      = 1.0f;
    float rev       = 1.0f;
    float shiftKick = 1.0f;
    float detail    = 1.0f;
    float crash     = 1.0f;
    float damper    = 1.0f;
};

bool Init();
void Shutdown();

// True once GTAV_Peripherals.ini has been loaded (or built-in wheel defaults activated).
bool IsActive();

// True if FreeformEngine currently has any connected/valid DirectInput controller.
bool HasConnectedWheel();

// Runs once per ScriptHookV tick right after g_controls.UpdateValues(...)
void Tick();

// Applies freeform road/water axis & FFB-driving inputs to g_controls after g_controls.UpdateValues(...)
void SyncToCarControls();

// Allows CarControls::ButtonIn / JustPressed / Released / Held to read GTAV_Peripherals.ini bindings seamlessly
bool QueryWheelControl(int wheelControlType, bool& outDown, bool& outJustPressed, bool& outReleased);
bool QueryWheelControlHeld(int wheelControlType, int delayMs, bool& outHeld);

// Emits a toast notification onto the Dual-Backend Center-Vision HUD (Flat-Screen + GTAVXR OpenXR)
void NotifyFeature(const char* title, const char* value, uint32_t accentRgb = 0x38BDF8);

// True if freeform steering / pedals are driving Road or Water directly this frame
bool ShouldSkipLegacyWheelInput();

// True if player is in a vehicle whose category has GTA Peripherals disabled (full native handoff, zero FFB)
bool IsActiveCategoryDisabled();

// True if player is in an enabled vehicle with BlockOtherControllers ON (prevents VR/Xbox from stealing PrevInput)
bool IsBlockingOtherControllers();

// Exposes active hardware wheel lock and per-vehicle full-lock angle (degrees) for WheelInput steering & soft lock
bool GetActiveSteerLock(float& outHwMaxDeg, float& outVehLockDeg);

// Per-vehicle 3-way Drive Mode (0=Arcade, 1=Automatic, 2=Manual, or -1 if inactive/non-road)
int GetActiveDriveMode();

// True once when a FlyingHybrid transitions Air -> Ground so transmission drops into Drive
bool ConsumeForceDriveOnLand();

// Returns the active per-category Force Feedback profile (with Car-mode inheritance for Flying/Sub hybrids)
bool GetActiveFfbProfile(FreeformFfbProfile& out);

// Exposes user-configured or auto-detected FFB target wheel & polarity from GTAV_Peripherals.ini
bool GetPreferredFfbTarget(std::string& outGuid, std::string& outName, std::string& outAxis, bool& outInvert);
bool IsFfbInverted();

}  // namespace FreeformEngine
