#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SplitWireTurkey
{
    public partial class MainWindow
    {
        internal sealed record WireSockUninstaller(string DisplayName, string Version, string FileName, string Arguments);

        /// <summary>
        /// #220: WireSock kaldırılırken res\ içindeki kurulum dosyası çalıştırılmıyor. Onun yerine
        /// Windows'un "Programlar" kaydında WireSock'a ait girdiler okunup KENDİ sessiz kaldırma
        /// komutları kullanılıyor. Hiçbir sürüm kurulu değilse liste boş döner ve hiçbir şey
        /// çalıştırılmaz; farklı bir sürüm (ör. kullanıcının elle kurduğu yeni bir WireSock)
        /// kuruluysa onun kendi kaldırıcısı kullanılır.
        /// </summary>
        internal static List<WireSockUninstaller> FindInstalledWireSockUninstallers()
        {
            var result = new List<WireSockUninstaller>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const string uninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                    using var root = baseKey.OpenSubKey(uninstallKey);
                    if (root == null) continue;

                    foreach (var subName in root.GetSubKeyNames())
                    {
                        using var sub = root.OpenSubKey(subName);
                        var name = sub?.GetValue("DisplayName") as string;
                        if (string.IsNullOrEmpty(name) || !name.StartsWith("WireSock", StringComparison.OrdinalIgnoreCase))
                            continue;
                        // Paketin iç parçaları (sürücüler vb.) ana paket kaldırılınca gidiyor.
                        if (sub!.GetValue("SystemComponent") is int sc && sc == 1)
                            continue;
                        if (!seen.Add(subName))
                            continue;

                        var version = sub.GetValue("DisplayVersion") as string ?? "";
                        var cmd = BuildQuietUninstallCommand(
                            sub.GetValue("QuietUninstallString") as string,
                            sub.GetValue("UninstallString") as string);
                        if (cmd != null)
                            result.Add(new WireSockUninstaller(name, version, cmd.Value.FileName, cmd.Value.Arguments));
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"WireSock kaldırma kaydı okunamadı ({view}): {ex.Message}");
                }
            }
            return result;
        }

        internal static (string FileName, string Arguments)? BuildQuietUninstallCommand(string? quiet, string? normal)
        {
            if (!string.IsNullOrWhiteSpace(quiet))
                return SplitCommandLine(quiet);

            if (string.IsNullOrWhiteSpace(normal))
                return null;

            var msi = System.Text.RegularExpressions.Regex.Match(normal, @"(?i)msiexec(\.exe)?\s+/[ix]\s*(\{[0-9A-F\-]+\})");
            if (msi.Success)
                return ("msiexec.exe", $"/x {msi.Groups[2].Value} /qn /norestart");

            // WiX Burn paketleri: "...exe" /uninstall -> /quiet eklenir.
            if (normal.IndexOf("/uninstall", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var split = SplitCommandLine(normal);
                if (split == null) return null;
                return (split.Value.FileName, (split.Value.Arguments + " /quiet /norestart").Trim());
            }
            return null;
        }

        internal static (string FileName, string Arguments)? SplitCommandLine(string commandLine)
        {
            var s = commandLine.Trim();
            if (s.Length == 0) return null;
            if (s[0] == '"')
            {
                var end = s.IndexOf('"', 1);
                if (end < 0) return null;
                var file = s.Substring(1, end - 1).Trim();
                if (file.Length == 0) return null;
                return (file, s.Substring(end + 1).Trim());
            }
            var searchFrom = 0;
            while (searchFrom < s.Length)
            {
                var exe = s.IndexOf(".exe", searchFrom, StringComparison.OrdinalIgnoreCase);
                if (exe < 0) break;
                var afterExe = exe + 4;
                if (afterExe == s.Length || char.IsWhiteSpace(s[afterExe]))
                {
                    return (s.Substring(0, afterExe), s.Substring(afterExe).Trim());
                }
                searchFrom = afterExe;
            }
            var space = s.IndexOf(' ');
            return space < 0 ? (s, "") : (s.Substring(0, space), s.Substring(space + 1).Trim());
        }

        /// <summary>Kurulu tüm WireSock paketlerini kendi sessiz kaldırıcılarıyla kaldırır.</summary>
        /// <returns>Kaldırılmaya çalışılan paket sayısı.</returns>
        internal static async Task<int> UninstallInstalledWireSockAsync(Action<string> log)
        {
            var uninstallers = FindInstalledWireSockUninstallers();
            if (uninstallers.Count == 0)
            {
                log("Kurulu WireSock bulunamadı, kaldırma adımı atlandı.");
                return 0;
            }

            foreach (var u in uninstallers)
            {
                try
                {
                    log($"{u.DisplayName} {u.Version} kaldırılıyor: \"{u.FileName}\" {u.Arguments}");
                    using var process = Process.Start(new ProcessStartInfo
                    {
                        FileName = u.FileName,
                        Arguments = u.Arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    if (process == null)
                    {
                        log($"{u.DisplayName}: kaldırıcı başlatılamadı.");
                        continue;
                    }
                    var exited = await Task.Run(() => process.WaitForExit((int)TimeSpan.FromMinutes(5).TotalMilliseconds));
                    if (!exited)
                    {
                        log($"{u.DisplayName}: kaldırıcı 5 dakikada bitmedi, sonlandırılıyor.");
                        try { process.Kill(true); } catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
                        continue;
                    }
                    log($"{u.DisplayName}: kaldırma tamamlandı. Exit Code: {process.ExitCode}");
                }
                catch (Exception ex)
                {
                    log($"{u.DisplayName}: kaldırma hatası: {ex.Message}");
                }
            }
            return uninstallers.Count;
        }
    }
}
