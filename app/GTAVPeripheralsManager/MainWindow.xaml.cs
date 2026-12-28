// ============================================================================
// MainWindow.xaml.cs
// Main WPF window lifecycle, configuration load/save/presets, sidebar
// navigation, Universal FFB Hardware Wizard, First-Time Setup auto-popup,
// interactive input capture, Guided Setup Wizard, and HUD preview.
// Split into partial classes: MainWindow.Devices.cs and MainWindow.Deploy.cs.
// ============================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;
using GTAVPeripheralsManager.Services;
using Microsoft.Win32;

namespace GTAVPeripheralsManager;

public partial class MainWindow : Window
{
    public PeripheralsConfig Peripherals { get; private set; } = new();
    public WheelConfig Wheel { get; } = new();
    public AppSettings Settings { get; private set; } = new();

    private readonly DeployService _deploy = new();
    private readonly CaptureService _capture = new();
    private readonly DispatcherTimer _timer = new();
    private readonly VehicleVisualizerState _vizState = new();
    private readonly string _previewIniPath = Path.Combine(Path.GetTempPath(), $"GTAV_Peripherals_preview_{Environment.ProcessId}.ini");

    private readonly List<(PDI_DeviceInfo Info, PDI_DeviceState State)> _devices = new();
    private readonly List<DeviceCardRefs> _allDeviceCards = new();
    private readonly Dictionary<int, PDI_DeviceState> _prevStates = new();
    private readonly Dictionary<int, float[]> _lastAxisEvents = new();
    private readonly VehicleTabControl[] _vehicleTabs;

    private string _deviceSignature = "";
    private bool _previewDirty = true;
    private int _previewTickCounter;
    private bool _isBuilding;
    private bool _isDirty;
    private bool _suppressDirty;
    private bool _suppressFfbComboSync;
    private bool _hadExistingIniOnLoad;

    private sealed class ConnectedDeviceOption
    {
        public int Index { get; init; }
        public PDI_DeviceInfo Info { get; init; }
        public override string ToString() =>
            Info.HasFfb != 0
                ? $"[{Index}] {Info.ProductName}  [FFB · {DescribeFfbAxes(Info.FfbAxisMask)}]"
                : $"[{Index}] {Info.ProductName}";
    }

    private sealed class DeviceCardRefs
    {
        public int DeviceIndex;
        public PDI_DeviceInfo Info;
        public ProgressBar?[] AxisBars = new ProgressBar?[8];
        public TextBlock?[] AxisLabels = new TextBlock?[8];
        public TextBlock? PovText;
        public Border[] ButtonPills = Array.Empty<Border>();
        public TextBlock[] ButtonLabels = Array.Empty<TextBlock>();
    }

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ThemeService.ApplyWindowTitleBarTheme(this);
        ThemeService.ThemeChanged += _ =>
        {
            RebuildAllDeviceHosts();
            UpdateHeaderBadges();
            RefreshPauseConflictBadge();
        };

        DataContext = this;

        WheelPresetsItemsControl.ItemsSource = HardwarePresetCatalog.WheelPresets.Where(p => p.Id != "wheel_keep").ToList();
        HotasPresetsItemsControl.ItemsSource = HardwarePresetCatalog.HotasPresets.Where(p => p.Id != "hotas_keep").ToList();

        _vehicleTabs = new[]
        {
            CarTab, MotoTab, BicycleTab, PlaneTab, HeliTab, FlyHybridTab, BoatTab, SubmarineTab
        };
        foreach (var vt in _vehicleTabs)
        {
            vt.AxisCaptureRequested += OnVehicleAxisCaptureRequested;
            vt.ActionCaptureRequested += OnVehicleActionCaptureRequested;
            vt.CopyButtonsRequested += OnVehicleCopyButtonsRequested;
            vt.ClearVehicleRequested += OnVehicleClearRequested;
            vt.GuidedSetupRequested += OnVehicleGuidedSetupRequested;
        }
        VehicleReference.OpenVehicleTabRequested += NavigateToVehicleTab;
        VehicleReference.StatusMessage += SetStatus;

        AssignSlotIndexCombo.ItemsSource = Enumerable.Range(0, 16).Select(i => $"D{i}").ToList();
        AssignSlotIndexCombo.SelectedIndex = 0;

        ProjectRootText.Text = _deploy.IsStandaloneMode
            ? $"Standalone Setup Mode  |  Configs: {_deploy.ActiveConfigDir}"
            : $"Workspace: {_deploy.ProjectRoot}";
        ModeBannerText.Text = _deploy.IsStandaloneMode
            ? "Mode: Standalone Single-File Setup (GTAV_Peripherals.asi + OpenXR HUD Layer + Assets Embedded)"
            : "Mode: Workspace Development (Rebuilds & Single-File EXE Publisher Enabled)";
        ConfigPathText.Text = $"INI Config Folder: {_deploy.ActiveConfigDir}";

        if (_deploy.IsStandaloneMode)
        {
            BuildHotasBtn.Visibility = Visibility.Collapsed;
            BuildGearsBtn.Visibility = Visibility.Collapsed;
            BuildOpenXrBtn.Visibility = Visibility.Collapsed;
            BuildStandaloneBtn.Visibility = Visibility.Collapsed;
        }

        LoadAllConfigs();

        _suppressDirty = true;
        DirectInputBridge.PDI_Init();
        RefreshDevicesSnapshot();
        UpdateHeaderBadges();

        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.Tick += PollTimer_Tick;
        _timer.Start();

        // Wait for initial WPF binding/layout pass to finish before enabling dirty tracking & checking First-Time Setup
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            ClearDirty();
            _suppressDirty = false;
            CheckAutoFirstTimeSetupOnStartup();
        }));
    }

    private void CheckAutoFirstTimeSetupOnStartup()
    {
        string hwSig = BuildConnectedHardwareSignature();
        if (!Settings.FirstRunCompleted)
        {
            OpenFirstTimeSetupDialog(
                badge: _hadExistingIniOnLoad ? "UPGRADE CHECK" : "WELCOME",
                title: "First-Time Setup?",
                subtitle: _hadExistingIniOnLoad
                    ? "Existing configuration found. Choose Keep Current to preserve your bindings, or select a rig layout and starter preset."
                    : "Choose your controller rig and optional starter presets, then jump into the Guided Setup or Universal FFB Wizard.",
                defaultToDetected: !_hadExistingIniOnLoad);
        }
        else if (!string.IsNullOrEmpty(hwSig) &&
                 !string.Equals(hwSig, Settings.LastDeviceSignature, StringComparison.OrdinalIgnoreCase))
        {
            OpenFirstTimeSetupDialog(
                badge: "HARDWARE CHANGED",
                title: "New Controller Configuration Detected",
                subtitle: "Your connected DirectInput controllers changed since your last session. Apply a starter preset or click Skip to keep your existing bindings.",
                defaultToDetected: false);
        }
    }

    private void OpenFirstTimeSetup_Click(object sender, RoutedEventArgs e)
    {
        OpenFirstTimeSetupDialog(
            badge: "QUICK RIG SETUP",
            title: "First-Time & Hardware Setup",
            subtitle: "Select your controller rig layout and optional starter presets, then launch Guided Setup or test your wheel's Force Feedback.",
            defaultToDetected: false);
    }

    private void OpenFirstTimeSetupDialog(string badge, string title, string subtitle, bool defaultToDetected)
    {
        var connected = GetConnectedDeviceTuples();
        var dlg = new FirstTimeSetupWindow(badge, title, subtitle, connected, defaultToDetected)
        {
            Owner = this
        };
        bool? ok = dlg.ShowDialog();

        // Persist first-run completion & current hardware signature so we don't nag again until devices change or reset
        _suppressDirty = true;
        try
        {
            Settings.FirstRunCompleted = true;
            Settings.LastDeviceSignature = BuildConnectedHardwareSignature();
            Settings.Save(_deploy.AppSettingsPath);
        }
        catch
        {
            // Ignore write errors in read-only dirs
        }
        finally
        {
            _suppressDirty = false;
        }

        if (ok != true || dlg.Outcome == FirstTimeSetupOutcome.Skipped)
            return;

        HardwarePresetCatalog.ApplyRigMode(Peripherals, dlg.SelectedRigMode);
        bool appliedWheel = dlg.SelectedRigMode != RigSetupMode.HotasOnly &&
                            HardwarePresetCatalog.ApplyWheelPreset(Peripherals, dlg.SelectedWheelPresetId, connected);
        bool appliedHotas = dlg.SelectedRigMode != RigSetupMode.WheelOnly &&
                            HardwarePresetCatalog.ApplyHotasPreset(Peripherals, dlg.SelectedHotasPresetId, connected);

        if (appliedWheel)
            AutoSelectDetectedFfbAxisIfConnected();

        SyncWheelFfbDeviceToLegacyWheelIni();
        UpdateDeviceSlotStatuses();
        RebuildAllDeviceHosts();
        UpdateHeaderBadges();
        VehicleReference.RefreshBindings();
        _previewDirty = true;
        SaveAllConfigs();

        SetStatus($"Applied rig mode ({dlg.SelectedRigMode})" +
                  $"{(appliedWheel ? $" + Wheel preset ({dlg.SelectedWheelPresetId})" : "")}" +
                  $"{(appliedHotas ? $" + HOTAS preset ({dlg.SelectedHotasPresetId})" : "")}.");

        if (dlg.Outcome == FirstTimeSetupOutcome.LaunchFfbWizard)
        {
            MainTabs.SelectedIndex = 0;
            if (NavSetupRadio != null) NavSetupRadio.IsChecked = true;
            SetupSubTabs.SelectedItem = FfbWizardSubTab;
        }
        else if (dlg.Outcome == FirstTimeSetupOutcome.LaunchGuidedSetup)
        {
            VehicleKind startKind = dlg.SelectedRigMode == RigSetupMode.HotasOnly ? VehicleKind.Plane : VehicleKind.Car;
            NavigateToVehicleTab(startKind);
            OpenGuidedWizard(Peripherals.GetVehicle(startKind));
        }
    }

    // ------------------------------------------------------------------------
    // Starter Presets Sub-Tab Handlers
    // ------------------------------------------------------------------------
    private void QuickRigMode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string tag) return;
        var mode = tag switch
        {
            "WheelOnly" => RigSetupMode.WheelOnly,
            "HotasOnly" => RigSetupMode.HotasOnly,
            _ => RigSetupMode.WheelAndHotas
        };
        HardwarePresetCatalog.ApplyRigMode(Peripherals, mode);
        MarkDirty();
        SetStatus($"Applied rig category mode: {b.Content}.");
    }

    private void ApplyWheelPresetCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string presetId) return;
        var connected = GetConnectedDeviceTuples();
        if (HardwarePresetCatalog.ApplyWheelPreset(Peripherals, presetId, connected))
        {
            AutoSelectDetectedFfbAxisIfConnected();
            SyncWheelFfbDeviceToLegacyWheelIni();
            UpdateDeviceSlotStatuses();
            RebuildAllDeviceHosts();
            UpdateHeaderBadges();
            VehicleReference.RefreshBindings();
            _previewDirty = true;
            MarkDirty();
            var info = HardwarePresetCatalog.WheelPresets.FirstOrDefault(p => p.Id == presetId);
            SetStatus($"Applied Steering Wheel preset: {info?.Title ?? presetId} -> Slot D1.");
        }
    }

    private void ApplyHotasPresetCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string presetId) return;
        var connected = GetConnectedDeviceTuples();
        if (HardwarePresetCatalog.ApplyHotasPreset(Peripherals, presetId, connected))
        {
            UpdateDeviceSlotStatuses();
            RebuildAllDeviceHosts();
            UpdateHeaderBadges();
            VehicleReference.RefreshBindings();
            _previewDirty = true;
            MarkDirty();
            var info = HardwarePresetCatalog.HotasPresets.FirstOrDefault(p => p.Id == presetId);
            SetStatus($"Applied Flight / HOTAS preset: {info?.Title ?? presetId} -> Slot D0.");
        }
    }

    // ------------------------------------------------------------------------
    // Universal FFB Hardware Wizard Handlers
    // ------------------------------------------------------------------------
    private void FfbDeviceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFfbComboSync) return;
        if (FfbDeviceCombo.SelectedItem is not ConnectedDeviceOption opt) return;

        Peripherals.FfbDeviceName = opt.Info.ProductName;
        Peripherals.FfbDeviceGuid = opt.Info.GuidStr;
        if (opt.Info.FfbAxisMask != 0)
        {
            string detectedAxis = FirstFfbAxisName(opt.Info.FfbAxisMask);
            if (!string.IsNullOrEmpty(detectedAxis))
                Peripherals.FfbAxis = detectedAxis;
        }
        UpdateFfbCapabilityStatus(opt);
        SyncWheelFfbDeviceToLegacyWheelIni();
    }

    private void AutoDetectFfbHardware_Click(object sender, RoutedEventArgs e)
    {
        DirectInputBridge.PDI_Rescan();
        RefreshDevicesSnapshot();

        var ffbHit = _devices
            .Select((d, idx) => (Idx: idx, d.Info))
            .FirstOrDefault(x => x.Info.Connected != 0 && x.Info.HasFfb != 0);

        if (!string.IsNullOrWhiteSpace(ffbHit.Info.ProductName))
        {
            Peripherals.FfbDeviceName = ffbHit.Info.ProductName;
            Peripherals.FfbDeviceGuid = ffbHit.Info.GuidStr;
            Peripherals.Devices[1].Name = SuggestSubstring(ffbHit.Info.ProductName);
            Peripherals.Devices[1].Guid = ffbHit.Info.GuidStr;

            string axis = FirstFfbAxisName(ffbHit.Info.FfbAxisMask);
            if (!string.IsNullOrEmpty(axis))
                Peripherals.FfbAxis = axis;

            Wheel.FfbEnable = true;
            SyncWheelFfbDeviceToLegacyWheelIni();
            UpdateDeviceSlotStatuses();
            RebuildAllDeviceHosts();
            UpdateHeaderBadges();
            MarkDirty();

            string msg = $"Detected FFB wheel [{ffbHit.Info.ProductName}] on actuator axis {Peripherals.FfbAxis} and assigned to Slot D1.";
            if (FfbPulseResultText != null) FfbPulseResultText.Text = msg;
            SetStatus(msg);
        }
        else
        {
            string msg = "No DirectInput controller with hardware Force Feedback was reported by Windows. Check USB power & manufacturer driver.";
            if (FfbPulseResultText != null) FfbPulseResultText.Text = msg;
            SetStatus(msg);
        }
    }

    private void AutoSelectDetectedFfbAxisIfConnected()
    {
        int d1Raw = ResolveDeviceSlotRawIndex(1);
        if (d1Raw >= 0 && _devices[d1Raw].Info.HasFfb != 0)
        {
            var info = _devices[d1Raw].Info;
            Peripherals.FfbDeviceName = SuggestSubstring(info.ProductName);
            Peripherals.FfbDeviceGuid = info.GuidStr;
            string axis = FirstFfbAxisName(info.FfbAxisMask);
            if (!string.IsNullOrEmpty(axis))
                Peripherals.FfbAxis = axis;
        }
    }

    private static string FirstFfbAxisName(int ffbAxisMask)
    {
        for (int a = 0; a < Math.Min(6, DirectInputBridge.GearsAxisNames.Length); a++)
        {
            if ((ffbAxisMask & (1 << a)) != 0)
                return DirectInputBridge.GearsAxisNames[a];
        }
        return "lX";
    }

    private void SendTestFfbPulse_Click(object sender, RoutedEventArgs e)
    {
        if (FfbDeviceCombo.SelectedItem is not ConnectedDeviceOption opt)
        {
            if (FfbPulseResultText != null)
                FfbPulseResultText.Text = "Connect a Force Feedback steering wheel first, then click Rescan.";
            return;
        }

        int axisIdx = DirectInputBridge.AxisNameToIndex(Peripherals.FfbAxis);
        if (axisIdx < 0 || axisIdx > 5) axisIdx = 0;

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int rc = DirectInputBridge.PDI_TestFfbPulse(hwnd, opt.Index, axisIdx, Peripherals.FfbInvert ? 1 : 0);
        if (rc != 0)
        {
            string msg = $"Sent Left -> Right test pulse to [{opt.Info.ProductName}] on axis {Peripherals.FfbAxis}{(Peripherals.FfbInvert ? " (Inverted)" : "")}.";
            if (FfbPulseResultText != null) FfbPulseResultText.Text = msg;
            SetStatus(msg);
        }
        else
        {
            string msg = $"Could not start FFB pulse on [{opt.Info.ProductName}]. Ensure the wheel has AC power and supports DirectInput Constant Force.";
            if (FfbPulseResultText != null) FfbPulseResultText.Text = msg;
            SetStatus(msg);
        }
    }

    private void SyncWheelFfbDeviceToLegacyWheelIni()
    {
        Wheel.SteerAxis.SteerAngleMax = Peripherals.HardwareWheelLockDegrees;
        Wheel.SteerAxis.SteerAngleCar = Peripherals.Vehicles[VehicleKind.Car].SteerLockDegrees;
        Wheel.SteerAxis.SteerAngleBike = Peripherals.Vehicles[VehicleKind.Motorcycle].SteerLockDegrees;
        Wheel.SteerAxis.SteerAngleBoat = Peripherals.Vehicles[VehicleKind.Boat].SteerLockDegrees;
        Wheel.SteerAxis.FfbAxis = string.IsNullOrWhiteSpace(Peripherals.FfbAxis) ? "lX" : Peripherals.FfbAxis;

        string guid = Peripherals.FfbDeviceGuid;
        string name = Peripherals.FfbDeviceName;
        if (string.IsNullOrWhiteSpace(guid))
        {
            int d1Raw = ResolveDeviceSlotRawIndex(1);
            if (d1Raw >= 0)
            {
                guid = _devices[d1Raw].Info.GuidStr;
                name = _devices[d1Raw].Info.ProductName;
            }
            else if (!string.IsNullOrWhiteSpace(Peripherals.Devices[1].Guid))
            {
                guid = Peripherals.Devices[1].Guid;
                name = Peripherals.Devices[1].Name;
            }
        }

        if (!string.IsNullOrWhiteSpace(guid))
        {
            if (Wheel.RegisteredDevices.Count == 0)
            {
                Wheel.RegisteredDevices.Add(new WheelDeviceEntry { Index = 0, Name = name, Guid = guid });
            }
            else
            {
                Wheel.RegisteredDevices[0].Index = 0;
                Wheel.RegisteredDevices[0].Name = string.IsNullOrWhiteSpace(name) ? Wheel.RegisteredDevices[0].Name : name;
                Wheel.RegisteredDevices[0].Guid = guid;
            }
            Wheel.SteerAxis.DeviceIndex = 0;
        }
    }

    // ------------------------------------------------------------------------
    // Config Load / Save / Dirty Tracking
    // ------------------------------------------------------------------------
    private void LoadAllConfigs()
    {
        _suppressDirty = true;
        try
        {
            _hadExistingIniOnLoad = File.Exists(_deploy.PeripheralsIniPath);
            Settings = AppSettings.Load(_deploy.AppSettingsPath);
            Peripherals = PeripheralsConfig.LoadOrDefault(_deploy.PeripheralsIniPath);
            Peripherals.VrMode = !Settings.PlayMode.Contains("Flat", StringComparison.OrdinalIgnoreCase);
            Wheel.Load(_deploy.ManualTransmissionConfigDir);

            BindAllVehicleTabs();
            VehicleReference.BindConfig(Peripherals);
            SubscribeChanges();
            _previewDirty = true;
            RefreshManifest();
            OnPropertyChangedBindingRefresh();
            RefreshPauseConflictBadge();
            ClearDirty();
        }
        finally
        {
            _suppressDirty = false;
        }
    }

    private void BindAllVehicleTabs()
    {
        foreach (var vt in _vehicleTabs)
            vt.BindProfile(Peripherals.GetVehicle(vt.VehicleKind));
    }

    private void OnPropertyChangedBindingRefresh()
    {
        DataContext = null;
        DataContext = this;
        BindAllVehicleTabs();
    }

    private void SubscribeChanges()
    {
        Peripherals.ConfigChanged -= OnPeripheralsChanged;
        Peripherals.ConfigChanged += OnPeripheralsChanged;

        void OnWheelProp(object? s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is "IsLiveActive" or "LiveStateText" or "LiveRaw" or "LiveCalibrated" or "LiveProgress"
                or nameof(AppSettings.FirstRunCompleted) or nameof(AppSettings.LastDeviceSignature))
                return;
            _previewDirty = true;
            if (!_suppressDirty) MarkDirty();
        }

        void Hook(INotifyPropertyChanged? obj)
        {
            if (obj == null) return;
            obj.PropertyChanged -= OnWheelProp;
            obj.PropertyChanged += OnWheelProp;
        }

        Hook(Wheel);
        Hook(Settings);
        foreach (var ax in Wheel.AllAxes) Hook(ax);
        foreach (var cc in Wheel.CustomControlBindings) Hook(cc);
        foreach (var tk in Wheel.ToKeyboardBindings) Hook(tk);
        foreach (var kb in Wheel.KeyboardBindings) Hook(kb);
        foreach (var cb in Wheel.ControllerBindings) Hook(cb);
        foreach (var vf in Wheel.VehicleFfbSettings) Hook(vf);
    }

    private void OnPeripheralsChanged()
    {
        _previewDirty = true;
        RefreshPauseConflictBadge();
        VehicleReference.RefreshBindings();
        if (!_suppressDirty) MarkDirty();
    }

    private void RefreshPauseConflictBadge()
    {
        if (PauseConflictBadge == null || PauseConflictText == null) return;
        bool warn = Peripherals.PauseConflictCount > 0;
        PauseConflictBadge.Background = ThemeService.GetBrush(warn ? "TintYellowBg" : "TintGreenBg", Colors.Transparent);
        PauseConflictBadge.BorderBrush = ThemeService.GetBrush(warn ? "AccentYellow" : "AccentGreen", Colors.Green);
        PauseConflictText.Foreground = ThemeService.GetBrush(warn ? "TintYellowFg" : "AccentGreen", Colors.Green);
        PauseConflictText.Text = warn
            ? $"⚠ {Peripherals.PauseConflictCount} pause conflict{(Peripherals.PauseConflictCount == 1 ? "" : "s")}"
            : "✓ No pause menu conflicts";
    }

    private void MarkDirty()
    {
        _isDirty = true;
        if (UnsavedBadge != null) UnsavedBadge.Visibility = Visibility.Visible;
    }

    private void ClearDirty()
    {
        _isDirty = false;
        if (UnsavedBadge != null) UnsavedBadge.Visibility = Visibility.Collapsed;
    }

    private void RefreshManifest() => ManifestGrid.ItemsSource = _deploy.BuildManifest();

    private int FindAssignedSlotForRawDevice(int rawIdx)
    {
        for (int s = 0; s < Peripherals.Devices.Count; s++)
            if (ResolveDeviceSlotRawIndex(s) == rawIdx) return s;
        return -1;
    }

    private int FindOrAssignSlotForDevice(string guid, string name)
    {
        for (int s = 0; s < Peripherals.Devices.Count; s++)
        {
            var d = Peripherals.Devices[s];
            if (!string.IsNullOrWhiteSpace(guid) && string.Equals(d.Guid, guid, StringComparison.OrdinalIgnoreCase))
                return s;
        }
        for (int s = 0; s < Peripherals.Devices.Count; s++)
        {
            var d = Peripherals.Devices[s];
            if (!string.IsNullOrWhiteSpace(d.Name) && name.Contains(d.Name, StringComparison.OrdinalIgnoreCase))
                return s;
        }
        for (int s = 0; s < Peripherals.Devices.Count; s++)
        {
            var d = Peripherals.Devices[s];
            if (string.IsNullOrWhiteSpace(d.Name) && string.IsNullOrWhiteSpace(d.Guid))
            {
                d.Name = SuggestSubstring(name);
                d.Guid = guid;
                return s;
            }
        }
        return 0;
    }

    private static string SuggestSubstring(string full)
    {
        if (full.Contains("T.Flight", StringComparison.OrdinalIgnoreCase)) return "T.Flight";
        if (full.Contains("Driving Force GT", StringComparison.OrdinalIgnoreCase)) return "Driving Force GT";
        if (full.Contains("G920", StringComparison.OrdinalIgnoreCase)) return "G920";
        if (full.Contains("G29", StringComparison.OrdinalIgnoreCase)) return "G29";
        if (full.Contains("G923", StringComparison.OrdinalIgnoreCase)) return "G923";
        return full.Length <= 24 ? full : full[..24];
    }

    private string FormatCaptureAsFreeformToken(CaptureResult res)
    {
        int slotA = FindOrAssignSlotForDevice(res.DeviceGuid, res.DeviceName);
        string tokA = res.IsPov
            ? DirectInputBridge.FormatFreeformPovToken(slotA, res.PovIndex, res.PovDir)
            : DirectInputBridge.FormatFreeformButtonToken(slotA, res.Button1);

        if (res.Kind == CaptureKind.ButtonChord)
        {
            string tokB = res.SecondIsPov
                ? DirectInputBridge.FormatFreeformPovToken(slotA, res.SecondPovIndex, res.SecondPovDir)
                : DirectInputBridge.FormatFreeformButtonToken(slotA, res.SecondButton1);
            return $"{tokA}+{tokB}";
        }
        return tokA;
    }

    private void OnVehicleAxisCaptureRequested(AxisBindingRow row)
    {
        _capture.BeginAxis($"Move axis for [{row.DisplayName}] on ANY controller", _devices, res =>
        {
            int slot = FindOrAssignSlotForDevice(res.DeviceGuid, res.DeviceName);
            row.DeviceSlot = slot;
            row.AxisName = res.HotasAxisName;
            UpdateHeaderBadges();
            SetStatus($"Bound {row.DisplayName} -> D{slot}:{res.HotasAxisName} ({res.DeviceName})");
        }, SetStatus);
    }

    private void OnVehicleActionCaptureRequested(ActionBindingRow row, bool isChord, bool append)
    {
        if (isChord)
        {
            _capture.BeginButtonChord($"Hold 2 inputs together for [{row.DisplayName}]", _devices, res =>
            {
                string tok = FormatCaptureAsFreeformToken(res);
                row.ChordText = append ? PeripheralsConfig.AppendChordToken(row.ChordText, tok) : tok;
                UpdateHeaderBadges();
                SetStatus($"Bound {row.DisplayName} -> {row.ChordText}");
            }, SetStatus, allowPov: true);
        }
        else
        {
            string verb = append ? "to ADD to" : "for";
            _capture.BeginButtonOrPov($"Press ANY button or POV hat {verb} [{row.DisplayName}]", _devices, res =>
            {
                string tok = FormatCaptureAsFreeformToken(res);
                row.ChordText = append ? PeripheralsConfig.AppendChordToken(row.ChordText, tok) : tok;
                UpdateHeaderBadges();
                SetStatus($"Bound {row.DisplayName} -> {row.ChordText}");
            }, SetStatus, allowPov: true);
        }
    }

    private void OnVehicleCopyButtonsRequested(VehicleKind src, VehicleKind dst, bool commonOnly)
    {
        if (src == dst)
        {
            SetStatus($"Source and destination are both {dst}.");
            return;
        }
        int n = Peripherals.CopyCommonButtonsFrom(src, dst, commonOnly);
        SetStatus($"Copied {n} {(commonOnly ? "common" : "shared")} button bindings from {src} -> {dst}.");
    }

    private void OnVehicleClearRequested(VehicleProfileModel prof)
    {
        if (MessageBox.Show($"Clear all axes and buttons for {prof.Kind}?", "Clear Vehicle Bindings",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        foreach (var ax in prof.Axes) ax.Clear();
        foreach (var ac in prof.Actions) ac.ChordText = "";
        SetStatus($"Cleared all bindings for {prof.Kind}.");
    }

    private void OnVehicleGuidedSetupRequested(VehicleProfileModel prof) => OpenGuidedWizard(prof);
    private void PauseGuidedSetup_Click(object sender, RoutedEventArgs e) => OpenGuidedWizard(null);

    private void OpenGuidedWizard(VehicleProfileModel? prof)
    {
        _timer.Stop();
        try
        {
            var wiz = new GuidedSetupWindow(
                prof,
                Peripherals,
                Wheel,
                FindOrAssignSlotForDevice,
                slotTag =>
                {
                    if (slotTag.StartsWith("D", StringComparison.OrdinalIgnoreCase) && int.TryParse(slotTag.AsSpan(1), out int s) && s >= 0 && s < 16)
                        return ResolveDeviceSlotRawIndex(s);
                    return -1;
                },
                () => SaveAllConfigs())
            {
                Owner = this
            };
            wiz.ShowDialog();
        }
        finally
        {
            _previewDirty = true;
            Peripherals.RecomputeConflicts();
            UpdateHeaderBadges();
            _timer.Start();
        }
    }

    private void HwWheelLockPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string s &&
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float deg))
        {
            Peripherals.HardwareWheelLockDegrees = deg;
            Wheel.SteerAxis.SteerAngleMax = deg;
        }
    }

    private void UpdateHudPreviewCanvas()
    {
        if (HudPreviewCanvas == null) return;
        HudPreviewCanvas.Children.Clear();

        double w = 248, h = 138;
        HudPreviewCanvas.Children.Add(new System.Windows.Shapes.Line
        {
            X1 = w * 0.5 - 6, Y1 = h * 0.5, X2 = w * 0.5 + 6, Y2 = h * 0.5,
            Stroke = new SolidColorBrush(Color.FromRgb(0x2C, 0x32, 0x3E)), StrokeThickness = 1
        });
        HudPreviewCanvas.Children.Add(new System.Windows.Shapes.Line
        {
            X1 = w * 0.5, Y1 = h * 0.5 - 6, X2 = w * 0.5, Y2 = h * 0.5 + 6,
            Stroke = new SolidColorBrush(Color.FromRgb(0x2C, 0x32, 0x3E)), StrokeThickness = 1
        });

        double sc = Math.Clamp(Peripherals.HudScale, 0.5f, 2.0f);
        double boxW = Math.Clamp(116 * sc, 64, 210);
        double boxH = Math.Clamp(28 * sc, 16, 48);
        double cy = Peripherals.HudVerticalPos * h;

        if (Peripherals.ShowFeatureNotifications)
        {
            double tw = Math.Clamp(108 * sc, 56, 195);
            double th = Math.Clamp(18 * sc, 12, 30);
            var toast = new Border
            {
                Width = tw, Height = th,
                Background = new SolidColorBrush(Color.FromRgb(0x15, 0x18, 0x1E)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xFB, 0xBC, 0x05)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Child = new TextBlock
                {
                    Text = $"HEADLIGHTS: HIGH ({Peripherals.FeatureNotifySeconds:0.0}s)",
                    FontSize = Math.Clamp(8 * sc, 6, 11),
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xFB, 0xBC, 0x05)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Canvas.SetLeft(toast, (w - tw) * 0.5);
            Canvas.SetTop(toast, Math.Max(4, cy - boxH * 0.5 - th - 4));
            HudPreviewCanvas.Children.Add(toast);
        }

        if (Peripherals.ShowExitTimerHud)
        {
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = $"HOLD EXIT ({Peripherals.ExitHoldSeconds:0.1}s) · Stay {Peripherals.ExitHudStaySeconds:0.1}s",
                FontSize = Math.Clamp(7.5 * sc, 5.5, 11),
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            var barBg = new Border
            {
                Height = 5,
                Background = new SolidColorBrush(Color.FromRgb(0x2C, 0x32, 0x3E)),
                Margin = new Thickness(6, 3, 6, 0),
                CornerRadius = new CornerRadius(2),
                Child = new Border
                {
                    Width = boxW * 0.58,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(Color.FromRgb(0x42, 0x85, 0xF4)),
                    CornerRadius = new CornerRadius(2)
                }
            };
            sp.Children.Add(barBg);

            var exitBox = new Border
            {
                Width = boxW, Height = boxH,
                Background = new SolidColorBrush(Color.FromArgb(230, 0x15, 0x18, 0x1E)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x42, 0x85, 0xF4)),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(5),
                Child = sp
            };
            Canvas.SetLeft(exitBox, (w - boxW) * 0.5);
            Canvas.SetTop(exitBox, Math.Clamp(cy - boxH * 0.5, 4, h - boxH - 4));
            HudPreviewCanvas.Children.Add(exitBox);
        }
    }

    // ------------------------------------------------------------------------
    // Pause Menu Capture & Device Slots Handlers
    // ------------------------------------------------------------------------
    private void PauseCapture_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is not PauseBindingRow row) return;
        _capture.BeginButtonOrPov($"Press ANY button or POV hat for Pause [{row.DisplayName}]", _devices, res =>
        {
            string tok = FormatCaptureAsFreeformToken(res);
            row.ChordText = tok;
            UpdateHeaderBadges();
            SetStatus($"Bound Pause {row.DisplayName} -> {tok}");
        }, SetStatus, allowPov: true);
    }

    private void PauseAdd_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is not PauseBindingRow row) return;
        _capture.BeginButtonOrPov($"Press ANY button or POV hat to ADD to Pause [{row.DisplayName}]", _devices, res =>
        {
            string tok = FormatCaptureAsFreeformToken(res);
            row.ChordText = PeripheralsConfig.AppendChordToken(row.ChordText, tok);
            UpdateHeaderBadges();
            SetStatus($"Bound Pause {row.DisplayName} -> {row.ChordText}");
        }, SetStatus, allowPov: true);
    }

    private void PauseChord_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is not PauseBindingRow row) return;
        _capture.BeginButtonChord($"Hold 2 inputs together for Pause [{row.DisplayName}]", _devices, res =>
        {
            string tok = FormatCaptureAsFreeformToken(res);
            row.ChordText = tok;
            UpdateHeaderBadges();
            SetStatus($"Bound Pause {row.DisplayName} -> {tok}");
        }, SetStatus, allowPov: true);
    }

    private void PauseClear_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is PauseBindingRow row) row.ChordText = "";
    }

    private void AssignDeviceSlot_Click(object sender, RoutedEventArgs e)
    {
        if (DeviceSlotConnectedCombo.SelectedItem is not ConnectedDeviceOption opt) return;
        int slotIdx = Math.Clamp(AssignSlotIndexCombo.SelectedIndex, 0, 15);
        var slot = Peripherals.Devices[slotIdx];
        slot.Name = SuggestSubstring(opt.Info.ProductName);
        slot.Guid = opt.Info.GuidStr;
        UpdateDeviceSlotStatuses();
        UpdateHeaderBadges();
        MarkDirty();
        SetStatus($"Assigned {slot.SlotTag} -> [{opt.Index}] {opt.Info.ProductName}");
    }

    private void ClearDeviceSlot_Click(object sender, RoutedEventArgs e)
    {
        int slotIdx = Math.Clamp(AssignSlotIndexCombo.SelectedIndex, 0, 15);
        Peripherals.Devices[slotIdx].Name = "";
        Peripherals.Devices[slotIdx].Guid = "";
        UpdateDeviceSlotStatuses();
        UpdateHeaderBadges();
        MarkDirty();
    }

    private void AutoAssignSlots_Click(object sender, RoutedEventArgs e)
    {
        foreach (var d in _devices)
            FindOrAssignSlotForDevice(d.Info.GuidStr, d.Info.ProductName);
        UpdateDeviceSlotStatuses();
        UpdateHeaderBadges();
        MarkDirty();
        SetStatus($"Auto-assigned {_devices.Count} connected device(s).");
    }

    private void ResetFreeformDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Reset all freeform axes, buttons, per-category Force Feedback, HUD timers, play mode, and device slots to default settings?",
                "Reset to Defaults", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        _suppressDirty = true;
        try
        {
            Peripherals.ResetToDefaults();
            Settings.PlayMode = AppSettings.PlayModeOptions[0];
            SyncWheelFfbDeviceToLegacyWheelIni();
        }
        finally
        {
            _suppressDirty = false;
        }
        UpdateDeviceSlotStatuses();
        RebuildAllDeviceHosts();
        UpdateHeaderBadges();
        UpdateHudPreviewCanvas();
        VehicleReference.RefreshBindings();
        _previewDirty = true;
        MarkDirty();
        SetStatus("Reset all settings to defaults.");

        // Automatically open First-Time Setup popup after resetting settings!
        OpenFirstTimeSetupDialog(
            badge: "SETTINGS RESET",
            title: "First-Time Setup?",
            subtitle: "Settings were reset to defaults. Pick your rig layout and starter presets below, or click Skip to keep standard defaults.",
            defaultToDetected: true);
    }

    private void TestHud_Click(object sender, RoutedEventArgs e)
    {
        int ok = DirectInputBridge.PDI_PublishTestHud(
            $"HOLD TO EXIT VEHICLE ({Peripherals.ExitHoldSeconds:0.1}s)",
            $"Stay: {Peripherals.ExitHudStaySeconds:0.1}s · Scale: {Peripherals.HudScale:0.0}x",
            "HEADLIGHTS",
            "HIGH BEAMS (TEST)",
            0xFBBC05u,
            0.68f,
            1,
            Peripherals.ExitHoldSeconds,
            Peripherals.HudVerticalPos,
            Peripherals.HudScale,
            Peripherals.UseOpenXrVrOverlay ? 1 : 0,
            1);

        SetStatus(ok != 0
            ? $"Published Center-Vision Test HUD to OpenXR shared buffer (Y={Peripherals.HudVerticalPos:0.00}, Stay={Peripherals.ExitHudStaySeconds:0.1}s, Toast={Peripherals.FeatureNotifySeconds:0.1}s)."
            : "Could not publish Test HUD shared buffer.");
    }

    // ------------------------------------------------------------------------
    // Header, Save, Presets, Raw Editor & Navigation
    // ------------------------------------------------------------------------
    private void PlayModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Settings == null) return;
        bool vr = !Settings.PlayMode.Contains("Flat", StringComparison.OrdinalIgnoreCase);
        Peripherals.VrMode = vr;
        Peripherals.UseOpenXrVrOverlay = vr;
        if (!_suppressDirty) MarkDirty();
    }

    private bool SaveAllConfigs()
    {
        try
        {
            SyncWheelFfbDeviceToLegacyWheelIni();
            Settings.FirstRunCompleted = true;
            string sig = BuildConnectedHardwareSignature();
            if (!string.IsNullOrEmpty(sig))
                Settings.LastDeviceSignature = sig;

            Peripherals.Save(_deploy.PeripheralsIniPath);
            Wheel.Save();
            Settings.Save(_deploy.AppSettingsPath);
            _previewDirty = true;
            RefreshManifest();
            ClearDirty();
            SetStatus($"Saved GTAV_Peripherals.ini + MT INIs at {DateTime.Now:HH:mm:ss}.");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed saving configs:\n{ex.Message}", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private void SaveAll_Click(object sender, RoutedEventArgs e) => SaveAllConfigs();

    private void RescanDevices_Click(object sender, RoutedEventArgs e)
    {
        DirectInputBridge.PDI_Rescan();
        RefreshDevicesSnapshot();
        UpdateHeaderBadges();
        SetStatus("Rescanned DirectInput devices.");
    }

    private void CancelCapture_Click(object sender, RoutedEventArgs e) => _capture.Cancel();
    private void ClearEvents_Click(object sender, RoutedEventArgs e) => EventsListBox.Items.Clear();

    private void NavItem_Checked(object sender, RoutedEventArgs e)
    {
        if (MainTabs == null || sender is not RadioButton rb || rb.Tag is not string tag) return;
        if (int.TryParse(tag, out int idx) && idx >= 0 && idx < MainTabs.Items.Count)
        {
            MainTabs.SelectedIndex = idx;
            if (idx == 12) VehicleReference.RefreshBindings();
        }
    }

    private void NavigateToVehicleTab(VehicleKind vk)
    {
        int idx = vk switch
        {
            VehicleKind.Car => 2,
            VehicleKind.Motorcycle => 3,
            VehicleKind.Bicycle => 4,
            VehicleKind.Plane => 5,
            VehicleKind.Helicopter => 6,
            VehicleKind.FlyingHybrid => 7,
            VehicleKind.Boat => 8,
            VehicleKind.Submarine => 9,
            _ => 2
        };
        MainTabs.SelectedIndex = idx;
        string targetTag = idx.ToString(CultureInfo.InvariantCulture);
        foreach (var rb in SidebarNavPanel.Children.OfType<RadioButton>())
        {
            if (string.Equals(rb.Tag as string, targetTag, StringComparison.Ordinal))
            {
                rb.IsChecked = true;
                break;
            }
        }
    }

    private void ExportPreset_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveAllConfigs()) return;
        var dlg = new SaveFileDialog
        {
            Title = "Export Complete Hardware Preset",
            Filter = "GTAV Peripherals Preset (*.gtavpreset.json)|*.gtavpreset.json|JSON Files (*.json)|*.json",
            DefaultExt = ".gtavpreset.json",
            FileName = $"GTAV_Preset_{DateTime.Now:yyyyMMdd}.gtavpreset.json"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            PresetService.ExportPreset(dlg.FileName, _deploy, Settings.PlayMode);
            SetStatus($"Exported hardware preset -> {Path.GetFileName(dlg.FileName)}");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Export Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void ImportPreset_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Import Complete Hardware Preset",
            Filter = "GTAV Peripherals Preset (*.gtavpreset.json;*.json)|*.gtavpreset.json;*.json"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            string? presetPlayMode = PresetService.ImportPreset(dlg.FileName, _deploy);
            LoadAllConfigs();
            if (!string.IsNullOrWhiteSpace(presetPlayMode))
            {
                Settings.PlayMode = presetPlayMode;
                Settings.Save(_deploy.AppSettingsPath);
            }
            RebuildAllDeviceHosts();
            UpdateHeaderBadges();
            SetStatus($"Imported hardware preset <- {Path.GetFileName(dlg.FileName)}");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Import Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void OpenRawEditor_Click(object sender, RoutedEventArgs e)
    {
        var files = new[]
        {
            ("GTAV_Peripherals.ini", _deploy.PeripheralsIniPath),
            ("ManualTransmission/settings_wheel.ini", Path.Combine(_deploy.ManualTransmissionConfigDir, "settings_wheel.ini")),
            ("ManualTransmission/settings_general.ini", Path.Combine(_deploy.ManualTransmissionConfigDir, "settings_general.ini")),
            ("ManualTransmission/settings_controls.ini", Path.Combine(_deploy.ManualTransmissionConfigDir, "settings_controls.ini")),
            ("ManualTransmission/settings_menu.ini", Path.Combine(_deploy.ManualTransmissionConfigDir, "settings_menu.ini")),
        };
        var dlg = new RawIniEditorWindow(files, LoadAllConfigs) { Owner = this };
        dlg.ShowDialog();
    }

    private void UpdateCaptureBanner()
    {
        CaptureBanner.Visibility = _capture.IsActive ? Visibility.Visible : Visibility.Collapsed;
        CaptureBannerText.Text = _capture.Prompt;
    }

    private void SetStatus(string msg) => FooterStatusText.Text = msg;

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && !_capture.IsActive)
        {
            SaveAllConfigs();
            e.Handled = true;
            return;
        }
        if (_capture.IsActive && _capture.HandleKeyDown(e.Key))
        {
            e.Handled = true;
            UpdateCaptureBanner();
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_isDirty)
        {
            var r = MessageBox.Show("You have unsaved configuration changes. Save before closing?",
                "Unsaved Changes", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel) { e.Cancel = true; return; }
            if (r == MessageBoxResult.Yes && !SaveAllConfigs()) { e.Cancel = true; return; }
        }
        _timer.Stop();
        DirectInputBridge.PDI_Shutdown();
        try { if (File.Exists(_previewIniPath)) File.Delete(_previewIniPath); } catch { }
    }

    // ------------------------------------------------------------------------
    // Page 10: Legacy MT CustomControls, Keyboard & ToKeyboard Helpers
    // ------------------------------------------------------------------------
    private int EnsureWheelDeviceRegistered(string guid, string name)
    {
        for (int i = 0; i < Wheel.RegisteredDevices.Count; i++)
            if (string.Equals(Wheel.RegisteredDevices[i].Guid, guid, StringComparison.OrdinalIgnoreCase)) return i;
        var next = new WheelDeviceEntry { Index = Wheel.RegisteredDevices.Count, Guid = guid, Name = name };
        Wheel.RegisteredDevices.Add(next);
        return next.Index;
    }

    private void CustomCtrlAdd_Click(object sender, RoutedEventArgs e) =>
        Wheel.CustomControlBindings.Add(new WheelCustomControlBinding { DeviceIndex = 0, ButtonCode = 10, ButtonCode2 = -1, ControlIdsText = "86" });

    private void CustomCtrlBind_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not WheelCustomControlBinding cc) return;
        _capture.BeginButtonOrPov($"Press button/POV for Custom Control [{cc.ControlIdsText}]", _devices, res =>
        {
            cc.DeviceIndex = EnsureWheelDeviceRegistered(res.DeviceGuid, res.DeviceName);
            cc.ButtonCode = res.IsPov ? res.GearsPovCode : res.Button0;
            cc.ButtonCode2 = -1;
        }, SetStatus);
    }

    private void CustomCtrlCombo_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not WheelCustomControlBinding cc) return;
        _capture.BeginButtonChord($"Hold 2 buttons for Custom Control [{cc.ControlIdsText}]", _devices, res =>
        {
            cc.DeviceIndex = EnsureWheelDeviceRegistered(res.DeviceGuid, res.DeviceName);
            cc.ButtonCode = res.Button0;
            cc.ButtonCode2 = res.SecondButton0;
        }, SetStatus);
    }

    private void CustomCtrlRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WheelCustomControlBinding cc)
            Wheel.CustomControlBindings.Remove(cc);
    }

    private void ToKeyAdd_Click(object sender, RoutedEventArgs e) =>
        Wheel.ToKeyboardBindings.Add(new WheelToKeyboardBinding { DeviceIndex = 0, ButtonCode = 10, KeyName = "F8" });

    private void ToKeyBindBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not WheelToKeyboardBinding tk) return;
        _capture.BeginButtonOrPov($"Press button/POV for [TO_KEYBOARD] -> {tk.KeyName}", _devices, res =>
        {
            tk.DeviceIndex = EnsureWheelDeviceRegistered(res.DeviceGuid, res.DeviceName);
            tk.ButtonCode = res.IsPov ? res.GearsPovCode : res.Button0;
        }, SetStatus);
    }

    private void ToKeyCaptureKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not WheelToKeyboardBinding tk) return;
        _capture.BeginKeyboardKey("Press keyboard key for [TO_KEYBOARD] action", res => tk.KeyName = res.GearsKeyName, SetStatus);
    }

    private void ToKeyRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WheelToKeyboardBinding tk)
            Wheel.ToKeyboardBindings.Remove(tk);
    }

    private void KbCapture_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not KeyboardKeyBinding kb) return;
        _capture.BeginKeyboardKey($"Press keyboard key for '{kb.DisplayName}'", res => kb.KeyName = res.GearsKeyName, SetStatus);
    }

    private void KbClear_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is KeyboardKeyBinding kb)
            kb.KeyName = "UNKNOWN";
    }
}
