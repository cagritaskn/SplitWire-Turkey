#nullable enable
using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// #225 ve "Checking for updates / Update failed" bildirimleri (#86, #169, #192, #204, #205,
    /// #211, #213, #215, #229, #231): Türk Telekom gibi İSS'ler Discord adları için DNS'te
    /// sahte adres (engel sayfası, *.btk.gov.tr sertifikası) döndürür. ByeDPI/Drover, Zapret,
    /// GoodbyeDPI ve WireSock adı sistem DNS'iyle çözer; DNS değiştirme seçeneği kapalıysa ya
    /// da DNS ayarı sonradan sıfırlandıysa (ör. başka bir VPN'in kaldırıcısı DHCP'ye döndürdü)
    /// Discord güncelleyicisi engel sayfasına bağlanır ve sertifika adı uyuşmazlığı ile takılır.
    ///
    /// Açılışta, bir atlatma yöntemi kuruluysa ve TUN yöntemi kurulu değilse (TUN DNS'i kendi
    /// içinde düzeltir) sistem DNS'inin Discord için verdiği adres şifreli DNS (DoH) ile
    /// karşılaştırılır. Zehirliyse kullanıcıya DNS ayarlarını tek tıkla uygulama önerilir.
    /// "Hayır" denirse 7 gün boyunca tekrar sorulmaz.
    /// </summary>
    public partial class MainWindow
    {
        private const string REG_DNS_WARN_SNOOZE = "DnsPoisonWarningSnoozeUntil";
        private static readonly string[] DnsCheckHosts = { "updates.discord.com", "discord.com" };
        private bool _dnsHealthCheckStarted;

        internal sealed record DnsPoisonResult(string Host, string[] SystemIps, string[] DohIps, bool Poisoned);

        /// <summary>
        /// Sistem DNS cevabı DoH cevabıyla hiç örtüşmüyor ve Discord'un Cloudflare bloğunda
        /// (162.159.0.0/16) değilse zehirli kabul edilir. DoH'a ulaşılamazsa karar verilmez.
        /// </summary>
        internal static bool IsPoisoned(string[] systemIps, string[] dohIps)
        {
            if (systemIps.Length == 0 || dohIps.Length == 0) return false;
            if (systemIps.Intersect(dohIps).Any()) return false;
            return systemIps.All(ip => !IsDiscordCloudflareIp(ip));
        }

        internal static async Task<DnsPoisonResult?> CheckDiscordDnsPoisoningAsync()
        {
            foreach (var host in DnsCheckHosts)
            {
                string[] systemIps;
                try
                {
                    systemIps = (await Dns.GetHostAddressesAsync(host))
                        .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                        .Select(a => a.ToString()).ToArray();
                }
                catch
                {
                    systemIps = Array.Empty<string>();
                }
                var dohIps = await ResolveDohAsync(host);
                if (IsPoisoned(systemIps, dohIps))
                    return new DnsPoisonResult(host, systemIps, dohIps, true);
            }
            return null;
        }

        private static bool IsDnsWarningSnoozed()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(REG_KEY_PATH);
                if (key?.GetValue(REG_DNS_WARN_SNOOZE) is string s && DateTime.TryParse(s, null, System.Globalization.DateTimeStyles.RoundtripKind, out var until))
                    return until > DateTime.UtcNow;
            }
            catch { }
            return false;
        }

        private static void SnoozeDnsWarning(TimeSpan duration)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(REG_KEY_PATH);
                key.SetValue(REG_DNS_WARN_SNOOZE, DateTime.UtcNow.Add(duration).ToString("o"), RegistryValueKind.String);
            }
            catch { }
        }

        private static bool AnyBypassMethodInstalled()
        {
            foreach (var svc in new[] { "ByeDPI", "zapret", "zapret2", "GoodbyeDPI", "ProxiFyreService", "WireSockConnectService", "wiresock-client-service" })
            {
                try
                {
                    if (RunHidden("sc.exe", $"query \"{svc}\"", 10000).ExitCode == 0) return true;
                }
                catch { }
            }
            return false;
        }

        /// <summary>MainWindow_Loaded'dan bir kez çağrılır; arayüzü bekletmez.</summary>
        private void StartDnsHealthCheck()
        {
            if (_dnsHealthCheckStarted) return;
            _dnsHealthCheckStarted = true;
            _ = RunDnsHealthCheckAsync();
        }

        private async Task RunDnsHealthCheckAsync()
        {
            try
            {
                // Açılıştaki diğer kontroller (hizmet durumu, güncelleme) bitsin
                await Task.Delay(TimeSpan.FromSeconds(8));
                if (IsDnsWarningSnoozed()) return;

                var shouldCheck = await Task.Run(() => AnyBypassMethodInstalled() && !IsTunTaskInstalled());
                if (!shouldCheck) return;

                var result = await CheckDiscordDnsPoisoningAsync();
                var logPath = GetStandardSetupLogPath();
                if (result == null)
                {
                    AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Açılış DNS kontrolü: Discord adları doğru çözülüyor.\n");
                    return;
                }

                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Açılış DNS kontrolü: {result.Host} sistem DNS'i = {string.Join(",", result.SystemIps)}, DoH = {string.Join(",", result.DohIps)} → DNS ENGELİ.\n");

                var answer = System.Windows.MessageBox.Show(this,
                    LanguageManager.GetText("messages", "dns_poisoned_startup")
                        .Replace("{0}", result.Host).Replace("{1}", string.Join(", ", result.SystemIps)),
                    LanguageManager.GetText("messages", "dns_poisoned_startup_title"),
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (answer != MessageBoxResult.Yes)
                {
                    SnoozeDnsWarning(TimeSpan.FromDays(7));
                    AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Kullanıcı DNS düzeltmesini erteledi (7 gün).\n");
                    return;
                }

                ShowLoading(true);
                bool ok;
                try
                {
                    ok = await SetModernDNSSettingsAsync();
                    try { RunHidden("ipconfig.exe", "/flushdns", 15000); } catch { }
                }
                finally
                {
                    ShowLoading(false);
                }

                var after = ok ? await CheckDiscordDnsPoisoningAsync() : result;
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] DNS düzeltmesi: ayar={(ok ? "uygulandı" : "BAŞARISIZ")}, sonrası={(after == null ? "doğru" : "hâlâ engelli")}.\n");

                if (after == null)
                {
                    System.Windows.MessageBox.Show(this, LanguageManager.GetText("messages", "dns_poisoned_fixed"),
                        LanguageManager.GetText("messages", "dns_poisoned_startup_title"), MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    System.Windows.MessageBox.Show(this, LanguageManager.GetText("messages", "dns_poisoned_not_fixed"),
                        LanguageManager.GetText("messages", "dns_poisoned_startup_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Açılış DNS kontrolü hatası: {ex.Message}");
            }
        }
    }
}
