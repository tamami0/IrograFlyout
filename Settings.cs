using System;
using System.IO;
using System.Text.Json;
using Microsoft.UI.Xaml;

namespace FlyoutApp;

public sealed class Settings
{
    public bool Compact { get; set; }
    public bool ShowShuffle { get; set; }
    public bool ShowRepeat { get; set; }
    public bool ShowOnTrackChange { get; set; } // 曲が変わったり再生/停止しただけでも表示する
    public double Duration { get; set; } = 3; // 表示時間（秒）
    public bool NeverHide { get; set; }
    public static string[] DefaultOrder() => new[] { "Shuffle", "Previous", "Play", "Next", "Repeat" };
    public string[] ButtonOrder { get; set; } = DefaultOrder(); // 操作ボタンの並び
    public ElementTheme Theme { get; set; } = ElementTheme.Default; // Default = システム

    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flyout");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public static Settings Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
            settings.Duration = Math.Clamp(settings.Duration, 0.5, 30);
            // 壊れた並び（足りない・重複）は標準に戻す
            var expected = new System.Collections.Generic.HashSet<string>(DefaultOrder());
            if (settings.ButtonOrder?.Length != expected.Count || !expected.SetEquals(settings.ButtonOrder))
                settings.ButtonOrder = DefaultOrder();
            return settings;
        }
        catch { return new(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
}
