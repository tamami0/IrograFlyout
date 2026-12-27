using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace FlyoutApp;

// システムトレイのアイコンとメニュー
public sealed partial class MainWindow
{
    private const uint TrayMessage = 0x8001; // WM_APP + 1
    private uint _taskbarCreated;
    private NotifyIconData _icon;

    private void AddTrayIcon()
    {
        _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        ExtractIconEx(Environment.SystemDirectory + @"\SndVol.exe", 0, IntPtr.Zero, out IntPtr handle, 1);
        if (handle == IntPtr.Zero) handle = LoadIcon(IntPtr.Zero, (IntPtr)32512);

        _icon = new NotifyIconData
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = 0x7, // MESSAGE | ICON | TIP
            uCallbackMessage = TrayMessage,
            hIcon = handle,
            szTip = "IrograFlyout",
            szInfo = "",
            szInfoTitle = ""
        };
        Shell_NotifyIcon(0 /* ADD */, ref _icon);
    }

    private IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr w, IntPtr l)
    {
        if (msg == 0x83 && w != IntPtr.Zero) return IntPtr.Zero; // 枠を無くす

        // エクスプローラーが再起動したらアイコンを登録し直す
        if (msg == _taskbarCreated && _taskbarCreated != 0) Shell_NotifyIcon(0, ref _icon);

        if (msg == TrayMessage)
        {
            int mouse = (int)(l.ToInt64() & 0xFFFF);
            if (mouse == 0x202) DispatcherQueue.TryEnqueue(OpenSettings); // 左クリック
            if (mouse == 0x205) ShowTrayMenu();                           // 右クリック
            return IntPtr.Zero;
        }
        return CallWindowProc(_oldWndProc, hwnd, msg, w, l);
    }

    private void ShowTrayMenu()
    {
        IntPtr menu = CreatePopupMenu();
        AppendMenu(menu, 0, (UIntPtr)1, "設定");
        AppendMenu(menu, 0, (UIntPtr)2, "終了");
        GetCursorPos(out Point p);
        SetForegroundWindow(_hwnd); // 外をクリックしたらメニューが閉じるように
        int command = TrackPopupMenuEx(menu, 0x102 /* RETURNCMD | RIGHTBUTTON */, p.X, p.Y, _hwnd, IntPtr.Zero);
        DestroyMenu(menu);

        if (command == 1) DispatcherQueue.TryEnqueue(OpenSettings);
        if (command == 2)
        {
            Shell_NotifyIcon(2 /* DELETE */, ref _icon);
            Application.Current.Exit();
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID, uFlags, uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(uint message, ref NotifyIconData data);
    [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode)] static extern uint ExtractIconEx(string file, int index, IntPtr large, out IntPtr small, uint count);
    [DllImport("user32.dll", EntryPoint = "LoadIconW")] static extern IntPtr LoadIcon(IntPtr instance, IntPtr name);
    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", EntryPoint = "AppendMenuW", CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string text);
    [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr parameters);
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
}
