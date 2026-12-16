# Keep Teams Active: Mouse Keep Awake for Windows

A small mouse jiggler that may stop Microsoft Teams from showing you as **Away** while your PC is idle and unlocked.

## Why this exists

This is a fun project with a serious point: **activity is no measure of work delivered.** If a few lines of C# can look "active", a green dot says very little about what anyone has actually got done. Judge the work, not the dot.

## Build

Requires Windows with .NET Framework 4.x. No installation or administrator access is needed.
From a Windows command prompt in this directory:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:MouseKeepAwake.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll MouseKeepAwake.cs
```

## Use

Double-click the built `MouseKeepAwake.exe`. Choose the idle interval (default 60 seconds) and stop timer (default 60 minutes), then click **Start**.

- After that much inactivity, the app sends a tiny mouse move and reverse move. It sends no clicks or keystrokes.
- Click **Stop** to finish early.
- Minimize hides the window in the notification area; double-click its icon to reopen it.
- Right-click the tray icon for Show, Stop or Exit. Closing the window exits the application.
- The app pauses when the Windows session locks and resumes on unlock if its timer has not expired.
- It starts stopped, does not install a startup entry, and does not use the network.

## Limitations

Teams presence is controlled by Teams. This utility cannot guarantee green status or override meetings, manual statuses, locking, or organization policies. Check your organization's rules before using it at work.

The executable is unsigned and Windows may display a warning.

Not affiliated with or endorsed by Microsoft.
