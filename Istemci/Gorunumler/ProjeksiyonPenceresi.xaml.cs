using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Istemci.GorunumModelleri;
using Istemci.Servisler;
using Ortak;

namespace Istemci.Gorunumler;

public partial class ProjeksiyonPenceresi : Window
{
    private bool _tamEkranMi;

    public ProjeksiyonPenceresi(ProjeksiyonPenceresiModeli vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.MatrisYenilendi += CanliMatrisiCiz;
        Loaded += (_, _) =>
        {
            if (TemaVeAyarServisi.Aktif.Ayarlar.ProjeksiyonOtomatikTamEkran && !_tamEkranMi)
            {
                TamEkranDegistir();
            }
        };
        Closed += (_, _) =>
        {
            vm.MatrisYenilendi -= CanliMatrisiCiz;
            vm.Dispose();
        };
    }

    private void TamEkranButon_Click(object sender, RoutedEventArgs e)
    {
        TamEkranDegistir();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11 || (_tamEkranMi && e.Key == Key.Escape))
        {
            TamEkranDegistir();
            e.Handled = true;
        }
    }

    private void TamEkranDegistir()
    {
        _tamEkranMi = !_tamEkranMi;
        if (_tamEkranMi)
        {
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
            TamEkranButon.Content = "Pencere Modu (ESC)";
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = WindowState.Normal;
            TamEkranButon.Content = "Tam Ekran (F11)";
        }
    }

    private void CanliMatrisiCiz(CanliAnalizDto rapor, SistemAyarlariDto ayar)
    {
        var soruSayisi = rapor.SoruAnalizleri.Count;
        var yaziBoyut = Math.Clamp(ayar.ProjeksiyonTabloYaziBoyutu, 11, 28);
        var anaHex = string.IsNullOrWhiteSpace(ayar.AnaVurguRenk) ? "#2E6F40" : ayar.AnaVurguRenk;
        var koyuHex = string.IsNullOrWhiteSpace(ayar.KurumsalKoyuRenk) ? "#1E293B" : ayar.KurumsalKoyuRenk;

        var tablo = new Grid();
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });

        for (int i = 0; i < soruSayisi; i++)
        {
            tablo.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1, GridUnitType.Star),
                MinWidth = 105
            });
        }

        int satir = 0;
        tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        HucreEkle(tablo, satir, 0, "SIRA", anaHex, "#FFFFFF", true, HorizontalAlignment.Center, yaziBoyut);
        HucreEkle(tablo, satir, 1, "TAKIM ADI", anaHex, "#FFFFFF", true, HorizontalAlignment.Left, yaziBoyut);
        HucreEkle(tablo, satir, 2, "TOPLAM", anaHex, "#FFFFFF", true, HorizontalAlignment.Center, yaziBoyut);
        HucreEkle(tablo, satir, 3, "D / Y / B", anaHex, "#FFFFFF", true, HorizontalAlignment.Center, yaziBoyut);

        for (int i = 0; i < soruSayisi; i++)
        {
            var s = rapor.SoruAnalizleri[i];
            bool aktifTur = rapor.AktifTurNo == s.SiraNo &&
                            (rapor.Durum == YarismaDurumu.SoruAcik || rapor.Durum == YarismaDurumu.SoruKapandi);
            var baslikArka = aktifTur ? koyuHex : anaHex;
            HucreEkle(tablo, satir, 4 + i, $"{s.SiraNo}. TUR ({s.TemelPuan}p)", baslikArka, "#FFFFFF", true, HorizontalAlignment.Center, yaziBoyut);
        }

        var gosterilecekSatirlar = rapor.GerilimModuAktif
            ? rapor.Matris.OrderBy(m => m.TakimAdi).ToList()
            : rapor.Matris;

        if (gosterilecekSatirlar.Count == 0)
        {
            satir++;
            tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var bosBorder = new Border
            {
                Background = Brushes.White,
                Padding = new Thickness(16, 20, 16, 20)
            };
            bosBorder.Child = new TextBlock
            {
                Text = "Henüz yarışmaya katılan takım yok. Takımlar oda kodu ile katıldığında bu tablo canlı güncellenir.",
                Foreground = TemaVeAyarServisi.FircaUret("#64748B"),
                FontSize = yaziBoyut,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetRow(bosBorder, satir);
            Grid.SetColumnSpan(bosBorder, Math.Max(4, 4 + soruSayisi));
            tablo.Children.Add(bosBorder);
        }
        else
        {
            foreach (var takim in gosterilecekSatirlar)
            {
                satir++;
                tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var arka = satir % 2 == 1 ? "#FFFFFF" : "#F8FAFC";

                var siraMetin = rapor.GerilimModuAktif ? "?" : $"{takim.Sira}.";
                var puanMetin = rapor.GerilimModuAktif ? "???" : $"{takim.ToplamPuan}";
                var dybMetin = rapor.GerilimModuAktif
                    ? "? / ? / ?"
                    : $"{takim.DogruSayisi}D · {takim.YanlisSayisi}Y · {takim.BosSayisi}B";

                HucreEkle(tablo, satir, 0, siraMetin, arka, "#1E293B", true, HorizontalAlignment.Center, yaziBoyut);
                HucreEkle(tablo, satir, 1, takim.TakimAdi, arka, "#0F172A", !rapor.GerilimModuAktif && takim.Sira <= 3, HorizontalAlignment.Left, yaziBoyut);
                HucreEkle(tablo, satir, 2, puanMetin, arka, anaHex, true, HorizontalAlignment.Center, yaziBoyut);
                HucreEkle(tablo, satir, 3, dybMetin, arka, "#475569", false, HorizontalAlignment.Center, Math.Max(11, yaziBoyut - 1));

                for (int i = 0; i < soruSayisi; i++)
                {
                    var h = i < takim.Turlar.Count ? takim.Turlar[i] : null;
                    if (h == null)
                    {
                        HucreEkle(tablo, satir, 4 + i, "-", arka, "#94A3B8", false, HorizontalAlignment.Center, yaziBoyut);
                        continue;
                    }

                    switch (h.Durum)
                    {
                        case CanliTurDurumu.CevapVerdi:
                            HucreEkle(tablo, satir, 4 + i, ayar.RozetCevapVerdiMetni, "#DBEAFE", ayar.RozetCevapVerdiRenk, true, HorizontalAlignment.Center, yaziBoyut);
                            break;

                        case CanliTurDurumu.Dogru:
                        {
                            var metin = ayar.TurSonundaSecilenHarfiGoster && !string.IsNullOrEmpty(h.VerilenHarf)
                                ? $"{h.VerilenHarf} · {ayar.RozetDogruMetni} (+{h.Puan})"
                                : $"{ayar.RozetDogruMetni} (+{h.Puan})";
                            if (rapor.GerilimModuAktif && i >= soruSayisi - 2)
                            {
                                HucreEkle(tablo, satir, 4 + i, "Gizli", "#FEF3C7", "#B45309", true, HorizontalAlignment.Center, yaziBoyut);
                            }
                            else
                            {
                                HucreEkle(tablo, satir, 4 + i, metin, "#DCFCE7", ayar.RozetDogruRenk, true, HorizontalAlignment.Center, yaziBoyut);
                            }
                            break;
                        }

                        case CanliTurDurumu.Yanlis:
                        {
                            var puanEki = h.Puan < 0 ? $" ({h.Puan})" : " (0)";
                            var metin = ayar.TurSonundaSecilenHarfiGoster && !string.IsNullOrEmpty(h.VerilenHarf)
                                ? $"{h.VerilenHarf} · {ayar.RozetYanlisMetni}{puanEki}"
                                : $"{ayar.RozetYanlisMetni}{puanEki}";
                            if (rapor.GerilimModuAktif && i >= soruSayisi - 2)
                            {
                                HucreEkle(tablo, satir, 4 + i, "Gizli", "#FEF3C7", "#B45309", true, HorizontalAlignment.Center, yaziBoyut);
                            }
                            else
                            {
                                HucreEkle(tablo, satir, 4 + i, metin, "#FEE2E2", ayar.RozetYanlisRenk, true, HorizontalAlignment.Center, yaziBoyut);
                            }
                            break;
                        }

                        case CanliTurDurumu.Bos:
                            HucreEkle(tablo, satir, 4 + i, $"{ayar.RozetBosMetni} (0)", "#F1F5F9", ayar.RozetBosRenk, true, HorizontalAlignment.Center, yaziBoyut);
                            break;

                        default:
                        {
                            bool buTurAcik = rapor.Durum == YarismaDurumu.SoruAcik && rapor.AktifTurNo == h.TurNo;
                            var bekMetin = buTurAcik ? $"{ayar.RozetBekleniyorMetni}..." : "-";
                            HucreEkle(tablo, satir, 4 + i, bekMetin, arka, "#94A3B8", false, HorizontalAlignment.Center, yaziBoyut);
                            break;
                        }
                    }
                }
            }
        }

        // Alt Özet Satırı: Doğru Cevap Anahtarı ve Tur Başarı Yüzdesi
        if (soruSayisi > 0)
        {
            satir++;
            tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            HucreEkle(tablo, satir, 0, "", koyuHex, "#FFFFFF", true, HorizontalAlignment.Center, yaziBoyut);
            HucreEkle(tablo, satir, 1, "DOĞRU CEVAP ANAHTARI", koyuHex, "#FFFFFF", true, HorizontalAlignment.Left, yaziBoyut);
            HucreEkle(tablo, satir, 2, "BAŞARI", koyuHex, "#A7F3D0", true, HorizontalAlignment.Center, yaziBoyut);
            HucreEkle(tablo, satir, 3, "", koyuHex, "#FFFFFF", false, HorizontalAlignment.Center, yaziBoyut);

            for (int i = 0; i < soruSayisi; i++)
            {
                var s = rapor.SoruAnalizleri[i];
                var hucreMetin = s.DogruHarf == "?"
                    ? "?"
                    : $"{s.DogruHarf} (%{s.DogruYuzdesi:0})";
                HucreEkle(tablo, satir, 4 + i, hucreMetin, koyuHex, "#FDE68A", true, HorizontalAlignment.Center, yaziBoyut);
            }
        }

        MatrisKapsayici.Child = tablo;
    }

    private static void HucreEkle(Grid tablo, int satir, int sutun, string metin, string arkaHex, string yaziHex, bool kalin, HorizontalAlignment hizalama, double fontBoyut)
    {
        var border = new Border
        {
            Background = TemaVeAyarServisi.FircaUret(arkaHex, "#FFFFFF"),
            BorderBrush = TemaVeAyarServisi.FircaUret("#E2E8F0"),
            BorderThickness = new Thickness(0, 0, 1, 1),
            Padding = new Thickness(9, 8, 9, 8)
        };

        border.Child = new TextBlock
        {
            Text = metin,
            Foreground = TemaVeAyarServisi.FircaUret(yaziHex, "#1E293B"),
            FontSize = fontBoyut,
            FontWeight = kalin ? FontWeights.Bold : FontWeights.Normal,
            HorizontalAlignment = hizalama,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        Grid.SetRow(border, satir);
        Grid.SetColumn(border, sutun);
        tablo.Children.Add(border);
    }
}
