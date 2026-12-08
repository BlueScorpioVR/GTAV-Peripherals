# Architecture Guide

This document explains how `GTAV-Peripherals` is structured so future modders can understand, debug, and extend every subsystem quickly.

---

## High-Level Data Flow

```mermaid
flowchart LR
    HW["DirectInput Devices<br/>(Wheel, Pedals, HOTAS, D0..D15)"] --> Core["FreeformCore.h<br/>(Shared Header-Only Evaluator)"]

    Core --> ASI["GTAV_Peripherals.asi<br/>(ScriptHookV + Manual Transmission)"]
    Core --> Bridge["PeripheralsDI.dll<br/>(P/Invoke Bridge)"]

    Bridge --> WPF["GTAVPeripheralsManager<br/>(WPF .NET 9 Setup & Visualizers)"]
    WPF -->|Saves INI| INI["GTAV_Peripherals.ini"]
    INI -->|Hot-Reloads every 2s| ASI

    ASI -->|Shared Memory IPC<br/>Local\GTAV_Peripherals_Hud| OXR["gtavxr_wheel_recenter.dll<br/>(OpenXR API Layer)"]
    ASI -->|Named Win32 Events<br/>Recenter / CameraToggle| OXR
    OXR -->|D3D11 Quad + Action Injection| VR["GTAVXR / OpenXR Runtime"]
    ASI -->|Controls + FFB| GTAV["GTA V Engine"]
```

### Why `FreeformCore.h` Is Shared
Both the in-game mod (`GTAV_Peripherals.asi`) and the desktop Manager app (`PeripheralsDI.dll` via P/Invoke) compile against the **exact same header** (`mods/peripherals_core/FreeformCore.h`). Any curve, deadzone, steering-lock scaling, bicycle cadence pump, or chord evaluation you see in the Manager visualizers is mathematically identical to what runs inside GTA V.

---

## Repository Map

```text
GTAV-Peripherals/
├── build_all.bat                          # Master 5-step build script
├── publish_single_exe.bat                 # Publishes dist\GTAV_Peripherals_Setup.exe
├── config/                                # Default ManualTransmission INI templates
├── mods/
│   ├── peripherals_core/
│   │   └── FreeformCore.h                 # Shared DirectInput8 + INI + evaluator + HUD IPC struct
│   ├── hotas/
│   │   └── src/
│   │       ├── PeripheralsDI.cpp          # C-ABI DLL exposing FreeformCore.h to WPF
│   │       └── InputTester.cpp            # Standalone console DirectInput diagnostic tool
│   ├── openxr_recenter/
│   │   ├── src/gtavxr_wheel_recenter.cpp  # OpenXR 1.0 API layer (VR HUD quad + R3+L3 recenter + R3x2 cam)
│   │   └── gtavxr_wheel_recenter.json     # Implicit OpenXR API layer manifest
│   └── wheel/
│       ├── assets/ManualTransmission/     # HUD textures & wheel config assets
│       └── src/mt/Gears/                  # Extended Manual Transmission (Gears.asi)
│           ├── FreeformEngine.hpp         # Public interface called by script.cpp / WheelInput.cpp
│           ├── FreeformEngine.cpp         # Polling thread, Pause Menu, Hold-to-Exit, Controller Isolation, Control Injection
│           ├── FreeformVehicleCapabilities.hpp  # Vehicle classification & per-model capability tables
│           ├── FreeformHud.hpp            # Dual-backend HUD (OpenXR IPC + Scaleform/THEFEED)
│           ├── WheelInput.cpp             # FFB (Ground, Bicycle, Water/Sub breach, Jet/Heli, Soft-Lock, Entry Recenter)
│           └── script.cpp                 # Main ScriptHookV tick loop & input-device arbitration
└── app/GTAVPeripheralsManager/            # WPF .NET 9 Configuration & Live Visualizer App
    ├── MainWindow.xaml(.cs)               # Main window lifecycle, config load/save, presets, capture, HUD preview
    ├── MainWindow.Devices.cs              # 60 Hz DirectInput polling, device cards, D0..D15 slots, event log
    ├── MainWindow.Deploy.cs               # ZIP packager, direct GTA V installer, OpenXR registration, build runners
    ├── VehicleTabControl.xaml(.cs)        # Reusable per-vehicle bindings, curves, drive mode, & enable/isolation toggles
    ├── VehicleVisualizersControl.xaml(.cs)# Live Car, Plane, and Helicopter graphical visualizers
    ├── NicheVehicleVisualizerControl.*    # Live Bike, Bicycle, Boat, Flying Hybrid, and Submarine visualizers
    ├── VehicleReferenceControl.xaml(.cs)  # In-app Special Vehicles Reference Sheet
    ├── GuidedSetupWindow.xaml(.cs)        # Step-by-step hardware binding wizard
    ├── Models/PeripheralsConfig.cs        # C# data model & INI serializer matching FreeformCore.h
    └── Services/DeployService.cs          # Packaging, embedded asset extraction, & OpenXR registry installer
```

---

## Common Modder Recipes

### 1. Adding a New DLC Vehicle to a Capability Check (e.g. VTOL, Boost, Stealth)
1. Open `mods/wheel/src/mt/Gears/FreeformVehicleCapabilities.hpp`.
2. Add the GTA V spawn name (lowercase) to the relevant `kNames[]` array (e.g. `HasVtolCapability`, `HasRocketBoostCapability`, `HasStealthCapability`).
3. If it is a new transforming vehicle (like a flying car or amphibious sub-car), also add it to `DetectVehicleKind()` and `IsHoverFlightVehicle()` / `IsAmphibiousSubCar()`.
4. Optionally add it to the in-app reference sheet in `app/GTAVPeripheralsManager/VehicleReferenceControl.xaml.cs`.

### 2. Adding a New Bindable Action
1. Add the enum value to `enum ActionId` and its INI key string to `kActionNames[]` in `mods/peripherals_core/FreeformCore.h`.
2. Add the matching entry to `PeripheralsConfig.AllActions` (and default binding in `ResetToDefaults()`) in `app/GTAVPeripheralsManager/Models/PeripheralsConfig.cs`.
3. Handle `g_actJust[gp::A_YourAction]` / `g_actDown[gp::A_YourAction]` in `FreeformEngine.cpp` (`Tick()`).
4. Rebuild with `build_all.bat`.

### 3. Adding a New Per-Vehicle INI Setting
1. Add the field to `struct VehicleProfileCfg` and parse it in `LoadConfigFromIni()` in `mods/peripherals_core/FreeformCore.h`.
2. Add the matching observable property + Load/Save/Reset logic to `VehicleProfileModel` in `app/GTAVPeripheralsManager/Models/PeripheralsConfig.cs`.
3. Bind a UI control to it in `app/GTAVPeripheralsManager/VehicleTabControl.xaml`.
4. Read the field in `FreeformEngine::SyncToCarControls()` and act on it in `FreeformEngine::Tick()` or `WheelInput.cpp`.

### 4. Debugging the OpenXR VR Layer
- The layer writes diagnostic logs to `%LocalAppData%\GTAVXR\wheel_recenter_layer.log`.
- Implicit registration lives under `HKCU\SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit` pointing to `%LocalAppData%\GTAV_Peripherals\OpenXR\gtavxr_wheel_recenter.json`.
- Always protect D3D11 immediate-context calls with `ID3D10Multithread::Enter()/Leave()` and use `timeout = 0` on `xrWaitSwapchainImage` so GTAVXR's alternate-eye rendering never stalls.
