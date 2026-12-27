using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media;

namespace FlyoutApp;

// 並び替え中に後ろを暗くする（スクショ撮る時みたいな感じ）
public sealed partial class MainWindow
{
    private const double DimAlpha = 120, DimFadeMs = 150; // 濃さは 0〜255

    private readonly Stopwatch _dimClock = new();
    private IntPtr _dim;
    private double _dimValue, _dimFrom, _dimTo;
    private bool _dimFading;
    private WndProc? _dimProc; // GCに回収されないように保持

    private void ShowDim()
    {
        if (_dimProc == null)
        {
            _dimProc = DimWindowProc;
            var wc = new WindowClass
            {
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_dimProc),
                hInstance = GetModuleHandle(null),
                hCursor = LoadCursor(IntPtr.Zero, (IntPtr)32512),
                hbrBackground = GetStockObject(4 /* BLACK_BRUSH */),
                lpszClassName = "IrograFlyoutDim"
            };
            RegisterClass(ref wc);
        }
        if (_dim == IntPtr.Zero)
        {
            // LAYERED | NOACTIVATE | TOOLWINDOW | TOPMOST, POPUP
            _dim = CreateWindowEx(0x08080088, "IrograFlyoutDim", "", 0x80000000, 0, 0, 0, 0,
                IntPtr.Zero, IntPtr.Zero, GetModuleHandle(null), IntPtr.Zero);
            _dimValue = 0;
            SetLayeredWindowAttributes(_dim, 0, 0, 2 /* LWA_ALPHA */);
        }

        // 全モニターを覆って、フライアウトのすぐ後ろに置く
        SetWindowPos(_dim, _hwnd, GetSystemMetrics(76), GetSystemMetrics(77),
            GetSystemMetrics(78), GetSystemMetrics(79), 0x50 /* NOACTIVATE | SHOWWINDOW */);
        FadeDim(DimAlpha);
    }

    private void HideDim()
    {
        if (_dim != IntPtr.Zero) FadeDim(0);
    }

    private void FadeDim(double target)
    {
        _dimFrom = _dimValue;
        _dimTo = target;
        _dimClock.Restart();
        if (_dimFading) return;
        _dimFading = true;
        CompositionTarget.Rendering += OnDimFrame;
    }

    private void OnDimFrame(object? sender, object e)
    {
        double t = Math.Min(1, _dimClock.Elapsed.TotalMilliseconds / DimFadeMs);
        _dimValue = Lerp(_dimFrom, _dimTo, t);
        SetLayeredWindowAttributes(_dim, 0, (byte)_dimValue, 2);
        if (t < 1) return;

        _dimFading = false;
        CompositionTarget.Rendering -= OnDimFrame;
        if (_dimTo == 0)
        {
            DestroyWindow(_dim);
            _dim = IntPtr.Zero;
        }
    }

    private IntPtr DimWindowProc(IntPtr hwnd, uint msg, IntPtr w, IntPtr l)
    {
        if (msg is 0x201 or 0x204) // 暗い所をクリックしたら完了
        {
            DispatcherQueue.TryEnqueue(EndReorder);
            return IntPtr.Zero;
        }
        return DefWindowProc(hwnd, msg, w, l);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClass
    {
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
    }

    [DllImport("user32.dll", EntryPoint = "RegisterClassW", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref WindowClass wc);
    [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")] static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "LoadCursorW")] static extern IntPtr LoadCursor(IntPtr instance, IntPtr name);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("gdi32.dll")] static extern IntPtr GetStockObject(int index);
}
