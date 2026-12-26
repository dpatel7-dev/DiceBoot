// Logitech mice and keyboards, in their own language (HID++ 2.0), the way Solaar and libratbag worked it out.
//
// Only three things are ever changed: the speed (DPI), how often it reports, and who's in charge of those two, the mouse's
// own memory or the computer. Nothing is written into that memory: switch the mouse off and on, and it's how it was.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace DiceBoot
{
    public class LogiFacts { public string Name = ""; public int Type = -1, Battery = -1, Dpi, Rate; public bool Charging, Onboard, CanOnboard, Asleep; public List<int> Dpis = new List<int>(), Rates = new List<int>(); }

    public class Logitech : IDisposable
    {
        const int Me = 0x0b, Wait = 700;
        readonly ILine line; readonly byte device; readonly Dictionary<int, int> known = new Dictionary<int, int>();
        public Logitech(ILine line, int device) { this.line = line; this.device = (byte)device; }
        public void Dispose() { line.Dispose(); }

        /// <summary>It's switched off, asleep or not paired.</summary>
        public class Away : Oh { public Away() : base("It's asleep or switched off. Move it, then try again.") { } }

        /// <summary>Ask for one thing and wait for that answer, letting anything else go by. Null when it doesn't know how.</summary>
        byte[] Call(int index, int what, params byte[] with)
        {
            bool small = line.Short && with.Length <= 3; var m = new byte[small ? 7 : 20]; m[0] = (byte)(small ? 0x10 : 0x11); m[1] = device; m[2] = (byte)index; m[3] = (byte)(what << 4 | Me); with.CopyTo(m, 4); line.Say(m);
            var t = Stopwatch.StartNew();
            while (t.ElapsedMilliseconds < Wait)
            {
                var r = line.Hear((int)(Wait - t.ElapsedMilliseconds)); if (r == null) break; if (r.Length < 7 || (r[0] != 0x10 && r[0] != 0x11) || r[1] != device) continue;
                if (r[2] == 0x8f && r[3] == m[2] && r[4] == m[3]) throw new Away(); if (r[2] == 0xff && r[3] == m[2] && r[4] == m[3]) return null;
                if (r[2] == m[2] && r[3] == m[3]) { var a = new byte[16]; Array.Copy(r, 4, a, 0, Math.Min(16, r.Length - 4)); return a; }
            }
            throw new Away();
        }
        /// <summary>Where it keeps a feature, or 0 when it doesn't have it.</summary>
        int Find(int feature) { int i; if (known.TryGetValue(feature, out i)) return i; var a = Call(0, 0, (byte)(feature >> 8), (byte)feature); return known[feature] = a == null ? 0 : a[0]; }
        byte[] Ask(int feature, int what, params byte[] with) { int i = Find(feature); return i == 0 ? null : Call(i, what, with); }

        public LogiFacts Look(bool all)
        {
            var f = new LogiFacts();
            try
            {
                var n = Ask(0x0005, 0); if (n != null) { var b = new StringBuilder(); while (b.Length < n[0]) { var p = Ask(0x0005, 1, (byte)b.Length); if (p == null || p[0] == 0) break; for (int i = 0; i < 16 && b.Length < n[0] && p[i] != 0; i++) b.Append((char)p[i]); } f.Name = b.ToString().Trim(); var k = Ask(0x0005, 2); if (k != null) f.Type = k[0]; }
                Power(f); if (!all) return f;
                f.Dpis = Speeds(); var d = Ask(0x2201, 2, 0); if (d != null) { f.Dpi = d[1] << 8 | d[2]; if (f.Dpi == 0) f.Dpi = d[3] << 8 | d[4]; }
                var l = Ask(0x8060, 0); if (l != null) { for (int i = 0; i < 8; i++) if ((l[0] >> i & 1) == 1) f.Rates.Add(1000 / (i + 1)); var now = Ask(0x8060, 1); if (now != null && now[0] > 0) f.Rate = 1000 / now[0]; }
                var o = Ask(0x8100, 2); if (o != null) { f.CanOnboard = true; f.Onboard = o[0] == 1; }
            }
            catch (Away) { f.Asleep = true; }
            return f;
        }

        void Power(LogiFacts f)
        {
            var a = Ask(0x1004, 1); if (a != null) { f.Battery = a[0] > 0 ? a[0] : a[1] >= 8 ? 90 : a[1] >= 4 ? 50 : a[1] >= 2 ? 20 : 5; f.Charging = a[2] >= 1 && a[2] <= 4; return; }
            a = Ask(0x1000, 0); if (a != null) { if (a[0] > 0) f.Battery = a[0]; f.Charging = a[2] >= 1 && a[2] <= 4; return; }
            a = Ask(0x1001, 0); if (a != null) { f.Battery = Volts(a[0] << 8 | a[1]); f.Charging = (a[2] & 0x80) != 0; }
        }
        static readonly int[,] Curve = { { 4186, 100 }, { 4067, 90 }, { 3989, 80 }, { 3922, 70 }, { 3859, 60 }, { 3811, 50 }, { 3778, 40 }, { 3751, 30 }, { 3717, 20 }, { 3671, 10 }, { 3646, 5 }, { 3579, 2 }, { 3500, 0 } };
        /// <summary>How full a rechargeable one is, from its voltage.</summary>
        public static int Volts(int mv) { if (mv >= Curve[0, 0]) return 100; for (int i = 1; i < Curve.GetLength(0); i++) if (mv >= Curve[i, 0]) return (int)Math.Round(Curve[i, 1] + (double)(Curve[i - 1, 1] - Curve[i, 1]) * (mv - Curve[i, 0]) / (Curve[i - 1, 0] - Curve[i, 0])); return 0; }

        /// <summary>Every speed the sensor can do. A number that starts with three ones means "in steps of this, up to the next".</summary>
        List<int> Speeds()
        {
            var r = new List<int>(); var raw = new List<int>();
            for (int page = 0; page < 8; page++) { var a = Ask(0x2201, 1, 0, 0, (byte)page); if (a == null) break; bool end = false; for (int i = 1; i + 1 < 16; i += 2) { int v = a[i] << 8 | a[i + 1]; if (v == 0) { end = true; break; } raw.Add(v); } if (end) break; }
            for (int i = 0; i < raw.Count && r.Count < 2000; i++)
            {
                if (raw[i] >> 13 != 7) { r.Add(raw[i]); continue; } int step = raw[i] & 0x1fff; if (step == 0 || r.Count == 0 || i + 1 >= raw.Count) break;
                for (int v = r[r.Count - 1] + step; v <= raw[i + 1] && r.Count < 2000; v += step) r.Add(v); i++;
            }
            return r;
        }

        /// <summary>The computer is in charge, or the mouse's own memory.</summary>
        public void TakeCharge(bool computer) { var o = Ask(0x8100, 2); if (o == null) return; int want = computer ? 2 : 1; if (o[0] != want) Ask(0x8100, 1, (byte)want); }
        public int SetDpi(int dpi)
        {
            var can = Speeds(); if (can.Count == 0) throw new Oh("This one's speed can't be changed from here."); int best = can[0]; foreach (var v in can) if (Math.Abs(v - dpi) < Math.Abs(best - dpi)) best = v;
            TakeCharge(true); if (Ask(0x2201, 3, 0, (byte)(best >> 8), (byte)best) == null) throw new Oh("It didn't take the new speed."); var d = Ask(0x2201, 2, 0); int now = d == null ? 0 : d[1] << 8 | d[2]; if (now != best) throw new Oh("It didn't keep the new speed. Is G HUB open? It may be changing it back."); return now;
        }
        public int SetRate(int hz)
        {
            var l = Ask(0x8060, 0); if (l == null) throw new Oh("This one's report rate can't be changed from here."); int ms = hz <= 0 ? 0 : (int)Math.Round(1000.0 / hz); if (ms < 1 || ms > 8 || (l[0] >> (ms - 1) & 1) == 0) throw new Oh("It can't report that often.");
            TakeCharge(true); if (Ask(0x8060, 2, (byte)ms) == null) throw new Oh("It didn't take the new report rate."); var n = Ask(0x8060, 1); if (n == null || n[0] != ms) throw new Oh("It didn't keep the new report rate. Is G HUB open? It may be changing it back."); return 1000 / ms;
        }
    }
}
