using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SplitWireTurkey
{
    /// <summary>
    /// Dil yönetimi için sınıf
    /// </summary>
    public static class LanguageManager
    {
        private sealed record LanguageState(string Language, Dictionary<string, object> Translations);
        private static volatile LanguageState _state = new LanguageState("TR", new Dictionary<string, object>());

        /// <summary>
        /// Mevcut dil
        /// </summary>
        public static string CurrentLanguage => _state.Language;

        /// <summary>
        /// Dil dosyasını yükler
        /// </summary>
        public static bool LoadLanguage(string languageCode, string baseDirectory = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(languageCode))
                {
                    return false;
                }

                var rootDir = string.IsNullOrWhiteSpace(baseDirectory) ? AppDomain.CurrentDomain.BaseDirectory : baseDirectory;
                var effectiveLanguage = languageCode;
                var languagePath = Path.Combine(rootDir, "res", "Languages", $"{languageCode.ToLowerInvariant()}.json");
                
                if (!File.Exists(languagePath))
                {
                    // Fallback olarak TR dilini dene
                    if (!string.Equals(languageCode, "TR", StringComparison.OrdinalIgnoreCase))
                    {
                        effectiveLanguage = "TR";
                        languagePath = Path.Combine(rootDir, "res", "Languages", "tr.json");
                    }
                    
                    if (!File.Exists(languagePath))
                    {
                        return false;
                    }
                }

                var jsonContent = File.ReadAllText(languagePath);
                var translations = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent);
                if (translations == null)
                {
                    return false;
                }

                _state = new LanguageState(effectiveLanguage, translations);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Dil yüklenirken hata: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Çeviri metnini alır
        /// </summary>
        public static string GetText(string key, params object[] args)
        {
            try
            {
                var translations = _state.Translations;
                if (translations == null || !translations.ContainsKey(key))
                {
                    return key; // Anahtar bulunamazsa anahtarı döndür
                }

                var value = translations[key];
                
                if (value is JsonElement element)
                {
                    var text = element.GetString();
                    if (string.IsNullOrEmpty(text))
                    {
                        return key;
                    }

                    // String.Format benzeri işlem
                    if (args != null && args.Length > 0)
                    {
                        try
                        {
                            return string.Format(text, args);
                        }
                        catch
                        {
                            return text;
                        }
                    }

                    return text;
                }

                return key;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Çeviri alınırken hata: {ex.Message}");
                return key;
            }
        }

        /// <summary>
        /// İç içe geçmiş çeviri anahtarından metin alır (örn: "tabs.main")
        /// </summary>
        public static string GetText(string category, string key, params object[] args)
        {
            try
            {
                var translations = _state.Translations;
                if (translations == null || !translations.ContainsKey(category))
                {
                    return $"{category}.{key}";
                }

                var categoryValue = translations[category];
                if (categoryValue is JsonElement categoryElement &&
                    categoryElement.ValueKind == JsonValueKind.Object &&
                    categoryElement.TryGetProperty(key, out var element) &&
                    element.ValueKind == JsonValueKind.String)
                {
                    var text = element.GetString();
                    if (string.IsNullOrEmpty(text))
                    {
                        return $"{category}.{key}";
                    }

                    // String.Format benzeri işlem
                    if (args != null && args.Length > 0)
                    {
                        try
                        {
                            return string.Format(text, args);
                        }
                        catch
                        {
                            return text;
                        }
                    }

                    return text;
                }

                return $"{category}.{key}";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"İç içe çeviri alınırken hata: {ex.Message}");
                return $"{category}.{key}";
            }
        }
    }
}
