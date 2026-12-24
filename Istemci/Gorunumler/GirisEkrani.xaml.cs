using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Istemci.GorunumModelleri;

namespace Istemci.Gorunumler;

public partial class GirisEkrani : UserControl
{
    public GirisEkrani()
    {
        InitializeComponent();
    }

    private void SifreKutusu_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is GirisEkraniModeli vm && sender is PasswordBox pb)
        {
            vm.YoneticiSifresi = pb.Password;
        }
    }

    private void SifreKutusu_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is GirisEkraniModeli vm && vm.YoneticiGirisCommand.CanExecute(null))
        {
            vm.YoneticiGirisCommand.Execute(null);
        }
    }
}
