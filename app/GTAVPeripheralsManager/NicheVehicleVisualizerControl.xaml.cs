using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;

namespace GTAVPeripheralsManager;

public partial class NicheVehicleVisualizerControl : UserControl
{
    private string _vehicleKind = "Motorcycle";
    private bool _prevTransformDown;
    private bool _hasTransformSample;

    private static readonly SolidColorBrush BrushIdleBg = new(Color.FromRgb(0x1E, 0x29, 0x3B));
    private static readonly SolidColorBrush BrushIdleBd = new(Color.FromRgb(0x33, 0x41, 0x55));
    private static readonly SolidColorBrush BrushIdleFg = new(Color.FromRgb(0x94, 0xA3, 0xB8));

    private static readonly SolidColorBrush BrushGreenBg = new(Color.FromRgb(0x06, 0x4E, 0x3B));
    private static readonly SolidColorBrush BrushGreenBd = new(Color.FromRgb(0x10, 0xB9, 0x81));
    private static readonly SolidColorBrush BrushGreenFg = new(Color.FromRgb(0x6E, 0xE7, 0xB7));

    private static readonly SolidColorBrush BrushAmberBg = new(Color.FromRgb(0x45, 0x27, 0x08));
    private static readonly SolidColorBrush BrushAmberBd = new(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly SolidColorBrush BrushAmberFg = new(Color.FromRgb(0xFD, 0xE6, 0x8A));

    private static readonly SolidColorBrush BrushCyanBg = new(Color.FromRgb(0x0C, 0x3B, 0x4E));
    private static readonly SolidColorBrush BrushCyanBd = new(Color.FromRgb(0x22, 0xD3, 0xEE));
    private static readonly SolidColorBrush BrushCyanFg = new(Color.FromRgb(0xA5, 0xF3, 0xFC));

    private static readonly SolidColorBrush BrushPurpleBg = new(Color.FromRgb(0x3B, 0x14, 0x54));
    private static readonly SolidColorBrush BrushPurpleBd = new(Color.FromRgb(0xA8, 0x55, 0xF7));
    private static readonly SolidColorBrush BrushPurpleFg = new(Color.FromRgb(0xE9, 0xD5, 0xFF));

    private static readonly SolidColorBrush BrushRedBg = new(Color.FromRgb(0x45, 0x12, 0x16));
    private static readonly SolidColorBrush BrushRedBd = new(Color.FromRgb(0xEF, 0x44, 0x44));
    private static readonly SolidColorBrush BrushRedFg = new(Color.FromRgb(0xFC, 0xA5, 0xA5));

    public string VehicleKind
    {
        get => _vehicleKind;
        set
        {
            _vehicleKind = value ?? "Motorcycle";
            ApplyKind();
        }
    }

    public bool IsAlternateStatePreview => ModePreviewToggle.IsChecked == true;
    public void SetAlternateStatePreview(bool alt) => ModePreviewToggle.IsChecked = alt;

    public NicheVehicleVisualizerControl()
    {
        InitializeComponent();
        ApplyKind();
    }

    private void ApplyKind()
    {
        _prevTransformDown = false;
        _hasTransformSample = false;
        if (MotoPanel == null) return;
        MotoPanel.Visibility = _vehicleKind == "Motorcycle" ? Visibility.Visible : Visibility.Collapsed;
        BicyclePanel.Visibility = _vehicleKind == "Bicycle" ? Visibility.Visible : Visibility.Collapsed;
        bool isTransforming = _vehicleKind is "FlyingHybrid" or "Submarine";
        bool altMode = ModePreviewToggle.IsChecked == true;
        GroundCarViz.Visibility = (isTransforming && !altMode) ? Visibility.Visible : Visibility.Collapsed;
        FlyingHybridPanel.Visibility = (_vehicleKind == "FlyingHybrid" && altMode) ? Visibility.Visible : Visibility.Collapsed;
        BoatPanel.Visibility = _vehicleKind == "Boat" ? Visibility.Visible : Visibility.Collapsed;
        SubmarinePanel.Visibility = (_vehicleKind == "Submarine" && altMode) ? Visibility.Visible : Visibility.Collapsed;

        ModePreviewToggle.Visibility = (_vehicleKind is "FlyingHybrid" or "Submarine")
            ? Visibility.Visible
            : Visibility.Collapsed;

        switch (_vehicleKind)
        {
            case "Motorcycle":
                TitleText.Text = "MOTORCYCLES & QUADS";
                SubtitleText.Text = "Wheel Handlebar Steer + Pedals + Hybrid HOTAS Lean / Wheelies";
                break;
            case "Bicycle":
                TitleText.Text = "BICYCLES & BMX";
                SubtitleText.Text = "Wheel Handlebar + Gas Pedal Cadence + Bunny Hop + HOTAS Lean";
                break;
            case "FlyingHybrid":
                TitleText.Text = "FLYING CARS & BIKES";
                SubtitleText.Text = "Deluxo, Oppressor Mk I & II (Road <-> Hover / Flight Handoff)";
                ModePreviewToggle.Content = "Preview: Hover / Flight";
                break;
            case "Boat":
                TitleText.Text = "BOATS & JET SKIS";
                SubtitleText.Text = "Helm Steering + Pedals + Hybrid HOTAS Bow Trim";
                break;
            case "Submarine":
                TitleText.Text = "SUBMARINES & SUBMERSIBLES";
                SubtitleText.Text = "Kraken, Avisa, Kosatka, Stromberg & Toreador";
                ModePreviewToggle.Content = "Preview: Underwater";
                break;
        }
    }

    private static void StylePill(Border border, TextBlock txt, bool active,
        SolidColorBrush bg, SolidColorBrush bd, SolidColorBrush fg, string? label = null)
    {
        if (label != null) txt.Text = label;
        border.Background = active ? bg : BrushIdleBg;
        border.BorderBrush = active ? bd : BrushIdleBd;
        txt.Foreground = active ? fg : BrushIdleFg;
    }

    public void UpdateState(in PDI_HotasPreview pv, HotasConfig hotas, VehicleVisualizerState st)
    {
        float steer = Math.Clamp((st.CarSteer - 0.5f) * 2f, -1f, 1f);
        float stickPitch = pv.HeliPitch; // -1 = push fwd/tuck/dive, +1 = pull back/wheelie/pitch up
        float stickRoll = pv.HeliRoll;
        float stickYaw = pv.HeliYaw;
        float hotasThr = Math.Clamp(Math.Max(pv.HeliAscend, pv.PlaneThrust), 0f, 1f);
        float hotasRev = Math.Clamp(Math.Max(pv.HeliDescend, pv.PlaneBrake), 0f, 1f);

        switch (_vehicleKind)
        {
            case "Motorcycle":
                UpdateMotorcycle(hotas, st, steer, stickPitch);
                break;
            case "Bicycle":
                UpdateBicycle(hotas, st, steer, stickPitch);
                break;
            case "FlyingHybrid":
                UpdateFlyingHybrid(hotas, st, steer, stickPitch, stickRoll, stickYaw, hotasThr);
                break;
            case "Boat":
                UpdateBoat(hotas, st, steer, stickPitch, stickRoll, hotasThr, hotasRev);
                break;
            case "Submarine":
                UpdateSubmarine(hotas, st, steer, stickPitch, stickRoll, stickYaw, hotasThr);
                break;
        }
    }

    private void UpdateMotorcycle(HotasConfig hotas, VehicleVisualizerState st, float steer, float stickPitch)
    {
        StylePill(OwnerPill, OwnerPillText, true, BrushGreenBg, BrushGreenBd, BrushGreenFg, "WHEEL");
        StylePill(HybridAssistPill, HybridAssistText, hotas.BikeHotasLean, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            hotas.BikeHotasLean ? "HOTAS LEAN: ON" : "HOTAS LEAN: OFF");

        double deg = steer * (st.SteerAngleBike * 0.5);
        MotoBarRotate.Angle = deg;
        MotoSteerText.Text = $"{deg:+0;-0;0} deg";

        float lean = hotas.BikeHotasLean ? stickPitch : 0f;
        if (st.CarPitchUp) lean = Math.Min(1f, lean + 0.85f);
        if (st.CarPitchDown) lean = Math.Max(-1f, lean - 0.85f);
        // Negative RotateTransform raises front wheel on our right-facing bike profile
        MotoLeanRotate.Angle = -lean * 26.0;
        MotoLeanStateText.Text = lean > 0.15f ? "WHEELIE / PULL" : (lean < -0.15f ? "TUCK / STOPPIE" : "LEVEL");

        MotoThrFill.Height = Math.Clamp(st.CarDriveThrust, 0f, 1f) * 96.0;
        MotoBrkFill.Height = Math.Clamp(st.CarBrakeEffective, 0f, 1f) * 96.0;
        MotoThrPct.Text = $"{st.CarDriveThrust * 100f:0}%";
        MotoBrkPct.Text = $"{st.CarBrakeEffective * 100f:0}%";

        MotoLeanFill.Height = 6 + Math.Abs(lean) * 42.0;
        MotoLeanVal.Text = $"{lean:+0.00;-0.00;0.00}";

        MotoBeam.Opacity = st.CarHeadlightMode > 0 ? 0.75 : 0.0;
        MotoBrakeLamp.Opacity = st.CarBrakeEffective > 0.02f ? 1.0 : 0.2;
        MotoBoostFlame.Opacity = st.CarBoost ? (st.MuzzleFlashFrame ? 1.0 : 0.6) : 0.0;
        MotoWeaponLaser.Opacity = st.CarFire ? 0.95 : 0.0;

        StylePill(MotoPillGear, MotoPillGearTxt, st.CarGearLabel != "D", BrushAmberBg, BrushAmberBd, BrushAmberFg, $"GEAR: {st.CarGearLabel}");
        StylePill(MotoPillLight, MotoPillLightTxt, st.CarHeadlightMode > 0, BrushAmberBg, BrushAmberBd, BrushAmberFg);
        StylePill(MotoPillMeleeL, (TextBlock)MotoPillMeleeL.Child, st.CarMeleeLeftActive, BrushRedBg, BrushRedBd, BrushRedFg);
        StylePill(MotoPillMeleeR, (TextBlock)MotoPillMeleeR.Child, st.CarMeleeRightActive, BrushRedBg, BrushRedBd, BrushRedFg);
        StylePill(MotoPillBoost, (TextBlock)MotoPillBoost.Child, st.CarBoost, BrushCyanBg, BrushCyanBd, BrushCyanFg);
    }

    private void UpdateBicycle(HotasConfig hotas, VehicleVisualizerState st, float steer, float stickPitch)
    {
        StylePill(OwnerPill, OwnerPillText, true, BrushGreenBg, BrushGreenBd, BrushGreenFg, "WHEEL");
        StylePill(HybridAssistPill, HybridAssistText, hotas.BicycleHotasLean, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            hotas.BicycleHotasLean ? "HOTAS LEAN: ON" : "HOTAS LEAN: OFF");

        double deg = steer * (st.SteerAngleBike * 0.5);
        BikeBarRotate.Angle = deg;
        BikeSteerText.Text = $"{deg:+0;-0;0} deg";

        float lean = hotas.BicycleHotasLean ? stickPitch : 0f;
        if (st.CarPitchUp) lean = Math.Min(1f, lean + 0.85f);
        if (st.CarPitchDown) lean = Math.Max(-1f, lean - 0.85f);
        BikeLeanRotate.Angle = -lean * 24.0;
        bool hopping = st.CarHandbrakeEffective > 0.1f;
        BikeHopTranslate.Y = hopping ? -14.0 : 0.0;

        bool sprinting = st.CarThrottle > 0.85f;
        BikeStateText.Text = hopping ? "BUNNY HOP!" : (sprinting ? "SPRINTING" : (st.CarThrottle > 0.05f ? "PEDALING" : "COAST"));
        BikePedalFill.Height = Math.Clamp(st.CarThrottle, 0f, 1f) * 96.0;
        BikeBrakeFill.Height = Math.Clamp(st.CarBrake, 0f, 1f) * 96.0;
        BikePedalPct.Text = $"{st.CarThrottle * 100f:0}%";
        BikeBrakePct.Text = $"{st.CarBrake * 100f:0}%";
        BikeLeanFill.Height = 6 + Math.Abs(lean) * 42.0;
        BikeLeanVal.Text = $"{lean:+0.00;-0.00;0.00}";
        BikeBeam.Opacity = st.CarHeadlightMode > 0 ? 0.7 : 0.0;

        StylePill(BikePillSprint, (TextBlock)BikePillSprint.Child, sprinting, BrushGreenBg, BrushGreenBd, BrushGreenFg);
        StylePill(BikePillHop, (TextBlock)BikePillHop.Child, hopping, BrushAmberBg, BrushAmberBd, BrushAmberFg);
        StylePill(BikePillDuck, (TextBlock)BikePillDuck.Child, st.CarDuck || lean < -0.25f, BrushCyanBg, BrushCyanBd, BrushCyanFg);
        StylePill(BikePillLight, (TextBlock)BikePillLight.Child, st.CarHeadlightMode > 0, BrushAmberBg, BrushAmberBd, BrushAmberFg);
    }

    private void ApplyFlyingHybridTransformVisual(bool previewFlight, float steer, float effRoll, bool blink2Hz)
    {
        FlyHybStateTxt.Text = previewFlight ? "HOVER / FLIGHT STATE" : "GROUND DRIVING STATE";
        FlyHybStateTxt.Foreground = previewFlight ? BrushCyanFg : BrushAmberFg;
        FlyHybChassisRect.Stroke = previewFlight ? BrushCyanBd : BrushIdleFg;
        double wheelOp = previewFlight ? 0.0 : 1.0;
        FlyHybWheelFL.Opacity = wheelOp;
        FlyHybWheelFR.Opacity = wheelOp;
        FlyHybWheelRL.Opacity = wheelOp;
        FlyHybWheelRR.Opacity = wheelOp;
        FlyHybWheelFLAngle.Angle = steer * 30.0;
        FlyHybWheelFRAngle.Angle = steer * 30.0;
        FlyHybWingL.Opacity = previewFlight ? 0.95 : 0.0;
        FlyHybWingR.Opacity = previewFlight ? 0.95 : 0.0;
        double podOp = previewFlight ? (blink2Hz ? 0.95 : 0.65) : 0.0;
        FlyHybPodFL.Opacity = podOp;
        FlyHybPodFR.Opacity = podOp;
        FlyHybPodRL.Opacity = podOp;
        FlyHybPodRR.Opacity = podOp;
        FlyHybScale.ScaleX = previewFlight ? 1.07 : 1.0;
        FlyHybScale.ScaleY = previewFlight ? 1.07 : 1.0;
        FlyHybRollRotate.Angle = previewFlight ? (effRoll * 32.0) : 0.0;
    }

    private void ApplySubmarineTransformVisual(bool underwater, float effPitch, bool lights, float brk, bool boost, bool muzzleFlashFrame)
    {
        SubRoadGroup.Visibility = underwater ? Visibility.Collapsed : Visibility.Visible;
        SubSubmergedGroup.Visibility = underwater ? Visibility.Visible : Visibility.Collapsed;
        SubStateText.Text = underwater ? "SUBMERGED DIVE STATE" : "SURFACE / ROAD STATE";
        SubStateText.Foreground = underwater ? BrushCyanFg : BrushAmberFg;
        SubPitchRotate.Angle = underwater ? (-effPitch * 22.0) : 0.0;
        SubRoadBeam.Opacity = (!underwater && lights) ? 0.75 : 0.0;
        SubRoadBrakeLamp.Opacity = (!underwater && brk > 0.02f) ? 1.0 : 0.2;
        SubRoadBoostFlame.Opacity = (!underwater && boost) ? (muzzleFlashFrame ? 1.0 : 0.6) : 0.0;
    }

    private void UpdateFlyingHybrid(HotasConfig hotas, VehicleVisualizerState st, float steer,
        float stickPitch, float stickRoll, float stickYaw, float hotasThr)
    {
        bool previewFlight = ModePreviewToggle.IsChecked == true || st.CarHoverTransform || st.AirVehicleTransform;
        string mode = hotas.FlyingCarMode;
        bool useHotas = mode == "HOTAS" || (mode == "AutoHandoff" && previewFlight);
        bool isHybrid = mode == "Hybrid";

        StylePill(OwnerPill, OwnerPillText, true,
            isHybrid ? BrushPurpleBg : (useHotas ? BrushCyanBg : BrushGreenBg),
            isHybrid ? BrushPurpleBd : (useHotas ? BrushCyanBd : BrushGreenBd),
            isHybrid ? BrushPurpleFg : (useHotas ? BrushCyanFg : BrushGreenFg),
            isHybrid ? "HYBRID (BOTH)" : (useHotas ? "OWNER: HOTAS" : "OWNER: WHEEL"));
        StylePill(HybridAssistPill, HybridAssistText, previewFlight, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            previewFlight ? "STATE: FLIGHT" : "STATE: ROAD");

        float effRoll = (useHotas || isHybrid) ? stickRoll : steer;
        float effPitch = (useHotas || isHybrid) ? stickPitch : (st.CarPitchUp ? 0.8f : (st.CarPitchDown ? -0.8f : 0f));
        float effThr = useHotas ? hotasThr : (isHybrid ? Math.Max(hotasThr, st.CarDriveThrust) : st.CarDriveThrust);
        float effYaw = (useHotas || isHybrid) ? stickYaw : steer;

        ApplyFlyingHybridTransformVisual(previewFlight, steer, effRoll, st.Blink2Hz);
        Canvas.SetLeft(FlyHybStickDot, 42 + Math.Clamp(effRoll, -1f, 1f) * 34.0);
        Canvas.SetTop(FlyHybStickDot, 42 + Math.Clamp(effPitch, -1f, 1f) * 34.0);
        FlyHybAttText.Text = $"P:{effPitch:+0.00;-0.00;0.00} R:{effRoll:+0.00;-0.00;0.00}";

        FlyHybThrFill.Height = Math.Clamp(effThr, 0f, 1f) * 96.0;
        FlyHybThrPct.Text = $"{effThr * 100f:0}%";
        FlyHybYawFill.Height = 6 + Math.Abs(effYaw) * 42.0;
        FlyHybYawVal.Text = $"{effYaw:+0.00;-0.00;0.00}";

        bool boosting = st.CarBoost || st.AirRocketBoost;
        bool firing = st.CarFire || st.AirFire;
        FlyHybFlame.Opacity = boosting ? (st.MuzzleFlashFrame ? 1.0 : 0.6) : 0.0;
        FlyHybGunL.Opacity = firing ? 0.95 : 0.0;
        FlyHybGunR.Opacity = firing ? 0.95 : 0.0;

        StylePill(FlyHybPillTransform, FlyHybPillTransformTxt, previewFlight, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            previewFlight ? "MODE:FLIGHT" : "MODE:ROAD");
        StylePill(FlyHybPillBoost, (TextBlock)FlyHybPillBoost.Child, boosting, BrushCyanBg, BrushCyanBd, BrushCyanFg);
        StylePill(FlyHybPillFire, (TextBlock)FlyHybPillFire.Child, firing, BrushRedBg, BrushRedBd, BrushRedFg);
        StylePill(FlyHybPillFlare, (TextBlock)FlyHybPillFlare.Child, st.AirFlareActive, BrushAmberBg, BrushAmberBd, BrushAmberFg);
    }

    private void UpdateBoat(HotasConfig hotas, VehicleVisualizerState st, float steer,
        float stickPitch, float stickRoll, float hotasThr, float hotasRev)
    {
        bool useHotas = hotas.BoatMode == "HOTAS";
        bool hybridTrim = !useHotas && (hotas.BoatHotasTrim || hotas.BoatHotasThrottle);

        StylePill(OwnerPill, OwnerPillText, true,
            useHotas ? BrushCyanBg : BrushGreenBg,
            useHotas ? BrushCyanBd : BrushGreenBd,
            useHotas ? BrushCyanFg : BrushGreenFg,
            useHotas ? "OWNER: HOTAS" : "OWNER: WHEEL");
        StylePill(HybridAssistPill, HybridAssistText, hybridTrim, BrushPurpleBg, BrushPurpleBd, BrushPurpleFg,
            hybridTrim ? "HYBRID TRIM: ON" : "HYBRID TRIM: OFF");

        float effSteer = useHotas ? stickRoll : steer;
        double helmDeg = effSteer * (st.SteerAngleBoat * 0.5);
        BoatHelmRotate.Angle = helmDeg;
        BoatSteerText.Text = $"{helmDeg:+0;-0;0} deg";

        float trim = (useHotas || hotas.BoatHotasTrim) ? stickPitch : 0f;
        if (st.CarPitchUp) trim = Math.Min(1f, trim + 0.8f);
        if (st.CarPitchDown) trim = Math.Max(-1f, trim - 0.8f);
        BoatTrimRotate.Angle = -trim * 18.0;
        BoatTrimStateText.Text = trim > 0.15f ? "BOW UP (SKIM)" : (trim < -0.15f ? "BOW DOWN" : "TRIM: LEVEL");

        float pwr = useHotas ? hotasThr : (hotas.BoatHotasThrottle ? Math.Max(st.CarDriveThrust, hotasThr) : st.CarDriveThrust);
        float rev = useHotas ? hotasRev : (hotas.BoatHotasThrottle ? Math.Max(st.CarBrakeEffective, hotasRev) : st.CarBrakeEffective);
        BoatThrFill.Height = Math.Clamp(pwr, 0f, 1f) * 96.0;
        BoatRevFill.Height = Math.Clamp(rev, 0f, 1f) * 96.0;
        BoatThrPct.Text = $"{pwr * 100f:0}%";
        BoatRevPct.Text = $"{rev * 100f:0}%";
        BoatTrimFill.Height = 6 + Math.Abs(trim) * 42.0;
        BoatTrimVal.Text = $"{trim:+0.00;-0.00;0.00}";

        BoatWake.Opacity = 0.15 + Math.Max(pwr, rev) * 0.85;
        BoatBeam.Opacity = st.CarHeadlightMode > 0 ? 0.72 : 0.0;
        BoatGunLine.Opacity = st.CarFire ? 0.95 : 0.0;

        StylePill(BoatPillLight, (TextBlock)BoatPillLight.Child, st.CarHeadlightMode > 0, BrushAmberBg, BrushAmberBd, BrushAmberFg);
        StylePill(BoatPillFire, (TextBlock)BoatPillFire.Child, st.CarFire, BrushRedBg, BrushRedBd, BrushRedFg);
        StylePill(BoatPillHorn, (TextBlock)BoatPillHorn.Child, st.CarHorn, BrushCyanBg, BrushCyanBd, BrushCyanFg);
    }

    private void UpdateSubmarine(HotasConfig hotas, VehicleVisualizerState st, float steer,
        float stickPitch, float stickRoll, float stickYaw, float hotasThr)
    {
        bool underwater = ModePreviewToggle.IsChecked == true || hotas.SubmersibleCarMode == "HOTAS";
        bool useHotas = hotas.SubmarineMode == "HOTAS" ||
                        (underwater && hotas.SubmersibleCarMode is "AutoHandoff" or "HOTAS");
        bool isHybrid = hotas.SubmersibleCarMode == "Hybrid";

        StylePill(OwnerPill, OwnerPillText, true,
            isHybrid ? BrushPurpleBg : (useHotas ? BrushCyanBg : BrushGreenBg),
            isHybrid ? BrushPurpleBd : (useHotas ? BrushCyanBd : BrushGreenBd),
            isHybrid ? BrushPurpleFg : (useHotas ? BrushCyanFg : BrushGreenFg),
            isHybrid ? "HYBRID (BOTH)" : (useHotas ? "OWNER: HOTAS" : "OWNER: WHEEL"));
        StylePill(HybridAssistPill, HybridAssistText, underwater, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            underwater ? "UNDERWATER" : "SURFACE / ROAD");

        float effPitch = (useHotas || isHybrid) ? stickPitch : (st.CarPitchUp ? 0.7f : (st.CarPitchDown ? -0.7f : 0f));
        float effTurn = (useHotas || isHybrid) ? stickRoll : steer;
        bool lights = st.AirHeadlightsOn || st.CarHeadlightMode > 0;
        bool firing = st.AirFire || st.CarFire;
        bool boosting = st.AirRocketBoost || st.CarBoost;
        ApplySubmarineTransformVisual(underwater, effPitch, lights, st.CarBrakeEffective, boosting, st.MuzzleFlashFrame);

        Canvas.SetLeft(SubStickDot, 42 + Math.Clamp(effTurn, -1f, 1f) * 34.0);
        Canvas.SetTop(SubStickDot, 42 + Math.Clamp(effPitch, -1f, 1f) * 34.0);
        SubAttText.Text = $"P:{effPitch:+0.00;-0.00;0.00} T:{effTurn:+0.00;-0.00;0.00}";

        bool ascend = st.AirSubAscend || st.CarSubAscend || stickYaw > 0.15f;
        bool descend = st.AirSubDescend || st.CarSubDescend || stickYaw < -0.15f;
        float depthAxis = Math.Clamp(stickYaw + (ascend ? 0.65f : 0f) - (descend ? 0.65f : 0f), -1f, 1f);
        float pwr = useHotas ? hotasThr : (isHybrid ? Math.Max(hotasThr, st.CarDriveThrust) : st.CarDriveThrust);

        SubThrFill.Height = Math.Clamp(pwr, 0f, 1f) * 96.0;
        SubThrPct.Text = $"{pwr * 100f:0}%";
        SubDepthFill.Height = 6 + Math.Abs(depthAxis) * 42.0;
        SubDepthVal.Text = $"{depthAxis:+0.00;-0.00;0.00}";

        SubBeam.Opacity = lights ? 0.78 : 0.0;
        SubTorpedoLine.Opacity = firing ? 0.95 : 0.0;
        SubPropFlame.Opacity = pwr > 0.05f || boosting ? (st.MuzzleFlashFrame ? 1.0 : 0.55) : 0.0;

        StylePill(SubPillTransform, SubPillTransformTxt, underwater, BrushCyanBg, BrushCyanBd, BrushCyanFg,
            underwater ? "SUB:ON" : "SUB:OFF");
        StylePill(SubPillAscend, (TextBlock)SubPillAscend.Child, ascend, BrushGreenBg, BrushGreenBd, BrushGreenFg);
        StylePill(SubPillDescend, (TextBlock)SubPillDescend.Child, descend, BrushAmberBg, BrushAmberBd, BrushAmberFg);
        StylePill(SubPillFire, (TextBlock)SubPillFire.Child, firing, BrushRedBg, BrushRedBd, BrushRedFg);
        StylePill(SubPillBoost, (TextBlock)SubPillBoost.Child, boosting, BrushCyanBg, BrushCyanBd, BrushCyanFg);
    }

    public void UpdateFreeform(in PDI_VehicleEval ev, PeripheralsConfig cfg, VehicleVisualizerState st)
    {
        Models.VehicleKind vk = _vehicleKind switch
        {
            "Motorcycle" => Models.VehicleKind.Motorcycle,
            "Bicycle" => Models.VehicleKind.Bicycle,
            "FlyingHybrid" => Models.VehicleKind.FlyingHybrid,
            "Boat" => Models.VehicleKind.Boat,
            "Submarine" => Models.VehicleKind.Submarine,
            _ => Models.VehicleKind.Motorcycle
        };
        var prof = cfg.GetVehicle(vk);
        int activeAxes = 0;
        for (int s = 0; s < 16; s++)
            if (ev.IsAxisActive(s)) activeAxes++;

        StylePill(OwnerPill, OwnerPillText, activeAxes > 0, BrushBlueBg, BrushBlueBd, BrushBlueFg,
            $"AXES: {activeAxes} BOUND");

        float steer = Math.Clamp(ev.Steer, -1f, 1f);
        float thr = Math.Clamp(Math.Max(ev.Throttle, ev.ThrustUp), 0f, 1f);
        bool frontBrkBtn = ev.IsActionActive(82);
        bool rearBrkBtn = ev.IsActionActive(83);
        float brk = Math.Clamp(Math.Max(Math.Max(ev.Brake, ev.BrakeDown), (frontBrkBtn || rearBrkBtn) ? 1f : 0f), 0f, 1f);
        bool fire = ev.IsActionActive(0) || st.CarFire;
        bool boost = ev.IsActionActive(9) || st.CarBoost;
        bool lights = ev.IsActionActive(20) || st.CarHeadlightMode > 0;
        bool horn = ev.IsActionActive(19) || st.CarHorn;
        bool pitchUp = ev.IsActionActive(52);
        bool pitchDn = ev.IsActionActive(53);

        bool transformDown = ev.IsActionActive(13);
        bool transformEdge = _hasTransformSample && transformDown && !_prevTransformDown;
        _prevTransformDown = transformDown;
        _hasTransformSample = true;
        if (transformEdge && _vehicleKind is "FlyingHybrid" or "Submarine")
        {
            ModePreviewToggle.IsChecked = !(ModePreviewToggle.IsChecked == true);
        }

        switch (_vehicleKind)
        {
            case "Motorcycle":
            {
                float lean = ev.IsAxisActive(11) ? ev.LeanPitch : (ev.IsAxisActive(5) ? ev.Pitch : 0f);
                if (pitchUp) lean = Math.Min(1f, lean + 0.85f);
                if (pitchDn) lean = Math.Max(-1f, lean - 0.85f);
                StylePill(HybridAssistPill, HybridAssistText, prof.GetAxis("LeanPitch")?.IsBound == true,
                    BrushCyanBg, BrushCyanBd, BrushCyanFg,
                    prof.GetAxis("LeanPitch")?.IsBound == true ? $"LEAN: {prof.GetAxis("LeanPitch")!.DeviceTag}:{prof.GetAxis("LeanPitch")!.AxisName}" : $"LOCK: {prof.SteerLockDegrees:0}°");
                double deg = steer * 45.0;
                MotoBarRotate.Angle = deg;
                MotoSteerText.Text = $"{steer * 100f:+0;-0;0}% (Lock {prof.SteerLockDegrees:0}°)";
                MotoLeanRotate.Angle = -lean * 26.0;
                MotoLeanStateText.Text = lean > 0.15f ? "WHEELIE / PULL" : (lean < -0.15f ? "TUCK / STOPPIE" : "LEVEL");
                MotoThrFill.Height = thr * 96.0;
                MotoBrkFill.Height = brk * 96.0;
                MotoThrPct.Text = $"{thr * 100f:0}%";
                MotoBrkPct.Text = $"{brk * 100f:0}%";
                MotoLeanFill.Height = 6 + Math.Abs(lean) * 42.0;
                MotoLeanVal.Text = $"{lean:+0.00;-0.00;0.00}";
                MotoBeam.Opacity = lights ? 0.75 : 0.0;
                MotoBrakeLamp.Opacity = brk > 0.02f ? 1.0 : 0.2;
                MotoBoostFlame.Opacity = boost ? (st.MuzzleFlashFrame ? 1.0 : 0.6) : 0.0;
                MotoWeaponLaser.Opacity = fire ? 0.95 : 0.0;
                StylePill(MotoPillGear, MotoPillGearTxt, st.CarGearLabel != "D", BrushAmberBg, BrushAmberBd, BrushAmberFg, $"GEAR: {st.CarGearLabel}");
                StylePill(MotoPillLight, MotoPillLightTxt, lights, BrushAmberBg, BrushAmberBd, BrushAmberFg);
                StylePill(MotoPillMeleeL, (TextBlock)MotoPillMeleeL.Child, ev.IsActionActive(56), BrushRedBg, BrushRedBd, BrushRedFg);
                StylePill(MotoPillMeleeR, (TextBlock)MotoPillMeleeR.Child, ev.IsActionActive(57), BrushRedBg, BrushRedBd, BrushRedFg);
                StylePill(MotoPillBoost, (TextBlock)MotoPillBoost.Child, boost, BrushCyanBg, BrushCyanBd, BrushCyanFg);
                break;
            }
            case "Bicycle":
            {
                float lean = ev.IsAxisActive(11) ? ev.LeanPitch : (ev.IsAxisActive(5) ? ev.Pitch : 0f);
                if (pitchUp) lean = Math.Min(1f, lean + 0.85f);
                if (pitchDn) lean = Math.Max(-1f, lean - 0.85f);
                bool hop = ev.IsActionActive(10) || ev.IsActionActive(27) || ev.Handbrake > 0.5f;
                float effPedal = prof.BicyclePumpMode ? ev.PumpPedalOut : thr;
                bool sprinting = prof.BicyclePumpMode ? (ev.PumpSprint != 0) : (thr > 0.85f);
                StylePill(HybridAssistPill, HybridAssistText, prof.BicyclePumpMode,
                    BrushCyanBg, BrushCyanBd, BrushCyanFg,
                    prof.BicyclePumpMode ? $"2-PEDAL PUMP ({ev.PumpCadenceHz:0.0}Hz)" : $"LOCK: {prof.SteerLockDegrees:0}°");
                double deg = steer * 45.0;
                BikeBarRotate.Angle = deg;
                BikeSteerText.Text = $"{steer * 100f:+0;-0;0}% (Lock {prof.SteerLockDegrees:0}°)";
                BikeLeanRotate.Angle = -lean * 24.0;
                BikeHopTranslate.Y = hop ? -14.0 : 0.0;
                BikeStateText.Text = hop
                    ? "BUNNY HOP!"
                    : (prof.BicyclePumpMode
                        ? (sprinting ? $"PUMP SPRINT ({ev.PumpCadenceHz:0.0}Hz)" : (effPedal > 0.05f ? $"PUMPING ({ev.PumpCadenceHz:0.0}Hz)" : "PUMP READY"))
                        : (sprinting ? "SPRINTING" : (effPedal > 0.05f ? "PEDALING" : "COAST")));
                BikePedalFill.Height = Math.Clamp(effPedal, 0f, 1f) * 96.0;
                BikeBrakeFill.Height = brk * 96.0;
                BikePedalPct.Text = $"{effPedal * 100f:0}%";
                BikeBrakePct.Text = $"{brk * 100f:0}%";
                BikeLeanFill.Height = 6 + Math.Abs(lean) * 42.0;
                BikeLeanVal.Text = $"{lean:+0.00;-0.00;0.00}";
                BikeBeam.Opacity = lights ? 0.7 : 0.0;
                StylePill(BikePillSprint, (TextBlock)BikePillSprint.Child, sprinting, BrushGreenBg, BrushGreenBd, BrushGreenFg);
                StylePill(BikePillHop, (TextBlock)BikePillHop.Child, hop, BrushAmberBg, BrushAmberBd, BrushAmberFg);
                StylePill(BikePillDuck, (TextBlock)BikePillDuck.Child, ev.IsActionActive(25) || lean < -0.25f, BrushCyanBg, BrushCyanBd, BrushCyanFg);
                StylePill(BikePillLight, (TextBlock)BikePillLight.Child, lights, BrushAmberBg, BrushAmberBd, BrushAmberFg);
                break;
            }
            case "FlyingHybrid":
            {
                bool previewFlight = ModePreviewToggle.IsChecked == true;
                StylePill(HybridAssistPill, HybridAssistText, previewFlight, BrushCyanBg, BrushCyanBd, BrushCyanFg,
                    previewFlight ? "STATE: AIR / HOVER" : "STATE: GROUND");
                GroundCarViz.Visibility = previewFlight ? Visibility.Collapsed : Visibility.Visible;
                FlyingHybridPanel.Visibility = previewFlight ? Visibility.Visible : Visibility.Collapsed;
                if (!previewFlight)
                {
                    GroundCarViz.UpdateFreeform(in ev, in ev, in ev, cfg, st);
                    break;
                }

                float effRoll = ev.IsAxisActive(6) ? ev.Roll : steer;
                float effPitch = ev.IsAxisActive(5) ? ev.Pitch : (pitchUp ? 0.8f : (pitchDn ? -0.8f : 0f));
                float effYaw = ev.IsAxisActive(7) ? ev.Yaw : steer;
                ApplyFlyingHybridTransformVisual(previewFlight, steer, effRoll, st.Blink2Hz);
                Canvas.SetLeft(FlyHybStickDot, 42 + Math.Clamp(effRoll, -1f, 1f) * 34.0);
                Canvas.SetTop(FlyHybStickDot, 42 - Math.Clamp(effPitch, -1f, 1f) * 34.0);
                FlyHybAttText.Text = $"P:{effPitch:+0.00;-0.00;0.00} R:{effRoll:+0.00;-0.00;0.00}";
                FlyHybThrFill.Height = thr * 96.0;
                FlyHybThrPct.Text = $"{thr * 100f:0}%";
                FlyHybYawFill.Height = 6 + Math.Abs(effYaw) * 42.0;
                FlyHybYawVal.Text = $"{effYaw:+0.00;-0.00;0.00}";
                FlyHybFlame.Opacity = boost ? (st.MuzzleFlashFrame ? 1.0 : 0.6) : 0.0;
                FlyHybGunL.Opacity = fire ? 0.95 : 0.0;
                FlyHybGunR.Opacity = fire ? 0.95 : 0.0;
                StylePill(FlyHybPillTransform, FlyHybPillTransformTxt, previewFlight || ev.IsActionActive(13), BrushCyanBg, BrushCyanBd, BrushCyanFg,
                    previewFlight ? "MODE:FLIGHT" : "MODE:GROUND");
                StylePill(FlyHybPillBoost, (TextBlock)FlyHybPillBoost.Child, boost, BrushCyanBg, BrushCyanBd, BrushCyanFg);
                StylePill(FlyHybPillFire, (TextBlock)FlyHybPillFire.Child, fire, BrushRedBg, BrushRedBd, BrushRedFg);
                StylePill(FlyHybPillFlare, (TextBlock)FlyHybPillFlare.Child, ev.IsActionActive(4), BrushAmberBg, BrushAmberBd, BrushAmberFg);
                break;
            }
            case "Boat":
            {
                StylePill(HybridAssistPill, HybridAssistText, ev.IsAxisActive(12), BrushPurpleBg, BrushPurpleBd, BrushPurpleFg,
                    ev.IsAxisActive(12) ? "BOW TRIM: ACTIVE" : "SURFACE");
                float effSteer = ev.IsAxisActive(0) ? steer : ev.Roll;
                double helmDeg = effSteer * (st.SteerAngleBoat * 0.5);
                BoatHelmRotate.Angle = helmDeg;
                BoatSteerText.Text = $"{helmDeg:+0;-0;0} deg";
                float trim = ev.IsAxisActive(12) ? ev.BowTrim : ev.Pitch;
                if (pitchUp) trim = Math.Min(1f, trim + 0.8f);
                if (pitchDn) trim = Math.Max(-1f, trim - 0.8f);
                BoatTrimRotate.Angle = -trim * 18.0;
                BoatTrimStateText.Text = trim > 0.15f ? "BOW UP (SKIM)" : (trim < -0.15f ? "BOW DOWN" : "TRIM: LEVEL");
                float pwr = Math.Max(ev.Throttle, ev.ThrustUp);
                float rev = Math.Max(ev.Brake, ev.BrakeDown);
                BoatThrFill.Height = pwr * 96.0;
                BoatRevFill.Height = rev * 96.0;
                BoatThrPct.Text = $"{pwr * 100f:0}%";
                BoatRevPct.Text = $"{rev * 100f:0}%";
                BoatTrimFill.Height = 6 + Math.Abs(trim) * 42.0;
                BoatTrimVal.Text = $"{trim:+0.00;-0.00;0.00}";
                BoatWake.Opacity = 0.15 + Math.Max(pwr, rev) * 0.85;
                BoatBeam.Opacity = lights ? 0.72 : 0.0;
                BoatGunLine.Opacity = fire ? 0.95 : 0.0;
                StylePill(BoatPillLight, (TextBlock)BoatPillLight.Child, lights, BrushAmberBg, BrushAmberBd, BrushAmberFg);
                StylePill(BoatPillFire, (TextBlock)BoatPillFire.Child, fire, BrushRedBg, BrushRedBd, BrushRedFg);
                StylePill(BoatPillHorn, (TextBlock)BoatPillHorn.Child, horn, BrushCyanBg, BrushCyanBd, BrushCyanFg);
                break;
            }
            case "Submarine":
            {
                bool underwater = ModePreviewToggle.IsChecked == true;
                StylePill(HybridAssistPill, HybridAssistText, underwater, BrushCyanBg, BrushCyanBd, BrushCyanFg,
                    underwater ? "STATE: UNDERWATER" : "STATE: GROUND / SURFACE");
                GroundCarViz.Visibility = underwater ? Visibility.Collapsed : Visibility.Visible;
                SubmarinePanel.Visibility = underwater ? Visibility.Visible : Visibility.Collapsed;
                if (!underwater)
                {
                    GroundCarViz.UpdateFreeform(in ev, in ev, in ev, cfg, st);
                    break;
                }
                float effPitch = ev.IsAxisActive(5) ? ev.Pitch : (pitchUp ? 0.7f : (pitchDn ? -0.7f : 0f));
                float effTurn = underwater ? (ev.IsAxisActive(6) ? ev.Roll : steer) : steer;
                ApplySubmarineTransformVisual(underwater, effPitch, lights, brk, boost, st.MuzzleFlashFrame);
                Canvas.SetLeft(SubStickDot, 42 + Math.Clamp(effTurn, -1f, 1f) * 34.0);
                Canvas.SetTop(SubStickDot, 42 - Math.Clamp(effPitch, -1f, 1f) * 34.0);
                SubAttText.Text = $"P:{effPitch:+0.00;-0.00;0.00} T:{effTurn:+0.00;-0.00;0.00}";

                bool asc = ev.IsActionActive(54) || ev.SubAscend > 0.1f || ev.Yaw > 0.15f;
                bool dsc = ev.IsActionActive(55) || ev.SubDescend > 0.1f || ev.Yaw < -0.15f;
                float depthAxis = Math.Clamp((ev.SubAscend - ev.SubDescend) + ev.Yaw + (ev.IsActionActive(54) ? 0.75f : 0f) - (ev.IsActionActive(55) ? 0.75f : 0f), -1f, 1f);
                SubThrFill.Height = thr * 96.0;
                SubThrPct.Text = $"{thr * 100f:0}%";
                SubDepthFill.Height = 6 + Math.Abs(depthAxis) * 42.0;
                SubDepthVal.Text = $"{depthAxis:+0.00;-0.00;0.00}";
                SubBeam.Opacity = lights ? 0.78 : 0.0;
                SubTorpedoLine.Opacity = fire ? 0.95 : 0.0;
                SubPropFlame.Opacity = thr > 0.05f || boost ? (st.MuzzleFlashFrame ? 1.0 : 0.55) : 0.0;
                StylePill(SubPillTransform, SubPillTransformTxt, underwater || ev.IsActionActive(13), BrushCyanBg, BrushCyanBd, BrushCyanFg,
                    underwater ? "SUB:ON" : "SUB:OFF");
                StylePill(SubPillAscend, (TextBlock)SubPillAscend.Child, asc, BrushGreenBg, BrushGreenBd, BrushGreenFg);
                StylePill(SubPillDescend, (TextBlock)SubPillDescend.Child, dsc, BrushAmberBg, BrushAmberBd, BrushAmberFg);
                StylePill(SubPillFire, (TextBlock)SubPillFire.Child, fire, BrushRedBg, BrushRedBd, BrushRedFg);
                StylePill(SubPillBoost, (TextBlock)SubPillBoost.Child, boost, BrushCyanBg, BrushCyanBd, BrushCyanFg);
                break;
            }
        }
    }

    private static readonly SolidColorBrush BrushBlueBg = new(Color.FromRgb(0x17, 0x25, 0x54));
    private static readonly SolidColorBrush BrushBlueBd = new(Color.FromRgb(0x3B, 0x82, 0xF6));
    private static readonly SolidColorBrush BrushBlueFg = new(Color.FromRgb(0xBF, 0xDB, 0xFE));
}
