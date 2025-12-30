using ADBTools.Models;
using System.IO;
using System.Text.Json;

namespace ADBTools.Services
{
    public class ConfigService
    {
        private const string ConfigFile = "wifi_config.json";
        private const string DeviceHistoryFile = "device_history.json";
        private const string AppSettingsFile = "app_settings.json";

        public async Task SaveWifiListAsync(List<SavedWifi> wifiList)
        {
            try
            {
                var json = JsonSerializer.Serialize(wifiList, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(ConfigFile, json);
            }
            catch
            {
                // Ignore errors
            }
        }

        public async Task<List<SavedWifi>> LoadWifiListAsync()
        {
            try
            {
                if (File.Exists(ConfigFile))
                {
                    var json = await File.ReadAllTextAsync(ConfigFile);
                    var list = JsonSerializer.Deserialize<List<SavedWifi>>(json);
                    return list ?? new List<SavedWifi>();
                }
            }
            catch
            {
                // Ignore errors
            }
            return new List<SavedWifi>();
        }
        
        public async Task SaveDeviceHistoryAsync(List<string> history)
        {
            try
            {
                var json = JsonSerializer.Serialize(history, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(DeviceHistoryFile, json);
            }
            catch
            {
                // Ignore errors
            }
        }
        
        public async Task<List<string>> LoadDeviceHistoryAsync()
        {
            try
            {
                if (File.Exists(DeviceHistoryFile))
                {
                    var json = await File.ReadAllTextAsync(DeviceHistoryFile);
                    var list = JsonSerializer.Deserialize<List<string>>(json);
                    return list ?? new List<string>();
                }
            }
            catch
            {
                // Ignore errors
            }
            return new List<string>();
        }

        public async Task SaveAdbPathAsync(string path)
        {
            try
            {
                var settings = new Dictionary<string, string> { { "AdbPath", path } };
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(AppSettingsFile, json);
            }
            catch
            {
                // Ignore
            }
        }

        public async Task<string?> LoadAdbPathAsync()
        {
            try
            {
                if (File.Exists(AppSettingsFile))
                {
                    var json = await File.ReadAllTextAsync(AppSettingsFile);
                    var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (settings != null && settings.TryGetValue("AdbPath", out var path))
                    {
                        return path;
                    }
                }
            }
            catch
            {
                // Ignore
            }
            return null;
        }
    }
}
