// Colorful RGB - RGB lighting control for Colorful iGame cards over NVAPI I2C.
// Protocol taken from iGameGCard.dll (iGC.Lite 2.0.0.4), see docs/PROTOCOL.md:
//   I2C addr 0x61, packet: AA EF <cmdLo> <cmdHi> <payload...> <sum16 lo> <sum16 hi>
//   0x0281 query ID -> AA EF 81 02 <idLo> <idHi> <sum>
//     0x5501: 1 zone, command 0x0312 payload 01 FF R G B
//     0x5502 / 0x6602: 50 / 80 LEDs, command 0x0401 payload 88 N (R G B)xN
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Colorful RGB")]
[assembly: AssemblyProduct("Colorful RGB")]
[assembly: AssemblyCompany("4tcons")]
[assembly: AssemblyCopyright("Copyright © 2026 4tcons")]
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

static class Nv
{
    [DllImport("kernel32")] static extern IntPtr LoadLibraryA(string n);
    [DllImport("kernel32")] static extern IntPtr GetProcAddress(IntPtr h, string n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr QI(uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnInit();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnEnum([Out] IntPtr[] h, out int n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnPci(IntPtr h, out uint dev, out uint sub, out uint rev, out uint ext);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int FnI2C(IntPtr h, IntPtr info, ref uint unk);

    static QI qi; static FnEnum enumGpus; static FnPci pci; static FnI2C i2cWrite, i2cRead;

    static T Fn<T>(uint id) where T : class
    {
        IntPtr p = qi(id);
        if (p == IntPtr.Zero) throw new Exception("The NVIDIA driver is missing NVAPI function 0x" + id.ToString("X8"));
        return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
    }

    public static void Load()
    {
        if (qi != null) return;
        IntPtr lib = LoadLibraryA("nvapi64.dll");
        if (lib == IntPtr.Zero) throw new Exception("NVIDIA driver not found (nvapi64.dll).");
        qi = (QI)Marshal.GetDelegateForFunctionPointer(GetProcAddress(lib, "nvapi_QueryInterface"), typeof(QI));
        if (Fn<FnInit>(0x0150E828)() != 0) throw new Exception("Failed to initialize NVAPI.");
        enumGpus = Fn<FnEnum>(0xE5AC921F);
        pci = Fn<FnPci>(0x2DDFB66E);
        i2cWrite = Fn<FnI2C>(0x283AC65A);
        i2cRead = Fn<FnI2C>(0x4D7B0709);
    }

    // First GPU whose subsystem vendor is Colorful (0x7377).
    public static IntPtr FindColorfulGpu()
    {
        var h = new IntPtr[64]; int n; uint dev, sub, rev, ext;
        if (enumGpus(h, out n) == 0)
            for (int i = 0; i < n; i++)
                if (pci(h[i], out dev, out sub, out rev, out ext) == 0 && (sub & 0xFFFF) == 0x7377) return h[i];
        return IntPtr.Zero;
    }

    // Fills NV_I2C_INFO_V3 (x64, 0x40 bytes) the same way iGameAPI.NVAPI.dll does; speed is an NV_I2C_SPEED value.
    public static bool I2C(IntPtr gpu, bool write, byte[] data, int speed)
    {
        IntPtr info = Marshal.AllocHGlobal(0x40), reg = Marshal.AllocHGlobal(8), buf = Marshal.AllocHGlobal(data.Length);
        try
        {
            Marshal.Copy(new byte[0x40], 0, info, 0x40);
            Marshal.WriteInt64(reg, 0);
            Marshal.Copy(data, 0, buf, data.Length);
            Marshal.WriteInt32(info, 0x00, 0x30040);        // version 3
            Marshal.WriteByte(info, 0x09, 0x61 << 1);        // 8-bit I2C address
            Marshal.WriteIntPtr(info, 0x10, reg);
            Marshal.WriteInt32(info, 0x18, write ? 0 : 1);   // regAddrSize
            Marshal.WriteIntPtr(info, 0x20, buf);
            Marshal.WriteInt32(info, 0x28, data.Length);
            Marshal.WriteInt32(info, 0x2C, 0xFFFF);
            Marshal.WriteInt32(info, 0x30, speed);
            Marshal.WriteByte(info, 0x34, 1);                // portId
            Marshal.WriteInt32(info, 0x38, 1);               // bIsPortIdSet
            uint unk = 0;
            bool ok = (write ? i2cWrite(gpu, info, ref unk) : i2cRead(gpu, info, ref unk)) == 0;
            if (!write) Marshal.Copy(buf, data, 0, data.Length);
            return ok;
        }
        finally { Marshal.FreeHGlobal(info); Marshal.FreeHGlobal(reg); Marshal.FreeHGlobal(buf); }
    }
}

class Card
{
    IntPtr gpu; public int Id, Leds;

    static byte[] Packet(int cmd, params byte[] payload)
    {
        var p = new byte[payload.Length + 6];
        p[0] = 0xAA; p[1] = 0xEF; p[2] = (byte)cmd; p[3] = (byte)(cmd >> 8);
        payload.CopyTo(p, 4);
        int sum = 0;
        for (int i = 0; i < p.Length - 2; i++) sum += p[i];
        p[p.Length - 2] = (byte)sum; p[p.Length - 1] = (byte)(sum >> 8);
        return p;
    }

    public static Card Find()
    {
        Nv.Load();
        IntPtr gpu = Nv.FindColorfulGpu();
        if (gpu == IntPtr.Zero) return null;
        for (int t = 0; t < 5; t++, Thread.Sleep(25))
        {
            var r = new byte[0x40];
            if (!Nv.I2C(gpu, true, Packet(0x0281), 5)) continue;
            Thread.Sleep(50);
            if (!Nv.I2C(gpu, false, r, 3) || r[0] != 0xAA || r[1] != 0xEF || r[2] != 0x81 || r[3] != 0x02) continue;
            int id = r[4] | r[5] << 8;
            int leds = id == 0x5501 ? 1 : id == 0x5502 ? 50 : id == 0x6602 ? 80 : 0;
            return new Card { gpu = gpu, Id = id, Leds = leds }; // Leds = 0: the card answered but its ID is not supported yet
        }
        return null;
    }

    public void SetColor(Color c)
    {
        if (Leds == 0) return;
        if (Leds == 1) { Nv.I2C(gpu, true, Packet(0x0312, 1, 0xFF, c.R, c.G, c.B), 6); return; }
        var pl = new byte[2 + Leds * 3];
        pl[0] = 0x88; pl[1] = (byte)Leds;
        for (int i = 2; i < pl.Length; i += 3) { pl[i] = c.R; pl[i + 1] = c.G; pl[i + 2] = c.B; }
        Nv.I2C(gpu, true, Packet(0x0401, pl), 6);
    }
}

class Settings
{
    public Color Color = Color.White; public int Brightness = 100; public bool Off;
    static string FilePath { get { return Path.Combine(App.ConfigDir, "config.ini"); } }

    public static Settings Load()
    {
        var s = new Settings();
        try
        {
            foreach (var line in File.ReadAllLines(FilePath))
            {
                var kv = line.Split('=');
                if (kv[0] == "color") s.Color = Color.FromArgb(255, Color.FromArgb(Convert.ToInt32(kv[1], 16)));
                if (kv[0] == "brightness") s.Brightness = Math.Max(0, Math.Min(100, int.Parse(kv[1])));
                if (kv[0] == "off") s.Off = kv[1] == "1";
            }
        }
        catch { }
        return s;
    }

    public void Save()
    {
        Directory.CreateDirectory(App.ConfigDir);
        File.WriteAllText(FilePath, string.Format("color={0:X6}\r\nbrightness={1}\r\noff={2}\r\n", Color.ToArgb() & 0xFFFFFF, Brightness, Off ? 1 : 0));
    }

    public Color Output
    {
        get { double k = Off ? 0 : Brightness / 100.0; return Color.FromArgb((int)(Color.R * k), (int)(Color.G * k), (int)(Color.B * k)); }
    }
}

// Background service (LocalSystem): applies the color at boot (before login), after sleep and at login.
class Svc : ServiceBase
{
    static readonly object gate = new object();

    public Svc() { ServiceName = App.Service; CanHandlePowerEvent = true; CanHandleSessionChangeEvent = true; }

    protected override void OnStart(string[] args) { Later(0); }
    protected override bool OnPowerEvent(PowerBroadcastStatus s) { if (s == PowerBroadcastStatus.ResumeAutomatic) Later(3000); return true; }
    protected override void OnSessionChange(SessionChangeDescription d) { if (d.Reason == SessionChangeReason.SessionLogon) Later(2000); }

    static void Later(int delay) { new Thread(() => { Thread.Sleep(delay); Apply(); }) { IsBackground = true }.Start(); }

    // The NVIDIA driver may not be ready at boot, so retry for up to ~2 minutes.
    static void Apply()
    {
        lock (gate)
            for (int i = 0; i < 60; i++, Thread.Sleep(2000))
                try
                {
                    var c = Card.Find();
                    if (c == null) continue;
                    if (c.Leds == 0) { Log(string.Format("Card ID {0:X4} is not supported yet", c.Id)); return; }
                    var s = Settings.Load();
                    c.SetColor(s.Output);
                    Log(string.Format("Applied color #{0:X6} {1}% (attempt {2})", s.Color.ToArgb() & 0xFFFFFF, s.Off ? 0 : s.Brightness, i + 1));
                    return;
                }
                catch (Exception ex) { if (i == 0) Log("Error: " + ex.Message); }
        Log("No card found after 60 attempts");
    }

    static void Log(string msg)
    {
        try
        {
            var f = Path.Combine(App.ConfigDir, "service.log");
            if (File.Exists(f) && new FileInfo(f).Length > 64 * 1024) File.Delete(f);
            File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg + "\r\n");
        }
        catch { }
    }
}

class MainForm : Form
{
    static readonly Color[] Presets = {
        Color.White, Color.FromArgb(255, 0, 0), Color.FromArgb(255, 90, 0), Color.FromArgb(255, 200, 0),
        Color.FromArgb(0, 255, 0), Color.FromArgb(0, 200, 255), Color.FromArgb(0, 0, 255), Color.FromArgb(170, 0, 255) };

    Card card; Settings cfg = Settings.Load();
    Button[] swatches = new Button[Presets.Length];
    Panel preview = new Panel { Location = new Point(20, 150), Size = new Size(32, 32), BorderStyle = BorderStyle.FixedSingle };
    Label hex = new Label { Location = new Point(60, 157), AutoSize = true, Font = new Font("Consolas", 11f) };
    Label status = new Label { Location = new Point(21, 46), AutoSize = true, ForeColor = Color.Gray };
    Label pct = new Label { Location = new Point(280, 224), AutoSize = true };
    TrackBar bright = new TrackBar { Location = new Point(14, 218), Size = new Size(262, 45), Maximum = 100, TickFrequency = 10, BackColor = App.Bg };
    CheckBox off = new CheckBox { Text = "Lights off", Location = new Point(20, 268), AutoSize = true };
    Label svc = new Label { Location = new Point(120, 270), Size = new Size(200, 20), TextAlign = ContentAlignment.TopRight, ForeColor = Color.Gray };

    static Label Caption(string t, int y) { return new Label { Text = t, Location = new Point(20, y), AutoSize = true, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8f, FontStyle.Bold) }; }

    public MainForm()
    {
        App.Style(this, 340, 305);
        Controls.Add(new Label { Text = App.Name, Location = new Point(18, 14), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 14f, FontStyle.Bold) });
        Controls.AddRange(new Control[] { status, Caption("COLOR", 80), preview, hex, Caption("BRIGHTNESS", 200), bright, pct, off, svc });

        for (int i = 0; i < Presets.Length; i++)
        {
            var c = Presets[i];
            var b = swatches[i] = App.FlatButton("", c);
            b.Bounds = new Rectangle(20 + i * 38, 102, 32, 32);
            b.FlatAppearance.BorderColor = App.Accent;
            b.Click += (s, e) => { cfg.Color = c; Changed(); };
            Controls.Add(b);
        }
        var more = App.FlatButton("More colors…", App.Panel);
        more.Bounds = new Rectangle(214, 150, 104, 32);
        more.Click += (s, e) =>
        {
            using (var d = new ColorDialog { Color = cfg.Color, FullOpen = true })
                if (d.ShowDialog(this) == DialogResult.OK) { cfg.Color = d.Color; Changed(); }
        };
        Controls.Add(more);

        bright.Value = cfg.Brightness; off.Checked = cfg.Off;
        bright.ValueChanged += (s, e) => { cfg.Brightness = bright.Value; Changed(); };
        off.CheckedChanged += (s, e) => { cfg.Off = off.Checked; Changed(); };

        using (var s = App.FindService())
            svc.Text = s != null && s.Status == ServiceControllerStatus.Running ? "● Background service running" : "○ Background service stopped";
        try
        {
            card = Card.Find();
            status.Text = card == null ? "No Colorful card found"
                : card.Leds == 0 ? string.Format("Card ID {0:X4} is not supported yet", card.Id)
                : string.Format("Card connected · ID {0:X4} · {1} LED(s)", card.Id, card.Leds);
        }
        catch (Exception ex) { status.Text = ex.Message; }
        UpdateUi();
    }

    void Changed()
    {
        try { cfg.Save(); } catch (Exception ex) { status.Text = "Could not save settings: " + ex.Message; }
        if (card != null) card.SetColor(cfg.Output);
        UpdateUi();
    }

    void UpdateUi()
    {
        preview.BackColor = cfg.Color;
        hex.Text = "#" + (cfg.Color.ToArgb() & 0xFFFFFF).ToString("X6");
        pct.Text = cfg.Brightness + "%";
        for (int i = 0; i < Presets.Length; i++) swatches[i].FlatAppearance.BorderSize = Presets[i].ToArgb() == cfg.Color.ToArgb() ? 3 : 0;
    }

    public void ShowWindow() { WindowState = FormWindowState.Normal; Activate(); }
}

static class Program
{
    static void Uninstall()
    {
        if (!App.IsAdmin) // removing the service needs admin rights, so ask for UAC
        {
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--uninstall") { Verb = "runas" }); } catch { }
            return;
        }
        if (MessageBox.Show("Uninstall " + App.Name + "?", App.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { App.StopService(); } catch { }
        App.Sc("delete " + App.Service);
        int me = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName("ColorfulRGB"))
            if (p.Id != me) try { p.Kill(); p.WaitForExit(3000); } catch { }
        Registry.LocalMachine.DeleteSubKeyTree(App.UninstallKey, false);
        File.Delete(App.StartMenuLnk);
        File.Delete(App.DesktopLnk);
        try { Directory.Delete(App.ConfigDir, true); } catch { }
        // Delete the install folder once this process has exited.
        if (string.Equals(Application.StartupPath, App.InstallDir, StringComparison.OrdinalIgnoreCase))
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + App.InstallDir + "\"")
                { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        MessageBox.Show(App.Name + " has been uninstalled.", App.Name);
    }

    [STAThread]
    static void Main(string[] args)
    {
        string arg = args.Length > 0 ? args[0] : "";
        if (arg == "--service") { ServiceBase.Run(new Svc()); return; }
        Application.EnableVisualStyles();
        if (arg == "--uninstall") { Uninstall(); return; }
        // Single window: launching again brings the open window to the front.
        bool first;
        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "ColorfulRGB_show", out first))
        {
            if (!first) { show.Set(); return; }
            var form = new MainForm();
            ThreadPool.RegisterWaitForSingleObject(show, (s, t) => form.BeginInvoke(new Action(form.ShowWindow)), null, -1, false);
            Application.Run(form);
        }
    }
}
