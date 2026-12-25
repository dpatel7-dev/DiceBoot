// Tools for files: what's taking up space, renaming a bunch, shrinking pictures, and what's using a file.
// The page never sends a path to change. It sends a number from a list DiceBoot made, or what to do with
// the files you picked in Windows' own Open window.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace DiceBoot
{
    public static class Files
    {
        // ── what's taking up space ──
        class Big { public string Path; public long Size; public bool Folder; public DateTime Used; }
        static List<Big> found = new List<Big>(); static readonly object gate = new object(); static volatile bool stop;
        const FileAttributes OnlyOnline = (FileAttributes)0x400000 | FileAttributes.Offline; // OneDrive files that aren't really here

        public static void StopLooking() { stop = true; }
        public static Map Space(Action<Map> tell)
        {
            stop = false; var top = new List<Big>(); long total = 0; int n = 0; var folders = new List<Big>(); var last = DateTime.UtcNow; var home = Paths.User;
            Action<string> progress = d => { if ((DateTime.UtcNow - last).TotalMilliseconds < 180) return; last = DateTime.UtcNow; tell(new Map { { "event", "space" }, { "where", d.Length > home.Length ? d.Substring(home.Length + 1) : "" }, { "bytes", total }, { "files", n } }); };
            Func<string, long> walk = null;
            walk = dir =>
            {
                long sum = 0; if (stop) return 0; progress(dir); FileSystemInfo[] all; try { all = new DirectoryInfo(dir).GetFileSystemInfos(); } catch { return 0; }
                foreach (var i in all)
                {
                    if (stop) break; if ((i.Attributes & FileAttributes.ReparsePoint) != 0 && (i.Attributes & FileAttributes.Directory) != 0 && !dir.StartsWith(Path.Combine(home, "OneDrive"), StringComparison.OrdinalIgnoreCase) && i.Name != "OneDrive") continue;
                    if ((i.Attributes & FileAttributes.Directory) != 0) { sum += walk(i.FullName); continue; }
                    var f = i as FileInfo; if (f == null || (f.Attributes & OnlyOnline) != 0) continue; long s; try { s = f.Length; } catch { continue; } sum += s; total += s; n++;
                    if (s > 50000000 && Mine(f.FullName)) { top.Add(new Big { Path = f.FullName, Size = s, Used = f.LastWriteTime }); if (top.Count > 400) { top.Sort((a, b) => b.Size.CompareTo(a.Size)); top.RemoveRange(120, top.Count - 120); } }
                }
                return sum;
            };
            try { foreach (var d in Directory.GetDirectories(home)) { if (stop) break; var i = new DirectoryInfo(d); if ((i.Attributes & FileAttributes.ReparsePoint) != 0 && i.Name.IndexOf("OneDrive", StringComparison.OrdinalIgnoreCase) < 0) continue; long s = walk(d); if (s > 10000000) folders.Add(new Big { Path = d, Size = s, Folder = true }); } } catch { }
            top.Sort((a, b) => b.Size.CompareTo(a.Size)); if (top.Count > 40) top.RemoveRange(40, top.Count - 40); folders.Sort((a, b) => b.Size.CompareTo(a.Size)); if (folders.Count > 8) folders.RemoveRange(8, folders.Count - 8);
            lock (gate) { found = new List<Big>(top); found.AddRange(folders); }
            var files = new List<Map>(); var dirs = new List<Map>();
            for (int k = 0; k < top.Count; k++) files.Add(new Map { { "n", k }, { "name", Path.GetFileName(top[k].Path) }, { "where", Where(top[k].Path) }, { "bytes", top[k].Size }, { "used", (DateTime.Now - top[k].Used).TotalDays } });
            for (int k = 0; k < folders.Count; k++) dirs.Add(new Map { { "n", top.Count + k }, { "name", Friendly(Path.GetFileName(folders[k].Path)) }, { "bytes", folders[k].Size } });
            return new Map { { "files", files }, { "folders", dirs }, { "total", total }, { "count", n }, { "stopped", stop }, { "bin", Fixes.Bin() } };
        }
        static string Where(string p) { var d = Path.GetDirectoryName(p); return d.Length > Paths.User.Length ? d.Substring(Paths.User.Length + 1) : "Your folder"; }
        static string Friendly(string n) { return n == "AppData" ? "What your apps saved" : n; }
        /// <summary>Only your own files are offered for the Recycle Bin: not what apps keep for themselves.</summary>
        public static bool Mine(string p) { var r = p.Substring(Math.Min(p.Length, Paths.User.Length)).TrimStart('\\'); return !r.StartsWith("AppData\\", StringComparison.OrdinalIgnoreCase) && !r.StartsWith("."); }

        static Big Item(int n) { lock (gate) { if (n < 0 || n >= found.Count) throw new Oh("That list is out of date. Look again."); return found[n]; } }
        public static Map Show(int n) { var b = Item(n); if (b.Folder) Shell.Open(b.Path); else Shell.Open(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + b.Path + "\""); return new Map { { "ok", true } }; }
        public static Map Bin(int n)
        {
            var b = Item(n); if (b.Folder) throw new Oh("DiceBoot only moves single files, not whole folders."); if (!File.Exists(b.Path)) return new Map { { "ok", true }, { "said", "That file is already gone." } };
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(b.Path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            Oops.Add("Moved " + Path.GetFileName(b.Path) + " to the Recycle Bin", Words.Size(b.Size) + ". To get it back, open the Recycle Bin, right-click it and choose Restore."); return new Map { { "ok", true }, { "said", Path.GetFileName(b.Path) + " is in the Recycle Bin. The space comes back when you empty it." } };
        }

        // ── renaming a bunch ──
        static List<string> renaming = new List<string>();
        public static Map PickToRename(string[] files) { lock (gate) renaming = new List<string>(files); return new Map { { "count", files.Length }, { "where", files.Length > 0 ? Path.GetFileName(Path.GetDirectoryName(files[0])) : "" } }; }

        /// <summary>The new name for one file. rule: find, put, before, after, number (true: 1, 2, 3), name (a new name for all), case (keep, lower, upper).</summary>
        public static string NewName(string old, int i, int of, Map rule)
        {
            var ext = Path.GetExtension(old); var n = Path.GetFileNameWithoutExtension(old); var all = rule.Str("name").Trim(); if (all != "") n = all;
            var find = rule.Str("find"); if (find != "") n = Regex.Replace(n, Regex.Escape(find), rule.Str("put").Replace("$", "$$"), RegexOptions.IgnoreCase);
            if (rule.Str("case") == "lower") n = n.ToLowerInvariant(); else if (rule.Str("case") == "upper") n = n.ToUpperInvariant(); else if (rule.Str("case") == "title") n = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(n.ToLower());
            n = rule.Str("before") + n + rule.Str("after"); if (rule.Yes("number") || (all != "" && of > 1)) n += " " + (i + 1).ToString(new string('0', Math.Max(1, of.ToString().Length)));
            foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c.ToString(), ""); n = n.Trim().TrimEnd('.'); return (n == "" ? Path.GetFileNameWithoutExtension(old) : n) + ext;
        }
        static List<string[]> Plan(Map rule, out int clash)
        {
            List<string> from; lock (gate) from = new List<string>(renaming); var r = new List<string[]>(); var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var mine = new HashSet<string>(from, StringComparer.OrdinalIgnoreCase); clash = 0;
            for (int i = 0; i < from.Count; i++) { var to = Path.Combine(Path.GetDirectoryName(from[i]), NewName(Path.GetFileName(from[i]), i, from.Count, rule)); bool bad = !taken.Add(to) || (File.Exists(to) && !mine.Contains(to)); if (bad) clash++; r.Add(new[] { from[i], to, bad ? "1" : "" }); }
            return r;
        }
        public static Map PreviewRename(Map rule)
        {
            int clash, change = 0; var l = new List<Map>(); foreach (var p in Plan(rule, out clash)) { bool same = p[0] == p[1]; if (!same) change++; if (l.Count < 200) l.Add(new Map { { "from", Path.GetFileName(p[0]) }, { "to", Path.GetFileName(p[1]) }, { "clash", p[2] != "" }, { "same", same } }); }
            return new Map { { "files", l }, { "clash", clash }, { "change", change } };
        }
        public static Map Rename(Map rule)
        {
            int clash; var plan = Plan(rule, out clash); if (clash > 0) throw new Oh("Two files would end up with the same name. Change the rule, or number them."); plan.RemoveAll(p => p[0] == p[1]); if (plan.Count == 0) return new Map { { "said", "Nothing to change." } };
            Swap(plan); var pairs = new List<object>(); foreach (var p in plan) pairs.Add(new[] { p[0], p[1] });
            Oops.Add("Renamed " + Words.Count(plan.Count, "file"), "In " + Path.GetFileName(Path.GetDirectoryName(plan[0][0])) + ".", "rename", new Map { { "pairs", pairs } }); lock (gate) renaming = new List<string>(); return new Map { { "said", "Renamed " + Words.Count(plan.Count, "file") + ". Changed your mind? It's in Oops." } };
        }
        /// <summary>Everything to a name nobody uses first, then to its new one, so a, b can become b, a. If one won't move, all go back.</summary>
        static void Swap(List<string[]> plan)
        {
            var done = new List<string[]>(); Action<string, string> mv = (a, b) => { File.Move(a, b); done.Add(new[] { a, b }); };
            try { var mid = new List<string>(); foreach (var p in plan) { var m = p[0] + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp"; mv(p[0], m); mid.Add(m); } for (int i = 0; i < plan.Count; i++) mv(mid[i], plan[i][1]); }
            catch (Exception e) { for (int i = done.Count - 1; i >= 0; i--) try { File.Move(done[i][1], done[i][0]); } catch { } throw new Oh("One of the files wouldn't be renamed, so they all kept their names. " + e.Message); }
        }
        public static string UndoRename(List<object> pairs)
        {
            var plan = new List<string[]>(); foreach (var o in pairs) { var p = o as object[]; if (p != null && p.Length == 2 && File.Exists((string)p[1]) && !File.Exists((string)p[0])) plan.Add(new[] { (string)p[1], (string)p[0] }); else if (p != null && p.Length == 2 && File.Exists((string)p[1])) plan.Add(new[] { (string)p[1], (string)p[0] }); }
            if (plan.Count == 0) throw new Oh("Those files have been moved or deleted since."); Swap(plan); return Words.Count(plan.Count, "file has its", "files have their") + " old " + (plan.Count == 1 ? "name" : "names") + " back.";
        }

        // ── shrinking pictures ──
        static List<string> pictures = new List<string>();
        public static Map PickPictures(string[] files) { long b = 0; foreach (var f in files) try { b += new FileInfo(f).Length; } catch { } lock (gate) pictures = new List<string>(files); return new Map { { "count", files.Length }, { "bytes", b } }; }
        public static Map Shrink(int side, Action<Map> tell)
        {
            List<string> l; lock (gate) l = new List<string>(pictures); if (l.Count == 0) throw new Oh("Pick some pictures first."); side = Math.Max(200, Math.Min(6000, side)); var made = new List<object>(); long before = 0, after = 0; int bad = 0, small = 0;
            for (int i = 0; i < l.Count; i++) { tell(new Map { { "event", "pictures" }, { "done", i }, { "of", l.Count } }); try { var o = ShrinkOne(l[i], side); if (o == null) { small++; continue; } made.Add(o); before += new FileInfo(l[i]).Length; after += new FileInfo(o).Length; } catch { bad++; } }
            if (made.Count > 0) Oops.Add("Made " + Words.Count(made.Count, "smaller picture"), "The originals are untouched.", "pictures", new Map { { "files", made } });
            var said = made.Count > 0 ? "Made " + Words.Count(made.Count, "smaller copy", "smaller copies") + " next to the originals: " + Words.Size(before) + " became " + Words.Size(after) + "." : "None of them needed shrinking."; if (bad > 0) said += " " + Words.Count(bad, "file") + " couldn't be opened as a picture."; if (small > 0 && made.Count > 0) said += " " + small + " were small enough already.";
            return new Map { { "said", said }, { "made", made.Count } };
        }
        /// <summary>A smaller copy beside the original, turned the right way up. null: it's already that small.</summary>
        public static string ShrinkOne(string file, int side)
        {
            using (var data = new MemoryStream(File.ReadAllBytes(file))) using (var img = Image.FromStream(data, false, true))
            {
                if (Array.IndexOf(img.PropertyIdList, 0x112) >= 0) { var o = img.GetPropertyItem(0x112).Value[0]; var t = o == 3 ? RotateFlipType.Rotate180FlipNone : o == 6 ? RotateFlipType.Rotate90FlipNone : o == 8 ? RotateFlipType.Rotate270FlipNone : RotateFlipType.RotateNoneFlipNone; if (t != RotateFlipType.RotateNoneFlipNone) { img.RotateFlip(t); } }
                double k = (double)side / Math.Max(img.Width, img.Height); if (k >= 1) return null; int w = Math.Max(1, (int)Math.Round(img.Width * k)), h = Math.Max(1, (int)Math.Round(img.Height * k)); bool png = Path.GetExtension(file).ToLowerInvariant() == ".png";
                using (var b = new Bitmap(w, h, png ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(b)) using (var a = new ImageAttributes()) { if (!png) g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.SmoothingMode = SmoothingMode.HighQuality; a.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(img, new Rectangle(0, 0, w, h), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, a); }
                    var stem = Path.Combine(Path.GetDirectoryName(file), Path.GetFileNameWithoutExtension(file) + " (small)"); var ext = png ? ".png" : ".jpg"; var to = stem + ext; for (int i = 2; File.Exists(to); i++) to = stem + " " + i + ext;
                    if (png) b.Save(to, ImageFormat.Png); else { ImageCodecInfo jpg = null; foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpg = c; using (var q = new EncoderParameters(1)) { q.Param[0] = new EncoderParameter(Encoder.Quality, 88L); b.Save(to, jpg, q); } }
                    return to;
                }
            }
        }
        public static string UndoCopies(List<object> files) { int n = 0; foreach (var o in files) { var f = o as string; if (f != null && f.IndexOf(" (small)", StringComparison.Ordinal) > 0 && File.Exists(f)) { Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(f, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); n++; } } return n == 0 ? "Those copies are already gone." : Words.Count(n, "copy is", "copies are") + " in the Recycle Bin."; }

        // ── what's using this file? (Windows' Restart Manager, the thing installers ask) ──
        [StructLayout(LayoutKind.Sequential)] struct Unique { public int Id; public System.Runtime.InteropServices.ComTypes.FILETIME Began; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct User { public Unique Process; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Service; public int Type, Status, Session; [MarshalAs(UnmanagedType.Bool)] public bool CanRestart; }
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out int s, int flags, System.Text.StringBuilder key);
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(int s, int files, string[] names, int apps, IntPtr a, int services, IntPtr b);
        [DllImport("rstrtmgr.dll")] static extern int RmGetList(int s, out int need, ref int have, [In, Out] User[] list, out int why);
        [DllImport("rstrtmgr.dll")] static extern int RmEndSession(int s);
        public static Map WhoUses(string path)
        {
            var files = new List<string>(); if (Directory.Exists(path)) Gather(path, files); else files.Add(path); var r = new List<Map>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int at = 0; at < files.Count; at += 500)
            {
                int s; if (RmStartSession(out s, 0, new System.Text.StringBuilder(33)) != 0) break;
                try
                {
                    var some = files.GetRange(at, Math.Min(500, files.Count - at)).ToArray(); if (RmRegisterResources(s, some.Length, some, 0, IntPtr.Zero, 0, IntPtr.Zero) != 0) continue;
                    int need, have = 0, why; int e = RmGetList(s, out need, ref have, null, out why); if (e != 234 || need == 0) continue; have = need + 4; var l = new User[have]; if (RmGetList(s, out need, ref have, l, out why) != 0) continue;
                    for (int i = 0; i < have; i++) { string exe = ""; try { using (var p = System.Diagnostics.Process.GetProcessById(l[i].Process.Id)) exe = p.ProcessName; } catch { } if (seen.Add(exe + l[i].Name)) r.Add(new Map { { "name", l[i].Name }, { "exe", exe } }); }
                }
                finally { RmEndSession(s); }
            }
            return new Map { { "path", Path.GetFileName(path.TrimEnd('\\')) }, { "folder", Directory.Exists(path) }, { "using", r }, { "looked", files.Count } };
        }
        static void Gather(string dir, List<string> into) { if (into.Count > 5000) return; try { into.AddRange(Directory.GetFiles(dir)); foreach (var d in Directory.GetDirectories(dir)) if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0) Gather(d, into); } catch { } }
    }
}
