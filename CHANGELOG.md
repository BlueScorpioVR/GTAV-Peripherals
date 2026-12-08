# Changelog

All notable changes to **GTAV Peripherals** are documented in this file.

## [1.0.0] - 2026-12-08

### Added
- **Unified Freeform DirectInput Engine (`GTAV_Peripherals.asi` + `FreeformCore.h`)** supporting up to 16 simultaneous controllers (`D0..D15`), multi-axis and multi-button bindings per action, POV hats, and multi-button chords.
- **8 Vehicle Categories** with independent per-category **Enable/Disable** and **Block VR/Xbox Controllers** toggles:
  - Cars & Trucks, Motorcycles & Quads, Bicycles & BMX, Planes & Jets, Helicopters & Blimps, Flying Cars & Bikes, Boats & Jet Skis, Submarines & Sub-Cars.
- **Standalone WPF Configuration & Live Visualizer App (`GTAV_Peripherals_Setup.exe`)**:
  - Live per-vehicle graphical visualizers (including live visual transformation for Flying Cars and Sub-Cars, reusing the Car visual in ground mode).
  - Guided Setup Wizard, preset Export/Import, Reset to Defaults, Raw INI Editor, and in-app Special Vehicles Reference Sheet.
  - One-click **Package & Deploy ZIP** (defaults to Desktop with popup + Open File Location) and direct GTA V folder installation.
- **Force Feedback Suite**:
  - Physical soft-lock endstop resistance for reduced steering angles (e.g. 180° bikes/bicycles, 360° boats, 720° cars).
  - Automatic wheel recentering on vehicle entry.
  - Underwater breach & collision-only FFB for submarines/sub-cars; Jet aerodynamic FFB for flying cars.
- **GTAVXR OpenXR API Layer (`gtavxr_wheel_recenter.dll`)**:
  - Thread-safe (`ID3D10Multithread`), non-blocking head-locked VR HUD quad for Hold-to-Exit progress and vehicle-capability-aware feature toasts.
  - Native VR view recenter (`R3+L3`) and 1st↔3rd person camera toggle (`Wheel Xbox` / `D1:11`).
- **Special Vehicle Support**:
  - Deluxo native flight transformation (`SET_SPECIAL_FLIGHT_MODE_TARGET_RATIO`), Stromberg/Toreador native submarine transformation, Toreador underwater boost, Forklift/Bulldozer/Tow Truck full-range hydraulic arms, BMX 2-pedal pump cadence + bunny hop, and toggleable turn signals.
