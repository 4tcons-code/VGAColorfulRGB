// Colorful RGB installer: embeds ColorfulRGB.exe, installs to Program Files and registers a Windows service (needs admin).
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Colorful RGB Setup")]
[assembly: AssemblyProduct("Colorful RGB")]
[assembly: AssemblyCompany("4tcons")]
[assembly: AssemblyCopyright("Copyright © 2026 4tcons")]
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

class SetupForm : Form
{
    CheckBox desktop = new CheckBox { Text = "Create a desktop shortcut", Checked = true, Location = new Point(20, 166), AutoSize = true };
    CheckBox launch = new CheckBox { Text = "Launch the app after installing", Checked = true, Location = new Point(20, 192), AutoSize = true };

    SetupForm()
    {
        App.Style(this, 420, 280);
        Text = App.Name + " Setup";
        var install = App.FlatButton("Install", App.Accent);
        install.Bounds = new Rectangle(204, 230, 100, 34);
        install.Click += (s, e) => Install();
        var cancel = App.FlatButton("Cancel", App.Panel);
        cancel.Bounds = new Rectangle(312, 230, 90, 34);
        cancel.Click += (s, e) => Close();
        AcceptButton = install;
        Controls.AddRange(new Control[] {
            new PictureBox { Image = new Icon(Icon, 48, 48).ToBitmap(), Bounds = new Rectangle(20, 18, 48, 48), SizeMode = PictureBoxSizeMode.Zoom },
            new Label { Text = App.Name, Location = new Point(78, 18), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 14f, FontStyle.Bold) },
            new Label { Text = "Version " + App.Version + " · by 4tcons", Location = new Point(80, 48), AutoSize = true, ForeColor = Color.Gray },
            new Label { Text = "Install folder", Location = new Point(20, 86), AutoSize = true, ForeColor = Color.Gray },
            new Label { Text = App.InstallDir, Location = new Point(20, 106), Size = new Size(380, 22), AutoEllipsis = true },
            new Label { Text = "A background service applies your color at every boot.", Location = new Point(20, 136), AutoSize = true, ForeColor = Color.Gray },
            desktop, launch, install, cancel });
    }

    // Removes version 1.0 (per-user install, autostart via the Run key) and moves its settings to ProgramData.
    static void RemoveLegacy()
    {
        string oldDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\ColorfulRGB");
        string oldCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ColorfulRGB");
        string newCfg = Path.Combine(App.ConfigDir, "config.ini");
        if (File.Exists(Path.Combine(oldCfg, "config.ini")) && !File.Exists(newCfg)) File.Copy(Path.Combine(oldCfg, "config.ini"), newCfg);
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
            if (k != null) k.DeleteValue("ColorfulRGB", false);
        Registry.CurrentUser.DeleteSubKeyTree(App.UninstallKey, false);
        File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), App.Name + ".lnk"));
        File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), App.Name + ".lnk"));
        try { Directory.Delete(oldDir, true); } catch { }
        try { Directory.Delete(oldCfg, true); } catch { }
    }

    void Install()
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            App.StopService();
            foreach (var p in Process.GetProcessesByName("ColorfulRGB"))
                try { p.Kill(); p.WaitForExit(3000); } catch { }

            // Shared settings folder: read by the service (SYSTEM), writable by the non-elevated app.
            var sec = new DirectorySecurity();
            sec.SetAccessRuleProtection(false, true);
            sec.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            Directory.CreateDirectory(App.ConfigDir).SetAccessControl(sec);
            RemoveLegacy();

            Directory.CreateDirectory(App.InstallDir);
            using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
            using (var dst = File.Create(App.InstalledExe)) src.CopyTo(dst);

            string bin = "\"\\\"" + App.InstalledExe + "\\\" --service\"";
            if (App.FindService() == null) App.Sc("create " + App.Service + " binPath= " + bin + " start= auto DisplayName= \"" + App.Name + "\"");
            else App.Sc("config " + App.Service + " binPath= " + bin + " start= auto");
            App.Sc("failure " + App.Service + " reset= 86400 actions= restart/5000");
            using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + App.Service, true))
                k.SetValue("Description", "Applies the RGB color of Colorful graphics cards at boot, after sleep and at login.");
            using (var s = App.FindService()) s.Start();

            App.Shortcut(App.StartMenuLnk, App.InstalledExe);
            if (desktop.Checked) App.Shortcut(App.DesktopLnk, App.InstalledExe); else File.Delete(App.DesktopLnk);

            // Register in Settings > Apps so it can be uninstalled like any other app.
            using (var k = Registry.LocalMachine.CreateSubKey(App.UninstallKey))
            {
                k.SetValue("DisplayName", App.Name);
                k.SetValue("DisplayVersion", App.Version);
                k.SetValue("Publisher", "4tcons");
                k.SetValue("DisplayIcon", App.InstalledExe);
                k.SetValue("InstallLocation", App.InstallDir);
                k.SetValue("UninstallString", "\"" + App.InstalledExe + "\" --uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(new FileInfo(App.InstalledExe).Length / 1024) + 1, RegistryValueKind.DWord);
            }

            if (launch.Checked) Process.Start(App.InstalledExe);
            MessageBox.Show(App.Name + " has been installed.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex) { MessageBox.Show("Installation failed: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { Cursor = Cursors.Default; }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new SetupForm());
    }
}
