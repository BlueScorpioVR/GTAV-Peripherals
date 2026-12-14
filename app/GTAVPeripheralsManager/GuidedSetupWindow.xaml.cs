using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;
using GTAVPeripheralsManager.Services;

namespace GTAVPeripheralsManager;

public enum WizardStepKind
{
    Axis,
    Action,
    Pause,
    OptionSteerLock,
    OptionDriveMode,
    OptionSingleAxis,
    OptionBicyclePump,
    OptionVtol
}

public sealed class WizardStepItem : ObservableObject
{
    public WizardStepKind StepKind { get; init; }
    public bool IsAxis => StepKind == WizardStepKind.Axis;
    public bool IsPause => StepKind == WizardStepKind.Pause;
    public bool IsPrimary { get; init; }
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public AxisBindingRow? AxisRow { get; init; }
    public ActionBindingRow? ActionRow { get; init; }
    public PauseBindingRow? PauseRow { get; init; }
    public VehicleProfileModel? VehicleProfile { get; init; }

    public string KindLabel => StepKind switch
    {
        WizardStepKind.Axis => "Axis",
        WizardStepKind.Pause => "Pause Menu",
        WizardStepKind.OptionSteerLock => "Steering Option",
        WizardStepKind.OptionDriveMode => "Drive Mode",
        WizardStepKind.OptionSingleAxis => "Alternate Control",
        WizardStepKind.OptionBicyclePump => "Alternate Control",
        WizardStepKind.OptionVtol => "Aircraft Option",
        _ => IsPrimary ? "Button / POV" : "Optional Button"
    };

    private string FormatAxisListSummary(bool singleAxisMode)
    {
        if (AxisRow == null) return singleAxisMode ? "optional" : "(skip)";
        var list = VehicleProfile != null
            ? VehicleProfile.GetAxes(AxisRow.SlotKey).Where(a => a.IsBound).ToList()
            : (AxisRow.IsBound ? new List<AxisBindingRow> { AxisRow } : new List<AxisBindingRow>());
        if (list.Count == 0) return singleAxisMode ? "optional" : "(skip)";
        return string.Join(", ", list.Select(a => $"{a.DeviceTag}:{a.AxisName}"));
    }

    public string BindingSummary => StepKind switch
    {
        WizardStepKind.Axis when AxisRow != null => FormatAxisListSummary(false),
        WizardStepKind.Pause when PauseRow != null => string.IsNullOrWhiteSpace(PauseRow.ChordText) ? "(skip)" : PauseRow.ChordText,
        WizardStepKind.OptionSteerLock when VehicleProfile != null => $"{VehicleProfile.SteerLockDegrees:0}°",
        WizardStepKind.OptionDriveMode when VehicleProfile != null => VehicleProfile.DriveMode.ToString(),
        WizardStepKind.OptionSingleAxis when AxisRow != null => FormatAxisListSummary(true),
        WizardStepKind.OptionBicyclePump when VehicleProfile != null => VehicleProfile.BicyclePumpMode ? "2-Pedal ON" : "Standard",
        WizardStepKind.OptionVtol when VehicleProfile != null => VehicleProfile.VtolUseHeliCurves ? "Heli Curve" : "Plane",
        _ when ActionRow != null => string.IsNullOrWhiteSpace(ActionRow.ChordText) ? "(skip)" : ActionRow.ChordText,
        _ => ""
    };

    public bool HasConflict =>
        (AxisRow != null && VehicleProfile != null
            ? VehicleProfile.GetAxes(AxisRow.SlotKey).Any(a => a.HasConflict)
            : (AxisRow?.HasConflict ?? false)) ||
        (ActionRow?.HasConflict ?? false) || (PauseRow?.HasConflict ?? false);

    public bool IsBound => StepKind switch
    {
        WizardStepKind.Axis when AxisRow != null =>
            VehicleProfile != null ? VehicleProfile.GetAxes(AxisRow.SlotKey).Any(a => a.IsBound) : AxisRow.IsBound,
        WizardStepKind.Pause => !string.IsNullOrWhiteSpace(PauseRow?.ChordText),
        WizardStepKind.OptionSteerLock => true,
        WizardStepKind.OptionDriveMode => true,
        WizardStepKind.OptionSingleAxis when AxisRow != null =>
            VehicleProfile != null ? VehicleProfile.GetAxes(AxisRow.SlotKey).Any(a => a.IsBound) : AxisRow.IsBound,
        WizardStepKind.OptionBicyclePump => VehicleProfile?.BicyclePumpMode ?? false,
        WizardStepKind.OptionVtol => true,
        _ => !string.IsNullOrWhiteSpace(ActionRow?.ChordText)
    };

    public string StatusIcon => HasConflict
        ? "⚠"
        : (StepKind is WizardStepKind.OptionSteerLock or WizardStepKind.OptionDriveMode or WizardStepKind.OptionVtol ||
           (StepKind is WizardStepKind.OptionSingleAxis or WizardStepKind.OptionBicyclePump && !IsBound)
            ? "⚙"
            : (IsBound ? "✓" : "○"));

    public Brush StatusColor => HasConflict
        ? ThemeService.GetBrush("AccentYellow", Color.FromRgb(0xFB, 0xBC, 0x05))
        : (StepKind is WizardStepKind.OptionSteerLock or WizardStepKind.OptionDriveMode or WizardStepKind.OptionVtol ||
           (StepKind is WizardStepKind.OptionSingleAxis or WizardStepKind.OptionBicyclePump && !IsBound)
            ? ThemeService.GetBrush("AccentBlue", Color.FromRgb(0x42, 0x85, 0xF4))
            : (IsBound ? ThemeService.GetBrush("AccentGreen", Color.FromRgb(0x34, 0xA8, 0x53))
                       : ThemeService.GetBrush("TextMuted", Color.FromRgb(0x9A, 0xA0, 0xA6))));

    public void RefreshDisplay()
    {
        OnPropertyChanged(nameof(BindingSummary));
        OnPropertyChanged(nameof(HasConflict));
        OnPropertyChanged(nameof(IsBound));
        OnPropertyChanged(nameof(StatusIcon));
        OnPropertyChanged(nameof(StatusColor));
    }
}

public partial class GuidedSetupWindow : Window
{
    private readonly VehicleProfileModel? _vehicle;
    private readonly PeripheralsConfig _cfg;
    private readonly WheelConfig _wheel;
    private readonly CaptureService _capture = new();
    private readonly List<(PDI_DeviceInfo Info, PDI_DeviceState State)> _devices = new();
    private readonly Func<string, string, int> _findOrAssignSlot;
    private readonly Func<string, int> _resolveSlotRaw;
    private readonly Action _saveAllCallback;
    private readonly VehicleVisualizerState _vizState = new();
    private readonly string _tempIniPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"GTAV_Wizard_{Environment.ProcessId}.ini");
    private readonly DispatcherTimer _timer = new();

    private readonly List<WizardStepItem> _allSteps = new();
    private readonly List<WizardStepItem> _visibleSteps = new();
    private int _currentIndex;
    private bool _suppressUiEvents;
    private bool _iniDirty = true;
    private int _tickCount;

    private static Brush BrushLiveIdleBg => ThemeService.GetBrush("BgPanel", Color.FromRgb(0x15, 0x18, 0x1E));
    private static Brush BrushLiveIdleBd => ThemeService.GetBrush("BorderBrushSubtle", Color.FromRgb(0x2C, 0x32, 0x3E));
    private static Brush BrushLiveIdleFg => ThemeService.GetBrush("TextMuted", Color.FromRgb(0x9A, 0xA0, 0xA6));
    private static Brush BrushLiveActiveBg => ThemeService.GetBrush("TintGreenBg", Color.FromRgb(0x1A, 0x3A, 0x26));
    private static Brush BrushLiveActiveBd => ThemeService.GetBrush("AccentGreen", Color.FromRgb(0x34, 0xA8, 0x53));
    private static Brush BrushLiveActiveFg => ThemeService.GetBrush("AccentGreen", Color.FromRgb(0x34, 0xA8, 0x53));
    private static Brush BrushSprintOn => ThemeService.GetBrush("AccentGreen", Color.FromRgb(0x34, 0xA8, 0x53));
    private static Brush BrushSprintOff => ThemeService.GetBrush("TextMuted", Color.FromRgb(0x9A, 0xA0, 0xA6));

    public GuidedSetupWindow(VehicleProfileModel? vehicle, PeripheralsConfig cfg, WheelConfig wheel,
        Func<string, string, int> findOrAssignSlot, Func<string, int> resolveSlotRaw, Action saveAllCallback)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ThemeService.ApplyWindowTitleBarTheme(this);
        _vehicle = vehicle;
        _cfg = cfg;
        _wheel = wheel;
        _findOrAssignSlot = findOrAssignSlot;
        _resolveSlotRaw = resolveSlotRaw;
        _saveAllCallback = saveAllCallback;

        AxisStateCombo.ItemsSource = AxisBindingRow.StateModeOptions;

        if (_vehicle != null)
        {
            WizardTitleText.Text = $"{_vehicle.Kind.ToString().ToUpperInvariant()} — GUIDED SETUP";
            ConfigurePinnedVisualizer(_vehicle.Kind);
            BuildVehicleSteps(_vehicle);
        }
        else
        {
            WizardTitleText.Text = "PAUSE MENU & NAVIGATION — GUIDED SETUP";
            IncludeOptionalCheck.Visibility = Visibility.Collapsed;
            WizVizHost.Visibility = Visibility.Collapsed;
            BuildPauseSteps();
        }

        RebuildVisibleSteps();

        _timer.Interval = TimeSpan.FromMilliseconds(20);
        _timer.Tick += Timer_Tick;
        _timer.Start();
    }

    private void ConfigurePinnedVisualizer(VehicleKind kind)
    {
        WizVizHost.Visibility = Visibility.Visible;
        if (kind is VehicleKind.Car or VehicleKind.Plane or VehicleKind.Helicopter)
        {
            WizStdViz.Visibility = Visibility.Visible;
            WizNicheViz.Visibility = Visibility.Collapsed;
            WizStdViz.DisplayMode = kind switch
            {
                VehicleKind.Car => "CarOnly",
                VehicleKind.Plane => "PlaneOnly",
                _ => "HeliOnly"
            };
        }
        else
        {
            WizStdViz.Visibility = Visibility.Collapsed;
            WizNicheViz.Visibility = Visibility.Visible;
            WizNicheViz.VehicleKind = kind switch
            {
                VehicleKind.Motorcycle => "Motorcycle",
                VehicleKind.Bicycle => "Bicycle",
                VehicleKind.FlyingHybrid => "FlyingHybrid",
                VehicleKind.Boat => "Boat",
                _ => "Submarine"
            };
        }
    }

    private void BuildVehicleSteps(VehicleProfileModel vp)
    {
        var primAxes = new HashSet<string>(XboxControlCatalog.GetPrimaryAxes(vp.Kind), StringComparer.OrdinalIgnoreCase);
        var primBtns = new HashSet<string>(XboxControlCatalog.GetPrimaryActions(vp.Kind), StringComparer.OrdinalIgnoreCase);
        bool isAircraft = vp.Kind is VehicleKind.Plane or VehicleKind.Helicopter;

        foreach (var ax in vp.Axes)
        {
            if (vp.Kind == VehicleKind.Bicycle && string.Equals(ax.SlotKey, "Throttle", StringComparison.OrdinalIgnoreCase))
            {
                _allSteps.Add(new WizardStepItem
                {
                    StepKind = WizardStepKind.OptionBicyclePump,
                    IsPrimary = true,
                    Key = "BicyclePumpMode",
                    Title = "2-Pedal Alternating Pump Mode",
                    Description = "Alternate Left & Right pedals rapidly to accelerate & sprint instead of holding one gas pedal.",
                    VehicleProfile = vp
                });
            }

            if (string.Equals(ax.SlotKey, "FlightThrottle", StringComparison.OrdinalIgnoreCase))
            {
                // Handled inline as OptionSingleAxis right after Brake on surface/hybrid vehicles, or here for Plane/Heli
                if (isAircraft)
                {
                    _allSteps.Add(new WizardStepItem
                    {
                        StepKind = WizardStepKind.OptionSingleAxis,
                        IsPrimary = true,
                        Key = "FlightThrottle",
                        Title = vp.Kind == VehicleKind.Plane ? "Throttle & Airbrake Lever" : "Collective Lift Lever",
                        Description = "Configure your HOTAS thruster axis, Idle detent center, deadband, curves, and Invert toggle.",
                        AxisRow = ax,
                        VehicleProfile = vp
                    });
                    if (vp.Kind == VehicleKind.Plane)
                    {
                        _allSteps.Add(new WizardStepItem
                        {
                            StepKind = WizardStepKind.OptionVtol,
                            IsPrimary = true,
                            Key = "VtolOptions",
                            Title = "VTOL Hover Options",
                            Description = "Use Helicopter hover response curves when nozzle angle switches to VTOL Hover.",
                            VehicleProfile = vp
                        });
                    }
                }
                continue;
            }

            bool isPrim = primAxes.Contains(ax.SlotKey);
            if (vp.Kind == VehicleKind.Bicycle && ax.SlotKey is "PedalLeft" or "PedalRight")
                isPrim = false;

            _allSteps.Add(new WizardStepItem
            {
                StepKind = WizardStepKind.Axis,
                IsPrimary = isPrim,
                Key = ax.SlotKey,
                Title = ax.DisplayName,
                Description = ax.Description,
                AxisRow = ax,
                VehicleProfile = vp
            });

            if (!isAircraft && string.Equals(ax.SlotKey, "Steer", StringComparison.OrdinalIgnoreCase))
            {
                _allSteps.Add(new WizardStepItem
                {
                    StepKind = WizardStepKind.OptionSteerLock,
                    IsPrimary = true,
                    Key = "SteerLockDegrees",
                    Title = "Steering Sensitivity & Lock",
                    Description = "Dial wheel rotation to hit 100% turn earlier (e.g. 180° for bikes, 720° for cars).",
                    VehicleProfile = vp
                });

                if (vp.SupportsDriveMode)
                {
                    _allSteps.Add(new WizardStepItem
                    {
                        StepKind = WizardStepKind.OptionDriveMode,
                        IsPrimary = true,
                        Key = "DriveMode",
                        Title = "Transmission Drive Mode",
                        Description = "Choose Arcade (gas/brake only), Automatic (R/N/D paddles), or Manual transmission.",
                        VehicleProfile = vp
                    });
                }
            }

            if (!isAircraft && string.Equals(ax.SlotKey, "Brake", StringComparison.OrdinalIgnoreCase))
            {
                _allSteps.Add(new WizardStepItem
                {
                    StepKind = WizardStepKind.OptionSingleAxis,
                    IsPrimary = true,
                    Key = "FlightThrottle",
                    Title = "Single-Axis Gas & Brake/Reverse",
                    Description = "Optional: drive gas & brake/reverse from one HOTAS thruster with adjustable Idle center & Invert.",
                    AxisRow = vp.GetAxis("FlightThrottle"),
                    VehicleProfile = vp
                });
            }
        }

        foreach (var ac in vp.Actions)
        {
            _allSteps.Add(new WizardStepItem
            {
                StepKind = WizardStepKind.Action,
                IsPrimary = primBtns.Contains(ac.ActionKey),
                Key = ac.ActionKey,
                Title = ac.DisplayName,
                Description = $"Category: {ac.Category}",
                ActionRow = ac,
                VehicleProfile = vp
            });
        }
    }

    private void BuildPauseSteps()
    {
        foreach (var p in _cfg.PauseBindings)
        {
            _allSteps.Add(new WizardStepItem
            {
                StepKind = WizardStepKind.Pause,
                IsPrimary = true,
                Key = p.PauseKey,
                Title = p.DisplayName,
                Description = "Pause Menu & Map Navigation across all connected devices",
                PauseRow = p
            });
        }
    }

    private void RebuildVisibleSteps()
    {
        bool showAll = IncludeOptionalCheck.IsChecked == true || _vehicle == null;
        var prevItem = (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count) ? _visibleSteps[_currentIndex] : null;
        bool hideShiftersInArcade = _vehicle != null && _vehicle.SupportsDriveMode && _vehicle.DriveMode == DriveMode.Arcade;

        _visibleSteps.Clear();
        _visibleSteps.AddRange(_allSteps.Where(s =>
        {
            if (showAll) return true;
            if (hideShiftersInArcade && s.StepKind == WizardStepKind.Action && s.Key is "ShiftUp" or "ShiftDown")
                return s.IsBound;
            return s.IsPrimary || s.IsBound;
        }));

        StepsListBox.ItemsSource = null;
        StepsListBox.ItemsSource = _visibleSteps;

        int nextIdx = prevItem != null ? _visibleSteps.IndexOf(prevItem) : 0;
        SelectStep(nextIdx >= 0 ? nextIdx : 0);
    }

    private void IncludeOptionalCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) RebuildVisibleSteps();
    }

    private void SelectStep(int idx)
    {
        if (_visibleSteps.Count == 0) return;
        _currentIndex = Math.Clamp(idx, 0, _visibleSteps.Count - 1);
        _suppressUiEvents = true;
        try
        {
            StepsListBox.SelectedIndex = _currentIndex;
            StepsListBox.ScrollIntoView(_visibleSteps[_currentIndex]);
            PopulateActiveStepUi(_visibleSteps[_currentIndex]);
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private void StepsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (StepsListBox.SelectedIndex >= 0) SelectStep(StepsListBox.SelectedIndex);
    }

    private void SyncPinnedVisualizerMode(WizardStepItem step)
    {
        if (_vehicle == null) return;
        string stateMode = step.AxisRow?.StateMode ?? "Always";
        if (_vehicle.Kind == VehicleKind.Car)
        {
            WizStdViz.SetCarAirPreview(string.Equals(stateMode, "Air", StringComparison.OrdinalIgnoreCase));
        }
        else if (_vehicle.Kind == VehicleKind.FlyingHybrid)
        {
            WizNicheViz.SetAlternateStatePreview(string.Equals(stateMode, "Air", StringComparison.OrdinalIgnoreCase));
        }
        else if (_vehicle.Kind == VehicleKind.Submarine)
        {
            WizNicheViz.SetAlternateStatePreview(string.Equals(stateMode, "Underwater", StringComparison.OrdinalIgnoreCase));
        }
    }

    private void PopulateActiveStepUi(WizardStepItem step)
    {
        int total = _visibleSteps.Count;
        int bound = _visibleSteps.Count(s => s.IsBound);
        StepCounterText.Text = $"Step {_currentIndex + 1} of {total}";
        BoundCountText.Text = $"{bound}/{total} configured";
        WizardProgressBar.Value = total > 0 ? (_currentIndex + 1.0) / total : 0;
        SaveNextBtn.Content = (_currentIndex + 1 >= total) ? "Finish & Save All ✓" : "Save & Next →";

        StepTitleText.Text = step.Title;
        StepDescText.Text = step.Description;

        StepConflictBadge.Visibility = step.HasConflict ? Visibility.Visible : Visibility.Collapsed;
        StepConflictText.Text = step.AxisRow?.ConflictText ?? step.ActionRow?.ConflictText ?? step.PauseRow?.ConflictText ?? "";

        SyncPinnedVisualizerMode(step);

        // Xbox Controller Equivalent chip
        XboxDefaultInfo xb = step.StepKind switch
        {
            WizardStepKind.Pause => XboxControlCatalog.GetPauseDefault(step.Key),
            WizardStepKind.Axis or WizardStepKind.OptionSingleAxis => XboxControlCatalog.GetAxisDefault(_vehicle?.Kind ?? VehicleKind.Car, step.Key),
            WizardStepKind.OptionSteerLock => new("Left Stick Max Deflection", "Sets hardware steering angle matching full Left Stick lock."),
            WizardStepKind.OptionDriveMode => new("MT / Arcade Gearbox Mode", "Choose Arcade (gas/brake only), Automatic (R/N/D paddles), or Manual."),
            WizardStepKind.OptionBicyclePump => new("Hold/Tap A Rapidly", "Alternate Left & Right pedals instead of tapping A."),
            WizardStepKind.OptionVtol => new("D-Pad Right (VTOL Nozzle)", "Switches Plane curves to Heli hover curves in VTOL Hover."),
            _ => XboxControlCatalog.GetActionDefault(_vehicle?.Kind ?? VehicleKind.Car, step.Key)
        };
        XboxButtonText.Text = xb.XboxButton;
        XboxNotesText.Text = xb.Notes;

        // Bindings on Other Vehicles (collapsed completely if none exist!)
        OtherVehiclesPanel.Children.Clear();
        if (_vehicle != null && step.StepKind is WizardStepKind.Axis or WizardStepKind.OptionSingleAxis or WizardStepKind.Action)
        {
            if (step.StepKind is WizardStepKind.Axis or WizardStepKind.OptionSingleAxis)
            {
                var others = _cfg.GetOtherVehicleBindingsForAxis(_vehicle.Kind, step.Key);
                OtherVehiclesBorder.Visibility = others.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                foreach (var (_, srcRow, summary) in others)
                {
                    var btn = new Button
                    {
                        Content = $"Copy {summary}",
                        Margin = new Thickness(0, 0, 6, 3),
                        Padding = new Thickness(8, 2, 8, 2),
                        FontSize = 11
                    };
                    btn.Click += (_, _) => CopyAxisFromOtherVehicle(step, srcRow);
                    OtherVehiclesPanel.Children.Add(btn);
                }
            }
            else
            {
                var others = _cfg.GetOtherVehicleBindingsForAction(_vehicle.Kind, step.Key);
                OtherVehiclesBorder.Visibility = others.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                foreach (var (_, chord, summary) in others)
                {
                    var btn = new Button
                    {
                        Content = $"Copy {summary}",
                        Margin = new Thickness(0, 0, 6, 3),
                        Padding = new Thickness(8, 2, 8, 2),
                        FontSize = 11
                    };
                    btn.Click += (_, _) => CopyActionFromOtherVehicle(step, chord);
                    OtherVehiclesPanel.Children.Add(btn);
                }
            }
        }
        else
        {
            OtherVehiclesBorder.Visibility = Visibility.Collapsed;
        }

        // Toggle active work panel cleanly
        AxisWorkPanel.Visibility = step.StepKind == WizardStepKind.Axis ? Visibility.Visible : Visibility.Collapsed;
        ButtonWorkPanel.Visibility = step.StepKind is WizardStepKind.Action or WizardStepKind.Pause ? Visibility.Visible : Visibility.Collapsed;
        OptionSteerLockPanel.Visibility = step.StepKind == WizardStepKind.OptionSteerLock ? Visibility.Visible : Visibility.Collapsed;
        OptionDriveModePanel.Visibility = step.StepKind == WizardStepKind.OptionDriveMode ? Visibility.Visible : Visibility.Collapsed;
        OptionSingleAxisPanel.Visibility = step.StepKind == WizardStepKind.OptionSingleAxis ? Visibility.Visible : Visibility.Collapsed;
        OptionBicyclePumpPanel.Visibility = step.StepKind == WizardStepKind.OptionBicyclePump ? Visibility.Visible : Visibility.Collapsed;
        OptionVtolPanel.Visibility = step.StepKind == WizardStepKind.OptionVtol ? Visibility.Visible : Visibility.Collapsed;

        switch (step.StepKind)
        {
            case WizardStepKind.Axis when step.AxisRow != null:
            {
                var ax = step.AxisRow;
                var allAxes = (_vehicle != null ? _vehicle.GetAxes(ax.SlotKey) : new List<AxisBindingRow> { ax })
                    .Where(a => a.IsBound).ToList();
                AxisAssignedText.Text = allAxes.Count > 0
                    ? string.Join("  +  ", allAxes.Select((a, idx) =>
                        idx == 0 ? $"{a.DeviceTag}:{a.AxisName} (Min {a.MinRaw} -> Max {a.MaxRaw})" : $"#{idx + 1} {a.DeviceTag}:{a.AxisName}"))
                    : "Unbound — Click Capture Axis";
                WizardAddAltAxisBtn.Visibility = _vehicle != null ? Visibility.Visible : Visibility.Collapsed;
                AxisStateCombo.SelectedItem = ax.StateMode;
                AxisInvertCheck.IsChecked = ax.Invert;
                WizDzSlider.Value = ax.Deadzone;
                WizCurveSlider.Value = ax.Curve;
                WizSensSlider.Value = ax.Sensitivity;
                WizMaxOutSlider.Value = ax.MaxOutput;
                AxisAdvancedExpander.IsExpanded = false;
                UpdateSliderTexts(ax);
                DrawCurveGraph(ax, 0f);
                break;
            }
            case WizardStepKind.OptionSteerLock when _vehicle != null:
            {
                WizSteerLockSlider.Value = _vehicle.SteerLockDegrees;
                WizSteerSummaryText.Text = _vehicle.SteerLockSummary;
                DrawWizSteerLockArc(0f, 0f, _cfg.HardwareWheelLockDegrees, _vehicle.SteerLockDegrees);
                break;
            }
            case WizardStepKind.OptionDriveMode when _vehicle != null:
            {
                WizDriveArcadeRadio.IsChecked = _vehicle.DriveMode == DriveMode.Arcade;
                WizDriveAutoRadio.IsChecked = _vehicle.DriveMode == DriveMode.Automatic;
                WizDriveManualRadio.IsChecked = _vehicle.DriveMode == DriveMode.Manual;
                WizDriveModeNoteText.Text = _vehicle.Kind == VehicleKind.FlyingHybrid
                    ? "Select land drive mode (Flying Hybrids automatically select Drive upon landing from flight):"
                    : "Select how gas, brake, reverse, and gears behave on land:";
                break;
            }
            case WizardStepKind.OptionSingleAxis when _vehicle != null:
            {
                var ax = _vehicle.GetAxis("FlightThrottle");
                WizSingleAxisBindLabel.Text = (ax != null && ax.IsBound)
                    ? $"{ax.DeviceTag}:{ax.AxisName}{(ax.Invert ? " (Inv)" : "")}"
                    : "Unbound";
                WizSingleAxisInvertCheck.IsChecked = ax?.Invert ?? false;
                WizSingleAxisRevCheck.IsChecked = _vehicle.SingleAxisRevEnabled;
                WizSaCenterSlider.Value = _vehicle.SingleAxisCenter;
                WizSaDeadbandSlider.Value = _vehicle.SingleAxisDeadband;
                WizSaFwdCurveSlider.Value = _vehicle.SingleAxisFwdCurve;
                WizSaRevMaxSlider.Value = _vehicle.SingleAxisRevMax;
                UpdateSingleAxisOptionTexts();
                DrawWizSingleAxisZones(-1f);
                break;
            }
            case WizardStepKind.OptionBicyclePump when _vehicle != null:
            {
                WizBikePumpEnableCheck.IsChecked = _vehicle.BicyclePumpMode;
                var lRow = _vehicle.GetAxis("PedalLeft");
                var rRow = _vehicle.GetAxis("PedalRight");
                WizBikeLeftLbl.Text = lRow != null && lRow.IsBound ? $"Left Foot ({lRow.DeviceTag}:{lRow.AxisName})" : "Left Pedal";
                WizBikeRightLbl.Text = rRow != null && rRow.IsBound ? $"Right Foot ({rRow.DeviceTag}:{rRow.AxisName})" : "Right Pedal";
                WizBikeThreshSlider.Value = _vehicle.BicyclePumpThreshold;
                WizBikeSprintSlider.Value = _vehicle.BicyclePumpSprintCadence;
                WizBikeDecaySlider.Value = _vehicle.BicyclePumpDecaySeconds;
                UpdateBikeOptionTexts();
                break;
            }
            case WizardStepKind.OptionVtol when _vehicle != null:
            {
                WizVtolHeliCheck.IsChecked = _vehicle.VtolUseHeliCurves;
                WizVtolNozzleSlider.Value = _vehicle.VtolNozzleThreshold;
                WizVtolNozzleVal.Text = $"{_vehicle.VtolNozzleThreshold:0.00}";
                break;
            }
            default:
            {
                string curText = step.IsPause ? (step.PauseRow?.ChordText ?? "") : (step.ActionRow?.ChordText ?? "");
                ButtonBindingBox.Text = curText;
                break;
            }
        }
    }

    private void UpdateSliderTexts(AxisBindingRow ax)
    {
        WizDzText.Text = $"{ax.Deadzone:0.00}";
        WizCurveText.Text = $"{ax.Curve:0.00}";
        WizSensText.Text = $"{ax.Sensitivity:0.00}";
        WizMaxOutText.Text = $"{ax.MaxOutput:0.00}";
    }

    private void UpdateSingleAxisOptionTexts()
    {
        if (_vehicle == null) return;
        WizSaCenterVal.Text = $"{_vehicle.SingleAxisCenter:0.00}";
        WizSaDeadbandVal.Text = $"±{_vehicle.SingleAxisDeadband:0.00}";
        WizSaFwdCurveVal.Text = $"{_vehicle.SingleAxisFwdCurve:0.00}";
        WizSaRevMaxVal.Text = $"{_vehicle.SingleAxisRevMax:0.00}";
    }

    private void UpdateBikeOptionTexts()
    {
        if (_vehicle == null) return;
        WizBikeThreshVal.Text = $"{_vehicle.BicyclePumpThreshold:0.00}";
        WizBikeSprintVal.Text = $"{_vehicle.BicyclePumpSprintCadence:0.0}";
        WizBikeDecayVal.Text = $"{_vehicle.BicyclePumpDecaySeconds:0.00}";
    }

    private void RefreshStepWithUiSync(WizardStepItem step)
    {
        _iniDirty = true;
        step.RefreshDisplay();
        _suppressUiEvents = true;
        try { PopulateActiveStepUi(step); }
        finally { _suppressUiEvents = false; }
    }

    private void CopyAxisFromOtherVehicle(WizardStepItem step, AxisBindingRow src)
    {
        if (step.AxisRow == null) return;
        var dst = step.AxisRow;
        dst.DeviceSlot = src.DeviceSlot;
        dst.AxisName = src.AxisName;
        dst.MinRaw = src.MinRaw;
        dst.MaxRaw = src.MaxRaw;
        dst.Invert = src.Invert;
        dst.Deadzone = src.Deadzone;
        dst.Curve = src.Curve;
        dst.Sensitivity = src.Sensitivity;
        dst.MaxOutput = src.MaxOutput;
        RefreshStepWithUiSync(step);
    }

    private void CopyActionFromOtherVehicle(WizardStepItem step, string chord)
    {
        if (step.ActionRow != null) step.ActionRow.ChordText = chord;
        RefreshStepWithUiSync(step);
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        DirectInputBridge.PDI_PollAll();
        int count = DirectInputBridge.PDI_GetDeviceCount();
        _devices.Clear();
        for (int i = 0; i < count; i++)
        {
            if (DirectInputBridge.PDI_GetDeviceInfo(i, out var info) != 0)
            {
                DirectInputBridge.PDI_GetDeviceState(i, out var st);
                _devices.Add((info, st));
            }
        }

        _capture.Tick(_devices);
        CaptureBanner.Visibility = _capture.IsActive ? Visibility.Visible : Visibility.Collapsed;
        CaptureBannerText.Text = _capture.Prompt;

        if (_iniDirty || (_tickCount++ % 25 == 0))
        {
            _iniDirty = false;
            try { _cfg.Save(_tempIniPath); } catch { }
        }

        var step = (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count) ? _visibleSteps[_currentIndex] : null;
        int stateOverride = step?.AxisRow?.StateMode switch { "Ground" => 1, "Air" => 2, "Underwater" => 3, _ => 0 };

        // 1. Always evaluate & update the pinned live vehicle visualization
        PDI_VehicleEval activeEv = default;
        if (_vehicle != null)
        {
            if (_vehicle.Kind is VehicleKind.Car or VehicleKind.Plane or VehicleKind.Helicopter)
            {
                int carState = _vehicle.Kind == VehicleKind.Car && WizStdViz.IsCarAirPreview ? 2 : 0;
                DirectInputBridge.PDI_EvalVehicleProfile(_tempIniPath, (int)VehicleKind.Car, carState, 0, out var carEv);
                DirectInputBridge.PDI_EvalVehicleProfile(_tempIniPath, (int)VehicleKind.Plane, 0, _vizState.AirVtolHover ? 1 : 0, out var planeEv);
                DirectInputBridge.PDI_EvalVehicleProfile(_tempIniPath, (int)VehicleKind.Helicopter, 0, 0, out var heliEv);
                _vizState.UpdateFromFreeform(in carEv, in planeEv, _cfg, _wheel, Environment.TickCount64);
                WizStdViz.UpdateFreeform(in carEv, in planeEv, in heliEv, _cfg, _vizState);
                activeEv = _vehicle.Kind == VehicleKind.Car ? carEv : (_vehicle.Kind == VehicleKind.Plane ? planeEv : heliEv);
            }
            else
            {
                int sm = _vehicle.Kind switch
                {
                    VehicleKind.FlyingHybrid => WizNicheViz.IsAlternateStatePreview ? 2 : 1,
                    VehicleKind.Submarine => WizNicheViz.IsAlternateStatePreview ? 3 : 1,
                    _ => stateOverride
                };
                DirectInputBridge.PDI_EvalVehicleProfile(_tempIniPath, (int)_vehicle.Kind, sm, 0, out activeEv);
                _vizState.UpdateFromFreeform(in activeEv, in activeEv, _cfg, _wheel, Environment.TickCount64);
                WizNicheViz.UpdateFreeform(in activeEv, _cfg, _vizState);
            }
        }

        if (step == null) return;

        // 2. Update the active step panel's live hardware readout & visual feedback
        switch (step.StepKind)
        {
            case WizardStepKind.Axis when step.AxisRow != null:
            {
                var ax = step.AxisRow;
                PDI_VehicleEval ev = activeEv;
                if (stateOverride != 0 && _vehicle != null)
                    DirectInputBridge.PDI_EvalVehicleProfile(_tempIniPath, (int)_vehicle.Kind, stateOverride, 0, out ev);
                float liveVal = (ax.IsBound && ev.Valid != 0 && ev.Slots != null && ax.SlotId < ev.Slots.Length)
                    ? ev.Slots[ax.SlotId]
                    : 0f;
                AxisLiveBar.Value = ax.IsCenteredBipolar ? (liveVal * 0.5 + 0.5) : Math.Clamp(liveVal, 0f, 1f);
                AxisLiveReadoutText.Text = ax.IsBound
                    ? (ax.IsCenteredBipolar ? $"{liveVal:+0.00;-0.00;0.00}" : $"{liveVal * 100f:0}%")
                    : "--";
                DrawCurveGraph(ax, liveVal);
                break;
            }
            case WizardStepKind.OptionSteerLock when _vehicle != null:
            {
                DrawWizSteerLockArc(activeEv.SteerRaw, activeEv.Steer, _cfg.HardwareWheelLockDegrees, _vehicle.SteerLockDegrees);
                WizSteerLiveText.Text = activeEv.IsAxisActive(0)
                    ? $"Hw: {activeEv.SteerRaw * (_cfg.HardwareWheelLockDegrees * 0.5f):+0;-0;0}° -> Eff: {activeEv.Steer * 100f:+0;-0;0}%"
                    : $"Ratio {_cfg.HardwareWheelLockDegrees / Math.Max(30f, _vehicle.SteerLockDegrees):0.00}x";
                break;
            }
            case WizardStepKind.OptionSingleAxis when _vehicle != null:
            {
                PDI_VehicleEval saEv = activeEv;
                var ax = _vehicle.GetAxis("FlightThrottle");
                if (ax != null && ax.IsBound && _vehicle != null)
                {
                    int saState = ax.StateMode switch { "Ground" => 1, "Air" => 2, "Underwater" => 3, _ => 0 };
                    DirectInputBridge.PDI_EvalVehicleProfile(_tempIniPath, (int)_vehicle.Kind, saState, 0, out saEv);
                }
                WizSingleAxisRevOutText.Text = $"REV {saEv.BrakeDown * 100f:0}%";
                WizSingleAxisFwdOutText.Text = $"FWD {saEv.ThrustUp * 100f:0}%";
                DrawWizSingleAxisZones(saEv.IsAxisActive(8) ? saEv.FlightLever : -1f);
                break;
            }
            case WizardStepKind.OptionBicyclePump when _vehicle != null:
            {
                WizBikeLeftBar.Value = activeEv.PumpLeft;
                WizBikeRightBar.Value = activeEv.PumpRight;
                WizBikeLeftPct.Text = $"{activeEv.PumpLeft * 100f:0}%";
                WizBikeRightPct.Text = $"{activeEv.PumpRight * 100f:0}%";
                WizBikeCadenceText.Text = $"Cadence: {activeEv.PumpCadenceHz:0.0} Hz";
                WizBikeOutBar.Value = activeEv.PumpPedalOut;
                WizBikeSprintTag.Foreground = activeEv.PumpSprint != 0 ? BrushSprintOn : BrushSprintOff;
                break;
            }
            case WizardStepKind.Pause when step.PauseRow != null:
                SetLiveButtonIndicator(IsChordListPressed(step.PauseRow.ChordText), step.PauseRow.ChordText);
                break;
            case WizardStepKind.Action when step.ActionRow != null:
                SetLiveButtonIndicator(activeEv.Valid != 0 && activeEv.IsActionActive(step.ActionRow.ActionId), step.ActionRow.ChordText);
                break;
        }
    }

    private void SetLiveButtonIndicator(bool pressed, string binding)
    {
        if (string.IsNullOrWhiteSpace(binding))
        {
            ButtonLiveIndicator.Background = BrushLiveIdleBg;
            ButtonLiveIndicator.BorderBrush = BrushLiveIdleBd;
            ButtonLiveIndicatorText.Foreground = BrushLiveIdleFg;
            ButtonLiveIndicatorText.Text = "Not bound yet — click Capture Button / POV or copy from another vehicle.";
        }
        else if (pressed)
        {
            ButtonLiveIndicator.Background = BrushLiveActiveBg;
            ButtonLiveIndicator.BorderBrush = BrushLiveActiveBd;
            ButtonLiveIndicatorText.Foreground = BrushLiveActiveFg;
            ButtonLiveIndicatorText.Text = $"✓ INPUT ACTIVE ({binding}) — TEST PASSED!";
        }
        else
        {
            ButtonLiveIndicator.Background = BrushLiveIdleBg;
            ButtonLiveIndicator.BorderBrush = BrushLiveIdleBd;
            ButtonLiveIndicatorText.Foreground = BrushLiveIdleFg;
            ButtonLiveIndicatorText.Text = $"Bound to [{binding}] — Press button / POV hat now to test live";
        }
    }

    private bool IsChordListPressed(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        foreach (string alt in raw.Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var tokens = alt.Split(new[] { '+', '&' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Length == 0) continue;
            bool allDown = true;
            foreach (string tk in tokens)
            {
                if (!IsTokenPressed(tk)) { allDown = false; break; }
            }
            if (allDown) return true;
        }
        return false;
    }

    private bool IsTokenPressed(string tok)
    {
        int colon = tok.IndexOf(':');
        if (colon <= 0) return false;
        if (!tok.StartsWith("D", StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(tok.AsSpan(1, colon - 1), out int slot) || slot < 0 || slot >= 16)
            return false;

        int rawIdx = _resolveSlotRaw($"D{slot}");
        if (rawIdx < 0 || rawIdx >= _devices.Count) return false;
        var st = _devices[rawIdx].State;
        if (st.Valid == 0) return false;

        string part = tok[(colon + 1)..].Trim();
        if (int.TryParse(part, out int b1) && b1 >= 1 && b1 <= 128)
            return st.Buttons != null && st.Buttons[b1 - 1] != 0;

        if (part.StartsWith("POV", StringComparison.OrdinalIgnoreCase) && part.Length >= 5 && char.IsDigit(part[3]))
        {
            int povIdx = part[3] - '0';
            if (povIdx < 0 || povIdx > 3 || st.Pov == null) return false;
            string dirStr = part[4..].TrimStart('_', '-');
            int curDir = DirectInputBridge.PovToDirIndex(st.Pov[povIdx]);
            if (curDir < 0) return false;
            int wantDir = Array.FindIndex(DirectInputBridge.PovTokenDirs,
                d => string.Equals(d, dirStr, StringComparison.OrdinalIgnoreCase));
            return curDir == wantDir;
        }
        return false;
    }

    private void DrawWizSteerLockArc(float steerRaw, float effSteer, float hwMaxDeg, float lockDeg)
    {
        WizSteerArcCanvas.Children.Clear();
        double cx = 40, cy = 40, r = 32;

        var ring = new Ellipse
        {
            Width = r * 2, Height = r * 2,
            Fill = new SolidColorBrush(Color.FromRgb(0x0D, 0x13, 0x1D)),
            Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
            StrokeThickness = 2.5
        };
        Canvas.SetLeft(ring, cx - r); Canvas.SetTop(ring, cy - r);
        WizSteerArcCanvas.Children.Add(ring);

        double halfLockRad = Math.Clamp(lockDeg * 0.5, 15.0, 175.0) * Math.PI / 180.0;
        foreach (int sgn in new[] { -1, 1 })
        {
            double ang = -Math.PI * 0.5 + sgn * halfLockRad;
            WizSteerArcCanvas.Children.Add(new Line
            {
                X1 = cx + Math.Cos(ang) * (r - 9),
                Y1 = cy + Math.Sin(ang) * (r - 9),
                X2 = cx + Math.Cos(ang) * r,
                Y2 = cy + Math.Sin(ang) * r,
                Stroke = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)),
                StrokeThickness = 2.2
            });
        }

        double hwAng = -Math.PI * 0.5 + Math.Clamp(steerRaw, -1f, 1f) * Math.Clamp(hwMaxDeg * 0.5, 45.0, 175.0) * Math.PI / 180.0;
        WizSteerArcCanvas.Children.Add(new Line
        {
            X1 = cx, Y1 = cy,
            X2 = cx + Math.Cos(hwAng) * (r - 8),
            Y2 = cy + Math.Sin(hwAng) * (r - 8),
            Stroke = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
            StrokeThickness = 2
        });

        double effAng = -Math.PI * 0.5 + Math.Clamp(effSteer, -1f, 1f) * (Math.PI * 0.48);
        WizSteerArcCanvas.Children.Add(new Line
        {
            X1 = cx, Y1 = cy,
            X2 = cx + Math.Cos(effAng) * (r - 3),
            Y2 = cy + Math.Sin(effAng) * (r - 3),
            Stroke = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)),
            StrokeThickness = 3
        });

        var hub = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)) };
        Canvas.SetLeft(hub, cx - 4); Canvas.SetTop(hub, cy - 4);
        WizSteerArcCanvas.Children.Add(hub);
    }

    private void DrawWizSingleAxisZones(float lever01)
    {
        WizSingleAxisCanvas.Children.Clear();
        if (_vehicle == null) return;
        double w = WizSingleAxisCanvas.ActualWidth > 20 ? WizSingleAxisCanvas.ActualWidth : 440;
        double h = 24;

        double lo = Math.Clamp(_vehicle.SingleAxisCenter - _vehicle.SingleAxisDeadband, 0.0, 1.0);
        double hi = Math.Clamp(_vehicle.SingleAxisCenter + _vehicle.SingleAxisDeadband, lo, 1.0);
        double xLo = lo * w;
        double xHi = hi * w;

        if (_vehicle.SingleAxisRevEnabled && xLo > 1)
        {
            var r = new Rectangle { Width = xLo, Height = h, Fill = new SolidColorBrush(Color.FromArgb(140, 239, 68, 68)) };
            Canvas.SetLeft(r, 0);
            WizSingleAxisCanvas.Children.Add(r);
        }

        var mid = new Rectangle { Width = Math.Max(2, xHi - xLo), Height = h, Fill = new SolidColorBrush(Color.FromArgb(140, 100, 116, 139)) };
        Canvas.SetLeft(mid, xLo);
        WizSingleAxisCanvas.Children.Add(mid);

        if (w - xHi > 1)
        {
            var fwd = new Rectangle { Width = w - xHi, Height = h, Fill = new SolidColorBrush(Color.FromArgb(140, 16, 185, 129)) };
            Canvas.SetLeft(fwd, xHi);
            WizSingleAxisCanvas.Children.Add(fwd);
        }

        if (_vehicle.SingleAxisRevEnabled && xLo > 28)
        {
            var lblRev = new TextBlock { Text = "REV", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xFE, 0xCA, 0xCA)) };
            Canvas.SetLeft(lblRev, 6);
            Canvas.SetTop(lblRev, 5);
            WizSingleAxisCanvas.Children.Add(lblRev);
        }

        var lblIdle = new TextBlock { Text = "IDLE", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
        Canvas.SetLeft(lblIdle, Math.Clamp(_vehicle.SingleAxisCenter * w - 12, 4, w - 30));
        Canvas.SetTop(lblIdle, 5);
        WizSingleAxisCanvas.Children.Add(lblIdle);

        if (w - xHi > 30)
        {
            var lblFwd = new TextBlock { Text = "FWD", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xA7, 0xF3, 0xD0)) };
            Canvas.SetLeft(lblFwd, Math.Max(xHi + 4, w - 30));
            Canvas.SetTop(lblFwd, 5);
            WizSingleAxisCanvas.Children.Add(lblFwd);
        }

        if (lever01 >= 0f)
        {
            double lx = Math.Clamp(lever01, 0f, 1f) * (w - 4);
            var caret = new Rectangle { Width = 4, Height = h, Fill = Brushes.White, RadiusX = 1.5, RadiusY = 1.5 };
            Canvas.SetLeft(caret, lx);
            WizSingleAxisCanvas.Children.Add(caret);
        }
    }

    private void DrawCurveGraph(AxisBindingRow ax, float liveOut)
    {
        WizCurveCanvas.Children.Clear();
        double w = 144, h = 100;
        double pad = 6;
        double gw = w - 2 * pad, gh = h - 2 * pad;

        WizCurveCanvas.Children.Add(new Rectangle
        {
            Width = gw, Height = gh,
            Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
            StrokeThickness = 1
        });
        Canvas.SetLeft(WizCurveCanvas.Children[^1], pad);
        Canvas.SetTop(WizCurveCanvas.Children[^1], pad);

        double dzW = Math.Clamp(ax.Deadzone, 0f, 0.9f) * gw;
        if (dzW > 0.5)
        {
            var dzRect = new Rectangle { Width = dzW, Height = gh, Fill = new SolidColorBrush(Color.FromArgb(65, 245, 158, 11)) };
            Canvas.SetLeft(dzRect, pad);
            Canvas.SetTop(dzRect, pad);
            WizCurveCanvas.Children.Add(dzRect);
        }

        WizCurveCanvas.Children.Add(new Line
        {
            X1 = pad, Y1 = pad + gh, X2 = pad + gw, Y2 = pad,
            Stroke = new SolidColorBrush(Color.FromRgb(0x28, 0x35, 0x48)),
            StrokeDashArray = new DoubleCollection { 3, 3 },
            StrokeThickness = 1
        });

        var poly = new Polyline { Stroke = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)), StrokeThickness = 2.2 };
        for (int i = 0; i <= 40; i++)
        {
            double x = i / 40.0;
            double y = 0.0;
            if (x > ax.Deadzone && ax.Deadzone < 0.99f)
            {
                double scaled = (x - ax.Deadzone) / (1.0 - ax.Deadzone);
                y = Math.Clamp(Math.Pow(Math.Clamp(scaled, 0.0, 1.0), ax.Curve) * ax.Sensitivity, 0.0, ax.MaxOutput);
            }
            poly.Points.Add(new Point(pad + x * gw, pad + gh - Math.Clamp(y, 0.0, 1.0) * gh));
        }
        WizCurveCanvas.Children.Add(poly);

        double magOut = Math.Clamp(Math.Abs(liveOut), 0f, 1f);
        if (ax.IsBound)
        {
            var dot = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99)) };
            double dotX = pad + Math.Min(1.0, magOut) * gw - 4;
            double dotY = pad + gh - magOut * gh - 4;
            Canvas.SetLeft(dot, Math.Clamp(dotX, 0, w - 8));
            Canvas.SetTop(dot, Math.Clamp(dotY, 0, h - 8));
            WizCurveCanvas.Children.Add(dot);
        }
    }

    private string FormatCapture(CaptureResult res)
    {
        int slot = _findOrAssignSlot(res.DeviceGuid, res.DeviceName);
        string tokA = res.IsPov
            ? DirectInputBridge.FormatFreeformPovToken(slot, res.PovIndex, res.PovDir)
            : DirectInputBridge.FormatFreeformButtonToken(slot, res.Button1);
        if (res.Kind == CaptureKind.ButtonChord)
        {
            string tokB = res.SecondIsPov
                ? DirectInputBridge.FormatFreeformPovToken(slot, res.SecondPovIndex, res.SecondPovDir)
                : DirectInputBridge.FormatFreeformButtonToken(slot, res.SecondButton1);
            return $"{tokA}+{tokB}";
        }
        return tokA;
    }

    private void BeginAxisCaptureInto(AxisBindingRow ax, string prompt)
    {
        _capture.BeginAxis(prompt, _devices, res =>
        {
            ax.DeviceSlot = _findOrAssignSlot(res.DeviceGuid, res.DeviceName);
            ax.AxisName = res.HotasAxisName;
            if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count)
                RefreshStepWithUiSync(_visibleSteps[_currentIndex]);
        });
    }

    private void WizardCapture_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex < 0 || _currentIndex >= _visibleSteps.Count) return;
        var step = _visibleSteps[_currentIndex];
        if (step.IsAxis && step.AxisRow != null)
        {
            BeginAxisCaptureInto(step.AxisRow, $"Move axis for [{step.Title}] on ANY controller");
        }
        else
        {
            _capture.BeginButtonOrPov($"Press ANY button or POV hat for [{step.Title}]", _devices, res =>
            {
                string tok = FormatCapture(res);
                if (step.IsPause && step.PauseRow != null) step.PauseRow.ChordText = tok;
                else if (step.ActionRow != null) step.ActionRow.ChordText = tok;
                RefreshStepWithUiSync(step);
            }, allowPov: true);
        }
    }

    private void WizardAddAltAxis_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex < 0 || _currentIndex >= _visibleSteps.Count || _vehicle == null) return;
        var step = _visibleSteps[_currentIndex];
        if (!step.IsAxis || step.AxisRow == null) return;
        var target = !step.AxisRow.IsBound ? step.AxisRow : _vehicle.AddAlternateAxis(step.AxisRow.SlotKey);
        if (target == null) return;
        BeginAxisCaptureInto(target, $"Move extra axis to ADD to [{step.Title}] on ANY controller");
    }

    private void WizardAddButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex < 0 || _currentIndex >= _visibleSteps.Count) return;
        var step = _visibleSteps[_currentIndex];
        if (step.StepKind is not (WizardStepKind.Action or WizardStepKind.Pause)) return;
        _capture.BeginButtonOrPov($"Press ANY button or POV hat to ADD to [{step.Title}]", _devices, res =>
        {
            string tok = FormatCapture(res);
            if (step.IsPause && step.PauseRow != null)
                step.PauseRow.ChordText = PeripheralsConfig.AppendChordToken(step.PauseRow.ChordText, tok);
            else if (step.ActionRow != null)
                step.ActionRow.ChordText = PeripheralsConfig.AppendChordToken(step.ActionRow.ChordText, tok);
            RefreshStepWithUiSync(step);
        }, allowPov: true);
    }

    private void WizardCaptureChord_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex < 0 || _currentIndex >= _visibleSteps.Count) return;
        var step = _visibleSteps[_currentIndex];
        if (step.StepKind is not (WizardStepKind.Action or WizardStepKind.Pause)) return;
        _capture.BeginButtonChord($"Hold 2 inputs together for [{step.Title}]", _devices, res =>
        {
            string tok = FormatCapture(res);
            if (step.IsPause && step.PauseRow != null) step.PauseRow.ChordText = tok;
            else if (step.ActionRow != null) step.ActionRow.ChordText = tok;
            RefreshStepWithUiSync(step);
        }, allowPov: true);
    }

    private void WizardClear_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex < 0 || _currentIndex >= _visibleSteps.Count) return;
        var step = _visibleSteps[_currentIndex];
        if (step.IsAxis && step.AxisRow != null)
        {
            if (_vehicle != null)
            {
                foreach (var alt in _vehicle.GetAxes(step.AxisRow.SlotKey).Where(a => a.IsAlternate).ToList())
                    _vehicle.RemoveAlternateAxis(alt);
            }
            step.AxisRow.Clear();
        }
        else if (step.IsPause && step.PauseRow != null) step.PauseRow.ChordText = "";
        else if (step.ActionRow != null) step.ActionRow.ChordText = "";
        RefreshStepWithUiSync(step);
    }

    private void WizardSwapAxis_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count && _visibleSteps[_currentIndex].AxisRow is { } ax)
        {
            (ax.MinRaw, ax.MaxRaw) = (ax.MaxRaw, ax.MinRaw);
            RefreshStepWithUiSync(_visibleSteps[_currentIndex]);
        }
    }

    private void AxisStateCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count &&
            _visibleSteps[_currentIndex].AxisRow is { } ax &&
            AxisStateCombo.SelectedItem is string s)
        {
            ax.StateMode = s;
            _iniDirty = true;
            _visibleSteps[_currentIndex].RefreshDisplay();
            SyncPinnedVisualizerMode(_visibleSteps[_currentIndex]);
        }
    }

    private void AxisCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count && _visibleSteps[_currentIndex].AxisRow is { } ax)
        {
            ax.Invert = AxisInvertCheck.IsChecked == true;
            _iniDirty = true;
        }
    }

    private void AxisSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents) return;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count && _visibleSteps[_currentIndex].AxisRow is { } ax)
        {
            ax.Deadzone = (float)WizDzSlider.Value;
            ax.Curve = (float)WizCurveSlider.Value;
            ax.Sensitivity = (float)WizSensSlider.Value;
            ax.MaxOutput = (float)WizMaxOutSlider.Value;
            _iniDirty = true;
            UpdateSliderTexts(ax);
            DrawCurveGraph(ax, 0f);
        }
    }

    // ---- OPTION PANEL HANDLERS ----
    private void WizSteerLockSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.SteerLockDegrees = (float)WizSteerLockSlider.Value;
        WizSteerSummaryText.Text = _vehicle.SteerLockSummary;
        _iniDirty = true;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count)
            _visibleSteps[_currentIndex].RefreshDisplay();
    }

    private void WizSteerPreset_Click(object sender, RoutedEventArgs e)
    {
        if (_vehicle != null && sender is Button b && b.Tag is string s &&
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float deg))
        {
            WizSteerLockSlider.Value = deg;
        }
    }

    private void WizDriveModeRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        if (sender == WizDriveArcadeRadio) _vehicle.DriveMode = DriveMode.Arcade;
        else if (sender == WizDriveAutoRadio) _vehicle.DriveMode = DriveMode.Automatic;
        else if (sender == WizDriveManualRadio) _vehicle.DriveMode = DriveMode.Manual;
        _iniDirty = true;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count)
            _visibleSteps[_currentIndex].RefreshDisplay();
        RebuildVisibleSteps();
    }

    private void WizBindSingleAxis_Click(object sender, RoutedEventArgs e)
    {
        var ax = _vehicle?.GetAxis("FlightThrottle");
        if (ax != null) BeginAxisCaptureInto(ax, "Move thruster / single-axis lever on ANY controller");
    }

    private void WizClearSingleAxis_Click(object sender, RoutedEventArgs e)
    {
        var ax = _vehicle?.GetAxis("FlightThrottle");
        if (ax == null) return;
        ax.Clear();
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count)
            RefreshStepWithUiSync(_visibleSteps[_currentIndex]);
    }

    private void WizSingleAxisOption_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.SingleAxisInvert = WizSingleAxisInvertCheck.IsChecked == true;
        _vehicle.SingleAxisRevEnabled = WizSingleAxisRevCheck.IsChecked == true;
        var ax = _vehicle.GetAxis("FlightThrottle");
        WizSingleAxisBindLabel.Text = (ax != null && ax.IsBound)
            ? $"{ax.DeviceTag}:{ax.AxisName}{(ax.Invert ? " (Inv)" : "")}"
            : "Unbound";
        _iniDirty = true;
    }

    private void WizSingleAxisSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.SingleAxisCenter = (float)WizSaCenterSlider.Value;
        _vehicle.SingleAxisDeadband = (float)WizSaDeadbandSlider.Value;
        _vehicle.SingleAxisFwdCurve = (float)WizSaFwdCurveSlider.Value;
        _vehicle.SingleAxisRevMax = (float)WizSaRevMaxSlider.Value;
        UpdateSingleAxisOptionTexts();
        _iniDirty = true;
    }

    private void WizBikePumpOption_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.BicyclePumpMode = WizBikePumpEnableCheck.IsChecked == true;
        _iniDirty = true;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count)
            _visibleSteps[_currentIndex].RefreshDisplay();
    }

    private void WizBindBikeLeft_Click(object sender, RoutedEventArgs e)
    {
        var ax = _vehicle?.GetAxis("PedalLeft");
        if (ax != null) BeginAxisCaptureInto(ax, "Press Left Foot pedal on ANY controller");
    }

    private void WizBindBikeRight_Click(object sender, RoutedEventArgs e)
    {
        var ax = _vehicle?.GetAxis("PedalRight");
        if (ax != null) BeginAxisCaptureInto(ax, "Press Right Foot pedal on ANY controller");
    }

    private void WizBikeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.BicyclePumpThreshold = (float)WizBikeThreshSlider.Value;
        _vehicle.BicyclePumpSprintCadence = (float)WizBikeSprintSlider.Value;
        _vehicle.BicyclePumpDecaySeconds = (float)WizBikeDecaySlider.Value;
        UpdateBikeOptionTexts();
        _iniDirty = true;
    }

    private void WizVtolOption_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.VtolUseHeliCurves = WizVtolHeliCheck.IsChecked == true;
        _iniDirty = true;
        if (_currentIndex >= 0 && _currentIndex < _visibleSteps.Count)
            _visibleSteps[_currentIndex].RefreshDisplay();
    }

    private void WizVtolSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents || _vehicle == null) return;
        _vehicle.VtolNozzleThreshold = (float)WizVtolNozzleSlider.Value;
        WizVtolNozzleVal.Text = $"{_vehicle.VtolNozzleThreshold:0.00}";
        _iniDirty = true;
    }

    private void ButtonBindingBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (_currentIndex < 0 || _currentIndex >= _visibleSteps.Count) return;
        var step = _visibleSteps[_currentIndex];
        if (step.IsPause && step.PauseRow != null) step.PauseRow.ChordText = ButtonBindingBox.Text;
        else if (step.ActionRow != null) step.ActionRow.ChordText = ButtonBindingBox.Text;
        _iniDirty = true;
        step.RefreshDisplay();
    }

    private void PrevStep_Click(object sender, RoutedEventArgs e) => SelectStep(_currentIndex - 1);
    private void SkipStep_Click(object sender, RoutedEventArgs e) => SelectStep(_currentIndex + 1 < _visibleSteps.Count ? _currentIndex + 1 : 0);

    private void SaveNext_Click(object sender, RoutedEventArgs e)
    {
        _saveAllCallback();
        if (_currentIndex + 1 >= _visibleSteps.Count) Close();
        else SelectStep(_currentIndex + 1);
    }

    private void SaveAndFinish_Click(object sender, RoutedEventArgs e)
    {
        _saveAllCallback();
        Close();
    }

    private void CancelCapture_Click(object sender, RoutedEventArgs e) => _capture.Cancel();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_capture.IsActive && _capture.HandleKeyDown(e.Key))
            e.Handled = true;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _timer.Stop();
        try { if (File.Exists(_tempIniPath)) File.Delete(_tempIniPath); } catch { }
    }
}
