# ADB Tools

A WPF application for ADB debugging and management.

## Features

- **Device List**: View connected Android devices with status and model info.
- **Network Info**: View IP address and connected WiFi SSID for the selected device.
- **WiFi Connection**: Connect the device to a specified WiFi network (requires Android 10+).

## Requirements

- **.NET 8.0 SDK**
- **ADB (Android Debug Bridge)**: Must be installed and added to your system PATH.

## How to Run

1. Open the solution in Visual Studio or Trae.
2. Build and Run.
3. Ensure your Android device is connected and USB debugging is enabled.

## Troubleshooting

- If no devices are shown, check if `adb devices` works in your terminal.
- If WiFi connection fails, ensure the device is Android 10 or later. For older devices, this feature might not work via standard ADB commands without root.
