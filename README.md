# Flip Clock With Images

A Windows 11 screensaver that alternates between:

- a 24-hour flip clock using the system time, with no seconds display
- one random image from `C:\images`

The display changes every 30 seconds: 30 seconds of clock, then 30 seconds of a random image, repeating continuously. The clock value is checked from the Windows system clock and flips on minute changes.

## Project layout

```text
src/FlipClockScreensaver/   C# Windows Forms screensaver source
installer/                  Inno Setup installer script
scripts/build.ps1           Windows build helper
```

## Requirements

- Windows 11
- .NET 8 SDK
- Optional: Inno Setup 6, if you want to build the installer

## Build

Run this from PowerShell on Windows:

```powershell
.\scripts\build.ps1
```

The script publishes a self-contained Windows x64 build and copies the executable to:

```text
publish\FlipClockScreensaver.scr
```

If Inno Setup's `ISCC.exe` is installed and on your `PATH`, the same script also creates an installer under:

```text
installer\Output\
```

To build only the `.scr` file:

```powershell
.\scripts\build.ps1 -SkipInstaller
```

## Install

### Installer

Build and run `installer\Output\FlipClockScreensaverSetup.exe` as an administrator.

The installer:

- creates `C:\images`
- grants normal users modify access to `C:\images`
- copies `FlipClockScreensaver.scr` to the app folder and Windows system folder
- sets it as the current user's active screensaver
- opens Windows Screen Saver Settings after install

### Manual install

After building, copy:

```text
publish\FlipClockScreensaver.scr
```

to:

```text
C:\Windows\System32\FlipClockScreensaver.scr
```

Then open Windows Screen Saver Settings and choose `FlipClockScreensaver`.

## Add images

Put pictures in:

```text
C:\images
```

Supported extensions are:

- `.jpg`
- `.jpeg`
- `.png`
- `.bmp`
- `.gif`
- `.webp` where supported by Windows image codecs

If no readable images are found, the image half of the cycle shows a message asking you to add pictures to `C:\images`.

## Screensaver behavior

Windows runs screensavers with command-line modes. This app supports:

- `/s` full-screen screensaver mode
- `/p <HWND>` preview mode in the Windows Screen Saver Settings dialog
- `/c` configuration/info mode

Mouse movement, mouse click, or keyboard input exits the full-screen screensaver, matching normal Windows screensaver behavior. The app is intended to be the system screensaver rather than a separate always-running program.
