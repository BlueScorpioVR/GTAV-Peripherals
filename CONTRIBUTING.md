# Contributing to GTAV Peripherals

Contributions, bug fixes, DLC vehicle additions, and hardware presets are very welcome!

## Development Setup

1. Install **Visual Studio 2022** (Desktop development with C++ workload, MSVC v143, Windows 10/11 SDK).
2. Install the **.NET 9 SDK**.
3. Clone the repository and run the full build to verify your environment:
   ```bat
   git clone https://github.com/japressley8/GTAV-Peripherals.git
   cd GTAV-Peripherals
   build_all.bat
   ```
   A clean build ends with `=== ALL BUILDS + SINGLE-FILE EXE OK ===` and produces `dist\GTAV_Peripherals_Setup.exe`.

## Code Guidelines

- **Keep `FreeformCore.h` and `PeripheralsConfig.cs` in sync:** Any INI key, enum index, or default value changed in C++ must match the C# serializer so the Manager visualizers stay 1:1 with in-game behavior.
- **Avoid Windows macro collisions in C++:** Always parenthesize `(std::min)` / `(std::max)` in headers/files that include `<windows.h>`.
- **Keep `xrEndFrame` non-blocking:** Never allocate GDI objects or block with `XR_INFINITE_DURATION` inside `Layer_xrEndFrame` in `mods/openxr_recenter/src/gtavxr_wheel_recenter.cpp`.
- **Keep personal paths & build outputs out of git:** Do not commit `dist/`, `bin/`, `obj/`, `config/app_settings.json`, or `.asi`/`.dll`/`.exe` outputs.

## Submitting a Pull Request

1. Create a feature branch from `main`.
2. Run `build_all.bat` and verify `0 Warning(s)` and `0 Error(s)` on `GTAVPeripheralsManager` and clean C++ compilation across all native targets.
3. Test your change in GTA V (mention whether tested in VR/GTAVXR, Flat-Screen, or both).
4. Open a PR with a clear description of the change and hardware used.
