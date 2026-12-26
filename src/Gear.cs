// My gear: what's plugged in, whose it is, the maker's own software for it, and what DiceBoot can manage by itself.
//
// Software only ever comes from the list below: by its name in winget, Microsoft's catalogue, which checks every download
// against the one it knows; or, for makers that aren't in there, from their own website, which DiceBoot just opens.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace DiceBoot
{
    public class GearApp { public string Id, Name, Winget, Page, Installed; }
    public class GearMaker { public string Id, Name, Words, App, When; public int[] Vids = new int[0]; }

    public static class Gear
    {
        // Winget: its name there. Page: the maker's website. Installed: what it calls itself in Windows' list of apps.
        public static readonly GearApp[] Apps =
        {
            new GearApp { Id = "ghub", Name = "Logitech G HUB", Winget = "Logitech.GHUB", Page = "https://www.logitechg.com/innovation/g-hub.html", Installed = "^Logitech G HUB" },
            new GearApp { Id = "options", Name = "Logi Options+", Winget = "Logitech.OptionsPlus", Page = "https://www.logitech.com/software/logi-options-plus.html", Installed = @"^Logi(tech)? Options\+" },
            new GearApp { Id = "montech", Name = "Montech's keyboard software", Page = "https://www.montechpc.com/mkey", Installed = "^(Montech|M-?Key)" },
            new GearApp { Id = "montech-tkl", Name = "Montech's MKey TKL software", Page = "https://www.montechpc.com/mkey-tkl", Installed = "^(Montech|M-?Key)" },
            new GearApp { Id = "via", Name = "VIA", Page = "https://usevia.app", Installed = "^VIA( |$)" },
            new GearApp { Id = "razer", Name = "Razer Synapse", Winget = "RazerInc.RazerInstaller.Synapse4", Page = "https://www.razer.com/synapse-4", Installed = "^Razer (Synapse|AppEngine)" },
            new GearApp { Id = "icue", Name = "Corsair iCUE", Winget = "Corsair.iCUE.5", Page = "https://www.corsair.com/icue", Installed = "iCUE" },
            new GearApp { Id = "steelseries", Name = "SteelSeries GG", Winget = "SteelSeries.GG", Page = "https://steelseries.com/gg", Installed = "^SteelSeries GG" },
            new GearApp { Id = "hyperx", Name = "HyperX NGENUITY", Page = "https://hyperx.com/pages/ngenuity", Installed = "NGENUITY" },
            new GearApp { Id = "swarm", Name = "ROCCAT Swarm", Winget = "TurtleBeach.ROCCATSwarm", Page = "https://www.turtlebeach.com", Installed = "^ROCCAT Swarm" },
            new GearApp { Id = "armoury", Name = "ASUS Armoury Crate", Winget = "Asus.ArmouryCrate", Page = "https://www.asus.com/supportonly/armoury%20crate/helpdesk_download/", Installed = "Armoury ?Crate" },
            new GearApp { Id = "streamdeck", Name = "Elgato Stream Deck", Winget = "Elgato.StreamDeck", Page = "https://www.elgato.com/downloads", Installed = "Stream Deck" },
            new GearApp { Id = "wavelink", Name = "Elgato Wave Link", Winget = "Elgato.WaveLink", Page = "https://www.elgato.com/downloads", Installed = "Wave Link" },
            new GearApp { Id = "camerahub", Name = "Elgato Camera Hub", Winget = "Elgato.CameraHub", Page = "https://www.elgato.com/downloads", Installed = "Camera Hub" },
            new GearApp { Id = "jabra", Name = "Jabra Direct", Winget = "Jabra.Direct", Page = "https://www.jabra.com/software-and-services/jabra-direct", Installed = "^Jabra Direct" },
            new GearApp { Id = "poly", Name = "Poly Studio", Winget = "Poly.PolyStudio", Page = "https://www.hp.com/poly", Installed = "^Poly (Studio|Lens)" },
            new GearApp { Id = "creative", Name = "Creative App", Winget = "CreativeTechnology.CreativeApp", Page = "https://support.creative.com", Installed = "^Creative App" },
            new GearApp { Id = "bose", Name = "Bose Updater", Winget = "Bose.Updater", Page = "https://btu.bose.com", Installed = "^Bose Updater" },
        };
        // the first that fits wins. When: only things with these words in their name.
        public static readonly GearMaker[] Makers =
        {
            new GearMaker { Id = "montech", Name = "Montech", Words = "montech.*tkl|m-?key ?tkl", App = "montech-tkl" },
            new GearMaker { Id = "montech", Name = "Montech", Words = "montech|\\bm-?key\\b", App = "montech" },
            new GearMaker { Id = "logitech", Name = "Logitech", Vids = new[] { 0x046d }, Words = @"logitech|\blogi\b", When = @"\bG ?\d{3}|\bG ?PRO|PRO X|lightspeed|gaming|G-?series|powerplay|astro|yeti", App = "ghub" },
            new GearMaker { Id = "logitech", Name = "Logitech", Vids = new[] { 0x046d }, Words = @"logitech|\blogi\b", App = "options" },
            new GearMaker { Id = "razer", Name = "Razer", Vids = new[] { 0x1532 }, Words = "razer", App = "razer" }, new GearMaker { Id = "corsair", Name = "Corsair", Vids = new[] { 0x1b1c }, Words = "corsair", App = "icue" },
            new GearMaker { Id = "steelseries", Name = "SteelSeries", Vids = new[] { 0x1038 }, Words = "steelseries|arctis", App = "steelseries" }, new GearMaker { Id = "hyperx", Name = "HyperX", Vids = new[] { 0x0951 }, Words = "hyperx", App = "hyperx" },
            new GearMaker { Id = "roccat", Name = "ROCCAT", Vids = new[] { 0x1e7d }, Words = "roccat", App = "swarm" }, new GearMaker { Id = "asus", Name = "ASUS", Vids = new[] { 0x0b05 }, Words = @"\brog\b|\basus", App = "armoury" },
            new GearMaker { Id = "elgato", Name = "Elgato", Vids = new[] { 0x0fd9 }, When = "wave", App = "wavelink" }, new GearMaker { Id = "elgato", Name = "Elgato", Vids = new[] { 0x0fd9 }, When = "cam", App = "camerahub" }, new GearMaker { Id = "elgato", Name = "Elgato", Vids = new[] { 0x0fd9 }, Words = "elgato|stream deck", App = "streamdeck" },
            new GearMaker { Id = "jabra", Name = "Jabra", Vids = new[] { 0x0b0e }, Words = "jabra", App = "jabra" }, new GearMaker { Id = "poly", Name = "Poly", Vids = new[] { 0x047f }, Words = @"plantronics|\bpoly\b", App = "poly" },
            new GearMaker { Id = "creative", Name = "Creative", Vids = new[] { 0x041e }, Words = "sound blaster|^creative", App = "creative" }, new GearMaker { Id = "bose", Name = "Bose", Vids = new[] { 0x05a7 }, Words = @"\bbose\b", App = "bose" },
            new GearMaker { Id = "keychron", Name = "Keychron", Vids = new[] { 0x3434 }, Words = "keychron|lemokey", App = "via" },
            new GearMaker { Id = "microsoft", Name = "Microsoft", Vids = new[] { 0x045e } }, new GearMaker { Id = "sony", Name = "Sony", Vids = new[] { 0x054c } }, new GearMaker { Id = "nintendo", Name = "Nintendo", Vids = new[] { 0x057e } },
        };
        public static GearApp App(string id) { foreach (var a in Apps) if (a.Id == id) return a; return null; }

        /// <summary>Whose is it? By name first (several makers share one vendor number), then by number. chosen: what the person said.</summary>
        public static GearMaker MakerOf(int vid, int pid, string name, string chosen = "")
        {
            Func<GearMaker, bool> fits = m => m.When == null || Regex.IsMatch(name, m.When, RegexOptions.IgnoreCase);
            if (chosen != "") { GearMaker plain = null; foreach (var m in Makers) if (m.Id == chosen) { if (m.When != null ? fits(m) : m.Words != null && Regex.IsMatch(name, m.Words, RegexOptions.IgnoreCase)) return m; if (m.When == null) plain = m; } return plain; }
            if (vid == 0x362d && (pid == 0x1700 || pid == 0xd101)) return Makers[1]; // the MKey PRO
            foreach (var m in Makers) if (m.Words != null && Regex.IsMatch(name, m.Words, RegexOptions.IgnoreCase) && m.Vids.Length == 0) return m;
            foreach (var m in Makers) if (Array.IndexOf(m.Vids, vid) >= 0 && fits(m)) return m;
            foreach (var m in Makers) if (m.Words != null && Regex.IsMatch(name, m.Words, RegexOptions.IgnoreCase) && fits(m)) return m; return null;
        }

        class Thing { public string Id, Name, Kind, Conn = "USB"; public int Vid, Pid, Index; public HidPath Main, Small, Via; public LogiFacts Logi; public string Chosen = ""; public SoundEnd Sound; }

        static readonly object gate = new object(); static List<Thing> seen = new List<Thing>();
        static bool Receiver(int pid) { return pid == 0xc548 || (pid >= 0xc517 && pid <= 0xc54d && pid != 0xc549 && pid != 0xc54a); }
        static bool Lightspeed(int pid) { return pid == 0xc539 || pid == 0xc53a || pid == 0xc53d || pid == 0xc53f || pid == 0xc541 || pid == 0xc545 || pid == 0xc547 || pid == 0xc54d; }

        /// <summary>What a device is, from the ways in to it. The first that says so is the one it was made for: gaming mice are keyboards too, for their extra buttons.</summary>
        public static string KindOf(IList<HidPath> ways, string name)
        {
            foreach (var w in ways) if (w.Page == 0x0d && w.Usage == 5) return ""; // a laptop's own touchpad
            if (Regex.IsMatch(name, "keyboard|m-?key", RegexOptions.IgnoreCase)) return "keyboard"; if (Regex.IsMatch(name, @"\bmouse\b", RegexOptions.IgnoreCase)) return "mouse";
            foreach (var w in ways) if (w.Page == Via.Page && w.Usage == Via.Usage) return "keyboard";
            foreach (var w in ways) if (w.Page == 1) { if (w.Usage == 2) return "mouse"; if (w.Usage == 6) return "keyboard"; if (w.Usage == 4 || w.Usage == 5) return "controller"; }
            return "";
        }

        static List<Thing> Find()
        {
            var r = new List<Thing>(); var by = new Dictionary<string, List<HidPath>>(); var order = new List<string>(); var chosen = Settings.All().Sub("makers");
            foreach (var h in Hid.All()) { if (h.Vid == 0 || h.Path.IndexOf("converteddevice", StringComparison.OrdinalIgnoreCase) >= 0) continue; var k = h.Vid.ToString("x4") + ":" + h.Pid.ToString("x4"); if (!by.ContainsKey(k)) { by[k] = new List<HidPath>(); order.Add(k); } by[k].Add(h); }
            var ends = Sound.All(); var cards = Wmi.Cim("SELECT Name, DeviceID FROM Win32_SoundDevice", "Name", "DeviceID"); var talking = new HashSet<string>();
            foreach (var e in ends)
            {
                int vid = 0, pid = 0; foreach (var c in cards) if (c.Str("Name") != "" && e.Name.IndexOf(c.Str("Name"), StringComparison.OrdinalIgnoreCase) >= 0) { var id = RateTest.IdIn(c.Str("DeviceID")); if (id != "") { vid = Convert.ToInt32(id.Substring(0, 4), 16); pid = Convert.ToInt32(id.Substring(5), 16); talking.Add(id); } }
                r.Add(new Thing { Id = "sound:" + e.Id, Name = e.Name, Kind = e.Mic ? "mic" : "speaker", Vid = vid, Pid = pid, Sound = e, Conn = vid != 0 ? "USB" : "", Chosen = chosen.Str("sound:" + e.Id) });
            }
            foreach (var k in order)
            {
                var w = by[k]; string name = "", maker = ""; HidPath main = null, small = null, via = null; foreach (var h in w) { if (name == "" && h.Product != "") name = h.Product; if (maker == "" && h.Maker != "") maker = h.Maker; if (h.Page == Via.Page && h.Usage == Via.Usage) via = h; if (h.Vid == 0x046d && h.Page >= 0xff00) { if (h.Out == 20 && (h.Usage == 2 || h.Usage == 0x202)) main = h; if (h.Out == 7 && h.Usage == 1) small = h; } }
                var t = new Thing { Id = k, Vid = w[0].Vid, Pid = w[0].Pid, Main = main, Small = small, Via = via, Conn = w[0].Path.IndexOf("{00001812", StringComparison.OrdinalIgnoreCase) >= 0 || w[0].Path.IndexOf("_vid&", StringComparison.OrdinalIgnoreCase) >= 0 ? "Bluetooth" : "USB", Chosen = chosen.Str(k) };
                if (main != null && Receiver(t.Pid)) { bool light = Lightspeed(t.Pid); int found = 0; for (int i = 1; i <= (light ? 1 : 6); i++) { var f = Read(t, i, false); if (f == null || (f.Asleep && f.Name == "" && !light)) continue; found++; r.Add(new Thing { Id = k + "/" + i, Vid = t.Vid, Pid = t.Pid, Main = main, Small = small, Index = i, Logi = f, Conn = "Wireless", Chosen = t.Chosen, Kind = f.Type == 0 || f.Type == 2 ? "keyboard" : f.Type == -1 && KindOf(w, "") != "" ? KindOf(w, "") : f.Type == 8 ? "speaker" : "mouse", Name = f.Name != "" ? f.Name : light ? "Logitech Lightspeed device" : "Logitech device" }); } if (found > 0 || !light) continue; }
                t.Kind = KindOf(w, name); if (main != null) { t.Index = 0xff; t.Logi = Read(t, 0xff, false); if (t.Logi != null && t.Logi.Name != "") name = t.Logi.Name; }
                var who = MakerOf(t.Vid, t.Pid, name, t.Chosen); if (t.Kind == "") { if (who == null || who.App == null || talking.Contains(k) || Receiver(t.Pid) || name == "" || w[0].Path.IndexOf("&col", StringComparison.OrdinalIgnoreCase) >= 0 && w[0].Page == 0x0d) continue; t.Kind = "other"; }
                if (t.Pid == 0xd101 && t.Vid == 0x362d) t.Conn = "Wireless"; if (maker != "" && name.IndexOf(maker, StringComparison.OrdinalIgnoreCase) < 0 && maker.Length < 24 && (who == null || who.Name.ToLowerInvariant() == maker.ToLowerInvariant())) name = (maker + " " + name).Trim();
                t.Name = name != "" ? name : (who != null ? who.Name + " " : "") + (t.Kind == "other" ? "device" : t.Kind); r.Add(t);
            }
            foreach (var c in Wmi.Cim("SELECT Name, DeviceID FROM Win32_PnPEntity WHERE PNPClass = 'Camera' AND Present = TRUE", "Name", "DeviceID")) { var id = RateTest.IdIn(c.Str("DeviceID")); r.Add(new Thing { Id = "camera:" + c.Str("DeviceID"), Name = c.Str("Name"), Kind = "camera", Vid = id == "" ? 0 : Convert.ToInt32(id.Substring(0, 4), 16), Pid = id == "" ? 0 : Convert.ToInt32(id.Substring(5), 16), Conn = id == "" ? "" : "USB" }); }
            return r;
        }

        /// <summary>A Logitech device's own answers. A line that won't open is no answer, not a stop.</summary>
        static LogiFacts Read(Thing t, int index, bool all) { try { using (var l = new Logitech(Hid.Open(t.Main, t.Small), index)) return l.Look(all); } catch { return null; } }
        static T With<T>(Thing t, Func<Logitech, T> f) { using (var l = new Logitech(Hid.Open(t.Main, t.Small), t.Index)) return f(l); }

        public static List<Map> List() { lock (gate) { seen = Find(); return seen.ConvertAll(t => Tell(t, false)); } }
        static Thing Get(string id) { foreach (var t in seen) if (t.Id == id) return t; seen = Find(); foreach (var t in seen) if (t.Id == id) return t; throw new Oh("That isn't plugged in any more."); }
        public static Map One(string id) { lock (gate) return Tell(Get(id), true); }

        static Map Tell(Thing t, bool all)
        {
            var who = MakerOf(t.Vid, t.Pid, t.Name, t.Chosen); var app = who == null ? null : App(who.App); if (t.Via != null && (app == null || app.Id.StartsWith("montech"))) app = App("via");
            if (who != null && who.Id == "logitech" && Lightspeed(t.Pid)) app = App("ghub");
            var m = new Map { { "id", t.Id }, { "name", t.Name }, { "kind", t.Kind }, { "conn", t.Conn }, { "maker", who == null ? "" : who.Name }, { "chosen", t.Chosen }, { "hid", t.Id.Split('/')[0] } };
            if (app != null) { var have = Installed(app); m["app"] = new Map { { "id", app.Id }, { "name", app.Name }, { "have", have }, { "can", app.Winget != null }, { "web", app.Id == "via" } }; }
            if (all && t.Main != null) { t.Logi = Read(t, t.Index, true) ?? t.Logi; }
            if (t.Logi != null) { var f = t.Logi; m["battery"] = f.Battery; m["charging"] = f.Charging; m["asleep"] = f.Asleep; if (all) { m["dpi"] = f.Dpi; m["dpis"] = f.Dpis.Count > 0 ? new Map { { "min", f.Dpis[0] }, { "max", f.Dpis[f.Dpis.Count - 1] }, { "step", f.Dpis.Count > 1 ? f.Dpis[1] - f.Dpis[0] : 50 } } : null; m["rate"] = f.Rate; m["rates"] = f.Rates; m["mine"] = f.CanOnboard && !f.Onboard; m["onboard"] = f.CanOnboard; m["ghub"] = Running("lghub"); } }
            if (all && t.Via != null) { try { using (var v = new Via(Hid.Open(t.Via))) m["lights"] = v.Look(); } catch (Oh e) { m["oh"] = e.Message; } }
            if (t.Sound != null) { var s = Sound.One(t.Sound.Id) ?? t.Sound; m["default"] = s.Default; m["volume"] = Math.Round(s.Volume * 100); m["muted"] = s.Muted; }
            return m;
        }
        static bool Running(string name) { var l = Process.GetProcessesByName(name); foreach (var p in l) p.Dispose(); return l.Length > 0; }

        /// <summary>Change one thing about one device.</summary>
        public static Map Set(string id, string what, int a, int b)
        {
            lock (gate)
            {
                var t = Get(id);
                if (what == "dpi" && t.Main != null) { a = With(t, l => l.SetDpi(a)); Keep(id, "dpi", a); }
                else if (what == "rate" && t.Main != null) { a = With(t, l => l.SetRate(a)); Keep(id, "rate", a); }
                else if (what == "onboard" && t.Main != null) { With(t, l => { l.TakeCharge(false); return true; }); var all = Settings.All().Sub("gear"); all.Remove(id); Settings.Set("gear", all); }
                else if ((what == "bright" || what == "effect" || what == "speed" || what == "colour") && t.Via != null) using (var v = new Via(Hid.Open(t.Via))) v.Put(what, a, b);
                else if (what == "volume" && t.Sound != null) Sound.Volume(t.Sound.Id, a / 100f, null);
                else if (what == "mute" && t.Sound != null) Sound.Volume(t.Sound.Id, -1, a == 1);
                else if (what == "default" && t.Sound != null) { var was = ""; foreach (var s in Sound.All()) if (s.Default && s.Mic == t.Sound.Mic) was = s.Id; Sound.Use(t.Sound.Id); if (was != "" && was != t.Sound.Id) Oops.Add((t.Sound.Mic ? "Made this the microphone: " : "Sent the sound to ") + t.Name, "It was something else before.", "speaker", new Map { { "id", was } }); }
                else throw new Oh("That can't be changed from here."); return Tell(t, true);
            }
        }
        static void Keep(string id, string k, int v) { var all = Settings.All().Sub("gear"); var m = all.Sub(id); m[k] = v; all[id] = m; Settings.Set("gear", all); }

        /// <summary>A mouse forgets when it's switched off, so DiceBoot sets it again each time it opens. Not while G HUB is open: that's G HUB's job then.</summary>
        public static void Again()
        {
            var all = Settings.All().Sub("gear"); if (all.Count == 0 || Running("lghub")) return;
            lock (gate) { seen = Find(); foreach (var t in seen) if (t.Main != null && all.ContainsKey(t.Id)) try { var m = all.Sub(t.Id); var f = Read(t, t.Index, true); if (f == null || f.Asleep || !f.Onboard) continue; if (m.ContainsKey("dpi")) With(t, l => l.SetDpi((int)m.Num("dpi", 800))); if (m.ContainsKey("rate")) With(t, l => l.SetRate((int)m.Num("rate", 1000))); } catch { } }
        }

        /// <summary>The person says whose it is, for the ones that don't say so themselves.</summary>
        public static Map Choose(string id, string maker) { lock (gate) { var t = Get(id); if (maker != "") { bool real = false; foreach (var m in Makers) if (m.Id == maker) real = true; if (!real) throw new Oh("DiceBoot doesn't know that maker."); } var key = id.Split('/')[0]; if (id.StartsWith("sound:")) key = id; var all = Settings.All().Sub("makers"); if (maker == "") all.Remove(key); else all[key] = maker; Settings.Set("makers", all); t.Chosen = maker; return Tell(t, true); } }
        public static List<Map> Names() { var r = new List<Map>(); var had = new HashSet<string>(); foreach (var m in Makers) if (m.App != null && had.Add(m.Id)) r.Add(new Map { { "id", m.Id }, { "name", m.Name } }); r.Sort((a, b) => string.Compare(a.Str("name"), b.Str("name"), StringComparison.Ordinal)); return r; }

        // ── the makers' software ──
        static readonly string[] Lists = { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
        public static bool Installed(GearApp a)
        {
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser }) foreach (var l in Lists) try { using (var k = hive.OpenSubKey(l)) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n)) if (s != null && Regex.IsMatch(Convert.ToString(s.GetValue("DisplayName")), a.Installed, RegexOptions.IgnoreCase)) return true; } catch { }
            return Shortcut(a) != null;
        }
        static string Shortcut(GearApp a)
        {
            foreach (var d in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs }) try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories)) { var n = Path.GetFileNameWithoutExtension(f); if (Regex.IsMatch(n, a.Installed, RegexOptions.IgnoreCase) && !Regex.IsMatch(n, "uninstall|remove", RegexOptions.IgnoreCase)) return f; } } catch { }
            return null;
        }
        static GearApp Need(string id) { var a = App(id); if (a == null) throw new Oh("DiceBoot doesn't know that app."); return a; }
        public static Map OpenApp(string id) { var a = Need(id); var s = Shortcut(a); if (s != null) { Shell.Open(s); return new Map { { "said", a.Name + " is opening." } }; } if (a.Id == "via") { Shell.Open(a.Page); return new Map { { "said", "VIA works in your browser. Use Edge or Chrome, and press Authorize." } }; } throw new Oh("DiceBoot can't find how to open it. Look for " + a.Name + " in Start."); }
        public static Map Website(string id) { var a = Need(id); Shell.Open(a.Page); return new Map { { "said", "Opened " + a.Name + "'s own page." } }; }

        static string Winget { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe"); } }
        static readonly HashSet<string> busy = new HashSet<string>();
        /// <summary>Get it (or its newest version) from Microsoft's catalogue. The installer itself may ask for an administrator.</summary>
        public static Map Install(string id, Action<string> say)
        {
            var a = Need(id); if (a.Winget == null) throw new Oh(a.Name + " only comes from its own website."); if (!File.Exists(Winget)) throw new Oh("This PC doesn't have winget, Microsoft's app installer. Get App Installer from the Microsoft Store, or use the website button.");
            lock (busy) if (!busy.Add(id)) throw new Oh("It's already being installed.");
            try
            {
                bool had = Installed(a); say(had ? "Looking for a newer version" : "Asking Microsoft's catalogue"); var last = "";
                var r = Shell.Run(Winget, (had ? "upgrade" : "install") + " --id " + a.Winget + " --exact --source winget --silent --accept-source-agreements --accept-package-agreements --disable-interactivity", 1500, t => { var w = Progress(t); if (w != null && w != last) { last = w; say(w); } }, System.Text.Encoding.UTF8);
                var end = Ended(r.Code, r.TimedOut, a.Name, had); if (end.Ok && !had) Oops.Add("Installed " + a.Name, "Remove it in Windows' Settings, Apps."); return new Map { { "ok", end.Ok }, { "said", end.Said }, { "web", !end.Ok } };
            }
            finally { lock (busy) busy.Remove(id); }
        }
        /// <summary>What winget is up to, in a few plain words (its own lines are full of drawing).</summary>
        public static string Progress(string line)
        {
            var p = Regex.Match(line, @"(\d{1,3})\s*%"); if (p.Success) return "Downloading, " + p.Groups[1].Value + "%"; var s = Regex.Match(line, @"([\d.,]+ [KMG]B)\s*/\s*([\d.,]+ [KMG]B)"); if (s.Success) return "Downloading, " + s.Groups[1].Value + " of " + s.Groups[2].Value;
            if (Regex.IsMatch(line, "^Downloading", RegexOptions.IgnoreCase)) return "Downloading"; if (Regex.IsMatch(line, "hash", RegexOptions.IgnoreCase)) return "Checking the download"; if (Regex.IsMatch(line, "(Starting package|install)", RegexOptions.IgnoreCase)) return "Installing. If Windows asks, press Yes"; return null;
        }
        public static Done Ended(int code, bool late, string name, bool had)
        {
            if (late) return new Done(false, "It's taking very long. It may still finish by itself: look for " + name + " in Start."); if (code == 0) return new Done(true, had ? name + " is up to date." : name + " is installed.");
            switch (unchecked((uint)code))
            {
                case 0x8a15002b: case 0x8a15010d: return new Done(true, "You have the newest " + name + "."); case 0x8a150061: return new Done(true, name + " was already installed.");
                case 0x8a150011: return new Done(false, "The download isn't the one Microsoft checked, so it wasn't installed. The maker has probably just changed it. Try again in a day or two, or get it from their website.");
                case 0x8a150014: return new Done(false, "It isn't in Microsoft's catalogue right now. Get it from the maker's website."); case 0x8a150008: return new Done(false, "The download didn't finish. Check the internet, and try again."); case 0x8a15010b: case 0x8a15010c: case 1602: case 1223: return new Done(false, "It was cancelled, so nothing was installed.");
            }
            return new Done(false, "It didn't install (" + (code < 0 ? "0x" + unchecked((uint)code).ToString("X8") : code.ToString()) + "). Try again, or get it from the maker's website.");
        }
    }

    // ── Windows' own settings for every mouse and keyboard ──
    public static class Inputs
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(int what, int a, ref int v, int save);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(int what, int a, IntPtr v, int save);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(int what, int a, int[] v, int save);
        [StructLayout(LayoutKind.Sequential)] struct Sticky { public int Size, Flags; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(int what, int a, ref Sticky v, int save);
        static int Read(int what) { int v = 0; SystemParametersInfo(what, 0, ref v, 0); return v; }
        static Sticky Keys() { var s = new Sticky(); s.Size = Marshal.SizeOf(s); SystemParametersInfo(0x3a, s.Size, ref s, 0); return s; }

        public static Map Look() { var m = new int[3]; SystemParametersInfo(3, 0, m, 0); return new Map { { "pointer", Read(0x70) }, { "accel", m[2] != 0 ? 1 : 0 }, { "scroll", Read(0x68) }, { "delay", Read(0x16) }, { "repeat", Read(0x0a) }, { "sticky", (Keys().Flags & 4) != 0 ? 1 : 0 } }; }
        static readonly Dictionary<string, string> Names = new Dictionary<string, string> { { "pointer", "pointer speed" }, { "accel", "pointer acceleration" }, { "scroll", "scrolling" }, { "delay", "wait before a key repeats" }, { "repeat", "key repeat speed" }, { "sticky", "Sticky Keys shortcut" } };
        public static Map Set(string k, int v, bool remember)
        {
            var now = Look(); if (!now.ContainsKey(k)) throw new Oh("DiceBoot doesn't have that setting."); int was = (int)now.Num(k, 0), top = k == "pointer" ? 20 : k == "scroll" ? 20 : k == "delay" ? 3 : k == "repeat" ? 31 : 1; v = Math.Max(k == "pointer" || k == "scroll" ? 1 : 0, Math.Min(top, v)); bool ok;
            switch (k)
            {
                case "pointer": ok = SystemParametersInfo(0x71, 0, new IntPtr(v), 3); break;
                case "accel": ok = SystemParametersInfo(4, 0, v == 1 ? new[] { 6, 10, 1 } : new[] { 0, 0, 0 }, 3); break;
                case "scroll": ok = SystemParametersInfo(0x69, v, IntPtr.Zero, 3); break; case "delay": ok = SystemParametersInfo(0x17, v, IntPtr.Zero, 3); break; case "repeat": ok = SystemParametersInfo(0x0b, v, IntPtr.Zero, 3); break;
                default: var s = Keys(); s.Flags = v == 1 ? s.Flags | 4 : s.Flags & ~4; ok = SystemParametersInfo(0x3b, s.Size, ref s, 3); break;
            }
            if (!ok) throw new Oh("Windows didn't take that change."); if (remember && was != v) Oops.Add("Changed the " + Names[k], "For every " + (k == "pointer" || k == "accel" || k == "scroll" ? "mouse" : "keyboard") + " on this PC.", "input", new Map { { "key", k }, { "was", was } }); return Look();
        }
    }
}
