using System;
using System.Collections.Generic;
using System.Linq;

namespace GTAVPeripheralsManager.Models;

/// <summary>
/// Shared live snapshot + simulated toggle/pulse states for all vehicle visualizers
/// (Car, Plane, and Helicopter), updated every tick from MainWindow.
/// </summary>
public sealed class VehicleVisualizerState
{
    private static readonly string[] PlaneWeapons = { "MG", "MISSILE", "BOMB", "CANNON" };
    private static readonly string[] HeliWeapons = { "MINIGUN", "ROCKET", "HOMING", "CANNON" };

    private readonly Dictionary<string, bool> _prevWheelDown = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _prevHotasDown = new(StringComparer.OrdinalIgnoreCase);

    // Animation clock
    public long NowMs { get; private set; }
    public bool Blink2Hz => ((NowMs / 260) & 1) == 0;
    public bool SirenRedPhase => ((NowMs / 130) & 1) == 0;
    public bool MuzzleFlashFrame => ((NowMs / 55) & 1) == 0;

    // Car analogs & effective outputs
    public float CarSteer { get; private set; } = 0.5f;
    public float CarThrottle { get; private set; }
    public float CarBrake { get; private set; }
    public float CarClutch { get; private set; }
    public float CarHandbrake { get; private set; }
    public float SteerAngleCar { get; private set; } = 720f;
    public float SteerAngleBike { get; private set; } = 180f;
    public float SteerAngleBoat { get; private set; } = 360f;
    public float CarThrottleEffective { get; private set; }
    public float CarBrakeEffective { get; private set; }
    public float CarHandbrakeEffective { get; private set; }
    public float CarDriveThrust { get; private set; }
    public float CarReverseThrust { get; private set; }
    public bool CarInReverse { get; private set; }
    public bool CarBrakingToReverse { get; private set; }

    // Car momentary actions
    public bool CarFire { get; private set; }
    public bool CarAim { get; private set; }
    public bool CarHorn { get; private set; }
    public bool CarBoost { get; private set; }
    public bool CarSpecial { get; private set; }
    public bool CarDuck { get; private set; }
    public bool CarLookLeft { get; private set; }
    public bool CarLookRight { get; private set; }
    public bool CarLookBack { get; private set; }
    public bool CarMeleeLeft { get; private set; }
    public bool CarMeleeRight { get; private set; }
    public bool CarPitchUp { get; private set; }
    public bool CarPitchDown { get; private set; }
    public bool CarSubAscend { get; private set; }
    public bool CarSubDescend { get; private set; }
    public bool CarHighBeamFlash { get; private set; }
    public bool CarExitHold { get; private set; }
    public double CarExitProgress { get; private set; }

    // Car simulated toggles
    public bool CarRoofOpen { get; private set; }
    public int CarHeadlightMode { get; private set; } // 0 = Off, 1 = Low, 2 = High
    public bool CarSirenOn { get; private set; }
    public bool CarLeftIndOn { get; private set; }
    public bool CarRightIndOn { get; private set; }
    public bool CarHazardOn { get; private set; }
    public bool CarHoverTransform { get; private set; }
    public bool CarHydraulicsOn { get; private set; }
    public bool CarParachuteOpen { get; private set; }
    public bool CarEngineOn { get; private set; } = true;
    public bool CarAbsOn { get; private set; }
    public bool CarEscOn { get; private set; }
    public bool CarTcsOn { get; private set; }
    public bool CarLcOn { get; private set; }
    public bool CarCcOn { get; private set; }
    public string CarGearLabel { get; private set; } = "D";

    // Car pulses
    private long _carMineUntilMs;
    private long _carJumpUntilMs;
    private long _carTrailerUntilMs;
    private long _carMeleeLeftUntilMs;
    private long _carMeleeRightUntilMs;
    private int _carWeaponIdx;

    public bool CarMineActive => NowMs < _carMineUntilMs;
    public bool CarJumpActive => NowMs < _carJumpUntilMs;
    public bool CarTrailerPulse => NowMs < _carTrailerUntilMs;
    public bool CarMeleeLeftActive => CarMeleeLeft || NowMs < _carMeleeLeftUntilMs;
    public bool CarMeleeRightActive => CarMeleeRight || NowMs < _carMeleeRightUntilMs;
    public string CarWeaponLabel => PlaneWeapons[_carWeaponIdx % PlaneWeapons.Length];

    public List<string> CarActiveBadges { get; } = new();

    // Aircraft (Plane + Helicopter) momentary actions
    public bool AirFire { get; private set; }
    public bool AirCountermeasures { get; private set; }
    public bool AirDropBomb { get; private set; }
    public bool AirRocketBoost { get; private set; }
    public bool AirHorn { get; private set; }
    public bool AirDuck { get; private set; }
    public bool AirLookBehind { get; private set; }
    public bool AirTargetCamera { get; private set; }
    public bool AirTargetLeft { get; private set; }
    public bool AirTargetRight { get; private set; }
    public bool AirExitHold { get; private set; }
    public double AirExitProgress { get; private set; }

    // Aircraft simulated toggles
    public bool AirHeadlightsOn { get; private set; }
    public bool AirGearDown { get; private set; } = true;
    public bool AirVtolHover { get; private set; }
    public bool AirBombBayOpen { get; private set; }
    public bool AirStealthOn { get; private set; }
    public bool AirHookDeployed { get; private set; }
    public bool AirVehicleTransform { get; private set; }
    public bool AirSubAscend { get; private set; }
    public bool AirSubDescend { get; private set; }
    public int AirWeaponIndex { get; private set; }

    // Aircraft pulses
    private long _airFlareUntilMs;
    private long _airBombDropUntilMs;
    private long _airTargetFlashUntilMs;
    public int AirTargetFlashDir { get; private set; }

    public bool AirFlareActive => AirCountermeasures || NowMs < _airFlareUntilMs;
    public bool AirBombDropActive => AirDropBomb || NowMs < _airBombDropUntilMs;
    public bool AirTargetFlashActive => AirTargetLeft || AirTargetRight || NowMs < _airTargetFlashUntilMs;
    public string PlaneWeaponName => PlaneWeapons[((AirWeaponIndex % 4) + 4) % 4];
    public string HeliWeaponName => HeliWeapons[((AirWeaponIndex % 4) + 4) % 4];

    public List<string> AirActiveBadges { get; } = new();

    public void Update(
        HotasConfig hotas,
        WheelConfig wheel,
        float carSteer,
        float carThrottle,
        float carBrake,
        float carClutch,
        float carHandbrake,
        float steerAngleCar,
        bool hotasExitHolding,
        long hotasExitPressStart,
        bool wheelExitHolding,
        long wheelExitPressStart,
        long nowMs)
    {
        NowMs = nowMs;
        CarSteer = carSteer;
        CarThrottle = carThrottle;
        CarBrake = carBrake;
        CarClutch = carClutch;
        CarHandbrake = carHandbrake;
        SteerAngleCar = steerAngleCar;
        SteerAngleBike = wheel.SteerAxis.SteerAngleBike;
        SteerAngleBoat = wheel.SteerAxis.SteerAngleBoat;

        // ---- Wheel active lookups ----
        var wheelMap = new Dictionary<string, WheelButtonBinding>(StringComparer.OrdinalIgnoreCase);
        foreach (var wb in wheel.WheelButtons)
            wheelMap[wb.Section] = wb;

        bool WDown(string sec) => wheelMap.TryGetValue(sec, out var b) && b.IsLiveActive;
        bool WEdge(string sec)
        {
            bool cur = WDown(sec);
            _prevWheelDown.TryGetValue(sec, out bool prev);
            _prevWheelDown[sec] = cur;
            return cur && !prev;
        }

        CarThrottleEffective = Math.Clamp(Math.Max(carThrottle, WDown("THROTTLE_BUTTON") ? 1f : 0f), 0f, 1f);
        CarBrakeEffective = Math.Clamp(Math.Max(carBrake, WDown("BRAKE_BUTTON") ? 1f : 0f), 0f, 1f);
        CarHandbrakeEffective = Math.Clamp(Math.Max(carHandbrake, WDown("HANDBRAKE") ? 1f : 0f), 0f, 1f);

        CarFire = WDown("VEHICLE_FIRE");
        CarAim = WDown("VEHICLE_AIM");
        CarHorn = WDown("HORN");
        CarBoost = WDown("VEHICLE_ROCKET_BOOST");
        CarSpecial = WDown("VEHICLE_SPECIAL_ABILITY");
        CarDuck = WDown("VEHICLE_DUCK");
        CarLookLeft = WDown("LOOK_LEFT");
        CarLookRight = WDown("LOOK_RIGHT");
        CarLookBack = WDown("LOOK_BACK");
        CarMeleeLeft = WDown("VEHICLE_MELEE_LEFT");
        CarMeleeRight = WDown("VEHICLE_MELEE_RIGHT");
        CarPitchUp = WDown("VEHICLE_PITCH_UP");
        CarPitchDown = WDown("VEHICLE_PITCH_DOWN");
        CarSubAscend = WDown("SUB_ASCEND");
        CarSubDescend = WDown("SUB_DESCEND");
        CarHighBeamFlash = WDown("LIGHTS_HIGH_FLASH");
        CarExitHold = wheelExitHolding || WDown("ENTER_EXIT_VEHICLE");
        CarExitProgress = wheelExitHolding && wheel.ExitHoldSeconds > 0.01f
            ? Math.Clamp((nowMs - wheelExitPressStart) / (wheel.ExitHoldSeconds * 1000.0), 0.0, 1.0)
            : (WDown("ENTER_EXIT_VEHICLE") ? 1.0 : 0.0);

        if (WEdge("VEHICLE_ROOF")) CarRoofOpen = !CarRoofOpen;
        if (WEdge("LIGHTS")) CarHeadlightMode = (CarHeadlightMode + 1) % 3;
        if (WEdge("LIGHTS_LOW")) CarHeadlightMode = CarHeadlightMode == 1 ? 0 : 1;
        if (WEdge("LIGHTS_HIGH")) CarHeadlightMode = CarHeadlightMode == 2 ? 0 : 2;
        if (WEdge("VEHICLE_SIREN")) CarSirenOn = !CarSirenOn;
        if (WEdge("INDICATOR_LEFT"))
        {
            CarLeftIndOn = !CarLeftIndOn;
            if (CarLeftIndOn) { CarRightIndOn = false; CarHazardOn = false; }
        }
        if (WEdge("INDICATOR_RIGHT"))
        {
            CarRightIndOn = !CarRightIndOn;
            if (CarRightIndOn) { CarLeftIndOn = false; CarHazardOn = false; }
        }
        if (WEdge("INDICATOR_HAZARD"))
        {
            CarHazardOn = !CarHazardOn;
            if (CarHazardOn) { CarLeftIndOn = false; CarRightIndOn = false; }
        }
        if (WEdge("VEHICLE_TRANSFORM")) CarHoverTransform = !CarHoverTransform;
        if (WEdge("VEHICLE_HYDRAULICS")) CarHydraulicsOn = !CarHydraulicsOn;
        if (WEdge("VEHICLE_PARACHUTE")) CarParachuteOpen = !CarParachuteOpen;
        if (WEdge("ENGINE")) CarEngineOn = !CarEngineOn;
        if (WEdge("TOGGLE_ABS")) CarAbsOn = !CarAbsOn;
        if (WEdge("TOGGLE_ESC")) CarEscOn = !CarEscOn;
        if (WEdge("TOGGLE_TCS")) CarTcsOn = !CarTcsOn;
        if (WEdge("TOGGLE_LC")) CarLcOn = !CarLcOn;
        if (WEdge("TOGGLE_CC")) CarCcOn = !CarCcOn;
        if (WEdge("VEHICLE_WEAPON_NEXT")) _carWeaponIdx = (_carWeaponIdx + 1) % PlaneWeapons.Length;
        if (WEdge("VEHICLE_WEAPON_PREV")) _carWeaponIdx = (_carWeaponIdx + PlaneWeapons.Length - 1) % PlaneWeapons.Length;

        if (WEdge("VEHICLE_DROP_MINE")) _carMineUntilMs = nowMs + 750;
        if (WEdge("VEHICLE_JUMP")) _carJumpUntilMs = nowMs + 500;
        if (WEdge("VEHICLE_TRAILER_DETACH")) _carTrailerUntilMs = nowMs + 650;
        if (CarMeleeLeft) _carMeleeLeftUntilMs = nowMs + 300;
        if (CarMeleeRight) _carMeleeRightUntilMs = nowMs + 300;

        // Gear progression from H-Pattern or Auto / Sequential buttons
        foreach (var hp in wheel.HPatternButtons)
        {
            if (hp.IsLiveActive)
            {
                CarGearLabel = hp.Section == "HPATTERN_0" ? "R" : hp.Section.Replace("HPATTERN_", "");
                break;
            }
        }
        if (WEdge("AUTO_P")) CarGearLabel = "P";
        if (WEdge("AUTO_R")) CarGearLabel = "R";
        if (WEdge("AUTO_N")) CarGearLabel = "N";
        if (WEdge("AUTO_D")) CarGearLabel = "D";
        if (WEdge("SHIFT_UP")) CarGearLabel = StepGear(CarGearLabel, +1);
        if (WEdge("SHIFT_DOWN")) CarGearLabel = StepGear(CarGearLabel, -1);

        // Separate Thrust (forward drive) vs Brake vs Reverse
        CarInReverse = CarGearLabel == "R";
        CarBrakingToReverse = !CarInReverse && CarGearLabel == "D" && CarThrottleEffective < 0.05f && CarBrakeEffective > 0.25f;
        if (CarGearLabel is "P" or "N")
        {
            CarDriveThrust = 0f;
            CarReverseThrust = 0f;
        }
        else if (CarInReverse)
        {
            CarDriveThrust = 0f;
            CarReverseThrust = Math.Max(CarThrottleEffective, CarBrakeEffective);
        }
        else
        {
            CarDriveThrust = CarThrottleEffective;
            CarReverseThrust = CarBrakingToReverse ? Math.Clamp((CarBrakeEffective - 0.25f) / 0.75f, 0f, 1f) : 0f;
        }

        CarActiveBadges.Clear();
        foreach (var wb in wheel.WheelButtons)
        {
            if (wb.IsLiveActive) CarActiveBadges.Add(wb.DisplayName);
        }
        foreach (var hp in wheel.HPatternButtons)
        {
            if (hp.IsLiveActive) CarActiveBadges.Add($"Gear {hp.DisplayName}");
        }
        foreach (var cc in wheel.CustomControlBindings)
        {
            if (cc.IsLiveActive) CarActiveBadges.Add($"Custom[{cc.ControlIdsText}]");
        }
        foreach (var tk in wheel.ToKeyboardBindings)
        {
            if (tk.IsLiveActive) CarActiveBadges.Add($"Key:{tk.KeyName}");
        }

        // ---- HOTAS active lookups ----
        var hotasMap = new Dictionary<string, HotasActionBinding>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in hotas.Actions) hotasMap[a.ActionKey] = a;

        bool HDown(string key) => hotasMap.TryGetValue(key, out var a) && a.IsLiveActive;
        bool HEdge(string key)
        {
            bool cur = HDown(key);
            _prevHotasDown.TryGetValue(key, out bool prev);
            _prevHotasDown[key] = cur;
            return cur && !prev;
        }

        AirFire = HDown("FireMountedWeapons");
        AirCountermeasures = HDown("Countermeasures");
        AirDropBomb = HDown("DropBomb");
        AirRocketBoost = HDown("RocketBoost");
        AirHorn = HDown("Horn");
        AirDuck = HDown("AircraftDuck");
        AirLookBehind = HDown("LookBehind");
        AirTargetCamera = HDown("TargetCamera");
        AirTargetLeft = HDown("TargetLeft");
        AirTargetRight = HDown("TargetRight");
        AirSubAscend = HDown("SubAscend");
        AirSubDescend = HDown("SubDescend");
        if (HEdge("VehicleTransform")) AirVehicleTransform = !AirVehicleTransform;
        AirExitHold = hotasExitHolding || HDown("ExitAircraft");
        AirExitProgress = hotasExitHolding && hotas.ExitHoldSeconds > 0.01f
            ? Math.Clamp((nowMs - hotasExitPressStart) / (hotas.ExitHoldSeconds * 1000.0), 0.0, 1.0)
            : (HDown("ExitAircraft") ? 1.0 : 0.0);

        if (HEdge("Headlights")) AirHeadlightsOn = !AirHeadlightsOn;
        if (HEdge("LandingGear")) AirGearDown = !AirGearDown;
        if (HEdge("VtolToggle")) AirVtolHover = !AirVtolHover;
        if (HEdge("BombBay")) AirBombBayOpen = !AirBombBayOpen;
        if (HEdge("StealthMode")) AirStealthOn = !AirStealthOn;
        if (HEdge("GrapplingHook")) AirHookDeployed = !AirHookDeployed;
        if (HEdge("CycleWeaponNext")) AirWeaponIndex = (AirWeaponIndex + 1) % 4;
        if (HEdge("CycleWeaponPrev")) AirWeaponIndex = (AirWeaponIndex + 3) % 4;

        if (AirCountermeasures) _airFlareUntilMs = nowMs + 650;
        if (AirDropBomb) _airBombDropUntilMs = nowMs + 650;
        if (HEdge("TargetLeft")) { AirTargetFlashDir = -1; _airTargetFlashUntilMs = nowMs + 550; }
        if (HEdge("TargetRight")) { AirTargetFlashDir = 1; _airTargetFlashUntilMs = nowMs + 550; }

        AirActiveBadges.Clear();
        foreach (var a in hotas.Actions)
        {
            if (a.IsLiveActive) AirActiveBadges.Add(a.DisplayName);
        }
        foreach (var pa in hotas.PauseActions)
        {
            if (pa.IsLiveActive) AirActiveBadges.Add($"[{pa.DisplayName}]");
        }
    }

    public void UpdateFromFreeform(in Native.PDI_VehicleEval carEv, in Native.PDI_VehicleEval planeEv,
        PeripheralsConfig cfg, WheelConfig wheel, long nowMs)
    {
        NowMs = nowMs;
        SteerAngleCar = wheel.SteerAxis.SteerAngleCar;
        SteerAngleBike = wheel.SteerAxis.SteerAngleBike;
        SteerAngleBoat = wheel.SteerAxis.SteerAngleBoat;

        var car = carEv;
        var pln = planeEv;

        bool CDown(int id) => car.IsActionActive(id);
        bool CEdge(string key, int id)
        {
            bool cur = CDown(id);
            _prevWheelDown.TryGetValue(key, out bool prev);
            _prevWheelDown[key] = cur;
            return cur && !prev;
        }

        bool PDown(int id) => pln.IsActionActive(id);
        bool PEdge(string key, int id)
        {
            bool cur = PDown(id);
            _prevHotasDown.TryGetValue(key, out bool prev);
            _prevHotasDown[key] = cur;
            return cur && !prev;
        }

        CarSteer = carEv.Steer * 0.5f + 0.5f;
        CarThrottle = carEv.Throttle;
        CarBrake = carEv.Brake;
        CarClutch = carEv.Clutch;
        CarHandbrake = carEv.Handbrake;
        CarThrottleEffective = carEv.Throttle;
        bool frontBrk = carEv.IsActionActive(82);
        bool rearBrk = carEv.IsActionActive(83);
        CarBrakeEffective = (frontBrk || rearBrk) ? Math.Max(carEv.Brake, 1f) : carEv.Brake;
        CarHandbrakeEffective = carEv.IsAxisActive(4)
            ? carEv.Handbrake
            : ((CDown(27) || rearBrk) ? 1f : 0f);

        CarFire = CDown(0);
        CarAim = CDown(1);
        CarBoost = CDown(9);
        CarSpecial = CDown(69);
        CarDuck = CDown(25);
        CarLookLeft = CDown(46);
        CarLookRight = CDown(47);
        CarLookBack = CDown(50);
        CarMeleeLeft = CDown(56);
        CarMeleeRight = CDown(57);
        CarPitchUp = CDown(52);
        CarPitchDown = CDown(53);
        CarSubAscend = CDown(54);
        CarSubDescend = CDown(55);
        CarHighBeamFlash = CDown(21);
        CarHorn = CDown(19);
        CarExitHold = CDown(51);

        if (CEdge("Roof", 16)) CarRoofOpen = !CarRoofOpen;
        if (CEdge("Headlights", 20)) CarHeadlightMode = (CarHeadlightMode + 1) % 3;
        if (CEdge("Siren", 17)) CarSirenOn = !CarSirenOn;
        if (CEdge("IndL", 22)) { CarLeftIndOn = !CarLeftIndOn; CarRightIndOn = false; CarHazardOn = false; }
        if (CEdge("IndR", 23)) { CarRightIndOn = !CarRightIndOn; CarLeftIndOn = false; CarHazardOn = false; }
        if (CEdge("Hazard", 24)) { CarHazardOn = !CarHazardOn; CarLeftIndOn = false; CarRightIndOn = false; }
        if (CEdge("Transform", 13)) CarHoverTransform = !CarHoverTransform;
        if (CEdge("Hydraulics", 12)) CarHydraulicsOn = !CarHydraulicsOn;
        if (CEdge("Parachute", 11)) CarParachuteOpen = !CarParachuteOpen;
        if (CEdge("Engine", 28)) CarEngineOn = !CarEngineOn;
        if (CEdge("Jump", 10)) _carJumpUntilMs = nowMs + 600;
        if (CEdge("Mine", 6)) _carMineUntilMs = nowMs + 750;
        if (CEdge("Trailer", 18)) _carTrailerUntilMs = nowMs + 750;
        if (CEdge("ShiftUp", 29)) CarGearLabel = StepGear(CarGearLabel, +1);
        if (CEdge("ShiftDown", 30)) CarGearLabel = StepGear(CarGearLabel, -1);
        if (CDown(31)) CarGearLabel = "P";
        else if (CDown(32)) CarGearLabel = "R";
        else if (CDown(33)) CarGearLabel = "N";
        else if (CDown(34)) CarGearLabel = "D";

        CarInReverse = CarGearLabel == "R";
        CarBrakingToReverse = !CarInReverse && CarBrakeEffective > 0.25f && CarThrottleEffective < 0.05f;
        if (CarInReverse) { CarDriveThrust = 0f; CarReverseThrust = Math.Max(CarThrottleEffective, CarBrakeEffective); }
        else { CarDriveThrust = CarThrottleEffective; CarReverseThrust = CarBrakingToReverse ? Math.Clamp((CarBrakeEffective - 0.25f) / 0.75f, 0f, 1f) : 0f; }

        CarActiveBadges.Clear();
        foreach (var ac in cfg.GetVehicle(VehicleKind.Car).Actions)
            if (carEv.IsActionActive(ac.ActionId)) CarActiveBadges.Add(ac.DisplayName);

        AirFire = PDown(0);
        AirCountermeasures = PDown(4);
        AirDropBomb = PDown(6);
        AirRocketBoost = PDown(9);
        AirHorn = PDown(19);
        AirDuck = PDown(25);
        AirLookBehind = PDown(50);
        AirTargetCamera = PDown(63);
        AirTargetLeft = PDown(66);
        AirTargetRight = PDown(67);
        AirSubAscend = PDown(54);
        AirSubDescend = PDown(55);
        AirExitHold = PDown(51);
        if (PEdge("Headlights", 20)) AirHeadlightsOn = !AirHeadlightsOn;
        if (PEdge("LandingGear", 15)) AirGearDown = !AirGearDown;
        if (PEdge("VtolToggle", 14)) AirVtolHover = !AirVtolHover;
        if (PEdge("BombBay", 5)) AirBombBayOpen = !AirBombBayOpen;
        if (PEdge("StealthMode", 8)) AirStealthOn = !AirStealthOn;
        if (PEdge("GrapplingHook", 7)) AirHookDeployed = !AirHookDeployed;
        if (PEdge("VehicleTransform", 13)) AirVehicleTransform = !AirVehicleTransform;
        if (PEdge("WeaponNext", 2)) AirWeaponIndex = (AirWeaponIndex + 1) % 4;
        if (PEdge("WeaponPrev", 3)) AirWeaponIndex = (AirWeaponIndex + 3) % 4;
        if (AirCountermeasures) _airFlareUntilMs = nowMs + 650;
        if (AirDropBomb) _airBombDropUntilMs = nowMs + 650;

        AirActiveBadges.Clear();
        foreach (var ac in cfg.GetVehicle(VehicleKind.Plane).Actions)
            if (planeEv.IsActionActive(ac.ActionId)) AirActiveBadges.Add(ac.DisplayName);
    }

    private static string StepGear(string cur, int delta)
    {
        string[] seq = { "R", "N", "1", "2", "3", "4", "5", "6" };
        if (cur is "P" or "D")
        {
            if (delta > 0) return cur == "P" ? "R" : "D";
            return cur == "D" ? "N" : "P";
        }
        int idx = Array.IndexOf(seq, cur);
        if (idx < 0) return "D";
        int next = Math.Clamp(idx + delta, 0, seq.Length - 1);
        return seq[next];
    }
}
