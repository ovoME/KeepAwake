# KeepAwake

A lightweight Windows system tray utility to temporarily prevent your PC from sleeping (built with .NET Framework 4.x WinForms).

## Features

- **System Tray Resident**: Runs silently in the background with no main window. Double-click the tray icon or use the context menu to toggle keep-awake mode.
- **Temporary Sleep Prevention**: Uses the Windows API `SetThreadExecutionState` to prevent system sleep, with an option to keep the display awake as well. Automatically restores default power settings when paused or exited.
- **Run at Startup**: Toggles auto-start via `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` without requiring administrator privileges.
- **High-DPI Aware**: Embedded `PerMonitorV2` manifest and multi-resolution icon for crisp rendering on scaled displays.
- **Single-File Installer**: `KeepAwakeSetup.exe` supports custom install locations, Desktop/Start Menu shortcuts, auto-start configuration, and clean uninstallation via Windows Control Panel / Settings.

## Build from Source

On Windows 10/11, compile directly using the built-in `csc.exe` (no Visual Studio required):

```powershell
# Build the main executable
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:app.ico /win32manifest:app.manifest /out:KeepAwake.exe Program.cs

# Build the installer (with KeepAwake.exe embedded)
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:app.ico /win32manifest:app.manifest /resource:KeepAwake.exe,KeepAwake.exe /out:KeepAwakeSetup.exe Installer.cs
```
