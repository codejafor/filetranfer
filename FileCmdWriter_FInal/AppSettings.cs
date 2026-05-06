using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FileCmdWriter
{
    /// <summary>
    /// Persists application settings to a JSON file stored next to the .exe.
    /// </summary>
    public class AppSettings
    {
        // ── Defaults ─────────────────────────────────────────────────────────
        public List<string> DlxDrives  { get; set; } = new() { @"C:\DLX", @"D:\DLX" };
        public string       DataDir    { get; set; } = @"D:\DATA";

        // ── Regional reference INI paths ──────────────────────────────────────
        public string RefIniUS     { get; set; } = "";
        public string RefIniEUR    { get; set; } = "";
        public string RefIniASIA   { get; set; } = "";
        public string RefIniMaster { get; set; } = "";

        // ── Persistence ──────────────────────────────────────────────────────
        private static readonly string SettingsPath =
            Path.Combine(AppContext.BaseDirectory, "settings.json");

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true
        };

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    var s = JsonSerializer.Deserialize<AppSettings>(json);
                    if (s != null) return s;
                }
            }
            catch { /* fall through to defaults */ }

            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, JsonOpts));
            }
            catch { /* silently ignore — settings are best-effort */ }
        }
    }
}
