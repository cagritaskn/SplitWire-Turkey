#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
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

        /// <summary>
        /// #196: GoodbyeDPI dosyaları kopyalanırken x86/x86_64 klasörleri önce tamamen siliniyordu.
        /// Hizmet çalışırken WinDivert64.sys çekirdeğe yüklü olduğu için silinemiyor ve kurulum
        /// "Access to the path 'WinDivert64.sys' is denied" ile duruyordu. Artık klasör silinmiyor;
        /// aynı içerikteki dosyalar atlanıyor, farklı olan kilitli bir dosya için önce GoodbyeDPI
        /// hizmeti ve WinDivert sürücüsü durdurulup bir kez daha deneniyor.
        /// </summary>
        internal static void CopyDirectorySkipIdentical(string sourceDir, string destDir, Action? stopUsers = null)
        {
            Directory.CreateDirectory(destDir);
            foreach (var dir in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(dir.Replace(sourceDir, destDir));

            var stopped = false;
            foreach (var src in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                var dst = src.Replace(sourceDir, destDir);
                if (FilesIdentical(src, dst)) continue;
                try
                {
                    File.Copy(src, dst, true);
                }
                catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && !stopped && stopUsers != null)
                {
                    stopped = true;
                    stopUsers();
                    File.Copy(src, dst, true);
                }
            }
        }

        private static bool FilesIdentical(string a, string b)
        {
            try
            {
                if (!File.Exists(b)) return false;
                var fa = new FileInfo(a);
                var fb = new FileInfo(b);
                if (fa.Length != fb.Length) return false;
                using var sha = System.Security.Cryptography.SHA256.Create();
                using var sa = new FileStream(a, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var sb = new FileStream(b, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                return sha.ComputeHash(sa).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(sb));
            }
            catch
            {
                return false;
            }
        }

        private static void StopGoodbyeDPIAndWinDivert()
        {
            // Önce GoodbyeDPI servisini ve sürecini durdur ki WinDivert sürücü handle'ı serbest kalsın
            try { RunHidden("sc.exe", "stop GoodbyeDPI", 15000); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            foreach (var p in Process.GetProcessesByName("goodbyedpi"))
            {
                using (p)
                {
                    try { p.Kill(true); p.WaitForExit(5000); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                }
            }
            foreach (var svc in new[] { "WinDivert", "WinDivert14" })
            {
                try { RunHidden("sc.exe", $"stop {svc}", 15000); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            }
            System.Threading.Thread.Sleep(1000);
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
