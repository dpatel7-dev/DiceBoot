// Fixes that need an administrator. DiceBoot itself never runs as one. For a fix that needs it, DiceBoot starts a
// second copy of itself, Windows asks you Yes or No, and that copy does ONE fix from the list in Fixes.cs and ends.
//
// All it's told is the fix's id, which it looks up in its own list: there's no way to hand it a command.
// It reports back over a pipe with a random name; only this user can open the other end, and it only carries words out.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace DiceBoot
{
    public static class Admin
    {
        public static bool IsOne { get { using (var me = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator); } }

        /// <summary>Run this fix in an administrator copy, passing on what it says.</summary>
        public static Done Run(Fix f, Say say, bool ask = true)
        {
            var name = "DiceBoot-" + Guid.NewGuid().ToString("N"); var who = new PipeSecurity();
            // the copy may run under another account's administrator password, so administrators may write to it too
            who.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            who.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            using (var pipe = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 4096, 4096, who))
            {
                say(ask ? "Windows is asking: press Yes" : "Starting", -1); Process p;
                try { p = Process.Start(new ProcessStartInfo(typeof(Admin).Assembly.Location, "--as-admin " + f.Id + " " + name) { UseShellExecute = ask, Verb = ask ? "runas" : "", CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden }); }
                catch (Win32Exception e) { if (e.NativeErrorCode == 1223) return new Done(false, "You pressed No, so nothing was changed."); return new Done(false, "Windows wouldn't start it: " + e.Message); }
                using (p)
                {
                    var here = Task.Factory.FromAsync(pipe.BeginWaitForConnection, pipe.EndWaitForConnection, null);
                    while (!here.Wait(250)) if (p.HasExited) return new Done(false, "The fix stopped before it started. Try once more.");
                    Done done = null;
                    using (var r = new StreamReader(pipe, Encoding.UTF8))
                        for (var line = r.ReadLine(); line != null; line = r.ReadLine())
                        {
                            Map m; try { m = Json.Read(line); } catch { continue; }
                            if (m.ContainsKey("ok")) done = new Done(m.Yes("ok"), m.Str("said"), m.Yes("restart")); else say(m.Str("text"), (int)m.Num("percent", -1));
                        }
                    return done ?? new Done(false, "The fix stopped halfway. Restart your PC, then try again.");
                }
            }
        }

        /// <summary>The administrator copy: one fix, then the end.</summary>
        public static int Child(string id, string pipe)
        {
            var f = Fixes.Get(id);
            if (f == null || !f.Admin || !Regex.IsMatch(pipe, "^DiceBoot-[0-9a-f]{32}$")) return 2;
            try
            {
                using (var c = new NamedPipeClientStream(".", pipe, PipeDirection.Out, PipeOptions.None, TokenImpersonationLevel.Anonymous))
                {
                    c.Connect(8000);
                    using (var w = new StreamWriter(c, new UTF8Encoding(false)) { AutoFlush = true })
                    {
                        var gate = new object(); Action<Map> tell = m => { lock (gate) try { w.WriteLine(Json.Write(m)); } catch { /* the window was closed: finish the job anyway */ } };
                        Done d;
                        if (!IsOne) d = new Done(false, "This fix needs an administrator.");
                        else try { d = f.Run((t, n) => tell(new Map { { "text", t }, { "percent", n } })); } catch (Exception e) { d = new Done(false, e is Oh ? e.Message : "Something went wrong: " + e.Message); }
                        tell(d.ToMap());
                    }
                }
                return 0;
            }
            catch { return 1; }
        }
    }
}
