using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace GTAVPeripheralsManager.Models;

public sealed class VehicleAxesProfile : ObservableObject
{
    public string SectionName { get; }
    public VehicleAxesProfile(string sectionName) => SectionName = sectionName;

    private string _pitchTarget = "Pitch";
    public string PitchTarget { get => _pitchTarget; set => SetField(ref _pitchTarget, value); }
    private bool _pitchInvert;
    public bool PitchInvert { get => _pitchInvert; set => SetField(ref _pitchInvert, value); }
    private float _pitchDeadzone = 0.05f;
    public float PitchDeadzone { get => _pitchDeadzone; set => SetField(ref _pitchDeadzone, value); }
    private float _pitchCurve = 1.5f;
    public float PitchCurve { get => _pitchCurve; set => SetField(ref _pitchCurve, value); }
    private float _pitchSensitivity = 1.0f;
    public float PitchSensitivity { get => _pitchSensitivity; set => SetField(ref _pitchSensitivity, value); }
    private float _pitchMaxOutput = 1.0f;
    public float PitchMaxOutput { get => _pitchMaxOutput; set => SetField(ref _pitchMaxOutput, value); }

    private string _stickXTarget = "Roll";
    public string StickXTarget { get => _stickXTarget; set => SetField(ref _stickXTarget, value); }
    private bool _stickXInvert;
    public bool StickXInvert { get => _stickXInvert; set => SetField(ref _stickXInvert, value); }
    private float _stickXDeadzone = 0.05f;
    public float StickXDeadzone { get => _stickXDeadzone; set => SetField(ref _stickXDeadzone, value); }
    private float _stickXCurve = 1.5f;
    public float StickXCurve { get => _stickXCurve; set => SetField(ref _stickXCurve, value); }
    private float _stickXSensitivity = 1.0f;
    public float StickXSensitivity { get => _stickXSensitivity; set => SetField(ref _stickXSensitivity, value); }
    private float _stickXMaxOutput = 1.0f;
    public float StickXMaxOutput { get => _stickXMaxOutput; set => SetField(ref _stickXMaxOutput, value); }

    private string _twistTarget = "Yaw";
    public string TwistTarget { get => _twistTarget; set => SetField(ref _twistTarget, value); }
    private bool _twistInvert;
    public bool TwistInvert { get => _twistInvert; set => SetField(ref _twistInvert, value); }
    private float _twistDeadzone = 0.10f;
    public float TwistDeadzone { get => _twistDeadzone; set => SetField(ref _twistDeadzone, value); }
    private float _twistCurve = 1.5f;
    public float TwistCurve { get => _twistCurve; set => SetField(ref _twistCurve, value); }
    private float _twistSensitivity = 1.0f;
    public float TwistSensitivity { get => _twistSensitivity; set => SetField(ref _twistSensitivity, value); }
    private float _twistMaxOutput = 1.0f;
    public float TwistMaxOutput { get => _twistMaxOutput; set => SetField(ref _twistMaxOutput, value); }

    private string _rockerTarget = "Yaw";
    public string RockerTarget { get => _rockerTarget; set => SetField(ref _rockerTarget, value); }
    private bool _rockerInvert;
    public bool RockerInvert { get => _rockerInvert; set => SetField(ref _rockerInvert, value); }
    private float _rockerDeadzone = 0.10f;
    public float RockerDeadzone { get => _rockerDeadzone; set => SetField(ref _rockerDeadzone, value); }
    private float _rockerCurve = 1.2f;
    public float RockerCurve { get => _rockerCurve; set => SetField(ref _rockerCurve, value); }
    private float _rockerSensitivity = 1.0f;
    public float RockerSensitivity { get => _rockerSensitivity; set => SetField(ref _rockerSensitivity, value); }
    private float _rockerMaxOutput = 1.0f;
    public float RockerMaxOutput { get => _rockerMaxOutput; set => SetField(ref _rockerMaxOutput, value); }

    private bool _enableG920Pedals;
    public bool EnableG920Pedals { get => _enableG920Pedals; set => SetField(ref _enableG920Pedals, value); }
    private string _pedalsTarget = "Yaw";
    public string PedalsTarget { get => _pedalsTarget; set => SetField(ref _pedalsTarget, value); }
    private string _pedalsMode = "Differential";
    public string PedalsMode { get => _pedalsMode; set => SetField(ref _pedalsMode, value); }
    private bool _pedalsSwapLeftRight;
    public bool PedalsSwapLeftRight { get => _pedalsSwapLeftRight; set => SetField(ref _pedalsSwapLeftRight, value); }
    private float _pedalsSensitivity = 1.0f;
    public float PedalsSensitivity { get => _pedalsSensitivity; set => SetField(ref _pedalsSensitivity, value); }
    private float _pedalsMaxOutput = 1.0f;
    public float PedalsMaxOutput { get => _pedalsMaxOutput; set => SetField(ref _pedalsMaxOutput, value); }

    private float _clutchDeadzone = 0.05f;
    public float ClutchDeadzone { get => _clutchDeadzone; set => SetField(ref _clutchDeadzone, value); }
    private float _clutchCurve = 1.0f;
    public float ClutchCurve { get => _clutchCurve; set => SetField(ref _clutchCurve, value); }
    private float _clutchSensitivity = 1.0f;
    public float ClutchSensitivity { get => _clutchSensitivity; set => SetField(ref _clutchSensitivity, value); }

    private float _gasDeadzone = 0.05f;
    public float GasDeadzone { get => _gasDeadzone; set => SetField(ref _gasDeadzone, value); }
    private float _gasCurve = 1.0f;
    public float GasCurve { get => _gasCurve; set => SetField(ref _gasCurve, value); }
    private float _gasSensitivity = 1.0f;
    public float GasSensitivity { get => _gasSensitivity; set => SetField(ref _gasSensitivity, value); }

    private bool _rudderInvert;
    public bool RudderInvert { get => _rudderInvert; set => SetField(ref _rudderInvert, value); }
    private float _rudderDeadzone = 0.05f;
    public float RudderDeadzone { get => _rudderDeadzone; set => SetField(ref _rudderDeadzone, value); }
    private float _rudderCurve = 1.2f;
    public float RudderCurve { get => _rudderCurve; set => SetField(ref _rudderCurve, value); }
    private float _rudderSensitivity = 1.0f;
    public float RudderSensitivity { get => _rudderSensitivity; set => SetField(ref _rudderSensitivity, value); }

    public void Load(IniDocument ini, HotasConfig baseCfg)
    {
        PitchTarget = ini.GetString(SectionName, "PitchTarget", "Pitch");
        PitchInvert = ini.GetBool(SectionName, "PitchInvert", baseCfg.BasePitchInvert);
        PitchDeadzone = ini.GetFloat(SectionName, "PitchDeadzone", baseCfg.BasePitchDeadzone);
        PitchCurve = ini.GetFloat(SectionName, "PitchCurve", baseCfg.BasePitchCurve);
        PitchSensitivity = ini.GetFloat(SectionName, "PitchSensitivity", baseCfg.BasePitchSensitivity);
        PitchMaxOutput = ini.GetFloat(SectionName, "PitchMaxOutput", baseCfg.BasePitchMaxOutput);

        StickXTarget = ini.GetString(SectionName, "StickXTarget", "Roll");
        StickXInvert = ini.GetBool(SectionName, "StickXInvert", baseCfg.BaseStickXInvert);
        StickXDeadzone = ini.GetFloat(SectionName, "StickXDeadzone", baseCfg.BaseStickXDeadzone);
        StickXCurve = ini.GetFloat(SectionName, "StickXCurve", baseCfg.BaseStickXCurve);
        StickXSensitivity = ini.GetFloat(SectionName, "StickXSensitivity", baseCfg.BaseStickXSensitivity);
        StickXMaxOutput = ini.GetFloat(SectionName, "StickXMaxOutput", baseCfg.BaseStickXMaxOutput);

        TwistTarget = ini.GetString(SectionName, "TwistTarget", baseCfg.BaseEnableTwist ? "Yaw" : "None");
        if (ini.Has(SectionName, "EnableStickTwist") && !ini.GetBool(SectionName, "EnableStickTwist", true))
            TwistTarget = "None";
        TwistInvert = ini.GetBool(SectionName, "TwistInvert", baseCfg.BaseTwistInvert);
        TwistDeadzone = ini.GetFloat(SectionName, "TwistDeadzone", baseCfg.BaseTwistDeadzone);
        TwistCurve = ini.GetFloat(SectionName, "TwistCurve", baseCfg.BaseTwistCurve);
        TwistSensitivity = ini.GetFloat(SectionName, "TwistSensitivity", baseCfg.BaseTwistSensitivity);
        TwistMaxOutput = ini.GetFloat(SectionName, "TwistMaxOutput", baseCfg.BaseTwistMaxOutput);

        RockerTarget = ini.GetString(SectionName, "RockerTarget", baseCfg.BaseEnableRocker ? "Yaw" : "None");
        if (ini.Has(SectionName, "EnableThrottleRocker") && !ini.GetBool(SectionName, "EnableThrottleRocker", true))
            RockerTarget = "None";
        RockerInvert = ini.GetBool(SectionName, "RockerInvert", baseCfg.BaseRockerInvert);
        RockerDeadzone = ini.GetFloat(SectionName, "RockerDeadzone", baseCfg.BaseRockerDeadzone);
        RockerCurve = ini.GetFloat(SectionName, "RockerCurve", baseCfg.BaseRockerCurve);
        RockerSensitivity = ini.GetFloat(SectionName, "RockerSensitivity", baseCfg.BaseRockerSensitivity);
        RockerMaxOutput = ini.GetFloat(SectionName, "RockerMaxOutput", baseCfg.BaseRockerMaxOutput);

        EnableG920Pedals = ini.GetBool(SectionName, "EnableG920Pedals", baseCfg.BaseEnableG920);
        PedalsTarget = ini.GetString(SectionName, "PedalsTarget",
            ini.GetString(SectionName, "G920PedalsTarget", baseCfg.BaseG920Target));
        string pm = ini.GetString(SectionName, "PedalsMode", baseCfg.PedalsMode);
        PedalsMode = pm.Contains("Single", StringComparison.OrdinalIgnoreCase) ? "SingleAxis" : "Differential";
        PedalsSwapLeftRight = ini.GetBool(SectionName, "PedalsSwapLeftRight", false);
        PedalsSensitivity = ini.GetFloat(SectionName, "PedalsSensitivity", 1.0f);
        PedalsMaxOutput = ini.GetFloat(SectionName, "PedalsMaxOutput", 1.0f);

        ClutchDeadzone = ini.GetFloat(SectionName, "ClutchDeadzone", baseCfg.BaseClutchDeadzone);
        ClutchCurve = ini.GetFloat(SectionName, "ClutchCurve", baseCfg.BaseClutchCurve);
        ClutchSensitivity = ini.GetFloat(SectionName, "ClutchSensitivity", baseCfg.BaseClutchSensitivity);

        GasDeadzone = ini.GetFloat(SectionName, "GasDeadzone", baseCfg.BaseGasDeadzone);
        GasCurve = ini.GetFloat(SectionName, "GasCurve", baseCfg.BaseGasCurve);
        GasSensitivity = ini.GetFloat(SectionName, "GasSensitivity", baseCfg.BaseGasSensitivity);

        RudderInvert = ini.GetBool(SectionName, "RudderInvert", baseCfg.RudderInvert);
        RudderDeadzone = ini.GetFloat(SectionName, "RudderDeadzone", baseCfg.RudderDeadzone);
        RudderCurve = ini.GetFloat(SectionName, "RudderCurve", baseCfg.RudderCurve);
        RudderSensitivity = ini.GetFloat(SectionName, "RudderSensitivity", baseCfg.RudderSensitivity);
    }

    public void Save(IniDocument ini)
    {
        ini.SetString(SectionName, "PitchTarget", PitchTarget);
        ini.SetBool(SectionName, "PitchInvert", PitchInvert);
        ini.SetFloat(SectionName, "PitchDeadzone", PitchDeadzone);
        ini.SetFloat(SectionName, "PitchCurve", PitchCurve);
        ini.SetFloat(SectionName, "PitchSensitivity", PitchSensitivity);
        ini.SetFloat(SectionName, "PitchMaxOutput", PitchMaxOutput);

        ini.SetString(SectionName, "StickXTarget", StickXTarget);
        ini.SetBool(SectionName, "StickXInvert", StickXInvert);
        ini.SetFloat(SectionName, "StickXDeadzone", StickXDeadzone);
        ini.SetFloat(SectionName, "StickXCurve", StickXCurve);
        ini.SetFloat(SectionName, "StickXSensitivity", StickXSensitivity);
        ini.SetFloat(SectionName, "StickXMaxOutput", StickXMaxOutput);

        ini.SetString(SectionName, "TwistTarget", TwistTarget);
        ini.SetBool(SectionName, "TwistInvert", TwistInvert);
        ini.SetFloat(SectionName, "TwistDeadzone", TwistDeadzone);
        ini.SetFloat(SectionName, "TwistCurve", TwistCurve);
        ini.SetFloat(SectionName, "TwistSensitivity", TwistSensitivity);
        ini.SetFloat(SectionName, "TwistMaxOutput", TwistMaxOutput);

        ini.SetString(SectionName, "RockerTarget", RockerTarget);
        ini.SetBool(SectionName, "RockerInvert", RockerInvert);
        ini.SetFloat(SectionName, "RockerDeadzone", RockerDeadzone);
        ini.SetFloat(SectionName, "RockerCurve", RockerCurve);
        ini.SetFloat(SectionName, "RockerSensitivity", RockerSensitivity);
        ini.SetFloat(SectionName, "RockerMaxOutput", RockerMaxOutput);

        ini.SetBool(SectionName, "EnableG920Pedals", EnableG920Pedals);
        ini.SetString(SectionName, "PedalsTarget", PedalsTarget);
        ini.SetString(SectionName, "PedalsMode", PedalsMode);
        ini.SetBool(SectionName, "PedalsSwapLeftRight", PedalsSwapLeftRight);
        ini.SetFloat(SectionName, "PedalsSensitivity", PedalsSensitivity);
        ini.SetFloat(SectionName, "PedalsMaxOutput", PedalsMaxOutput);

        ini.SetFloat(SectionName, "ClutchDeadzone", ClutchDeadzone);
        ini.SetFloat(SectionName, "ClutchCurve", ClutchCurve);
        ini.SetFloat(SectionName, "ClutchSensitivity", ClutchSensitivity);

        ini.SetFloat(SectionName, "GasDeadzone", GasDeadzone);
        ini.SetFloat(SectionName, "GasCurve", GasCurve);
        ini.SetFloat(SectionName, "GasSensitivity", GasSensitivity);

        ini.SetBool(SectionName, "RudderInvert", RudderInvert);
        ini.SetFloat(SectionName, "RudderDeadzone", RudderDeadzone);
        ini.SetFloat(SectionName, "RudderCurve", RudderCurve);
        ini.SetFloat(SectionName, "RudderSensitivity", RudderSensitivity);
    }
}

public sealed class HotasActionBinding : ObservableObject
{
    public string ActionKey { get; }
    public string DisplayName { get; }
    public string PhysicalHint { get; }
    public string DefaultButtons { get; }
    public string DefaultControls { get; }
    public bool IsSystemOrVr { get; }

    private string _buttonsText;
    public string ButtonsText { get => _buttonsText; set => SetField(ref _buttonsText, value); }

    private string _controlsText;
    public string ControlsText { get => _controlsText; set => SetField(ref _controlsText, value); }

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
    public bool IsHotkeyOnly => ActionKey == "VRRecenter";

    public HotasActionBinding(string actionKey, string displayName, string physicalHint,
        string defaultButtons = "-1", string defaultControls = "", bool isSystemOrVr = false)
    {
        ActionKey = actionKey;
        DisplayName = displayName;
        PhysicalHint = physicalHint;
        DefaultButtons = defaultButtons;
        DefaultControls = defaultControls;
        IsSystemOrVr = isSystemOrVr;
        _buttonsText = defaultButtons;
        _controlsText = defaultControls;
    }
}

public sealed class HotasHatBinding : ObservableObject
{
    public string HatKey { get; }
    public string Label { get; }
    public string DefaultAction { get; }

    private string _actionName = "-1";
    public string ActionName { get => _actionName; set => SetField(ref _actionName, value); }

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

    public HotasHatBinding(string hatKey, string label, string defaultAction = "-1")
    {
        HatKey = hatKey;
        Label = label;
        DefaultAction = defaultAction;
        _actionName = defaultAction;
    }
}

public sealed class HotasConfig : ObservableObject
{
    public IniDocument Document { get; private set; } = new();

    // [General]
    private bool _enabled = true;
    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    private bool _debugLogInputs;
    public bool DebugLogInputs { get => _debugLogInputs; set => SetField(ref _debugLogInputs, value); }
    private bool _showReloadNotification = true;
    public bool ShowReloadNotification { get => _showReloadNotification; set => SetField(ref _showReloadNotification, value); }
    private bool _requirePilotSeat = true;
    public bool RequirePilotSeat { get => _requirePilotSeat; set => SetField(ref _requirePilotSeat, value); }
    private bool _alwaysInjectAxes = true;
    public bool AlwaysInjectAxes { get => _alwaysInjectAxes; set => SetField(ref _alwaysInjectAxes, value); }
    private bool _fireOnlyIfVehicleArmed = true;
    public bool FireOnlyIfVehicleArmed { get => _fireOnlyIfVehicleArmed; set => SetField(ref _fireOnlyIfVehicleArmed, value); }
    private bool _vrMode = true;
    public bool VrMode { get => _vrMode; set => SetField(ref _vrMode, value); }
    private bool _vtolHoverUsesHeliCollective = true;
    public bool VtolHoverUsesHeliCollective { get => _vtolHoverUsesHeliCollective; set => SetField(ref _vtolHoverUsesHeliCollective, value); }
    private bool _vtolHoverUsesHeliAxes = true;
    public bool VtolHoverUsesHeliAxes { get => _vtolHoverUsesHeliAxes; set => SetField(ref _vtolHoverUsesHeliAxes, value); }
    private float _vtolNozzleThreshold = 0.5f;
    public float VtolNozzleThreshold { get => _vtolNozzleThreshold; set => SetField(ref _vtolNozzleThreshold, value); }
    private int _devicePollIntervalMs = 4;
    public int DevicePollIntervalMs { get => _devicePollIntervalMs; set => SetField(ref _devicePollIntervalMs, value); }
    private int _deviceRescanSeconds = 3;
    public int DeviceRescanSeconds { get => _deviceRescanSeconds; set => SetField(ref _deviceRescanSeconds, value); }

    // [Devices]
    private string _hotasNameSubstring = "T.Flight";
    public string HotasNameSubstring { get => _hotasNameSubstring; set => SetField(ref _hotasNameSubstring, value); }
    private string _hotasGuid = "";
    public string HotasGuid { get => _hotasGuid; set => SetField(ref _hotasGuid, value); }
    private string _throttleNameSubstring = "";
    public string ThrottleNameSubstring { get => _throttleNameSubstring; set => SetField(ref _throttleNameSubstring, value); }
    private string _throttleGuid = "";
    public string ThrottleGuid { get => _throttleGuid; set => SetField(ref _throttleGuid, value); }
    private int _throttlePovIndex;
    public int ThrottlePovIndex { get => _throttlePovIndex; set => SetField(ref _throttlePovIndex, value); }
    private string _g920NameSubstring = "G920";
    public string G920NameSubstring { get => _g920NameSubstring; set => SetField(ref _g920NameSubstring, value); }
    private string _pedalsGuid = "";
    public string PedalsGuid { get => _pedalsGuid; set => SetField(ref _pedalsGuid, value); }
    private int _hotasPovIndex;
    public int HotasPovIndex { get => _hotasPovIndex; set => SetField(ref _hotasPovIndex, value); }

    // Base physical hardware axes
    private string _pitchAxis = "Y";
    public string PitchAxis { get => _pitchAxis; set => SetField(ref _pitchAxis, value); }
    private string _stickXAxis = "X";
    public string StickXAxis { get => _stickXAxis; set => SetField(ref _stickXAxis, value); }
    private string _twistAxis = "RZ";
    public string TwistAxis { get => _twistAxis; set => SetField(ref _twistAxis, value); }
    private string _rockerAxis = "SLIDER0";
    public string RockerAxis { get => _rockerAxis; set => SetField(ref _rockerAxis, value); }
    private string _clutchAxis = "SLIDER0";
    public string ClutchAxis { get => _clutchAxis; set => SetField(ref _clutchAxis, value); }
    private bool _clutchInvert = true;
    public bool ClutchInvert { get => _clutchInvert; set => SetField(ref _clutchInvert, value); }
    private string _gasAxis = "Y";
    public string GasAxis { get => _gasAxis; set => SetField(ref _gasAxis, value); }
    private bool _gasInvert = true;
    public bool GasInvert { get => _gasInvert; set => SetField(ref _gasInvert, value); }
    private string _pedalsMode = "Differential";
    public string PedalsMode { get => _pedalsMode; set => SetField(ref _pedalsMode, value); }
    private string _rudderAxis = "RZ";
    public string RudderAxis { get => _rudderAxis; set => SetField(ref _rudderAxis, value); }
    private bool _rudderInvert;
    public bool RudderInvert { get => _rudderInvert; set => SetField(ref _rudderInvert, value); }
    private float _rudderDeadzone = 0.05f;
    public float RudderDeadzone { get => _rudderDeadzone; set => SetField(ref _rudderDeadzone, value); }
    private float _rudderCurve = 1.2f;
    public float RudderCurve { get => _rudderCurve; set => SetField(ref _rudderCurve, value); }
    private float _rudderSensitivity = 1.0f;
    public float RudderSensitivity { get => _rudderSensitivity; set => SetField(ref _rudderSensitivity, value); }
    private float _rudderMaxOutput = 1.0f;
    public float RudderMaxOutput { get => _rudderMaxOutput; set => SetField(ref _rudderMaxOutput, value); }

    internal bool BasePitchInvert, BaseStickXInvert, BaseTwistInvert, BaseRockerInvert;
    internal float BasePitchDeadzone = 0.05f, BasePitchCurve = 1.5f, BasePitchSensitivity = 1f, BasePitchMaxOutput = 1f;
    internal float BaseStickXDeadzone = 0.05f, BaseStickXCurve = 1.5f, BaseStickXSensitivity = 1f, BaseStickXMaxOutput = 1f;
    internal float BaseTwistDeadzone = 0.10f, BaseTwistCurve = 1.5f, BaseTwistSensitivity = 1f, BaseTwistMaxOutput = 1f;
    internal float BaseRockerDeadzone = 0.10f, BaseRockerCurve = 1.2f, BaseRockerSensitivity = 1f, BaseRockerMaxOutput = 1f;
    internal float BaseClutchDeadzone = 0.05f, BaseClutchCurve = 1f, BaseClutchSensitivity = 1f;
    internal float BaseGasDeadzone = 0.05f, BaseGasCurve = 1f, BaseGasSensitivity = 1f;
    internal bool BaseEnableTwist = true, BaseEnableRocker = true, BaseEnableG920 = true;
    internal string BaseG920Target = "Roll";

    public VehicleAxesProfile Plane { get; } = new("Plane")
    {
        StickXTarget = "Yaw",
        TwistTarget = "Roll",
        EnableG920Pedals = true,
        PedalsTarget = "Roll",
    };
    public VehicleAxesProfile Heli { get; } = new("Heli")
    {
        StickXTarget = "Roll",
        TwistTarget = "Yaw",
        EnableG920Pedals = true,
        PedalsTarget = "Yaw",
    };

    // [Throttle]
    private string _throttleAxis = "Z";
    public string ThrottleAxis { get => _throttleAxis; set => SetField(ref _throttleAxis, value); }
    private bool _throttleInvert = true;
    public bool ThrottleInvert { get => _throttleInvert; set => SetField(ref _throttleInvert, value); }
    private float _throttleDeadzone;
    public float ThrottleDeadzone { get => _throttleDeadzone; set => SetField(ref _throttleDeadzone, value); }
    private float _throttleCurve = 1.0f;
    public float ThrottleCurve { get => _throttleCurve; set => SetField(ref _throttleCurve, value); }
    private float _throttleSensitivity = 1.0f;
    public float ThrottleSensitivity { get => _throttleSensitivity; set => SetField(ref _throttleSensitivity, value); }

    private float _planeIdleThreshold = 0.50f;
    public float PlaneIdleThreshold { get => _planeIdleThreshold; set => SetField(ref _planeIdleThreshold, value); }
    private float _planeIdleBand = 0.03f;
    public float PlaneIdleBand { get => _planeIdleBand; set => SetField(ref _planeIdleBand, value); }
    private float _planeThrustCurve = 1.0f;
    public float PlaneThrustCurve { get => _planeThrustCurve; set => SetField(ref _planeThrustCurve, value); }
    private bool _planeAirbrakeEnabled = true;
    public bool PlaneAirbrakeEnabled { get => _planeAirbrakeEnabled; set => SetField(ref _planeAirbrakeEnabled, value); }
    private float _planeAirbrakeCurve = 1.0f;
    public float PlaneAirbrakeCurve { get => _planeAirbrakeCurve; set => SetField(ref _planeAirbrakeCurve, value); }
    private float _planeAirbrakeMax = 1.0f;
    public float PlaneAirbrakeMax { get => _planeAirbrakeMax; set => SetField(ref _planeAirbrakeMax, value); }

    private float _heliHoverCenter = 0.50f;
    public float HeliHoverCenter { get => _heliHoverCenter; set => SetField(ref _heliHoverCenter, value); }
    private float _heliHoverDeadzone = 0.06f;
    public float HeliHoverDeadzone { get => _heliHoverDeadzone; set => SetField(ref _heliHoverDeadzone, value); }
    private float _heliCollectiveCurve = 1.0f;
    public float HeliCollectiveCurve { get => _heliCollectiveCurve; set => SetField(ref _heliCollectiveCurve, value); }

    // [Timing]
    private float _exitHoldSeconds = 0.60f;
    public float ExitHoldSeconds { get => _exitHoldSeconds; set => SetField(ref _exitHoldSeconds, value); }
    private float _exitPulseSeconds = 0.30f;
    public float ExitPulseSeconds { get => _exitPulseSeconds; set => SetField(ref _exitPulseSeconds, value); }
    private bool _showExitTimerHud = true;
    public bool ShowExitTimerHud { get => _showExitTimerHud; set => SetField(ref _showExitTimerHud, value); }

    // [PauseMenuButtons]
    private bool _pauseUseStickAndHat = true;
    public bool PauseUseStickAndHat { get => _pauseUseStickAndHat; set => SetField(ref _pauseUseStickAndHat, value); }

    // [Hotkeys]
    private string _recenterMethod = "R3L3";
    public string RecenterMethod { get => _recenterMethod; set => SetField(ref _recenterMethod, value); }
    private string _recenterVirtualKey = "0x7A";
    public string RecenterVirtualKey { get => _recenterVirtualKey; set => SetField(ref _recenterVirtualKey, value); }
    private string _recenterModifierKey = "-1";
    public string RecenterModifierKey { get => _recenterModifierKey; set => SetField(ref _recenterModifierKey, value); }
    private string _recenterModifierKey2 = "-1";
    public string RecenterModifierKey2 { get => _recenterModifierKey2; set => SetField(ref _recenterModifierKey2, value); }
    private bool _recenterWorksOutsideAircraft;
    public bool RecenterWorksOutsideAircraft { get => _recenterWorksOutsideAircraft; set => SetField(ref _recenterWorksOutsideAircraft, value); }

    private bool _hatDiagonalsTriggerCardinals = true;
    public bool HatDiagonalsTriggerCardinals { get => _hatDiagonalsTriggerCardinals; set => SetField(ref _hatDiagonalsTriggerCardinals, value); }

    // [NicheVehicles]
    public static readonly string[] HybridRoutingOptions = { "AutoHandoff", "Hybrid", "HOTAS", "Wheel" };
    public static readonly string[] DirectRoutingOptions = { "HOTAS", "Wheel" };
    public string[] HybridRoutingChoices => HybridRoutingOptions;
    public string[] DirectRoutingChoices => DirectRoutingOptions;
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
    private bool _enableBlimps = true;
    public bool EnableBlimps { get => _enableBlimps; set => SetField(ref _enableBlimps, value); }

    private bool _carHotasAirControl = true;
    public bool CarHotasAirControl { get => _carHotasAirControl; set => SetField(ref _carHotasAirControl, value); }
    private bool _carHotasAuxPitch;
    public bool CarHotasAuxPitch { get => _carHotasAuxPitch; set => SetField(ref _carHotasAuxPitch, value); }
    private bool _bikeHotasLean = true;
    public bool BikeHotasLean { get => _bikeHotasLean; set => SetField(ref _bikeHotasLean, value); }
    private bool _bicycleHotasLean = true;
    public bool BicycleHotasLean { get => _bicycleHotasLean; set => SetField(ref _bicycleHotasLean, value); }
    private bool _boatHotasTrim = true;
    public bool BoatHotasTrim { get => _boatHotasTrim; set => SetField(ref _boatHotasTrim, value); }
    private bool _boatHotasThrottle;
    public bool BoatHotasThrottle { get => _boatHotasThrottle; set => SetField(ref _boatHotasThrottle, value); }

    // All 33 flight, aircraft systems, VR & custom actions
    public ObservableCollection<HotasActionBinding> Actions { get; } = new()
    {
        new("FireMountedWeapons", "Fire Mounted Weapons", "Stick Trigger (1) - mounted weapons only", "1", "114, 331"),
        new("CycleWeaponNext", "Cycle Weapon Next", "Stick Top-Left Thumb (3)", "3", "99"),
        new("CycleWeaponPrev", "Cycle Weapon Prev", "Optional / POV Hat", "-1", "100"),
        new("Countermeasures", "Countermeasures / Flare", "Stick Top-Right Thumb (4)", "4", "356, 355, 103"),
        new("BombBay", "Bomb Bay Doors Toggle", "Optional / POV Hat (HatRight)", "-1", "355"),
        new("DropBomb", "Drop Bomb (Bomb Bay Open)", "Stick Side Thumb (2)", "2", "105, 114"),
        new("GrapplingHook", "Cargobob Grappling Hook", "Optional / POV Hat (HatDown)", "-1", "103"),
        new("StealthMode", "Stealth Mode (Akula / Raiju)", "Base B1 (9)", "9", "101, 51"),
        new("RocketBoost", "Rocket Boost / JATO", "Starling / Tula / Mogul JATO (9)", "9", "351, 352"),
        new("Horn", "Vehicle / Aircraft Horn", "Optional", "-1", "86"),
        new("Headlights", "Aircraft / Landing Lights", "Toggle landing & cabin lights (HatUp)", "-1", "74"),
        new("AircraftDuck", "Duck Inside Cockpit", "Lower pilot head", "-1", "120, 73"),
        new("LookBehind", "Look Behind", "Optional", "-1", "79"),
        new("ExitAircraft", "Bail Out / Exit Aircraft", "HOLD for ExitHoldSeconds to eject (8)", "8", "75"),
        new("LandingGear", "Landing Gear Toggle", "Throttle A (6)", "6", "113"),
        new("VtolToggle", "VTOL Hover Mode Toggle", "Throttle B (7)", "7", "119"),
        new("RadioNext", "Next Radio Station", "Throttle X (14) / HatLeft", "14", "81"),
        new("RadioPrev", "Previous Radio Station", "Throttle Y (13)", "13", "82"),
        new("RadioNextTrack", "Radio Next Track (Self Radio)", "Skip track forward", "-1", "83"),
        new("RadioPrevTrack", "Radio Prev Track (Self Radio)", "Skip track backward", "-1", "84"),
        new("RadioWheel", "Radio Wheel (Hold)", "Optional / POV Hat", "-1", "85"),
        new("TargetCamera", "Target / Bomb Camera (Hold)", "Base B1 (5)", "5", "121"),
        new("CinematicCamera", "Toggle Cinematic Camera", "Flyby / cinematic view", "-1", "80"),
        new("CycleCamera", "Cycle Camera Angle", "Next camera distance (10)", "10", "0"),
        new("TargetLeft", "Cycle Lock-On Target Left", "Optional / POV Hat", "-1", "117"),
        new("TargetRight", "Cycle Lock-On Target Right", "Optional / POV Hat", "-1", "118"),
        new("ContextAction", "Context Action / Hangar Entry", "Context prompt (Hangar / Searchlight)", "-1", "51"),
        new("SpecialAbility", "Character Special Ability", "Story mode special ability", "-1", "28, 29, 171"),
        new("ExpandRadar", "Expand Minimap / Radar", "Toggle expanded radar", "-1", "20, 48"),
        new("CustomAction1", "Custom GTA Control Slot 1", "Any GTA V eControl ID(s)", "-1", "-1"),
        new("CustomAction2", "Custom GTA Control Slot 2", "Any GTA V eControl ID(s)", "-1", "-1"),
        new("PauseMenu", "GTA V Pause Menu Toggle", "Base Menu (12)", "12", "199", isSystemOrVr: true),
        new("VRRecenter", "GTAVXR VR Recenter (R3+L3)", "Base View (11, 15) -> triggers GTAVXR R3+L3 (VR mode only)", "11, 15", "", isSystemOrVr: true),
        new("LookLeft", "Cockpit Look Left (Flat-Screen)", "Optional flat-screen cockpit look left", "-1", "5"),
        new("LookRight", "Cockpit Look Right (Flat-Screen)", "Optional flat-screen cockpit look right", "-1", "6"),
        new("LookUp", "Cockpit Look Up (Flat-Screen)", "Optional flat-screen cockpit look up", "-1", "3"),
        new("LookDown", "Cockpit Look Down (Flat-Screen)", "Optional flat-screen cockpit look down", "-1", "4"),
        new("VehicleTransform", "Transform Hybrid Vehicle (Hover / Sub / Wings)", "Deluxo / Stromberg / Toreador / Oppressor (VTOL also triggers if unbound)", "-1", "357, 354"),
        new("SubAscend", "Submarine Ascend (Surface)", "Submarine vertical rise (in addition to rudder/pedals)", "-1", "131"),
        new("SubDescend", "Submarine Descend (Dive)", "Submarine vertical dive (in addition to rudder/pedals)", "-1", "132"),
    };

    public IEnumerable<HotasActionBinding> FlightActions => Actions.Where(a => !a.IsSystemOrVr);
    public IEnumerable<HotasActionBinding> SystemAndVrActions => Actions.Where(a => a.IsSystemOrVr);
    public IEnumerable<HotasActionBinding> PlaneActions => Actions.Where(a => a.ActionKey is
        "FireMountedWeapons" or "CycleWeaponNext" or "CycleWeaponPrev" or "Countermeasures" or "BombBay" or "DropBomb" or
        "LandingGear" or "VtolToggle" or "RocketBoost" or "Headlights" or "AircraftDuck" or "LookBehind" or "ExitAircraft" or
        "TargetCamera" or "CinematicCamera" or "CycleCamera" or "TargetLeft" or "TargetRight" or
        "RadioNext" or "RadioPrev" or "RadioNextTrack" or "RadioPrevTrack" or "RadioWheel" or
        "ContextAction" or "ExpandRadar" or "SpecialAbility" or "LookLeft" or "LookRight" or "LookUp" or "LookDown");
    public IEnumerable<HotasActionBinding> HeliActions => Actions.Where(a => a.ActionKey is
        "FireMountedWeapons" or "CycleWeaponNext" or "CycleWeaponPrev" or "Countermeasures" or "GrapplingHook" or "StealthMode" or
        "Headlights" or "AircraftDuck" or "LookBehind" or "ExitAircraft" or
        "TargetCamera" or "CinematicCamera" or "CycleCamera" or "TargetLeft" or "TargetRight" or
        "RadioNext" or "RadioPrev" or "RadioNextTrack" or "RadioPrevTrack" or "RadioWheel" or
        "ContextAction" or "ExpandRadar" or "SpecialAbility" or "LookLeft" or "LookRight" or "LookUp" or "LookDown");
    public IEnumerable<HotasActionBinding> FlyingHybridActions => Actions.Where(a => a.ActionKey is
        "VehicleTransform" or "VtolToggle" or "RocketBoost" or "FireMountedWeapons" or "CycleWeaponNext" or "CycleWeaponPrev" or
        "Countermeasures" or "Headlights" or "Horn" or "TargetCamera" or "ExitAircraft");
    public IEnumerable<HotasActionBinding> SubmarineActions => Actions.Where(a => a.ActionKey is
        "SubAscend" or "SubDescend" or "VehicleTransform" or "VtolToggle" or "RocketBoost" or
        "FireMountedWeapons" or "CycleWeaponNext" or "CycleWeaponPrev" or "Headlights" or "TargetCamera" or "ExitAircraft");
    public HotasActionBinding? ExitAircraftAction => Actions.FirstOrDefault(a => a.ActionKey == "ExitAircraft");

    public static string GetConflictSummary(IEnumerable<HotasActionBinding> actions)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in actions)
        {
            if (string.IsNullOrWhiteSpace(a.ButtonsText)) continue;
            foreach (var raw in a.ButtonsText.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string tok = raw.Trim();
                if (tok.Length == 0 || tok == "-1") continue;
                var parts = tok.Split(new[] { '+', '&' }, StringSplitOptions.RemoveEmptyEntries)
                               .Select(p => p.Trim().ToUpperInvariant())
                               .OrderBy(p => p, StringComparer.Ordinal);
                string norm = string.Join("+", parts);
                if (norm.Length == 0) continue;
                if (!map.TryGetValue(norm, out var list)) map[norm] = list = new List<string>();
                if (!list.Contains(a.ActionKey)) list.Add(a.ActionKey);
            }
        }
        var dups = map.Where(kv => kv.Value.Count > 1)
                      .Select(kv => $"[{kv.Key}] -> {string.Join(" & ", kv.Value)}")
                      .ToList();
        return dups.Count == 0 ? "" : "Duplicate HOTAS bindings: " + string.Join("  |  ", dups);
    }

    // Reassignable [PauseMenuButtons]
    public ObservableCollection<HotasActionBinding> PauseActions { get; } = new()
    {
        new("PauseAccept", "Pause: Accept / Select (A)", "Default: Throttle A / Trigger (6, 1)", "6, 1"),
        new("PauseCancel", "Pause: Back / Cancel (B)", "Default: Throttle B / Side (7, 2)", "7, 2"),
        new("PauseX", "Pause: Set Waypoint / Action (X)", "Default: Throttle X (5)", "5"),
        new("PauseY", "Pause: Action (Y)", "Default: Throttle Y (8)", "8"),
        new("PauseLB", "Pause: Previous Tab (LB)", "Default: 13", "13"),
        new("PauseRB", "Pause: Next Tab (RB)", "Default: 14", "14"),
        new("PauseLT", "Pause: Map Zoom Out (LT)", "Default: 9 (Rocker also zooms)", "9"),
        new("PauseRT", "Pause: Map Zoom In (RT)", "Default: 10 (Rocker also zooms)", "10"),
        new("PauseUp", "Pause: Navigate Up", "Default: POV0 Up (HatUp)", "HatUp"),
        new("PauseDown", "Pause: Navigate Down", "Default: POV0 Down (HatDown)", "HatDown"),
        new("PauseLeft", "Pause: Navigate Left", "Default: POV0 Left (HatLeft)", "HatLeft"),
        new("PauseRight", "Pause: Navigate Right", "Default: POV0 Right (HatRight)", "HatRight"),
        new("PauseMapPOI", "Pause: Place Map Marker / POI", "ControlMapPointOfInterest (337)", "-1"),
        new("PauseDelete", "Pause: Delete / Clear Item", "ControlFrontendDelete (214)", "-1"),
    };

    public ObservableCollection<HotasHatBinding> HatBindings { get; } = new()
    {
        new("HatUp", "POV Up (N)", "Headlights"),
        new("HatUpRight", "POV Up-Right (NE)"),
        new("HatRight", "POV Right (E)", "BombBay"),
        new("HatDownRight", "POV Down-Right (SE)"),
        new("HatDown", "POV Down (S)", "GrapplingHook"),
        new("HatDownLeft", "POV Down-Left (SW)"),
        new("HatLeft", "POV Left (W)", "RadioNext"),
        new("HatUpLeft", "POV Up-Left (NW)"),
    };

    public static string[] TargetOptions { get; } = { "Pitch", "Roll", "Yaw", "None" };
    public static string[] AxisOptions { get; } = { "X", "Y", "Z", "RX", "RY", "RZ", "SLIDER0", "SLIDER1", "NONE" };
    public static string[] PedalsModeOptions { get; } = { "Differential", "SingleAxis" };
    public static string[] RecenterMethodOptions { get; } = { "R3L3", "Hotkey" };
    public string[] HatActionOptions => new[] { "-1" }.Concat(Actions.Select(a => a.ActionKey)).ToArray();

    public const int HatCodeBase = 1001;      // 1001..1008 = Stick POV HatUp..HatUpLeft
    public const int ThrottleBtnBase = 2001;  // 2001..2128 = Separate Throttle T:1..T:128
    public const int ThrottleHatBase = 3001;  // 3001..3008 = Separate Throttle T:HatUp..T:HatUpLeft
    public const int PedalsBtnBase = 4001;    // 4001..4128 = Pedals/Wheel P:1..P:128

    public static bool TryParseInputToken(string? token, out int code)
    {
        code = 0;
        if (string.IsNullOrWhiteSpace(token)) return false;
        string raw = token.Trim();
        int devKind = 0; // 0 = stick, 1 = throttle, 2 = pedals
        int colon = raw.IndexOf(':');
        if (colon >= 0)
        {
            string pfx = raw[..colon].Trim().ToLowerInvariant();
            raw = raw[(colon + 1)..].Trim();
            if (pfx is "t" or "thr" or "throttle") devKind = 1;
            else if (pfx is "p" or "ped" or "pedal" or "pedals" or "w" or "wheel") devKind = 2;
        }

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int b1) && b1 >= 1 && b1 <= 128)
        {
            code = devKind switch
            {
                1 => ThrottleBtnBase - 1 + b1,
                2 => PedalsBtnBase - 1 + b1,
                _ => b1
            };
            return true;
        }

        string k = raw.ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
        int dir = k switch
        {
            "hatup" or "povup" or "pov0up" or "hatn" or "up" => 0,
            "hatupright" or "povupright" or "pov0upright" or "hatne" => 1,
            "hatright" or "povright" or "pov0right" or "hate" or "right" => 2,
            "hatdownright" or "povdownright" or "pov0downright" or "hatse" => 3,
            "hatdown" or "povdown" or "pov0down" or "hats" or "down" => 4,
            "hatdownleft" or "povdownleft" or "pov0downleft" or "hatsw" => 5,
            "hatleft" or "povleft" or "pov0left" or "hatw" or "left" => 6,
            "hatupleft" or "povupleft" or "pov0upleft" or "hatnw" => 7,
            _ => -1,
        };
        if (dir < 0) return false;
        code = (devKind == 1 ? ThrottleHatBase : HatCodeBase) + dir;
        return true;
    }

    private static bool IsHatMatch(int targetDir, int povDir, bool diagonalsTriggerCardinals)
    {
        if (povDir < 0 || povDir >= 8) return false;
        if (povDir == targetDir) return true;
        if (diagonalsTriggerCardinals && (povDir % 2 == 1) && (targetDir % 2 == 0))
            return targetDir == ((povDir + 7) % 8) || targetDir == ((povDir + 1) % 8);
        return false;
    }

    public static bool IsCodeDownMulti(int code, byte[]? stickBtns, int stickPovDir,
        byte[]? throttleBtns, int throttlePovDir, byte[]? pedalsBtns, bool diagonalsTriggerCardinals = true)
    {
        if (code >= 1 && code <= 128)
            return stickBtns != null && code - 1 < stickBtns.Length && stickBtns[code - 1] != 0;
        if (code >= HatCodeBase && code < HatCodeBase + 8)
            return IsHatMatch(code - HatCodeBase, stickPovDir, diagonalsTriggerCardinals);
        if (code >= ThrottleBtnBase && code < ThrottleBtnBase + 128)
        {
            int idx = code - ThrottleBtnBase;
            return throttleBtns != null && idx < throttleBtns.Length && throttleBtns[idx] != 0;
        }
        if (code >= ThrottleHatBase && code < ThrottleHatBase + 8)
            return IsHatMatch(code - ThrottleHatBase, throttlePovDir, diagonalsTriggerCardinals);
        if (code >= PedalsBtnBase && code < PedalsBtnBase + 128)
        {
            int idx = code - PedalsBtnBase;
            return pedalsBtns != null && idx < pedalsBtns.Length && pedalsBtns[idx] != 0;
        }
        return false;
    }

    public static bool IsCodeDown(int code, byte[]? buttons0Idx, int povDir, bool diagonalsTriggerCardinals = true) =>
        IsCodeDownMulti(code, buttons0Idx, povDir, null, -1, null, diagonalsTriggerCardinals);

    /// <summary>Parses 1-indexed button, T:/P: prefixed, or Hat* expressions like "11, T:3+4, HatUp".</summary>
    public static List<int[]> ParseChords(string? buttonsText)
    {
        var list = new List<int[]>();
        if (string.IsNullOrWhiteSpace(buttonsText)) return list;
        foreach (string group in buttonsText.Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var chord = new List<int>();
            foreach (string part in group.Split(new[] { '+', '&' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (TryParseInputToken(part, out int code) && !chord.Contains(code))
                    chord.Add(code);
            }
            if (chord.Count > 0) list.Add(chord.ToArray());
        }
        return list;
    }

    public static bool EvaluateChordsMulti(string? buttonsText, byte[]? stickBtns, int stickPovDir,
        byte[]? throttleBtns, int throttlePovDir, byte[]? pedalsBtns,
        HashSet<int>? suppressedSingleCodes = null, bool diagonalsTriggerCardinals = true)
    {
        if (stickBtns == null && throttleBtns == null && pedalsBtns == null && stickPovDir < 0 && throttlePovDir < 0)
            return false;
        var chords = ParseChords(buttonsText);
        foreach (var ch in chords)
        {
            if (ch.Length == 1 && suppressedSingleCodes != null && suppressedSingleCodes.Contains(ch[0]))
                continue;

            bool allDown = true;
            for (int i = 0; i < ch.Length; i++)
            {
                if (!IsCodeDownMulti(ch[i], stickBtns, stickPovDir, throttleBtns, throttlePovDir, pedalsBtns, diagonalsTriggerCardinals))
                {
                    allDown = false;
                    break;
                }
            }
            if (allDown) return true;
        }
        return false;
    }

    public static bool EvaluateChords(string? buttonsText, byte[]? buttons0Idx,
        HashSet<int>? suppressedSingleCodes = null, int povDir = -1, bool diagonalsTriggerCardinals = true) =>
        EvaluateChordsMulti(buttonsText, buttons0Idx, povDir, null, -1, null, suppressedSingleCodes, diagonalsTriggerCardinals);

    public void Load(string path)
    {
        Document = IniDocument.Load(path);
        var ini = Document;

        Enabled = ini.GetBool("General", "Enabled", true);
        DebugLogInputs = ini.GetBool("General", "DebugLogInputs", false);
        ShowReloadNotification = ini.GetBool("General", "ShowReloadNotification", true);
        RequirePilotSeat = ini.GetBool("General", "RequirePilotSeat", true);
        AlwaysInjectAxes = ini.GetBool("General", "AlwaysInjectAxes", true);
        FireOnlyIfVehicleArmed = ini.GetBool("General", "FireOnlyIfVehicleArmed", true);
        VrMode = ini.GetBool("General", "VrMode", true);
        VtolHoverUsesHeliCollective = ini.GetBool("General", "VtolHoverUsesHeliCollective", true);
        VtolHoverUsesHeliAxes = ini.GetBool("General", "VtolHoverUsesHeliAxes", true);
        VtolNozzleThreshold = ini.GetFloat("General", "VtolNozzleThreshold", 0.5f);
        DevicePollIntervalMs = ini.GetInt("General", "DevicePollIntervalMs", 4);
        DeviceRescanSeconds = ini.GetInt("General", "DeviceRescanSeconds", 3);

        HotasNameSubstring = ini.GetString("Devices", "HotasNameSubstring", "T.Flight");
        HotasGuid = ini.GetString("Devices", "HotasGuid", "");
        ThrottleNameSubstring = ini.GetString("Devices", "ThrottleNameSubstring", "");
        ThrottleGuid = ini.GetString("Devices", "ThrottleGuid", "");
        ThrottlePovIndex = ini.GetInt("Devices", "ThrottlePovIndex", 0);
        string pSub = ini.GetString("Devices", "PedalsNameSubstring", "");
        G920NameSubstring = !string.IsNullOrWhiteSpace(pSub) ? pSub : ini.GetString("Devices", "G920NameSubstring", "G920");
        PedalsGuid = ini.GetString("Devices", "PedalsGuid", "");
        HotasPovIndex = ini.GetInt("Devices", "HotasPovIndex", 0);

        PitchAxis = ini.GetString("Pitch", "Axis", "Y");
        BasePitchInvert = ini.GetBool("Pitch", "Invert", false);
        BasePitchDeadzone = ini.GetFloat("Pitch", "Deadzone", 0.05f);
        BasePitchCurve = ini.GetFloat("Pitch", "Curve", 1.5f);
        BasePitchSensitivity = ini.GetFloat("Pitch", "Sensitivity", 1.0f);
        BasePitchMaxOutput = ini.GetFloat("Pitch", "MaxOutput", 1.0f);

        StickXAxis = ini.GetString("Roll", "Axis", "X");
        BaseStickXInvert = ini.GetBool("Roll", "Invert", false);
        BaseStickXDeadzone = ini.GetFloat("Roll", "Deadzone", 0.05f);
        BaseStickXCurve = ini.GetFloat("Roll", "Curve", 1.5f);
        BaseStickXSensitivity = ini.GetFloat("Roll", "Sensitivity", 1.0f);
        BaseStickXMaxOutput = ini.GetFloat("Roll", "MaxOutput", 1.0f);

        BaseEnableTwist = ini.GetBool("Yaw", "EnableStickTwist", true);
        BaseEnableRocker = ini.GetBool("Yaw", "EnableThrottleRocker", true);
        BaseEnableG920 = ini.GetBool("Yaw", "EnableG920Pedals", true);
        BaseG920Target = ini.GetString("Yaw", "G920PedalsTarget", "Roll");
        string basePm = ini.GetString("Yaw", "PedalsMode", "Differential");
        PedalsMode = basePm.Contains("Single", StringComparison.OrdinalIgnoreCase) ? "SingleAxis" : "Differential";
        RudderAxis = ini.GetString("Yaw", "RudderAxis", "RZ");
        RudderInvert = ini.GetBool("Yaw", "RudderInvert", false);
        RudderDeadzone = ini.GetFloat("Yaw", "RudderDeadzone", 0.05f);
        RudderCurve = ini.GetFloat("Yaw", "RudderCurve", 1.2f);
        RudderSensitivity = ini.GetFloat("Yaw", "RudderSensitivity", 1.0f);
        RudderMaxOutput = ini.GetFloat("Yaw", "RudderMaxOutput", 1.0f);

        TwistAxis = ini.GetString("Yaw", "TwistAxis", "RZ");
        BaseTwistInvert = ini.GetBool("Yaw", "TwistInvert", false);
        BaseTwistDeadzone = ini.GetFloat("Yaw", "TwistDeadzone", 0.10f);
        BaseTwistCurve = ini.GetFloat("Yaw", "TwistCurve", 1.5f);
        BaseTwistSensitivity = ini.GetFloat("Yaw", "TwistSensitivity", 1.0f);
        BaseTwistMaxOutput = ini.GetFloat("Yaw", "TwistMaxOutput", 1.0f);

        RockerAxis = ini.GetString("Yaw", "RockerAxis", "SLIDER0");
        BaseRockerInvert = ini.GetBool("Yaw", "RockerInvert", false);
        BaseRockerDeadzone = ini.GetFloat("Yaw", "RockerDeadzone", 0.10f);
        BaseRockerCurve = ini.GetFloat("Yaw", "RockerCurve", 1.2f);
        BaseRockerSensitivity = ini.GetFloat("Yaw", "RockerSensitivity", 1.0f);
        BaseRockerMaxOutput = ini.GetFloat("Yaw", "RockerMaxOutput", 1.0f);

        ClutchAxis = ini.GetString("Yaw", "ClutchAxis", "SLIDER0");
        ClutchInvert = ini.GetBool("Yaw", "ClutchInvert", true);
        BaseClutchDeadzone = ini.GetFloat("Yaw", "ClutchDeadzone", 0.05f);
        BaseClutchCurve = ini.GetFloat("Yaw", "ClutchCurve", 1.0f);
        BaseClutchSensitivity = ini.GetFloat("Yaw", "ClutchSensitivity", 1.0f);

        GasAxis = ini.GetString("Yaw", "GasAxis", "Y");
        GasInvert = ini.GetBool("Yaw", "GasInvert", true);
        BaseGasDeadzone = ini.GetFloat("Yaw", "GasDeadzone", 0.05f);
        BaseGasCurve = ini.GetFloat("Yaw", "GasCurve", 1.0f);
        BaseGasSensitivity = ini.GetFloat("Yaw", "GasSensitivity", 1.0f);

        Plane.Load(ini, this);
        Heli.Load(ini, this);

        ThrottleAxis = ini.GetString("Throttle", "ThrottleAxis", "Z");
        ThrottleInvert = ini.GetBool("Throttle", "ThrottleInvert", true);
        ThrottleDeadzone = ini.GetFloat("Throttle", "ThrottleDeadzone", 0.0f);
        ThrottleCurve = ini.GetFloat("Throttle", "ThrottleCurve", 1.0f);
        ThrottleSensitivity = ini.GetFloat("Throttle", "ThrottleSensitivity", 1.0f);

        PlaneIdleThreshold = ini.GetFloat("Throttle", "PlaneIdleThreshold", 0.50f);
        PlaneIdleBand = ini.GetFloat("Throttle", "PlaneIdleBand", 0.03f);
        PlaneThrustCurve = ini.GetFloat("Throttle", "PlaneThrustCurve", 1.0f);
        PlaneAirbrakeEnabled = ini.GetBool("Throttle", "PlaneAirbrakeEnabled", true);
        PlaneAirbrakeCurve = ini.GetFloat("Throttle", "PlaneAirbrakeCurve", 1.0f);
        PlaneAirbrakeMax = ini.GetFloat("Throttle", "PlaneAirbrakeMax", 1.0f);

        HeliHoverCenter = ini.GetFloat("Throttle", "HeliHoverCenter", 0.50f);
        HeliHoverDeadzone = ini.GetFloat("Throttle", "HeliHoverDeadzone", 0.06f);
        HeliCollectiveCurve = ini.GetFloat("Throttle", "HeliCollectiveCurve", 1.0f);

        foreach (var act in Actions)
        {
            act.ButtonsText = ini.GetString("Buttons", act.ActionKey, act.DefaultButtons);
            act.ControlsText = act.IsHotkeyOnly ? "" : ini.GetString("ActionControls", act.ActionKey, act.DefaultControls);
        }
        foreach (var pa in PauseActions)
        {
            pa.ButtonsText = ini.GetString("PauseMenuButtons", pa.ActionKey, pa.DefaultButtons);
        }
        PauseUseStickAndHat = ini.GetBool("PauseMenuButtons", "PauseUseStickAndHat", true);

        foreach (var h in HatBindings)
        {
            h.ActionName = ini.GetString("Hat", h.HatKey, h.DefaultAction);
        }
        HatDiagonalsTriggerCardinals = ini.GetBool("Hat", "HatDiagonalsTriggerCardinals", true);

        ExitHoldSeconds = ini.GetFloat("Timing", "ExitHoldSeconds", 0.60f);
        ExitPulseSeconds = ini.GetFloat("Timing", "ExitPulseSeconds", 0.30f);
        ShowExitTimerHud = ini.GetBool("Timing", "ShowExitTimerHud", true);

        string method = ini.GetString("Hotkeys", "RecenterMethod", "R3L3");
        RecenterMethod = method.Equals("Hotkey", StringComparison.OrdinalIgnoreCase) ? "Hotkey" : "R3L3";
        RecenterVirtualKey = ini.GetString("Hotkeys", "RecenterVirtualKey", "0x7A");
        RecenterModifierKey = ini.GetString("Hotkeys", "RecenterModifierKey", "-1");
        RecenterModifierKey2 = ini.GetString("Hotkeys", "RecenterModifierKey2", "-1");
        RecenterWorksOutsideAircraft = ini.GetBool("Hotkeys", "RecenterWorksOutsideAircraft", false);

        FlyingCarMode = NormalizeNicheMode(ini.GetString("NicheVehicles", "FlyingCarMode", "AutoHandoff"), "AutoHandoff", allowAuto: true);
        FlyingBikeMode = NormalizeNicheMode(ini.GetString("NicheVehicles", "FlyingBikeMode", "AutoHandoff"), "AutoHandoff", allowAuto: true);
        SubmarineMode = NormalizeNicheMode(ini.GetString("NicheVehicles", "SubmarineMode", "HOTAS"), "HOTAS", allowAuto: false);
        SubmersibleCarMode = NormalizeNicheMode(ini.GetString("NicheVehicles", "SubmersibleCarMode", "AutoHandoff"), "AutoHandoff", allowAuto: true);
        BoatMode = NormalizeNicheMode(ini.GetString("NicheVehicles", "BoatMode", "Wheel"), "Wheel", allowAuto: false);
        EnableBlimps = ini.GetBool("NicheVehicles", "EnableBlimps", true);
        CarHotasAirControl = ini.GetBool("NicheVehicles", "CarHotasAirControl", true);
        CarHotasAuxPitch = ini.GetBool("NicheVehicles", "CarHotasAuxPitch", false);
        BikeHotasLean = ini.GetBool("NicheVehicles", "BikeHotasLean", true);
        BicycleHotasLean = ini.GetBool("NicheVehicles", "BicycleHotasLean", true);
        BoatHotasTrim = ini.GetBool("NicheVehicles", "BoatHotasTrim", true);
        BoatHotasThrottle = ini.GetBool("NicheVehicles", "BoatHotasThrottle", false);
    }

    private static string NormalizeNicheMode(string raw, string def, bool allowAuto)
    {
        string s = (raw ?? "").Trim().ToLowerInvariant();
        if (s is "hotas" or "alwayshotas" or "1") return "HOTAS";
        if (s is "wheel" or "alwayswheel" or "2") return "Wheel";
        if (allowAuto && s is "hybrid" or "simultaneous" or "both" or "3") return "Hybrid";
        if (allowAuto && s is "autohandoff" or "auto" or "handoff" or "0") return "AutoHandoff";
        return def;
    }

    public void Save(string? path = null)
    {
        SyncToDocument();
        Document.Save(path);
    }

    public void WritePreviewCopy(string path)
    {
        SyncToDocument();
        Document.WriteCopy(path);
    }

    private void SyncToDocument()
    {
        var ini = Document;

        ini.SetBool("General", "Enabled", Enabled);
        ini.SetBool("General", "DebugLogInputs", DebugLogInputs);
        ini.SetBool("General", "ShowReloadNotification", ShowReloadNotification);
        ini.SetBool("General", "RequirePilotSeat", RequirePilotSeat);
        ini.SetBool("General", "AlwaysInjectAxes", AlwaysInjectAxes);
        ini.SetBool("General", "FireOnlyIfVehicleArmed", FireOnlyIfVehicleArmed);
        ini.SetBool("General", "VrMode", VrMode);
        ini.SetBool("General", "VtolHoverUsesHeliCollective", VtolHoverUsesHeliCollective);
        ini.SetBool("General", "VtolHoverUsesHeliAxes", VtolHoverUsesHeliAxes);
        ini.SetFloat("General", "VtolNozzleThreshold", VtolNozzleThreshold);
        ini.SetInt("General", "DevicePollIntervalMs", DevicePollIntervalMs);
        ini.SetInt("General", "DeviceRescanSeconds", DeviceRescanSeconds);

        ini.SetString("Devices", "HotasNameSubstring", HotasNameSubstring);
        ini.SetString("Devices", "HotasGuid", HotasGuid);
        ini.SetString("Devices", "ThrottleNameSubstring", ThrottleNameSubstring);
        ini.SetString("Devices", "ThrottleGuid", ThrottleGuid);
        ini.SetInt("Devices", "ThrottlePovIndex", ThrottlePovIndex);
        ini.SetString("Devices", "PedalsNameSubstring", G920NameSubstring);
        ini.SetString("Devices", "G920NameSubstring", G920NameSubstring);
        ini.SetString("Devices", "PedalsGuid", PedalsGuid);
        ini.SetInt("Devices", "HotasPovIndex", HotasPovIndex);

        ini.SetString("Pitch", "Axis", PitchAxis);
        ini.SetString("Roll", "Axis", StickXAxis);
        ini.SetString("Yaw", "TwistAxis", TwistAxis);
        ini.SetString("Yaw", "RockerAxis", RockerAxis);
        ini.SetString("Yaw", "ClutchAxis", ClutchAxis);
        ini.SetBool("Yaw", "ClutchInvert", ClutchInvert);
        ini.SetString("Yaw", "GasAxis", GasAxis);
        ini.SetBool("Yaw", "GasInvert", GasInvert);
        ini.SetString("Yaw", "PedalsMode", PedalsMode);
        ini.SetString("Yaw", "RudderAxis", RudderAxis);
        ini.SetBool("Yaw", "RudderInvert", RudderInvert);
        ini.SetFloat("Yaw", "RudderDeadzone", RudderDeadzone);
        ini.SetFloat("Yaw", "RudderCurve", RudderCurve);
        ini.SetFloat("Yaw", "RudderSensitivity", RudderSensitivity);
        ini.SetFloat("Yaw", "RudderMaxOutput", RudderMaxOutput);

        ini.SetBool("Yaw", "EnableStickTwist", Plane.TwistTarget != "None" || Heli.TwistTarget != "None");
        ini.SetBool("Yaw", "EnableThrottleRocker", Plane.RockerTarget != "None" || Heli.RockerTarget != "None");
        ini.SetBool("Yaw", "EnableG920Pedals", Plane.EnableG920Pedals || Heli.EnableG920Pedals);
        ini.SetString("Yaw", "G920PedalsTarget", Plane.EnableG920Pedals ? Plane.PedalsTarget : Heli.PedalsTarget);

        Plane.Save(ini);
        Heli.Save(ini);

        ini.SetString("Throttle", "ThrottleAxis", ThrottleAxis);
        ini.SetBool("Throttle", "ThrottleInvert", ThrottleInvert);
        ini.SetFloat("Throttle", "ThrottleDeadzone", ThrottleDeadzone, "0.##");
        ini.SetFloat("Throttle", "ThrottleCurve", ThrottleCurve);
        ini.SetFloat("Throttle", "ThrottleSensitivity", ThrottleSensitivity);

        ini.SetFloat("Throttle", "PlaneIdleThreshold", PlaneIdleThreshold);
        ini.SetFloat("Throttle", "PlaneIdleBand", PlaneIdleBand);
        ini.SetFloat("Throttle", "PlaneThrustCurve", PlaneThrustCurve);
        ini.SetBool("Throttle", "PlaneAirbrakeEnabled", PlaneAirbrakeEnabled);
        ini.SetFloat("Throttle", "PlaneAirbrakeCurve", PlaneAirbrakeCurve);
        ini.SetFloat("Throttle", "PlaneAirbrakeMax", PlaneAirbrakeMax);

        ini.SetFloat("Throttle", "HeliHoverCenter", HeliHoverCenter);
        ini.SetFloat("Throttle", "HeliHoverDeadzone", HeliHoverDeadzone);
        ini.SetFloat("Throttle", "HeliCollectiveCurve", HeliCollectiveCurve);

        foreach (var act in Actions)
        {
            ini.SetString("Buttons", act.ActionKey, string.IsNullOrWhiteSpace(act.ButtonsText) ? "-1" : act.ButtonsText.Trim());
            if (!act.IsHotkeyOnly && (!string.IsNullOrWhiteSpace(act.ControlsText) || ini.Has("ActionControls", act.ActionKey)))
                ini.SetString("ActionControls", act.ActionKey, act.ControlsText.Trim());
        }
        foreach (var pa in PauseActions)
        {
            ini.SetString("PauseMenuButtons", pa.ActionKey, string.IsNullOrWhiteSpace(pa.ButtonsText) ? "-1" : pa.ButtonsText.Trim());
        }
        ini.SetBool("PauseMenuButtons", "PauseUseStickAndHat", PauseUseStickAndHat);

        foreach (var h in HatBindings)
        {
            ini.SetString("Hat", h.HatKey, string.IsNullOrWhiteSpace(h.ActionName) ? "-1" : h.ActionName.Trim());
        }
        ini.SetBool("Hat", "HatDiagonalsTriggerCardinals", HatDiagonalsTriggerCardinals);

        ini.SetFloat("Timing", "ExitHoldSeconds", ExitHoldSeconds, "0.00");
        ini.SetFloat("Timing", "ExitPulseSeconds", ExitPulseSeconds, "0.00");
        ini.SetBool("Timing", "ShowExitTimerHud", ShowExitTimerHud);

        ini.SetString("Hotkeys", "RecenterMethod", RecenterMethod);
        ini.SetString("Hotkeys", "RecenterVirtualKey", RecenterVirtualKey.Trim());
        ini.SetString("Hotkeys", "RecenterModifierKey", RecenterModifierKey.Trim());
        ini.SetString("Hotkeys", "RecenterModifierKey2", RecenterModifierKey2.Trim());
        ini.SetBool("Hotkeys", "RecenterWorksOutsideAircraft", RecenterWorksOutsideAircraft);

        ini.SetString("NicheVehicles", "FlyingCarMode", FlyingCarMode);
        ini.SetString("NicheVehicles", "FlyingBikeMode", FlyingBikeMode);
        ini.SetString("NicheVehicles", "SubmarineMode", SubmarineMode);
        ini.SetString("NicheVehicles", "SubmersibleCarMode", SubmersibleCarMode);
        ini.SetString("NicheVehicles", "BoatMode", BoatMode);
        ini.SetBool("NicheVehicles", "EnableBlimps", EnableBlimps);
        ini.SetBool("NicheVehicles", "CarHotasAirControl", CarHotasAirControl);
        ini.SetBool("NicheVehicles", "CarHotasAuxPitch", CarHotasAuxPitch);
        ini.SetBool("NicheVehicles", "BikeHotasLean", BikeHotasLean);
        ini.SetBool("NicheVehicles", "BicycleHotasLean", BicycleHotasLean);
        ini.SetBool("NicheVehicles", "BoatHotasTrim", BoatHotasTrim);
        ini.SetBool("NicheVehicles", "BoatHotasThrottle", BoatHotasThrottle);
    }

    public void ClearAllBindingsForNewHotas()
    {
        foreach (var act in Actions) act.ButtonsText = "-1";
        foreach (var pa in PauseActions) pa.ButtonsText = "-1";
        foreach (var h in HatBindings) h.ActionName = "-1";
    }

    public void ResetToDefaultHotasBindings()
    {
        HotasNameSubstring = "T.Flight";
        HotasGuid = "";
        ThrottleNameSubstring = "";
        ThrottleGuid = "";
        G920NameSubstring = "G920";
        PedalsGuid = "";
        PedalsMode = "Differential";
        Plane.PedalsMode = "Differential";
        Heli.PedalsMode = "Differential";
        foreach (var act in Actions)
        {
            act.ButtonsText = act.DefaultButtons;
            act.ControlsText = act.DefaultControls;
        }
        foreach (var pa in PauseActions) pa.ButtonsText = pa.DefaultButtons;
        foreach (var h in HatBindings) h.ActionName = h.DefaultAction;
    }
}
