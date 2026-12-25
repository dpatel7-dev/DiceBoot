// The internet, link by link: is there a network, does the router answer, does the internet, do names work, do websites?
// The website test is Windows' own one (www.msftconnecttest.com), which says exactly "Microsoft Connect Test".

using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace DiceBoot
{
    public static class Net
    {
        const string Test = "http://www.msftconnecttest.com/connecttest.txt";
        const string ProxyKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
        [DllImport("wininet.dll")] static extern bool InternetSetOption(IntPtr h, int option, IntPtr buf, int len);

        public static NetFacts Look()
        {
            var n = new NetFacts(); IPAddress router = null; bool wifiUp = false;
            foreach (var a in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!Real(a)) continue;
                bool wifi = a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211; if (wifi) n.HasWifi = true;
                if (a.OperationalStatus != OperationalStatus.Up) continue;
                foreach (var g in a.GetIPProperties().GatewayAddresses) if (!g.Address.Equals(IPAddress.Any) && !g.Address.Equals(IPAddress.IPv6Any)) { n.Plugged = true; if (router == null) { router = g.Address; wifiUp = wifi; } }
            }
            n.Proxy = ProxyOn;
            var web = Task.Run(() => Fetch(false)); var names = Task.Run(() => { try { return Dns.GetHostAddresses("www.microsoft.com").Length > 0; } catch { return false; } });
            var ping = Task.Run(() => PingMs("1.1.1.1")); var near = Task.Run(() => router != null && PingMs(router.ToString()) >= 0);
            var answer = web.Wait(9000) ? web.Result : null; n.Web = answer == "Microsoft Connect Test"; n.SignIn = answer != null && !n.Web && answer != "error";
            n.Names = names.Wait(4000) && names.Result; if (ping.Wait(4000)) n.Ms = ping.Result; n.Ping = n.Ms >= 0; n.Router = near.Wait(4000) && near.Result;
            if (!n.Web && !n.SignIn && n.Proxy) n.WebDirect = Fetch(true) == "Microsoft Connect Test";
            if (wifiUp) n.Signal = Signal();
            return n;
        }

        /// <summary>A card that's really there: not a virtual one, a tunnel or the PC talking to itself.</summary>
        static bool Real(NetworkInterface a)
        {
            if (a.NetworkInterfaceType == NetworkInterfaceType.Loopback || a.NetworkInterfaceType == NetworkInterfaceType.Tunnel) return false;
            return !Regex.IsMatch(a.Description, "virtual|hyper-v|vmware|virtualbox|bluetooth|tap-|wintun|wireguard|loopback", RegexOptions.IgnoreCase);
        }

        /// <summary>What the test page says; "error" when a server refused; null when nothing came back.</summary>
        static string Fetch(bool direct)
        {
            try
            {
                var q = (HttpWebRequest)WebRequest.Create(Test); q.Timeout = 6000; q.ReadWriteTimeout = 4000; q.AllowAutoRedirect = false; q.UserAgent = "DiceBoot"; q.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                if (direct) q.Proxy = null;
                using (var a = (HttpWebResponse)q.GetResponse())
                {
                    if ((int)a.StatusCode >= 300) return "elsewhere"; // sent to a sign-in page
                    using (var r = new StreamReader(a.GetResponseStream())) { var b = new char[200]; int k = r.Read(b, 0, b.Length); return new string(b, 0, Math.Max(0, k)).Trim(); }
                }
            }
            catch (WebException e) { return e.Response != null ? "error" : null; }
            catch { return null; }
        }

        static int PingMs(string to)
        {
            int best = -1;
            for (int i = 0; i < 2; i++) try { using (var p = new Ping()) { var a = p.Send(to, 1500); if (a.Status == IPStatus.Success && (best < 0 || a.RoundtripTime < best)) best = (int)a.RoundtripTime; } } catch { }
            return best;
        }

        static int Signal() { try { var m = Regex.Match(Shell.Run(Paths.Sys("netsh.exe"), "wlan show interfaces", 6).Out, @":\s*(\d{1,3})\s*%"); return m.Success ? int.Parse(m.Groups[1].Value) : -1; } catch { return -1; } }

        /// <summary>How many seconds this clock is ahead of the internet's (a website says the time with every page).</summary>
        public static double? ClockOff()
        {
            for (int i = 0; i < 2; i++)
                try
                {
                    var q = (HttpWebRequest)WebRequest.Create(Test); q.Method = "HEAD"; q.Timeout = 5000; q.AllowAutoRedirect = false; q.UserAgent = "DiceBoot"; var began = DateTime.UtcNow;
                    using (var a = (HttpWebResponse)q.GetResponse()) { DateTime said; if (DateTime.TryParse(a.Headers["Date"], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out said)) return (began - said).TotalSeconds; }
                }
                catch { }
            return null;
        }

        public static bool ProxyOn { get { using (var k = Registry.CurrentUser.OpenSubKey(ProxyKey)) return k != null && Convert.ToInt32(k.GetValue("ProxyEnable", 0)) == 1 && Convert.ToString(k.GetValue("ProxyServer", "")) != ""; } }
        /// <summary>Use the proxy or not. Its address stays written down, so it can come back.</summary>
        public static void SetProxy(bool on)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(ProxyKey, true)) k.SetValue("ProxyEnable", on ? 1 : 0, RegistryValueKind.DWord);
            InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0); InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0); // tell open programs
        }

        /// <summary>The names of the network cards that are switched on, for turning them off and on.</summary>
        public static string[] Cards() { var r = new System.Collections.Generic.List<string>(); foreach (var a in NetworkInterface.GetAllNetworkInterfaces()) if (Real(a) && (a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || a.NetworkInterfaceType == NetworkInterfaceType.Ethernet)) r.Add(a.Name); return r.ToArray(); }

        /// <summary>Get a small text file from the web, or null.</summary>
        public static string Text(string url, int ms)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var q = (HttpWebRequest)WebRequest.Create(url); q.Timeout = ms; q.ReadWriteTimeout = ms; q.UserAgent = "DiceBoot"; q.Headers["Cache-Control"] = "no-cache";
                using (var a = (HttpWebResponse)q.GetResponse()) using (var r = new StreamReader(a.GetResponseStream(), System.Text.Encoding.UTF8)) { var b = new char[262144]; int n = 0, k; while (n < b.Length && (k = r.Read(b, n, b.Length - n)) > 0) n += k; return new string(b, 0, n); }
            }
            catch { return null; }
        }
    }
}
