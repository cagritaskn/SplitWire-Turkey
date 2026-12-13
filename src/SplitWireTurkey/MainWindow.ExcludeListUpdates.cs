using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace SplitWireTurkey
{
    public partial class MainWindow
    {
        // #223: Netflix videoları yalnızca netflix.com dışlanınca açılmıyor; içerik bu CDN
        // alan adlarından geliyor. Anahtar: listede zaten bulunması gereken "ana" alan adı.
        private static readonly (string Anchor, string[] Domains)[] _excludeListAdditions =
        {
            ("netflix.com", new[] { "netflix.net", "nflxext.com", "nflxvideo.net", "nflxso.net", "nflximg.com", "nflximg.net" }),
        };

        /// <summary>
        /// Güncelleyen kullanıcıların LocalAppData'daki dışlama listelerine yeni varsayılan
        /// alan adlarını ekler. Sadece ana alan adı (ör. netflix.com) listede varsa ekleme
        /// yapılır: kullanıcı onu silmişse kararına dokunulmaz; "Kullan" kapalıyken boşaltılmış
        /// aktif liste de boş kalır (yedek dosya güncellenir).
        /// </summary>
        internal static bool AddMissingExcludeDomains(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var text = File.ReadAllText(path);
                var newline = text.Contains("\r\n") ? "\r\n" : "\n";
                var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).ToList();
                var present = new HashSet<string>(lines.Select(l => l.Trim()), StringComparer.OrdinalIgnoreCase);
                var changed = false;

                foreach (var (anchor, domains) in _excludeListAdditions)
                {
                    var anchorIndex = lines.FindIndex(l => string.Equals(l.Trim(), anchor, StringComparison.OrdinalIgnoreCase));
                    if (anchorIndex < 0) continue;
                    var missing = domains.Where(d => !present.Contains(d)).ToList();
                    if (missing.Count == 0) continue;
                    lines.InsertRange(anchorIndex + 1, missing);
                    foreach (var d in missing) present.Add(d);
                    changed = true;
                }

                if (changed)
                    File.WriteAllText(path, string.Join(newline, lines));
                return changed;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Dışlama listesi güncellenemedi ({path}): {ex.Message}");
                return false;
            }
        }

        private void UpdateExcludeListsForExistingUsers()
        {
            try
            {
                var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SplitWire-Turkey");
                foreach (var dir in new[] { Path.Combine(root, "Zapret", "zapret-winws"), Path.Combine(root, "Zapret2", "zapret-winws2") })
                {
                    AddMissingExcludeDomains(Path.Combine(dir, "splitwire-exclude.txt"));
                    AddMissingExcludeDomains(Path.Combine(dir, "splitwire-exclude.backup.txt"));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Dışlama listeleri güncellenemedi: {ex.Message}");
            }
        }
    }
}
