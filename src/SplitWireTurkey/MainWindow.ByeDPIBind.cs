#nullable enable
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// ByeDPI (ciadpi) varsayılan olarak 0.0.0.0:1080'de dinler: hizmet kurulu olan her bilgisayar
    /// yerel ağa (ve güvenlik duvarı izin verirse dışarıya) kimlik doğrulamasız bir SOCKS5 proxy
    /// açıyordu. Uygulamanın tüm istemcileri (ProxiFyre app-config.json, drover.ini) zaten
    /// 127.0.0.1:1080 kullandığı için dinleme adresi 127.0.0.1 ile sınırlandı. Paketli
    /// service_install.bat / byedpi.bat "--ip 127.0.0.1" içeriyor; burada daha önce kurulmuş
    /// hizmetin komut satırı güncellenir.
    /// </summary>
    public partial class MainWindow
    {
        internal const string ByeDPIBindArg = "--ip 127.0.0.1";

        // "-i <adres>" veya "--ip <adres>" / "--ip=<adres>" zaten varsa kullanıcının seçimine dokunulmaz.
        private static readonly Regex ByeDPIHasBind = new(@"(^|\s)(-i|--ip)(\s|=)", RegexOptions.Compiled);
        private static readonly Regex CiadpiExe = new(@"ciadpi\.exe(\\?"")?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>ciadpi.exe yolunun hemen arkasına "--ip 127.0.0.1" ekler; dinleme adresi zaten verilmişse aynen döner.</summary>
        internal static string AddByeDPIBindArg(string commandLine)
        {
            var m = CiadpiExe.Match(commandLine);
            if (!m.Success) return commandLine;
            var rest = commandLine.Substring(m.Index + m.Length);
            if (ByeDPIHasBind.IsMatch(rest)) return commandLine;
            return commandLine.Substring(0, m.Index + m.Length) + " " + ByeDPIBindArg + rest;
        }

        internal static bool FixInstalledByeDPIServiceBind(Action<string>? log = null)
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ByeDPI", writable: true);
                if (key?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string imagePath) return false;
                var fixedPath = AddByeDPIBindArg(imagePath);
                if (fixedPath == imagePath) return false;

                var kind = key.GetValueKind("ImagePath");
                key.SetValue("ImagePath", fixedPath, kind == RegistryValueKind.ExpandString ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                log?.Invoke($"ByeDPI hizmeti yalnızca 127.0.0.1'de dinleyecek şekilde güncellendi: {fixedPath}");

                var state = RunHidden("sc.exe", "query ByeDPI", 15000).Output;
                if (state.Contains("RUNNING"))
                {
                    RunHidden("sc.exe", "stop ByeDPI", 15000);
                    for (var i = 0; i < 15 && !RunHidden("sc.exe", "query ByeDPI", 15000).Output.Contains("STOPPED"); i++)
                        System.Threading.Thread.Sleep(1000);
                    RunHidden("sc.exe", "start ByeDPI", 15000);
                    log?.Invoke("ByeDPI hizmeti yeniden başlatıldı.");
                }
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke($"ByeDPI hizmeti dinleme adresi güncellenemedi: {ex.Message}");
                return false;
            }
        }

        private void FixByeDPIBindForExistingUsers()
        {
            var logPath = Path.Combine(GetAppDataLogsDirectory(), "byedpi_bind_fix.log");
            _ = Task.Run(() => FixInstalledByeDPIServiceBind(m => AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {m}\n")));
        }
    }
}
