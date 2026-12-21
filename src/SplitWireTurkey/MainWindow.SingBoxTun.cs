using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace SplitWireTurkey
{
    /// <summary>
    /// "TUN" yöntemi: sing-box ile sanal bir ağ bağdaştırıcısı açılır ve SADECE Discord'un (isteğe
    /// bağlı Roblox'un) IP aralıkları ile İSS'nin DNS engel sayfası IP'leri bu bağdaştırıcıya
    /// yönlendirilir. Bağdaştırıcıya düşen bağlantıların TLS SNI'si okunur, alan adı DoH ile
    /// gerçek IP'ye çözülür ve TLS ClientHello kayıtlara bölünerek (tls_record_fragment) gönderilir;
    /// bu İSS'de işe yaramazsa kurulum TCP parçalama ve ikisinin birlikte kullanımını dener.
    /// Böylece:
    ///  - sistem DNS'i değiştirilmez (zehirli DNS cevabı TUN içinde düzeltilir),
    ///  - sistem proxy'si ve Discord'a DLL eklenmesi gerekmez,
    ///  - diğer tüm trafik (tarayıcılar, oyunlar, VPN'ler) hiç etkilenmez.
    /// Türk Telekom'da Discord masaüstü uygulamasıyla test edildi.
    /// </summary>
    public partial class MainWindow
    {
        private const string TunTaskName = "SplitWire-Turkey TUN";
        private double _tunHeight = 560;

        // Türk Telekom'un engelli alan adları için döndürdüğü IP. Diğer İSS'lerin engel IP'leri
        // kurulum sırasında sistem DNS'i sorgulanarak bulunur (bkz. DetectDnsBlockIps).
        private static readonly string[] KnownDnsBlockIps = { "195.175.254.2" };

        // Discord'un Cloudflare üzerindeki adresleri (discord.com, gateway, cdn, media).
        private static readonly string[] DiscordRanges = { "162.159.128.0/17" };

        // Roblox fakeip ile kapsanır (#226): *.roblox.com adları bu aralıktan sahte bir adrese
        // çözülür ve yalnızca bu bağlantılar TUN'a girer. Roblox'un IP bloğunu (128.116.0.0/16)
        // yönlendirmek oyun sunucularının UDP trafiğini de kullanıcı modundaki TUN yığınından
        // geçiriyor, gecikme ekliyordu. Oyun sunucularına IP ile bağlanıldığı için artık doğrudan gider.
        internal const string FakeIpRange = "198.18.0.0/15";

        private static string GetTunDirectory()
        {
            return GetServiceDataDir("SingBox");
        }

        private static string GetSingBoxExePath() =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "res", "singbox", "sing-box.exe");

        private string GetTunLogPath() => Path.Combine(GetAppDataLogsDirectory(), "tun.log");

        private void TunLog(string message) =>
            AppendLogSafe(GetTunLogPath(), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n");

        /// <summary>
        /// Sistem DNS'inin engelli alan adları için döndürdüğü "engel sayfası" IP'lerini bulur.
        /// Discord adları Cloudflare'in 162.159.0.0/16 bloğu dışında bir yere çözülüyorsa o IP
        /// DNS engelidir.
        /// </summary>
        internal static List<string> DetectDnsBlockIps()
        {
            var result = new List<string>(KnownDnsBlockIps);
            foreach (var host in new[] { "discord.com", "gateway.discord.gg", "discordapp.com" })
            {
                try
                {
                    foreach (var ip in Dns.GetHostAddresses(host).Where(a => a.AddressFamily == AddressFamily.InterNetwork))
                    {
                        var b = ip.GetAddressBytes();
                        var isCloudflare = b[0] == 162 && b[1] == 159;
                        var isPrivateOrLocal = b[0] == 127 || b[0] == 10 || b[0] == 0 || (b[0] == 192 && b[1] == 168);
                        if (!isCloudflare && !isPrivateOrLocal && !result.Contains(ip.ToString()))
                            result.Add(ip.ToString());
                    }
                }
                catch
                {
                    // çözülemeyen ad: engel IP'si bulunamadı, bilinenlerle devam
                }
            }
            return result;
        }

        private static readonly string[] DiscordDomains =
        {
            "discord.com", "discord.gg", "discordapp.com", "discordapp.net", "discord.media", "discordcdn.com",
            "discord.dev", "discord.new", "discord.gift", "discordstatus.com", "dis.gd", "discord.co"
        };

        // Yalnızca engellenen adlar. rbxcdn.com (Akamai) Türkiye'de engelli değil; DoH ile çözmek İSS'nin
        // yerel önbelleği yerine yurt dışındaki bir CDN düğümüne gönderiyordu (14 Ara 2026 ölçümü, TT).
        internal static readonly string[] RobloxDomains = { "roblox.com", "robloxlabs.com" };

        /// <summary>
        /// Kapsam bilerek dar tutulur: yalnızca Discord (ve isteğe bağlı Roblox) alan adları DoH ile
        /// çözülür ve parçalanmış TLS ile gönderilir. Diğer tüm DNS sorguları sistemin kendi DNS
        /// sunucusuna gider ("local"), TUN'a düşen diğer bağlantılar (aynı engel IP'sine yönlenen
        /// başka siteler, aynı Cloudflare aralığındaki başka siteler) TUN yokmuş gibi doğrudan geçer.
        /// Windows TUN bağdaştırıcısının DNS'ini (172.19.0.2) kullandığı için bu ayrım şart:
        /// aksi halde bilgisayarın tüm DNS'i DoH'a bağımlı olurdu.
        /// </summary>
        internal static string BuildSingBoxTunConfig(IEnumerable<string> dnsBlockIps, bool includeRoblox, string logPath, string strategy = "record", string dohServer = "1.1.1.1")
        {
            var routes = new List<string>(DiscordRanges);
            if (includeRoblox) routes.Add(FakeIpRange);
            routes.AddRange(dnsBlockIps.Select(ip => ip + "/32"));

            var domains = new List<string>(DiscordDomains);
            if (includeRoblox) domains.AddRange(RobloxDomains);
            var targets = domains.ToArray();

            var dnsServers = new List<object>
            {
                new Dictionary<string, object> { ["type"] = "https", ["tag"] = "doh-cf", ["server"] = dohServer },
                new Dictionary<string, object> { ["type"] = "local", ["tag"] = "system" }
            };
            var dnsRules = new List<object>();
            if (includeRoblox)
            {
                dnsServers.Add(new Dictionary<string, object> { ["type"] = "fakeip", ["tag"] = "fakeip", ["inet4_range"] = FakeIpRange });
                dnsRules.Add(new Dictionary<string, object> { ["domain_suffix"] = RobloxDomains, ["query_type"] = new[] { "A" }, ["server"] = "fakeip" });
                // Roblox'un AAAA kaydı yok; İSS'nin sahte IPv6 cevabı TUN'u atlatmasın diye boş cevap.
                dnsRules.Add(new Dictionary<string, object> { ["domain_suffix"] = RobloxDomains, ["query_type"] = new[] { "AAAA" }, ["action"] = "predefined", ["rcode"] = "NOERROR" });
            }
            dnsRules.Add(new Dictionary<string, object> { ["domain_suffix"] = targets, ["server"] = "doh-cf" });

            var config = new Dictionary<string, object>
            {
                ["log"] = new Dictionary<string, object> { ["level"] = "warn", ["output"] = logPath, ["timestamp"] = true },
                ["dns"] = new Dictionary<string, object>
                {
                    ["servers"] = dnsServers.ToArray(),
                    ["rules"] = dnsRules.ToArray(),
                    ["final"] = "system"
                },
                ["inbounds"] = new object[]
                {
                    new Dictionary<string, object>
                    {
                        ["type"] = "tun",
                        ["tag"] = "tun-in",
                        ["interface_name"] = "SplitWire-TUN",
                        ["address"] = new[] { "172.19.0.1/30" },
                        ["mtu"] = 1400,
                        ["auto_route"] = true,
                        ["strict_route"] = false,
                        ["route_address"] = routes.ToArray(),
                        ["stack"] = "gvisor"
                    }
                },
                ["outbounds"] = new object[]
                {
                    new Dictionary<string, object> { ["type"] = "direct", ["tag"] = "direct" }
                },
                ["route"] = new Dictionary<string, object>
                {
                    ["auto_detect_interface"] = true,
                    ["default_domain_resolver"] = "system",
                    ["rules"] = new object[]
                    {
                        new Dictionary<string, object> { ["action"] = "sniff" },
                        new Dictionary<string, object> { ["protocol"] = "dns", ["action"] = "hijack-dns" },
                        new Dictionary<string, object> { ["inbound"] = new[] { "tun-in" }, ["domain_suffix"] = targets, ["action"] = "resolve", ["server"] = "doh-cf", ["strategy"] = "ipv4_only" },
                        BuildFragmentRule(targets, strategy)
                    },
                    ["final"] = "direct"
                }
            };
            return JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>
        /// TLS ClientHello'yu bölme stratejileri, kurulumda bu sırayla denenir:
        ///  - "record": ClientHello birden çok TLS kaydına bölünür (Türk Telekom'da çalışıyor),
        ///  - "segment": ClientHello birden çok TCP parçasına bölünür (kayıt birleştiren DPI'lar için),
        ///  - "both": ikisi birlikte.
        /// Türk Telekom'da "segment" tek başına çalışmıyor; diğer İSS'ler için geri dönüş olarak duruyor.
        /// </summary>
        internal static readonly string[] TunStrategies = { "record", "segment", "both" };

        // TUN içindeki DoH sunucusu adayları (IP ile, çünkü sistem DNS'ine güvenilmiyor). Bazı ağlar
        // (okul/iş yeri, bazı modemler) 1.1.1.1'i engelliyor; o zaman Google'a geçilir.
        // Sorgu yolu: Cloudflare JSON'u /dns-query'de, Google JSON'u /resolve'da veriyor; sing-box
        // her ikisinde de RFC 8484 /dns-query kullanır.
        private static readonly (string Ip, string JsonUrl)[] TunDohCandidates =
        {
            ("1.1.1.1", "https://1.1.1.1/dns-query"),
            ("1.0.0.1", "https://1.0.0.1/dns-query"),
            ("8.8.8.8", "https://8.8.8.8/resolve"),
            ("8.8.4.4", "https://8.8.4.4/resolve")
        };

        /// <summary>discord.com'u Cloudflare adresine çözebilen ilk DoH sunucusu; hiçbiri yoksa 1.1.1.1.</summary>
        internal static async Task<string> SelectTunDohServerAsync(Action<string> log)
        {
            foreach (var (ip, url) in TunDohCandidates)
            {
                var ips = await ResolveDohViaAsync(url, "discord.com", 5);
                if (ips.Any(IsDiscordCloudflareIp))
                {
                    log($"DoH sunucusu: {ip}");
                    return ip;
                }
                log($"DoH sunucusu {ip} kullanılamıyor.");
            }
            log("Hiçbir DoH sunucusuna ulaşılamadı; 1.1.1.1 ile devam ediliyor.");
            return TunDohCandidates[0].Ip;
        }

        private static Dictionary<string, object> BuildFragmentRule(string[] targets, string strategy)
        {
            var rule = new Dictionary<string, object>
            {
                ["inbound"] = new[] { "tun-in" },
                ["domain_suffix"] = targets,
                ["network"] = new[] { "tcp" },
                ["action"] = "route",
                ["outbound"] = "direct"
            };
            if (strategy == "segment" || strategy == "both") rule["tls_fragment"] = true;
            if (strategy != "segment") rule["tls_record_fragment"] = true;
            return rule;
        }

        private static (int ExitCode, string Output) RunHidden(string file, string args, int timeoutMs = 30000)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = ConsoleToolEncoding,
                StandardErrorEncoding = ConsoleToolEncoding,
                RedirectStandardError = true
            };
            using var p = Process.Start(psi);
            if (p == null) return (-1, "start_failed");
            var outTask = p.StandardOutput.ReadToEndAsync();
            var errTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(true); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                return (-1, "timeout");
            }
            return (p.ExitCode, (outTask.Result + "\n" + errTask.Result).Trim());
        }

        internal static bool IsTunTaskInstalled() => RunHidden("schtasks.exe", $"/Query /TN \"{TunTaskName}\"").ExitCode == 0;

        internal static bool IsSingBoxRunning() => Process.GetProcessesByName("sing-box").Length > 0;

        private static void StopSingBox()
        {
            RunHidden("schtasks.exe", $"/End /TN \"{TunTaskName}\"");
            foreach (var p in Process.GetProcessesByName("sing-box"))
            {
                using (p)
                {
                    try { p.Kill(true); p.WaitForExit(5000); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                }
            }
            // Roblox adları için önbellekte kalan sahte (fakeip) adresler TUN kapandıktan sonra kullanılmasın.
            try { RunHidden("ipconfig.exe", "/flushdns", 10000); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
        }

        /// <summary>TLS el sıkışması tamamlanabiliyorsa true (DPI SNI'ye göre kesiyorsa false).</summary>
        internal static async Task<bool> CanReachTlsAsync(string host, int timeoutMs = 8000)
        {
            try
            {
                using var tcp = new TcpClient(AddressFamily.InterNetwork);
                var connect = tcp.ConnectAsync(host, 443);
                if (await Task.WhenAny(connect, Task.Delay(timeoutMs)) != connect || !tcp.Connected) return false;
                using var ssl = new SslStream(tcp.GetStream(), false, (_, _, _, _) => true);
                var auth = ssl.AuthenticateAsClientAsync(host);
                if (await Task.WhenAny(auth, Task.Delay(timeoutMs)) != auth) return false;
                await auth;
                return ssl.IsAuthenticated;
            }
            catch
            {
                return false;
            }
        }

        private void UpdateTunTexts()
        {
            try
            {
                btnTunInstall.Content = LanguageManager.GetText("buttons", "tun_install");
                btnTunRemove.Content = LanguageManager.GetText("buttons", "tun_remove");
                txtTunRoblox.Text = LanguageManager.GetText("ui_texts", "tun_roblox");
                if (txtTunRoblox.Parent is FrameworkElement scopeRow)
                {
                    scopeRow.ToolTip = LanguageManager.GetText("ui_texts", "tooltip_tun_scope");
                    System.Windows.Controls.ToolTipService.SetShowOnDisabled(scopeRow, true);
                }
                tooltipTunInstall.Content = LanguageManager.GetText("ui_texts", "tooltip_tun_install");
                UpdateTunStatus();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TUN metinleri güncellenemedi: {ex.Message}");
            }
        }

        /// <summary>Kurulu yapılandırma Roblox'u (fakeip aralığını) da kapsıyorsa geniş kapsamlıdır.</summary>
        private static bool IsInstalledTunWideScope()
        {
            try
            {
                var config = Path.Combine(GetTunDirectory(), "config.json");
                return File.Exists(config) && File.ReadAllText(config).Contains(FakeIpRange);
            }
            catch
            {
                return false;
            }
        }

        private async Task UpdateTunStatusAsync()
        {
            try
            {
                var snapshot = await Task.Run(() =>
                {
                    var installed = IsTunTaskInstalled();
                    var running = IsSingBoxRunning();
                    var wide = (installed || running) && IsInstalledTunWideScope();
                    return (installed, running, wide);
                });
                ApplyTunStatusToUi(snapshot.installed, snapshot.running, snapshot.wide);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TUN durumu asenkron okunamadı: {ex.Message}");
            }
        }

        private void UpdateTunStatus()
        {
            try
            {
                var installed = IsTunTaskInstalled();
                var running = IsSingBoxRunning();
                var wide = (installed || running) && IsInstalledTunWideScope();
                ApplyTunStatusToUi(installed, running, wide);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TUN durumu okunamadı: {ex.Message}");
            }
        }

        private void ApplyTunStatusToUi(bool installed, bool running, bool wide)
        {
            try
            {
                // Kurulu değilse durum satırı hiç gösterilmez. Kuruluysa hangi kapsamla kurulduğu
                // yazılır (ByeDPI sekmesindeki tarayıcı tünelleme satırı gibi): geniş = yeşil,
                // dar = turuncu. Kapsam anahtarı kurulu TUN'u değiştirmediği için kilitlenir.
                if (installed || running)
                {
                    var key = !installed ? "tun_status_running"
                        : !running ? "tun_status_installed_stopped"
                        : wide ? "tun_status_wide" : "tun_status_narrow";
                    lblTunStatus.Text = LanguageManager.GetText("ui_texts", key);
                    lblTunStatus.Foreground = installed && running
                        ? (wide ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.DarkOrange)
                        : System.Windows.Media.Brushes.DarkOrange;
                    lblTunStatus.Visibility = Visibility.Visible;
                    chkTunRoblox.IsChecked = wide;
                    chkTunRoblox.IsEnabled = false;
                    txtTunRoblox.Opacity = 0.5;
                }
                else
                {
                    lblTunStatus.Visibility = Visibility.Collapsed;
                    chkTunRoblox.IsEnabled = true;
                    txtTunRoblox.Opacity = 1.0;
                }
                btnTunRemove.Visibility = installed || running ? Visibility.Visible : Visibility.Collapsed;
                UpdateTunAdvancedRow(installed, running);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TUN UI güncellenemedi: {ex.Message}");
            }
        }

        /// <summary>Gelişmiş sekmesindeki TUN satırı: diğer hizmetlerle aynı renkler (yeşil/turuncu/kırmızı).</summary>
        private void UpdateTunAdvancedRow(bool installed, bool running)
        {
            if (tunAdvancedStatus == null) return;

            if (installed && running)
            {
                tunAdvancedStatus.Fill = System.Windows.Media.Brushes.Green;
                tunAdvancedStatusText.Text = LanguageManager.GetText("ui_texts", "installed");
            }
            else if (installed)
            {
                tunAdvancedStatus.Fill = System.Windows.Media.Brushes.Orange;
                tunAdvancedStatusText.Text = LanguageManager.GetText("ui_texts", "service_stopped");
            }
            else if (running)
            {
                // Görev yok ama sing-box çalışıyor (yarım kalmış kurulum/kaldırma): kaldırılabilsin
                tunAdvancedStatus.Fill = System.Windows.Media.Brushes.Orange;
                tunAdvancedStatusText.Text = LanguageManager.GetText("ui_texts", "tun_status_running");
            }
            else
            {
                tunAdvancedStatus.Fill = System.Windows.Media.Brushes.Red;
                tunAdvancedStatusText.Text = LanguageManager.GetText("ui_texts", "not_installed");
            }

            btnTunAdvancedRemove.Content = LanguageManager.GetText("buttons", "remove");
            btnTunAdvancedRemove.Visibility = installed || running ? Visibility.Visible : Visibility.Collapsed;

            btnTunAdvancedToggle.Visibility = installed ? Visibility.Visible : Visibility.Collapsed;
            btnTunAdvancedToggle.IsEnabled = true;
            btnTunAdvancedToggle.Content = LanguageManager.GetText("buttons", running ? "service_stop" : "service_start");
            btnTunAdvancedToggle.Tag = running ? "stop" : "start";
        }

        private async void BtnTunAdvancedToggle_Click(object sender, RoutedEventArgs e)
        {
            var start = (btnTunAdvancedToggle.Tag as string) == "start";
            btnTunAdvancedToggle.IsEnabled = false;
            TunLog($"TUN {(start ? "başlatılıyor" : "durduruluyor")} (kullanıcı isteği).");
            try
            {
                await Task.Run(async () =>
                {
                    if (start)
                    {
                        var run = RunHidden("schtasks.exe", $"/Run /TN \"{TunTaskName}\"");
                        TunLog($"Görev başlatma: {run.ExitCode} {run.Output}");
                        for (int i = 0; i < 10 && !IsSingBoxRunning(); i++) await Task.Delay(1000);
                    }
                    else
                    {
                        StopSingBox();
                    }
                });
            }
            catch (Exception ex)
            {
                TunLog($"HATA: {ex.Message}");
            }
            finally
            {
                UpdateTunStatus();
            }
        }

        /// <summary>Tüm sekmelerde aynı pencere genişliği. 8 sekme başlığı ~736 birim tutuyor; 680'de alt kenarda yatay kaydırma çubuğu çıkıyordu.</summary>
        internal const double MainWindowWidth = 780;

        /// <summary>Fiziksel bir bağdaştırıcıda elle girilmiş DNS ya da DoH ayarı var mı?</summary>
        internal static bool HasCustomDnsOrDoh()
        {
            try
            {
                foreach (var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Ethernet &&
                        nic.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211) continue;
                    var guid = nic.Id;
                    foreach (var stack in new[] { "Tcpip", "Tcpip6" })
                    {
                        using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{stack}\Parameters\Interfaces\{guid}");
                        if (k?.GetValue("NameServer") is string ns && ns.Trim().Length > 0) return true;
                    }
                    using var doh = Microsoft.Win32.Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Dnscache\InterfaceSpecificParameters\{guid}\DohInterfaceSettings");
                    if (doh != null && doh.SubKeyCount > 0) return true;
                }
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            return false;
        }

        private async void BtnTunInstall_Click(object sender, RoutedEventArgs e)
        {
            var exe = GetSingBoxExePath();
            if (!File.Exists(exe))
            {
                TunLog($"HATA: sing-box bulunamadı: {exe}");
                System.Windows.MessageBox.Show(LanguageManager.GetText("messages", "tun_singbox_missing"),
                    LanguageManager.GetText("messages", "error"), MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Diğer yöntemlerin kurulumlarıyla aynı kural: önce onay, sonra ortak temizlik (WireSock,
            // GoodbyeDPI, Zapret, Zapret2, ByeDPI, ProxiFyre, Drover kaldırılır, Discord kapatılır).
            // Aksi halde TUN ile başka bir yöntem aynı Discord bağlantısını ikinci kez işler.
            // TUN Discord/Roblox adlarını kendi şifreli DNS'iyle çözer; Windows'ta 1.1.1.1/8.8.8.8 gibi
            // şifreli DNS destekleyen bir sunucu ayarlıysa Chrome/Edge otomatik olarak onun DoH'una geçip
            // TUN'u atlıyor (roblox.com açılmıyor). Bu yüzden DNS/DoH otomatiğe (DHCP) döndürülür ve
            // artık gerekmeyen dnscrypt-proxy kaldırılır. Uyarı yalnızca gerçekten değişecek şeyleri sayar.
            var dnsCustom = HasCustomDnsOrDoh();
            var dnscryptInstalled = IsServiceInstalled("dnscrypt-proxy");
            var confirm = LanguageManager.GetText("messages", "confirm_tun_install");
            var extra = new List<string>();
            if (dnsCustom) extra.Add(LanguageManager.GetText("messages", "tun_confirm_dns_reset"));
            if (dnscryptInstalled) extra.Add(LanguageManager.GetText("messages", "tun_confirm_dnscrypt_remove"));
            if (extra.Count > 0) confirm += "\n\n" + string.Join("\n", extra.Select(x => "• " + x));
            if (System.Windows.MessageBox.Show(confirm,
                    LanguageManager.GetText("messages", "tun_install_title"),
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            var includeRoblox = chkTunRoblox.IsChecked == true;
            ShowLoading(true);
            try
            {
                TunLog("Kurulum öncesi temizlik (diğer yöntemler kaldırılıyor)...");
                var cleaned = await PerformPreSetupCleanupAsync();
                TunLog($"Kurulum öncesi temizlik: {(cleaned ? "tamam" : "hata (devam ediliyor)")}");

                if (dnscryptInstalled)
                {
                    await Task.Run(() =>
                    {
                        RunHidden("sc.exe", "stop dnscrypt-proxy", 15000);
                        var dnscryptExe = Path.Combine(GetLocalAppDataDnscryptProxyPath(), "dnscrypt-proxy.exe");
                        if (File.Exists(dnscryptExe)) RunHidden(dnscryptExe, "-service uninstall", 20000);
                        if (IsServiceInstalled("dnscrypt-proxy")) RunHidden("sc.exe", "delete dnscrypt-proxy", 15000);
                    });
                    TunLog($"dnscrypt-proxy kaldırıldı: {!IsServiceInstalled("dnscrypt-proxy")}");
                }
                if (dnsCustom || dnscryptInstalled)
                {
                    var reset = await ResetModernDNSSettingsAsync();
                    TunLog($"DNS ve DoH otomatiğe (DHCP) döndürüldü: {reset}");
                }

                var logsDir = GetAppDataLogsDirectory();
                ProgressStep("tun_install");
                var ok = await InstallTunCoreAsync(exe, includeRoblox, logsDir, TunLog);

                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", ok ? "tun_install_success" : "tun_install_failed"),
                    LanguageManager.GetText("messages", ok ? "success" : "error"),
                    MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                TunLog($"HATA: {ex}");
                System.Windows.MessageBox.Show(LanguageManager.GetText("messages", "tun_install_failed"),
                    LanguageManager.GetText("messages", "error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ShowLoading(false);
                UpdateTunStatus();
            }
        }

        /// <summary>TUN kurulumunun arayüzden bağımsız kısmı (testlerden de çağrılabilir).</summary>
        internal static Task<bool> InstallTunCoreAsync(string exe, bool includeRoblox, string logsDir, Action<string> log) =>
            InstallTunCoreAsync(exe, includeRoblox, logsDir, log, TunStrategies);

        /// <summary>
        /// Stratejileri sırayla dener: yapılandırmayı yazar, sing-box'ı başlatır ve discord.com'a TLS
        /// bağlantısı kurulabiliyor mu bakar. İlk çalışan strateji kalıcı olur (açılış görevi aynı
        /// config.json'u kullanır). Hiçbiri çalışmazsa ilk stratejiye dönülür ve false döner.
        /// </summary>
        internal static Task<bool> InstallTunCoreAsync(string exe, bool includeRoblox, string logsDir, Action<string> log, string[] strategies) => Task.Run(async () =>
        {
            log("TUN kurulumu başlatıldı.");
            StopSingBox();

            var dir = GetTunDirectory();
            var configPath = Path.Combine(dir, "config.json");
            var singBoxLog = Path.Combine(logsDir, "sing-box.log");
            var blockIps = DetectDnsBlockIps();
            log($"DNS engel IP'leri: {string.Join(", ", blockIps)}; Roblox: {includeRoblox}");
            var doh = await SelectTunDohServerAsync(log);

            bool taskCreated = false;
            foreach (var strategy in strategies)
            {
                if (IsSingBoxRunning()) StopSingBox();
                File.WriteAllText(configPath, BuildSingBoxTunConfig(blockIps, includeRoblox, singBoxLog, strategy, doh));

                var check = RunHidden(exe, $"check -c \"{configPath}\"");
                if (check.ExitCode != 0)
                {
                    log($"HATA: yapılandırma geçersiz ({strategy}): {check.Output}");
                    return false;
                }

                if (!taskCreated)
                {
                    if (!CreateTunTask(exe, configPath, dir, log)) return false;
                    taskCreated = true;
                }

                if (!await StartTunAndWaitAsync(log)) return false;

                await Task.Delay(3000);
                var reachable = await CanReachTlsAsync("discord.com");
                log($"discord.com TLS testi ({strategy}): {(reachable ? "başarılı" : "başarısız")}");
                if (reachable) return true;
            }

            // Hiçbiri çalışmadı: varsayılan stratejiyle kurulu bırak (ör. geçici bir ağ sorunu olabilir).
            if (strategies.Length > 1 && strategies[^1] != strategies[0])
            {
                StopSingBox();
                File.WriteAllText(configPath, BuildSingBoxTunConfig(blockIps, includeRoblox, singBoxLog, strategies[0], doh));
                await StartTunAndWaitAsync(log);
                log($"Hiçbir strateji çalışmadı; '{strategies[0]}' ile kurulu bırakıldı.");
            }
            return false;
        });

        private static bool CreateTunTask(string exe, string configPath, string dir, Action<string> log)
        {
            // Açılışta SYSTEM olarak başlayan görev (sing-box bir Windows hizmeti gibi davranamıyor).
            var tr = $"\\\"{exe}\\\" run -c \\\"{configPath}\\\" -D \\\"{dir}\\\"";
            var create = RunHidden("schtasks.exe", $"/Create /TN \"{TunTaskName}\" /SC ONSTART /RU SYSTEM /RL HIGHEST /F /TR \"{tr}\"");
            log($"Görev oluşturma: {create.ExitCode} {create.Output}");
            if (create.ExitCode != 0) return false;

            // Pil ve "en fazla 72 saat çalış" sınırlarını kaldır, çökerse yeniden başlat.
            var settings = RunHidden("powershell.exe", "-NoProfile -Command \"$s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit 0 -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1); " +
                $"Set-ScheduledTask -TaskName '{TunTaskName}' -Settings $s | Out-Null\"", 60000);
            log($"Görev ayarları: {settings.ExitCode}");
            return true;
        }

        private static async Task<bool> StartTunAndWaitAsync(Action<string> log)
        {
            var run = RunHidden("schtasks.exe", $"/Run /TN \"{TunTaskName}\"");
            log($"Görev başlatma: {run.ExitCode} {run.Output}");

            for (int i = 0; i < 10 && !IsSingBoxRunning(); i++) await Task.Delay(1000);
            if (!IsSingBoxRunning())
            {
                log("HATA: sing-box başlamadı. sing-box.log dosyasına bakın.");
                return false;
            }
            return true;
        }

        private async void BtnTunRemove_Click(object sender, RoutedEventArgs e)
        {
            ShowLoading(true);
            try
            {
                await Task.Run(() => RemoveTun());
            }
            finally
            {
                ShowLoading(false);
                UpdateTunStatus();
            }
        }

        /// <summary>Görevi siler ve sing-box'ı durdurur. Kaldırma/temizlik akışlarından da çağrılır.</summary>
        internal static void RemoveTunCore(Action<string> log)
        {
            StopSingBox();
            var del = RunHidden("schtasks.exe", $"/Delete /TN \"{TunTaskName}\" /F");
            log($"TUN kaldırıldı (görev silme: {del.ExitCode}).");
        }

        internal void RemoveTun()
        {
            ProgressStep("service_remove", "TUN");
            RemoveTunCore(TunLog);
        }
    }
}
