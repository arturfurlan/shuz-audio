using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Documents;
using System.Windows.Navigation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace VelocivoSoundBooster
{
    public partial class MainWindow : Window
    {
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private const int GWL_STYLE = -16;
        private const int WS_MINIMIZEBOX = 0x20000;

        private const string StartupRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupValueName = "Shuz Audio";
        private const string AppSettingsRegistryPath = @"Software\\Shuz Audio\\Settings";
        private const string StartMinimizedValueName = "StartMinimized";
        private const string CloseToTrayValueName = "CloseToTray";
        private const string LastBoostPercentValueName = "LastBoostPercent";
        private const string LastIsActiveValueName = "LastIsActive";
        private const string ThemeValueName = "Theme";

        private bool _isLoadingLanguageOption;
        private string _currentTheme = "dark";
        private readonly AudioBooster _audioBooster;
        private readonly EqualizerAPOController _apoController;
        private readonly DispatcherTimer _sliderDebounce;
        private readonly BlurEffect _settingsBlurEffect = new BlurEffect { Radius = 0 };

        private Forms.NotifyIcon _notifyIcon;
        private TrayPopupWindow _trayPopup;
        private Drawing.Icon _notifyIconAsset;

        private int _pendingBoostValue;
        private bool _isActive;
        private bool _restoreActiveOnLoad;
        private APOUpdateInfo _apoUpdateInfo;
        private bool _isLoadingStartupOption;
        private bool _isLoadingBehaviorOptions;
        private bool _isLoadingUpdateOption;
        private bool _startMinimized;
        private bool _closeToTray;
        private bool _allowExit;
        private bool _isWindowTransitioning;
        private bool _isClosingWithAnimation;

        public MainWindow()
        {
            InitializeComponent();

            _audioBooster = new AudioBooster();
            _apoController = new EqualizerAPOController();

            _sliderDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            _sliderDebounce.Tick += SliderDebounce_Tick;

            Localization.LoadFromRegistry();
            LoadLogo();
            LoadSessionState();
            UpdateBoostDisplay((int)BoostSlider.Value);
            ApplyLocalization();
            LoadThemeOption();
            ApplyTheme();
            UpdateUI();
            UpdateAPOPanel();
            CheckAPOUpdateInBackground();
            LoadStartupOption();
            LoadBehaviorOptions();
            LoadUpdateOption();
            InitializeTrayIcon();

            SizeChanged += (_, _) => UpdateClip();
            MainBorder.SizeChanged += (_, _) => UpdateClip();
            StateChanged += Window_StateChanged;
            SourceInitialized += Window_SourceInitialized;
            Loaded += MainWindow_Loaded;
            Localization.LanguageChanged += OnLanguageChanged;
        }

        private void OnLanguageChanged()
        {
            ApplyLocalization();
            ApplyTheme();
            UpdateUI();
            UpdateAPOPanel();
            UpdateBoostDisplay((int)BoostSlider.Value);
        }

        private void ApplyLocalization()
        {
            Title = Localization.Get("App_Title");
            if (AmplificationLabel != null) AmplificationLabel.Text = Localization.Get("Main_Amplification");
            if (WarningText != null) WarningText.Text = Localization.Get("Main_Warning");
            if (APOLabelText != null) APOLabelText.Text = Localization.Get("APO_Label");
            if (FooterDevelopedRun != null) FooterDevelopedRun.Text = Localization.Get("Footer_Developed");
            if (LinkedInLink != null)
            {
                LinkedInLink.Inlines.Clear();
                LinkedInLink.Inlines.Add(new Run(Localization.Get("Footer_Author")));
            }
            if (SettingsTitleText != null) SettingsTitleText.Text = Localization.Get("Settings_Title");
            if (StartupLabel != null) StartupLabel.Text = Localization.Get("Settings_StartWithWindows");
            if (StartupDesc != null) StartupDesc.Text = Localization.Get("Settings_StartWithWindowsDesc");
            if (StartMinimizedLabel != null) StartMinimizedLabel.Text = Localization.Get("Settings_StartMinimized");
            if (StartMinimizedDesc != null) StartMinimizedDesc.Text = Localization.Get("Settings_StartMinimizedDesc");
            if (CloseToTrayLabel != null) CloseToTrayLabel.Text = Localization.Get("Settings_CloseToTray");
            if (CloseToTrayDesc != null) CloseToTrayDesc.Text = Localization.Get("Settings_CloseToTrayDesc");
            if (AutoUpdateLabel != null) AutoUpdateLabel.Text = Localization.Get("Settings_AutoUpdate");
            if (AutoUpdateDesc != null) AutoUpdateDesc.Text = Localization.Get("Settings_AutoUpdateDesc");
            if (LanguageLabel != null) LanguageLabel.Text = Localization.Get("Settings_Language");
            if (LanguageDesc != null) LanguageDesc.Text = Localization.Get("Settings_LanguageDesc");
            if (ThemeLabel != null) ThemeLabel.Text = Localization.Get("Settings_Theme");
            if (ThemeDesc != null) ThemeDesc.Text = Localization.Get("Settings_ThemeDesc");
            if (CheckUpdateNowButton != null) CheckUpdateNowButton.Content = Localization.Get("Settings_CheckUpdate");
            if (UpdateNowButton != null) UpdateNowButton.Content = Localization.Get("Settings_UpdateNow");
            if (UpdateStatusText != null && UpdateStatusText.Text != null) UpdateStatusText.Text = Localization.Get("Settings_StatusWaiting");

            if (LanguageCombo != null)
            {
                _isLoadingLanguageOption = true;
                LanguageCombo.ItemsSource = Localization.GetLanguageDisplayNames();
                LanguageCombo.SelectedIndex = Localization.CurrentLanguage == Localization.LangEn ? 1 : 0;
                _isLoadingLanguageOption = false;
            }
        }

        private void Window_SourceInitialized(object sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int style = GetWindowLong(hwnd, GWL_STYLE);
            SetWindowLong(hwnd, GWL_STYLE, style | WS_MINIMIZEBOX);
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (_startMinimized)
            {
                HideToTray();
            }
            else
            {
                AnimateWindowIn();
            }

            if (_restoreActiveOnLoad)
            {
                await SetBoostActiveAsync(true);
                SaveSessionState();
            }
        }

        private void LoadLogo()
        {
            try
            {
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shuzaudio.png");
                if (File.Exists(logoPath))
                {
                    LogoBrush.ImageSource = LoadBitmap(logoPath);
                }

                var taskbarIcon = GetApplicationIconForWindow();
                if (taskbarIcon != null)
                {
                    Icon = taskbarIcon;
                }
            }
            catch { }
        }

        private static BitmapImage LoadBitmap(string path)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            return bmp;
        }

        private void InitializeTrayIcon()
        {
            _notifyIcon = new Forms.NotifyIcon
            {
                Text = "Shuz Audio",
                Visible = true
            };

            try
            {
                _notifyIconAsset = GetApplicationIconForTray();
                if (_notifyIconAsset != null)
                {
                    _notifyIcon.Icon = _notifyIconAsset;
                }
            }
            catch { }

            _notifyIcon.MouseUp += NotifyIcon_MouseUp;
            _notifyIcon.DoubleClick += (_, _) => RestoreFromTray();
        }

        private void NotifyIcon_MouseUp(object sender, Forms.MouseEventArgs e)
        {
            if (_allowExit || Dispatcher.HasShutdownStarted) return;

            if (e.Button == Forms.MouseButtons.Left)
            {
                Dispatcher.Invoke(RestoreFromTray);
                return;
            }

            if (e.Button == Forms.MouseButtons.Right)
            {
                Dispatcher.Invoke(ShowTrayPopup);
            }
        }

        private void ShowTrayPopup()
        {
            if (_allowExit) return;

            if (_trayPopup != null && _trayPopup.IsVisible)
            {
                _trayPopup.Activate();
                return;
            }

            try
            {
                _trayPopup = new TrayPopupWindow();
                _trayPopup.SetBoostValue((int)BoostSlider.Value);
                _trayPopup.BoostValueChanged += value => BoostSlider.Value = value;
                _trayPopup.OpenRequested += RestoreFromTray;
                _trayPopup.ExitRequested += ExitApplication;
                _trayPopup.Closed += (_, _) => _trayPopup = null;

                var area = Forms.Screen.PrimaryScreen.WorkingArea;
                _trayPopup.Left = area.Right - _trayPopup.Width - 12;
                _trayPopup.Top = area.Bottom - _trayPopup.Height - 12;
                _trayPopup.Show();
                _trayPopup.Activate();
            }
            catch
            {
                _trayPopup = null;
            }
        }

        private void HideToTray()
        {
            WindowState = WindowState.Normal;
            Hide();
            ShowInTaskbar = false;
            if (_notifyIcon != null) _notifyIcon.Visible = true;
        }

        private void RestoreFromTray()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = WindowState.Normal;
            Activate();
            AnimateWindowIn();
        }

        public void RestoreFromExternalRequest()
        {
            if (!IsVisible || !ShowInTaskbar)
            {
                RestoreFromTray();
                return;
            }

            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Show();
            Activate();
            Topmost = true;
            Topmost = false;
            Focus();
        }

        private void ExitApplication()
        {
            ForceDisableBoost();
            _allowExit = true;
            if (_notifyIcon != null) _notifyIcon.Visible = false;
            _trayPopup?.Close();
            Close();
        }

        private static Drawing.Icon GetApplicationIconForTray()
        {
            if (!string.IsNullOrWhiteSpace(Environment.ProcessPath))
            {
                var exeIcon = Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
                if (exeIcon != null) return (Drawing.Icon)exeIcon.Clone();
            }

            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shuzaudio-taskbar-2.ico");
            if (File.Exists(icoPath))
            {
                return new Drawing.Icon(icoPath);
            }

            return null;
        }

        private static ImageSource GetApplicationIconForWindow()
        {
            var icon = GetApplicationIconForTray();
            if (icon == null) return null;

            return Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
        }

        private void AnimateWindowIn()
        {
            if (_isWindowTransitioning || !IsVisible) return;

            _isWindowTransitioning = true;
            MainBorder.RenderTransform = new TranslateTransform(0, 10);
            BeginAnimation(OpacityProperty, null);
            Opacity = 0;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var slideUp = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(190))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            fadeIn.Completed += (_, _) =>
            {
                BeginAnimation(OpacityProperty, null);
                Opacity = 1;
                MainBorder.RenderTransform = new TranslateTransform(0, 0);
                _isWindowTransitioning = false;
            };

            BeginAnimation(OpacityProperty, fadeIn);
            ((TranslateTransform)MainBorder.RenderTransform).BeginAnimation(TranslateTransform.YProperty, slideUp);
        }

        private void AnimateMinimize()
        {
            if (_isWindowTransitioning || !IsVisible) return;
            _isWindowTransitioning = true;

            MainBorder.RenderTransform = new TranslateTransform(0, 0);
            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            var slideDown = new DoubleAnimation(0, 12, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            fadeOut.Completed += (_, _) =>
            {
                WindowState = WindowState.Minimized;
                ResetWindowVisualState();
                _isWindowTransitioning = false;
            };

            BeginAnimation(OpacityProperty, fadeOut);
            ((TranslateTransform)MainBorder.RenderTransform).BeginAnimation(TranslateTransform.YProperty, slideDown);
        }

        private void AnimateHideToTray()
        {
            if (_isWindowTransitioning || !IsVisible)
            {
                HideToTray();
                return;
            }

            _isWindowTransitioning = true;
            MainBorder.RenderTransform = new TranslateTransform(0, 0);

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            var slideDown = new DoubleAnimation(0, 10, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            fadeOut.Completed += (_, _) =>
            {
                ResetWindowVisualState();
                HideToTray();
                _isWindowTransitioning = false;
            };

            BeginAnimation(OpacityProperty, fadeOut);
            ((TranslateTransform)MainBorder.RenderTransform).BeginAnimation(TranslateTransform.YProperty, slideDown);
        }

        private void AnimateClose()
        {
            if (_isClosingWithAnimation || _isWindowTransitioning) return;

            _isClosingWithAnimation = true;
            _isWindowTransitioning = true;
            MainBorder.RenderTransform = new TranslateTransform(0, 0);

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            var slideDown = new DoubleAnimation(0, 8, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            fadeOut.Completed += (_, _) =>
            {
                ResetWindowVisualState();
                _isWindowTransitioning = false;
                _allowExit = true;
                Close();
            };

            BeginAnimation(OpacityProperty, fadeOut);
            ((TranslateTransform)MainBorder.RenderTransform).BeginAnimation(TranslateTransform.YProperty, slideDown);
        }

        private void ResetWindowVisualState()
        {
            BeginAnimation(OpacityProperty, null);
            Opacity = 1;
            MainBorder.RenderTransform = new TranslateTransform(0, 0);
        }

        private void UpdateClip()
        {
            if (MainBorder.ActualWidth > 0 && MainBorder.ActualHeight > 0)
            {
                ClipRect.Rect = new Rect(0, 0, MainBorder.ActualWidth, MainBorder.ActualHeight);
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            LoadStartupOption();
            LoadBehaviorOptions();
            LoadUpdateOption();
            LoadLanguageOption();
            OpenSettingsModal();
        }

        private void CloseSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            CloseSettingsModal();
        }

        private void OpenSettingsModal()
        {
            SettingsOverlay.Visibility = Visibility.Visible;
            SettingsOverlay.BeginAnimation(OpacityProperty, null);
            SettingsModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            SettingsModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            _settingsBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, null);
            MainBorder.Effect = _settingsBlurEffect;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var scaleIn = new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(170))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var blurIn = new DoubleAnimation(0, 4, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            SettingsOverlay.BeginAnimation(OpacityProperty, fadeIn);
            SettingsModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleIn);
            SettingsModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleIn);
            _settingsBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, blurIn);
        }

        private void CloseSettingsModal()
        {
            var fadeOut = new DoubleAnimation(SettingsOverlay.Opacity, 0, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            var scaleOut = new DoubleAnimation(SettingsModalScale.ScaleX, 0.96, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            var blurOut = new DoubleAnimation(_settingsBlurEffect.Radius, 0, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            fadeOut.Completed += (_, _) =>
            {
                SettingsOverlay.Visibility = Visibility.Collapsed;
                MainBorder.Effect = null;
            };

            SettingsOverlay.BeginAnimation(OpacityProperty, fadeOut);
            SettingsModalScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleOut);
            SettingsModalScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleOut);
            _settingsBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, blurOut);
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            AnimateMinimize();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (_closeToTray)
            {
                AnimateHideToTray();
                return;
            }

            AnimateClose();
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized && _closeToTray)
            {
                HideToTray();
            }
        }

        private void LinkedInLink_Click(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = e.Uri.AbsoluteUri,
                    UseShellExecute = true
                });
            }
            catch { }
            e.Handled = true;
        }

        private void UpdateAPOPanel()
        {
            if (_apoController.IsEqualizerAPOInstalled)
            {
                APOIcon.Text = "\u2713";
                APOIcon.Foreground = Brush(0x00, 0xE6, 0x76);
                if (_apoUpdateInfo != null)
                {
                    APOStatusText.Text = Localization.Get("APO_UpdateAvailable");
                    APOStatusText.Foreground = Brush(0xFF, 0xAA, 0x33);
                }
                else
                {
                    APOStatusText.Text = Localization.Get("APO_Connected");
                    APOStatusText.Foreground = Brush(0x00, 0xE6, 0x76);
                }
                APOActionText.Text = "";
            }
            else
            {
                APOIcon.Text = "\u25CB";
                APOIcon.Foreground = Brush(0x55, 0x55, 0x68);
                APOStatusText.Text = Localization.Get("APO_NotInstalled");
                APOStatusText.Foreground = Brush(0x77, 0x77, 0x88);
                APOActionText.Text = "";
            }
        }

        private async void CheckAPOUpdateInBackground()
        {
            if (!_apoController.IsEqualizerAPOInstalled) return;
            try
            {
                var updateInfo = await _apoController.CheckForAPOUpdateAsync().ConfigureAwait(false);
                Dispatcher.Invoke(() =>
                {
                    _apoUpdateInfo = updateInfo;
                    UpdateAPOPanel();
                });
            }
            catch { }
        }

        private void LoadStartupOption()
        {
            _isLoadingStartupOption = true;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(StartupRegistryPath, false);
                string currentValue = key?.GetValue(StartupValueName) as string;
                StartupWithWindowsCheck.IsChecked = !string.IsNullOrWhiteSpace(currentValue);
            }
            catch
            {
                StartupWithWindowsCheck.IsChecked = false;
            }
            finally
            {
                _isLoadingStartupOption = false;
            }
        }

        private void StartupWithWindowsCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingStartupOption) return;

            bool enable = StartupWithWindowsCheck.IsChecked == true;
            try
            {
                SetStartupWithWindows(enable);
            }
            catch (Exception ex)
            {
                _isLoadingStartupOption = true;
                StartupWithWindowsCheck.IsChecked = !enable;
                _isLoadingStartupOption = false;

                MessageBox.Show(Localization.Get("Msg_StartupFailed") + "\n" + ex.Message, Localization.Get("App_Title"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static void SetStartupWithWindows(bool enable)
        {
            using var key = Registry.CurrentUser.CreateSubKey(StartupRegistryPath, true)
                ?? throw new InvalidOperationException("Falha ao acessar a chave de inicializacao.");

            if (enable)
            {
                string exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath))
                {
                    exePath = Process.GetCurrentProcess().MainModule?.FileName;
                }

                if (string.IsNullOrWhiteSpace(exePath))
                {
                    throw new InvalidOperationException("Executavel atual nao identificado.");
                }

                key.SetValue(StartupValueName, $"\"{exePath}\"", RegistryValueKind.String);
                return;
            }

            key.DeleteValue(StartupValueName, false);
        }

        private void LoadBehaviorOptions()
        {
            _isLoadingBehaviorOptions = true;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(AppSettingsRegistryPath, false);
                _startMinimized = Convert.ToInt32(key?.GetValue(StartMinimizedValueName, 0) ?? 0) == 1;
                _closeToTray = Convert.ToInt32(key?.GetValue(CloseToTrayValueName, 0) ?? 0) == 1;

                if (StartMinimizedCheck != null) StartMinimizedCheck.IsChecked = _startMinimized;
                if (CloseToTrayCheck != null) CloseToTrayCheck.IsChecked = _closeToTray;
            }
            catch
            {
                _startMinimized = false;
                _closeToTray = false;
                if (StartMinimizedCheck != null) StartMinimizedCheck.IsChecked = false;
                if (CloseToTrayCheck != null) CloseToTrayCheck.IsChecked = false;
            }
            finally
            {
                _isLoadingBehaviorOptions = false;
            }
        }

        private void StartMinimizedCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingBehaviorOptions) return;
            _startMinimized = StartMinimizedCheck.IsChecked == true;
            SaveBehaviorSetting(StartMinimizedValueName, _startMinimized);
        }

        private void CloseToTrayCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingBehaviorOptions) return;
            _closeToTray = CloseToTrayCheck.IsChecked == true;
            SaveBehaviorSetting(CloseToTrayValueName, _closeToTray);
        }

        private static void SaveBehaviorSetting(string name, bool enabled)
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppSettingsRegistryPath, true)
                ?? throw new InvalidOperationException("Falha ao salvar configuracao.");
            key.SetValue(name, enabled ? 1 : 0, RegistryValueKind.DWord);
        }

        private void LoadUpdateOption()
        {
            _isLoadingUpdateOption = true;
            try
            {
                if (AutoUpdateCheck != null)
                {
                    AutoUpdateCheck.IsChecked = false;
                    AutoUpdateCheck.IsEnabled = false;
                }

                if (CheckUpdateNowButton != null)
                {
                    CheckUpdateNowButton.IsEnabled = false;
                }

                if (UpdateNowButton != null)
                {
                    UpdateNowButton.IsEnabled = false;
                    UpdateNowButton.Visibility = Visibility.Collapsed;
                }

                SetUpdateStatus(Localization.Get("Settings_StatusDisabled"), Brush(0x77, 0x77, 0x88));
            }
            finally
            {
                _isLoadingUpdateOption = false;
            }
        }

        private void AutoUpdateCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingUpdateOption) return;
            SetUpdateStatus(Localization.Get("Settings_StatusDisabled"), Brush(0x77, 0x77, 0x88));
        }

        private void CheckUpdateNowButton_Click(object sender, RoutedEventArgs e)
        {
            SetUpdateStatus(Localization.Get("Settings_StatusDisabled"), Brush(0x77, 0x77, 0x88));
        }

        private void UpdateNowButton_Click(object sender, RoutedEventArgs e)
        {
            SetUpdateStatus(Localization.Get("Settings_StatusDisabled"), Brush(0x77, 0x77, 0x88));
        }

        private void LoadLanguageOption()
        {
            _isLoadingLanguageOption = true;
            try
            {
                if (LanguageCombo != null)
                {
                    LanguageCombo.ItemsSource = Localization.GetLanguageDisplayNames();
                    LanguageCombo.SelectedIndex = Localization.CurrentLanguage == Localization.LangEn ? 1 : 0;
                }
            }
            finally { _isLoadingLanguageOption = false; }
        }

        private void LanguageCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_isLoadingLanguageOption || LanguageCombo?.SelectedIndex < 0) return;
            var codes = Localization.GetLanguageCodes();
            var idx = LanguageCombo.SelectedIndex;
            if (idx < 0 || idx >= codes.Length) return;
            Localization.SetLanguage(codes[idx]);
        }

        private void LoadThemeOption()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(AppSettingsRegistryPath, false);
                var saved = key?.GetValue(ThemeValueName) as string;
                _currentTheme = string.IsNullOrWhiteSpace(saved) ? "dark" : saved.ToLowerInvariant();
            }
            catch
            {
                _currentTheme = "dark";
            }
        }

        private void SaveThemeOption()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(AppSettingsRegistryPath, true);
                key?.SetValue(ThemeValueName, _currentTheme, RegistryValueKind.String);
            }
            catch { }
        }

        private void ThemeDarkButton_Click(object sender, RoutedEventArgs e)
        {
            _currentTheme = "dark";
            SaveThemeOption();
            ApplyTheme();
        }

        private void ThemeLightButton_Click(object sender, RoutedEventArgs e)
        {
            _currentTheme = "light";
            SaveThemeOption();
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            bool dark = _currentTheme != "light";

            var bgMain        = C(dark ? 0x111116 : 0xF2F4FF);
            var bgCard        = C(dark ? 0x161620 : 0xFFFFFF);
            var bgInner       = C(dark ? 0x111116 : 0xEBEEFD);
            var bgIconBorder  = C(dark ? 0x1E1E28 : 0xDDE3F5);
            var bgWarning     = C(dark ? 0x1A1A22 : 0xE8EBF8);
            var borderMain    = C(dark ? 0x1E1E28 : 0xC8CEEA);
            var borderSep     = C(dark ? 0x1E1E28 : 0xDDE3F5);
            var txtPrimary    = C(dark ? 0xCCCCDD : 0x1B2135);
            var txtMuted      = C(dark ? 0x666678 : 0x6B7290);
            var txtLabel      = C(dark ? 0x444458 : 0x6878A0);
            var txtSlider     = C(dark ? 0x3A3A48 : 0x9AA2C0);
            var txtFooter     = C(dark ? 0x3A3A48 : 0x8890AA);
            var txtLink       = C(dark ? 0x555568 : 0x4466BB);

            // logo: OpacityMask — branca no dark, escura no light (equivalente CSS filter)
            LogoRect.Fill = new SolidColorBrush(dark ? Colors.White : C(0x1B2135));

            // recursos dinâmicos (afetam templates/styles)
            Resources["SwitchTrackBg"]      = new SolidColorBrush(dark ? C(0x2A2A36) : C(0xD4D8EE));
            Resources["SwitchTrackBorder"]  = new SolidColorBrush(dark ? C(0x3A3A48) : C(0xBEC5DC));
            Resources["SliderTrackBg"]      = new SolidColorBrush(dark ? C(0x252530) : C(0xD8DCF0));
            Resources["WinBtnFg"]           = new SolidColorBrush(dark ? C(0x666678) : C(0x4A5270));
            Resources["WinBtnHoverBg"]      = new SolidColorBrush(dark ? Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)
                                                                         : Color.FromArgb(0x12, 0x00, 0x00, 0x00));
            Resources["WinBtnHoverFg"]      = new SolidColorBrush(dark ? C(0xCCCCDD) : C(0x1B2135));
            Resources["PopupBg"]            = new SolidColorBrush(dark ? C(0x111116) : C(0xFFFFFF));
            Resources["PopupBorder"]        = new SolidColorBrush(dark ? C(0x2A2A38) : C(0xC8CEEA));
            Resources["ComboItemHighlight"] = new SolidColorBrush(dark ? C(0x252530) : C(0xE8EDFF));
            Resources["ComboToggleHover"]   = new SolidColorBrush(dark ? C(0x222232) : C(0xEEF1FF));
            Resources["ActionBtnBg"]        = new SolidColorBrush(dark ? C(0x1A1A26) : C(0xFFFFFF));
            Resources["ActionBtnBorder"]    = new SolidColorBrush(dark ? C(0x2A2A38) : C(0xC8CEEA));
            Resources["ActionBtnHover"]     = new SolidColorBrush(dark ? C(0x212132) : C(0xE8EDFF));
            Resources["ComboTextFg"]        = new SolidColorBrush(dark ? C(0xCCCCDD) : C(0x1B2135));
            Resources["SegmentInactiveBg"]  = new SolidColorBrush(dark ? C(0x141925) : C(0xF0F2FF));
            Resources["SegmentInactiveBd"]  = new SolidColorBrush(dark ? C(0x2A3145) : C(0xC8CEEA));
            Resources["SegmentInactiveFg"]  = new SolidColorBrush(dark ? C(0x9BA4C0) : C(0x6878A0));
            Resources["SegmentHoverBg"]     = new SolidColorBrush(dark ? C(0x1A2233) : C(0xE4E8FF));

            // janela principal - TitleBar segue o tema (logo é preta, funciona em ambos)
            ShadowBorder.Background  = new SolidColorBrush(bgMain);
            MainBorder.Background    = new SolidColorBrush(bgMain);
            MainBorder.BorderBrush   = new SolidColorBrush(borderMain);
            TitleBar.Background      = new SolidColorBrush(dark ? C(0x0E0E14) : C(0xF2F4FF));

            // barra de status (topo)
            StatusBar.Background     = new SolidColorBrush(bgCard);
            StatusText.Foreground    = new SolidColorBrush(txtMuted);

            // painel de amplificação
            AmplificationCard.Background  = new SolidColorBrush(bgCard);
            AmplificationLabel.Foreground = new SolidColorBrush(txtLabel);
            SliderMin.Foreground          = new SolidColorBrush(txtSlider);
            SliderMax.Foreground          = new SolidColorBrush(txtSlider);
            BoostValueText.Foreground     = new SolidColorBrush(txtPrimary);

            // painel de warning
            WarningBorder.Background = new SolidColorBrush(bgWarning);
            WarningText.Foreground   = new SolidColorBrush(txtMuted);

            // painel APO — APOStatusText.Foreground não é tocado aqui; é gerenciado por UpdateAPOPanel()
            APOPanel.Background      = new SolidColorBrush(bgCard);
            APOIconBorder.Background = new SolidColorBrush(bgIconBorder);
            APOIcon.Foreground       = new SolidColorBrush(txtLabel);
            APOLabelText.Foreground  = new SolidColorBrush(txtLabel);

            // footer
            FooterDevelopedRun.Foreground = new SolidColorBrush(txtFooter);
            LinkedInLink.Foreground       = new SolidColorBrush(txtLink);

            // modal de configurações
            SettingsModalPanel.Background   = new SolidColorBrush(bgCard);
            SettingsModalPanel.BorderBrush  = new SolidColorBrush(borderMain);
            SettingsTitleText.Foreground    = new SolidColorBrush(txtPrimary);
            SettingsContentPanel.Background = new SolidColorBrush(bgInner);

            // separadores
            Sep1.Background = new SolidColorBrush(borderSep);
            Sep2.Background = new SolidColorBrush(borderSep);
            Sep3.Background = new SolidColorBrush(borderSep);
            Sep4.Background = new SolidColorBrush(borderSep);
            Sep5.Background = new SolidColorBrush(borderSep);

            // labels settings
            StartupLabel.Foreground      = new SolidColorBrush(txtPrimary);
            StartupDesc.Foreground       = new SolidColorBrush(txtMuted);
            StartMinimizedLabel.Foreground = new SolidColorBrush(txtPrimary);
            StartMinimizedDesc.Foreground  = new SolidColorBrush(txtMuted);
            CloseToTrayLabel.Foreground  = new SolidColorBrush(txtPrimary);
            CloseToTrayDesc.Foreground   = new SolidColorBrush(txtMuted);
            AutoUpdateLabel.Foreground   = new SolidColorBrush(txtPrimary);
            AutoUpdateDesc.Foreground    = new SolidColorBrush(txtMuted);
            LanguageLabel.Foreground     = new SolidColorBrush(txtPrimary);
            LanguageDesc.Foreground      = new SolidColorBrush(txtMuted);
            ThemeLabel.Foreground        = new SolidColorBrush(txtPrimary);
            ThemeDesc.Foreground         = new SolidColorBrush(txtMuted);
            UpdateStatusText.Foreground  = new SolidColorBrush(txtMuted);

            // ComboBox de idioma
            LanguageCombo.Background  = new SolidColorBrush(dark ? C(0x1A1A26) : C(0xFFFFFF));
            LanguageCombo.BorderBrush = new SolidColorBrush(dark ? C(0x2A2A38) : C(0xC0C8E0));
            LanguageCombo.Foreground  = new SolidColorBrush(txtPrimary);

            // botão Verificar
            CheckUpdateNowButton.Background  = new SolidColorBrush(dark ? C(0x1A1A26) : C(0xFFFFFF));
            CheckUpdateNowButton.BorderBrush = new SolidColorBrush(dark ? C(0x2A2A38) : C(0xC0C8E0));
            CheckUpdateNowButton.Foreground  = new SolidColorBrush(txtPrimary);

            // botões de tema — Tag "active"/"inactive" controla hover no ControlTemplate
            if (ThemeDarkButton != null && ThemeLightButton != null)
            {
                if (dark)
                {
                    ThemeDarkButton.Tag         = "active";
                    ThemeDarkButton.Background  = Brush(0x00, 0xD4, 0xFF);
                    ThemeDarkButton.BorderBrush = Brush(0x00, 0xD4, 0xFF);
                    ThemeDarkButton.Foreground  = Brush(0x03, 0x10, 0x16);

                    ThemeLightButton.Tag         = "inactive";
                    ThemeLightButton.Background  = new SolidColorBrush(C(0x141925));
                    ThemeLightButton.BorderBrush = new SolidColorBrush(C(0x2A3145));
                    ThemeLightButton.Foreground  = new SolidColorBrush(C(0x9BA4C0));
                }
                else
                {
                    ThemeLightButton.Tag         = "active";
                    ThemeLightButton.Background  = Brush(0x00, 0xD4, 0xFF);
                    ThemeLightButton.BorderBrush = Brush(0x00, 0xD4, 0xFF);
                    ThemeLightButton.Foreground  = Brush(0x03, 0x10, 0x16);

                    ThemeDarkButton.Tag         = "inactive";
                    ThemeDarkButton.Background  = new SolidColorBrush(C(0xECF0FF));
                    ThemeDarkButton.BorderBrush = new SolidColorBrush(C(0xC4CCE5));
                    ThemeDarkButton.Foreground  = new SolidColorBrush(C(0x4A5270));
                }
            }

            // restaura a cor dinâmica do status APO (verde/cinza) após o tema ser aplicado
            UpdateAPOPanel();
        }

        private static Color C(int hex) =>
            Color.FromRgb((byte)(hex >> 16 & 0xFF), (byte)(hex >> 8 & 0xFF), (byte)(hex & 0xFF));

        private void SetUpdateStatus(string text, SolidColorBrush color)
        {
            if (UpdateStatusText == null) return;
            UpdateStatusText.Text = text;
            UpdateStatusText.Foreground = color;
        }

        private void LoadSessionState()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(AppSettingsRegistryPath, false);
                int savedBoost = Convert.ToInt32(key?.GetValue(LastBoostPercentValueName, 200) ?? 200);
                savedBoost = Math.Max(100, Math.Min(500, savedBoost));

                _restoreActiveOnLoad = Convert.ToInt32(key?.GetValue(LastIsActiveValueName, 0) ?? 0) == 1;
                BoostSlider.Value = savedBoost;
            }
            catch
            {
                _restoreActiveOnLoad = false;
                BoostSlider.Value = 200;
            }
        }

        private void SaveSessionState()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(AppSettingsRegistryPath, true);
                if (key == null) return;

                key.SetValue(LastBoostPercentValueName, (int)BoostSlider.Value, RegistryValueKind.DWord);
                key.SetValue(LastIsActiveValueName, _isActive ? 1 : 0, RegistryValueKind.DWord);
            }
            catch { }
        }

        private void BoostSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (BoostValueText == null || BoostDBText == null || BoostDescription == null) return;

            int boostValue = (int)e.NewValue;
            UpdateBoostDisplay(boostValue);
            SaveSessionState();

            _trayPopup?.SetBoostValue(boostValue);

            if (_isActive)
            {
                _pendingBoostValue = boostValue;
                _sliderDebounce.Stop();
                _sliderDebounce.Start();
            }
        }

        private void SliderDebounce_Tick(object sender, EventArgs e)
        {
            _sliderDebounce.Stop();
            double level = _pendingBoostValue / 100.0;

            try { _audioBooster.SetBoostLevel(level); } catch { }

            if (_apoController.IsEqualizerAPOInstalled)
            {
                System.Threading.Tasks.Task.Run(() =>
                {
                    try { _apoController.SetBoostLevel(level); } catch { }
                });
            }
        }

        private void UpdateBoostDisplay(int pct)
        {
            BoostValueText.Text = $"{pct}%";

            double level = pct / 100.0;
            double db = 20.0 * Math.Log10(Math.Max(0.01, level));
            BoostDBText.Text = db > 0 ? $"+{db:F1} dB" : $"{db:F1} dB";

            if (pct <= 100)      { BoostDescription.Text = Localization.Get("Boost_VolumeNormal"); BoostDescription.Foreground = Brush(0x55, 0x55, 0x68); }
            else if (pct <= 150) { BoostDescription.Text = $"{level:F1}x - " + Localization.Get("Boost_Leve");    BoostDescription.Foreground = Brush(0x00, 0xD4, 0xFF); }
            else if (pct <= 300) { BoostDescription.Text = $"{level:F1}x " + Localization.Get("Boost_MaisAlto"); BoostDescription.Foreground = Brush(0x00, 0xD4, 0xFF); }
            else if (pct <= 400) { BoostDescription.Text = $"{level:F1}x - " + Localization.Get("Boost_Forte");   BoostDescription.Foreground = Brush(0xFF, 0xAA, 0x33); }
            else                 { BoostDescription.Text = $"{level:F1}x - " + Localization.Get("Boost_Cuidado"); BoostDescription.Foreground = Brush(0xFF, 0x6B, 0x6B); }

            if (db <= 0)       BoostDBText.Foreground = Brush(0x55, 0x55, 0x68);
            else if (db <= 8)  BoostDBText.Foreground = Brush(0x00, 0xD4, 0xFF);
            else if (db <= 12) BoostDBText.Foreground = Brush(0xFF, 0xAA, 0x33);
            else               BoostDBText.Foreground = Brush(0xFF, 0x6B, 0x6B);
        }

        private async void ToggleButton_Click(object sender, RoutedEventArgs e)
        {
            await SetBoostActiveAsync(!_isActive);
            SaveSessionState();
        }

        private async System.Threading.Tasks.Task SetBoostActiveAsync(bool targetActive)
        {
            ToggleButton.IsEnabled = false;

            try
            {
                if (_isActive == targetActive)
                {
                    UpdateUI();
                    return;
                }

                double level = BoostSlider.Value / 100.0;

                if (!targetActive)
                {
                    // Primeiro desativar o APO (restaurar config = 0 dB) para o som nao ficar nas alturas
                    if (_apoController.IsEqualizerAPOInstalled)
                    {
                        await System.Threading.Tasks.Task.Run(() =>
                        {
                            try { _apoController.Stop(); } catch { }
                        }).ConfigureAwait(true);
                    }
                    _audioBooster.Stop();
                }
                else
                {
                    _audioBooster.SetBoostLevel(level);
                    _audioBooster.Start();

                    if (_apoController.IsEqualizerAPOInstalled)
                    {
                        await System.Threading.Tasks.Task.Run(() =>
                        {
                            try
                            {
                                _apoController.SetBoostLevel(level);
                                _apoController.Start();
                            }
                            catch { }
                        });
                    }
                }

                _isActive = targetActive;
                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Localization.Get("Msg_Error") + ":\n" + ex.Message, Localization.Get("App_Title"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ToggleButton.IsEnabled = true;
            }
        }

        private void UpdateUI()
        {
            if (_isActive)
            {
                StatusIndicator.Fill = Brush(0x00, 0xE6, 0x76);
                StatusText.Text = Localization.Get("Status_BoostActive");
                StatusText.Foreground = Brush(0x00, 0xE6, 0x76);
                ToggleButton.Content = Localization.Get("Main_Deactivate");
                ToggleButton.Background = Brush(0xDC, 0x3C, 0x3C);
            }
            else
            {
                StatusIndicator.Fill = Brush(0x3A, 0x3A, 0x48);
                StatusText.Text = Localization.Get("Status_Disabled");
                StatusText.Foreground = Brush(0x66, 0x66, 0x78);
                ToggleButton.Content = Localization.Get("Main_ActivateBoost");
                ToggleButton.Background = Brush(0x00, 0xD4, 0xFF);
            }
        }

        private static SolidColorBrush Brush(byte r, byte g, byte b)
            => new SolidColorBrush(Color.FromRgb(r, g, b));

        private void ForceDisableBoost()
        {
            _sliderDebounce.Stop();

            try
            {
                if (_apoController.IsEqualizerAPOInstalled)
                {
                    _apoController.Stop();
                }
            }
            catch
            {
                _apoController.TryForceDisableBoost();
            }

            try { _audioBooster.Stop(); } catch { }

            _isActive = false;
            UpdateUI();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_allowExit && _closeToTray)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            ForceDisableBoost();

            SaveSessionState();

            _trayPopup?.Close();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }

            _notifyIconAsset?.Dispose();
            _audioBooster.Dispose();
            _apoController.Dispose();

            base.OnClosing(e);
        }
    }
}

