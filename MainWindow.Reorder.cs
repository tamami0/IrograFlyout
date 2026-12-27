using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace FlyoutApp;

// 操作ボタンの並び替えモード
public sealed partial class MainWindow
{
    private bool _editing, _dragging;
    private string _selected = "Play";

    private Control ButtonFor(string name) => name switch
    {
        "Shuffle" => ShuffleButton,
        "Previous" => PreviousButton,
        "Next" => NextButton,
        "Repeat" => RepeatButton,
        _ => PlayButton
    };

    private void SetupReorder()
    {
        Controls.PointerPressed += OnReorderPressed;
        Controls.PointerMoved += OnReorderMoved;
        Controls.PointerReleased += (_, e) => { _dragging = false; Controls.ReleasePointerCapture(e.Pointer); };
        Controls.PointerCaptureLost += (_, _) => _dragging = false;
        Root.PreviewKeyDown += OnReorderKey;
        Activated += (_, e) =>
        {
            // 他の場所をクリックしたら完了扱い
            if (_editing && e.WindowActivationState == WindowActivationState.Deactivated) EndReorder();
        };
    }

    private void BeginReorder()
    {
        _editing = true;
        _selected = "Play";
        EditBar.Visibility = Visibility.Visible;
        MediaPanel.Visibility = Visibility.Visible; // 曲が無くてもボタンは出す
        ApplySettings();
        UpdateEditLook();
        ShowFlyout();
        ShowDim();

        SetNoActivate(false); // 並び替え中だけキー操作を受け取る
        Activate();
        SetForegroundWindow(_hwnd);
        DoneButton.Focus(FocusState.Programmatic);
    }

    private void EndReorder()
    {
        if (!_editing) return;
        _editing = _dragging = false;
        SetNoActivate(true);
        HideDim();
        EditBar.Visibility = Visibility.Collapsed;
        if (_session == null) MediaPanel.Visibility = Visibility.Collapsed;
        _settings.Save();
        ApplySettings();
        UpdateEditLook();
        ShowFlyout();
    }

    private void SetNoActivate(bool on)
    {
        long ex = GetWindowLongPtr(_hwnd, -20).ToInt64();
        ex = on ? ex | 0x08000000L : ex & ~0x08000000L;
        SetWindowLongPtr(_hwnd, -20, (IntPtr)ex);
    }

    // 並び替え中はボタンを押せなくして、選んでるもの以外を薄くする
    private void UpdateEditLook()
    {
        foreach (var name in _settings.ButtonOrder)
        {
            var button = ButtonFor(name);
            button.IsHitTestVisible = !_editing;
            button.IsTabStop = !_editing;
            button.Opacity = !_editing || name == _selected ? 1 : 0.45;
        }
    }

    // 並び順を画面に反映（移動の動きは SetupAnimations の設定で付く）
    private void ApplyOrder(bool compact)
    {
        for (int i = 0; i < _settings.ButtonOrder.Length; i++)
        {
            var button = ButtonFor(_settings.ButtonOrder[i]);
            Grid.SetColumn(button, i);
            Controls.ColumnDefinitions[i].Width = compact ? GridLength.Auto
                : new GridLength(button.Visibility == Visibility.Visible ? 1 : 0, GridUnitType.Star);
        }
    }

    private void MoveSelected(int index)
    {
        var order = _settings.ButtonOrder.ToList();
        index = Math.Clamp(index, 0, order.Count - 1);
        if (order.IndexOf(_selected) == index) return;
        order.Remove(_selected);
        order.Insert(index, _selected);
        _settings.ButtonOrder = order.ToArray();
        ApplyOrder(false);
    }

    // 並び替え中は5個が等間隔なので、横位置から何番目かが分かる
    private int IndexAt(PointerRoutedEventArgs e) => Math.Clamp(
        (int)(e.GetCurrentPoint(Controls).Position.X / (Controls.ActualWidth / 5)), 0, 4);

    private void OnReorderPressed(object s, PointerRoutedEventArgs e)
    {
        if (!_editing) return;
        _selected = _settings.ButtonOrder[IndexAt(e)];
        _dragging = Controls.CapturePointer(e.Pointer);
        UpdateEditLook();
    }

    private void OnReorderMoved(object s, PointerRoutedEventArgs e)
    {
        if (_editing && _dragging) MoveSelected(IndexAt(e));
    }

    private void OnReorderKey(object s, KeyRoutedEventArgs e)
    {
        if (!_editing) return;
        if (e.Key == VirtualKey.Escape) EndReorder();
        else if (e.Key is VirtualKey.Left or VirtualKey.Right)
            MoveSelected(Array.IndexOf(_settings.ButtonOrder, _selected) + (e.Key == VirtualKey.Left ? -1 : 1));
        else return;
        e.Handled = true;
    }

    private void OnReorderDone(object s, RoutedEventArgs e) => EndReorder();

    private void OnReorderReset(object s, RoutedEventArgs e)
    {
        _settings.ButtonOrder = Settings.DefaultOrder();
        ApplyOrder(false);
    }
}
