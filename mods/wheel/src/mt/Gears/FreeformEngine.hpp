#pragma once

#include <cstdint>

namespace FreeformEngine {

bool Init();
void Shutdown();

// True once GTAV_Peripherals.ini has been loaded and the freeform engine owns peripheral input.
bool IsActive();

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

}  // namespace FreeformEngine
