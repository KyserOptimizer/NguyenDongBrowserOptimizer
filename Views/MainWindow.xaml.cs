using System.Windows;
using NguyenDongBrowserOptimizer.Services;
using NguyenDongBrowserOptimizer.ViewModels;

namespace NguyenDongBrowserOptimizer.Views;

public partial class MainWindow : Window
{
    private readonly TrayIconService _trayService;
    private bool _isMini;
    private double _normalWidth = 1260;
    private double _normalHeight = 820;

    public MainWindow()
    {
        InitializeComponent();

        _trayService = new TrayIconService(
            onRestoreWindow: () => Dispatcher.Invoke(RestoreFromTray),
            onTrimRam: () => Dispatcher.Invoke(async () =>
            {
                if (DataContext is MainViewModel vm) await vm.TrimFromTrayAsync();
            }),
            onCleanClosedCaches: () => Dispatcher.Invoke(async () =>
            {
                if (DataContext is MainViewModel vm) await vm.CleanClosedFromTrayAsync();
            }),
            onExitApp: () => Dispatcher.Invoke(Close));

        if (DataContext is MainViewModel vmMain)
        {
            vmMain.TrayNotificationRequested += (title, msg) =>
                Dispatcher.Invoke(() => _trayService.ShowTip(title, msg));
        }

        Closed += (_, _) =>
        {
            _trayService.Dispose();
            if (DataContext is MainViewModel vm) vm.Dispose();
        };
    }

    private void MinimizeToTray_Click(object sender, RoutedEventArgs e)
    {
        _trayService.IsVisible = true;
        Hide();
        _trayService.ShowTip("Đang chạy nền", "Nhấp đúp icon để mở lại giao diện chính.");
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        _trayService.IsVisible = false;
    }

    private void ToggleMiniMode_Click(object sender, RoutedEventArgs e)
    {
        _isMini = !_isMini;
        if (_isMini)
        {
            _normalWidth = Width;
            _normalHeight = Height;
            PanelTable.Visibility = Visibility.Collapsed;
            PanelActions.Visibility = Visibility.Collapsed;
            PanelBottom.Visibility = Visibility.Collapsed;
            Height = 230;
            Width = 860;
            Topmost = true;
            BtnMini.Content = "Mở rộng";
        }
        else
        {
            PanelTable.Visibility = Visibility.Visible;
            PanelActions.Visibility = Visibility.Visible;
            PanelBottom.Visibility = Visibility.Visible;
            Width = _normalWidth;
            Height = _normalHeight;
            Topmost = false;
            BtnMini.Content = "Mini";
        }
    }
}