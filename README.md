# ZWall — Multi-Monitor Wallpaper Studio for Windows

<p align="center">
  <img src="assets/app_icon.png" width="96" height="96" alt="ZWall logo" />
</p>

<p align="center">
  <strong>Rotate wallpapers from seven sources, independently on every monitor, or play a video as your desktop background.</strong>
</p>

<p align="center">
  <a href="https://github.com/kzxl/ZWall/releases/latest"><img src="https://img.shields.io/github/v/release/kzxl/ZWall?style=flat-square" alt="Latest release" /></a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011%20x64-0078D6?style=flat-square&logo=windows" alt="Windows 10 | 11 x64" />
  <img src="https://img.shields.io/badge/.NET-10%20WPF-512BD4?style=flat-square&logo=dotnet" alt=".NET 10 WPF" />
  <img src="https://img.shields.io/badge/Dependencies-None-2ea44f?style=flat-square" alt="No NuGet dependencies" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/kzxl/ZWall?style=flat-square" alt="MIT license" /></a>
</p>

---

## Overview

ZWall is a Windows desktop app that keeps your wallpaper fresh. It pulls images from online sources or a local folder, controls each monitor separately through the Windows `IDesktopWallpaper` COM API, and runs quietly in the system tray. It is a single executable with no third-party packages, and is part of the **ZeroUniverse** app suite.

## Features

### Seven wallpaper sources

| Source | What you get | Key needed |
| :--- | :--- | :--- |
| **Bing Daily** | Microsoft's recent daily photos (1920×1080) | No |
| **Wallhaven** | 2K–8K art, anime, landscapes; artist topics such as WLOP, Guweiz, ghostblade | Optional (Wallhaven API key) |
| **Pexels** | Professional photography by keyword | **Yes** — free at [pexels.com/api](https://www.pexels.com/api/) |
| **Unsplash** | Photography by keyword | Recommended (Access Key); without one, a single fallback photo is used |
| **Reddit** | Image posts from `r/wallpapers`, `r/EarthPorn`, `r/spaceporn`, or any subreddit | Recommended (client ID, see below) |
| **NASA APOD** | Astronomy Picture of the Day | No (uses `DEMO_KEY`) |
| **Local folder** | Your own `.jpg`, `.jpeg`, `.png`, `.webp`, `.bmp` files | No |

- **Topics**: enter several keywords or subreddits separated by `,` `;` or `|`. ZWall picks one at random or cycles through them in order.
- **Landscape only**: portrait images are filtered out so Windows *Fill* mode doesn't crop away most of the picture.
- **Test sample**: preview a source and its keywords in the app without touching your desktop.

### Multi-monitor control

- Three modes: **Synced** (one image on every screen), **Per-Monitor** (its own source and topics for each display), and **Span** (one image stretched across all screens).
- Monitors with the same resolution are told apart by their screen position, so each keeps its own settings.
- Scaling modes: Fill, Fit, Stretch, Center, Tile, Span. Changing the mode repaints the current wallpaper immediately.

### Live video wallpaper

- Play an `.mp4`, `.wmv`, `.avi`, or `.mkv` file behind your desktop icons (rendered on the desktop `WorkerW` layer).
- Pauses automatically when a fullscreen app is active or when the laptop is running on battery.
- Adjustable volume.

### Scheduling, history, and favorites

- Change interval from 1 minute to 24 hours, with quick presets (15 min, 30 min, 1 h, 2 h, 4 h, 24 h) and a live countdown.
- Go back through the last 30 wallpapers.
- Save a wallpaper to your favorites folder (default `Pictures\ZWall Wallpapers`).
- Block a wallpaper so it never comes back.
- Rolling download cache with a configurable size limit, optionally cleared on exit.

### Desktop info badge

- Optionally draws the image title, author, and source as a small frosted badge in the corner of the wallpaper, at native screen resolution.

### Privacy

- API keys are stored **encrypted with Windows DPAPI**: only your Windows account can read them.
- Key fields are masked in the UI, with a Show/Hide button.

### Tray and interface

- Runs in the system tray. The tray menu offers: next / previous wallpaper, pause / resume, save picture, view current file, block wallpaper, open cache folder, per-monitor actions (next on a given display, sync all, clear background), settings, and exit.
- Dark and light themes.
- English, Vietnamese, or bilingual UI, switchable without restarting.

## Download

Get the latest build from the [Releases page](https://github.com/kzxl/ZWall/releases/latest):

| Edition | Size | Requirements |
| :--- | :--- | :--- |
| **Full** (`ZWall-vX.Y.Z-win-x64-Full.zip`) | ~68 MB | None — .NET is bundled |
| **Lite** (`ZWall-vX.Y.Z-win-x64-Lite.zip`) | ~2 MB | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |

Extract the zip and run `ZWall.exe`. New installs start on **Bing Daily**, which needs no setup.

## Setting up API keys

Open the **Sources** tab, select a source, and paste the key into its field.

- **Pexels** (required): create a free key at [pexels.com/api](https://www.pexels.com/api/).
- **Reddit** (recommended): Reddit often blocks anonymous requests. Go to [reddit.com/prefs/apps](https://www.reddit.com/prefs/apps), create an app of type **installed app**, and paste its client ID. No password or secret is needed.
- **Wallhaven** (optional): an API key from your Wallhaven account settings.
- **Unsplash** (recommended): an Access Key from [unsplash.com/developers](https://unsplash.com/developers).

### Where ZWall stores data

| Data | Location |
| :--- | :--- |
| Settings (keys encrypted) | `%APPDATA%\ZWall\settings.json` |
| Blocked wallpapers | `%APPDATA%\ZWall\blacklist.json` |
| Download cache | `%TEMP%\ZWall\` |
| Favorites | `Pictures\ZWall Wallpapers` (configurable) |

Because keys are encrypted for your Windows account, copying `settings.json` to another user or PC means re-entering the keys.

## Building from source

Requirements: Windows 10 (1809+) or 11, and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/kzxl/ZWall.git
cd ZWall

dotnet run                  # run a development build
dotnet test ZWall.slnx      # run the unit tests
```

### Publishing

`publish.ps1` builds both editions into `publish\full` and `publish\lite`:

```powershell
.\publish.ps1               # Full + Lite
.\publish.ps1 -Mode Lite    # one edition only (Full | Lite | All)
```

## Project structure

```
ZWall/
├── Common/        # MVVM base classes, RelayCommand, converters
├── Models/        # AppSettings, provider and monitor configs, wallpaper metadata
├── Providers/     # Image sources (Bing, Wallhaven, Pexels, Unsplash, Reddit, NASA, Local)
├── Services/
│   ├── WallpaperManager.cs          # IDesktopWallpaper COM interop, per-monitor control
│   ├── Scheduler.cs                 # Interval timer, countdown, rotation
│   ├── LiveWallpaperService.cs      # Video wallpaper on the WorkerW layer, auto-pause
│   ├── WallpaperWatermarkService.cs # Desktop info badge (GDI+)
│   ├── SecretProtector.cs           # DPAPI encryption for API keys
│   ├── ThemeTokenService.cs         # Dark/light palettes and contrast-safe brushes
│   ├── TopicResolver.cs             # Random / sequential topic selection
│   ├── CacheManager.cs, BlacklistManager.cs, WallpaperHistoryManager.cs
│   ├── LocalizationManager.cs       # English / Vietnamese strings
│   └── TrayIconService.cs           # System tray icon and menu
├── Themes/        # Control styles, app theme, icons
├── ViewModels/    # MainViewModel (split into partials), MonitorItemViewModel
├── Views/         # Sources, Displays, Settings, Live Video tabs; SecretBox
└── tests/         # xUnit tests
```

## License

ZWall is released under the [MIT License](LICENSE).

The control styles in `Themes/ZWallControls.xaml` are adapted from [ZeroUI](https://github.com/kzxl/ZeroUI) 1.5.0, also MIT-licensed.
