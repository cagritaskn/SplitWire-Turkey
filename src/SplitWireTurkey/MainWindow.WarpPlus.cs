#nullable enable
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using SplitWireTurkey.Services;

namespace SplitWireTurkey
{
    /// <summary>
    /// #115: WireSock/WARP kurulumunda isteğe bağlı WARP+ lisans anahtarı. Anahtar Ana Sayfa'daki
    /// "Klasör listesini özelleştir" panelinde girilir ve HKCU\Software\SplitWire-Turkey altında
    /// saklanır; her WireGuard profili oluşturulurken yeni cihaz bu anahtarın hesabına bağlanır.
    /// Anahtar geçersizse veya cihaz sınırı (5) doluysa ücretsiz WARP ile devam edilir.
    /// </summary>
    public partial class MainWindow
    {
        private const string REG_WARP_PLUS_KEY = "WarpPlusKey";
        private bool _warpPlusKeyLoading;

        private static string LoadWarpPlusKey()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(REG_KEY_PATH);
                return (key?.GetValue(REG_WARP_PLUS_KEY) as string ?? string.Empty).Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void SaveWarpPlusKey(string value)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(REG_KEY_PATH);
                if (string.IsNullOrWhiteSpace(value))
                    key.DeleteValue(REG_WARP_PLUS_KEY, false);
                else
                    key.SetValue(REG_WARP_PLUS_KEY, value.Trim(), RegistryValueKind.String);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"WARP+ anahtarı kaydedilemedi: {ex.Message}");
            }
        }

        private void TxtWarpPlusKey_Loaded(object sender, RoutedEventArgs e)
        {
            _warpPlusKeyLoading = true;
            txtWarpPlusKey.Text = LoadWarpPlusKey();
            _warpPlusKeyLoading = false;
            UpdateWarpPlusKeyValidation();
        }

        private void TxtWarpPlusKey_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (_warpPlusKeyLoading) return;
            UpdateWarpPlusKeyValidation();
            var text = txtWarpPlusKey.Text.Trim();
            if (text.Length == 0 || WireGuardService.IsValidWarpPlusKey(text))
                SaveWarpPlusKey(text);
        }

        private void UpdateWarpPlusKeyValidation()
        {
            var text = txtWarpPlusKey.Text.Trim();
            var invalid = text.Length > 0 && !WireGuardService.IsValidWarpPlusKey(text);
            txtWarpPlusKey.BorderBrush = invalid ? Brushes.OrangeRed : (Brush)FindResource("MaterialDesignDivider");
        }

        /// <summary>Tüm WireGuard profil oluşturma çağrıları buradan geçer.</summary>
        private async Task<bool> CreateWireGuardProfileAsync(string[]? extraFolders, bool includeBrowsers)
        {
            var rawKey = txtWarpPlusKey != null ? txtWarpPlusKey.Text.Trim() : LoadWarpPlusKey();
            _wireGuardService.WarpPlusLicenseKey = rawKey;
            var success = await _wireGuardService.CreateProfileAsync(extraFolders, includeBrowsers);

            if (_wireGuardService.LastWarpPlusResult == false)
            {
                var detail = _wireGuardService.LastWarpPlusError;
                System.Windows.MessageBox.Show(
                    LanguageManager.GetText("messages", "warp_plus_failed").Replace("{0}", detail),
                    LanguageManager.GetText("messages", "warning_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return success;
        }

        private void UpdateWarpPlusTexts()
        {
            try
            {
                txtWarpPlusLabel.Text = LanguageManager.GetText("ui_texts", "warp_plus_key");
                tooltipWarpPlusKey.Content = LanguageManager.GetText("ui_texts", "tooltip_warp_plus_key");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"WARP+ metinleri güncellenemedi: {ex.Message}");
            }
        }
    }
}
