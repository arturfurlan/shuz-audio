using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace VelocivoSoundBooster
{
    /// <summary>
    /// Idiomas suportados: pt-BR e en.
    /// </summary>
    public static class Localization
    {
        public const string LangPtBR = "pt-BR";
        public const string LangEn = "en";

        private const string AppSettingsRegistryPath = @"Software\Shuz Audio\Settings";
        private const string LanguageValueName = "Language";

        private static readonly Dictionary<string, string> PtBR = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "App_Title", "Shuz Audio" },
            { "Status_BoostActive", "BOOST ATIVO" },
            { "Status_Disabled", "DESATIVADO" },
            { "Main_Amplification", "AMPLIFICACAO" },
            { "Main_ActivateBoost", "\u26A1  ATIVAR BOOST" },
            { "Main_Deactivate", "\u25A0  DESATIVAR" },
            { "Main_Warning", "Aviso: niveis altos podem causar distorcao e desconforto auditivo." },
            { "Boost_VolumeNormal", "volume normal" },
            { "Boost_Leve", "leve" },
            { "Boost_MaisAlto", "mais alto" },
            { "Boost_Forte", "forte" },
            { "Boost_Cuidado", "cuidado!" },
            { "APO_Label", "EQUALIZER APO" },
            { "APO_Connected", "Conectado e ativo" },
            { "APO_ConnectedVersion", "Conectado e ativo ({0})" },
            { "APO_NotInstalled", "Nao instalado" },
            { "APO_UpdateAvailable", "Atualizacao disponivel" },
            { "Footer_Developed", "\u00A9 2026 Shuz Audio - Developed by " },
            { "Footer_Author", "Artur Furlan" },
            { "Settings_Title", "CONFIGURACOES" },
            { "Settings_StartWithWindows", "Iniciar com o Windows" },
            { "Settings_StartWithWindowsDesc", "Abre automaticamente quando voce entrar no sistema." },
            { "Settings_StartMinimized", "Iniciar minimizado" },
            { "Settings_StartMinimizedDesc", "Abre direto na bandeja do sistema." },
            { "Settings_CloseToTray", "Fechar para bandeja" },
            { "Settings_CloseToTrayDesc", "Ao fechar a janela, continua rodando na bandeja." },
            { "Settings_AutoUpdate", "Atualizacoes automaticas" },
            { "Settings_AutoUpdateDesc", "Verifica novas versoes ao iniciar." },
            { "Settings_Language", "Idioma" },
            { "Settings_LanguageDesc", "Linguagem da interface." },
            { "Settings_StatusWaiting", "Status: aguardando verificacao." },
            { "Settings_StatusDisabled", "Status: atualizacoes temporariamente desativadas por seguranca." },
            { "Settings_CheckUpdate", "Verificar" },
            { "Settings_UpdateNow", "Atualizar" },
            { "Settings_Theme", "Tema" },
            { "Settings_ThemeDesc", "Aparencia da interface." },
            { "Theme_Dark", "Escuro" },
            { "Theme_Light", "Claro" },
            { "Lang_ptBR", "Português (Brasil)" },
            { "Lang_en", "English" },
            { "Msg_Error", "Erro" },
            { "Msg_StartupFailed", "Nao foi possivel atualizar a inicializacao com o Windows." },
            { "Msg_ConfigFailed", "Nao foi possivel salvar configuracao." },
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "App_Title", "Shuz Audio" },
            { "Status_BoostActive", "BOOST ACTIVE" },
            { "Status_Disabled", "DISABLED" },
            { "Main_Amplification", "AMPLIFICATION" },
            { "Main_ActivateBoost", "\u26A1  ACTIVATE BOOST" },
            { "Main_Deactivate", "\u25A0  DEACTIVATE" },
            { "Main_Warning", "Warning: high levels may cause distortion and hearing discomfort." },
            { "Boost_VolumeNormal", "normal volume" },
            { "Boost_Leve", "light" },
            { "Boost_MaisAlto", "louder" },
            { "Boost_Forte", "strong" },
            { "Boost_Cuidado", "careful!" },
            { "APO_Label", "EQUALIZER APO" },
            { "APO_Connected", "Connected and active" },
            { "APO_ConnectedVersion", "Connected and active ({0})" },
            { "APO_NotInstalled", "Not installed" },
            { "APO_UpdateAvailable", "Update available" },
            { "Footer_Developed", "\u00A9 2026 Shuz Audio - Developed by " },
            { "Footer_Author", "Artur Furlan" },
            { "Settings_Title", "SETTINGS" },
            { "Settings_StartWithWindows", "Start with Windows" },
            { "Settings_StartWithWindowsDesc", "Opens automatically when you sign in." },
            { "Settings_StartMinimized", "Start minimized" },
            { "Settings_StartMinimizedDesc", "Opens directly to the system tray." },
            { "Settings_CloseToTray", "Close to tray" },
            { "Settings_CloseToTrayDesc", "When you close the window, the app keeps running in the tray." },
            { "Settings_AutoUpdate", "Automatic updates" },
            { "Settings_AutoUpdateDesc", "Check for new versions on startup." },
            { "Settings_Language", "Language" },
            { "Settings_LanguageDesc", "Interface language." },
            { "Settings_StatusWaiting", "Status: waiting for check." },
            { "Settings_StatusDisabled", "Status: updates temporarily disabled for security." },
            { "Settings_CheckUpdate", "Check" },
            { "Settings_UpdateNow", "Update" },
            { "Settings_Theme", "Theme" },
            { "Settings_ThemeDesc", "Interface appearance." },
            { "Theme_Dark", "Dark" },
            { "Theme_Light", "Light" },
            { "Lang_ptBR", "Português (Brasil)" },
            { "Lang_en", "English" },
            { "Msg_Error", "Error" },
            { "Msg_StartupFailed", "Could not update Windows startup." },
            { "Msg_ConfigFailed", "Could not save setting." },
        };

        private static Dictionary<string, string> _current = PtBR;

        public static string CurrentLanguage { get; private set; } = LangPtBR;

        public static void LoadFromRegistry()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(AppSettingsRegistryPath, false);
                var saved = key?.GetValue(LanguageValueName) as string;
                if (saved == LangEn || saved == LangPtBR)
                    SetLanguage(saved);
            }
            catch { }
        }

        public static void SetLanguage(string lang)
        {
            if (lang == LangEn)
            {
                _current = En;
                CurrentLanguage = LangEn;
            }
            else
            {
                _current = PtBR;
                CurrentLanguage = LangPtBR;
            }

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(AppSettingsRegistryPath, true);
                key?.SetValue(LanguageValueName, CurrentLanguage, RegistryValueKind.String);
            }
            catch { }

            LanguageChanged?.Invoke();
        }

        public static event Action LanguageChanged;

        public static string Get(string key)
        {
            return _current.TryGetValue(key, out var value) ? value : key;
        }

        public static string[] GetLanguageDisplayNames() => new[] { PtBR["Lang_ptBR"], En["Lang_en"] };
        public static string[] GetLanguageCodes() => new[] { LangPtBR, LangEn };
    }
}
