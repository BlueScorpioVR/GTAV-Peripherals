using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;

namespace GTAVPeripheralsManager;

public partial class VehicleVisualizersControl : UserControl
{
    private double _rotorAngle;
    private string _displayMode = "All";

    private static readonly SolidColorBrush BrushPillIdleBg = new(Color.FromRgb(0x1E, 0x29, 0x3B));
    private static readonly SolidColorBrush BrushPillIdleBd = new(Color.FromRgb(0x33, 0x41, 0x55));
    private static readonly SolidColorBrush BrushPillIdleFg = new(Color.FromRgb(0x94, 0xA3, 0xB8));

    private static readonly SolidColorBrush BrushGreenBg = new(Color.FromRgb(0x06, 0x4E, 0x3B));
    private static readonly SolidColorBrush BrushGreenBd = new(Color.FromRgb(0x10, 0xB9, 0x81));
    private static readonly SolidColorBrush BrushGreenFg = new(Color.FromRgb(0x6E, 0xE7, 0xB7));

    private static readonly SolidColorBrush BrushAmberBg = new(Color.FromRgb(0x45, 0x27, 0x08));
    private static readonly SolidColorBrush BrushAmberBd = new(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly SolidColorBrush BrushAmberFg = new(Color.FromRgb(0xFD, 0xE6, 0x8A));

    private static readonly SolidColorBrush BrushRedBg = new(Color.FromRgb(0x45, 0x12, 0x16));
    private static readonly SolidColorBrush BrushRedBd = new(Color.FromRgb(0xEF, 0x44, 0x44));
    private static readonly SolidColorBrush BrushRedFg = new(Color.FromRgb(0xFC, 0xA5, 0xA5));

    private static readonly SolidColorBrush BrushCyanBg = new(Color.FromRgb(0x0C, 0x3B, 0x4E));
    private static readonly SolidColorBrush BrushCyanBd = new(Color.FromRgb(0x22, 0xD3, 0xEE));
    private static readonly SolidColorBrush BrushCyanFg = new(Color.FromRgb(0xA5, 0xF3, 0xFC));

    private static readonly SolidColorBrush BrushPurpleBg = new(Color.FromRgb(0x3B, 0x14, 0x54));
    private static readonly SolidColorBrush BrushPurpleBd = new(Color.FromRgb(0xA8, 0x55, 0xF7));
    private static readonly SolidColorBrush BrushPurpleFg = new(Color.FromRgb(0xE9, 0xD5, 0xFF));

    private static readonly SolidColorBrush BrushBlueBg = new(Color.FromRgb(0x17, 0x25, 0x54));
    private static readonly SolidColorBrush BrushBlueBd = new(Color.FromRgb(0x3B, 0x82, 0xF6));
    private static readonly SolidColorBrush BrushBlueFg = new(Color.FromRgb(0xBF, 0xDB, 0xFE));

    private static readonly SolidColorBrush BrushDefaultCardBd = new(Color.FromRgb(0x32, 0x40, 0x56));

    public string DisplayMode
    {
        get => _displayMode;
        set
        {
            _displayMode = value ?? "All";
            ApplyDisplayMode();
        }
    }

    public VehicleVisualizersControl()
    {
        InitializeComponent();
        ApplyDisplayMode();
    }

    private void ApplyDisplayMode()
    {
        if (CarCard == null) return;
        bool showCar = _displayMode is "All" or "CarOnly";
        bool showPlane = _displayMode is "All" or "FlightOnly" or "PlaneOnly";
        bool showHeli = _displayMode is "All" or "FlightOnly" or "HeliOnly";

        CarCard.Visibility = showCar ? Visibility.Visible : Visibility.Collapsed;
        PlaneCard.Visibility = showPlane ? Visibility.Visible : Visibility.Collapsed;
        HeliCard.Visibility = showHeli ? Visibility.Visible : Visibility.Collapsed;

        CarAirPreviewToggle.Visibility = _displayMode == "CarOnly" ? Visibility.Visible : Visibility.Collapsed;

        CarCol.Width = showCar ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Gap1Col.Width = (showCar && (showPlane || showHeli)) ? new GridLength(10) : new GridLength(0);
        PlaneCol.Width = showPlane ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Gap2Col.Width = (showPlane && showHeli) ? new GridLength(10) : new GridLength(0);
        HeliCol.Width = showHeli ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
    }

    private static void StylePill(Border border, TextBlock txt, bool active,
        SolidColorBrush activeBg, SolidColorBrush activeBd, SolidColorBrush activeFg, string? label = null)
    {
        if (label != null) txt.Text = label;
        border.Background = active ? activeBg : BrushPillIdleBg;
        border.BorderBrush = active ? activeBd : BrushPillIdleBd;
        txt.Foreground = active ? activeFg : BrushPillIdleFg;
    }

    public bool IsCarAirPreview => CarAirPreviewToggle.IsChecked == true;
    public void SetCarAirPreview(bool air) => CarAirPreviewToggle.IsChecked = air;

    public void UpdateFreeform(in PDI_VehicleEval carEv, in PDI_VehicleEval planeEv, in PDI_VehicleEval heliEv,
        PeripheralsConfig cfg, VehicleVisualizerState st)
    {
        float carPitch = carEv.Pitch;
        float carRoll = carEv.Roll;
        bool carHasAir = carEv.IsAxisBound(5) || carEv.IsAxisBound(6);

        var pv = new PDI_HotasPreview
        {
            Pitch = planeEv.Pitch,
            Roll = planeEv.Roll,
            Yaw = planeEv.Yaw,
            ThrottleLever = planeEv.FlightLever,
            PlaneThrust = planeEv.ThrustUp,
            PlaneBrake = planeEv.BrakeDown,
            HeliPitch = IsCarAirPreview ? carPitch : heliEv.Pitch,
            HeliRoll = IsCarAirPreview ? carRoll : heliEv.Roll,
            HeliYaw = heliEv.Yaw,
            HeliAscend = heliEv.ThrustUp,
            HeliDescend = heliEv.BrakeDown,
        };
        if (_displayMode == "HeliOnly")
            pv.ThrottleLever = heliEv.FlightLever;

        var pProf = cfg.GetVehicle(VehicleKind.Plane);
        var hProf = cfg.GetVehicle(VehicleKind.Helicopter);

        var legacyHotas = new HotasConfig
        {
            CarHotasAirControl = carHasAir,
            PlaneIdleThreshold = (st.AirVtolHover && pProf.VtolUseHeliCurves) ? hProf.SingleAxisCenter : pProf.SingleAxisCenter,
            PlaneIdleBand = (st.AirVtolHover && pProf.VtolUseHeliCurves) ? hProf.SingleAxisDeadband : pProf.SingleAxisDeadband,
            PlaneAirbrakeEnabled = pProf.SingleAxisRevEnabled,
            HeliHoverCenter = hProf.SingleAxisCenter,
            HeliHoverDeadzone = hProf.SingleAxisDeadband
        };

        UpdateCar(in pv, legacyHotas, st);
        UpdatePlane(in pv, legacyHotas, st);
        UpdateHeli(in pv, legacyHotas, st);

        static string FmtSrc(VehicleProfileModel vp, string slotKey)
        {
            var r = vp.GetAxis(slotKey);
            return (r != null && r.IsBound) ? $"{r.DeviceTag}:{r.AxisName}" : "--";
        }
        PlaneRoutesText.Text = $"P:{FmtSrc(pProf, "Pitch")} R:{FmtSrc(pProf, "Roll")} Y:{FmtSrc(pProf, "Yaw")} Thr:{FmtSrc(pProf, "FlightThrottle")}";
        HeliRoutesText.Text = $"P:{FmtSrc(hProf, "Pitch")} R:{FmtSrc(hProf, "Roll")} Y:{FmtSrc(hProf, "Yaw")} Col:{FmtSrc(hProf, "FlightThrottle")}";
    }

    public void UpdateState(in PDI_HotasPreview pv, HotasConfig hotas, VehicleVisualizerState st)
    {
        UpdateCar(in pv, hotas, st);
        UpdatePlane(in pv, hotas, st);
        UpdateHeli(in pv, hotas, st);
    }

    private void UpdateCar(in PDI_HotasPreview pv, HotasConfig hotas, VehicleVisualizerState st)
    {
        float steerCentered = Math.Clamp((st.CarSteer - 0.5f) * 2f, -1f, 1f);
        double frontWheelDeg = steerCentered * 35.0;
        double wheelDialDeg = steerCentered * (st.SteerAngleCar * 0.5);
        CarWheelFLAngle.Angle = frontWheelDeg;
        CarWheelFRAngle.Angle = frontWheelDeg;
        CarWheelRotate.Angle = wheelDialDeg;
        CarSteerDegText.Text = $"{wheelDialDeg:+0;-0;0} deg ({st.CarSteer * 100f:0}%)";

        bool airPreview = CarAirPreviewToggle.IsChecked == true;
        bool airActive = (airPreview && hotas.CarHotasAirControl) || st.CarPitchUp || st.CarPitchDown;
        float hotasPitch = pv.HeliPitch;
        float hotasRoll = pv.HeliRoll;
        StylePill(CarHotasAirPill, CarHotasAirText, airActive, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            airPreview && hotas.CarHotasAirControl
                ? $"AIR P:{hotasPitch:+0.0;-0.0;0.0} R:{hotasRoll:+0.0;-0.0;0.0}"
                : (hotas.CarHotasAirControl ? "HOTAS AIR" : "AIR:OFF"));

        // Jump / Hydraulics / Sub / Wheelie / Mid-Air HOTAS attitude
        double scale = 1.0;
        double bodyTilt = 0.0;
        if (airPreview && hotas.CarHotasAirControl)
        {
            scale = Math.Clamp(1.0 - hotasPitch * 0.12, 0.85, 1.15);
            bodyTilt = hotasRoll * 22.0;
        }
        else if (st.CarJumpActive || st.CarPitchUp) scale = 1.08;
        else if (st.CarHydraulicsOn) scale = st.Blink2Hz ? 1.05 : 0.97;
        else if (st.CarDuck || st.CarPitchDown) scale = 0.95;
        CarChassisScale.ScaleX = scale;
        CarChassisScale.ScaleY = scale;
        CarBodyRotate.Angle = bodyTilt;

        // Convertible Roof + Interior exposure
        CarRoofPanel.Opacity = st.CarRoofOpen ? 0.08 : 0.96;
        CarDuckTint.Text = st.CarRoofOpen ? "OPEN" : (st.CarDuck ? "DUCK" : "ROOF");
        CarHydraulicsGlow.Opacity = st.CarHydraulicsOn ? (st.Blink2Hz ? 0.85 : 0.45) : 0.0;

        // Headlights (Off / Low / High / Flash)
        int lightMode = st.CarHighBeamFlash ? 2 : st.CarHeadlightMode;
        double beamOp = lightMode switch { 1 => 0.38, 2 => 0.82, _ => 0.0 };
        CarBeamL.Opacity = beamOp;
        CarBeamR.Opacity = beamOp;
        CarHeadlightL.Opacity = lightMode > 0 ? 1.0 : 0.22;
        CarHeadlightR.Opacity = CarHeadlightL.Opacity;

        // Turn Signals / Hazard
        bool indL = (st.CarLeftIndOn || st.CarHazardOn) && st.Blink2Hz;
        bool indR = (st.CarRightIndOn || st.CarHazardOn) && st.Blink2Hz;
        CarIndFL.Opacity = indL ? 1.0 : 0.14;
        CarIndRL.Opacity = indL ? 1.0 : 0.14;
        CarIndFR.Opacity = indR ? 1.0 : 0.14;
        CarIndRR.Opacity = indR ? 1.0 : 0.14;

        // Siren strobe
        CarSirenBar.Opacity = st.CarSirenOn ? 1.0 : 0.0;
        if (st.CarSirenOn)
        {
            CarSirenL.Opacity = st.SirenRedPhase ? 1.0 : 0.18;
            CarSirenR.Opacity = st.SirenRedPhase ? 0.18 : 1.0;
        }

        // Hover / Parachute / Mine / Trailer / Weapons / Horn / Look / Melee
        double hovOp = st.CarHoverTransform ? 0.85 : 0.0;
        double wheelOp = st.CarHoverTransform ? 0.25 : 1.0;
        CarHoverFL.Opacity = hovOp;
        CarHoverFR.Opacity = hovOp;
        CarHoverRL.Opacity = hovOp;
        CarHoverRR.Opacity = hovOp;
        CarWheelFL.Opacity = wheelOp;
        CarWheelFR.Opacity = wheelOp;
        CarWheelRL.Opacity = wheelOp;
        CarWheelRR.Opacity = wheelOp;
        CarChassisRect.Stroke = st.CarHoverTransform ? BrushCyanBd : BrushPillIdleFg;
        CarParachuteGroup.Opacity = st.CarParachuteOpen ? 0.92 : 0.0;
        CarMineDrop.Opacity = st.CarMineActive ? (st.Blink2Hz ? 1.0 : 0.55) : 0.0;
        CarTrailerHitch.Opacity = st.CarTrailerPulse ? 1.0 : 0.0;

        bool flash = st.CarFire && st.MuzzleFlashFrame;
        CarGunFlashL.Opacity = flash ? 1.0 : (st.CarFire ? 0.35 : 0.0);
        CarGunFlashR.Opacity = CarGunFlashL.Opacity;
        CarTracerL.Opacity = st.CarFire ? 0.95 : 0.0;
        CarTracerR.Opacity = st.CarFire ? 0.95 : 0.0;
        CarAimReticle.Opacity = (st.CarAim || st.CarFire) ? 0.95 : 0.0;
        CarHornWaves.Opacity = st.CarHorn ? 0.95 : 0.0;

        CarLookL.Opacity = st.CarLookLeft ? 0.95 : 0.0;
        CarLookR.Opacity = st.CarLookRight ? 0.95 : 0.0;
        CarLookB.Opacity = st.CarLookBack ? 0.95 : 0.0;
        CarMeleeL.Opacity = st.CarMeleeLeftActive ? 0.95 : 0.0;
        CarMeleeR.Opacity = st.CarMeleeRightActive ? 0.95 : 0.0;

        // Boost Flames
        bool boostOn = st.CarBoost || st.CarSpecial;
        CarBoostFlameL.Opacity = boostOn ? (st.MuzzleFlashFrame ? 1.0 : 0.65) : 0.0;
        CarBoostFlameR.Opacity = CarBoostFlameL.Opacity;

        // Separated Brake Lights (Red) & Reverse Lights (White) & Drive Chevrons (Green)
        CarBrakeLightL.Opacity = 0.15 + 0.85 * Math.Max(st.CarBrakeEffective, st.CarHandbrakeEffective * 0.7f);
        CarBrakeLightR.Opacity = CarBrakeLightL.Opacity;
        bool revLit = st.CarReverseThrust > 0.02f || st.CarInReverse;
        CarRevLightL.Opacity = revLit ? (0.45 + 0.55 * Math.Max(st.CarReverseThrust, 0.35f)) : 0.10;
        CarRevLightR.Opacity = CarRevLightL.Opacity;
        CarGasGlow.Opacity = 0.10 + 0.90 * st.CarDriveThrust;

        // Exit hold ring & card border warning
        CarExitRing.Opacity = st.CarExitHold ? 0.95 : 0.0;
        CarCard.BorderBrush = st.CarExitHold ? BrushAmberBd : (st.CarFire ? BrushRedBd : BrushDefaultCardBd);

        // Gear + Mode Badges + Separated Lamps & Vertical Pedal Bars
        StylePill(CarGearPill, CarGearText, st.CarGearLabel == "R" || st.CarGearLabel != "D",
            st.CarGearLabel == "R" ? BrushRedBg : BrushBlueBg,
            st.CarGearLabel == "R" ? BrushRedBd : BrushBlueBd,
            st.CarGearLabel == "R" ? BrushRedFg : BrushBlueFg,
            $"GEAR: {st.CarGearLabel}");

        string modeTxt;
        SolidColorBrush modeBg = BrushPillIdleBg, modeBd = BrushPillIdleBd, modeFg = BrushPillIdleFg;
        if (st.CarBoost || st.CarSpecial)
        {
            modeTxt = "BOOST"; modeBg = BrushCyanBg; modeBd = BrushCyanBd; modeFg = BrushCyanFg;
        }
        else if (st.CarHandbrakeEffective > 0.05f)
        {
            modeTxt = "HBRAKE"; modeBg = BrushAmberBg; modeBd = BrushAmberBd; modeFg = BrushAmberFg;
        }
        else if (st.CarReverseThrust > 0.02f || st.CarInReverse)
        {
            modeTxt = "REVERSE"; modeBg = BrushRedBg; modeBd = BrushRedBd; modeFg = BrushRedFg;
        }
        else if (st.CarBrakeEffective > 0.02f && st.CarDriveThrust < 0.05f)
        {
            modeTxt = "BRAKE"; modeBg = BrushRedBg; modeBd = BrushRedBd; modeFg = BrushRedFg;
        }
        else if (st.CarDriveThrust > 0.02f)
        {
            modeTxt = "THRUST"; modeBg = BrushGreenBg; modeBd = BrushGreenBd; modeFg = BrushGreenFg;
        }
        else
        {
            modeTxt = st.CarGearLabel == "P" ? "PARK" : "COAST";
        }
        CarDriveModePill.Background = modeBg;
        CarDriveModePill.BorderBrush = modeBd;
        CarDriveModeText.Foreground = modeFg;
        CarDriveModeText.Text = modeTxt;

        CarLampThr.Opacity = st.CarDriveThrust > 0.02f ? 1.0 : 0.25;
        CarLampBrk.Opacity = st.CarBrakeEffective > 0.02f ? 1.0 : 0.25;
        CarLampRev.Opacity = st.CarReverseThrust > 0.02f || st.CarInReverse ? 1.0 : 0.22;
        CarHandbrakePill.Opacity = st.CarHandbrakeEffective > 0.05f ? 1.0 : 0.22;

        const double maxPedalHeight = 96.0;
        CarClutchFill.Height = Math.Clamp(st.CarClutch, 0f, 1f) * maxPedalHeight;
        CarBrakeFill.Height = Math.Clamp(st.CarBrakeEffective, 0f, 1f) * maxPedalHeight;
        CarGasFill.Height = Math.Clamp(st.CarDriveThrust, 0f, 1f) * maxPedalHeight;
        CarRevFill.Height = Math.Clamp(st.CarReverseThrust, 0f, 1f) * maxPedalHeight;

        CarClutchPct.Text = $"{st.CarClutch * 100f:0}%";
        CarBrakePct.Text = $"{st.CarBrakeEffective * 100f:0}%";
        CarGasPct.Text = $"{st.CarDriveThrust * 100f:0}%";
        CarRevPct.Text = $"{st.CarReverseThrust * 100f:0}%";

        // Car bottom system toggle pills & readouts
        StylePill(CarPillRoof, CarPillRoofTxt, st.CarRoofOpen, BrushCyanBg, BrushCyanBd, BrushCyanFg, st.CarRoofOpen ? "ROOF:OPEN" : "ROOF:SHUT");
        StylePill(CarPillLights, CarPillLightsTxt, lightMode > 0, BrushAmberBg, BrushAmberBd, BrushAmberFg,
            lightMode switch { 2 => "LGHT:HI", 1 => "LGHT:LO", _ => "LGHT:OFF" });
        StylePill(CarPillSiren, CarPillSirenTxt, st.CarSirenOn, BrushRedBg, BrushRedBd, BrushRedFg);
        StylePill(CarPillHover, CarPillHoverTxt, st.CarHoverTransform, BrushCyanBg, BrushCyanBd, BrushCyanFg);
        StylePill(CarPillHyd, CarPillHydTxt, st.CarHydraulicsOn, BrushPurpleBg, BrushPurpleBd, BrushPurpleFg);
        StylePill(CarPillEng, CarPillEngTxt, st.CarEngineOn, BrushGreenBg, BrushGreenBd, BrushGreenFg, st.CarEngineOn ? "ENG:ON" : "ENG:OFF");

        CarReadoutText.Text =
            $"Steer {steerCentered:+0.00;-0.00;0.00}  Thr {st.CarDriveThrust * 100f:0}%  Brk {st.CarBrakeEffective * 100f:0}%  Rev {st.CarReverseThrust * 100f:0}%  Clu {st.CarClutch * 100f:0}%";
        CarActiveFunctionsText.Text = st.CarActiveBadges.Count > 0
            ? $"Functions: {string.Join(" | ", st.CarActiveBadges)}"
            : "Functions: (idle)";
        CarActiveFunctionsText.Foreground = st.CarActiveBadges.Count > 0 ? BrushGreenFg : BrushPillIdleFg;
    }

    private void UpdatePlane(in PDI_HotasPreview pv, HotasConfig hotas, VehicleVisualizerState st)
    {
        PlaneHorizonPitchShift.Y = Math.Clamp(pv.Pitch, -1f, 1f) * 32.0;
        PlaneHorizonRollTilt.Angle = -Math.Clamp(pv.Roll, -1f, 1f) * 28.0;
        PlaneJetRoll.Angle = Math.Clamp(pv.Roll, -1f, 1f) * 48.0;
        PlaneJetPitch.Y = -Math.Clamp(pv.Pitch, -1f, 1f) * 14.0;
        PlaneTopYawRotate.Angle = Math.Clamp(pv.Yaw, -1f, 1f) * 36.0;
        PlaneYawAngleText.Text = $"Y:{pv.Yaw:+0.00;-0.00;+0.00}";

        // Separated Thrust vs Airbrake vs Reverse computations
        float thr = Math.Clamp(pv.PlaneThrust, 0f, 1f);
        float brk = Math.Clamp(pv.PlaneBrake, 0f, 1f);
        float rev = hotas.PlaneAirbrakeEnabled && brk > 0.35f
            ? Math.Clamp((brk - 0.35f) / 0.65f, 0f, 1f)
            : 0f;

        // Lever bar coordinates (100px track)
        const double gaugeTop = 1.0;
        const double gaugeHeight = 100.0;
        double thrPct = Math.Clamp(hotas.PlaneIdleThreshold, 0f, 0.9f);
        double band = Math.Clamp(hotas.PlaneIdleBand, 0f, 0.3f);
        double idleY = gaugeTop + (1.0 - thrPct) * gaugeHeight;
        PlaneIdleLine.Y1 = idleY;
        PlaneIdleLine.Y2 = idleY;

        double bandTop = gaugeTop + (1.0 - Math.Min(1.0, thrPct + band)) * gaugeHeight;
        double bandBot = gaugeTop + (1.0 - Math.Max(0.0, thrPct - band)) * gaugeHeight;
        Canvas.SetTop(PlaneIdleBandRect, bandTop);
        PlaneIdleBandRect.Height = Math.Max(2.0, bandBot - bandTop);

        double aboveH = Math.Max(0.0, idleY - gaugeTop);
        double belowH = Math.Max(0.0, (gaugeTop + gaugeHeight) - idleY);
        double pThrustPx = thr * aboveH;
        Canvas.SetTop(PlaneThrustFill, idleY - pThrustPx);
        PlaneThrustFill.Height = pThrustPx;

        double pBrakePx = brk * belowH;
        Canvas.SetTop(PlaneBrakeFill, idleY);
        PlaneBrakeFill.Height = pBrakePx;

        double revSplitY = idleY + belowH * 0.35;
        double pRevPx = rev * (belowH * 0.65);
        Canvas.SetTop(PlaneReverseFill, revSplitY);
        PlaneReverseFill.Height = pRevPx;

        double pLeverY = gaugeTop + (1.0 - Math.Clamp(pv.ThrottleLever, 0f, 1f)) * gaugeHeight;
        Canvas.SetTop(PlaneLeverCaret, pLeverY - 2.0);
        PlaneThrottlePct.Text = $"{pv.ThrottleLever * 100f:0}%";

        // Mode pill + 3 separated mini-bars
        if (thr > 0.01f)
            StylePill(PlaneThrModePill, PlaneThrModeText, true, BrushGreenBg, BrushGreenBd, BrushGreenFg, "THRUST");
        else if (rev > 0.01f)
            StylePill(PlaneThrModePill, PlaneThrModeText, true, BrushRedBg, BrushRedBd, BrushRedFg, "REVERSE");
        else if (brk > 0.01f)
            StylePill(PlaneThrModePill, PlaneThrModeText, true, BrushAmberBg, BrushAmberBd, BrushAmberFg, "AIRBRK");
        else
            StylePill(PlaneThrModePill, PlaneThrModeText, false, BrushPillIdleBg, BrushPillIdleBd, BrushPillIdleFg, "IDLE");

        PlaneThrustMiniBar.Value = thr;
        PlaneAirbrakeMiniBar.Value = brk;
        PlaneReverseMiniBar.Value = rev;
        PlaneThrustPct.Text = $"{thr * 100f:0}%";
        PlaneAirbrakePct.Text = $"{brk * 100f:0}%";
        PlaneReversePct.Text = $"{rev * 100f:0}%";

        // Attached visual surfaces for Thrust / Airbrake / Reverse
        PlaneBurnerL.Opacity = 0.10 + 0.90 * thr;
        PlaneBurnerR.Opacity = PlaneBurnerL.Opacity;
        PlaneTopBurnerL.Opacity = thr > 0.02f ? (0.30 + 0.70 * thr) : 0.0;
        PlaneTopBurnerR.Opacity = PlaneTopBurnerL.Opacity;

        PlaneAirbrakeL.Opacity = 0.08 + 0.92 * brk;
        PlaneAirbrakeR.Opacity = PlaneAirbrakeL.Opacity;
        PlaneTopAirbrakeL.Opacity = brk > 0.02f ? (0.30 + 0.70 * brk) : 0.0;
        PlaneTopAirbrakeR.Opacity = PlaneTopAirbrakeL.Opacity;

        double revOp = rev > 0.02f ? (0.35 + 0.65 * rev) : 0.0;
        PlaneReverseL.Opacity = revOp;
        PlaneReverseR.Opacity = revOp;
        PlaneTopReverseL.Opacity = revOp;
        PlaneTopReverseR.Opacity = revOp;

        // Attached Plane Systems & Combat Functions
        PlaneRearGearGroup.Opacity = st.AirGearDown ? 0.95 : 0.0;
        PlaneRearVtolL.Opacity = st.AirVtolHover ? (st.Blink2Hz ? 0.95 : 0.55) : 0.0;
        PlaneRearVtolR.Opacity = PlaneRearVtolL.Opacity;
        PlaneTopVtolL.Opacity = PlaneRearVtolL.Opacity;
        PlaneTopVtolR.Opacity = PlaneRearVtolL.Opacity;

        PlaneRearBombBay.Opacity = (st.AirBombBayOpen || st.AirBombDropActive) ? 0.95 : 0.0;
        PlaneTopBomb.Opacity = st.AirBombDropActive ? (st.Blink2Hz ? 1.0 : 0.50) : (st.AirBombBayOpen ? 0.45 : 0.0);

        PlaneRearStealth.Opacity = st.AirStealthOn ? 0.85 : 0.0;
        PlaneTopStealth.Opacity = st.AirStealthOn ? 0.85 : 0.0;

        PlaneRearHeadlight.Opacity = st.AirHeadlightsOn ? 0.95 : 0.0;
        PlaneTopBeam.Opacity = st.AirHeadlightsOn ? 0.70 : 0.0;

        bool flash = st.AirFire && st.MuzzleFlashFrame;
        PlaneRearGunL.Opacity = flash ? 1.0 : (st.AirFire ? 0.35 : 0.0);
        PlaneRearGunR.Opacity = PlaneRearGunL.Opacity;
        PlaneTopGunL.Opacity = PlaneRearGunL.Opacity;
        PlaneTopGunR.Opacity = PlaneRearGunL.Opacity;
        PlaneTopTracerL.Opacity = st.AirFire ? 0.95 : 0.0;
        PlaneTopTracerR.Opacity = st.AirFire ? 0.95 : 0.0;

        PlaneRearJato.Opacity = st.AirRocketBoost ? (st.MuzzleFlashFrame ? 1.0 : 0.60) : 0.0;
        PlaneTopJato.Opacity = PlaneRearJato.Opacity;

        PlaneRearFlares.Opacity = st.AirFlareActive ? (st.MuzzleFlashFrame ? 1.0 : 0.45) : 0.0;
        PlaneTopFlares.Opacity = PlaneRearFlares.Opacity;

        PlaneTopLookBack.Opacity = st.AirLookBehind ? 0.95 : 0.0;
        PlaneTopHorn.Opacity = st.AirHorn ? 0.95 : 0.0;

        PlaneTopTargetReticle.Opacity = (st.AirTargetCamera || st.AirTargetFlashActive) ? 0.95 : 0.0;
        PlaneTopTargetTxt.Text = st.AirTargetLeft ? "<TGT" : (st.AirTargetRight ? "TGT>" : "LOCK");

        PlaneExitBorder.Stroke = st.AirExitHold ? BrushAmberBd : (st.AirFire ? BrushRedBd : new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)));
        PlaneCard.BorderBrush = st.AirExitHold ? BrushAmberBd : (st.AirFire ? BrushRedBd : BrushDefaultCardBd);

        // Bottom pills + Readout
        StylePill(PlanePillGear, PlanePillGearTxt, st.AirGearDown, BrushBlueBg, BrushBlueBd, BrushBlueFg, st.AirGearDown ? "GEAR:DN" : "GEAR:UP");
        StylePill(PlanePillVtol, PlanePillVtolTxt, st.AirVtolHover, BrushCyanBg, BrushCyanBd, BrushCyanFg, st.AirVtolHover ? "VTOL:HOV" : "VTOL:FWD");
        StylePill(PlanePillBomb, PlanePillBombTxt, st.AirBombBayOpen || st.AirBombDropActive, BrushAmberBg, BrushAmberBd, BrushAmberFg, st.AirBombBayOpen ? "BOMB:OPEN" : "BOMB:SHUT");
        StylePill(PlanePillStealth, PlanePillStealthTxt, st.AirStealthOn, BrushPurpleBg, BrushPurpleBd, BrushPurpleFg);
        StylePill(PlanePillLights, PlanePillLightsTxt, st.AirHeadlightsOn, BrushAmberBg, BrushAmberBd, BrushAmberFg);
        PlaneWeaponText.Text = $"WPN: {st.PlaneWeaponName}";

        PlaneRoutesText.Text =
            $"X->{DirectInputBridge.FormatTarget(pv.StickXTarget)} Tw->{DirectInputBridge.FormatTarget(pv.TwistTarget)} Pd->{DirectInputBridge.FormatTarget(pv.PedalsTarget)}";
        PlaneReadoutText.Text =
            $"P:{pv.Pitch:+0.00;-0.00;0} R:{pv.Roll:+0.00;-0.00;0} Y:{pv.Yaw:+0.00;-0.00;0} Thr:{thr * 100f:0}% Abk:{brk * 100f:0}% Rev:{rev * 100f:0}%";
        PlaneActiveFunctionsText.Text = st.AirActiveBadges.Count > 0
            ? $"Functions: {string.Join(" | ", st.AirActiveBadges)}"
            : "Functions: (idle)";
        PlaneActiveFunctionsText.Foreground = st.AirActiveBadges.Count > 0 ? BrushBlueFg : BrushPillIdleFg;
    }

    private void UpdateHeli(in PDI_HotasPreview pv, HotasConfig hotas, VehicleVisualizerState st)
    {
        // Roll (Rear View) + 2D Cyclic Stick Dot
        HeliRearRoll.Angle = Math.Clamp(pv.HeliRoll, -1f, 1f) * 40.0;
        HeliRollAngleText.Text = $"R:{pv.HeliRoll:+0.00;-0.00;+0.00}";

        double cx = 21.0 + Math.Clamp(pv.HeliRoll, -1f, 1f) * 14.0;
        double cy = 21.0 - Math.Clamp(pv.HeliPitch, -1f, 1f) * 14.0;
        Canvas.SetLeft(HeliCyclicDot, cx - 4.0);
        Canvas.SetTop(HeliCyclicDot, cy - 4.0);

        // Pitch (Side-Profile View: pull back = +HeliPitch -> nose pitches UP -> negative WPF clockwise angle)
        HeliSidePitchRotate.Angle = -Math.Clamp(pv.HeliPitch, -1f, 1f) * 32.0;
        HeliPitchAngleText.Text = $"P:{pv.HeliPitch:+0.00;-0.00;+0.00}";

        // Yaw + Spinning 4-Blade Rotor
        HeliTopYawRotate.Angle = Math.Clamp(pv.HeliYaw, -1f, 1f) * 36.0;
        HeliYawAngleText.Text = $"Y:{pv.HeliYaw:+0.00;-0.00;+0.00}";
        _rotorAngle = (_rotorAngle + 6.0 + Math.Clamp(pv.ThrottleLever, 0f, 1f) * 14.0) % 360.0;
        HeliRotorSpin.Angle = _rotorAngle;

        // Collective gauge + Hover deadband + Separate ASC / DSC meters
        const double gaugeTop = 1.0;
        const double gaugeHeight = 100.0;
        double hCenter = Math.Clamp(hotas.HeliHoverCenter, 0.1f, 0.9f);
        double hDead = Math.Clamp(hotas.HeliHoverDeadzone, 0f, 0.3f);
        double hoverY = gaugeTop + (1.0 - hCenter) * gaugeHeight;
        HeliHoverLine.Y1 = hoverY;
        HeliHoverLine.Y2 = hoverY;

        double bandTop = gaugeTop + (1.0 - Math.Min(1.0, hCenter + hDead)) * gaugeHeight;
        double bandBot = gaugeTop + (1.0 - Math.Max(0.0, hCenter - hDead)) * gaugeHeight;
        Canvas.SetTop(HeliHoverBandRect, bandTop);
        HeliHoverBandRect.Height = Math.Max(2.0, bandBot - bandTop);

        float asc = Math.Clamp(pv.HeliAscend, 0f, 1f);
        float dsc = Math.Clamp(pv.HeliDescend, 0f, 1f);
        double hAscPx = asc * Math.Max(0.0, hoverY - gaugeTop);
        Canvas.SetTop(HeliAscendFill, hoverY - hAscPx);
        HeliAscendFill.Height = hAscPx;

        double hDescPx = dsc * Math.Max(0.0, (gaugeTop + gaugeHeight) - hoverY);
        Canvas.SetTop(HeliDescendFill, hoverY);
        HeliDescendFill.Height = hDescPx;

        double hLeverY = gaugeTop + (1.0 - Math.Clamp(pv.ThrottleLever, 0f, 1f)) * gaugeHeight;
        Canvas.SetTop(HeliLeverCaret, hLeverY - 2.0);
        float hColl = asc > 0f ? asc : -dsc;
        HeliCollPct.Text = $"{hColl:+0.00;-0.00;0.00}";

        if (asc > 0.01f)
            StylePill(HeliCollModePill, HeliCollModeText, true, BrushGreenBg, BrushGreenBd, BrushGreenFg, "ASCEND");
        else if (dsc > 0.01f)
            StylePill(HeliCollModePill, HeliCollModeText, true, BrushRedBg, BrushRedBd, BrushRedFg, "DESCEND");
        else
            StylePill(HeliCollModePill, HeliCollModeText, false, BrushPillIdleBg, BrushPillIdleBd, BrushPillIdleFg, "HOVER");

        HeliAscMiniBar.Value = asc;
        HeliDscMiniBar.Value = dsc;
        HeliAscPct.Text = $"{asc * 100f:0}%";
        HeliDscPct.Text = $"{dsc * 100f:0}%";

        // Attached Helicopter Functions across Rear + Side-Profile + Top-Down views
        HeliRearLight.Opacity = st.AirHeadlightsOn ? 0.95 : 0.0;
        HeliSideBeam.Opacity = st.AirHeadlightsOn ? 0.72 : 0.0;
        HeliTopBeam.Opacity = st.AirHeadlightsOn ? 0.72 : 0.0;

        HeliRearStealth.Opacity = st.AirStealthOn ? 0.85 : 0.0;
        HeliSideStealth.Opacity = st.AirStealthOn ? 0.85 : 0.0;
        HeliTopStealth.Opacity = st.AirStealthOn ? 0.85 : 0.0;

        HeliRearGear.Opacity = st.AirGearDown ? 0.95 : 0.0;
        HeliSideGear.Opacity = st.AirGearDown ? 0.95 : 0.0;

        HeliSideHookGroup.Opacity = st.AirHookDeployed ? 0.95 : 0.0;
        HeliSideBombBay.Opacity = (st.AirBombBayOpen || st.AirBombDropActive) ? 0.95 : 0.0;
        HeliSideBomb.Opacity = st.AirBombDropActive ? (st.Blink2Hz ? 1.0 : 0.50) : (st.AirBombBayOpen ? 0.45 : 0.0);

        bool flash = st.AirFire && st.MuzzleFlashFrame;
        HeliSideGunFlash.Opacity = flash ? 1.0 : (st.AirFire ? 0.35 : 0.0);
        HeliSideTracer.Opacity = st.AirFire ? 0.95 : 0.0;
        HeliTopGunL.Opacity = HeliSideGunFlash.Opacity;
        HeliTopGunR.Opacity = HeliSideGunFlash.Opacity;

        HeliSideFlares.Opacity = st.AirFlareActive ? (st.MuzzleFlashFrame ? 1.0 : 0.45) : 0.0;
        HeliTopFlares.Opacity = HeliSideFlares.Opacity;
        HeliSideBoost.Opacity = st.AirRocketBoost ? (st.MuzzleFlashFrame ? 1.0 : 0.60) : 0.0;
        HeliSideHorn.Opacity = st.AirHorn ? 0.95 : 0.0;
        HeliTopLookBack.Opacity = st.AirLookBehind ? 0.95 : 0.0;

        HeliTopTargetReticle.Opacity = (st.AirTargetCamera || st.AirTargetFlashActive) ? 0.95 : 0.0;
        HeliTopTargetTxt.Text = st.AirTargetLeft ? "<TGT" : (st.AirTargetRight ? "TGT>" : "LOCK");

        HeliExitBorder.Opacity = st.AirExitHold ? 0.95 : 0.0;
        HeliCard.BorderBrush = st.AirExitHold ? BrushAmberBd : (st.AirFire ? BrushRedBd : BrushDefaultCardBd);

        // Bottom pills + Readout
        StylePill(HeliPillLights, HeliPillLightsTxt, st.AirHeadlightsOn, BrushAmberBg, BrushAmberBd, BrushAmberFg);
        StylePill(HeliPillHook, HeliPillHookTxt, st.AirHookDeployed, BrushAmberBg, BrushAmberBd, BrushAmberFg, st.AirHookDeployed ? "HOOK:OUT" : "HOOK:IN");
        StylePill(HeliPillStealth, HeliPillStealthTxt, st.AirStealthOn, BrushPurpleBg, BrushPurpleBd, BrushPurpleFg);
        StylePill(HeliPillBomb, HeliPillBombTxt, st.AirBombBayOpen || st.AirBombDropActive, BrushAmberBg, BrushAmberBd, BrushAmberFg, st.AirBombBayOpen ? "BOMB:OPEN" : "BOMB:SHUT");
        StylePill(HeliPillGear, HeliPillGearTxt, st.AirGearDown, BrushGreenBg, BrushGreenBd, BrushGreenFg, st.AirGearDown ? "GEAR:DN" : "GEAR:UP");
        HeliWeaponText.Text = $"WPN: {st.HeliWeaponName}";

        HeliRoutesText.Text =
            $"X->{DirectInputBridge.FormatTarget(pv.HeliStickXTarget)} Tw->{DirectInputBridge.FormatTarget(pv.HeliTwistTarget)} Pd->{DirectInputBridge.FormatTarget(pv.HeliPedalsTarget)}";
        HeliReadoutText.Text =
            $"P:{pv.HeliPitch:+0.00;-0.00;0} R:{pv.HeliRoll:+0.00;-0.00;0} Y:{pv.HeliYaw:+0.00;-0.00;0} Asc:{asc * 100f:0}% Dsc:{dsc * 100f:0}%";
        HeliActiveFunctionsText.Text = st.AirActiveBadges.Count > 0
            ? $"Functions: {string.Join(" | ", st.AirActiveBadges)}"
            : "Functions: (idle)";
        HeliActiveFunctionsText.Foreground = st.AirActiveBadges.Count > 0 ? BrushGreenFg : BrushPillIdleFg;
    }
}
