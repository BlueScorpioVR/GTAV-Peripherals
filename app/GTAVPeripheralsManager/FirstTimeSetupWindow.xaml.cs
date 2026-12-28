using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GTAVPeripheralsManager.Services;

namespace GTAVPeripheralsManager;

public enum FirstTimeSetupOutcome
{
    Skipped = 0,
    AppliedOnly = 1,
    LaunchFfbWizard = 2,
    LaunchGuidedSetup = 3
}

public partial class FirstTimeSetupWindow : Window
{
    public FirstTimeSetupOutcome Outcome { get; private set; } = FirstTimeSetupOutcome.Skipped;
    public RigSetupMode SelectedRigMode { get; private set; } = RigSetupMode.WheelAndHotas;
    public string SelectedWheelPresetId { get; private set; } = "wheel_keep";
    public string SelectedHotasPresetId { get; private set; } = "hotas_keep";

    public FirstTimeSetupWindow(
        string badge,
        string title,
        string subtitle,
        IReadOnlyList<(string Name, string Guid, bool HasFfb)> connectedDevices,
        bool defaultToDetectedPresets)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ThemeService.ApplyWindowTitleBarTheme(this);

        ReasonBadgeText.Text = badge;
        HeaderTitleText.Text = title;
        HeaderSubText.Text = subtitle;

        PopulateDetectedChips(connectedDevices);

        WheelPresetCombo.ItemsSource = HardwarePresetCatalog.WheelPresets;
        HotasPresetCombo.ItemsSource = HardwarePresetCatalog.HotasPresets;

        var detectedWheel = HardwarePresetCatalog.DetectMatchingWheelPreset(connectedDevices.Select(d => d.Name));
        var detectedHotas = HardwarePresetCatalog.DetectMatchingHotasPreset(connectedDevices.Select(d => d.Name));

        if (defaultToDetectedPresets)
        {
            bool nonePluggedIn = connectedDevices.Count == 0;
            WheelPresetCombo.SelectedItem = detectedWheel ?? (nonePluggedIn ? HardwarePresetCatalog.WheelPresets[1] : HardwarePresetCatalog.WheelPresets[0]);
            HotasPresetCombo.SelectedItem = detectedHotas ?? (nonePluggedIn ? HardwarePresetCatalog.HotasPresets[1] : HardwarePresetCatalog.HotasPresets[0]);

            if ((detectedWheel != null || connectedDevices.Any(d => d.HasFfb)) && detectedHotas == null)
                RigWheelOnlyRadio.IsChecked = true;
            else if (detectedHotas != null && detectedWheel == null && !connectedDevices.Any(d => d.HasFfb))
                RigHotasOnlyRadio.IsChecked = true;
        }
        else
        {
            WheelPresetCombo.SelectedItem = detectedWheel ?? HardwarePresetCatalog.WheelPresets[0];
            HotasPresetCombo.SelectedItem = detectedHotas ?? HardwarePresetCatalog.HotasPresets[0];
        }

        UpdateNotesAndEnableState();
    }

    private void PopulateDetectedChips(IReadOnlyList<(string Name, string Guid, bool HasFfb)> connectedDevices)
    {
        DetectedDevicesWrap.Children.Clear();
        if (connectedDevices.Count == 0)
        {
            DetectedDevicesWrap.Children.Add(new TextBlock
            {
                Text = "No DirectInput controllers currently plugged in — you can still pre-select a starter preset below.",
                Foreground = ThemeService.GetBrush("TextMuted", Colors.Gray),
                FontSize = 11.5
            });
            return;
        }

        foreach (var dev in connectedDevices)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = ThemeService.GetBrush("AccentGreen", Color.FromRgb(0x34, 0xA8, 0x53)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = dev.Name,
                FontWeight = FontWeights.SemiBold,
                FontSize = 11.5,
                Foreground = ThemeService.GetBrush("TextPrimary", Colors.White)
            });
            if (dev.HasFfb)
            {
                sp.Children.Add(new TextBlock
                {
                    Text = " [FFB]",
                    FontFamily = new FontFamily("Consolas"),
                    FontWeight = FontWeights.Bold,
                    FontSize = 10.5,
                    Foreground = ThemeService.GetBrush("AccentBlue", Color.FromRgb(0x42, 0x85, 0xF4))
                });
            }

            DetectedDevicesWrap.Children.Add(new Border
            {
                Background = ThemeService.GetBrush("TintGreenBg", Colors.Transparent),
                BorderBrush = ThemeService.GetBrush("AccentGreen", Color.FromRgb(0x34, 0xA8, 0x53)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 3, 10, 3),
                Margin = new Thickness(0, 0, 6, 4),
                Child = sp
            });
        }
    }

    private void RigMode_Changed(object sender, RoutedEventArgs e) => UpdateNotesAndEnableState();
    private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateNotesAndEnableState();

    private void UpdateNotesAndEnableState()
    {
        if (WheelPresetCombo == null || HotasPresetCombo == null) return;

        SelectedRigMode = RigWheelOnlyRadio.IsChecked == true
            ? RigSetupMode.WheelOnly
            : (RigHotasOnlyRadio.IsChecked == true ? RigSetupMode.HotasOnly : RigSetupMode.WheelAndHotas);

        bool wheelActive = SelectedRigMode != RigSetupMode.HotasOnly;
        bool hotasActive = SelectedRigMode != RigSetupMode.WheelOnly;
        WheelPresetRow.Opacity = wheelActive ? 1.0 : 0.45;
        HotasPresetRow.Opacity = hotasActive ? 1.0 : 0.45;
        WheelPresetCombo.IsEnabled = wheelActive;
        HotasPresetCombo.IsEnabled = hotasActive;

        if (WheelPresetCombo.SelectedItem is HardwarePresetInfo wp)
        {
            SelectedWheelPresetId = wp.Id;
            WheelPresetNote.Text = $"[{wp.Badge}] {wp.Subtitle}";
        }
        if (HotasPresetCombo.SelectedItem is HardwarePresetInfo hp)
        {
            SelectedHotasPresetId = hp.Id;
            HotasPresetNote.Text = $"[{hp.Badge}] {hp.Subtitle}";
        }
    }

    private void Skip_Click(object sender, RoutedEventArgs e)
    {
        Outcome = FirstTimeSetupOutcome.Skipped;
        DialogResult = false;
    }

    private void ApplyOnly_Click(object sender, RoutedEventArgs e)
    {
        UpdateNotesAndEnableState();
        Outcome = FirstTimeSetupOutcome.AppliedOnly;
        DialogResult = true;
    }

    private void ApplyAndFfbWizard_Click(object sender, RoutedEventArgs e)
    {
        UpdateNotesAndEnableState();
        Outcome = FirstTimeSetupOutcome.LaunchFfbWizard;
        DialogResult = true;
    }

    private void ApplyAndGuidedSetup_Click(object sender, RoutedEventArgs e)
    {
        UpdateNotesAndEnableState();
        Outcome = FirstTimeSetupOutcome.LaunchGuidedSetup;
        DialogResult = true;
    }
}
