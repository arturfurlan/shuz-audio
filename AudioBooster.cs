using System;
using System.Collections.Generic;
using NAudio.CoreAudioApi;

namespace VelocivoSoundBooster
{
    /// <summary>
    /// Simple audio booster using Audio Session Volume API
    /// This is a simplified approach that works similar to Letasoft:
    /// - Maximizes system volume to 100%
    /// - Stores original per-app volumes
    /// - Amplifies each app's volume proportionally
    /// 
    /// Limitation: Cannot boost above 100% per Windows API restrictions
    /// For true >100% boost, would need kernel-mode APO driver
    /// </summary>
    public class AudioBooster : IDisposable
    {
        private MMDevice _outputDevice;
        private MMDeviceEnumerator _enumerator;
        private double _boostLevel = 1.0;
        private bool _isRunning = false;
        private float _originalMasterVolume;
        private Dictionary<string, SessionVolumeInfo> _sessionVolumes;
        private System.Timers.Timer _updateTimer;

        public AudioBooster()
        {
            _sessionVolumes = new Dictionary<string, SessionVolumeInfo>();
            InitializeAudioDevices();
            
            // Update timer to handle new audio sessions and maintain boost
            _updateTimer = new System.Timers.Timer(300);
            _updateTimer.Elapsed += UpdateTimer_Elapsed;
        }

        private void InitializeAudioDevices()
        {
            try
            {
                _enumerator = new MMDeviceEnumerator();
                _outputDevice = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Falha ao inicializar dispositivos de áudio: {ex.Message}", ex);
            }
        }

        public void SetBoostLevel(double level)
        {
            _boostLevel = Math.Max(0.0, Math.Min(5.0, level));
            
            if (_isRunning)
            {
                ApplyBoostToAllSessions();
            }
        }

        public void Start()
        {
            if (_isRunning) return;

            try
            {
                // Store original master volume
                _originalMasterVolume = _outputDevice.AudioEndpointVolume.MasterVolumeLevelScalar;
                
                // Store original session volumes
                CaptureOriginalSessionVolumes();

                // Set master volume to maximum to allow maximum amplification
                _outputDevice.AudioEndpointVolume.MasterVolumeLevelScalar = 1.0f;

                // Apply boost to all sessions
                ApplyBoostToAllSessions();

                // Start update timer
                _updateTimer.Start();

                _isRunning = true;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Falha ao iniciar boost: {ex.Message}", ex);
            }
        }

        public void Stop()
        {
            if (!_isRunning) return;

            try
            {
                _updateTimer.Stop();

                // Restore all original volumes
                RestoreOriginalVolumes();

                // Restore master volume
                _outputDevice.AudioEndpointVolume.MasterVolumeLevelScalar = _originalMasterVolume;

                _sessionVolumes.Clear();

                _isRunning = false;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Falha ao parar boost: {ex.Message}", ex);
            }
        }

        private void UpdateTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (_isRunning)
            {
                ApplyBoostToAllSessions();
            }
        }

        private void CaptureOriginalSessionVolumes()
        {
            _sessionVolumes.Clear();

            try
            {
                var sessionManager = _outputDevice.AudioSessionManager;
                var sessions = sessionManager.Sessions;

                for (int i = 0; i < sessions.Count; i++)
                {
                    try
                    {
                        var session = sessions[i];
                        string sessionId = GetSessionId(session);

                        if (!string.IsNullOrEmpty(sessionId))
                        {
                            _sessionVolumes[sessionId] = new SessionVolumeInfo
                            {
                                OriginalVolume = session.SimpleAudioVolume.Volume,
                                OriginalMute = session.SimpleAudioVolume.Mute
                            };
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void ApplyBoostToAllSessions()
        {
            try
            {
                var sessionManager = _outputDevice.AudioSessionManager;
                var sessions = sessionManager.Sessions;

                for (int i = 0; i < sessions.Count; i++)
                {
                    try
                    {
                        var session = sessions[i];
                        string sessionId = GetSessionId(session);

                        if (string.IsNullOrEmpty(sessionId)) continue;

                        // Get or store original volume
                        if (!_sessionVolumes.ContainsKey(sessionId))
                        {
                            // Para novas sessões que surgem enquanto o boost já está ativo,
                            // o volume atual já pode estar amplificado. Estimamos o volume
                            // "original" dividindo pelo nível de boost atual para que,
                            // ao desativar, o som volte a um nível mais próximo do normal.
                            float currentVolume = session.SimpleAudioVolume.Volume;
                            float estimatedOriginal = currentVolume;

                            if (_boostLevel > 0.0001)
                            {
                                estimatedOriginal = Math.Min(1.0f, currentVolume / (float)_boostLevel);
                            }

                            _sessionVolumes[sessionId] = new SessionVolumeInfo
                            {
                                OriginalVolume = estimatedOriginal,
                                OriginalMute = session.SimpleAudioVolume.Mute
                            };
                        }

                        var volumeInfo = _sessionVolumes[sessionId];

                        // Don't modify if originally muted
                        if (volumeInfo.OriginalMute) continue;

                        // Calculate boosted volume (capped at 100% due to API limitation)
                        float boostedVolume = Math.Min(1.0f, volumeInfo.OriginalVolume * (float)_boostLevel);

                        // Apply boost
                        session.SimpleAudioVolume.Volume = boostedVolume;
                        session.SimpleAudioVolume.Mute = false;
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void RestoreOriginalVolumes()
        {
            try
            {
                var sessionManager = _outputDevice.AudioSessionManager;
                var sessions = sessionManager.Sessions;

                for (int i = 0; i < sessions.Count; i++)
                {
                    try
                    {
                        var session = sessions[i];
                        string sessionId = GetSessionId(session);

                        if (!string.IsNullOrEmpty(sessionId) && _sessionVolumes.ContainsKey(sessionId))
                        {
                            var volumeInfo = _sessionVolumes[sessionId];
                            session.SimpleAudioVolume.Volume = volumeInfo.OriginalVolume;
                            session.SimpleAudioVolume.Mute = volumeInfo.OriginalMute;
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private string GetSessionId(AudioSessionControl session)
        {
            try
            {
                uint processId = session.GetProcessID;
                string identifier = session.GetSessionIdentifier;
                return $"{processId}_{identifier}";
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            Stop();
            _updateTimer?.Dispose();
            _outputDevice?.Dispose();
            _enumerator?.Dispose();
        }
    }

    internal class SessionVolumeInfo
    {
        public float OriginalVolume { get; set; }
        public bool OriginalMute { get; set; }
    }
}
