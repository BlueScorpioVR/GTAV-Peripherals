using System;
using System.Runtime.InteropServices;

namespace GTAVPeripheralsManager.Native;

[StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Ansi)]
public struct PDI_DeviceInfo
{
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string ProductName;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string InstanceName;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
    public string GuidStr;

    public int NumButtons;
    public int NumPovs;
    public int AxisMask;
    public int Connected;
    public int HasFfb;
    public int FfbAxisMask;
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct PDI_DeviceState
{
    public int Valid;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
    public int[] Raw65k;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
    public float[] Norm;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)]
    public byte[] Buttons;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
    public uint[] Pov;
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct PDI_HotasPreview
{
    public float Pitch;
    public float Roll;
    public float Yaw;
    public float StickXSrc;
    public float TwistSrc;
    public float RockerSrc;
    public float PedalSrc;
    public float ClutchSrc;
    public float GasSrc;
    public int PitchTarget;
    public int StickXTarget;
    public int TwistTarget;
    public int RockerTarget;
    public int PedalsTarget;

    public float ThrottleLever;
    public float PlaneThrust;
    public float PlaneBrake;
    public float HeliAscend;
    public float HeliDescend;

    public float HeliPitch;
    public float HeliRoll;
    public float HeliYaw;
    public float HeliStickXSrc;
    public float HeliTwistSrc;
    public float HeliRockerSrc;
    public float HeliPedalSrc;
    public float HeliClutchSrc;
    public float HeliGasSrc;
    public int HeliPitchTarget;
    public int HeliStickXTarget;
    public int HeliTwistTarget;
    public int HeliRockerTarget;
    public int HeliPedalsTarget;
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct PDI_VehicleEval
{
    public int Valid;
    public uint BoundAxisMask;
    public uint ActiveAxisMask;
    public float Steer;
    public float Throttle;
    public float Brake;
    public float Clutch;
    public float Handbrake;
    public float Pitch;
    public float Roll;
    public float Yaw;
    public float FlightLever;
    public float ThrustUp;
    public float BrakeDown;
    public float LeanPitch;
    public float BowTrim;
    public float SubAscend;
    public float SubDescend;
    public float UtilityPitch;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
    public float[] Slots;

    public ulong BoundActionsLo;
    public ulong BoundActionsHi;
    public ulong ActiveActionsLo;
    public ulong ActiveActionsHi;
    public float SteerRaw;
    public float PumpLeft;
    public float PumpRight;
    public float PumpPedalOut;
    public float PumpCadenceHz;
    public int PumpSprint;

    public readonly bool IsAxisBound(int slot) => (BoundAxisMask & (1u << slot)) != 0;
    public readonly bool IsAxisActive(int slot) => (ActiveAxisMask & (1u << slot)) != 0;
    public readonly bool IsActionBound(int actionId) =>
        actionId >= 0 && actionId < 64
            ? (BoundActionsLo & (1ul << actionId)) != 0
            : (actionId >= 64 && actionId < 128 && (BoundActionsHi & (1ul << (actionId - 64))) != 0);
    public readonly bool IsActionActive(int actionId) =>
        actionId >= 0 && actionId < 64
            ? (ActiveActionsLo & (1ul << actionId)) != 0
            : (actionId >= 64 && actionId < 128 && (ActiveActionsHi & (1ul << (actionId - 64))) != 0);
}

public static class DirectInputBridge
{
    private const string DllName = "PeripheralsDI.dll";
    public const string VrRecenterEventName = @"Local\GTAVXR_WheelRecenterEvent";
    private const uint EVENT_MODIFY_STATE = 0x0002;

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_Init();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void PDI_Shutdown();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_Rescan();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_GetDeviceCount();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_GetDeviceInfo(int idx, out PDI_DeviceInfo info);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_PollAll();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_GetDeviceState(int idx, out PDI_DeviceState state);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int PDI_EvalHotasPreview(string? iniPath, int hotasIdx, int wheelIdx, out PDI_HotasPreview preview);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int PDI_EvalHotasPreviewEx(string? iniPath, int hotasIdx, int throttleIdx, int wheelIdx, out PDI_HotasPreview preview);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int PDI_EvalVehicleProfile(string? iniPath, int vehicleKind, int stateMode, int vtolHover, out PDI_VehicleEval eval);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern int PDI_PublishTestHud(string? exitTitle, string? exitSub,
        string? toastTitle, string? toastValue, uint accentRgb, float progress,
        int exitState, float exitHoldSec, float hudVerticalPos, float hudScale,
        int vrOverlayEnabled, int visible);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PDI_TestFfbPulse(IntPtr hwnd, int devIdx, int axisIndex, int invert);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenEventW(uint dwDesiredAccess, bool bInheritHandle, string lpName);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateEventW(IntPtr lpEventAttributes, bool bManualReset, bool bInitialState, string lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetEvent(IntPtr hEvent);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    public static bool PulseVrRecenterEvent(out bool listenerAlreadyOpen)
    {
        listenerAlreadyOpen = false;
        IntPtr hEvt = OpenEventW(EVENT_MODIFY_STATE, false, VrRecenterEventName);
        if (hEvt != IntPtr.Zero)
        {
            listenerAlreadyOpen = true;
            bool ok = SetEvent(hEvt);
            CloseHandle(hEvt);
            return ok;
        }

        hEvt = CreateEventW(IntPtr.Zero, false, false, VrRecenterEventName);
        if (hEvt == IntPtr.Zero) return false;
        bool signaled = SetEvent(hEvt);
        CloseHandle(hEvt);
        return signaled;
    }

    public static readonly string[] HotasAxisNames = { "X", "Y", "Z", "RX", "RY", "RZ", "SLIDER0", "SLIDER1" };
    public static readonly string[] GearsAxisNames = { "lX", "lY", "lZ", "lRx", "lRy", "lRz", "rglSlider0", "rglSlider1" };
    public static readonly string[] HotasHatKeys = { "HatUp", "HatUpRight", "HatRight", "HatDownRight", "HatDown", "HatDownLeft", "HatLeft", "HatUpLeft" };
    public static readonly string[] PovTokenDirs = { "Up", "UpRight", "Right", "DownRight", "Down", "DownLeft", "Left", "UpLeft" };
    public static readonly int[] GearsPovCodes = { 3600, 4500, 9000, 13500, 18000, 22500, 27000, 31500 };

    public static string FormatFreeformButtonToken(int slot, int button1) => $"D{slot}:{button1}";
    public static string FormatFreeformPovToken(int slot, int povIdx, int dir) =>
        dir >= 0 && dir < PovTokenDirs.Length ? $"D{slot}:POV{povIdx}_{PovTokenDirs[dir]}" : "";
    public static readonly string[] PovLabels = { "Up (N)", "Up-Right (NE)", "Right (E)", "Down-Right (SE)", "Down (S)", "Down-Left (SW)", "Left (W)", "Up-Left (NW)" };

    public static int AxisNameToIndex(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return -1;
        string s = name.Trim().ToLowerInvariant();
        return s switch
        {
            "x" or "lx" => 0,
            "y" or "ly" => 1,
            "z" or "lz" => 2,
            "rx" or "lrx" => 3,
            "ry" or "lry" => 4,
            "rz" or "lrz" => 5,
            "slider0" or "slider" or "rglslider[0]" or "rglslider0" or "u" => 6,
            "slider1" or "rglslider[1]" or "rglslider1" or "v" => 7,
            _ => -1,
        };
    }

    public static int PovToDirIndex(uint pov)
    {
        if ((pov & 0xFFFFu) == 0xFFFFu || pov >= 36000u) return -1;
        return (int)(((pov + 2250u) / 4500u) % 8u);
    }

    public static int PovDirToGearsCode(int dir) => (dir >= 0 && dir < 8) ? GearsPovCodes[dir] : -1;

    public static int GearsCodeToPovDir(int code)
    {
        for (int i = 0; i < GearsPovCodes.Length; i++)
            if (GearsPovCodes[i] == code) return i;
        return -1;
    }

    public static string FormatGearsButton(int code)
    {
        if (code < 0) return "Disabled (-1)";
        int povDir = GearsCodeToPovDir(code);
        if (povDir >= 0) return $"POV {PovLabels[povDir]} ({code})";
        return $"Btn {code} (1-idx #{code + 1})";
    }

    public static string FormatGearsButtonShort(int code)
    {
        if (code < 0) return "None";
        int povDir = GearsCodeToPovDir(code);
        if (povDir >= 0) return $"POV {PovLabels[povDir]}";
        return $"Btn {code} (#{code + 1})";
    }

    public static string FormatGearsBinding(int button1, int button2 = -1)
    {
        if (button1 < 0) return "Disabled (-1)";
        if (button2 >= 0 && button2 != button1)
            return $"{FormatGearsButtonShort(button1)} + {FormatGearsButtonShort(button2)}";
        return FormatGearsButton(button1);
    }

    public static bool IsGearsCodePressed(in PDI_DeviceState st, int code)
    {
        if (st.Valid == 0 || code < 0) return false;
        int povDir = GearsCodeToPovDir(code);
        if (povDir >= 0)
        {
            if (st.Pov == null) return false;
            return PovToDirIndex(st.Pov[0]) == povDir;
        }
        return st.Buttons != null && code < st.Buttons.Length && st.Buttons[code] != 0;
    }

    public static bool IsGearsBindingActive(in PDI_DeviceState st, int button1, int button2 = -1)
    {
        if (button1 < 0) return false;
        if (!IsGearsCodePressed(in st, button1)) return false;
        if (button2 >= 0 && button2 != button1 && !IsGearsCodePressed(in st, button2)) return false;
        return true;
    }

    public static string FormatTarget(int t) => t switch
    {
        1 => "Pitch",
        2 => "Roll",
        3 => "Yaw",
        _ => "None"
    };

    /// <summary>Matches Gears CarControls::getInputValue + filterDeadzone for live calibration preview.</summary>
    public static float ComputeGearsCalibrated(int raw65k, int minRaw, int maxRaw, float deadzone = 0f, float deadzoneOffset = 0f, float gamma = 1f, bool isSteer = false)
    {
        if (minRaw == maxRaw) return isSteer ? 0.5f : 0f;
        float t = Math.Clamp((raw65k - minRaw) / (float)(maxRaw - minRaw), 0f, 1f);
        if (isSteer && deadzone > 0.005f)
        {
            float center = 0.5f + deadzoneOffset;
            float minLim = Math.Max(0.001f, center - deadzone);
            float maxLim = Math.Min(0.999f, center + deadzone);
            if (t < minLim) t = 0.5f * (t / minLim);
            else if (t > maxLim) t = 0.5f + 0.5f * ((t - maxLim) / (1f - maxLim));
            else t = 0.5f;
        }
        if (gamma > 0.05f && Math.Abs(gamma - 1f) > 0.001f)
        {
            if (isSteer)
            {
                float d = (t - 0.5f) * 2f;
                t = 0.5f + 0.5f * MathF.Sign(d) * MathF.Pow(MathF.Abs(d), gamma);
            }
            else
            {
                t = MathF.Pow(t, gamma);
            }
        }
        return Math.Clamp(t, 0f, 1f);
    }
}
