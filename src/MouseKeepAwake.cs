using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyTitle("Mouse Keep Awake")]
[assembly: AssemblyProduct("Mouse Keep Awake")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--self-test")
        {
            if (Marshal.SizeOf(typeof(INPUT)) != (IntPtr.Size == 8 ? 40 : 28)) Environment.Exit(1);
            IdleSeconds();
            return;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }

    [StructLayout(LayoutKind.Sequential)] internal struct LASTINPUTINFO { public uint cbSize, dwTime; }
    [StructLayout(LayoutKind.Sequential)] internal struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public UIntPtr dwExtraInfo;
    }
    [StructLayout(LayoutKind.Sequential)] internal struct INPUT { public uint type; public MOUSEINPUT mi; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, INPUT[] inputs, int size);
    internal static double IdleSeconds()
    {
        LASTINPUTINFO info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
        if (!GetLastInputInfo(ref info)) return 0;
        return unchecked((uint)Environment.TickCount - info.dwTime) / 1000.0;
    }
    internal static bool Nudge()
    {
        INPUT[] inputs = new INPUT[2];
        inputs[0].mi = new MOUSEINPUT { dx = 1, dwFlags = 1 };
        inputs[1].mi = new MOUSEINPUT { dx = -1, dwFlags = 1 };
        return SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT))) == 2;
    }
}

internal sealed class MainForm : Form
{
    readonly NumericUpDown interval = new NumericUpDown();
    readonly NumericUpDown duration = new NumericUpDown();
    readonly Button toggle = new Button();
    readonly Label status = new Label();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Timer timer = new Timer();
    bool running, locked;
    DateTime deadline;
    int nudges;

    internal MainForm()
    {
        Text = "Mouse Keep Awake";
        ClientSize = new Size(420, 295);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        Icon = SystemIcons.Application;
        Label intro = new Label { Text = "Gently nudge the mouse when you are idle.", AutoSize = true, Location = new Point(20, 20) };
        Controls.Add(intro);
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
        toggle.Click += delegate { if (running) Stop(); else Start(); };
        Controls.Add(toggle);
        status.SetBounds(20, 205, 380, 42);
        status.Text = "Stopped";
        Controls.Add(status);
        Controls.Add(new Label { Text = "Minimize to tray. Closing the app stops it.", AutoSize = true, Location = new Point(20, 260), ForeColor = Color.DimGray });
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Show", null, delegate { Restore(); });
        menu.Items.Add("Stop", null, delegate { Stop(); });
        menu.Items.Add("Exit", null, delegate { Close(); });
        tray.Icon = SystemIcons.Application;
        tray.Text = "Mouse Keep Awake - stopped";
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.DoubleClick += delegate { Restore(); };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) Hide(); };
        timer.Interval = 1000;
        timer.Tick += delegate { Tick(); };
        SystemEvents.SessionSwitch += OnSessionSwitch;
        FormClosed += delegate { timer.Stop(); timer.Dispose(); tray.Dispose(); SystemEvents.SessionSwitch -= OnSessionSwitch; };
    }
    void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    void Start()
    {
        running = true; nudges = 0;
        deadline = DateTime.UtcNow.AddMinutes((double)duration.Value);
        interval.Enabled = duration.Enabled = false;
        toggle.Text = "Stop";
        tray.Text = "Mouse Keep Awake - running";
        timer.Start(); Tick();
    }
    void Stop()
    {
        running = false; timer.Stop();
        interval.Enabled = duration.Enabled = true;
        toggle.Text = "Start"; status.Text = "Stopped";
        tray.Text = "Mouse Keep Awake - stopped";
    }
    void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke((Action)delegate {
            if (e.Reason == SessionSwitchReason.SessionLock || e.Reason == SessionSwitchReason.RemoteDisconnect || e.Reason == SessionSwitchReason.ConsoleDisconnect) locked = true;
            if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.RemoteConnect || e.Reason == SessionSwitchReason.ConsoleConnect) locked = false;
        });
    }
    void Tick()
    {
        if (!running) return;
        if (DateTime.UtcNow >= deadline) { Stop(); status.Text = "Stopped - timer finished"; return; }
        if (locked) { status.Text = "Paused while the Windows session is locked."; return; }
        if (Program.IdleSeconds() >= (double)interval.Value)
        {
            if (!Program.Nudge()) { Stop(); status.Text = "Stopped - Windows could not send mouse input."; return; }
            nudges++;
        }
        status.Text = "Running - " + Math.Ceiling((deadline - DateTime.UtcNow).TotalMinutes) + " min left\nMouse nudges: " + nudges;
    }
}
