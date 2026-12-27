using System;
using System.Diagnostics;
using Microsoft.UI.Xaml.Media;

namespace FlyoutApp;

// 音量バーを新しい値まで滑らかに動かす
public sealed partial class MainWindow
{
    private const double VolumeMoveMs = 120; // 控えめに短め

    private readonly Stopwatch _volumeClock = new();
    private double _volumeFrom, _volumeTo;
    private bool _volumeMoving;
    private bool _draggingSlider; // バーを直接操作してる間は動かさない

    private void MoveSlider(double value, bool animate)
    {
        if (_draggingSlider) { StopSlider(); return; }
        if (!animate) { StopSlider(); SetSlider(value); return; }

        _volumeFrom = VolumeSlider.Value; // 連打した時は今の位置から続ける
        _volumeTo = value;
        _volumeClock.Restart();
        if (_volumeMoving) return;
        _volumeMoving = true;
        CompositionTarget.Rendering += OnVolumeFrame;
    }

    private void OnVolumeFrame(object? sender, object e)
    {
        double t = Math.Min(1, _volumeClock.Elapsed.TotalMilliseconds / VolumeMoveMs);
        SetSlider(_volumeFrom + (_volumeTo - _volumeFrom) * (1 - Math.Pow(1 - t, 3)));
        if (t >= 1) StopSlider();
    }

    private void StopSlider()
    {
        if (!_volumeMoving) return;
        _volumeMoving = false;
        CompositionTarget.Rendering -= OnVolumeFrame;
    }

    // ValueChanged で音量が書き戻されないようにして値を入れる
    private void SetSlider(double value)
    {
        _updatingSlider = true;
        VolumeSlider.Value = value;
        _updatingSlider = false;
    }
}
