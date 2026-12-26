// How often a mouse really reports, measured while you move it. Windows says which mouse each movement came from.
// It counts movements and nothing else: no buttons, no position, and never the keyboard. It stops by itself.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace DiceBoot
{
    /// <summary>The arithmetic: movements in, reports a second out. Standing still doesn't count against it.</summary>
    public class RateMeter
    {
        readonly Queue<double> recent = new Queue<double>(); double last = -1; public double Peak { get; private set; } public int Count { get; private set; } double moving; int steps;
        public void Add(double s) { Count++; if (last >= 0 && s - last < 0.05) { moving += s - last; steps++; } else recent.Clear(); last = s; recent.Enqueue(s); while (recent.Count > 1 && s - recent.Peek() > 0.5) recent.Dequeue(); if (recent.Count > 30 && s - recent.Peek() > 0.3) Peak = Math.Max(Peak, Now); }
        public double Now { get { if (recent.Count < 5) return 0; var first = recent.Peek(); return last > first ? (recent.Count - 1) / (last - first) : 0; } }
        public double Average { get { return moving > 0.2 ? steps / moving : 0; } }
        static readonly int[] Usual = { 125, 250, 500, 1000, 2000, 4000, 8000 };
        /// <summary>The number on the box that this is closest to.</summary>
        public static int Nearest(double hz) { if (hz < 60) return 0; int best = Usual[0]; foreach (var u in Usual) if (Math.Abs(Math.Log(u / hz)) < Math.Abs(Math.Log(best / hz))) best = u; return best; }
    }

    public static class RateTest
    {
        [StructLayout(LayoutKind.Sequential)] struct Want { public ushort Page, Usage; public int Flags; public IntPtr Window; }
        [StructLayout(LayoutKind.Sequential)] struct Head { public int Type, Size; public IntPtr Device, Extra; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(Want[] w, int n, int size);
        [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h, int what, out Head d, ref int size, int head);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetRawInputDeviceInfo(IntPtr d, int what, StringBuilder b, ref int size);

        class Ear : NativeWindow { public Action<IntPtr> Moved; protected override void WndProc(ref Message m) { if (m.Msg == 0xff) { var h = new Head(); int n = Marshal.SizeOf(typeof(Head)); if (GetRawInputData(m.LParam, 0x10000005, out h, ref n, n) > 0 && h.Type == 0) Moved(h.Device); } base.WndProc(ref m); } }

        static readonly object gate = new object(); static ApplicationContext running;
        public static void Stop() { lock (gate) if (running != null) { var r = running; running = null; try { r.ExitThread(); } catch { } } }

        public static void Start(Action<Map> post, int seconds = 30)
        {
            Stop(); var up = new ManualResetEvent(false); Exception bad = null;
            var t = new Thread(() =>
            {
                var meters = new Dictionary<IntPtr, RateMeter>(); var clock = Stopwatch.StartNew(); IntPtr latest = IntPtr.Zero; var ear = new Ear { Moved = d => { RateMeter m; if (!meters.TryGetValue(d, out m)) meters[d] = m = new RateMeter(); m.Add(clock.Elapsed.TotalSeconds); latest = d; } }; var here = new ApplicationContext();
                try
                {
                    ear.CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
                    if (!RegisterRawInputDevices(new[] { new Want { Page = 1, Usage = 2, Flags = 0x100, Window = ear.Handle } }, 1, Marshal.SizeOf(typeof(Want)))) throw new Oh("Windows wouldn't let DiceBoot count the mouse's reports.");
                    using (var tick = new System.Windows.Forms.Timer { Interval = 200 })
                    {
                        tick.Tick += (s, e) => { bool over = clock.Elapsed.TotalSeconds > seconds || !ReferenceEquals(running, here); RateMeter m; if (meters.TryGetValue(latest, out m)) post(Say(m, latest, over)); else if (over) post(new Map { { "event", "rate" }, { "done", true } }); if (over) here.ExitThread(); };
                        lock (gate) running = here; up.Set(); tick.Start(); Application.Run(here);
                    }
                }
                catch (Exception e) { bad = e; }
                finally { RegisterRawInputDevices(new[] { new Want { Page = 1, Usage = 2, Flags = 1 } }, 1, Marshal.SizeOf(typeof(Want))); if (ear.Handle != IntPtr.Zero) ear.DestroyHandle(); lock (gate) if (ReferenceEquals(running, here)) running = null; up.Set(); }
            }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); up.WaitOne(3000); if (bad != null) throw bad;
        }
        static Map Say(RateMeter m, IntPtr d, bool over) { return new Map { { "event", "rate" }, { "device", IdOf(d) }, { "now", Math.Round(m.Now) }, { "average", Math.Round(m.Average) }, { "peak", Math.Round(m.Peak) }, { "count", m.Count }, { "nearest", RateMeter.Nearest(m.Peak) }, { "done", over } }; }
        static string IdOf(IntPtr d) { int n = 0; GetRawInputDeviceInfo(d, 0x20000007, null, ref n); if (n <= 0 || n > 2000) return ""; var b = new StringBuilder(n + 1); GetRawInputDeviceInfo(d, 0x20000007, b, ref n); return IdIn(b.ToString()); }
        /// <summary>vid:pid out of a device's address, on USB or Bluetooth.</summary>
        public static string IdIn(string path) { var m = Regex.Match(path, @"vid[_&](?:[0-9a-f]{2,4}(?=[0-9a-f]{4}))?([0-9a-f]{4}).{1,2}pid[_&]([0-9a-f]{4})", RegexOptions.IgnoreCase); return m.Success ? (m.Groups[1].Value + ":" + m.Groups[2].Value).ToLowerInvariant() : ""; }
    }
}
