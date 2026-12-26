# USB Formatter (USB Biçimlendirici)

**USB Formatter** is a small, dark-themed Windows utility for formatting USB drives and memory cards: pick the
device, choose a partition scheme, file system and cluster size, optionally quick-format, and go.

The interface is **English**, follows the Windows 10 / Windows 11 look, the system accent colour and the
system light/dark theme. It is a WPF application on .NET 8, published as a single self-contained EXE.

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![.NET](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4)
![License](https://img.shields.io/badge/license-MIT-green)

## Screenshot

![USB Formatter](screenshot.png)

## Features

- **Device list** — removable drives with model, drive letter and capacity (`Model (E:) [29.8 GB]`).
- **Partition scheme** — MBR / GPT (as offered by Windows for the selected device).
- **File system** — the file systems that device supports (FAT32, exFAT, NTFS …).
- **Volume label** and **cluster size** selection.
- **Quick format** and **default** toggles.
- **Elevated helper** — formatting needs administrator rights; the app runs its own helper elevated (UAC once)
  instead of asking you to restart it as administrator.
- **Dark dialogs** matching the main window.
- **Windows 10 / Windows 11 style** with rounded corners and hover states following the OS.

## Requirements

- Windows 10 or Windows 11, x64
- Administrator permission for the format operation
- No .NET runtime needed — the published EXE is self-contained

## Download

Grab **`USB Biçimlendirici.exe`** from the [Releases](https://github.com/mudoss/USB-Bicimlendirici/releases) page.

> Formatting destroys everything on the selected device. Check the drive letter and capacity before pressing **Start**.

## Build from source

Requires the .NET 8 SDK. Double-click `derle.bat`, or:

```powershell
dotnet publish FormatUSB.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist
```

The result is `dist\USBFormatter.exe`.

A GitHub Actions workflow (`.github/workflows/build.yml`) builds the same EXE on every push to `main`.

## Project layout

| File | Purpose |
| --- | --- |
| `MainWindow.xaml`, `MainWindow.xaml.cs` | Main window: device list, scheme / file system / cluster choice, start |
| `App.xaml`, `App.xaml.cs` | Application startup, single-instance handling, theme and accent colour |
| `DarkDialogWindow.xaml(.cs)` | Dark dialog window (confirmations, errors, progress) |
| `ComboBoxDisplayConverter.cs` | Display helpers for the combo boxes |
| `FormatUSB.csproj`, `app.manifest`, `app.ico` | Project file, manifest (admin), icon |
| `derle.bat` | One-click build script |

## License

[MIT](LICENSE) — free to use, modify and redistribute.
