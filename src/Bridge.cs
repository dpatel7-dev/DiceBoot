// Everything the page can ask for, by name. If it isn't in this list, the page can't do it.
//
// The page sends {id, ask, with}. The answer is {id, ok, is} or {id, oh: "what to tell the person"}.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DiceBoot
{
    public class Bridge
    {
        readonly MainForm form; readonly Action<Map> post; readonly Dictionary<string, Func<Map, object>> can = new Dictionary<string, Func<Map, object>>();
        public static string Version { get { var v = Paths.ReadText(Path.Combine(Paths.App, "VERSION")).Trim(); return v == "" ? "0.0.0" : v; } }
        const string Repo = "https://raw.githubusercontent.com/dpatel7-dev/DiceBoot/main/";

        public Bridge(MainForm form, Action<Map> post)
        {
            this.form = form; this.post = post; Awake.Ended = () => post(new Map { { "event", "awake" }, { "awake", Awake.Now() } });

            can["hello"] = w => new Map { { "version", Version }, { "pc", Checks.Pc() }, { "look", Settings.Look }, { "dark", Settings.Dark }, { "settings", Settings.All() }, { "fixes", Fixes.All.ConvertAll(f => f.ToMap()) }, { "oops", Oops.List() } };
            can["check"] = w => Checks.Run(w.Items("parts").ConvertAll(x => Convert.ToString(x)), post);
            can["fix"] = DoFix;
            can["restart"] = w => { Shell.Run(Paths.Sys("shutdown.exe"), "/g /t 0", 10); return new Map { { "ok", true } }; }; // (not forced: an app with unsaved work can still ask)
            can["open"] = w => { OpenPage(w.Str("what")); return new Map { { "ok", true } }; };
            can["report"] = w => { var t = w.Str("text"); OnWindow(() => { Clipboard.SetText(t.Length > 20000 ? t.Substring(0, 20000) : t); return true; }); return new Map { { "ok", true } }; };

            can["oops"] = w => Oops.List(); can["undo"] = w => { var r = Oops.Undo(w.Str("id")); r["oops"] = Oops.List(); return r; }; can["oops.clear"] = w => { Oops.Clear(); return Oops.List(); };

            can["shelf"] = w => Shelf.List(); can["shelf.newest"] = w => Shelf.Newest(); can["shelf.news"] = w => Shelf.News(w.Str("id")); can["shelf.remove"] = w => Shelf.Remove(w.Str("id"));
            can["shelf.install"] = w => { var id = w.Str("id"); return Shelf.Install(id, t => post(new Map { { "event", "shelf" }, { "id", id }, { "text", t } })); };
            can["shelf.open"] = w => { var a = Shelf.Get(w.Str("id")); string dir = null; if (a.AsksFolder) { dir = PickFolder("Which folder should " + a.Id + " open?"); if (dir == null) return new Map { { "said", "" } }; } return Shelf.Open(a.Id, dir); };

            can["hogs"] = w => { Procs.Forget(); return new Map { { "busy", Procs.Sample().Busy }, { "apps", Procs.List() } }; }; can["hogs.close"] = w => Procs.Close(w.Str("exe"), w.Yes("force"));
            can["startup"] = w => Startup.List(); can["startup.set"] = w => new Map { { "said", Startup.Set(w.Str("id"), w.Yes("on"), true) }, { "list", Startup.List() } };
            can["space"] = w => Files.Space(post); can["space.stop"] = w => { Files.StopLooking(); return true; }; can["space.show"] = w => Files.Show((int)w.Num("n", -1)); can["space.bin"] = w => Files.Bin((int)w.Num("n", -1));
            can["rename.pick"] = w => { var f = PickFiles("Pick the files to rename", "All files|*.*"); return f == null ? null : Files.PickToRename(f); }; can["rename.preview"] = w => Files.PreviewRename(w); can["rename.go"] = w => Files.Rename(w);
            can["pictures.pick"] = w => { var f = PickFiles("Pick the pictures to shrink", "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff"); return f == null ? null : Files.PickPictures(f); }; can["pictures.go"] = w => Files.Shrink((int)w.Num("side", 1600), post);
            can["who.file"] = w => { var f = PickFiles("Which file won't move or delete?", "All files|*.*", false); return f == null ? null : Files.WhoUses(f[0]); }; can["who.folder"] = w => { var d = PickFolder("Which folder won't move or delete?"); return d == null ? null : Files.WhoUses(d); };
            can["windows"] = w => Windows_.List(); can["windows.pin"] = w => new Map { { "said", Windows_.Pin(w.Str("id"), w.Yes("on")) }, { "list", Windows_.List() } };
            can["windows.arrange"] = w => OnWindow(() => Windows_.Arrange(w.Str("shape"), form)); can["windows.back"] = w => OnWindow(() => Windows_.PutBack());
            can["awake"] = w => OnWindow(() => Awake.Now()); can["awake.set"] = w => OnWindow(() => Awake.Set((int)w.Num("minutes", 0)));
            can["colour"] = w => OnWindow(() => { var s = form.WindowState; form.WindowState = FormWindowState.Minimized; System.Threading.Thread.Sleep(280); try { return new Map { { "colour", Dropper_.Pick() } }; } finally { form.WindowState = s; form.Activate(); } });

            can["gear"] = w => new Map { { "things", Gear.List() }, { "makers", Gear.Names() }, { "inputs", Inputs.Look() } }; can["gear.one"] = w => Gear.One(w.Str("id")); can["gear.set"] = w => Gear.Set(w.Str("id"), w.Str("what"), (int)w.Num("a", 0), (int)w.Num("b", 0)); can["gear.maker"] = w => Gear.Choose(w.Str("id"), w.Str("maker"));
            can["gear.install"] = w => { var id = w.Str("app"); return Gear.Install(id, (int)w.Num("n", 0), t => post(new Map { { "event", "gear" }, { "app", id }, { "text", t } })); }; can["gear.files"] = w => Gear.Files(w.Str("app"), w.Str("id")); can["gear.run"] = w => Gear.Run(w.Str("app")); can["gear.fresh"] = w => { var id = w.Str("app"); return Gear.Fresh(id, t => post(new Map { { "event", "gear" }, { "app", id }, { "text", t } })); }; can["gear.stop"] = w => Software.Stop(w.Str("app")); can["gear.open"] = w => Gear.OpenApp(w.Str("app")); can["gear.web"] = w => Gear.Website(w.Str("app"));
            can["inputs.set"] = w => Inputs.Set(w.Str("key"), (int)w.Num("value", 0), true); can["rate"] = w => { if (w.Yes("on")) RateTest.Start(post); else RateTest.Stop(); return true; };

            can["look"] = w => { Settings.SetLook(w.Str("look")); OnWindow(() => { form.Paint_(); return true; }); return new Map { { "look", Settings.Look }, { "dark", Settings.Dark } }; };
            can["set"] = w => { var k = w.Str("key"); if (k != "plain" && k != "noKeys" && k != "calm" && k != "noShelfCheck" && k != "noAuto") throw new Oh("DiceBoot doesn't have that setting."); bool on = w.Yes("value"); Settings.Set(k, on); if (k == "noKeys" && !OnWindow(() => form.HotKeys(!on))) throw new Oh("Another app is already using one of those shortcuts, so that one won't work here."); if (k == "noAuto" && on) UpdateOnClose = false; return Settings.All(); };
            can["newer"] = w => { var v = Net.Text(Repo + "VERSION", 5000); v = v == null ? "" : v.Trim(); return new Map { { "newest", v }, { "newer", Regex.IsMatch(v, @"^\d+\.\d+\.\d+$") && Shelf.Newer(v, Version) } }; };
            can["update.onclose"] = w => { UpdateOnClose = IsInstalled && !Settings.All().Yes("noAuto"); return UpdateOnClose; };
            can["update"] = w => { UpdateOnClose = false; Update(true); OnWindow(() => { form.BeginInvoke((Action)form.Close); return true; }); return true; };
        }

        /// <summary>A newer version is out, and it goes in after DiceBoot closes.</summary>
        public static bool UpdateOnClose;
        /// <summary>Only the installed one updates itself, never a copy somebody is working on.</summary>
        static bool IsInstalled { get { var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\DiceBoot"); return string.Equals(Paths.App.TrimEnd('\\'), d, StringComparison.OrdinalIgnoreCase); } }
        /// <summary>Run DiceBoot's own installer. Quietly: no window, nothing opens afterwards, and it gives up if DiceBoot has been opened again.</summary>
        public static void Update(bool open)
        {
            var s = new ProcessStartInfo(Paths.PowerShell, "-NoProfile -ExecutionPolicy Bypass -Command \"[Net.ServicePointManager]::SecurityProtocol=[Net.ServicePointManager]::SecurityProtocol -bor 3072; $s=irm '" + Repo + "install.ps1'; iex $s\"") { UseShellExecute = false, CreateNoWindow = !open };
            s.EnvironmentVariables["DICEBOOT_OPEN"] = open ? "1" : "0"; s.EnvironmentVariables["DICEBOOT_QUIET"] = open ? "0" : "1"; s.WorkingDirectory = Path.GetTempPath(); Process.Start(s).Dispose();
        }

        /// <summary>A message from the page: do it off the window's thread, then answer.</summary>
        public void Hear(string text)
        {
            Map m; try { m = Json.Read(text); } catch { return; } var id = m.Num("id", 0); Func<Map, object> f;
            if (!can.TryGetValue(m.Str("ask"), out f)) { post(new Map { { "id", id }, { "oh", "DiceBoot can't do that." } }); return; }
            Task.Run(() =>
            {
                try { post(new Map { { "id", id }, { "ok", true }, { "is", f(m.Sub("with")) } }); }
                catch (Exception e) { while (e is System.Reflection.TargetInvocationException && e.InnerException != null) e = e.InnerException; post(new Map { { "id", id }, { "oh", e is Oh ? e.Message : "That didn't work. " + e.Message } }); }
            });
        }

        object DoFix(Map w)
        {
            var id = w.Str("fix"); if (id == "app.close") return Procs.Close(w.Str("arg"), w.Yes("force"));
            var f = Fixes.Get(id); if (f == null) throw new Oh("DiceBoot doesn't have that fix.");
            lock (running) if (!running.Add(id)) throw new Oh("That's already running."); Say say = (t, n) => post(new Map { { "event", "fix" }, { "fix", id }, { "text", t }, { "percent", n } });
            try { var d = f.Admin ? (Admin.IsOne ? f.Run(say) : Admin.Run(f, say)) : f.Run(say); if (f.Admin && d.Ok) Oops.Add(f.Label, d.Said); var r = d.ToMap(); r["oops"] = Oops.List(); return r; } finally { lock (running) running.Remove(id); }
        }
        readonly HashSet<string> running = new HashSet<string>();

        // ── pages of Windows that DiceBoot can open for you ──
        static readonly Dictionary<string, string> Places = new Dictionary<string, string>
        {
            { "taskmgr", "taskmgr.exe" }, { "devices", "devmgmt.msc" }, { "cleanmgr", "cleanmgr.exe" }, { "memorytest", "mdsched.exe" }, { "control", "control.exe" }, { "restorepoint", "SystemPropertiesProtection.exe" }, { "uac", "UserAccountControlSettings.exe" }, { "volume", "sndvol.exe" }, { "magnify", "magnify.exe" }, { "keyboard", "osk.exe" }, { "snip", "ms-screenclip:" },
            { "windowsdefender:", "windowsdefender:" }, { "gethelp", "ms-contact-support:" }, { "store", "ms-windows-store:" }, { "wifi-signin", "http://www.msftconnecttest.com/redirect" }, { "bin", "shell:RecycleBinFolder" }, { "downloads", "shell:Downloads" }, { "recent", "shell:Recent" }, { "github", "https://github.com/dpatel7-dev/DiceBoot" },
        };
        static void OpenPage(string what)
        {
            string to; if (Regex.IsMatch(what, "^ms-settings:[a-z-]{0,60}$")) { Shell.Open(what); return; } if (!Places.TryGetValue(what, out to)) throw new Oh("DiceBoot doesn't know that page.");
            if (to.StartsWith("shell:")) Shell.Open(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), to); else Shell.Open(to.Contains(":") ? to : Paths.Sys(to));
        }

        // ── things that must happen on the window's own thread ──
        T OnWindow<T>(Func<T> f) { return (T)form.Invoke(f); }
        string[] PickFiles(string title, string kinds, bool many = true) { return OnWindow(() => { using (var d = new OpenFileDialog { Title = title, Filter = kinds, Multiselect = many, CheckFileExists = true }) return d.ShowDialog(form) == DialogResult.OK && d.FileNames.Length > 0 ? d.FileNames : null; }); }
        string PickFolder(string title) { return OnWindow(() => { using (var d = new FolderBrowserDialog { Description = title, ShowNewFolderButton = false }) return d.ShowDialog(form) == DialogResult.OK ? d.SelectedPath : null; }); }
    }
}
