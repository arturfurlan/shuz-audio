using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;

namespace VelocivoSoundBooster
{
    public sealed class UpdateManager
    {
        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        private readonly string _manifestUrl;

        public UpdateManager(string manifestUrl)
        {
            _manifestUrl = manifestUrl ?? string.Empty;
        }

        public bool IsConfigured =>
            Uri.TryCreate(_manifestUrl, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

        public async Task<UpdateInfo> CheckForUpdateAsync(Version currentVersion)
        {
            if (!IsConfigured) return null;

            using var stream = await Http.GetStreamAsync(_manifestUrl);
            var manifest = await JsonSerializer.DeserializeAsync<UpdateManifest>(stream);
            if (manifest == null || string.IsNullOrWhiteSpace(manifest.Version) || string.IsNullOrWhiteSpace(manifest.InstallerUrl))
            {
                return null;
            }

            if (!TryParseVersion(manifest.Version, out var latestVersion))
            {
                return null;
            }

            if (latestVersion <= currentVersion)
            {
                return null;
            }

            return new UpdateInfo(
                latestVersion,
                manifest.InstallerUrl,
                manifest.Sha256 ?? string.Empty,
                manifest.Notes ?? string.Empty);
        }

        public async Task<string> DownloadInstallerAsync(UpdateInfo updateInfo)
        {
            if (updateInfo == null) throw new ArgumentNullException(nameof(updateInfo));
            if (!Uri.TryCreate(updateInfo.InstallerUrl, UriKind.Absolute, out _))
            {
                throw new InvalidOperationException("URL do instalador invalida.");
            }

            string targetPath = Path.Combine(
                Path.GetTempPath(),
                $"SHUZ_AUDIO_Update_{updateInfo.Version}.exe");

            using (var response = await Http.GetAsync(updateInfo.InstallerUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                await using var input = await response.Content.ReadAsStreamAsync();
                await using var output = File.Create(targetPath);
                await input.CopyToAsync(output);
            }

            if (!string.IsNullOrWhiteSpace(updateInfo.Sha256))
            {
                string actualHash = ComputeSha256(targetPath);
                if (!actualHash.Equals(updateInfo.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(targetPath);
                    throw new InvalidOperationException("Falha na validacao de seguranca do instalador (SHA256).");
                }
            }

            return targetPath;
        }

        public static void LaunchInstaller(string installerPath)
        {
            if (string.IsNullOrWhiteSpace(installerPath) || !File.Exists(installerPath))
            {
                throw new FileNotFoundException("Instalador nao encontrado.", installerPath);
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-",
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Path.GetDirectoryName(installerPath) ?? Environment.CurrentDirectory
            };

            Process.Start(startInfo);
        }

        private static bool TryParseVersion(string text, out Version version)
        {
            version = new Version(0, 0, 0, 0);
            if (string.IsNullOrWhiteSpace(text)) return false;

            string[] parts = text.Trim().Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2) text += ".0";
            return Version.TryParse(text, out version);
        }

        private static string ComputeSha256(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            byte[] hash = sha.ComputeHash(stream);
            return Convert.ToHexString(hash);
        }

        private sealed class UpdateManifest
        {
            public string Version { get; set; }
            public string InstallerUrl { get; set; }
            public string Sha256 { get; set; }
            public string Notes { get; set; }
        }
    }

    public sealed class UpdateInfo
    {
        public UpdateInfo(Version version, string installerUrl, string sha256, string notes)
        {
            Version = version;
            InstallerUrl = installerUrl;
            Sha256 = sha256;
            Notes = notes;
        }

        public Version Version { get; }
        public string InstallerUrl { get; }
        public string Sha256 { get; }
        public string Notes { get; }
    }
}
