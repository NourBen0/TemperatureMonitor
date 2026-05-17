using System;
using System.IO;
using System.Text.Json;

namespace TemperatureMonitor
{
    /// <summary>
    /// Charge et sauvegarde la configuration dans config.json.
    /// </summary>
    public static class ConfigService
    {
        private static readonly string ConfigPath =
            Path.Combine(AppContext.BaseDirectory, "config.json");

        private static readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true
        };

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<AppConfig>(json, _options)
                           ?? new AppConfig();
                }
            }
            catch (Exception ex)
            {
                // Fichier corrompu → config par défaut
                Console.WriteLine($"Config non chargeable : {ex.Message}");
            }

            return new AppConfig();
        }

        public static void Save(AppConfig config)
        {
            try
            {
                string json = JsonSerializer.Serialize(config, _options);
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Impossible de sauvegarder la config : {ex.Message}");
            }
        }
    }
}
