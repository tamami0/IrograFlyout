using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Media;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace FlyoutApp;

// 設定の反映、テーマ、シャッフル/リピート
public sealed partial class MainWindow
{
    private readonly Settings _settings = Settings.Load();
    private readonly ActiveAcrylic _acrylic = new();
    private SettingsWindow? _settingsWindow;

    private void ApplySettings()
    {
        Root.RequestedTheme = _settings.Theme;

        // コンパクト時は操作ボタンを曲名の右に並べて、シャッフル/リピートは使えなくする
        bool compact = _settings.Compact;
        SetCompact(compact);
        Grid.SetColumnSpan(TrackInfo, 1); // 右上は再生ソースの場所
        SourceText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        Grid.SetRowSpan(TrackInfo, compact ? 2 : 1);
        TrackInfo.VerticalAlignment = compact ? VerticalAlignment.Center : VerticalAlignment.Top;
        Grid.SetRowSpan(ArtBorder, 2); // 通常もコンパクトもカバーの横に全部並べる
        Grid.SetRow(Controls, compact ? 0 : 1);
        Grid.SetRowSpan(Controls, compact ? 2 : 1);
        Grid.SetColumn(Controls, compact ? 2 : 1);
        Grid.SetColumnSpan(Controls, compact ? 1 : 2);

        ShuffleButton.Visibility = !compact && _settings.ShowShuffle ? Visibility.Visible : Visibility.Collapsed;
        RepeatButton.Visibility = !compact && _settings.ShowRepeat ? Visibility.Visible : Visibility.Collapsed;

        // 通常は表示中のボタンで横幅を等分、コンパクトは詰めて並べる
        for (int i = 0; i < Controls.ColumnDefinitions.Count; i++)
        {
            bool visible = i == 0 ? compact == false && _settings.ShowShuffle
                : i == 4 ? compact == false && _settings.ShowRepeat
                : true;
            Controls.ColumnDefinitions[i].Width = compact ? GridLength.Auto
                : new GridLength(visible ? 1 : 0, GridUnitType.Star);
        }
        ApplyColors();
    }

    private void ApplyColors()
    {
        bool dark = Root.ActualTheme == ElementTheme.Dark;
        _acrylic.SetDark(dark);
        int border = dark ? 0x00404040 : 0x00D0D0D0;
        DwmSetWindowAttribute(_hwnd, 34 /* BORDER_COLOR */, ref border, sizeof(int));
    }

    private void OpenSettings()
    {
        if (_settingsWindow == null)
        {
            _settingsWindow = new SettingsWindow(_settings, async () =>
            {
                _settings.Save();
                // 隠れてる時は先に出してから変える（動きが見えるように）
                bool wasVisible = AppWindow.IsVisible;
                ShowFlyout();
                if (!wasVisible) await System.Threading.Tasks.Task.Delay(300);
                ApplySettings();
                ShowFlyout();
            });
            _settingsWindow.Closed += (_, _) => { _settingsWindow = null; ScheduleTrim(); };
        }
        _settingsWindow.Activate();
        SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(_settingsWindow));
    }

    // アプリ側が対応してないボタンはグレーになる
    private void UpdateModes(Session session)
    {
        var info = session.GetPlaybackInfo();
        ShuffleButton.IsEnabled = info.Controls.IsShuffleEnabled;
        ShuffleButton.IsChecked = info.IsShuffleActive == true;
        RepeatButton.IsEnabled = info.Controls.IsRepeatEnabled;
        var mode = info.AutoRepeatMode ?? MediaPlaybackAutoRepeatMode.None;
        RepeatButton.IsChecked = mode != MediaPlaybackAutoRepeatMode.None;
        RepeatIcon.Glyph = mode == MediaPlaybackAutoRepeatMode.Track ? "\uE8ED" : "\uE8EE";
    }

    private async void OnShuffle(object s, RoutedEventArgs e)
    {
        if (_session == null) return;
        await _session.TryChangeShuffleActiveAsync(_session.GetPlaybackInfo().IsShuffleActive != true);
        Refresh();
    }

    // オフ → 全曲 → 1曲 → オフ
    private async void OnRepeat(object s, RoutedEventArgs e)
    {
        if (_session == null) return;
        var next = _session.GetPlaybackInfo().AutoRepeatMode switch
        {
            MediaPlaybackAutoRepeatMode.List => MediaPlaybackAutoRepeatMode.Track,
            MediaPlaybackAutoRepeatMode.Track => MediaPlaybackAutoRepeatMode.None,
            _ => MediaPlaybackAutoRepeatMode.List
        };
        await _session.TryChangeAutoRepeatModeAsync(next);
        Refresh();
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
}
