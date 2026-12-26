using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using NAudio.CoreAudioApi;
using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace FlyoutApp;

public sealed partial class MainWindow : Window
{
    private const int VolumeStep = 2; // Windows標準と同じ

    private readonly IntPtr _hwnd;
    private readonly DispatcherQueueTimer _hideTimer;
    private readonly DispatcherQueueTimer _volumeTimer;
    private readonly MMDeviceEnumerator _devices = new();
    private MMDevice? _device; // 毎回作り直さず使い回す
    private readonly HookProc _hookProc; // GCに回収されないように保持

    private (string Id, int Volume, bool Mute)? _audio;
    private bool _updatingSlider;

    private Manager? _manager;
    private Session? _session;
    private string _lastTrack = "";
    private Status? _lastStatus;
    private int _version;

    public MainWindow()
    {
        InitializeComponent();
        _acrylic.Attach(this);
        _hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        SetupWindow();
        ApplySettings();
        SetupAnimations();

        _hideTimer = DispatcherQueue.CreateTimer();
        _hideTimer.Interval = TimeSpan.FromSeconds(3);
        _hideTimer.IsRepeating = false;
        _hideTimer.Tick += (_, _) => HideFlyout();

        // 他アプリからの音量変更や、出力デバイス切り替えもここで拾う
        SyncVolume();
        _volumeTimer = DispatcherQueue.CreateTimer();
        _volumeTimer.Interval = TimeSpan.FromMilliseconds(200);
        _volumeTimer.Tick += (_, _) => { if (SyncVolume()) ShowFlyout(); };
        _volumeTimer.Start();

        _hookProc = KeyboardHook;
        SetWindowsHookEx(13 /* WH_KEYBOARD_LL */, _hookProc, GetModuleHandle(null), 0);

        ShowFlyout(); // 起動確認用に一回出す
        InitMedia();
    }

    // ---------- ウィンドウ ----------

    private void OnPointerEntered(object s, PointerRoutedEventArgs e) => _hideTimer.Stop();
    private void OnPointerExited(object s, PointerRoutedEventArgs e) => _hideTimer.Start();

    // ---------- 音量 ----------

    private void WithDevice(Action<MMDevice> action)
    {
        try
        {
            var current = _devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            if (_device?.ID != current.ID) // 出力デバイスが切り替わった時だけ差し替える
            {
                _device?.Dispose();
                _device = current;
            }
            else current.Dispose();
            action(_device);
        }
        catch (COMException ex)
        {
            _device?.Dispose();
            _device = null;
            System.Diagnostics.Debug.WriteLine(ex); // 出力デバイスが無いなど
        }
    }

    // 画面を今の音量に合わせる。変化があれば true
    private bool SyncVolume()
    {
        bool changed = false;
        WithDevice(device =>
        {
            var endpoint = device.AudioEndpointVolume;
            var now = (device.ID, (int)Math.Round(endpoint.MasterVolumeLevelScalar * 100), endpoint.Mute);
            if (_audio == now) return;
            changed = _audio != null;
            _audio = now;

            var (_, volume, mute) = now;
            _updatingSlider = true;
            VolumeSlider.Value = volume;
            _updatingSlider = false;
            VolumeText.Text = volume.ToString();
            VolumeIcon.Glyph = mute ? "\uE74F"
                : volume == 0 ? "\uE992"
                : volume < 33 ? "\uE993"
                : volume < 66 ? "\uE994"
                : "\uE995";
        });
        return changed;
    }

    private void ChangeVolume(int delta) => WithDevice(device =>
    {
        var endpoint = device.AudioEndpointVolume;
        int volume = (int)Math.Round(endpoint.MasterVolumeLevelScalar * 100);
        endpoint.MasterVolumeLevelScalar = Math.Clamp(volume + delta, 0, 100) / 100f;
        if (delta > 0) endpoint.Mute = false;
    });

    private void ToggleMute() => WithDevice(device =>
        device.AudioEndpointVolume.Mute = !device.AudioEndpointVolume.Mute);

    private void OnMute(object s, RoutedEventArgs e) { ToggleMute(); SyncVolume(); }

    private void OnSliderChanged(object s, RangeBaseValueChangedEventArgs e)
    {
        if (_updatingSlider) return;
        WithDevice(device => device.AudioEndpointVolume.MasterVolumeLevelScalar = (float)(e.NewValue / 100));
        SyncVolume();
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    // ---------- キー ----------

    // 音量キーはここで握りつぶす → Windows標準の表示が出なくなる
    private IntPtr KeyboardHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            int vk = Marshal.ReadInt32(lParam);
            bool down = wParam == 0x100 || wParam == 0x104; // KEYDOWN / SYSKEYDOWN

            if (vk is >= 0xAD and <= 0xAF) // ミュート / 下げる / 上げる
            {
                if (down)
                {
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        if (vk == 0xAD) ToggleMute();
                        else ChangeVolume(vk == 0xAF ? VolumeStep : -VolumeStep);
                        SyncVolume();
                        ShowFlyout();
                    });
                }
                return 1;
            }

            if (down && vk is >= 0xB0 and <= 0xB3) // 曲送りなどは素通しして表示だけ
                DispatcherQueue.TryEnqueue(ShowFlyout);
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    // ---------- 曲情報 ----------

    private async void InitMedia()
    {
        _manager = await Manager.RequestAsync();
        _manager.CurrentSessionChanged += (_, _) => DispatcherQueue.TryEnqueue(Attach);
        Attach();
    }

    private void Attach()
    {
        if (_session != null)
        {
            _session.MediaPropertiesChanged -= OnMediaChanged;
            _session.PlaybackInfoChanged -= OnPlaybackChanged;
        }
        _session = _manager?.GetCurrentSession();
        if (_session == null)
        {
            _version++;
            MediaPanel.Visibility = Visibility.Collapsed;
            return;
        }
        _session.MediaPropertiesChanged += OnMediaChanged;
        _session.PlaybackInfoChanged += OnPlaybackChanged;
        Refresh();
    }

    private void OnMediaChanged(Session s, MediaPropertiesChangedEventArgs e) => DispatcherQueue.TryEnqueue(Refresh);
    private void OnPlaybackChanged(Session s, PlaybackInfoChangedEventArgs e) => DispatcherQueue.TryEnqueue(Refresh);

    private async void Refresh()
    {
        var session = _session;
        if (session == null) return;
        int version = ++_version;
        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            BitmapImage? image = null;
            if (props.Thumbnail != null)
            {
                using var stream = await props.Thumbnail.OpenReadAsync();
                // 元の解像度のまま持たず、表示サイズで読み込む
                image = new BitmapImage { DecodePixelType = DecodePixelType.Logical, DecodePixelHeight = 76 };
                await image.SetSourceAsync(stream);
            }
            if (version != _version) return; // 古い更新は捨てる

            var status = session.GetPlaybackInfo().PlaybackStatus;
            TitleText.Text = props.Title;
            ArtistText.Text = props.Artist;
            SourceText.Text = SourceName(session.SourceAppUserModelId);
            Art.Source = image;
            PlayIcon.Glyph = status == Status.Playing ? "\uE769" : "\uE768";
            MediaPanel.Visibility = Visibility.Visible;
            UpdateModes(session);

            var track = $"{props.Title}\n{props.Artist}";
            if (_settings.ShowOnTrackChange && (track != _lastTrack || status != _lastStatus)) ShowFlyout();
            _lastTrack = track;
            _lastStatus = status;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    // 再生元アプリの表示名。Windows から取れない時は ID から作る
    private static string SourceName(string id)
    {
        try
        {
            var name = Windows.ApplicationModel.AppInfo.GetFromAppUserModelId(id).DisplayInfo.DisplayName;
            if (!string.IsNullOrWhiteSpace(name)) return name;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }

        var fallback = id.Split('!')[0].Split('\\')[^1].Split('_')[0];
        if (fallback.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) fallback = fallback[..^4];
        return fallback.ToLowerInvariant() switch
        {
            "msedge" => "Edge",
            "chrome" => "Chrome",
            "firefox" or "308046b0af4a39cb" => "Firefox",
            "spotify" => "Spotify",
            _ => fallback
        };
    }

    private async void OnPrevious(object s, RoutedEventArgs e) { if (_session != null) await _session.TrySkipPreviousAsync(); }
    private async void OnPlayPause(object s, RoutedEventArgs e) { if (_session != null) await _session.TryTogglePlayPauseAsync(); }
    private async void OnNext(object s, RoutedEventArgs e) { if (_session != null) await _session.TrySkipNextAsync(); }

    // ---------- Win32 ----------

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
