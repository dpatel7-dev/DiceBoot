// The apps on the shelf: Project CLI Access, as a part of DiceBoot. The same folders and the same installers as pca,
// so anything pca already put on this PC shows up here, and the other way round.
//
// The page only ever sends an app's id. Where things install from is decided here.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace DiceBoot
{
    public class ShelfApp
    {
        public string Id, Cmd, Folder, Path, Repo, Dir; public bool Site = true;
        /// <summary>Opens a window of its own, so its terminal stays small in the taskbar.</summary>
        public bool Window;
        /// <summary>What to add to open its window, and whether it works on a folder you pick.</summary>
        public string Open = ""; public bool AsksFolder;
        public string Root { get { return System.IO.Path.Combine(Paths.User, Folder); } }
    }

    public static class Shelf
    {
        const string SiteDefault = "https://djp7.pythonanywhere.com";
        static ShelfApp A(string id, string cmd, string path, string repo) { return new ShelfApp { Id = id, Cmd = cmd, Folder = "." + cmd, Path = path, Repo = "dpatel7-dev/" + repo }; }
        static ShelfApp W(ShelfApp a, string open = "", bool folder = false) { a.Window = true; a.Open = open; a.AsksFolder = folder; return a; }

        public static readonly List<ShelfApp> Apps = new List<ShelfApp>
        {
            A("gossip", "gossip", "", "gossip"), A("tot", "tot", "/tot", "Tree-Of-Thought"), W(A("pigeon", "pigeon", "/pigeon", "pigeon"), "app"),
            new ShelfApp { Id = "tidy", Cmd = "tidy", Folder = ".tidy", Path = "/tidy", Repo = "dpatel7-dev/tidy", AsksFolder = true },
            W(A("den", "den", "/den", "Den"), "", true), W(A("scout", "scout", "/scout", "scout")), A("roomy", "roomy", "/roomy", "roomy"), A("hey", "hey", "/hey", "hey"), A("morph", "morph", "/morph", "morph"),
            W(A("shoo", "shoo", "/shoo", "shoo")), A("magpie", "magpie", "/magpie", "magpie"), W(A("medic", "medic", "/medic", "medic"), "app"), W(A("flash", "flash", "/flash", "flash"), "app"), W(A("hum", "hum", "/hum", "hum"), "app"),
            W(A("usual", "usual", "/usual", "usual")), A("locket", "locket", "/locket", "locket"), A("dicelink", "dicelink", "/dicelink", "dicelink"), W(A("tinted", "tinted", "/tinted", "tinted")), W(A("helios", "helios", "/helios", "Helios"), "app"),
            new ShelfApp { Id = "workstation", Cmd = "dice", Folder = ".dice-workstation", Path = "/workstation", Repo = "dpatel7-dev/DiceOS", Dir = "workstation", Window = true },
            new ShelfApp { Id = "contrail", Cmd = "contrail", Folder = ".contrail", Path = "/contrail", Repo = "dpatel7-dev/contrail", Site = false },
            new ShelfApp { Id = "nudge", Cmd = "nudge", Folder = ".nudge", Path = "/nudge", Repo = "dpatel7-dev/nudge", Site = false },
        };
        public static ShelfApp Get(string id) { foreach (var a in Apps) if (a.Id == id) return a; throw new Oh("DiceBoot doesn't know that app."); }

        /// <summary>The website pca was installed from, if it was; else the usual one. Always https.</summary>
        static string Site() { var t = Paths.ReadText(Path.Combine(Paths.User, ".pca", "hub")).Trim().TrimEnd('/'); return Regex.IsMatch(t, @"^https://[A-Za-z0-9.-]+(:\d+)?(/[A-Za-z0-9._/-]*)?$") ? t : SiteDefault; }
        static string Raw(ShelfApp a, string file) { return "https://raw.githubusercontent.com/" + a.Repo + "/main/" + (a.Dir != null ? a.Dir + "/" : "") + file; }

        public static string Version(ShelfApp a) { var t = Paths.ReadText(Path.Combine(a.Root, "app", "package.json")); if (t == "") return null; try { var v = Json.Read(t).Str("version"); return v == "" ? null : v; } catch { return null; } }
        static string Launcher(ShelfApp a)
        {
            var l = Path.Combine(a.Root, "bin", a.Cmd + ".cmd"); if (File.Exists(l)) return l;
            var said = Paths.ReadText(Path.Combine(a.Root, "launcher")).Trim(); return said != "" && Path.IsPathRooted(said) && File.Exists(said) ? said : null;
        }

        public static List<Map> List() { var r = new List<Map>(); foreach (var a in Apps) r.Add(new Map { { "id", a.Id }, { "version", Version(a) }, { "busy", Busy(a.Id) }, { "window", a.Window }, { "folder", a.AsksFolder } }); return r; }

        /// <summary>The newest version of each: the website and GitHub are both asked, and the newer answer wins.</summary>
        public static Map Newest()
        {
            var r = new Map(); var gate = new object(); Action<string, string> keep = (id, v) => { if (v != null && Regex.IsMatch(v, @"^\d+\.\d+\.\d+")) lock (gate) if (!r.ContainsKey(id) || Newer(v, r.Str(id))) r[id] = v; };
            var jobs = new List<Task> { Task.Run(() => { try { var t = Net.Text(Site() + "/versions.json", 4000); if (t != null) foreach (var k in Json.Read(t)) keep(k.Key, k.Value as string); } catch { } }) };
            foreach (var a in Apps) { var x = a; if (Version(x) != null) jobs.Add(Task.Run(() => { try { var t = Net.Text(Raw(x, "package.json"), 5000); if (t != null) keep(x.Id, Json.Read(t).Str("version")); } catch { } })); }
            Task.WaitAll(jobs.ToArray(), 9000); lock (gate) return new Map(r);
        }
        public static bool Newer(string a, string b)
        {
            var x = (a ?? "").Split('.', '-'); var y = (b ?? "").Split('.', '-');
            for (int i = 0; i < 3; i++) { int p = 0, q = 0; if (i < x.Length) int.TryParse(x[i], out p); if (i < y.Length) int.TryParse(y[i], out q); if (p != q) return p > q; }
            return false;
        }

        // ── one thing at a time for each app ──
        static readonly HashSet<string> busy = new HashSet<string>();
        static bool Busy(string id) { lock (busy) return busy.Contains(id); }
        static T Alone<T>(string id, Func<T> job) { lock (busy) if (!busy.Add(id)) throw new Oh("One moment: that app is already being changed."); try { return job(); } finally { lock (busy) busy.Remove(id); } }

        /// <summary>Install or update (the installers do both): the website's installer, or GitHub's if the site doesn't answer.</summary>
        public static Map Install(string id, Action<string> say)
        {
            var a = Get(id); return Alone(id, () =>
            {
                var had = Version(a); string b = Raw(a, "install.ps1");
                // the whole script arrives before any of it runs, so a dropped connection can't run half of one
                var script = "$ProgressPreference='SilentlyContinue';[Net.ServicePointManager]::SecurityProtocol=[Net.ServicePointManager]::SecurityProtocol -bor 3072;" + (a.Site ? "try{$s=irm '" + Site() + a.Path + "/install.ps1'}catch{$s=irm '" + b + "'};iex $s" : "$s=irm '" + b + "';iex $s");
                string last = ""; var r = Shell.Run(Paths.PowerShell, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script)), 1800, t => { t = Regex.Replace(t, @"\x1b\[[0-9;?]*[A-Za-z]", "").Trim(' ', '>', '#'); if (t.Length > 2 && !t.StartsWith("<")) { last = t; say(t); } }, System.Text.Encoding.UTF8);
                var now = Version(a); if (now == null || (r.Code != 0 && now == had)) throw new Oh(a.Id + " didn't install. " + (last == "" ? "Check the internet and try again." : "It said: " + (last.Length > 200 ? last.Substring(0, 200) + "…" : last)));
                Oops.Add((had == null ? "Installed " : "Updated ") + a.Id, "Version " + now + ". Remove it from Apps whenever you like.");
                return new Map { { "version", now }, { "said", had == null ? a.Id + " is installed." : had == now ? a.Id + " was already the newest." : a.Id + " is now version " + now + "." } };
            });
        }

        /// <summary>Open it. Terminal apps get a terminal; apps with their own window keep theirs small in the taskbar.</summary>
        public static Map Open(string id, string folder)
        {
            var a = Get(id); var l = Launcher(a); if (l == null) throw new Oh(a.Id + " isn't installed properly. Press Update to put it right.");
            var args = Shell.Quote(l); if (a.Open != "") args += " " + a.Open; if (folder != null) args += " \"" + folder.TrimEnd('\\') + (folder.EndsWith(":\\") ? "\\." : "") + "\"";
            // if it stops with a problem, keep the terminal open so the message can be read
            var si = new ProcessStartInfo(Paths.Sys("cmd.exe"), "/d /s /c \"title " + a.Id + " & " + args + " || pause\"") { UseShellExecute = false, WorkingDirectory = Paths.User, WindowStyle = a.Window ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal, CreateNoWindow = false };
            si.EnvironmentVariables["PCA_OPENED"] = "1"; if (folder != null) si.WorkingDirectory = folder;
            using (Process.Start(si)) { }
            return new Map { { "said", a.Window ? a.Id + " is opening in its own window. Its small window in the taskbar keeps it running." : a.Id + " is open in a terminal window." } };
        }

        /// <summary>Its own uninstall first (it knows what it left where), then its program files if it left them.</summary>
        public static Map Remove(string id)
        {
            var a = Get(id); return Alone(id, () =>
            {
                if (Version(a) == null) return new Map { { "said", a.Id + " isn't installed." } };
                var l = Launcher(a); if (l != null) Shell.Run(Paths.Sys("cmd.exe"), "/d /s /c \"" + Shell.Quote(l) + " uninstall\"", 120);
                foreach (var d in new[] { "app", "node", "bin" }) { var p = Path.Combine(a.Root, d); for (int i = 0; i < 4 && Directory.Exists(p); i++) try { Directory.Delete(p, true); } catch { System.Threading.Thread.Sleep(400); } }
                if (Version(a) != null) throw new Oh(a.Id + " is still running. Close it, then remove it again.");
                Oops.Add("Removed " + a.Id, "Install it again from Apps whenever you like."); return new Map { { "said", a.Id + " is gone. What you saved in it may still be in " + a.Folder + " in your user folder." } };
            });
        }

        /// <summary>The newest part of its list of changes.</summary>
        public static Map News(string id)
        {
            var a = Get(id); var t = Net.Text("https://raw.githubusercontent.com/" + a.Repo + "/main/CHANGELOG.md", 7000); if (t == null) throw new Oh("Couldn't get what's new right now. Check the internet and try again.");
            var parts = Regex.Split(t.Replace("\r", ""), @"\n(?=## )"); foreach (var p in parts) if (p.StartsWith("## ")) return new Map { { "text", p.Trim() } }; return new Map { { "text", t.Trim() } };
        }
    }
}
