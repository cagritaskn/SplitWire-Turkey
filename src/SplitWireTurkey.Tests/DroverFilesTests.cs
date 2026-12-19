#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SplitWireTurkey;
using Xunit;

namespace SplitWire_Turkey.Tests
{
    /// <summary>
    /// Drover 0.10+ kurulum / kaldırma mantığı: kök başlatıcı değişimi (Phoenix dahil), app-* kopyaları,
    /// eski SplitWire (drover.dll) kurulumlarının temizlenmesi ve orijinal başlatıcının geri yüklenmesi.
    /// </summary>
    public class DroverFilesTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly string _localAppData;
        private readonly string _sourceDir;

        public DroverFilesTests()
        {
            _tempDir = TestHelper.CreateTempDirectory("DroverFilesTests");
            _localAppData = Path.Combine(_tempDir, "LocalAppData");
            Directory.CreateDirectory(_localAppData);
            _sourceDir = CreateDroverSource(Path.Combine(_tempDir, "res-drover"));
        }

        public void Dispose() => TestHelper.CleanupTempDirectory(_tempDir);

        // ------------------------------------------------------------------ yardımcılar

        private static byte[] FakePe(ushort major, ushort minor, byte marker, bool dll = false, ushort magic = 0x20B)
        {
            var bytes = new byte[0x200];
            bytes[0] = (byte)'M';
            bytes[1] = (byte)'Z';
            BitConverter.GetBytes(0x80).CopyTo(bytes, 0x3C); // e_lfanew

            const int pe = 0x80;
            bytes[pe] = (byte)'P';
            bytes[pe + 1] = (byte)'E';
            // IMAGE_FILE_HEADER (pe + 4)
            BitConverter.GetBytes((ushort)0x8664).CopyTo(bytes, pe + 4 + 0);  // Machine
            BitConverter.GetBytes((ushort)0).CopyTo(bytes, pe + 4 + 2);       // NumberOfSections
            BitConverter.GetBytes((ushort)0x00F0).CopyTo(bytes, pe + 4 + 16);  // SizeOfOptionalHeader
            BitConverter.GetBytes((ushort)(dll ? 0x2002 : 0x0002)).CopyTo(bytes, pe + 4 + 18); // Characteristics

            int opt = pe + 24;
            BitConverter.GetBytes(magic).CopyTo(bytes, opt + 0);
            BitConverter.GetBytes(major).CopyTo(bytes, opt + 44); // MajorImageVersion
            BitConverter.GetBytes(minor).CopyTo(bytes, opt + 46); // MinorImageVersion
            bytes[0x1F0] = marker; // testlerde dosyaları ayırt etmek için
            return bytes;
        }

        private static void WriteFakePe(string path, ushort major, ushort minor, byte marker, bool dll = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, FakePe(major, minor, marker, dll));
        }

        private static byte MarkerOf(string path) => File.ReadAllBytes(path)[0x1F0];

        private static string CreateDroverSource(string dir)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, DroverFiles.VersionDllName), "drover-v0.10-version-dll");
            File.WriteAllText(Path.Combine(dir, DroverFiles.OptionsName), "[drover]\r\nproxy = socks5://127.0.0.1:1080\r\n");
            File.WriteAllBytes(Path.Combine(dir, DroverFiles.PacketName), new byte[] { 1, 2, 3, 4 });
            File.WriteAllBytes(Path.Combine(dir, DroverFiles.LauncherBackupName),
                FakePe((ushort)(DroverFiles.ShimImageVersion >> 16), (ushort)(DroverFiles.ShimImageVersion & 0xFFFF), 0x44));
            return dir;
        }

        /// <summary>Phoenix dağıtımı kurulu bir Discord klasörü: kök başlatıcı + phoenix-* (app-* yok).</summary>
        private string CreatePhoenixRoot()
        {
            var root = Path.Combine(_localAppData, "Discord");
            WriteFakePe(Path.Combine(root, "Discord.exe"), 10, 0, 0x11); // Discord'un kendi kök başlatıcısı
            WriteFakePe(Path.Combine(root, "phoenix-2.0.101652", "Discord.exe"), 10, 0, 0x33);
            File.WriteAllText(Path.Combine(root, "phoenix-2.0.101652", "discord-packaging.json"), "{}");
            return root;
        }

        // ------------------------------------------------------------------ PE sürümü

        [Fact]
        public void GetPeImageVersion_RecognizesDroverShimMarker()
        {
            var shim = Path.Combine(_tempDir, "drover-launcher.bin");
            WriteFakePe(shim, 17490, 20310, 0x01);

            Assert.Equal(DroverFiles.ShimImageVersion, DroverFiles.GetPeImageVersion(shim));
            Assert.True(DroverFiles.IsDroverShim(shim));
            Assert.False(DroverFiles.IsNativeDiscordLauncher(shim));
        }

        [Fact]
        public void GetPeImageVersion_NativeLauncher_IsNotShim()
        {
            var exe = Path.Combine(_tempDir, "Discord.exe");
            WriteFakePe(exe, 10, 0, 0x02);

            Assert.Equal(10L << 16, DroverFiles.GetPeImageVersion(exe));
            Assert.False(DroverFiles.IsDroverShim(exe));
            Assert.True(DroverFiles.IsNativeDiscordLauncher(exe));
        }

        [Fact]
        public void GetPeImageVersion_ReadsPe32Header()
        {
            var exe = Path.Combine(_tempDir, "Discord32.exe");
            WriteFakePe(exe, 6, 1, 0x03);
            // PE32 (0x10B) sihirli sayısıyla da Major/Minor ImageVersion aynı ofsteden okunmalı.
            File.WriteAllBytes(exe, FakePe(6, 1, 0x03, magic: 0x10B));

            Assert.Equal((6L << 16) | 1, DroverFiles.GetPeImageVersion(exe));
        }

        [Fact]
        public void GetPeImageVersion_InvalidFiles_ReturnMinusOne()
        {
            var garbage = Path.Combine(_tempDir, "garbage.dll");
            File.WriteAllText(garbage, "bu bir PE dosyasi degil");
            var dll = Path.Combine(_tempDir, "real-dll.dll");
            WriteFakePe(dll, 17490, 20310, 0x04, dll: true);

            Assert.Equal(-1, DroverFiles.GetPeImageVersion(garbage));
            Assert.Equal(-1, DroverFiles.GetPeImageVersion(dll));
            Assert.Equal(-1, DroverFiles.GetPeImageVersion(Path.Combine(_tempDir, "yok.exe")));
            Assert.False(DroverFiles.IsDroverShim(garbage));
            Assert.False(DroverFiles.IsNativeDiscordLauncher(garbage));
        }

        // ------------------------------------------------------------------ yol / klasör yardımcıları

        [Fact]
        public void DiscordRootOf_ResolvesAppAndPhoenixClientFolders()
        {
            var root = Path.Combine("C:", "Users", "X", "AppData", "Local", "Discord");

            Assert.Equal(root, DroverFiles.DiscordRootOf(Path.Combine(root, "phoenix-2.0.101652")));
            Assert.Equal(root, DroverFiles.DiscordRootOf(Path.Combine(root, "app-1.0.9274")));
            Assert.Equal(root, DroverFiles.DiscordRootOf(root));
            Assert.Equal(root, DroverFiles.DiscordRootOf(root + Path.DirectorySeparatorChar));
            Assert.Equal(Path.Combine(root, "modules"), DroverFiles.DiscordRootOf(Path.Combine(root, "modules")));
        }

        [Fact]
        public void DetectRootExeName_DetectsDiscordFlavour()
        {
            var ptb = Path.Combine(_tempDir, "DiscordPTB");
            WriteFakePe(Path.Combine(ptb, "DiscordPTB.exe"), 10, 0, 0x01);
            var canary = Path.Combine(_tempDir, "DiscordCanary");
            WriteFakePe(Path.Combine(canary, "DiscordCanary.exe"), 10, 0, 0x01);
            var emptyPtb = Path.Combine(_tempDir, "empty", "DiscordPTB");
            var emptyMain = Path.Combine(_tempDir, "empty", "Discord");
            Directory.CreateDirectory(emptyPtb);
            Directory.CreateDirectory(emptyMain);

            Assert.Equal("DiscordPTB.exe", DroverFiles.DetectRootExeName(ptb));
            Assert.Equal("DiscordCanary.exe", DroverFiles.DetectRootExeName(canary));
            Assert.Equal("DiscordPTB.exe", DroverFiles.DetectRootExeName(emptyPtb));
            Assert.Equal("Discord.exe", DroverFiles.DetectRootExeName(emptyMain));
        }

        [Fact]
        public void GetDiscordRoots_SkipsEmptyLeftoverFolders()
        {
            WriteFakePe(Path.Combine(_localAppData, "Discord", "Discord.exe"), 10, 0, 0x01);
            Directory.CreateDirectory(Path.Combine(_localAppData, "DiscordPTB")); // boş, kaldırılmış kurulum kalıntısı
            WriteFakePe(Path.Combine(_localAppData, "DiscordCanary", "app-1.0.0", "Discord.exe"), 10, 0, 0x02);

            var existing = DroverFiles.GetExistingDiscordDirs(_localAppData);
            var roots = DroverFiles.GetDiscordRoots(_localAppData);

            Assert.Equal(3, existing.Count);
            Assert.Equal(2, roots.Count);
            Assert.Contains(Path.Combine(_localAppData, "Discord"), roots);
            Assert.Contains(Path.Combine(_localAppData, "DiscordCanary"), roots);
        }

        // ------------------------------------------------------------------ kurulum / kaldırma

        [Fact]
        public void Install_PhoenixRoot_ReplacesRootLauncherAndKeepsOriginal()
        {
            var root = CreatePhoenixRoot();
            var logs = new List<string>();

            var ok = DroverFiles.Install(root, _sourceDir, logs.Add);

            Assert.True(ok, string.Join("\n", logs));
            // Kök başlatıcı Drover shim'i oldu, orijinal Discord_orig.exe olarak saklandı.
            Assert.True(DroverFiles.IsDroverShim(Path.Combine(root, "Discord.exe")));
            Assert.Equal(0x11, MarkerOf(Path.Combine(root, "Discord_orig.exe")));
            Assert.True(DroverFiles.IsNativeDiscordLauncher(Path.Combine(root, "Discord_orig.exe")));
            // Kök Drover dosyaları yerinde.
            Assert.True(File.Exists(Path.Combine(root, DroverFiles.LauncherBackupName)));
            Assert.Equal("drover-v0.10-version-dll", File.ReadAllText(Path.Combine(root, DroverFiles.VersionDllName)));
            Assert.Contains("socks5://127.0.0.1:1080", File.ReadAllText(Path.Combine(root, DroverFiles.OptionsName)));
            Assert.True(File.Exists(Path.Combine(root, DroverFiles.PacketName)));
            // Phoenix klasörüne yan yana DLL yazılmaz; enjeksiyonla yüklenir.
            Assert.False(File.Exists(Path.Combine(root, "phoenix-2.0.101652", DroverFiles.VersionDllName)));
            Assert.Equal(0x33, MarkerOf(Path.Combine(root, "phoenix-2.0.101652", "Discord.exe")));
            Assert.True(DroverFiles.IsInstalled(root));
        }

        [Fact]
        public void Install_AlsoUpdatesClassicAppFolder_AndRemovesLegacyDroverDll()
        {
            var root = CreatePhoenixRoot();
            var appDir = Path.Combine(root, "app-1.0.9274");
            WriteFakePe(Path.Combine(appDir, "Discord.exe"), 10, 0, 0x22);
            File.WriteAllText(Path.Combine(appDir, "drover.dll"), "eski-shim");
            File.WriteAllText(Path.Combine(appDir, "version.dll"), "eski-surum");
            File.WriteAllText(Path.Combine(appDir, "drover.ini"), "eski-ayar");
            File.WriteAllText(Path.Combine(root, "drover.dll"), "eski-kok-shim");

            var ok = DroverFiles.Install(root, _sourceDir, _ => { });

            Assert.True(ok);
            Assert.Equal("drover-v0.10-version-dll", File.ReadAllText(Path.Combine(appDir, DroverFiles.VersionDllName)));
            Assert.Contains("socks5://127.0.0.1:1080", File.ReadAllText(Path.Combine(appDir, DroverFiles.OptionsName)));
            Assert.True(File.Exists(Path.Combine(appDir, DroverFiles.PacketName)));
            Assert.False(File.Exists(Path.Combine(appDir, DroverFiles.LegacyDroverDllName)));
            Assert.False(File.Exists(Path.Combine(root, DroverFiles.LegacyDroverDllName)));
            Assert.Equal(0x22, MarkerOf(Path.Combine(appDir, "Discord.exe"))); // app-* Discord.exe'ye dokunulmaz
        }

        [Fact]
        public void Install_IsIdempotent_SecondRunKeepsOriginal()
        {
            var root = CreatePhoenixRoot();
            WriteFakePe(Path.Combine(root, "Discord.exe"), 10, 0, 0x11);

            Assert.True(DroverFiles.Install(root, _sourceDir, _ => { }));
            Assert.True(DroverFiles.Install(root, _sourceDir, _ => { }));

            Assert.True(DroverFiles.IsDroverShim(Path.Combine(root, "Discord.exe")));
            Assert.Equal(0x11, MarkerOf(Path.Combine(root, "Discord_orig.exe")));
            Assert.True(DroverFiles.IsInstalled(root));
        }

        [Fact]
        public void Remove_RestoresOriginalLauncherAndDeletesAllDroverFiles()
        {
            var root = CreatePhoenixRoot();
            var appDir = Path.Combine(root, "app-1.0.9274");
            WriteFakePe(Path.Combine(appDir, "Discord.exe"), 10, 0, 0x22);
            Assert.True(DroverFiles.Install(root, _sourceDir, _ => { }));

            var ok = DroverFiles.Remove(root, _ => { }, out var anyRemoved);

            Assert.True(ok);
            Assert.True(anyRemoved);
            // Orijinal kök başlatıcı geri geldi, Discord_orig.exe kalmadı.
            Assert.Equal(0x11, MarkerOf(Path.Combine(root, "Discord.exe")));
            Assert.False(DroverFiles.IsDroverShim(Path.Combine(root, "Discord.exe")));
            Assert.False(File.Exists(Path.Combine(root, "Discord_orig.exe")));
            // Kök ve app-* Drover dosyaları silindi.
            foreach (var name in new[] { DroverFiles.VersionDllName, DroverFiles.OptionsName, DroverFiles.PacketName, DroverFiles.LauncherBackupName, DroverFiles.LegacyDroverDllName })
            {
                Assert.False(File.Exists(Path.Combine(root, name)), $"kökten silinmedi: {name}");
                Assert.False(File.Exists(Path.Combine(appDir, name)), $"app-* klasöründen silinmedi: {name}");
            }
            // Phoenix istemcisi ve app-* Discord.exe dokunulmadan kaldı.
            Assert.Equal(0x33, MarkerOf(Path.Combine(root, "phoenix-2.0.101652", "Discord.exe")));
            Assert.Equal(0x22, MarkerOf(Path.Combine(appDir, "Discord.exe")));
            Assert.False(DroverFiles.IsInstalled(root));
        }

        [Fact]
        public void IsInstalled_DetectsLegacySideBySideInstall_AndRemoveCleansIt()
        {
            var root = Path.Combine(_localAppData, "Discord");
            var appDir = Path.Combine(root, "app-1.0.9274");
            WriteFakePe(Path.Combine(appDir, "Discord.exe"), 10, 0, 0x22);
            File.WriteAllText(Path.Combine(appDir, "version.dll"), "eski-drover-v0.9");
            File.WriteAllText(Path.Combine(appDir, "drover.dll"), "eski-splitwire-shim");
            File.WriteAllText(Path.Combine(appDir, "drover.ini"), "[drover]\nproxy = socks5://127.0.0.1:1080\n");

            Assert.True(DroverFiles.IsInstalled(root));

            var ok = DroverFiles.Remove(root, _ => { }, out var anyRemoved);

            Assert.True(ok);
            Assert.True(anyRemoved);
            Assert.False(File.Exists(Path.Combine(appDir, "version.dll")));
            Assert.False(File.Exists(Path.Combine(appDir, "drover.dll")));
            Assert.False(File.Exists(Path.Combine(appDir, "drover.ini")));
            Assert.False(DroverFiles.IsInstalled(root));
        }

        [Fact]
        public void Install_LegacyRootWithoutLauncher_PrestagesRootFilesAndUpdatesAppFolder()
        {
            var root = Path.Combine(_localAppData, "Discord");
            var appDir = Path.Combine(root, "app-1.0.9274");
            WriteFakePe(Path.Combine(appDir, "Discord.exe"), 10, 0, 0x22);
            File.WriteAllText(Path.Combine(appDir, "version.dll"), "eski-drover-v0.9");

            var ok = DroverFiles.Install(root, _sourceDir, _ => { });

            Assert.True(ok);
            Assert.True(File.Exists(Path.Combine(root, DroverFiles.VersionDllName)));
            Assert.True(File.Exists(Path.Combine(root, DroverFiles.LauncherBackupName)));
            Assert.False(File.Exists(Path.Combine(root, "Discord.exe"))); // olmayan kök başlatıcı oluşturulmaz
            Assert.Equal("drover-v0.10-version-dll", File.ReadAllText(Path.Combine(appDir, DroverFiles.VersionDllName)));
            Assert.True(DroverFiles.IsInstalled(root));
        }

        [Fact]
        public void Remove_WhenRootLauncherIsNative_DeletesStaleOriginalLauncher()
        {
            var root = CreatePhoenixRoot();
            File.WriteAllBytes(Path.Combine(root, "Discord_orig.exe"), FakePe(10, 0, 0x77));
            File.WriteAllText(Path.Combine(root, DroverFiles.VersionDllName), "drover");

            var ok = DroverFiles.Remove(root, _ => { }, out var anyRemoved);

            Assert.True(ok);
            Assert.True(anyRemoved);
            Assert.Equal(0x11, MarkerOf(Path.Combine(root, "Discord.exe"))); // mevcut orijinal başlatıcı korunur
            Assert.False(File.Exists(Path.Combine(root, "Discord_orig.exe")));
            Assert.False(File.Exists(Path.Combine(root, DroverFiles.VersionDllName)));
        }

        [Fact]
        public void Install_RejectsInvalidLauncherSource_WithoutTouchingDiscord()
        {
            var root = CreatePhoenixRoot();
            var badSource = Path.Combine(_tempDir, "bozuk-kaynak");
            Directory.CreateDirectory(badSource);
            File.WriteAllText(Path.Combine(badSource, DroverFiles.VersionDllName), "x");
            File.WriteAllText(Path.Combine(badSource, DroverFiles.OptionsName), "x");
            File.WriteAllBytes(Path.Combine(badSource, DroverFiles.LauncherBackupName), FakePe(10, 0, 0x44)); // shim değil

            Assert.False(DroverFiles.Install(root, badSource, _ => { }));
            Assert.Equal(0x11, MarkerOf(Path.Combine(root, "Discord.exe")));
            Assert.False(File.Exists(Path.Combine(root, "Discord_orig.exe")));
            Assert.False(File.Exists(Path.Combine(root, DroverFiles.VersionDllName)));
        }

        [Fact]
        public void RemoveAll_CleansEveryExistingDiscordFlavour()
        {
            var main = CreatePhoenixRoot();
            Assert.True(DroverFiles.Install(main, _sourceDir, _ => { }));
            var ptb = Path.Combine(_localAppData, "DiscordPTB");
            WriteFakePe(Path.Combine(ptb, "DiscordPTB.exe"), 10, 0, 0x55);
            Assert.True(DroverFiles.Install(ptb, _sourceDir, _ => { }));
            Assert.True(File.Exists(Path.Combine(ptb, "Discord_orig.exe")));

            var ok = DroverFiles.RemoveAll(_ => { }, out var anyRemoved, _localAppData);

            Assert.True(ok);
            Assert.True(anyRemoved);
            Assert.Equal(0x11, MarkerOf(Path.Combine(main, "Discord.exe")));
            Assert.False(DroverFiles.IsInstalled(main));
            Assert.Equal(0x55, MarkerOf(Path.Combine(ptb, "DiscordPTB.exe")));
            Assert.False(File.Exists(Path.Combine(ptb, "Discord_orig.exe")));
            Assert.False(DroverFiles.IsInstalled(ptb));
        }

        [Fact]
        public void RemoveAll_WhenNoDiscordFolders_IsNoOp()
        {
            var ok = DroverFiles.RemoveAll(_ => { }, out var anyRemoved, _localAppData);

            Assert.True(ok);
            Assert.False(anyRemoved);
        }
    }
}
