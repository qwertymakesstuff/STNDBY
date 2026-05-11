# STNDBY

![STNDBY logo](assets/brand/stndby.png)

STNDBY is a Windows standby dashboard inspired by iPhone StandBy mode. It gives you a fullscreen-friendly split view with an analog clock on the left and swappable modules on the right.

## Features

- Analog clock with themeable face, numbers, tick marks, and hands
- Outside weather module using approximate IP location and Open-Meteo
- Text time and custom message modules
- YouTube Music / Windows media-session module with album art and playback controls
- Hover volume slider, fullscreen button, close button, settings button, and credits button
- Loading screen with STNDBY branding, a ticking clock loader, and a GitHub version check
- Settings for launching with Windows and starting in fullscreen
- Offline theme backgrounds and core aesthetic themes
- User-editable JSON themes with frosted module image overlays

## Download And Run

For non-technical users, download the packaged `STNDBY-Windows.zip`, unzip it, and double-click:

```text
STNDBY.exe
```

Keep the included `themes`, `assets`, and `appsettings.json` files beside the executable. Those files are how STNDBY loads themes and offline backgrounds.

On launch, STNDBY checks the GitHub `version.json` manifest and compares it with the app's built-in version. If the internet is unavailable, STNDBY still opens normally.

## Controls

- `M`: change the right-side module
- `R`: reload the active theme file
- `H`: toggle hotkey hints
- `F11`: toggle fullscreen
- `Esc`: exit fullscreen

Hover corners for hidden controls:

- Top-left: close STNDBY
- Top-right: settings, theme selector, launch with Windows, and fullscreen startup
- Bottom-left: credits
- Bottom-right: fullscreen

## Settings

Use the top-right settings button to change the active theme and toggle startup options:

- `Start STNDBY with Windows` writes a current-user Windows startup entry for `STNDBY.exe`.
- `Start in fullscreen` opens STNDBY directly in fullscreen the next time it launches.

These settings are also stored in `appsettings.json` as `autoStartOnSystemStart` and `startFullscreen`.

## Themes

Themes are JSON files in the `themes` folder. Use the in-app settings button in the top-right corner to switch themes.

To make your own theme:

1. Copy an existing theme, such as `themes/default.json`.
2. Rename it, for example `themes/my-theme.json`.
3. Edit colors, fonts, sizes, and background settings.
4. Open STNDBY and pick it from the settings theme selector.

Useful theme fields:

- `background`
- `panelBackground`
- `panelBorder`
- `text`
- `mutedText`
- `accent`
- `fontFamily`
- `clockFaceBackground`
- `clockNumberColor`
- `clockHourHandColor`
- `clockMinuteHandColor`
- `clockSecondHandColor`
- `musicCardBackground`
- `musicControlBackground`
- `moduleBackgroundImage`
- `moduleBackgroundImageOpacity`
- `moduleFrostColor`
- `moduleFrostOpacity`

`moduleBackgroundImage` can point to a local image path. Relative paths are resolved from the STNDBY folder.

## Included Theme Categories

- Base Themes
- Liminal / Backrooms
- Frutiger Aero
- Poolrooms
- Vaporwave
- Dark Academia
- Cottagecore

Offline background images live in `assets/theme-backgrounds`.

## Weather

STNDBY does not read indoor temperature. It estimates your location from your public IP address, then asks Open-Meteo for current outdoor temperature. This is approximate.

## YouTube Music

STNDBY reads Windows media-session metadata through `GlobalSystemMediaTransportControlsSessionManager`. YouTube Music works when Chrome, Edge, Opera, or the YouTube Music PWA publishes playback details to Windows.

It can show:

- Song title
- Artist
- Album/source
- Album art, when exposed by Windows
- Previous, play/pause, and next controls

If STNDBY says music is not connected, start playback in YouTube Music first.

## Build From Source

Requirements:

- Windows 10 or newer
- .NET 8 SDK

Run:

```powershell
dotnet build
dotnet run
```

To publish a self-contained Windows build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o publish/STNDBY-Windows
```

## Credits

Image credits are available inside STNDBY from the bottom-left info button. Additional local image attribution notes are in `assets/theme-backgrounds/ATTRIBUTION.md`.

Scripting and app assembly: `stalkr`.
