#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SplitWireTurkey
{
    /// <summary>
    /// Zapret / Zapret2 kullanıcı profilleri (#82, #233) ve hizmeti kaldırmadan durdurup
    /// başlatma (#82).
    ///
    /// Profiller: farklı ağlarda (ev, okul, mobil veri) çalışan parametreleri isimle saklar.
    /// Hazır ayar listesine "✎ İsim" olarak eklenir (★ yıldızlı ayarlar için kullanılıyor, bkz. StarredPresets); seçilip "Önayarlı Hizmet Kur" ile
    /// uygulanır. Dosyalar Zapret klasörlerinin DIŞINDA tutulur
    /// (%LOCALAPPDATA%\SplitWire-Turkey\Profiles), böylece güncellemede Zapret dosyaları
    /// yeniden kopyalansa da kaybolmaz. Biçim hazır ayar dosyalarıyla aynı: "İsim:Parametreler".
    ///
    /// Durdur/Başlat: kurulu zapret / zapret2 hizmeti geçici olarak durdurulabilir (ör. kurum
    /// sitelerine girerken). Hizmet kurulu kalır; bilgisayar yeniden başladığında otomatik
    /// başlar.
    /// </summary>
    public partial class MainWindow
    {
        // Kullanıcı profilleri adlarında simge olmadan, hazır ayarlardan sonra listelenir; hazır ayar mı
        // profil mi olduğu listedeki sırasından anlaşılır (bkz. IsSelectedUserProfile).
        internal const string UserProfilePrefix = "";

        internal static string GetZapretProfilesPath(string engine)
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SplitWire-Turkey", "Profiles");
            return Path.Combine(dir, engine switch { "zapret2" => "zapret2-profiles.txt", "goodbyedpi" => "goodbyedpi-profiles.txt", _ => "zapret-profiles.txt" });
        }

        internal static List<KeyValuePair<string, string>> ReadZapretProfiles(string path)
        {
            var result = new List<KeyValuePair<string, string>>();
            if (!File.Exists(path)) return result;

            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var idx = line.IndexOf(':');
                if (idx <= 0) continue;
                var name = line.Substring(0, idx).Trim();
                var parameters = line.Substring(idx + 1).Trim();
                if (name.Length == 0 || parameters.Length == 0) continue;
                result.RemoveAll(p => string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase));
                result.Add(new KeyValuePair<string, string>(name, parameters));
            }
            return result;
        }

        internal static void WriteZapretProfiles(string path, IEnumerable<KeyValuePair<string, string>> profiles)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var lines = profiles.Select(p => $"{p.Key}:{p.Value}");
            var tmp = path + ".tmp";
            File.WriteAllLines(tmp, lines, new UTF8Encoding(false));
            File.Move(tmp, path, true);
        }

        /// <summary>Profil adını temizler: ':', '#' başlangıcı ve satır sonları dosya biçimini bozar.</summary>
        internal static string SanitizeProfileName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            var cleaned = new string(name.Where(c => c != ':' && !char.IsControl(c)).ToArray()).Trim();
            while (cleaned.Length > 0 && (cleaned[0] == '#' || cleaned[0] == '✎' || cleaned[0] == '★'))
            {
                cleaned = cleaned.Substring(1).Trim();
            }
            return cleaned.Length > 40 ? cleaned.Substring(0, 40).Trim() : cleaned;
        }

        /// <summary>LoadZapretPresets / LoadZapret2Presets sonunda çağrılır.</summary>
        private void AppendUserProfiles(string engine, List<string> presetParams, ComboBox combo)
        {
            try
            {
                foreach (var p in ReadZapretProfiles(GetZapretProfilesPath(engine)))
                {
                    presetParams.Add(p.Value);
                    combo.Items.Add(UserProfilePrefix + p.Key);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"{engine} profilleri okunamadı: {ex.Message}");
            }
            UpdateProfileDeleteButton(engine);
        }

        /// <summary>Profiller listenin sonunda olduğundan seçili öğe son N öğeden biriyse profildir.</summary>
        private static bool IsSelectedUserProfile(string engine, ComboBox combo)
        {
            if (combo.SelectedIndex < 0) return false;
            var count = ReadZapretProfiles(GetZapretProfilesPath(engine)).Count;
            return count > 0 && combo.SelectedIndex >= combo.Items.Count - count;
        }

        private (List<string> presets, ComboBox combo, TextBox paramsBox, Button deleteButton) GetProfileControls(string engine)
        {
            return engine == "zapret2"
                ? (_zapret2Presets, cmbZapret2Presets, txtZapret2Params, btnZapret2ProfileDelete)
                : (_zapretPresets, cmbZapretPresets, txtZapretParams, btnZapretProfileDelete);
        }

        private void UpdateProfileDeleteButton(string engine)
        {
            try
            {
                var (_, combo, _, deleteButton) = GetProfileControls(engine);
                if (deleteButton == null) return;
                deleteButton.IsEnabled = IsSelectedUserProfile(engine, combo);
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
        }

        private void BtnZapretProfileSave_Click(object sender, RoutedEventArgs e) => SaveCurrentAsProfile("zapret");
        private void BtnZapret2ProfileSave_Click(object sender, RoutedEventArgs e) => SaveCurrentAsProfile("zapret2");
        private void BtnZapretProfileDelete_Click(object sender, RoutedEventArgs e) => DeleteSelectedProfile("zapret");
        private void BtnZapret2ProfileDelete_Click(object sender, RoutedEventArgs e) => DeleteSelectedProfile("zapret2");

        private void SaveCurrentAsProfile(string engine)
        {
            try
            {
                var (_, combo, paramsBox, _) = GetProfileControls(engine);
                var parameters = (paramsBox.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
                if (parameters.Length == 0)
                {
                    System.Windows.MessageBox.Show(LanguageManager.GetText("messages", "zapret_parameters_required"),
                        LanguageManager.GetText("messages", "warning_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var suggested = combo.SelectedItem is string sel ? SanitizeProfileName(sel) : string.Empty;
                var name = SanitizeProfileName(PromptProfileName(suggested));
                if (name.Length == 0) return;

                var path = GetZapretProfilesPath(engine);
                var profiles = ReadZapretProfiles(path);
                var existing = profiles.FindIndex(p => string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase));
                if (existing >= 0)
                {
                    var overwrite = System.Windows.MessageBox.Show(
                        LanguageManager.GetText("messages", "profile_overwrite_confirm").Replace("{0}", name),
                        LanguageManager.GetText("ui_texts", "profile_title"), MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (overwrite != MessageBoxResult.Yes) return;
                    profiles[existing] = new KeyValuePair<string, string>(profiles[existing].Key, parameters);
                    name = profiles[existing].Key;
                }
                else
                {
                    profiles.Add(new KeyValuePair<string, string>(name, parameters));
                }

                WriteZapretProfiles(path, profiles);
                ReloadPresetsAndSelect(engine, UserProfilePrefix + name);

                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "profile_saved").Replace("{0}", name),
                    LanguageManager.GetText("ui_texts", "profile_title"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "profile_error").Replace("{0}", ex.Message),
                    LanguageManager.GetText("messages", "error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteSelectedProfile(string engine)
        {
            try
            {
                var (_, combo, _, _) = GetProfileControls(engine);
                if (!(combo.SelectedItem is string selected) || !IsSelectedUserProfile(engine, combo)) return;
                var name = selected;

                var confirm = System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "profile_delete_confirm").Replace("{0}", name),
                    LanguageManager.GetText("ui_texts", "profile_title"), MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;

                var path = GetZapretProfilesPath(engine);
                var profiles = ReadZapretProfiles(path);
                profiles.RemoveAll(p => string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase));
                WriteZapretProfiles(path, profiles);
                ReloadPresetsAndSelect(engine, null);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "profile_error").Replace("{0}", ex.Message),
                    LanguageManager.GetText("messages", "error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReloadPresetsAndSelect(string engine, string? itemToSelect)
        {
            if (engine == "zapret2") LoadZapret2Presets(); else LoadZapretPresets();
            var (_, combo, _, _) = GetProfileControls(engine);
            if (itemToSelect != null)
            {
                // Kullanıcı profilleri listenin sonuna eklendiği için sondan geriye ara
                for (int i = combo.Items.Count - 1; i >= 0; i--)
                {
                    if (Equals(combo.Items[i], itemToSelect))
                    {
                        combo.SelectedIndex = i;
                        break;
                    }
                }
            }
            UpdateProfileDeleteButton(engine);
        }

        /// <summary>Basit isim giriş penceresi (temaya uyması için ana pencerenin renklerini kullanır).</summary>
        private string? PromptProfileName(string suggested)
        {
            var dialog = new Window
            {
                Title = LanguageManager.GetText("ui_texts", "profile_title"),
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Background = this.Background,
                Foreground = this.Foreground,
                FontFamily = this.FontFamily
            };

            var panel = new StackPanel { Margin = new Thickness(16), Width = 320 };
            panel.Children.Add(new TextBlock
            {
                Text = LanguageManager.GetText("ui_texts", "profile_name_prompt"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
            var box = new TextBox { Text = suggested, MaxLength = 40, Margin = new Thickness(0, 0, 0, 12) };
            panel.Children.Add(box);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var ok = new Button { Content = LanguageManager.GetText("buttons", "save"), MinWidth = 90, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
            var cancel = new Button { Content = LanguageManager.GetText("buttons", "cancel"), MinWidth = 90, IsCancel = true };
            ok.Click += (_, _) => dialog.DialogResult = true;
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);
            dialog.Content = panel;
            dialog.Loaded += (_, _) => { box.Focus(); box.SelectAll(); Keyboard.Focus(box); };

            return dialog.ShowDialog() == true ? box.Text : null;
        }

        // ------------------------------------------------------------------
        // Hizmeti durdur / başlat (Gelişmiş sekmesi)
        // ------------------------------------------------------------------

        private static readonly string[] PausableServices = { "zapret", "zapret2" };

        /// <summary>"sc query" çıktısındaki durum adı yerelleştirilmez (RUNNING/STOPPED...).</summary>
        internal static string? ParseScState(string scQueryOutput)
        {
            foreach (var line in scQueryOutput.Split('\n'))
            {
                var t = line.Trim();
                if (!t.StartsWith("STATE", StringComparison.OrdinalIgnoreCase)) continue;
                var parts = t.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                // STATE : 4  RUNNING
                var name = parts.LastOrDefault(p => p.All(ch => char.IsLetter(ch) || ch == '_') && p.ToUpperInvariant() == p && p.Length > 2);
                if (name != null && name != "STATE") return name;
            }
            return null;
        }

        private static async Task<string?> QueryServiceStateAsync(string serviceName)
        {
            try
            {
                var psi = new ProcessStartInfo("sc", $"query \"{serviceName}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = ConsoleToolEncoding,
                    StandardErrorEncoding = ConsoleToolEncoding,
                    RedirectStandardError = true
                };
                using var p = Process.Start(psi)!;
                var output = await p.StandardOutput.ReadToEndAsync();
                await p.WaitForExitAsync();
                if (!output.Contains("SERVICE_NAME")) return null;
                return ParseScState(output);
            }
            catch
            {
                return null;
            }
        }

        private Button? GetServiceToggleButton(string serviceName) => serviceName switch
        {
            "zapret" => btnZapretServiceToggle,
            "zapret2" => btnZapret2ServiceToggle,
            _ => null
        };

        /// <summary>UpdateAllServiceUIFromCache sonrasında çalışır: durdurulmuş hizmetleri işaretler.</summary>
        private async Task RefreshPausableServiceStatesAsync()
        {
            foreach (var svc in PausableServices)
            {
                var state = await QueryServiceStateAsync(svc);
                await Dispatcher.InvokeAsync(() => ApplyServiceRunState(svc, state));
            }
        }

        private void ApplyServiceRunState(string serviceName, string? state)
        {
            var toggle = GetServiceToggleButton(serviceName);
            if (toggle == null) return;

            if (state == null)
            {
                toggle.Visibility = Visibility.Collapsed;
                return;
            }

            toggle.Visibility = Visibility.Visible;
            toggle.IsEnabled = true;
            var running = state == "RUNNING" || state == "START_PENDING";
            toggle.Content = LanguageManager.GetText("buttons", running ? "service_stop" : "service_start");
            toggle.Tag = running ? "stop" : "start";

            if (!running)
            {
                var ellipse = GetStatusEllipse(serviceName);
                var text = GetStatusTextBlock(serviceName);
                if (ellipse != null) ellipse.Fill = System.Windows.Media.Brushes.Orange;
                if (text != null) text.Text = LanguageManager.GetText("ui_texts", "service_stopped");
            }
        }

        private async void BtnZapretServiceToggle_Click(object sender, RoutedEventArgs e) => await ToggleServiceAsync("zapret");
        private async void BtnZapret2ServiceToggle_Click(object sender, RoutedEventArgs e) => await ToggleServiceAsync("zapret2");

        private async Task ToggleServiceAsync(string serviceName)
        {
            var toggle = GetServiceToggleButton(serviceName);
            var start = (toggle?.Tag as string) == "start";
            if (toggle != null) toggle.IsEnabled = false;

            var logPath = serviceName == "zapret2" ? GetZapret2LogPath() : GetZapretLogPath();
            AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] '{serviceName}' hizmeti {(start ? "başlatılıyor" : "durduruluyor")} (kullanıcı isteği)...\n");

            string? state = null;
            try
            {
                var psi = new ProcessStartInfo("sc", $"{(start ? "start" : "stop")} \"{serviceName}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = ConsoleToolEncoding,
                    StandardErrorEncoding = ConsoleToolEncoding,
                    RedirectStandardError = true
                };
                using (var p = Process.Start(psi)!)
                {
                    var output = await p.StandardOutput.ReadToEndAsync();
                    await p.WaitForExitAsync();
                    AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] sc çıktısı (kod {p.ExitCode}): {output.Trim()}\n");
                }

                var wanted = start ? "RUNNING" : "STOPPED";
                for (int i = 0; i < 20; i++)
                {
                    state = await QueryServiceStateAsync(serviceName);
                    if (state == wanted || state == null) break;
                    await Task.Delay(500);
                }

                // Durdurulan winws sürecinin kalıntısı varsa (sc stop bazen alt süreci bırakır) temizle
                if (!start && state == "STOPPED")
                {
                    var expectedDir = serviceName == "zapret2" ? "zapret-winws2" : "zapret-winws";
                    foreach (var exe in new[] { "winws", "winws2" })
                    {
                        foreach (var proc in Process.GetProcessesByName(exe))
                        {
                            try
                            {
                                var path = proc.MainModule?.FileName;
                                if (string.IsNullOrEmpty(path) || path.IndexOf(expectedDir, StringComparison.OrdinalIgnoreCase) >= 0)
                                    proc.Kill();
                            }
                            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                            proc.Dispose();
                        }
                    }
                }

                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] '{serviceName}' durumu: {state ?? "?"}\n");

                if ((start && state != "RUNNING") || (!start && state != "STOPPED"))
                {
                    System.Windows.MessageBox.Show(
                        LanguageManager.GetText("messages", "service_toggle_failed").Replace("{0}", serviceName).Replace("{1}", state ?? "?"),
                        LanguageManager.GetText("messages", "warning_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] HATA: {ex.Message}\n");
                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "service_toggle_failed").Replace("{0}", serviceName).Replace("{1}", ex.Message),
                    LanguageManager.GetText("messages", "error"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                await RefreshServiceStatusesAsync();
            }
        }

        private void UpdateZapretProfileTexts()
        {
            try
            {
                tooltipZapretProfileSave.Content = LanguageManager.GetText("ui_texts", "tooltip_profile_save");
                tooltipZapret2ProfileSave.Content = LanguageManager.GetText("ui_texts", "tooltip_profile_save");
                tooltipZapretProfileDelete.Content = LanguageManager.GetText("ui_texts", "tooltip_profile_delete");
                tooltipZapret2ProfileDelete.Content = LanguageManager.GetText("ui_texts", "tooltip_profile_delete");
                tooltipZapretServiceToggle.Content = LanguageManager.GetText("ui_texts", "tooltip_service_toggle");
                tooltipZapret2ServiceToggle.Content = LanguageManager.GetText("ui_texts", "tooltip_service_toggle");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Profil metinleri güncellenemedi: {ex.Message}");
            }
        }
    }
}
