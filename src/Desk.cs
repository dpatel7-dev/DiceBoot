// Tools for windows and the screen: keep one on top, arrange them, stay awake, pick a colour.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DiceBoot
{
    // ── keep a window on top, and arrange them ───────────────────────────────
    public static class Windows_
    {
        delegate bool Each(IntPtr h, IntPtr p);
        [StructLayout(LayoutKind.Sequential)] struct Rect { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct Placement { public int Length, Flags, Show; public Point Min, Max; public Rect Normal; }
        [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr p);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder b, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder b, int n);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, int flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int id);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
        [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref Placement p);
        [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref Placement p);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmGetRect(IntPtr h, int a, out Rect v, int n);

        static readonly HashSet<long> pinned = new HashSet<long>(); static readonly List<KeyValuePair<IntPtr, Placement>> before = new List<KeyValuePair<IntPtr, Placement>>();
        static string Title(IntPtr h) { var b = new StringBuilder(300); GetWindowText(h, b, 300); return b.ToString(); }
        static bool OnTop(IntPtr h) { return ((long)GetWindowLongPtr(h, -20) & 8) != 0; }

        /// <summary>The windows you'd see in Alt+Tab, front to back, without DiceBoot's own.</summary>
        static List<IntPtr> Open()
        {
            var r = new List<IntPtr>(); int me = System.Diagnostics.Process.GetCurrentProcess().Id;
            EnumWindows((h, p) =>
            {
                int id, cloaked; if (!IsWindowVisible(h) || Title(h) == "") return true; GetWindowThreadProcessId(h, out id); if (id == me) return true;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true; if (((long)GetWindowLongPtr(h, -20) & 0x80) != 0) return true; // a tool window
                var c = new StringBuilder(80); GetClassName(h, c, 80); var k = c.ToString(); if (k == "Progman" || k == "WorkerW" || k == "Shell_TrayWnd") return true; r.Add(h); return true;
            }, IntPtr.Zero);
            return r;
        }
        public static List<Map> List() { var r = new List<Map>(); foreach (var h in Open()) { int id; GetWindowThreadProcessId(h, out id); string app = ""; try { using (var p = System.Diagnostics.Process.GetProcessById(id)) app = p.ProcessName; } catch { } r.Add(new Map { { "id", h.ToInt64().ToString() }, { "title", Title(h) }, { "app", app }, { "on", OnTop(h) }, { "small", IsIconic(h) } }); } return r; }

        public static string Pin(string id, bool on) { long v; if (!long.TryParse(id, out v) || !IsWindow((IntPtr)v)) throw new Oh("That window has closed."); return Pin((IntPtr)v, on); }
        static string Pin(IntPtr h, bool on)
        {
            if (on && IsIconic(h)) ShowWindow(h, 9); SetWindowPos(h, (IntPtr)(on ? -1 : -2), 0, 0, 0, 0, 0x13);
            if (OnTop(h) != on) throw new Oh("Windows won't let DiceBoot move that one. It's probably running as administrator."); lock (pinned) if (on) pinned.Add(h.ToInt64()); else pinned.Remove(h.ToInt64());
            var t = Title(h); if (t.Length > 40) t = t.Substring(0, 40) + "…"; return on ? t + " stays on top now." : t + " is back to normal.";
        }
        public static string TogglePinFront() { var h = GetForegroundWindow(); return h == IntPtr.Zero ? null : Pin(h, !OnTop(h)); }
        public static void UnpinAll() { lock (pinned) { foreach (var v in pinned) if (IsWindow((IntPtr)v)) SetWindowPos((IntPtr)v, (IntPtr)(-2), 0, 0, 0, 0, 0x13); pinned.Clear(); } }

        /// <summary>Where each window goes, as parts of the screen: x, y, width, height from 0 to 1.</summary>
        public static readonly Dictionary<string, double[][]> Layouts = new Dictionary<string, double[][]>
        {
            { "two", new[] { new[] { 0, 0, .5, 1 }, new[] { .5, 0, .5, 1 } } }, { "main", new[] { new[] { 0, 0, .64, 1 }, new[] { .64, 0, .36, 1 } } },
            { "three", new[] { new[] { 0, 0, 1 / 3.0, 1 }, new[] { 1 / 3.0, 0, 1 / 3.0, 1 }, new[] { 2 / 3.0, 0, 1 / 3.0, 1 } } }, { "side", new[] { new[] { 0, 0, .6, 1 }, new[] { .6, 0, .4, .5 }, new[] { .6, .5, .4, .5 } } },
            { "four", new[] { new[] { 0, 0, .5, .5 }, new[] { .5, 0, .5, .5 }, new[] { 0, .5, .5, .5 }, new[] { .5, .5, .5, .5 } } },
        };
        public static Map Arrange(string layout, Form me)
        {
            if (!Layouts.ContainsKey(layout)) throw new Oh("DiceBoot doesn't know that shape."); var area = Screen.FromControl(me).WorkingArea; var l = Open().FindAll(h => !IsIconic(h) && Screen.FromHandle(h).WorkingArea == area);
            if (l.Count == 0) throw new Oh("There are no open windows on this screen to arrange. Open a couple first."); int n = Place(layout, l, area); me.WindowState = FormWindowState.Minimized; return new Map { { "said", "Arranged " + Words.Count(n, "window") + "." }, { "count", n } };
        }
        /// <summary>Put these windows into the shape's spots, front one first, and remember where they were.</summary>
        public static int Place(string layout, List<IntPtr> l, Rectangle area)
        {
            var spots = Layouts[layout]; before.Clear(); int n = 0;
            for (int i = 0; i < l.Count && n < spots.Length; i++)
            {
                var h = l[i]; var p = new Placement(); p.Length = Marshal.SizeOf(p); GetWindowPlacement(h, ref p); ShowWindow(h, 9); var s = spots[n];
                // a window's real edge is a few pixels inside what Windows calls its edge: make up for it, so there are no gaps
                Rect outer, inner; int dl = 0, dt = 0, dr = 0, db = 0; if (GetWindowRect(h, out outer) && DwmGetRect(h, 9, out inner, 16) == 0) { dl = inner.L - outer.L; dt = inner.T - outer.T; dr = outer.R - inner.R; db = outer.B - inner.B; }
                int x = area.X + (int)Math.Round(s[0] * area.Width), y = area.Y + (int)Math.Round(s[1] * area.Height), x2 = area.X + (int)Math.Round((s[0] + s[2]) * area.Width), y2 = area.Y + (int)Math.Round((s[1] + s[3]) * area.Height);
                if (SetWindowPos(h, IntPtr.Zero, x - dl, y - dt, x2 - x + dl + dr, y2 - y + dt + db, 0x14)) { before.Add(new KeyValuePair<IntPtr, Placement>(h, p)); n++; }
            }
            return n;
        }
        public static Map PutBack() { int n = 0; foreach (var b in before) if (IsWindow(b.Key)) { var p = b.Value; SetWindowPlacement(b.Key, ref p); n++; } before.Clear(); return new Map { { "said", n == 0 ? "Nothing to put back." : Words.Count(n, "window is", "windows are") + " back where they were." } }; }
    }

    // ── stay awake ───────────────────────────────────────────────────────────
    public static class Awake
    {
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint s);
        static readonly Timer timer = new Timer(); static DateTime until; static bool on; public static Action Ended;
        static Awake() { timer.Tick += (s, e) => { Set(0); if (Ended != null) Ended(); }; }
        /// <summary>Keep the PC and its screen awake for this many minutes; -1: until told otherwise; 0: stop. (Call it on the window's thread.)</summary>
        public static Map Set(int minutes)
        {
            timer.Stop(); on = minutes != 0; SetThreadExecutionState(on ? 0x80000003u : 0x80000000u); until = minutes > 0 ? DateTime.UtcNow.AddMinutes(minutes) : DateTime.MaxValue;
            if (minutes > 0) { timer.Interval = Math.Min(24 * 60, minutes) * 60000; timer.Start(); } return Now();
        }
        public static Map Now() { return new Map { { "on", on }, { "left", on && until != DateTime.MaxValue ? Math.Ceiling((until - DateTime.UtcNow).TotalMinutes) : -1 } }; }
    }

    // ── pick a colour from anywhere on the screen ────────────────────────────
    /// <summary>A still picture of every screen with a magnifying glass over it. Click takes the colour, Esc doesn't.</summary>
    public class Dropper_ : Form
    {
        readonly Bitmap shot; Point at; string colour; static bool open;
        Dropper_()
        {
            var all = SystemInformation.VirtualScreen; shot = new Bitmap(all.Width, all.Height); using (var g = Graphics.FromImage(shot)) g.CopyFromScreen(all.Location, Point.Empty, all.Size);
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = all; TopMost = true; ShowInTaskbar = false; DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.Cross; at = new Point(Cursor.Position.X - all.X, Cursor.Position.Y - all.Y);
            MouseMove += (s, e) => { var old = Glass(at); at = e.Location; var now = Glass(at); old.Inflate(4, 4); now.Inflate(4, 4); Invalidate(old); Invalidate(now); };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) colour = Hex(Under(e.Location)); Close(); }; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { colour = Hex(Under(at)); Close(); } };
        }
        Color Under(Point p) { return shot.GetPixel(Math.Max(0, Math.Min(shot.Width - 1, p.X)), Math.Max(0, Math.Min(shot.Height - 1, p.Y))); }
        static string Hex(Color c) { return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); }
        int K { get { return Math.Max(1, DeviceDpi / 96); } }
        Rectangle Glass(Point p) { int w = 154 * K, h = 190 * K; int x = p.X + 22 * K, y = p.Y + 22 * K; if (x + w > Width) x = p.X - 22 * K - w; if (y + h > Height) y = p.Y - 22 * K - h; return new Rectangle(x, y, w, h); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.DrawImage(shot, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel); var r = Glass(at); var c = Under(at); int cell = 14 * K;
            using (var back = new SolidBrush(Color.FromArgb(0x23, 0x28, 0x42))) g.FillRectangle(back, Rectangle.Inflate(r, 3, 3));
            for (int y = 0; y < 11; y++) for (int x = 0; x < 11; x++) using (var b = new SolidBrush(Under(new Point(at.X + x - 5, at.Y + y - 5)))) g.FillRectangle(b, r.X + x * cell, r.Y + y * cell, cell, cell);
            using (var a = new Pen(Color.White, 2 * K)) using (var b = new Pen(Color.Black, 1)) { var m = new Rectangle(r.X + 5 * cell, r.Y + 5 * cell, cell, cell); g.DrawRectangle(b, Rectangle.Inflate(m, 2 * K, 2 * K)); g.DrawRectangle(a, m); }
            var strip = new Rectangle(r.X, r.Y + 11 * cell, r.Width, r.Height - 11 * cell); using (var b = new SolidBrush(c)) g.FillRectangle(b, strip); bool light = c.R * .299 + c.G * .587 + c.B * .114 > 150;
            TextRenderer.DrawText(g, Hex(c), new Font("Consolas", 13, FontStyle.Bold), strip, light ? Color.Black : Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        protected override void Dispose(bool all) { if (all) shot.Dispose(); base.Dispose(all); }

        /// <summary>The colour picked, like #1a2b3c (and copied), or null.</summary>
        public static string Pick() { if (open) return null; open = true; try { using (var d = new Dropper_()) { d.ShowDialog(); if (d.colour != null) try { Clipboard.SetText(d.colour); } catch { } return d.colour; } } finally { open = false; } }
    }
}
