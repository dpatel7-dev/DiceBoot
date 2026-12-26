// The window: a normal Windows window with DiceBoot's page in it (Microsoft's WebView2, which every Windows 11 has).
// The page can only ask for things by name, and only the names in Bridge.cs exist.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace DiceBoot
{
    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, int mods, int vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);

        const string Here = "https://diceboot.example/";
        readonly WebView2 view = new WebView2();
        readonly string[] args; readonly Bridge bridge; bool keysOn;

        public MainForm(string[] args)
        {
            this.args = args; Text = "DiceBoot"; AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(760, 600);
            var room = Screen.PrimaryScreen.WorkingArea; float k = DeviceDpi / 96f;
            Size = new Size(Math.Min((int)(1320 * k), (int)(room.Width * 0.94)), Math.Min((int)(860 * k), (int)(room.Height * 0.94)));
            view.Dock = DockStyle.Fill; Controls.Add(view);
            bridge = new Bridge(this, Post); Paint_();
            Load += async (s, e) => await Begin();
            FormClosed += (s, e) => { Windows_.UnpinAll(); Awake.Set(0); RateTest.Stop(); if (Bridge.UpdateOnClose && e.CloseReason != CloseReason.WindowsShutDown) try { Bridge.Update(false); } catch { } };
        }

        async Task Begin()
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Paths.Home, "page"), null);
                await view.EnsureCoreWebView2Async(env);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                if (MessageBox.Show(this, "DiceBoot needs Microsoft Edge WebView2 to show its window, and this PC doesn't have it yet. It's free, from Microsoft.\n\nOpen the download page?", "DiceBoot", MessageBoxButtons.YesNo) == DialogResult.Yes) Shell.Open("https://developer.microsoft.com/microsoft-edge/webview2/");
                Close(); return;
            }
            catch (Exception e) { MessageBox.Show(this, "DiceBoot couldn't open its window.\n\n" + e.Message, "DiceBoot"); Close(); return; }

            var c = view.CoreWebView2; var s = c.Settings;
            bool dev = Array.IndexOf(args, "--dev") >= 0;
            s.AreDevToolsEnabled = dev; s.AreDefaultContextMenusEnabled = dev; s.AreBrowserAcceleratorKeysEnabled = dev;
            s.IsStatusBarEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false; s.IsSwipeNavigationEnabled = false;
            c.SetVirtualHostNameToFolderMapping("diceboot.example", Path.Combine(Paths.App, "web"), CoreWebView2HostResourceAccessKind.DenyCors);
            // the page never leaves home: a link opens in the usual browser instead
            c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith(Here, StringComparison.OrdinalIgnoreCase)) e.Cancel = true; };
            c.NewWindowRequested += (o, e) => { e.Handled = true; Uri u; if (Uri.TryCreate(e.Uri, UriKind.Absolute, out u) && u.Scheme == "https" && u.Host != "diceboot.example") Shell.Open(u.AbsoluteUri); };
            c.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; };
            c.WebMessageReceived += (o, e) => { if (e.Source.StartsWith(Here, StringComparison.OrdinalIgnoreCase)) bridge.Hear(e.TryGetWebMessageAsString()); };
            c.ProcessFailed += (o, e) => { if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) c.Reload(); };
            c.Navigate(Here + "index.html" + Query());
            HotKeys(!Settings.All().Yes("noKeys"));
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += LookChanged;
            if (Array.IndexOf(args, "--shot") < 0) System.Threading.ThreadPool.QueueUserWorkItem(x => { try { Gear.Again(); } catch { } });
            await Shot();
        }
        string Query() { int i = Array.IndexOf(args, "--page"); return i >= 0 && i + 1 < args.Length ? "?" + args[i + 1] : ""; }

        /// <summary>For README pictures: --shot file.png takes one of the page and quits.</summary>
        async Task Shot()
        {
            int i = Array.IndexOf(args, "--shot"); if (i < 0) return;
            int w = Array.IndexOf(args, "--wait"); await Task.Delay(w >= 0 ? int.Parse(args[w + 1]) * 1000 : 9000);
            using (var f = File.Create(args[i + 1])) await view.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f);
            Close();
        }

        /// <summary>Send something to the page (from any thread).</summary>
        void Post(Map m)
        {
            var j = Json.Write(m);
            try { BeginInvoke((Action)(() => { try { if (view.CoreWebView2 != null) view.CoreWebView2.PostWebMessageAsJson(j); } catch { } })); } catch { /* closing */ }
        }

        // ── the title bar takes the page's colour ──
        void LookChanged(object s, Microsoft.Win32.UserPreferenceChangedEventArgs e) { if (e.Category == Microsoft.Win32.UserPreferenceCategory.General) BeginInvoke((Action)(() => { Paint_(); Post(new Map { { "event", "look" }, { "look", Settings.Look }, { "dark", Settings.Dark } }); })); }
        public void Paint_()
        {
            bool d = Settings.Dark; var page = d ? Color.FromArgb(0x17, 0x1a, 0x28) : Color.FromArgb(0xdf, 0xe5, 0xf2);
            BackColor = page; view.DefaultBackgroundColor = page;
            int dark = d ? 1 : 0, bar = page.R | page.G << 8 | page.B << 16, ink = d ? 0xfbf0ee : 0x422823;
            DwmSetWindowAttribute(Handle, 20, ref dark, 4); DwmSetWindowAttribute(Handle, 35, ref bar, 4); DwmSetWindowAttribute(Handle, 36, ref ink, 4);
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= LookChanged; HotKeys(false); base.OnFormClosed(e); }

        // ── two shortcuts that work in every app while DiceBoot is open ──
        const int Pin = 1, Dropper = 2;
        public bool HotKeys(bool on)
        {
            if (keysOn) { UnregisterHotKey(Handle, Pin); UnregisterHotKey(Handle, Dropper); keysOn = false; }
            if (!on) return true;
            bool a = RegisterHotKey(Handle, Pin, 0x4003, 'P'), b = RegisterHotKey(Handle, Dropper, 0x4003, 'C'); // Ctrl + Alt, no repeats
            keysOn = a || b; return a && b;
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) // a hot key
            {
                if ((int)m.WParam == Pin) { try { var t = Windows_.TogglePinFront(); if (t != null) Post(new Map { { "event", "pinned" }, { "said", t } }); } catch { } }
                else if ((int)m.WParam == Dropper) { var c = Dropper_.Pick(); if (c != null) Post(new Map { { "event", "colour" }, { "colour", c } }); }
                return;
            }
            if (m.Msg == Program.ShowYourself) { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); BringToFront(); return; }
            base.WndProc(ref m);
        }
    }
}
