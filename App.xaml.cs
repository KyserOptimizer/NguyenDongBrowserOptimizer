using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using NguyenDongBrowserOptimizer.Services;

namespace NguyenDongBrowserOptimizer;

public partial class App : Application
{
    private const string MutexName = @"Local\NguyenDongBrowserOptimizer_SingleInstance";
    private const string MainWindowTitle = "NguyenDong Browser Optimizer v4.5";
    private const int SwRestore = 9;

    private Mutex? _instanceMutex;
    private bool _ownsMutex;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += HandleUnhandledException;

        bool isSilent = e.Args.Any(a =>
            a.Equals("-Silent", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--silent", StringComparison.OrdinalIgnoreCase));

        if (isSilent)
        {
            try
            {
                var service = new BrowserOptimizerService();
                foreach (var browser in service.GetSupportedBrowsers())
                {
                    service.CleanCache(browser, closeIfRunning: false);
                }
            }
            catch { }

            Shutdown(0);
            return;
        }

        _instanceMutex = new Mutex(true, MutexName, out _ownsMutex);
        if (!_ownsMutex)
        {
            var existingHandle = FindWindow(null, MainWindowTitle);
            if (existingHandle != IntPtr.Zero)
            {
                ShowWindow(existingHandle, SwRestore);
                SetForegroundWindow(existingHandle);
            }
            Shutdown(0);
            return;
        }

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        var mainWindow = new Views.MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_ownsMutex && _instanceMutex != null)
        {
            try { _instanceMutex.ReleaseMutex(); } catch { }
        }
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }

    private void HandleUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Có lỗi phát sinh:\n{e.Exception.Message}",
            "NguyenDong Browser Optimizer",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }
}