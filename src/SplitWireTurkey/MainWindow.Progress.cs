#nullable enable
using System;
using System.Windows;

namespace SplitWireTurkey
{
    /// <summary>
    /// Yükleme ekranındaki (spinner) yazı: "İşlem devam ediyor..." yerine o anda yapılan adım.
    /// Kurulum ve kaldırma akışlarının ortak yardımcı metotları başında çağrılır, böylece her akış
    /// kendi adımlarını gösterir. Yükleme ekranı açık değilse hiçbir şey yapmaz. Otomatik kurulum
    /// kendi ayrıntılı metnini (deneme sırası, tarama ilerlemesi) gösterdiği için o sırada ezilmez.
    /// </summary>
    public partial class MainWindow
    {
        /// <summary>Doluyken alt adımlar yazıyı değiştirmez (ör. hızlı geçişte "X ayarına geçiliyor...").</summary>
        private bool _progressPinned;

        private void ProgressStep(string key, string? arg = null)
        {
            if (_autoSetupRunning || _progressPinned) return;
            try
            {
                var text = LanguageManager.GetText("progress", key);
                if (arg != null) text = text.Replace("{0}", arg);
                Dispatcher.InvokeAsync(() =>
                {
                    if (loadingOverlay != null && loadingOverlay.Visibility == Visibility.Visible && loadingText != null)
                        loadingText.Text = text;
                });
            }
            catch
            {
                // yalnızca görsel bilgi; hata kurulumu etkilememeli
            }
        }
    }
}
