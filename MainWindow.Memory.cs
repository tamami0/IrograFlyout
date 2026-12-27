using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace FlyoutApp;

// 隠れて少し経ったら、使ってないメモリを返す
public sealed partial class MainWindow
{
    private DispatcherQueueTimer? _trimTimer;

    private void ScheduleTrim()
    {
        if (_trimTimer == null)
        {
            _trimTimer = DispatcherQueue.CreateTimer();
            _trimTimer.Interval = TimeSpan.FromSeconds(5);
            _trimTimer.IsRepeating = false;
            _trimTimer.Tick += (_, _) =>
            {
                if (AppWindow.IsVisible) return; // また出てる時は何もしない
                GC.Collect();
                GC.WaitForPendingFinalizers(); // COM の参照もここで解放される
                GC.Collect();
                SetProcessWorkingSetSize(GetCurrentProcess(), -1, -1);
            };
        }
        _trimTimer.Stop();
        _trimTimer.Start();
    }

    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr process, nint min, nint max);
}
