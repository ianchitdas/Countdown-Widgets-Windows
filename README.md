# Lightweight Countdown Widget for Windows

A minimal, frameless desktop countdown widget for Windows built with **.NET 8** and **WPF**.

## Features

- **Minimal Desktop Widget**: Compact (`316px` wide), borderless, draggable window with a 14-segment pill progress bar.
- **Multiple Countdown Events**: Create, edit, switch between, and delete multiple target dates (defaults to a New Year countdown on first launch).
- **Desktop Integration**: Stays behind normal application windows at the bottom of the desktop z-order by default, with an **Always on Top** toggle when you want it pinned above other windows.
- **Dark & Light Themes**: Switch between `DarkTheme` and `LightTheme` from the widget or the system tray menu.
- **System Tray Support**: Left-click the tray icon to show/hide the widget, or right-click for quick access to:
  - Show / Hide Widget
  - Add Countdown Date
  - Edit Current Date
  - Dark Theme
  - Always on Top
  - Run at Windows Startup
  - Exit
- **Run at Windows Startup**: Optional startup toggle stored under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- **Persistent Settings**: Window position, theme, pin state, and countdown events are saved automatically to `%LocalAppData%\LightweightCountdownWidget\settings.json`.

## Requirements

- Windows 10 or Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (required to build or run from source)

## Getting Started

### Run from Source

```powershell
dotnet run --project CountdownWidget.csproj
```

### Build Release Output

```powershell
dotnet build CountdownWidget.csproj -c Release
```

The compiled executable (`CountdownWidget.exe`) will be output to `bin/Release/net8.0-windows/`.

## Project Structure

```text
├── App.xaml / App.xaml.cs          # Application entry point and default theme resources
├── MainWindow.xaml / .cs           # Widget UI, countdown timer, tray icon, and event editor
├── CountdownWidget.csproj          # .NET 8 WPF + Windows Forms project configuration
├── Models/
│   └── WidgetSettings.cs           # TargetDateItem and WidgetSettings data models
├── Services/
│   ├── SettingsService.cs          # JSON persistence in %LocalAppData%
│   ├── StartupService.cs           # Windows Registry startup registration
│   └── ThemeService.cs             # Runtime Dark/Light theme switching
└── Themes/
    ├── DarkTheme.xaml              # Dark color palette
    └── LightTheme.xaml             # Light color palette
```
