// The measuring: one check for each thing on the desk. All of it only reads, as you, with no administrator.
// The numbers go to Doctor.cs, which says what they mean.

using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace DiceBoot
{
    public class PartCheck { public string Part, Reading = ""; public List<Found> Found = new List<Found>(); }

    public static class Checks
    {
        [StructLayout(LayoutKind.Sequential)] struct MemStatus { public uint Length, Load; public ulong Total, Free, PageTotal, PageFree, VirtTotal, VirtFree, Ext; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemStatus m);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();

        public static readonly string[] Parts = { "cpu", "memory", "storage", "power", "internet", "sound", "printer", "screen", "devices", "security", "updates", "apps", "clock" };

        static PartCheck One(string part)
        {
            switch (part)
            {
                case "cpu": return Cpu(); case "memory": return Memory(); case "storage": return Storage(); case "power": return Power();
                case "internet": return Internet(); case "sound": return SoundPart(); case "printer": return Printer(); case "screen": return Display();
                case "devices": return Devices(); case "security": return Security(); case "updates": return Updates(); case "apps": return Apps(); case "clock": return Clock();
            }
            throw new Oh("DiceBoot doesn't know that part.");
        }

        /// <summary>Check these parts (all of them if none are named), telling the page about each as it's done.</summary>
        public static Map Run(List<string> which, Action<Map> tell)
        {
            var parts = new List<string>(); foreach (var p in Parts) if (which == null || which.Count == 0 || which.Contains(p)) parts.Add(p);
            var all = new List<Found>(); var maps = new List<Map>(); var gate = new object();
            Procs.Forget();
            Parallel.ForEach(parts, new ParallelOptions { MaxDegreeOfParallelism = 6 }, p =>
            {
                tell(new Map { { "event", "part" }, { "part", p }, { "state", "busy" } });
                PartCheck c = null; var job = Task.Run(() => { try { return One(p); } catch { return null; } });
                if (job.Wait(25000)) c = job.Result;
                if (c == null) c = new PartCheck { Part = p, Reading = "couldn't look", Found = new List<Found> { new Found { Id = p + "-unknown", Part = p, Level = "info", Title = "Couldn't check " + Name(p), Why = "Windows didn't answer. That usually sorts itself out after a restart." } } };
                var m = ToMap(c); lock (gate) { all.AddRange(c.Found); maps.Add(m); }
                tell(new Map { { "event", "part" }, { "part", p }, { "state", "done" }, { "check", m } });
            });
            return new Map { { "parts", maps }, { "score", Doctor.Score(all) } };
        }
        static string Name(string p) { return p == "internet" ? "the internet" : p == "devices" ? "what's plugged in" : p == "apps" || p == "updates" || p == "sound" || p == "security" ? p : "the " + (p == "cpu" ? "processor" : p); }
        static Map ToMap(PartCheck c) { var l = new List<Map>(); foreach (var f in c.Found) l.Add(f.ToMap()); return new Map { { "part", c.Part }, { "reading", c.Reading }, { "found", l } }; }

        // ── each part ──
        static PartCheck Cpu()
        {
            var s = Procs.Sample(); AppUse top = null; foreach (var a in s.Apps) if (top == null || a.Cpu > top.Cpu) top = a;
            return new PartCheck { Part = "cpu", Reading = Math.Round(s.Busy) + "% busy", Found = Doctor.Cpu(s.Busy, top == null ? "" : top.Name, top == null ? 0 : top.Cpu, top != null && top.CanClose) };
        }

        static PartCheck Memory()
        {
            var m = new MemStatus(); m.Length = (uint)Marshal.SizeOf(m); GlobalMemoryStatusEx(ref m);
            AppUse top = null; foreach (var a in Procs.Sample().Apps) if (a.CanClose && (top == null || a.Memory > top.Memory)) top = a;
            double promised = m.PageTotal > 0 ? 1 - (double)m.PageFree / m.PageTotal : 0;
            return new PartCheck { Part = "memory", Reading = Words.Size(m.Total - m.Free) + " of " + Words.Size(m.Total) + " used", Found = Doctor.Memory(m.Total, m.Free, promised, top == null ? "" : top.Name + " (" + Words.Size(top.Memory) + ")") };
        }

        static PartCheck Storage()
        {
            var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); var failing = new List<string>();
            foreach (var x in Wmi.Ask(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName, HealthStatus FROM MSFT_PhysicalDisk", "FriendlyName", "HealthStatus"))
                if (x.Num("HealthStatus", 0) == 1 || x.Num("HealthStatus", 0) == 2) failing.Add(x.Str("FriendlyName").Trim());
            return new PartCheck { Part = "storage", Reading = Words.Size(d.AvailableFreeSpace) + " free", Found = Doctor.Storage(d.TotalSize, d.AvailableFreeSpace, failing) };
        }

        public static bool HasBattery() { return (System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus & (System.Windows.Forms.BatteryChargeStatus.NoSystemBattery)) == 0 && System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.Unknown; }
        static PartCheck Power()
        {
            double days = GetTickCount64() / 86400000.0; bool bat = HasBattery(); int health = 0; string reading;
            if (bat)
            {
                double full = 0, design = 0;
                foreach (var x in Wmi.Ask(@"root\wmi", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity", "FullChargedCapacity")) full += x.Num("FullChargedCapacity", 0);
                foreach (var x in Wmi.Ask(@"root\wmi", "SELECT DesignedCapacity FROM BatteryStaticData", "DesignedCapacity")) design += x.Num("DesignedCapacity", 0);
                if (full > 0 && design > 0) health = (int)Math.Min(100, Math.Round(full / design * 100));
                var ps = System.Windows.Forms.SystemInformation.PowerStatus;
                reading = Math.Round(ps.BatteryLifePercent * 100) + "%" + (ps.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online ? ", plugged in" : ", on battery");
            }
            else reading = "on for " + Words.Ago(TimeSpan.FromDays(days));
            return new PartCheck { Part = "power", Reading = reading, Found = Doctor.Power(bat, health, days, Events("System", "Microsoft-Windows-Kernel-Power", 41, 14).Count) };
        }

        static PartCheck Internet()
        {
            var n = Net.Look();
            return new PartCheck { Part = "internet", Reading = n.Web ? (n.Signal >= 0 ? "Wi-Fi " + n.Signal + "%" : n.Ms >= 0 ? "working, " + n.Ms + " ms" : "working") : n.SignIn ? "waiting for you" : "not working", Found = Doctor.Internet(n) };
        }

        static PartCheck SoundPart()
        {
            bool on = Running("Audiosrv") != false; var s = on ? Sound.Look() : null;
            return new PartCheck { Part = "sound", Reading = s == null || s.Device == "" ? "no speakers" : s.Muted ? "muted" : "volume " + Math.Round(s.Volume * 100) + "%", Found = Doctor.Sounds(on, s == null ? "" : s.Device, s != null && s.Muted, s == null ? 0 : s.Volume) };
        }

        static PartCheck Printer()
        {
            int real = 0; var offline = new List<string>(); string main = "";
            foreach (var p in Wmi.Cim("SELECT Name, WorkOffline, Default, PortName FROM Win32_Printer", "Name", "WorkOffline", "Default", "PortName"))
            {
                var name = p.Str("Name"); var port = p.Str("PortName");
                if (port.StartsWith("PORTPROMPT", StringComparison.OrdinalIgnoreCase) || port.StartsWith("nul", StringComparison.OrdinalIgnoreCase) || port.StartsWith("SHRFAX", StringComparison.OrdinalIgnoreCase) || name.IndexOf("OneNote", StringComparison.OrdinalIgnoreCase) >= 0 || name.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase) || name == "Fax") continue; // these print to a file, not on paper
                real++; if (p.Yes("WorkOffline")) offline.Add(name); if (p.Yes("Default")) main = name;
            }
            int stuck = real > 0 ? Wmi.Cim("SELECT JobId FROM Win32_PrintJob", "JobId").Count : 0;
            return new PartCheck { Part = "printer", Reading = real == 0 ? "none set up" : stuck > 0 ? stuck + " waiting" : main != "" ? main : real + " set up", Found = Doctor.Printer(real, Running("Spooler") != false, stuck, offline) };
        }

        static PartCheck Display()
        {
            bool basic = false, broken = false, good = false; string card = "";
            foreach (var v in Wmi.Cim("SELECT Name, ConfigManagerErrorCode, CurrentHorizontalResolution FROM Win32_VideoController", "Name", "ConfigManagerErrorCode", "CurrentHorizontalResolution"))
            {
                var n = v.Str("Name"); var e = v.Num("ConfigManagerErrorCode", 0);
                if (n.IndexOf("Basic Display", StringComparison.OrdinalIgnoreCase) >= 0) basic = true; else if (e != 0 && e != 22) broken = true; else if (e == 0) { good = true; if (card == "" || v.Num("CurrentHorizontalResolution", 0) > 0) card = n; }
            }
            var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            return new PartCheck { Part = "screen", Reading = b.Width + " × " + b.Height, Found = Doctor.Display(basic && !good, broken && !good, card.Replace("(TM)", "").Replace("(R)", "").Trim()) };
        }

        static PartCheck Devices()
        {
            var broken = new List<string>(); int n = 0;
            foreach (var d in Wmi.Cim("SELECT Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0", "Name", "ConfigManagerErrorCode"))
            {
                var e = (int)d.Num("ConfigManagerErrorCode", 0); if (e == 22 || e == 24 || e == 45 || e == 47) continue; // switched off on purpose, or just not here
                var name = d.Str("Name"); if (name == "") name = "An unknown device"; if (!broken.Contains(name)) broken.Add(name); n++;
            }
            return new PartCheck { Part = "devices", Reading = n == 0 ? "all working" : Words.Count(n, "problem"), Found = Doctor.Devices(broken) };
        }

        static PartCheck Security()
        {
            bool? av = null; string name = ""; bool fresh = true, otherWall = false;
            foreach (var a in Wmi.Ask(@"root\SecurityCenter2", "SELECT displayName, productState FROM AntiVirusProduct", "displayName", "productState"))
            {
                int s = (int)a.Num("productState", 0); bool on = ((s >> 12) & 0xF) == 1;
                if (av == null) av = false; if (on && av != true) { av = true; name = a.Str("displayName"); fresh = ((s >> 4) & 0xF) == 0; }
            }
            foreach (var a in Wmi.Ask(@"root\SecurityCenter2", "SELECT productState FROM FirewallProduct", "productState")) if ((((int)a.Num("productState", 0) >> 12) & 0xF) == 1) otherWall = true;
            bool wall = true; foreach (var p in new[] { "StandardProfile", "PublicProfile" }) if (Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + p, "EnableFirewall", 1) ?? 1) == 0) wall = false;
            bool asks = Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA", 1) ?? 1) != 0;
            var f = Doctor.Security(av, name, fresh, wall || otherWall, asks);
            return new PartCheck { Part = "security", Reading = f[0].Level == "good" ? "protected" : "needs a look", Found = f };
        }

        public static bool RestartWaiting()
        {
            using (var a = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending"))
            using (var b = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired")) return a != null || b != null;
        }
        static PartCheck Updates()
        {
            bool restart = RestartWaiting(), off = false, paused = false; double days = -1; int build; int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0")), out build);
            off = Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\wuauserv", "Start", 3) ?? 3) == 4;
            DateTime until; if (DateTime.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "PauseUpdatesExpiryTime", "")), out until) && until.ToUniversalTime() > DateTime.UtcNow) paused = true;
            try
            {
                var t = Type.GetTypeFromProgID("Microsoft.Update.AutoUpdate"); dynamic au = Activator.CreateInstance(t); object last = au.Results.LastInstallationSuccessDate;
                if (last is DateTime && ((DateTime)last).Year > 2000) days = Math.Max(0, (DateTime.UtcNow - (DateTime)last).TotalDays);
            }
            catch { }
            var f = Doctor.Updates(restart, off, paused, days, build);
            return new PartCheck { Part = "updates", Reading = restart ? "restart waiting" : off ? "switched off" : paused ? "paused" : days < 0 ? "nothing waiting" : days < 1 ? "updated today" : "updated " + Words.Count((int)days, "day") + " ago", Found = f };
        }

        static PartCheck Apps()
        {
            int starting = 0; foreach (var s in Startup.List()) if (s.Yes("on")) starting++;
            var by = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); string worst = ""; int most = 0;
            foreach (var e in Events("Application", "Application Error", 1000, 7)) { var n = e; if (n == "") continue; int k; by.TryGetValue(n, out k); by[n] = ++k; if (k > most) { most = k; worst = n; } }
            int blue = Events("System", "Microsoft-Windows-WER-SystemErrorReporting", 1001, 14).Count;
            return new PartCheck { Part = "apps", Reading = Words.Count(starting, "starts", "start") + " by " + (starting == 1 ? "itself" : "themselves"), Found = Doctor.Apps(starting, Path.GetFileNameWithoutExtension(worst), most, blue) };
        }

        static PartCheck Clock()
        {
            var off = Net.ClockOff();
            return new PartCheck { Part = "clock", Reading = DateTime.Now.ToShortTimeString(), Found = Doctor.Clock(off) };
        }

        // ── helpers ──
        /// <summary>Is this part of Windows running? null: this PC doesn't have it.</summary>
        public static bool? Running(string service) { try { using (var s = new ServiceController(service)) return s.Status == ServiceControllerStatus.Running || s.Status == ServiceControllerStatus.StartPending; } catch { return null; } }

        /// <summary>The first word of each matching event in Windows' own log, newest first.</summary>
        static List<string> Events(string log, string from, int id, int days)
        {
            var r = new List<string>();
            try
            {
                var q = new EventLogQuery(log, PathType.LogName, "*[System[Provider[@Name='" + from + "'] and (EventID=" + id + ") and TimeCreated[timediff(@SystemTime) <= " + (long)days * 86400000L + "]]]") { ReverseDirection = true };
                using (var read = new EventLogReader(q)) for (var e = read.ReadEvent(); e != null && r.Count < 200; e = read.ReadEvent()) using (e) r.Add(e.Properties.Count > 0 ? Convert.ToString(e.Properties[0].Value) : "");
            }
            catch { }
            return r;
        }

        /// <summary>The PC itself, for the corner of the window.</summary>
        public static Map Pc()
        {
            string maker = "", model = "";
            foreach (var c in Wmi.Cim("SELECT Manufacturer, Model FROM Win32_ComputerSystem", "Manufacturer", "Model")) { maker = c.Str("Manufacturer").Trim(); model = c.Str("Model").Trim(); }
            Func<string, bool> real = s => s != "" && !System.Text.RegularExpressions.Regex.IsMatch(s, "to be filled|system (manufacturer|product name)|default string|^o\\.e\\.m", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var name = Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion", ""));
            int build; int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0")), out build);
            return new Map { { "name", Environment.MachineName }, { "model", real(model) ? (real(maker) && model.IndexOf(maker, StringComparison.OrdinalIgnoreCase) < 0 ? maker + " " : "") + model : HasBattery() ? "Your laptop" : "Your PC" }, { "windows", "Windows " + (build >= 22000 ? "11" : "10") + (name != "" ? " " + name : "") }, { "laptop", HasBattery() } };
        }
    }
}
