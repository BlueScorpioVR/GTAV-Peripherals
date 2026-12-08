using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;

namespace GTAVPeripheralsManager;

public partial class VehicleTabControl : UserControl
{
    private VehicleProfileModel? _profile;
    private ICollectionView? _actionsView;
    private AxisBindingRow? _inspectedAxis;
    private bool _suppressInspectorSync;

    private static readonly SolidColorBrush BrushOkBg = new(Color.FromRgb(0x06, 0x4E, 0x3B));
    private static readonly SolidColorBrush BrushOkBd = new(Color.FromRgb(0x10, 0xB9, 0x81));
    private static readonly SolidColorBrush BrushOkFg = new(Color.FromRgb(0x6E, 0xE7, 0xB7));
    private static readonly SolidColorBrush BrushWarnBg = new(Color.FromRgb(0x45, 0x27, 0x08));
    private static readonly SolidColorBrush BrushWarnBd = new(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly SolidColorBrush BrushWarnFg = new(Color.FromRgb(0xFD, 0xE6, 0x8A));

    public VehicleKind VehicleKind { get; set; } = VehicleKind.Car;

    public event Action<AxisBindingRow>? AxisCaptureRequested;
    public event Action<ActionBindingRow, bool, bool>? ActionCaptureRequested;
    public event Action<VehicleKind, VehicleKind, bool>? CopyButtonsRequested;
    public event Action<VehicleProfileModel>? ClearVehicleRequested;
    public event Action<VehicleProfileModel>? GuidedSetupRequested;

    public VehicleTabControl()
    {
        InitializeComponent();

        CategoryFilterCombo.ItemsSource = new[]
        {
            "All Categories",
            "Weapons",
            "Aircraft / Hybrid",
            "Lights & Signals",
            "Features",
            "Transmission & Drive",
            "Bike & Dive",
            "Radio & Camera",
            "System & View",
            "Custom"
        };
        CategoryFilterCombo.SelectedIndex = 0;

        CopySourceCombo.ItemsSource = Enum.GetValues<VehicleKind>()
            .Select(k => new KeyValuePair<VehicleKind, string>(k, k.ToString()))
            .ToList();
        CopySourceCombo.DisplayMemberPath = "Value";
        CopySourceCombo.SelectedValuePath = "Key";
        CopySourceCombo.SelectedIndex = 0;
    }

    public void BindProfile(VehicleProfileModel profile)
    {
        if (_profile != null)
            _profile.PropertyChanged -= Profile_PropertyChanged;

        _profile = profile;
        DataContext = profile;
        VehicleKind = profile.Kind;
        _profile.PropertyChanged += Profile_PropertyChanged;

        VtolOptionsPanel.Visibility = profile.Kind == VehicleKind.Plane ? Visibility.Visible : Visibility.Collapsed;
        BicyclePumpCard.Visibility = profile.Kind == VehicleKind.Bicycle ? Visibility.Visible : Visibility.Collapsed;
        SteerLockCard.Visibility = profile.Kind is VehicleKind.Plane or VehicleKind.Helicopter
            ? Visibility.Collapsed
            : Visibility.Visible;
        DriveModePanel.Visibility = profile.SupportsDriveMode ? Visibility.Visible : Visibility.Collapsed;
        string grp = $"DriveMode_{profile.Kind}";
        DriveArcadeRadio.GroupName = grp;
        DriveAutoRadio.GroupName = grp;
        DriveManualRadio.GroupName = grp;

        if (CopySourceCombo.SelectedValue is VehicleKind cur && cur == profile.Kind)
            CopySourceCombo.SelectedValue = profile.Kind == VehicleKind.Car ? VehicleKind.Plane : VehicleKind.Car;

        _actionsView = CollectionViewSource.GetDefaultView(profile.Actions);
        if (_actionsView != null)
        {
            _actionsView.Filter = FilterActionRow;
            ActionsGrid.ItemsSource = _actionsView;
            _actionsView.Refresh();
        }

        if (profile.Axes.Count > 0)
            AxesGrid.SelectedIndex = 0;

        UpdateConflictSummary();
        RefreshGraphicalCards(default, 900f);
    }

    public void RefreshGraphicalCards(in PDI_VehicleEval ev, float hardwareLockDeg)
    {
        if (_profile == null) return;

        // 1. Steering Lock Arc Canvas
        if (SteerLockCard.Visibility == Visibility.Visible)
        {
            DrawSteeringLockArc(ev.SteerRaw, ev.Steer, hardwareLockDeg, _profile.SteerLockDegrees);
            SteerLiveRatioText.Text = ev.IsAxisActive(0)
                ? $"Hw: {ev.SteerRaw * (hardwareLockDeg * 0.5f):+0;-0;0}° -> Eff: {ev.Steer * 100f:+0;-0;0}%"
                : $"Ratio {(hardwareLockDeg / Math.Max(30f, _profile.SteerLockDegrees)):0.00}x (Hw {hardwareLockDeg:0}°)";
        }

        // 2. Single-Axis Combined Throttle + Brake/Reverse Bar
        var thrRow = _profile.GetAxis("FlightThrottle");
        SingleAxisBindLabel.Text = (thrRow != null && thrRow.IsBound)
            ? $"{thrRow.DeviceTag}:{thrRow.AxisName}{(thrRow.Invert ? " (Inv)" : "")}"
            : "Unbound";
        SingleAxisRevOutText.Text = $"REV {ev.BrakeDown * 100f:0}%";
        SingleAxisFwdOutText.Text = $"FWD {ev.ThrustUp * 100f:0}%";
        DrawSingleAxisZones(ev.IsAxisActive(8) ? ev.FlightLever : -1f);

        // 3. Bicycle 2-Pedal Alternating Pump
        if (BicyclePumpCard.Visibility == Visibility.Visible)
        {
            BikePumpLeftBar.Value = ev.PumpLeft;
            BikePumpRightBar.Value = ev.PumpRight;
            BikePumpLeftPct.Text = $"{ev.PumpLeft * 100f:0}%";
            BikePumpRightPct.Text = $"{ev.PumpRight * 100f:0}%";
            BikePumpCadenceText.Text = $"Cadence: {ev.PumpCadenceHz:0.0} Hz";
            BikePumpOutBar.Value = ev.PumpPedalOut;
            BikePumpSprintTag.Foreground = ev.PumpSprint != 0 ? BrushOkFg : new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B));
        }

        // 4. Selected Axis Curve Inspector
        if (_inspectedAxis != null)
        {
            float liveOut = 0f;
            if (ev.Valid != 0 && ev.Slots != null && _inspectedAxis.SlotId < ev.Slots.Length)
                liveOut = ev.Slots[_inspectedAxis.SlotId];
            DrawInspectorCurve(_inspectedAxis, liveOut);
        }
    }

    private void DrawSteeringLockArc(float steerRaw, float effSteer, float hwMaxDeg, float lockDeg)
    {
        SteerArcCanvas.Children.Clear();
        double cx = 40, cy = 40, r = 32;

        SteerArcCanvas.Children.Add(new Ellipse
        {
            Width = r * 2, Height = r * 2,
            Fill = new SolidColorBrush(Color.FromRgb(0x0D, 0x13, 0x1D)),
            Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
            StrokeThickness = 2.5
        });
        Canvas.SetLeft(SteerArcCanvas.Children[^1], cx - r);
        Canvas.SetTop(SteerArcCanvas.Children[^1], cy - r);

        // Full-lock limit ticks around top (-lockHalf .. +lockHalf)
        double halfLockRad = Math.Clamp(lockDeg * 0.5, 15.0, 175.0) * Math.PI / 180.0;
        foreach (int sgn in new[] { -1, 1 })
        {
            double ang = -Math.PI * 0.5 + sgn * halfLockRad;
            SteerArcCanvas.Children.Add(new Line
            {
                X1 = cx + Math.Cos(ang) * (r - 9),
                Y1 = cy + Math.Sin(ang) * (r - 9),
                X2 = cx + Math.Cos(ang) * r,
                Y2 = cy + Math.Sin(ang) * r,
                Stroke = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)),
                StrokeThickness = 2.2
            });
        }

        // Hardware wheel position pointer (muted blue)
        double hwAng = -Math.PI * 0.5 + Math.Clamp(steerRaw, -1f, 1f) * Math.Clamp(hwMaxDeg * 0.5, 45.0, 175.0) * Math.PI / 180.0;
        SteerArcCanvas.Children.Add(new Line
        {
            X1 = cx, Y1 = cy,
            X2 = cx + Math.Cos(hwAng) * (r - 8),
            Y2 = cy + Math.Sin(hwAng) * (r - 8),
            Stroke = new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
            StrokeThickness = 2
        });

        // Scaled effective output needle (bright cyan)
        double effAng = -Math.PI * 0.5 + Math.Clamp(effSteer, -1f, 1f) * (Math.PI * 0.48);
        SteerArcCanvas.Children.Add(new Line
        {
            X1 = cx, Y1 = cy,
            X2 = cx + Math.Cos(effAng) * (r - 3),
            Y2 = cy + Math.Sin(effAng) * (r - 3),
            Stroke = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)),
            StrokeThickness = 3
        });

        var hub = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)) };
        Canvas.SetLeft(hub, cx - 4); Canvas.SetTop(hub, cy - 4);
        SteerArcCanvas.Children.Add(hub);
    }

    private void DrawSingleAxisZones(float lever01)
    {
        SingleAxisZoneCanvas.Children.Clear();
        if (_profile == null) return;
        double w = SingleAxisZoneCanvas.ActualWidth > 20 ? SingleAxisZoneCanvas.ActualWidth : 340;
        double h = 24;

        double lo = Math.Clamp(_profile.SingleAxisCenter - _profile.SingleAxisDeadband, 0.0, 1.0);
        double hi = Math.Clamp(_profile.SingleAxisCenter + _profile.SingleAxisDeadband, lo, 1.0);
        double xLo = lo * w;
        double xHi = hi * w;

        // Reverse/Airbrake left zone
        if (_profile.SingleAxisRevEnabled && xLo > 1)
        {
            var r = new Rectangle { Width = xLo, Height = h, Fill = new SolidColorBrush(Color.FromArgb(140, 239, 68, 68)) };
            Canvas.SetLeft(r, 0);
            SingleAxisZoneCanvas.Children.Add(r);
        }

        // Idle Deadband middle
        var mid = new Rectangle { Width = Math.Max(2, xHi - xLo), Height = h, Fill = new SolidColorBrush(Color.FromArgb(140, 100, 116, 139)) };
        Canvas.SetLeft(mid, xLo);
        SingleAxisZoneCanvas.Children.Add(mid);

        // Forward right zone
        if (w - xHi > 1)
        {
            var fwd = new Rectangle { Width = w - xHi, Height = h, Fill = new SolidColorBrush(Color.FromArgb(140, 16, 185, 129)) };
            Canvas.SetLeft(fwd, xHi);
            SingleAxisZoneCanvas.Children.Add(fwd);
        }

        // Zone Labels
        if (_profile.SingleAxisRevEnabled && xLo > 28)
        {
            var lblRev = new TextBlock { Text = "REV", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xFE, 0xCA, 0xCA)) };
            Canvas.SetLeft(lblRev, 6);
            Canvas.SetTop(lblRev, 5);
            SingleAxisZoneCanvas.Children.Add(lblRev);
        }

        var lblIdle = new TextBlock { Text = "IDLE", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
        Canvas.SetLeft(lblIdle, Math.Clamp(_profile.SingleAxisCenter * w - 12, 4, w - 30));
        Canvas.SetTop(lblIdle, 5);
        SingleAxisZoneCanvas.Children.Add(lblIdle);

        if (w - xHi > 30)
        {
            var lblFwd = new TextBlock { Text = "FWD", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0xA7, 0xF3, 0xD0)) };
            Canvas.SetLeft(lblFwd, Math.Max(xHi + 4, w - 30));
            Canvas.SetTop(lblFwd, 5);
            SingleAxisZoneCanvas.Children.Add(lblFwd);
        }

        // Live Lever Marker
        if (lever01 >= 0f)
        {
            double lx = Math.Clamp(lever01, 0f, 1f) * (w - 4);
            var caret = new Rectangle { Width = 4, Height = h, Fill = Brushes.White, RadiusX = 1.5, RadiusY = 1.5 };
            Canvas.SetLeft(caret, lx);
            SingleAxisZoneCanvas.Children.Add(caret);
        }
    }

    private void DrawInspectorCurve(AxisBindingRow ax, float liveOut)
    {
        InspectorCurveCanvas.Children.Clear();
        double w = 114, h = 84, pad = 5;
        double gw = w - 2 * pad, gh = h - 2 * pad;

        var border = new Rectangle { Width = gw, Height = gh, Stroke = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)), StrokeThickness = 1 };
        Canvas.SetLeft(border, pad); Canvas.SetTop(border, pad);
        InspectorCurveCanvas.Children.Add(border);

        double dzW = Math.Clamp(ax.Deadzone, 0f, 0.9f) * gw;
        if (dzW > 0.5)
        {
            var dz = new Rectangle { Width = dzW, Height = gh, Fill = new SolidColorBrush(Color.FromArgb(65, 245, 158, 11)) };
            Canvas.SetLeft(dz, pad); Canvas.SetTop(dz, pad);
            InspectorCurveCanvas.Children.Add(dz);
        }

        var poly = new Polyline { Stroke = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)), StrokeThickness = 2.0 };
        for (int i = 0; i <= 32; i++)
        {
            double x = i / 32.0;
            double y = 0.0;
            if (x > ax.Deadzone && ax.Deadzone < 0.99f)
            {
                double scaled = (x - ax.Deadzone) / (1.0 - ax.Deadzone);
                y = Math.Clamp(Math.Pow(Math.Clamp(scaled, 0.0, 1.0), ax.Curve) * ax.Sensitivity, 0.0, ax.MaxOutput);
            }
            poly.Points.Add(new Point(pad + x * gw, pad + gh - Math.Clamp(y, 0.0, 1.0) * gh));
        }
        InspectorCurveCanvas.Children.Add(poly);

        if (ax.IsBound)
        {
            double m = Math.Clamp(Math.Abs(liveOut), 0f, 1f);
            var dot = new Ellipse { Width = 7, Height = 7, Fill = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99)) };
            Canvas.SetLeft(dot, Math.Clamp(pad + m * gw - 3.5, 0, w - 7));
            Canvas.SetTop(dot, Math.Clamp(pad + gh - m * gh - 3.5, 0, h - 7));
            InspectorCurveCanvas.Children.Add(dot);
        }
    }

    private void AxesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AxesGrid.SelectedItem is not AxisBindingRow row) return;
        _inspectedAxis = row;
        _suppressInspectorSync = true;
        try
        {
            InspectorTitleText.Text = $"{row.DisplayName} ({(row.IsBound ? $"{row.DeviceTag}:{row.AxisName}" : "Unbound")})";
            InspDzSlider.Value = row.Deadzone;
            InspCurveSlider.Value = row.Curve;
            InspSensSlider.Value = row.Sensitivity;
            InspMaxSlider.Value = row.MaxOutput;
            InspInvertCheck.IsChecked = row.Invert;
            UpdateInspectorTexts(row);
            DrawInspectorCurve(row, 0f);
        }
        finally
        {
            _suppressInspectorSync = false;
        }
    }

    private void UpdateInspectorTexts(AxisBindingRow row)
    {
        InspDzVal.Text = $"{row.Deadzone:0.00}";
        InspCurveVal.Text = $"{row.Curve:0.00}";
        InspSensVal.Text = $"{row.Sensitivity:0.00}";
        InspMaxVal.Text = $"{row.MaxOutput:0.00}";
    }

    private void InspSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressInspectorSync || _inspectedAxis == null) return;
        _inspectedAxis.Deadzone = (float)InspDzSlider.Value;
        _inspectedAxis.Curve = (float)InspCurveSlider.Value;
        _inspectedAxis.Sensitivity = (float)InspSensSlider.Value;
        _inspectedAxis.MaxOutput = (float)InspMaxSlider.Value;
        UpdateInspectorTexts(_inspectedAxis);
        DrawInspectorCurve(_inspectedAxis, 0f);
    }

    private void InspInvert_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressInspectorSync || _inspectedAxis == null) return;
        _inspectedAxis.Invert = InspInvertCheck.IsChecked == true;
    }

    private void InspectorCapture_Click(object sender, RoutedEventArgs e)
    {
        if (_inspectedAxis != null) AxisCaptureRequested?.Invoke(_inspectedAxis);
    }

    private void InspSwap_Click(object sender, RoutedEventArgs e)
    {
        if (_inspectedAxis != null) (_inspectedAxis.MinRaw, _inspectedAxis.MaxRaw) = (_inspectedAxis.MaxRaw, _inspectedAxis.MinRaw);
    }

    private void InspClear_Click(object sender, RoutedEventArgs e) => _inspectedAxis?.Clear();

    private void SteerLockPreset_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null && sender is Button b && b.Tag is string s &&
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float deg))
        {
            _profile.SteerLockDegrees = deg;
        }
    }

    private void BindSingleAxis_Click(object sender, RoutedEventArgs e)
    {
        var row = _profile?.GetAxis("FlightThrottle");
        if (row != null) AxisCaptureRequested?.Invoke(row);
    }

    private void ClearSingleAxis_Click(object sender, RoutedEventArgs e) => _profile?.GetAxis("FlightThrottle")?.Clear();

    private void BindBikeLeft_Click(object sender, RoutedEventArgs e)
    {
        var row = _profile?.GetAxis("PedalLeft");
        if (row != null) AxisCaptureRequested?.Invoke(row);
    }

    private void BindBikeRight_Click(object sender, RoutedEventArgs e)
    {
        var row = _profile?.GetAxis("PedalRight");
        if (row != null) AxisCaptureRequested?.Invoke(row);
    }

    private void GuidedSetup_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null) GuidedSetupRequested?.Invoke(_profile);
    }

    private void Profile_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(VehicleProfileModel.ConflictCount) or nameof(VehicleProfileModel.HasConflicts))
            UpdateConflictSummary();
        else if (e.PropertyName == nameof(VehicleProfileModel.SingleAxisInvert) &&
                 _inspectedAxis != null &&
                 string.Equals(_inspectedAxis.SlotKey, "FlightThrottle", StringComparison.OrdinalIgnoreCase))
        {
            _suppressInspectorSync = true;
            try
            {
                InspInvertCheck.IsChecked = _inspectedAxis.Invert;
            }
            finally
            {
                _suppressInspectorSync = false;
            }
        }
    }

    private void UpdateConflictSummary()
    {
        if (_profile == null) return;
        bool warn = _profile.HasConflicts;
        ConflictSummaryBadge.Background = warn ? BrushWarnBg : BrushOkBg;
        ConflictSummaryBadge.BorderBrush = warn ? BrushWarnBd : BrushOkBd;
        ConflictSummaryText.Foreground = warn ? BrushWarnFg : BrushOkFg;
        ConflictSummaryText.Text = warn ? _profile.ConflictBadgeText : "✓ No conflicts";
    }

    private bool FilterActionRow(object obj)
    {
        if (obj is not ActionBindingRow row) return false;
        if (BoundOnlyCheck.IsChecked == true && string.IsNullOrWhiteSpace(row.ChordText))
            return false;

        if (CategoryFilterCombo.SelectedItem is string cat &&
            cat != "All Categories" &&
            !string.Equals(row.Category, cat, StringComparison.OrdinalIgnoreCase))
            return false;

        string q = (SearchBox.Text ?? "").Trim();
        if (!string.IsNullOrEmpty(q))
        {
            return row.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                   row.ActionKey.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                   row.ChordText.Contains(q, StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    private void FilterChanged(object sender, EventArgs e) => _actionsView?.Refresh();

    private void CaptureAxis_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is AxisBindingRow row) AxisCaptureRequested?.Invoke(row);
    }

    private void AddAlternateAxis_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null && (sender as Button)?.Tag is AxisBindingRow row)
        {
            var extra = _profile.AddAlternateAxis(row.SlotKey);
            if (extra != null)
            {
                AxesGrid.SelectedItem = extra;
                AxisCaptureRequested?.Invoke(extra);
            }
        }
    }

    private void RemoveAlternateAxis_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null && (sender as Button)?.Tag is AxisBindingRow row)
        {
            _profile.RemoveAlternateAxis(row);
        }
    }

    private void SwapAxisRange_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is AxisBindingRow row) (row.MinRaw, row.MaxRaw) = (row.MaxRaw, row.MinRaw);
    }

    private void ClearAxis_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is AxisBindingRow row) row.Clear();
    }

    private void CaptureAction_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is ActionBindingRow row) ActionCaptureRequested?.Invoke(row, false, false);
    }

    private void AddAction_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is ActionBindingRow row) ActionCaptureRequested?.Invoke(row, false, true);
    }

    private void CaptureActionChord_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is ActionBindingRow row) ActionCaptureRequested?.Invoke(row, true, false);
    }

    private void ClearAction_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is ActionBindingRow row) row.ChordText = "";
    }

    private void CopyCommon_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null && CopySourceCombo.SelectedValue is VehicleKind src) CopyButtonsRequested?.Invoke(src, _profile.Kind, true);
    }

    private void CopyAll_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null && CopySourceCombo.SelectedValue is VehicleKind src) CopyButtonsRequested?.Invoke(src, _profile.Kind, false);
    }

    private void ClearVehicle_Click(object sender, RoutedEventArgs e)
    {
        if (_profile != null) ClearVehicleRequested?.Invoke(_profile);
    }
}
