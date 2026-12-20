using System;
using System.IO;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace NguyenDongBrowserOptimizer.Services;

public class TrayIconService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ContextMenuStrip _menu;
    private Drawing.Icon? _ownedIcon;

    public TrayIconService(
        Action onRestoreWindow,
        Action onTrimRam,
        Action onCleanClosedCaches,
        Action onExitApp)
    {
        _menu = new WinForms.ContextMenuStrip();
        _menu.Items.Add(new WinForms.ToolStripMenuItem("Mở giao diện chính", null, (_, _) => onRestoreWindow()));
        _menu.Items.Add(new WinForms.ToolStripMenuItem("Xả RAM ngay (Giữ tab)", null, (_, _) => onTrimRam()));
        _menu.Items.Add(new WinForms.ToolStripMenuItem("Dọn Cache trình duyệt đang đóng", null, (_, _) => onCleanClosedCaches()));
        _menu.Items.Add(new WinForms.ToolStripSeparator());
        _menu.Items.Add(new WinForms.ToolStripMenuItem("Thoát hoàn toàn", null, (_, _) => onExitApp()));

        Drawing.Icon icon = Drawing.SystemIcons.Application;
        try
        {
            string? exePath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
            {
                _ownedIcon = Drawing.Icon.ExtractAssociatedIcon(exePath);
                if (_ownedIcon != null) icon = _ownedIcon;
            }
        }
        catch { }

        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = icon,
            Text = "NguyenDong Browser Optimizer v4.5",
            ContextMenuStrip = _menu,
            Visible = false
        };
        _notifyIcon.DoubleClick += (_, _) => onRestoreWindow();
    }

    public bool IsVisible
    {
        get => _notifyIcon.Visible;
        set => _notifyIcon.Visible = value;
    }

    public void ShowTip(string title, string text)
    {
        if (!_notifyIcon.Visible) return;
        try { _notifyIcon.ShowBalloonTip(2500, title, text, WinForms.ToolTipIcon.Info); } catch { }
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _ownedIcon?.Dispose();
    }
}