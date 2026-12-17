<h1 align="center">Todo</h1>

<p align="center">
  <b>A lightweight, focused to-do app for Windows</b><br>
  Fully local storage, with Chinese / English UI and custom themes
</p>

<p align="center">
  <a href="./README.md"><img src="https://img.shields.io/badge/%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-E2E8F3?style=flat-square" alt="简体中文"></a>
  <a href="./README_EN.md"><img src="https://img.shields.io/badge/English-5B7CFA?style=flat-square" alt="English"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-2.0.0-5B7CFA?style=flat-square" alt="Version">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-2EA44F?style=flat-square" alt="Platform">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square" alt=".NET">
  <img src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-D93F45?style=flat-square" alt="License">
</p>

<p align="center">
  <a href="#features">Features</a> ·
  <a href="#themes">Themes</a> ·
  <a href="#download">Download</a> ·
  <a href="#shortcuts">Shortcuts</a> ·
  <a href="#build">Build</a> ·
  <a href="#license">License</a>
</p>

<p align="center">
  <img src="docs/preview-en.png" alt="Todo main window" width="880">
</p>

---

## Features

- **Bilingual UI**: Follow system / Simplified Chinese / English, applied instantly without restart
- **Smart & custom lists**: Today / Important / Planned / All Tasks / Completed, plus create, rename, and delete lists
- **Task management**: Quick add, completion checkbox, notes, due date, priority, and list
- **Subtasks / checklists**: Break long tasks into steps, set priorities, show progress, and generate subtasks from notes
- **Image attachments**: Multi-select upload, drag and drop, or paste with `Ctrl + V`; cover thumbnail and count on cards, gallery in details, full-screen preview
- **Quick card editing**: Change due date, priority, list, and subtask progress directly from a card
- **Markdown import / export**: Images embedded as base64, with optional original-image export; import merges without overwriting existing tasks
- **Local autosave**: Every change is written to disk immediately; data folder can be changed in Settings
- **Language, appearance, and data location** are all under Settings in the sidebar

## Themes

Choose **Follow system / Light / Dark / China Red / Image**, defaulting to Follow system with instant switching.

With Image theme, drag the selection or its corners to decide which part of the picture fills the window — portrait and landscape images both work well. The app extracts the wallpaper's main accent color and adapts buttons, selected states, progress bars, and card transparency to the theme or wallpaper.

<p align="center">
  <img src="docs/settings-en.png" alt="Settings: language and appearance themes" width="820">
</p>

<p align="center">
  <img src="docs/wallpaper-crop-en.png" alt="Image theme: choose the visible area" width="820">
</p>

## Download

Get the latest version from [Releases](https://github.com/linelineline3/localtodo/releases/latest):

- `Todo-2.0.0-win-x64.exe`: Windows 10 / 11 x64 single-file build, self-contained with the .NET runtime
- If Windows SmartScreen appears on first run, choose "Run anyway"
- The executable is not code-signed; data is stored in `%APPDATA%\TodoApp` by default

### 2.0.0 Release Notes

1. English support.
2. Custom theme support.
3. Other detail improvements.

## Shortcuts

| Shortcut | Action |
| --- | --- |
| `Enter` | Create a task in the add box / confirm a dialog |
| `Ctrl + N` | Focus the add-task input |
| `Ctrl + F` | Focus the search box |
| `Ctrl + V` | Paste text in text fields; after clicking the image attachment area, paste a clipboard image |
| `←` / `→` | Previous / next image in preview |
| `Esc` | Close image preview or calendar, or cancel a dialog |

## Data Location

Stored in `%APPDATA%\TodoApp` by default:

```text
%APPDATA%\TodoApp\
├─ data.json     # Lists and tasks
├─ images\       # Uploaded image attachments
├─ theme\        # Cropped wallpaper for Image theme (in the config folder)
├─ error.log     # Created only when an exception occurs
└─ settings.json # Data folder, language, and theme settings
```

You can change the data folder in Settings: an empty folder receives a copy of your existing data, while a folder that already contains Todo data is loaded directly. The app restarts to apply the change. Sample lists and tasks are created on first launch and can be deleted safely.

## Build

Built with **.NET 10 + WPF**, hand-written UI, and no third-party UI dependencies.

```powershell
# Run locally
dotnet run

# Build Release
dotnet build -c Release

# Publish a self-contained Windows x64 single-file exe
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist
```

The output is `dist\todo.exe`; the first launch may take a few seconds while the runtime is extracted. For debugging, set `TODOAPP_DATA_DIR` to use an isolated data folder or `TODOAPP_CONFIG_DIR` to use a separate config folder without touching your daily data.

## License

This project uses the [PolyForm Noncommercial License 1.0.0](LICENSE). It is source-available and is not an OSI-approved open-source license.

- **Free for personal and noncommercial use**: Use, modify, and redistribute for personal study, hobby projects, and other noncommercial purposes, keeping the copyright notice and license text when redistributing.
- **Commercial use requires a license**: Use in a company or commercial project, integration into a commercial product, or paid services requires a separate commercial license. Contact `minor_ant@163.com`.
- The license includes patent grant and patent defense clauses. The full terms in [LICENSE](LICENSE) prevail.

<p align="center">
  <a href="#todo">Back to top ↑</a>
</p>