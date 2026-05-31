using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace VelocivoSoundBooster
{
    public partial class App : Application
    {
        private const string SingleInstanceMutexName = @"Local\SHUZ_AUDIO_SINGLE_INSTANCE";
        private const string ActivateEventName = @"Local\SHUZ_AUDIO_ACTIVATE";
        private Mutex _singleInstanceMutex;
        private EventWaitHandle _activateEvent;
        private RegisteredWaitHandle _activateEventRegistration;

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        private const int SW_RESTORE = 9;
        private const int SW_SHOW = 5;

        protected override void OnStartup(StartupEventArgs e)
        {
            using var current = Process.GetCurrentProcess();
            bool hasSameProcess = Process.GetProcessesByName(current.ProcessName)
                .Any(p => p.Id != current.Id);

            if (hasSameProcess)
            {
                SignalExistingInstanceActivation();
                BringExistingInstanceToFront();
                Shutdown();
                return;
            }

            bool isNewInstance;
            _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out isNewInstance);

            if (!isNewInstance)
            {
                SignalExistingInstanceActivation();
                BringExistingInstanceToFront();
                Shutdown();
                return;
            }

            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
            _activateEventRegistration = ThreadPool.RegisterWaitForSingleObject(
                _activateEvent,
                (_, __) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (MainWindow is MainWindow mainWindow)
                        {
                            mainWindow.RestoreFromExternalRequest();
                        }
                    }));
                },
                null,
                Timeout.Infinite,
                false);

            base.OnStartup(e);

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _activateEventRegistration?.Unregister(null);
            _activateEvent?.Dispose();
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }

        private static void SignalExistingInstanceActivation()
        {
            try
            {
                if (EventWaitHandle.TryOpenExisting(ActivateEventName, out var activateEvent))
                {
                    using (activateEvent)
                    {
                        activateEvent.Set();
                    }
                }
            }
            catch { }
        }

        private static void BringExistingInstanceToFront()
        {
            try
            {
                using var current = Process.GetCurrentProcess();
                foreach (var process in Process.GetProcessesByName(current.ProcessName))
                {
                    if (process.Id == current.Id) continue;

                    IntPtr handle = process.MainWindowHandle;
                    if (handle == IntPtr.Zero || !IsWindow(handle))
                    {
                        handle = FindAnyWindowForProcess(process.Id);
                    }

                    if (handle == IntPtr.Zero || !IsWindow(handle)) continue;

                    ShowWindowAsync(handle, SW_RESTORE);
                    ShowWindowAsync(handle, SW_SHOW);
                    SetForegroundWindow(handle);
                    break;
                }
            }
            catch { }
        }

        private static IntPtr FindAnyWindowForProcess(int processId)
        {
            IntPtr found = IntPtr.Zero;

            EnumWindows((hWnd, _) =>
            {
                GetWindowThreadProcessId(hWnd, out uint ownerPid);
                if (ownerPid == (uint)processId)
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }
    }
}
