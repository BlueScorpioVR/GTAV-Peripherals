using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GTAVPeripheralsManager.Native;

namespace GTAVPeripheralsManager.Models;

public sealed class WheelDeviceEntry : ObservableObject
{
    private int _index;
    public int Index { get => _index; set => SetField(ref _index, value); }
    private string _name = "";
    public string Name { get => _name; set => SetField(ref _name, value); }
    private string _guid = "";
    public string Guid { get => _guid; set => SetField(ref _guid, value); }
}

public sealed class WheelAxisBinding : ObservableObject
{
    public string Section { get; }
    public string DisplayName { get; }
    public bool IsSteer => Section == "STEER";
    public bool HasAntiDeadzoneAndGamma => Section is "STEER" or "THROTTLE" or "BRAKE";

    public WheelAxisBinding(string section, string displayName)
    {
        Section = section;
        DisplayName = displayName;
    }

    private int _deviceIndex = -1;
    public int DeviceIndex { get => _deviceIndex; set => SetField(ref _deviceIndex, value); }

    private string _axis = "";
    public string Axis { get => _axis; set => SetField(ref _axis, value); }

    private string _ffbAxis = "";
    public string FfbAxis { get => _ffbAxis; set => SetField(ref _ffbAxis, value); }

    private int _min;
    public int Min { get => _min; set => SetField(ref _min, value); }

    private int _max = 65535;
    public int Max { get => _max; set => SetField(ref _max, value); }

    private float _antiDeadzone = 0.25f;
    public float AntiDeadzone { get => _antiDeadzone; set => SetField(ref _antiDeadzone, value); }

    private float _deadzone;
    public float Deadzone { get => _deadzone; set => SetField(ref _deadzone, value); }

    private float _deadzoneOffset;
    public float DeadzoneOffset { get => _deadzoneOffset; set => SetField(ref _deadzoneOffset, value); }

    private float _gamma = 1.0f;
    public float Gamma { get => _gamma; set => SetField(ref _gamma, value); }

    private float _steerAngleMax = 900f;
    public float SteerAngleMax { get => _steerAngleMax; set => SetField(ref _steerAngleMax, value); }
    private float _steerAngleCar = 720f;
    public float SteerAngleCar { get => _steerAngleCar; set => SetField(ref _steerAngleCar, value); }
    private float _steerAngleBike = 180f;
    public float SteerAngleBike { get => _steerAngleBike; set => SetField(ref _steerAngleBike, value); }
    private float _steerAngleBoat = 360f;
    public float SteerAngleBoat { get => _steerAngleBoat; set => SetField(ref _steerAngleBoat, value); }

    private int _liveRaw;
    public int LiveRaw { get => _liveRaw; set => SetField(ref _liveRaw, value); }
    private float _liveCalibrated;
    public float LiveCalibrated { get => _liveCalibrated; set => SetField(ref _liveCalibrated, value); }
}

public sealed class WheelButtonBinding : ObservableObject
{
    public string Section { get; }
    public string DisplayName { get; }
    public string Category { get; }
    public int DefaultButton { get; }
    public int DefaultButton2 { get; }
    public bool AlwaysWriteSection { get; }

    private int _deviceIndex;
    public int DeviceIndex { get => _deviceIndex; set => SetField(ref _deviceIndex, value); }

    private int _buttonCode = -1;
    public int ButtonCode
    {
        get => _buttonCode;
        set
        {
            if (SetField(ref _buttonCode, value))
                OnPropertyChanged(nameof(ButtonDisplay));
        }
    }

    private int _buttonCode2 = -1;
    public int ButtonCode2
    {
        get => _buttonCode2;
        set
        {
            if (SetField(ref _buttonCode2, value))
                OnPropertyChanged(nameof(ButtonDisplay));
        }
    }

    private bool _isLiveActive;
    public bool IsLiveActive
    {
        get => _isLiveActive;
        set
        {
            if (SetField(ref _isLiveActive, value))
                OnPropertyChanged(nameof(LiveStateText));
        }
    }

    public string LiveStateText => IsLiveActive ? "ACTIVE" : "";
    public string ButtonDisplay => DirectInputBridge.FormatGearsBinding(ButtonCode, ButtonCode2);

    public WheelButtonBinding(string section, string displayName, string category,
        int defaultButton = -1, int defaultButton2 = -1, bool alwaysWriteSection = false)
    {
        Section = section;
        DisplayName = displayName;
        Category = category;
        DefaultButton = defaultButton;
        DefaultButton2 = defaultButton2;
        AlwaysWriteSection = alwaysWriteSection;
        _buttonCode = defaultButton;
        _buttonCode2 = defaultButton2;
    }
}

public sealed class WheelCustomControlBinding : ObservableObject
{
    private int _deviceIndex;
    public int DeviceIndex { get => _deviceIndex; set => SetField(ref _deviceIndex, value); }

    private int _buttonCode = -1;
    public int ButtonCode
    {
        get => _buttonCode;
        set
        {
            if (SetField(ref _buttonCode, value))
                OnPropertyChanged(nameof(ButtonDisplay));
        }
    }

    private int _buttonCode2 = -1;
    public int ButtonCode2
    {
        get => _buttonCode2;
        set
        {
            if (SetField(ref _buttonCode2, value))
                OnPropertyChanged(nameof(ButtonDisplay));
        }
    }

    private string _controlIdsText = "86";
    public string ControlIdsText { get => _controlIdsText; set => SetField(ref _controlIdsText, value); }

    private bool _isLiveActive;
    public bool IsLiveActive
    {
        get => _isLiveActive;
        set
        {
            if (SetField(ref _isLiveActive, value))
                OnPropertyChanged(nameof(LiveStateText));
        }
    }

    public string LiveStateText => IsLiveActive ? "ACTIVE" : "";
    public string ButtonDisplay => DirectInputBridge.FormatGearsBinding(ButtonCode, ButtonCode2);
}

public sealed class WheelToKeyboardBinding : ObservableObject
{
    private int _deviceIndex;
    public int DeviceIndex { get => _deviceIndex; set => SetField(ref _deviceIndex, value); }

    private int _buttonCode = -1;
    public int ButtonCode
    {
        get => _buttonCode;
        set
        {
            if (SetField(ref _buttonCode, value))
                OnPropertyChanged(nameof(ButtonDisplay));
        }
    }

    private string _keyName = "";
    public string KeyName
    {
        get => _keyName;
        set
        {
            if (SetField(ref _keyName, value))
                OnPropertyChanged(nameof(Note));
        }
    }

    private bool _isLiveActive;
    public bool IsLiveActive
    {
        get => _isLiveActive;
        set
        {
            if (SetField(ref _isLiveActive, value))
                OnPropertyChanged(nameof(LiveStateText));
        }
    }

    public string LiveStateText => IsLiveActive ? "ACTIVE" : "";
    public string ButtonDisplay => DirectInputBridge.FormatGearsButton(ButtonCode);

    public string Note => KeyName.Trim().ToUpperInvariant() switch
    {
        "F11" => "Legacy VR Recenter fallback (prefer [VR_RECENTER] R3+L3)",
        "ESC" => "Legacy Pause toggle fallback (prefer [PAUSE_MENU])",
        "F" => "Legacy Enter/Exit fallback (prefer [ENTER_EXIT_VEHICLE])",
        _ => "Emulated PC keyboard key press (for trainers / other mods)"
    };
}

public sealed class KeyboardKeyBinding : ObservableObject
{
    public string IniKey { get; }
    public string DisplayName { get; }
    public string DefaultKey { get; }

    private string _keyName = "";
    public string KeyName { get => _keyName; set => SetField(ref _keyName, value); }

    public KeyboardKeyBinding(string iniKey, string displayName, string defaultKey = "UNKNOWN")
    {
        IniKey = iniKey;
        DisplayName = displayName;
        DefaultKey = defaultKey;
        _keyName = defaultKey;
    }
}

public sealed class ControllerInputBinding : ObservableObject
{
    public string IniKey { get; }
    public string DisplayName { get; }
    public string DefaultButton { get; }

    private string _buttonName = "UNKNOWN";
    public string ButtonName { get => _buttonName; set => SetField(ref _buttonName, value); }

    public ControllerInputBinding(string iniKey, string displayName, string defaultButton)
    {
        IniKey = iniKey;
        DisplayName = displayName;
        DefaultButton = defaultButton;
        _buttonName = defaultButton;
    }
}

public sealed class VehicleFfbSetting : ObservableObject
{
    public string KeyPrefix { get; }
    public string DisplayName { get; }
    public string Description { get; }

    private bool _enable;
    public bool Enable { get => _enable; set => SetField(ref _enable, value); }

    private float _intensity;
    public float Intensity
    {
        get => _intensity;
        set
        {
            float clamped = Math.Clamp(value, 0f, 2f);
            if (SetField(ref _intensity, clamped))
                OnPropertyChanged(nameof(IntensityPercentText));
        }
    }

    public string IntensityPercentText => $"{Intensity * 100f:0}%";

    public VehicleFfbSetting(string keyPrefix, string displayName, string description, bool defEnable, float defIntensity)
    {
        KeyPrefix = keyPrefix;
        DisplayName = displayName;
        Description = description;
        _enable = defEnable;
        _intensity = defIntensity;
    }
}

public sealed class WheelConfig : ObservableObject
{
    public IniDocument WheelDoc { get; private set; } = new();
    public IniDocument GeneralDoc { get; private set; } = new();
    public IniDocument ControlsDoc { get; private set; } = new();
    public IniDocument MenuDoc { get; private set; } = new();

    public ObservableCollection<WheelDeviceEntry> RegisteredDevices { get; } = new();

    // settings_wheel.ini -> [MT_OPTIONS]
    private bool _enableWheel = true;
    public bool EnableWheel { get => _enableWheel; set => SetField(ref _enableWheel, value); }
    private bool _logitechLeds;
    public bool LogitechLeds { get => _logitechLeds; set => SetField(ref _logitechLeds, value); }
    private bool _hPatternKeyboard;
    public bool HPatternKeyboard { get => _hPatternKeyboard; set => SetField(ref _hPatternKeyboard, value); }
    private bool _useShifterForAuto;
    public bool UseShifterForAuto { get => _useShifterForAuto; set => SetField(ref _useShifterForAuto, value); }
    private bool _vrMode = true;
    public bool VrMode { get => _vrMode; set => SetField(ref _vrMode, value); }
    private float _exitHoldSeconds = 0.50f;
    public float ExitHoldSeconds { get => _exitHoldSeconds; set => SetField(ref _exitHoldSeconds, value); }
    private float _exitPulseSeconds = 0.30f;
    public float ExitPulseSeconds { get => _exitPulseSeconds; set => SetField(ref _exitPulseSeconds, value); }
    private bool _showExitTimerHud = true;
    public bool ShowExitTimerHud { get => _showExitTimerHud; set => SetField(ref _showExitTimerHud, value); }

    // settings_wheel.ini -> [FORCE_FEEDBACK]
    private bool _ffbEnable = true;
    public bool FfbEnable { get => _ffbEnable; set => SetField(ref _ffbEnable, value); }
    private float _satAmpMult = 1.0f;
    public float SatAmpMult { get => _satAmpMult; set => SetField(ref _satAmpMult, value); }
    private int _damperMax = 100;
    public int DamperMax { get => _damperMax; set => SetField(ref _damperMax, value); }
    private int _damperMin = 40;
    public int DamperMin { get => _damperMin; set => SetField(ref _damperMin, value); }
    private float _damperMinSpeed = 6.4f;
    public float DamperMinSpeed { get => _damperMinSpeed; set => SetField(ref _damperMinSpeed, value); }
    private float _detailMult = 4.0f;
    public float DetailMult { get => _detailMult; set => SetField(ref _detailMult, value); }
    private int _detailLim = 5000;
    public int DetailLim { get => _detailLim; set => SetField(ref _detailLim, value); }
    private int _detailMaw = 3;
    public int DetailMaw { get => _detailMaw; set => SetField(ref _detailMaw, value); }
    private float _collisionMult = 2.5f;
    public float CollisionMult { get => _collisionMult; set => SetField(ref _collisionMult, value); }
    private int _antiDeadForce;
    public int AntiDeadForce { get => _antiDeadForce; set => SetField(ref _antiDeadForce, value); }
    private int _ffbProfile;
    public int FfbProfile { get => _ffbProfile; set => SetField(ref _ffbProfile, value); }
    private float _responseCurve = 1.0f;
    public float ResponseCurve { get => _responseCurve; set => SetField(ref _responseCurve, value); }
    private float _slipOptMin = 7.5f;
    public float SlipOptMin { get => _slipOptMin; set => SetField(ref _slipOptMin, value); }
    private float _slipOptMinMult = 1.6f;
    public float SlipOptMinMult { get => _slipOptMinMult; set => SetField(ref _slipOptMinMult, value); }
    private float _slipOptMax = 25.0f;
    public float SlipOptMax { get => _slipOptMax; set => SetField(ref _slipOptMax, value); }
    private float _slipOptMaxMult = 1.0f;
    public float SlipOptMaxMult { get => _slipOptMaxMult; set => SetField(ref _slipOptMaxMult, value); }
    private float _satFactor = 0.80f;
    public float SatFactor { get => _satFactor; set => SetField(ref _satFactor, value); }
    private float _ffbGamma = 0.75f;
    public float FfbGamma { get => _ffbGamma; set => SetField(ref _ffbGamma, value); }
    private float _maxSpeed = 80.0f;
    public float MaxSpeed { get => _maxSpeed; set => SetField(ref _maxSpeed, value); }
    private string _lutFile = "";
    public string LutFile { get => _lutFile; set => SetField(ref _lutFile, value); }

    // [NICHE_VEHICLES]
    private string _flyingCarMode = "AutoHandoff";
    public string FlyingCarMode { get => _flyingCarMode; set => SetField(ref _flyingCarMode, value); }
    private string _flyingBikeMode = "AutoHandoff";
    public string FlyingBikeMode { get => _flyingBikeMode; set => SetField(ref _flyingBikeMode, value); }
    private string _submarineMode = "HOTAS";
    public string SubmarineMode { get => _submarineMode; set => SetField(ref _submarineMode, value); }
    private string _submersibleCarMode = "AutoHandoff";
    public string SubmersibleCarMode { get => _submersibleCarMode; set => SetField(ref _submersibleCarMode, value); }
    private string _boatMode = "Wheel";
    public string BoatMode { get => _boatMode; set => SetField(ref _boatMode, value); }

    public ObservableCollection<VehicleFfbSetting> VehicleFfbSettings { get; } = new()
    {
        new("Car", "Cars / Trucks", "Tyre slip SAT, suspension road bumps, soft lock & crash jolts", true, 1.25f),
        new("Motorcycle", "Motorcycles", "2-wheel tyre slip SAT, road detail & lean stability", true, 1.50f),
        new("Quad", "Quads / ATVs", "ATV front-wheel slip SAT, off-road suspension detail & impacts", true, 1.50f),
        new("Boat", "Boats / Watercraft", "Water hull turn resistance, wave bumps & amphibious mode", true, 1.75f),
        new("Bicycle", "Bicycles", "Light speed-sensitive wheel damping & surface bumps", false, 0.50f),
        new("Plane", "Planes / Jets", "Aerodynamic roll/yaw force, runway wheel bumps & touchdown impact", true, 2.00f),
        new("Helicopter", "Helicopters", "Main rotor RPM rumble, cyclic motion feedback & hard landings", true, 2.00f),
    };

    public VehicleFfbSetting CarFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Car");
    public VehicleFfbSetting MotorcycleFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Motorcycle");
    public VehicleFfbSetting QuadFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Quad");
    public VehicleFfbSetting BoatFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Boat");
    public VehicleFfbSetting BicycleFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Bicycle");
    public VehicleFfbSetting PlaneFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Plane");
    public VehicleFfbSetting HelicopterFfb => VehicleFfbSettings.First(v => v.KeyPrefix == "Helicopter");

    // Analog Axes
    public WheelAxisBinding SteerAxis { get; } = new("STEER", "Steering Wheel");
    public WheelAxisBinding ThrottleAxis { get; } = new("THROTTLE", "Gas / Throttle Pedal");
    public WheelAxisBinding BrakeAxis { get; } = new("BRAKE", "Brake Pedal");
    public WheelAxisBinding ClutchAxis { get; } = new("CLUTCH", "Clutch Pedal");
    public WheelAxisBinding HandbrakeAxis { get; } = new("HANDBRAKE_ANALOG", "Analog Handbrake");
    public WheelAxisBinding[] AllAxes => new[] { SteerAxis, ThrottleAxis, BrakeAxis, ClutchAxis, HandbrakeAxis };

    // All 85 Wheel Button & POV Sections
    public ObservableCollection<WheelButtonBinding> WheelButtons { get; } = new()
    {
        // VR, System, Pause & UI (displayed on dedicated "G920 Wheel — Pause & VR Menu" tab)
        new("VR_RECENTER", "GTAVXR VR Recenter (R3+L3)", "VR & System", defaultButton: 7, defaultButton2: -1, alwaysWriteSection: true),
        new("ENTER_EXIT_VEHICLE", "Enter / Exit Vehicle (Hold to Exit)", "VR & System", defaultButton: 3, alwaysWriteSection: true),
        new("PAUSE_MENU", "Toggle GTA V Pause Menu", "VR & System", defaultButton: 6, alwaysWriteSection: true),
        new("PAUSE_ACCEPT", "Pause: Accept / Select (A)", "Pause Menu", defaultButton: 0, alwaysWriteSection: true),
        new("PAUSE_CANCEL", "Pause: Back / Cancel (B)", "Pause Menu", defaultButton: 1, alwaysWriteSection: true),
        new("PAUSE_X", "Pause: Set Waypoint / Action (X)", "Pause Menu", defaultButton: 2, alwaysWriteSection: true),
        new("PAUSE_Y", "Pause: Action (Y)", "Pause Menu", defaultButton: 3, alwaysWriteSection: true),
        new("PAUSE_PREV_TAB", "Pause: Previous Tab (LB)", "Pause Menu", defaultButton: 5, alwaysWriteSection: true),
        new("PAUSE_NEXT_TAB", "Pause: Next Tab (RB)", "Pause Menu", defaultButton: 4, alwaysWriteSection: true),
        new("PAUSE_ZOOM_IN", "Pause: Map Zoom In (RT)", "Pause Menu", defaultButton: 8, alwaysWriteSection: true),
        new("PAUSE_ZOOM_OUT", "Pause: Map Zoom Out (LT)", "Pause Menu", defaultButton: 9, alwaysWriteSection: true),
        new("PAUSE_UP", "Pause: D-Pad Up", "Pause Menu", defaultButton: 3600, alwaysWriteSection: true),
        new("PAUSE_DOWN", "Pause: D-Pad Down", "Pause Menu", defaultButton: 18000, alwaysWriteSection: true),
        new("PAUSE_LEFT", "Pause: D-Pad Left", "Pause Menu", defaultButton: 27000, alwaysWriteSection: true),
        new("PAUSE_RIGHT", "Pause: D-Pad Right", "Pause Menu", defaultButton: 9000, alwaysWriteSection: true),
        new("PAUSE_MAP_POI", "Pause: Place Map Marker / POI", "Pause Menu", alwaysWriteSection: true),
        new("PAUSE_DELETE", "Pause: Delete / Clear Item", "Pause Menu", alwaysWriteSection: true),
        new("OPEN_PHONE", "Open / Close In-Game Phone", "UI & Menus"),
        new("INTERACTION_MENU", "Toggle Interaction Menu", "UI & Menus"),
        new("CHARACTER_WHEEL", "Character Switch Wheel (Hold)", "UI & Menus"),
        new("EXPAND_RADAR", "Expand Minimap / Radar", "UI & Menus"),

        // Vehicle Features, Convertibles & Utility
        new("VEHICLE_ROOF", "Toggle Convertible Roof (Lower / Raise)", "Vehicle", defaultButton: 3600),
        new("VEHICLE_SIREN", "Toggle Emergency Lights / Siren", "Vehicle", defaultButton: 18000),
        new("VEHICLE_TRAILER_DETACH", "Detach Towed Trailer", "Vehicle"),
        new("VEHICLE_DUCK", "Duck in Vehicle (Hold)", "Vehicle"),
        new("VEHICLE_SHUFFLE_SEAT", "Shuffle Seat Inside Vehicle", "Vehicle"),
        new("CONTEXT_ACTION", "Context Action / Tow / Interact", "Vehicle"),

        // Special DLC Vehicle Abilities & Stunts
        new("VEHICLE_ROCKET_BOOST", "Rocket Boost / Thruster (Vigilante / Oppressor)", "Special", defaultButton: 2),
        new("VEHICLE_JUMP", "Vehicle Hop / Jump (Ruiner 2000 / Scramjet)", "Special"),
        new("VEHICLE_PARACHUTE", "Vehicle Parachute Deploy", "Special"),
        new("VEHICLE_HYDRAULICS", "Hydraulics Mode Toggle / Lock", "Special"),
        new("VEHICLE_TRANSFORM", "Transform / Hover Mode (Deluxo / Stromberg / Oppressor)", "Special", defaultButton: 3600),
        new("VEHICLE_SPECIAL_ABILITY", "Character Special Ability / KERS Boost", "Special"),
        new("VEHICLE_PITCH_UP", "Bike Wheelie / Vehicle Lean Back", "Stunt / Util", defaultButton: 18000),
        new("VEHICLE_PITCH_DOWN", "Bike Stoppie / Vehicle Lean Forward", "Stunt / Util", defaultButton: 3600),
        new("SUB_ASCEND", "Submarine / Submersible Ascend", "Stunt / Util", defaultButton: 3600),
        new("SUB_DESCEND", "Submarine / Submersible Descend", "Stunt / Util", defaultButton: 18000),

        // Vehicle Weapons & Bike Melee
        new("VEHICLE_FIRE", "Fire Vehicle Weapons (Hold)", "Weapons", defaultButton: 1),
        new("VEHICLE_AIM", "Aim Vehicle Weapons / Turret (Hold)", "Weapons"),
        new("VEHICLE_WEAPON_NEXT", "Cycle Vehicle Weapon Next", "Weapons"),
        new("VEHICLE_WEAPON_PREV", "Cycle Vehicle Weapon Previous", "Weapons"),
        new("VEHICLE_DROP_MINE", "Drop Proximity Mine / Countermeasure", "Weapons"),
        new("VEHICLE_MELEE_LEFT", "Bike Melee Attack Left", "Weapons", defaultButton: 2),
        new("VEHICLE_MELEE_RIGHT", "Bike Melee Attack Right", "Weapons", defaultButton: 1),

        // Core Driving, Shifting, Camera, Radio, Lights, Auto & Assists
        new("SHIFT_UP", "Shift Up", "Shifting", defaultButton: 4),
        new("SHIFT_DOWN", "Shift Down", "Shifting", defaultButton: 5),
        new("CLUTCH_BUTTON", "Clutch (Digital Button)", "Shifting"),
        new("THROTTLE_BUTTON", "Throttle (Digital Button)", "Pedals"),
        new("BRAKE_BUTTON", "Brake (Digital Button)", "Pedals"),
        new("HANDBRAKE", "Handbrake", "Driving"),
        new("ENGINE", "Start / Stop Engine", "Driving"),
        new("HORN", "Horn", "Driving", defaultButton: 0),
        new("TOGGLE_MOD", "Toggle Manual Transmission Mod", "Mode"),
        new("CHANGE_SHIFTMODE", "Cycle Shift Mode (Seq / H / Auto)", "Mode"),
        new("LOOK_BACK", "Look Behind", "Camera"),
        new("LOOK_LEFT", "Look Left", "Camera"),
        new("LOOK_RIGHT", "Look Right", "Camera"),
        new("CHANGE_CAMERA", "Cycle Camera Angle", "Camera"),
        new("CINEMATIC_CAMERA", "Toggle Cinematic Camera", "Camera"),
        new("RADIO_NEXT", "Next Radio Station", "Radio", defaultButton: 27000),
        new("RADIO_PREVIOUS", "Previous Radio Station", "Radio"),
        new("RADIO_NEXT_TRACK", "Next Track (Self Radio)", "Radio"),
        new("RADIO_PREV_TRACK", "Previous Track (Self Radio)", "Radio"),
        new("RADIO_WHEEL", "Radio Wheel (Hold)", "Radio"),
        new("INDICATOR_LEFT", "Left Turn Signal", "Lights", defaultButton: 9),
        new("INDICATOR_RIGHT", "Right Turn Signal", "Lights", defaultButton: 8),
        new("INDICATOR_HAZARD", "Hazard Lights", "Lights"),
        new("LIGHTS", "Cycle Headlights", "Lights", defaultButton: 9000),
        new("LIGHTS_LOW", "Toggle Low Beams", "Lights"),
        new("LIGHTS_HIGH", "Toggle High Beams", "Lights"),
        new("LIGHTS_HIGH_FLASH", "Flash High Beams", "Lights"),
        new("AUTO_P", "Automatic: Park (P)", "Auto"),
        new("AUTO_R", "Automatic: Reverse (R)", "Auto"),
        new("AUTO_N", "Automatic: Neutral (N)", "Auto"),
        new("AUTO_D", "Automatic: Drive (D)", "Auto"),
        new("CYCLE_ASSISTS", "Cycle Driving Assists", "Assists"),
        new("TOGGLE_ABS", "Toggle ABS", "Assists"),
        new("TOGGLE_ESC", "Toggle ESC", "Assists"),
        new("TOGGLE_TCS", "Toggle TCS", "Assists"),
        new("DRIVE_BIAS_F_INC", "AWD Front Bias +5%", "Assists"),
        new("DRIVE_BIAS_F_DEC", "AWD Front Bias -5%", "Assists"),
        new("TOGGLE_LC", "Toggle Launch Control", "Assists"),
        new("TOGGLE_CC", "Toggle Cruise Control", "Assists"),
        new("CC_INC", "Cruise Control +5", "Assists"),
        new("CC_DEC", "Cruise Control -5", "Assists"),
    };

    public static bool IsPauseOrVrCategory(string cat) =>
        cat is "VR & System" or "Pause Menu" or "UI & Menus";

    public IEnumerable<WheelButtonBinding> WheelDrivingButtons =>
        WheelButtons.Where(b => !IsPauseOrVrCategory(b.Category) || b.Section == "ENTER_EXIT_VEHICLE");

    public IEnumerable<WheelButtonBinding> MotoButtons =>
        WheelButtons.Where(b => b.Section is
            "SHIFT_UP" or "SHIFT_DOWN" or "CLUTCH_BUTTON" or "HANDBRAKE" or "ENGINE" or "HORN" or
            "LIGHTS" or "LIGHTS_LOW" or "LIGHTS_HIGH" or "INDICATOR_LEFT" or "INDICATOR_RIGHT" or
            "VEHICLE_PITCH_UP" or "VEHICLE_PITCH_DOWN" or "VEHICLE_MELEE_LEFT" or "VEHICLE_MELEE_RIGHT" or
            "VEHICLE_ROCKET_BOOST" or "VEHICLE_FIRE" or "VEHICLE_AIM" or "VEHICLE_WEAPON_NEXT" or "VEHICLE_WEAPON_PREV" or
            "VEHICLE_DUCK" or "ENTER_EXIT_VEHICLE" or "CHANGE_CAMERA" or "LOOK_BACK");

    public IEnumerable<WheelButtonBinding> BicycleButtons =>
        WheelButtons.Where(b => b.Section is
            "HANDBRAKE" or "HORN" or "LIGHTS" or
            "VEHICLE_PITCH_UP" or "VEHICLE_PITCH_DOWN" or "VEHICLE_DUCK" or
            "ENTER_EXIT_VEHICLE" or "CHANGE_CAMERA" or "LOOK_BACK" or "RADIO_NEXT" or "RADIO_PREVIOUS");

    public IEnumerable<WheelButtonBinding> FlyingHybridButtons =>
        WheelButtons.Where(b => b.Section is
            "VEHICLE_TRANSFORM" or "VEHICLE_ROCKET_BOOST" or "VEHICLE_JUMP" or "VEHICLE_PARACHUTE" or
            "VEHICLE_PITCH_UP" or "VEHICLE_PITCH_DOWN" or "VEHICLE_FIRE" or "VEHICLE_AIM" or
            "VEHICLE_WEAPON_NEXT" or "VEHICLE_WEAPON_PREV" or "VEHICLE_DROP_MINE" or
            "HANDBRAKE" or "LIGHTS" or "HORN" or "ENTER_EXIT_VEHICLE");

    public IEnumerable<WheelButtonBinding> BoatButtons =>
        WheelButtons.Where(b => b.Section is
            "VEHICLE_PITCH_UP" or "VEHICLE_PITCH_DOWN" or "VEHICLE_FIRE" or "VEHICLE_AIM" or
            "VEHICLE_WEAPON_NEXT" or "VEHICLE_WEAPON_PREV" or "LIGHTS" or "HORN" or
            "RADIO_NEXT" or "RADIO_PREVIOUS" or "CHANGE_CAMERA" or "LOOK_BACK" or "ENTER_EXIT_VEHICLE");

    public IEnumerable<WheelButtonBinding> SubmarineButtons =>
        WheelButtons.Where(b => b.Section is
            "SUB_ASCEND" or "SUB_DESCEND" or "VEHICLE_TRANSFORM" or "VEHICLE_ROCKET_BOOST" or
            "VEHICLE_PITCH_UP" or "VEHICLE_PITCH_DOWN" or "VEHICLE_FIRE" or "VEHICLE_AIM" or
            "VEHICLE_WEAPON_NEXT" or "VEHICLE_WEAPON_PREV" or "VEHICLE_DROP_MINE" or
            "LIGHTS" or "HORN" or "ENTER_EXIT_VEHICLE");

    public IEnumerable<WheelButtonBinding> WheelPauseAndVrButtons =>
        WheelButtons.Where(b => IsPauseOrVrCategory(b.Category));

    public WheelButtonBinding? EnterExitVehicleBinding =>
        WheelButtons.FirstOrDefault(b => b.Section == "ENTER_EXIT_VEHICLE");

    public static string GetConflictSummary(IEnumerable<WheelButtonBinding> buttons)
    {
        var map = new Dictionary<string, List<string>>();
        foreach (var b in buttons)
        {
            if (b.ButtonCode < 0) continue;
            int a = b.ButtonCode;
            int c = b.ButtonCode2;
            string key = c >= 0
                ? $"D{b.DeviceIndex}:{Math.Min(a, c)}+{Math.Max(a, c)}"
                : $"D{b.DeviceIndex}:{a}";
            if (!map.TryGetValue(key, out var list)) map[key] = list = new List<string>();
            if (!list.Contains(b.Section)) list.Add(b.Section);
        }
        var dups = map.Where(kv => kv.Value.Count > 1)
                      .Select(kv => $"[{kv.Key}] -> {string.Join(" & ", kv.Value)}")
                      .ToList();
        return dups.Count == 0 ? "" : "Duplicate Wheel bindings: " + string.Join("  |  ", dups);
    }

    // H-Pattern Shifter (0 = Reverse, 1..10 = Gears 1..10)
    public ObservableCollection<WheelButtonBinding> HPatternButtons { get; } = new()
    {
        new("HPATTERN_0", "Reverse (R)", "H-Pattern"),
        new("HPATTERN_1", "Gear 1", "H-Pattern"),
        new("HPATTERN_2", "Gear 2", "H-Pattern"),
        new("HPATTERN_3", "Gear 3", "H-Pattern"),
        new("HPATTERN_4", "Gear 4", "H-Pattern"),
        new("HPATTERN_5", "Gear 5", "H-Pattern"),
        new("HPATTERN_6", "Gear 6", "H-Pattern"),
        new("HPATTERN_7", "Gear 7", "H-Pattern"),
        new("HPATTERN_8", "Gear 8", "H-Pattern"),
        new("HPATTERN_9", "Gear 9", "H-Pattern"),
        new("HPATTERN_10", "Gear 10", "H-Pattern"),
    };

    public ObservableCollection<WheelCustomControlBinding> CustomControlBindings { get; } = new();
    public ObservableCollection<WheelToKeyboardBinding> ToKeyboardBindings { get; } = new();

    // settings_controls.ini -> All 33 [KEYBOARD] bindings
    public ObservableCollection<KeyboardKeyBinding> KeyboardBindings { get; } = new()
    {
        new("Toggle", "Toggle Manual Transmission", "VK_OEM_5"),
        new("ToggleH", "Cycle Shift Mode", "VK_OEM_6"),
        new("ShiftUp", "Shift Up", "LSHIFT"),
        new("ShiftDown", "Shift Down", "LCTRL"),
        new("Clutch", "Clutch", "Z"),
        new("Engine", "Start / Stop Engine", "X"),
        new("Throttle", "Throttle", "W"),
        new("Brake", "Brake", "S"),
        new("HR", "H-Pattern Reverse", "UNKNOWN"),
        new("H1", "H-Pattern Gear 1", "UNKNOWN"),
        new("H2", "H-Pattern Gear 2", "UNKNOWN"),
        new("H3", "H-Pattern Gear 3", "UNKNOWN"),
        new("H4", "H-Pattern Gear 4", "UNKNOWN"),
        new("H5", "H-Pattern Gear 5", "UNKNOWN"),
        new("H6", "H-Pattern Gear 6", "UNKNOWN"),
        new("H7", "H-Pattern Gear 7", "UNKNOWN"),
        new("H8", "H-Pattern Gear 8", "UNKNOWN"),
        new("H9", "H-Pattern Gear 9", "UNKNOWN"),
        new("H10", "H-Pattern Gear 10", "UNKNOWN"),
        new("HN", "H-Pattern Neutral", "UNKNOWN"),
        new("IndicatorLeft", "Indicator Left", "UNKNOWN"),
        new("IndicatorRight", "Indicator Right", "UNKNOWN"),
        new("IndicatorHazard", "Hazard Lights", "UNKNOWN"),
        new("CycleAssists", "Cycle Driving Assists", "UNKNOWN"),
        new("ToggleABS", "Toggle ABS", "UNKNOWN"),
        new("ToggleESC", "Toggle ESC", "UNKNOWN"),
        new("ToggleTCS", "Toggle TCS", "UNKNOWN"),
        new("DriveBiasFInc", "AWD Front Bias +5%", "UNKNOWN"),
        new("DriveBiasFDec", "AWD Front Bias -5%", "UNKNOWN"),
        new("ToggleLC", "Toggle Launch Control", "UNKNOWN"),
        new("ToggleCC", "Toggle Cruise Control", "UNKNOWN"),
        new("CCInc", "Cruise Control +5", "UNKNOWN"),
        new("CCDec", "Cruise Control -5", "UNKNOWN"),
    };

    // settings_controls.ini -> All 13 [CONTROLLER] XInput bindings
    public ObservableCollection<ControllerInputBinding> ControllerBindings { get; } = new()
    {
        new("ShiftUp", "Shift Up (Tap)", "A"),
        new("ShiftDown", "Shift Down (Tap)", "X"),
        new("Clutch", "Clutch (Analog / Hold)", "LeftThumbUp"),
        new("Throttle", "Throttle (Analog)", "RightTrigger"),
        new("Brake", "Brake (Analog)", "LeftTrigger"),
        new("Engine", "Engine Start/Stop (Hold)", "DpadDown"),
        new("Toggle", "Toggle Manual Transmission (Hold)", "UNKNOWN"),
        new("ToggleShift", "Cycle Shift Mode (Hold)", "B"),
        new("CycleAssists", "Cycle Assists (Hold)", "UNKNOWN"),
        new("ToggleLC", "Toggle Launch Control (Hold)", "UNKNOWN"),
        new("ToggleCC", "Toggle Cruise Control (Hold)", "UNKNOWN"),
        new("SteerLeft", "Steer Left (Analog)", "LeftThumbLeft"),
        new("SteerRight", "Steer Right (Analog)", "RightThumbRight"),
    };

    // settings_menu.ini -> [MENU] Keyboard bindings
    public ObservableCollection<KeyboardKeyBinding> MenuKeyBindings { get; } = new()
    {
        new("MenuKey", "Open / Close MT Menu", "VK_OEM_4"),
        new("MenuUp", "Menu Up", "UP"),
        new("MenuDown", "Menu Down", "DOWN"),
        new("MenuLeft", "Menu Left", "LEFT"),
        new("MenuRight", "Menu Right", "RIGHT"),
        new("MenuSelect", "Menu Select", "RETURN"),
        new("MenuCancel", "Menu Back / Cancel", "BACKSPACE"),
    };

    // settings_controls.ini -> [CONTROLLER] & [CONTROLLER_NATIVE]
    private int _ctrlHoldTimeMs = 250;
    public int CtrlHoldTimeMs { get => _ctrlHoldTimeMs; set => SetField(ref _ctrlHoldTimeMs, value); }
    private int _ctrlMaxTapTimeMs = 200;
    public int CtrlMaxTapTimeMs { get => _ctrlMaxTapTimeMs; set => SetField(ref _ctrlMaxTapTimeMs, value); }
    private float _ctrlTriggerValue = 0.75f;
    public float CtrlTriggerValue { get => _ctrlTriggerValue; set => SetField(ref _ctrlTriggerValue, value); }
    private bool _ctrlToggleEngine;
    public bool CtrlToggleEngine { get => _ctrlToggleEngine; set => SetField(ref _ctrlToggleEngine, value); }
    private bool _ctrlBlockCarControls = true;
    public bool CtrlBlockCarControls { get => _ctrlBlockCarControls; set => SetField(ref _ctrlBlockCarControls, value); }
    private bool _ctrlIgnoreShiftsUi = true;
    public bool CtrlIgnoreShiftsUi { get => _ctrlIgnoreShiftsUi; set => SetField(ref _ctrlIgnoreShiftsUi, value); }
    private bool _ctrlBlockHShift = true;
    public bool CtrlBlockHShift { get => _ctrlBlockHShift; set => SetField(ref _ctrlBlockHShift, value); }
    private bool _ctrlNativeEnable;
    public bool CtrlNativeEnable { get => _ctrlNativeEnable; set => SetField(ref _ctrlNativeEnable, value); }

    // settings_general.ini
    private bool _genEnable = true;
    public bool GenEnable { get => _genEnable; set => SetField(ref _genEnable, value); }
    private int _genShiftMode = 2;
    public int GenShiftMode { get => _genShiftMode; set => SetField(ref _genShiftMode, value); }
    private bool _genEngineDamage;
    public bool GenEngineDamage { get => _genEngineDamage; set => SetField(ref _genEngineDamage, value); }
    private bool _genEngineStalling = true;
    public bool GenEngineStalling { get => _genEngineStalling; set => SetField(ref _genEngineStalling, value); }
    private bool _genEngineStallingS;
    public bool GenEngineStallingS { get => _genEngineStallingS; set => SetField(ref _genEngineStallingS, value); }
    private bool _genEngineBraking;
    public bool GenEngineBraking { get => _genEngineBraking; set => SetField(ref _genEngineBraking, value); }
    private bool _genHardLimiter = true;
    public bool GenHardLimiter { get => _genHardLimiter; set => SetField(ref _genHardLimiter, value); }
    private bool _genClutchCatching;
    public bool GenClutchCatching { get => _genClutchCatching; set => SetField(ref _genClutchCatching, value); }
    private bool _genClutchShiftingH = true;
    public bool GenClutchShiftingH { get => _genClutchShiftingH; set => SetField(ref _genClutchShiftingH, value); }
    private bool _genClutchShiftingS;
    public bool GenClutchShiftingS { get => _genClutchShiftingS; set => SetField(ref _genClutchShiftingS, value); }

    private bool _genSimpleBike;
    public bool GenSimpleBike { get => _genSimpleBike; set => SetField(ref _genSimpleBike, value); }
    private bool _genHillBrakeWorkaround;
    public bool GenHillBrakeWorkaround { get => _genHillBrakeWorkaround; set => SetField(ref _genHillBrakeWorkaround, value); }
    private bool _genAutoLookBack;
    public bool GenAutoLookBack { get => _genAutoLookBack; set => SetField(ref _genAutoLookBack, value); }
    private bool _genThrottleStart;
    public bool GenThrottleStart { get => _genThrottleStart; set => SetField(ref _genThrottleStart, value); }
    private bool _genLeaveEngineRunning;
    public bool GenLeaveEngineRunning { get => _genLeaveEngineRunning; set => SetField(ref _genLeaveEngineRunning, value); }

    private bool _genAbs;
    public bool GenAbs { get => _genAbs; set => SetField(ref _genAbs, value); }
    private bool _genTcs;
    public bool GenTcs { get => _genTcs; set => SetField(ref _genTcs, value); }
    private bool _genEsp;
    public bool GenEsp { get => _genEsp; set => SetField(ref _genEsp, value); }
    private bool _genLsd;
    public bool GenLsd { get => _genLsd; set => SetField(ref _genLsd, value); }
    private bool _genAwd;
    public bool GenAwd { get => _genAwd; set => SetField(ref _genAwd, value); }
    private bool _genLaunchControl;
    public bool GenLaunchControl { get => _genLaunchControl; set => SetField(ref _genLaunchControl, value); }
    private bool _genCruiseControl;
    public bool GenCruiseControl { get => _genCruiseControl; set => SetField(ref _genCruiseControl, value); }

    private bool _genEnableHud = true;
    public bool GenEnableHud { get => _genEnableHud; set => SetField(ref _genEnableHud, value); }
    private bool _genAlwaysHud = true;
    public bool GenAlwaysHud { get => _genAlwaysHud; set => SetField(ref _genAlwaysHud, value); }
    private string _genSpeedo = "kph";
    public string GenSpeedo { get => _genSpeedo; set => SetField(ref _genSpeedo, value); }
    private bool _genSteeringWheelInfo = true;
    public bool GenSteeringWheelInfo { get => _genSteeringWheelInfo; set => SetField(ref _genSteeringWheelInfo, value); }
    private bool _genAlwaysSteeringWheelInfo;
    public bool GenAlwaysSteeringWheelInfo { get => _genAlwaysSteeringWheelInfo; set => SetField(ref _genAlwaysSteeringWheelInfo, value); }
    private bool _genHidePlayerInFpv;
    public bool GenHidePlayerInFpv { get => _genHidePlayerInFpv; set => SetField(ref _genHidePlayerInFpv, value); }
    private bool _genHideWheelInFpv;
    public bool GenHideWheelInFpv { get => _genHideWheelInFpv; set => SetField(ref _genHideWheelInFpv, value); }
    private bool _genEnableUpdate = true;
    public bool GenEnableUpdate { get => _genEnableUpdate; set => SetField(ref _genEnableUpdate, value); }

    public static string[] GearsAxisOptions { get; } = { "", "lX", "lY", "lZ", "lRx", "lRy", "lRz", "rglSlider0", "rglSlider1" };
    public static string[] SpeedoOptions { get; } = { "off", "kph", "mph", "ms" };
    public static string[] ShiftModeOptions { get; } = { "0 - Sequential", "1 - H-Pattern", "2 - Automatic" };
    public static string[] ControllerButtonOptions { get; } =
    {
        "UNKNOWN", "A", "B", "X", "Y",
        "LeftShoulder", "RightShoulder", "LeftTrigger", "RightTrigger",
        "Back", "Start", "LeftThumb", "RightThumb",
        "DpadUp", "DpadDown", "DpadLeft", "DpadRight",
        "LeftThumbUp", "LeftThumbDown", "LeftThumbLeft", "LeftThumbRight",
        "RightThumbUp", "RightThumbDown", "RightThumbLeft", "RightThumbRight"
    };

    public void Load(string manualTransmissionConfigDir)
    {
        WheelDoc = IniDocument.Load(Path.Combine(manualTransmissionConfigDir, "settings_wheel.ini"));
        GeneralDoc = IniDocument.Load(Path.Combine(manualTransmissionConfigDir, "settings_general.ini"));
        ControlsDoc = IniDocument.Load(Path.Combine(manualTransmissionConfigDir, "settings_controls.ini"));
        MenuDoc = IniDocument.Load(Path.Combine(manualTransmissionConfigDir, "settings_menu.ini"));

        // [INPUT_DEVICES]
        RegisteredDevices.Clear();
        int idx = 0;
        while (true)
        {
            string dev = WheelDoc.GetString("INPUT_DEVICES", $"DEV{idx}", "");
            string guid = WheelDoc.GetString("INPUT_DEVICES", $"GUID{idx}", "");
            if (string.IsNullOrEmpty(dev) || string.IsNullOrEmpty(guid)) break;
            RegisteredDevices.Add(new WheelDeviceEntry { Index = idx, Name = dev, Guid = guid });
            idx++;
        }

        // [MT_OPTIONS]
        EnableWheel = WheelDoc.GetBool("MT_OPTIONS", "EnableWheel", true);
        LogitechLeds = WheelDoc.GetBool("MT_OPTIONS", "LogitechLEDs", false);
        HPatternKeyboard = WheelDoc.GetBool("MT_OPTIONS", "HPatternKeyboard", false);
        UseShifterForAuto = WheelDoc.GetBool("MT_OPTIONS", "UseShifterForAuto", false);
        VrMode = WheelDoc.GetBool("MT_OPTIONS", "VrMode", true);
        ExitHoldSeconds = WheelDoc.GetFloat("MT_OPTIONS", "ExitHoldSeconds", 0.50f);
        ExitPulseSeconds = WheelDoc.GetFloat("MT_OPTIONS", "ExitPulseSeconds", 0.30f);
        ShowExitTimerHud = WheelDoc.GetBool("MT_OPTIONS", "ShowExitTimerHud", true);

        // [FORCE_FEEDBACK]
        FfbEnable = WheelDoc.GetBool("FORCE_FEEDBACK", "Enable", true);
        SatAmpMult = WheelDoc.GetFloat("FORCE_FEEDBACK", "SATAmpMult", 1.0f);
        DamperMax = WheelDoc.GetInt("FORCE_FEEDBACK", "DamperMax", 100);
        DamperMin = WheelDoc.GetInt("FORCE_FEEDBACK", "DamperMin", 40);
        DamperMinSpeed = WheelDoc.GetFloat("FORCE_FEEDBACK", "DamperMinSpeed", 6.4f);
        DetailMult = WheelDoc.GetFloat("FORCE_FEEDBACK", "DetailMult", 4.0f);
        DetailLim = WheelDoc.GetInt("FORCE_FEEDBACK", "DetailLim", 5000);
        DetailMaw = WheelDoc.GetInt("FORCE_FEEDBACK", "DetailMaw", 3);
        CollisionMult = WheelDoc.GetFloat("FORCE_FEEDBACK", "CollisionMult", 2.5f);
        AntiDeadForce = WheelDoc.GetInt("FORCE_FEEDBACK", "AntiDeadForce", 0);
        FfbProfile = WheelDoc.GetInt("FORCE_FEEDBACK", "FFBProfile", 0);
        ResponseCurve = WheelDoc.GetFloat("FORCE_FEEDBACK", "ResponseCurve", 1.0f);
        SlipOptMin = WheelDoc.GetFloat("FORCE_FEEDBACK", "SlipOptMin", 7.5f);
        SlipOptMinMult = WheelDoc.GetFloat("FORCE_FEEDBACK", "SlipOptMinMult", 1.6f);
        SlipOptMax = WheelDoc.GetFloat("FORCE_FEEDBACK", "SlipOptMax", 25.0f);
        SlipOptMaxMult = WheelDoc.GetFloat("FORCE_FEEDBACK", "SlipOptMaxMult", 1.0f);
        SatFactor = WheelDoc.GetFloat("FORCE_FEEDBACK", "SATFactor", 0.80f);
        FfbGamma = WheelDoc.GetFloat("FORCE_FEEDBACK", "Gamma", 0.75f);
        MaxSpeed = WheelDoc.GetFloat("FORCE_FEEDBACK", "MaxSpeed", 80.0f);
        LutFile = WheelDoc.GetString("FORCE_FEEDBACK", "LUTFile", "");

        foreach (var vf in VehicleFfbSettings)
        {
            vf.Enable = WheelDoc.GetBool("FFB_VEHICLES", $"{vf.KeyPrefix}Enable", vf.Enable);
            vf.Intensity = WheelDoc.GetFloat("FFB_VEHICLES", $"{vf.KeyPrefix}Intensity", vf.Intensity);
        }

        // Axes
        foreach (var ax in AllAxes)
        {
            ax.DeviceIndex = WheelDoc.GetInt(ax.Section, "DEVICE", -1);
            ax.Axis = WheelDoc.GetString(ax.Section, "AXIS", "");
            ax.Min = WheelDoc.GetInt(ax.Section, "MIN", 0);
            ax.Max = WheelDoc.GetInt(ax.Section, "MAX", 65535);
            ax.AntiDeadzone = WheelDoc.GetFloat(ax.Section, "ANTIDEADZONE", 0.25f);
            ax.Gamma = WheelDoc.GetFloat(ax.Section, "GAMMA", 1.0f);
        }
        SteerAxis.FfbAxis = WheelDoc.GetString("STEER", "FFB", "lX");
        SteerAxis.Deadzone = WheelDoc.GetFloat("STEER", "DEADZONE", 0.0f);
        SteerAxis.DeadzoneOffset = WheelDoc.GetFloat("STEER", "DEADZONEOFFSET", 0.0f);
        SteerAxis.SteerAngleMax = WheelDoc.GetFloat("STEER", "SteerAngleMax", 900f);
        SteerAxis.SteerAngleCar = WheelDoc.GetFloat("STEER", "SteerAngleCar", 720f);
        SteerAxis.SteerAngleBike = WheelDoc.GetFloat("STEER", "SteerAngleBike", 180f);
        SteerAxis.SteerAngleBoat = WheelDoc.GetFloat("STEER", "SteerAngleBoat", 360f);

        FlyingCarMode = WheelDoc.GetString("NICHE_VEHICLES", "FlyingCarMode", "AutoHandoff");
        FlyingBikeMode = WheelDoc.GetString("NICHE_VEHICLES", "FlyingBikeMode", "AutoHandoff");
        SubmarineMode = WheelDoc.GetString("NICHE_VEHICLES", "SubmarineMode", "HOTAS");
        SubmersibleCarMode = WheelDoc.GetString("NICHE_VEHICLES", "SubmersibleCarMode", "AutoHandoff");
        BoatMode = WheelDoc.GetString("NICHE_VEHICLES", "BoatMode", "Wheel");

        foreach (var b in WheelButtons.Concat(HPatternButtons))
        {
            if (WheelDoc.Has(b.Section, "BUTTON"))
            {
                b.DeviceIndex = WheelDoc.GetInt(b.Section, "DEVICE", 0);
                b.ButtonCode = WheelDoc.GetInt(b.Section, "BUTTON", -1);
                b.ButtonCode2 = WheelDoc.GetInt(b.Section, "BUTTON2", -1);
            }
            else
            {
                b.DeviceIndex = b.DefaultButton >= 0 ? 0 : -1;
                b.ButtonCode = b.DefaultButton;
                b.ButtonCode2 = b.DefaultButton2;
            }
        }

        // [CUSTOM_CONTROLS]
        CustomControlBindings.Clear();
        var rxCustom = new Regex(@"^DEV(\d+)BUTTON(-?\d+)(?:\+(-?\d+))?$", RegexOptions.IgnoreCase);
        foreach (var (k, v) in WheelDoc.GetSectionPairs("CUSTOM_CONTROLS"))
        {
            var m = rxCustom.Match(k);
            if (!m.Success) continue;
            CustomControlBindings.Add(new WheelCustomControlBinding
            {
                DeviceIndex = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                ButtonCode = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                ButtonCode2 = m.Groups[3].Success ? int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) : -1,
                ControlIdsText = v
            });
        }

        // [TO_KEYBOARD]
        ToKeyboardBindings.Clear();
        var rx = new Regex(@"^DEV(\d+)BUTTON(-?\d+)$", RegexOptions.IgnoreCase);
        foreach (var (k, v) in WheelDoc.GetSectionPairs("TO_KEYBOARD"))
        {
            var m = rx.Match(k);
            if (!m.Success) continue;
            ToKeyboardBindings.Add(new WheelToKeyboardBinding
            {
                DeviceIndex = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                ButtonCode = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                KeyName = v
            });
        }

        // settings_controls.ini
        foreach (var kb in KeyboardBindings)
            kb.KeyName = ControlsDoc.GetString("KEYBOARD", kb.IniKey, kb.DefaultKey);
        foreach (var cb in ControllerBindings)
            cb.ButtonName = ControlsDoc.GetString("CONTROLLER", cb.IniKey, cb.DefaultButton);

        CtrlHoldTimeMs = ControlsDoc.GetInt("CONTROLLER", "HoldTimeMs", 250);
        CtrlMaxTapTimeMs = ControlsDoc.GetInt("CONTROLLER", "MaxTapTimeMs", 200);
        CtrlTriggerValue = ControlsDoc.GetFloat("CONTROLLER", "TriggerValue", 0.75f);
        CtrlToggleEngine = ControlsDoc.GetBool("CONTROLLER", "ToggleEngine", false);
        CtrlBlockCarControls = ControlsDoc.GetBool("CONTROLLER", "BlockCarControls", true);
        CtrlIgnoreShiftsUi = ControlsDoc.GetBool("CONTROLLER", "IgnoreShiftsUI", true);
        CtrlBlockHShift = ControlsDoc.GetBool("CONTROLLER", "BlockHShift", true);
        CtrlNativeEnable = ControlsDoc.GetBool("CONTROLLER_NATIVE", "Enable", false);

        // settings_menu.ini
        foreach (var mk in MenuKeyBindings)
            mk.KeyName = MenuDoc.GetString("MENU", mk.IniKey, mk.DefaultKey);

        // settings_general.ini
        GenEnable = GeneralDoc.GetBool("MT_OPTIONS", "Enable", true);
        GenShiftMode = GeneralDoc.GetInt("MT_OPTIONS", "ShiftMode", 2);
        GenEngineDamage = GeneralDoc.GetBool("MT_OPTIONS", "EngineDamage", false);
        GenEngineStalling = GeneralDoc.GetBool("MT_OPTIONS", "EngineStalling", true);
        GenEngineStallingS = GeneralDoc.GetBool("MT_OPTIONS", "EngineStallingS", false);
        GenEngineBraking = GeneralDoc.GetBool("MT_OPTIONS", "EngineBraking", false);
        GenHardLimiter = GeneralDoc.GetBool("MT_OPTIONS", "HardLimiter", true);
        GenClutchCatching = GeneralDoc.GetBool("MT_OPTIONS", "ClutchCatching", false);
        GenClutchShiftingH = GeneralDoc.GetBool("MT_OPTIONS", "ClutchShiftingH", true);
        GenClutchShiftingS = GeneralDoc.GetBool("MT_OPTIONS", "ClutchShiftingS", false);

        GenSimpleBike = GeneralDoc.GetBool("GAMEPLAY_ASSISTS", "SimpleBike", false);
        GenHillBrakeWorkaround = GeneralDoc.GetBool("GAMEPLAY_ASSISTS", "HillBrakeWorkaround", false);
        GenAutoLookBack = GeneralDoc.GetBool("GAMEPLAY_ASSISTS", "AutoLookBack", false);
        GenThrottleStart = GeneralDoc.GetBool("GAMEPLAY_ASSISTS", "ThrottleStart", false);
        GenLeaveEngineRunning = GeneralDoc.GetBool("GAMEPLAY_ASSISTS", "LeaveEngineRunning", false);

        GenAbs = GeneralDoc.GetBool("DRIVING_ASSISTS", "ABS", false);
        GenTcs = GeneralDoc.GetBool("DRIVING_ASSISTS", "TCS", false);
        GenEsp = GeneralDoc.GetBool("DRIVING_ASSISTS", "ESP", false);
        GenLsd = GeneralDoc.GetBool("DRIVING_ASSISTS", "LSD", false);
        GenAwd = GeneralDoc.GetBool("DRIVING_ASSISTS", "AWD", false);
        GenLaunchControl = GeneralDoc.GetBool("DRIVING_ASSISTS", "LaunchControl", false);
        GenCruiseControl = GeneralDoc.GetBool("DRIVING_ASSISTS", "CruiseControl", false);

        GenEnableHud = GeneralDoc.GetBool("HUD", "EnableHUD", true);
        GenAlwaysHud = GeneralDoc.GetBool("HUD", "AlwaysHUD", true);
        GenSpeedo = GeneralDoc.GetString("HUD", "Speedo", "kph");
        GenSteeringWheelInfo = GeneralDoc.GetBool("HUD", "SteeringWheelInfo", true);
        GenAlwaysSteeringWheelInfo = GeneralDoc.GetBool("HUD", "AlwaysSteeringWheelInfo", false);

        GenHidePlayerInFpv = GeneralDoc.GetBool("MISC", "HidePlayerInFPV", false);
        GenHideWheelInFpv = GeneralDoc.GetBool("MISC", "HideWheelInFPV", false);
        GenEnableUpdate = GeneralDoc.GetBool("UPDATE", "EnableUpdate", true);
    }

    public void Save()
    {
        var devPairs = RegisteredDevices.OrderBy(d => d.Index).SelectMany((d, i) =>
        {
            d.Index = i;
            return new[] { ($"DEV{i}", d.Name), ($"GUID{i}", d.Guid) };
        });
        WheelDoc.ReplaceSectionPairs("INPUT_DEVICES", devPairs);

        WheelDoc.SetBool("MT_OPTIONS", "EnableWheel", EnableWheel);
        WheelDoc.SetBool("MT_OPTIONS", "LogitechLEDs", LogitechLeds);
        WheelDoc.SetBool("MT_OPTIONS", "HPatternKeyboard", HPatternKeyboard);
        WheelDoc.SetBool("MT_OPTIONS", "UseShifterForAuto", UseShifterForAuto);
        WheelDoc.SetBool("MT_OPTIONS", "VrMode", VrMode);
        WheelDoc.SetFloat("MT_OPTIONS", "ExitHoldSeconds", Math.Clamp(ExitHoldSeconds, 0f, 10f), "0.00");
        WheelDoc.SetFloat("MT_OPTIONS", "ExitPulseSeconds", Math.Clamp(ExitPulseSeconds, 0.05f, 3f), "0.00");
        WheelDoc.SetBool("MT_OPTIONS", "ShowExitTimerHud", ShowExitTimerHud);

        WheelDoc.SetBool("FORCE_FEEDBACK", "Enable", FfbEnable);
        WheelDoc.SetFloat("FORCE_FEEDBACK", "SATAmpMult", SatAmpMult, "0.######");
        WheelDoc.SetInt("FORCE_FEEDBACK", "DamperMax", DamperMax);
        WheelDoc.SetInt("FORCE_FEEDBACK", "DamperMin", DamperMin);
        WheelDoc.SetFloat("FORCE_FEEDBACK", "DamperMinSpeed", DamperMinSpeed, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "DetailMult", DetailMult, "0.######");
        WheelDoc.SetInt("FORCE_FEEDBACK", "DetailLim", DetailLim);
        WheelDoc.SetInt("FORCE_FEEDBACK", "DetailMaw", DetailMaw);
        WheelDoc.SetFloat("FORCE_FEEDBACK", "CollisionMult", CollisionMult, "0.######");
        WheelDoc.SetInt("FORCE_FEEDBACK", "AntiDeadForce", AntiDeadForce);
        WheelDoc.SetInt("FORCE_FEEDBACK", "FFBProfile", FfbProfile);
        WheelDoc.SetFloat("FORCE_FEEDBACK", "ResponseCurve", ResponseCurve, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "SlipOptMin", SlipOptMin, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "SlipOptMinMult", SlipOptMinMult, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "SlipOptMax", SlipOptMax, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "SlipOptMaxMult", SlipOptMaxMult, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "SATFactor", SatFactor, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "Gamma", FfbGamma, "0.######");
        WheelDoc.SetFloat("FORCE_FEEDBACK", "MaxSpeed", MaxSpeed, "0.######");
        if (!string.IsNullOrEmpty(LutFile) || WheelDoc.Has("FORCE_FEEDBACK", "LUTFile"))
            WheelDoc.SetString("FORCE_FEEDBACK", "LUTFile", LutFile);

        foreach (var vf in VehicleFfbSettings)
        {
            WheelDoc.SetBool("FFB_VEHICLES", $"{vf.KeyPrefix}Enable", vf.Enable);
            WheelDoc.SetFloat("FFB_VEHICLES", $"{vf.KeyPrefix}Intensity", vf.Intensity, "0.##");
        }

        WheelDoc.SetString("NICHE_VEHICLES", "FlyingCarMode", FlyingCarMode);
        WheelDoc.SetString("NICHE_VEHICLES", "FlyingBikeMode", FlyingBikeMode);
        WheelDoc.SetString("NICHE_VEHICLES", "SubmarineMode", SubmarineMode);
        WheelDoc.SetString("NICHE_VEHICLES", "SubmersibleCarMode", SubmersibleCarMode);
        WheelDoc.SetString("NICHE_VEHICLES", "BoatMode", BoatMode);

        foreach (var ax in AllAxes)
        {
            WheelDoc.SetInt(ax.Section, "DEVICE", ax.DeviceIndex);
            WheelDoc.SetString(ax.Section, "AXIS", ax.Axis);
            WheelDoc.SetInt(ax.Section, "MIN", ax.Min);
            WheelDoc.SetInt(ax.Section, "MAX", ax.Max);
            if (ax.HasAntiDeadzoneAndGamma)
            {
                WheelDoc.SetFloat(ax.Section, "ANTIDEADZONE", ax.AntiDeadzone, "0.######");
                WheelDoc.SetFloat(ax.Section, "GAMMA", ax.Gamma, "0.######");
            }
        }
        WheelDoc.SetString("STEER", "FFB", SteerAxis.FfbAxis);
        WheelDoc.SetFloat("STEER", "DEADZONE", SteerAxis.Deadzone, "0.######");
        WheelDoc.SetFloat("STEER", "DEADZONEOFFSET", SteerAxis.DeadzoneOffset, "0.######");
        WheelDoc.SetFloat("STEER", "SteerAngleMax", SteerAxis.SteerAngleMax, "0.######");
        WheelDoc.SetFloat("STEER", "SteerAngleCar", SteerAxis.SteerAngleCar, "0.######");
        WheelDoc.SetFloat("STEER", "SteerAngleBike", SteerAxis.SteerAngleBike, "0.######");
        WheelDoc.SetFloat("STEER", "SteerAngleBoat", SteerAxis.SteerAngleBoat, "0.######");

        foreach (var b in WheelButtons.Concat(HPatternButtons))
        {
            if (b.AlwaysWriteSection || b.ButtonCode >= 0 || WheelDoc.Has(b.Section, "BUTTON"))
            {
                WheelDoc.SetInt(b.Section, "DEVICE", Math.Max(0, b.DeviceIndex));
                WheelDoc.SetInt(b.Section, "BUTTON", b.ButtonCode);
                if (b.ButtonCode2 >= 0 || WheelDoc.Has(b.Section, "BUTTON2"))
                    WheelDoc.SetInt(b.Section, "BUTTON2", b.ButtonCode2);
            }
        }

        WheelDoc.ReplaceSectionPairs("CUSTOM_CONTROLS", CustomControlBindings
            .Where(c => c.ButtonCode >= 0 && !string.IsNullOrWhiteSpace(c.ControlIdsText))
            .Select(c =>
            {
                string key = c.ButtonCode2 >= 0 && c.ButtonCode2 != c.ButtonCode
                    ? $"DEV{c.DeviceIndex}BUTTON{c.ButtonCode}+{c.ButtonCode2}"
                    : $"DEV{c.DeviceIndex}BUTTON{c.ButtonCode}";
                return (key, c.ControlIdsText.Trim());
            }));

        WheelDoc.ReplaceSectionPairs("TO_KEYBOARD", ToKeyboardBindings
            .Where(t => t.ButtonCode >= 0 && !string.IsNullOrWhiteSpace(t.KeyName))
            .Select(t => ($"DEV{t.DeviceIndex}BUTTON{t.ButtonCode}", t.KeyName.Trim())));

        foreach (var kb in KeyboardBindings)
        {
            string val = string.IsNullOrWhiteSpace(kb.KeyName) ? "UNKNOWN" : kb.KeyName.Trim();
            if (val != "UNKNOWN" || ControlsDoc.Has("KEYBOARD", kb.IniKey))
                ControlsDoc.SetString("KEYBOARD", kb.IniKey, val);
        }
        foreach (var cb in ControllerBindings)
        {
            string val = string.IsNullOrWhiteSpace(cb.ButtonName) ? "UNKNOWN" : cb.ButtonName.Trim();
            if (val != cb.DefaultButton || ControlsDoc.Has("CONTROLLER", cb.IniKey))
                ControlsDoc.SetString("CONTROLLER", cb.IniKey, val);
        }

        ControlsDoc.SetInt("CONTROLLER", "HoldTimeMs", CtrlHoldTimeMs);
        ControlsDoc.SetInt("CONTROLLER", "MaxTapTimeMs", CtrlMaxTapTimeMs);
        ControlsDoc.SetFloat("CONTROLLER", "TriggerValue", CtrlTriggerValue, "0.######");
        ControlsDoc.SetBool("CONTROLLER", "ToggleEngine", CtrlToggleEngine);
        ControlsDoc.SetBool("CONTROLLER", "BlockCarControls", CtrlBlockCarControls);
        ControlsDoc.SetBool("CONTROLLER", "IgnoreShiftsUI", CtrlIgnoreShiftsUi);
        ControlsDoc.SetBool("CONTROLLER", "BlockHShift", CtrlBlockHShift);
        ControlsDoc.SetBool("CONTROLLER_NATIVE", "Enable", CtrlNativeEnable);

        foreach (var mk in MenuKeyBindings)
            MenuDoc.SetString("MENU", mk.IniKey, string.IsNullOrWhiteSpace(mk.KeyName) ? "UNKNOWN" : mk.KeyName.Trim());

        GeneralDoc.SetBool("MT_OPTIONS", "Enable", GenEnable);
        GeneralDoc.SetInt("MT_OPTIONS", "ShiftMode", GenShiftMode);
        GeneralDoc.SetBool("MT_OPTIONS", "EngineDamage", GenEngineDamage);
        GeneralDoc.SetBool("MT_OPTIONS", "EngineStalling", GenEngineStalling);
        GeneralDoc.SetBool("MT_OPTIONS", "EngineStallingS", GenEngineStallingS);
        GeneralDoc.SetBool("MT_OPTIONS", "EngineBraking", GenEngineBraking);
        GeneralDoc.SetBool("MT_OPTIONS", "HardLimiter", GenHardLimiter);
        GeneralDoc.SetBool("MT_OPTIONS", "ClutchCatching", GenClutchCatching);
        GeneralDoc.SetBool("MT_OPTIONS", "ClutchShiftingH", GenClutchShiftingH);
        GeneralDoc.SetBool("MT_OPTIONS", "ClutchShiftingS", GenClutchShiftingS);

        GeneralDoc.SetBool("GAMEPLAY_ASSISTS", "SimpleBike", GenSimpleBike);
        GeneralDoc.SetBool("GAMEPLAY_ASSISTS", "HillBrakeWorkaround", GenHillBrakeWorkaround);
        GeneralDoc.SetBool("GAMEPLAY_ASSISTS", "AutoLookBack", GenAutoLookBack);
        GeneralDoc.SetBool("GAMEPLAY_ASSISTS", "ThrottleStart", GenThrottleStart);
        GeneralDoc.SetBool("GAMEPLAY_ASSISTS", "LeaveEngineRunning", GenLeaveEngineRunning);

        GeneralDoc.SetBool("DRIVING_ASSISTS", "ABS", GenAbs);
        GeneralDoc.SetBool("DRIVING_ASSISTS", "TCS", GenTcs);
        GeneralDoc.SetBool("DRIVING_ASSISTS", "ESP", GenEsp);
        GeneralDoc.SetBool("DRIVING_ASSISTS", "LSD", GenLsd);
        GeneralDoc.SetBool("DRIVING_ASSISTS", "AWD", GenAwd);
        GeneralDoc.SetBool("DRIVING_ASSISTS", "LaunchControl", GenLaunchControl);
        GeneralDoc.SetBool("DRIVING_ASSISTS", "CruiseControl", GenCruiseControl);

        GeneralDoc.SetBool("HUD", "EnableHUD", GenEnableHud);
        GeneralDoc.SetBool("HUD", "AlwaysHUD", GenAlwaysHud);
        GeneralDoc.SetString("HUD", "Speedo", GenSpeedo);
        GeneralDoc.SetBool("HUD", "SteeringWheelInfo", GenSteeringWheelInfo);
        GeneralDoc.SetBool("HUD", "AlwaysSteeringWheelInfo", GenAlwaysSteeringWheelInfo);

        GeneralDoc.SetBool("MISC", "HidePlayerInFPV", GenHidePlayerInFpv);
        GeneralDoc.SetBool("MISC", "HideWheelInFPV", GenHideWheelInFpv);
        GeneralDoc.SetBool("UPDATE", "EnableUpdate", GenEnableUpdate);

        WheelDoc.Save();
        GeneralDoc.Save();
        ControlsDoc.Save();
        MenuDoc.Save();
    }

    public void ClearAllBindingsForNewWheel()
    {
        foreach (var ax in AllAxes)
        {
            ax.DeviceIndex = -1;
            ax.Axis = "";
        }
        foreach (var b in WheelButtons.Concat(HPatternButtons))
        {
            b.ButtonCode = -1;
            b.ButtonCode2 = -1;
        }
        CustomControlBindings.Clear();
        ToKeyboardBindings.Clear();
    }

    public void ResetToDefaultWheelBindings()
    {
        foreach (var b in WheelButtons.Concat(HPatternButtons))
        {
            b.DeviceIndex = b.DefaultButton >= 0 ? 0 : -1;
            b.ButtonCode = b.DefaultButton;
            b.ButtonCode2 = b.DefaultButton2;
        }
    }
}
