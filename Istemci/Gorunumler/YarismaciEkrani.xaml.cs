using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Istemci.GorunumModelleri;
using Istemci.Servisler;
using Ortak;

namespace Istemci.Gorunumler;

public partial class YarismaciEkrani : UserControl
{
    public YarismaciEkrani()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            Focus();
            DuzenSirasiniUygula(TemaVeAyarServisi.Aktif.Ayarlar.YarismaciDuzenSirasi);
            TemaVeAyarServisi.Aktif.AyarlarUygulandi += OnAyarlarUygulandi;
        };
        Unloaded += (_, _) =>
        {
            TemaVeAyarServisi.Aktif.AyarlarUygulandi -= OnAyarlarUygulandi;
        };
    }

    private void OnAyarlarUygulandi(SistemAyarlariDto ayar)
    {
        DuzenSirasiniUygula(ayar.YarismaciDuzenSirasi);
    }

    private void DuzenSirasiniUygula(string? siraMetni)
    {
        var esleme = new Dictionary<string, UIElement>(StringComparer.OrdinalIgnoreCase)
        {
            ["SureBar"] = BlokSureBar,
            ["SoruKarti"] = BlokSoruKarti,
            ["Secenekler"] = BlokSecenekler,
            ["DurumCubugu"] = BlokDurumCubugu
        };

        var parcalar = (siraMetni ?? "SureBar,SoruKarti,Secenekler,DurumCubugu")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var sirali = new List<UIElement>();
        foreach (var p in parcalar)
        {
            if (esleme.TryGetValue(p, out var el) && !sirali.Contains(el))
            {
                sirali.Add(el);
            }
        }
        foreach (var kv in esleme.Values)
        {
            if (!sirali.Contains(kv)) sirali.Add(kv);
        }

        DinamikYarismaciPanel.Children.Clear();
        foreach (var el in sirali)
        {
            DinamikYarismaciPanel.Children.Add(el);
        }
    }

    private void UserControl_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!TemaVeAyarServisi.Aktif.Ayarlar.KlavyeKisayollariAktif) return;
        if (DataContext is not YarismaciEkraniModeli vm) return;

        string? harf = e.Key switch
        {
            Key.A or Key.D1 or Key.NumPad1 => "A",
            Key.B or Key.D2 or Key.NumPad2 => "B",
            Key.C or Key.D3 or Key.NumPad3 => "C",
            Key.D or Key.D4 or Key.NumPad4 => "D",
            Key.E or Key.D5 or Key.NumPad5 => "E",
            _ => null
        };

        if (harf != null && vm.SecenekSecCommand.CanExecute(harf))
        {
            vm.SecenekSecCommand.Execute(harf);
            e.Handled = true;
        }
    }
}
