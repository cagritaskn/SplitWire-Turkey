#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SplitWireTurkey
{
    /// <summary>
    /// Discord Drover (v0.10+) dosyalarının Discord klasörlerine kurulumu, durum kontrolü ve kaldırılması.
    ///
    /// Drover 0.10'dan itibaren yeni Discord Phoenix istemcisi (phoenix-*) DLL'leri yalnızca System32
    /// klasöründen yüklediği için version.dll yanına kopyalanarak devreye girmiyor. Bunun yerine Discord
    /// kök klasöründeki başlatıcı (ör. %LOCALAPPDATA%\Discord\Discord.exe) Drover'ın drover-launcher.bin
    /// kopyasıyla değiştirilir; orijinal başlatıcı Discord_orig.exe olarak saklanır. Bu başlatıcı orijinal
    /// başlatıcıyı açarken kök klasördeki Drover version.dll'ini sürece enjekte eder, Drover da açılan
    /// Discord süreçlerine (Phoenix dahil) kendini enjekte eder. Klasik Electron istemcileri (app-*) için
    /// version.dll, drover.ini ve drover-packet.bin ayrıca app-* klasörlerine kopyalanır.
    ///
    /// Bu sınıf Drover'ın kendi kurulum mantığıyla (DiscordFolders.pas / installer/Main.pas) uyumludur;
    /// böylece Discord güncellemeleri drover dosyalarını korur ve kaldırma işlemi orijinal başlatıcıyı
    /// eksiksiz geri yükler.
    /// </summary>
    internal static class DroverFiles
    {
        // launcher.dpr içindeki {$SETPEUSERVERSION 17490.20310} ile aynı olmalı (Drover'ın shim işareti).
        internal const long ShimImageVersion = (17490L << 16) | 20310L;

        internal const string VersionDllName = "version.dll";
        internal const string OptionsName = "drover.ini";
        internal const string PacketName = "drover-packet.bin";
        internal const string LauncherBackupName = "drover-launcher.bin";
        internal const string OrigLauncherName = "Discord_orig.exe";
        // SplitWire 1.5.9 ve öncesindeki geçici version.dll shim kurulumundan kalan dosya.
        internal const string LegacyDroverDllName = "drover.dll";

        internal static readonly string[] DiscordBaseFolderNames = { "Discord", "DiscordPTB", "DiscordCanary" };
        internal static readonly string[] DiscordExeNames = { "Discord.exe", "DiscordCanary.exe", "DiscordPTB.exe" };

        // Kök klasörde ek olarak drover-launcher.bin ve Discord_orig.exe bulunur; app-* klasörlerinde yalnızca bu dosyalar.
        private static readonly string[] RootDroverFiles = { VersionDllName, OptionsName, PacketName, LauncherBackupName, LegacyDroverDllName };
        private static readonly string[] AppHostDroverFiles = { VersionDllName, OptionsName, PacketName, LegacyDroverDllName };

        /// <summary>
        /// PE başlığındaki ImageVersion değerini (Major &lt;&lt; 16 | Minor) döndürür; dosya okunamıyor ya da
        /// geçerli bir çalıştırılabilir değilse -1. PE32 ve PE32+ başlıklarında MajorImageVersion ve
        /// MinorImageVersion aynı ofstedir (optional header + 44 / + 46).
        /// </summary>
        internal static long GetPeImageVersion(string path)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var br = new BinaryReader(fs);
                if (fs.Length < 0x40) return -1;

                fs.Position = 0;
                if (br.ReadUInt16() != 0x5A4D) return -1; // "MZ"

                fs.Position = 0x3C;
                int peOffset = br.ReadInt32();
                if (peOffset < 0x40 || (long)peOffset + 24 > fs.Length) return -1;

                fs.Position = peOffset;
                if (br.ReadUInt32() != 0x00004550) return -1; // "PE\0\0"

                fs.Position = peOffset + 4;
                br.ReadUInt16(); // Machine
                br.ReadUInt16(); // NumberOfSections
                br.ReadUInt32(); // TimeDateStamp
                br.ReadUInt32(); // PointerToSymbolTable
                br.ReadUInt32(); // NumberOfSymbols
                int sizeOfOptionalHeader = br.ReadUInt16();
                ushort characteristics = br.ReadUInt16();

                // Yalnızca çalıştırılabilir (DLL olmayan) imajlar kabul edilir.
                if ((characteristics & 0x0002) == 0 || (characteristics & 0x2000) != 0) return -1;
                if (sizeOfOptionalHeader < 48) return -1;

                long optStart = (long)peOffset + 24;
                if (optStart + sizeOfOptionalHeader > fs.Length) return -1;

                fs.Position = optStart;
                ushort magic = br.ReadUInt16();
                if (magic != 0x10B && magic != 0x20B) return -1;

                fs.Position = optStart + 44;
                ushort major = br.ReadUInt16();
                ushort minor = br.ReadUInt16();
                return ((long)major << 16) | minor;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>Dosya Drover'ın drover-launcher.bin başlatıcı shim'i mi?</summary>
        internal static bool IsDroverShim(string path) => GetPeImageVersion(path) == ShimImageVersion;

        /// <summary>Dosya geçerli bir çalıştırılabilir ve Drover shim'i değilse (Discord'un kendi başlatıcısı) true.</summary>
        internal static bool IsNativeDiscordLauncher(string path)
        {
            long version = GetPeImageVersion(path);
            return version >= 0 && version != ShimImageVersion;
        }

        /// <summary>Klasör adı app-* ya da phoenix-* istemci klasörü mü?</summary>
        internal static bool IsClientHostDir(string dir)
        {
            var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(dir));
            return name.StartsWith("app-", StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("phoenix-", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Verilen yol app-* / phoenix-* istemci klasörüyse Discord kök klasörünü (ör. %LOCALAPPDATA%\Discord),
        /// değilse yolu olduğu gibi döndürür.
        /// </summary>
        internal static string DiscordRootOf(string dir)
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
            if (!IsClientHostDir(full)) return full;
            var parent = Path.GetDirectoryName(full);
            return string.IsNullOrEmpty(parent) ? full : parent;
        }

        internal static bool DirHasDiscordExecutable(string dir)
        {
            foreach (var name in DiscordExeNames)
                if (File.Exists(Path.Combine(dir, name))) return true;
            return false;
        }

        /// <summary>Kök klasördeki Discord başlatıcısının adı (Discord.exe / DiscordCanary.exe / DiscordPTB.exe).</summary>
        internal static string DetectRootExeName(string rootDir)
        {
            foreach (var name in DiscordExeNames)
                if (File.Exists(Path.Combine(rootDir, name))) return name;

            var folder = Path.GetFileName(Path.TrimEndingDirectorySeparator(rootDir));
            foreach (var name in DiscordExeNames)
                if (string.Equals(Path.GetFileNameWithoutExtension(name), folder, StringComparison.OrdinalIgnoreCase))
                    return name;

            return DiscordExeNames[0];
        }

        /// <summary>Klasik Electron istemcisi içeren app-* klasörleri (Discord.exe bulunanlar).</summary>
        internal static List<string> GetAppHostDirs(string rootDir)
        {
            var list = new List<string>();
            if (!Directory.Exists(rootDir)) return list;
            foreach (var dir in Directory.GetDirectories(rootDir, "app-*").OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                if (DirHasDiscordExecutable(dir)) list.Add(dir);
            return list;
        }

        private static bool HasRootLauncher(string rootDir) =>
            File.Exists(Path.Combine(rootDir, OrigLauncherName)) || DirHasDiscordExecutable(rootDir);

        /// <summary>Kurulu bir Discord sürümüne ait kök klasör mü? (Drover'ın installer'ındaki IsInstallTarget ile aynı.)</summary>
        internal static bool IsInstallTarget(string rootDir) =>
            Directory.Exists(rootDir) && (HasRootLauncher(rootDir) || GetAppHostDirs(rootDir).Count > 0);

        /// <summary>LocalAppData altında var olan Discord / DiscordPTB / DiscordCanary klasörleri.</summary>
        internal static List<string> GetExistingDiscordDirs(string? localAppData = null)
        {
            localAppData ??= Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var dirs = new List<string>();
            foreach (var name in DiscordBaseFolderNames)
            {
                var dir = Path.Combine(localAppData, name);
                if (Directory.Exists(dir)) dirs.Add(dir);
            }
            return dirs;
        }

        /// <summary>LocalAppData altında kurulu bir Discord sürümüne ait kök klasörler.</summary>
        internal static List<string> GetDiscordRoots(string? localAppData = null) =>
            GetExistingDiscordDirs(localAppData).Where(IsInstallTarget).ToList();

        /// <summary>Kök klasörde Drover kurulu mu? (Yeni kök başlatıcı yöntemi ya da eski app-* yan yana kurulumu.)</summary>
        internal static bool IsInstalled(string rootDir)
        {
            rootDir = DiscordRootOf(rootDir);
            if (!Directory.Exists(rootDir)) return false;

            var appExePath = Path.Combine(rootDir, DetectRootExeName(rootDir));
            var origPath = Path.Combine(rootDir, OrigLauncherName);
            if (File.Exists(appExePath) && IsDroverShim(appExePath) && IsNativeDiscordLauncher(origPath)) return true;

            return GetAppHostDirs(rootDir).Any(d => File.Exists(Path.Combine(d, VersionDllName)));
        }

        /// <summary>
        /// Drover dosyalarını kaynak klasörden (res\drover) verilen Discord kök klasörüne kurar.
        /// Kaynak klasörde version.dll, drover.ini ve drover-launcher.bin bulunmalıdır; drover-packet.bin isteğe bağlıdır.
        /// </summary>
        internal static bool Install(string rootDir, string sourceDir, Action<string> log)
        {
            rootDir = DiscordRootOf(rootDir);
            log($"Drover kuruluyor: {rootDir}");
            if (!Directory.Exists(rootDir))
            {
                log($"HATA: Discord klasörü bulunamadı: {rootDir}");
                return false;
            }

            var srcVersionDll = Path.Combine(sourceDir, VersionDllName);
            var srcOptions = Path.Combine(sourceDir, OptionsName);
            var srcLauncher = Path.Combine(sourceDir, LauncherBackupName);
            if (!File.Exists(srcVersionDll)) { log($"HATA: Drover kaynak dosyası bulunamadı: {srcVersionDll}"); return false; }
            if (!File.Exists(srcOptions)) { log($"HATA: Drover kaynak dosyası bulunamadı: {srcOptions}"); return false; }
            if (!File.Exists(srcLauncher) || !IsDroverShim(srcLauncher)) { log($"HATA: Drover başlatıcı dosyası eksik ya da bozuk: {srcLauncher}"); return false; }

            bool ok = true;

            // 1) Kök klasör: version.dll, drover.ini, drover-packet.bin + drover-launcher.bin yedeği
            if (!CopyDroverPayload(rootDir, sourceDir, log)) ok = false;
            if (!TryCopyFile(srcLauncher, Path.Combine(rootDir, LauncherBackupName), log)) ok = false;

            if (!HasRootLauncher(rootDir))
            {
                // Eski, kök başlatıcısı olmayan kurulum: dosyalar ileride eklenecek bir başlatıcı için hazır tutulur.
                log("Discord kök başlatıcısı bulunamadı; kök dosyaları hazırlandı, başlatıcı değiştirilmedi.");
            }
            else
            {
                var appExePath = Path.Combine(rootDir, DetectRootExeName(rootDir));
                var origPath = Path.Combine(rootDir, OrigLauncherName);
                var backupPath = Path.Combine(rootDir, LauncherBackupName);

                if (IsDroverShim(appExePath) || !File.Exists(appExePath))
                {
                    // Zaten Drover shim'i (ya da kök başlatıcı eksik): yalnızca yedekteki güncel shim'i yerleştir.
                    if (!IsNativeDiscordLauncher(origPath))
                    {
                        log($"HATA: Orijinal Discord başlatıcısı geçersiz ya da eksik: {origPath}");
                        ok = false;
                    }
                    else
                    {
                        try
                        {
                            File.Copy(backupPath, appExePath, true);
                            log($"Drover başlatıcısı yerleştirildi: {appExePath}");
                        }
                        catch (Exception ex)
                        {
                            log($"HATA: Drover başlatıcısı kopyalanamadı ({appExePath}): {ex.Message}");
                            ok = false;
                        }
                    }
                }
                else if (IsNativeDiscordLauncher(appExePath))
                {
                    // İlk kurulum: Discord'un kendi başlatıcısını Discord_orig.exe olarak sakla, yerine shim'i koy.
                    try
                    {
                        File.Move(appExePath, origPath, true);
                        try
                        {
                            File.Copy(backupPath, appExePath, true);
                        }
                        catch
                        {
                            // Kopyalama başarısızsa orijinal başlatıcıyı geri koy; Discord başlatılamaz kalmasın.
                            try { File.Move(origPath, appExePath, true); } catch { }
                            throw;
                        }
                        log($"Discord başlatıcısı Drover ile değiştirildi: {appExePath} (orijinal: {origPath})");
                    }
                    catch (Exception ex)
                    {
                        log($"HATA: Discord başlatıcısı değiştirilemedi ({appExePath}): {ex.Message}");
                        ok = false;
                    }
                }
                else
                {
                    log($"HATA: Discord başlatıcısı tanınamadı: {appExePath}");
                    ok = false;
                }
            }

            // 2) Klasik Electron istemcileri: app-* klasörlerine de kopyala. Phoenix (phoenix-*) klasörlerine
            // gerek yoktur; kök başlatıcıdan enjeksiyonla yüklenir.
            var appDirs = GetAppHostDirs(rootDir);
            foreach (var appDir in appDirs)
                if (!CopyDroverPayload(appDir, sourceDir, log)) ok = false;

            log($"Drover dosyaları kopyalandı: kök + {appDirs.Count} app-* klasörü ({(ok ? "başarılı" : "hatalı")}).");
            return ok;
        }

        private static bool CopyDroverPayload(string destDir, string sourceDir, Action<string> log)
        {
            bool ok = true;
            ok &= TryCopyFile(Path.Combine(sourceDir, VersionDllName), Path.Combine(destDir, VersionDllName), log);
            ok &= TryCopyFile(Path.Combine(sourceDir, OptionsName), Path.Combine(destDir, OptionsName), log);

            // drover-packet.bin isteğe bağlıdır: kaynakta varsa kopyala, yoksa hedefteki eski kopyayı kaldır.
            var srcPacket = Path.Combine(sourceDir, PacketName);
            var dstPacket = Path.Combine(destDir, PacketName);
            if (File.Exists(srcPacket))
            {
                ok &= TryCopyFile(srcPacket, dstPacket, log);
            }
            else if (File.Exists(dstPacket))
            {
                try { File.Delete(dstPacket); log($"Eski drover-packet.bin kaldırıldı: {dstPacket}"); }
                catch (Exception ex) { log($"HATA: drover-packet.bin silinemedi ({dstPacket}): {ex.Message}"); ok = false; }
            }

            // Eski SplitWire sürümlerinden kalan drover.dll'i temizle.
            var legacy = Path.Combine(destDir, LegacyDroverDllName);
            if (File.Exists(legacy))
            {
                try { File.Delete(legacy); log($"Eski drover.dll kaldırıldı: {legacy}"); }
                catch (Exception ex) { log($"HATA: eski drover.dll silinemedi ({legacy}): {ex.Message}"); ok = false; }
            }
            return ok;
        }

        private static bool TryCopyFile(string source, string dest, Action<string> log)
        {
            try
            {
                File.Copy(source, dest, true);
                log($"Kopyalandı: {dest}");
                return true;
            }
            catch (Exception ex)
            {
                log($"HATA: kopyalanamadı ({dest}): {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Verilen Discord kök klasöründen Drover dosyalarını kaldırır ve kök başlatıcı Drover shim'i ise
        /// orijinal Discord_orig.exe'yi eski yerine geri yükler. Eski (app-* yan yana) kurulumları da temizler.
        /// </summary>
        internal static bool Remove(string rootDir, Action<string> log, out bool anyRemoved)
        {
            anyRemoved = false;
            rootDir = DiscordRootOf(rootDir);
            if (!Directory.Exists(rootDir)) return true;

            log($"Drover dosyaları kaldırılıyor: {rootDir}");
            bool ok = true;

            var appExePath = Path.Combine(rootDir, DetectRootExeName(rootDir));
            var origPath = Path.Combine(rootDir, OrigLauncherName);
            bool appIsNative = File.Exists(appExePath) && IsNativeDiscordLauncher(appExePath);
            bool appIsShim = File.Exists(appExePath) && IsDroverShim(appExePath);

            if (appIsNative)
            {
                // Kök başlatıcı zaten orijinal (ör. Discord güncellemesi shim'i değiştirmiş): gereksiz yedeği sil.
                if (File.Exists(origPath))
                {
                    try { File.Delete(origPath); anyRemoved = true; log($"Eski yedek başlatıcı silindi: {origPath}"); }
                    catch (Exception ex) { log($"HATA: silinemedi ({origPath}): {ex.Message}"); ok = false; }
                }
            }
            else if (File.Exists(origPath) || appIsShim)
            {
                if (!IsNativeDiscordLauncher(origPath))
                {
                    // Orijinal başlatıcı okunamıyorsa kök dosyaları silme; Discord'u başlatılamaz bırakma.
                    log($"HATA: Orijinal Discord başlatıcısı geçersiz ya da eksik, başlatıcı geri yüklenemedi: {origPath}");
                    return false;
                }
                try
                {
                    File.Move(origPath, appExePath, true);
                    anyRemoved = true;
                    log($"Orijinal Discord başlatıcısı geri yüklendi: {appExePath}");
                }
                catch (Exception ex)
                {
                    log($"HATA: Orijinal Discord başlatıcısı geri yüklenemedi ({appExePath}): {ex.Message}");
                    return false;
                }
            }

            foreach (var name in RootDroverFiles)
            {
                var p = Path.Combine(rootDir, name);
                if (!File.Exists(p)) continue;
                try { File.Delete(p); anyRemoved = true; log($"Silindi: {p}"); }
                catch (Exception ex) { log($"HATA: silinemedi ({p}): {ex.Message}"); ok = false; }
            }

            foreach (var appDir in GetAppHostDirs(rootDir))
            {
                foreach (var name in AppHostDroverFiles)
                {
                    var p = Path.Combine(appDir, name);
                    if (!File.Exists(p)) continue;
                    try { File.Delete(p); anyRemoved = true; log($"Silindi: {p}"); }
                    catch (Exception ex) { log($"HATA: silinemedi ({p}): {ex.Message}"); ok = false; }
                }
            }

            return ok;
        }

        /// <summary>Var olan tüm Discord / DiscordPTB / DiscordCanary klasörlerinden Drover dosyalarını kaldırır.</summary>
        internal static bool RemoveAll(Action<string> log, out bool anyRemoved, string? localAppData = null)
        {
            anyRemoved = false;
            bool ok = true;
            var dirs = GetExistingDiscordDirs(localAppData);
            if (dirs.Count == 0)
            {
                log("Discord klasörü bulunamadı.");
                return true;
            }
            foreach (var root in dirs)
            {
                if (!Remove(root, log, out var removed)) ok = false;
                anyRemoved |= removed;
            }
            return ok;
        }
    }
}
