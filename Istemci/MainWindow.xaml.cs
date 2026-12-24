using System.ComponentModel;
using System.Windows;
using Istemci.GorunumModelleri;

namespace Istemci;

public partial class MainWindow : Window
{
    private readonly AnaPencereModeli _vm;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new AnaPencereModeli();
        DataContext = _vm;

        _vm.KilitModuDegisti += kilitli =>
        {
            if (kilitli)
            {
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                WindowState = WindowState.Maximized;
                Topmost = true;
            }
            else
            {
                Topmost = false;
                WindowStyle = WindowStyle.SingleBorderWindow;
                ResizeMode = ResizeMode.CanResize;
                WindowState = WindowState.Normal;
            }
        };
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (_vm.KilitModunda)
        {
            e.Cancel = true;
        }
    }

    private void Window_Closed(object sender, EventArgs e)
    {
        _vm.KapanisTemizligi();
        _ = Sunucu.SunucuBaslatici.DurdurAsync();
    }
}
