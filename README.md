# LibreSplit Split Editor

A small standalone Avalonia (C#) app for creating and editing LibreSplit split files (.json).
It is not part of LibreSplit.

## Download (no terminal needed)

Go to the [latest release](https://github.com/TpRedNinja/libresplit-splits-editor/releases/latest) and download
`LibreSplit-Editor-x86_64.AppImage`. It runs on most 64-bit Linux desktops and needs nothing else installed.

1. Right-click the file, open Properties, Permissions, and tick "Is executable" (the wording differs between desktops).
2. Double-click it.

To get it in your application menu, use a tool such as AppImageLauncher, or move the file somewhere permanent first.

## Run it from source

You need the .NET SDK. Open a terminal in this folder and run:

    dotnet run

If the build complains that .NET 8 is missing, open LibreSplitEditor.csproj and change
`net8.0` to the version `dotnet --version` shows (for example `net9.0`).

To make a normal program you can launch:

    dotnet publish -c Release -r linux-x64 --self-contained false -o publish

## What it does

- New / Open / Save / Save as. The file dialogs start in ~/.config/libresplit/splits when that folder exists.
- Edit the title, attempts, world record, start delay, window size, theme and every split
  (name, icon, time, best time, best segment, plus optional game time columns).
- Add, duplicate, remove and reorder splits.
- Fill from speedrun.com: search a game, pick a category and its subcategory variables, and it
  writes the title as "Game - Category - Variable" and (optional) the current world record.
- Times can be typed loosely (1:23.456, 01:02:03.5, 83.2). On save they become HH:MM:SS.mmmmmm.
- Keys this editor does not know about are kept when you save an existing file.

speedrun.com has no split lists, so the splits themselves are still typed by you.

## Project layout

- `Models/` - the split file data (`SplitFile`, `SplitRow`, `RunHistory`) and the speedrun.com data classes.
- `Services/` - talking to speedrun.com (`SpeedrunApi`) and time text handling (`TimeFormat`).
- `Views/` - the windows: `StartWindow` (pick what to edit), `SplitsEditorWindow`, `ThemeEditorWindow`, `LayoutEditorWindow`, `RunHistoryWindow`, `SpeedrunWindow`.
- `App.axaml`, `Program.cs` - app startup.
- `Assets/` - the app icon (SVG plus 256, 128, 64 and 32 px PNGs).

## Themes and layouts

The start window asks what you want to edit: a splits file, a theme (`.css`) or a layout (`.json`).
File pickers open in `~/.config/libresplit/splits`, `themes` and `layouts`.

- **Theme editor**: color pickers for the timer states (ahead, behind, gold, paused...) plus a CSS text box.
  Saving writes `~/.config/libresplit/themes/<name>/<name>.css` (or `<name>-<variant>.css`). Your own CSS is kept;
  the colors live in a marked block at the end of the file. Then set "Theme name" in LibreSplit's settings.
- **Layout editor**: a table of components (on/off, order) and a key/value table of each component's settings.

## Run history

In the splits editor, **Run history…** (save the splits file first) lists every attempt LibreSplit recorded for that file,
newest first. Select attempts, click **Remove selected**, then **Save**. This is how you get rid of test runs that skew
the Average comparison. The history is the folder named like the splits file (next to it, or in `~/.config/libresplit/runs`).
Each changed day file keeps a `.json.bak` copy of its old version. Restart LibreSplit afterwards so the average is reloaded.
