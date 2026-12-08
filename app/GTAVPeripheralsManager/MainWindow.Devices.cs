// ============================================================================
// MainWindow.Devices.cs
// Live DirectInput polling (60 Hz), hardware device cards, D0..D15 slot
// status badges, live input event log, and vehicle visualizer evaluation.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;
using GTAVPeripheralsManager.Services;
using Microsoft.Win32;

namespace GTAVPeripheralsManager;
public partial class MainWindow
{
    // ------------------------------------------------------------------------
    // DirectInput Polling & Live Freeform Visualization
    // ------------------------------------------------------------------------
    private void PollTimer_Tick(object? sender, EventArgs e)
    {
        DirectInputBridge.PDI_PollAll();
        RefreshDevicesSnapshot();

        for (int i = 0; i < _devices.Count; i++)
            DetectLiveEvents(i, _devices[i].Info, _devices[i].State);

        _capture.Tick(_devices);
        UpdateCaptureBanner();
        UpdateLiveTesterUI();
    }

    private void RefreshDevicesSnapshot()
    {
        int count = DirectInputBridge.PDI_GetDeviceCount();
        _devices.Clear();
        var sigParts = new List<string>(count);
        for (int i = 0; i < count; i++)
        {
            if (DirectInputBridge.PDI_GetDeviceInfo(i, out var info) != 0)
            {
                DirectInputBridge.PDI_GetDeviceState(i, out var st);
                _devices.Add((info, st));
                sigParts.Add($"{info.GuidStr}:{info.Connected}:{info.NumButtons}:{info.AxisMask}");
            }
        }

        string sig = string.Join("|", sigParts);
        if (sig != _deviceSignature)
        {
            _deviceSignature = sig;
            RebuildAllDeviceHosts();
        }
        UpdateDeviceSlotStatuses();
        UpdateHeaderBadges();
    }

    private int ResolveDeviceSlotRawIndex(int slot)
    {
        var d = Peripherals.Devices[slot];
        string g = (d.Guid ?? "").Trim();
        string n = (d.Name ?? "").Trim();
        for (int i = 0; i < _devices.Count; i++)
        {
            if (_devices[i].Info.Connected == 0) continue;
            if (!string.IsNullOrEmpty(g) && string.Equals(_devices[i].Info.GuidStr, g, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        for (int i = 0; i < _devices.Count; i++)
        {
            if (_devices[i].Info.Connected == 0) continue;
            if (!string.IsNullOrEmpty(n) &&
                (_devices[i].Info.ProductName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
                 _devices[i].Info.InstanceName.Contains(n, StringComparison.OrdinalIgnoreCase)))
                return i;
        }
        return -1;
    }

    private void UpdateDeviceSlotStatuses()
    {
        foreach (var slot in Peripherals.Devices)
        {
            int raw = ResolveDeviceSlotRawIndex(slot.SlotIndex);
            if (raw >= 0)
            {
                slot.IsConnected = true;
                slot.LiveStatus = $"Connected [#{raw}] {_devices[raw].Info.ProductName}";
            }
            else
            {
                slot.IsConnected = false;
                slot.LiveStatus = string.IsNullOrWhiteSpace(slot.Name) && string.IsNullOrWhiteSpace(slot.Guid)
                    ? "(Unassigned)"
                    : "Waiting / disconnected";
            }
        }
    }

    private void UpdateHeaderBadges()
    {
        static void SetBadge(Border bd, TextBlock txt, DeviceSlotModel slot, bool isConnected, string label)
        {
            bd.Background = isConnected ? BrushBadgeOkBg : BrushBadgeMissBg;
            bd.BorderBrush = isConnected ? BrushBadgeOkBd : BrushBadgeMissBd;
            txt.Text = label;
        }

        var d0 = Peripherals.Devices[0];
        var d1 = Peripherals.Devices[1];
        SetBadge(D0Badge, D0BadgeText, d0, d0.IsConnected,
            d0.IsConnected ? $"D0: {ShortName(d0.Name)}" : $"D0: {(string.IsNullOrWhiteSpace(d0.Name) ? "Empty" : d0.Name)} (Off)");
        SetBadge(D1Badge, D1BadgeText, d1, d1.IsConnected,
            d1.IsConnected ? $"D1: {ShortName(d1.Name)}" : $"D1: {(string.IsNullOrWhiteSpace(d1.Name) ? "Empty" : d1.Name)} (Off)");

        int extraConn = Peripherals.Devices.Skip(2).Count(d => d.IsConnected);
        if (extraConn > 0)
        {
            DExtraBadge.Visibility = Visibility.Visible;
            DExtraBadgeText.Text = $"+{extraConn} more";
        }
        else
        {
            DExtraBadge.Visibility = Visibility.Collapsed;
        }
    }

    private static string ShortName(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "Ready";
        return s.Length <= 22 ? s : s[..20] + "..";
    }

    private void RebuildAllDeviceHosts()
    {
        DevicesHost.Children.Clear();
        _allDeviceCards.Clear();

        if (_devices.Count == 0)
        {
            DevicesHost.Children.Add(new Border
            {
                Background = BrushBadgeMissBg,
                BorderBrush = BrushBadgeMissBd,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(12),
                Child = new TextBlock { Text = "No DirectInput controllers detected. Plug in your wheel/HOTAS/gamepad and click Rescan Devices." }
            });
        }
        else
        {
            for (int i = 0; i < _devices.Count; i++)
                AddDeviceCardToHost(DevicesHost, i, _devices[i].Info);
        }

        var items = _devices.Select((d, idx) => new ConnectedDeviceOption { Index = idx, Info = d.Info }).ToList();
        DeviceSlotConnectedCombo.ItemsSource = items;
        if (items.Count > 0 && DeviceSlotConnectedCombo.SelectedIndex < 0)
            DeviceSlotConnectedCombo.SelectedIndex = 0;
    }

    private void AddDeviceCardToHost(Panel host, int diIdx, PDI_DeviceInfo info)
    {
        var card = new DeviceCardRefs { DeviceIndex = diIdx, Info = info };
        var rootPanel = new StackPanel();

        var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
        var title = new TextBlock { Text = $"[{diIdx}] {info.ProductName}", FontWeight = FontWeights.Bold, FontSize = 13 };
        var meta = new TextBlock
        {
            Text = $"Buttons: {info.NumButtons}  POVs: {info.NumPovs}",
            Foreground = BrushMuted,
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(meta, Dock.Right);
        headerDock.Children.Add(meta);
        headerDock.Children.Add(title);
        rootPanel.Children.Add(headerDock);

        rootPanel.Children.Add(new TextBlock
        {
            Text = $"GUID: {info.GuidStr}",
            Foreground = BrushMuted,
            FontSize = 10.5,
            Margin = new Thickness(0, 0, 0, 6)
        });

        for (int a = 0; a < 8; a++)
        {
            if ((info.AxisMask & (1 << a)) == 0) continue;
            var row = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });

            var nameTxt = new TextBlock { Text = DirectInputBridge.HotasAxisNames[a], FontSize = 11, Foreground = Brushes.LightSteelBlue };
            var bar = new ProgressBar { Minimum = 0, Maximum = 65535, Value = 32767, Height = 11, Margin = new Thickness(6, 0, 8, 0) };
            var valTxt = new TextBlock { Text = "raw 32767 (+0.00)", FontFamily = new FontFamily("Consolas"), FontSize = 11 };

            Grid.SetColumn(nameTxt, 0);
            Grid.SetColumn(bar, 1);
            Grid.SetColumn(valTxt, 2);
            row.Children.Add(nameTxt);
            row.Children.Add(bar);
            row.Children.Add(valTxt);
            rootPanel.Children.Add(row);

            card.AxisBars[a] = bar;
            card.AxisLabels[a] = valTxt;
        }

        if (info.NumPovs > 0)
        {
            card.PovText = new TextBlock
            {
                Text = "POV0: centered",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                Margin = new Thickness(0, 3, 0, 4),
                Foreground = new SolidColorBrush(Color.FromRgb(0x93, 0xC5, 0xFD))
            };
            rootPanel.Children.Add(card.PovText);
        }

        int btnCount = Math.Clamp(info.NumButtons, 0, 128);
        if (btnCount > 0)
        {
            var wrap = new WrapPanel();
            card.ButtonPills = new Border[btnCount];
            card.ButtonLabels = new TextBlock[btnCount];
            for (int b = 0; b < btnCount; b++)
            {
                int capturedIdx = diIdx;
                int capturedBtn0 = b;
                var capturedInfo = info;

                var lbl = new TextBlock
                {
                    Text = $"{b + 1}",
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var pill = new Border
                {
                    Width = 30,
                    Height = 22,
                    Margin = new Thickness(0, 0, 3, 3),
                    CornerRadius = new CornerRadius(4),
                    Background = BrushBtnIdle,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand,
                    Child = lbl
                };
                pill.MouseLeftButtonDown += (_, _) => _capture.CompleteFromClickedButton(capturedIdx, capturedInfo, capturedBtn0);
                wrap.Children.Add(pill);
                card.ButtonPills[b] = pill;
                card.ButtonLabels[b] = lbl;
            }
            rootPanel.Children.Add(wrap);
        }

        host.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x18, 0x21, 0x2F)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x3C, 0x52)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 8),
            Child = rootPanel
        });
        _allDeviceCards.Add(card);
    }

    private void UpdateLiveTesterUI()
    {
        foreach (var card in _allDeviceCards)
        {
            if (card.DeviceIndex >= _devices.Count) continue;
            var (info, st) = _devices[card.DeviceIndex];
            if (st.Valid == 0) continue;

            for (int a = 0; a < 8; a++)
            {
                if (card.AxisBars[a] != null && st.Raw65k != null)
                {
                    card.AxisBars[a]!.Value = st.Raw65k[a];
                    card.AxisLabels[a]!.Text = $"raw {st.Raw65k[a],5} ({st.Norm[a]:+0.00;-0.00;0.00})";
                }
            }

            if (card.PovText != null && st.Pov != null)
            {
                var povParts = new List<string>();
                for (int p = 0; p < Math.Min(4, info.NumPovs); p++)
                {
                    int dir = DirectInputBridge.PovToDirIndex(st.Pov[p]);
                    povParts.Add(dir >= 0 ? $"POV{p}:{DirectInputBridge.PovTokenDirs[dir]}" : $"POV{p}:center");
                }
                card.PovText.Text = string.Join("  |  ", povParts);
            }

            for (int b = 0; b < card.ButtonPills.Length; b++)
            {
                bool down = st.Buttons != null && st.Buttons[b] != 0;
                card.ButtonPills[b].Background = down ? BrushBtnActive : BrushBtnIdle;
                card.ButtonLabels[b].Foreground = down ? Brushes.White : BrushMuted;
            }
        }

        if (_previewDirty || (_previewTickCounter++ % 30 == 0))
        {
            _previewDirty = false;
            try { Peripherals.Save(_previewIniPath); } catch { }
        }

        // Evaluate all vehicle visualizers via unified C++ core (FreeformCore.h)
        int carState = CarViz.IsCarAirPreview ? 2 : 0; // Air vs Always
        DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Car, carState, 0, out var carEv);
        DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Plane, 0, _vizState.AirVtolHover ? 1 : 0, out var planeEv);
        DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Helicopter, 0, 0, out var heliEv);

        _vizState.UpdateFromFreeform(in carEv, in planeEv, Peripherals, Wheel, Environment.TickCount64);

        int page = MainTabs.SelectedIndex;
        if (page == 0) UpdateHudPreviewCanvas();
        if (page == 2) CarViz.UpdateFreeform(in carEv, in planeEv, in heliEv, Peripherals, _vizState);
        else if (page == 5) PlaneViz.UpdateFreeform(in carEv, in planeEv, in heliEv, Peripherals, _vizState);
        else if (page == 6) HeliViz.UpdateFreeform(in carEv, in planeEv, in heliEv, Peripherals, _vizState);
        else if (page == 3)
        {
            DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Motorcycle, 0, 0, out var ev);
            MotoViz.UpdateFreeform(in ev, Peripherals, _vizState);
            UpdateTabLiveRows(MotoTab, in ev, Peripherals.HardwareWheelLockDegrees);
        }
        else if (page == 4)
        {
            DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Bicycle, 0, 0, out var ev);
            BicycleViz.UpdateFreeform(in ev, Peripherals, _vizState);
            UpdateTabLiveRows(BicycleTab, in ev, Peripherals.HardwareWheelLockDegrees);
        }
        else if (page == 7)
        {
            int sm = FlyHybridViz.IsAlternateStatePreview ? 2 : 1; // Air vs Ground
            DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.FlyingHybrid, sm, 0, out var ev);
            FlyHybridViz.UpdateFreeform(in ev, Peripherals, _vizState);
            UpdateTabLiveRows(FlyHybridTab, in ev, Peripherals.HardwareWheelLockDegrees);
        }
        else if (page == 8)
        {
            DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Boat, 0, 0, out var ev);
            BoatViz.UpdateFreeform(in ev, Peripherals, _vizState);
            UpdateTabLiveRows(BoatTab, in ev, Peripherals.HardwareWheelLockDegrees);
        }
        else if (page == 9)
        {
            int sm = SubmarineViz.IsAlternateStatePreview ? 3 : 1; // Underwater vs Ground
            DirectInputBridge.PDI_EvalVehicleProfile(_previewIniPath, (int)VehicleKind.Submarine, sm, 0, out var ev);
            SubmarineViz.UpdateFreeform(in ev, Peripherals, _vizState);
            UpdateTabLiveRows(SubmarineTab, in ev, Peripherals.HardwareWheelLockDegrees);
        }

        if (page == 2) UpdateTabLiveRows(CarTab, in carEv, Peripherals.HardwareWheelLockDegrees);
        else if (page == 5) UpdateTabLiveRows(PlaneTab, in planeEv, Peripherals.HardwareWheelLockDegrees);
        else if (page == 6) UpdateTabLiveRows(HeliTab, in heliEv, Peripherals.HardwareWheelLockDegrees);
    }

    private static void UpdateTabLiveRows(VehicleTabControl tab, in PDI_VehicleEval ev, float hwLockDeg)
    {
        var prof = tab.DataContext as VehicleProfileModel;
        if (prof == null || ev.Valid == 0) return;

        foreach (var ax in prof.Axes)
        {
            if (!ax.IsBound)
            {
                ax.LiveValueText = "--";
                ax.LiveMeter01 = 0.0;
            }
            else if (!ev.IsAxisActive(ax.SlotId))
            {
                ax.LiveValueText = "(inactive)";
                ax.LiveMeter01 = 0.0;
            }
            else
            {
                float v = (ev.Slots != null && ax.SlotId < ev.Slots.Length) ? ev.Slots[ax.SlotId] : 0f;
                ax.LiveValueText = ax.IsCenteredBipolar ? $"{v:+0.00;-0.00;0.00}" : $"{v * 100f:0}%";
                ax.LiveMeter01 = ax.IsCenteredBipolar ? (v * 0.5 + 0.5) : Math.Clamp(v, 0f, 1f);
            }
        }
        foreach (var ac in prof.Actions)
            ac.IsActiveLive = ev.IsActionActive(ac.ActionId);

        tab.RefreshGraphicalCards(in ev, hwLockDeg);
    }

    private void DetectLiveEvents(int diIdx, PDI_DeviceInfo info, PDI_DeviceState st)
    {
        if (st.Valid == 0) return;
        _prevStates.TryGetValue(diIdx, out var prev);
        bool hasPrev = prev.Valid != 0;

        if (st.Buttons != null)
        {
            for (int b = 0; b < Math.Min(128, info.NumButtons); b++)
            {
                bool nowDown = st.Buttons[b] != 0;
                bool wasDown = hasPrev && prev.Buttons != null && prev.Buttons[b] != 0;
                if (nowDown && !wasDown)
                {
                    int slot = FindAssignedSlotForRawDevice(diIdx);
                    string slotStr = slot >= 0 ? $"D{slot}:{b + 1}" : $"Raw#{diIdx}:{b + 1}";
                    AddLiveEvent($"[BTN] {slotStr}  ({info.ProductName} Button {b + 1})");
                }
            }
        }

        if (st.Pov != null)
        {
            for (int p = 0; p < Math.Min(4, info.NumPovs); p++)
            {
                int dir = DirectInputBridge.PovToDirIndex(st.Pov[p]);
                int prevDir = (hasPrev && prev.Pov != null) ? DirectInputBridge.PovToDirIndex(prev.Pov[p]) : -1;
                if (dir >= 0 && dir != prevDir)
                {
                    int slot = FindAssignedSlotForRawDevice(diIdx);
                    string slotStr = slot >= 0 ? $"D{slot}:POV{p}_{DirectInputBridge.PovTokenDirs[dir]}" : $"Raw#{diIdx}:POV{p}_{DirectInputBridge.PovTokenDirs[dir]}";
                    AddLiveEvent($"[POV] {slotStr}  ({info.ProductName})");
                }
            }
        }

        if (st.Norm != null)
        {
            if (!_lastAxisEvents.TryGetValue(diIdx, out var lastNorm))
            {
                lastNorm = (float[])st.Norm.Clone();
                _lastAxisEvents[diIdx] = lastNorm;
            }
            for (int a = 0; a < 8; a++)
            {
                if ((info.AxisMask & (1 << a)) == 0) continue;
                if (Math.Abs(st.Norm[a] - lastNorm[a]) > 0.25f)
                {
                    lastNorm[a] = st.Norm[a];
                    int slot = FindAssignedSlotForRawDevice(diIdx);
                    string slotStr = slot >= 0 ? $"D{slot}|{DirectInputBridge.HotasAxisNames[a]}" : $"Raw#{diIdx}|{DirectInputBridge.HotasAxisNames[a]}";
                    AddLiveEvent($"[AXIS] {slotStr} -> {st.Norm[a]:+0.00;-0.00;0.00} ({info.ProductName})");
                }
            }
        }

        _prevStates[diIdx] = new PDI_DeviceState
        {
            Valid = st.Valid,
            Raw65k = st.Raw65k?.ToArray() ?? new int[8],
            Norm = st.Norm?.ToArray() ?? new float[8],
            Buttons = st.Buttons?.ToArray() ?? new byte[128],
            Pov = st.Pov?.ToArray() ?? new uint[4]
        };
    }

    private void AddLiveEvent(string text)
    {
        EventsListBox.Items.Insert(0, $"{DateTime.Now:HH:mm:ss}  {text}");
        while (EventsListBox.Items.Count > 120)
            EventsListBox.Items.RemoveAt(EventsListBox.Items.Count - 1);
    }

    // ------------------------------------------------------------------------
    // Freeform Capture Helpers (Any Device D0..D15 + Buttons & POV0..3 Equal)
    // ------------------------------------------------------------------------
}
