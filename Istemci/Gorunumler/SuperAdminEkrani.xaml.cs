using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Istemci.GorunumModelleri;

namespace Istemci.Gorunumler;

public partial class SuperAdminEkrani : UserControl
{
    public SuperAdminEkrani()
    {
        InitializeComponent();
    }

    private void SurukleBlok_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is SuruklenebilirBlokModeli blok)
        {
            DragDrop.DoDragDrop(fe, new DataObject(typeof(SuruklenebilirBlokModeli), blok), DragDropEffects.Move);
        }
    }

    private void SurukleBlok_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(SuruklenebilirBlokModeli))
            ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void SurukleBlok_Drop(object sender, DragEventArgs e)
    {
        if (DataContext is not SuperAdminEkraniModeli vm) return;
        if (!e.Data.GetDataPresent(typeof(SuruklenebilirBlokModeli))) return;

        var kaynak = e.Data.GetData(typeof(SuruklenebilirBlokModeli)) as SuruklenebilirBlokModeli;
        var hedef = (sender as FrameworkElement)?.DataContext as SuruklenebilirBlokModeli;
        if (kaynak != null && hedef != null && kaynak != hedef)
        {
            vm.BlokTasi(kaynak, hedef);
        }
    }
}
