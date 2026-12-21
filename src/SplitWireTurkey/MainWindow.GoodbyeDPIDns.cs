#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// GoodbyeDPI hazır ayarlarındaki DNS yönlendirmesi ("--dns-addr 1.1.1.1 --dns-port 53") Türk
    /// Telekom'da Discord'u tamamen çözülemez hale getiriyordu: TT, engelli adlar için genel DNS
    /// sunucularına 53 (ve 5353) numaralı porttan giden şifresiz sorguları düşürüyor; sorgu zaman
    /// aşımına uğruyor (14 Ara 2026 ölçümü, varsayılan "Standart" dahil 4 hazır ayar). Aynı
    /// sorgular Quad9'un 9953 portunda (IPv4 ve IPv6) doğru cevap veriyor. Quad9'un 9.9.9.10 /
    /// 2620:fe::10 adresleri filtresizdir (1.1.1.1 ile aynı davranış).
    /// </summary>
    public partial class MainWindow
    {
        internal const string GoodbyeDPIDnsV4 = "--dns-addr 9.9.9.10 --dns-port 9953";
        internal const string GoodbyeDPIDnsV6 = "--dnsv6-addr 2620:fe::10 --dnsv6-port 9953";

        private static readonly Regex OldDnsV4 = new(@"--dns-addr\s+1\.1\.1\.1\s+--dns-port\s+53(?!\d)", RegexOptions.Compiled);
        private static readonly Regex OldDnsV6 = new(@"--dnsv6-addr\s+2606:4700:4700::1111\s+--dnsv6-port\s+53(?!\d)", RegexOptions.Compiled);

        /// <summary>Eski DNS yönlendirme argümanlarını yenisiyle değiştirir; başka bir şeye dokunmaz.</summary>
        internal static string MigrateGoodbyeDPIDnsArgs(string text) =>
            OldDnsV6.Replace(OldDnsV4.Replace(text, GoodbyeDPIDnsV4), GoodbyeDPIDnsV6);

        internal static bool FixGoodbyeDPIPresetsDns(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var text = File.ReadAllText(path);
                var fixedText = MigrateGoodbyeDPIDnsArgs(text);
                if (fixedText == text) return false;
                File.WriteAllText(path, fixedText);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GoodbyeDPI DNS ayarı düzeltilemedi ({path}): {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Eski DNS argümanlarıyla kurulmuş GoodbyeDPI hizmetinin komut satırı güncellenir ve hizmet
        /// çalışıyorsa yeniden başlatılır. Kullanıcının seçtiği diğer argümanlar aynen kalır.
        /// </summary>
        internal static bool FixInstalledGoodbyeDPIServiceDns(Action<string>? log = null)
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\GoodbyeDPI", writable: true);
                if (key?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string imagePath) return false;
                var fixedPath = MigrateGoodbyeDPIDnsArgs(imagePath);
                if (fixedPath == imagePath) return false;

                var kind = key.GetValueKind("ImagePath");
                key.SetValue("ImagePath", fixedPath, kind == RegistryValueKind.ExpandString ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                log?.Invoke($"GoodbyeDPI hizmeti DNS yönlendirmesi güncellendi: {fixedPath}");

                var state = RunHidden("sc.exe", "query GoodbyeDPI", 15000).Output;
                if (state.Contains("RUNNING"))
                {
                    RunHidden("sc.exe", "stop GoodbyeDPI", 15000);
                    for (var i = 0; i < 15 && !RunHidden("sc.exe", "query GoodbyeDPI", 15000).Output.Contains("STOPPED"); i++)
                        System.Threading.Thread.Sleep(1000);
                    var startRes = RunHidden("sc.exe", "start GoodbyeDPI", 15000);
                    if (startRes.ExitCode == 0)
                        log?.Invoke("GoodbyeDPI hizmeti yeniden başlatıldı.");
                    else
                        log?.Invoke($"GoodbyeDPI hizmeti başlatılamadı (kod {startRes.ExitCode}): {startRes.Output}");
                }
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke($"GoodbyeDPI hizmeti DNS güncellemesi başarısız: {ex.Message}");
                return false;
            }
        }

        private void FixGoodbyeDPIDnsForExistingUsers(string goodbyeDpiDir)
        {
            FixGoodbyeDPIPresetsDns(Path.Combine(goodbyeDpiDir, "presets.txt"));
            var logPath = Path.Combine(GetAppDataLogsDirectory(), "goodbyedpi_dns_fix.log");
            _ = Task.Run(() =>
            {
                if (_autoSetupRunning) return;
                FixInstalledGoodbyeDPIServiceDns(m => AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {m}\n"));
            });
        }
    }
}
