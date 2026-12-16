<div align="center">

# Keep Teams Active: Mouse Keep Awake

**A tiny mouse jiggler for Windows, and a reminder that activity is no measure of work delivered.**

[![build](https://github.com/viveksugan/keep-teams-active/actions/workflows/build.yml/badge.svg)](https://github.com/viveksugan/keep-teams-active/actions/workflows/build.yml)
[![release](https://img.shields.io/github/v/release/viveksugan/keep-teams-active)](https://github.com/viveksugan/keep-teams-active/releases/latest)
[![license](https://img.shields.io/github/license/viveksugan/keep-teams-active)](LICENSE)

[**Download for Windows**](https://github.com/viveksugan/keep-teams-active/releases/latest/download/MouseKeepAwake.exe)

<img src="docs/screenshot.png" alt="Mouse Keep Awake window with idle interval, stop timer and Start button" width="436">

</div>

## Why this exists

This is a fun project with a serious point: **activity is no measure of work delivered.** If a few lines of C# can look "active", a green dot says very little about what anyone has actually got done. Judge the work, not the dot.

## Features

- Nudges the mouse only after you have been idle, then moves it back
- Sends no clicks or keystrokes
- Stops by itself after a time you choose
- Pauses while the Windows session is locked
- Minimizes to the notification area
- No installation, administrator access, startup entry or network use
- One source file you can read in a few minutes

## Quick start

1. Download [`MouseKeepAwake.exe`](https://github.com/viveksugan/keep-teams-active/releases/latest/download/MouseKeepAwake.exe). It needs Windows with .NET Framework 4.x.
2. Double-click it. The executable is unsigned, so Windows may show a warning.
3. Set the idle interval and stop timer, then click **Start**.

| Setting | Default | Range |
|---|---|---|
| Idle interval | 60 seconds | 10 to 240 seconds |
| Stop after | 60 minutes | 1 to 720 minutes |

Click **Stop** to finish early. Right-click the tray icon for **Show**, **Stop** or **Exit**. Closing the window exits the app.

## Build from source

No extra tools are needed: the script uses the C# compiler included with .NET Framework.

```bat
git clone https://github.com/viveksugan/keep-teams-active.git
cd keep-teams-active
.\build.cmd
```

The result is `dist\MouseKeepAwake.exe`.

## How it works

The app asks Windows how long you have been idle (`GetLastInputInfo`). Past your interval, it sends a one-pixel mouse move and its reverse (`SendInput`).

## Limitations

Teams decides your presence. This app may prevent idle **Away** status on an unlocked PC, but cannot guarantee a green status or override meetings, manual statuses, locking or organization policies. Check your organization's rules before using it at work.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Changes are listed in the [changelog](CHANGELOG.md).

## License

[MIT](LICENSE). Not affiliated with or endorsed by Microsoft.
