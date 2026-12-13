using System;
using System.Diagnostics;
using System.Windows.Controls;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    /// <summary>
    /// #175 / #155: GoodbyeDPI sekmesi her açılışta ilk hazır ayarı ("Standart") ve açık
    /// "Blacklist kullan" anahtarını gösteriyordu. Kurulu hizmet farklı ayarla çalışırken arayüz
    /// varsayılanı gösterdiği için kullanıcılar yeniden başlatmadan sonra ayarın değiştiğini
    /// düşünüp yanlış ayarla yeniden kuruyordu. Artık hizmet başarıyla kurulduğunda kullanılan
    /// hazır ayar ve blacklist durumu kaydedilir, açılışta geri yüklenir.
    /// </summary>
    public partial class MainWindow
    {
        private const string REG_GOODBYEDPI_PRESET = "GoodbyeDPIPreset";
        private const string REG_GOODBYEDPI_USE_BLACKLIST = "GoodbyeDPIUseBlacklist";

        private void SaveGoodbyeDPIInstalledState()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(REG_KEY_PATH);
                if (key == null) return;
                if (cmbGoodbyeDPIPresets.SelectedItem is ComboBoxItem item && item.Content != null)
                    key.SetValue(REG_GOODBYEDPI_PRESET, item.Content.ToString()!, RegistryValueKind.String);
                key.SetValue(REG_GOODBYEDPI_USE_BLACKLIST, chkGoodbyeDPIUseBlacklist.IsChecked == true ? 1 : 0, RegistryValueKind.DWord);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GoodbyeDPI durumu kaydedilemedi: {ex.Message}");
            }
        }

        private static bool ReadSavedGoodbyeDPIUseBlacklist()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(REG_KEY_PATH);
                return key?.GetValue(REG_GOODBYEDPI_USE_BLACKLIST) is not int v || v != 0;
            }
            catch
            {
                return true;
            }
        }

        private void SelectSavedGoodbyeDPIPreset()
        {
            string? saved = null;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(REG_KEY_PATH);
                saved = key?.GetValue(REG_GOODBYEDPI_PRESET) as string;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GoodbyeDPI hazır ayarı okunamadı: {ex.Message}");
            }

            if (!string.IsNullOrEmpty(saved))
            {
                for (int i = 0; i < cmbGoodbyeDPIPresets.Items.Count; i++)
                {
                    if (cmbGoodbyeDPIPresets.Items[i] is ComboBoxItem item &&
                        string.Equals(item.Content?.ToString(), saved, StringComparison.Ordinal))
                    {
                        cmbGoodbyeDPIPresets.SelectedIndex = i;
                        return;
                    }
                }
            }

            cmbGoodbyeDPIPresets.SelectedIndex = 0;
        }
    }
}
