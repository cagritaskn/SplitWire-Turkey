using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// Files that Windows services and the TUN startup task run with SYSTEM rights (Zapret, Zapret2,
    /// GoodbyeDPI, dnscrypt-proxy, sing-box config) live in %ProgramData%\SplitWire-Turkey, which only
    /// administrators and SYSTEM can change. They used to live in %LOCALAPPDATA%, where any program of
    /// the user could replace them and so run code as SYSTEM. Logs and user profiles stay in
    /// %LOCALAPPDATA%. Installs from older versions are moved on the first start (services keep
    /// running: they are stopped, pointed to the new folder and started again).
    /// </summary>
    public partial class MainWindow
    {
        private static readonly string[] ServiceDataFolders = { "Zapret", "Zapret2", "GoodbyeDPI", "dnscrypt-proxy", "SingBox" };
        private static bool _serviceRootProtected;
        private static readonly object ServiceRootLock = new();

        internal static string ServiceDataRoot =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SplitWire-Turkey");

        internal static string LegacyServiceDataRoot =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SplitWire-Turkey");

        /// <summary>Returns (and creates) a subfolder of the protected service data folder.</summary>
        internal static string GetServiceDataDir(string name)
        {
            EnsureProtectedServiceRoot();
            var dir = Path.Combine(ServiceDataRoot, name);
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// Creates %ProgramData%\SplitWire-Turkey with its own ACL: SYSTEM and Administrators full
        /// control, Users read and execute, nothing inherited (ProgramData lets users create and
        /// change their own files in new subfolders by default).
        /// </summary>
        internal static void EnsureProtectedServiceRoot()
        {
            lock (ServiceRootLock)
            {
                if (_serviceRootProtected && Directory.Exists(ServiceDataRoot)) return;
                var info = Directory.CreateDirectory(ServiceDataRoot);
                try
                {
                    var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
                    var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
                    var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
                    const InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

                    if (!IsServiceRootAclCorrect(info, system, admins, users))
                    {
                        var security = new DirectorySecurity();
                        security.SetOwner(admins);
                        security.SetAccessRuleProtection(true, false);
                        security.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
                        security.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
                        security.AddAccessRule(new FileSystemAccessRule(users, FileSystemRights.ReadAndExecute, inherit, PropagationFlags.None, AccessControlType.Allow));
                        info.SetAccessControl(security);
                    }
                    _serviceRootProtected = true;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Hizmet klasörü izinleri ayarlanamadı: {ex.Message}");
                }
            }
        }

        private static bool IsServiceRootAclCorrect(DirectoryInfo info, SecurityIdentifier system, SecurityIdentifier admins, SecurityIdentifier users)
        {
            var security = info.GetAccessControl();
            if (!security.AreAccessRulesProtected) return false;
            foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                if (rule.AccessControlType != AccessControlType.Allow) continue;
                var sid = (SecurityIdentifier)rule.IdentityReference;
                if (sid == system || sid == admins) continue;
                const FileSystemRights writeRights = FileSystemRights.WriteData | FileSystemRights.AppendData |
                    FileSystemRights.WriteExtendedAttributes | FileSystemRights.WriteAttributes | FileSystemRights.Delete |
                    FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
                if ((rule.FileSystemRights & writeRights) != 0) return false;
            }
            return true;
        }

        #region Moving installs of older versions

        private sealed record LegacyService(string Name, string ImagePath, bool IsDriver, bool WasRunning);

        /// <summary>
        /// Moves service files from %LOCALAPPDATA%\SplitWire-Turkey to the protected folder and points
        /// the installed services and the TUN task to it. Does nothing when there is nothing to move.
        /// </summary>
        internal void MigrateLegacyServiceData()
        {
            var legacyRoot = LegacyServiceDataRoot;
            if (!ServiceDataFolders.Any(f => Directory.Exists(Path.Combine(legacyRoot, f)))) return;

            var newRoot = ServiceDataRoot;
            var log = new List<string>();
            void L(string m) { log.Add($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {m}"); Debug.WriteLine(m); }

            try
            {
                L($"Eski hizmet klasörü bulundu: {legacyRoot} -> {newRoot}");
                EnsureProtectedServiceRoot();

                var services = FindServicesUsingPath(legacyRoot);
                // The task's command line is read through the Task Scheduler COM API (schtasks output uses
                // the console code page, which garbles non-ASCII user names).
                var taskCommand = ReadTaskCommandLine(TunTaskName);
                var taskUsesLegacy = taskCommand != null && taskCommand.IndexOf(legacyRoot, StringComparison.OrdinalIgnoreCase) >= 0;
                L($"Eski klasörü kullanan hizmetler: {(services.Count == 0 ? "yok" : string.Join(", ", services.Select(s => s.Name)))}; TUN görevi: {(taskUsesLegacy ? "evet" : "hayır")}");

                // 1) Stop what runs from the old folder (programs first, then drivers such as WinDivert)
                foreach (var s in services.Where(s => !s.IsDriver && s.WasRunning)) StopServiceAndWait(s.Name, L);
                foreach (var s in services.Where(s => s.IsDriver)) StopServiceAndWait(s.Name, L);
                if (taskUsesLegacy) StopSingBox();

                // 2) Copy the folders that are in use and fix absolute paths inside small config files.
                //    Folders nothing uses are not copied (the app copies fresh files when it installs).
                bool InUse(string folder) =>
                    (folder == "SingBox" && taskUsesLegacy) ||
                    services.Any(s => s.ImagePath.IndexOf(Path.Combine(legacyRoot, folder) + "\\", StringComparison.OrdinalIgnoreCase) >= 0);
                var copyOk = true;
                foreach (var folder in ServiceDataFolders)
                {
                    var src = Path.Combine(legacyRoot, folder);
                    if (!Directory.Exists(src) || !InUse(folder)) continue;
                    copyOk &= CopyTree(src, Path.Combine(newRoot, folder), legacyRoot, newRoot, L);
                }

                // 3) Point the services and the TUN task to the new folder
                var configOk = true;
                foreach (var s in services)
                {
                    var newPath = ReplaceIgnoreCase(s.ImagePath, legacyRoot, newRoot);
                    var ok = ChangeServiceBinaryPath(s.Name, newPath);
                    // WinDivert removes its own service when it stops; the engine registers it again
                    // from its new folder when it starts, which the check after step 4 confirms.
                    if (!s.IsDriver) configOk &= ok;
                    L($"{s.Name}: {(ok ? "yeni yol ayarlandı" : "yol değiştirilemedi")} -> {newPath}");
                }
                if (taskUsesLegacy)
                {
                    var dir = GetServiceDataDir("SingBox");
                    var ok = CreateTunTask(GetSingBoxExePath(), Path.Combine(dir, "config.json"), dir, L);
                    configOk &= ok;
                    L($"TUN görevi: {(ok ? "yeni yol ayarlandı" : "DEĞİŞTİRİLEMEDİ")}");
                }

                // 4) Start again what was running
                foreach (var s in services.Where(s => !s.IsDriver && s.WasRunning))
                {
                    var r = RunHidden("sc.exe", $"start \"{s.Name}\"");
                    L($"{s.Name} başlatma: {r.ExitCode}");
                }
                if (taskUsesLegacy)
                {
                    var r = RunHidden("schtasks.exe", $"/Run /TN \"{TunTaskName}\"");
                    L($"TUN görevi başlatma: {r.ExitCode}");
                }

                // 5) Remove the old copies once nothing uses them any more
                if (services.Any(s => s.IsDriver)) System.Threading.Thread.Sleep(2000);
                var stillUsing = FindServicesUsingPath(legacyRoot);
                if (stillUsing.Count > 0)
                {
                    configOk = false;
                    L($"Eski klasörü hâlâ kullanan hizmetler: {string.Join(", ", stillUsing.Select(s => s.Name))}");
                }
                if (copyOk && configOk)
                {
                    foreach (var folder in ServiceDataFolders)
                    {
                        var src = Path.Combine(legacyRoot, folder);
                        if (!Directory.Exists(src)) continue;
                        try { Directory.Delete(src, true); L($"Silindi: {src}"); }
                        catch (Exception ex) { L($"Silinemedi (sonraki açılışta tekrar denenecek): {src}: {ex.Message}"); }
                    }
                }
                else
                {
                    L("Taşıma tamamlanamadı; eski klasör yerinde bırakıldı.");
                }
            }
            catch (Exception ex)
            {
                L($"Taşıma hatası: {ex.Message}");
            }
            finally
            {
                try { File.AppendAllLines(Path.Combine(GetAppDataLogsDirectory(), "service-data-migration.log"), log); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            }
        }

        /// <summary>Program and arguments of every action of a scheduled task, or null.</summary>
        internal static string ReadTaskCommandLine(string taskName)
        {
            try
            {
                var type = Type.GetTypeFromProgID("Schedule.Service");
                if (type == null) return null;
                dynamic service = Activator.CreateInstance(type)!;
                service.Connect();
                dynamic task = service.GetFolder("\\").GetTask(taskName);
                var sb = new System.Text.StringBuilder();
                foreach (dynamic action in task.Definition.Actions)
                {
                    try { sb.Append((string)action.Path).Append(' ').Append((string)action.Arguments).Append('\n'); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                }
                return sb.ToString();
            }
            catch
            {
                return null; // no such task
            }
        }

        private static List<LegacyService> FindServicesUsingPath(string root)
        {
            var result = new List<LegacyService>();
            using var services = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services");
            if (services == null) return result;
            foreach (var name in services.GetSubKeyNames())
            {
                try
                {
                    using var key = services.OpenSubKey(name);
                    if (key?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string imagePath) continue;
                    if (imagePath.IndexOf(root, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var type = key.GetValue("Type") is int t ? t : 0x10;
                    var isDriver = (type & 0x3) != 0; // SERVICE_KERNEL_DRIVER / SERVICE_FILE_SYSTEM_DRIVER
                    var state = ParseScState(RunHidden("sc.exe", $"query \"{name}\"").Output);
                    result.Add(new LegacyService(name, imagePath, isDriver,
                        string.Equals(state, "RUNNING", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(state, "START_PENDING", StringComparison.OrdinalIgnoreCase)));
                }
                catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            }
            return result;
        }

        private static void StopServiceAndWait(string name, Action<string> L)
        {
            RunHidden("sc.exe", $"stop \"{name}\"");
            for (int i = 0; i < 30; i++)
            {
                var state = ParseScState(RunHidden("sc.exe", $"query \"{name}\"").Output);
                if (state == null || string.Equals(state, "STOPPED", StringComparison.OrdinalIgnoreCase)) { L($"{name} durduruldu"); return; }
                System.Threading.Thread.Sleep(500);
            }
            L($"{name} 15 sn içinde durmadı");
        }

        private static bool CopyTree(string src, string dst, string oldRoot, string newRoot, Action<string> L)
        {
            var ok = true;
            Directory.CreateDirectory(dst);
            foreach (var dir in Directory.GetDirectories(src, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(dst, Path.GetRelativePath(src, dir)));
            var textExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".toml", ".json", ".cmd", ".bat", ".conf", ".lua", ".ini", ".yaml", ".yml", ".txt", ".sh" };
            foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(dst, Path.GetRelativePath(src, file));
                try
                {
                    File.Copy(file, target, true);
                    var fi = new FileInfo(target);
                    if (textExt.Contains(fi.Extension) && fi.Length < 1_000_000)
                    {
                        var text = File.ReadAllText(target);
                        if (text.IndexOf(oldRoot, StringComparison.OrdinalIgnoreCase) >= 0)
                            File.WriteAllText(target, ReplaceIgnoreCase(text, oldRoot, newRoot));
                    }
                }
                catch (Exception ex)
                {
                    // Log files may still be open; they are not needed to run.
                    if (string.Equals(Path.GetExtension(file), ".log", StringComparison.OrdinalIgnoreCase)) continue;
                    ok = false;
                    L($"Kopyalanamadı: {file}: {ex.Message}");
                }
            }
            return ok;
        }

        internal static string ReplaceIgnoreCase(string text, string oldValue, string newValue) =>
            System.Text.RegularExpressions.Regex.Replace(text, System.Text.RegularExpressions.Regex.Escape(oldValue),
                newValue.Replace("$", "$$"), System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenSCManager(string machineName, string databaseName, uint access);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenService(IntPtr scManager, string serviceName, uint access);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool ChangeServiceConfig(IntPtr service, uint serviceType, uint startType, uint errorControl,
            string binaryPathName, string loadOrderGroup, IntPtr tagId, string dependencies, string serviceStartName,
            string password, string displayName);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CloseServiceHandle(IntPtr handle);

        /// <summary>Changes only the binary path of a service (ChangeServiceConfig; no sc.exe quoting).</summary>
        internal static bool ChangeServiceBinaryPath(string serviceName, string binaryPath)
        {
            const uint SC_MANAGER_CONNECT = 0x0001, SERVICE_CHANGE_CONFIG = 0x0002, SERVICE_NO_CHANGE = 0xFFFFFFFF;
            var scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero) return false;
            try
            {
                var svc = OpenService(scm, serviceName, SERVICE_CHANGE_CONFIG);
                if (svc == IntPtr.Zero) return false;
                try
                {
                    return ChangeServiceConfig(svc, SERVICE_NO_CHANGE, SERVICE_NO_CHANGE, SERVICE_NO_CHANGE, binaryPath,
                        null, IntPtr.Zero, null, null, null, null);
                }
                finally { CloseServiceHandle(svc); }
            }
            finally { CloseServiceHandle(scm); }
        }

        #endregion
    }
}
