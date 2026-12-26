// Oops: everything DiceBoot changes goes on one list, and whatever can be put back has an Undo.
// (The same idea as Oops in DiceOS.)

using System;
using System.Collections.Generic;
using System.IO;

namespace DiceBoot
{
    public static class Oops
    {
        static readonly object gate = new object();
        static string FileName { get { return Path.Combine(Paths.Home, "oops.json"); } }
        const int Keep = 200;

        static List<Map> Load() { try { var t = Paths.ReadText(FileName); return t.Length > 0 ? Json.ReadList(t) : new List<Map>(); } catch { return new List<Map>(); } }
        static void Save(List<Map> l) { while (l.Count > Keep) l.RemoveAt(l.Count - 1); Paths.WriteText(FileName, Json.Write(l)); }

        /// <summary>Remember a change. kind and data say how to put it back; no kind means it can't be.</summary>
        public static string Add(string title, string note, string kind = null, Map data = null)
        {
            lock (gate)
            {
                var id = Guid.NewGuid().ToString("N").Substring(0, 12); var l = Load();
                l.Insert(0, new Map { { "id", id }, { "at", Now() }, { "title", title }, { "note", note }, { "kind", kind }, { "data", data }, { "undone", false } });
                Save(l); return id;
            }
        }

        public static List<Map> List()
        {
            var r = new List<Map>();
            lock (gate) foreach (var m in Load()) r.Add(new Map { { "id", m.Str("id") }, { "at", m.Num("at", 0) }, { "title", m.Str("title") }, { "note", m.Str("note") }, { "can", m.Str("kind") != "" && !m.Yes("undone") }, { "undone", m.Yes("undone") } });
            return r;
        }

        public static Map Undo(string id)
        {
            Map it = null; lock (gate) foreach (var m in Load()) if (m.Str("id") == id) it = m;
            if (it == null) throw new Oh("That isn't on the list any more.");
            if (it.Yes("undone")) throw new Oh("That one is already undone.");
            var d = it.Sub("data"); string said;
            switch (it.Str("kind"))
            {
                case "startup": said = Startup.Set(d.Str("id"), d.Yes("on"), false); break;
                case "proxy": Net.SetProxy(true); said = "The proxy is back on."; break;
                case "sound": Sound.Put((float)d.Num("volume", 0.5), d.Yes("muted")); said = "The sound is back how it was."; break;
                case "speaker": Sound.Use(d.Str("id")); said = "The sound goes where it went before."; break;
                case "input": Inputs.Set(d.Str("key"), (int)d.Num("was", 0), false); said = "Back how it was."; break;
                case "usbsleep": Fixes.UsbSleep((int)d.Num("ac", 1), (int)d.Num("dc", 1)); said = "Windows may switch off quiet USB things again."; break;
                case "rename": said = Files.UndoRename(d.Items("pairs")); break;
                case "pictures": said = Files.UndoCopies(d.Items("files")); break;
                default: throw new Oh("That one can't be undone.");
            }
            lock (gate) { var l = Load(); foreach (var m in l) if (m.Str("id") == id) m["undone"] = true; Save(l); }
            return new Map { { "said", said } };
        }

        public static void Clear() { lock (gate) Save(new List<Map>()); }
        static double Now() { return Math.Floor((DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds); }
    }
}
