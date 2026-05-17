# FlipClock Images Screen Saver

A Windows 11 screen saver that alternates between:

- a 24-hour flip-clock display using the system time, with no seconds; and
- one random image from `C:\images`.

The screen saver starts on the clock view, shows it for 30 seconds, then shows a random image for 30 seconds. It repeats that cycle while the screen saver is active.

## Runtime behavior

- Screen saver executable: `FlipClockImages.scr`
- Image folder: `C:\images`
- Supported image types: JPG, JPEG, PNG, BMP, GIF, TIF, TIFF
- Time format: `HH:mm` using the Windows system clock
- Screen saver modes:
  - `/s` runs full-screen as the active screen saver
  - `/p <HWND>` runs the Windows Screen Saver Settings preview
  - `/c` opens a small information dialog

This is the system screen saver. It does not run as a separate app to prevent another screen saver; Windows launches it when the screen saver timeout is reached.

## Build requirements

On Windows 11:

1. Install Visual Studio 2022 with the **Desktop development with C++** workload.
2. Install [Inno Setup 6](https://jrsoftware.org/isinfo.php) if you want to build the installer.

## Build

Open PowerShell from the repository root and run:

```powershell
.\tools\build.ps1
```

The build outputs:

- `bin\x64\Release\FlipClockImages.scr`
- `installer\Output\FlipClockImagesSetup.exe` when Inno Setup is installed

To build only the screen saver in Visual Studio, open `FlipClockImages.vcxproj` and build `Release|x64`.

## Install

Run `installer\Output\FlipClockImagesSetup.exe` as administrator.

The installer:

1. creates `C:\images` with modify permissions for normal users;
2. copies `FlipClockImages.scr` to both the install directory and `C:\Windows\System32`;
3. registers it as the current user's active Windows screen saver.

After installing, place images in `C:\images`, then use **Settings > Personalization > Lock screen > Screen saver** to preview or adjust the timeout.
