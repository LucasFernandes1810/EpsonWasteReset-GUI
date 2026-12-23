using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace EwrGui;

/// <summary>Light and dark palettes, published as application brushes.</summary>
public static class Theme
{
    public static readonly string[] Modes = ["system", "light", "dark"];
    public static bool Dark { get; private set; }

    static readonly (string Key, string Light, string Dark)[] Palette =
    [
        ("Back", "#F3F5F8", "#15191E"), ("Panel", "#FFFFFF", "#1E242B"), ("Ink", "#1C2530", "#E6EAEF"),
        ("Muted", "#5A6675", "#A3AFBC"), ("Line", "#D5DBE3", "#343D47"), ("Edge", "#AAB4C0", "#5B6875"),
        ("Track", "#E8ECF1", "#303943"), ("Hover", "#E9EFF6", "#2A323B"), ("Pick", "#D6E6F7", "#26476A"),
        ("Accent", "#0B5CAD", "#2874C4"), ("Danger", "#B3261E", "#C93A31"),
        ("Good", "#2E7D4F", "#45A36C"), ("Warn", "#C77700", "#E09A2B"), ("Bad", "#B3261E", "#E0564C"),
        ("C.black", "#2B2B2B", "#AEB6BF"), ("C.cyan", "#009FC7", "#22B8DF"), ("C.magenta", "#C21C7E", "#E0489F"),
        ("C.yellow", "#E0B400", "#EBC73A"), ("C.other", "#6B7786", "#8C98A6"),
    ];

    public static void Use(string mode)
    {
        Dark = mode == "dark" || mode != "light" && SystemIsDark();
        foreach (var (key, light, dark) in Palette)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Dark ? dark : light));
            brush.Freeze();
            Application.Current.Resources[key] = brush;
        }
        foreach (Window window in Application.Current.Windows) TitleBar(window);
    }

    static bool SystemIsDark() => Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;

    /// <summary>Paints the window's title bar to match; older Windows versions ignore it.</summary>
    public static void TitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var on = Dark ? 1 : 0;
        if (handle != IntPtr.Zero) _ = DwmSetWindowAttribute(handle, 20, ref on, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
