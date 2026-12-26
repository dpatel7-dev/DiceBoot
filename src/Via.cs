// Keyboards that speak VIA, an open language that many makers use (Montech's MKey PRO, Keychron and more).
// DiceBoot only touches the lights. Changing what keys do is VIA's own job: https://usevia.app

using System;
using System.Diagnostics;

namespace DiceBoot
{
    public class Via : IDisposable
    {
        public const int Page = 0xff60, Usage = 0x61; const int SetIt = 7, GetIt = 8, SaveIt = 9;
        readonly ILine line; public int Version { get; private set; } public int Channel { get; private set; }
        public Via(ILine line) { this.line = line; }
        public void Dispose() { line.Dispose(); }

        byte[] Call(params byte[] m)
        {
            var r = new byte[33]; m.CopyTo(r, 1); line.Say(r); var t = Stopwatch.StartNew();
            while (t.ElapsedMilliseconds < 800) { var a = line.Hear((int)(800 - t.ElapsedMilliseconds)); if (a == null) break; if (a.Length < 5) continue; if (a[1] == 0xff) return null; bool mine = a[1] == m[0]; for (int i = 1; mine && i < Math.Min(3, m.Length); i++) if (a[1 + i] != m[i]) mine = false; if (mine) return a; }
            throw new Oh("The keyboard didn't answer. Unplug it, plug it back in, and try again.");
        }

        /// <summary>Which lights it has, and how they are now. Null when it has none that can be set from here.</summary>
        public Map Look()
        {
            var v = Call(1); Version = v == null ? 0 : v[2] << 8 | v[3]; if (Version < 11) return null; // older ones say it differently
            foreach (var c in new byte[] { 3, 2, 5, 1 }) // colour for each key, a colour strip, white for each key, plain white
            {
                var b = Call(GetIt, c, 1); if (b == null) continue; Channel = c; var r = new Map { { "bright", (int)b[4] }, { "colour", c == 3 || c == 2 } }; var e = Call(GetIt, c, 2); r["effect"] = e == null ? 0 : (int)e[4];
                if (c != 1) { var s = Call(GetIt, c, 3); r["speed"] = s == null ? 0 : (int)s[4]; } if (c == 3 || c == 2) { var h = Call(GetIt, c, 4); r["hue"] = h == null ? 0 : (int)h[4]; r["sat"] = h == null ? 0 : (int)h[5]; } return r;
            }
            return null;
        }
        /// <summary>Change one thing about the lights, and have the keyboard remember it.</summary>
        public Map Put(string what, int a, int b)
        {
            var now = Look(); if (now == null) throw new Oh("This keyboard's lights can't be changed from here."); int id = what == "bright" ? 1 : what == "effect" ? 2 : what == "speed" ? 3 : what == "colour" ? 4 : 0;
            if (id == 0 || !now.ContainsKey(what == "colour" ? "hue" : what)) throw new Oh("This keyboard's lights can't do that."); byte x = (byte)Math.Max(0, Math.Min(255, a)), y = (byte)Math.Max(0, Math.Min(255, b)); var c = (byte)Channel;
            if ((id == 4 ? Call(SetIt, c, 4, x, y) : Call(SetIt, c, (byte)id, x)) == null) throw new Oh("The keyboard didn't take that."); Call(SaveIt, c); return Look();
        }
    }
}
