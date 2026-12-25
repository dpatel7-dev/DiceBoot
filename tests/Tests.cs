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

            var home = Path.Combine(Path.GetTempPath(), "diceboot-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Environment.SetEnvironmentVariable("DICEBOOT_HOME", home); Environment.SetEnvironmentVariable("DJP7_LOOK_FILE", Path.Combine(home, "look"));
            try
            {
                Try("Boot's opinions", Opinions); Try("the internet, link by link", Internet); Try("everything it offers exists", Offers);
                Try("new names", Names); Try("renaming, and back again", Renaming); Try("clearing out leftovers", Sweeping); Try("smaller pictures", Pictures); Try("what's using a file", Using); Try("arranging windows", Arranging);
                Try("the Oops list", OopsList); Try("words for Windows", Words_); Try("which version is newer", Versions); Try("the administrator's helper", Helper); Try("settings", Settings_);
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
