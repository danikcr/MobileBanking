using System.ComponentModel;
using System.Windows;
using MobileBanking.WPF.ViewModels;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MobileBanking.WPF;

public partial class MainWindow : Window
{
    private Forms.NotifyIcon? _notifyIcon;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        InitializeTrayIcon();
    }

    private void InitializeTrayIcon()
    {
        var contextMenu = new Forms.ContextMenuStrip();
        contextMenu.Items.Add("Відкрити програму", null, (_, _) => RestoreFromTray());
        contextMenu.Items.Add("Вихід", null, (_, _) => ExitApplication());

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = Drawing.SystemIcons.Shield,
            Text = "PolyBank — Мобільний банкінг",
            Visible = true,
            ContextMenuStrip = contextMenu
        };
        _notifyIcon.DoubleClick += (_, _) => RestoreFromTray();
    }

    private void MinimizeToTray_Click(object sender, RoutedEventArgs e)
    {
        HideToTray();
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            HideToTray();
        }
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
        _notifyIcon?.ShowBalloonTip(1500, "PolyBank", "Застосунок згорнуто в системний трей.", Forms.ToolTipIcon.Info);
    }

    private void RestoreFromTray()
    {
        Show();
        ShowInTaskbar = true;
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        Close();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        DisposeTrayIcon();
    }

    private void DisposeTrayIcon()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }
    }
}
