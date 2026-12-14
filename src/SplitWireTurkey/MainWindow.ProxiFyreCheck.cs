using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows;

namespace SplitWireTurkey
{
    public partial class MainWindow
    {
        // Rights ProxiFyre (2.6+) refuses on any parent folder of its service files when an untrusted
        // identity holds them (ServiceInstallLocationPolicy.AncestorDangerousRights in ProxiFyre):
        // DELETE, FILE_DELETE_CHILD, WRITE_DAC, WRITE_OWNER, plus GENERIC_ALL / GENERIC_WRITE.
        private const int ProxiFyreAncestorDangerousMask =
            0x00010000 | 0x00000040 | 0x00040000 | 0x00080000 | 0x10000000 | 0x40000000;

        /// <summary>
        /// Encoding of Windows console tools (sc, net, netsh, cmd, powershell, schtasks, icacls) when
        /// their output is redirected: the OEM code page (857 on Turkish Windows). Reading it as UTF-8
        /// garbled non-ASCII text in the logs ("baŸlatld" instead of "başlatıldı").
        /// </summary>
        internal static readonly System.Text.Encoding ConsoleToolEncoding = CreateConsoleToolEncoding();

        private static System.Text.Encoding CreateConsoleToolEncoding()
        {
            try
            {
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                return System.Text.Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            }
            catch
            {
                return System.Text.Encoding.UTF8;
            }
        }

        private const string TrustedInstallerSid = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";

        /// <summary>
        /// Checks the parent folders of ProxiFyre the same way ProxiFyre does before it runs as a
        /// LocalSystem service. Returns false with the folder and identity when ProxiFyre would refuse
        /// to start (for example a C:\ root that grants Authenticated Users Modify, which happens on
        /// disks copied from another installation). The ProxiFyre folder itself is not checked: the
        /// setup tightens its permissions before installing the service.
        /// </summary>
        internal static bool IsProxiFyreLocationAccepted(string proxifyreDirectory, out string? folder, out string? identity)
        {
            folder = null;
            identity = null;
            try
            {
                var current = new DirectoryInfo(Path.GetFullPath(proxifyreDirectory)).Parent;
                while (current != null)
                {
                    var rules = current.GetAccessControl(AccessControlSections.Access)
                        .GetAccessRules(true, true, typeof(SecurityIdentifier));
                    foreach (FileSystemAccessRule rule in rules)
                    {
                        if (rule.AccessControlType != AccessControlType.Allow) continue;
                        if ((rule.PropagationFlags & PropagationFlags.InheritOnly) != 0) continue;
                        if (rule.IdentityReference is not SecurityIdentifier sid || IsTrustedProxiFyreIdentity(sid)) continue;
                        if (((int)rule.FileSystemRights & ProxiFyreAncestorDangerousMask) == 0) continue;

                        folder = current.FullName;
                        identity = DescribeSid(sid);
                        return false;
                    }
                    current = current.Parent;
                }
                return true;
            }
            catch
            {
                // Permissions could not be read: let the installation and the service-start check decide.
                return true;
            }
        }

        private static bool IsTrustedProxiFyreIdentity(SecurityIdentifier sid) =>
            sid.IsWellKnown(WellKnownSidType.LocalSystemSid) ||
            sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) ||
            string.Equals(sid.Value, TrustedInstallerSid, StringComparison.OrdinalIgnoreCase);

        private static string DescribeSid(SecurityIdentifier sid)
        {
            try
            {
                return $"{sid.Translate(typeof(NTAccount)).Value} ({sid.Value})";
            }
            catch
            {
                return sid.Value;
            }
        }

        /// <summary>
        /// Runs the ProxiFyre location check before a ByeDPI Split Tunneling setup changes anything.
        /// Shows an error and returns false when ProxiFyre would refuse to run on this computer.
        /// </summary>
        private bool CheckProxiFyreLocationBeforeSetup(string logPath)
        {
            var proxifyreDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "res", "proxifyre");
            if (IsProxiFyreLocationAccepted(proxifyreDir, out var folder, out var identity))
            {
                File.AppendAllText(logPath, "ProxiFyre konum kontrolü: uygun.\n");
                return true;
            }

            File.AppendAllText(logPath, $"ProxiFyre konum kontrolü BAŞARISIZ: '{folder}' klasörü {identity} kimliğine silme/izin değiştirme hakkı veriyor. Kurulum yapılmadı.\n");
            Dispatcher.Invoke(() => System.Windows.MessageBox.Show(
                LanguageManager.GetText("messages", "proxifyre_location_unsafe")
                    .Replace("{0}", folder ?? string.Empty)
                    .Replace("{1}", identity ?? string.Empty),
                LanguageManager.GetText("messages", "error"),
                MessageBoxButton.OK, MessageBoxImage.Error));
            return false;
        }
    }
}
