#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace SplitWireTurkey
{
    /// <summary>
    /// #212: Onarım sekmesindeki "Discord Bağlantısını Test Et". Hiçbir sistem ayarını
    /// değiştirmez. Sistem DNS'inin cevabını DoH (Cloudflare/Google) ile karşılaştırır, gerçek
    /// IP'ye TLS el sıkışmasını dener (DPI sıfırlıyor mu?), çalışan atlatma yöntemlerini listeler
    /// ve sonuca göre ne yapılması gerektiğini söyler.
    /// </summary>
    public partial class MainWindow
    {
        internal enum TlsResult { Ok, Reset, Timeout, Error }

        internal sealed record HostDiagnosis(string Host, string[] SystemIps, string[] DohIps, bool DnsPoisoned, TlsResult Tls, TlsResult Effective,
            string[] SystemIpv6, bool Ipv6Poisoned);

        private static readonly string[] DiagnosedHosts = { "discord.com", "updates.discord.com", "gateway.discord.gg" };
        private const string RobloxDiagnosedHost = "www.roblox.com";

        private static bool IsDiscordCloudflareIp(string ip) =>
            IPAddress.TryParse(ip, out var a) && a.AddressFamily == AddressFamily.InterNetwork &&
            a.GetAddressBytes() is var b && b[0] == 162 && b[1] == 159;

        /// <summary>
        /// Discord'un IPv6 (AAAA) kaydı yok; olursa Cloudflare'in 2606:4700::/32 bloğunda olur.
        /// Bu blok dışındaki her IPv6 cevabı İSS'nin engel sayfasıdır (Türk Telekom: 2a01:358:4014:a00::3).
        /// </summary>
        internal static bool IsFakeDiscordIpv6(string ip) =>
            IPAddress.TryParse(ip, out var a) && a.AddressFamily == AddressFamily.InterNetworkV6 &&
            a.GetAddressBytes() is var b && !(b[0] == 0x26 && b[1] == 0x06 && b[2] == 0x47 && b[3] == 0x00);

        /// <summary>Sistem DNS'inin IPv4 ve IPv6 cevapları (ayrı ayrı).</summary>
        internal static async Task<(string[] V4, string[] V6)> ResolveSystemAsync(string host)
        {
            try
            {
                var all = await Dns.GetHostAddressesAsync(host);
                return (all.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()).ToArray(),
                        all.Where(a => a.AddressFamily == AddressFamily.InterNetworkV6).Select(a => a.ToString()).ToArray());
            }
            catch
            {
                return (Array.Empty<string>(), Array.Empty<string>());
            }
        }

        private static async Task<bool> CanConnectAsync(string ip, int timeoutMs = 3000)
        {
            try
            {
                var addr = IPAddress.Parse(ip);
                using var tcp = new TcpClient(addr.AddressFamily);
                using var cts = new System.Threading.CancellationTokenSource(timeoutMs);
                await tcp.ConnectAsync(addr, 443, cts.Token);
                return tcp.Connected;
            }
            catch
            {
                return false;
            }
        }

        internal static async Task<string[]> ResolveDohAsync(string host)
        {
            foreach (var server in new[] { "https://1.1.1.1/dns-query", "https://8.8.8.8/resolve" })
            {
                var ips = await ResolveDohViaAsync(server, host);
                if (ips.Length > 0) return ips;
            }
            return Array.Empty<string>();
        }

        /// <summary>Tek bir DoH sunucusuna JSON sorgusu; cevap yoksa ya da hata olursa boş dizi.</summary>
        internal static async Task<string[]> ResolveDohViaAsync(string serverUrl, string host, int timeoutSeconds = 8)
        {
            try
            {
                using var handler = new HttpClientHandler { UseProxy = false };
                using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
                using var req = new HttpRequestMessage(HttpMethod.Get, $"{serverUrl}?name={Uri.EscapeDataString(host)}&type=A");
                req.Headers.Accept.ParseAdd("application/dns-json");
                using var resp = await http.SendAsync(req);
                if (!resp.IsSuccessStatusCode) return Array.Empty<string>();
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                if (!doc.RootElement.TryGetProperty("Answer", out var answers)) return Array.Empty<string>();
                return answers.EnumerateArray()
                    .Where(a => a.TryGetProperty("type", out var t) && t.GetInt32() == 1)
                    .Select(a => a.GetProperty("data").GetString() ?? "")
                    .Where(x => x.Length > 0).ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        /// <summary>TLS el sıkışmasını verilen IP'ye, SNI = host olacak şekilde dener.</summary>
        internal static async Task<TlsResult> TestTlsAsync(string host, string ip, int timeoutMs = 8000, bool validateCertificate = false)
        {
            try
            {
                var addr = IPAddress.Parse(ip);
                using var tcp = new TcpClient(addr.AddressFamily);
                using var connectCts = new System.Threading.CancellationTokenSource(timeoutMs);
                await tcp.ConnectAsync(addr, 443, connectCts.Token);
                using var ssl = new SslStream(tcp.GetStream(), false, (_, _, _, errors) => !validateCertificate || errors == SslPolicyErrors.None);
                using var authCts = new System.Threading.CancellationTokenSource(timeoutMs);
                await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = host }, authCts.Token);
                return ssl.IsAuthenticated ? TlsResult.Ok : TlsResult.Error;
            }
            catch (OperationCanceledException)
            {
                return TlsResult.Timeout;
            }
            catch (Exception ex) when (IsReset(ex))
            {
                return TlsResult.Reset;
            }
            catch
            {
                return TlsResult.Error;
            }
        }

        private static bool IsReset(Exception? ex)
        {
            for (; ex != null; ex = ex.InnerException)
            {
                if (ex is SocketException se && (se.SocketErrorCode == SocketError.ConnectionReset || se.SocketErrorCode == SocketError.ConnectionAborted))
                    return true;
                // SslStream karşı taraf bağlantıyı kapatınca "0 bayt okundu" ile IOException verir.
                if (ex is IOException && ex.InnerException == null && ex.Message.Contains("0 bytes", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        internal static Task<HostDiagnosis> DiagnoseHostAsync(string host) =>
            DiagnoseHostAsync(host, IsDiscordCloudflareIp, IsFakeDiscordIpv6);

        /// <summary>
        /// Roblox'un adresleri 128.116.0.0/16 bloğunda (Roblox AS22697). TUN yöntemi Roblox adlarını
        /// 198.18.0.0/15 aralığından sahte (fakeip) adreslere çözer; bu adresler de TUN'a gittiği için doğrudur.
        /// </summary>
        internal static bool IsRobloxIp(string ip) =>
            IPAddress.TryParse(ip, out var a) && a.AddressFamily == AddressFamily.InterNetwork &&
            a.GetAddressBytes() is var b && ((b[0] == 128 && b[1] == 116) || (b[0] == 198 && (b[1] & 0xFE) == 18));

        /// <summary>Roblox'un web/API adlarının AAAA kaydı yok; her IPv6 cevabı İSS'nin engel sayfasıdır.</summary>
        internal static bool IsFakeRobloxIpv6(string ip) =>
            IPAddress.TryParse(ip, out var a) && a.AddressFamily == AddressFamily.InterNetworkV6;

        internal static async Task<HostDiagnosis> DiagnoseHostAsync(string host, Func<string, bool> isGenuineIpv4, Func<string, bool> isFakeIpv6)
        {
            var (systemIps, systemIpv6) = await ResolveSystemAsync(host);

            var dohIps = await ResolveDohAsync(host);
            var poisoned = systemIps.Length > 0 && systemIps.All(ip => !isGenuineIpv4(ip));
            var target = dohIps.FirstOrDefault(isGenuineIpv4) ?? systemIps.FirstOrDefault(isGenuineIpv4);
            var tls = target == null ? TlsResult.Error : await TestTlsAsync(host, target);
            // Uygulamaların gerçekte izlediği yol: sistem DNS'inin verdiği adres, sertifika doğrulamalı.
            // TUN çalışıyorsa sahte adres de doğru sunucuya ulaşır; engel sayfası doğrulamadan geçemez.
            var effective = systemIps.Length == 0 ? TlsResult.Error : await TestTlsAsync(host, systemIps[0], validateCertificate: true);
            // Uygulamalar (Discord/Chromium) IPv6 adresine bağlanabiliyorsa onu tercih eder ve sertifika
            // hatasında IPv4'e dönmez. Bu yüzden IPv6'ya bağlanılabiliyorsa asıl yol odur.
            var poisoned6 = systemIpv6.Any(isFakeIpv6);
            if (systemIpv6.Length > 0 && await CanConnectAsync(systemIpv6[0]))
                effective = await TestTlsAsync(host, systemIpv6[0], validateCertificate: true);
            return new HostDiagnosis(host, systemIps, dohIps, poisoned, tls, effective, systemIpv6, poisoned6);
        }

        // Elle girilen yaygın genel çözümleyiciler (şifresiz). Türk Telekom engelli adlar için bunlara
        // giden düz DNS sorgularını düşürüyor; ayrıca yalnızca IPv4 değiştirildiyse Windows modemin
        // IPv6 DNS'ini kullanmaya devam ediyor. İkisinde de "DNS'i değiştirdim ama olmadı" durumu çıkar.
        private static readonly string[] PublicResolvers =
        {
            "1.1.1.1", "1.0.0.1", "8.8.8.8", "8.8.4.4", "9.9.9.9", "149.112.112.112",
            "208.67.222.222", "208.67.220.220", "94.140.14.14", "94.140.15.15", "76.76.2.0", "76.76.10.0"
        };

        private static string[] GetSystemDnsServers() => GetSystemDnsServers(AddressFamily.InterNetwork);

        private static string[] GetSystemDnsServers(AddressFamily family)
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .SelectMany(n => n.GetIPProperties().DnsAddresses)
                    .Where(a => a.AddressFamily == family)
                    .Select(a => a.ToString()).Distinct().ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        private static List<string> GetRunningBypassMethods()
        {
            var running = new List<string>();
            var services = new (string Name, string Label)[]
            {
                ("zapret", "Zapret"), ("zapret2", "Zapret2"), ("GoodbyeDPI", "GoodbyeDPI"),
                ("ByeDPI", "ByeDPI"), ("ProxiFyreService", "ProxiFyre"), ("dnscrypt-proxy", "DNSCrypt-Proxy"),
                ("WireSockConnectService", "WireSock")
            };
            foreach (var (name, label) in services)
            {
                try
                {
                    var q = RunHidden("sc.exe", $"query \"{name}\"", 10000);
                    if (q.ExitCode == 0 && q.Output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase)) running.Add(label);
                }
                catch
                {
                    // hizmet yok
                }
            }
            if (IsAnyProcessRunning("sing-box")) running.Add("TUN (sing-box)");
            return running;
        }

        private string Diag(string key) => LanguageManager.GetText("diagnostics", key);

        private string DescribeTls(TlsResult r) => r switch
        {
            TlsResult.Ok => Diag("tls_ok"),
            TlsResult.Reset => Diag("tls_reset"),
            TlsResult.Timeout => Diag("tls_timeout"),
            _ => Diag("tls_error")
        };

        private async void BtnDiscordConnectionTest_Click(object sender, RoutedEventArgs e)
        {
            ShowLoading(true);
            string report;
            try
            {
                var robloxTask = DiagnoseHostAsync(RobloxDiagnosedHost, IsRobloxIp, IsFakeRobloxIpv6);
                var results = await Task.WhenAll(DiagnosedHosts.Select(h => DiagnoseHostAsync(h)));
                var roblox = await robloxTask;
                var dnsServers = GetSystemDnsServers();
                var dnsServers6 = GetSystemDnsServers(AddressFamily.InterNetworkV6).Where(a => !a.StartsWith("fec0:", StringComparison.OrdinalIgnoreCase)).ToArray();
                var running = await Task.Run(GetRunningBypassMethods);

                var sb = new StringBuilder();
                sb.AppendLine(string.Format(Diag("dns_servers"), dnsServers.Length > 0 ? string.Join(", ", dnsServers) : "-")
                    + (dnsServers6.Length > 0 ? "  |  IPv6: " + string.Join(", ", dnsServers6) : ""));
                sb.AppendLine();
                void AppendHost(HostDiagnosis r)
                {
                    var sys = r.SystemIps.Length > 0 ? r.SystemIps[0] : Diag("not_resolved");
                    var dnsState = r.SystemIps.Length == 0 ? Diag("dns_failed") : r.DnsPoisoned ? Diag("dns_poisoned") : Diag("dns_ok");
                    sb.AppendLine($"{r.Host}");
                    sb.AppendLine($"   DNS: {sys} ({dnsState})" + (r.DohIps.Length > 0 ? $"  |  DoH: {r.DohIps[0]}" : ""));
                    if (r.SystemIpv6.Length > 0)
                        sb.AppendLine($"   IPv6 DNS: {r.SystemIpv6[0]} ({(r.Ipv6Poisoned ? Diag("dns_poisoned") : Diag("dns_ok"))})");
                    sb.AppendLine($"   TLS: {DescribeTls(r.Tls)}");
                    sb.AppendLine($"   {Diag("effective")}: {DescribeTls(r.Effective)}");
                }
                foreach (var r in results) AppendHost(r);
                sb.AppendLine();
                sb.AppendLine(string.Format(Diag("running_methods"), running.Count > 0 ? string.Join(", ", running) : Diag("none")));
                sb.AppendLine();
                sb.AppendLine(Diag("advice_header"));

                var dns4Bad = results.Any(r => r.DnsPoisoned || r.SystemIps.Length == 0);
                var dns6Bad = results.Any(r => r.Ipv6Poisoned);
                var dnsBad = dns4Bad || dns6Bad;
                var manualPublicDns = dnsServers.Length > 0 && dnsServers.All(s => PublicResolvers.Contains(s));
                var tlsBad = results.Any(r => r.Tls != TlsResult.Ok);
                var dohFailed = results.All(r => r.DohIps.Length == 0);
                var effectiveOk = results.All(r => r.Effective == TlsResult.Ok);
                if (effectiveOk) sb.AppendLine(Diag("advice_ok"));
                else if (dohFailed && tlsBad) sb.AppendLine(Diag("advice_no_doh"));
                else if ((dns6Bad && !dns4Bad) || (dnsBad && manualPublicDns)) sb.AppendLine(Diag("advice_manual_dns"));
                else if (dnsBad && tlsBad) sb.AppendLine(Diag("advice_both"));
                else if (dnsBad) sb.AppendLine(Diag("advice_dns_only"));
                else if (tlsBad) sb.AppendLine(Diag("advice_dpi_only"));
                else sb.AppendLine(Diag("advice_dpi_only"));

                // Roblox ayrı değerlendirilir; Discord önerisini etkilemez.
                sb.AppendLine();
                sb.AppendLine(Diag("roblox_header"));
                AppendHost(roblox);
                sb.AppendLine(roblox.Effective == TlsResult.Ok ? Diag("roblox_ok")
                    : roblox.DohIps.Length == 0 && roblox.Tls != TlsResult.Ok ? Diag("advice_no_doh")
                    : Diag("roblox_blocked"));

                report = sb.ToString();
                AppendLogSafe(Path.Combine(GetAppDataLogsDirectory(), "discord_test.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{report}\n");
            }
            catch (Exception ex)
            {
                report = ex.Message;
            }
            finally
            {
                ShowLoading(false);
            }

            System.Windows.MessageBox.Show(report, Diag("title"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void UpdateDiscordConnectionTestTexts()
        {
            try
            {
                btnDiscordConnectionTest.Content = LanguageManager.GetText("buttons", "discord_connection_test");
                tooltipDiscordConnectionTest.Content = LanguageManager.GetText("ui_texts", "tooltip_discord_connection_test");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Bağlantı testi metinleri güncellenemedi: {ex.Message}");
            }
        }
    }
}
