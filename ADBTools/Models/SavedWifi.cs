using CommunityToolkit.Mvvm.ComponentModel;

namespace ADBTools.Models
{
    public partial class SavedWifi : ObservableObject
    {
        [ObservableProperty]
        private string _ssid = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        public override string ToString()
        {
            return Ssid;
        }
    }
}
