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

        // Sonradan eklenen Zapret hazır ayarları. Güncelleyen kullanıcıların LocalAppData'daki
        // presets.txt yalnızca dosya yoksa kopyalandığı için açılışta sona eklenir.
        // "Sahte Paketsiz": sahte paket/TTL kullanmaz (TCP sıra örtüşmesi + ters sıra). 14 Ara 2026
        // TT ölçümü: discord.com, gateway, cdn.discordapp.com, www.roblox.com açıldı; 8 engelsiz
        // kontrol sitesinde yan etki yok.
        internal static readonly string[] AddedZapretPresets =
        {
            "Türk Telekom Sahte Paketsiz:--wf-tcp=80,443 --dpi-desync=multidisorder --dpi-desync-split-seqovl=1 --dpi-desync-split-pos=2",
        };

        internal static bool AddMissingZapretPresets(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var text = File.ReadAllText(path);
                var newline = text.Contains("\r\n") ? "\r\n" : "\n";
                var names = new HashSet<string>(
                    text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                        .Where(l => l.Contains(':'))
                        .Select(l => l.Substring(0, l.IndexOf(':')).Trim()),
                    StringComparer.Ordinal);
                var missing = AddedZapretPresets.Where(p => !names.Contains(p.Substring(0, p.IndexOf(':')))).ToList();
                if (missing.Count == 0) return false;
                var sep = text.Length == 0 || text.EndsWith("\n") ? "" : newline;
                File.WriteAllText(path, text + sep + string.Join(newline, missing) + newline);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Zapret hazır ayarları eklenemedi ({path}): {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// GoodbyeDPI presets.txt'de "Alternatif 14..17" adları iki kez geçiyordu (--set-ttl 4 ve 7).
        /// Ada göre arama ilk satırı bulduğu için ikinci gruptakiler hiç seçilemiyordu. Tekrarlanan
        /// adlı satırlar sona taşınır ve sıradaki boş "Alternatif N" adını alır (paketli dosyadaki
        /// 21-24 ile aynı sonuç). Tekrar yoksa dosyaya dokunulmaz.
        /// </summary>
        internal static bool FixDuplicateGoodbyeDPIPresetNames(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var text = File.ReadAllText(path);
                var newline = text.Contains("\r\n") ? "\r\n" : "\n";
                var trailing = text.EndsWith("\n");
                var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).ToList();
                if (trailing && lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var keep = new List<string>();
                var moved = new List<string>();
                var maxAlt = 0;
                foreach (var line in lines)
                {
                    var colon = line.IndexOf(':');
                    if (colon <= 0) { keep.Add(line); continue; }
                    var name = line.Substring(0, colon);
                    if (name.StartsWith("Alternatif ") && int.TryParse(name.Substring(11), out var n)) maxAlt = Math.Max(maxAlt, n);
                    if (seen.Add(name)) keep.Add(line);
                    else moved.Add(line.Substring(colon));
                }
                if (moved.Count == 0) return false;

                foreach (var rest in moved) keep.Add($"Alternatif {++maxAlt}{rest}");
                File.WriteAllText(path, string.Join(newline, keep) + (trailing ? newline : ""));
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GoodbyeDPI hazır ayarları düzeltilemedi ({path}): {ex.Message}");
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
                FixDuplicateGoodbyeDPIPresetNames(Path.Combine(root, "GoodbyeDPI", "presets.txt"));
                FixGoodbyeDPIDnsForExistingUsers(Path.Combine(root, "GoodbyeDPI"));
                FixByeDPIBindForExistingUsers();
                AddMissingZapretPresets(Path.Combine(root, "Zapret", "zapret-winws", "presets.txt"));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Dışlama listeleri güncellenemedi: {ex.Message}");
            }
        }
    }
}
