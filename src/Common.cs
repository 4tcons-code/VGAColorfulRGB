// Shared by the app and the installer: paths, service, shortcuts, dark UI styling.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Windows.Forms;

static class App
{
    public const string Name = "Colorful RGB", Exe = "ColorfulRGB.exe", Version = "1.2.0", Service = "ColorfulRGB";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ColorfulRGB"; // HKLM

    static string Env(Environment.SpecialFolder f, string sub) { return Path.Combine(Environment.GetFolderPath(f), sub); }
    public static string InstallDir { get { return Env(Environment.SpecialFolder.ProgramFiles, "ColorfulRGB"); } }
    public static string InstalledExe { get { return Path.Combine(InstallDir, Exe); } }
    public static string ConfigDir { get { return Env(Environment.SpecialFolder.CommonApplicationData, "ColorfulRGB"); } } // read by both the service (SYSTEM) and the app
    public static string StartMenuLnk { get { return Env(Environment.SpecialFolder.CommonPrograms, Name + ".lnk"); } }
    public static string DesktopLnk { get { return Env(Environment.SpecialFolder.CommonDesktopDirectory, Name + ".lnk"); } }

    public static bool IsAdmin { get { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } }

    public static ServiceController FindService()
    {
        return ServiceController.GetServices().FirstOrDefault(s => s.ServiceName == Service);
    }

    public static void StopService()
    {
        using (var s = FindService())
            if (s != null && s.Status != ServiceControllerStatus.Stopped)
            {
                s.Stop();
                s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
            }
    }

    public static void Sc(string args)
    {
        var p = Process.Start(new ProcessStartInfo("sc.exe", args) { CreateNoWindow = true, UseShellExecute = false });
        p.WaitForExit();
    }

    public static void Shortcut(string lnk, string target)
    {
        dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic s = sh.CreateShortcut(lnk);
        s.TargetPath = target;
        s.WorkingDirectory = Path.GetDirectoryName(target);
        s.IconLocation = target + ",0";
        s.Save();
    }

    // Dark theme, black/red to match the logo.
    public static readonly Color Bg = Color.FromArgb(20, 20, 20), Panel = Color.FromArgb(36, 36, 36), Accent = Color.FromArgb(220, 30, 40);

    public static void Style(Form f, int w, int h)
    {
        f.AutoScaleMode = AutoScaleMode.Dpi; f.AutoScaleDimensions = new SizeF(96, 96);
        f.Text = Name; f.ClientSize = new Size(w, h);
        f.FormBorderStyle = FormBorderStyle.FixedSingle; f.MaximizeBox = false; f.StartPosition = FormStartPosition.CenterScreen;
        f.BackColor = Bg; f.ForeColor = Color.Gainsboro; f.Font = new Font("Segoe UI", 9.5f);
        f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        f.HandleCreated += (s, e) => { int on = 1; DwmSetWindowAttribute(f.Handle, 20, ref on, 4); }; // dark title bar
    }

    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

    public static Button FlatButton(string text, Color back)
    {
        var b = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = Color.White, Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }
}
