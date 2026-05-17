# Flip clock screensaver (Windows 11)

A **Windows screen saver** (`.scr`) that shows a **24-hour flip clock** with **no seconds** (digits update when the minute changes) and alternates **30 seconds** of clock with **30 seconds** of a **random image** from a folder. Time comes from the **system clock** (local time).

## Features

- **Flip-style digits** when hours or minutes change
- **Image slideshow**: one random picture per image phase (JPG, PNG, BMP, GIF, WebP, TIFF in the chosen folder)
- **Default image folder**: `C:\images` (created by the installer; configurable)
- **Standard screen saver arguments**: `/s` run, `/c` configure, `/p <hwnd>` preview in the Windows dialog
- **Installer** (Inno Setup): installs to Program Files, ships `FlipClockScreensaver.scr`, creates `C:\images`, optional shortcut to open Windows screen saver settings

## Requirements

- **Windows** with **.NET 8** desktop runtime (or SDK to build)
- **Visual Studio 2022** or **Build Tools** (optional) for a full IDE build; `dotnet` CLI is enough

## Build

From the repository root:

```powershell
dotnet build .\FlipClockScreensaver\FlipClockScreensaver.sln -c Release
```

Publish a folder you can ship or feed to the installer:

```powershell
dotnet publish .\FlipClockScreensaver\FlipClockScreensaver.csproj -c Release -r win-x64
```

After a build, `FlipClockScreensaver.scr` is copied next to the `.exe` in the output folder for quick testing.

## Installer

1. Publish (see above).
2. Open `installer\FlipClockScreensaver.iss` in **Inno Setup** and compile, or run `ISCC.exe` on that script.
3. Adjust the `#define PublishDir` line in the script if your publish output path is different.

The installer requests **administrator** privileges so it can create **`C:\images`**.

## Using the screen saver

1. Install with the generated setup, or copy `FlipClockScreensaver.scr` (and published DLLs if not self-contained) to a permanent folder.
2. Go to **Settings → Personalization → Lock screen → Screen saver** (or legacy **Screen Saver Settings**).
3. Choose **Flip Clock Screensaver** (or browse to your `.scr` file).
4. Use **Settings** in that dialog to set the images folder (defaults to `C:\images`).

Configuration is stored in:

`%LocalAppData%\FlipClockScreensaver\settings.json`

## Repository layout

| Path | Purpose |
|------|---------|
| `FlipClockScreensaver/` | .NET 8 WPF screen saver project |
| `installer/FlipClockScreensaver.iss` | Inno Setup script |
| `FlipClockScreensaver.sln` | Solution file |

## License

See the repository license file if one is present; otherwise treat usage as governed by your own policies.
