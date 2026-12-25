// Small things everything else uses: JSON, running Windows' own programs, where DiceBoot keeps its files.
// (C# 5 on purpose: the compiler that comes with every Windows 10 and 11 builds this, so there's nothing to install.)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace DiceBoot
{
    /// <summary>A JSON object.</summary>
    public class Map : Dictionary<string, object>
    {
        public Map() { }
        public Map(IDictionary<string, object> from) : base(from) { }
        public string Str(string k) { object v; return TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : ""; }
        public bool Yes(string k) { object v; return TryGetValue(k, out v) && v is bool && (bool)v; }
        public double Num(string k, double or) { object v; double d; return TryGetValue(k, out v) && v != null && double.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : or; }
        public Map Sub(string k) { object v; if (TryGetValue(k, out v)) { var m = v as Map; if (m != null) return m; var d = v as IDictionary<string, object>; if (d != null) return new Map(d); } return new Map(); }
        public List<object> Items(string k) { object v; var r = new List<object>(); if (TryGetValue(k, out v) && v is IEnumerable && !(v is string)) foreach (var x in (IEnumerable)v) r.Add(x); return r; }
    }

    public static class Json
    {
        static JavaScriptSerializer Make() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 }; }
        public static string Write(object o) { return Make().Serialize(o); }
        public static Map Read(string s) { var d = Make().DeserializeObject(s) as IDictionary<string, object>; return d == null ? new Map() : new Map(d); }
        public static List<Map> ReadList(string s)
        {
            var r = new List<Map>(); var a = Make().DeserializeObject(s) as object[];
            if (a != null) foreach (var x in a) { var d = x as IDictionary<string, object>; if (d != null) r.Add(new Map(d)); }
            return r;
        }
    }

    /// <summary>Something went wrong that the person can be told about, in words they'd use.</summary>
    public class Oh : Exception { public Oh(string say) : base(say) { } }

    public static class Paths
    {
        /// <summary>Where DiceBoot keeps what it remembers (DICEBOOT_HOME: somewhere else, for the tests).</summary>
        public static string Home
        {
            get
            {
                var e = Environment.GetEnvironmentVariable("DICEBOOT_HOME");
                var d = string.IsNullOrEmpty(e) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiceBoot") : e;
                Directory.CreateDirectory(d); return d;
            }
        }
        public static string User { get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
        public static string App { get { return AppDomain.CurrentDomain.BaseDirectory; } }
        /// <summary>A program of Windows' own, by its full path, so nothing else with the same name can stand in for it.</summary>
        public static string Sys(string exe) { return Path.Combine(Environment.SystemDirectory, exe); }
        public static string PowerShell { get { return Sys(@"WindowsPowerShell\v1.0\powershell.exe"); } }

        public static string ReadText(string file) { try { return File.ReadAllText(file, Encoding.UTF8); } catch { return ""; } }
        /// <summary>Write a whole file or nothing: a power cut never leaves half of one.</summary>
        public static void WriteText(string file, string text)
        {
            var tmp = file + ".new"; File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(tmp, file, null); else File.Move(tmp, file);
        }
    }

    public class Ran { public int Code; public string Out = ""; public bool TimedOut; }

    public static class Shell
    {
        /// <summary>Run a program with no window and collect what it says. onText hears it as it comes (progress bars redraw without a new line).</summary>
        public static Ran Run(string exe, string args, int seconds, Action<string> onText = null, Encoding enc = null)
        {
            var r = new Ran(); var all = new StringBuilder();
            var si = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
            if (enc != null) si.StandardOutputEncoding = enc;
            using (var p = Process.Start(si))
            {
                p.StandardInput.Close();
                ThreadStart pump = () => Pump(p.StandardOutput, all, onText);
                ThreadStart pumpErr = () => Pump(p.StandardError, all, onText);
                var a = new Thread(pump) { IsBackground = true }; var b = new Thread(pumpErr) { IsBackground = true };
                a.Start(); b.Start();
                if (!p.WaitForExit(seconds * 1000)) { r.TimedOut = true; try { p.Kill(); } catch { } r.Code = -1; }
                else r.Code = p.ExitCode;
                a.Join(3000); b.Join(3000);
            }
            lock (all) r.Out = all.ToString();
            return r;
        }

        static void Pump(StreamReader from, StringBuilder all, Action<string> onText)
        {
            var line = new StringBuilder(); var buf = new char[256]; int n;
            try
            {
                while ((n = from.Read(buf, 0, buf.Length)) > 0)
                {
                    lock (all) all.Append(buf, 0, n);
                    if (onText == null) continue;
                    for (int i = 0; i < n; i++)
                    {
                        if (buf[i] == '\r' || buf[i] == '\n' || buf[i] == '\b') { Say(line, onText); }
                        else if (buf[i] != '\0') line.Append(buf[i]);
                    }
                }
            }
            catch { }
            if (onText != null) Say(line, onText);
        }
        static void Say(StringBuilder line, Action<string> onText) { var t = line.ToString().Trim(); line.Length = 0; if (t.Length > 0) try { onText(t); } catch { } }

        /// <summary>Open something the way double-clicking it would.</summary>
        public static void Open(string what, string args = null)
        {
            var si = new ProcessStartInfo(what) { UseShellExecute = true }; if (args != null) si.Arguments = args;
            using (Process.Start(si)) { }
        }

        /// <summary>One word for a command line, quoted the way Windows programs read it back.</summary>
        public static string Quote(string s)
        {
            if (s.Length > 0 && s.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return s;
            var b = new StringBuilder("\""); int slashes = 0;
            foreach (var c in s)
            {
                if (c == '\\') { slashes++; continue; }
                if (c == '"') { b.Append('\\', slashes * 2 + 1).Append('"'); slashes = 0; continue; }
                b.Append('\\', slashes).Append(c); slashes = 0;
            }
            return b.Append('\\', slashes * 2).Append('"').ToString();
        }
    }

    public static class Wmi
    {
        /// <summary>Ask Windows about itself. An answer that never comes is an empty list, not a frozen app.</summary>
        public static List<Map> Ask(string scope, string query, params string[] props)
        {
            var r = new List<Map>();
            try
            {
                using (var s = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query), new EnumerationOptions { Timeout = TimeSpan.FromSeconds(12), ReturnImmediately = true, Rewindable = false }))
                using (var found = s.Get())
                    foreach (ManagementObject o in found)
                        using (o) { var m = new Map(); foreach (var p in props) { try { m[p] = o[p]; } catch { m[p] = null; } } r.Add(m); }
            }
            catch { }
            return r;
        }
        public static List<Map> Cim(string query, params string[] props) { return Ask(@"root\cimv2", query, props); }
    }

    public static class Words
    {
        public static string Size(double b)
        {
            if (b < 1024) return b.ToString("0") + " bytes";
            if (b < 1048576) return (b / 1024).ToString("0") + " KB";
            if (b < 1073741824) return (b / 1048576).ToString(b < 10485760 ? "0.#" : "0") + " MB";
            if (b < 1099511627776) return (b / 1073741824).ToString(b < 10737418240 ? "0.#" : "0") + " GB";
            return (b / 1099511627776).ToString("0.#") + " TB";
        }
        public static string Count(int n, string one, string many = null) { return n.ToString("N0") + " " + (n == 1 ? one : many ?? one + "s"); }
        public static string List(IList<string> a) { return a.Count == 0 ? "" : a.Count == 1 ? a[0] : string.Join(", ", new List<string>(a).GetRange(0, a.Count - 1)) + " and " + a[a.Count - 1]; }
        public static string Ago(TimeSpan t) { return t.TotalMinutes < 90 ? Count((int)Math.Max(1, t.TotalMinutes), "minute") : t.TotalHours < 36 ? Count((int)Math.Round(t.TotalHours), "hour") : Count((int)Math.Round(t.TotalDays), "day"); }
    }

    /// <summary>What DiceBoot remembers between times: a few choices, in one small file.</summary>
    public static class Settings
    {
        static readonly object gate = new object();
        static string FileName { get { return Path.Combine(Paths.Home, "settings.json"); } }
        public static Map All() { lock (gate) { var t = Paths.ReadText(FileName); try { return t.Length > 0 ? Json.Read(t) : new Map(); } catch { return new Map(); } } }
        public static void Set(string k, object v) { lock (gate) { var m = All(); m[k] = v; Paths.WriteText(FileName, Json.Write(m)); } }

        // light, dark or auto: one small file that every app from the family shares (~/.djp7/look)
        static string LookFile { get { return Environment.GetEnvironmentVariable("DJP7_LOOK_FILE") ?? Path.Combine(Paths.User, ".djp7", "look"); } }
        public static string Look { get { var t = Paths.ReadText(LookFile).Trim().ToLowerInvariant(); return t == "light" || t == "dark" ? t : "auto"; } }
        public static void SetLook(string v)
        {
            if (v != "auto" && v != "light" && v != "dark") throw new Oh("The look is auto, light or dark.");
            Directory.CreateDirectory(Path.GetDirectoryName(LookFile)); File.WriteAllText(LookFile, v + "\n");
        }
        /// <summary>Does Windows itself want apps dark right now?</summary>
        public static bool WindowsDark { get { try { var v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1); return v is int && (int)v == 0; } catch { return false; } } }
        public static bool Dark { get { var l = Look; return l == "dark" || (l == "auto" && WindowsDark); } }
    }
}
