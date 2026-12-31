using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GTAVPeripheralsManager.Models;

public enum VehicleKind
{
    Car = 0,
    Motorcycle = 1,
    Bicycle = 2,
    Plane = 3,
    Helicopter = 4,
    FlyingHybrid = 5,
    Boat = 6,
    Submarine = 7
}

public enum DriveMode
{
    Arcade = 0,
    Automatic = 1,
    Manual = 2
}

public sealed class DeviceSlotModel : ObservableObject
{
    public int SlotIndex { get; }
    public string SlotTag => $"D{SlotIndex}";

    private string _name = "";
    public string Name
    {
        get => _name;
        set { if (SetField(ref _name, value)) OnPropertyChanged(nameof(SummaryText)); }
    }

    private string _guid = "";
    public string Guid
    {
        get => _guid;
        set { if (SetField(ref _guid, value)) OnPropertyChanged(nameof(SummaryText)); }
    }

    private string _liveStatus = "Not connected / unassigned";
    public string LiveStatus
    {
        get => _liveStatus;
        set => SetField(ref _liveStatus, value);
    }

    private bool _isConnected;
    public bool IsConnected
    {
        get => _isConnected;
        set => SetField(ref _isConnected, value);
    }

    public string SummaryText => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Guid)
        ? "(Unassigned)"
        : $"{Name} {(string.IsNullOrWhiteSpace(Guid) ? "" : Guid)}".Trim();

    public DeviceSlotModel(int idx) => SlotIndex = idx;
}

public sealed class AxisBindingRow : ObservableObject
{
    public static string[] DeviceSlotOptions { get; } =
        { "(None)", "D0", "D1", "D2", "D3", "D4", "D5", "D6", "D7", "D8", "D9", "D10", "D11", "D12", "D13", "D14", "D15" };

    public static string[] AxisNameOptions { get; } =
        { "", "X", "Y", "Z", "RX", "RY", "RZ", "SLIDER0", "SLIDER1" };

    public static string[] StateModeOptions { get; } =
        { "Always", "Ground", "Air", "Underwater" };

    public int SlotId { get; }
    public string SlotKey { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public bool IsCenteredBipolar { get; }

    private int _altIndex = 1;
    public int AltIndex
    {
        get => _altIndex;
        set
        {
            if (SetField(ref _altIndex, Math.Clamp(value, 1, 8)))
            {
                OnPropertyChanged(nameof(IsAlternate));
                OnPropertyChanged(nameof(DisplayNameWithAlt));
            }
        }
    }
    public bool IsAlternate => AltIndex > 1;
    public string DisplayNameWithAlt => AltIndex > 1 ? $"{DisplayName} (#{AltIndex})" : DisplayName;

    private string _stateMode = "Always";
    public string StateMode
    {
        get => _stateMode;
        set { if (SetField(ref _stateMode, value)) Changed?.Invoke(); }
    }

    private int _deviceSlot = -1;
    public int DeviceSlot
    {
        get => _deviceSlot;
        set
        {
            int clamped = (value >= 0 && value < 16) ? value : -1;
            if (SetField(ref _deviceSlot, clamped))
            {
                OnPropertyChanged(nameof(DeviceTag));
                OnPropertyChanged(nameof(IsBound));
                Changed?.Invoke();
            }
        }
    }

    public string DeviceTag
    {
        get => DeviceSlot >= 0 ? $"D{DeviceSlot}" : "(None)";
        set
        {
            if (string.IsNullOrWhiteSpace(value) || !value.StartsWith("D", StringComparison.OrdinalIgnoreCase) ||
                !int.TryParse(value.AsSpan(1), out int idx))
            {
                DeviceSlot = -1;
            }
            else
            {
                DeviceSlot = idx;
            }
        }
    }

    private string _axisName = "";
    public string AxisName
    {
        get => _axisName;
        set
        {
            if (SetField(ref _axisName, (value ?? "").Trim().ToUpperInvariant()))
            {
                OnPropertyChanged(nameof(IsBound));
                Changed?.Invoke();
            }
        }
    }

    private int _minRaw;
    public int MinRaw { get => _minRaw; set { if (SetField(ref _minRaw, value)) Changed?.Invoke(); } }

    private int _maxRaw = 65535;
    public int MaxRaw { get => _maxRaw; set { if (SetField(ref _maxRaw, value)) Changed?.Invoke(); } }

    private bool _invert;
    public bool Invert { get => _invert; set { if (SetField(ref _invert, value)) Changed?.Invoke(); } }

    private float _deadzone;
    public float Deadzone { get => _deadzone; set { if (SetField(ref _deadzone, Math.Clamp(value, 0f, 0.90f))) Changed?.Invoke(); } }

    private float _curve = 1.0f;
    public float Curve { get => _curve; set { if (SetField(ref _curve, Math.Clamp(value, 0.1f, 5f))) Changed?.Invoke(); } }

    private float _sensitivity = 1.0f;
    public float Sensitivity { get => _sensitivity; set { if (SetField(ref _sensitivity, Math.Clamp(value, 0.05f, 4f))) Changed?.Invoke(); } }

    private float _maxOutput = 1.0f;
    public float MaxOutput { get => _maxOutput; set { if (SetField(ref _maxOutput, Math.Clamp(value, 0.05f, 2f))) Changed?.Invoke(); } }

    private string _liveValueText = "--";
    public string LiveValueText { get => _liveValueText; set => SetField(ref _liveValueText, value); }

    private double _liveMeter01;
    public double LiveMeter01 { get => _liveMeter01; set => SetField(ref _liveMeter01, Math.Clamp(value, 0.0, 1.0)); }

    private bool _hasConflict;
    public bool HasConflict { get => _hasConflict; set => SetField(ref _hasConflict, value); }

    private string _conflictText = "";
    public string ConflictText { get => _conflictText; set => SetField(ref _conflictText, value); }

    public bool IsBound => DeviceSlot >= 0 && !string.IsNullOrEmpty(AxisName);

    internal Action? Changed { get; set; }

    public AxisBindingRow(int slotId, string slotKey, string displayName, string description, bool isCenteredBipolar, string defaultState, int altIndex = 1)
    {
        SlotId = slotId;
        SlotKey = slotKey;
        DisplayName = displayName;
        Description = description;
        IsCenteredBipolar = isCenteredBipolar;
        _stateMode = defaultState;
        _altIndex = Math.Clamp(altIndex, 1, 8);
    }

    public void Clear()
    {
        _deviceSlot = -1;
        _axisName = "";
        _minRaw = 0;
        _maxRaw = 65535;
        _invert = false;
        _deadzone = 0f;
        _curve = 1.0f;
        _sensitivity = 1.0f;
        _maxOutput = 1.0f;
        OnPropertyChanged(nameof(DeviceSlot));
        OnPropertyChanged(nameof(DeviceTag));
        OnPropertyChanged(nameof(AxisName));
        OnPropertyChanged(nameof(MinRaw));
        OnPropertyChanged(nameof(MaxRaw));
        OnPropertyChanged(nameof(Invert));
        OnPropertyChanged(nameof(Deadzone));
        OnPropertyChanged(nameof(Curve));
        OnPropertyChanged(nameof(Sensitivity));
        OnPropertyChanged(nameof(MaxOutput));
        OnPropertyChanged(nameof(IsBound));
        Changed?.Invoke();
    }

    public string SerializeIni()
    {
        string d = DeviceSlot >= 0 ? $"D{DeviceSlot}" : "None";
        return string.Create(CultureInfo.InvariantCulture,
            $"{d}|{AxisName}|{MinRaw}|{MaxRaw}|{(Invert ? "true" : "false")}|{Deadzone:0.00}|{Curve:0.00}|{Sensitivity:0.00}|{MaxOutput:0.00}|{StateMode}");
    }

    public void ParseIni(string val)
    {
        string[] parts = (val ?? "").Split('|');
        int dev = -1;
        if (parts.Length >= 1)
        {
            string p0 = parts[0].Trim();
            if (p0.StartsWith("D", StringComparison.OrdinalIgnoreCase) && int.TryParse(p0.AsSpan(1), out int di) && di >= 0 && di < 16)
                dev = di;
        }
        _deviceSlot = dev;
        _axisName = parts.Length >= 2 ? parts[1].Trim().ToUpperInvariant() : "";
        if (parts.Length >= 3 && int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int mn)) _minRaw = mn;
        if (parts.Length >= 4 && int.TryParse(parts[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int mx)) _maxRaw = mx;
        if (parts.Length >= 5) _invert = ParseBool(parts[4], false);
        if (parts.Length >= 6 && float.TryParse(parts[5].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float dz)) _deadzone = Math.Clamp(dz, 0f, 0.90f);
        if (parts.Length >= 7 && float.TryParse(parts[6].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float cv)) _curve = Math.Clamp(cv, 0.1f, 5f);
        if (parts.Length >= 8 && float.TryParse(parts[7].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float sv)) _sensitivity = Math.Clamp(sv, 0.05f, 4f);
        if (parts.Length >= 9 && float.TryParse(parts[8].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float mo)) _maxOutput = Math.Clamp(mo, 0.05f, 2f);
        if (parts.Length >= 10 && !string.IsNullOrWhiteSpace(parts[9]))
        {
            string st = parts[9].Trim();
            _stateMode = st.ToLowerInvariant() switch
            {
                "ground" or "road" => "Ground",
                "air" or "flight" => "Air",
                "underwater" or "sub" => "Underwater",
                _ => "Always"
            };
        }
        OnPropertyChanged(string.Empty);
    }

    internal static bool ParseBool(string raw, bool def)
    {
        string t = (raw ?? "").Trim().ToLowerInvariant();
        if (t is "1" or "true" or "yes" or "on") return true;
        if (t is "0" or "false" or "no" or "off") return false;
        return def;
    }
}

public sealed class ActionBindingRow : ObservableObject
{
    public int ActionId { get; }
    public string ActionKey { get; }
    public string DisplayName { get; }
    public string Category { get; }

    private string _chordText = "";
    public string ChordText
    {
        get => _chordText;
        set
        {
            if (SetField(ref _chordText, (value ?? "").Trim()))
                Changed?.Invoke();
        }
    }

    private bool _isActiveLive;
    public bool IsActiveLive { get => _isActiveLive; set => SetField(ref _isActiveLive, value); }

    private bool _hasConflict;
    public bool HasConflict { get => _hasConflict; set => SetField(ref _hasConflict, value); }

    private string _conflictText = "";
    public string ConflictText { get => _conflictText; set => SetField(ref _conflictText, value); }

    internal Action? Changed { get; set; }

    public ActionBindingRow(int actionId, string key, string displayName, string category)
    {
        ActionId = actionId;
        ActionKey = key;
        DisplayName = displayName;
        Category = category;
    }
}

public sealed class PauseBindingRow : ObservableObject
{
    public int PauseId { get; }
    public string PauseKey { get; }
    public string DisplayName { get; }

    private string _chordText = "";
    public string ChordText
    {
        get => _chordText;
        set
        {
            if (SetField(ref _chordText, (value ?? "").Trim()))
                Changed?.Invoke();
        }
    }

    private bool _hasConflict;
    public bool HasConflict { get => _hasConflict; set => SetField(ref _hasConflict, value); }

    private string _conflictText = "";
    public string ConflictText { get => _conflictText; set => SetField(ref _conflictText, value); }

    internal Action? Changed { get; set; }

    public PauseBindingRow(int id, string key, string displayName)
    {
        PauseId = id;
        PauseKey = key;
        DisplayName = displayName;
    }
}

public sealed class VehicleProfileModel : ObservableObject
{
    public VehicleKind Kind { get; }
    public string SectionName => $"Vehicle.{Kind}";

    private bool _enabled = true;
    public bool Enabled { get => _enabled; set { if (SetField(ref _enabled, value)) Changed?.Invoke(); } }

    private bool _blockOtherControllers = true;
    public bool BlockOtherControllers { get => _blockOtherControllers; set { if (SetField(ref _blockOtherControllers, value)) Changed?.Invoke(); } }

    private bool _vtolUseHeliCurves = true;
    public bool VtolUseHeliCurves { get => _vtolUseHeliCurves; set { if (SetField(ref _vtolUseHeliCurves, value)) Changed?.Invoke(); } }

    private float _vtolNozzleThreshold = 0.50f;
    public float VtolNozzleThreshold { get => _vtolNozzleThreshold; set { if (SetField(ref _vtolNozzleThreshold, Math.Clamp(value, 0.05f, 1.0f))) Changed?.Invoke(); } }

    // Per-vehicle Force Feedback (Overall Intensity + Expandable Advanced Action Multipliers, 0.0 .. 2.0)
    private bool _ffbEnabled = true;
    public bool FfbEnabled { get => _ffbEnabled; set { if (SetField(ref _ffbEnabled, value)) Changed?.Invoke(); } }

    private float _ffbIntensity = 1.00f;
    public float FfbIntensity { get => _ffbIntensity; set { if (SetField(ref _ffbIntensity, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private bool _ffbAdvanced;
    public bool FfbAdvanced { get => _ffbAdvanced; set { if (SetField(ref _ffbAdvanced, value)) Changed?.Invoke(); } }

    private float _ffbGrip = 1.00f;
    public float FfbGrip { get => _ffbGrip; set { if (SetField(ref _ffbGrip, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbSkid = 1.00f;
    public float FfbSkid { get => _ffbSkid; set { if (SetField(ref _ffbSkid, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbIdle = 1.00f;
    public float FfbIdle { get => _ffbIdle; set { if (SetField(ref _ffbIdle, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbRev = 1.00f;
    public float FfbRev { get => _ffbRev; set { if (SetField(ref _ffbRev, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbShiftKick = 1.00f;
    public float FfbShiftKick { get => _ffbShiftKick; set { if (SetField(ref _ffbShiftKick, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbDetail = 1.00f;
    public float FfbDetail { get => _ffbDetail; set { if (SetField(ref _ffbDetail, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbCrash = 1.00f;
    public float FfbCrash { get => _ffbCrash; set { if (SetField(ref _ffbCrash, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    private float _ffbDamper = 1.00f;
    public float FfbDamper { get => _ffbDamper; set { if (SetField(ref _ffbDamper, Math.Clamp(value, 0.0f, 2.0f))) Changed?.Invoke(); } }

    public bool InheritsCarFfbInGroundMode => Kind is VehicleKind.FlyingHybrid or VehicleKind.Submarine;
    public string FfbInheritanceNote => Kind switch
    {
        VehicleKind.FlyingHybrid => "Car Mode Inheritance: While driving on the road in Ground Mode, this vehicle automatically uses your Cars & Trucks Force Feedback settings. The sliders below tune Hover & Flight Mode.",
        VehicleKind.Submarine => "Car Mode Inheritance: While driving on land in Ground Mode (e.g. Toreador / Stromberg), this vehicle automatically uses your Cars & Trucks Force Feedback settings. The sliders below tune Underwater Mode.",
        _ => ""
    };

    public string FfbModeSubtitle => Kind switch
    {
        VehicleKind.Car => "Cornering grip, tire skidding, engine idle & revving harmonics, gear-shift kicks, road detail, and crashes.",
        VehicleKind.Motorcycle => "Counter-steer load, tire slip, engine idle & RPM harmonics, shift kicks, and 180° handlebar soft-stop.",
        VehicleKind.Bicycle => "Curb & surface detail, hard-braking skid rumble, landing impacts, and 180° handlebar soft-stop.",
        VehicleKind.Plane => "Jet aerodynamic G-load, high-G & stall buffeting, turbine hum, runway detail, and airspeed damper.",
        VehicleKind.Helicopter => "Main rotor RPM vibration, cyclic aero load, wind turbulence, and hard-landing impacts.",
        VehicleKind.FlyingHybrid => "Hover/jet aerodynamic G-load, high-speed buffeting, thruster hum, and collision impacts.",
        VehicleKind.Boat => "Waves lapping & hull chop, rudder water drag, marine engine idle & revving, and wake slams.",
        VehicleKind.Submarine => "Water breaching & plunge splash, underwater hull collisions, and rocket/propeller thruster rumble.",
        _ => ""
    };

    public bool ShowFfbGrip => Kind != VehicleKind.Bicycle;
    public string FfbGripLabel => Kind switch
    {
        VehicleKind.Plane or VehicleKind.FlyingHybrid => "Jet Aerodynamic G-Load",
        VehicleKind.Helicopter => "Cyclic Wind & Aero Load",
        VehicleKind.Boat => "Rudder Water Drag",
        VehicleKind.Submarine => "Underwater Current / Steering Drag",
        _ => "Cornering Grip & Self-Aligning Torque"
    };

    public bool ShowFfbSkid => Kind is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.Bicycle or VehicleKind.Plane or VehicleKind.Helicopter or VehicleKind.FlyingHybrid;
    public string FfbSkidLabel => Kind switch
    {
        VehicleKind.Bicycle => "Hard-Braking Tire Skid Rumble",
        VehicleKind.Plane or VehicleKind.FlyingHybrid => "Turbulence & High-G Buffeting",
        VehicleKind.Helicopter => "Wind Turbulence & Vortex Buffeting",
        _ => "Tire Skidding, Wheelspin & Lockup"
    };

    public bool ShowFfbIdle => Kind is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.Boat;
    public string FfbIdleLabel => Kind == VehicleKind.Boat ? "Marine Engine Idling" : "Engine Idling Thrum";

    public bool ShowFfbRev => Kind != VehicleKind.Bicycle;
    public string FfbRevLabel => Kind switch
    {
        VehicleKind.Plane or VehicleKind.FlyingHybrid => "Jet Engine & Afterburner Hum",
        VehicleKind.Helicopter => "Main Rotor & RPM Vibration",
        VehicleKind.Boat => "Marine Throttle Revving",
        VehicleKind.Submarine => "Propeller & Rocket-Boost Thruster Rumble",
        _ => "Engine Revving RPM Harmonic"
    };

    public bool ShowFfbShiftKick => Kind is VehicleKind.Car or VehicleKind.Motorcycle;
    public string FfbShiftKickLabel => "Gear-Shift Torque Kick & Rev-Limiter Bounce";

    public bool ShowFfbDetail => Kind is not (VehicleKind.Helicopter or VehicleKind.FlyingHybrid);
    public string FfbDetailLabel => Kind switch
    {
        VehicleKind.Bicycle => "Curb, Gravel & Surface Detail",
        VehicleKind.Plane => "Runway Taxi & Gear Roll Detail",
        VehicleKind.Boat => "Waves Lapping & Hull Chop",
        VehicleKind.Submarine => "Water Breaching & Plunge Splash",
        _ => "Road & Suspension Detail"
    };

    public bool ShowFfbCrash => true;
    public string FfbCrashLabel => Kind switch
    {
        VehicleKind.Boat => "Wake Slam & Crashing",
        VehicleKind.Submarine => "Underwater Hull Crashing",
        VehicleKind.Plane or VehicleKind.Helicopter or VehicleKind.FlyingHybrid => "Crashing & Hard Landings",
        VehicleKind.Bicycle => "Crashing & Jump Landings",
        _ => "Crashing & Collision Impacts"
    };

    public bool ShowFfbDamper => Kind != VehicleKind.Submarine;
    public string FfbDamperLabel => Kind switch
    {
        VehicleKind.Motorcycle or VehicleKind.Bicycle => "Handlebar Weight Damper",
        VehicleKind.Plane or VehicleKind.FlyingHybrid => "Airspeed Control Damper",
        VehicleKind.Helicopter => "Cyclic Resistance Damper",
        VehicleKind.Boat => "Helm Water Resistance Damper",
        _ => "Steering Wheel Weight Damper"
    };

    public static float DefaultFfbIntensity(VehicleKind vk) => vk switch
    {
        VehicleKind.Car => 1.25f,
        VehicleKind.Motorcycle => 1.35f,
        VehicleKind.Bicycle => 0.75f,
        VehicleKind.Plane => 1.25f,
        VehicleKind.Helicopter => 1.25f,
        VehicleKind.FlyingHybrid => 1.20f,
        VehicleKind.Boat => 1.35f,
        VehicleKind.Submarine => 1.20f,
        _ => 1.00f
    };

    public void ResetFfbToDefaults(bool keepAdvancedExpanded = false)
    {
        FfbEnabled = true;
        FfbIntensity = DefaultFfbIntensity(Kind);
        if (!keepAdvancedExpanded)
            FfbAdvanced = false;
        if (Kind == VehicleKind.Submarine)
        {
            FfbGrip = 0.00f;
            FfbSkid = 1.00f;
            FfbIdle = 1.00f;
            FfbRev = 0.40f;
            FfbShiftKick = 1.00f;
            FfbDetail = 1.25f;
            FfbCrash = 1.25f;
            FfbDamper = 0.00f;
        }
        else
        {
            FfbGrip = 1.00f;
            FfbSkid = 1.00f;
            FfbIdle = 1.00f;
            FfbRev = 1.00f;
            FfbShiftKick = 1.00f;
            FfbDetail = 1.00f;
            FfbCrash = 1.00f;
            FfbDamper = 1.00f;
        }
    }

    // Per-vehicle steering full-lock degrees
    private float _steerLockDegrees = 720.0f;
    public float SteerLockDegrees
    {
        get => _steerLockDegrees;
        set
        {
            if (SetField(ref _steerLockDegrees, Math.Clamp(value, 60.0f, 1080.0f)))
            {
                OnPropertyChanged(nameof(SteerLockSummary));
                Changed?.Invoke();
            }
        }
    }
    public string SteerLockSummary => $"{SteerLockDegrees:0}° lock-to-lock (±{SteerLockDegrees * 0.5f:0}° each way)";

    // Per-vehicle 3-way Drive Mode (Arcade / Automatic / Manual)
    public bool SupportsDriveMode => Kind is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.FlyingHybrid or VehicleKind.Submarine;

    private DriveMode _driveMode = DriveMode.Arcade;
    public DriveMode DriveMode
    {
        get => _driveMode;
        set
        {
            if (SetField(ref _driveMode, value))
            {
                OnPropertyChanged(nameof(IsDriveArcade));
                OnPropertyChanged(nameof(IsDriveAutomatic));
                OnPropertyChanged(nameof(IsDriveManual));
                OnPropertyChanged(nameof(DriveModeSummary));
                Changed?.Invoke();
            }
        }
    }

    public bool IsDriveArcade { get => DriveMode == DriveMode.Arcade; set { if (value) DriveMode = DriveMode.Arcade; } }
    public bool IsDriveAutomatic { get => DriveMode == DriveMode.Automatic; set { if (value) DriveMode = DriveMode.Automatic; } }
    public bool IsDriveManual { get => DriveMode == DriveMode.Manual; set { if (value) DriveMode = DriveMode.Manual; } }
    public string DriveModeSummary => DriveMode switch
    {
        DriveMode.Arcade => "Arcade (Gas/Brake)",
        DriveMode.Automatic => "Automatic (R/N/D)",
        DriveMode.Manual => "Manual (Gears)",
        _ => "Arcade"
    };

    public static DriveMode DefaultDriveMode(VehicleKind vk) => vk switch
    {
        VehicleKind.Car => DriveMode.Automatic,
        VehicleKind.FlyingHybrid => DriveMode.Automatic,
        VehicleKind.Motorcycle => DriveMode.Arcade,
        VehicleKind.Submarine => DriveMode.Arcade,
        _ => DriveMode.Arcade
    };

    // Per-vehicle Single-Axis Combined Throttle + Brake/Reverse
    private float _singleAxisCenter = 0.50f;
    public float SingleAxisCenter { get => _singleAxisCenter; set { if (SetField(ref _singleAxisCenter, Math.Clamp(value, 0.05f, 0.95f))) Changed?.Invoke(); } }

    private float _singleAxisDeadband = 0.04f;
    public float SingleAxisDeadband { get => _singleAxisDeadband; set { if (SetField(ref _singleAxisDeadband, Math.Clamp(value, 0.0f, 0.30f))) Changed?.Invoke(); } }

    private float _singleAxisFwdCurve = 1.00f;
    public float SingleAxisFwdCurve { get => _singleAxisFwdCurve; set { if (SetField(ref _singleAxisFwdCurve, Math.Clamp(value, 0.10f, 5.0f))) Changed?.Invoke(); } }

    private bool _singleAxisRevEnabled = true;
    public bool SingleAxisRevEnabled { get => _singleAxisRevEnabled; set { if (SetField(ref _singleAxisRevEnabled, value)) Changed?.Invoke(); } }

    private float _singleAxisRevCurve = 1.00f;
    public float SingleAxisRevCurve { get => _singleAxisRevCurve; set { if (SetField(ref _singleAxisRevCurve, Math.Clamp(value, 0.10f, 5.0f))) Changed?.Invoke(); } }

    private float _singleAxisRevMax = 1.00f;
    public float SingleAxisRevMax { get => _singleAxisRevMax; set { if (SetField(ref _singleAxisRevMax, Math.Clamp(value, 0.0f, 1.0f))) Changed?.Invoke(); } }

    public bool SingleAxisInvert
    {
        get => GetAxis("FlightThrottle")?.Invert ?? false;
        set
        {
            var ax = GetAxis("FlightThrottle");
            if (ax != null && ax.Invert != value)
            {
                ax.Invert = value;
                OnPropertyChanged(nameof(SingleAxisInvert));
            }
        }
    }

    // Bicycle 2-Pedal Alternating Pump
    private bool _bicyclePumpMode;
    public bool BicyclePumpMode { get => _bicyclePumpMode; set { if (SetField(ref _bicyclePumpMode, value)) Changed?.Invoke(); } }

    private float _bicyclePumpThreshold = 0.28f;
    public float BicyclePumpThreshold { get => _bicyclePumpThreshold; set { if (SetField(ref _bicyclePumpThreshold, Math.Clamp(value, 0.08f, 0.85f))) Changed?.Invoke(); } }

    private float _bicyclePumpSprintCadence = 2.60f;
    public float BicyclePumpSprintCadence { get => _bicyclePumpSprintCadence; set { if (SetField(ref _bicyclePumpSprintCadence, Math.Clamp(value, 0.80f, 6.00f))) Changed?.Invoke(); } }

    private float _bicyclePumpDecaySeconds = 0.85f;
    public float BicyclePumpDecaySeconds { get => _bicyclePumpDecaySeconds; set { if (SetField(ref _bicyclePumpDecaySeconds, Math.Clamp(value, 0.20f, 3.00f))) Changed?.Invoke(); } }

    public static float DefaultSteerLockDeg(VehicleKind vk) => vk switch
    {
        VehicleKind.Car => 720f,
        VehicleKind.Motorcycle => 180f,
        VehicleKind.Bicycle => 180f,
        VehicleKind.Plane => 360f,
        VehicleKind.Helicopter => 360f,
        VehicleKind.FlyingHybrid => 720f,
        VehicleKind.Boat => 360f,
        VehicleKind.Submarine => 720f,
        _ => 720f
    };

    public static float DefaultSingleAxisDeadband(VehicleKind vk) => vk switch
    {
        VehicleKind.Plane => 0.03f,
        VehicleKind.Helicopter => 0.06f,
        VehicleKind.FlyingHybrid => 0.08f,
        _ => 0.04f
    };

    private int _conflictCount;
    public int ConflictCount
    {
        get => _conflictCount;
        set
        {
            if (SetField(ref _conflictCount, value))
            {
                OnPropertyChanged(nameof(HasConflicts));
                OnPropertyChanged(nameof(ConflictBadgeText));
            }
        }
    }

    public bool HasConflicts => ConflictCount > 0;
    public string ConflictBadgeText => ConflictCount > 0 ? $"⚠ {ConflictCount} conflict{(ConflictCount == 1 ? "" : "s")}" : "No conflicts";

    public ObservableCollection<AxisBindingRow> Axes { get; } = new();
    public ObservableCollection<ActionBindingRow> Actions { get; } = new();

    internal Action? Changed { get; set; }

    public VehicleProfileModel(VehicleKind kind, Action onChanged)
    {
        Kind = kind;
        Changed = onChanged;
        _driveMode = DefaultDriveMode(kind);
        _steerLockDegrees = DefaultSteerLockDeg(kind);
        _singleAxisDeadband = DefaultSingleAxisDeadband(kind);
        _bicyclePumpMode = kind == VehicleKind.Bicycle;
        ResetFfbToDefaults();
        PopulateAxisSlots();
        PopulateActionRows();
    }

    public AxisBindingRow? GetAxis(string slotKey) =>
        Axes.FirstOrDefault(a => string.Equals(a.SlotKey, slotKey, StringComparison.OrdinalIgnoreCase) && a.AltIndex == 1)
        ?? Axes.FirstOrDefault(a => string.Equals(a.SlotKey, slotKey, StringComparison.OrdinalIgnoreCase));

    public List<AxisBindingRow> GetAxes(string slotKey) =>
        Axes.Where(a => string.Equals(a.SlotKey, slotKey, StringComparison.OrdinalIgnoreCase)).ToList();

    public AxisBindingRow? AddAlternateAxis(string slotKey)
    {
        var existing = GetAxes(slotKey);
        if (existing.Count == 0 || existing.Count >= 8) return null;
        var proto = existing[0];
        int nextAlt = existing.Max(x => x.AltIndex) + 1;
        var row = new AxisBindingRow(proto.SlotId, proto.SlotKey, proto.DisplayName, proto.Description, proto.IsCenteredBipolar, proto.StateMode, nextAlt)
        {
            Changed = () => Changed?.Invoke()
        };
        int insertAt = Axes.IndexOf(existing[^1]) + 1;
        Axes.Insert(insertAt, row);
        Changed?.Invoke();
        return row;
    }

    public bool RemoveAlternateAxis(AxisBindingRow row)
    {
        if (!row.IsAlternate) return false;
        if (!Axes.Remove(row)) return false;
        var remaining = GetAxes(row.SlotKey);
        for (int i = 0; i < remaining.Count; i++)
            remaining[i].AltIndex = i + 1;
        Changed?.Invoke();
        return true;
    }

    public void RemoveAllAlternateAxes()
    {
        for (int i = Axes.Count - 1; i >= 0; i--)
        {
            if (Axes[i].IsAlternate) Axes.RemoveAt(i);
        }
    }

    public ActionBindingRow? GetAction(string actionKey) =>
        Actions.FirstOrDefault(a => string.Equals(a.ActionKey, actionKey, StringComparison.OrdinalIgnoreCase));

    private void PopulateAxisSlots()
    {
        var specs = new (int Id, string Key, string Name, string Desc, bool Bipolar)[]
        {
            (0,  "Steer",          "Steering (Wheel / Helm)", "Left/right steering on road, bikes, water, surface hybrids", true),
            (1,  "Throttle",       "Gas / Accelerate Pedal",  "Forward gas/pedal input (0..100%)", false),
            (2,  "Brake",          "Brake / Reverse Pedal",   "Service brake & reverse pedal (0..100%)", false),
            (3,  "Clutch",         "Clutch Pedal",            "Manual transmission clutch (0..100%)", false),
            (4,  "Handbrake",      "Analog Handbrake",        "Handbrake / bunny-hop analog trigger", false),
            (5,  "Pitch",          "Flight / Dive Pitch",     "Elevator pitch, heli cyclic Fwd/Back, sub dive, or Car Air pitch", true),
            (6,  "Roll",           "Flight Roll / Bank",      "Aileron roll, heli bank, sub roll, or Car Air roll", true),
            (7,  "Yaw",            "Rudder / Yaw",            "Aircraft rudder/tail rotor or sub rudder", true),
            (8,  "FlightThrottle", "Flight / Sub Lever",      "Planes: Airbrake|Idle|Thrust; Heli/Sub/Hybrid: Collective", false),
            (9,  "PedalLeft",      "Left Yaw Pedal",          "Differential rudder LEFT pedal (0..100%)", false),
            (10, "PedalRight",     "Right Yaw Pedal",         "Differential rudder RIGHT pedal (0..100%)", false),
            (11, "LeanPitch",      "Bike / BMX Lean Pitch",   "Analog tuck forward / wheelie back on 2-wheelers", true),
            (12, "BowTrim",        "Boat Bow Trim Pitch",     "Analog nose up/down trim over wakes", true),
            (13, "SubAscend",      "Submarine Ascend Axis",   "Analog surface/ascend buoyancy control", false),
            (14, "SubDescend",     "Submarine Descend Axis",  "Analog dive/descend ballast control", false),
            (15, "UtilityPitch",   "Utility / Forklift Arm",  "Ground bulldozer blade, forklift mast, or tow hook pitch", true),
        };

        // Put most relevant axis rows first for this vehicle while keeping EVERY axis re-bindable!
        int[] order = Kind switch
        {
            VehicleKind.Car => new[] { 0, 1, 2, 3, 4, 5, 6, 15, 7, 8, 9, 10, 11, 12, 13, 14 },
            VehicleKind.Motorcycle => new[] { 0, 1, 2, 3, 4, 11, 5, 6, 7, 8, 9, 10, 12, 13, 14, 15 },
            VehicleKind.Bicycle => new[] { 0, 1, 2, 4, 11, 3, 5, 6, 7, 8, 9, 10, 12, 13, 14, 15 },
            VehicleKind.Plane => new[] { 5, 6, 7, 8, 9, 10, 0, 1, 2, 3, 4, 11, 12, 13, 14, 15 },
            VehicleKind.Helicopter => new[] { 5, 6, 7, 8, 9, 10, 0, 1, 2, 3, 4, 11, 12, 13, 14, 15 },
            VehicleKind.FlyingHybrid => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
            VehicleKind.Boat => new[] { 0, 1, 2, 12, 8, 5, 6, 7, 3, 4, 9, 10, 11, 13, 14, 15 },
            VehicleKind.Submarine => new[] { 0, 1, 2, 5, 6, 7, 8, 13, 14, 9, 10, 3, 4, 11, 12, 15 },
            _ => Enumerable.Range(0, 16).ToArray()
        };

        foreach (int id in order)
        {
            var s = specs[id];
            string defState = DefaultAxisStateMode(Kind, id);
            var row = new AxisBindingRow(s.Id, s.Key, s.Name, s.Desc, s.Bipolar, defState) { Changed = () => Changed?.Invoke() };
            if (s.Key == "FlightThrottle")
            {
                row.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName is nameof(AxisBindingRow.Invert) or nameof(AxisBindingRow.IsBound))
                        OnPropertyChanged(nameof(SingleAxisInvert));
                };
            }
            Axes.Add(row);
        }
    }

    public static string DefaultAxisStateMode(VehicleKind kind, int slotId)
    {
        if (kind == VehicleKind.Car && slotId is 5 or 6) return "Air";
        if (kind == VehicleKind.FlyingHybrid)
        {
            if (slotId is 0 or 1 or 2 or 3 or 4) return "Ground";
            if (slotId is 5 or 6 or 7 or 8 or 9 or 10) return "Air";
        }
        if (kind == VehicleKind.Submarine)
        {
            if (slotId is 0 or 1 or 2 or 3 or 4) return "Ground";
            if (slotId is 5 or 6 or 7 or 8 or 9 or 10 or 13 or 14) return "Underwater";
        }
        return "Always";
    }

    private void PopulateActionRows()
    {
        // Exact indices matching gp::ActionId in FreeformCore.h
        var catalog = new (int Id, string Key, string Name, string Cat)[]
        {
            (0,  "Fire",             "Fire Vehicle Weapons",       "Weapons"),
            (1,  "Aim",              "Aim / Lock Target",          "Weapons"),
            (2,  "WeaponNext",       "Next Weapon",                "Weapons"),
            (3,  "WeaponPrev",       "Previous Weapon",            "Weapons"),
            (4,  "Countermeasures",  "Countermeasures (Flares)",   "Weapons"),
            (5,  "BombBay",          "Toggle Bomb Bay Doors",      "Aircraft / Hybrid"),
            (6,  "DropBomb",         "Drop Bomb / Proximity Mine", "Weapons"),
            (7,  "GrapplingHook",    "Toggle Grappling Hook",      "Aircraft / Hybrid"),
            (8,  "StealthMode",      "Toggle Stealth Mode",        "Aircraft / Hybrid"),
            (9,  "RocketBoost",      "Rocket Boost / JATO",        "Features"),
            (10, "Jump",             "Vehicle Jump / Bunny Hop",   "Features"),
            (11, "Parachute",        "Deploy Vehicle Parachute",   "Features"),
            (12, "Hydraulics",       "Lowrider Hydraulics",        "Features"),
            (13, "VehicleTransform", "Transform (Hover / Sub)",    "Aircraft / Hybrid"),
            (14, "VtolToggle",       "Toggle VTOL Hover Mode",     "Aircraft / Hybrid"),
            (15, "LandingGear",      "Toggle Landing Gear",        "Aircraft / Hybrid"),
            (16, "Roof",             "Convertible Roof / Canopy",  "Features"),
            (17, "Siren",            "Emergency Siren",            "Lights & Signals"),
            (18, "TrailerDetach",    "Detach Trailer",             "Features"),
            (19, "Horn",             "Horn",                       "Features"),
            (20, "Headlights",       "Cycle Headlights",           "Lights & Signals"),
            (21, "HighBeamFlash",    "High-Beam Flash (Hold)",     "Lights & Signals"),
            (22, "IndLeft",          "Left Turn Signal",           "Lights & Signals"),
            (23, "IndRight",         "Right Turn Signal",          "Lights & Signals"),
            (24, "IndHazard",        "Hazard Lights",              "Lights & Signals"),
            (25, "Duck",             "Duck in Cockpit / Cab",      "System & View"),
            (26, "ShuffleSeat",      "Shuffle Seat",               "System & View"),
            (27, "Handbrake",        "Handbrake (Digital)",        "Transmission & Drive"),
            (28, "Engine",           "Start / Stop Engine",        "Transmission & Drive"),
            (29, "ShiftUp",          "Shift Up",                   "Transmission & Drive"),
            (30, "ShiftDown",        "Shift Down",                 "Transmission & Drive"),
            (31, "AutoP",            "Auto Shift: Park",           "Transmission & Drive"),
            (32, "AutoR",            "Auto Shift: Reverse",        "Transmission & Drive"),
            (33, "AutoN",            "Auto Shift: Neutral",        "Transmission & Drive"),
            (34, "AutoD",            "Auto Shift: Drive",          "Transmission & Drive"),
            (35, "HPattern0",        "H-Pattern: Reverse",         "Transmission & Drive"),
            (36, "HPattern1",        "H-Pattern: Gear 1",          "Transmission & Drive"),
            (37, "HPattern2",        "H-Pattern: Gear 2",          "Transmission & Drive"),
            (38, "HPattern3",        "H-Pattern: Gear 3",          "Transmission & Drive"),
            (39, "HPattern4",        "H-Pattern: Gear 4",          "Transmission & Drive"),
            (40, "HPattern5",        "H-Pattern: Gear 5",          "Transmission & Drive"),
            (41, "HPattern6",        "H-Pattern: Gear 6",          "Transmission & Drive"),
            (42, "HPattern7",        "H-Pattern: Gear 7",          "Transmission & Drive"),
            (43, "HPattern8",        "H-Pattern: Gear 8",          "Transmission & Drive"),
            (44, "HPattern9",        "H-Pattern: Gear 9",          "Transmission & Drive"),
            (45, "HPattern10",       "H-Pattern: Gear 10",         "Transmission & Drive"),
            (46, "LookLeft",         "Look Left",                  "System & View"),
            (47, "LookRight",        "Look Right",                 "System & View"),
            (48, "LookUp",           "Look Up",                    "System & View"),
            (49, "LookDown",         "Look Down",                  "System & View"),
            (50, "LookBehind",       "Look Behind",                "System & View"),
            (51, "ExitVehicle",      "Enter / Hold to Exit",       "System & View"),
            (52, "PitchUp",          "Digital Wheelie / Pitch Up", "Bike & Dive"),
            (53, "PitchDown",        "Digital Tuck / Pitch Down",  "Bike & Dive"),
            (54, "SubAscend",        "Digital Sub Ascend",         "Bike & Dive"),
            (55, "SubDescend",       "Digital Sub Descend",        "Bike & Dive"),
            (56, "MeleeLeft",        "Bike Melee Left",            "Weapons"),
            (57, "MeleeRight",       "Bike Melee Right",           "Weapons"),
            (58, "RadioNext",        "Next Radio Station",         "Radio & Camera"),
            (59, "RadioPrev",        "Previous Radio Station",     "Radio & Camera"),
            (60, "RadioNextTrack",   "Next Radio Track",           "Radio & Camera"),
            (61, "RadioPrevTrack",   "Previous Radio Track",       "Radio & Camera"),
            (62, "RadioWheel",       "Hold Radio Wheel",           "Radio & Camera"),
            (63, "TargetCamera",     "Targeting / Bomb Camera",    "Radio & Camera"),
            (64, "CinematicCamera",  "Cinematic Camera",           "Radio & Camera"),
            (65, "CycleCamera",      "Cycle Camera View",          "Radio & Camera"),
            (66, "TargetLeft",       "Cycle Target Left",          "Weapons"),
            (67, "TargetRight",      "Cycle Target Right",         "Weapons"),
            (68, "ContextAction",    "Context Prompt / Hangar",    "System & View"),
            (69, "SpecialAbility",   "Character Special Ability",  "Features"),
            (70, "ExpandRadar",      "Expand Minimap / Radar",     "System & View"),
            (71, "OpenPhone",        "Open Phone",                 "System & View"),
            (72, "InteractionMenu",  "Interaction Menu",           "System & View"),
            (73, "CharWheel",        "Character Switch Wheel",     "System & View"),
            (74, "CycleAssists",     "Cycle Drive Assists",        "Transmission & Drive"),
            (75, "ToggleABS",        "Toggle ABS",                 "Transmission & Drive"),
            (76, "ToggleESC",        "Toggle ESC",                 "Transmission & Drive"),
            (77, "ToggleTCS",        "Toggle TCS",                 "Transmission & Drive"),
            (78, "PauseMenu",        "Open / Close Pause Menu",    "System & View"),
            (79, "VRRecenter",       "GTAVXR VR Recenter",             "System & View"),
            (80, "Custom1",          "Custom Action 1",                "Custom"),
            (81, "Custom2",          "Custom Action 2",                "Custom"),
            (82, "FrontBrake",       "Front Brake (Paddle / Digital)", "Transmission & Drive"),
            (83, "RearBrake",        "Rear Brake (Paddle / Digital)",  "Transmission & Drive"),
        };

        foreach (var c in catalog)
        {
            Actions.Add(new ActionBindingRow(c.Id, c.Key, c.Name, c.Cat) { Changed = () => Changed?.Invoke() });
        }
    }
}

public sealed class PeripheralsConfig : ObservableObject
{
    private bool _suppressDirty;
    public event Action? ConfigChanged;

    // [General]
    private bool _enabled = true;
    public bool Enabled { get => _enabled; set => SetCfg(ref _enabled, value); }

    private bool _vrMode = true;
    public bool VrMode { get => _vrMode; set => SetCfg(ref _vrMode, value); }

    private bool _restoreCameraOnExit = true;
    public bool RestoreCameraOnExit { get => _restoreCameraOnExit; set => SetCfg(ref _restoreCameraOnExit, value); }

    private bool _autoCameraOnControllerLoss = true;
    public bool AutoCameraOnControllerLoss { get => _autoCameraOnControllerLoss; set => SetCfg(ref _autoCameraOnControllerLoss, value); }

    private bool _requireDriverSeat = true;
    public bool RequireDriverSeat { get => _requireDriverSeat; set => SetCfg(ref _requireDriverSeat, value); }

    private bool _fireOnlyIfArmed = true;
    public bool FireOnlyIfArmed { get => _fireOnlyIfArmed; set => SetCfg(ref _fireOnlyIfArmed, value); }

    private bool _povDiagonalsTriggerCardinals = true;
    public bool PovDiagonalsTriggerCardinals { get => _povDiagonalsTriggerCardinals; set => SetCfg(ref _povDiagonalsTriggerCardinals, value); }

    private bool _enableBlimps = true;
    public bool EnableBlimps { get => _enableBlimps; set => SetCfg(ref _enableBlimps, value); }

    private int _pollIntervalMs = 4;
    public int PollIntervalMs { get => _pollIntervalMs; set => SetCfg(ref _pollIntervalMs, Math.Clamp(value, 1, 50)); }

    private int _rescanSeconds = 3;
    public int RescanSeconds { get => _rescanSeconds; set => SetCfg(ref _rescanSeconds, Math.Clamp(value, 1, 30)); }

    private float _hardwareWheelLockDegrees = 900.0f;
    public float HardwareWheelLockDegrees { get => _hardwareWheelLockDegrees; set => SetCfg(ref _hardwareWheelLockDegrees, Math.Clamp(value, 180.0f, 1080.0f)); }

    public static string[] FfbAxisOptions { get; } = { "lX", "lY", "lZ", "lRx", "lRy", "lRz" };

    private bool _ffbInvert;
    public bool FfbInvert { get => _ffbInvert; set => SetCfg(ref _ffbInvert, value); }

    private string _ffbAxis = "lX";
    public string FfbAxis { get => _ffbAxis; set => SetCfg(ref _ffbAxis, string.IsNullOrWhiteSpace(value) ? "lX" : value.Trim()); }

    private string _ffbDeviceName = "";
    public string FfbDeviceName { get => _ffbDeviceName; set => SetCfg(ref _ffbDeviceName, (value ?? "").Trim()); }

    private string _ffbDeviceGuid = "";
    public string FfbDeviceGuid { get => _ffbDeviceGuid; set => SetCfg(ref _ffbDeviceGuid, (value ?? "").Trim()); }

    // [Hud] Center-Vision HUD + All-Feature Notifications
    private bool _showExitTimerHud = true;
    public bool ShowExitTimerHud { get => _showExitTimerHud; set => SetCfg(ref _showExitTimerHud, value); }

    private float _exitHoldSeconds = 0.60f;
    public float ExitHoldSeconds { get => _exitHoldSeconds; set => SetCfg(ref _exitHoldSeconds, Math.Clamp(value, 0f, 10f)); }

    private float _exitPulseSeconds = 0.30f;
    public float ExitPulseSeconds { get => _exitPulseSeconds; set => SetCfg(ref _exitPulseSeconds, Math.Clamp(value, 0.05f, 3f)); }

    private float _exitHudStaySeconds = 2.50f;
    public float ExitHudStaySeconds { get => _exitHudStaySeconds; set => SetCfg(ref _exitHudStaySeconds, Math.Clamp(value, 0.2f, 10f)); }

    private bool _showFeatureNotifications = true;
    public bool ShowFeatureNotifications { get => _showFeatureNotifications; set => SetCfg(ref _showFeatureNotifications, value); }

    private float _featureNotifySeconds = 2.20f;
    public float FeatureNotifySeconds { get => _featureNotifySeconds; set => SetCfg(ref _featureNotifySeconds, Math.Clamp(value, 0.2f, 10f)); }

    private float _hudVerticalPos = 0.48f;
    public float HudVerticalPos { get => _hudVerticalPos; set => SetCfg(ref _hudVerticalPos, Math.Clamp(value, 0.15f, 0.85f)); }

    private float _hudScale = 1.00f;
    public float HudScale { get => _hudScale; set => SetCfg(ref _hudScale, Math.Clamp(value, 0.50f, 2.00f)); }

    private bool _useOpenXrVrOverlay = true;
    public bool UseOpenXrVrOverlay { get => _useOpenXrVrOverlay; set => SetCfg(ref _useOpenXrVrOverlay, value); }

    private bool _useNativeSubtitleFallback = true;
    public bool UseNativeSubtitleFallback { get => _useNativeSubtitleFallback; set => SetCfg(ref _useNativeSubtitleFallback, value); }

    // [ThrottleCurves]
    private float _planeIdleThreshold = 0.50f;
    public float PlaneIdleThreshold { get => _planeIdleThreshold; set => SetCfg(ref _planeIdleThreshold, Math.Clamp(value, 0.05f, 0.95f)); }

    private float _planeIdleBand = 0.03f;
    public float PlaneIdleBand { get => _planeIdleBand; set => SetCfg(ref _planeIdleBand, Math.Clamp(value, 0f, 0.25f)); }

    private float _planeThrustCurve = 1.00f;
    public float PlaneThrustCurve { get => _planeThrustCurve; set => SetCfg(ref _planeThrustCurve, Math.Clamp(value, 0.1f, 5f)); }

    private bool _planeAirbrakeEnabled = true;
    public bool PlaneAirbrakeEnabled { get => _planeAirbrakeEnabled; set => SetCfg(ref _planeAirbrakeEnabled, value); }

    private float _planeAirbrakeCurve = 1.00f;
    public float PlaneAirbrakeCurve { get => _planeAirbrakeCurve; set => SetCfg(ref _planeAirbrakeCurve, Math.Clamp(value, 0.1f, 5f)); }

    private float _planeAirbrakeMax = 1.00f;
    public float PlaneAirbrakeMax { get => _planeAirbrakeMax; set => SetCfg(ref _planeAirbrakeMax, Math.Clamp(value, 0f, 1f)); }

    private float _heliHoverCenter = 0.50f;
    public float HeliHoverCenter { get => _heliHoverCenter; set => SetCfg(ref _heliHoverCenter, Math.Clamp(value, 0.1f, 0.9f)); }

    private float _heliHoverDeadzone = 0.06f;
    public float HeliHoverDeadzone { get => _heliHoverDeadzone; set => SetCfg(ref _heliHoverDeadzone, Math.Clamp(value, 0f, 0.3f)); }

    private float _heliCollectiveCurve = 1.00f;
    public float HeliCollectiveCurve { get => _heliCollectiveCurve; set => SetCfg(ref _heliCollectiveCurve, Math.Clamp(value, 0.1f, 5f)); }

    // [Devices] D0..D15
    public ObservableCollection<DeviceSlotModel> Devices { get; } = new();

    // [PauseMenu]
    public ObservableCollection<PauseBindingRow> PauseBindings { get; } = new();

    private int _pauseConflictCount;
    public int PauseConflictCount { get => _pauseConflictCount; set => SetField(ref _pauseConflictCount, value); }

    // 8 independent Vehicle profiles
    public Dictionary<VehicleKind, VehicleProfileModel> Vehicles { get; } = new();

    public PeripheralsConfig()
    {
        for (int i = 0; i < 16; i++)
            Devices.Add(new DeviceSlotModel(i));

        var pSpecs = new (int Id, string Key, string Name)[]
        {
            (0,  "Accept", "Menu Accept / Select (A)"),
            (1,  "Cancel", "Menu Back / Cancel (B)"),
            (2,  "X",      "Menu X / Waypoint"),
            (3,  "Y",      "Menu Y / Secondary"),
            (4,  "LB",     "Previous Tab (LB)"),
            (5,  "RB",     "Next Tab (RB)"),
            (6,  "LT",     "Map Zoom Out (LT)"),
            (7,  "RT",     "Map Zoom In (RT)"),
            (8,  "Up",     "Navigate Up"),
            (9,  "Down",   "Navigate Down"),
            (10, "Left",   "Navigate Left"),
            (11, "Right",  "Navigate Right"),
            (12, "MapPOI", "Toggle Map POI"),
            (13, "Delete", "Delete / Clear Waypoint"),
        };
        foreach (var ps in pSpecs)
            PauseBindings.Add(new PauseBindingRow(ps.Id, ps.Key, ps.Name) { Changed = OnChildChanged });

        foreach (VehicleKind vk in Enum.GetValues<VehicleKind>())
            Vehicles[vk] = new VehicleProfileModel(vk, OnChildChanged);
    }

    private static DriveMode ParseDriveMode(string raw, DriveMode def)
    {
        return raw.Trim().ToLowerInvariant() switch
        {
            "arcade" or "0" => DriveMode.Arcade,
            "automatic" or "auto" or "1" => DriveMode.Automatic,
            "manual" or "seq" or "sequential" or "hpattern" or "2" => DriveMode.Manual,
            _ => def
        };
    }

    private void SetCfg<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? prop = null)
    {
        if (SetField(ref field, value, prop)) OnChildChanged();
    }

    private void OnChildChanged()
    {
        if (_suppressDirty) return;
        RecomputeConflicts();
        ConfigChanged?.Invoke();
    }

    public VehicleProfileModel GetVehicle(VehicleKind vk) => Vehicles[vk];

    public static PeripheralsConfig LoadOrDefault(string path)
    {
        var cfg = new PeripheralsConfig();
        if (File.Exists(path))
        {
            cfg.Load(path);
        }
        else
        {
            cfg.ResetToDefaults();
        }
        return cfg;
    }

    public void Load(string path)
    {
        _suppressDirty = true;
        try
        {
            var doc = IniDocument.Load(path);

            Enabled = doc.GetBool("General", "Enabled", true);
            VrMode = doc.GetBool("General", "VrMode", true);
            RestoreCameraOnExit = doc.GetBool("General", "RestoreCameraOnExit", true);
            AutoCameraOnControllerLoss = doc.GetBool("General", "AutoCameraOnControllerLoss", true);
            RequireDriverSeat = doc.GetBool("General", "RequireDriverSeat", true);
            FireOnlyIfArmed = doc.GetBool("General", "FireOnlyIfArmed", true);
            PovDiagonalsTriggerCardinals = doc.GetBool("General", "PovDiagonalsTriggerCardinals", true);
            EnableBlimps = doc.GetBool("General", "EnableBlimps", true);
            PollIntervalMs = Math.Clamp(doc.GetInt("General", "PollIntervalMs", 4), 1, 50);
            RescanSeconds = Math.Clamp(doc.GetInt("General", "RescanSeconds", 3), 1, 30);
            HardwareWheelLockDegrees = doc.GetFloat("General", "HardwareWheelLockDegrees", 900.0f);
            FfbInvert = doc.GetBool("General", "FfbInvert", false);
            FfbAxis = doc.GetString("General", "FfbAxis", "lX");
            FfbDeviceName = doc.GetString("General", "FfbDeviceName", "");
            FfbDeviceGuid = doc.GetString("General", "FfbDeviceGuid", "");

            ShowExitTimerHud = doc.GetBool("Hud", "ShowExitTimerHud", true);
            ExitHoldSeconds = doc.GetFloat("Hud", "ExitHoldSeconds", 0.60f);
            ExitPulseSeconds = doc.GetFloat("Hud", "ExitPulseSeconds", 0.30f);
            ExitHudStaySeconds = doc.GetFloat("Hud", "ExitHudStaySeconds", 2.50f);
            ShowFeatureNotifications = doc.GetBool("Hud", "ShowFeatureNotifications", true);
            FeatureNotifySeconds = doc.GetFloat("Hud", "FeatureNotifySeconds", 2.20f);
            HudVerticalPos = doc.GetFloat("Hud", "HudVerticalPos", 0.48f);
            HudScale = doc.GetFloat("Hud", "HudScale", 1.00f);
            UseOpenXrVrOverlay = doc.GetBool("Hud", "UseOpenXrVrOverlay", true);
            UseNativeSubtitleFallback = doc.GetBool("Hud", "UseNativeSubtitleFallback", true);

            PlaneIdleThreshold = doc.GetFloat("ThrottleCurves", "PlaneIdleThreshold", 0.50f);
            PlaneIdleBand = doc.GetFloat("ThrottleCurves", "PlaneIdleBand", 0.03f);
            PlaneThrustCurve = doc.GetFloat("ThrottleCurves", "PlaneThrustCurve", 1.00f);
            PlaneAirbrakeEnabled = doc.GetBool("ThrottleCurves", "PlaneAirbrakeEnabled", true);
            PlaneAirbrakeCurve = doc.GetFloat("ThrottleCurves", "PlaneAirbrakeCurve", 1.00f);
            PlaneAirbrakeMax = doc.GetFloat("ThrottleCurves", "PlaneAirbrakeMax", 1.00f);
            HeliHoverCenter = doc.GetFloat("ThrottleCurves", "HeliHoverCenter", 0.50f);
            HeliHoverDeadzone = doc.GetFloat("ThrottleCurves", "HeliHoverDeadzone", 0.06f);
            HeliCollectiveCurve = doc.GetFloat("ThrottleCurves", "HeliCollectiveCurve", 1.00f);

            for (int i = 0; i < Devices.Count; i++)
            {
                Devices[i].Name = doc.GetString("Devices", $"D{i}_Name", "");
                Devices[i].Guid = doc.GetString("Devices", $"D{i}_Guid", "");
            }

            foreach (var p in PauseBindings)
                p.ChordText = doc.GetString("PauseMenu", p.PauseKey, "");

            foreach (var kv in Vehicles)
            {
                var vp = kv.Value;
                vp.ResetFfbToDefaults();
                vp.Enabled = doc.GetBool(vp.SectionName, "Enabled", true);
                vp.BlockOtherControllers = doc.GetBool(vp.SectionName, "BlockOtherControllers", true);
                vp.FfbEnabled = doc.GetBool(vp.SectionName, "FfbEnabled", vp.FfbEnabled);
                vp.FfbIntensity = doc.GetFloat(vp.SectionName, "FfbIntensity", vp.FfbIntensity);
                vp.FfbAdvanced = doc.GetBool(vp.SectionName, "FfbAdvanced", vp.FfbAdvanced);
                vp.FfbGrip = doc.GetFloat(vp.SectionName, "FfbGrip", vp.FfbGrip);
                vp.FfbSkid = doc.GetFloat(vp.SectionName, "FfbSkid", vp.FfbSkid);
                vp.FfbIdle = doc.GetFloat(vp.SectionName, "FfbIdle", vp.FfbIdle);
                vp.FfbRev = doc.GetFloat(vp.SectionName, "FfbRev", vp.FfbRev);
                vp.FfbShiftKick = doc.GetFloat(vp.SectionName, "FfbShiftKick", vp.FfbShiftKick);
                vp.FfbDetail = doc.GetFloat(vp.SectionName, "FfbDetail", vp.FfbDetail);
                vp.FfbCrash = doc.GetFloat(vp.SectionName, "FfbCrash", vp.FfbCrash);
                vp.FfbDamper = doc.GetFloat(vp.SectionName, "FfbDamper", vp.FfbDamper);
                vp.VtolUseHeliCurves = doc.GetBool(vp.SectionName, "VtolUseHeliCurves", true);
                vp.VtolNozzleThreshold = doc.GetFloat(vp.SectionName, "VtolNozzleThreshold", 0.50f);
                vp.DriveMode = ParseDriveMode(doc.GetString(vp.SectionName, "DriveMode", ""), VehicleProfileModel.DefaultDriveMode(vp.Kind));
                vp.SteerLockDegrees = doc.GetFloat(vp.SectionName, "SteerLockDegrees", VehicleProfileModel.DefaultSteerLockDeg(vp.Kind));

                float defC = vp.Kind == VehicleKind.Plane ? PlaneIdleThreshold : (vp.Kind == VehicleKind.Helicopter ? HeliHoverCenter : 0.50f);
                float defB = vp.Kind == VehicleKind.Plane ? PlaneIdleBand : (vp.Kind == VehicleKind.Helicopter ? HeliHoverDeadzone : 0.04f);
                float defF = vp.Kind == VehicleKind.Plane ? PlaneThrustCurve : (vp.Kind == VehicleKind.Helicopter ? HeliCollectiveCurve : 1.00f);
                bool defRE = vp.Kind != VehicleKind.Plane || PlaneAirbrakeEnabled;
                float defRC = vp.Kind == VehicleKind.Plane ? PlaneAirbrakeCurve : (vp.Kind == VehicleKind.Helicopter ? HeliCollectiveCurve : 1.00f);
                float defRM = vp.Kind == VehicleKind.Plane ? PlaneAirbrakeMax : 1.00f;

                vp.SingleAxisCenter = doc.GetFloat(vp.SectionName, "SingleAxisCenter", defC);
                vp.SingleAxisDeadband = doc.GetFloat(vp.SectionName, "SingleAxisDeadband", defB);
                vp.SingleAxisFwdCurve = doc.GetFloat(vp.SectionName, "SingleAxisFwdCurve", defF);
                vp.SingleAxisRevEnabled = doc.GetBool(vp.SectionName, "SingleAxisRevEnabled", defRE);
                vp.SingleAxisRevCurve = doc.GetFloat(vp.SectionName, "SingleAxisRevCurve", defRC);
                vp.SingleAxisRevMax = doc.GetFloat(vp.SectionName, "SingleAxisRevMax", defRM);

                vp.BicyclePumpMode = doc.GetBool(vp.SectionName, "BicyclePumpMode", vp.Kind == VehicleKind.Bicycle);
                vp.BicyclePumpThreshold = doc.GetFloat(vp.SectionName, "BicyclePumpThreshold", 0.28f);
                vp.BicyclePumpSprintCadence = doc.GetFloat(vp.SectionName, "BicyclePumpSprintCadence", 2.60f);
                vp.BicyclePumpDecaySeconds = doc.GetFloat(vp.SectionName, "BicyclePumpDecaySeconds", 0.85f);

                vp.RemoveAllAlternateAxes();
                foreach (var ax in vp.Axes.ToList())
                {
                    ax.Clear();
                    ax.StateMode = VehicleProfileModel.DefaultAxisStateMode(vp.Kind, ax.SlotId);
                    string raw = doc.GetString(vp.SectionName, $"Axis.{ax.SlotKey}", "");
                    if (!string.IsNullOrWhiteSpace(raw))
                        ax.ParseIni(raw);
                    for (int alt = 2; alt <= 8; alt++)
                    {
                        string extraRaw = doc.GetString(vp.SectionName, $"Axis.{ax.SlotKey}.{alt}", "");
                        if (string.IsNullOrWhiteSpace(extraRaw)) continue;
                        var extraRow = vp.AddAlternateAxis(ax.SlotKey);
                        if (extraRow != null)
                        {
                            extraRow.StateMode = ax.StateMode;
                            extraRow.ParseIni(extraRaw);
                        }
                    }
                }
                foreach (var ac in vp.Actions)
                    ac.ChordText = doc.GetString(vp.SectionName, $"Btn.{ac.ActionKey}", "");
            }
        }
        finally
        {
            _suppressDirty = false;
        }
        RecomputeConflicts();
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var sb = new StringBuilder(16384);
        sb.AppendLine("; =============================================================================");
        sb.AppendLine(";  GTAV_Peripherals.ini  -  Unified Freeform Peripherals Config for GTA V");
        sb.AppendLine(";  Auto-generated by GTAV Peripherals Manager");
        sb.AppendLine("; =============================================================================");
        sb.AppendLine();

        sb.AppendLine("[General]");
        sb.AppendLine($"Enabled = {B(Enabled)}");
        sb.AppendLine($"VrMode = {B(VrMode)}");
        sb.AppendLine($"RestoreCameraOnExit = {B(RestoreCameraOnExit)}");
        sb.AppendLine($"AutoCameraOnControllerLoss = {B(AutoCameraOnControllerLoss)}");
        sb.AppendLine($"RequireDriverSeat = {B(RequireDriverSeat)}");
        sb.AppendLine($"FireOnlyIfArmed = {B(FireOnlyIfArmed)}");
        sb.AppendLine($"PovDiagonalsTriggerCardinals = {B(PovDiagonalsTriggerCardinals)}");
        sb.AppendLine($"EnableBlimps = {B(EnableBlimps)}");
        sb.AppendLine($"PollIntervalMs = {PollIntervalMs}");
        sb.AppendLine($"RescanSeconds = {RescanSeconds}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"HardwareWheelLockDegrees = {HardwareWheelLockDegrees:0.0}"));
        sb.AppendLine($"FfbInvert = {B(FfbInvert)}");
        sb.AppendLine($"FfbAxis = {FfbAxis}");
        sb.AppendLine($"FfbDeviceName = {FfbDeviceName}");
        sb.AppendLine($"FfbDeviceGuid = {FfbDeviceGuid}");
        sb.AppendLine();

        sb.AppendLine("[Hud]");
        sb.AppendLine($"ShowExitTimerHud = {B(ShowExitTimerHud)}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"ExitHoldSeconds = {ExitHoldSeconds:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"ExitPulseSeconds = {ExitPulseSeconds:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"ExitHudStaySeconds = {ExitHudStaySeconds:0.00}"));
        sb.AppendLine($"ShowFeatureNotifications = {B(ShowFeatureNotifications)}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FeatureNotifySeconds = {FeatureNotifySeconds:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"HudVerticalPos = {HudVerticalPos:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"HudScale = {HudScale:0.00}"));
        sb.AppendLine($"UseOpenXrVrOverlay = {B(UseOpenXrVrOverlay)}");
        sb.AppendLine($"UseNativeSubtitleFallback = {B(UseNativeSubtitleFallback)}");
        sb.AppendLine();

        sb.AppendLine("[ThrottleCurves]");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"PlaneIdleThreshold = {PlaneIdleThreshold:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"PlaneIdleBand = {PlaneIdleBand:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"PlaneThrustCurve = {PlaneThrustCurve:0.00}"));
        sb.AppendLine($"PlaneAirbrakeEnabled = {B(PlaneAirbrakeEnabled)}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"PlaneAirbrakeCurve = {PlaneAirbrakeCurve:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"PlaneAirbrakeMax = {PlaneAirbrakeMax:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"HeliHoverCenter = {HeliHoverCenter:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"HeliHoverDeadzone = {HeliHoverDeadzone:0.00}"));
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"HeliCollectiveCurve = {HeliCollectiveCurve:0.00}"));
        sb.AppendLine();

        sb.AppendLine("[Devices]");
        for (int i = 0; i < Devices.Count; i++)
        {
            if (i < 4 || !string.IsNullOrWhiteSpace(Devices[i].Name) || !string.IsNullOrWhiteSpace(Devices[i].Guid))
            {
                sb.AppendLine($"D{i}_Name = {Devices[i].Name}");
                sb.AppendLine($"D{i}_Guid = {Devices[i].Guid}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("[PauseMenu]");
        foreach (var p in PauseBindings)
            sb.AppendLine($"{p.PauseKey} = {p.ChordText}");
        sb.AppendLine();

        foreach (VehicleKind vk in Enum.GetValues<VehicleKind>())
        {
            var vp = Vehicles[vk];
            sb.AppendLine($"[{vp.SectionName}]");
            if (vp.SupportsDriveMode)
                sb.AppendLine($"DriveMode = {vp.DriveMode}");
            sb.AppendLine($"Enabled = {B(vp.Enabled)}");
            sb.AppendLine($"BlockOtherControllers = {B(vp.BlockOtherControllers)}");
            sb.AppendLine($"FfbEnabled = {B(vp.FfbEnabled)}");
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbIntensity = {vp.FfbIntensity:0.00}"));
            sb.AppendLine($"FfbAdvanced = {B(vp.FfbAdvanced)}");
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbGrip = {vp.FfbGrip:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbSkid = {vp.FfbSkid:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbIdle = {vp.FfbIdle:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbRev = {vp.FfbRev:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbShiftKick = {vp.FfbShiftKick:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbDetail = {vp.FfbDetail:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbCrash = {vp.FfbCrash:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"FfbDamper = {vp.FfbDamper:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"SteerLockDegrees = {vp.SteerLockDegrees:0.0}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"SingleAxisCenter = {vp.SingleAxisCenter:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"SingleAxisDeadband = {vp.SingleAxisDeadband:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"SingleAxisFwdCurve = {vp.SingleAxisFwdCurve:0.00}"));
            sb.AppendLine($"SingleAxisRevEnabled = {B(vp.SingleAxisRevEnabled)}");
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"SingleAxisRevCurve = {vp.SingleAxisRevCurve:0.00}"));
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"SingleAxisRevMax = {vp.SingleAxisRevMax:0.00}"));
            if (vk == VehicleKind.Bicycle)
            {
                sb.AppendLine($"BicyclePumpMode = {B(vp.BicyclePumpMode)}");
                sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"BicyclePumpThreshold = {vp.BicyclePumpThreshold:0.00}"));
                sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"BicyclePumpSprintCadence = {vp.BicyclePumpSprintCadence:0.00}"));
                sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"BicyclePumpDecaySeconds = {vp.BicyclePumpDecaySeconds:0.00}"));
            }
            if (vk == VehicleKind.Plane)
            {
                sb.AppendLine($"VtolUseHeliCurves = {B(vp.VtolUseHeliCurves)}");
                sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"VtolNozzleThreshold = {vp.VtolNozzleThreshold:0.00}"));
            }
            var writtenSlotCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var ax in vp.Axes)
            {
                if (!ax.IsBound) continue;
                int count = writtenSlotCounts.TryGetValue(ax.SlotKey, out int prevCount) ? prevCount + 1 : 1;
                writtenSlotCounts[ax.SlotKey] = count;
                string key = count == 1 ? $"Axis.{ax.SlotKey}" : $"Axis.{ax.SlotKey}.{count}";
                sb.AppendLine($"{key} = {ax.SerializeIni()}");
            }
            foreach (var ac in vp.Actions)
            {
                if (!string.IsNullOrWhiteSpace(ac.ChordText))
                    sb.AppendLine($"Btn.{ac.ActionKey} = {ac.ChordText}");
            }
            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString());
    }

    public static string AppendChordToken(string existing, string token)
    {
        string cleanTok = (token ?? "").Trim();
        if (string.IsNullOrEmpty(cleanTok)) return (existing ?? "").Trim();
        var list = SplitChords(existing).ToList();
        if (!list.Any(x => string.Equals(x, cleanTok, StringComparison.OrdinalIgnoreCase)))
            list.Add(cleanTok);
        return string.Join(", ", list);
    }

    private static string B(bool v) => v ? "true" : "false";

    public List<(VehicleKind Kind, AxisBindingRow Row, string Summary)> GetOtherVehicleBindingsForAxis(VehicleKind exclude, string slotKey)
    {
        var list = new List<(VehicleKind, AxisBindingRow, string)>();
        foreach (VehicleKind vk in Enum.GetValues<VehicleKind>())
        {
            if (vk == exclude) continue;
            var r = Vehicles[vk].GetAxis(slotKey);
            if (r != null && r.IsBound)
                list.Add((vk, r, $"{vk}: {r.DeviceTag}:{r.AxisName}{(r.Invert ? " (Inv)" : "")} [{r.StateMode}]"));
        }
        return list;
    }

    public List<(VehicleKind Kind, string ChordText, string Summary)> GetOtherVehicleBindingsForAction(VehicleKind exclude, string actionKey)
    {
        var list = new List<(VehicleKind, string, string)>();
        foreach (VehicleKind vk in Enum.GetValues<VehicleKind>())
        {
            if (vk == exclude) continue;
            var r = Vehicles[vk].GetAction(actionKey);
            if (r != null && !string.IsNullOrWhiteSpace(r.ChordText))
                list.Add((vk, r.ChordText, $"{vk}: {r.ChordText}"));
        }
        return list;
    }

    public void RecomputeConflicts()
    {
        // 1. Pause menu conflicts
        int pConf = 0;
        var pByTok = new Dictionary<string, List<PauseBindingRow>>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in PauseBindings)
        {
            p.HasConflict = false;
            p.ConflictText = "";
            foreach (string alt in SplitChords(p.ChordText))
            {
                if (!pByTok.TryGetValue(alt, out var lst)) pByTok[alt] = lst = new List<PauseBindingRow>();
                lst.Add(p);
            }
        }
        foreach (var kv in pByTok)
        {
            if (kv.Value.Count < 2) continue;
            var distinct = kv.Value.Distinct().ToList();
            if (distinct.Count < 2) continue;
            pConf++;
            foreach (var row in distinct)
            {
                var others = distinct.Where(o => o != row).Select(o => o.DisplayName);
                row.HasConflict = true;
                row.ConflictText = $"⚠ '{kv.Key}' also in {string.Join(", ", others)}";
            }
        }
        PauseConflictCount = pConf;

        // 2. Per-vehicle axis & button/POV conflicts (scoped strictly to same vehicle + compatible state!)
        foreach (var vp in Vehicles.Values)
        {
            int count = 0;

            foreach (var ax in vp.Axes) { ax.HasConflict = false; ax.ConflictText = ""; }
            for (int i = 0; i < vp.Axes.Count; i++)
            {
                var a = vp.Axes[i];
                if (!a.IsBound) continue;
                var shared = new List<string>();
                for (int j = 0; j < vp.Axes.Count; j++)
                {
                    if (i == j) continue;
                    var b = vp.Axes[j];
                    if (!b.IsBound) continue;
                    if (vp.Kind == VehicleKind.Bicycle &&
                        ((a.SlotKey == "Throttle" && b.SlotKey == "PedalRight") ||
                         (b.SlotKey == "Throttle" && a.SlotKey == "PedalRight") ||
                         (a.SlotKey == "Clutch" && b.SlotKey == "PedalLeft") ||
                         (b.SlotKey == "Clutch" && a.SlotKey == "PedalLeft")))
                    {
                        continue;
                    }
                    if (a.DeviceSlot == b.DeviceSlot &&
                        string.Equals(a.AxisName, b.AxisName, StringComparison.OrdinalIgnoreCase) &&
                        StatesOverlap(a.StateMode, b.StateMode))
                    {
                        shared.Add(b.DisplayNameWithAlt);
                    }
                }
                if (shared.Count > 0)
                {
                    a.HasConflict = true;
                    a.ConflictText = $"⚠ Shared {a.DeviceTag}:{a.AxisName} with {string.Join(", ", shared)}";
                    count++;
                }
            }

            foreach (var ac in vp.Actions) { ac.HasConflict = false; ac.ConflictText = ""; }
            var byChord = new Dictionary<string, List<ActionBindingRow>>(StringComparer.OrdinalIgnoreCase);
            foreach (var ac in vp.Actions)
            {
                foreach (string alt in SplitChords(ac.ChordText))
                {
                    if (!byChord.TryGetValue(alt, out var lst)) byChord[alt] = lst = new List<ActionBindingRow>();
                    lst.Add(ac);
                }
            }
            foreach (var kv in byChord)
            {
                var distinct = kv.Value.Distinct().ToList();
                if (distinct.Count < 2) continue;
                foreach (var row in distinct)
                {
                    var others = distinct.Where(o => o != row).Select(o => o.DisplayName);
                    row.HasConflict = true;
                    row.ConflictText = string.IsNullOrEmpty(row.ConflictText)
                        ? $"⚠ '{kv.Key}' also bound to {string.Join(", ", others)}"
                        : $"{row.ConflictText}; '{kv.Key}' with {string.Join(", ", others)}";
                    count++;
                }
            }

            vp.ConflictCount = count;
        }
    }

    private static bool StatesOverlap(string a, string b)
    {
        if (string.Equals(a, "Always", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(b, "Always", StringComparison.OrdinalIgnoreCase))
            return true;
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    public static IEnumerable<string> SplitChords(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) yield break;
        foreach (string part in raw.Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string norm = string.Join("+", part.Split(new[] { '+', '&' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.ToUpperInvariant())
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(norm))
                yield return norm;
        }
    }

    private static readonly HashSet<string> CommonButtonKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "ExitVehicle", "PauseMenu", "VRRecenter", "Horn", "Headlights", "HighBeamFlash",
        "IndLeft", "IndRight", "IndHazard", "Fire", "Aim", "WeaponNext", "WeaponPrev",
        "RadioNext", "RadioPrev", "RadioNextTrack", "RadioPrevTrack", "RadioWheel",
        "CycleCamera", "CinematicCamera", "LookLeft", "LookRight", "LookUp", "LookDown",
        "LookBehind", "ExpandRadar", "ContextAction", "SpecialAbility", "OpenPhone",
        "InteractionMenu", "CharWheel", "Custom1", "Custom2"
    };

    public int CopyCommonButtonsFrom(VehicleKind source, VehicleKind dest, bool commonOnly = true)
    {
        if (source == dest) return 0;
        var src = Vehicles[source];
        var dst = Vehicles[dest];
        int copied = 0;
        _suppressDirty = true;
        try
        {
            foreach (var sAct in src.Actions)
            {
                if (commonOnly && !CommonButtonKeys.Contains(sAct.ActionKey)) continue;
                var dAct = dst.GetAction(sAct.ActionKey);
                if (dAct != null && !string.Equals(dAct.ChordText, sAct.ChordText, StringComparison.Ordinal))
                {
                    dAct.ChordText = sAct.ChordText;
                    copied++;
                }
            }
        }
        finally
        {
            _suppressDirty = false;
        }
        OnChildChanged();
        return copied;
    }

    public void ResetToDefaults()
    {
        _suppressDirty = true;
        try
        {
            Enabled = true;
            VrMode = true;
            RestoreCameraOnExit = true;
            AutoCameraOnControllerLoss = true;
            RequireDriverSeat = true;
            FireOnlyIfArmed = true;
            PovDiagonalsTriggerCardinals = true;
            EnableBlimps = true;
            PollIntervalMs = 4;
            RescanSeconds = 3;
            HardwareWheelLockDegrees = 900.0f;
            FfbInvert = false;
            FfbAxis = "lX";
            FfbDeviceName = "";
            FfbDeviceGuid = "";

            ShowExitTimerHud = true;
            ExitHoldSeconds = 0.60f;
            ExitPulseSeconds = 0.30f;
            ExitHudStaySeconds = 2.50f;
            ShowFeatureNotifications = true;
            FeatureNotifySeconds = 2.20f;
            HudVerticalPos = 0.48f;
            HudScale = 1.00f;
            UseOpenXrVrOverlay = true;
            UseNativeSubtitleFallback = true;

            PlaneIdleThreshold = 0.50f;
            PlaneIdleBand = 0.03f;
            PlaneThrustCurve = 1.00f;
            PlaneAirbrakeEnabled = true;
            PlaneAirbrakeCurve = 1.00f;
            PlaneAirbrakeMax = 1.00f;
            HeliHoverCenter = 0.50f;
            HeliHoverDeadzone = 0.06f;
            HeliCollectiveCurve = 1.00f;

            foreach (var d in Devices) { d.Name = ""; d.Guid = ""; }
            Devices[0].Name = "T.Flight";
            Devices[1].Name = "G920";

            void SetPause(string k, string v)
            {
                var p = PauseBindings.FirstOrDefault(x => x.PauseKey == k);
                if (p != null) p.ChordText = v;
            }
            SetPause("Accept", "D0:6, D0:1, D1:1");
            SetPause("Cancel", "D0:7, D0:2, D1:2");
            SetPause("X", "D0:5, D1:3");
            SetPause("Y", "D0:8, D1:4");
            SetPause("LB", "D0:13, D1:6");
            SetPause("RB", "D0:14, D1:5");
            SetPause("LT", "D0:9, D1:10");
            SetPause("RT", "D0:10, D1:9");
            SetPause("Up", "D0:POV0_Up, D1:POV0_Up");
            SetPause("Down", "D0:POV0_Down, D1:POV0_Down");
            SetPause("Left", "D0:POV0_Left, D1:POV0_Left");
            SetPause("Right", "D0:POV0_Right, D1:POV0_Right");
            SetPause("MapPOI", "");
            SetPause("Delete", "");

            foreach (var vp in Vehicles.Values)
            {
                vp.DriveMode = VehicleProfileModel.DefaultDriveMode(vp.Kind);
                vp.Enabled = true;
                vp.BlockOtherControllers = true;
                vp.ResetFfbToDefaults();
                vp.SteerLockDegrees = VehicleProfileModel.DefaultSteerLockDeg(vp.Kind);
                vp.SingleAxisCenter = 0.50f;
                vp.SingleAxisDeadband = VehicleProfileModel.DefaultSingleAxisDeadband(vp.Kind);
                vp.SingleAxisFwdCurve = 1.00f;
                vp.SingleAxisRevEnabled = true;
                vp.SingleAxisRevCurve = 1.00f;
                vp.SingleAxisRevMax = 1.00f;
                vp.BicyclePumpMode = vp.Kind == VehicleKind.Bicycle;
                vp.BicyclePumpThreshold = 0.28f;
                vp.BicyclePumpSprintCadence = 2.60f;
                vp.BicyclePumpDecaySeconds = 0.85f;
                vp.RemoveAllAlternateAxes();
                foreach (var ax in vp.Axes) ax.Clear();
                foreach (var ac in vp.Actions) ac.ChordText = "";
            }

            void SetAx(VehicleKind k, string key, int dev, string ax, int mn, int mx, bool inv, float dz, float cv, string st)
            {
                var r = Vehicles[k].GetAxis(key);
                if (r == null) return;
                r.DeviceSlot = dev; r.AxisName = ax; r.MinRaw = mn; r.MaxRaw = mx;
                r.Invert = inv; r.Deadzone = dz; r.Curve = cv; r.Sensitivity = 1f; r.MaxOutput = 1f; r.StateMode = st;
            }
            void SetBtn(VehicleKind k, string key, string val)
            {
                var r = Vehicles[k].GetAction(key);
                if (r != null) r.ChordText = val;
            }

            // Car (Automatic R/N/D, 720 lock, Clutch pedal = Analog Handbrake, Throttle Lever = Utility Arm in utility vehicles)
            SetAx(VehicleKind.Car, "Steer", 1, "X", 0, 65535, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Car, "Throttle", 1, "Y", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Car, "Brake", 1, "RZ", 65535, 49672, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Car, "Handbrake", 1, "SLIDER0", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Car, "Pitch", 0, "Y", 0, 65535, false, 0.05f, 1.5f, "Air");
            SetAx(VehicleKind.Car, "Roll", 0, "X", 0, 65535, false, 0.05f, 1.5f, "Air");
            SetAx(VehicleKind.Car, "UtilityPitch", 0, "Z", 0, 65535, false, 0.05f, 1.0f, "Ground");
            SetBtn(VehicleKind.Car, "Horn", "D1:1"); SetBtn(VehicleKind.Car, "Fire", "D0:1, D1:2"); SetBtn(VehicleKind.Car, "RocketBoost", "D1:3, D0:9");
            SetBtn(VehicleKind.Car, "Jump", "D0:2"); SetBtn(VehicleKind.Car, "Parachute", "D0:10");
            SetBtn(VehicleKind.Car, "Hydraulics", "D0:5"); SetBtn(VehicleKind.Car, "TrailerDetach", "D0:POV0_Down");
            SetBtn(VehicleKind.Car, "ExitVehicle", "D1:4, D0:8"); SetBtn(VehicleKind.Car, "ShiftUp", "D1:5"); SetBtn(VehicleKind.Car, "ShiftDown", "D1:6");
            SetBtn(VehicleKind.Car, "PauseMenu", "D1:7, D0:12"); SetBtn(VehicleKind.Car, "VRRecenter", "D1:8, D0:11, D0:15");
            SetBtn(VehicleKind.Car, "IndRight", "D1:9"); SetBtn(VehicleKind.Car, "IndLeft", "D1:10"); SetBtn(VehicleKind.Car, "IndHazard", "D1:10+D1:9");
            SetBtn(VehicleKind.Car, "Roof", "D1:POV0_Up"); SetBtn(VehicleKind.Car, "Siren", "D1:POV0_Down");
            SetBtn(VehicleKind.Car, "RadioNext", "D1:POV0_Left"); SetBtn(VehicleKind.Car, "Headlights", "D1:POV0_Right");
            SetBtn(VehicleKind.Car, "CycleCamera", "D1:11");

            // Motorcycle (Arcade, 180 lock, Wheel paddles = Front/Rear Brake, Stick Y = Lean/Wheelie)
            SetAx(VehicleKind.Motorcycle, "Steer", 1, "X", 0, 65535, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Motorcycle, "Throttle", 1, "Y", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Motorcycle, "Brake", 1, "RZ", 65535, 49672, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Motorcycle, "Handbrake", 1, "SLIDER0", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Motorcycle, "LeanPitch", 0, "Y", 0, 65535, false, 0.05f, 1.5f, "Always");
            SetBtn(VehicleKind.Motorcycle, "FrontBrake", "D1:6"); SetBtn(VehicleKind.Motorcycle, "RearBrake", "D1:5");
            SetBtn(VehicleKind.Motorcycle, "Horn", "D1:1"); SetBtn(VehicleKind.Motorcycle, "Fire", "D1:2, D0:1"); SetBtn(VehicleKind.Motorcycle, "RocketBoost", "D1:3, D0:9");
            SetBtn(VehicleKind.Motorcycle, "ExitVehicle", "D1:4, D0:8");
            SetBtn(VehicleKind.Motorcycle, "PauseMenu", "D1:7, D0:12"); SetBtn(VehicleKind.Motorcycle, "VRRecenter", "D1:8, D0:11, D0:15");
            SetBtn(VehicleKind.Motorcycle, "IndRight", "D1:9"); SetBtn(VehicleKind.Motorcycle, "IndLeft", "D1:10"); SetBtn(VehicleKind.Motorcycle, "IndHazard", "D1:10+D1:9");
            SetBtn(VehicleKind.Motorcycle, "PitchUp", "D1:POV0_Down"); SetBtn(VehicleKind.Motorcycle, "PitchDown", "D1:POV0_Up");
            SetBtn(VehicleKind.Motorcycle, "RadioNext", "D1:POV0_Left"); SetBtn(VehicleKind.Motorcycle, "Headlights", "D1:POV0_Right");
            SetBtn(VehicleKind.Motorcycle, "MeleeLeft", "D0:POV0_Left"); SetBtn(VehicleKind.Motorcycle, "MeleeRight", "D0:POV0_Right");
            SetBtn(VehicleKind.Motorcycle, "CycleCamera", "D1:11");

            // Bicycle (180 lock, 2-Pedal Alternating Pump enabled, Wheel paddles = Front/Rear Brake)
            SetAx(VehicleKind.Bicycle, "Steer", 1, "X", 0, 65535, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Bicycle, "Throttle", 1, "Y", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Bicycle, "Brake", 1, "RZ", 65535, 49672, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Bicycle, "PedalLeft", 1, "SLIDER0", 65535, 0, false, 0.05f, 1f, "Always");
            SetAx(VehicleKind.Bicycle, "PedalRight", 1, "Y", 65535, 0, false, 0.05f, 1f, "Always");
            SetAx(VehicleKind.Bicycle, "LeanPitch", 0, "Y", 0, 65535, false, 0.05f, 1.4f, "Always");
            SetBtn(VehicleKind.Bicycle, "FrontBrake", "D1:6"); SetBtn(VehicleKind.Bicycle, "RearBrake", "D1:5");
            SetBtn(VehicleKind.Bicycle, "Jump", "D1:1, D0:2"); SetBtn(VehicleKind.Bicycle, "Handbrake", "D1:3");
            SetBtn(VehicleKind.Bicycle, "ExitVehicle", "D1:4, D0:8"); SetBtn(VehicleKind.Bicycle, "PauseMenu", "D1:7, D0:12");
            SetBtn(VehicleKind.Bicycle, "VRRecenter", "D1:8, D0:11, D0:15"); SetBtn(VehicleKind.Bicycle, "PitchUp", "D1:POV0_Down");
            SetBtn(VehicleKind.Bicycle, "PitchDown", "D1:POV0_Up"); SetBtn(VehicleKind.Bicycle, "RadioNext", "D1:POV0_Left");
            SetBtn(VehicleKind.Bicycle, "Headlights", "D1:POV0_Right");
            SetBtn(VehicleKind.Bicycle, "CycleCamera", "D1:11");

            // Plane (Flight sim standards: Stick X = Roll, Twist RZ = Yaw + Foot Pedals blend, Throttle X = Target Camera)
            SetAx(VehicleKind.Plane, "Pitch", 0, "Y", 0, 65535, false, 0.05f, 1.5f, "Always");
            SetAx(VehicleKind.Plane, "Roll", 0, "X", 0, 65535, false, 0.05f, 1.5f, "Always");
            SetAx(VehicleKind.Plane, "Yaw", 0, "RZ", 0, 65535, false, 0.10f, 1.5f, "Always");
            SetAx(VehicleKind.Plane, "FlightThrottle", 0, "Z", 0, 65535, true, 0f, 1f, "Always");
            SetAx(VehicleKind.Plane, "PedalLeft", 1, "SLIDER0", 65535, 0, false, 0.05f, 1f, "Always");
            SetAx(VehicleKind.Plane, "PedalRight", 1, "Y", 65535, 0, false, 0.05f, 1f, "Always");
            SetBtn(VehicleKind.Plane, "Fire", "D0:1"); SetBtn(VehicleKind.Plane, "DropBomb", "D0:2");
            SetBtn(VehicleKind.Plane, "WeaponNext", "D0:3"); SetBtn(VehicleKind.Plane, "Countermeasures", "D0:4");
            SetBtn(VehicleKind.Plane, "TargetCamera", "D0:5"); SetBtn(VehicleKind.Plane, "LandingGear", "D0:6");
            SetBtn(VehicleKind.Plane, "VtolToggle", "D0:7"); SetBtn(VehicleKind.Plane, "ExitVehicle", "D0:8, D1:4");
            SetBtn(VehicleKind.Plane, "RocketBoost", "D0:9"); SetBtn(VehicleKind.Plane, "StealthMode", "D0:10");
            SetBtn(VehicleKind.Plane, "VRRecenter", "D0:11, D0:15, D1:8"); SetBtn(VehicleKind.Plane, "PauseMenu", "D0:12, D1:7");
            SetBtn(VehicleKind.Plane, "RadioPrev", "D0:13"); SetBtn(VehicleKind.Plane, "RadioNext", "D0:14, D0:POV0_Left");
            SetBtn(VehicleKind.Plane, "Headlights", "D0:POV0_Up"); SetBtn(VehicleKind.Plane, "BombBay", "D0:POV0_Right");
            SetBtn(VehicleKind.Plane, "GrapplingHook", "D0:POV0_Down");
            SetBtn(VehicleKind.Plane, "CycleCamera", "D1:11");

            // Helicopter (Cyclic Roll = X, Yaw = Twist RZ + Foot Pedals blend, Collective = Throttle Z; no VTOL)
            SetAx(VehicleKind.Helicopter, "Pitch", 0, "Y", 0, 65535, false, 0.05f, 1.5f, "Always");
            SetAx(VehicleKind.Helicopter, "Roll", 0, "X", 0, 65535, false, 0.05f, 1.5f, "Always");
            SetAx(VehicleKind.Helicopter, "Yaw", 0, "RZ", 0, 65535, false, 0.10f, 1.5f, "Always");
            SetAx(VehicleKind.Helicopter, "FlightThrottle", 0, "Z", 0, 65535, true, 0f, 1f, "Always");
            SetAx(VehicleKind.Helicopter, "PedalLeft", 1, "SLIDER0", 65535, 0, false, 0.05f, 1f, "Always");
            SetAx(VehicleKind.Helicopter, "PedalRight", 1, "Y", 65535, 0, false, 0.05f, 1f, "Always");
            foreach (var a in Vehicles[VehicleKind.Plane].Actions)
                if (a.ActionKey != "VtolToggle" && !string.IsNullOrEmpty(a.ChordText)) SetBtn(VehicleKind.Helicopter, a.ActionKey, a.ChordText);

            // FlyingHybrid (Car-style hover: Wheel steers, Gas/Brake pedals = Go/Reverse, HOTAS right stick Y = Pitch, HOTAS Throttle Z = Ascend/Descend)
            SetAx(VehicleKind.FlyingHybrid, "Steer", 1, "X", 0, 65535, false, 0f, 1f, "Always");
            SetAx(VehicleKind.FlyingHybrid, "Throttle", 1, "Y", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.FlyingHybrid, "Brake", 1, "RZ", 65535, 49672, false, 0f, 1f, "Always");
            SetAx(VehicleKind.FlyingHybrid, "Handbrake", 1, "SLIDER0", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.FlyingHybrid, "Pitch", 0, "Y", 0, 65535, false, 0.05f, 1.5f, "Air");
            SetAx(VehicleKind.FlyingHybrid, "FlightThrottle", 0, "Z", 0, 65535, true, 0f, 1f, "Air");
            SetBtn(VehicleKind.FlyingHybrid, "Fire", "D0:1, D1:2"); SetBtn(VehicleKind.FlyingHybrid, "DropBomb", "D0:2");
            SetBtn(VehicleKind.FlyingHybrid, "WeaponNext", "D0:3"); SetBtn(VehicleKind.FlyingHybrid, "Countermeasures", "D0:4");
            SetBtn(VehicleKind.FlyingHybrid, "TargetCamera", "D0:5"); SetBtn(VehicleKind.FlyingHybrid, "Handbrake", "D0:6");
            SetBtn(VehicleKind.FlyingHybrid, "Horn", "D1:1"); SetBtn(VehicleKind.FlyingHybrid, "ShiftUp", "D1:5"); SetBtn(VehicleKind.FlyingHybrid, "ShiftDown", "D1:6");
            SetBtn(VehicleKind.FlyingHybrid, "VehicleTransform", "D0:7, D1:POV0_Up"); SetBtn(VehicleKind.FlyingHybrid, "RocketBoost", "D0:9, D1:3");
            SetBtn(VehicleKind.FlyingHybrid, "ExitVehicle", "D0:8, D1:4"); SetBtn(VehicleKind.FlyingHybrid, "VRRecenter", "D0:11, D0:15, D1:8");
            SetBtn(VehicleKind.FlyingHybrid, "PauseMenu", "D0:12, D1:7"); SetBtn(VehicleKind.FlyingHybrid, "Headlights", "D0:POV0_Up, D1:POV0_Right");
            SetBtn(VehicleKind.FlyingHybrid, "RadioNext", "D0:POV0_Left, D1:POV0_Left");
            SetBtn(VehicleKind.FlyingHybrid, "CycleCamera", "D1:11");

            // Boat (360 Helm + Single-Axis Marine Throttle D0:Z + Pedals + BowTrim D0:Y)
            SetAx(VehicleKind.Boat, "Steer", 1, "X", 0, 65535, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Boat, "Throttle", 1, "Y", 65535, 0, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Boat, "Brake", 1, "RZ", 65535, 49672, false, 0f, 1f, "Always");
            SetAx(VehicleKind.Boat, "FlightThrottle", 0, "Z", 0, 65535, true, 0f, 1f, "Always");
            SetAx(VehicleKind.Boat, "BowTrim", 0, "Y", 0, 65535, false, 0.05f, 1.4f, "Always");
            SetBtn(VehicleKind.Boat, "Horn", "D1:1"); SetBtn(VehicleKind.Boat, "Fire", "D1:2, D0:1");
            SetBtn(VehicleKind.Boat, "ExitVehicle", "D1:4, D0:8"); SetBtn(VehicleKind.Boat, "PauseMenu", "D1:7, D0:12");
            SetBtn(VehicleKind.Boat, "VRRecenter", "D1:8, D0:11, D0:15"); SetBtn(VehicleKind.Boat, "Headlights", "D1:POV0_Right");
            SetBtn(VehicleKind.Boat, "RadioNext", "D1:POV0_Left");
            SetBtn(VehicleKind.Boat, "CycleCamera", "D1:11");

            // Submarine (Arcade on land with 720 lock, Underwater Dive/Turn/Thrust + Throttle Rocker SLIDER0 = Buoyancy)
            SetAx(VehicleKind.Submarine, "Steer", 1, "X", 0, 65535, false, 0f, 1f, "Ground");
            SetAx(VehicleKind.Submarine, "Throttle", 1, "Y", 65535, 0, false, 0f, 1f, "Ground");
            SetAx(VehicleKind.Submarine, "Brake", 1, "RZ", 65535, 49672, false, 0f, 1f, "Ground");
            SetAx(VehicleKind.Submarine, "Handbrake", 1, "SLIDER0", 65535, 0, false, 0f, 1f, "Ground");
            SetAx(VehicleKind.Submarine, "Pitch", 0, "Y", 0, 65535, false, 0.05f, 1.5f, "Underwater");
            SetAx(VehicleKind.Submarine, "Roll", 0, "X", 0, 65535, false, 0.05f, 1.5f, "Underwater");
            SetAx(VehicleKind.Submarine, "Yaw", 0, "SLIDER0", 0, 65535, false, 0.08f, 1.2f, "Underwater");
            SetAx(VehicleKind.Submarine, "FlightThrottle", 0, "Z", 0, 65535, true, 0f, 1f, "Underwater");
            SetBtn(VehicleKind.Submarine, "Fire", "D0:1, D1:2"); SetBtn(VehicleKind.Submarine, "WeaponNext", "D0:3");
            SetBtn(VehicleKind.Submarine, "VehicleTransform", "D0:7, D1:POV0_Up"); SetBtn(VehicleKind.Submarine, "SubAscend", "D0:POV0_Up");
            SetBtn(VehicleKind.Submarine, "SubDescend", "D0:POV0_Down, D1:POV0_Down"); SetBtn(VehicleKind.Submarine, "RocketBoost", "D1:3, D0:9");
            SetBtn(VehicleKind.Submarine, "ExitVehicle", "D0:8, D1:4"); SetBtn(VehicleKind.Submarine, "PauseMenu", "D0:12, D1:7");
            SetBtn(VehicleKind.Submarine, "VRRecenter", "D0:11, D0:15, D1:8"); SetBtn(VehicleKind.Submarine, "Headlights", "D1:POV0_Right");
            SetBtn(VehicleKind.Submarine, "RadioNext", "D1:POV0_Left");
            SetBtn(VehicleKind.Submarine, "CycleCamera", "D1:11");
        }
        finally
        {
            _suppressDirty = false;
        }
        RecomputeConflicts();
        ConfigChanged?.Invoke();
    }
}
