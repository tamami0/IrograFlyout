using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;

namespace FlyoutApp;

// 枠・角丸・位置・出し入れアニメーション
public sealed partial class MainWindow
{
    private const double SlideInMs = 250, SlideOutMs = 170;

    private readonly Stopwatch _clock = new();
    private double _offset = 1; // 0 = 表示位置, 1 = 下に隠れた位置
    private double _from, _to = 1;
    private bool _animating, _rendering;
    private int _width, _height, _gap;
    private double _scale = 1;
    private (IntPtr, int, int, int, int) _last;
    private WndProc? _wndProc;
    private IntPtr _oldWndProc;

    private void SetupWindow()
    {
        var presenter = OverlappedPresenter.Create();
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsAlwaysOnTop = true;
        presenter.IsResizable = false;
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;

        // WM_NCCALCSIZE に 0 を返して枠の領域を丸ごと無くす
        _wndProc = WindowProc;
        _oldWndProc = SetWindowLongPtr(_hwnd, -4, Marshal.GetFunctionPointerForDelegate(_wndProc));

        long style = GetWindowLongPtr(_hwnd, -16).ToInt64();
        style = (style & ~0x00C40000L) | 0x80000000L; // CAPTION/THICKFRAME を外して POPUP
        SetWindowLongPtr(_hwnd, -16, (IntPtr)style);

        long ex = GetWindowLongPtr(_hwnd, -20).ToInt64();
        ex = (ex & ~0x301L) | 0x08000000L | 0x80L; // 立体枠を外す + NOACTIVATE + TOOLWINDOW
        SetWindowLongPtr(_hwnd, -20, (IntPtr)ex);
        SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x37);

        int round = 2;
        DwmSetWindowAttribute(_hwnd, 33, ref round, sizeof(int));
        AddTrayIcon();
    }

    private void ShowFlyout()
    {
        ApplyColors();
        double scale = GetDpiForWindow(_hwnd) / 96.0;
        _width = (int)(340 * scale);
        _scale = scale;
        _gap = (int)(12 * scale);

        if (!AppWindow.IsVisible)
        {
            _hovered = false;
            _offset = 1;
            _last = default;
            Place();
            AppWindow.Show(false);
            TitleText.Restart(); // 出るたびに文字は先頭から
            ArtistText.Restart();
            _last = default; // Show で重なり順が変わるので置き直す
        }
        EnsureRendering();
        AnimateTo(0);
        Place();

        RestartTimer();
    }

    private void HideFlyout()
    {
        _hideTimer.Stop();
        _hovered = false;
        if (!AppWindow.IsVisible) return;
        AnimateTo(1);
        EnsureRendering();
    }

    private void EnsureRendering()
    {
        if (_rendering) return;
        _rendering = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void Place()
    {
        // コンパクト切り替え中は高さも少しずつ変わる
        bool hasMedia = MediaPanel.Visibility == Microsoft.UI.Xaml.Visibility.Visible;
        _height = (int)Math.Round((Lerp(hasMedia ? 138 : 54, hasMedia ? 94 : 46, _compact) + (_editing ? 86 : 0)) * _scale);

        var screen = DisplayArea.Primary.OuterBounds;
        int screenBottom = screen.Y + screen.Height;
        int bottom = screenBottom;
        IntPtr after = (IntPtr)(-1); // HWND_TOPMOST

        // タスクバーが出ていればその上、自動で隠れていれば画面の下端に合わせる
        IntPtr tray = FindWindow("Shell_TrayWnd", null);
        if (tray != IntPtr.Zero && GetWindowRect(tray, out var r))
        {
            if (r.Top < screenBottom - 8 && r.Top > screen.Y + screen.Height / 2) bottom = r.Top;
            if (!_editing && (GetWindowLongPtr(tray, -20).ToInt64() & 0x8) != 0) after = tray; // 裏から出す（並び替え中は手前に出す）
        }

        int shownY = bottom - _height - _gap;
        int y = shownY + (int)Math.Round(_offset * (_height + _gap));
        var next = (after, screen.X + (screen.Width - _width) / 2, y, _width, _height);
        if (next == _last) return;
        _last = next;
        SetWindowPos(_hwnd, after, next.Item2, y, _width, _height, 0x10);
    }

    private void AnimateTo(double target)
    {
        if (_to == target && (_animating || _offset == target)) return;
        _from = _offset;
        _to = target;
        _animating = true;
        _clock.Restart();
    }

    // 表示中は毎フレーム。タスクバーが出たり隠れたりしても追従する
    private void OnFrame(object? sender, object e)
    {
        StepLayout();
        if (_animating)
        {
            double t = Math.Min(1, _clock.Elapsed.TotalMilliseconds / (_to == 0 ? SlideInMs : SlideOutMs));
            double eased = _to == 0 ? 1 - Math.Pow(1 - t, 3) : t * t * t;
            _offset = _from + (_to - _from) * eased;
            _animating = t < 1;
        }
        Place();

        if (!_animating && _to == 1)
        {
            _rendering = false;
            CompositionTarget.Rendering -= OnFrame;
            AppWindow.Hide();
            TitleText.Stop();
            ArtistText.Stop();
            ScheduleTrim();
        }
        else if (!_animating && !_layoutAnimating && !_closeAnimating && _settings.NeverHide)
        {
            // 出しっぱなしの時は毎フレーム回さない（追従は 200ms タイマーで）
            _rendering = false;
            CompositionTarget.Rendering -= OnFrame;
        }
    }

    private delegate IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", EntryPoint = "CallWindowProcW")] static extern IntPtr CallWindowProc(IntPtr proc, IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string className, string? windowName);
}
