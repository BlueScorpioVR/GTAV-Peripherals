using System;
using System.Collections.Generic;
using System.Windows.Input;
using GTAVPeripheralsManager.Native;

namespace GTAVPeripheralsManager.Services;

public enum CaptureKind
{
    None,
    ButtonOrPov,
    ButtonChord,
    Axis,
    KeyboardKey
}

public sealed class CaptureResult
{
    public CaptureKind Kind { get; init; }
    public int DeviceIndex { get; init; }
    public string DeviceName { get; init; } = "";
    public string DeviceGuid { get; init; } = "";
    public bool IsPov { get; init; }
    public int PovIndex { get; init; }
    public int Button0 { get; init; } = -1;
    public int Button1 { get; init; } = -1;
    public int SecondDeviceIndex { get; init; } = -1;
    public bool SecondIsPov { get; init; }
    public int SecondPovIndex { get; init; }
    public int SecondPovDir { get; init; } = -1;
    public int SecondButton0 { get; init; } = -1;
    public int SecondButton1 { get; init; } = -1;
    public int PovDir { get; init; } = -1;
    public int GearsPovCode { get; init; } = -1;
    public int AxisIndex { get; init; } = -1;
    public string HotasAxisName { get; init; } = "";
    public string GearsAxisName { get; init; } = "";
    public int VirtualKey { get; init; }
    public string GearsKeyName { get; init; } = "";
}

public sealed class CaptureService
{
    private CaptureKind _kind = CaptureKind.None;
    private string _prompt = "";
    private string? _deviceFilterSubstring;
    private Func<PDI_DeviceInfo, bool>? _devicePredicate;
    private bool _allowPov = true;
    private Action<CaptureResult>? _onComplete;
    private Action<string>? _onStatus;

    private readonly Dictionary<int, byte[]> _baseButtons = new();
    private readonly Dictionary<int, int[]> _basePovDirs = new();
    private readonly Dictionary<int, int[]> _baseAxes = new();

    public bool IsActive => _kind != CaptureKind.None;
    public CaptureKind ActiveKind => _kind;
    public string Prompt => _prompt;

    private bool MatchesDevice(in PDI_DeviceInfo info)
    {
        if (_devicePredicate != null) return _devicePredicate(info);
        if (string.IsNullOrEmpty(_deviceFilterSubstring)) return true;
        return info.ProductName.Contains(_deviceFilterSubstring, StringComparison.OrdinalIgnoreCase) ||
               info.InstanceName.Contains(_deviceFilterSubstring, StringComparison.OrdinalIgnoreCase);
    }

    public void BeginButtonOrPov(string prompt, IReadOnlyList<(PDI_DeviceInfo Info, PDI_DeviceState State)> devices,
        Action<CaptureResult> onComplete, Action<string>? onStatus = null,
        string? deviceFilterSubstring = null, bool allowPov = true, Func<PDI_DeviceInfo, bool>? devicePredicate = null)
    {
        Cancel();
        _kind = CaptureKind.ButtonOrPov;
        _prompt = prompt;
        _deviceFilterSubstring = deviceFilterSubstring;
        _devicePredicate = devicePredicate;
        _allowPov = allowPov;
        _onComplete = onComplete;
        _onStatus = onStatus;

        SnapshotButtonsAndPovs(devices);
        _onStatus?.Invoke($"{prompt} (press a controller button/hat or click a button pill, Esc to cancel)");
    }

    public void BeginButtonChord(string prompt, IReadOnlyList<(PDI_DeviceInfo Info, PDI_DeviceState State)> devices,
        Action<CaptureResult> onComplete, Action<string>? onStatus = null,
        string? deviceFilterSubstring = null, bool allowPov = false, Func<PDI_DeviceInfo, bool>? devicePredicate = null)
    {
        Cancel();
        _kind = CaptureKind.ButtonChord;
        _prompt = prompt;
        _deviceFilterSubstring = deviceFilterSubstring;
        _devicePredicate = devicePredicate;
        _allowPov = allowPov;
        _onComplete = onComplete;
        _onStatus = onStatus;

        SnapshotButtonsAndPovs(devices);
        _onStatus?.Invoke(allowPov
            ? $"{prompt} (hold 2 buttons or 1 button + POV0 hat together, Esc to cancel)"
            : $"{prompt} (hold 2 buttons simultaneously on the controller, or Esc to cancel)");
    }

    private void SnapshotButtonsAndPovs(IReadOnlyList<(PDI_DeviceInfo Info, PDI_DeviceState State)> devices)
    {
        for (int i = 0; i < devices.Count; i++)
        {
            var st = devices[i].State;
            var btns = new byte[128];
            if (st.Valid != 0 && st.Buttons != null)
                Array.Copy(st.Buttons, btns, 128);
            _baseButtons[i] = btns;

            var povs = new int[4];
            for (int p = 0; p < 4; p++)
                povs[p] = (st.Valid != 0 && st.Pov != null) ? DirectInputBridge.PovToDirIndex(st.Pov[p]) : -1;
            _basePovDirs[i] = povs;
        }
    }

    public void BeginAxis(string prompt, IReadOnlyList<(PDI_DeviceInfo Info, PDI_DeviceState State)> devices,
        Action<CaptureResult> onComplete, Action<string>? onStatus = null,
        string? deviceFilterSubstring = null, Func<PDI_DeviceInfo, bool>? devicePredicate = null)
    {
        Cancel();
        _kind = CaptureKind.Axis;
        _prompt = prompt;
        _deviceFilterSubstring = deviceFilterSubstring;
        _devicePredicate = devicePredicate;
        _onComplete = onComplete;
        _onStatus = onStatus;

        for (int i = 0; i < devices.Count; i++)
        {
            var st = devices[i].State;
            var raw = new int[8];
            if (st.Valid != 0 && st.Raw65k != null)
                Array.Copy(st.Raw65k, raw, 8);
            _baseAxes[i] = raw;
        }
        _onStatus?.Invoke($"{prompt} (move the target stick/lever/pedal >= 25%, or Esc to cancel)");
    }

    public void BeginKeyboardKey(string prompt, Action<CaptureResult> onComplete, Action<string>? onStatus = null)
    {
        Cancel();
        _kind = CaptureKind.KeyboardKey;
        _prompt = prompt;
        _onComplete = onComplete;
        _onStatus = onStatus;
        _onStatus?.Invoke($"{prompt} (press any keyboard key, or Esc to cancel)");
    }

    public bool CompleteFromClickedButton(int deviceIndex, PDI_DeviceInfo info, int button0)
    {
        if (_kind != CaptureKind.ButtonOrPov) return false;
        if (!MatchesDevice(in info))
        {
            return false;
        }

        var cb = _onComplete;
        _kind = CaptureKind.None;
        _onComplete = null;
        _onStatus?.Invoke($"Captured [{info.ProductName}] Button {button0 + 1} (0-idx: {button0})");
        _onStatus = null;
        cb?.Invoke(new CaptureResult
        {
            Kind = CaptureKind.ButtonOrPov,
            DeviceIndex = deviceIndex,
            DeviceName = info.ProductName,
            DeviceGuid = info.GuidStr,
            IsPov = false,
            Button0 = button0,
            Button1 = button0 + 1
        });
        return true;
    }

    public void Cancel()
    {
        if (_kind == CaptureKind.None) return;
        _kind = CaptureKind.None;
        _prompt = "";
        _baseButtons.Clear();
        _basePovDirs.Clear();
        _baseAxes.Clear();
        _onComplete = null;
        _onStatus?.Invoke("Capture cancelled.");
        _onStatus = null;
    }

    public bool HandleKeyDown(Key key)
    {
        if (_kind == CaptureKind.None) return false;
        if (key == Key.Escape && _kind != CaptureKind.KeyboardKey)
        {
            Cancel();
            return true;
        }

        if (_kind != CaptureKind.KeyboardKey) return false;

        Key realKey = key == Key.System ? Key.LeftAlt : key;
        if (realKey == Key.Escape)
        {
            Cancel();
            return true;
        }

        int vk = KeyInterop.VirtualKeyFromKey(realKey);
        string gearsName = MapKeyToGearsName(realKey, vk);
        var cb = _onComplete;
        _kind = CaptureKind.None;
        _onComplete = null;
        _onStatus?.Invoke($"Captured key: {gearsName} (VK 0x{vk:X2})");
        _onStatus = null;
        cb?.Invoke(new CaptureResult
        {
            Kind = CaptureKind.KeyboardKey,
            VirtualKey = vk,
            GearsKeyName = gearsName
        });
        return true;
    }

    public void Tick(IReadOnlyList<(PDI_DeviceInfo Info, PDI_DeviceState State)> devices)
    {
        if (_kind is not (CaptureKind.ButtonOrPov or CaptureKind.ButtonChord or CaptureKind.Axis)) return;

        for (int i = 0; i < devices.Count; i++)
        {
            var (info, st) = devices[i];
            if (st.Valid == 0) continue;
            if (!MatchesDevice(in info))
            {
                continue;
            }

            if (_kind == CaptureKind.ButtonOrPov)
            {
                if (!_baseButtons.TryGetValue(i, out var baseBtns))
                    baseBtns = new byte[128];
                if (st.Buttons != null)
                {
                    int maxB = Math.Min(128, Math.Max(info.NumButtons, 32));
                    for (int b = 0; b < maxB; b++)
                    {
                        bool nowDown = st.Buttons[b] != 0;
                        bool wasDown = baseBtns[b] != 0;
                        if (!nowDown && wasDown) baseBtns[b] = 0;
                        if (nowDown && !wasDown)
                        {
                            var cb = _onComplete;
                            _kind = CaptureKind.None;
                            _onComplete = null;
                            _onStatus?.Invoke($"Captured [{info.ProductName}] Button {b + 1} (0-idx: {b})");
                            _onStatus = null;
                            cb?.Invoke(new CaptureResult
                            {
                                Kind = CaptureKind.ButtonOrPov,
                                DeviceIndex = i,
                                DeviceName = info.ProductName,
                                DeviceGuid = info.GuidStr,
                                IsPov = false,
                                Button0 = b,
                                Button1 = b + 1
                            });
                            return;
                        }
                    }
                }

                if (_allowPov && st.Pov != null)
                {
                    if (!_basePovDirs.TryGetValue(i, out var basePovs))
                        basePovs = new[] { -1, -1, -1, -1 };
                    for (int p = 0; p < Math.Min(4, info.NumPovs); p++)
                    {
                        int dir = DirectInputBridge.PovToDirIndex(st.Pov[p]);
                        if (dir < 0) basePovs[p] = -1;
                        if (dir >= 0 && dir != basePovs[p])
                        {
                            int code = DirectInputBridge.PovDirToGearsCode(dir);
                            var cb = _onComplete;
                            _kind = CaptureKind.None;
                            _onComplete = null;
                            _onStatus?.Invoke($"Captured [{info.ProductName}] POV{p} {DirectInputBridge.PovLabels[dir]}");
                            _onStatus = null;
                            cb?.Invoke(new CaptureResult
                            {
                                Kind = CaptureKind.ButtonOrPov,
                                DeviceIndex = i,
                                DeviceName = info.ProductName,
                                DeviceGuid = info.GuidStr,
                                IsPov = true,
                                PovIndex = p,
                                PovDir = dir,
                                GearsPovCode = code
                            });
                            return;
                        }
                    }
                }
            }
            else if (_kind == CaptureKind.ButtonChord)
            {
                if (!_baseButtons.TryGetValue(i, out var baseBtns))
                    baseBtns = new byte[128];

                if (st.Buttons != null)
                {
                    int maxB = Math.Min(128, Math.Max(info.NumButtons, 32));
                    var activeNew = new List<int>(4);
                    for (int b = 0; b < maxB; b++)
                    {
                        bool nowDown = st.Buttons[b] != 0;
                        bool wasDown = baseBtns[b] != 0;
                        if (!nowDown && wasDown) baseBtns[b] = 0;
                        if (nowDown && !wasDown)
                            activeNew.Add(b);
                    }

                    if (activeNew.Count >= 2)
                    {
                        int bA = activeNew[0];
                        int bB = activeNew[1];
                        var cb = _onComplete;
                        _kind = CaptureKind.None;
                        _onComplete = null;
                        _onStatus?.Invoke($"Captured [{info.ProductName}] Combo: Btn {bA + 1}+{bB + 1}");
                        _onStatus = null;
                        cb?.Invoke(new CaptureResult
                        {
                            Kind = CaptureKind.ButtonChord,
                            DeviceIndex = i,
                            DeviceName = info.ProductName,
                            DeviceGuid = info.GuidStr,
                            Button0 = bA,
                            Button1 = bA + 1,
                            SecondDeviceIndex = i,
                            SecondButton0 = bB,
                            SecondButton1 = bB + 1
                        });
                        return;
                    }

                    if (_allowPov && activeNew.Count == 1 && st.Pov != null)
                    {
                        if (!_basePovDirs.TryGetValue(i, out var basePovs))
                            basePovs = new[] { -1, -1, -1, -1 };
                        for (int p = 0; p < Math.Min(4, info.NumPovs); p++)
                        {
                            int dir = DirectInputBridge.PovToDirIndex(st.Pov[p]);
                            if (dir < 0) basePovs[p] = -1;
                            if (dir >= 0 && dir != basePovs[p])
                            {
                                int bA = activeNew[0];
                                int code = DirectInputBridge.PovDirToGearsCode(dir);
                                var cb = _onComplete;
                                _kind = CaptureKind.None;
                                _onComplete = null;
                                _onStatus?.Invoke($"Captured [{info.ProductName}] Combo: Btn {bA + 1}+POV{p}_{DirectInputBridge.PovTokenDirs[dir]}");
                                _onStatus = null;
                                cb?.Invoke(new CaptureResult
                                {
                                    Kind = CaptureKind.ButtonChord,
                                    DeviceIndex = i,
                                    DeviceName = info.ProductName,
                                    DeviceGuid = info.GuidStr,
                                    Button0 = bA,
                                    Button1 = bA + 1,
                                    SecondDeviceIndex = i,
                                    SecondIsPov = true,
                                    SecondPovIndex = p,
                                    SecondPovDir = dir,
                                    PovIndex = p,
                                    PovDir = dir,
                                    GearsPovCode = code
                                });
                                return;
                            }
                        }
                    }
                }
            }
            else if (_kind == CaptureKind.Axis && st.Raw65k != null)
            {
                if (!_baseAxes.TryGetValue(i, out var baseRaw)) continue;
                int bestAxis = -1;
                int bestDelta = 0;
                for (int a = 0; a < 8; a++)
                {
                    if ((info.AxisMask & (1 << a)) == 0) continue;
                    int d = Math.Abs(st.Raw65k[a] - baseRaw[a]);
                    if (d > bestDelta)
                    {
                        bestDelta = d;
                        bestAxis = a;
                    }
                }
                if (bestAxis >= 0 && bestDelta >= 14000)
                {
                    string hotasAxis = DirectInputBridge.HotasAxisNames[bestAxis];
                    string gearsAxis = DirectInputBridge.GearsAxisNames[bestAxis];
                    var cb = _onComplete;
                    _kind = CaptureKind.None;
                    _onComplete = null;
                    _onStatus?.Invoke($"Captured [{info.ProductName}] Axis {hotasAxis} / {gearsAxis}");
                    _onStatus = null;
                    cb?.Invoke(new CaptureResult
                    {
                        Kind = CaptureKind.Axis,
                        DeviceIndex = i,
                        DeviceName = info.ProductName,
                        DeviceGuid = info.GuidStr,
                        AxisIndex = bestAxis,
                        HotasAxisName = hotasAxis,
                        GearsAxisName = gearsAxis
                    });
                    return;
                }
            }
        }
    }

    public static string MapKeyToGearsName(Key key, int vk)
    {
        return key switch
        {
            Key.LeftShift => "LSHIFT",
            Key.RightShift => "RSHIFT",
            Key.LeftCtrl => "LCTRL",
            Key.RightCtrl => "RCTRL",
            Key.LeftAlt => "ALT",
            Key.RightAlt => "ALT",
            Key.Back => "BACKSPACE",
            Key.Tab => "TAB",
            Key.Return => "RETURN",
            Key.Pause => "PAUSE",
            Key.CapsLock => "CAPSLOCK",
            Key.Escape => "ESCAPE",
            Key.Space => "SPACE",
            Key.PageUp => "PAGEUP",
            Key.PageDown => "PAGEDOWN",
            Key.End => "END",
            Key.Home => "HOME",
            Key.Left => "LEFT",
            Key.Up => "UP",
            Key.Right => "RIGHT",
            Key.Down => "DOWN",
            Key.PrintScreen => "PRINTSCREEN",
            Key.Insert => "INSERT",
            Key.Delete => "DELETE",
            Key.LWin => "LWIN",
            Key.RWin => "RWIN",
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.A and <= Key.Z => key.ToString(),
            >= Key.NumPad0 and <= Key.NumPad9 => $"NUM{key - Key.NumPad0}",
            >= Key.F1 and <= Key.F24 => key.ToString(),
            Key.Oem5 => "VK_OEM_5",
            Key.Oem6 => "VK_OEM_6",
            Key.Oem4 => "VK_OEM_4",
            Key.Oem1 => "VK_OEM_1",
            Key.OemPlus => "VK_OEM_PLUS",
            Key.OemComma => "VK_OEM_COMMA",
            Key.OemMinus => "VK_OEM_MINUS",
            Key.OemPeriod => "VK_OEM_PERIOD",
            Key.OemQuestion => "VK_OEM_2",
            Key.OemTilde => "VK_OEM_3",
            Key.OemQuotes => "VK_OEM_7",
            _ => $"0x{vk:X2}"
        };
    }
}
