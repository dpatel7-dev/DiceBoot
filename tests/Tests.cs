// .\build.ps1 -Test
//
// These work in a folder of their own and change nothing else on the PC. The few that would (a line in the startup list)
// only run on GitHub's throwaway PCs, where CI is set.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace DiceBoot
{
    static class Tests
    {
        static int ran, failed; static string dir;
        static void Ok(bool ok, string what) { ran++; if (ok) return; failed++; Console.WriteLine("  FAILED  " + what); }
        static void Same(object got, object want, string what) { Ok(Equals(got, want), what + ": wanted " + want + ", got " + got); }
        static bool Says(Action a, string part) { try { a(); return false; } catch (Oh e) { return e.Message.Contains(part); } }
        static void Try(string name, Action a) { int f = failed, r = ran; var t = Stopwatch.StartNew(); try { a(); } catch (Exception e) { failed++; Console.WriteLine("  FAILED  " + name + ": " + e); } Console.WriteLine((failed == f ? "  ok      " : "          ") + name + " (" + (ran - r) + ", " + t.ElapsedMilliseconds + " ms)"); }
        static string Put(string name, string text = "x") { var f = Path.Combine(dir, name); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, text); return f; }
        static void Fresh(string name) { dir = Path.Combine(Paths.Home, name); Directory.CreateDirectory(dir); }

        static int Main(string[] args)
        {
            // a pretend fix, so the administrator's helper can be tried without fixing anything
            Fixes.All.Add(new Fix { Id = "test.echo", Label = "Test", Admin = true, Run = s => { s("Halfway", 50); return new Done(true, "It heard you.", true); } });
            if (args.Length == 3 && args[0] == "--as-admin") return Admin.Child(args[1], args[2]);
            if (args.Length > 0 && args[0] == "--live") { var rest = new List<string>(args); rest.RemoveAt(0); return Live(rest.ToArray()); }

            var home = Path.Combine(Path.GetTempPath(), "diceboot-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Environment.SetEnvironmentVariable("DICEBOOT_HOME", home); Environment.SetEnvironmentVariable("DJP7_LOOK_FILE", Path.Combine(home, "look"));
            try
            {
                Try("Boot's opinions", Opinions); Try("the internet, link by link", Internet); Try("everything it offers exists", Offers);
                Try("new names", Names); Try("renaming, and back again", Renaming); Try("clearing out leftovers", Sweeping); Try("smaller pictures", Pictures); Try("what's using a file", Using); Try("arranging windows", Arranging);
                Try("the Oops list", OopsList); Try("words for Windows", Words_); Try("which version is newer", Versions); Try("the administrator's helper", Helper); Try("settings", Settings_);
                Try("whose is it", Whose); Try("a pretend G305", G305); Try("a pretend VIA keyboard", ViaBoard); Try("counting a mouse's reports", Reports); Try("getting software", GetSoftware); Try("who signed it", Signed); Try("the gear on this PC", ThisGear);
                Try("a look at this very PC", ThisPc); if (Environment.GetEnvironmentVariable("CI") == "true") Try("the startup list", StartupList);
            }
            finally { try { Directory.Delete(home, true); } catch { } }
            Console.WriteLine(failed == 0 ? "  All " + ran + " passed." : "  " + failed + " of " + ran + " failed."); return failed == 0 ? 0 : 1;
        }

        // ── the judging ──
        static string Id(List<Found> f) { return f.Count == 0 ? "" : f[0].Id + ":" + f[0].Level; }
        const double GB = Doctor.GB;
        static void Opinions()
        {
            Same(Id(Doctor.Cpu(9, "Chrome", 4, true)), "cpu-ok:good", "a quiet processor"); Same(Id(Doctor.Cpu(70, "Chrome", 62, true)), "busy:bad", "a hog"); Same(Doctor.Cpu(70, "Chrome", 40, true)[0].Fix, "app.close", "a hog can be closed"); Same(Doctor.Cpu(70, "Windows Update", 40, false)[0].Fix, null, "a piece of Windows can't"); Same(Id(Doctor.Cpu(95, "Chrome", 10, true)), "busy:warn", "busy with lots");
            Same(Id(Doctor.Memory(16 * GB, 8 * GB, 0.5, "")), "memory-ok:good", "enough memory"); Same(Id(Doctor.Memory(16 * GB, 0.5 * GB, 0.5, "Chrome")), "memory:bad", "no memory"); Same(Id(Doctor.Memory(16 * GB, 1.5 * GB, 0.5, "")), "memory:warn", "little memory"); Same(Doctor.Memory(4 * GB, 2 * GB, 0.5, "")[1].Id, "memory-small", "a small PC"); Same(Doctor.Memory(0, 0, 0, "").Count, 0, "no answer, no opinion");
            Same(Id(Doctor.Storage(500 * GB, 200 * GB, new string[0])), "space-ok:good", "room to spare"); Same(Id(Doctor.Storage(500 * GB, 3 * GB, new string[0])), "space:bad", "full"); Same(Id(Doctor.Storage(500 * GB, 30 * GB, new string[0])), "space:warn", "getting full"); Same(Id(Doctor.Storage(64 * GB, 15 * GB, new string[0])), "space:warn", "a small drive"); Same(Id(Doctor.Storage(500 * GB, 200 * GB, new[] { "WD" })), "drive-failing:bad", "a dying drive comes first");
            Same(Id(Doctor.Power(false, -1, 0.5, 0)), "power-ok:good", "just started"); Same(Id(Doctor.Power(false, -1, 20, 0)), "restart:bad", "never restarted"); Same(Id(Doctor.Power(true, 50, 1, 0)), "battery-worn:bad", "a worn battery"); Same(Id(Doctor.Power(false, 50, 1, 0)), "power-ok:good", "no battery, no opinion"); Same(Id(Doctor.Power(false, -1, 1, 4)), "sudden-off:warn", "sudden switch-offs");
            Same(Id(Doctor.Sounds(true, "Speakers", false, 0.5)), "sound-ok:good", "sound on"); Same(Id(Doctor.Sounds(true, "Speakers", true, 0.5)), "sound-muted:warn", "muted"); Same(Id(Doctor.Sounds(true, "Speakers", false, 0)), "sound-low:warn", "silent"); Same(Id(Doctor.Sounds(false, "Speakers", false, 0.5)), "sound-stopped:bad", "stopped"); Same(Id(Doctor.Sounds(true, "", false, 0)), "sound-none:warn", "no speakers");
            Same(Id(Doctor.Printer(0, true, 0, new string[0])), "printer-none:good", "no printer"); Same(Id(Doctor.Printer(2, true, 3, new string[0])), "printer-stuck:warn", "stuck"); Ok(Doctor.Printer(2, true, 1, new string[0])[0].Title.StartsWith("1 page is"), "one page is, not are"); Same(Id(Doctor.Printer(1, false, 0, new string[0])), "printer-stopped:bad", "printing stopped"); Same(Id(Doctor.Printer(1, true, 0, new[] { "HP" })), "printer-offline:info", "offline");
            Same(Id(Doctor.Display(true, false, "")), "graphics:bad", "no graphics driver"); Same(Id(Doctor.Display(false, false, "AMD")), "graphics-ok:good", "graphics"); Same(Id(Doctor.Devices(new[] { "Webcam" })), "devices:warn", "a broken device"); Same(Id(Doctor.Devices(new string[0])), "devices-ok:good", "devices");
            Same(Id(Doctor.Security(true, "Defender", true, true, true)), "security-ok:good", "safe"); Same(Id(Doctor.Security(false, "", true, true, true)), "antivirus:bad", "no antivirus"); Same(Id(Doctor.Security(null, "", true, true, true)), "security-ok:good", "Windows didn't say: no false alarm"); Same(Id(Doctor.Security(true, "Defender", false, true, true)), "antivirus-old:warn", "old list"); Same(Id(Doctor.Security(true, "Defender", true, false, true)), "firewall:bad", "no firewall");
            Same(Id(Doctor.Updates(false, false, false, 5, 26200)), "updates-ok:good", "up to date"); Same(Id(Doctor.Updates(true, false, false, 5, 26200)), "update-restart:warn", "waiting for a restart"); Same(Id(Doctor.Updates(false, true, false, 5, 26200)), "update-off:bad", "switched off"); Same(Id(Doctor.Updates(false, false, false, 90, 26200)), "update-old:warn", "none for ages"); Same(Id(Doctor.Updates(false, false, false, 5, 19045)), "windows-10:info", "Windows 10");
            Same(Id(Doctor.Apps(5, "", 0, 0)), "apps-ok:good", "apps fine"); Same(Id(Doctor.Apps(5, "Word", 4, 0)), "crasher:warn", "one keeps crashing"); Same(Id(Doctor.Apps(5, "", 0, 3)), "bluescreen:bad", "blue screens"); Same(Id(Doctor.Apps(18, "", 0, 0)), "startup:bad", "too many start");
            Same(Id(Doctor.Clock(3)), "clock-ok:good", "the clock is right"); Same(Id(Doctor.Clock(-200)), "clock:warn", "a bit slow"); Same(Id(Doctor.Clock(90000)), "clock:bad", "a day fast"); Ok(Doctor.Clock(90000)[0].Title.EndsWith("fast"), "fast is fast"); Same(Id(Doctor.Clock(null)), "clock-ok:good", "no internet, no false alarm");
            Same(Doctor.Score(new List<Found>()), 100, "nothing wrong is 100"); Same(Doctor.Score(new[] { new Found { Level = "bad" }, new Found { Level = "warn" }, new Found { Level = "info" } }), 76, "one bad, one so-so"); var many = new List<Found>(); for (int i = 0; i < 30; i++) many.Add(new Found { Level = "bad" }); Same(Doctor.Score(many), 5, "never below 5");
        }

        static void Internet()
        {
            Func<NetFacts, string> at = n => Id(Doctor.Internet(n));
            Same(at(new NetFacts { Plugged = true, Router = true, Ping = true, Names = true, Web = true, Ms = 12 }), "net-ok:good", "all good"); Same(at(new NetFacts { HasWifi = true }), "net-off:bad", "not connected"); Same(at(new NetFacts { Plugged = true, Router = true }), "net-outside:bad", "the router's fault"); Same(at(new NetFacts { Plugged = true }), "net-router:bad", "nothing answers");
            Same(at(new NetFacts { Plugged = true, Router = true, Ping = true }), "net-names:bad", "no names"); Same(at(new NetFacts { Plugged = true, Router = true, Ping = true, Names = true }), "net-web:bad", "no pages"); Same(at(new NetFacts { Plugged = true, Router = true, Ping = true, Names = true, WebDirect = true, Proxy = true }), "net-proxy:bad", "a dead proxy"); Same(at(new NetFacts { Plugged = true, SignIn = true }), "net-signin:bad", "a hotel");
            Same(at(new NetFacts { Plugged = true, Web = true, Signal = 20 }), "net-weak:warn", "a weak signal"); Same(at(new NetFacts { Plugged = true, Web = true, Ms = 400 }), "net-slow:warn", "a slow line"); Ok(Doctor.Internet(new NetFacts { HasWifi = false })[0].Title.Contains("cable"), "a PC without Wi-Fi hears about the cable");
        }

        /// <summary>Every button Boot can offer leads somewhere real.</summary>
        static void Offers()
        {
            var all = new List<Found>(); foreach (var b in new[] { true, false }) foreach (var n in new[] { 0.0, 1, 8, 30, 90, 700, 90000 })
                {
                    all.AddRange(Doctor.Cpu(n, "App", n, b)); all.AddRange(Doctor.Memory(16 * GB, n * GB / 50, 0.5, "App")); all.AddRange(Doctor.Storage(500 * GB, n * GB, b ? new[] { "D" } : new string[0])); all.AddRange(Doctor.Power(b, (int)n, n, (int)n)); all.AddRange(Doctor.Sounds(b, n > 5 ? "S" : "", n == 8, n)); all.AddRange(Doctor.Printer((int)n, b, (int)n, b ? new[] { "P" } : new string[0]));
                    all.AddRange(Doctor.Display(b, false, "")); all.AddRange(Doctor.Devices(b ? new[] { "A", "B" } : new string[0])); all.AddRange(Doctor.Security(b, "D", n > 5, n > 10, n > 40)); all.AddRange(Doctor.Updates(b, n == 1, n == 8, n, 19045)); all.AddRange(Doctor.Apps((int)n, "App", (int)n, (int)n)); all.AddRange(Doctor.Clock(n));
                }
            for (int i = 0; i < 256; i++) all.AddRange(Doctor.Internet(new NetFacts { Plugged = (i & 1) != 0, HasWifi = (i & 2) != 0, Router = (i & 4) != 0, Ping = (i & 8) != 0, Names = (i & 16) != 0, Web = (i & 32) != 0, WebDirect = (i & 64) != 0, Proxy = (i & 128) != 0 }));
            var places = (Dictionary<string, string>)typeof(Bridge).GetField("Places", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null); var bad = new HashSet<string>();
            foreach (var f in all)
            {
                if (f.Fix != null && f.Fix != "restart" && f.Fix != "app.close" && Fixes.Get(f.Fix) == null) bad.Add(f.Id + " offers a fix that isn't there: " + f.Fix); if (f.Fix != null && string.IsNullOrEmpty(f.Label)) bad.Add(f.Id + " has a button with nothing on it");
                if (f.Open != null && !Regex.IsMatch(f.Open, "^ms-settings:[a-z-]{0,60}$") && !places.ContainsKey(f.Open)) bad.Add(f.Id + " opens a page that isn't there: " + f.Open); if (f.Open != null && string.IsNullOrEmpty(f.OpenLabel)) bad.Add(f.Id + " opens a page without saying which"); if (f.Tool != null && string.IsNullOrEmpty(f.ToolLabel)) bad.Add(f.Id + " has a tool with no name");
                if (f.Level != "good" && f.Level != "info" && f.Fix == null && f.Open == null && f.Tool == null && f.Steps == null && f.Id != "net-slow" && f.Id != "bluescreen") bad.Add(f.Id + " says something's wrong and leaves you there"); if (f.Easy && (Fixes.Get(f.Fix) == null || Fixes.Get(f.Fix).Admin || !Fixes.Get(f.Fix).Undo)) bad.Add(f.Id + " isn't easy: it can't be undone, or needs an administrator");
            }
            Ok(all.Count > 300, "a good lot of findings to look at"); Same(string.Join("; ", bad), "", "every offer is real");
            var ids = new HashSet<string>(); foreach (var f in Fixes.All) { Ok(ids.Add(f.Id), f.Id + " is there once"); Ok(f.Run != null && !string.IsNullOrEmpty(f.Label), f.Id + " can run"); if (f.Id != "test.echo") Ok(!string.IsNullOrEmpty(f.Does) && !string.IsNullOrEmpty(f.Time), f.Id + " says what it does and how long it takes"); }
            foreach (var x in new[] { "ipconfig.exe", "netsh.exe", "w32tm.exe", "sfc.exe", "Dism.exe", "chkdsk.exe", "sc.exe", "shutdown.exe", "cmd.exe" }) Ok(File.Exists(Paths.Sys(x)), x + " is where Windows keeps it");
        }

        // ── files ──
        static Map Rule(params object[] kv) { var m = new Map(); for (int i = 0; i < kv.Length; i += 2) m[(string)kv[i]] = kv[i + 1]; return m; }
        static void Names()
        {
            Same(Files.NewName("IMG_2041.jpg", 0, 12, Rule("name", "Beach")), "Beach 01.jpg", "a new name for all"); Same(Files.NewName("a.jpg", 0, 1, Rule("name", "Beach")), "Beach.jpg", "one needs no number"); Same(Files.NewName("my photo.JPG", 0, 3, Rule("find", "PHOTO", "put", "pic")), "my pic.JPG", "find and put");
            Same(Files.NewName("cost.txt", 0, 1, Rule("find", "cost", "put", "$1")), "$1.txt", "a dollar is a dollar"); Same(Files.NewName("a.b.txt", 0, 1, Rule("find", ".", "put", "-")), "a-b.txt", "a dot is a dot, and the ending stays"); Same(Files.NewName("a.txt", 0, 1, Rule("before", "x ", "after", " y")), "x a y.txt", "before and after");
            Same(Files.NewName("HELLO there.txt", 0, 1, Rule("case", "title")), "Hello There.txt", "Capitals"); Same(Files.NewName("Ab.TXT", 0, 1, Rule("case", "lower")), "ab.TXT", "small letters"); Same(Files.NewName("a.txt", 0, 1, Rule("name", "../..\\win:dows?")), "....windows.txt", "a name can't climb out of its folder"); Same(Files.NewName("a.txt", 0, 1, Rule("find", "a", "put", "")), "a.txt", "never left with no name");
        }

        static void Renaming()
        {
            Fresh("renaming"); var files = new[] { Put("IMG_1.txt", "one"), Put("IMG_2.txt", "two"), Put("IMG_3.txt", "three") }; Files.PickToRename(files); var rule = Rule("name", "Beach"); var p = Files.PreviewRename(rule); Same((int)p.Num("change", 0), 3, "the preview says 3"); Ok(File.Exists(files[0]), "and changes nothing");
            Files.Rename(rule); Ok(File.Exists(Path.Combine(dir, "Beach 1.txt")) && !File.Exists(files[0]), "renamed"); Same(File.ReadAllText(Path.Combine(dir, "Beach 3.txt")), "three", "each kept what's in it"); Oops.Undo(Oops.List()[0].Str("id")); Ok(File.Exists(files[0]) && File.Exists(files[2]) && Directory.GetFiles(dir).Length == 3, "and back"); Same(File.ReadAllText(files[1]), "two", "the right names on the right files");
            // a name each other is using: 1 becomes 2, 2 becomes 3
            Fresh("swapping"); var a = Put("a 2.txt", "was 2"); var b = Put("a 1.txt", "was 1"); Files.PickToRename(new[] { a, b }); Files.Rename(Rule("name", "a")); Same(File.ReadAllText(b), "was 2", "they can trade names"); Oops.Undo(Oops.List()[0].Str("id")); Same(File.ReadAllText(b), "was 1", "and trade back");
            // someone else is using the name
            Fresh("clash"); a = Put("x.txt", "mine"); Put("y.txt", "theirs"); Files.PickToRename(new[] { a }); Ok(Says(() => Files.Rename(Rule("name", "y")), "same name"), "never over another file"); Same(File.ReadAllText(Path.Combine(dir, "y.txt")), "theirs", "which is untouched");
            // one is open: none change
            Fresh("open"); a = Put("p.txt"); b = Put("q.txt"); Files.PickToRename(new[] { a, b }); using (File.Open(b, FileMode.Open, FileAccess.Read, FileShare.None)) Ok(Says(() => Files.Rename(Rule("before", "new ")), "kept their names"), "one that won't move stops them all"); Ok(File.Exists(a) && File.Exists(b) && Directory.GetFiles(dir).Length == 2, "and all are as they were");
        }

        static void Sweeping()
        {
            Fresh("temp"); var old = DateTime.UtcNow.AddDays(-9); Action<string> age = f => { if (Directory.Exists(f)) { Directory.SetCreationTimeUtc(f, old); Directory.SetLastWriteTimeUtc(f, old); } else { File.SetCreationTimeUtc(f, old); File.SetLastWriteTimeUtc(f, old); } };
            var a = Put("old.tmp", "12345"); age(a); var b = Put("new.tmp"); var c = Put("deep\\down\\old.log", "123"); age(c); age(Path.Combine(dir, "deep\\down")); var lockd = Put("busy.tmp"); age(lockd); var made = Put("copied.tmp"); File.SetLastWriteTimeUtc(made, old);
            // a link to a folder outside: what's in there isn't ours
            var outside = Path.Combine(Paths.Home, "outside"); Directory.CreateDirectory(outside); var photo = Path.Combine(outside, "photo.jpg"); File.WriteAllText(photo, "precious"); age(photo); Shell.Run(Paths.Sys("cmd.exe"), "/d /c mklink /J \"" + Path.Combine(dir, "link") + "\" \"" + outside + "\"", 10); Ok(Directory.Exists(Path.Combine(dir, "link")), "a link to try");
            long freed = 0; int n = 0; using (File.Open(lockd, FileMode.Open, FileAccess.Read, FileShare.None)) Fixes.Sweep(dir, DateTime.UtcNow.AddDays(-2), ref freed, ref n, (t, p) => { });
            Ok(!File.Exists(a) && !File.Exists(c), "old ones go"); Ok(File.Exists(b), "new ones stay"); Ok(File.Exists(made), "just copied here counts as new"); Ok(File.Exists(lockd), "ones in use stay"); Ok(!Directory.Exists(Path.Combine(dir, "deep\\down")), "an emptied folder goes too"); Ok(File.Exists(photo), "and it never follows a link out"); Same(n, 2, "it counted right"); Same(freed, 8L, "and added up right"); Directory.Delete(Path.Combine(dir, "link"));
        }

        static void Pictures()
        {
            Fresh("pictures"); Func<string, int, int, ImageFormat, int, string> make = (name, w, h, kind, turn) => { var f = Path.Combine(dir, name); using (var b = new Bitmap(w, h)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.Tomato); if (turn > 0) { var p = (PropertyItem)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(PropertyItem)); p.Id = 0x112; p.Type = 3; p.Len = 2; p.Value = new byte[] { (byte)turn, 0 }; b.SetPropertyItem(p); } b.Save(f, kind); } return f; };
            Func<string, string> size = f => { using (var i = Image.FromFile(f)) return i.Width + "x" + i.Height; }; var big = make("big.jpg", 2000, 1000, ImageFormat.Jpeg, 0); var was = new FileInfo(big).Length; var o = Files.ShrinkOne(big, 800);
            Same(Path.GetFileName(o), "big (small).jpg", "its name"); Same(size(o), "800x400", "its size"); Same(new FileInfo(big).Length, was, "the original is untouched"); Same(Path.GetFileName(Files.ShrinkOne(big, 800)), "big (small) 2.jpg", "never over an old copy"); Same(Files.ShrinkOne(make("little.png", 90, 60, ImageFormat.Png, 0), 800), null, "small ones stay as they are");
            Same(size(Files.ShrinkOne(make("side.jpg", 1000, 500, ImageFormat.Jpeg, 6), 500)), "250x500", "a sideways photo comes out upright"); Same(Path.GetExtension(Files.ShrinkOne(make("clear.png", 1000, 500, ImageFormat.Png, 0), 500)), ".png", "a PNG stays one"); using (File.Open(big, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Ok(true, "it lets go of the file");
        }

        static void Using()
        {
            Fresh("using"); var f = Put("stuck.txt"); Same(Files.WhoUses(f).Items("using").Count, 0, "nobody is"); using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) { var u = Files.WhoUses(f).Items("using"); Same(u.Count, 1, "somebody is"); if (u.Count == 1) Same(((Map)u[0]).Str("exe"), Process.GetCurrentProcess().ProcessName, "and it's us"); Same(Files.WhoUses(dir).Items("using").Count, 1, "in the folder too"); }
        }

        /// <summary>With see-through windows of its own, moved to a place off the edge of the screen: yours stay where they are.</summary>
        static void Arranging()
        {
            var all = new List<System.Windows.Forms.Form>(); var area = new Rectangle(-6000, 100, 1200, 800); try
            {
                for (int i = 0; i < 3; i++) { var f = new System.Windows.Forms.Form { Text = "Test " + i, StartPosition = System.Windows.Forms.FormStartPosition.Manual, Bounds = new Rectangle(60 + i * 40, 60, 420, 320), ShowInTaskbar = false, Opacity = 0 }; f.Show(); all.Add(f); }
                var was = all.ConvertAll(f => f.Bounds); var ids = all.ConvertAll(f => f.Handle);
                foreach (var l in Windows_.Layouts) { double sum = 0; foreach (var s in l.Value) sum += s[2] * s[3]; Ok(Math.Abs(sum - 1) < 1e-9, l.Key + " fills the screen exactly"); }
                Same(Windows_.Place("two", ids, area), 2, "two spots, two windows"); Ok(all[0].Left <= -6000 && all[0].Left > -6020 && Math.Abs(all[0].Right + 5400) < 20 && Math.Abs(all[1].Right + 4800) < 20 && all[0].Top == 100, "left half and right half: " + all[0].Bounds + all[1].Bounds); Same(all[2].Bounds, was[2], "the third is left alone");
                Windows_.PutBack(); Same(all[0].Bounds, was[0], "back where it was"); Same(Windows_.Place("three", ids, area), 3, "three in a row"); Ok(Says(() => Windows_.Pin("12", true), "has closed"), "a window that's gone");
                Ok(Windows_.Pin(ids[0].ToInt64().ToString(), true).EndsWith("on top now."), "one stays on top"); Windows_.UnpinAll(); Ok(Windows_.Pin(ids[0].ToInt64().ToString(), false).EndsWith("back to normal."), "and doesn't");
            }
            finally { foreach (var f in all) f.Dispose(); }
        }

        static void OopsList()
        {
            Oops.Clear(); var id = Oops.Add("One", "note"); Same(Oops.List().Count, 1, "it's on the list"); Ok(!Oops.List()[0].Yes("can"), "no way back, no Undo"); Ok(Says(() => Oops.Undo(id), "can't be undone"), "and it says so"); Ok(Says(() => Oops.Undo("nope"), "isn't on the list"), "a made-up one"); for (int i = 0; i < 230; i++) Oops.Add("Number " + i, ""); Same(Oops.List().Count, 200, "it keeps the last 200"); Same(Oops.List()[0].Str("title"), "Number 229", "newest first");
            File.WriteAllText(Path.Combine(Paths.Home, "oops.json"), "{broken"); Same(Oops.List().Count, 0, "a broken file doesn't stop DiceBoot"); Oops.Add("After", ""); Same(Oops.List().Count, 1, "and it carries on");
        }

        // ── the rest ──
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CommandLineToArgvW(string line, out int n);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
        static void Words_()
        {
            foreach (var s in new[] { "plain", "two words", "", "a\"b", @"C:\end here\", @"tricky\""", @"\\server\share x\", "tab\there" }) { int n; var p = CommandLineToArgvW("x " + Shell.Quote(s), out n); Same(n, 2, "one word: " + s); if (n == 2) Same(Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, IntPtr.Size)), s, "read back"); LocalFree(p); }
            Same(Words.Size(0), "0 bytes", "nothing"); Same(Words.Size(3.2 * GB), (3.2).ToString("0.#") + " GB", "gigabytes"); Same(Words.Count(1, "file"), "1 file", "one"); Same(Words.Count(2, "copy", "copies"), "2 copies", "two"); Same(Words.List(new[] { "a", "b", "c" }), "a, b and c", "a list"); Same(Words.Ago(TimeSpan.FromHours(26)), "26 hours", "a while"); Same(Words.Ago(TimeSpan.FromDays(3)), "3 days", "days");
            var r = Shell.Run(Paths.Sys("cmd.exe"), "/d /c echo hello& exit 3", 10); Same(r.Code, 3, "it hears how a program ended"); Same(r.Out.Trim(), "hello", "and what it said"); var t = Stopwatch.StartNew(); Ok(Shell.Run(Paths.Sys("ping.exe"), "-n 30 127.0.0.1", 1).TimedOut && t.Elapsed.TotalSeconds < 9, "and gives up on one that hangs");
        }
        static void Versions() { Ok(Shelf.Newer("1.10.0", "1.9.9"), "10 is more than 9"); Ok(!Shelf.Newer("1.2.3", "1.2.3"), "the same isn't newer"); Ok(!Shelf.Newer("1.2.3", "2.0.0"), "older isn't newer"); Ok(Shelf.Newer("1.0.1", null), "anything beats nothing"); Ok(Says(() => Shelf.Get("..\\x"), "doesn't know"), "only apps on the shelf"); var ids = new HashSet<string>(); foreach (var a in Shelf.Apps) Ok(ids.Add(a.Id) && Regex.IsMatch(a.Folder, @"^\.[a-z-]+$") && Regex.IsMatch(a.Repo, "^dpatel7-dev/[A-Za-z-]+$"), a.Id + " has a home"); }
        static void Helper()
        {
            Same(Admin.Child("nothing", "DiceBoot-" + new string('a', 32)), 2, "a fix that doesn't exist"); Same(Admin.Child("dns.flush", "DiceBoot-" + new string('a', 32)), 2, "one that needs no administrator"); Same(Admin.Child("test.echo", "evil"), 2, "a pipe that isn't DiceBoot's"); Same(Admin.Child("test.echo", @"..\DiceBoot-" + new string('a', 32)), 2, "nor one like it");
            var heard = new List<string>(); var d = Admin.Run(Fixes.Get("test.echo"), (t, n) => heard.Add(t + n), false); if (Admin.IsOne) { Ok(d.Ok && d.Restart, "it did it"); Same(d.Said, "It heard you.", "its words came back"); Ok(heard.Contains("Halfway50"), "and how it was going"); } else { Ok(!d.Ok, "without an administrator it does nothing"); Same(d.Said, "This fix needs an administrator.", "and says why"); }
        }
        static void Settings_() { Settings.Set("calm", true); Ok(Settings.All().Yes("calm"), "it remembers"); File.WriteAllText(Path.Combine(Paths.Home, "settings.json"), "???"); Same(Settings.All().Count, 0, "a broken file is a fresh start"); Same(Settings.Look, "auto", "like Windows at first"); Settings.SetLook("dark"); Ok(Settings.Look == "dark" && Settings.Dark, "dark"); Ok(Says(() => Settings.SetLook("pink"), "auto, light or dark"), "only looks that exist"); var m = Json.Read("{\"a\":{\"b\":[1,\"x\"]},\"n\":2.5}"); Same(m.Sub("a").Items("b").Count, 2, "lists in things"); Same(m.Num("n", 0), 2.5, "numbers"); Same(Json.Read("[1]").Count, 0, "not a thing"); }

        // ── my gear ──
        static void Whose()
        {
            Func<int, int, string, string> at = (v, p, n) => { var m = Gear.MakerOf(v, p, n); return m == null ? "" : m.Id + "/" + m.App; };
            Same(at(0x046d, 0xc53f, "G305 LIGHTSPEED Wireless Gaming Mouse"), "logitech/ghub", "a G305 wants G HUB"); Same(at(0x046d, 0xb034, "MX Master 3S"), "logitech/options", "an MX Master wants Options+"); Same(at(0x362d, 0x1700, "Keyboard"), "montech/montech", "the MKey PRO, by its number"); Same(at(0x258a, 0x010c, "Montech MKey TKL"), "montech/montech", "a Montech, by its name");
            Same(at(0x258a, 0x010c, "Gaming Keyboard"), "", "one that won't say isn't guessed at"); Same(Gear.MakerOf(0x258a, 0x010c, "Gaming Keyboard", "montech").App, "montech", "until you say"); Same(Gear.MakerOf(0x258a, 1, "Office Keyboard", "logitech").App, "options", "whichever you say"); Same(at(0x1532, 0x84, "Razer DeathAdder V2"), "razer/razer", "Razer"); Same(at(0, 0, "Speakers (Logitech G560 Gaming Speaker)"), "logitech/ghub", "speakers, by name"); Same(at(0x0fd9, 0x86, "Cam Link 4K"), "elgato/camerahub", "Elgato has a few");
            Func<string, int[], string> kind = (n, u) => { var l = new List<HidPath>(); for (int i = 0; i < u.Length; i += 2) l.Add(new HidPath { Page = u[i], Usage = u[i + 1] }); return Gear.KindOf(l, n); };
            Same(kind("", new[] { 1, 2, 1, 6 }), "mouse", "a gaming mouse is a mouse first"); Same(kind("", new[] { 1, 6, 1, 2 }), "keyboard", "a keyboard is a keyboard first"); Same(kind("MKey TKL", new[] { 1, 2 }), "keyboard", "its name settles it"); Same(kind("", new[] { 0x0d, 5, 1, 2 }), "", "a laptop's touchpad isn't gear"); Same(kind("", new[] { 1, 5 }), "controller", "a controller");
            Same(RateTest.IdIn(@"\\?\HID#VID_046D&PID_C53F&MI_00#8&1"), "046d:c53f", "a USB address"); Same(RateTest.IdIn(@"\\?\hid#{00001812-0000-1000-8000-00805f9b34fb}_dev_vid&02046d_pid&b034_rev&0011"), "046d:b034", "a Bluetooth one"); Same(RateTest.IdIn(@"\\?\ACPI#PNP0303"), "", "one with no number");
            Same(Hid.Text(System.Text.Encoding.Unicode.GetBytes("MKey  TKL\0rubbish")), "MKey TKL", "names end where they end");
            foreach (var m in Gear.Makers) Ok(m.App == null || Gear.App(m.App) != null, m.Id + "'s app exists"); foreach (var a in Gear.Apps) { Ok(a.Page.StartsWith("https://") && new Regex(a.Installed) != null, a.Id + " has a safe page"); if (a.Url != null) Ok(a.Url.StartsWith("https://") && (!string.IsNullOrEmpty(a.Signer) || a.Sha != null && a.Sha.Length == 64), a.Id + "'s file is checked before it opens"); if (a.Pages != null) foreach (var p in a.Pages) Ok(p.StartsWith("https://"), a.Id + "'s list"); }
        }

        /// <summary>A G305 made of words: it answers the way the real one does (feature numbers and layouts from Solaar and libratbag).</summary>
        class FakeMouse : ILine
        {
            static readonly int[] Has = { 0, 1, 5, 0x1000, 0x2201, 0x8060, 0x8100 }; public int Dpi = 800, Ms = 1, Mode = 1, Writes; public bool Gone, Noisy = true, Stubborn; readonly Queue<byte[]> says = new Queue<byte[]>();
            public bool Short { get { return true; } } public void Dispose() { }
            public void Say(byte[] m)
            {
                if (m.Length != 7 && m.Length != 20) throw new Exception("a wrong length"); if (Noisy) says.Enqueue(new byte[] { 0x11, 1, 3, 0, 9, 9, 9 }); if (Gone) { says.Enqueue(new byte[] { 0x10, 1, 0x8f, m[2], m[3], 9, 0 }); return; }
                var a = new byte[20]; a[0] = 0x11; a[1] = m[1]; a[2] = m[2]; a[3] = m[3]; int f = m[2] < Has.Length ? Has[m[2]] : -1, w = m[3] >> 4; Action<int[]> put = b => { for (int i = 0; i < b.Length; i++) a[4 + i] = (byte)b[i]; };
                if (f == 0 && w == 0) put(new[] { Math.Max(0, Array.IndexOf(Has, m[4] << 8 | m[5])) }); else if (f == 5 && w == 0) put(new[] { 20 }); else if (f == 5 && w == 1) { var n = "G305 Lightspeed Mouse"; for (int i = 0; i < 16 && m[4] + i < 20; i++) a[4 + i] = (byte)n[m[4] + i]; } else if (f == 5 && w == 2) put(new[] { 3 });
                else if (f == 0x1000) put(new[] { 70, 50, 0 }); else if (f == 0x2201 && w == 1) put(new[] { 0, 0, 200, 0xe0, 50, 0x2e, 0xe0, 0, 0 }); else if (f == 0x2201 && w == 2) put(new[] { 0, Dpi >> 8, Dpi & 255, 3, 0x20 }); else if (f == 0x2201 && w == 3) { Writes++; if (Mode == 2 && !Stubborn) Dpi = m[5] << 8 | m[6]; }
                else if (f == 0x8060 && w == 0) put(new[] { 0x8b }); else if (f == 0x8060 && w == 1) put(new[] { Ms }); else if (f == 0x8060 && w == 2) { Writes++; if (Mode == 2) Ms = m[4]; } else if (f == 0x8100 && w == 2) put(new[] { Mode }); else if (f == 0x8100 && w == 1) { Writes++; Mode = m[4]; }
                else a = new byte[] { 0x11, m[1], 0xff, m[2], m[3], 7, 0 }; says.Enqueue(a);
            }
            public byte[] Hear(int ms) { return says.Count > 0 ? says.Dequeue() : null; }
        }
        static void G305()
        {
            var m = new FakeMouse(); var l = new Logitech(m, 1); var f = l.Look(true); Same(f.Name, "G305 Lightspeed Mous", "its name, in two goes"); Same(f.Type, 3, "a mouse"); Same(f.Battery, 70, "its battery"); Ok(!f.Charging, "not charging"); Same(f.Dpi, 800, "its speed"); Same(f.Dpis[0], 200, "from"); Same(f.Dpis[f.Dpis.Count - 1], 12000, "to"); Same(f.Dpis[1], 250, "in fifties"); Same(string.Join(",", f.Rates), "1000,500,250,125", "how often it can report"); Same(f.Rate, 1000, "and does"); Ok(f.Onboard, "its own memory is in charge"); Same(m.Writes, 0, "looking changes nothing");
            Same(l.SetDpi(1630), 1650, "the nearest it can do"); Same(m.Mode, 2, "the computer took charge"); Same(m.Dpi, 1650, "and it's faster"); Same(l.SetDpi(99999), 12000, "never past the end"); Same(l.SetRate(500), 500, "half as often"); Same(m.Ms, 2, "every 2 ms"); Ok(Says(() => l.SetRate(333), "can't report that often"), "only what it can do"); Ok(Says(() => l.SetRate(0), "can't report that often"), "nor nothing"); l.TakeCharge(false); Same(m.Mode, 1, "and handed back");
            m.Stubborn = true; Ok(Says(() => l.SetDpi(400), "G HUB"), "it says so when a change doesn't stick"); m.Gone = true; Ok(l.Look(true).Asleep, "asleep isn't an error"); Ok(Says(() => l.SetDpi(400), "asleep"), "but it can't be changed then"); Same(Logitech.Volts(4200), 100, "full"); Same(Logitech.Volts(3811), 50, "half"); Same(Logitech.Volts(3000), 0, "empty"); Ok(Logitech.Volts(3900) > 60 && Logitech.Volts(3900) < 70, "in between");
        }
        class FakeVia : ILine
        {
            public int Version = 12, Only = 3, Saved; public byte[] Now = { 0, 120, 5, 100, 30, 255 }; readonly Queue<byte[]> says = new Queue<byte[]>(); public bool Short { get { return false; } } public void Dispose() { }
            public void Say(byte[] m)
            {
                if (m.Length != 33 || m[0] != 0) throw new Exception("a wrong length"); var a = (byte[])m.Clone(); if (m[1] == 1) { a[2] = (byte)(Version >> 8); a[3] = (byte)Version; } else if (m[2] != Only) a[1] = 0xff; else if (m[1] == 8) { a[4] = Now[m[3]]; if (m[3] == 4) a[5] = Now[5]; } else if (m[1] == 7) { Now[m[3]] = m[4]; if (m[3] == 4) Now[5] = m[5]; } else if (m[1] == 9) Saved++; says.Enqueue(a);
            }
            public byte[] Hear(int ms) { return says.Count > 0 ? says.Dequeue() : null; }
        }
        static void ViaBoard()
        {
            var k = new FakeVia(); var v = new Via(k); var l = v.Look(); Same(l.Num("bright", 0), 120.0, "how bright"); Same(l.Num("effect", 0), 5.0, "which pattern"); Same(l.Num("hue", 0), 30.0, "which colour"); Same(k.Saved, 0, "looking saves nothing"); l = v.Put("bright", 300, 0); Same(l.Num("bright", 0), 255.0, "as bright as it goes"); v.Put("colour", 170, 200); Same((int)k.Now[4], 170, "a new colour"); Same((int)k.Now[5], 200, "and how strong"); Same(k.Saved, 2, "and it remembers"); Ok(Says(() => v.Put("nonsense", 1, 1), "can't do that"), "nothing else");
            k.Only = 1; l = new Via(k).Look(); Ok(!l.Yes("colour") && !l.ContainsKey("hue"), "plain white lights have no colour"); Ok(Says(() => new Via(k).Put("colour", 1, 1), "can't do that"), "and can't be given one"); k.Only = 9; Ok(new Via(k).Look() == null, "no lights"); k.Version = 9; Ok(new Via(k).Look() == null, "an older keyboard is left alone");
        }
        static void Reports()
        {
            var m = new RateMeter(); double t = 0; var r = new Random(7); for (int i = 0; i < 3000; i++) { t += 0.001 + (r.NextDouble() - 0.5) * 0.0006; m.Add(t); } Ok(Math.Abs(m.Now - 1000) < 40, "1000 a second: " + m.Now); Ok(Math.Abs(m.Average - 1000) < 40, "on average too"); Same(RateMeter.Nearest(m.Peak), 1000, "the number on the box"); t += 3; for (int i = 0; i < 200; i++) { t += 0.008; m.Add(t); } Ok(Math.Abs(m.Now - 125) < 10, "a rest isn't counted: " + m.Now); Same(new RateMeter().Now, 0.0, "nothing yet"); Same(RateMeter.Nearest(470), 500, "nearly"); Same(RateMeter.Nearest(20), 0, "too few to say");
        }
        static void GetSoftware()
        {
            var montech = "<div><a title=\"MKey Card\" href=\"https://www.montechpc.com/pdf/39/Card.pdf\"><span>MKey Card.pdf</span></a><a title='MKeyfullsizecore' href='https://www.montechpc.com/download/394283'><i class=x></i> <span>MKeyfullsizecore.zip</span></a><a title=\"ANSI_MKey PRO\" href=\"https://www.montechpc.com/download/365065\"><span>VIA JSON_ANSI</span></a><a href=\"/download/759203\"><span>QMK BIN_ANSI</span></a><a href=\"/download/759833\">Bluetooth5.2 Firmware Updater</a><a href=\"/download/759834\">Bluetooth5.2 KFW_ANSI &amp; ISO</a><script>'<a href=\"/download/1\">x</a>'</script></div>";
            var l = MakerPage.Read(montech, new Uri("https://www.montechpc.com/mkey")); Same(string.Join("|", l.ConvertAll(f => f.Name)), "MKeyfullsizecore.zip|VIA JSON_ANSI", "Montech's page: the software, and never the firmware");
            var womier = "<a href=\"https://cdn.shopify.com/s/files/1/Womier_WK61_V1_Setup_V1.0.exe?v=1\"><h3>W-K61 V1</h3> Download</a><h3>S-K80</h3><a href=\"https://cdn.shopify.com/s/files/1/Womier_SK80_Driver_V1.0.rar?v=17\">Download</a><a href=\"https://www.dropbox.com/scl/fi/3o/Womier-SK80-PRO-Driver-1.0.0.0.exe?rlkey=a&amp;st=b&amp;dl=0\">SK80 PRO Download</a><a href=\"https://drive.google.com/file/d/16u6r4rBCDoMQ8WAAwmn3Y/view?usp=drive_link\">WD75 HE Download</a><a href=\"https://hub.example.com/\">L80 Web-Based Driver</a><a href=\"http://cdn.example.com/old.exe\">Old</a><a href=\"https://cdn.shopify.com/x_1.exe\">latest VIA support(For Mac)</a><a href=\"/pages/softwares\">Software</a>";
            l = MakerPage.Read(womier, new Uri("https://womierkeyboard.com/pages/softwares")); Same(string.Join("|", l.ConvertAll(f => f.Name)), "W-K61 V1|Womier SK80|SK80 PRO|WD75 HE|L80 (in your browser)", "Womier's: a name for each, even under a plain Download"); Same(l[4].Kind, "web", "one for the browser");
            Same(MakerPage.For("Womier SK80", l), 1, "the SK80's"); Same(MakerPage.For("WOMIER SK80 PRO", l), 2, "the PRO's, not the plain one's"); Same(MakerPage.For("Womier SK80 MAX", l), -1, "a model that isn't there isn't guessed at"); Same(MakerPage.For("Gaming Keyboard", l), -1, "nor one that won't say"); Same(MakerPage.For("Womier SK75", new List<SoftFile> { new SoftFile { Name = "K75" }, new SoftFile { Name = "K66" } }), -1, "an SK75 isn't a K75"); Same(MakerPage.For("Gaming Keyboard", l.GetRange(0, 1)), 0, "one for all of them is the one");
            var m = new List<SoftFile> { new SoftFile { Name = "MKey, full size" }, new SoftFile { Name = "MKey TKL" } }; Same(MakerPage.For("Montech MKey TKL", m), 1, "the TKL's"); Same(MakerPage.For("Montech MKey", m), -1, "or you pick");
            l = MakerPage.Read("<h4>K75 Pro</h4><p><a href='https://drive.google.com/file/d/1BcwxjgWaHjUK_Z/view'>DOWNLOAD</a><a href='/blogs/software/epomaker-he60-driver'>Read more</a>", new Uri("https://epomaker.com/blogs/software"), new Regex("^/blogs/software/[a-z0-9-]+$")); Same(l[0].Name, "K75 Pro", "the words above it"); Same(l[1].Kind + " " + l[1].Name, "page Epomaker HE60", "one that's a page further");
            Same(MakerPage.Straight("https://drive.google.com/file/d/16u6r4rBCDoMQ8WAAwmn3Y/view?usp=x"), "https://drive.usercontent.google.com/download?id=16u6r4rBCDoMQ8WAAwmn3Y&export=download&confirm=t", "Google Drive"); Same(MakerPage.Straight("https://www.dropbox.com/scl/fi/3o/a.exe?rlkey=a&st=b&dl=0"), "https://www.dropbox.com/scl/fi/3o/a.exe?rlkey=a&st=b&dl=1", "Dropbox"); Same(MakerPage.Straight("https://a.com/b.exe"), "https://a.com/b.exe", "and plain ones");
            var u = new Uri("https://a.com/x/my%20file.exe?v=1"); Same(Fetch.NameOf(null, u), "my file.exe", "a name from the address"); Same(Fetch.NameOf("attachment; filename=\"..\\..\\evil.exe\"", u), "evil.exe", "a name can't lead out of the folder"); Same(Fetch.NameOf("attachment; filename*=UTF-8''%E9%94%AE.exe", u), "\u952e.exe", "Chinese names"); Same(Fetch.Clean("con.exe"), "software.exe", "nor be one Windows keeps"); Same(Fetch.Far(12000000, 48100000), "Downloading, 12 of 48 MB", "how far");
            Fresh("get"); File.WriteAllBytes(Path.Combine(dir, "a"), new byte[] { 77, 90, 0, 0 }); Same(Fetch.What(Path.Combine(dir, "a")), ".exe", "a program, whatever it's called"); Same(Fetch.What(Put("b", " <!DOCTYPE html><html>")), "page", "a page isn't a download"); Same(Fetch.What(Put("c", "{\"a\":1}")), ".json", "a layout file");
            Func<string, string[], string> zip = (n, names) => { var f = Path.Combine(dir, n); using (var z = new System.IO.Compression.ZipArchive(File.Create(f), System.IO.Compression.ZipArchiveMode.Create)) foreach (var x in names) using (var s = z.CreateEntry(x).Open()) s.Write(new byte[] { 77, 90 }, 0, 2); return f; };
            Same(Path.GetFileName(Fetch.Unpack(zip("one.zip", new[] { "K75/unins000.exe", "K75/firmware.exe", "K75/app.exe", "K75/deep/Womier K75 Setup.exe", "read.txt" }), Path.Combine(dir, "one"))), "Womier K75 Setup.exe", "the installer in an archive"); Same(Fetch.Unpack(zip("two.zip", new[] { "K75.json" }), Path.Combine(dir, "two")), null, "or none"); Ok(Says(() => Fetch.Unpack(zip("bad.zip", new[] { "../../out.exe" }), Path.Combine(dir, "bad")), "isn't made properly"), "an archive can't write anywhere else");
            Func<int, bool, bool, Map> end = (c, had, have) => Software.Ended(c, "X", had, have, () => { }); Ok(end(0, false, true).Yes("ok") && end(0, false, true).Str("said") == "X is installed.", "done"); Ok(end(3010, false, true).Str("said").Contains("Restart"), "done, after a restart"); Ok(!end(1603, false, false).Yes("ok"), "a failure is a failure"); Ok(!end(1603, true, true).Yes("ok"), "also when the old one is still there"); Ok(end(1602, false, false).Str("said").Contains("cancelled"), "or cancelled");
            Ok(Says(() => Gear.Install("nope", 0, t => { }), "doesn't know that app"), "only what's on the list"); Ok(Says(() => Gear.Install("via", 0, t => { }), "nothing to download"), "and only what can be fetched"); Ok(Says(() => Gear.Install("womier", 0, t => { }), "Pick which one"), "nothing before you've picked"); Ok(Says(() => Gear.Run("womier"), "Download it again"), "nothing opens that wasn't checked"); Ok(Says(() => Fetch.File_("http://a.com/a.exe", dir, t => { }, new Stop_()), "isn't a safe one"), "only safe addresses");
        }
        static void Signed()
        {
            string by; var dll = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WebView2Loader.dll"); Same(Trust.Look(dll, out by), "signed", "Microsoft's file is signed"); Ok(by.StartsWith("Microsoft"), "by Microsoft: " + by); Same(Trust.Look(System.Reflection.Assembly.GetExecutingAssembly().Location, out by), "none", "this one isn't");
            Fresh("signed"); var b = File.ReadAllBytes(dll); b[b.Length / 2] ^= 1; var f = Path.Combine(dir, "changed.dll"); File.WriteAllBytes(f, b); Same(Trust.Look(f, out by), "bad", "one byte changed is noticed"); Trust.FromWeb(f, "https://a.com/x"); Ok(Shell.Run(Paths.PowerShell, "-NoProfile -Command \"Get-Content -LiteralPath '" + f + "' -Stream Zone.Identifier\"", 30).Out.Contains("ZoneId=3"), "Windows knows it's from the internet");
        }

        /// <summary>With --live: the makers' real websites. Not part of the usual tests, because websites have bad days.</summary>
        static int Live(string[] what)
        {
            var home = Path.Combine(Path.GetTempPath(), "diceboot-live"); Environment.SetEnvironmentVariable("DICEBOOT_HOME", home); Directory.CreateDirectory(home); Action<string> say = t => { if (!t.StartsWith("Downloading")) Console.WriteLine("      " + t); };
            foreach (var a in Gear.Apps) if (a.Pages != null) Try("live: " + a.Name, () => { var l = Software.Look(a); Console.WriteLine("    " + a.Id + ": " + l.Count + " files. " + string.Join(" | ", l.ConvertAll(f => f.Name + (f.Kind == "file" ? "" : " [" + f.Kind + "]")))); Ok(l.Count > 0, a.Id + " has files" + (l.Count > 0 ? "" : ". " + Software.Why)); });
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return failed;
            Action<string, string> get = (id, device) => Try("live: a " + device, () => { var a = Gear.App(id); var n = (int)Software.Files(a, device).Num("sure", -1); Ok(n >= 0, "it knows which one a " + device + " needs"); var r = Software.Get(a, n, say); Console.WriteLine("    " + Json.Write(r)); Ok(r.Yes("ready"), device + ": downloaded, checked, ready to open"); });
            get("montech", "Montech MKey TKL"); get("womier", "Womier SK80"); get("womier", "Womier M87 Pro"); get("womier", "Womier M90"); get("rk", "RK Keyboard");
            Try("live: Montech's zip", () => { var a = Gear.App("montech"); var l = Software.Look(a); Software.Files(a, ""); var r = Software.Get(a, l.FindIndex(f => f.Name == "MKey, full size"), say); Console.WriteLine("    " + Json.Write(r)); Ok(r.Yes("ready"), "full size too"); });
            if (Array.IndexOf(what, "ghub") >= 0) Try("live: a G HUB that broke halfway", () =>
            {
                var a = Gear.App("ghub"); Action look = () => Console.WriteLine("    installed " + Gear.Installed(a) + ", broken " + Gear.Broken(a)); Ok(Software.Get(a, 0, say).Yes("ok"), "G HUB goes on"); look(); Ok(Gear.Installed(a) && !Gear.Broken(a), "and is whole");
                foreach (var updater in new[] { true, false })
                {
                    foreach (var n in new[] { "lghub", "lghub_agent", "lghub_system_tray" }) foreach (var p in System.Diagnostics.Process.GetProcessesByName(n)) try { p.Kill(); p.WaitForExit(3000); } catch { } if (!updater) { Shell.Run(Paths.Sys("sc.exe"), "stop LGHUBUpdaterService", 20); foreach (var p in System.Diagnostics.Process.GetProcessesByName("lghub_updater")) try { p.Kill(); } catch { } System.Threading.Thread.Sleep(3000); }
                    foreach (var n in new[] { "lghub.exe", "lghub_agent.exe" }) File.Delete(Path.Combine(@"C:\Program Files\LGHUB", n)); if (!updater) File.Delete(@"C:\Program Files\LGHUB\lghub_updater.exe"); look();
                    Ok(!Gear.Installed(a) && Gear.Broken(a), "half of it isn't an install"); Ok(!Software.Get(a, 0, say).Yes("ok"), "and DiceBoot says so"); var r = Gear.Fresh("ghub", say); Console.WriteLine("    " + Json.Write(r)); look(); Ok(r.Yes("ok") && Gear.Installed(a) && Checks.Running("LGHUBUpdaterService") == true, "cleaned out and installed new" + (updater ? "" : ", even without its uninstaller")); Ok(File.Exists(Path.Combine(GHub.Copy, "settings.db")), "with a copy of its settings");
                }
            });
            foreach (var id in what) if (id != "ghub") Try("live: really installing " + id, () => { var t = DateTime.UtcNow; var r = Software.Get(Gear.App(id), 0, say); Console.WriteLine("    " + Json.Write(r) + " after " + (int)(DateTime.UtcNow - t).TotalSeconds + " s"); Ok(r.Yes("ok") && Gear.Installed(Gear.App(id)), id + " is installed"); });
            Console.WriteLine(failed + " of " + ran + " failed."); return failed == 0 ? 0 : 1;
        }
        static void ThisGear()
        {
            var l = Gear.List(); foreach (var t in l) Ok(t.Str("id") != "" && t.Str("name") != "" && t.Str("kind") != "", "it has a name: " + t.Str("name")); Ok(Gear.Names().Count > 8, "makers to choose from"); var i = Inputs.Look(); Ok(i.Num("pointer", 0) >= 1 && i.Num("pointer", 0) <= 20, "the pointer has a speed"); Ok(Says(() => Inputs.Set("format c", 1, false), "doesn't have that"), "no other settings");
            RateTest.Start(m => { }, 1); System.Threading.Thread.Sleep(300); RateTest.Stop(); Ok(true, "the counting starts and stops"); Sound.All();
            if (Environment.GetEnvironmentVariable("CI") != "true") return; Oops.Clear(); int was = (int)i.Num("scroll", 3); Inputs.Set("scroll", was == 7 ? 5 : 7, true); Same((int)Inputs.Look().Num("scroll", 0), was == 7 ? 5 : 7, "scrolling changed"); Oops.Undo(Oops.List()[0].Str("id")); Same((int)Inputs.Look().Num("scroll", 0), was, "and back"); was = (int)i.Num("accel", 0); Inputs.Set("accel", 1 - was, false); Same((int)Inputs.Look().Num("accel", 9), 1 - was, "acceleration changed"); Inputs.Set("accel", was, false); var u = Fixes.Get("usb.awake").Run((t, n) => { }); Ok(u.Ok, "USB kept awake: " + u.Said);
        }

        /// <summary>The real checks, on whatever PC this is. They only look. What they find depends on the PC; that they answer doesn't.</summary>
        static void ThisPc()
        {
            var parts = new List<string> { "cpu", "memory", "storage", "power", "internet", "sound", "printer", "screen", "devices", "security", "updates", "apps", "clock" }; var told = new HashSet<string>(); var gate = new object(); Checks.Run(parts, m => { lock (gate) told.Add(m.Str("part")); foreach (var o in m.Items("found")) { var f = o as Map; Ok(f != null && f.Str("title") != "" && Regex.IsMatch(f.Str("level"), "^(bad|warn|info|good)$"), m.Str("part") + " makes sense"); } });
            foreach (var p in parts) Ok(told.Contains(p), p + " was looked at"); var pc = Checks.Pc(); Ok(pc.Count > 2, "it knows which PC this is"); Ok(Procs.List().Count > 0, "something is running"); foreach (var a in Procs.List()) Ok(a.Str("name") != "svchost" && a.Str("name") != "", "names people can read"); Ok(Startup.List() != null, "the startup list opens"); Ok(Shelf.List().Count == Shelf.Apps.Count, "the shelf"); Ok(Windows_.List() != null, "the open windows"); Ok(Says(() => Procs.Close("explorer", false), "part of Windows") || Process.GetProcessesByName("explorer").Length == 0, "Windows itself can't be closed");
        }
        static void StartupList()
        {
            const string run = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run"; Microsoft.Win32.Registry.SetValue(run, "DiceBootTest", "\"" + Paths.Sys("notepad.exe") + "\""); Func<Map> it = () => { foreach (var m in Startup.List()) if (m.Str("id").EndsWith("|DiceBootTest")) return m; return new Map(); };
            try { Ok(it().Yes("on"), "it starts by itself"); Startup.Set(it().Str("id"), false, true); Ok(!it().Yes("on"), "not any more"); Oops.Undo(Oops.List()[0].Str("id")); Ok(it().Yes("on"), "and again"); } finally { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) k.DeleteValue("DiceBootTest", false); }
        }
    }
}
