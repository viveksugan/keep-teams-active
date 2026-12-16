<div align="center">

# Keep Teams Active

**A tiny mouse jiggler for Windows, and a reminder that activity is no measure of work delivered.**

[![build](https://github.com/viveksugan/keep-teams-active/actions/workflows/build.yml/badge.svg)](https://github.com/viveksugan/keep-teams-active/actions/workflows/build.yml)
[![release](https://img.shields.io/github/v/release/viveksugan/keep-teams-active)](https://github.com/viveksugan/keep-teams-active/releases/latest)
[![license](https://img.shields.io/github/license/viveksugan/keep-teams-active)](LICENSE)

[**Download for Windows**](https://github.com/viveksugan/keep-teams-active/releases/latest/download/KeepTeamsActive.exe)

<img src="docs/screenshot.png" alt="Keep Teams Active window with idle interval, stop timer and Start button" width="436">

</div>

## The Green Dot Paradox

This is a fun project with a serious point. Human ingenuity has found many ways to keep a status showing "Available":

<div align="center">
<img src="docs/engineering-a-green-dot.png" alt="Wristwatch, desk fan, dancing flower, Arduino, mouse jiggler and C# code all leading to the same green Available dot. Activity is not productivity: judge the work, not the dot." width="800">
</div>

| Folk method | Engineering discipline |
|---|---|
| Mouse resting on an analogue wristwatch | Horology |
| Mouse taped to an oscillating desk fan | Electromechanics |
| Solar-powered dancing flower (we can dream) | Renewable energy |
| [Arduino mouse wiggler](https://blog.arduino.cc/2017/10/10/an-arduino-mouse-wiggler/) | Embedded systems |
| Motorised mouse jiggler | Mechatronics |
| Keep Teams Active | Software engineering |

Different technologies, the same little green dot. If any of these can produce it, the problem is not our ingenuity but what we choose to measure.

For an artist's take on the same theme, see [Mouse Jigglers by Tara Kelton](https://khojstudios.org/project/mouse-jigglers/).

## Features

- Nudges the mouse only after you have been idle, then moves it back
- Sends no clicks or keystrokes
- Stops by itself after a time you choose
- Pauses while the Windows session is locked
- Tries to put the cursor back where it was after each nudge, including at screen edges, and tells you if it could not
- Runs as a single instance
- Minimizes to the notification area
- No installation, administrator access, startup entry or network use
- Small C# source you can read in a few minutes

## Quick start

1. Download [`KeepTeamsActive.exe`](https://github.com/viveksugan/keep-teams-active/releases/latest/download/KeepTeamsActive.exe). It needs Windows with .NET Framework 4.x.
2. Double-click it. The executable is unsigned, so Windows may show a warning.
3. Set the idle interval and stop timer, then click **Start**.

| Setting | Default | Range |
|---|---|---|
| Idle interval | 60 seconds | 10 to 240 seconds |
| Stop after | 60 minutes | 1 to 720 minutes |

Click **Stop** to finish early. Right-click the tray icon for **Show**, **Stop** or **Exit**. Closing the window exits the app.

## Verify your download

The executable is **not code-signed**. Each release includes `SHA256SUMS.txt`, which helps detect a corrupted or altered download. It is not a substitute for code signing: it does not prove who built the file, and anyone able to replace the release file could replace the checksum too. Compare it with the output of:

```powershell
Get-FileHash .\KeepTeamsActive.exe -Algorithm SHA256
```

## Build from source

No extra tools are needed: the script uses the C# compiler included with .NET Framework.

```bat
git clone https://github.com/viveksugan/keep-teams-active.git
cd keep-teams-active
.\build.cmd
```

The result is `dist\KeepTeamsActive.exe`.

## How it works

The app asks Windows how long you have been idle (`GetLastInputInfo`). Past your interval, it sends a one-pixel mouse move and its reverse (`SendInput`), then tries to restore the previous cursor position and reads it back. If it does not match, the app keeps running and says so in its status line.

## Limitations

Teams decides your presence. This app may prevent idle **Away** status on an unlocked PC, but cannot guarantee a green status or override meetings, manual statuses, locking or organization policies. Check your organization's rules before using it at work.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Changes are listed in the [changelog](CHANGELOG.md).

## License

[MIT](LICENSE). Not affiliated with or endorsed by Microsoft.
