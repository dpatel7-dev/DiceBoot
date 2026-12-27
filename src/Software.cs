// Getting a maker's own software, straight from the maker.
//
// Big makers have one link that always gives the newest installer. Small ones (Montech, Womier, Redragon...) have a page
// with a file for each model: DiceBoot reads that page, and picks yours when the keyboard says its name. The window can
// only ask for a file by its number in that list, never for an address of its own. Before anything opens, DiceBoot looks
// at who signed it. A file that was changed after it was signed, or that Defender dislikes, is thrown away.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DiceBoot
{
    /// <summary>One thing on a maker's page. Kind: file, web (works in the browser), or page (the file is one page further).</summary>
    public class SoftFile
    {
        public string Name, Url, Kind = "file";
        public Map ToMap(int n) { return new Map { { "n", n }, { "name", Name }, { "kind", Kind } }; }
    }

    // ── reading a maker's page ──
    public static class MakerPage
    {
        const RegexOptions I = RegexOptions.IgnoreCase, IS = RegexOptions.IgnoreCase | RegexOptions.Singleline;
        static readonly Regex Skip = new Regex(@"firm ?ware|upgrade|updater|toolbox|qmk bin|\bfw[\d.]|\bkfw|\bmac(os)?\d*\b|linux|android|manual|guide|instruction|winrar", I);
        static readonly Regex Plain = new Regex(@"^(\W|\d+(\.\d+)?|download(s|ed)?|drivers?|software|web|based|open|latest|lastest|version|here|now|click|file|via support|support|the|for|windows|win|下载)*$", I);
        static readonly Regex Stored = new Regex(@"^https://(drive\.google\.com/(file/d/|uc\?|open\?)|www\.dropbox\.com/)", I), Packed = new Regex(@"\.(exe|zip|msi|rar|7z)(\?|$)", I), Handed = new Regex(@"/download/\d+$|custom_download_file", I);

        static string Words(string html) { return Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", " ")), @"\s+", " ").Trim(); }

        /// <summary>Everything on the page that's software for Windows, with a name you'd recognise.</summary>
        public static List<SoftFile> Read(string html, Uri at, Regex further = null)
        {
            var r = new List<SoftFile>(); var had = new HashSet<string>(); html = Regex.Replace(html, @"<(script|style|noscript|svg)\b.*?</\1\s*>|<!--.*?-->", " ", IS);
            foreach (Match m in Regex.Matches(html, @"<a\b([^>]*)>(.*?)</a>", IS))
            {
                var href = Attr(m.Groups[1].Value, "href"); Uri u; if (href == "" || !Uri.TryCreate(at, href, out u) || u.Scheme != "https") continue; var url = u.AbsoluteUri; var said = Words(m.Groups[2].Value);
                bool web = Regex.IsMatch(said, @"web[- ]?(based)?[- ]?driver|online driver", I), page = further != null && u.Host == at.Host && further.IsMatch(u.AbsolutePath);
                bool file = Packed.IsMatch(url) || Stored.IsMatch(url) || Handed.IsMatch(url); if (!file && !page && (!web || u.AbsolutePath.TrimEnd('/') == at.AbsolutePath.TrimEnd('/'))) continue;
                var inUrl = Uri.UnescapeDataString(u.Segments[u.Segments.Length - 1]); if (Stored.IsMatch(url) && u.Host.StartsWith("drive") || Handed.IsMatch(url)) inUrl = "";
                if (Skip.IsMatch(said) || Skip.IsMatch(inUrl.Replace('_', ' ')) || u.Host.EndsWith("rarlab.com")) continue; if (!had.Add(url)) continue;
                var name = Tidy(said); if (page) name = Regex.Replace(Regex.Replace(Regex.Replace(inUrl, "[-_]+", " "), " driver$", ""), @"\S+", w => Regex.IsMatch(w.Value, @"\d") ? w.Value.ToUpperInvariant() : char.ToUpperInvariant(w.Value[0]) + w.Value.Substring(1)); else if (Plain.IsMatch(name)) { var f = file ? FromFile(inUrl) : ""; name = f != "" ? f : Before(html, m.Index); } if (name == "") name = "Software " + (r.Count + 1);
                var via = file && Regex.IsMatch(said + " " + Attr(m.Groups[1].Value, "title"), "json", I); if (via && name.IndexOf("VIA", StringComparison.OrdinalIgnoreCase) < 0) name += " (for VIA)";
                if (!file && !page) name = Regex.Replace(name, @"\s*(open )?(web[- ]?(based)?[- ]?|online )driver", "", I).Trim() + " (in your browser)";
                r.Add(new SoftFile { Name = name.Length > 70 ? name.Substring(0, 69) + "…" : name, Url = url, Kind = page ? "page" : file ? "file" : "web" });
            }
            return r;
        }
        static string Attr(string tag, string name) { var m = Regex.Match(tag, @"\b" + name + @"\s*=\s*(""([^""]*)""|'([^']*)')", I); return m.Success ? WebUtility.HtmlDecode(m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value).Trim() : ""; }
        static string Tidy(string s) { return Regex.Replace(Regex.Replace(s, @"\b(download|driver download)\b|⬇|↓", " ", I), @"\s+", " ").Trim(' ', '-', ':', '|', '·'); }
        /// <summary>"Womier_SK80_Driver_V1.0.rar" is about the "Womier SK80".</summary>
        static string FromFile(string f)
        {
            f = Regex.Replace(f, @"\.(exe|zip|msi|rar|7z)$", "", I); f = Regex.Replace(f, @"_?[0-9a-f]{8}-[0-9a-f-]{20,}", "", I); f = Regex.Replace(f, @"[_\s]+", " ");
            f = Regex.Replace(f, @"\b(mechanical|gaming|custom|light|keyboard|setup|installer|install|driver|software|new|win)\b|\bv ?\d+(\.\d+)*\b|\b\d+(\.\d+){2,}\b|\b20\d{4,}\b|\b20\d\d-\d+-\d+\b|\(\w*\)", " ", I); return Regex.Replace(f, @"\s+", " ").Trim(' ', '-', '.', '_');
        }
        /// <summary>The last words before a link, for pages that write the model above a plain "Download".</summary>
        static string Before(string html, int at) { int from = Math.Max(0, at - 1500); foreach (var part in Backwards(Regex.Split(html.Substring(from, at - from), "<[^>]*>"))) { var w = Words(part); if (w.Length > 1 && w.IndexOf('<') < 0 && w.IndexOf('>') < 0 && !Plain.IsMatch(w)) return w; } return ""; }
        static IEnumerable<string> Backwards(string[] a) { for (int i = a.Length - 1; i >= 0; i--) yield return a[i]; }

        static string Bare(string s) { return Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", ""); }
        /// <summary>Which one is for the thing that calls itself this? -1 when it isn't clear: then you pick, DiceBoot doesn't guess.</summary>
        public static int For(string device, IList<SoftFile> files)
        {
            if (files.Count == 1 && files[0].Kind != "page") return 0; int best = -1; bool two = false; string top = "", d = ""; var starts = new HashSet<int>(); foreach (var w in Regex.Split(device, "[^A-Za-z0-9]+")) { starts.Add(d.Length); d += Bare(w); }
            for (int i = 0; i < files.Count; i++) foreach (var part in files[i].Name.Split('/')) { var k = Key(part); if (k.Length < 3 || !Regex.IsMatch(k, @"\d|mkey") || !starts.Contains(d.IndexOf(k, StringComparison.Ordinal))) continue; if (k.Length > top.Length) { best = i; top = k; two = false; } else if (k.Length == top.Length && best != i) two = true; }
            // an "SK80 PRO" must not get the plain SK80's file just because the page has none for the PRO
            return best < 0 || two || Regex.IsMatch(d.Substring(d.IndexOf(top, StringComparison.Ordinal) + top.Length), @"^(pro|he|se|max|lite|v\d|tkl|\d)") ? -1 : best;
        }
        /// <summary>The model in a name, without the words around it.</summary>
        static string Key(string s) { return Bare(Regex.Replace(s, @"\b(via|support|series|json|file|qmk|latest|lastest|win|updated|version|for|womier|redragon|xvx|epomaker|aula|akko|montech|driver|software|keyboard|mouse|wired|wireless)\b|\(.*?\)", " ", I)); }
        /// <summary>Shared folders show a page first. This is the address of the file itself.</summary>
        public static string Straight(string url)
        {
            var g = Regex.Match(url, @"^https://drive\.google\.com/(?:file/d/|(?:uc|open)\?(?:.*&)?id=)([\w-]{10,})", I); if (g.Success) return "https://drive.usercontent.google.com/download?id=" + g.Groups[1].Value + "&export=download&confirm=t";
            if (url.StartsWith("https://www.dropbox.com/", StringComparison.OrdinalIgnoreCase)) return Regex.IsMatch(url, @"[?&]dl=\d") ? Regex.Replace(url, @"([?&]dl=)\d", "${1}1") : url + (url.IndexOf('?') < 0 ? "?" : "&") + "dl=1"; return url;
        }
    }

    // ── fetching ──
    public class Stop_ { public volatile bool Now; }
    public static class Fetch
    {
        const string Me = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) DiceBoot";
        static HttpWebRequest Ask(string url) { if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) throw new Oh("That address isn't a safe one, so DiceBoot didn't use it."); ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; ServicePointManager.DefaultConnectionLimit = 8; var q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = Me; q.Timeout = 20000; q.ReadWriteTimeout = 25000; q.CookieContainer = new CookieContainer(); return q; }

        public static string Page(string url)
        {
            var q = Ask(url); q.Accept = "text/html"; q.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var a = (HttpWebResponse)q.GetResponse()) using (var s = a.GetResponseStream()) { var m = new MemoryStream(); var b = new byte[65536]; int k; while (m.Length < 12000000 && (k = s.Read(b, 0, b.Length)) > 0) m.Write(b, 0, k); return Encoding.UTF8.GetString(m.ToArray()); }
        }

        /// <summary>Download a file into a folder. If the line drops it goes on from there, a few times; if nothing comes at all, it says so instead of waiting forever.</summary>
        public static string File_(string url, string folder, Action<string> say, Stop_ stop)
        {
            Directory.CreateDirectory(folder); var part = Path.Combine(folder, "part-" + Guid.NewGuid().ToString("N").Substring(0, 8)); string name = null; long have = 0, all = -1; int misses = 0; bool safe = false;
            try
            {
                while (true)
                {
                    if (stop.Now) throw new Oh("Stopped. Nothing was installed.");
                    try
                    {
                        var q = Ask(url); if (have > 0) q.AddRange(have);
                        using (var a = (HttpWebResponse)q.GetResponse())
                        {
                            if (a.ResponseUri.Scheme != "https") throw new Oh("The maker's link leads to an address that isn't safe, so DiceBoot stopped.");
                            if (have > 0 && a.StatusCode != HttpStatusCode.PartialContent) have = 0; if (have == 0) { all = a.ContentLength; name = NameOf(a.Headers["Content-Disposition"], a.ResponseUri); if (all > 3000000000L) throw new Oh("That file is far bigger than it should be, so DiceBoot stopped."); Room(folder, all); }
                            using (var s = a.GetResponseStream()) using (var f = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create))
                            {
                                var b = new byte[131072]; int k; var told = DateTime.MinValue;
                                while ((k = s.Read(b, 0, b.Length)) > 0) { if (stop.Now) { q.Abort(); throw new Oh("Stopped. Nothing was installed."); } f.Write(b, 0, k); have += k; misses = 0; if (have > 3000000000L) throw new Oh("That file is far bigger than it should be, so DiceBoot stopped."); if ((DateTime.UtcNow - told).TotalMilliseconds > 300) { told = DateTime.UtcNow; say(Far(have, all)); } }
                            }
                            if (all < 0 || have >= all) { safe = true; break; } throw new IOException("cut off");
                        }
                    }
                    catch (WebException e) { var a = e.Response as HttpWebResponse; if (a != null) using (a) { int c = (int)a.StatusCode; if (c == 416 && have > 0) { have = 0; } else if (c < 500) throw new Oh(c == 404 || c == 410 ? "That file isn't there any more. The maker has probably moved it." : "The maker's website said no (" + c + ")."); } if (++misses > 3) throw new Oh("The download keeps stopping. Check the internet, then try again."); }
                    catch (IOException e) { if ((e.HResult & 0xffff) == 112) throw new Oh("This PC's drive is full, so there's no room for it."); if (++misses > 3) throw new Oh("The download keeps stopping. Check the internet, then try again."); }
                    say("The internet dropped. Trying again"); for (int i = 0; i < 10 * misses && !stop.Now; i++) Thread.Sleep(200);
                }
                var kind = What(part); if (kind == "page") throw new Oh("The maker's website gave a page instead of the file."); if (kind != "" && !(kind == ".zip" && name.EndsWith(".msix", StringComparison.OrdinalIgnoreCase))) name = Path.GetFileNameWithoutExtension(name) + kind;
                var to = Path.Combine(folder, name); if (File.Exists(to)) try { File.Delete(to); } catch { to = Path.Combine(folder, Path.GetFileNameWithoutExtension(name) + "-" + DateTime.Now.ToString("HHmmss") + Path.GetExtension(name)); } File.Move(part, to); return to;
            }
            finally { if (!safe || File.Exists(part)) try { File.Delete(part); } catch { } }
        }
        static void Room(string folder, long need) { long free = long.MaxValue; try { free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))).AvailableFreeSpace; } catch { } if (need > 0 && free < need * 3) throw new Oh("There isn't enough room on this PC's drive. It needs about " + need * 3 / 1000000 + " MB."); }
        public static string Far(long have, long all) { Func<long, string> mb = n => (n / 1000000.0).ToString(n < 10000000 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture); return all > 0 ? "Downloading, " + mb(have) + " of " + mb(all) + " MB" : "Downloading, " + mb(have) + " MB"; }
        public static string NameOf(string disposition, Uri from)
        {
            var n = ""; if (disposition != null) { var s = Regex.Match(disposition, @"filename\*\s*=\s*UTF-8''([^;]+)", RegexOptions.IgnoreCase); if (s.Success) n = Uri.UnescapeDataString(s.Groups[1].Value); else { s = Regex.Match(disposition, @"filename\s*=\s*(""([^""]*)""|[^;]+)", RegexOptions.IgnoreCase); if (s.Success) n = s.Groups[2].Success ? s.Groups[2].Value : s.Groups[1].Value; } }
            if (n.Trim() == "") n = Uri.UnescapeDataString(from.Segments[from.Segments.Length - 1]); return Clean(n);
        }
        public static string Clean(string n) { n = n.Replace('\\', '/'); n = n.Substring(n.LastIndexOf('/') + 1); var b = new StringBuilder(); foreach (var c in n) b.Append(c < 32 || "<>:\"/\\|?*".IndexOf(c) >= 0 ? '_' : c); n = b.ToString().Trim(' ', '.'); if (n.Length > 90) n = n.Substring(0, 80) + Path.GetExtension(n); return n == "" || Regex.IsMatch(n, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase) ? "software" + Path.GetExtension(n) : n; }
        /// <summary>What a file is, from its first bytes, whatever its name says. "" for something else.</summary>
        public static string What(string file)
        {
            var b = new byte[512]; int n; using (var f = File.OpenRead(file)) n = f.Read(b, 0, b.Length); Func<string, bool> starts = s => { if (n < s.Length) return false; for (int i = 0; i < s.Length; i++) if (b[i] != (byte)s[i]) return false; return true; };
            if (starts("MZ")) return ".exe"; if (starts("PK\x03\x04")) return ".zip"; if (starts("Rar!")) return ".rar"; if (starts("7z\xBC\xAF")) return ".7z"; if (starts("\xD0\xCF\x11\xE0")) return ".msi";
            var t = Encoding.UTF8.GetString(b, 0, n).TrimStart('\uFEFF', ' ', '\r', '\n', '\t'); return t.StartsWith("<!doctype", StringComparison.OrdinalIgnoreCase) || t.StartsWith("<html", StringComparison.OrdinalIgnoreCase) ? "page" : t.StartsWith("{") ? ".json" : "";
        }

        /// <summary>Unpack an archive, and find what to open in it. null: nothing in there is a program.</summary>
        public static string Unpack(string file, string into)
        {
            if (Directory.Exists(into)) Directory.Delete(into, true); Directory.CreateDirectory(into); var root = Path.GetFullPath(into).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (What(file) == ".zip")
            {
                long total = 0; using (var z = new ZipArchive(File.OpenRead(file), ZipArchiveMode.Read)) foreach (var e in z.Entries)
                {
                    if (e.Name == "") continue; var parts = e.FullName.Replace('\\', '/').Split('/'); var to = into; foreach (var p in parts) { if (p == "" || p == "." ) continue; if (p == "..") throw new Oh("That archive isn't made properly, so DiceBoot didn't unpack it."); to = Path.Combine(to, Clean(p)); }
                    if (!Path.GetFullPath(to).StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new Oh("That archive isn't made properly, so DiceBoot didn't unpack it."); if ((total += e.Length) > 6000000000L) throw new Oh("That archive is far bigger than it should be, so DiceBoot stopped.");
                    Directory.CreateDirectory(Path.GetDirectoryName(to)); using (var s = e.Open()) using (var f = File.Create(to)) s.CopyTo(f);
                }
            }
            else { var r = Shell.Run(Paths.Sys("tar.exe"), "-xf \"" + file + "\" -C \"" + into + "\"", 180); if (r.Code != 0 && Directory.GetFiles(into, "*", SearchOption.AllDirectories).Length == 0) throw new Oh("Windows can't unpack that kind of file. It's in your Downloads folder, under DiceBoot: a free app like 7-Zip opens it."); }
            return Pick(into);
        }
        public static string Pick(string folder)
        {
            string best = null; double top = double.MinValue;
            foreach (var f in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                var x = Path.GetExtension(f).ToLowerInvariant(); var n = Path.GetFileName(f); if (x != ".exe" && x != ".msi" || Regex.IsMatch(n, @"unins|redist|firmware|upgrade|updater|crash|helper|dotnet|vcruntime", RegexOptions.IgnoreCase)) continue;
                double s = -10 * f.Substring(folder.Length).Split('\\', '/').Length + Math.Min(9, new FileInfo(f).Length / 1e7); if (Regex.IsMatch(n, "setup|install", RegexOptions.IgnoreCase)) s += 25; if (s > top) { top = s; best = f; }
            }
            return best;
        }
        public static string Sha(string file) { using (var s = SHA256.Create()) using (var f = File.OpenRead(file)) return BitConverter.ToString(s.ComputeHash(f)).Replace("-", ""); }
    }

    // ── who made this file? ──
    public static class Trust
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct AFile { public int Size; public string Path; public IntPtr Handle, Subject; }
        [StructLayout(LayoutKind.Sequential)] struct Data { public int Size; public IntPtr Policy, Sip; public int Ui, Revoke, Choice; public IntPtr File; public int State; public IntPtr StateData, Url; public int Flags, UiContext; public IntPtr Settings; }
        [DllImport("wintrust.dll", CharSet = CharSet.Unicode)] static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref Data data);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string name, uint access, int share, IntPtr sec, int how, uint flags, IntPtr t);

        /// <summary>"signed" (and by whom), "none", or "bad": it was changed after it was signed.</summary>
        public static string Look(string file, out string by)
        {
            by = ""; var f = new AFile { Path = file }; f.Size = Marshal.SizeOf(f); var p = Marshal.AllocHGlobal(f.Size); Marshal.StructureToPtr(f, p, false); int r;
            try { var d = new Data { Ui = 2, Revoke = 0, Choice = 1, File = p, State = 0, Flags = 0x1010 }; d.Size = Marshal.SizeOf(d); var g = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); r = WinVerifyTrust(new IntPtr(-1), ref g, ref d); }
            finally { Marshal.DestroyStructure(p, typeof(AFile)); Marshal.FreeHGlobal(p); }
            if (unchecked((uint)r) == 0x80096010) return "bad"; if (r != 0) return "none";
            try { by = new X509Certificate2(X509Certificate.CreateFromSignedFile(file)).GetNameInfo(X509NameType.SimpleName, false); } catch { } return "signed";
        }
        /// <summary>Tell Windows it came from the internet, so SmartScreen looks at it too, as if you'd downloaded it in a browser.</summary>
        public static void FromWeb(string file, string url) { using (var h = CreateFile(file + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0, IntPtr.Zero)) if (!h.IsInvalid) using (var s = new FileStream(h, FileAccess.Write)) { var b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=" + url + "\r\n"); s.Write(b, 0, b.Length); } }
        /// <summary>What Defender says: "clean", "bad", or "" when it isn't the one in charge here.</summary>
        public static string Scan(string path) { try { var m = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe"); if (!File.Exists(m)) return ""; var r = Shell.Run(m, "-Scan -ScanType 3 -File \"" + path + "\" -DisableRemediation", 120); if (r.TimedOut || Regex.IsMatch(r.Out, "failed with hr", RegexOptions.IgnoreCase)) return ""; return r.Code == 0 ? "clean" : r.Code == 2 && Regex.IsMatch(r.Out, "threat", RegexOptions.IgnoreCase) ? "bad" : ""; } catch { return ""; } }
    }

    // ── all of it together ──
    public static class Software
    {
        static readonly Dictionary<string, List<SoftFile>> lists = new Dictionary<string, List<SoftFile>>(); static readonly Dictionary<string, Stop_> busy = new Dictionary<string, Stop_>(); static readonly Dictionary<string, string> ready = new Dictionary<string, string>();
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, int flags, IntPtr token, out IntPtr path);
        /// <summary>Downloads\DiceBoot, where you can find them again.</summary>
        public static string Folder
        {
            get
            {
                if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DICEBOOT_HOME"))) return Path.Combine(Paths.Home, "Downloads"); IntPtr p; string d = null;
                if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0) { d = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); } return Path.Combine(d ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), "DiceBoot");
            }
        }

        /// <summary>Why the last page didn't load, for the tests to say.</summary>
        public static string Why = "";
        public static List<SoftFile> Look(GearApp a)
        {
            if (a.Url != null) return new List<SoftFile> { new SoftFile { Name = a.Name, Url = a.Url } };
            var r = new List<SoftFile>(); var had = new HashSet<string>(); var further = a.Further == null ? null : new Regex(a.Further, RegexOptions.IgnoreCase); var got = new List<SoftFile>[a.Pages.Length];
            System.Threading.Tasks.Parallel.For(0, a.Pages.Length, i => { for (int go = 0; go < 2 && got[i] == null; go++) try { if (go > 0) Thread.Sleep(2500); got[i] = MakerPage.Read(Again(a.Pages[i]), new Uri(a.Pages[i]), further); } catch (Exception e) { Why = e.GetType().Name + ": " + e.Message; } if (got[i] == null) got[i] = new List<SoftFile>(); }); // (a page that won't load is a page without files)
            foreach (var l in got) foreach (var f in l) if (had.Add(f.Url)) { f.Name = Nice(a, f.Name); r.Add(f); } if (r.Count == 1) r[0].Name = a.Name;
            foreach (var k in a.Known) if (had.Add(k.Url) && !r.Exists(f => f.Name == k.Name)) r.Add(new SoftFile { Name = k.Name, Url = k.Url }); return r;
        }
        static readonly Dictionary<string, KeyValuePair<DateTime, string>> pages = new Dictionary<string, KeyValuePair<DateTime, string>>();
        /// <summary>A page, read once and remembered for ten minutes: some websites turn you away when you ask twice in a row.</summary>
        static string Again(string url) { KeyValuePair<DateTime, string> had; lock (pages) if (pages.TryGetValue(url, out had) && (DateTime.UtcNow - had.Key).TotalMinutes < 10) return had.Value; var s = Fetch.Page(url); lock (pages) pages[url] = new KeyValuePair<DateTime, string>(DateTime.UtcNow, s); return s; }
        static string Nice(GearApp a, string n) { foreach (var p in a.Called) if (Regex.IsMatch(n, p.Key, RegexOptions.IgnoreCase)) return p.Value; return n; }

        /// <summary>What the maker offers, and which one is yours if that's clear.</summary>
        public static Map Files(GearApp a, string device)
        {
            var l = Look(a); lock (lists) lists[a.Id] = l; if (l.Count == 0) throw new Oh("DiceBoot couldn't read " + a.Name + "'s page just now. Check the internet and try again, or open their website."); return Tell(l, MakerPage.For(device, l));
        }
        static Map Tell(List<SoftFile> l, int sure) { var m = new List<Map>(); for (int i = 0; i < l.Count; i++) m.Add(l[i].ToMap(i)); return new Map { { "files", m }, { "sure", sure } }; }

        public static bool Stop(string app) { lock (busy) { Stop_ s; if (busy.TryGetValue(app, out s)) s.Now = true; } return true; }
        static T Alone<T>(string app, Func<Stop_, T> f) { var s = new Stop_(); lock (busy) { if (busy.ContainsKey(app)) throw new Oh("It's already being downloaded."); busy[app] = s; } try { return f(s); } finally { lock (busy) busy.Remove(app); } }

        /// <summary>Download the n-th file, look at it, and open it. One that nobody signed waits until you've said yes.</summary>
        public static Map Get(GearApp a, int n, Action<string> say)
        {
            return Alone(a.Id, stop =>
            {
                if (Gear.Broken(a)) return Said(false, "There's half of an older " + a.Name + " on this PC. Its installer sees that and stops, so clean it out first.");
                List<SoftFile> l; lock (lists) if (!lists.TryGetValue(a.Id, out l)) l = null; if (l == null) { if (a.Url == null) throw new Oh("Pick which one is yours first."); l = Look(a); } if (n < 0 || n >= l.Count) throw new Oh("Pick which one is yours first."); var f = l[n];
                if (f.Kind == "web") { Shell.Open(f.Url); return Said(true, "This one works in your browser, so there's nothing to install. Use Edge or Chrome, and pick your keyboard when it asks."); }
                if (f.Kind == "page") { say("Reading the maker's page"); var more = MakerPage.Read(Fetch.Page(f.Url), new Uri(f.Url)); if (more.Count == 0) { Shell.Open(f.Url); return Said(true, "DiceBoot found no file on that page, so it opened it for you."); } if (more.Count > 1) { lock (lists) lists[a.Id] = more; return Tell(more, -1); } f = more[0]; if (f.Kind == "web") { Shell.Open(f.Url); return Said(true, "This one works in your browser, so there's nothing to install."); } }
                bool mine = a.Url != null, had = Gear.Installed(a); say("Starting the download"); var folder = mine ? Path.Combine(Paths.Home, "getting", a.Id) : Folder; var file = Fetch.File_(MakerPage.Straight(f.Url), folder, say, stop);
                try { return Look(a, f, file, mine, had, say, stop); } finally { if (mine) try { Directory.Delete(folder, true); } catch { } }
            });
        }
        static Map Said(bool ok, string s) { return new Map { { "ok", ok }, { "said", s }, { "web", !ok } }; }

        static Map Look(GearApp a, SoftFile f, string file, bool mine, bool had, Action<string> say, Stop_ stop)
        {
            var kind = Path.GetExtension(file).ToLowerInvariant(); say("Checking the download"); if (a.Sha != null && Fetch.Sha(file) != a.Sha) throw new Oh("The file isn't the one DiceBoot knows, so it wasn't installed. Get it from the maker's website.");
            if (kind == ".json") { Shell.Open(Path.GetDirectoryName(file)); return Said(true, "That's a layout file, not an app. It's in Downloads, DiceBoot. In VIA, switch on Show Design tab in the settings, then load it there."); }
            var open = file; if (kind == ".zip" || kind == ".rar" || kind == ".7z") { say("Unpacking it"); var into = Path.Combine(Path.GetDirectoryName(file), Path.GetFileNameWithoutExtension(file).TrimEnd(' ', '.') + (mine ? "-files" : "")); open = Fetch.Unpack(file, into); if (open == null) { Shell.Open(into); return Said(true, "There's no installer in it, just files. DiceBoot opened the folder: it's in Downloads, DiceBoot."); } }
            var by = ""; var state = a.Sha != null ? "signed" : Trust.Look(open, out by);
            if (state == "bad") { Junk(file, open); throw new Oh("The file was changed after its maker signed it. DiceBoot threw it away."); }
            if (stop.Now) throw new Oh("Stopped. Nothing was installed.");
            if (mine && (a.Sha != null || state == "signed" && Regex.IsMatch(by, a.Signer, RegexOptions.IgnoreCase))) return Run(a, open, had, say, stop);
            if (mine) throw new Oh("The file isn't signed by the company it should be from" + (by != "" ? " (it says " + by + ")" : "") + ", so DiceBoot didn't open it. Get it from their website.");
            say("Checking it for viruses"); var scan = Trust.Scan(open); if (scan == "bad") { Junk(file, open); throw new Oh("Windows' virus checker doesn't like this file, so DiceBoot threw it away."); }
            Trust.FromWeb(open, f.Url); lock (ready) ready[a.Id] = open;
            return new Map { { "ok", true }, { "ready", true }, { "file", Path.GetFileName(open) }, { "clean", scan == "clean" }, { "by", state == "signed" ? by == "" ? "somebody" : by : "" }, { "from", new Uri(f.Url).Host }, { "said", "" } };
        }
        static void Junk(string a, string b) { foreach (var f in new[] { a, b }) try { File.Delete(f); } catch { } }

        /// <summary>Open the one that was just downloaded and checked.</summary>
        public static Map Open(GearApp a) { string f; lock (ready) if (!ready.TryGetValue(a.Id, out f) || !File.Exists(f)) throw new Oh("Download it again first."); if (!Start(f, "", a.Name).Ok) return Said(false, "It was cancelled, so nothing was installed."); return Said(true, "Its window is open: follow the steps there. The file stays in Downloads, DiceBoot."); }

        class Started { public bool Ok; public Process P; }
        static Started Start(string file, string args, string name)
        {
            try { bool msi = file.EndsWith(".msi", StringComparison.OrdinalIgnoreCase); var s = msi ? new ProcessStartInfo(Paths.Sys("msiexec.exe"), "/i \"" + file + "\" /norestart " + args) : new ProcessStartInfo(file, args); s.UseShellExecute = true; s.WorkingDirectory = Path.GetDirectoryName(file); return new Started { Ok = true, P = Process.Start(s) }; }
            catch (Win32Exception e) { if (e.NativeErrorCode == 1223) return new Started(); throw new Oh("Windows wouldn't open the installer. " + e.Message); }
        }
        /// <summary>A big maker's installer. It works by itself where it can, and DiceBoot stops watching after a while instead of waiting forever.</summary>
        static Map Run(GearApp a, string file, bool had, Action<string> say, Stop_ stop)
        {
            say("Installing. If Windows asks, press Yes");
            if (file.EndsWith(".msix", StringComparison.OrdinalIgnoreCase)) { var r = Shell.Run(Paths.PowerShell, "-NoProfile -Command \"$ProgressPreference='SilentlyContinue'; Add-AppxPackage -Path '" + file.Replace("'", "''") + "'\"", 600); if (r.Code == 0 && !had) Oops.Add("Installed " + a.Name, "Remove it in Windows' Settings, Apps."); return r.Code == 0 ? Said(true, a.Name + " is installed.") : Said(false, "Windows didn't install it. Try their website."); }
            var s = Start(file, a.Quiet ?? "", a.Name); if (!s.Ok) return Said(false, "It was cancelled, so nothing was installed."); var began = DateTime.UtcNow; DateTime? seen = null; int code = 0; bool ended = s.P == null;
            while (!ended)
            {
                if (s.P.WaitForExit(2000)) { ended = true; try { code = s.P.ExitCode; } catch { } break; } var min = (int)(DateTime.UtcNow - began).TotalMinutes;
                if (!had && Gear.Installed(a)) { if (seen == null) seen = DateTime.UtcNow; else if ((DateTime.UtcNow - seen.Value).TotalSeconds > 40) break; } // (some open the app from inside the installer, which then never ends)
                if (stop.Now || min >= 15) return Said(true, "It's still going by itself. Look for " + a.Name + " in Start in a few minutes."); say(min < 1 ? "Installing. If Windows asks, press Yes" : "Installing, " + min + (min == 1 ? " minute" : " minutes") + " so far. Big ones take a while");
            }
            for (int i = 0; i < 10 && !Gear.Installed(a) && code == 0; i++) Thread.Sleep(1000); return Ended(code, a.Name, had, Gear.Installed(a), () => Oops.Add("Installed " + a.Name, "Remove it in Windows' Settings, Apps."));
        }
        public static Map Ended(int code, string name, bool had, bool have, Action first)
        {
            if (code == 1602 || code == 1223) return Said(false, "It was cancelled, so nothing was installed."); if (code == 1618) return Said(false, "Something else is being installed right now. Wait for that, then try again."); bool restart = code == 3010 || code == 1641;
            if (have && (code == 0 || restart || !had)) { if (!had) first(); return Said(true, (had ? name + " is up to date." : name + " is installed.") + (restart ? " Restart the PC to finish." : "")); }
            if (code == 0) return Said(false, "The installer closed and said it was done, but " + name + " isn't all there. Try again, or get it from the maker's website."); return Said(false, "It didn't install (" + (code < 0 ? "0x" + unchecked((uint)code).ToString("X8") : code.ToString()) + "). Try again, or get it from the maker's website.");
        }
    }
}
