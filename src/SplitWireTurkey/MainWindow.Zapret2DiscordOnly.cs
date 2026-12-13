using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SplitWireTurkey
{
    /// <summary>
    /// zapret2 (winws2 1.0.9+) süreç filtresi: "Sadece Discord uygulamasına uygula" açıkken DPI
    /// atlatma yalnızca Discord süreçlerinin bağlantılarına uygulanır. Tarayıcılar, oyunlar ve
    /// diğer programların trafiği hiç değiştirilmez; bu yüzden bazı hazır ayarların başka
    /// sitelerde yaptığı bozulmalar (ör. sahte paket kullanan ayarlar) Discord dışına taşmaz.
    /// winws2 süreç adını bağlantının ilk paketinde netstat tablosundan bulur.
    /// </summary>
    public partial class MainWindow
    {
        internal const string Zapret2DiscordAppList =
            "--applist=discord:Discord.exe,DiscordPTB.exe,DiscordCanary.exe,Update.exe";

        /// <summary>
        /// Uygulama listesini tanımlar ve her profile (ilk profil ve her --new'den sonrakiler)
        /// --filter-applist=discord ekler. Zaten applist içeren parametrelere dokunmaz.
        /// </summary>
        internal static string ApplyZapret2DiscordOnly(string parameters)
        {
            if (string.IsNullOrWhiteSpace(parameters) || parameters.Contains("--applist=") || parameters.Contains("--filter-applist"))
                return parameters;

            var withFilters = Regex.Replace(parameters, @"(^|\s)--new(\s|$)", "$1--new --filter-applist=discord$2");
            return $"{Zapret2DiscordAppList} --filter-applist=discord {withFilters}".Trim();
        }

        private void UpdateZapret2DiscordOnlyTexts()
        {
            try
            {
                txtZapret2DiscordOnly.Text = LanguageManager.GetText("ui_texts", "zapret2_discord_only");
                tooltipZapret2DiscordOnly.Content = LanguageManager.GetText("ui_texts", "tooltip_zapret2_discord_only");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Zapret2 Discord metinleri güncellenemedi: {ex.Message}");
            }
        }
    }
}
