# Third-Party Notices & Attributions

`GTAV-Peripherals` builds on top of and integrates with several open-source projects and SDKs. All third-party components retain their original licenses and copyrights.

## Manual Transmission (`Gears.asi`)
- **Author:** ikt / E66666666 and contributors
- **Repository:** https://github.com/E66666666/GTAVManualTransmission
- **License:** MIT License (with subcomponent notices preserved under `mods/wheel/src/mt/Licenses/`)
- **Usage:** Provides the core GTA V ScriptHookV wheel steering, manual/automatic transmission, and DirectInput Force Feedback foundation inside `mods/wheel/src/mt/Gears/`. `GTAV_Peripherals.asi` extends this foundation with `FreeformEngine`, multi-vehicle physics/FFB extensions, HOTAS/flight/submarine/bicycle support, VR controller isolation, and the OpenXR HUD IPC bridge.

## ScriptHookV SDK
- **Author:** Alexander Blade
- **Website:** http://www.dev-c.com/gtav/scripthookv/
- **Location:** `mods/wheel/src/mt/thirdparty/ScriptHookV_SDK/`
- **Usage:** Native GTA V scripting ABI headers (`natives.h`, `enums.h`, `main.h`) and import library (`ScriptHookV.lib`).

## Bundled C++ Libraries (`mods/wheel/src/mt/thirdparty/`)
- **fmt** (`mods/wheel/src/mt/thirdparty/fmt/LICENSE.rst`) — MIT License
- **yaml-cpp** (`mods/wheel/src/mt/thirdparty/yaml-cpp/LICENSE`) — MIT License
- **MiniPID** (`mods/wheel/src/mt/thirdparty/MiniPID/LICENSE.txt`) — MIT License
- **GTAVMenuBase** (`mods/wheel/src/mt/thirdparty/GTAVMenuBase/LICENSE`) — MIT License
- **libcurl** (`mods/wheel/src/mt/thirdparty/curl/`) — curl License
- **DirectX SDK (June 2010)** (`mods/wheel/src/mt/thirdparty/DirectX_SDK_June2010/`) — Microsoft DirectX SDK headers/import libraries for DirectInput8

## OpenXR & GTAVXR Integration
- **OpenXR 1.0 API Layer (`mods/openxr_recenter/src/gtavxr_wheel_recenter.cpp`)** uses minimal self-contained OpenXR 1.0 ABI declarations (Khronos OpenXR specification, Apache-2.0) and bridges recenter, camera view toggle, and head-locked HUD quad rendering for **GTAVXR**.
