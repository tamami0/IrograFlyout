using System;
using System.Diagnostics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace FlyoutApp;

// 表示時間のタイマー、バツボタン、ホイール音量調整
public sealed partial class MainWindow
{
    private readonly Stopwatch _hideClock = new();
    private TimeSpan _remaining;
    private bool _hovered;
    private int _wheel;

    // 表示し直した時は最初から数える（ホバー中と「非表示にしない」は止めたまま）
    private void RestartTimer() => StartTimer(TimeSpan.FromSeconds(_settings.Duration));

    private void StartTimer(TimeSpan time)
    {
        _hideTimer.Stop();
        _remaining = time;
        if (_hovered || _settings.NeverHide || _editing) return;
        _hideTimer.Interval = time;
        _hideClock.Restart();
        _hideTimer.Start();
    }

    private void OnPointerEntered(object s, PointerRoutedEventArgs e)
    {
        _hovered = true;
        if (!_hideTimer.IsRunning) return;
        _hideTimer.Stop();
        _remaining -= _hideClock.Elapsed; // 残り時間を覚えておく
    }

    private void OnPointerExited(object s, PointerRoutedEventArgs e)
    {
        // 中の部品の間を移動しただけでも呼ばれるので、本当に外に出たか確かめる
        if (!IsCursorInside()) ResumeTimer();
    }

    private void ResumeTimer()
    {
        if (!_hovered) return;
        _hovered = false;
        StartTimer(TimeSpan.FromSeconds(Math.Max(0.3, _remaining.TotalSeconds)));
    }

    private bool IsCursorInside() =>
        GetCursorPos(out Point p) && GetWindowRect(_hwnd, out Rect r)
        && p.X >= r.Left && p.X < r.Right && p.Y >= r.Top && p.Y < r.Bottom;

    // 音量の監視タイマー(200ms)から呼ぶ
    private void PollFlyout()
    {
        if (!AppWindow.IsVisible) return;
        if (_hovered && !IsCursorInside()) ResumeTimer(); // 離れた通知を取りこぼした時用
        if (!_rendering) Place(); // タスクバーの出入りに追従
    }

    private void OnCloseClick(object s, RoutedEventArgs e)
    {
        EndReorder();
        HideFlyout();
    }

    private void SetupWheel() =>
        VolumeRow.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnVolumeWheel), true);

    private void OnVolumeWheel(object s, PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(VolumeRow);
        _wheel += point.Properties.MouseWheelDelta;
        int steps = _wheel / 120; // タッチパッドの細かい値は貯めてから使う
        _wheel -= steps * 120;
        e.Handled = true;
        if (steps == 0) return;

        ChangeVolume(steps * VolumeStep);
        SyncVolume();
    }
}
