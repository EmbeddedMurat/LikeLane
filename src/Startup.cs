using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace LikeLane
{
    // The tiny watcher stays idle between launches. The actual worker is a separate process.
    static class Startup
    {
        static string Shortcut { get { return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup), "LikeLane.lnk"); } }
        static readonly string StopFile = Path.Combine(Session.Home,"paused");
        public static bool Enabled { get { return File.Exists(Shortcut) && !File.Exists(StopFile); } }

        public static void Enable()
        {
            if (File.Exists(StopFile)) File.Delete(StopFile);
            Type type = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(type);
            dynamic link = shell.CreateShortcut(Shortcut);
            link.TargetPath = Application.ExecutablePath;
            link.Arguments = "--watch";
            link.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
            link.Description = "LikeLane · Spotify launch monitor";
            link.Save();
            if (!File.Exists(Shortcut)) throw new IOException("Startup shortcut unavailable.");
            Start("--watch-ready");
        }

        public static void Disable()
        {
            File.WriteAllText(StopFile,"paused");
            if (File.Exists(Shortcut)) File.Delete(Shortcut);
        }

        static void Start(string args)
        {
            Process.Start(new ProcessStartInfo(Application.ExecutablePath,args) {
                UseShellExecute=false, CreateNoWindow=true
            });
        }

        public static void Watch(bool afterSetup)
        {
            bool active = afterSetup;
            int absent = 0;
            int session = Process.GetCurrentProcess().SessionId;
            while (!File.Exists(StopFile))
            {
                bool found = false;
                foreach (var p in Process.GetProcessesByName("Spotify"))
                {
                    using (p)
                    {
                        try { if (p.SessionId == session) found = true; }
                        catch (InvalidOperationException) {}
                    }
                }
                if (found)
                {
                    if (!active && File.Exists(Session.FileName)) Start("--sync");
                    active = true;
                    absent = 0;
                }
                else if (++absent >= 2) active = false;
                Thread.Sleep(2500);
            }
        }
    }
}
