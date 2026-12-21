using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace SplitWireTurkey
{
    public partial class MainWindow
    {
        private static readonly Lazy<HttpClient> _sharedHttpClient = new(() =>
        {
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                SslOptions =
                {
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
                },
                UseProxy = false,
                MaxConnectionsPerServer = 4,
                MaxAutomaticRedirections = 3,
                UseCookies = false
            };

            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromMinutes(10)
            };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "SplitWire-Turkey");
            return client;
        });

        internal static HttpClient SharedHttpClient => _sharedHttpClient.Value;

        internal static bool IsAllowedGitHubDownloadUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttps) return false;
            return uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                   uri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsValidPeExecutable(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return false;
                var info = new FileInfo(filePath);
                if (info.Length < 64) return false;
                using var fs = File.OpenRead(filePath);
                int b0 = fs.ReadByte();
                int b1 = fs.ReadByte();
                return b0 == 0x4D && b1 == 0x5A; // 'M', 'Z'
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"PE doğrulama hatası: {ex.Message}");
                return false;
            }
        }

        internal static string ComputeSha256Hex(string filePath)
        {
            using var fs = File.OpenRead(filePath);
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(fs);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        internal static bool VerifySha256Digest(string filePath, string expectedDigest)
        {
            if (string.IsNullOrWhiteSpace(expectedDigest)) return true;
            var expected = expectedDigest.Trim();
            if (expected.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                expected = expected.Substring("sha256:".Length).Trim();
            if (expected.Length != 64) return false;

            try
            {
                var actual = ComputeSha256Hex(filePath);
                return CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.ASCII.GetBytes(actual),
                    System.Text.Encoding.ASCII.GetBytes(expected.ToLowerInvariant()));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SHA-256 doğrulama hatası: {ex.Message}");
                return false;
            }
        }

        internal static bool VerifyAuthenticodeSignature(string filePath, string expectedPublisherSubstring = null)
        {
            if (!IsValidPeExecutable(filePath)) return false;

            try
            {
                var fileInfo = new WINTRUST_FILE_INFO
                {
                    cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
                    pcwszFilePath = filePath
                };

                var fileInfoPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
                try
                {
                    Marshal.StructureToPtr(fileInfo, fileInfoPtr, false);
                    var trustData = new WINTRUST_DATA
                    {
                        cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
                        dwUIChoice = 2, // WTD_UI_NONE
                        fdwRevocationChecks = 0, // WTD_REVOKE_NONE (offline-safe)
                        dwUnionChoice = 1, // WTD_CHOICE_FILE
                        pFile = fileInfoPtr,
                        dwStateAction = 0, // WTD_STATEACTION_IGNORE
                        dwProvFlags = 0x00000010 // WTD_REVOCATION_CHECK_NONE
                    };

                    var actionGuid = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2
                    uint result = WinVerifyTrust(IntPtr.Zero, ref actionGuid, ref trustData);
                    if (result != 0)
                    {
                        Debug.WriteLine($"WinVerifyTrust başarısız (0x{result:X8}): {filePath}");
                        return false;
                    }
                }
                finally
                {
                    Marshal.DestroyStructure<WINTRUST_FILE_INFO>(fileInfoPtr);
                    Marshal.FreeHGlobal(fileInfoPtr);
                }

                if (!string.IsNullOrWhiteSpace(expectedPublisherSubstring))
                {
                    using var rawCert = X509Certificate.CreateFromSignedFile(filePath);
                    using var cert = new X509Certificate2(rawCert);
                    var simpleName = cert.GetNameInfo(X509NameType.SimpleName, false);
                    var publisher = !string.IsNullOrWhiteSpace(simpleName) ? simpleName : cert.Subject;
                    if (string.IsNullOrWhiteSpace(publisher) ||
                        publisher.IndexOf(expectedPublisherSubstring, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        Debug.WriteLine($"Beklenen yayıncı uyuşmadı: {publisher}");
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Authenticode doğrulama hatası: {ex.Message}");
                return false;
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public IntPtr pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
        }

        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = false, CharSet = CharSet.Unicode)]
        private static extern uint WinVerifyTrust(IntPtr hwnd, ref Guid pgActionID, ref WINTRUST_DATA pWVTData);
    }
}
