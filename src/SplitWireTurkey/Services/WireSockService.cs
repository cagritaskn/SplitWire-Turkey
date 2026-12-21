using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace SplitWireTurkey.Services
{
    public class WireSockService
    {
        public string FindWireSockPath()
        {
            var drives = DriveInfo.GetDrives();
            foreach (var drive in drives)
            {
                try
                {
                    if (!drive.IsReady) continue;

                    var paths = new[]
                    {
                        // Yeni sürüm (WireSock Secure Connect 3.x CLI)
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "command-line", "wiresock-connect-cli.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "command-line", "wiresock-connect-cli.exe"),
                        // WireSock Secure Connect 3.x GUI istemcisi
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "bin", "WireSockConnect.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "bin", "WireSockConnect.exe"),
                        // WireSock Secure Connect 2.x (eski isim)
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "bin", "wiresock-client.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "bin", "wiresock-client.exe"),
                        // Eski sürüm (WireSock VPN Client) - 1.4.7.1
                        Path.Combine(drive.Name, "Program Files", "WireSock VPN Client", "bin", "wiresock-client.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock VPN Client", "bin", "wiresock-client.exe")
                    };

                    foreach (var path in paths)
                    {
                        if (File.Exists(path))
                            return path;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"FindWireSockPath - Sürücü kontrol hatası: {ex.Message}");
                }
            }
            return null;
        }

        public string FindWireSockPathOptimized()
        {
            // Sadece C, D ve E sürücülerini tara
            var targetDrives = new[] { "C:", "D:", "E:" };
            
            foreach (var driveLetter in targetDrives)
            {
                try
                {
                    var drive = new DriveInfo(driveLetter);
                    if (!drive.IsReady) continue;

                    var paths = new[]
                    {
                        // Yeni sürüm (WireSock Secure Connect 3.x CLI)
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "command-line", "wiresock-connect-cli.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "command-line", "wiresock-connect-cli.exe"),
                        // WireSock Secure Connect 3.x GUI istemcisi -- gerçek dosya adı "WireSockConnect.exe"
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "bin", "WireSockConnect.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "bin", "WireSockConnect.exe"),
                        // WireSock Secure Connect 2.x (eski isim, hâlâ karşılaşılabilir diye bırakıldı)
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "bin", "wiresock-client.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "bin", "wiresock-client.exe"),
                        // Eski sürüm (WireSock VPN Client) - 1.4.7.1
                        Path.Combine(drive.Name, "Program Files", "WireSock VPN Client", "bin", "wiresock-client.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock VPN Client", "bin", "wiresock-client.exe")
                    };

                    foreach (var path in paths)
                    {
                        if (File.Exists(path))
                            return path;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Sürücü {driveLetter} kontrol edilirken hata: {ex.Message}");
                    continue;
                }
            }
            return null;
        }

        public bool IsModernWireSock(string path)
        {
            return !string.IsNullOrEmpty(path) && path.EndsWith("wiresock-connect-cli.exe", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<bool> InstallServiceAsync(string configPath)
        {
            try
            {
                var wiresockExe = FindWireSockPath();
                if (string.IsNullOrEmpty(wiresockExe) || !File.Exists(wiresockExe))
                {
                    System.Windows.MessageBox.Show(LanguageManager.GetText("messages", "wiresock_not_found"), 
                        LanguageManager.GetText("messages", "wiresock_not_found_title"), MessageBoxButton.OK, MessageBoxImage.Information);
                    return false;
                }

                if (IsModernWireSock(wiresockExe))
                {
                    // ÖNEMLİ (kullanıcının canlı testinde bulunan gerçek kök sebep): resmi WireSock
                    // v3 dokümantasyonuna göre wiresock-connect-cli.exe'nin "connect"/"import"/"list"
                    // komutları ürünün KENDİ ürün kurulumunun (WiX Burn .exe) önceden kurup
                    // BAŞLATMIŞ olması gereken arka plan servisine (WireSockAppService/
                    // WireSockConnectService) KARŞI konuşuyor -- CLI bu servisleri KENDİSİ kurmuyor.
                    // "net start" bir servis hiç KURULU değilse de sessizce başarısız olabiliyor,
                    // ve daha vahimi: "connect ... -exit" komutu, arkada gerçek bir servis çalışmasa
                    // BİLE 0 (başarı) exit code'u ile dönebiliyor (canlı testte doğrulandı: log
                    // "başarıyla kuruldu" diyordu ama `sc query WireSockConnectService` "1060: kurulu
                    // değil" döndürüyordu). Bu yüzden artık ÖNCE servislerin GERÇEKTEN KAYITLI olup
                    // olmadığını kontrol ediyoruz -- değilse, temel WireSock ürün kurulumu eksik/
                    // yarım kalmış demektir (büyük olasılıkla WiX Burn'ün /norestart ile bastırdığı,
                    // sürücü kaydını TAMAMLAMAK için gereken bir yeniden başlatma bekleniyordur) ve
                    // "connect" denemeden AÇIKÇA hata veriyoruz -- yanlış "başarılı" raporu vermek
                    // yerine.
                    var servicesRegisteredBefore = await Task.Run(() => AreRequiredWireSockServicesRegistered(wiresockExe));
                    if (!servicesRegisteredBefore)
                    {
                        Debug.WriteLine("WireSockAppService/WireSockConnectService kayıtlı değil -- temel ürün kurulumu eksik veya yarım kalmış olabilir.");
                        System.Windows.MessageBox.Show(
                            "WireSock arka plan servisleri (WireSockAppService/WireSockConnectService) sistemde kayıtlı değil. " +
                            "WireSock kurulumu eksik veya hizmetler kaldırılmış. Lütfen WireSock kurulumunu uygulama üzerinden tekrar çalıştırın.",
                            LanguageManager.GetText("messages", "unexpected_error_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }

                    // 1. WireSock arka plan servislerini başlat (çalışmıyorsa)
                    await ExecuteCommandAsync("net", "start WireSockAppService");
                    await ExecuteCommandAsync("net", "start WireSockConnectService");

                    var profileName = Path.GetFileNameWithoutExtension(configPath);
                    if (string.IsNullOrWhiteSpace(profileName))
                        profileName = "wgcf-profile";

                    await ExecuteCommandAsync(wiresockExe, "disconnect");

                    // 2. Varsa eski profili temizle
                    await ExecuteCommandAsync(wiresockExe, $"delete \"{profileName}\"");

                    // 3. Yeni profili içe aktar
                    var importResult = await RunCommandAsync(wiresockExe, $"import \"{configPath}\"");
                    if (importResult.ExitCode != 0)
                    {
                        MessageBox.Show(string.Format(LanguageManager.GetText("messages", "wiresock_install_failed"),
                            importResult.Output), LanguageManager.GetText("messages", "unexpected_error_title"),
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }

                    // 4. Profile bağlan ve arka planda çalışması için -exit parametresi ver
                    // connect yanıt vermeyen sunucuda uzun sürebiliyor; 30 sn sınırı tüneli yarıda öldürüyordu.
                    var connectResult = await RunCommandAsync(wiresockExe, $"connect \"{profileName}\" -exit", 120);
                    // Service registration alone does not confirm a connected tunnel; poll CLI status for the active profile.
                    var isRunning = false;
                    var statusOutput = connectResult.Output;
                    for (int attempt = 0; attempt < 15 && !isRunning; attempt++)
                    {
                        if (attempt > 0) await Task.Delay(1000);
                        var status = await RunCommandAsync(wiresockExe, "status");
                        statusOutput = status.Output;
                        isRunning = status.ExitCode == 0 &&
                            status.Output.Contains(profileName, StringComparison.OrdinalIgnoreCase);
                    }

                    if (isRunning)
                    {
                        return true;
                    }
                    else
                    {
                        System.Windows.MessageBox.Show(string.Format(LanguageManager.GetText("messages", "wiresock_install_failed"),
                            $"{connectResult.Output}\n{statusOutput}"),
                            LanguageManager.GetText("messages", "unexpected_error_title"), MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                }
                else
                {
                    // Legacy WireSock 1.4.7.1 / 2.x
                    var installArgs = $"install -start-type 2 -config \"{configPath}\" -log-level none";
                    var result = await ExecuteCommandAsync(wiresockExe, installArgs);

                    if (result == 0)
                    {
                        // Hizmet kurulduktan sonra başlatmayı dene
                        var startResult = await ExecuteCommandAsync("net", "start wiresock-client-service");
                        if (startResult != 0)
                        {
                            // net start başarısız olursa sc start ile dene
                            startResult = await ExecuteCommandAsync("sc", "start wiresock-client-service");
                        }

                        if (startResult == 0)
                        {
                            return true;
                        }
                        else
                        {
                            System.Windows.MessageBox.Show(LanguageManager.GetText("messages", "wiresock_service_installed_not_started"), 
                                LanguageManager.GetText("messages", "wiresock_service_warning"), MessageBoxButton.OK, MessageBoxImage.Warning);
                            return true; // Still return true since service was installed
                        }
                    }
                    else
                    {
                        // Check if service was actually installed despite the error
                        var serviceQueryResult = await ExecuteCommandAsync("sc", "query wiresock-client-service");
                        if (serviceQueryResult == 0)
                        {
                            System.Windows.MessageBox.Show(string.Format(LanguageManager.GetText("messages", "wiresock_service_installed_warning"), result), 
                                LanguageManager.GetText("messages", "wiresock_service_warning"), MessageBoxButton.OK, MessageBoxImage.Warning);
                            return true;
                        }
                        else
                        {
                            System.Windows.MessageBox.Show(string.Format(LanguageManager.GetText("messages", "wiresock_install_failed"), result), 
                                LanguageManager.GetText("messages", "unexpected_error_title"), MessageBoxButton.OK, MessageBoxImage.Error);
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(string.Format(LanguageManager.GetText("messages", "wiresock_service_error"), ex.Message), 
                    LanguageManager.GetText("messages", "unexpected_error_title"), MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // ÖNEMLİ (kullanıcının "diğer kurulumların temizliğinde WireSock kaldırılmıyor" bildirimiyle
        // bulunan sorun): gerçek ürün kaldırıcısını (WiX Burn/MSI) çalıştırmak her kurulumdan önce
        // çok vakit alabileceği için KULLANILMIYOR -- onun yerine sc stop/sc delete korunuyor, ama
        // artık (1) her komutun gerçek exit code'u logPath varsa loglanıyor ve (2) delete'ten sonra
        // servislerin GERÇEKTEN kaldırıldığı "sc query" ile birkaç kez POLL edilerek doğrulanıyor --
        // "sc delete" bir servis hâlâ durma aşamasındayken çağrılırsa SCM'de "marked for deletion"
        // olarak kısa süre kalabiliyor, bu yüzden dönüş değeri artık gerçek doğrulama sonucunu
        // yansıtıyor (öncesinde her zaman true dönüyordu, hata olsa bile).
        public async Task<bool> RemoveServiceAsync(string logPath = null)
        {
            void Log(string msg)
            {
                if (string.IsNullOrEmpty(logPath)) return;
                try { File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [WireSockService.RemoveServiceAsync] {msg}\n"); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            }

            try
            {
                var wiresockExe = FindWireSockPath();
                if (!string.IsNullOrEmpty(wiresockExe) && File.Exists(wiresockExe) && IsModernWireSock(wiresockExe))
                {
                    Log("Modern WireSock tespit edildi -- tunel baglantisi kesiliyor ve profil siliniyor.");
                    // Modern WireSock: Tünel bağlantısını kes ve profili temizle
                    try { await ExecuteCommandAsync(wiresockExe, "disconnect"); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                    try { await ExecuteCommandAsync(wiresockExe, "delete \"wgcf-profile\""); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                }
                else if (!string.IsNullOrEmpty(wiresockExe) && File.Exists(wiresockExe))
                {
                    Log("Legacy WireSock tespit edildi -- uninstall komutu calistiriliyor.");
                    try { await ExecuteCommandAsync(wiresockExe, "uninstall"); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                }
                else
                {
                    Log("WireSock yurutulebilir dosyasi bulunamadi (zaten kurulu degil olabilir), servis temizligine devam ediliyor.");
                }

                var serviceNames = new[] { "WireSockAppService", "WireSockConnectService", "wiresock-client-service" };

                foreach (var svc in serviceNames)
                {
                    var stopCode = await ExecuteCommandAsync("sc", $"stop {svc}");
                    Log($"sc stop {svc} -> exit code {stopCode}");
                }

                await Task.Delay(1500);

                foreach (var svc in serviceNames)
                {
                    var deleteCode = await ExecuteCommandAsync("sc", $"delete {svc}");
                    Log($"sc delete {svc} -> exit code {deleteCode}");
                }

                var taskDeleteCode = await ExecuteCommandAsync("schtasks", "/delete /tn \"WireSockRefresh\" /f");
                Log($"schtasks /delete WireSockRefresh -> exit code {taskDeleteCode}");

                // Doğrulama: "sc query" artık hiçbirini bulamıyor mu? (exit code != 0 demek servis
                // kayıtlı değil demek). Silme henüz SCM'e işlenmemiş olabileceğinden birkaç kez poll et.
                bool allRemoved = false;
                for (int attempt = 0; attempt < 6 && !allRemoved; attempt++)
                {
                    if (attempt > 0) await Task.Delay(1000);
                    allRemoved = true;
                    foreach (var svc in serviceNames)
                    {
                        var queryCode = await ExecuteCommandAsync("sc", $"query {svc}");
                        if (queryCode == 0)
                        {
                            allRemoved = false;
                        }
                    }
                }

                Log(allRemoved
                    ? "Dogrulama basarili: sc query artik uc servisin hicbirini bulamiyor."
                    : "UYARI: dogrulama basarisiz -- birkac deneme sonrasinda hala 'sc query' ile bulunan WireSock servisi var.");

                return allRemoved;
            }
            catch (Exception ex)
            {
                Log($"HATA: {ex.Message}");
                System.Windows.MessageBox.Show(string.Format(LanguageManager.GetText("messages", "wiresock_remove_error"), ex.Message),
                    LanguageManager.GetText("messages", "unexpected_error_title"), MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private async Task<int> ExecuteCommandAsync(string command, string arguments)
        {
            return (await RunCommandAsync(command, arguments)).ExitCode;
        }

        private async Task<(int ExitCode, string Output)> RunCommandAsync(string command, string arguments, int timeoutSeconds = 30)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = startInfo };
                process.Start();
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();
                var timedOut = false;
                try
                {
                    await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
                }
                catch (TimeoutException)
                {
                    timedOut = true;
                    try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                    try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5)); } catch (Exception _ignoredEx) { Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                }
                var output = $"{await outputTask}\n{await errorTask}".Trim();
                if (timedOut) output = $"Command timed out after {timeoutSeconds} seconds.\n{output}";
                var exitCode = timedOut ? -1 : process.ExitCode;
                LogCommand(command, arguments, exitCode, output);
                return (exitCode, output);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Command execution failed: {ex.Message}");
                LogCommand(command, arguments, -1, ex.Message);
                return (-1, ex.Message);
            }
        }

        private static void LogCommand(string command, string arguments, int exitCode, string output)
        {
            try
            {
                var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SplitWire-Turkey", "Logs");
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, "wiresock.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {Path.GetFileName(command)} {arguments}\nExit Code: {exitCode}\n{output}\n");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"WireSock log failed: {ex.Message}");
            }
        }

        public bool IsWireSockInstalled()
        {
            var path = FindWireSockPath();
            return !string.IsNullOrEmpty(path) && AreRequiredWireSockServicesRegistered(path);
        }

        public async Task<bool> IsWireSockInstalledAsync()
        {
            return await Task.Run(() =>
            {
                var path = FindWireSockPathOptimized();
                return !string.IsNullOrEmpty(path) && AreRequiredWireSockServicesRegistered(path);
            });
        }

        // ÖNEMLİ (kullanıcının "WireSock hizmeti yine kurulmadı" bildirimiyle bulunan kök sebep):
        // eskiden IsLatestWireSockInstalled sadece DOSYA varlığına bakıyordu. Ama bir önceki
        // kurulumdan WireSock'un dosyaları diskte kalıp SADECE servisleri (WireSockAppService/
        // WireSockConnectService) kaldırılmış olabilir (ör. başka bir motorun temiz kurulumu
        // sırasında -- artık WireSock'un kendi akışları bunu yapmıyor ama geçmiş bir çalıştırmadan
        // kalmış olabilir). Bu durumda kod "zaten kurulu" sanıp DownloadAndInstallWireSock()'u hiç
        // ÇALIŞTIRMIYORDU -- silinen servisler bir daha asla yeniden kurulmuyordu. Artık dosya
        // varlığına EK OLARAK servislerin GERÇEKTEN kayıtlı olduğunu da (senkron sc query ile)
        // doğruluyoruz.
        private bool AreRequiredWireSockServicesRegistered(string path)
        {
            var serviceNames = IsModernWireSock(path)
                ? new[] { "WireSockAppService", "WireSockConnectService" }
                : new[] { "wiresock-client-service" };
            foreach (var svc in serviceNames)
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "sc",
                        Arguments = $"query {svc}",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using var process = Process.Start(psi);
                    if (process == null) return false;
                    var outputTask = process.StandardOutput.ReadToEndAsync();
                    var errorTask = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(10000))
                    {
                        try { process.Kill(entireProcessTree: true); } catch (Exception _ignoredEx) { Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                        LogCommand("sc", $"query {svc}", -1, "timeout");
                        return false;
                    }
                    var output = $"{outputTask.GetAwaiter().GetResult()}\n{errorTask.GetAwaiter().GetResult()}".Trim();
                    LogCommand("sc", $"query {svc}", process.ExitCode, output);
                    if (process.ExitCode != 0)
                    {
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Service registration check failed for {svc}: {ex.Message}");
                    LogCommand("sc", $"query {svc}", -1, ex.Message);
                    return false;
                }
            }
            return true;
        }

        public bool IsLatestWireSockInstalled()
        {
            // Sadece C, D ve E sürücülerini tara (optimize edilmiş)
            var targetDrives = new[] { "C:", "D:", "E:" };

            foreach (var driveLetter in targetDrives)
            {
                try
                {
                    var drive = new DriveInfo(driveLetter);
                    if (!drive.IsReady) continue;

                    var paths = new[]
                    {
                        // Modern WireSock Secure Connect 3.x
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "command-line", "wiresock-connect-cli.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "command-line", "wiresock-connect-cli.exe"),
                        // WireSock Secure Connect 3.x GUI istemcisi -- gerçek dosya adı "WireSockConnect.exe"
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "bin", "WireSockConnect.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "bin", "WireSockConnect.exe"),
                        // WireSock Secure Connect 2.x (eski isim, hâlâ karşılaşılabilir diye bırakıldı)
                        Path.Combine(drive.Name, "Program Files", "WireSock Secure Connect", "bin", "wiresock-client.exe"),
                        Path.Combine(drive.Name, "Program Files (x86)", "WireSock Secure Connect", "bin", "wiresock-client.exe")
                    };

                    foreach (var path in paths)
                    {
                        // Dosya varlığı TEK BAŞINA yeterli değil -- servisler de kayıtlı olmalı,
                        // yoksa "zaten kurulu" yanlış pozitifi kurulumu atlatıp bir daha hiç
                        // düzeltilemeyecek bir duruma yol açıyordu.
                        if (File.Exists(path) && AreRequiredWireSockServicesRegistered(path))
                            return true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"IsLatestWireSockInstalled - Sürücü {driveLetter} kontrol edilirken hata: {ex.Message}");
                    continue;
                }
            }
            return false;
        }

        private async Task<bool> IsSingleServiceRunningAsync(string serviceName)
        {
            var (exitCode, output) = await RunCommandAsync("sc", $"query {serviceName}", 10);
            return exitCode == 0 && output.IndexOf("RUNNING", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public async Task<bool> IsServiceRunningAsync()
        {
            try
            {
                // Modern WireSock servislerini kontrol et (gerçek RUNNING durumu)
                if (await IsSingleServiceRunningAsync("WireSockAppService"))
                    return true;

                if (await IsSingleServiceRunningAsync("WireSockConnectService"))
                    return true;

                // Legacy wiresock-client-service durumunu kontrol et
                return await IsSingleServiceRunningAsync("wiresock-client-service");
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> StartServiceAsync()
        {
            try
            {
                var wiresockExe = FindWireSockPath();
                if (IsModernWireSock(wiresockExe))
                {
                    await ExecuteCommandAsync("net", "start WireSockAppService");
                    await ExecuteCommandAsync("net", "start WireSockConnectService");
                    var connectResult = await ExecuteCommandAsync(wiresockExe, "connect wgcf-profile -exit");
                    return connectResult == 0 || await IsServiceRunningAsync();
                }

                var result = await ExecuteCommandAsync("net", "start wiresock-client-service");
                if (result != 0)
                {
                    result = await ExecuteCommandAsync("sc", "start wiresock-client-service");
                }
                return result == 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
