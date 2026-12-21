#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// Zapret / Zapret2 / GoodbyeDPI otomatik kurulumu.
    ///
    /// Amaç: hiçbir şey bilmeyen bir kullanıcı, hangi İSS'de olursa olsun düğmeye basınca
    /// Discord ve Roblox'a erişen ayar bulunup kalıcı hizmet olarak kurulsun.
    ///
    /// Akış (en fazla 30 dakika):
    ///  1. Diğer yöntemler kaldırılır (ortak kurulum öncesi temizlik).
    ///  2. Hiçbir atlatma olmadan erişim denenir. Erişim varsa hiçbir şey kurulmaz.
    ///  3. "DNS ve DoH ayarlarını her kurulumda gerçekleştir" açıksa DNS ayarlanır (önceki hali
    ///     saklanır). Yalnızca DNS ile erişim sağlanıyorsa hizmet kurulmaz.
    ///  4. Aday ayarlar sırayla GERÇEK hizmet olarak kurulur ve her birinde Discord + Roblox'a
    ///     HTTPS ile (sistem DNS'i, sertifika doğrulamalı) erişim iki tur üst üste denenir.
    ///     Adaylar: hazır ayarlar ve kullanıcı profilleri, ardından (Zapret/Zapret2) blockcheck'in
    ///     bulduğu stratejiler. Kurulan şey test edilen şeyin ta kendisidir.
    ///  5. Çalışan ilk ayar kurulu bırakılır. Hiçbiri çalışmazsa hizmet kalmaz ve DNS/DoH ayarları
    ///     kurulumdan önceki haline döndürülür; zorla bir ayar uygulanmaz.
    /// </summary>
    public partial class MainWindow
    {
        internal enum AutoEngine { Zapret, Zapret2, GoodbyeDPI }

        internal sealed record AutoCandidate(string Name, string Parameters);

        internal static readonly TimeSpan AutoSetupBudget = TimeSpan.FromMinutes(30);

        /// <summary>Discord istemcisinin açılırken kullandığı adlar + Roblox.</summary>
        internal static readonly string[] AutoSetupProbeHosts =
        {
            "discord.com", "gateway.discord.gg", "cdn.discordapp.com", "updates.discord.com", "www.roblox.com"
        };

        private bool _autoSetupRunning;

        /// <summary>Otomatik host listesine baştan eklenen alan adları (alt alan adları dahil eşleşir).</summary>
        internal static readonly string[] AutoHostlistSeed =
        {
            "discord.com", "discord.gg", "discordapp.com", "discordapp.net", "discord.media", "discordcdn.com",
            "discord.dev", "discord.gift", "discordstatus.com", "dis.gd",
            "roblox.com", "rbxcdn.com", "robloxlabs.com", "rbx.com"
        };

        /// <summary>Listede olmayan hedef alan adlarını ekler; kullanıcının ve winws'in eklediklerine dokunmaz.</summary>
        internal void SeedAutoHostlist(string path, string logPath)
        {
            try
            {
                var existing = File.Exists(path)
                    ? new HashSet<string>(File.ReadAllLines(path).Select(l => l.Trim().ToLowerInvariant()).Where(l => l.Length > 0))
                    : new HashSet<string>();
                var missing = AutoHostlistSeed.Where(d => !existing.Contains(d)).ToList();
                if (missing.Count == 0) return;
                var prefix = File.Exists(path) && new FileInfo(path).Length > 0 && !File.ReadAllText(path).EndsWith("\n") ? "\n" : "";
                File.AppendAllText(path, prefix + string.Join("\n", missing) + "\n");
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Otomatik host listesine eklendi: {string.Join(", ", missing)}\n");
            }
            catch (Exception ex)
            {
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Otomatik host listesi hazırlanamadı: {ex.Message}\n");
            }
        }

        private void BtnGoodbyeDPIAutoInstall_Click(object sender, RoutedEventArgs e) => _ = RunAutoSetupAsync(AutoEngine.GoodbyeDPI);

        private string AutoText(string key) => LanguageManager.GetText("auto_setup", key);

        private string GetAutoSetupLogPath(AutoEngine engine) => engine switch
        {
            AutoEngine.Zapret => GetZapretLogPath(),
            AutoEngine.Zapret2 => GetZapret2LogPath(),
            _ => GetGoodbyeDPILogPath()
        };

        private static string EngineServiceName(AutoEngine engine) => engine switch
        {
            AutoEngine.Zapret => "zapret",
            AutoEngine.Zapret2 => "zapret2",
            _ => "GoodbyeDPI"
        };

        private static string EngineDisplayName(AutoEngine engine) => engine switch
        {
            AutoEngine.Zapret => "Zapret",
            AutoEngine.Zapret2 => "Zapret2",
            _ => "GoodbyeDPI"
        };

        private void SetLoadingStatus(string text)
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    if (loadingText != null) loadingText.Text = text;
                });
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
        }

        private static bool IsAnyProcessRunning(params string[] names)
        {
            foreach (var name in names)
            {
                var procs = Process.GetProcessesByName(name);
                var found = procs.Length > 0;
                foreach (var p in procs) p.Dispose();
                if (found) return true;
            }
            return false;
        }

        /// <summary>Otomatik kurulumun tamamı. Onay sorusu dahil; hiçbir istisna dışarı sızmaz.</summary>
        internal async Task RunAutoSetupAsync(AutoEngine engine)
        {
            if (_autoSetupRunning) return;
            _autoSetupRunning = true;

            var title = AutoText("title").Replace("{0}", EngineDisplayName(engine));
            var message = AutoText("confirm").Replace("{0}", EngineDisplayName(engine));
            if (IsAnyProcessRunning("avp", "avpui"))
                message += LanguageManager.GetText("messages", "kaspersky_av_warning");

            if (System.Windows.MessageBox.Show(this, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                _autoSetupRunning = false;
                return;
            }

            ShowLoading(true);
            var log = GetAutoSetupLogPath(engine);
            void L(string m) => AppendLogSafe(log, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [Otomatik] {m}\n");

            var state = new AutoSetupState();
            string? resultKey;
            string? resultDetail = null;

            try
            {
                resultKey = await RunAutoSetupCoreAsync(engine, state, L);
                if (resultKey == "result_success") resultDetail = state.Winner?.Name;
            }
            catch (Exception ex)
            {
                L($"HATA: {ex.Message}");
                resultKey = "result_error";
                resultDetail = ex.Message;
                state.Winner = null;
            }
            finally
            {
                if (state.Winner == null && !state.KeepDns)
                {
                    try
                    {
                        // Hiçbir şey zorla bırakılmaz: test hizmeti kaldırılır, DNS geri yüklenir.
                        SetLoadingStatus(AutoText("status_restore"));
                        await RemoveEngineServiceAsync(engine, L);
                        if (state.DnsSnapshot != null)
                            await Task.Run(() => RestoreDnsSnapshot(state.DnsSnapshot, L));
                    }
                    catch (Exception rollbackEx)
                    {
                        L($"Geri alma sırasında hata: {rollbackEx.Message}");
                    }
                }

                ShowLoading(false);
                _autoSetupRunning = false;
                _ = CheckAllServices();
            }

            if (resultKey != null) ShowAutoSetupResult(engine, resultKey, resultDetail);
        }

        private sealed class AutoSetupState
        {
            public DnsSnapshot? DnsSnapshot;
            public AutoCandidate? Winner;
            /// <summary>Yalnızca DNS ile erişim sağlandıysa DNS ayarı korunur.</summary>
            public bool KeepDns;
        }

        /// <summary>Sonuç mesaj anahtarını döndürür (null: mesaj zaten gösterildi).</summary>
        private async Task<string?> RunAutoSetupCoreAsync(AutoEngine engine, AutoSetupState state, Action<string> L)
        {
            var deadline = DateTime.Now + AutoSetupBudget;
            L($"{EngineDisplayName(engine)} otomatik kurulum başladı. Süre sınırı: {AutoSetupBudget.TotalMinutes} dakika.");

            // 1) Diğer yöntemleri kaldır (çakışmasın ve ölçüm temiz olsun)
            SetLoadingStatus(AutoText("status_cleanup"));
            var cleaned = await PerformPreSetupCleanupAsync();
            L($"Kurulum öncesi temizlik: {(cleaned ? "tamam" : "uyarılarla bitti")}.");

            // Erişim testi bu uygulamanın kendi bağlantılarıyla yapılır. "Sadece Discord uygulaması"
            // (Zapret2) ve otomatik host listesi (Zapret) atlatmayı test bağlantılarına uygulamaz ya da
            // ilk bağlantılarda uygulamaz; çalışan ayar yanlışlıkla "çalışmıyor" sayılırdı. Otomatik
            // kurulum test edilen ayarın aynısını kurduğu için bu seçenekler kapatılır.
            Dispatcher.Invoke(() =>
            {
                if (engine == AutoEngine.Zapret2 && chkZapret2DiscordOnly.IsChecked == true)
                {
                    chkZapret2DiscordOnly.IsChecked = false;
                    L("'Sadece Discord uygulaması' seçeneği otomatik kurulum için kapatıldı.");
                }
                if (engine == AutoEngine.Zapret && chkZapretAutoHostlist.IsChecked == true)
                {
                    chkZapretAutoHostlist.IsChecked = false;
                    L("'Otomatik host listesi' seçeneği otomatik kurulum için kapatıldı.");
                }
            });

            // 2) Motor dosyaları
            if (!await EnsureEngineFilesAsync(engine))
            {
                L("Motor dosyaları hazırlanamadı, kurulum durduruldu.");
                return null; // Ensure* kendi mesajını gösterdi
            }

            // 3) Atlatma olmadan erişim var mı?
            SetLoadingStatus(AutoText("status_precheck"));
            if (await CheckTargetAccessAsync(L, "atlatma yok"))
            {
                L("Atlatma olmadan erişim var. Hizmet kurulmadı.");
                return "result_not_blocked";
            }

            // 4) DNS (anahtar açıksa). Önceki hali saklanır.
            if (Dispatcher.Invoke(() => chkAutoDNSChange.IsChecked == true))
            {
                SetLoadingStatus(AutoText("status_dns"));
                state.DnsSnapshot = await Task.Run(() => CaptureDnsSnapshot(L));
                var dnsOk = await SetModernDNSSettingsAsync();
                L($"DNS ayarları uygulandı (sonuç: {dnsOk}).");
                if (await CheckTargetAccessAsync(L, "yalnızca DNS"))
                {
                    L("Yalnızca DNS ayarı ile erişim sağlandı. Hizmet kurulmasına gerek yok.");
                    state.KeepDns = true;
                    return "result_dns_only";
                }
            }
            else
            {
                L("DNS ayarları atlandı (anahtar kapalı).");
            }

            // 5) Hazır ayarlar ve kullanıcı profilleri
            var tried = new HashSet<string>(StringComparer.Ordinal);
            var presets = GetAutoSetupPresetCandidates(engine);
            L($"{presets.Count} hazır ayar denenecek.");
            state.Winner = await TryCandidatesAsync(engine, presets, tried, deadline, L);

            // 6) Blockcheck (yalnızca Zapret/Zapret2), kalan süre içinde
            if (state.Winner == null && engine != AutoEngine.GoodbyeDPI && DateTime.Now < deadline - TimeSpan.FromMinutes(4))
            {
                SetLoadingStatus(AutoText("status_blockcheck"));
                var found = await RunBlockcheckForCandidatesAsync(engine, deadline - TimeSpan.FromMinutes(3), L);
                L($"Blockcheck {found.Count} aday strateji buldu.");
                if (engine == AutoEngine.Zapret2 && found.Count > 0)
                    AddZapret2BlockcheckPresets(found.Select(c => c.Parameters).ToList());
                state.Winner = await TryCandidatesAsync(engine, found, tried, deadline, L);
            }

            if (state.Winner == null)
            {
                L(DateTime.Now >= deadline ? "Süre doldu, çalışan ayar bulunamadı." : "Çalışan ayar bulunamadı.");
                return "result_none";
            }

            L($"ÇALIŞAN AYAR KURULDU: {state.Winner.Name} -> {state.Winner.Parameters}");
            await AfterAutoSetupSuccessAsync(engine, state.Winner);
            return "result_success";
        }

        private void ShowAutoSetupResult(AutoEngine engine, string key, string? detail)
        {
            var name = EngineDisplayName(engine);
            var text = AutoText(key).Replace("{0}", name).Replace("{1}", detail ?? "");
            var icon = key == "result_success" || key == "result_not_blocked" || key == "result_dns_only"
                ? MessageBoxImage.Information
                : key == "result_none" ? MessageBoxImage.Warning : MessageBoxImage.Error;
            System.Windows.MessageBox.Show(text, AutoText("title").Replace("{0}", name), MessageBoxButton.OK, icon);
        }

        // ------------------------------------------------------------------
        // Erişim testi
        // ------------------------------------------------------------------

        /// <summary>
        /// Discord ve Roblox adlarına HTTPS isteği atar (sistem DNS'i, sertifika doğrulamalı,
        /// vekil sunucu yok). Herhangi bir HTTP yanıtı alınması erişim demektir; bağlantı
        /// sıfırlanması, zaman aşımı ya da sertifika hatası (zehirli DNS) erişim yok demektir.
        /// Kararlılık için başarılı turdan sonra bir tur daha istenir.
        /// </summary>
        internal async Task<bool> CheckTargetAccessAsync(Action<string> log, string label)
        {
            var first = await ProbeAllAsync();
            if (!first.Ok)
            {
                await Task.Delay(2000);
                first = await ProbeAllAsync();
            }
            log($"Erişim testi ({label}): {first.Summary}");
            if (!first.Ok) return false;

            await Task.Delay(1500);
            var second = await ProbeAllAsync();
            log($"Erişim testi ({label}) doğrulama turu: {second.Summary}");
            return second.Ok;
        }

        private static async Task<(bool Ok, string Summary)> ProbeAllAsync()
        {
            var results = await Task.WhenAll(AutoSetupProbeHosts.Select(ProbeHttpsAsync));
            var ok = results.All(r => r.Ok);
            var summary = string.Join(", ", results.Select(r => $"{r.Host}={(r.Ok ? "OK" : r.Detail)}"));
            return (ok, summary);
        }

        private static async Task<(string Host, bool Ok, string Detail)> ProbeHttpsAsync(string host)
        {
            try
            {
                using var handler = new SocketsHttpHandler
                {
                    UseProxy = false,
                    AllowAutoRedirect = false,
                    PooledConnectionLifetime = TimeSpan.Zero,
                    ConnectTimeout = TimeSpan.FromSeconds(6)
                };
                using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
                using var resp = await http.GetAsync($"https://{host}/", HttpCompletionOption.ResponseHeadersRead);
                return (host, true, ((int)resp.StatusCode).ToString());
            }
            catch (Exception ex)
            {
                var inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                var msg = ex is TaskCanceledException ? "zaman aşımı" : inner.Message;
                if (msg.Length > 60) msg = msg.Substring(0, 60);
                return (host, false, msg);
            }
        }

        // ------------------------------------------------------------------
        // Adaylar
        // ------------------------------------------------------------------

        private List<AutoCandidate> GetAutoSetupPresetCandidates(AutoEngine engine)
        {
            var list = new List<AutoCandidate>();
            string? path = engine switch
            {
                AutoEngine.Zapret => Path.Combine(GetLocalAppDataZapretPath(), "zapret-winws", "presets.txt"),
                AutoEngine.Zapret2 => Path.Combine(GetLocalAppDataZapret2Path(), "zapret-winws2", "presets2.txt"),
                _ => Path.Combine(GetLocalAppDataGoodbyeDPIPath(), "presets.txt")
            };

            try
            {
                if (path != null && File.Exists(path))
                {
                    foreach (var raw in File.ReadAllLines(path))
                    {
                        var line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        var idx = line.IndexOf(':');
                        if (idx <= 0) continue;
                        var name = line.Substring(0, idx).Trim();
                        var p = line.Substring(idx + 1).Trim();
                        if (p.Length > 0) list.Add(new AutoCandidate(name, p));
                    }
                }
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }

            if (engine != AutoEngine.GoodbyeDPI)
            {
                try
                {
                    foreach (var p in ReadZapretProfiles(GetZapretProfilesPath(engine == AutoEngine.Zapret2 ? "zapret2" : "zapret")))
                        list.Add(new AutoCandidate(UserProfilePrefix + p.Key, p.Value));
                }
                catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            }

            // Zapret2: yalnızca HTTP (port 80) için yazılmış hazır ayarlar Discord/Roblox'u açamaz.
            if (engine == AutoEngine.Zapret2)
                list = list.Where(c => !Regex.IsMatch(c.Parameters, @"--wf-tcp-out=80(\s|$)")).ToList();

            return list;
        }

        /// <summary>Adayları sırayla kurup dener. Çalışan ilk adayı kurulu bırakır ve döndürür.</summary>
        private async Task<AutoCandidate?> TryCandidatesAsync(AutoEngine engine, List<AutoCandidate> candidates,
            HashSet<string> tried, DateTime deadline, Action<string> L)
        {
            var unique = candidates.Where(c => tried.Add(NormalizeForCompare(BuildServiceParameters(engine, c.Parameters)))).ToList();
            for (int i = 0; i < unique.Count; i++)
            {
                if (DateTime.Now >= deadline)
                {
                    L("Süre sınırına ulaşıldı, kalan adaylar denenmedi.");
                    return null;
                }

                var c = unique[i];
                SetLoadingStatus(AutoText("status_trying").Replace("{0}", (i + 1).ToString()).Replace("{1}", unique.Count.ToString()).Replace("{2}", c.Name));
                var serviceParams = BuildServiceParameters(engine, c.Parameters);
                L($"Deneniyor ({i + 1}/{unique.Count}) {c.Name}: {serviceParams}");

                bool installed;
                try
                {
                    installed = await InstallEngineServiceAsync(engine, serviceParams);
                }
                catch (Exception ex)
                {
                    L($"Kurulum hatası: {ex.Message}");
                    installed = false;
                }

                if (!installed)
                {
                    L($"{c.Name}: hizmet başlatılamadı, atlanıyor.");
                    await RemoveEngineServiceAsync(engine, L);
                    continue;
                }

                await Task.Delay(1500);
                if (await CheckTargetAccessAsync(L, c.Name))
                    return c with { Parameters = serviceParams };

                L($"{c.Name}: Discord/Roblox erişimi sağlanamadı.");
                await RemoveEngineServiceAsync(engine, L);
            }
            return null;
        }

        private static string NormalizeForCompare(string s) => Regex.Replace(s.Trim(), @"\s+", " ");

        /// <summary>Hizmete yazılacak parametreler (Zapret: filtre öneki; GoodbyeDPI: blacklist).</summary>
        private string BuildServiceParameters(AutoEngine engine, string parameters)
        {
            switch (engine)
            {
                case AutoEngine.Zapret:
                    if (Regex.IsMatch(parameters, @"--wf-(tcp|udp)=")) return parameters.Trim();
                    return "--wf-tcp=80,443 --wf-udp=443,50000,50100 " + parameters.Trim();
                case AutoEngine.GoodbyeDPI:
                    var p = parameters.Trim();
                    if (Dispatcher.Invoke(() => chkGoodbyeDPIUseBlacklist.IsChecked == true) && !p.Contains("--blacklist"))
                        p += $" --blacklist \"{Path.Combine(GetLocalAppDataGoodbyeDPIPath(), "blacklist.txt")}\"";
                    return p;
                default:
                    return parameters.Trim();
            }
        }

        private async Task<bool> EnsureEngineFilesAsync(AutoEngine engine)
        {
            var filesOk = engine switch
            {
                AutoEngine.Zapret => CheckZapretFilesExist(),
                AutoEngine.Zapret2 => CheckZapret2FilesExist(),
                _ => CheckGoodbyeDPIFilesExist()
            };
            if (filesOk) return true;

            if (AreCriticalWinDivertFilesMissing())
            {
                var key = engine switch
                {
                    AutoEngine.Zapret => "windivert_files_missing_kaspersky",
                    AutoEngine.Zapret2 => "windivert_files_missing_kaspersky2",
                    _ => "windivert_files_missing_install"
                };
                System.Windows.MessageBox.Show(LanguageManager.GetText("messages", key),
                    LanguageManager.GetText("messages", "install_error_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return engine switch
            {
                AutoEngine.Zapret => await EnsureZapretFilesExist(),
                AutoEngine.Zapret2 => await EnsureZapret2FilesExist(),
                _ => await EnsureGoodbyeDPIFilesExist()
            };
        }

        private async Task<bool> InstallEngineServiceAsync(AutoEngine engine, string serviceParams)
        {
            var log = GetAutoSetupLogPath(engine);
            switch (engine)
            {
                case AutoEngine.Zapret:
                    return await InstallZapretServiceDirectly(serviceParams, log);
                case AutoEngine.Zapret2:
                    return await InstallZapret2ServiceDirectly(serviceParams, log);
                default:
                    if (!await InstallGoodbyeDPIService(serviceParams, log)) return false;
                    for (int i = 0; i < 10; i++)
                    {
                        if (await QueryServiceStateAsync("GoodbyeDPI") == "RUNNING") return true;
                        await Task.Delay(500);
                    }
                    return false;
            }
        }

        /// <summary>Motorun hizmetini durdurup siler (yoksa sessizce geçer).</summary>
        private async Task RemoveEngineServiceAsync(AutoEngine engine, Action<string> L)
        {
            var svc = EngineServiceName(engine);
            try
            {
                if (await QueryServiceStateAsync(svc) == null) return;
                await Task.Run(() => RunHidden("sc.exe", $"stop \"{svc}\"", 15000));
                for (int i = 0; i < 20; i++)
                {
                    var st = await QueryServiceStateAsync(svc);
                    if (st == null || st == "STOPPED") break;
                    await Task.Delay(500);
                }
                await Task.Run(() => RunHidden("sc.exe", $"delete \"{svc}\"", 15000));
                var exe = engine == AutoEngine.GoodbyeDPI ? "goodbyedpi" : "winws";
                foreach (var p in Process.GetProcessesByName(exe))
                {
                    try { p.Kill(); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                    p.Dispose();
                }
                L($"'{svc}' hizmeti kaldırıldı.");
            }
            catch (Exception ex)
            {
                L($"'{svc}' kaldırılırken hata: {ex.Message}");
            }
        }

        private async Task AfterAutoSetupSuccessAsync(AutoEngine engine, AutoCandidate winner)
        {
            await Task.Yield();
            string? savedProfile = null;
            try { savedProfile = SaveAutoSetupResultAsStarred(engine, winner); }
            catch (Exception ex) { Debug.WriteLine($"Otomatik kurulum ayarı kaydedilemedi: {ex.Message}"); }
            try
            {
                switch (engine)
                {
                    case AutoEngine.Zapret:
                        CheckZapretRemoveButtonVisibility();
                        break;
                    case AutoEngine.Zapret2:
                        CheckZapret2RemoveButtonVisibility();
                        break;
                    default:
                        // Arayüz kurulan hazır ayarı göstersin ve açılışta geri yüklensin (#175)
                        foreach (var item in cmbGoodbyeDPIPresets.Items)
                        {
                            if (item is System.Windows.Controls.ComboBoxItem ci && ci.Content?.ToString() == (savedProfile ?? winner.Name))
                            {
                                cmbGoodbyeDPIPresets.SelectedItem = ci;
                                break;
                            }
                        }
                        SaveGoodbyeDPIInstalledState();
                        CheckGoodbyeDPIRemoveButtonVisibility();
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Otomatik kurulum sonrası arayüz güncellenemedi: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------
        // Blockcheck
        // ------------------------------------------------------------------

        /// <summary>
        /// blockcheck'i gizli çalıştırır, en geç <paramref name="stopBy"/> anında ya da yeterli
        /// sayıda çalışan strateji bulunduğunda durdurur ve bulunan stratejileri aday olarak döndürür.
        /// </summary>
        private async Task<List<AutoCandidate>> RunBlockcheckForCandidatesAsync(AutoEngine engine, DateTime stopBy, Action<string> L)
        {
            var isZ2 = engine == AutoEngine.Zapret2;
            var root = isZ2 ? GetLocalAppDataZapret2Path() : GetLocalAppDataZapretPath();
            var bcDir = Path.Combine(root, isZ2 ? "blockcheck2" : "blockcheck");
            var logPath = Path.Combine(bcDir, "blockcheck.log");
            var killall = Path.Combine(root, isZ2 ? "zapret-winws2" : "zapret-winws", "killall.exe");
            var scanLevel = isZ2 ? GetSelectedScanLevel2() : GetSelectedScanLevel();
            var target = scanLevel switch { "force" => 20, "standard" => 8, _ => 4 };

            if (!File.Exists(Path.Combine(bcDir, "zapret", "blog-hidden.sh")))
            {
                L($"blockcheck bulunamadı: {bcDir}");
                return new List<AutoCandidate>();
            }

            if (isZ2) await UpdateScanLevel2(Path.Combine(bcDir, "zapret", "blog-hidden.sh"));
            else await UpdateScanLevel(Path.Combine(bcDir, "zapret", "blockcheck.sh"));

            try { if (File.Exists(logPath)) File.Delete(logPath); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }

            L($"blockcheck başlatılıyor (seviye: {scanLevel}, en geç {stopBy:HH:mm:ss} durdurulacak, hedef {target} strateji).");
            using var cts = new CancellationTokenSource();
            var hideTask = isZ2
                ? Task.Run(() => ContinuouslyHideZapret2Processes(cts.Token, GetAutoSetupLogPath(engine)))
                : Task.Run(() => ContinuouslyHideZapretProcesses(cts.Token, GetAutoSetupLogPath(engine)));

            var startedAt = DateTime.Now;
            try
            {
                // blockcheck-hidden.cmd, bash'i elevator ile YENİ ve görünür bir konsolda açıyordu
                // (sonradan gizlenene kadar pencere görünüyordu). Uygulama zaten yönetici olarak
                // çalıştığı için bash doğrudan, penceresiz bir konsolla başlatılır; cygwin'in
                // sh/tee/curl alt süreçleri de bu gizli konsolu devralır ve hiçbir pencere açılmaz.
                var bashExe = Path.Combine(root, "cygwin", "bin", "bash.exe");
                if (!File.Exists(bashExe))
                {
                    L($"bash bulunamadı: {bashExe}");
                    return new List<AutoCandidate>();
                }
                var psi = new ProcessStartInfo
                {
                    FileName = bashExe,
                    Arguments = "-i zapret/blog-hidden.sh",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    WorkingDirectory = bcDir,
                    // GUI uygulamasının geçerli std tanıtıcıları yok; bunlar olmadan cygwin bash
                    // betiği hemen bitiriyor. Çıktı okunup atılır (sonuçlar blockcheck.log'da),
                    // girdi açık tutulur (hiç yazılmaz).
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true
                };
                psi.Environment["HIDDEN_MODE"] = "1";
                using var tracked = Process.Start(psi);
                if (tracked == null)
                {
                    L("blockcheck başlatılamadı.");
                    return new List<AutoCandidate>();
                }
                tracked.OutputDataReceived += (_, _) => { };
                tracked.ErrorDataReceived += (_, _) => { };
                tracked.BeginOutputReadLine();
                tracked.BeginErrorReadLine();
                startedAt = tracked.StartTime;

                var stopReason = "bitti";
                while (true)
                {
                    tracked.Refresh();
                    if (tracked.HasExited) break;
                    if (DateTime.Now >= stopBy) { stopReason = "süre"; break; }
                    var hits = ParseBlockcheckHits(engine, await SafeReadAsync(logPath));
                    SetLoadingStatus(AutoText("status_blockcheck_progress").Replace("{0}", hits.Count.ToString())
                        .Replace("{1}", Math.Max(0, (int)(stopBy - DateTime.Now).TotalMinutes).ToString()));
                    if (hits.Count >= target) { stopReason = "hedef"; break; }
                    await Task.Delay(1000);
                }
                L($"blockcheck durdu ({stopReason}).");
            }
            finally
            {
                await Task.Run(() => StopBlockcheckProcesses(killall, startedAt, L));
                cts.Cancel();
                try { await hideTask; } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            }

            await Task.Delay(500);
            var found = ParseBlockcheckHits(engine, await SafeReadAsync(logPath));
            for (int i = 0; i < found.Count; i++) L($"blockcheck adayı {i + 1}: {found[i].Parameters}");
            return found;
        }

        private static async Task<string> SafeReadAsync(string path)
        {
            try
            {
                if (!File.Exists(path)) return string.Empty;
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var sr = new StreamReader(fs);
                return await sr.ReadToEndAsync();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static readonly Regex BlockcheckTestLine =
            new Regex(@"^- curl_test_(?<test>\S+) ipv\d+ \S+ : (?:winws2?|nfqws2?|dvtws2?)(?:\.exe)? (?<args>.+)$", RegexOptions.Compiled);

        /// <summary>
        /// "- curl_test_X ipvN alan : winws ARGS" satırından sonra "!!!!! AVAILABLE !!!!!" gelen
        /// her deneme bir çalışan stratejidir. HTTPS (TLS) stratejileri öne alınır.
        /// </summary>
        internal static List<AutoCandidate> ParseBlockcheckHits(AutoEngine engine, string log)
        {
            var tls = new List<string>();
            var http = new List<string>();
            var quic = new List<string>();
            string? pendingArgs = null;
            string? pendingTest = null;
            foreach (var raw in log.Split('\n'))
            {
                var line = raw.TrimEnd('\r').Trim();
                var m = BlockcheckTestLine.Match(line);
                if (m.Success)
                {
                    pendingArgs = m.Groups["args"].Value.Trim();
                    pendingTest = m.Groups["test"].Value;
                    continue;
                }
                if (line == "!!!!! AVAILABLE !!!!!" && pendingArgs != null)
                {
                    var stripped = Regex.Replace(pendingArgs, @"--wf-\S+\s*", "").Trim();
                    if (stripped.Length > 0)
                    {
                        var bucket = pendingTest switch
                        {
                            "http" => http,
                            "http3" => quic,
                            _ => tls // https_tls12, https_tls13
                        };
                        if (!bucket.Contains(stripped)) bucket.Add(stripped);
                    }
                    pendingArgs = null;
                }
                else if (line.StartsWith("UNAVAILABLE", StringComparison.Ordinal))
                {
                    pendingArgs = null;
                }
            }

            var all = tls.Concat(http).Concat(quic).Distinct().ToList();
            return all.Select((a, i) => new AutoCandidate($"Blockcheck [{i + 1}]", a)).ToList();
        }

        private void StopBlockcheckProcesses(string killallPath, DateTime startedAt, Action<string> L)
        {
            try
            {
                if (File.Exists(killallPath))
                {
                    foreach (var name in new[] { "winws2", "winws", "bash" })
                        RunHidden(killallPath, $"-q -s TERM {name}", 10000);
                    Thread.Sleep(1500);
                }

                foreach (var name in new[] { "bash", "winws", "winws2", "curl" })
                {
                    foreach (var p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            if (p.StartTime >= startedAt.AddSeconds(-2) && !p.HasExited)
                            {
                                p.Kill(true);
                                L($"blockcheck kalıntısı kapatıldı: {name} ({p.Id})");
                            }
                        }
                        catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                        finally { p.Dispose(); }
                    }
                }

                // blockcheck'in kendi sh.exe/tee.exe/sleep.exe vb. alt süreçleri de kalırsa döngüye girip
                // sürekli konsol penceresi açıyor. Motorun cygwin ve blockcheck klasörlerinden çalışan her
                // süreç kapatılır (kurulu hizmetin zapret-winws klasörüne dokunulmaz). Alt süreç yeniden
                // doğurabildiği için birkaç tur tekrarlanır.
                var engineRoot = Path.GetDirectoryName(Path.GetDirectoryName(killallPath)!)!;
                var dirs = new[] { "cygwin", "blockcheck", "blockcheck2" }
                    .Select(d => Path.Combine(engineRoot, d) + Path.DirectorySeparatorChar).ToArray();
                for (int round = 0; round < 4; round++)
                {
                    int killed = 0;
                    foreach (var p in Process.GetProcesses())
                    {
                        try
                        {
                            var exe = p.MainModule?.FileName;
                            if (exe != null && dirs.Any(d => exe.StartsWith(d, StringComparison.OrdinalIgnoreCase)))
                            {
                                p.Kill(true);
                                killed++;
                                L($"blockcheck kalıntısı kapatıldı: {p.ProcessName} ({p.Id})");
                            }
                        }
                        catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                        finally { p.Dispose(); }
                    }
                    if (killed == 0) break;
                    Thread.Sleep(500);
                }
            }
            catch (Exception ex)
            {
                L($"blockcheck durdurma hatası: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------
        // DNS anlık görüntüsü
        // ------------------------------------------------------------------

        internal sealed class RegNode
        {
            public string Name = "";
            public List<(string Name, object Value, RegistryValueKind Kind)> Values = new();
            public List<RegNode> Children = new();
        }

        internal sealed record AdapterDns(string Guid, string Name, string NameServer4, string NameServer6, RegNode? Doh);

        internal sealed class DnsSnapshot
        {
            public List<AdapterDns> Adapters = new();
            public bool DnscryptInstalled;
            public bool DnscryptRunning;
        }

        private const string DohKeyFormat = @"SYSTEM\CurrentControlSet\Services\Dnscache\InterfaceSpecificParameters\{0}\DohInterfaceSettings";

        private DnsSnapshot CaptureDnsSnapshot(Action<string> L)
        {
            var snap = new DnsSnapshot();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback || nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                var guid = nic.Id;
                if (!guid.StartsWith("{")) continue;
                var ns4 = ReadNameServer(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + guid);
                var ns6 = ReadNameServer(@"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces\" + guid);
                RegNode? doh = null;
                try
                {
                    using var k = Registry.LocalMachine.OpenSubKey(string.Format(DohKeyFormat, guid));
                    if (k != null) doh = ReadTree(k, "DohInterfaceSettings");
                }
                catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                snap.Adapters.Add(new AdapterDns(guid, nic.Name, ns4, ns6, doh));
            }

            snap.DnscryptInstalled = IsServiceInstalled("dnscrypt-proxy");
            snap.DnscryptRunning = snap.DnscryptInstalled && RunHidden("sc.exe", "query dnscrypt-proxy", 10000).Output.Contains("RUNNING");
            L("DNS ön durumu kaydedildi: " + string.Join("; ", snap.Adapters
                .Where(a => a.NameServer4.Length > 0 || a.NameServer6.Length > 0 || a.Doh != null)
                .Select(a => $"{a.Name} v4=[{a.NameServer4}] v6=[{a.NameServer6}] doh={(a.Doh != null ? "var" : "yok")}"))
                + $" | dnscrypt-proxy kurulu={snap.DnscryptInstalled}, çalışıyor={snap.DnscryptRunning}");
            return snap;
        }

        private static string ReadNameServer(string keyPath)
        {
            try
            {
                using var k = Registry.LocalMachine.OpenSubKey(keyPath);
                return (k?.GetValue("NameServer") as string ?? "").Trim();
            }
            catch
            {
                return "";
            }
        }

        private static RegNode ReadTree(RegistryKey key, string name)
        {
            var node = new RegNode { Name = name };
            foreach (var v in key.GetValueNames())
            {
                var val = key.GetValue(v, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (val != null) node.Values.Add((v, val, key.GetValueKind(v)));
            }
            foreach (var sub in key.GetSubKeyNames())
            {
                using var sk = key.OpenSubKey(sub);
                if (sk != null) node.Children.Add(ReadTree(sk, sub));
            }
            return node;
        }

        private static void WriteTree(RegistryKey parent, RegNode node)
        {
            using var k = parent.CreateSubKey(node.Name);
            foreach (var (n, v, kind) in node.Values) k.SetValue(n, v, kind);
            foreach (var c in node.Children) WriteTree(k, c);
        }

        private void RestoreDnsSnapshot(DnsSnapshot snap, Action<string> L)
        {
            L("DNS/DoH ayarları kurulum öncesi haline döndürülüyor...");
            foreach (var a in snap.Adapters)
            {
                try
                {
                    // Dnscache'in netsh yenilemesi sırasında eski DoH anahtarını okumaması için
                    // DohInterfaceSettings önce silinir/geri yüklenir, ardından netsh uygulanır.
                    var dohPath = string.Format(DohKeyFormat, a.Guid);
                    try { Registry.LocalMachine.DeleteSubKeyTree(dohPath, false); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                    if (a.Doh != null)
                    {
                        using var parent = Registry.LocalMachine.CreateSubKey(Path.GetDirectoryName(dohPath)!);
                        WriteTree(parent, a.Doh);
                    }

                    SetFamilyDns("ipv4", a.Name, a.NameServer4);
                    SetFamilyDns("ipv6", a.Name, a.NameServer6);
                }
                catch (Exception ex)
                {
                    L($"{a.Name} geri yüklenemedi: {ex.Message}");
                }
            }

            try
            {
                var nowInstalled = IsServiceInstalled("dnscrypt-proxy");
                if (!snap.DnscryptInstalled && nowInstalled)
                {
                    RunHidden("sc.exe", "stop dnscrypt-proxy", 15000);
                    var exe = Path.Combine(GetLocalAppDataDnscryptProxyPath(), "dnscrypt-proxy.exe");
                    if (File.Exists(exe)) RunHidden(exe, "-service uninstall", 20000);
                    if (IsServiceInstalled("dnscrypt-proxy")) RunHidden("sc.exe", "delete dnscrypt-proxy", 15000);
                    L("Bu kurulumda eklenen dnscrypt-proxy kaldırıldı.");
                }
                else if (snap.DnscryptInstalled)
                {
                    var running = RunHidden("sc.exe", "query dnscrypt-proxy", 10000).Output.Contains("RUNNING");
                    if (snap.DnscryptRunning && !running) RunHidden("sc.exe", "start dnscrypt-proxy", 15000);
                    if (!snap.DnscryptRunning && running) RunHidden("sc.exe", "stop dnscrypt-proxy", 15000);
                }
            }
            catch (Exception ex)
            {
                L($"dnscrypt-proxy durumu geri yüklenemedi: {ex.Message}");
            }

            try { RunHidden("ipconfig", "/flushdns", 15000); } catch (Exception flushEx) { L($"ipconfig /flushdns hatası: {flushEx.Message}"); }
            L("DNS/DoH ayarları geri yüklendi.");
        }

        private static void SetFamilyDns(string family, string adapterName, string nameServers)
        {
            var servers = nameServers.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (servers.Length == 0)
            {
                RunHidden("netsh", $"interface {family} set dnsservers name=\"{adapterName}\" source=dhcp", 20000);
                return;
            }
            RunHidden("netsh", $"interface {family} set dnsservers name=\"{adapterName}\" source=static address={servers[0]} register=primary validate=no", 20000);
            for (int i = 1; i < servers.Length; i++)
                RunHidden("netsh", $"interface {family} add dnsservers name=\"{adapterName}\" address={servers[i]} index={i + 1} validate=no", 20000);
        }
    }
}
