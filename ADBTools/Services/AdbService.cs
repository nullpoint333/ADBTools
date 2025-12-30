using ADBTools.Models;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO;

namespace ADBTools.Services
{
    public class AdbService
    {
        public static string AdbExePath { get; set; } = "adb";

        public async Task<List<AdbDevice>> GetDevicesAsync()
        {
            var output = await RunAdbCommandAsync("devices -l");
            var devices = new List<AdbDevice>();
            
            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.StartsWith("List of devices") || string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    var device = new AdbDevice
                    {
                        Serial = parts[0],
                        State = parts[1]
                    };

                    foreach (var part in parts)
                    {
                        if (part.StartsWith("model:")) device.Model = part.Substring(6);
                        if (part.StartsWith("product:")) device.Product = part.Substring(8);
                    }

                    devices.Add(device);
                }
            }

            return devices;
        }

        public async Task<string> GetDeviceIpAsync(string serial)
        {
            var output = await RunAdbCommandAsync($"-s {serial} shell ip addr show wlan0");
            var match = Regex.Match(output, @"inet\s+(\d+\.\d+\.\d+\.\d+)");
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
            
            output = await RunAdbCommandAsync($"-s {serial} shell ip route");
            match = Regex.Match(output, @"src\s+(\d+\.\d+\.\d+\.\d+)");
            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            return "未知";
        }

        public async Task<string> GetDeviceWifiSsidAsync(string serial)
        {
            var output = await RunAdbCommandAsync($"-s {serial} shell dumpsys wifi");
            
            var match = Regex.Match(output, @"SSID:\s*""([^""]+)""");
            if (match.Success) return match.Groups[1].Value;

            match = Regex.Match(output, @"SSID:\s*([^\s,]+)");
            if (match.Success && match.Groups[1].Value != "<unknown ssid>") return match.Groups[1].Value;

            return "未知/未连接";
        }

        public async Task<string> GetCurrentActivityAsync(string serial)
        {
            // First try mCurrentFocus, which is most reliable for current foreground
            var output = await RunAdbCommandAsync($"-s {serial} shell dumpsys window windows");
            
            // Matches: mCurrentFocus=Window{... u0 com.package.name/com.package.name.Activity}
            // Enforce presence of '/' to avoid matching 'u0' or other tokens
            var match = Regex.Match(output, @"mCurrentFocus=Window\{.*?\s+([^\s\}]+/[^\s\}]+)");
            if (match.Success)
            {
                string raw = match.Groups[1].Value;
                var parts = raw.Split('/');
                if (parts.Length > 0)
                {
                    return parts[0];
                }
                return raw;
            }
            
            // Try mFocusedApp if mCurrentFocus fails
            match = Regex.Match(output, @"mFocusedApp=AppWindowToken\{.*?\s+([^\s\}]+/[^\s\}]+)");
            if (match.Success)
            {
                string raw = match.Groups[1].Value;
                var parts = raw.Split('/');
                if (parts.Length > 0)
                {
                    return parts[0];
                }
                return raw;
            }

            // Fallback to activities dump
            output = await RunAdbCommandAsync($"-s {serial} shell dumpsys activity activities");
            
            // Matches: mResumedActivity: ActivityRecord{... u0 com.package.name/com.package.name.Activity ...}
            match = Regex.Match(output, @"mResumedActivity: ActivityRecord\{.*?\s+([^\s\}]+/[^\s\}]+)");
            if (match.Success)
            {
                string raw = match.Groups[1].Value;
                var parts = raw.Split('/');
                if (parts.Length > 0)
                {
                    return parts[0];
                }
                return raw;
            }
            
            // Fallback for some devices where previous regexes might be slightly different
            match = Regex.Match(output, @"ResumedActivity: ActivityRecord\{.*?\s+([^\s\}]+/[^\s\}]+)");
            if (match.Success)
            {
                string raw = match.Groups[1].Value;
                var parts = raw.Split('/');
                if (parts.Length > 0)
                {
                    return parts[0];
                }
                return raw;
            }

            return "未知";
        }
        
        public async Task<string> GetCpuModelAsync(string serial)
        {
            var output = await RunAdbCommandAsync($"-s {serial} shell getprop ro.hardware");
            if (!string.IsNullOrWhiteSpace(output) && !output.StartsWith("错误"))
            {
                return output.Trim();
            }
            
            output = await RunAdbCommandAsync($"-s {serial} shell getprop ro.board.platform");
            if (!string.IsNullOrWhiteSpace(output) && !output.StartsWith("错误"))
            {
                return output.Trim();
            }

            return "未知";
        }

        public async Task<(long total, long available)> GetMemoryInfoAsync(string serial)
        {
            var output = await RunAdbCommandAsync($"-s {serial} shell cat /proc/meminfo");
            long total = 0, available = 0;

            var totalMatch = Regex.Match(output, @"MemTotal:\s+(\d+)\s+kB");
            if (totalMatch.Success) long.TryParse(totalMatch.Groups[1].Value, out total);

            var availableMatch = Regex.Match(output, @"MemAvailable:\s+(\d+)\s+kB");
            if (availableMatch.Success)
            {
                long.TryParse(availableMatch.Groups[1].Value, out available);
            }
            else
            {
                // Fallback for older Android versions
                var freeMatch = Regex.Match(output, @"MemFree:\s+(\d+)\s+kB");
                var buffersMatch = Regex.Match(output, @"Buffers:\s+(\d+)\s+kB");
                var cachedMatch = Regex.Match(output, @"Cached:\s+(\d+)\s+kB");
                
                long free = 0, buffers = 0, cached = 0;
                if (freeMatch.Success) long.TryParse(freeMatch.Groups[1].Value, out free);
                if (buffersMatch.Success) long.TryParse(buffersMatch.Groups[1].Value, out buffers);
                if (cachedMatch.Success) long.TryParse(cachedMatch.Groups[1].Value, out cached);
                
                available = free + buffers + cached;
            }

            return (total, available);
        }

        public async Task<(long total, long used)> GetStorageInfoAsync(string serial)
        {
            var output = await RunAdbCommandAsync($"-s {serial} shell df /data");
            // Output format: Filesystem 1K-blocks Used Available Use% Mounted on
            // or: /dev/block/dm-0 113063424 5645678 107417746 5% /data
            
            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length >= 2)
            {
                var parts = lines[1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 3)
                {
                    if (long.TryParse(parts[1], out long total) && long.TryParse(parts[2], out long used))
                    {
                        return (total, used);
                    }
                }
            }
            
            return (0, 0);
        }

        public async Task<List<string>> GetInstalledPackagesAsync(string serial)
        {
            var output = await RunAdbCommandAsync($"-s {serial} shell pm list packages");
            var packages = new List<string>();
            
            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.StartsWith("package:"))
                {
                    packages.Add(line.Substring(8));
                }
            }
            
            packages.Sort();
            return packages;
        }

        public async Task ConnectWifiAsync(string serial, string ssid, string password)
        {
            string cmd = $"-s {serial} shell cmd wifi connect-network \"{ssid}\" wpa2 \"{password}\"";
            await RunAdbCommandAsync(cmd);
        }

        public async Task InstallApkAsync(string serial, string apkPath, IProgress<double>? progress = null)
        {
            // Simulate progress since adb install doesn't provide real-time percentage
            // We'll use a timer to fake progress until it finishes
            var progressTimer = new System.Timers.Timer(500);
            double currentProgress = 0;
            
            progressTimer.Elapsed += (s, e) =>
            {
                if (currentProgress < 90)
                {
                    currentProgress += 5;
                    progress?.Report(currentProgress);
                }
            };
            progressTimer.Start();

            try 
            {
                string cmd = $"-s {serial} install -r \"{apkPath}\"";
                var output = await RunAdbCommandAsync(cmd);
                
                progressTimer.Stop();
                progress?.Report(100);

                if (!output.Contains("Success", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception($"安装失败: {output}");
                }
            }
            catch
            {
                progressTimer.Stop();
                throw;
            }
        }
        
        public async Task EnableWirelessDebugAsync(string serial, int port = 5555)
        {
            // adb tcpip <port>
            await RunAdbCommandAsync($"-s {serial} tcpip {port}");
        }

        public async Task ConnectRemoteDeviceAsync(string ip, int port = 5555, CancellationToken cancellationToken = default)
        {
            // adb connect <ip>:<port>
            var output = await RunAdbCommandAsync($"connect {ip}:{port}", cancellationToken);
            if (!output.Contains("connected to", StringComparison.OrdinalIgnoreCase) && !output.Contains("already connected", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception($"连接失败: {output}");
            }
        }

        private async Task<string> RunAdbCommandAsync(string arguments, CancellationToken cancellationToken = default)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = AdbExePath,
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8
                };

                using var process = new Process { StartInfo = startInfo };
                process.Start();
                
                var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
                var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

                try
                {
                    await process.WaitForExitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    try { process.Kill(); } catch { }
                    throw;
                }
                
                var output = await outputTask;
                var error = await errorTask;
                
                if (string.IsNullOrWhiteSpace(output) && !string.IsNullOrWhiteSpace(error))
                {
                    return error;
                }
                
                return output + (!string.IsNullOrWhiteSpace(error) ? "\n" + error : "");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return $"错误: {ex.Message}";
            }
        }
    }
}
