using System;
using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace VelocivoSoundBooster
{
    /// <summary>
    /// Controller for Equalizer APO - Open Source Audio Processing Object
    /// This is the REAL solution - same technology as Letasoft but FREE!
    /// </summary>
    public class EqualizerAPOController : IDisposable
    {
        private const string APO_REGISTRY_PATH = @"SOFTWARE\EqualizerAPO";
        private const string APO_INSTALL_PATH_32 = @"C:\Program Files (x86)\EqualizerAPO";
        private const string APO_INSTALL_PATH_64 = @"C:\Program Files\EqualizerAPO";
        private const string CONFIG_FILE_NAME = "config.txt";
        private const string VELOCIVO_MARKER = "# Velocivo Sound Booster Control";
        /// <summary>URL do manifest de versão do Equalizer APO (atualizado pelo Shuz Audio para compatibilidade com Windows).</summary>
        public const string APO_VERSION_MANIFEST_URL = "https://shuzaudio.vercel.app/equalizerapo-version.json";

        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };

        private string _configFilePath;
        private double _currentBoostLevel = 1.0;
        private bool _isActive = false;
        private string _originalConfig;

        public bool IsEqualizerAPOInstalled { get; private set; }
        public string EqualizerAPOPath { get; private set; }
        public string InstallationMessage { get; private set; }
        /// <summary>Versão instalada do Equalizer APO (ex.: "1.3.0") ou null se não detectada.</summary>
        public Version InstalledVersion { get; private set; }

        public EqualizerAPOController()
        {
            DetectEqualizerAPO();
        }

        private void DetectEqualizerAPO()
        {
            // Try to find Equalizer APO via registry
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(APO_REGISTRY_PATH))
                {
                    if (key != null)
                    {
                        EqualizerAPOPath = key.GetValue("InstallPath") as string;
                    }
                }
            }
            catch { }

            // Try default installation paths
            if (string.IsNullOrEmpty(EqualizerAPOPath))
            {
                if (Directory.Exists(APO_INSTALL_PATH_64))
                {
                    EqualizerAPOPath = APO_INSTALL_PATH_64;
                }
                else if (Directory.Exists(APO_INSTALL_PATH_32))
                {
                    EqualizerAPOPath = APO_INSTALL_PATH_32;
                }
            }

            if (!string.IsNullOrEmpty(EqualizerAPOPath))
            {
                _configFilePath = Path.Combine(EqualizerAPOPath, "config", CONFIG_FILE_NAME);
                IsEqualizerAPOInstalled = File.Exists(_configFilePath);
                InstalledVersion = GetInstalledAPOVersion();

                if (IsEqualizerAPOInstalled)
                {
                    InstallationMessage = $"✅ Equalizer APO detectado: {EqualizerAPOPath}";
                }
                else
                {
                    InstallationMessage = $"⚠️ Equalizer APO encontrado mas config não acessível";
                }
            }
            else
            {
                IsEqualizerAPOInstalled = false;
                InstallationMessage = "❌ Equalizer APO não instalado";
            }
        }

        /// <summary>
        /// Obtém a versão instalada do Equalizer APO (registro ou DLL no diretório de instalação).
        /// </summary>
        private Version GetInstalledAPOVersion()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(APO_REGISTRY_PATH))
                {
                    if (key != null)
                    {
                        var versionStr = key.GetValue("Version") as string;
                        if (!string.IsNullOrWhiteSpace(versionStr) && Version.TryParse(versionStr.Trim(), out var v))
                            return v;
                    }
                }
            }
            catch { }

            if (string.IsNullOrEmpty(EqualizerAPOPath)) return null;

            foreach (var fileName in new[] { "EqualizerAPO64.dll", "EqualizerAPO.dll", "Editor.exe" })
            {
                var dllPath = Path.Combine(EqualizerAPOPath, fileName);
                if (!File.Exists(dllPath)) continue;
                try
                {
                    var info = FileVersionInfo.GetVersionInfo(dllPath);
                    var verStr = info.FileVersion ?? info.ProductVersion;
                    if (!string.IsNullOrWhiteSpace(verStr) && Version.TryParse(verStr.Trim(), out var v))
                        return v;
                }
                catch { }
            }

            return null;
        }

        /// <summary>
        /// Verifica se existe atualização do Equalizer APO em relação à versão instalada.
        /// Retorna dados da atualização se houver versão mais nova; caso contrário, null.
        /// </summary>
        public async Task<APOUpdateInfo> CheckForAPOUpdateAsync()
        {
            if (!IsEqualizerAPOInstalled) return null;
            try
            {
                using var stream = await _httpClient.GetStreamAsync(APO_VERSION_MANIFEST_URL).ConfigureAwait(false);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var manifest = await JsonSerializer.DeserializeAsync<APOVersionManifest>(stream, options).ConfigureAwait(false);
                if (manifest == null || string.IsNullOrWhiteSpace(manifest.LatestVersion))
                    return null;
                if (!Version.TryParse(manifest.LatestVersion.Trim(), out var latestVersion))
                    return null;
                var installed = InstalledVersion ?? new Version(0, 0, 0);
                if (latestVersion <= installed)
                    return null;
                var downloadUrl = !string.IsNullOrWhiteSpace(manifest.DownloadUrl)
                    ? manifest.DownloadUrl
                    : "https://sourceforge.net/projects/equalizerapo/";
                return new APOUpdateInfo(latestVersion, downloadUrl, manifest.ReleaseNotes ?? "");
            }
            catch
            {
                return null;
            }
        }

        public void SetBoostLevel(double level)
        {
            _currentBoostLevel = Math.Max(0.0, Math.Min(5.0, level));
            
            if (_isActive)
            {
                ApplyBoost();
            }
        }

        public void Start()
        {
            if (!IsEqualizerAPOInstalled)
            {
                throw new InvalidOperationException(
                    "Equalizer APO não está instalado.\n\n" +
                    "Download: https://sourceforge.net/projects/equalizerapo/\n\n" +
                    "Após instalar, reinicie o computador.");
            }

            if (_isActive) return;

            try
            {
                // Verify config file exists and is accessible
                if (string.IsNullOrEmpty(_configFilePath))
                {
                    throw new InvalidOperationException("Caminho do arquivo de configuração não encontrado.");
                }

                if (!File.Exists(_configFilePath))
                {
                    throw new InvalidOperationException(
                        $"Arquivo de configuração não encontrado:\n{_configFilePath}\n\n" +
                        "Verifique se o Equalizer APO está instalado corretamente.");
                }

                // Backup original config (sem nenhum bloco nosso, para restaurar limpo ao desativar)
                string rawConfig = File.ReadAllText(_configFilePath);
                _originalConfig = RemoveVelocivoBoostFromText(rawConfig);

                // Apply boost
                ApplyBoost();
                _isActive = true;
            }
            catch (UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    "Sem permissão para acessar arquivos do Equalizer APO.\n\n" +
                    "Execute o Velocivo Sound Booster como Administrador.");
            }
            catch (InvalidOperationException)
            {
                throw; // Re-throw our custom exceptions
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Falha ao ativar boost: {ex.GetType().Name}\n{ex.Message}", ex);
            }
        }

        public void Stop()
        {
            if (!_isActive) return;

            try
            {
                // Restore original configuration with retry
                for (int retry = 0; retry < 3; retry++)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(_originalConfig))
                        {
                            File.WriteAllText(_configFilePath, _originalConfig);
                        }
                        else
                        {
                            RemoveVelocivoBoost();
                        }
                        System.Threading.Thread.Sleep(150);
                        break;
                    }
                    catch
                    {
                        if (retry == 2) throw;
                        System.Threading.Thread.Sleep(100);
                    }
                }

                _isActive = false;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Falha ao desativar boost: {ex.Message}", ex);
            }
        }

        private void ApplyBoost()
        {
            try
            {
                // Convert boost percentage to dB
                // Formula: dB = 20 * log10(boost_level)
                double boostDB = 20.0 * Math.Log10(_currentBoostLevel);
                
                // Read current config with retry (APO might be reading it)
                string currentConfig = "";
                for (int retry = 0; retry < 3; retry++)
                {
                    try
                    {
                        if (File.Exists(_configFilePath))
                        {
                            currentConfig = File.ReadAllText(_configFilePath);
                        }
                        break;
                    }
                    catch
                    {
                        if (retry == 2) throw;
                        System.Threading.Thread.Sleep(100);
                    }
                }

                // Remove previous Velocivo boost if exists
                currentConfig = RemoveVelocivoBoostFromText(currentConfig);

                // Add our boost at the beginning
                string newConfig = $"{VELOCIVO_MARKER}\n";
                newConfig += $"Preamp: {boostDB:F1} dB\n";
                newConfig += $"# Boost Level: {(_currentBoostLevel * 100):F0}%\n";
                newConfig += $"# Generated by Velocivo Sound Booster\n\n";
                newConfig += currentConfig;

                // Write new config with retry
                for (int retry = 0; retry < 3; retry++)
                {
                    try
                    {
                        File.WriteAllText(_configFilePath, newConfig);
                        break;
                    }
                    catch
                    {
                        if (retry == 2) throw;
                        System.Threading.Thread.Sleep(100);
                    }
                }

                // Small delay to let APO process
                System.Threading.Thread.Sleep(50);
            }
            catch (UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    "Sem permissão para modificar configuração do Equalizer APO.\n\n" +
                    "Execute o Velocivo Sound Booster como Administrador.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Falha ao aplicar boost: {ex.Message}", ex);
            }
        }

        private void RemoveVelocivoBoost()
        {
            try
            {
                if (!File.Exists(_configFilePath)) return;

                string config = File.ReadAllText(_configFilePath);
                string cleanedConfig = RemoveVelocivoBoostFromText(config);
                File.WriteAllText(_configFilePath, cleanedConfig);
            }
            catch { }
        }

        private string RemoveVelocivoBoostFromText(string config)
        {
            if (string.IsNullOrEmpty(config)) return config;

            try
            {
                var lines = config.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                var result = new System.Text.StringBuilder(config.Length);
                bool skipMode = false;
                int linesSkipped = 0;

                foreach (var line in lines)
                {
                    if (line.Contains(VELOCIVO_MARKER))
                    {
                        skipMode = true;
                        continue;
                    }

                    if (skipMode)
                    {
                        linesSkipped++;
                        
                        // Safety: never skip more than 10 lines
                        if (linesSkipped > 10)
                        {
                            skipMode = false;
                        }
                        
                        // Skip lines until we find an empty line or non-Velocivo content
                        if (string.IsNullOrWhiteSpace(line))
                        {
                            skipMode = false;
                            continue; // Skip the empty line too
                        }
                        else if (line.StartsWith("Preamp:") || line.StartsWith("# Boost Level:") || 
                                 line.StartsWith("# Generated by Velocivo"))
                        {
                            continue;
                        }
                        else
                        {
                            skipMode = false;
                        }
                    }

                    if (!skipMode)
                    {
                        result.AppendLine(line);
                    }
                }

                return result.ToString();
            }
            catch
            {
                // If something goes wrong, return original
                return config;
            }
        }

        public void OpenEqualizerAPODownloadPage()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://sourceforge.net/projects/equalizerapo/",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        public void OpenEqualizerAPOConfigEditor()
        {
            try
            {
                if (!string.IsNullOrEmpty(EqualizerAPOPath))
                {
                    string editorPath = Path.Combine(EqualizerAPOPath, "Editor.exe");
                    if (File.Exists(editorPath))
                    {
                        Process.Start(editorPath);
                    }
                }
            }
            catch { }
        }

        public void Dispose()
        {
            if (_isActive)
            {
                Stop();
            }
        }

        public void TryForceDisableBoost()
        {
            try
            {
                RemoveVelocivoBoost();
                _isActive = false;
            }
            catch { }
        }

        private sealed class APOVersionManifest
        {
            public string LatestVersion { get; set; }
            public string DownloadUrl { get; set; }
            public string ReleaseNotes { get; set; }
        }
    }

    /// <summary>
    /// Informação de atualização disponível do Equalizer APO.
    /// </summary>
    public sealed class APOUpdateInfo
    {
        public APOUpdateInfo(Version version, string downloadUrl, string releaseNotes)
        {
            Version = version;
            DownloadUrl = downloadUrl ?? "";
            ReleaseNotes = releaseNotes ?? "";
        }
        public Version Version { get; }
        public string DownloadUrl { get; }
        public string ReleaseNotes { get; }
    }
}
