// The Last Caretaker VR - entry point.
// MIT License. UEVR is not included; it is downloaded from its official GitHub releases.
using System;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("The Last Caretaker VR Setup")]
[assembly: AssemblyDescription("VR installer and launcher for The Last Caretaker (UEVR)")]
[assembly: AssemblyProduct("The Last Caretaker VR")]
[assembly: AssemblyCompany("Vxlancity")]
[assembly: AssemblyCopyright("MIT License, 2026")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
[assembly: AssemblyInformationalVersion("1.2.0")]

namespace TLCVR
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string mode = "gui";
            string gameArg = null;
            string reportArg = null;
            string runtimeArg = null;

            foreach (string arg in args)
            {
                if (arg == "--install") { mode = "install"; }
                else if (arg == "--launch") { mode = "launch"; }
                else if (arg == "--uninstall") { mode = "uninstall"; }
                else if (arg == "--check") { mode = "check"; }
                else if (arg == "--dry-run") { mode = mode + ":dry"; }
                else if (arg == "--vr") { mode = "launch"; }
                else if (arg.StartsWith("--game=")) { gameArg = arg.Substring(7).Trim('"'); }
                else if (arg.StartsWith("--runtime=")) { runtimeArg = arg.Substring(10).Trim('"'); }
                else if (arg.StartsWith("--report=")) { reportArg = arg.Substring(9).Trim('"'); }
            }

            Core core = new Core();
            if (gameArg != null) { core.GameDir = gameArg; }
            if (runtimeArg != null) { core.RuntimeChoice = runtimeArg; }

            if (mode == "check") { return core.Check(reportArg); }
            if (mode == "install") { return core.InstallHeadless(); }
            if (mode == "uninstall") { return core.UninstallHeadless(); }
            if (mode == "launch" || mode == "launch:dry") { return core.LaunchHeadless(mode == "launch:dry"); }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(core));
            return 0;
        }
    }
}
