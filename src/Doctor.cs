// The judging: numbers in, plain words out. Nothing in here looks at the PC, so tests/Tests.cs can check every answer.
//
// Level: "bad" (worth fixing now), "warn" (keep an eye on it), "info" (just so you know), "good".
// A finding can carry a fix (Fixes.cs), a page of Windows' Settings to open, or a tool of DiceBoot's own.

using System;
using System.Collections.Generic;

namespace DiceBoot
{
    public class Found
    {
        public string Id, Part, Level, Title, Why, Fix, Arg, Label, Open, OpenLabel, Tool, ToolLabel;
        public string[] Steps;
        /// <summary>Quick, needs no administrator, and can be undone: safe for "Fix the easy ones".</summary>
        public bool Easy;
        public Map ToMap()
        {
            return new Map { { "id", Id }, { "part", Part }, { "level", Level }, { "title", Title }, { "why", Why }, { "fix", Fix }, { "arg", Arg }, { "label", Label },
                { "open", Open }, { "openLabel", OpenLabel }, { "tool", Tool }, { "toolLabel", ToolLabel }, { "steps", Steps }, { "easy", Easy } };
        }
    }

    public class NetFacts { public bool Plugged, HasWifi, Router, Ping, Names, Web, WebDirect, SignIn, Proxy; public int Ms = -1, Signal = -1; }

    public static class Doctor
    {
        public const double GB = 1073741824.0;
        static Found F(string id, string part, string level, string title, string why) { return new Found { Id = id, Part = part, Level = level, Title = title, Why = why }; }

        // ── the processor ──
        public static List<Found> Cpu(double busy, string top, double topShare, bool canClose)
        {
            var r = new List<Found>();
            if (!string.IsNullOrEmpty(top) && topShare >= 35)
            {
                var f = F("busy", "cpu", topShare >= 60 ? "bad" : "warn", top + " is hogging the processor",
                    "It's using " + Math.Round(topShare) + "% of everything your PC can do, so the rest has to wait. That makes it slow, warm and loud.");
                if (canClose) { f.Fix = "app.close"; f.Arg = top; f.Label = "Close " + top; } else f.Why += " It's part of Windows, and usually settles down in a few minutes.";
                f.Tool = "hogs"; f.ToolLabel = "See what's running"; r.Add(f);
            }
            else if (busy >= 85) r.Add(new Found { Id = "busy", Part = "cpu", Level = "warn", Title = "Your PC is flat out", Why = "The processor is " + Math.Round(busy) + "% busy with lots of things at once.", Tool = "hogs", ToolLabel = "See what's running" });
            else r.Add(F("cpu-ok", "cpu", "good", "The processor has room to spare", Math.Round(busy) + "% busy."));
            return r;
        }

        // ── memory ──
        public static List<Found> Memory(double total, double free, double promised, string top)
        {
            var r = new List<Found>(); if (total <= 0) return r;
            double left = free / total;
            if (left < 0.05 || promised > 0.96) r.Add(new Found { Id = "memory", Part = "memory", Level = "bad", Title = "Your PC has run out of memory", Why = "Only " + Words.Size(free) + " of " + Words.Size(total) + " is left, so it's using the drive instead, which is much slower." + (top != "" ? " " + top + " is using the most." : ""), Tool = "hogs", ToolLabel = "Close something big" });
            else if (left < 0.12 || promised > 0.9) r.Add(new Found { Id = "memory", Part = "memory", Level = "warn", Title = "Memory is getting tight", Why = Words.Size(free) + " of " + Words.Size(total) + " is left." + (top != "" ? " " + top + " is using the most." : "") + " Closing browser tabs helps the most.", Tool = "hogs", ToolLabel = "See what's using it" });
            else r.Add(F("memory-ok", "memory", "good", "Plenty of memory", Words.Size(total - free) + " of " + Words.Size(total) + " in use."));
            if (total < 5 * GB) r.Add(F("memory-small", "memory", "info", "This PC doesn't have much memory", "It has " + Words.Size(total) + ". Windows itself likes 8 GB or more, so keep only a few things open at once. If it still feels slow after everything here is fixed, more memory is what helps."));
            return r;
        }

        // ── the drive ──
        public static List<Found> Storage(double total, double free, IList<string> failing)
        {
            var r = new List<Found>();
            foreach (var d in failing) r.Add(new Found { Id = "drive-failing", Part = "storage", Level = "bad", Title = "A drive says it's failing", Why = d + " is warning that it may stop working. Nothing in software can mend that.", Steps = new[] { "Copy your photos and documents to a USB drive or OneDrive today.", "Don't defragment it or run big scans: that works it harder.", "Then have the drive replaced. A repair shop can do it, and move everything over." } });
            if (total > 0)
            {
                double pct = free / total;
                if (free < 6 * GB || pct < 0.04) r.Add(new Found { Id = "space", Part = "storage", Level = "bad", Title = "Your drive is almost full", Why = "Only " + Words.Size(free) + " is left. Windows needs room to work, and updates fail without it.", Fix = "temp.clean", Label = "Clear out old leftovers", Tool = "space", ToolLabel = "Find what's big" });
                else if (free < 20 * GB || pct < 0.1) r.Add(new Found { Id = "space", Part = "storage", Level = "warn", Title = "Space is getting low", Why = Words.Size(free) + " is left of " + Words.Size(total) + ".", Fix = "temp.clean", Label = "Clear out old leftovers", Tool = "space", ToolLabel = "Find what's big" });
                else r.Add(F("space-ok", "storage", "good", "Plenty of space", Words.Size(free) + " free of " + Words.Size(total) + "."));
            }
            return r;
        }

        // ── power: the battery, how long it's been on, sudden switch-offs ──
        public static List<Found> Power(bool battery, int health, double daysOn, int sudden)
        {
            var r = new List<Found>();
            if (battery && health > 0 && health < 60) r.Add(new Found { Id = "battery-worn", Part = "power", Level = "bad", Title = "The battery is worn out", Why = "It only holds " + health + "% of what it did new, so it runs out quickly.", Steps = new[] { "Keep the charger with you for now.", "A new battery fixes it. A repair shop can fit one, or look up your laptop's model with the word battery." } });
            else if (battery && health > 0 && health < 80) r.Add(new Found { Id = "battery-worn", Part = "power", Level = "warn", Title = "The battery is wearing out", Why = "It holds " + health + "% of what it did new. That's normal after a few years.", Open = "ms-settings:powersleep", OpenLabel = "Battery settings" });
            if (sudden >= 3) r.Add(new Found { Id = "sudden-off", Part = "power", Level = "warn", Title = "Your PC has switched off suddenly " + sudden + " times", Why = "In the last two weeks. Holding the power button counts, but so do a loose cable, a power cut and overheating.", Steps = new[] { "Push the power cable firmly into the PC and into the wall.", "Feel for air coming out of the vents. If they're dusty, turn the PC off and brush them clean.", "To turn off, use Start, then Power, rather than the button." } });
            if (daysOn >= 14) r.Add(new Found { Id = "restart", Part = "power", Level = "bad", Title = "It hasn't restarted in " + Math.Floor(daysOn) + " days", Why = "Things pile up. A restart clears them out and fixes more problems than anything else. (Shut down doesn't do the same: Windows saves its place and brings it back.)", Fix = "restart", Label = "Restart now" });
            else if (daysOn >= 7) r.Add(new Found { Id = "restart", Part = "power", Level = "warn", Title = "It's been on for " + Math.Floor(daysOn) + " days", Why = "A restart every week or so keeps things quick.", Fix = "restart", Label = "Restart now" });
            if (r.Count == 0) r.Add(F("power-ok", "power", "good", battery ? "Power and battery are fine" : "Power is fine", daysOn < 1 ? "Started today." : "Started " + Words.Count((int)Math.Floor(daysOn), "day") + " ago."));
            return r;
        }

        // ── the internet: which link in the chain is broken? ──
        public static List<Found> Internet(NetFacts n)
        {
            var r = new List<Found>();
            if (n.SignIn) r.Add(new Found { Id = "net-signin", Part = "internet", Level = "bad", Title = "This Wi-Fi wants you to sign in", Why = "You're connected, but the network is waiting for you on a page of its own, like in a hotel or a café.", Open = "wifi-signin", OpenLabel = "Open the sign-in page" });
            else if (!n.Plugged) r.Add(new Found { Id = "net-off", Part = "internet", Level = "bad", Title = n.HasWifi ? "You're not connected to Wi-Fi" : "No network cable is plugged in", Why = "Your PC isn't connected to any network right now.", Steps = n.HasWifi ? new[] { "Click the Wi-Fi symbol at the bottom right of the screen.", "If Airplane mode is lit up, click it to turn it off.", "Pick your network's name and click Connect. The password is often on a sticker on the router." } : new[] { "Find the network socket on the back of the PC and push the cable in until it clicks.", "Check the other end, in the router, the same way." }, Open = n.HasWifi ? "ms-settings:network-wifi" : "ms-settings:network-ethernet", OpenLabel = "Network settings" });
            else if (!n.Web && n.WebDirect && n.Proxy) r.Add(new Found { Id = "net-proxy", Part = "internet", Level = "bad", Title = "Something is blocking the way", Why = "Windows is set to send everything through a \"proxy\" that isn't answering. An app you removed may have left it behind. The internet works fine without it.", Fix = "proxy.off", Label = "Go straight to the internet", Easy = true });
            else if (!n.Web && n.Ping && !n.Names) r.Add(new Found { Id = "net-names", Part = "internet", Level = "bad", Title = "Your PC can't look up website names", Why = "The connection works, but turning names like example.com into addresses doesn't.", Fix = "dns.flush", Label = "Clear the name list" });
            else if (!n.Web && !n.Ping && n.Router) r.Add(new Found { Id = "net-outside", Part = "internet", Level = "bad", Title = "The router works, the internet doesn't", Why = "Your PC can reach the router, but nothing comes back from beyond it. So it isn't your PC.", Steps = new[] { "Unplug the router from the wall. Count to 30.", "Plug it back in and give it 3 minutes.", "Still nothing? Check if your phone works on the same Wi-Fi. If it doesn't either, call your internet company." } });
            else if (!n.Web && !n.Ping) r.Add(new Found { Id = "net-router", Part = "internet", Level = "bad", Title = "The network isn't answering", Why = "You're connected, but neither the router nor the internet replies.", Fix = "adapter.restart", Label = "Turn the network off and on" });
            else if (!n.Web) r.Add(new Found { Id = "net-web", Part = "internet", Level = "bad", Title = "Websites aren't loading", Why = "The internet replies, but web pages don't come through.", Fix = "dns.flush", Label = "Clear the name list" });
            else if (n.Signal >= 0 && n.Signal < 35) r.Add(new Found { Id = "net-weak", Part = "internet", Level = "warn", Title = "The Wi-Fi signal is weak", Why = "It's at " + n.Signal + "%, so pages load slowly and calls break up.", Steps = new[] { "Move closer to the router, or move the router into the open: not in a cupboard or behind the TV.", "If your PC never moves, a network cable beats any Wi-Fi." } });
            else if (n.Ms > 200) r.Add(F("net-slow", "internet", "warn", "The internet is slow to answer", "Each click takes " + n.Ms + " thousandths of a second to come back. Someone may be downloading or streaming on the same network."));
            else r.Add(F("net-ok", "internet", "good", "The internet works", n.Ms > 0 ? "It answers in " + n.Ms + " ms." : "Websites load fine."));
            return r;
        }

        // ── sound ──
        public static List<Found> Sounds(bool service, string device, bool muted, double volume)
        {
            var r = new List<Found>();
            if (!service) r.Add(new Found { Id = "sound-stopped", Part = "sound", Level = "bad", Title = "Windows' sound has stopped", Why = "The part of Windows that plays sound isn't running.", Fix = "audio.restart", Label = "Start it again" });
            else if (string.IsNullOrEmpty(device)) r.Add(new Found { Id = "sound-none", Part = "sound", Level = "warn", Title = "Nothing is plugged in to play sound", Why = "Windows can't find any speakers or headphones.", Steps = new[] { "Plug your speakers or headphones in. The green socket is usually the right one.", "Bluetooth ones: turn them on, and connect them in Bluetooth settings." }, Open = "ms-settings:sound", OpenLabel = "Sound settings" });
            else if (muted) r.Add(new Found { Id = "sound-muted", Part = "sound", Level = "warn", Title = "The sound is muted", Why = device + " is on, but muted.", Fix = "sound.unmute", Label = "Unmute it", Easy = true });
            else if (volume < 0.04) r.Add(new Found { Id = "sound-low", Part = "sound", Level = "warn", Title = "The volume is all the way down", Why = device + " is on, but the volume is at " + Math.Round(volume * 100) + "%.", Fix = "sound.unmute", Label = "Turn it up", Easy = true });
            else r.Add(F("sound-ok", "sound", "good", "Sound is on", device + ", volume " + Math.Round(volume * 100) + "%."));
            return r;
        }

        // ── printers ──
        public static List<Found> Printer(int printers, bool service, int stuck, IList<string> offline)
        {
            var r = new List<Found>();
            if (printers == 0) { r.Add(F("printer-none", "printer", "good", "No printer set up", "That's fine if you don't have one.")); return r; }
            if (!service) r.Add(new Found { Id = "printer-stopped", Part = "printer", Level = "bad", Title = "Printing has stopped", Why = "The part of Windows that talks to printers isn't running.", Fix = "spooler.clear", Label = "Start it again" });
            else if (stuck > 0) r.Add(new Found { Id = "printer-stuck", Part = "printer", Level = "warn", Title = Words.Count(stuck, "page is", "pages are") + " waiting to print", Why = "If nothing is coming out, one is stuck and holding up the rest.", Fix = "spooler.clear", Label = "Clear the queue" });
            if (offline.Count > 0) r.Add(new Found { Id = "printer-offline", Part = "printer", Level = "info", Title = Words.List(offline) + (offline.Count == 1 ? " is" : " are") + " offline", Why = "It may just be switched off or asleep.", Steps = new[] { "Turn the printer off and on, and wait a minute.", "Make sure it's on the same Wi-Fi as this PC. Its little screen or its app tells you." }, Open = "ms-settings:printers", OpenLabel = "Printer settings" });
            if (r.Count == 0) r.Add(F("printer-ok", "printer", "good", "Printing is ready", Words.Count(printers, "printer") + " set up, nothing stuck."));
            return r;
        }

        // ── the screen and what draws it ──
        public static List<Found> Display(bool basic, bool broken, string card)
        {
            var r = new List<Found>();
            if (broken || basic) r.Add(new Found { Id = "graphics", Part = "screen", Level = "bad", Title = "The graphics driver is missing", Why = "Windows is drawing the screen in its slow, basic way. Pictures may look blurry and games won't run.", Steps = new[] { "Open Windows Update and click Check for updates.", "Then Advanced options, Optional updates, and tick anything with Display, AMD, NVIDIA or Intel in its name.", "Restart when it's done." }, Open = "ms-settings:windowsupdate", OpenLabel = "Windows Update" });
            else r.Add(F("graphics-ok", "screen", "good", "The screen is fine", string.IsNullOrEmpty(card) ? "Its driver is working." : card + " is working."));
            return r;
        }

        // ── things plugged in ──
        public static List<Found> Devices(IList<string> broken)
        {
            var r = new List<Found>();
            if (broken.Count > 0) r.Add(new Found { Id = "devices", Part = "devices", Level = "warn", Title = broken.Count == 1 ? broken[0] + " isn't working" : broken.Count + " devices aren't working", Why = (broken.Count > 1 ? Words.List(broken.Count > 4 ? new List<string>(broken).GetRange(0, 4) : broken) + ". " : "") + "Windows can see it but has no working driver for it.", Steps = new[] { "Unplug it, wait a few seconds, and plug it into a different socket.", "Then look in Windows Update, Advanced options, Optional updates, for a driver." }, Open = "ms-settings:windowsupdate-optionalupdates", OpenLabel = "Look for a driver" });
            else r.Add(F("devices-ok", "devices", "good", "Everything plugged in works", "No device is reporting a problem."));
            return r;
        }

        // ── safety ──
        public static List<Found> Security(bool? antivirus, string name, bool fresh, bool firewall, bool asks)
        {
            var r = new List<Found>();
            if (antivirus == false) r.Add(new Found { Id = "antivirus", Part = "security", Level = "bad", Title = "Nothing is guarding against viruses", Why = "Virus protection is switched off.", Steps = new[] { "Open Windows Security.", "Click Virus & threat protection, then Turn on." }, Open = "windowsdefender:", OpenLabel = "Open Windows Security" });
            else if (antivirus == true && !fresh) r.Add(new Found { Id = "antivirus-old", Part = "security", Level = "warn", Title = "The virus list is out of date", Why = name + " is on, but doesn't know about the newest viruses.", Fix = "defender.update", Label = "Get the newest list" });
            if (!firewall) r.Add(new Found { Id = "firewall", Part = "security", Level = "bad", Title = "The firewall is off", Why = "It keeps strangers on the network out of your PC.", Fix = "firewall.on", Label = "Turn it on" });
            if (!asks) r.Add(new Found { Id = "uac", Part = "security", Level = "warn", Title = "Apps can change Windows without asking", Why = "The Yes or No question Windows asks before big changes has been switched off.", Steps = new[] { "Press Start and type: change user account control settings", "Drag the slider up one step from the bottom, or higher, and click OK.", "Restart." } });
            if (r.Count == 0) r.Add(F("security-ok", "security", "good", "Your PC is protected", (string.IsNullOrEmpty(name) ? "The firewall is on." : name + " and the firewall are on.")));
            return r;
        }

        // ── updates ──
        public static List<Found> Updates(bool restart, bool off, bool paused, double daysSince, int build)
        {
            var r = new List<Found>();
            if (restart) r.Add(new Found { Id = "update-restart", Part = "updates", Level = "warn", Title = "An update is waiting for a restart", Why = "It can't finish until your PC restarts. Until then things can act a bit strange.", Fix = "restart", Label = "Restart now" });
            if (off) r.Add(new Found { Id = "update-off", Part = "updates", Level = "bad", Title = "Updates are switched off", Why = "Without them, holes that viruses use stay open.", Fix = "update.reset", Label = "Get updates working" });
            else if (paused) r.Add(new Found { Id = "update-paused", Part = "updates", Level = "warn", Title = "Updates are paused", Why = "Someone pressed Pause. They start again by themselves later.", Open = "ms-settings:windowsupdate", OpenLabel = "Resume them" });
            else if (daysSince > 60) r.Add(new Found { Id = "update-old", Part = "updates", Level = "warn", Title = "No updates for " + Math.Floor(daysSince) + " days", Why = "They normally arrive every month, so something may be stuck.", Open = "ms-settings:windowsupdate", OpenLabel = "Check for updates" });
            if (build > 0 && build < 22000) r.Add(F("windows-10", "updates", "info", "This is Windows 10", "Microsoft stopped its free updates in October 2025. Settings, Windows Update tells you if this PC can move to Windows 11."));
            if (r.Count == 0) r.Add(F("updates-ok", "updates", "good", "Windows is up to date", daysSince >= 0 ? (daysSince < 1 ? "Last updated today." : "Last updated " + Words.Count((int)Math.Floor(daysSince), "day") + " ago.") : "Nothing is waiting."));
            return r;
        }

        // ── apps: crashes, blue screens, what starts by itself ──
        public static List<Found> Apps(int starting, string crasher, int crashes, int blue)
        {
            var r = new List<Found>();
            if (blue > 0) r.Add(new Found { Id = "bluescreen", Part = "apps", Level = blue > 1 ? "bad" : "warn", Title = "Windows crashed " + (blue == 1 ? "once" : blue + " times") + " in the last two weeks", Why = "That's the blue screen. " + (blue > 1 ? "More than one means something is really wrong." : "Once can be bad luck. Again would be a pattern."), Fix = blue > 1 ? "sfc" : null, Label = blue > 1 ? "Repair Windows" : null });
            if (crashes >= 3) r.Add(new Found { Id = "crasher", Part = "apps", Level = "warn", Title = crasher + " keeps crashing", Why = "It has crashed " + crashes + " times this week.", Steps = new[] { "Look for an update inside the app, or in the Microsoft Store.", "Still crashing? In Installed apps, click the three dots next to it, then Advanced options or Modify, and Repair.", "Last try: uninstall it, restart, and install it again." }, Open = "ms-settings:appsfeatures", OpenLabel = "Installed apps" });
            if (starting >= 10) r.Add(new Found { Id = "startup", Part = "apps", Level = starting >= 16 ? "bad" : "warn", Title = starting + " apps start by themselves", Why = "Each one makes your PC slower to start and stays running all day. Most don't need to.", Tool = "startup", ToolLabel = "Choose which" });
            if (r.Count == 0) r.Add(F("apps-ok", "apps", "good", "Apps are behaving", "No crashes to speak of, and " + (starting == 0 ? "nothing starts" : Words.Count(starting, "app starts", "apps start")) + " by itself."));
            return r;
        }

        // ── the clock ──
        public static List<Found> Clock(double? off)
        {
            var r = new List<Found>();
            if (off == null) r.Add(F("clock-ok", "clock", "good", "The clock is running", "DiceBoot couldn't check it against the internet."));
            else if (Math.Abs(off.Value) > 90) r.Add(new Found { Id = "clock", Part = "clock", Level = Math.Abs(off.Value) > 600 ? "bad" : "warn", Title = "The clock is " + Words.Ago(TimeSpan.FromSeconds(Math.Abs(off.Value))) + (off.Value > 0 ? " fast" : " slow"), Why = "Websites refuse to open when it's far off, and say your connection isn't private.", Fix = "time.sync", Label = "Set it right" });
            else r.Add(F("clock-ok", "clock", "good", "The clock is right", "Checked against the internet."));
            return r;
        }

        // ── all together ──
        public static int Score(IEnumerable<Found> all) { int s = 100; foreach (var f in all) s -= f.Level == "bad" ? 18 : f.Level == "warn" ? 6 : 0; return Math.Max(5, s); }
        public static int Rank(string level) { return level == "bad" ? 0 : level == "warn" ? 1 : level == "info" ? 2 : 3; }
    }
}
