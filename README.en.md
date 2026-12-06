# Nudge

[Español](README.md) · **English**

[![build](https://github.com/Rediaj04/Nudge/actions/workflows/build.yml/badge.svg)](https://github.com/Rediaj04/Nudge/actions/workflows/build.yml)
[![release](https://img.shields.io/github/v/release/Rediaj04/Nudge?label=release)](https://github.com/Rediaj04/Nudge/releases/latest)
[![downloads](https://img.shields.io/github/downloads/Rediaj04/Nudge/total)](https://github.com/Rediaj04/Nudge/releases)
[![license](https://img.shields.io/github/license/Rediaj04/Nudge)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)](#)

<img src="docs/logo.png" width="96" alt="Nudge" />

Desktop automation tool for Windows: lightweight, portable and multilingual. Open source under the MIT license.

It has four pages: **Click**, **Macros**, **Color** and **Profiles**.

## Features

- Configurable interval in hours, minutes, seconds and milliseconds.
- Left, right or middle button; single, double, triple click or **hold**.
- Unlimited repeats or limited to a number of clicks.
- **Multiple click points**: add as many as you want and they are played in order. Without points, it clicks wherever the cursor is.
- **Macro recorder**: records movement, clicks and keyboard; plays them back with speed, repeats or **infinite loop**. Includes a **3 s countdown**, **export/import** (`.nudge` or JSON), **live progress** and an **emergency stop** with Pause or ScrollLock.
- **Continuous color click**: choose a region, a color and a tolerance; scans and clicks whenever the color appears (or stops when found).
- **Profiles**: save and load complete configurations (click, macro, color and points).
- **Simultaneous modes**: click, macros and color can run at the same time.
- **Background**: minimizing is normal; **X** hides it to the tray with a notice.
- **Configurable global hotkey** (default **F6**) to start or stop, even when minimized.
- **Light, dark or automatic theme** (follows the Windows theme live).
- **Custom title bar** with logo, version and its own controls (minimize/close), draggable.
- **Resizable interface** by dragging the bottom-right grip (minimum 920×676).
- **Automatic profile**: loads the last used profile on startup and keeps it in sync when closing.
- **Adapted tray icon**: N at 16–24 px and full logo at 32+ px.
- **Left-click the tray icon** to open the window; right-click for the menu.
- **Floating notice** when hiding, with the large logo and a shortcut to open.
- **Remembers window size, position and settings** between sessions.
- **Single instance**: opening Nudge again restores the window already in the tray.
- **Tray maintenance**: open the data folder and reset settings with confirmation.
- **Error log** in `%APPDATA%\Nudge\logs` to diagnose failures.
- Multilingual UI: Spanish, English, Chinese, Portuguese, French, German, Italian, Russian, Japanese, Korean, Arabic and Hindi.
- A single self-contained `.exe`: no need to install .NET.

## Screenshots

| Click | Macros |
| --- | --- |
| ![Click page](docs/en/click.png) | ![Macros page](docs/en/macros.png) |

| Color | Profiles |
| --- | --- |
| ![Color page](docs/en/color.png) | ![Profiles page](docs/en/profiles.png) |

| About |
| --- |
| ![About page](docs/en/about.png) |

## Usage

### Click
1. Adjust the interval, the button and the type (single, double, triple or hold).
2. For multiple points: use **Add by click** and click the place, or **Add (3 s)** and wait for the countdown. They are clicked in order.
3. Change the hotkey by pressing the hotkey button and then the combination.
4. Press **START** or the global hotkey to start or stop.

### Macros
1. Press **Record** to start immediately or **Record (3 s)** to have time to switch to the target window.
2. Press **Stop** to finish. Clicks on the Nudge window are ignored.
3. Adjust repeats (or check **∞**), speed and press **Play**. A badge shows the current loop and progress.
4. Use **Export** and **Import** to save the macro as `.nudge` or JSON and share it.
5. **Pause** or **ScrollLock** stop everything instantly, even during recording or playback.

### Color
1. Choose the region with **Select region** (drag on screen) or **Full screen**.
2. Press **Pick color** for a click eyedropper, or **Pick color (3 s)** to capture it with a countdown.
3. Adjust the tolerance and the scan interval.
4. Press **START**. With **Stop when found** unchecked, it keeps scanning and clicks every time the color appears.

### Profiles
1. Configure whatever you want to save.
2. Press **Save current** and give it a name.
3. To restore it, select it and press **Load**.

> Minimizing leaves the window in the taskbar. **X** hides it to the tray and shows a notice; to close it completely use **Exit** on the tray icon.

## Download

The latest version is on [Releases](https://github.com/Rediaj04/Nudge/releases/latest). Download `Nudge.exe` and run it: no installation or .NET required.

> Because the executable is not digitally signed, Windows may show the SmartScreen warning. Use **More info → Run anyway**.

## Build

Requires the .NET 10 SDK.

```powershell
./build.ps1
```

The portable executable is written to `dist/Nudge.exe`.

## Tests

```powershell
dotnet test tests/Nudge.Tests/Nudge.Tests.csproj
```

They cover the integrity of the 12 translations, color matching, macro timing, window placement on screen, theme migration and settings serialization. CI runs **Build + Test** on every push and pull request.

## Contributing

Open an [issue](https://github.com/Rediaj04/Nudge/issues) or a pull request. If you send code, run the tests first and keep the project style.

## Structure

| File | Contents |
| --- | --- |
| `MainForm.cs` | Shell, sidebar, settings and i18n |
| `MainForm.Macros.cs` | Macros page |
| `MainForm.Color.cs` | Color-click page |
| `MainForm.Profiles.cs` | Profiles page |
| `MainForm.About.cs` | Credits and contribution page |
| `ClickerEngine.cs` | Click engine (single/double/triple/hold and points) |
| `MacroEngine.cs` | Global hooks and macro playback |
| `MacroFile.cs` | Export/import macros (`.nudge` or JSON) |
| `MacroTimeline.cs` | Estimated duration and macro progress |
| `MacroActivityBadge.cs` | Animated recording/playback badge |
| `ColorEngine.cs` | Screen capture and color search |
| `ColorPickerForm.cs` | Full-screen eyedropper |
| `PointPickerForm.cs` | Full-screen point picker |
| `RegionSelectorForm.cs` | Full-screen region selector |
| `Models.cs` | Settings, profiles and name dialog |
| `Native.cs` | `SendInput`, keyboard, cursor and global hotkey |
| `Theme.cs` | Light and dark palettes |
| `ThemeModeResolver.cs` | Light/dark/automatic and theme migration |
| `WindowPlacement.cs` | Keeps the window visible on screen |
| `ColorMatch.cs` | Color comparison with tolerance |
| `MacroTiming.cs` | Macro delays based on speed |
| `Log.cs` | Error log in AppData |
| `SelectorButton.cs` | Themed drop-down selectors |
| `Localization.cs` | Embedded translation loader |
| `Localization/*.json` | Strings per language |
| `tests/Nudge.Tests` | Automated tests (xUnit) |

## Scope

Nudge automates actions locally. It does not include antivirus evasion or anti-cheat bypass. Use it only where allowed; in online games it usually violates the terms of service.

## License

MIT © 2026 Rediaj04. You may use, modify and share the project freely as long as you keep the copyright notice and the license. If it helps you, mention the project with a link to the repo. Thanks!
