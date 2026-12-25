// DiceBoot: Project CLI Access as a Windows app, that also helps you fix your PC.

using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("DiceBoot")]
[assembly: AssemblyProduct("DiceBoot")]
[assembly: AssemblyDescription("DiceBoot")]
[assembly: AssemblyCopyright("MIT licence")]

namespace DiceBoot
{
    static class Program
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr to, int msg, IntPtr a, IntPtr b);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        public static readonly int ShowYourself = RegisterWindowMessage("DiceBoot.show");

        [STAThread]
        static int Main(string[] args)
        {
            // the one job this program does as administrator: a single named fix, then it ends (see Admin.cs)
            if (args.Length == 3 && args[0] == "--as-admin") return Admin.Child(args[1], args[2]);

            bool first;
            using (var one = new Mutex(true, @"Local\DiceBoot.one", out first))
            {
                bool dev = Array.IndexOf(args, "--shot") >= 0;
                if (!first && !dev) { AllowSetForegroundWindow(-1); PostMessage((IntPtr)0xffff, ShowYourself, IntPtr.Zero, IntPtr.Zero); return 0; }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(args));
                GC.KeepAlive(one);
            }
            return 0;
        }
    }
}
