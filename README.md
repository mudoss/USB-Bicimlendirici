# USB Bicimlendirici (USB Formatter)

A small, dark-themed USB drive and memory card formatter for Windows, written in C# on .NET 8 (WPF) and published as
a single self-contained EXE. English interface; follows the Windows 10 / Windows 11 look, accent colour and theme.

![USB Formatter](screenshot.png)

## Features

- Device list: removable drives with model, drive letter and capacity
- Partition scheme (MBR / GPT), file system (FAT32, exFAT, NTFS …), volume label, cluster size
- Quick format and default toggles
- Runs its own helper elevated (UAC once) instead of asking you to restart as administrator
- Dark dialogs matching the main window

## Download

Grab **`USB-Bicimlendirici.exe`** from the [Releases](https://github.com/mudoss/USB-Bicimlendirici/releases) page.

> Formatting destroys everything on the selected device. Check the drive letter and capacity before pressing Start.

## Build

```powershell
dotnet publish FormatUSB.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist
```

(requires the .NET 8 SDK; `derle.bat` does the same) → `dist\USBFormatter.exe`.

## License

[MIT](LICENSE)
