using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Keep Teams Active")]
[assembly: AssemblyProduct("Keep Teams Active")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

internal static class Program
{
    internal const string Name = "Keep Teams Active";

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--self-test") return Tests.Run();
        if (args.Length > 0 && args[0] == "--boundary-test") return Tests.Boundaries();

        bool first;
        using (Mutex mutex = new Mutex(true, @"Local\KeepTeamsActive", out first))
        {
            if (!first)
            {
                MessageBox.Show(Name + " is already running. Look for its icon in the notification area.", Name);
                return 0;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
        return 0;
    }
}

internal static class Native
{
    [StructLayout(LayoutKind.Sequential)] internal struct LASTINPUTINFO { public uint cbSize, dwTime; }
    [StructLayout(LayoutKind.Sequential)] internal struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public UIntPtr dwExtraInfo;
    }
    [StructLayout(LayoutKind.Sequential)] internal struct INPUT { public uint type; public MOUSEINPUT mi; }
    [StructLayout(LayoutKind.Sequential)] internal struct POINT { public int x, y; }

    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out POINT point);
    [DllImport("user32.dll")] internal static extern bool SetCursorPos(int x, int y);

    internal static double IdleSeconds()
    {
        LASTINPUTINFO info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
        if (!GetLastInputInfo(ref info)) return 0;
        return unchecked((uint)Environment.TickCount - info.dwTime) / 1000.0;
    }

    internal delegate bool ReadCursor(out POINT point);

    internal static NudgeResult Nudge()
    {
        return Nudge(SendMove, GetCursorPos, SetCursorPos);
    }

    // Moves the mouse and back, then tries to restore the position: at a screen
    // edge, or with pointer acceleration, the two moves may not cancel out.
    // The position is read back, because a successful call alone does not prove it.
    internal static NudgeResult Nudge(Func<bool> send, ReadCursor read, Func<int, int, bool> write)
    {
        POINT before, after;
        bool havePosition = read(out before);
        bool sent = send();
        bool restored = havePosition && write(before.x, before.y)
                        && read(out after) && after.x == before.x && after.y == before.y;
        if (!sent) return NudgeResult.Failed;
        return restored ? NudgeResult.Sent : NudgeResult.SentNotRestored;
    }

    static bool SendMove()
    {
        INPUT[] inputs = new INPUT[2];
        inputs[0].mi = new MOUSEINPUT { dx = 1, dwFlags = 1 };
        inputs[1].mi = new MOUSEINPUT { dx = -1, dwFlags = 1 };
        return SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT))) == 2;
    }
}

internal enum NudgeResult { Failed, Sent, SentNotRestored }

internal enum SessionState { Stopped, Running, Paused, Finished, Failed }

// Timer and nudge rules, kept apart from the window so they can be tested.
internal sealed class Session
{
    DateTime deadline;
    double interval;

    internal bool Running { get; private set; }
    internal bool Locked { get; set; }
    internal int Nudges { get; private set; }
    internal bool RestoreFailed { get; private set; }

    internal void Start(DateTime now, double idleIntervalSeconds, double minutes)
    {
        Running = true;
        Nudges = 0;
        RestoreFailed = false;
        interval = idleIntervalSeconds;
        deadline = now.AddMinutes(minutes);
    }

    internal void Stop() { Running = false; }

    internal int MinutesLeft(DateTime now) { return (int)Math.Ceiling((deadline - now).TotalMinutes); }

    internal SessionState Tick(DateTime now, double idleSeconds, Func<NudgeResult> nudge)
    {
        if (!Running) return SessionState.Stopped;
        if (now >= deadline) { Stop(); return SessionState.Finished; }
        if (Locked) return SessionState.Paused;
        if (idleSeconds >= interval)
        {
            NudgeResult result = nudge();
            if (result == NudgeResult.Failed) { Stop(); return SessionState.Failed; }
            RestoreFailed = result == NudgeResult.SentNotRestored;
            Nudges++;
        }
        return SessionState.Running;
    }
}

internal sealed class MainForm : Form
{
    readonly NumericUpDown interval = new NumericUpDown();
    readonly NumericUpDown duration = new NumericUpDown();
    readonly Button toggle = new Button();
    readonly Label status = new Label();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Session session = new Session();

    internal MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = Program.Name;
        ClientSize = new Size(420, 295);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        Icon = LoadIcon(SystemInformation.IconSize);
        Controls.Add(new Label { Text = "Gently nudge the mouse when you are idle.", AutoSize = true, Location = new Point(20, 20) });
        Controls.Add(new Label { Text = "Idle interval (seconds)", AutoSize = true, Location = new Point(20, 67) });
        interval.SetBounds(280, 63, 110, 30);
        interval.Minimum = 10; interval.Maximum = 240; interval.Value = 60;
        Controls.Add(interval);
        Controls.Add(new Label { Text = "Stop after (minutes)", AutoSize = true, Location = new Point(20, 108) });
        duration.SetBounds(280, 104, 110, 30);
        duration.Minimum = 1; duration.Maximum = 720; duration.Value = 60;
        Controls.Add(duration);
        toggle.SetBounds(20, 150, 370, 42);
        toggle.Text = "Start";
        toggle.Click += delegate { if (session.Running) Stop(); else Start(); };
        Controls.Add(toggle);
        status.SetBounds(20, 205, 380, 42);
        status.Text = "Stopped";
        Controls.Add(status);
        Controls.Add(new Label { Text = "Minimize to tray. Closing the app stops it.", AutoSize = true, Location = new Point(20, 260), ForeColor = Color.DimGray });
        ResumeLayout(false);
        PerformLayout();

        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Show", null, delegate { Restore(); });
        menu.Items.Add("Stop", null, delegate { Stop(); });
        menu.Items.Add("Exit", null, delegate { Close(); });
        tray.Icon = LoadIcon(SystemInformation.SmallIconSize);
        tray.Text = Program.Name + " - stopped";
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.DoubleClick += delegate { Restore(); };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) Hide(); };
        timer.Interval = 1000;
        timer.Tick += delegate { Tick(); };
        SystemEvents.SessionSwitch += OnSessionSwitch;
        FormClosed += delegate { timer.Stop(); timer.Dispose(); tray.Dispose(); SystemEvents.SessionSwitch -= OnSessionSwitch; };
    }

    static Icon LoadIcon(Size size)
    {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
            return new Icon(stream, size);
    }

    void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); }

    void Start()
    {
        session.Start(DateTime.UtcNow, (double)interval.Value, (double)duration.Value);
        interval.Enabled = duration.Enabled = false;
        toggle.Text = "Stop";
        tray.Text = Program.Name + " - running";
        timer.Start(); Tick();
    }

    void Stop()
    {
        session.Stop(); timer.Stop();
        interval.Enabled = duration.Enabled = true;
        toggle.Text = "Start"; status.Text = "Stopped";
        tray.Text = Program.Name + " - stopped";
    }

    void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke((Action)delegate {
            if (e.Reason == SessionSwitchReason.SessionLock || e.Reason == SessionSwitchReason.RemoteDisconnect || e.Reason == SessionSwitchReason.ConsoleDisconnect) session.Locked = true;
            if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.RemoteConnect || e.Reason == SessionSwitchReason.ConsoleConnect) session.Locked = false;
        });
    }

    void Tick()
    {
        DateTime now = DateTime.UtcNow;
        switch (session.Tick(now, Native.IdleSeconds(), Native.Nudge))
        {
            case SessionState.Finished: Stop(); status.Text = "Stopped - timer finished"; break;
            case SessionState.Failed: Stop(); status.Text = "Stopped - Windows could not send mouse input."; break;
            case SessionState.Paused: status.Text = "Paused while the Windows session is locked."; break;
            case SessionState.Running: status.Text = "Running - " + session.MinutesLeft(now) + " min left\nMouse nudges: " + session.Nudges + (session.RestoreFailed ? " - cursor position not restored" : ""); break;
        }
    }
}
