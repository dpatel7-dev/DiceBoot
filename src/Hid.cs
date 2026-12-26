// Everything on USB and Bluetooth that calls itself an input device: finding it, reading its name, and passing short
// messages to the ones that can be managed (Logitech.cs, Via.cs). Looking never changes anything.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace DiceBoot
{
    /// <summary>One way in to a device. A mouse or keyboard usually has a few.</summary>
    public class HidPath { public string Path = "", Product = "", Maker = ""; public int Vid, Pid, Page, Usage, In, Out; }

    /// <summary>A line to a device: say something, hear something.</summary>
    public interface ILine : IDisposable { void Say(byte[] report); byte[] Hear(int ms); bool Short { get; } }

    public static class Hid
    {
        [StructLayout(LayoutKind.Sequential)] struct Attributes { public int Size; public ushort Vid, Pid, Version; }
        [StructLayout(LayoutKind.Sequential)] struct Caps { public ushort Usage, Page, In, Out, Feature; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest; }
        [StructLayout(LayoutKind.Sequential)] struct Face { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attributes a);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr d);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr d);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr d, out Caps c);
        [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] b, int n);
        [DllImport("hid.dll")] static extern bool HidD_GetManufacturerString(SafeFileHandle h, byte[] b, int n);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, string e, IntPtr w, int flags);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref Face f);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref Face f, IntPtr detail, int size, out int need, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string name, uint access, int share, IntPtr sec, int how, uint flags, IntPtr t);

        public static List<HidPath> All()
        {
            var r = new List<HidPath>(); Guid g; HidD_GetHidGuid(out g); var set = SetupDiGetClassDevs(ref g, null, IntPtr.Zero, 0x12); if (set == new IntPtr(-1)) return r;
            try
            {
                for (int i = 0; ; i++)
                {
                    var f = new Face(); f.Size = Marshal.SizeOf(typeof(Face)); if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref f)) break;
                    int need; SetupDiGetDeviceInterfaceDetail(set, ref f, IntPtr.Zero, 0, out need, IntPtr.Zero); if (need <= 0) continue;
                    var p = Marshal.AllocHGlobal(need); string path = null;
                    try { Marshal.WriteInt32(p, IntPtr.Size == 8 ? 8 : 6); int n; if (SetupDiGetDeviceInterfaceDetail(set, ref f, p, need, out n, IntPtr.Zero)) path = Marshal.PtrToStringUni(IntPtr.Add(p, 4)); } finally { Marshal.FreeHGlobal(p); }
                    if (path == null) continue; try { var h = Look(path); if (h != null) r.Add(h); } catch { }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            r.Sort((a, b) => string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase)); return r; // so each device's first way in comes first
        }

        static HidPath Look(string path)
        {
            using (var h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) // (asking for nothing: enough for its name, even when Windows is using it)
            {
                if (h.IsInvalid) return null; var a = new Attributes(); a.Size = Marshal.SizeOf(a); if (!HidD_GetAttributes(h, ref a)) return null;
                var r = new HidPath { Path = path, Vid = a.Vid, Pid = a.Pid }; IntPtr d; if (HidD_GetPreparsedData(h, out d)) { Caps c; if (HidP_GetCaps(d, out c) == 0x110000) { r.Page = c.Page; r.Usage = c.Usage; r.In = c.In; r.Out = c.Out; } HidD_FreePreparsedData(d); }
                var b = new byte[254]; if (HidD_GetProductString(h, b, b.Length)) r.Product = Text(b); b = new byte[254]; if (HidD_GetManufacturerString(h, b, b.Length)) r.Maker = Text(b); return r;
            }
        }
        /// <summary>A name as the device tells it: up to the first nothing, without oddities.</summary>
        public static string Text(byte[] b) { var s = System.Text.Encoding.Unicode.GetString(b); int z = s.IndexOf('\0'); if (z >= 0) s = s.Substring(0, z); s = Regex.Replace(s, @"[^\x20-\x7e\u00a0-\uffee]+", " "); return Regex.Replace(s, @"\s+", " ").Trim(); }

        /// <summary>Open one or two ways in as one line: whichever fits is spoken to, and both are listened to.</summary>
        public static ILine Open(HidPath main, HidPath small = null) { return new Line(main, small); }

        class Line : ILine
        {
            readonly FileStream[] to = new FileStream[2]; readonly HidPath[] who; readonly Task<int>[] hearing = new Task<int>[2]; readonly byte[][] got = new byte[2][];
            public Line(HidPath main, HidPath small) { who = new[] { main, small }; for (int i = 0; i < 2; i++) if (who[i] != null) { var h = CreateFile(who[i].Path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero); if (h.IsInvalid) { h.Dispose(); Dispose(); throw new Oh("Another app is using it right now, so DiceBoot can't talk to it."); } to[i] = new FileStream(h, FileAccess.ReadWrite, 1, true); } }
            public bool Short { get { return to[1] != null; } }
            public void Say(byte[] r)
            {
                int i = to[1] != null && r.Length <= who[1].Out ? 1 : 0; Listen(); var full = new byte[Math.Max(r.Length, who[i].Out)]; r.CopyTo(full, 0);
                try { if (!to[i].WriteAsync(full, 0, full.Length).Wait(1500)) throw new Oh("It didn't answer."); } catch (AggregateException) { throw new Oh("It stopped answering. Is it still plugged in?"); }
            }
            void Listen() { for (int i = 0; i < 2; i++) if (to[i] != null && hearing[i] == null) { got[i] = new byte[Math.Max(1, who[i].In)]; hearing[i] = to[i].ReadAsync(got[i], 0, got[i].Length); } }
            public byte[] Hear(int ms)
            {
                Listen(); var l = new List<Task>(); var at = new List<int>(); for (int i = 0; i < 2; i++) if (hearing[i] != null) { l.Add(hearing[i]); at.Add(i); }
                int k = Task.WaitAny(l.ToArray(), Math.Max(1, ms)); if (k < 0) return null; int w = at[k]; var t = hearing[w]; hearing[w] = null; if (t.IsFaulted || t.IsCanceled) throw new Oh("It stopped answering. Is it still plugged in?"); return got[w];
            }
            public void Dispose() { foreach (var t in to) if (t != null) try { t.Dispose(); } catch { } foreach (var t in hearing) if (t != null) t.ContinueWith(x => { var e = x.Exception; }); }
        }
    }
}
