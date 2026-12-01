# WinDoeMover

A tiny Windows tray app that moves windows between monitors. Click its icon in the hidden-icons area, pick a window, pick a monitor. Done.

## Features

- **Tray-only** - lives in the notification area, no main window.
- **Per-window move** - lists every open app window; choose one and send it to any monitor.
- **Move all** - send every open window to one monitor in a single click.
- **Current monitor shown** - a check mark marks the monitor each window is already on.
- **State preserved** - maximized stays maximized, minimized stays minimized, normal windows keep their size (shrunk only if the target monitor is smaller) and relative position.
- **Multi-DPI aware** - per-monitor DPI v2, so mixed-scaling setups place windows correctly.
- **Start with Windows** - optional toggle (per-user, no admin needed).
- **Single instance, no installer, no telemetry** - one exe, nothing written except the optional startup registry value.

## Usage

1. Run `WinDoeMover.exe`. A two-monitor icon appears in the tray (click `^` if hidden; drag it to the taskbar to pin it).
2. Left- or right-click the icon.
3. Choose a window (shown as `Title [process]`) and then a monitor, **or** use **Move all windows to** and pick a monitor.

## Download

Grab a build from the [Releases](https://github.com/meadsource/WinDoeMover/releases) page:

| File | Size | Needs |
|---|---|---|
| `WinDoeMover-win-x64-selfcontained.exe` | ~49 MB | Nothing. Runs on any supported Windows. |
| `WinDoeMover-win-x64-needs-dotnet10.exe` | ~180 KB | [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) |

## Compatibility

- Windows 10 (1607+) and Windows 11, 64-bit.
- Per-monitor DPI handling needs Windows 10 1703 or newer.
- Not supported: Windows 7/8/8.1, 32-bit Windows. ARM64 Windows may run the x64 build under emulation (untested).

## Limitations

- Windows running as administrator can't be moved unless WinDoeMover is also run as administrator (a Windows UIPI restriction).
- Lists windows you'd see in Alt+Tab; tool windows, cloaked/hidden UWP shells and windows on other virtual desktops are skipped.
- Some full-screen exclusive games ignore external move requests.

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
# small, needs the .NET 10 Desktop Runtime
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist

# self-contained
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o dist-sc
```

## Project layout

- `Program.cs` - tray icon, context menu, startup toggle
- `WindowService.cs` - window enumeration and move logic (`WINDOWPLACEMENT`)
- `NativeMethods.cs` - Win32 P/Invoke declarations

## License

[MIT](LICENSE)
