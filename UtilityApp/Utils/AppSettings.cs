using System.IO;
using System.Text.Json;

namespace UtilityApp.Utils;

public class AppSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "UtilityApp",
        "settings.json");

    public string LastDownloadedSong { get; set; } = "No downloads yet";
    public List<string> CachedArtists { get; set; } = new();
    public int ReferenceFileCount { get; set; } = 0;

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch (Exception)
        {
            // If loading fails, return default settings
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions 
            { 
                WriteIndented = true,
            });
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception)
        {
            // Silently fail if we can't save settings
        }
    }
}

