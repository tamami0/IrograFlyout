using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using WinRT;

namespace FlyoutApp;

// 非アクティブのままでもアクリルの透けが効くようにする
// SystemBackdrop は継承せず、コントローラーをウィンドウに直接つなぐ
public sealed class ActiveAcrylic
{
    private readonly SystemBackdropConfiguration _config = new()
    {
        IsInputActive = true,
        Theme = SystemBackdropTheme.Dark
    };
    private DesktopAcrylicController? _controller;

    public void Attach(Window window)
    {
        _controller = new DesktopAcrylicController();
        _controller.AddSystemBackdropTarget(window.As<ICompositionSupportsSystemBackdrop>());
        _controller.SetSystemBackdropConfiguration(_config);
    }

    public void SetDark(bool dark) =>
        _config.Theme = dark ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
}
