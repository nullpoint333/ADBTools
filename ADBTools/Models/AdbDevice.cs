using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;

namespace ADBTools.Models
{
    public partial class AdbDevice : ObservableObject
    {
        [ObservableProperty]
        private string _serial = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsOnline))]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        private string _state = string.Empty;

        [ObservableProperty]
        private string _model = string.Empty;

        [ObservableProperty]
        private string _product = string.Empty;
        
        // Detailed info
        [ObservableProperty]
        private string? _ipAddress;

        [ObservableProperty]
        private string? _wifiSsid;

        [ObservableProperty]
        private string? _currentActivity;

        [ObservableProperty]
        private string? _cpuModel;

        // Storage & Memory
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(MemoryUsagePercentage))]
        [NotifyPropertyChangedFor(nameof(MemoryDisplay))]
        private long _totalMemory; // in KB

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(MemoryUsagePercentage))]
        [NotifyPropertyChangedFor(nameof(MemoryDisplay))]
        private long _availableMemory; // in KB

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StorageUsagePercentage))]
        [NotifyPropertyChangedFor(nameof(StorageDisplay))]
        private long _totalStorage; // in KB

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StorageUsagePercentage))]
        [NotifyPropertyChangedFor(nameof(StorageDisplay))]
        private long _usedStorage; // in KB

        public double MemoryUsagePercentage => TotalMemory > 0 ? (double)(TotalMemory - AvailableMemory) / TotalMemory * 100 : 0;
        public double StorageUsagePercentage => TotalStorage > 0 ? (double)UsedStorage / TotalStorage * 100 : 0;

        public string MemoryDisplay => $"{FormatBytes(TotalMemory - AvailableMemory)} / {FormatBytes(TotalMemory)}";
        public string StorageDisplay => $"{FormatBytes(UsedStorage)} / {FormatBytes(TotalStorage)}";

        public bool IsOnline => string.Equals(State, "device", StringComparison.OrdinalIgnoreCase);

        public Brush StatusColor => IsOnline ? Brushes.Black : Brushes.Gray;

        public override string ToString()
        {
            return $"{Serial} ({State}) - {Model}";
        }

        private string FormatBytes(long kb)
        {
            double mb = kb / 1024.0;
            if (mb > 1024)
            {
                return $"{(mb / 1024.0):F2} GB";
            }
            return $"{mb:F0} MB";
        }
    }
}
