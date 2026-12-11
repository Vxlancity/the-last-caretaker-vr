// The Last Caretaker VR - installer and launcher core.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace TLCVR
{
    internal sealed class Core
    {
        public event Action<string> Message;

        private readonly Dictionary<string, string> _settings =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private const string UevrPinnedUrl =
            "https://github.com/joeyhodge/UEVR/releases/download/121126protonwinepatches_pr46/uevr.zip";
        private const string UevrPinnedSha256 =
            "088735878f79a2e8d51806452c62c4b2a41f7d9de3c65e2934ebe5a947cb8b2f";
        private const long UevrPinnedSize = 11156861;

        private string _gameDir;
        private string _requestedGameDir;
        private string _exeName;
        private string _uevrDir;
        private bool _headless;

        public string GameDir
        {
            get { return _gameDir; }
            set
            {
                _requestedGameDir = value;
                _gameDir = NormalizeGameDir(value);
            }
        }

        public string UevrPath { get { return _uevrDir; } }

        public string RuntimeChoice
        {
            get
            {
                LoadSettings();
                string value = _settings.ContainsKey("Runtime") ? _settings["Runtime"] : "auto";
                return value;
            }
            set
            {
                LoadSettings();
                string normalized = value == "openvr" || value == "openxr" ? value : "auto";
                _settings["Runtime"] = normalized;
                SaveSettings();
            }
        }

        // ---------- paths ----------

        public static string LocalDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TLCVR");
            }
        }

        public static string SettingsFile { get { return Path.Combine(LocalDir, "settings.ini"); } }
        public static string LogFile { get { return Path.Combine(LocalDir, "install.log"); } }
        public static string UevrDefaultDir { get { return Path.Combine(LocalDir, "UEVR"); } }

        public static string ShortcutFile
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "The Last Caretaker VR.lnk");
            }
        }

        public static string ProfileDir(string exeName)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "UnrealVRMod", exeName);
        }

        // ---------- logging and settings ----------

        public void Log(string text)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + text;
            Action<string> handler = Message;
            if (handler != null) { handler(line); }
            if (_headless)
            {
                try
                {
                    Directory.CreateDirectory(LocalDir);
                    File.AppendAllText(LogFile, line + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
        }

        private void LoadSettings()
        {
            try
            {
                foreach (string line in File.ReadAllLines(SettingsFile))
                {
                    int index = line.IndexOf('=');
                    if (index > 0)
                    {
                        _settings[line.Substring(0, index).Trim()] = line.Substring(index + 1).Trim();
                    }
                }
            }
            catch { }

            if (_settings.ContainsKey("GameDir") && _gameDir == null && _requestedGameDir == null)
            {
                _gameDir = _settings["GameDir"];
            }
            if (_settings.ContainsKey("ExeName") && _exeName == null) { _exeName = _settings["ExeName"]; }
            if (_settings.ContainsKey("UevrDir") && _uevrDir == null) { _uevrDir = _settings["UevrDir"]; }
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(LocalDir);
                StringBuilder builder = new StringBuilder();
                if (_gameDir != null) { _settings["GameDir"] = _gameDir; }
                if (_exeName != null) { _settings["ExeName"] = _exeName; }
                if (_uevrDir != null) { _settings["UevrDir"] = _uevrDir; }
                foreach (KeyValuePair<string, string> pair in _settings)
                {
                    builder.AppendLine(pair.Key + "=" + pair.Value);
                }
                File.WriteAllText(SettingsFile, builder.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        // ---------- game detection ----------

        public List<string> FindExeNames(string win64Dir)
        {
            List<string> names = new List<string>();
            try
            {
                foreach (string file in Directory.GetFiles(win64Dir, "Voyage*-Win64-Shipping.exe"))
                {
                    names.Add(Path.GetFileNameWithoutExtension(file));
                }
            }
            catch { }
            return names;
        }

        public string NormalizeGameDir(string input)
        {
            if (string.IsNullOrEmpty(input)) { return null; }
            try
            {
                input = input.Trim().Trim('"');
                if (File.Exists(input)) { input = Path.GetDirectoryName(input); }
                if (!Directory.Exists(input)) { return null; }

                string[] candidates = new string[]
                {
                    input,
                    Path.Combine(input, @"Voyage\Binaries\Win64"),
                    Path.Combine(input, @"Voyage\Voyage\Binaries\Win64"),
                    Path.Combine(input, @"Binaries\Win64")
                };

                foreach (string candidate in candidates)
                {
                    if (FindExeNames(candidate).Count > 0) { return candidate; }
                }
            }
            catch { }
            return null;
        }

        public string AutoDetect()
        {
            List<string> roots = new List<string>();

            try
            {
                object steam = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (steam is string && ((string)steam).Length > 0)
                {
                    roots.Add(((string)steam).Replace("/", "\\"));
                }
            }
            catch { }

            foreach (string root in SteamRoots())
            {
                string found = NormalizeGameDir(Path.Combine(root, @"steamapps\common\Voyage"));
                if (found != null) { return found; }
            }

            string[] epic =
            {
                @"C:\Program Files\Epic Games\Voyage",
                @"C:\Program Files\Epic Games\TheLastCaretaker"
            };
            foreach (string folder in epic)
            {
                string found = NormalizeGameDir(folder);
                if (found != null) { return found; }
            }
            return null;
        }

        // ---------- VR runtime detection ----------

        public static string ReadOpenXrRuntimePath()
        {
            try
            {
                object value = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Khronos\OpenXR\1", "ActiveRuntime", null);
                if (value is string && ((string)value).Length > 0) { return (string)value; }
            }
            catch { }
            return null;
        }

        public static string OpenXrRuntimeName(string path)
        {
            if (string.IsNullOrEmpty(path)) { return "keine"; }
            string lower = path.ToLowerInvariant();
            if (lower.Contains("steamxr") || lower.Contains("steamvr")) { return "SteamVR"; }
            if (lower.Contains("oculus") || lower.Contains("meta")) { return "Meta Quest Link"; }
            if (lower.Contains("virtualdesktop")) { return "Virtual Desktop"; }
            if (lower.Contains("mixedreality") || lower.Contains("wmr")) { return "Windows Mixed Reality"; }
            return Path.GetFileName(Path.GetDirectoryName(path));
        }

        public static List<string> SteamRoots()
        {
            List<string> roots = new List<string>();
            try
            {
                object steam = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (steam is string && ((string)steam).Length > 0)
                {
                    roots.Add(((string)steam).Replace("/", "\\"));
                }
            }
            catch { }

            roots.Add(@"C:\Program Files (x86)\Steam");
            roots.Add(@"C:\Program Files\Steam");
            roots.Add(@"D:\SteamLibrary");
            roots.Add(@"E:\SteamLibrary");

            List<string> extra = new List<string>();
            foreach (string root in roots)
            {
                try
                {
                    string vdf = Path.Combine(root, @"steamapps\libraryfolders.vdf");
                    if (!File.Exists(vdf)) { continue; }
                    foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string path = match.Groups[1].Value.Replace("\\\\", "\\").Replace("/", "\\");
                        if (!extra.Contains(path)) { extra.Add(path); }
                    }
                }
                catch { }
            }

            foreach (string path in extra)
            {
                if (!roots.Contains(path)) { roots.Add(path); }
            }
            return roots;
        }

        public static string FindSteamVrDir()
        {
            foreach (string root in SteamRoots())
            {
                string[] candidates = new string[]
                {
                    Path.Combine(root, @"steamapps\common\SteamVR"),
                    Path.Combine(root, "SteamVR")
                };
                foreach (string dir in candidates)
                {
                    if (File.Exists(Path.Combine(dir, @"bin\win64\vrstartup.exe"))) { return dir; }
                }
            }
            return null;
        }

        public sealed class RuntimePlan
        {
            public string RuntimeFile;
            public string Name;
            public bool NeedsSteamVr;
        }

        public bool TryPlanRuntime(out RuntimePlan plan, out string error)
        {
            plan = null;
            error = null;
            try { plan = PlanRuntime(); return true; }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public RuntimePlan PlanRuntime()
        {
            string choice = RuntimeChoice;
            string openXr = ReadOpenXrRuntimePath();
            string openXrName = OpenXrRuntimeName(openXr);
            string steamVr = FindSteamVrDir();
            if (steamVr == null) { steamVr = null; }

            RuntimePlan plan = new RuntimePlan();
            if (choice == "openvr")
            {
                if (steamVr == null)
                {
                    throw new Exception("SteamVR ist nicht installiert. Installiere SteamVR oder waehle im Setup OpenXR.");
                }
                plan.RuntimeFile = "openvr_api.dll";
                plan.Name = "SteamVR (OpenVR)";
                plan.NeedsSteamVr = true;
                return plan;
            }
            if (choice == "openxr")
            {
                if (openXr == null)
                {
                    throw new Exception("Keine OpenXR-Runtime gefunden. Installiere SteamVR, Meta Quest Link oder Virtual Desktop.");
                }
                plan.RuntimeFile = "openxr_loader.dll";
                plan.Name = "OpenXR (" + openXrName + ")";
                plan.NeedsSteamVr = openXrName == "SteamVR";
                return plan;
            }

            if (!string.IsNullOrEmpty(openXr))
            {
                plan.RuntimeFile = "openxr_loader.dll";
                plan.Name = "OpenXR (" + openXrName + ")";
                plan.NeedsSteamVr = openXrName == "SteamVR";
                return plan;
            }
            if (steamVr != null)
            {
                plan.RuntimeFile = "openvr_api.dll";
                plan.Name = "SteamVR (OpenVR)";
                plan.NeedsSteamVr = true;
                return plan;
            }

            throw new Exception("Keine VR-Runtime gefunden. Installiere SteamVR oder Meta Quest Link. Dann im Setup die Runtime waehlen.");
        }

        private static bool WaitForAnyProcess(string[] names, int timeoutMs)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                foreach (string name in names)
                {
                    try
                    {
                        if (Process.GetProcessesByName(name).Length > 0) { return true; }
                    }
                    catch { }
                }
                Thread.Sleep(500);
            }
            return false;
        }

        public void StartSteamVr()
        {
            if (Process.GetProcessesByName("vrmonitor").Length > 0 ||
                Process.GetProcessesByName("vrserver").Length > 0)
            {
                Log("SteamVR laeuft bereits.");
                return;
            }

            string dir = FindSteamVrDir();
            if (dir != null)
            {
                string startup = Path.Combine(dir, @"bin\win64\vrstartup.exe");
                Log("Starte SteamVR: " + startup);
                StartProcess(startup, "", dir, false);
            }
            else
            {
                Log("Starte SteamVR ueber Steam...");
                StartProcess("steam://run/250820", "", null, false);
            }

            if (!WaitForAnyProcess(new string[] { "vrmonitor", "vrserver" }, 120000))
            {
                throw new Exception("SteamVR wurde nicht gestartet. Oeffne SteamVR einmal von Hand und pruefe die Installation.");
            }
            Log("SteamVR ist bereit.");
        }

        // ---------- embedded profile ----------

        private static byte[] Embedded(string name)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                if (resource.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                    resource.EndsWith("." + name, StringComparison.OrdinalIgnoreCase))
                {
                    using (Stream stream = assembly.GetManifestResourceStream(resource))
                    {
                        if (stream == null) { continue; }
                        using (MemoryStream memory = new MemoryStream())
                        {
                            stream.CopyTo(memory);
                            return memory.ToArray();
                        }
                    }
                }
            }
            throw new Exception("Profil-Datei fehlt im Programm: " + name);
        }

        // True when the installed config is a TLCVR config with only the runtime line changed.
        private static bool IsOurConfig(byte[] existing)
        {
            string current = Encoding.ASCII.GetString(existing);
            string template = Encoding.ASCII.GetString(Embedded("config.txt"));
            string pattern = "(?m)^Frontend_RequestedRuntime=.*$";
            string normalizedCurrent = Regex.Replace(current, pattern, "Frontend_RequestedRuntime=openxr_loader.dll");
            string normalizedTemplate = Regex.Replace(template, pattern, "Frontend_RequestedRuntime=openxr_loader.dll");
            return normalizedCurrent == normalizedTemplate;
        }

        private static bool SameBytes(byte[] left, byte[] right)
        {
            if (left.Length != right.Length) { return false; }
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] != right[i]) { return false; }
            }
            return true;
        }

        public bool IsProfileInstalled(string exeName)
        {
            string dir = ProfileDir(exeName);
            return File.Exists(Path.Combine(dir, "config.txt")) &&
                   File.Exists(Path.Combine(dir, "user_script.txt"));
        }

        public void InstallProfile(string exeName, string runtimeFile)
        {
            string dir = ProfileDir(exeName);
            Directory.CreateDirectory(dir);

            string configText = Encoding.ASCII.GetString(Embedded("config.txt"));
            configText = Regex.Replace(configText, "(?m)^Frontend_RequestedRuntime=.*$",
                "Frontend_RequestedRuntime=" + runtimeFile);
            byte[] config = Encoding.ASCII.GetBytes(configText);
            byte[] script = Embedded("user_script.txt");
            string configPath = Path.Combine(dir, "config.txt");

            if (File.Exists(configPath))
            {
                byte[] existing = File.ReadAllBytes(configPath);
                if (!SameBytes(existing, config) && !IsOurConfig(existing))
                {
                    string backup = configPath + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    File.Copy(configPath, backup, true);
                    Log("Alte config.txt gesichert: " + Path.GetFileName(backup));
                }
            }

            File.WriteAllBytes(configPath, config);
            File.WriteAllBytes(Path.Combine(dir, "user_script.txt"), script);
            Log("Profil installiert: " + dir);
        }

        // ---------- UEVR ----------

        private static void ConfigureTls()
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
            }
            catch
            {
                try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; }
                catch { }
            }
        }

        private static string ResolveLatestUevrUrl()
        {
            try
            {
                ConfigureTls();
                using (WebClient client = new WebClient())
                {
                    client.Headers.Add("User-Agent", "TLCVR-Setup");
                    string json = client.DownloadString(
                        "https://api.github.com/repos/joeyhodge/UEVR/releases/latest");
                    Match match = Regex.Match(json,
                        "\"browser_download_url\"\\s*:\\s*\"([^\"]*?/uevr\\.zip)\"",
                        RegexOptions.IgnoreCase);
                    if (match.Success) { return match.Groups[1].Value; }
                }
            }
            catch { }
            return null;
        }

        private static string Sha256File(string path)
        {
            using (SHA256 sha = SHA256.Create())
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    byte[] hash = sha.ComputeHash(stream);
                    StringBuilder text = new StringBuilder();
                    foreach (byte value in hash) { text.Append(value.ToString("x2")); }
                    return text.ToString();
                }
            }
        }

        private static void DeleteQuietly(string path)
        {
            try { if (File.Exists(path)) { File.Delete(path); } }
            catch { }
        }

        private void DownloadFile(string url, string target)
        {
            Log("Lade UEVR (ca. 11 MB): " + url);
            Exception last = null;
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    ConfigureTls();
                    using (WebClient client = new WebClient())
                    {
                        client.Headers.Add("User-Agent", "TLCVR-Setup");
                        client.DownloadProgressChanged += delegate(object sender, DownloadProgressChangedEventArgs e)
                        {
                            if (e.ProgressPercentage % 20 == 0) { Log("Download " + e.ProgressPercentage + " %"); }
                        };
                        client.DownloadFile(url, target);
                    }
                    return;
                }
                catch (Exception ex)
                {
                    last = ex;
                    DeleteQuietly(target);
                    if (attempt == 1)
                    {
                        Log("Download fehlgeschlagen, neuer Versuch...");
                        Thread.Sleep(1000);
                    }
                }
            }
            throw last;
        }

        private void DownloadUevr(string zip)
        {
            DeleteQuietly(zip);
            try
            {
                DownloadFile(UevrPinnedUrl, zip);
            }
            catch (Exception ex)
            {
                Log("Fester UEVR-Download fehlgeschlagen: " + ex.Message);
                DeleteQuietly(zip);
                string latest = ResolveLatestUevrUrl();
                if (latest == null) { throw; }
                DownloadFile(latest, zip);
                Log("Neuer UEVR-Build geladen. Pruefsumme wird nicht geprueft.");
                return;
            }

            long size = new FileInfo(zip).Length;
            string hash = Sha256File(zip);
            if (size != UevrPinnedSize ||
                !hash.Equals(UevrPinnedSha256, StringComparison.OrdinalIgnoreCase))
            {
                DeleteQuietly(zip);
                throw new Exception("UEVR-Download ist beschaedigt (Pruefsumme falsch). Bitte Internetverbindung pruefen.");
            }
            Log("UEVR geprueft: SHA-256 ok, " + size + " Bytes.");
        }

        public bool IsUevrInstalled()
        {
            if (string.IsNullOrEmpty(_uevrDir)) { return false; }
            return File.Exists(Path.Combine(_uevrDir, "UEVRInjector.exe")) &&
                   File.Exists(Path.Combine(_uevrDir, "UEVRBackend.dll"));
        }

        public void EnsureUevr()
        {
            if (IsUevrInstalled())
            {
                Log("UEVR gefunden: " + _uevrDir);
                return;
            }

            Directory.CreateDirectory(LocalDir);
            string zip = Path.Combine(LocalDir, "uevr.zip");
            bool needDownload = true;
            try
            {
                if (File.Exists(zip) && new FileInfo(zip).Length > 1000000) { needDownload = false; }
            }
            catch { }

            if (needDownload) { DownloadUevr(zip); }

            string target = UevrDefaultDir;
            try
            {
                if (Directory.Exists(target)) { Directory.Delete(target, true); }
            }
            catch
            {
                target = Path.Combine(LocalDir, "UEVR-" + DateTime.Now.ToString("HHmmss"));
            }
            Directory.CreateDirectory(target);
            Log("Entpacke UEVR...");
            ZipFile.ExtractToDirectory(zip, target);

            string found = FindFile(target, "UEVRInjector.exe");
            if (found == null) { throw new Exception("UEVRInjector.exe fehlt im UEVR-Archiv."); }
            _uevrDir = Path.GetDirectoryName(found);
            Log("UEVR bereit: " + _uevrDir);
        }

        private static string FindFile(string root, string name)
        {
            try
            {
                foreach (string file in Directory.GetFiles(root, name, SearchOption.AllDirectories))
                {
                    return file;
                }
            }
            catch { }
            return null;
        }

        // ---------- .NET runtime ----------

        public static string DotNetDesktopVersion()
        {
            try
            {
                string root = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    @"dotnet\shared\Microsoft.WindowsDesktop.App");
                Version best = null;
                foreach (string dir in Directory.GetDirectories(root))
                {
                    Version version;
                    if (!Version.TryParse(Path.GetFileName(dir), out version)) { continue; }
                    if (best == null || version > best) { best = version; }
                }
                if (best != null) { return best.ToString(); }
            }
            catch { }
            return null;
        }

        // UEVR's frontend is a .NET 6 app. A newer runtime works with roll-forward.
        public static bool RuntimeUsable()
        {
            string desktop = DotNetDesktopVersion();
            if (desktop == null) { return false; }
            Version version;
            if (!Version.TryParse(desktop, out version)) { return false; }
            return version.Major >= 6;
        }

        // ---------- shortcut ----------

        public void CreateShortcut()
        {
            try
            {
                string self = Assembly.GetExecutingAssembly().Location;
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null,
                    shell, new object[] { ShortcutFile });
                Type linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { self });
                linkType.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { "--launch" });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link,
                    new object[] { Path.GetDirectoryName(self) });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link,
                    new object[] { "The Last Caretaker in VR starten" });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                Log("Desktop-Verknuepfung: " + ShortcutFile);
            }
            catch (Exception ex)
            {
                Log("Verknuepfung nicht erstellt: " + ex.Message);
            }
        }

        // ---------- install ----------

        public bool Install()
        {
            LoadSettings();
            if (_requestedGameDir != null && _gameDir == null)
            {
                throw new Exception("Der gewaehlte Ordner ist kein Spielordner. Erwartet wird ...\\Voyage\\Voyage\\Binaries\\Win64 mit Voyage-Win64-Shipping.exe.");
            }
            if (_gameDir == null || FindExeNames(_gameDir).Count == 0)
            {
                _gameDir = AutoDetect();
            }
            if (_gameDir == null || FindExeNames(_gameDir).Count == 0)
            {
                throw new Exception("Spiel nicht gefunden. Bitte den Ordner ...\\Voyage\\Voyage\\Binaries\\Win64 waehlen.");
            }
            if (!RuntimeUsable())
            {
                Log("WARNUNG: Kein .NET Desktop Runtime ab Version 6. UEVR braucht es: https://dotnet.microsoft.com/download/dotnet/6.0");
            }

            List<string> names = FindExeNames(_gameDir);
            _exeName = names[0];
            RuntimePlan plan;
            string planError;
            if (TryPlanRuntime(out plan, out planError))
            {
                Log("VR-Runtime: " + plan.Name);
            }
            else
            {
                plan = new RuntimePlan();
                plan.RuntimeFile = "openxr_loader.dll";
                Log("WARNUNG: " + planError);
            }
            Log("Spiel: " + Path.Combine(_gameDir, _exeName + ".exe"));
            Log("Profil fuer " + _exeName + " installieren...");
            InstallProfile(_exeName, plan.RuntimeFile);
            EnsureUevr();
            CreateShortcut();
            SaveSettings();
            Log("Installation fertig.");
            return true;
        }

        public bool IsInstalled()
        {
            LoadSettings();
            return _gameDir != null && _exeName != null &&
                   FindExeNames(_gameDir).Count > 0 &&
                   IsProfileInstalled(_exeName) && IsUevrInstalled();
        }

        // ---------- launch ----------

        public bool Launch(bool dryRun)
        {
            LoadSettings();
            if (!IsInstalled())
            {
                Log("Installation fehlt oder ist unvollstaendig. Installiere...");
                Install();
            }

            if (!IsInstalled()) { throw new Exception("Installation ist unvollstaendig."); }

            string injector = Path.Combine(_uevrDir, "UEVRInjector.exe");
            string gameExe = Path.Combine(_gameDir, _exeName + ".exe");

            string runtime = DotNetDesktopVersion();
            if (!RuntimeUsable())
            {
                throw new Exception("Kein .NET Desktop Runtime ab Version 6 gefunden. Bitte .NET 6 oder neuer installieren.");
            }
            Log(".NET Runtime: " + runtime + " (UEVR laeuft per Roll-Forward)");

            RuntimePlan plan = PlanRuntime();
            Log("VR-Runtime: " + plan.Name);

            Log("Spiel: " + gameExe);
            Log("UEVR: " + injector + " --attach=" + _exeName + ".exe");

            if (Process.GetProcessesByName(_exeName).Length > 0)
            {
                throw new Exception("Das Spiel laeuft bereits. Bitte schliessen und erneut starten.");
            }

            if (dryRun) { return true; }

            InstallProfile(_exeName, plan.RuntimeFile);
            if (plan.NeedsSteamVr) { StartSteamVr(); }

            bool steamInstall = _gameDir.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0;
            string steamExe = SteamExePath();
            if (steamInstall && steamExe != null)
            {
                Log("Starte ueber Steam...");
                StartProcess("steam://rungameid/1783560", "", null, false);
            }
            else
            {
                Log("Starte Spiel direkt...");
                StartProcess(gameExe, "", _gameDir, false);
            }

            Log("Warte auf das Spiel...");
            if (!WaitForProcess(_exeName, 180000))
            {
                throw new Exception("Das Spiel wurde nicht gestartet (180 s gewartet). Starte es einmal ueber Steam und pruefe den Pfad.");
            }
            Thread.Sleep(1500);

            Process injectorProcess = StartProcess(injector, "--attach=" + _exeName + ".exe", _uevrDir, true);
            Thread.Sleep(2500);
            if (injectorProcess != null && injectorProcess.HasExited)
            {
                throw new Exception("UEVR wurde sofort beendet. Starte das Setup als Administrator oder pruefe die .NET-Runtime.");
            }
            Log("UEVR laeuft. Insert oeffnet das Menue. Viel Spass.");
            return true;
        }

        private static string SteamExePath()
        {
            try
            {
                object path = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (path is string)
                {
                    string exe = Path.Combine((string)path, "steam.exe");
                    if (File.Exists(exe)) { return exe; }
                }
            }
            catch { }
            return null;
        }

        private static bool WaitForProcess(string name, int timeoutMs)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    if (Process.GetProcessesByName(name).Length > 0) { return true; }
                }
                catch { }
                Thread.Sleep(400);
            }
            return false;
        }

        private static Process StartProcess(string file, string arguments, string workingDir, bool forInjector)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = file;
            info.Arguments = arguments;
            info.WorkingDirectory = workingDir;
            info.UseShellExecute = !forInjector;
            info.CreateNoWindow = forInjector;
            if (forInjector)
            {
                // The frontend targets .NET 6. Newer runtimes run it fine with roll-forward.
                info.EnvironmentVariables["DOTNET_ROLL_FORWARD"] = "LatestMajor";
            }
            return Process.Start(info);
        }

        // ---------- uninstall ----------

        public bool Uninstall()
        {
            LoadSettings();
            try
            {
                if (File.Exists(ShortcutFile)) { File.Delete(ShortcutFile); Log("Verknuepfung geloescht."); }
            }
            catch (Exception ex) { Log("Verknuepfung: " + ex.Message); }

            if (_exeName != null)
            {
                string dir = ProfileDir(_exeName);
                foreach (string name in new string[] { "config.txt", "user_script.txt" })
                {
                    string path = Path.Combine(dir, name);
                    try
                    {
                        if (File.Exists(path)) { File.Delete(path); Log("Geloescht: " + path); }
                    }
                    catch (Exception ex) { Log("Loeschen fehlgeschlagen: " + ex.Message); }
                }

                try
                {
                    string newestBackup = null;
                    DateTime newestTime = DateTime.MinValue;
                    foreach (string backup in Directory.GetFiles(dir, "config.txt.bak-*"))
                    {
                        DateTime time = File.GetLastWriteTime(backup);
                        if (time > newestTime) { newestTime = time; newestBackup = backup; }
                    }
                    if (newestBackup != null)
                    {
                        File.Copy(newestBackup, Path.Combine(dir, "config.txt"), true);
                        Log("Alte config.txt wiederhergestellt.");
                    }
                }
                catch { }
            }

            Log("UEVR bleibt installiert: " + _uevrDir);
            return true;
        }

        // ---------- headless modes ----------

        public int InstallHeadless()
        {
            _headless = true;
            LoadSettings();
            try
            {
                Directory.CreateDirectory(LocalDir);
                File.WriteAllText(LogFile, "", Encoding.UTF8);
                return Install() ? 0 : 1;
            }
            catch (Exception ex)
            {
                Log("FEHLER: " + ex.Message);
                return 1;
            }
        }

        public int LaunchHeadless(bool dryRun)
        {
            _headless = true;
            LoadSettings();
            try
            {
                Directory.CreateDirectory(LocalDir);
                File.AppendAllText(LogFile, "--- " + DateTime.Now + " ---" + Environment.NewLine, Encoding.UTF8);
                return Launch(dryRun) ? 0 : 1;
            }
            catch (Exception ex)
            {
                Log("FEHLER: " + ex.Message);
                return 1;
            }
        }

        public int UninstallHeadless()
        {
            _headless = true;
            LoadSettings();
            try
            {
                return Uninstall() ? 0 : 1;
            }
            catch (Exception ex)
            {
                Log("FEHLER: " + ex.Message);
                return 1;
            }
        }

        public int Check(string reportPath)
        {
            _headless = true;
            LoadSettings();

            StringBuilder report = new StringBuilder();
            report.AppendLine("The Last Caretaker VR - Status");
            report.AppendLine("Computer: " + Environment.MachineName);
            report.AppendLine("Zeit: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();

            string game = _gameDir;
            List<string> names = game != null ? FindExeNames(game) : new List<string>();
            bool gameOk = names.Count > 0;
            report.AppendLine("Spielordner: " + (game == null ? "nicht gefunden" : game));
            report.AppendLine("Spiel gefunden: " + (gameOk ? "ja" : "nein"));
            if (gameOk)
            {
                report.AppendLine("Programm: " + names[0] + ".exe");
                report.AppendLine("Profil installiert: " +
                    (IsProfileInstalled(names[0]) ? "ja" : "nein") + " -> " + ProfileDir(names[0]));
            }

            string uevr = _uevrDir;
            bool uevrOk = uevr != null &&
                File.Exists(Path.Combine(uevr, "UEVRInjector.exe")) &&
                File.Exists(Path.Combine(uevr, "UEVRBackend.dll"));
            string openXr = ReadOpenXrRuntimePath();
            string steamVr = FindSteamVrDir();
            report.AppendLine("OpenXR-Runtime: " + OpenXrRuntimeName(openXr) +
                (openXr == null ? "" : " -> " + openXr));
            report.AppendLine("SteamVR: " + (steamVr == null ? "nicht gefunden" : steamVr));
            try
            {
                RuntimePlan plan = PlanRuntime();
                report.AppendLine("Gewaehlte Runtime: " + plan.Name + " (" + plan.RuntimeFile + ")");
            }
            catch (Exception ex)
            {
                report.AppendLine("Gewaehlte Runtime: FEHLER - " + ex.Message);
            }

            report.AppendLine("UEVR-Ordner: " + (uevr == null ? "nicht gefunden" : uevr));
            report.AppendLine("UEVR bereit: " + (uevrOk ? "ja" : "nein"));
            report.AppendLine(".NET Desktop: " + (DotNetDesktopVersion() ?? "keine") +
                (RuntimeUsable() ? " (nutzbar)" : " (zu alt)"));
            report.AppendLine("Verknuepfung: " + (File.Exists(ShortcutFile) ? ShortcutFile : "fehlt"));

            bool runtimeOk = false;
            try { PlanRuntime(); runtimeOk = true; }
            catch { }

            bool ok = gameOk && uevrOk && IsProfileInstalled(names[0]) && RuntimeUsable() && runtimeOk;
            report.AppendLine();
            report.AppendLine("Ergebnis: " + (ok ? "BEREIT" : "UNVOLLSTAENDIG"));

            string target = reportPath;
            if (string.IsNullOrEmpty(target))
            {
                target = Path.Combine(Path.GetTempPath(), "TLCVR-check.txt");
            }
            try { File.WriteAllText(target, report.ToString(), Encoding.UTF8); }
            catch { }

            return ok ? 0 : 1;
        }

        public string StatusText()
        {
            LoadSettings();
            if (_gameDir == null) { _gameDir = AutoDetect(); }

            int exeCount = _gameDir == null ? 0 : FindExeNames(_gameDir).Count;
            string profile = (_exeName == null) ? "unbekannt"
                : (IsProfileInstalled(_exeName) ? "installiert" : "fehlt");
            string uevr = IsUevrInstalled() ? "bereit" : "fehlt (wird geladen)";
            string dotnet = RuntimeUsable() ? "bereit" : "fehlt";
            string runtime;
            try { runtime = PlanRuntime().Name; }
            catch { runtime = "keine"; }
            return "Spiel: " + (exeCount > 0 ? "gefunden" : "nicht gefunden") +
                   "   |   Profil: " + profile +
                   "   |   UEVR: " + uevr +
                   "   |   .NET: " + dotnet +
                   "\r\nVR-Runtime: " + runtime;
        }
    }
}
