using System.Threading;
using Microsoft.UI.Xaml;

namespace FlyoutApp;

public partial class App : Application
{
    private Mutex? _mutex;
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
        // 落ちた時の原因を crash.log に残す
        UnhandledException += (_, e) => System.IO.File.AppendAllText(
            System.IO.Path.Combine(System.AppContext.BaseDirectory, "crash.log"),
            $"{System.DateTime.Now}\n{e.Message}\n{e.Exception}\n\n");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // 二重起動すると音量が2倍動くので防ぐ
        _mutex = new Mutex(true, "FlyoutApp.SingleInstance", out bool first);
        if (!first) { Exit(); return; }

        // Activate() は呼ばない（フォーカスを奪わないため）
        _window = new MainWindow();
    }
}
