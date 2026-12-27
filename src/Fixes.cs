// Every fix DiceBoot can do. Each one says what it does and how long it takes before you press it.
// The ones marked Admin run in a separate copy of DiceBoot after Windows asks you Yes or No (Admin.cs).
// They use Windows' own repair tools, by full path, and take no words from the page: only which fix.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace DiceBoot
{
    /// <summary>Say how it's going: a few words, and 0 to 100 (or -1 when there's no telling).</summary>
    public delegate void Say(string text, int percent);

    public class Done
    {
        public bool Ok, Restart; public string Said;
        public Done(bool ok, string said, bool restart = false) { Ok = ok; Said = said; Restart = restart; }
        public Map ToMap() { return new Map { { "ok", Ok }, { "said", Said }, { "restart", Restart } }; }
    }

    public class Fix
    {
        public string Id, Label, Does, Time, Group, Ask; public bool Admin, Undo; public Func<Say, Done> Run;
        public Map ToMap() { return new Map { { "id", Id }, { "label", Label }, { "does", Does }, { "time", Time }, { "group", Group }, { "admin", Admin }, { "undo", Undo }, { "ask", Ask } }; }
    }

    public static class Fixes
    {
        public static readonly List<Fix> All = new List<Fix>
        {
            // ── quick ones, as you ──
            new Fix { Id = "explorer.restart", Group = "Windows", Label = "Restart the taskbar", Time = "5 seconds", Does = "Closes the taskbar, Start and desktop and opens them fresh. Good when they freeze or icons go missing.", Ask = "Open folder windows will close. Your apps stay open.", Run = RestartExplorer },
            new Fix { Id = "graphics.reset", Group = "Windows", Label = "Refresh the screen", Time = "2 seconds", Does = "Restarts the part that draws the screen. It goes black for a moment and may beep. Good for flickering or a frozen picture.", Run = ResetGraphics },
            new Fix { Id = "store.reset", Group = "Windows", Label = "Reset the Microsoft Store", Time = "30 seconds", Does = "Empties the Store's temporary files so it can download again. Your apps stay.", Run = s => { s("Resetting the Store", -1); var r = Shell.Run(Paths.Sys("WSReset.exe"), "", 90); return r.Code == 0 ? new Done(true, "The Store is reset. It opens by itself when it's ready.") : new Done(false, "The Store didn't finish resetting. Try it once more after a restart."); } },
            new Fix { Id = "temp.clean", Group = "Space", Label = "Clear out old leftovers", Time = "Under a minute", Does = "Deletes temporary files that apps left behind and haven't touched for two days. Never your own files.", Run = CleanTemp },
            new Fix { Id = "recycle.empty", Group = "Space", Label = "Empty the Recycle Bin", Time = "A few seconds", Does = "Deletes what's in the Recycle Bin for good.", Ask = "This can't be undone. Have a look in the Recycle Bin first if you're not sure.", Run = EmptyBin },
            new Fix { Id = "sound.unmute", Group = "Sound", Label = "Turn the sound on", Time = "Right away", Undo = true, Does = "Unmutes your speakers and sets the volume to a sensible level.", Run = Unmute },
            new Fix { Id = "dns.flush", Group = "Internet", Label = "Clear the website name list", Time = "Right away", Does = "Your PC remembers where websites live. This makes it look them up again. Good when one site won't open.", Run = s => { s("Clearing the list", -1); return Shell.Run(Paths.Sys("ipconfig.exe"), "/flushdns", 20).Code == 0 ? new Done(true, "Cleared. Try the website again.") : new Done(false, "Windows wouldn't clear it. Restarting the PC does the same thing."); } },
            new Fix { Id = "proxy.off", Group = "Internet", Label = "Go straight to the internet", Time = "Right away", Undo = true, Does = "Turns off a proxy, a middleman that web pages were being sent through.", Run = s => { if (!Net.ProxyOn) return new Done(true, "No proxy is on, so there was nothing to change."); Net.SetProxy(false); Oops.Add("Turned off the proxy", "Web pages go straight to the internet.", "proxy"); return new Done(true, "Done. Web pages go straight to the internet now."); } },
            new Fix { Id = "defender.update", Group = "Safety", Label = "Get the newest virus list", Time = "A minute", Does = "Teaches Windows' virus protection about the newest viruses.", Run = s => Defender(s, "-SignatureUpdate", 300, "Getting the newest list", "Your virus protection knows about the newest viruses now.") },
            new Fix { Id = "defender.scan", Group = "Safety", Label = "Look for viruses", Time = "2 to 10 minutes", Does = "Checks the places viruses hide, with Windows' own virus protection. You can keep using the PC.", Run = s => Defender(s, "-Scan -ScanType 1", 3600, "Looking in the places viruses hide", "All clear: no viruses found.") },

            // ── as administrator ──
            new Fix { Id = "adapter.restart", Group = "Internet", Admin = true, Label = "Turn the network off and on", Time = "15 seconds", Does = "Switches your Wi-Fi or network card off and on again.", Run = RestartCards },
            new Fix { Id = "net.renew", Group = "Internet", Admin = true, Label = "Ask the router for a new address", Time = "20 seconds", Does = "Your PC gets a fresh place on the network. Good when it says connected but nothing loads.", Run = s => { s("Asking the router", -1); Shell.Run(Paths.Sys("ipconfig.exe"), "/release", 40); var r = Shell.Run(Paths.Sys("ipconfig.exe"), "/renew", 60); return r.Code == 0 ? new Done(true, "Your PC has a fresh address.") : new Done(false, "The router didn't answer. Unplug it for 30 seconds, plug it in, and try again in 3 minutes."); } },
            new Fix { Id = "net.reset", Group = "Internet", Admin = true, Label = "Reset the network", Time = "30 seconds, then a restart", Does = "Puts Windows' network settings back to how they came. Your Wi-Fi passwords stay.", Ask = "If someone set up a fixed address or a work network on this PC, it may need setting up again.", Run = ResetNetwork },
            new Fix { Id = "audio.restart", Group = "Sound", Admin = true, Label = "Restart the sound", Time = "10 seconds", Does = "Stops and starts the part of Windows that plays sound.", Run = s => { s("Restarting the sound", -1); Service("Audiosrv", false); Service("AudioEndpointBuilder", false); Service("AudioEndpointBuilder", true); Service("Audiosrv", true); return Checks.Running("Audiosrv") == true ? new Done(true, "The sound has restarted. Try playing something.") : new Done(false, "The sound didn't start again. Restarting the PC usually does it."); } },
            new Fix { Id = "spooler.clear", Group = "Printer", Admin = true, Label = "Clear stuck printing", Time = "10 seconds", Does = "Throws away everything waiting to print and starts printing fresh.", Ask = "Anything waiting to print will be cancelled. Print it again after.", Run = ClearPrinting },
            new Fix { Id = "gear.restart", Group = "Devices", Admin = true, Label = "Reconnect USB devices", Time = "10 seconds", Does = "The same as unplugging every USB mouse and keyboard and plugging them back in. They stop for a moment.", Run = Reconnect },
            new Fix { Id = "ghub.clean", Group = "Devices", Admin = true, Label = "Clear out a broken G HUB", Time = "A minute", Does = "Takes Logitech G HUB off completely, with everything a half-finished install left behind. Then it can be installed again from My gear.", Ask = "G HUB forgets its profiles and macros. The mouse keeps working.", Run = GHub.Clear },
            new Fix { Id = "usb.awake", Group = "Devices", Label = "Keep USB devices awake", Time = "Right away", Undo = true, Does = "Stops Windows switching off USB things to save power. Good for a mouse, keyboard or headset that keeps dropping out. A laptop's battery runs down a little faster.", Run = KeepUsb },
            new Fix { Id = "bluetooth.restart", Group = "Devices", Admin = true, Label = "Restart Bluetooth", Time = "10 seconds", Does = "Stops and starts Bluetooth, so headphones and mice can connect again.", Run = s => { s("Restarting Bluetooth", -1); if (Checks.Running("bthserv") == null) return new Done(false, "This PC doesn't have Bluetooth."); Service("bthserv", false); Service("bthserv", true); return Checks.Running("bthserv") == true ? new Done(true, "Bluetooth has restarted. Turn your device off and on, and it should connect.") : new Done(false, "Bluetooth didn't start again. Restart the PC."); } },
            new Fix { Id = "time.sync", Group = "Windows", Admin = true, Label = "Set the clock right", Time = "10 seconds", Does = "Asks the internet what time it is and sets the clock.", Run = SyncClock },
            new Fix { Id = "firewall.on", Group = "Safety", Admin = true, Label = "Turn the firewall on", Time = "Right away", Does = "Keeps strangers on the network out of your PC.", Run = s => { s("Turning it on", -1); return Shell.Run(Paths.Sys("netsh.exe"), "advfirewall set allprofiles state on", 30).Code == 0 ? new Done(true, "The firewall is on.") : new Done(false, "Windows wouldn't turn it on. If this is a work or school PC, they may look after it."); } },
            new Fix { Id = "update.reset", Group = "Windows", Admin = true, Label = "Unstick Windows Update", Time = "A minute", Does = "Throws away half-finished update downloads and starts Windows Update fresh. It downloads them again.", Run = ResetUpdates },
            new Fix { Id = "sfc", Group = "Windows", Admin = true, Label = "Repair Windows", Time = "10 to 30 minutes", Does = "Checks every file Windows is made of and replaces broken ones with good copies from Microsoft. Your own files aren't touched.", Run = RepairWindows },
            new Fix { Id = "disk.scan", Group = "Windows", Admin = true, Label = "Check the drive for mistakes", Time = "1 to 10 minutes", Does = "Looks through the drive's list of files for mistakes. You can keep working.", Run = ScanDrive },
            new Fix { Id = "restore.point", Group = "Safety", Admin = true, Label = "Save a way back", Time = "A minute", Does = "Makes a restore point: if something goes wrong later, Windows can go back to how it is now.", Run = SavePoint },
        };

        public static Fix Get(string id) { foreach (var f in All) if (f.Id == id) return f; return null; }

        // ── as you ──
        static Done RestartExplorer(Say say)
        {
            say("Closing the taskbar", -1); int me = Process.GetCurrentProcess().SessionId;
            foreach (var p in Process.GetProcessesByName("explorer")) using (p) try { if (p.SessionId == me) { p.Kill(); p.WaitForExit(4000); } } catch { }
            say("Opening it fresh", -1);
            for (int i = 0; i < 12; i++) { Thread.Sleep(250); if (Process.GetProcessesByName("explorer").Length > 0) break; } // Windows usually brings it back itself
            if (Process.GetProcessesByName("explorer").Length == 0) Shell.Open(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
            return new Done(true, "The taskbar is back, fresh.");
        }

        [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, int flags, IntPtr extra);
        static Done ResetGraphics(Say say)
        {
            say("Refreshing the screen", -1); byte[] keys = { 0x5B, 0x11, 0x10, 0x42 }; // Windows + Ctrl + Shift + B, Windows' own shortcut for this
            foreach (var k in keys) keybd_event(k, 0, 0, IntPtr.Zero); Array.Reverse(keys); foreach (var k in keys) keybd_event(k, 0, 2, IntPtr.Zero);
            Thread.Sleep(2500); return new Done(true, "The screen has been refreshed.");
        }

        static Done CleanTemp(Say say)
        {
            long freed = 0; int n = 0; var dir = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');
            // only ever the user's own temporary folder, whatever TEMP has been pointed at
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!dir.StartsWith(local + "\\", StringComparison.OrdinalIgnoreCase) || !dir.EndsWith("Temp", StringComparison.OrdinalIgnoreCase)) return new Done(false, "Your temporary folder is somewhere unusual, so DiceBoot left it alone.");
            say("Looking for old leftovers", -1); Sweep(dir, DateTime.UtcNow.AddDays(-2), ref freed, ref n, say);
            if (n > 0) Oops.Add("Cleared out old leftovers", Words.Count(n, "temporary file") + ", " + Words.Size(freed) + ".");
            return new Done(true, n == 0 ? "Nothing old to clear out: it's already tidy." : "Freed " + Words.Size(freed) + " by clearing " + Words.Count(n, "old temporary file") + ".");
        }
        /// <summary>Delete files nobody has touched since `before`, and folders left empty. Never follows a link out of the folder.</summary>
        public static void Sweep(string dir, DateTime before, ref long freed, ref int n, Say say)
        {
            string[] files, dirs; try { files = Directory.GetFiles(dir); dirs = Directory.GetDirectories(dir); } catch { return; }
            foreach (var f in files) try { var i = new FileInfo(f); if ((i.Attributes & FileAttributes.ReparsePoint) != 0 || i.LastWriteTimeUtc > before || i.CreationTimeUtc > before) continue; long size = i.Length; i.Attributes = FileAttributes.Normal; i.Delete(); freed += size; if (++n % 200 == 0) say("Cleared " + Words.Size(freed) + " so far", -1); } catch { /* in use: leave it */ }
            foreach (var d in dirs) try { var i = new DirectoryInfo(d); if ((i.Attributes & FileAttributes.ReparsePoint) != 0) continue; var made = i.CreationTimeUtc; Sweep(d, before, ref freed, ref n, say); if (made < before && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); } catch { }
        }

        [StructLayout(LayoutKind.Sequential)] struct BinInfo { public int Size; public long Bytes, Items; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref BinInfo i);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr h, string root, int flags);
        public static Map Bin() { var b = new BinInfo(); b.Size = Marshal.SizeOf(b); return SHQueryRecycleBin(null, ref b) == 0 ? new Map { { "items", b.Items }, { "bytes", b.Bytes } } : new Map { { "items", 0 }, { "bytes", 0 } }; }
        static Done EmptyBin(Say say)
        {
            var b = Bin(); if (b.Num("items", 0) == 0) return new Done(true, "The Recycle Bin is already empty.");
            say("Emptying it", -1); int r = SHEmptyRecycleBin(IntPtr.Zero, null, 7); if (r != 0) return new Done(false, "Windows couldn't empty all of it. Something in it may be open.");
            Oops.Add("Emptied the Recycle Bin", Words.Count((int)b.Num("items", 0), "thing") + ", " + Words.Size(b.Num("bytes", 0)) + "."); return new Done(true, "Empty. That freed " + Words.Size(b.Num("bytes", 0)) + ".");
        }

        static Done Reconnect(Say say)
        {
            var ids = new List<string>(); foreach (var d in Wmi.Cim("SELECT DeviceID FROM Win32_PnPEntity WHERE PNPClass = 'HIDClass' AND Present = TRUE", "DeviceID")) if (Regex.IsMatch(d.Str("DeviceID"), @"^USB\\VID_[0-9A-F]{4}&PID_[0-9A-F]{4}[\w&\\.-]*$", RegexOptions.IgnoreCase)) ids.Add(d.Str("DeviceID"));
            if (ids.Count == 0) return new Done(false, "Windows can't see any USB mouse or keyboard. Try another socket."); int ok = 0; bool again = false;
            for (int i = 0; i < ids.Count; i++) { say("Reconnecting", i * 100 / ids.Count); var r = Shell.Run(Paths.Sys("pnputil.exe"), "/restart-device \"" + ids[i] + "\"", 20); if (r.Code == 0 || r.Code == 3010) ok++; if (r.Code == 3010) again = true; }
            return ok == 0 ? new Done(false, "Windows wouldn't reconnect them. Unplug them and plug them back in instead.") : new Done(true, "Reconnected. Give them a few seconds.", again);
        }

        const string UsbGroup = "2a737441-1930-4402-8d77-b2bebba308a3", UsbSetting = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";
        public static void UsbSleep(int ac, int dc) { foreach (var a in new[] { "/setacvalueindex SCHEME_CURRENT " + UsbGroup + " " + UsbSetting + " " + (ac == 0 ? 0 : 1), "/setdcvalueindex SCHEME_CURRENT " + UsbGroup + " " + UsbSetting + " " + (dc == 0 ? 0 : 1), "/setactive SCHEME_CURRENT" }) if (Shell.Run(Paths.Sys("powercfg.exe"), a, 15).Code != 0) throw new Oh("Windows didn't take that change."); }
        static Done KeepUsb(Say say)
        {
            var m = Regex.Matches(Shell.Run(Paths.Sys("powercfg.exe"), "/q SCHEME_CURRENT " + UsbGroup + " " + UsbSetting, 15).Out, @"0x([0-9a-f]{8})\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline); int n = m.Count, ac = n > 1 ? Convert.ToInt32(m[n - 2].Groups[1].Value, 16) : 1, dc = n > 1 ? Convert.ToInt32(m[n - 1].Groups[1].Value, 16) : 1;
            if (ac == 0 && dc == 0) return new Done(true, "USB devices were already kept awake."); UsbSleep(0, 0); Oops.Add("Kept USB devices awake", "Windows doesn't switch them off to save power.", "usbsleep", new Map { { "ac", ac }, { "dc", dc } }); return new Done(true, "Windows won't switch them off any more.");
        }

        static Done Unmute(Say say)
        {
            var s = Sound.Look(); if (s.Device == "") return new Done(false, "Windows can't find any speakers or headphones. Check they're plugged in and switched on.");
            float want = s.Volume < 0.2f ? 0.4f : s.Volume; if (!s.Muted && want == s.Volume) return new Done(true, "The sound was already on, at " + Math.Round(s.Volume * 100) + "%.");
            Sound.Put(want, false); Oops.Add("Turned the sound on", s.Device + ", volume " + Math.Round(want * 100) + "%.", "sound", new Map { { "volume", s.Volume }, { "muted", s.Muted } });
            return new Done(true, s.Device + " is on, at " + Math.Round(want * 100) + "%.");
        }

        static Done Defender(Say say, string args, int seconds, string doing, string fine)
        {
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe");
            if (!File.Exists(exe)) return new Done(false, "Windows' own virus protection isn't on this PC.");
            say(doing, -1); var r = Shell.Run(exe, args, seconds, t => { var m = Regex.Match(t, @"(\d{1,3})%"); if (m.Success) say(doing, int.Parse(m.Groups[1].Value)); });
            if (r.Code == 0) return new Done(true, fine);
            if (r.Code == 2 && args.StartsWith("-Scan")) return new Done(false, "It found something, or couldn't finish. Open Windows Security, Virus & threat protection, to see what and deal with it.");
            return new Done(false, "Windows' virus protection didn't answer. If you use another antivirus app, use that one instead.");
        }

        // ── as administrator ──
        static void Service(string name, bool on)
        {
            try
            {
                using (var s = new ServiceController(name))
                {
                    if (on) { if (s.Status == ServiceControllerStatus.Stopped) s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(25)); }
                    else { if (s.Status != ServiceControllerStatus.Stopped && s.Status != ServiceControllerStatus.StopPending) s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(25)); }
                }
            }
            catch { /* not on this PC, or it wouldn't: each fix checks how things ended up */ }
        }

        static Done RestartCards(Say say)
        {
            var cards = Net.Cards(); if (cards.Length == 0) return new Done(false, "DiceBoot can't find a network card in this PC.");
            foreach (var c in cards) { say("Turning " + c + " off", -1); Shell.Run(Paths.Sys("netsh.exe"), "interface set interface name=" + Shell.Quote(c) + " admin=disabled", 20); }
            Thread.Sleep(2000); bool ok = true;
            foreach (var c in cards) { say("Turning " + c + " on", -1); if (Shell.Run(Paths.Sys("netsh.exe"), "interface set interface name=" + Shell.Quote(c) + " admin=enabled", 20).Code != 0) ok = false; }
            say("Waiting for it to connect", -1); Thread.Sleep(7000);
            return ok ? new Done(true, "The network is back on. Give it a few seconds, then try a website.") : new Done(false, "One of the network cards didn't come back on. Restart the PC and it will.");
        }

        static Done ResetNetwork(Say say)
        {
            say("Saving a way back first", 10); Point(); say("Resetting the network", 60); var a = Shell.Run(Paths.Sys("netsh.exe"), "winsock reset", 40); var b = Shell.Run(Paths.Sys("netsh.exe"), "int ip reset", 40); say("Clearing the name list", 90); Shell.Run(Paths.Sys("ipconfig.exe"), "/flushdns", 20);
            return a.Code == 0 ? new Done(true, "Reset. It takes effect when your PC restarts.", true) : new Done(false, "Windows wouldn't reset the network" + (b.Code == 0 ? " completely" : "") + ". Restart and try again.");
        }

        static Done ClearPrinting(Say say)
        {
            say("Stopping printing", -1); Service("Spooler", false); int n = 0;
            if (Checks.Running("Spooler") == false) { say("Throwing away what's stuck", -1); try { foreach (var f in Directory.GetFiles(Paths.Sys(@"spool\PRINTERS"))) { var x = Path.GetExtension(f).ToLowerInvariant(); if (x == ".spl" || x == ".shd" || x == ".tmp") try { File.Delete(f); n++; } catch { } } } catch { } }
            say("Starting printing", -1); Service("Spooler", true);
            return Checks.Running("Spooler") == true ? new Done(true, n > 0 ? "The queue is empty. Try printing again." : "Printing has restarted. Nothing was stuck.") : new Done(false, "Printing didn't start again. Restart the PC.");
        }

        static Done SyncClock(Say say)
        {
            say("Asking what time it is", -1); Service("w32time", true); var r = Shell.Run(Paths.Sys("w32tm.exe"), "/resync /force", 40);
            return r.Code == 0 ? new Done(true, "The clock is set: " + DateTime.Now.ToShortTimeString() + ".") : new Done(false, "The time servers didn't answer. Check the internet works, then try again.");
        }

        static Done ResetUpdates(Say say)
        {
            say("Saving a way back first", 10); Point(); say("Stopping Windows Update", 30); Service("wuauserv", false); Service("bits", false);
            var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); var now = Path.Combine(win, "SoftwareDistribution"); bool moved = false;
            say("Putting the stuck downloads aside", 60);
            for (int i = 0; i < 5 && !moved; i++) { try { if (Directory.Exists(now)) Directory.Move(now, now + ".old-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")); moved = true; } catch { Service("wuauserv", false); Thread.Sleep(1500); } }
            say("Starting it fresh", 85); Shell.Run(Paths.Sys("sc.exe"), "config wuauserv start= demand", 15); Service("bits", true); Service("wuauserv", true);
            return moved ? new Done(true, "Windows Update has a clean start. Open it and click Check for updates.") : new Done(false, "Windows is using those files right now. Restart the PC and run this again.");
        }

        static Done RepairWindows(Say say)
        {
            Action<string> part1 = t => { var m = Regex.Match(t, @"(\d{1,3})[.,]\d%"); if (m.Success) say("Step 1 of 2: getting good copies", int.Parse(m.Groups[1].Value) / 2); };
            Action<string> part2 = t => { var m = Regex.Match(t, @"(\d{1,3})\s?%"); if (m.Success) say("Step 2 of 2: checking every file", 50 + int.Parse(m.Groups[1].Value) / 2); };
            say("Step 1 of 2: getting good copies", 0); var a = Shell.Run(Paths.Sys("Dism.exe"), "/Online /Cleanup-Image /RestoreHealth", 3600, part1);
            say("Step 2 of 2: checking every file", 50); var b = Shell.Run(Paths.Sys("sfc.exe"), "/scannow", 3600, part2, Encoding.Unicode);
            var said = b.Out.Replace("\0", "");
            if (said.IndexOf("did not find any integrity violations", StringComparison.OrdinalIgnoreCase) >= 0) return new Done(true, "Every part of Windows is in order. Nothing needed repairing.");
            if (said.IndexOf("successfully repaired", StringComparison.OrdinalIgnoreCase) >= 0) return new Done(true, "Some of Windows was broken, and it's repaired now. Restart to finish.", true);
            if (said.IndexOf("unable to fix", StringComparison.OrdinalIgnoreCase) >= 0) return new Done(false, "Some broken files couldn't be repaired. Restart and run this once more. If it says the same, it's time to ask someone.");
            if (b.Code == 0 && a.Code == 0) return new Done(true, "Windows has been checked. Restart to finish.", true);
            return new Done(false, "The repair didn't finish. Restart the PC and try again.");
        }

        static Done ScanDrive(Say say)
        {
            var drive = Path.GetPathRoot(Environment.SystemDirectory).TrimEnd('\\'); say("Checking " + drive, -1);
            var r = Shell.Run(Paths.Sys("chkdsk.exe"), drive + " /scan", 3600, t => { var m = Regex.Match(t, @"(\d{1,3}) ?%"); if (m.Success) say("Checking " + drive, int.Parse(m.Groups[1].Value)); });
            return r.Code == 0 ? new Done(true, "The drive's list of files is in order.") : new Done(false, "It found mistakes that need a restart to mend. Restart your PC: Windows fixes them as it starts. Copy anything precious somewhere else first.", true);
        }

        static bool Point()
        {
            try
            {
                using (var c = new System.Management.ManagementClass(new System.Management.ManagementScope(@"\\localhost\root\default"), new System.Management.ManagementPath("SystemRestore"), null))
                using (var p = c.GetMethodParameters("CreateRestorePoint"))
                {
                    p["Description"] = "DiceBoot"; p["RestorePointType"] = 12; p["EventType"] = 100;
                    using (var o = c.InvokeMethod("CreateRestorePoint", p, null)) return Convert.ToInt32(o["ReturnValue"]) == 0;
                }
            }
            catch { return false; }
        }
        static Done SavePoint(Say say) { say("Saving how things are now", -1); return Point() ? new Done(true, "Saved. To go back to it: press Start, type Create a restore point, open it, and click System Restore.") : new Done(false, "System Protection is off on this PC, so Windows can't save one. Press Start, type Create a restore point, open it, choose Configure and turn it on."); }
    }
}
