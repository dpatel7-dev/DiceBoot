// My gear: what's plugged in, whose it is, the maker's own software for it, and what DiceBoot can manage by itself.
//
// Software only ever comes from the makers in the list below, straight from their own websites. (Fetching it: Software.cs.)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace DiceBoot
{
    /// <summary>Url: the one link that's always right, with who must have signed it (or its exact fingerprint) and how it installs by itself. Or Pages: where the maker lists a file for each model. Parts: files it can't work without. Traces: folders that stay behind when an install is cut off, and Clean: the fix that clears those out.</summary>
    public class GearApp { public string Id, Name, Page, Installed, Url, Signer, Sha, Quiet, Further, Clean; public string[] Pages, Parts, Traces; public SoftFile[] Known = new SoftFile[0]; public Dictionary<string, string> Called = new Dictionary<string, string>(); public bool Can { get { return Url != null || Pages != null; } } }
    public class GearMaker { public string Id, Name, Words, App, When; public int[] Vids = new int[0]; }

    public static class Gear
    {
        // Page: the maker's website. Installed: what it calls itself in Windows' list of apps.
        public static readonly GearApp[] Apps =
        {
            new GearApp { Id = "ghub", Name = "Logitech G HUB", Page = "https://www.logitechg.com/innovation/g-hub.html", Installed = "^Logitech G HUB", Url = "https://download01.logi.com/web/ftp/pub/techsupport/gaming/lghub_installer.exe", Signer = "^Logitech", Quiet = "--silent",
                Parts = new[] { @"%ProgramW6432%\LGHUB\lghub.exe", @"%ProgramW6432%\LGHUB\lghub_agent.exe", @"%ProgramW6432%\LGHUB\lghub_updater.exe" }, Traces = new[] { @"%ProgramW6432%\LGHUB", @"%ProgramData%\LGHUB" }, Clean = "ghub.clean" },
            new GearApp { Id = "options", Name = "Logi Options+", Page = "https://www.logitech.com/software/logi-options-plus.html", Installed = @"^Logi(tech)? Options\+", Url = "https://download01.logi.com/web/ftp/pub/techsupport/optionsplus/logioptionsplus_installer.exe", Signer = "^Logitech", Quiet = "/quiet /analytics no" },
            new GearApp { Id = "montech", Name = "Montech's keyboard software", Page = "https://www.montechpc.com/mkey", Installed = "^(Montech|M-?Key)", Pages = new[] { "https://www.montechpc.com/mkey", "https://www.montechpc.com/mkey-tkl", "https://www.montechpc.com/mkey-pro" },
                Known = new[] { new SoftFile { Name = "MKey, full size", Url = "https://www.montechpc.com/download/394283" }, new SoftFile { Name = "MKey TKL", Url = "https://www.montechpc.com/download/540161" } }, Called = new Dictionary<string, string> { { "full ?size", "MKey, full size" }, { "tkl", "MKey TKL" }, { "json.*ansi", "MKey PRO, US keys (a file for VIA)" }, { "json.*iso", "MKey PRO, European keys (a file for VIA)" } } },
            new GearApp { Id = "womier", Name = "Womier's software", Page = "https://womierkeyboard.com/pages/softwares", Installed = "^Womier", Pages = new[] { "https://womierkeyboard.com/pages/softwares" } },
            new GearApp { Id = "xvx", Name = "XVX's software", Page = "https://www.xvxchannel.com/pages/softwares", Installed = "^XVX", Pages = new[] { "https://www.xvxchannel.com/pages/softwares" } },
            new GearApp { Id = "redragon", Name = "Redragon's software", Page = "https://redragonshop.com/pages/software", Installed = "^Redragon", Pages = new[] { "https://redragonshop.com/pages/software" }, Further = "^/blogs/product-download/[a-z0-9-]+$" },
            new GearApp { Id = "rk", Name = "Royal Kludge's software", Page = "https://www.rkgaming.com/download/", Installed = "^(RK|Royal ?Kludge)", Pages = new[] { "https://www.rkgaming.com/download/" } },
            new GearApp { Id = "akko", Name = "Akko's software", Page = "https://en.akkogear.com/download/", Installed = "^(Akko|MonsGeek)", Pages = new[] { "https://en.akkogear.com/download/" }, Called = new Dictionary<string, string> { { "firmware first", "HE keyboards (in your browser)" }, { "safari", "Most Akko keyboards (in your browser)" }, { "^akkohub", "Akko Hub" }, { "nearlink", "AG One NearLink" }, { "cloud nest", "Akko Cloud Gaming Nest" }, { "via json", "5075B Plus (a file for VIA)" } } },
            new GearApp { Id = "epomaker", Name = "Epomaker's software", Page = "https://epomaker.com/blogs/software", Installed = "^Epomaker", Pages = new[] { "https://epomaker.com/blogs/software" }, Further = "^/blogs/software/[a-z0-9-]+$" },
            new GearApp { Id = "aula", Name = "AULA's software", Page = "https://www.aulastar.com/keyboard/", Installed = "^AULA", Pages = new[] { "https://www.aulastar.com/keyboard/", "https://www.aulastar.com/keyboard/list_29_2/", "https://www.aulastar.com/keyboard/list_29_3/", "https://www.aulastar.com/mouse/" } },
            new GearApp { Id = "glorious", Name = "Glorious CORE", Page = "https://www.gloriousgaming.com/pages/software", Installed = "^Glorious", Pages = new[] { "https://www.gloriousgaming.com/pages/software" } },
            new GearApp { Id = "via", Name = "VIA", Page = "https://usevia.app", Installed = "^VIA( |$)" },
            new GearApp { Id = "razer", Name = "Razer Synapse", Page = "https://www.razer.com/synapse-4", Installed = "^Razer (Synapse|AppEngine)", Url = "https://dl.razerzone.com/drivers/Synapse4/RazerSynapseInstaller.exe", Signer = "^Razer" },
            new GearApp { Id = "icue", Name = "Corsair iCUE", Page = "https://www.corsair.com/icue", Installed = "iCUE", Url = "https://www3.corsair.com/software/CUE_V5/public/modules/windows/installer/Install%20iCUE.exe", Signer = "^Corsair", Quiet = "--quiet" },
            new GearApp { Id = "steelseries", Name = "SteelSeries GG", Page = "https://steelseries.com/gg", Installed = "^SteelSeries GG", Url = "https://engine.steelseriescdn.com/SteelSeriesGG125.0.0Setup.exe", Signer = "^(GN |SteelSeries)", Quiet = "/S" },
            new GearApp { Id = "hyperx", Name = "HyperX NGENUITY", Page = "https://hyperx.com/pages/ngenuity", Installed = "NGENUITY", Url = "https://files.hyperx.com/software-installers/ngenuity/stable/2.0.2/HyperX_NGENUITY_Installer.exe", Signer = "^(HP|HyperX|Kingston)" },
            new GearApp { Id = "swarm", Name = "ROCCAT Swarm", Page = "https://www.turtlebeach.com", Installed = "^ROCCAT Swarm", Url = "https://acpv.prod.turtlebeach.com/support/software/us/376/ROCCAT-Swarm.zip", Signer = "Turtle Beach|ROCCAT", Quiet = "/S" },
            new GearApp { Id = "armoury", Name = "ASUS Armoury Crate", Page = "https://www.asus.com/supportonly/armoury%20crate/helpdesk_download/", Installed = "Armoury ?Crate", Url = "https://dlcdnets.asus.com/pub/ASUS/mb/14Utilities/ArmouryCrateInstallTool.zip", Signer = "^ASUSTeK", Quiet = "/SILENT" },
            new GearApp { Id = "streamdeck", Name = "Elgato Stream Deck", Page = "https://www.elgato.com/downloads", Installed = "Stream Deck", Url = "https://edge.elgato.com/egc/windows/sd/Stream_Deck_8.0.0.24582.msi", Signer = "^(Corsair|Elgato)", Quiet = "/passive" },
            new GearApp { Id = "wavelink", Name = "Elgato Wave Link", Page = "https://www.elgato.com/downloads", Installed = "Wave Link", Url = "https://edge.elgato.com/egc/windows/ewlw/3.5/Stable/Elgato.WaveLink_3.5.0.5259_x64.msix", Sha = "22733B13DEE0B350C4C92FD280DEC1CCE03C6C00C5CA9DE47792D68D049D19D5" },
            new GearApp { Id = "camerahub", Name = "Elgato Camera Hub", Page = "https://www.elgato.com/downloads", Installed = "Camera Hub", Url = "https://edge.elgato.com/egc/windows/echw/2.3.0/CameraHub_2.3.0.7295_x64.msi", Signer = "^(Corsair|Elgato)", Quiet = "/passive" },
            new GearApp { Id = "jabra", Name = "Jabra Direct", Page = "https://www.jabra.com/software-and-services/jabra-direct", Installed = "^Jabra Direct", Url = "https://jabraxpressonlineprod.blob.core.windows.net/jdo/JabraDirectSetup.exe", Signer = "^GN ", Quiet = "/quiet /norestart" },
            new GearApp { Id = "poly", Name = "Poly Studio", Page = "https://www.hp.com/poly", Installed = "^Poly (Studio|Lens)", Url = "https://swupdate.lens.poly.com/lens-desktop-windows/5.2.0.741/0/PolyStudio-5.2.0.741-x64.msi", Signer = "^(HP|Plantronics|Poly)", Quiet = "/passive" },
            new GearApp { Id = "creative", Name = "Creative App", Page = "https://support.creative.com", Installed = "^Creative App", Url = "https://files.creative.com/creative/bin/apps/swureleases/win/creativeapp/release/CreativeAppSetup_1.24.05.01.exe", Signer = "^Creative", Quiet = "/SILENT /NORESTART" },
            new GearApp { Id = "bose", Name = "Bose Updater", Page = "https://btu.bose.com", Installed = "^Bose Updater", Url = "https://downloads.bose.com/ced/boseupdater/windows/BoseUpdaterInstaller_7.1.13.5323.exe", Signer = "^Bose" },
        };
        // the first that fits wins. When: only things with these words in their name.
        public static readonly GearMaker[] Makers =
        {
            new GearMaker { Id = "montech", Name = "Montech", Words = "montech|\\bm-?key\\b", App = "montech" },
            new GearMaker { Id = "womier", Name = "Womier", Words = "womier", App = "womier" }, new GearMaker { Id = "xvx", Name = "XVX", Words = @"\bxvx", App = "xvx" }, new GearMaker { Id = "redragon", Name = "Redragon", Words = "redragon", App = "redragon" }, new GearMaker { Id = "rk", Name = "Royal Kludge", Words = @"royal ?kludge|\brk[ -]?[a-z]?\d{2}", App = "rk" },
            new GearMaker { Id = "akko", Name = "Akko", Words = "akko|monsgeek", App = "akko" }, new GearMaker { Id = "epomaker", Name = "Epomaker", Words = "epomaker", App = "epomaker" }, new GearMaker { Id = "aula", Name = "AULA", Words = @"\baula\b", App = "aula" }, new GearMaker { Id = "glorious", Name = "Glorious", Words = @"glorious|\bgmmk", App = "glorious" },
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
            if (vid == 0x362d && (pid == 0x1700 || pid == 0xd101)) return Makers[0]; // the MKey PRO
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
            var who = MakerOf(t.Vid, t.Pid, t.Name, t.Chosen); var app = who == null ? null : App(who.App); GearApp more = null; if (t.Via != null && (app == null || app.Pages != null)) { more = app; app = App("via"); }
            if (who != null && who.Id == "logitech" && Lightspeed(t.Pid)) app = App("ghub");
            var m = new Map { { "id", t.Id }, { "name", t.Name }, { "kind", t.Kind }, { "conn", t.Conn }, { "maker", who == null ? "" : who.Name }, { "chosen", t.Chosen }, { "hid", t.Id.Split('/')[0] } };
            if (app != null) { var have = Installed(app); m["app"] = new Map { { "id", app.Id }, { "name", app.Name }, { "have", have }, { "can", app.Can }, { "list", app.Pages != null }, { "broken", Broken(app) }, { "clean", app.Clean != null }, { "web", app.Id == "via" } }; } if (more != null) m["more"] = more.Id;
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
        /// <summary>On the list and all there: an entry with its files missing is a broken install, not an app.</summary>
        public static bool Installed(GearApp a) { return Listed(a) && Whole(a); }
        static bool Whole(GearApp a) { if (a.Parts != null) foreach (var p in a.Parts) if (!File.Exists(Environment.ExpandEnvironmentVariables(p))) return false; return true; }
        /// <summary>Something of it is here, but not all. G HUB's installer sees that, does nothing, and says it went fine.</summary>
        public static bool Broken(GearApp a) { if (a.Clean == null || Installed(a)) return false; foreach (var p in a.Traces) if (Directory.Exists(Environment.ExpandEnvironmentVariables(p))) return true; return OnList(a); }
        static bool Listed(GearApp a) { return OnList(a) || Shortcut(a) != null; }
        static bool OnList(GearApp a)
        {
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser }) foreach (var l in Lists) try { using (var k = hive.OpenSubKey(l)) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var s = k.OpenSubKey(n)) if (s != null && Regex.IsMatch(Convert.ToString(s.GetValue("DisplayName")), a.Installed, RegexOptions.IgnoreCase)) return true; } catch { }
            return false;
        }
        static string Shortcut(GearApp a)
        {
            foreach (var d in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs }) try { foreach (var f in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories)) { var n = Path.GetFileNameWithoutExtension(f); if (Regex.IsMatch(n, a.Installed, RegexOptions.IgnoreCase) && !Regex.IsMatch(n, "uninstall|remove", RegexOptions.IgnoreCase)) return f; } } catch { }
            return null;
        }
        static GearApp Need(string id) { var a = App(id); if (a == null) throw new Oh("DiceBoot doesn't know that app."); return a; }
        public static Map OpenApp(string id) { var a = Need(id); var s = Shortcut(a); if (s != null) { Shell.Open(s); return new Map { { "said", a.Name + " is opening." } }; } if (a.Id == "via") { Shell.Open(a.Page); return new Map { { "said", "VIA works in your browser. Use Edge or Chrome, and press Authorize." } }; } throw new Oh("DiceBoot can't find how to open it. Look for " + a.Name + " in Start."); }
        public static Map Website(string id) { var a = Need(id); Shell.Open(a.Page); return new Map { { "said", "Opened " + a.Name + "'s own page." } }; }

        static GearApp Got(string id) { var a = Need(id); if (!a.Can) throw new Oh(a.Name + " has nothing to download."); return a; }
        public static Map Files(string id, string thing) { var a = Got(id); string name; lock (gate) name = Get(thing).Name; return Software.Files(a, name); }
        public static Map Install(string id, int n, Action<string> say) { return Software.Get(Got(id), n, say); }
        /// <summary>Clear every trace of it out, then install it new. Its settings go too, so a copy is kept first.</summary>
        public static Map Fresh(string id, Action<string> say)
        {
            var a = Got(id); if (a.Clean == null) throw new Oh("DiceBoot can't do that for " + a.Name + "."); var fix = Fixes.Get(a.Clean); Say s = (t, n) => say(t); say("Keeping a copy of your settings"); GHub.Keep();
            var d = Admin.IsOne ? fix.Run(s) : Admin.Run(fix, s); if (!d.Ok) return new Map { { "ok", false }, { "said", d.Said }, { "restart", d.Restart } }; GHub.ClearMine(); return Software.Get(a, 0, say);
        }
        public static Map Run(string id) { return Software.Open(Got(id)); }
    }

    // ── G HUB, when it's stuck halfway ──
    public static class GHub
    {
        static string At(Environment.SpecialFolder f, string n) { return Path.Combine(Environment.GetFolderPath(f), n); }
        static string Programs { get { return Environment.ExpandEnvironmentVariables(@"%ProgramW6432%\LGHUB"); } }
        static void Close() { foreach (var p in Process.GetProcesses()) using (p) try { if (Regex.IsMatch(p.ProcessName, "^lghub(_|$)", RegexOptions.IgnoreCase)) { p.Kill(); p.WaitForExit(4000); } } catch { } }
        static bool Gone(string d) { for (int i = 0; i < 6 && Directory.Exists(d); i++) { if (i > 0) System.Threading.Thread.Sleep(1500); try { foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal); } catch { } try { Directory.Delete(d, true); } catch { Close(); } } return !Directory.Exists(d); }

        /// <summary>Where the copy of its settings goes: profiles and macros live in its folder under AppData.</summary>
        public static string Copy { get { return Path.Combine(Paths.Home, "G HUB settings, old"); } }
        public static void Keep() { var from = At(Environment.SpecialFolder.LocalApplicationData, "LGHUB"); if (!Directory.Exists(from)) return; try { var files = Directory.GetFiles(from, "settings*"); if (files.Length == 0) return; Directory.CreateDirectory(Copy); foreach (var f in files) File.Copy(f, Path.Combine(Copy, Path.GetFileName(f)), true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        /// <summary>The part in your own folders. (The administrator's copy of DiceBoot may be somebody else, with other folders.)</summary>
        public static void ClearMine() { Gone(At(Environment.SpecialFolder.LocalApplicationData, "LGHUB")); Gone(At(Environment.SpecialFolder.ApplicationData, "LGHUB")); Gone(At(Environment.SpecialFolder.ApplicationData, "G HUB")); }

        /// <summary>As administrator: its own uninstaller first, then whatever that leaves.</summary>
        public static Done Clear(Say say)
        {
            say("Closing G HUB", -1); foreach (var n in new[] { "lghub", "lghub_agent", "lghub_system_tray", "lghub_installer", "lghub_software_manager" }) foreach (var p in Process.GetProcessesByName(n)) using (p) try { p.Kill(); } catch { }
            var up = Path.Combine(Programs, "lghub_updater.exe"); if (File.Exists(up)) { say("Taking the old G HUB off", -1); try { Shell.Run(up, "--uninstall --full", 90); } catch { /* too broken to take itself off */ } }
            say("Clearing out what's left", -1); if (Checks.Running("LGHUBUpdaterService") != null) { Shell.Run(Paths.Sys("sc.exe"), "stop LGHUBUpdaterService", 20); System.Threading.Thread.Sleep(1500); Close(); Shell.Run(Paths.Sys("sc.exe"), "delete LGHUBUpdaterService", 20); }
            Close(); bool all = Gone(Programs) & Gone(At(Environment.SpecialFolder.CommonApplicationData, "LGHUB"));
            foreach (var l in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" }) using (var k = Registry.LocalMachine.OpenSubKey(l, true)) if (k != null) foreach (var n in k.GetSubKeyNames()) { bool it; using (var s = k.OpenSubKey(n)) it = s != null && Regex.IsMatch(Convert.ToString(s.GetValue("DisplayName")), "^Logi(tech|cool) G HUB"); if (it) k.DeleteSubKeyTree(n, false); }
            try { File.Delete(At(Environment.SpecialFolder.CommonPrograms, @"Logi\Logitech G HUB.lnk")); } catch { }
            return all ? new Done(true, "Every trace of the old G HUB is gone.") : new Done(false, "Windows is still holding on to some of the old G HUB. Restart the PC, then press the same button again.", true);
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
