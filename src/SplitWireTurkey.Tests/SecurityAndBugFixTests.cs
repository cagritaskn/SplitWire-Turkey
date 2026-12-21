using System;
using System.IO;
using System.Security.Cryptography;
using FluentAssertions;
using SplitWireTurkey;
using Xunit;

namespace SplitWire_Turkey.Tests
{
    public class SecurityAndBugFixTests : IDisposable
    {
        private readonly string _tempDir;

        public SecurityAndBugFixTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "SplitWireSecurityTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [Theory]
        [InlineData("-5 --set-ttl 3 & calc.exe", "-5 --set-ttl 3  calc.exe")]
        [InlineData("--dpi-desync=fake,split2 | whoami", "--dpi-desync=fake,split2  whoami")]
        [InlineData("-9 > C:\\evil.txt ^ < input", "-9  C:\\evil.txt   input")]
        [InlineData("--flag %COMSPEC%\r\nwhoami", "--flag COMSPECwhoami")]
        public void SanitizeBatchParameters_ShouldStripDangerousCmdMetacharacters(string input, string expected)
        {
            var sanitized = MainWindow.SanitizeBatchParameters(input);

            sanitized.Should().Be(expected);
            sanitized.Should().NotContainAny("&", "|", "<", ">", "^", "\r", "\n");
        }

        [Fact]
        public void SanitizeBatchParameters_ShouldPreserveDp0AndValidFlags()
        {
            var input = "--wf-tcp=80,443 --dpi-desync=fake,multisplit --hostlist=\"%~dp0list.txt\"";

            var sanitized = MainWindow.SanitizeBatchParameters(input);

            sanitized.Should().Be(input);
        }

        [Fact]
        public void EscapeForScBinPath_ShouldSanitizeAndEscapeQuotes()
        {
            var input = "--blacklist \"C:\\My Folder\\list.txt\" & evil";

            var escaped = MainWindow.EscapeForScBinPath(input);

            escaped.Should().Be("--blacklist \\\"C:\\My Folder\\list.txt\\\"  evil");
            escaped.Should().NotContain("&");
        }

        [Theory]
        [InlineData("https://github.com/cagritaskn/SplitCord-Turkey/releases/download/1.0/Setup.exe", true)]
        [InlineData("https://objects.githubusercontent.com/github-production-release-asset/Setup.exe", true)]
        [InlineData("https://release-assets.githubusercontent.com/Setup.exe", true)]
        [InlineData("http://github.com/cagritaskn/SplitCord-Turkey/Setup.exe", false)]
        [InlineData("https://github.com.evil.com/Setup.exe", false)]
        [InlineData("https://evilgithub.com/Setup.exe", false)]
        [InlineData("", false)]
        public void IsAllowedGitHubDownloadUrl_ShouldOnlyAllowOfficialHttpsGitHubHosts(string url, bool expected)
        {
            MainWindow.IsAllowedGitHubDownloadUrl(url).Should().Be(expected);
        }

        [Fact]
        public void IsValidPeExecutable_And_VerifySha256Digest_ShouldValidateCorrectly()
        {
            var pePath = Path.Combine(_tempDir, "sample.exe");
            var bytes = new byte[128];
            bytes[0] = (byte)'M';
            bytes[1] = (byte)'Z';
            File.WriteAllBytes(pePath, bytes);

            var expectedHex = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

            MainWindow.IsValidPeExecutable(pePath).Should().BeTrue();
            MainWindow.VerifySha256Digest(pePath, "sha256:" + expectedHex).Should().BeTrue();
            MainWindow.VerifySha256Digest(pePath, expectedHex).Should().BeTrue();
            MainWindow.VerifySha256Digest(pePath, new string('0', 64)).Should().BeFalse();
        }

        [Fact]
        public void IsValidPeExecutable_ShouldRejectNonPeFiles()
        {
            var txtPath = Path.Combine(_tempDir, "not_pe.exe");
            File.WriteAllText(txtPath, "<html>This is an error page, not an executable</html>");

            MainWindow.IsValidPeExecutable(txtPath).Should().BeFalse();
        }

        [Fact]
        public void LanguageManager_FallbackShouldUpdateCurrentLanguageToTR()
        {
            LanguageManager.LoadLanguage("EN").Should().BeTrue();
            LanguageManager.CurrentLanguage.Should().Be("EN");

            LanguageManager.LoadLanguage("NON_EXISTENT_LANG").Should().BeTrue();
            LanguageManager.CurrentLanguage.Should().Be("TR");
            LanguageManager.GetText("tabs", "main").Should().NotBe("tabs.main");
        }

        [Fact]
        public async System.Threading.Tasks.Task WireGuardService_ModifyConfigurationAsync_ShouldInjectPersistentKeepaliveOnce()
        {
            var profilePath = Path.Combine(_tempDir, "wgcf-profile.conf");
            await File.WriteAllTextAsync(profilePath, "[Interface]\nPrivateKey = test\n\n[Peer]\nPublicKey = pub\nEndpoint = engage.cloudflareclient.com:2408\n");

            var svc = new SplitWireTurkey.Services.WireGuardService();
            var ok = await svc.ModifyConfigurationAsync(profilePath, null, false);

            ok.Should().BeTrue();
            var content = await File.ReadAllTextAsync(profilePath);
            content.Should().Contain("AllowedApps = ");
            content.Should().Contain("PersistentKeepalive = 25");

            // Second run should not duplicate PersistentKeepalive
            await svc.ModifyConfigurationAsync(profilePath, null, false);
            var content2 = await File.ReadAllTextAsync(profilePath);
            content2.Split("PersistentKeepalive = 25").Length.Should().Be(2);
        }

        [Fact]
        public async System.Threading.Tasks.Task LanguageManager_ConcurrentLoadAndRead_ShouldNotThrow()
        {
            var tasks = new System.Collections.Generic.List<System.Threading.Tasks.Task>();
            for (int i = 0; i < 4; i++)
            {
                tasks.Add(System.Threading.Tasks.Task.Run(() =>
                {
                    for (int j = 0; j < 25; j++)
                    {
                        LanguageManager.LoadLanguage(j % 2 == 0 ? "TR" : "EN");
                        var text = LanguageManager.GetText("tabs", "main");
                        text.Should().NotBeNullOrEmpty();
                    }
                }));
            }
            await System.Threading.Tasks.Task.WhenAll(tasks);
        }

        [Theory]
        [InlineData("#ev", "ev")]
        [InlineData("✎ #★ test:1", "test1")]
        [InlineData("###", "")]
        public void SanitizeProfileName_ShouldStripLeadingHashAndPrefixChars(string input, string expected)
        {
            MainWindow.SanitizeProfileName(input).Should().Be(expected);
        }

        [Fact]
        public void SplitCommandLine_ShouldRejectEmptyQuotesAndRespectExeBoundary()
        {
            MainWindow.SplitCommandLine("\"\" /uninstall").Should().BeNull();
            var parsed = MainWindow.SplitCommandLine(@"C:\My.Exe.Dir\uninst.exe /S");
            parsed.Should().NotBeNull();
            parsed!.Value.FileName.Should().Be(@"C:\My.Exe.Dir\uninst.exe");
            parsed.Value.Arguments.Should().Be("/S");
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }
    }
}
