using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace FlyoutApp;

public sealed partial class SettingsWindow : Window
{
    public SettingsWindow(Settings settings, Action changed, Action reorder)
    {
        InitializeComponent();
        ReorderButton.Click += (_, _) => reorder();
        SystemBackdrop = new MicaBackdrop(); // Win11 の設定と同じ背景
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        double scale = GetDpiForWindow(hwnd) / 96.0;
        var area = DisplayArea.Primary.WorkArea;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(
            Math.Min((int)(680 * scale), area.Width), Math.Min((int)(780 * scale), area.Height)));

        CompactSwitch.IsOn = settings.Compact;
        ShuffleSwitch.IsOn = settings.ShowShuffle;
        RepeatSwitch.IsOn = settings.ShowRepeat;
        TrackChangeSwitch.IsOn = settings.ShowOnTrackChange;
        NeverHideSwitch.IsOn = settings.NeverHide;
        DurationSlider.Value = settings.Duration;
        ThemeBox.SelectedIndex = (int)settings.Theme;

        void UpdateState()
        {
            ShuffleSwitch.IsEnabled = RepeatSwitch.IsEnabled = !settings.Compact;
            DurationSlider.IsEnabled = !settings.NeverHide;
            DurationText.Text = $"{settings.Duration:0.#} 秒";
        }

        void ApplyTheme()
        {
            Root.RequestedTheme = settings.Theme;
            AppWindow.TitleBar.PreferredTheme = settings.Theme switch
            {
                ElementTheme.Light => TitleBarTheme.Light,
                ElementTheme.Dark => TitleBarTheme.Dark,
                _ => TitleBarTheme.UseDefaultAppMode
            };
        }

        void Save()
        {
            UpdateState();
            changed();
        }

        UpdateState();
        ApplyTheme();

        // 初期値を入れた後に購読する
        CompactSwitch.Toggled += (_, _) => { settings.Compact = CompactSwitch.IsOn; Save(); };
        ShuffleSwitch.Toggled += (_, _) => { settings.ShowShuffle = ShuffleSwitch.IsOn; Save(); };
        RepeatSwitch.Toggled += (_, _) => { settings.ShowRepeat = RepeatSwitch.IsOn; Save(); };
        TrackChangeSwitch.Toggled += (_, _) => { settings.ShowOnTrackChange = TrackChangeSwitch.IsOn; Save(); };
        NeverHideSwitch.Toggled += (_, _) => { settings.NeverHide = NeverHideSwitch.IsOn; Save(); };
        DurationSlider.ValueChanged += (_, e) => { settings.Duration = e.NewValue; Save(); };
        ThemeBox.SelectionChanged += (_, _) =>
        {
            settings.Theme = (ElementTheme)ThemeBox.SelectedIndex;
            ApplyTheme();
            Save();
        };
    }

    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
}
