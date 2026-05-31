using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VelocivoSoundBooster
{
    public partial class TrayPopupWindow : Window
    {
        public event Action<int> BoostValueChanged;
        public event Action OpenRequested;
        public event Action ExitRequested;
        private bool _uiReady;
        private bool _isClosing;

        public TrayPopupWindow()
        {
            InitializeComponent();
            _uiReady = true;
            UpdateDisplay((int)BoostSlider.Value);
            Deactivated += (_, _) => SafeClose();
        }

        public void SetBoostValue(int value)
        {
            int clamped = Math.Max(100, Math.Min(500, value));
            BoostSlider.Value = clamped;
            UpdateDisplay(clamped);
        }

        private void BoostSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_uiReady) return;

            int value = (int)e.NewValue;
            UpdateDisplay(value);
            BoostValueChanged?.Invoke(value);
        }

        private void OpenButton_Click(object sender, RoutedEventArgs e)
        {
            OpenRequested?.Invoke();
            SafeClose();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            ExitRequested?.Invoke();
            SafeClose();
        }

        private void UpdateDisplay(int pct)
        {
            if (BoostValueText == null || BoostDBText == null) return;

            BoostValueText.Text = $"{pct}%";
            double level = pct / 100.0;
            double db = 20.0 * Math.Log10(Math.Max(0.01, level));
            BoostDBText.Text = db > 0 ? $"+{db:F1} dB" : $"{db:F1} dB";

            if (db <= 0) BoostDBText.Foreground = Brush(0x55, 0x55, 0x68);
            else if (db <= 8) BoostDBText.Foreground = Brush(0x00, 0xD4, 0xFF);
            else if (db <= 12) BoostDBText.Foreground = Brush(0xFF, 0xAA, 0x33);
            else BoostDBText.Foreground = Brush(0xFF, 0x6B, 0x6B);
        }

        private static SolidColorBrush Brush(byte r, byte g, byte b)
            => new SolidColorBrush(Color.FromRgb(r, g, b));

        private void SafeClose()
        {
            if (_isClosing || !IsLoaded) return;
            _isClosing = true;
            Close();
        }
    }
}
