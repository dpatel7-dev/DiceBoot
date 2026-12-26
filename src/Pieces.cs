// Pieces of Windows the checks and the fixes share: the sound, what starts by itself, and what's running.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace DiceBoot
{
    // ── the sound (Windows' Core Audio) ──────────────────────────────────────
    public class SoundEnd { public string Id = "", Name = ""; public bool Mic, Default, Muted; public float Volume; }
    public class SoundNow { public string Device = ""; public bool Muted; public float Volume; }

    public static class Sound
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IDevices all); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice d); }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int access, out IStore s); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
        // the switch behind "Set as default" (Windows has no public one; every sound switcher uses this)
        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Policy { }
        [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPolicy { void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out Key k); [PreserveSig] int GetValue(ref Key k, out Value v); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume
        {
            [PreserveSig] int Register(IntPtr n); [PreserveSig] int Unregister(IntPtr n); [PreserveSig] int GetChannelCount(out uint n);
            [PreserveSig] int SetLevel(float db, ref Guid why); [PreserveSig] int SetScalar(float v, ref Guid why); [PreserveSig] int GetLevel(out float db); [PreserveSig] int GetScalar(out float v);
            [PreserveSig] int SetChannelLevel(uint c, float db, ref Guid why); [PreserveSig] int SetChannelScalar(uint c, float v, ref Guid why); [PreserveSig] int GetChannelLevel(uint c, out float db); [PreserveSig] int GetChannelScalar(uint c, out float v);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool on, ref Guid why); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool on);
        }
        [StructLayout(LayoutKind.Sequential)] struct Key { public Guid Id; public int Pid; }
        [StructLayout(LayoutKind.Explicit, Size = 24)] struct Value { [FieldOffset(0)] public ushort Kind; [FieldOffset(8)] public IntPtr P; }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Value v);

        static IDevice Device() { IDevice d; var e = (IEnumerator)new Enumerator(); return e.GetDefaultAudioEndpoint(0, 1, out d) == 0 ? d : null; }
        static IVolume Volume(IDevice d) { object o; var iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A"); return d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 ? (IVolume)o : null; }

        static string NameOf(IDevice d) { var r = ""; IStore s; if (d.OpenPropertyStore(0, out s) == 0) { var k = new Key { Id = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Pid = 14 }; Value v; if (s.GetValue(ref k, out v) == 0) { if (v.Kind == 31) r = Marshal.PtrToStringUni(v.P) ?? ""; PropVariantClear(ref v); } } return r; }

        /// <summary>Every speaker, pair of headphones and microphone that's plugged in.</summary>
        public static List<SoundEnd> All()
        {
            var r = new List<SoundEnd>();
            try
            {
                var e = (IEnumerator)new Enumerator();
                for (int flow = 0; flow < 2; flow++)
                {
                    IDevice main; string first = ""; if (e.GetDefaultAudioEndpoint(flow, 1, out main) == 0) main.GetId(out first); IDevices all; if (e.EnumAudioEndpoints(flow, 1, out all) != 0) continue; int n; all.GetCount(out n);
                    for (int i = 0; i < n; i++) { IDevice d; if (all.Item(i, out d) != 0) continue; var x = new SoundEnd { Mic = flow == 1, Name = NameOf(d) }; if (d.GetId(out x.Id) != 0 || x.Name == "") continue; x.Default = x.Id == first; var v = Volume(d); if (v != null) { v.GetScalar(out x.Volume); v.GetMute(out x.Muted); } r.Add(x); }
                }
            }
            catch (COMException) { } catch (InvalidCastException) { } // the sound is stopped
            return r;
        }
        public static SoundEnd One(string id) { foreach (var e in All()) if (e.Id == id) return e; return null; }
        /// <summary>Set one's volume (below 0 leaves it) and whether it's muted (null leaves it).</summary>
        public static void Volume(string id, float volume, bool? muted) { IDevice d; if (One(id) == null || ((IEnumerator)new Enumerator()).GetDevice(id, out d) != 0) throw new Oh("That isn't plugged in any more."); var v = Volume(d); if (v == null) throw new Oh("Its volume can't be changed."); var why = Guid.Empty; if (volume >= 0) v.SetScalar(Math.Min(1, volume), ref why); if (muted != null) v.SetMute(muted.Value, ref why); }
        /// <summary>Send the sound here (or listen to this microphone), for everything including calls.</summary>
        public static void Use(string id) { if (One(id) == null) throw new Oh("That isn't plugged in any more."); var p = (IPolicy)new Policy(); for (int role = 0; role < 3; role++) if (p.SetDefaultEndpoint(id, role) != 0) throw new Oh("Windows didn't take that change."); }

        public static SoundNow Look()
        {
            var r = new SoundNow(); var d = Device(); if (d == null) return r;
            r.Device = NameOf(d);
            if (r.Device == "") r.Device = "Your speaker";
            var vol = Volume(d); if (vol != null) { vol.GetScalar(out r.Volume); vol.GetMute(out r.Muted); }
            return r;
        }
        public static void Put(float volume, bool muted)
        {
            var d = Device(); var v = d == null ? null : Volume(d); if (v == null) throw new Oh("Windows can't find any speakers or headphones.");
            var why = Guid.Empty; v.SetScalar(Math.Max(0, Math.Min(1, volume)), ref why); v.SetMute(muted, ref why);
        }
    }

    // ── what starts by itself, with Task Manager's own switch ────────────────
    public static class Startup
    {
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Run32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        public static List<Map> List()
        {
            var r = new List<Map>();
            FromKey(r, Registry.CurrentUser, "HKCU", Run, "Run"); FromKey(r, Registry.LocalMachine, "HKLM", Run, "Run"); FromKey(r, Registry.LocalMachine, "HKLM", Run32, "Run32");
            FromFolder(r, "HKCU", Environment.GetFolderPath(Environment.SpecialFolder.Startup)); FromFolder(r, "HKLM", Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup));
            r.Sort((a, b) => string.Compare(a.Str("name"), b.Str("name"), StringComparison.OrdinalIgnoreCase)); return r;
        }
        static void FromKey(List<Map> r, RegistryKey hive, string h, string path, string kind) { using (var k = hive.OpenSubKey(path)) if (k != null) foreach (var n in k.GetValueNames()) if (n != "") r.Add(Item(h, kind, n, Convert.ToString(k.GetValue(n)))); }
        static void FromFolder(List<Map> r, string h, string dir) { try { if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir)) if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) r.Add(Item(h, "StartupFolder", Path.GetFileName(f), f)); } catch { } }

        static Map Item(string h, string kind, string key, string cmd)
        {
            var exe = Regex.Match(cmd, "\"([^\"]+\\.exe)\"", RegexOptions.IgnoreCase); if (!exe.Success) exe = Regex.Match(cmd, "^(.+?\\.exe)", RegexOptions.IgnoreCase);
            var file = exe.Success ? Environment.ExpandEnvironmentVariables(exe.Groups[1].Value) : ""; string name = "", by = "";
            try { if (file != "" && File.Exists(file)) { var v = FileVersionInfo.GetVersionInfo(file); name = (v.FileDescription ?? "").Trim(); by = (v.CompanyName ?? "").Trim(); } } catch { }
            if (name == "" || name.Length > 48) name = Regex.Replace(key, @"\.lnk$", "", RegexOptions.IgnoreCase); if (Regex.IsMatch(name, @"^[{(]?[0-9a-f-]{20,}", RegexOptions.IgnoreCase) && file != "") name = Path.GetFileNameWithoutExtension(file);
            return new Map { { "id", h + "|" + kind + "|" + key }, { "name", name }, { "by", by }, { "mine", h == "HKCU" }, { "on", IsOn(h, kind, key) }, { "advice", Advice(name + " " + key, by) } };
        }
        static bool IsOn(string h, string kind, string key) { using (var k = (h == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(Approved + kind)) { var b = k == null ? null : k.GetValue(key) as byte[]; return b == null || b.Length == 0 || (b[0] & 1) == 0; } }

        /// <summary>What to tell someone who has no idea whether they need it.</summary>
        public static string Advice(string name, string by)
        {
            Func<string, bool> has = p => Regex.IsMatch(name + " " + by, p, RegexOptions.IgnoreCase);
            if (has("security|defender|antivirus|anti-virus|norton|mcafee|avast|avg|bitdefender|kaspersky|malwarebytes")) return "Keep it: it protects your PC";
            if (has("realtek|audio|touchpad|synaptics|elan|hotkey|bluetooth|graphics|radeon|nvidia|intel\\(r\\)")) return "Keep it: something in your PC uses it";
            if (has("onedrive|dropbox|google ?drive|icloud|backup")) return "Keep it if you use it to back up files";
            if (has("steam|epic|discord|spotify|teams|skype|zoom|slack|ea |origin|ubisoft|riot|battle\\.net|gog|roblox|opera|edge|chrome|brave|adobe|acrobat|creative cloud|itunes|cortana|update|updater|launcher|helper")) return "Safe to turn off: it still opens when you want it";
            return "";
        }

        public static string Set(string id, bool on, bool remember)
        {
            Map it = null; foreach (var m in List()) if (m.Str("id") == id) it = m;
            if (it == null) throw new Oh("That isn't in the list any more.");
            if (!it.Yes("mine")) throw new Oh("That one is set up for everyone on this PC. You can switch it in Windows' own list.");
            var p = id.Split(new[] { '|' }, 3); var b = new byte[12]; b[0] = (byte)(on ? 2 : 3);
            if (!on) Array.Copy(BitConverter.GetBytes(DateTime.Now.ToFileTime()), 0, b, 4, 8);
            using (var k = Registry.CurrentUser.CreateSubKey(Approved + p[1])) k.SetValue(p[2], b, RegistryValueKind.Binary);
            var said = it.Str("name") + (on ? " starts by itself again." : " won't start by itself any more.");
            if (remember) Oops.Add(on ? "Turned on " + it.Str("name") + " at startup" : "Stopped " + it.Str("name") + " starting by itself", "It still opens when you open it.", "startup", new Map { { "id", id }, { "on", !on } });
            return said;
        }
    }

    // ── what's running, added up by app ──────────────────────────────────────
    public class AppUse { public string Name, Exe, Path; public double Cpu, Memory; public int Count; public bool CanClose, Window; public List<int> Ids = new List<int>(); }
    public class Usage { public double Busy; public List<AppUse> Apps = new List<AppUse>(); }

    public static class Procs
    {
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long made, out long ended, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

        // never offered for closing: Windows would log you out, or the window you're reading would go
        static readonly Regex Keep = new Regex("^(system|idle|registry|memory compression|secure system|smss|csrss|wininit|winlogon|services|lsass|lsaiso|svchost|fontdrvhost|dwm|explorer|sihost|ctfmon|taskhostw|runtimebroker|searchhost|searchindexer|startmenuexperiencehost|shellexperiencehost|shellhost|textinputhost|securityhealth.*|msmpeng|nissrv|mpdefendercoreservice|spoolsv|audiodg|conhost|dllhost|wmiprvse|applicationframehost|systemsettings|lockapp|smartscreen|backgroundtaskhost|wudfhost|widget.*|msedgewebview2|diceboot)$", RegexOptions.IgnoreCase);

        static Usage last; static DateTime lastAt; static readonly object gate = new object();
        public static void Forget() { lock (gate) last = null; }
        /// <summary>Measure for most of a second (or give the answer from a moment ago).</summary>
        public static Usage Sample() { lock (gate) { if (last == null || (DateTime.UtcNow - lastAt).TotalSeconds > 4) { last = Measure(); lastAt = DateTime.UtcNow; } return last; } }

        static Usage Measure()
        {
            long i0, k0, u0, i1, k1, u1; var before = Times(); GetSystemTimes(out i0, out k0, out u0); Thread.Sleep(900); var after = Times(); GetSystemTimes(out i1, out k1, out u1);
            double all = Math.Max(1, (k1 - k0) + (u1 - u0)); var r = new Usage { Busy = Math.Max(0, Math.Min(100, 100 * (1 - (i1 - i0) / all))) }; var by = new Dictionary<string, AppUse>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
                using (p)
                {
                    try
                    {
                        if (p.Id <= 4) continue; AppUse a; if (!by.TryGetValue(p.ProcessName, out a)) { a = new AppUse { Exe = p.ProcessName, Path = PathOf(p.Id) }; by[p.ProcessName] = a; a.Name = NameOf(a); a.CanClose = Closable(a); }
                        long t0, t1; if (after.TryGetValue(p.Id, out t1)) { before.TryGetValue(p.Id, out t0); if (t0 > 0) a.Cpu += 100 * (t1 - t0) / all; }
                        a.Memory += p.PrivateMemorySize64 > 0 ? Math.Min(p.WorkingSet64, p.PrivateMemorySize64) : p.WorkingSet64; a.Count++; a.Ids.Add(p.Id); if (p.MainWindowHandle != IntPtr.Zero) a.Window = true;
                    }
                    catch { }
                }
            r.Apps.AddRange(by.Values); return r;
        }
        static Dictionary<int, long> Times() { var r = new Dictionary<int, long>(); foreach (var p in Process.GetProcesses()) using (p) { var h = OpenProcess(0x1000, false, p.Id); if (h == IntPtr.Zero) continue; long a, b, k, u; if (GetProcessTimes(h, out a, out b, out k, out u)) r[p.Id] = k + u; CloseHandle(h); } return r; }
        static string PathOf(int id) { var h = OpenProcess(0x1000, false, id); if (h == IntPtr.Zero) return ""; try { var b = new StringBuilder(1024); int n = b.Capacity; return QueryFullProcessImageName(h, 0, b, ref n) ? b.ToString() : ""; } finally { CloseHandle(h); } }
        /// <summary>What Windows' own pieces do, for the ones whose names say nothing.</summary>
        static readonly Dictionary<string, string> Plain = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "svchost", "Windows' background jobs" }, { "MsMpEng", "Virus protection" }, { "NisSrv", "Virus protection for the network" }, { "MpDefenderCoreService", "Virus protection's helper" }, { "WWAHost", "An app from the Store" }, { "msedgewebview2", "Pages inside apps" }, { "dwm", "Drawing the screen" }, { "SearchIndexer", "Windows Search" }, { "SearchHost", "The search box" }, { "explorer", "The taskbar and folders" },
            { "TiWorker", "Installing Windows updates" }, { "TrustedInstaller", "Installing Windows updates" }, { "MoUsoCoreWorker", "Looking for Windows updates" }, { "CompatTelRunner", "Windows' own check-up" }, { "audiodg", "Sound" }, { "spoolsv", "Printing" }, { "dllhost", "Windows' helpers" }, { "RuntimeBroker", "Permissions for Store apps" }, { "WmiPrvSE", "Answering questions about this PC" }, { "vmmem", "Virtual machines" }, { "vmmemWSL", "Linux for Windows" }, { "csrss", "Windows itself" }, { "services", "Windows itself" }, { "lsass", "Signing in" }, { "StartMenuExperienceHost", "The Start menu" }, { "ShellExperienceHost", "Windows' pop-ups" }, { "conhost", "Terminal windows" },
        };
        static string NameOf(AppUse a) { string plain; if (Plain.TryGetValue(a.Exe, out plain)) return plain; try { if (a.Path != "") { var d = (FileVersionInfo.GetVersionInfo(a.Path).FileDescription ?? "").Trim(); if (d != "" && d.Length <= 40 && !Regex.IsMatch(d, "host process|helper", RegexOptions.IgnoreCase)) return d; } } catch { } return a.Exe; }
        static bool Closable(AppUse a) { return a.Path != "" && !Keep.IsMatch(a.Exe) && !a.Path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase); }

        public static List<Map> List()
        {
            var s = Sample(); var l = new List<AppUse>(s.Apps); l.Sort((x, y) => (y.Cpu * 3 + y.Memory / 5e7).CompareTo(x.Cpu * 3 + x.Memory / 5e7)); var r = new List<Map>();
            foreach (var a in l) { if (r.Count >= 25) break; if (!a.CanClose && a.Cpu < 2 && a.Memory < 3e8) continue; r.Add(new Map { { "name", a.Name }, { "exe", a.Exe }, { "cpu", Math.Round(a.Cpu, 1) }, { "memory", a.Memory }, { "count", a.Count }, { "can", a.CanClose }, { "window", a.Window } }); }
            return r;
        }

        /// <summary>Close an app the way its own X does, so it can ask about saving. By force only when asked to.</summary>
        public static Map Close(string name, bool force)
        {
            Forget(); AppUse a = null; foreach (var x in Sample().Apps) if (string.Equals(x.Exe, name, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) { a = x; if (x.CanClose) break; }
            if (a == null) return new Map { { "ok", true }, { "said", name + " isn't running any more." } };
            if (!a.CanClose) throw new Oh(a.Name + " is part of Windows, so DiceBoot leaves it alone.");
            foreach (var id in a.Ids) try { using (var p = Process.GetProcessById(id)) { if (!string.Equals(p.ProcessName, a.Exe, StringComparison.OrdinalIgnoreCase)) continue; if (force) p.Kill(); else p.CloseMainWindow(); } } catch { }
            for (int i = 0; i < 20; i++) { Thread.Sleep(200); if (Left(a) == 0) { Oops.Add("Closed " + a.Name, "Open it again whenever you like."); return new Map { { "ok", true }, { "said", a.Name + " is closed." } }; } }
            return new Map { { "ok", false }, { "stuck", true }, { "said", a.Window ? a.Name + " is still open. It may be asking you to save something: have a look at its window." : a.Name + " runs in the background with no window to close, so it can only be stopped by force." } };
        }
        static int Left(AppUse a) { int n = 0; foreach (var p in Process.GetProcessesByName(a.Exe)) { n++; p.Dispose(); } return n; }
    }
}
