using System.Windows;
using System.Windows.Threading;

namespace Istemci;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += App_DispatcherUnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Istemci.Servisler.TemaVeAyarServisi.Aktif.HataKaydet("Sistem", e.Exception.Message);
        MessageBox.Show(e.Exception.ToString(), "Beklenmeyen Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}

