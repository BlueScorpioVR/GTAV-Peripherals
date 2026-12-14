using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace GTAVPeripheralsManager.Services;

public static class ThemeService
{
    private static bool _initialized;
    public static bool IsLightTheme { get; private set; }
    public static event Action<bool>? ThemeChanged;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        ApplySystemTheme();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
        {
            Application.Current?.Dispatcher.BeginInvoke(new Action(ApplySystemTheme));
        }
    }

    public static bool DetectWindowsLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int val)
                return val != 0;
        }
        catch
        {
            // Default to dark theme if registry key is unavailable
        }
        return false;
    }

    public static void ApplySystemTheme()
    {
        bool light = DetectWindowsLightTheme();
        IsLightTheme = light;

        var res = Application.Current?.Resources;
        if (res == null) return;

        // Google Primary Brand Colors (strict across both Light & Dark OS themes)
        SetBrush(res, "AccentBlue", "#4285F4");
        SetBrush(res, "AccentBlueHover", "#3367D6");
        SetBrush(res, "AccentGreen", "#34A853");
        SetBrush(res, "AccentGreenHover", "#2D9249");
        SetBrush(res, "AccentAmber", "#FBBC05");
        SetBrush(res, "AccentYellow", "#FBBC05");
        SetBrush(res, "AccentRed", "#EA4335");
        SetBrush(res, "AccentRedHover", "#D33426");

        if (light)
        {
            SetBrush(res, "BgBase", "#F8F9FA");
            SetBrush(res, "BgPanel", "#FFFFFF");
            SetBrush(res, "BgCard", "#F1F3F4");
            SetBrush(res, "BgInput", "#FFFFFF");
            SetBrush(res, "BgHover", "#E8EAED");
            SetBrush(res, "BgPressed", "#DADCE0");
            SetBrush(res, "BgRow", "#FFFFFF");
            SetBrush(res, "BgRowAlt", "#F8F9FA");
            SetBrush(res, "BorderBrushSubtle", "#DADCE0");
            SetBrush(res, "BorderBrushStrong", "#BDC1C6");
            SetBrush(res, "TextPrimary", "#111318");
            SetBrush(res, "TextMuted", "#5F6368");

            // Tinted status surfaces (Google primary tints on White)
            SetBrush(res, "TintBlueBg", "#E8F0FE");
            SetBrush(res, "TintGreenBg", "#E6F4EA");
            SetBrush(res, "TintYellowBg", "#FEF7E0");
            SetBrush(res, "TintRedBg", "#FCE8E6");
            SetBrush(res, "TintYellowFg", "#111318");
        }
        else
        {
            SetBrush(res, "BgBase", "#0D0F12");
            SetBrush(res, "BgPanel", "#15181E");
            SetBrush(res, "BgCard", "#1C2028");
            SetBrush(res, "BgInput", "#101318");
            SetBrush(res, "BgHover", "#262B36");
            SetBrush(res, "BgPressed", "#1B1F27");
            SetBrush(res, "BgRow", "#13171E");
            SetBrush(res, "BgRowAlt", "#181C24");
            SetBrush(res, "BorderBrushSubtle", "#2C323E");
            SetBrush(res, "BorderBrushStrong", "#3E4656");
            SetBrush(res, "TextPrimary", "#FFFFFF");
            SetBrush(res, "TextMuted", "#9AA0A6");

            // Tinted status surfaces (Google primary tints on Charcoal/Black)
            SetBrush(res, "TintBlueBg", "#244285F4");
            SetBrush(res, "TintGreenBg", "#2434A853");
            SetBrush(res, "TintYellowBg", "#29FBBC05");
            SetBrush(res, "TintRedBg", "#24EA4335");
            SetBrush(res, "TintYellowFg", "#FBBC05");
        }

        if (Application.Current != null)
        {
            foreach (Window win in Application.Current.Windows)
                ApplyWindowTitleBarTheme(win);
        }

        ThemeChanged?.Invoke(light);
    }

    public static void ApplyWindowTitleBarTheme(Window window)
    {
        try
        {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            int useDark = IsLightTheme ? 0 : 1;
            _ = DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));
        }
        catch
        {
            // Ignore on older builds
        }
    }

    public static Brush GetBrush(string key, Color fallback)
    {
        if (Application.Current?.Resources[key] is Brush b)
            return b;
        return new SolidColorBrush(fallback);
    }

    private static void SetBrush(ResourceDictionary dict, string key, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        dict[key] = brush;
    }
}
