using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace FlyoutApp;

public sealed partial class SettingsWindow : Window
{
    public SettingsWindow(Settings settings, Action changed)
    {
        InitializeComponent();
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        double scale = GetDpiForWindow(hwnd) / 96.0;
        AppWindow.Resize(new Windows.Graphics.SizeInt32((int)(360 * scale), (int)(500 * scale)));

        CompactSwitch.IsOn = settings.Compact;
        ShuffleSwitch.IsEnabled = RepeatSwitch.IsEnabled = !settings.Compact;
        CompactSwitch.Toggled += (_, _) =>
        {
            settings.Compact = CompactSwitch.IsOn;
            ShuffleSwitch.IsEnabled = RepeatSwitch.IsEnabled = !settings.Compact;
            changed();
        };

        ShuffleSwitch.IsOn = settings.ShowShuffle;
        RepeatSwitch.IsOn = settings.ShowRepeat;
        TrackChangeSwitch.IsOn = settings.ShowOnTrackChange;
        ThemeBox.SelectedIndex = (int)settings.Theme;
        Root.RequestedTheme = settings.Theme;

        // 初期値を入れた後に購読する
        ShuffleSwitch.Toggled += (_, _) => { settings.ShowShuffle = ShuffleSwitch.IsOn; changed(); };
        RepeatSwitch.Toggled += (_, _) => { settings.ShowRepeat = RepeatSwitch.IsOn; changed(); };
        TrackChangeSwitch.Toggled += (_, _) => { settings.ShowOnTrackChange = TrackChangeSwitch.IsOn; changed(); };
        ThemeBox.SelectionChanged += (_, _) =>
        {
            settings.Theme = (ElementTheme)ThemeBox.SelectedIndex;
            Root.RequestedTheme = settings.Theme;
            changed();
        };
    }

    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
}
