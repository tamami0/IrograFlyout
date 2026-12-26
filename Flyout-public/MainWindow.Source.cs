using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Xaml.Input;

namespace FlyoutApp;

// カバー画像を押したら再生ソースのウィンドウを前に出す
public sealed partial class MainWindow
{
    private void OnArtTapped(object s, TappedRoutedEventArgs e)
    {
        if (_session == null) return;
        var id = _session.SourceAppUserModelId;
        try
        {
            var window = FindSourceWindow(id);
            if (window != IntPtr.Zero)
            {
                if (IsIconic(window)) ShowWindow(window, 9 /* SW_RESTORE */);
                SwitchToThisWindow(window, true);
            }
            else
            {
                // ウィンドウが無い（トレイに入ってるなど）時はアプリを呼び出す
                Process.Start("explorer.exe", $"shell:AppsFolder\\{id}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    // 手前にあるものから順に探す
    private static IntPtr FindSourceWindow(string id)
    {
        var processName = id.Split('!')[0].Split('\\')[^1];
        if (processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) processName = processName[..^4];
        if (processName.Equals("308046B0AF4A39CB", StringComparison.OrdinalIgnoreCase)) processName = "firefox";

        IntPtr found = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            // 見えてない、タイトルが無い、子ダイアログ、ツール/最前面ウィンドウ(PiPなど)は飛ばす
            if (!IsWindowVisible(hwnd) || GetWindowTextLength(hwnd) == 0 || GetWindow(hwnd, 4 /* GW_OWNER */) != IntPtr.Zero)
                return true;
            if ((GetWindowLongPtr(hwnd, -20).ToInt64() & 0x88) != 0) return true;

            try
            {
                GetWindowThreadProcessId(hwnd, out uint pid);
                using var process = Process.GetProcessById((int)pid);
                bool match = process.ProcessName.Equals(processName, StringComparison.OrdinalIgnoreCase);
                if (!match)
                {
                    // ストアアプリはプロセス名じゃなくてアプリIDで比べる
                    uint length = 512;
                    var appId = new StringBuilder((int)length);
                    match = GetApplicationUserModelId(process.Handle, ref length, appId) == 0
                        && appId.ToString().Equals(id, StringComparison.OrdinalIgnoreCase);
                }
                if (match) found = hwnd;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex); // 権限が無いプロセスなど
            }
            return found == IntPtr.Zero;
        }, IntPtr.Zero);
        return found;
    }

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc proc, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr hwnd, bool altTab);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint command);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr process, ref uint length, StringBuilder id);
}
