#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// Yıldızlı hazır ayarlar ve hızlı geçiş (#233).
    ///
    /// Hazır ayar listesinin yanındaki ☆ ile herhangi bir hazır ayar (veya kullanıcı profili)
    /// yıldızlanır. Altındaki "Hızlı geçiş" satırında yalnızca yıldızlı ayarlar listelenir;
    /// "Geçiş Yap" kurulu hizmeti seçilen ayarla yeniden kurar (temizlik, DNS ve dosya kopyalama
    /// adımları olmadan, birkaç saniyede). Geçiş yalnızca o motorun hizmeti kuruluyken etkindir:
    /// ilk kurulum her zaman normal kurulum düğmeleriyle yapılır.
    ///
    /// Yıldızlar ve en son geçilen ayar HKCU\Software\SplitWire-Turkey altında saklanır.
    /// Arayüz koddan oluşturulur ve mevcut hazır ayar satırının altına eklenir.
    /// </summary>
    public partial class MainWindow
    {
        private const string RegistryPath = @"Software\SplitWire-Turkey";
        internal const string StarOn = "★";
        internal const string StarOff = "☆";

        private sealed class QuickSwitchUi
        {
            public Button Star = null!;
            public ComboBox Combo = null!;
            public Button Switch = null!;
            public TextBlock Label = null!;
            public TextBlock Active = null!;
            public FrameworkElement Row = null!;
        }

        private readonly Dictionary<string, QuickSwitchUi> _quickSwitch = new();
        private static readonly string[] StarEngines = { "zapret", "zapret2", "goodbyedpi" };

        private static string EngineServiceNameOf(string engine) => engine switch
        {
            "zapret2" => "zapret2",
            "goodbyedpi" => "GoodbyeDPI",
            _ => "zapret"
        };

        private static string EngineTitleOf(string engine) => engine switch
        {
            "zapret2" => "Zapret2",
            "goodbyedpi" => "GoodbyeDPI",
            _ => "Zapret"
        };

        private ComboBox PresetComboOf(string engine) => engine switch
        {
            "zapret2" => cmbZapret2Presets,
            "goodbyedpi" => cmbGoodbyeDPIPresets,
            _ => cmbZapretPresets
        };

        private static string? ItemName(object? item) => item switch
        {
            string s => s,
            ComboBoxItem ci => ci.Content?.ToString(),
            _ => null
        };

        // ------------------------------------------------------------------
        // Kayıt defteri
        // ------------------------------------------------------------------

        internal static List<string> ReadStarredPresets(string engine)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
                if (key?.GetValue($"StarredPresets_{engine}") is string[] values)
                    return values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList();
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            return new List<string>();
        }

        private static void WriteStarredPresets(string engine, IEnumerable<string> names)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
                key.SetValue($"StarredPresets_{engine}", names.Distinct().ToArray(), RegistryValueKind.MultiString);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Yıldızlı ayarlar kaydedilemedi: {ex.Message}");
            }
        }

        private static string? ReadActiveQuickPreset(string engine)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
                return key?.GetValue($"QuickSwitchActive_{engine}") as string;
            }
            catch { return null; }
        }

        private static void WriteActiveQuickPreset(string engine, string? name)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
                if (name == null) key.DeleteValue($"QuickSwitchActive_{engine}", false);
                else key.SetValue($"QuickSwitchActive_{engine}", name);
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
        }

        // ------------------------------------------------------------------
        // Arayüz
        // ------------------------------------------------------------------

        /// <summary>MainWindow_Loaded'dan bir kez çağrılır.</summary>
        private void InitStarredPresets()
        {
            foreach (var engine in StarEngines)
            {
                try
                {
                    BuildQuickSwitchUi(engine);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"{engine} hızlı geçiş arayüzü oluşturulamadı: {ex.Message}");
                }
            }
            UpdateStarredPresetTexts();
            RefreshQuickSwitchAll();
        }

        private void BuildQuickSwitchUi(string engine)
        {
            var combo = PresetComboOf(engine);
            if (combo.Parent is not Panel presetPanel) return;
            // Hazır ayar satırı: presetPanel (etiket + liste + profil düğmeleri) onun da üstünde,
            // Grid'e yerleşmiş yatay satır var. Satır dikey bir kabın içine alınır, altına
            // hızlı geçiş satırı eklenir.
            if (presetPanel.Parent is not StackPanel outerRow || outerRow.Parent is not Grid grid) return;

            var font = TryFindResource("PoppinsRegular") as FontFamily ?? FontFamily;
            var outlined = TryFindResource("MaterialDesignOutlinedButton") as Style;

            var ui = new QuickSwitchUi();
            ui.Star = new Button
            {
                Visibility = Visibility.Collapsed,
                Content = StarOff,
                Width = 28,
                Height = 26,
                Padding = new Thickness(0),
                Margin = new Thickness(6, 0, 0, 0),
                FontSize = 15,
                Style = outlined
            };
            ToolTipService.SetInitialShowDelay(ui.Star, 500);
            ToolTipService.SetShowOnDisabled(ui.Star, true);
            ui.Star.Click += (_, _) => ToggleStar(engine);
            presetPanel.Children.Add(ui.Star);

            var row = new StackPanel { Visibility = Visibility.Collapsed, Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = outerRow.HorizontalAlignment };
            ui.Label = new TextBlock { FontWeight = FontWeights.Bold, FontFamily = font, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            ui.Combo = new ComboBox { MinWidth = 155, MaxWidth = 260, FontFamily = font };
            ui.Switch = new Button { Height = 26, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(8, 0, 0, 0), FontFamily = font, Style = outlined };
            ToolTipService.SetShowOnDisabled(ui.Switch, true);
            ToolTipService.SetShowOnDisabled(ui.Combo, true);
            ui.Switch.Click += async (_, _) => await QuickSwitchAsync(engine);
            ui.Active = new TextBlock { FontFamily = font, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), Foreground = Brushes.Green };
            row.Children.Add(ui.Label);
            row.Children.Add(ui.Combo);
            row.Children.Add(ui.Switch);
            row.Children.Add(ui.Active);
            ui.Row = row;

            var rowIndex = Grid.GetRow(outerRow);
            var wrapper = new StackPanel { Orientation = Orientation.Vertical, Margin = outerRow.Margin, HorizontalAlignment = outerRow.HorizontalAlignment };
            Grid.SetRow(wrapper, rowIndex);
            var index = grid.Children.IndexOf(outerRow);
            grid.Children.Remove(outerRow);
            outerRow.Margin = new Thickness(0);
            wrapper.Children.Add(outerRow);
            wrapper.Children.Add(row);
            grid.Children.Insert(index, wrapper);

            var id = EngineTitleOf(engine);
            System.Windows.Automation.AutomationProperties.SetAutomationId(ui.Star, $"btn{id}Star");
            System.Windows.Automation.AutomationProperties.SetAutomationId(ui.Combo, $"cmb{id}QuickSwitch");
            System.Windows.Automation.AutomationProperties.SetAutomationId(ui.Switch, $"btn{id}QuickSwitch");
            System.Windows.Automation.AutomationProperties.SetAutomationId(ui.Active, $"txt{id}QuickSwitchActive");

            combo.SelectionChanged += (_, _) => { UpdateStarButton(engine); RefreshQuickSwitch(engine); };
            ui.Combo.SelectionChanged += (_, _) => UpdateQuickSwitchButton(engine, ui);
            _quickSwitch[engine] = ui;
        }

        private void UpdateStarredPresetTexts()
        {
            foreach (var (engine, ui) in _quickSwitch)
            {
                ui.Label.Text = LanguageManager.GetText("ui_texts", "quick_switch_label");
                ui.Switch.Content = LanguageManager.GetText("buttons", "quick_switch");
                UpdateStarButton(engine);
                RefreshQuickSwitch(engine);
            }
        }

        private void UpdateStarButton(string engine)
        {
            if (!_quickSwitch.TryGetValue(engine, out var ui)) return;
            var name = ItemName(PresetComboOf(engine).SelectedItem);
            var starred = name != null && ReadStarredPresets(engine).Contains(name);
            ui.Star.Content = starred ? StarOn : StarOff;
            // Yıldızsızken + / − düğmeleriyle aynı stil rengi kullanılır: sabit bir renk
            // (ör. tema gövde rengi) aydınlık ya da karanlık modda zeminle aynı kalabiliyordu.
            if (starred) ui.Star.Foreground = Brushes.Goldenrod;
            else ui.Star.ClearValue(ForegroundProperty);
            ui.Star.IsEnabled = name != null;
            ui.Star.ToolTip = LanguageManager.GetText("ui_texts", starred ? "tooltip_star_remove" : "tooltip_star_add");
        }

        private void ToggleStar(string engine)
        {
            var name = ItemName(PresetComboOf(engine).SelectedItem);
            if (name == null) return;
            var starred = ReadStarredPresets(engine);
            if (!starred.Remove(name)) starred.Add(name);
            WriteStarredPresets(engine, starred);
            UpdateStarButton(engine);
            RefreshQuickSwitch(engine);
        }

        /// <summary>Hizmet durumları yenilendiğinde (UpdateAllServiceUIFromCache) çağrılır.</summary>
        private void RefreshQuickSwitchAll()
        {
            foreach (var engine in _quickSwitch.Keys.ToList()) RefreshQuickSwitch(engine);
        }

        private bool _refreshingQuickSwitch;

        private void RefreshQuickSwitch(string engine)
        {
            if (!_quickSwitch.TryGetValue(engine, out var ui)) return;
            // Liste temizlenip yeniden seçilirken doğan SelectionChanged olayları tekrar buraya
            // dönebilir; iç içe çağrıyı yok say.
            if (_refreshingQuickSwitch) return;
            _refreshingQuickSwitch = true;
            try
            {
                var available = PresetComboOf(engine).Items.Cast<object>().Select(ItemName).Where(n => n != null).ToHashSet();
                var starred = ReadStarredPresets(engine).Where(available.Contains).ToList();

                var previous = ItemName(ui.Combo.SelectedItem);
                ui.Combo.Items.Clear();
                foreach (var name in starred) ui.Combo.Items.Add(name);

                var active = ReadActiveQuickPreset(engine);
                var select = previous != null && starred.Contains(previous) ? previous
                    : active != null && starred.Contains(active) ? active
                    : starred.FirstOrDefault();
                if (select != null) ui.Combo.SelectedItem = select;

                var service = EngineServiceNameOf(engine);
                var installed = _serviceStatusCache.TryGetValue(service, out var inst) && inst;
                // Motor kurulu değilken yıldız ve hızlı geçiş hiç gösterilmez. Kuruluyken yıldız
                // görünür; hızlı geçiş satırı en az bir yıldızlı ayar varsa görünür.
                var enabled = installed && starred.Count > 0;
                ui.Combo.IsEnabled = enabled;
                UpdateQuickSwitchButton(engine, ui);
                ui.Star.Visibility = installed ? Visibility.Visible : Visibility.Collapsed;
                var rowWasVisible = ui.Row.Visibility == Visibility.Visible;
                ui.Row.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
                if (rowWasVisible != enabled) ResizeEngineTabIfSelected(engine);

                var hint = starred.Count == 0
                    ? LanguageManager.GetText("ui_texts", "tooltip_quick_switch_no_stars")
                    : !installed
                        ? LanguageManager.GetText("ui_texts", "tooltip_quick_switch_not_installed").Replace("{0}", EngineTitleOf(engine))
                        : LanguageManager.GetText("ui_texts", "tooltip_quick_switch");
                ui.Combo.ToolTip = hint;
                ui.Row.Opacity = enabled ? 1.0 : 0.55;

                ui.Active.Text = installed && active != null && starred.Contains(active)
                    ? LanguageManager.GetText("ui_texts", "quick_switch_active").Replace("{0}", active)
                    : string.Empty;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"{engine} hızlı geçiş yenilenemedi: {ex.Message}");
            }
            finally
            {
                _refreshingQuickSwitch = false;
            }
        }

        /// <summary>
        /// Geçiş Yap yalnızca listede şu an çalışan ayardan farklı bir yıldızlı ayar seçiliyken
        /// etkindir; çalışan ayar seçiliyse geçilecek bir şey yoktur.
        /// </summary>
        private void UpdateQuickSwitchButton(string engine, QuickSwitchUi ui)
        {
            var selected = ItemName(ui.Combo.SelectedItem);
            var isActive = selected != null && selected == ReadActiveQuickPreset(engine);
            ui.Switch.IsEnabled = ui.Combo.IsEnabled && selected != null && !isActive;
            ui.Switch.ToolTip = !ui.Combo.IsEnabled
                ? ui.Combo.ToolTip
                : isActive
                    ? LanguageManager.GetText("ui_texts", "tooltip_quick_switch_already_active")
                    : LanguageManager.GetText("ui_texts", "tooltip_quick_switch");
        }

        private static string NormalizeParameters(string? parameters) =>
            string.Join(" ", (parameters ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>
        /// Hizmet "Önayarlı Hizmet Kur" / "Hizmet Kur" ile kurulduğunda hızlı geçişin çalışan ayar
        /// bilgisini günceller: kutudaki parametreler seçili hazır ayarla aynıysa o ayar, elle
        /// düzenlenmişse hiçbiri çalışan ayar sayılır.
        /// </summary>
        private void RecordInstalledPreset(string engine, string installedParameters)
        {
            try
            {
                var name = ItemName(PresetComboOf(engine).SelectedItem);
                var matches = name != null
                    && NormalizeParameters(GetPresetParameters(engine, name)) == NormalizeParameters(installedParameters);
                WriteActiveQuickPreset(engine, matches ? name : null);
                RefreshQuickSwitch(engine);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"{engine} çalışan ayar kaydedilemedi: {ex.Message}");
            }
        }

        private static string? ReadServiceImagePath(string service)
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{service}");
                return key?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            }
            catch { return null; }
        }

        /// <summary>Hizmeti kayıtlı komut satırıyla yeniden oluşturup başlatır.</summary>
        private static bool RestoreServiceFromImagePath(string service, string imagePath)
        {
            try
            {
                RunHidden("sc.exe", $"stop \"{service}\"", 10000);
                RunHidden("sc.exe", $"delete \"{service}\"", 10000);
                System.Threading.Thread.Sleep(1500);
                var bin = imagePath.Replace("\\\"", "\"").Replace("\"", "\\\"");
                var create = RunHidden("sc.exe", $"create \"{service}\" binPath= \"{bin}\" start= auto DisplayName= \"{service}\"", 15000);
                if (create.ExitCode != 0) return false;
                RunHidden("sc.exe", $"start \"{service}\"", 15000);
                for (int i = 0; i < 10; i++)
                {
                    if (RunHidden("sc.exe", $"query \"{service}\"", 5000).Output.Contains("RUNNING")) return true;
                    System.Threading.Thread.Sleep(500);
                }
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            return false;
        }

        /// <summary>Hızlı geçiş satırı görünürken sekme yüksekliğine eklenen pay.</summary>
        private double QuickSwitchExtraHeight(string engine) =>
            _quickSwitch.TryGetValue(engine, out var ui) && ui.Row.Visibility == Visibility.Visible ? 45 : 0;

        private void ResizeEngineTabIfSelected(string engine)
        {
            try
            {
                if (engine == "zapret" && tabZapret.IsSelected) UpdateZapretWindowSize();
                else if (engine == "zapret2" && tabZapret2.IsSelected) UpdateZapret2WindowSize();
                else if (engine == "goodbyedpi" && tabGoodbyeDPI.IsSelected) UpdateGoodbyeDPIWindowSize();
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
        }

        /// <summary>
        /// Otomatik kurulumun bulduğu ayarı "Otomatik Kurulum Ayarı N" adlı kullanıcı profili olarak
        /// kaydeder, yıldızlar ve hızlı geçişte etkin ayar yapar. Aynı parametreler zaten bir profilde
        /// varsa yenisi açılmaz. Combo'daki görünen adı döndürür.
        /// </summary>
        private string? SaveAutoSetupResultAsStarred(AutoEngine autoEngine, AutoCandidate winner)
        {
            var engine = autoEngine switch { AutoEngine.Zapret => "zapret", AutoEngine.Zapret2 => "zapret2", _ => "goodbyedpi" };
            var parameters = winner.Parameters.Replace("\r", " ").Replace("\n", " ").Trim();
            if (engine == "goodbyedpi")
                parameters = System.Text.RegularExpressions.Regex.Replace(parameters, @"\s*--blacklist\s+(""[^""]*""|\S+)", "").Trim();
            if (parameters.Length == 0) return null;

            static string Norm(string s) => System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
            var path = GetZapretProfilesPath(engine);
            var profiles = ReadZapretProfiles(path);
            var name = profiles.FirstOrDefault(p => Norm(p.Value) == Norm(parameters)).Key;
            if (name == null)
            {
                var template = LanguageManager.GetText("auto_setup", "starred_profile_name");
                if (string.IsNullOrWhiteSpace(template) || !template.Contains("{0}")) template = "Otomatik Kurulum Ayarı {0}";
                var pattern = "^" + System.Text.RegularExpressions.Regex.Escape(template).Replace("\\{0}", @"(\d+)") + "$";
                var next = profiles
                    .Select(p => System.Text.RegularExpressions.Regex.Match(p.Key, pattern))
                    .Where(m => m.Success)
                    .Select(m => int.Parse(m.Groups[1].Value))
                    .DefaultIfEmpty(0).Max() + 1;
                name = SanitizeProfileName(template.Replace("{0}", next.ToString()));
                profiles.Add(new KeyValuePair<string, string>(name, parameters));
                WriteZapretProfiles(path, profiles);
            }

            var display = UserProfilePrefix + name;
            if (engine == "goodbyedpi")
            {
                LoadGoodbyeDPIPresets();
            }
            else
            {
                ReloadPresetsAndSelect(engine, display);
            }

            var starred = ReadStarredPresets(engine);
            if (!starred.Contains(display)) { starred.Add(display); WriteStarredPresets(engine, starred); }
            WriteActiveQuickPreset(engine, display);
            UpdateStarButton(engine);
            RefreshQuickSwitch(engine);
            return display;
        }

        private string? GetPresetParameters(string engine, string name)
        {
            var combo = PresetComboOf(engine);
            if (engine == "goodbyedpi")
            {
                var p = GetGoodbyeDPIPresetParameters(name);
                return string.IsNullOrWhiteSpace(p) ? null : p.Trim();
            }
            var list = engine == "zapret2" ? _zapret2Presets : _zapretPresets;
            var idx = combo.Items.Cast<object>().Select(ItemName).ToList().IndexOf(name);
            return idx >= 0 && idx < list.Count ? list[idx] : null;
        }

        private async Task QuickSwitchAsync(string engine)
        {
            if (!_quickSwitch.TryGetValue(engine, out var ui)) return;
            var name = ItemName(ui.Combo.SelectedItem);
            if (name == null) return;
            var parameters = GetPresetParameters(engine, name);
            var logPath = engine switch
            {
                "zapret2" => GetZapret2LogPath(),
                "goodbyedpi" => GetGoodbyeDPILogPath(),
                _ => GetZapretLogPath()
            };
            if (string.IsNullOrWhiteSpace(parameters))
            {
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Hızlı geçiş: '{name}' ayarının parametreleri bulunamadı.\n");
                return;
            }

            // Geçiş eski hizmeti silip yenisini kurar. Yeni ayar başlamazsa kullanıcı atlatmasız
            // kalmasın: eski hizmetin komut satırı saklanır ve gerekirse aynen geri kurulur.
            var service = EngineServiceNameOf(engine);
            var previousImagePath = ReadServiceImagePath(service);

            ShowLoading(true);
            ProgressStep("quick_switch", name);
            _progressPinned = true;
            var ok = false;
            try
            {
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Hızlı geçiş: '{name}' -> {parameters}\n");
                switch (engine)
                {
                    case "zapret2":
                        ok = await InstallZapret2ServiceDirectly(parameters, logPath);
                        break;
                    case "goodbyedpi":
                        if (chkGoodbyeDPIUseBlacklist.IsChecked == true)
                            parameters += $" --blacklist \"{Path.Combine(GetLocalAppDataGoodbyeDPIPath(), "blacklist.txt")}\"";
                        ok = await InstallGoodbyeDPIService(parameters, logPath);
                        if (ok)
                        {
                            foreach (var item in cmbGoodbyeDPIPresets.Items)
                            {
                                if (ItemName(item) == name) { cmbGoodbyeDPIPresets.SelectedItem = item; break; }
                            }
                            SaveGoodbyeDPIInstalledState();
                        }
                        break;
                    default:
                        ok = await InstallZapretServiceDirectly(parameters, logPath);
                        break;
                }
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Hızlı geçiş sonucu: {(ok ? "başarılı" : "başarısız")}\n");
                if (ok) WriteActiveQuickPreset(engine, name);
                else if (previousImagePath != null)
                {
                    var restored = await Task.Run(() => RestoreServiceFromImagePath(service, previousImagePath));
                    AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Önceki hizmet geri kuruldu: {(restored ? "evet" : "hayır")}\n");
                }
            }
            catch (Exception ex)
            {
                AppendLogSafe(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Hızlı geçiş hatası: {ex.Message}\n");
            }
            finally
            {
                _progressPinned = false;
                ShowLoading(false);
                _ = CheckAllServices();
            }

            if (!ok)
            {
                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "quick_switch_failed").Replace("{0}", name),
                    LanguageManager.GetText("messages", "error"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            RefreshQuickSwitch(engine);
        }
    }
}
