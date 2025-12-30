using ADBTools.Models;
using ADBTools.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Windows;
using HandyControl.Controls;
using HandyControl.Data;

namespace ADBTools.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly AdbService _adbService;
        private readonly ConfigService _configService;

        [ObservableProperty]
        private ObservableCollection<AdbDevice> _devices = new();

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConnectWifiCommand))]
        [NotifyCanExecuteChangedFor(nameof(GetDeviceInfoCommand))]
        [NotifyCanExecuteChangedFor(nameof(InstallApkCommand))]
        [NotifyCanExecuteChangedFor(nameof(GetPackagesCommand))]
        [NotifyCanExecuteChangedFor(nameof(EnableWirelessDebugCommand))]
        private AdbDevice? _selectedDevice;

        [ObservableProperty]
        private string _targetSsid = string.Empty;

        [ObservableProperty]
        private string _targetPassword = string.Empty;
        
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(InstallApkCommand))]
        private string _apkPath = string.Empty;

        [ObservableProperty]
        private string _statusMessage = "就绪";
        
        [ObservableProperty]
        private string _adbPath = "adb";
        
        [ObservableProperty]
        private ObservableCollection<SavedWifi> _savedWifiList = new();
        
        [ObservableProperty]
        private SavedWifi? _selectedSavedWifi;

        [ObservableProperty]
        private ObservableCollection<string> _packageList = new();

        [ObservableProperty]
        private double _installProgress = 0;

        [ObservableProperty]
        private bool _isInstalling = false;

        [ObservableProperty]
        private string _remoteIp = string.Empty;

        [ObservableProperty]
        private string _remotePort = "5555";

        [ObservableProperty]
        private ObservableCollection<string> _deviceHistory = new();

        [ObservableProperty]
        private string? _selectedHistoryDevice;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ConnectButtonContent))]
        [NotifyPropertyChangedFor(nameof(ConnectButtonStyle))]
        private bool _isConnecting = false;

        public string ConnectButtonContent => IsConnecting ? "取消" : "连接";
        
        public string ConnectButtonStyle => IsConnecting ? "ButtonDanger" : "ButtonSuccess";

        private CancellationTokenSource? _connectCts;

        public MainViewModel()
        {
            _adbService = new AdbService();
            _configService = new ConfigService();
            
            // Try load ADB path from settings
            var savedAdbPath = _configService.LoadAdbPathAsync().Result;
            if (!string.IsNullOrWhiteSpace(savedAdbPath))
            {
                AdbPath = savedAdbPath;
                AdbService.AdbExePath = savedAdbPath;
            }
            else
            {
                AdbPath = AdbService.AdbExePath;
            }

            // Load devices on start
            _ = LoadDevicesAsync();
            _ = LoadSavedWifiAsync();
            _ = LoadDeviceHistoryAsync();
        }
        
        private async Task LoadSavedWifiAsync()
        {
            var list = await _configService.LoadWifiListAsync();
            SavedWifiList.Clear();
            foreach (var item in list)
            {
                SavedWifiList.Add(item);
            }
        }
        
        private async Task LoadDeviceHistoryAsync()
        {
            var list = await _configService.LoadDeviceHistoryAsync();
            DeviceHistory.Clear();
            foreach (var item in list)
            {
                DeviceHistory.Add(item);
            }
        }

        partial void OnSelectedSavedWifiChanged(SavedWifi? value)
        {
            if (value != null)
            {
                TargetSsid = value.Ssid;
                TargetPassword = value.Password;
            }
        }
        
        partial void OnSelectedHistoryDeviceChanged(string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                // Parse IP:Port if possible, or just IP
                var parts = value.Split(':');
                if (parts.Length > 0) RemoteIp = parts[0];
                if (parts.Length > 1) RemotePort = parts[1];
            }
        }

        [RelayCommand]
        private async Task SelectAdbPath()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Executables (*.exe)|*.exe|All Files (*.*)|*.*",
                Title = "选择 ADB 可执行文件",
                FileName = "adb.exe"
            };
            
            if (dialog.ShowDialog() == true)
            {
                AdbPath = dialog.FileName;
                AdbService.AdbExePath = AdbPath;
                await _configService.SaveAdbPathAsync(AdbPath);
                
                StatusMessage = "ADB 路径已更新";
                await LoadDevicesAsync();
            }
        }

        [RelayCommand]
        private async Task LoadDevicesAsync()
        {
            StatusMessage = "正在刷新设备...";
            try
            {
                var devices = await _adbService.GetDevicesAsync();
                Devices.Clear();
                foreach (var device in devices)
                {
                    Devices.Add(device);
                }
                StatusMessage = $"找到 {Devices.Count} 个设备";
            }
            catch (Exception ex)
            {
                StatusMessage = $"加载设备出错: {ex.Message}";
            }
        }

        [RelayCommand(CanExecute = nameof(CanInteractWithDevice))]
        private async Task GetDeviceInfoAsync()
        {
            if (SelectedDevice == null) return;

            StatusMessage = $"正在获取 {SelectedDevice.Serial} 的信息...";
            try
            {
                var ip = await _adbService.GetDeviceIpAsync(SelectedDevice.Serial);
                var ssid = await _adbService.GetDeviceWifiSsidAsync(SelectedDevice.Serial);
                var activity = await _adbService.GetCurrentActivityAsync(SelectedDevice.Serial);
                var cpu = await _adbService.GetCpuModelAsync(SelectedDevice.Serial);
                var (totalMem, availMem) = await _adbService.GetMemoryInfoAsync(SelectedDevice.Serial);
                var (totalStorage, usedStorage) = await _adbService.GetStorageInfoAsync(SelectedDevice.Serial);

                SelectedDevice.IpAddress = ip;
                SelectedDevice.WifiSsid = ssid;
                SelectedDevice.CurrentActivity = activity;
                SelectedDevice.CpuModel = cpu;
                
                SelectedDevice.TotalMemory = totalMem;
                SelectedDevice.AvailableMemory = availMem;
                SelectedDevice.TotalStorage = totalStorage;
                SelectedDevice.UsedStorage = usedStorage;

                OnPropertyChanged(nameof(SelectedDevice));
                
                StatusMessage = $"已更新 {SelectedDevice.Serial} 的信息";
            }
            catch (Exception ex)
            {
                StatusMessage = $"获取信息出错: {ex.Message}";
            }
        }

        [RelayCommand(CanExecute = nameof(CanInteractWithDevice))]
        private async Task GetPackagesAsync()
        {
            if (SelectedDevice == null) return;

            StatusMessage = "正在获取软件包列表...";
            try
            {
                var packages = await _adbService.GetInstalledPackagesAsync(SelectedDevice.Serial);
                PackageList.Clear();
                foreach (var pkg in packages)
                {
                    PackageList.Add(pkg);
                }
                StatusMessage = $"获取到 {PackageList.Count} 个软件包";
            }
            catch (Exception ex)
            {
                StatusMessage = $"获取软件包列表出错: {ex.Message}";
            }
        }

        [RelayCommand(CanExecute = nameof(CanInteractWithDevice))]
        private async Task ConnectWifiAsync()
        {
            if (SelectedDevice == null) return;
            if (string.IsNullOrWhiteSpace(TargetSsid))
            {
                StatusMessage = "请输入 WiFi 名称 (SSID)";
                return;
            }

            StatusMessage = $"正在将 {SelectedDevice.Serial} 连接到 {TargetSsid}...";
            try
            {
                await _adbService.ConnectWifiAsync(SelectedDevice.Serial, TargetSsid, TargetPassword);
                
                // Save to history if not exists
                var existing = SavedWifiList.FirstOrDefault(w => w.Ssid == TargetSsid);
                if (existing == null)
                {
                    var newWifi = new SavedWifi { Ssid = TargetSsid, Password = TargetPassword };
                    SavedWifiList.Add(newWifi);
                    await _configService.SaveWifiListAsync(SavedWifiList.ToList());
                }
                else if (existing.Password != TargetPassword)
                {
                    existing.Password = TargetPassword;
                    await _configService.SaveWifiListAsync(SavedWifiList.ToList());
                }
                
                StatusMessage = "连接命令已发送，请检查设备";
                
                await Task.Delay(5000);
                await GetDeviceInfoAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = $"连接 WiFi 出错: {ex.Message}";
            }
        }
        
        [RelayCommand]
        private void SelectApk()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "APK Files (*.apk)|*.apk|All Files (*.*)|*.*",
                Title = "选择 APK 文件"
            };
            
            if (dialog.ShowDialog() == true)
            {
                ApkPath = dialog.FileName;
            }
        }

        [RelayCommand(CanExecute = nameof(CanInstallApk))]
        private async Task InstallApkAsync()
        {
            if (SelectedDevice == null || string.IsNullOrWhiteSpace(ApkPath)) return;
            
            StatusMessage = $"正在向 {SelectedDevice.Serial} 安装 APK...";
            IsInstalling = true;
            InstallProgress = 0;

            var progress = new Progress<double>(p => InstallProgress = p);

            try
            {
                await Task.Run(() => _adbService.InstallApkAsync(SelectedDevice.Serial, ApkPath, progress));
                StatusMessage = "APK 安装成功";
            }
            catch (Exception ex)
            {
                StatusMessage = $"安装 APK 出错: {ex.Message}";
            }
            finally
            {
                IsInstalling = false;
                InstallProgress = 0;
            }
        }

        [RelayCommand(CanExecute = nameof(CanInteractWithDevice))]
        private async Task EnableWirelessDebugAsync()
        {
            if (SelectedDevice == null) return;
            
            StatusMessage = $"正在开启 {SelectedDevice.Serial} 的无线调试...";
            try
            {
                await _adbService.EnableWirelessDebugAsync(SelectedDevice.Serial);
                StatusMessage = "无线调试已开启 (端口 5555)，您可以断开 USB 连接了";
                
                // Get IP to suggest later
                var ip = await _adbService.GetDeviceIpAsync(SelectedDevice.Serial);
                if (!string.IsNullOrWhiteSpace(ip) && ip != "未知")
                {
                    RemoteIp = ip;
                    // Add to history automatically? Maybe not yet.
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"开启无线调试出错: {ex.Message}";
            }
        }

        [RelayCommand(AllowConcurrentExecutions = true)]
        private async Task ConnectRemoteDeviceAsync()
        {
            if (IsConnecting)
            {
                // Cancel request
                _connectCts?.Cancel();
                return;
            }

            if (string.IsNullOrWhiteSpace(RemoteIp))
            {
                StatusMessage = "请输入 IP 地址";
                Growl.Warning("请输入 IP 地址");
                return;
            }
            
            if (!int.TryParse(RemotePort, out int port))
            {
                port = 5555;
            }

            IsConnecting = true;
            // Clear selection to avoid confusion if it was selected
            SelectedHistoryDevice = null;
            _connectCts = new CancellationTokenSource();

            StatusMessage = $"正在连接到 {RemoteIp}:{port}...";
            try
            {
                await _adbService.ConnectRemoteDeviceAsync(RemoteIp, port, _connectCts.Token);
                StatusMessage = "连接成功";
                Growl.Success($"成功连接到 {RemoteIp}:{port}");
                
                // Save to history
                string entry = $"{RemoteIp}:{port}";
                if (!DeviceHistory.Contains(entry))
                {
                    DeviceHistory.Add(entry);
                    await _configService.SaveDeviceHistoryAsync(DeviceHistory.ToList());
                }

                // Refresh list
                await LoadDevicesAsync();
            }
            catch (OperationCanceledException)
            {
                StatusMessage = "连接已取消";
                Growl.Info("连接已取消");
            }
            catch (Exception ex)
            {
                StatusMessage = "连接失败";
                Growl.Error($"连接失败: {ex.Message}");
            }
            finally
            {
                IsConnecting = false;
                _connectCts?.Dispose();
                _connectCts = null;
            }
        }

        private bool CanInteractWithDevice()
        {
            return SelectedDevice != null;
        }
        
        private bool CanInstallApk()
        {
            return SelectedDevice != null && !string.IsNullOrWhiteSpace(ApkPath) && !IsInstalling;
        }

        partial void OnSelectedDeviceChanged(AdbDevice? value)
        {
            if (value != null)
            {
                PackageList.Clear();
                _ = GetDeviceInfoAsync();
            }
        }
    }
}
