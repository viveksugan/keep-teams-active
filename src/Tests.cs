using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Run with --self-test (safe anywhere) or --boundary-test (moves the real cursor).
// The exit code is 0 on success, otherwise the number of failed checks.
internal static class Tests
{
    static int failures;

    static void Check(bool ok, string name)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) failures++;
    }

    internal static int Run()
    {
        DateTime t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Func<NudgeResult> ok = delegate { return NudgeResult.Sent; };
        Func<NudgeResult> fail = delegate { return NudgeResult.Failed; };
        Func<NudgeResult> drift = delegate { return NudgeResult.SentNotRestored; };

        Check(Marshal.SizeOf(typeof(Native.INPUT)) == (IntPtr.Size == 8 ? 40 : 28), "INPUT struct size");
        Check(Native.IdleSeconds() >= 0, "idle time can be read");

        Session s = new Session();
        Check(s.Tick(t, 999, ok) == SessionState.Stopped, "does nothing before start");

        s.Start(t, 60, 5);
        Check(s.Tick(t, 59, ok) == SessionState.Running && s.Nudges == 0, "no nudge below the idle interval");
        Check(s.Tick(t, 60, ok) == SessionState.Running && s.Nudges == 1, "nudge at the idle interval");
        Check(s.MinutesLeft(t.AddSeconds(61)) == 4, "minutes left rounds up");

        s.Locked = true;
        Check(s.Tick(t.AddMinutes(1), 999, ok) == SessionState.Paused && s.Nudges == 1, "no nudge while locked");
        s.Locked = false;
        Check(s.Tick(t.AddMinutes(2), 999, ok) == SessionState.Running && s.Nudges == 2, "resumes after unlock");

        Check(s.Tick(t.AddMinutes(5), 999, ok) == SessionState.Finished && !s.Running, "stops when the timer expires");

        s.Start(t, 60, 5);
        s.Locked = true;
        Check(s.Tick(t.AddMinutes(6), 0, ok) == SessionState.Finished, "timer expires while locked");
        s.Locked = false;

        s.Start(t, 60, 5);
        Check(s.Tick(t, 60, fail) == SessionState.Failed && !s.Running && s.Nudges == 0, "stops when input cannot be sent");

        s.Start(t, 60, 5);
        Check(s.Tick(t, 60, drift) == SessionState.Running && s.RestoreFailed && s.Nudges == 1, "keeps running and flags a failed restore");
        Check(s.Tick(t, 60, ok) == SessionState.Running && !s.RestoreFailed, "flag clears after a good restore");

        Check(FakeNudge(true, true, 0) == NudgeResult.Sent, "restore verified");
        Check(FakeNudge(true, false, 0) == NudgeResult.SentNotRestored, "restore call fails");
        Check(FakeNudge(true, true, 1) == NudgeResult.SentNotRestored, "restore call succeeds but cursor differs");
        Check(FakeNudge(false, true, 0) == NudgeResult.SentNotRestored, "cursor cannot be read");
        Check(Native.Nudge(delegate { return false; }, delegate(out Native.POINT p) { p = new Native.POINT(); return true; },
                           delegate(int x, int y) { return true; }) == NudgeResult.Failed, "send failure is reported");

        return failures;
    }

    static NudgeResult FakeNudge(bool canRead, bool canWrite, int offset)
    {
        int reads = 0;
        return Native.Nudge(
            delegate { return true; },
            delegate(out Native.POINT p) { p = new Native.POINT(); p.x = reads++ == 0 ? 0 : offset; return canRead; },
            delegate(int x, int y) { return canWrite; });
    }

    internal static int Boundaries()
    {
        Native.POINT original;
        if (!Native.GetCursorPos(out original)) { Console.WriteLine("FAIL cannot read the cursor"); return 1; }
        try
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                var b = screen.Bounds;
                int[,] points = { { b.Left, b.Top }, { b.Right - 1, b.Top }, { b.Left, b.Bottom - 1 },
                                  { b.Right - 1, b.Bottom - 1 }, { b.Left + b.Width / 2, b.Top + b.Height / 2 } };
                for (int i = 0; i < points.GetLength(0); i++)
                {
                    Native.SetCursorPos(points[i, 0], points[i, 1]);
                    Native.POINT start, end;
                    Native.GetCursorPos(out start);
                    bool sent = Native.Nudge() == NudgeResult.Sent;
                    System.Threading.Thread.Sleep(100);
                    Native.GetCursorPos(out end);
                    Check(sent && start.x == end.x && start.y == end.y,
                          "cursor unchanged at " + start.x + "," + start.y + " (ended " + end.x + "," + end.y + ")");
                }
            }
        }
        finally { Native.SetCursorPos(original.x, original.y); }
        return failures;
    }
}
