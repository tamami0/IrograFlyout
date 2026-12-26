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
    public ElementTheme Theme { get; set; } = ElementTheme.Default; // Default = システム

    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flyout");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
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
