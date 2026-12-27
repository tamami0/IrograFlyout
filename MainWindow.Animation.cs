using System;
using System.Diagnostics;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;

namespace FlyoutApp;

// ボタンの出入りと、コンパクト切り替えのアニメーション
public sealed partial class MainWindow
{
    private const double LayoutMs = 250;

    private readonly Stopwatch _layoutClock = new();
    private double _compact, _compactFrom, _compactTo; // 0 = 通常, 1 = コンパクト
    private bool _layoutAnimating;

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private void SetCompact(bool compact)
    {
        _compactTo = compact ? 1 : 0;
        _compactFrom = _compact;
        _layoutAnimating = AppWindow.IsVisible && _compactFrom != _compactTo;
        if (_layoutAnimating) _layoutClock.Restart();
        else ApplyLayout(_compactTo);
    }

    private readonly Stopwatch _closeClock = new();
    private double _close, _closeFrom, _closeTo; // 0 = バツなし, 1 = バツあり
    private bool _closeAnimating;

    private void SetCloseVisible(bool visible)
    {
        _closeTo = visible ? 1 : 0;
        _closeFrom = _close;
        _closeAnimating = AppWindow.IsVisible && _closeFrom != _closeTo;
        if (_closeAnimating) _closeClock.Restart();
        else ApplyClose(_closeTo);
    }

    // 幅も一緒に変えるので、音量バーが滑らかに伸び縮みする
    private void ApplyClose(double t)
    {
        _close = t;
        CloseButton.Visibility = t > 0 ? Visibility.Visible : Visibility.Collapsed;
        CloseButton.Width = 28 * t;
        CloseButton.Margin = new Thickness(6 * t, 0, 0, 0);
        CloseButton.Opacity = t;
        double scale = 0.4 + 0.6 * t; // シャッフル/リピートと同じ拡大率
        CloseButton.RenderTransform = new ScaleTransform { ScaleX = scale, ScaleY = scale };
    }

    // OnFrame から毎フレーム呼ぶ。ウィンドウの高さも同じ値を使うのでズレない
    private void StepLayout()
    {
        if (_closeAnimating)
        {
            double c = Math.Min(1, _closeClock.Elapsed.TotalMilliseconds / LayoutMs);
            ApplyClose(Lerp(_closeFrom, _closeTo, 1 - Math.Pow(1 - c, 3)));
            _closeAnimating = c < 1;
        }

        if (!_layoutAnimating) return;
        double t = Math.Min(1, _layoutClock.Elapsed.TotalMilliseconds / LayoutMs);
        ApplyLayout(Lerp(_compactFrom, _compactTo, 1 - Math.Pow(1 - t, 3)));
        _layoutAnimating = t < 1;
    }

    private void ApplyLayout(double c)
    {
        _compact = c;
        double padding = Lerp(10, 6, c);
        Root.Padding = new Thickness(14, padding, 14, padding);
        Root.Spacing = Lerp(10, 4, c);
        MediaPanel.Height = Lerp(76, 44, c);
        ArtBorder.Width = ArtBorder.Height = Lerp(76, 44, c);

        // ボタンは通常が大きめ、コンパクトが小さめ
        foreach (var child in Controls.Children)
        {
            var button = (FrameworkElement)child;
            button.Width = Lerp(40, 32, c);
            button.Height = Lerp(32, 30, c);
        }
        ShuffleIcon.FontSize = PreviousIcon.FontSize = PlayIcon.FontSize =
            NextIcon.FontSize = RepeatIcon.FontSize = Lerp(16, 14, c);
    }

    private void SetupAnimations()
    {
        var compositor = ElementCompositionPreview.GetElementVisual(Root).Compositor;
        var ease = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
        var duration = TimeSpan.FromMilliseconds(LayoutMs);

        // 位置が変わる時は滑って移動する
        var move = compositor.CreateVector3KeyFrameAnimation();
        move.Target = "Offset";
        move.InsertExpressionKeyFrame(1, "this.FinalValue", ease);
        move.Duration = duration;
        var moves = compositor.CreateImplicitAnimationCollection();
        moves["Offset"] = move;

        void Slide(UIElement element) =>
            ElementCompositionPreview.GetElementVisual(element).ImplicitAnimations = moves;

        Slide(TrackInfo);
        Slide(Controls);
        foreach (var child in Controls.Children) Slide(child);

        // 出る時は拡大しながらフェードイン、消える時は逆
        ICompositionAnimationBase Pop(float from, float to)
        {
            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.Target = "Opacity";
            fade.InsertKeyFrame(0, from);
            fade.InsertKeyFrame(1, to, ease);
            fade.Duration = duration;

            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.Target = "Scale";
            scale.InsertKeyFrame(0, new Vector3(Lerp01(from), Lerp01(from), 1));
            scale.InsertKeyFrame(1, new Vector3(Lerp01(to), Lerp01(to), 1), ease);
            scale.Duration = duration;

            var group = compositor.CreateAnimationGroup();
            group.Add(fade);
            group.Add(scale);
            return group;
        }

        static float Lerp01(float t) => 0.4f + 0.6f * t;

        foreach (var button in new UIElement[] { ShuffleButton, RepeatButton })
        {
            var visual = ElementCompositionPreview.GetElementVisual(button);
            var center = compositor.CreateExpressionAnimation(
                "Vector3(this.Target.Size.X / 2, this.Target.Size.Y / 2, 0)");
            visual.StartAnimation("CenterPoint", center); // 中心から拡大
            ElementCompositionPreview.SetImplicitShowAnimation(button, Pop(0, 1));
            ElementCompositionPreview.SetImplicitHideAnimation(button, Pop(1, 0));
        }
    }
}
