using System;
using System.IO;
using System.Text.Json;
using BookLibrary.Models;

namespace BookLibrary.Services
{
    /// <summary>
    /// Persists <see cref="UserSettings"/> to
    /// %LOCALAPPDATA%\GrandLibrary\settings.json.
    /// Always returns a valid object — never throws to the caller.
    /// </summary>
    public class SettingsService
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GrandLibrary", "settings.json");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
        };

        public UserSettings Load()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                    return new UserSettings();

                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<UserSettings>(json, JsonOpts)
                       ?? new UserSettings();
            }
            catch { return new UserSettings(); }
        }

        public void Save(UserSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath,
                    JsonSerializer.Serialize(settings, JsonOpts));
            }
            catch { /* best-effort — never crash on settings save */ }
        }
    }
}