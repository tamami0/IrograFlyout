using System;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace FlyoutApp;

// 入りきらない時だけ左右に往復する文字
public sealed partial class MarqueeText : Grid
{
    private const double PauseSeconds = 0.8, PixelsPerSecond = 40;

    private readonly TextBlock _block = new();
    private readonly TranslateTransform _move = new();
    private Storyboard? _story;

    public MarqueeText()
    {
        _block.RenderTransform = _move;
        var canvas = new Canvas(); // Canvas の中なら文字は省略されず全幅になる
        canvas.Children.Add(_block);
        Children.Add(canvas);

        SizeChanged += (_, e) =>
        {
            Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
            Restart();
        };
        _block.SizeChanged += (_, _) => Restart();
    }

    public string Text
    {
        get => _block.Text;
        set
        {
            if (_block.Text == value) return;
            _block.Text = value;
            Restart();
        }
    }

    public double TextSize
    {
        get => _block.FontSize;
        set { _block.FontSize = value; Height = Math.Ceiling(value * 1.45); }
    }

    public bool Bold
    {
        get => _block.FontWeight.Weight >= 600;
        set => _block.FontWeight = value ? FontWeights.SemiBold : FontWeights.Normal;
    }

    // 隠れてる間は動かさない
    public void Stop()
    {
        _story?.Stop();
        _story = null;
        _move.X = 0;
    }

    public void Restart()
    {
        Stop();

        _block.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        double overflow = _block.DesiredSize.Width - ActualWidth;
        if (ActualWidth <= 0 || overflow <= 1) return;

        double travel = overflow / PixelsPerSecond;
        var animation = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
        void Key(double seconds, double x) => animation.KeyFrames.Add(new LinearDoubleKeyFrame
        {
            KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(seconds)),
            Value = x
        });
        Key(0, 0);
        Key(PauseSeconds, 0);
        Key(PauseSeconds + travel, -overflow);
        Key(PauseSeconds * 2 + travel, -overflow);
        Key(PauseSeconds * 2 + travel * 2, 0);

        Storyboard.SetTarget(animation, _move);
        Storyboard.SetTargetProperty(animation, "X");
        _story = new Storyboard();
        _story.Children.Add(animation);
        _story.Begin();
    }
}
