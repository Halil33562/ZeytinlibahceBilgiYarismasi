using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ortak;

namespace Istemci.Servisler;

public static class JpgRaporServisi
{
    public static void RaporKaydet(string dosyaYolu, SistemAyarlariDto ayar, CanliAnalizDto rapor)
    {
        var soruSayisi = rapor.SoruAnalizleri.Count;
        var genislik = Math.Max(1180, 480 + soruSayisi * 98);
        var fontAilesi = YeniFont(ayar.FontAilesi);
        var anaRenkHex = string.IsNullOrWhiteSpace(ayar.AnaVurguRenk) ? "#2E6F40" : ayar.AnaVurguRenk;
        var koyuRenkHex = string.IsNullOrWhiteSpace(ayar.KurumsalKoyuRenk) ? "#1E293B" : ayar.KurumsalKoyuRenk;

        var kok = new Border
        {
            Width = genislik,
            Background = Brushes.White,
            Padding = new Thickness(32)
        };

        var anaPanel = new StackPanel();
        kok.Child = anaPanel;

        var ustBanner = new Border
        {
            Background = TemaVeAyarServisi.FircaUret(koyuRenkHex),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(24, 18, 24, 18),
            Margin = new Thickness(0, 0, 0, 22)
        };

        var ustGrid = new Grid();
        ustGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ustGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ustGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var logoKutu = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6, 4, 6, 4),
            Margin = new Thickness(0, 0, 18, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        var logoImg = new Image
        {
            Source = TemaVeAyarServisi.Aktif.LogoKaynagi,
            Width = 96,
            Height = 58,
            Stretch = Stretch.Uniform
        };
        RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
        logoKutu.Child = logoImg;
        Grid.SetColumn(logoKutu, 0);
        ustGrid.Children.Add(logoKutu);

        var baslikPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        baslikPanel.Children.Add(new TextBlock
        {
            Text = ayar.KurumAdi.ToUpperInvariant(),
            FontFamily = fontAilesi,
            Foreground = Firca("#A7F3D0"),
            FontSize = 12,
            FontWeight = FontWeights.Bold
        });
        baslikPanel.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(ayar.YarismaBasligi) ? "Bilgi Yarışması Sonuç Raporu" : ayar.YarismaBasligi,
            FontFamily = fontAilesi,
            Foreground = Brushes.White,
            FontSize = 24,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 3, 0, 2)
        });
        baslikPanel.Children.Add(new TextBlock
        {
            Text = "Resmi Takım Analiz ve Tur Bazlı Puan Matrisi",
            FontFamily = fontAilesi,
            Foreground = Firca("#CBD5E1"),
            FontSize = 13
        });
        Grid.SetColumn(baslikPanel, 1);
        ustGrid.Children.Add(baslikPanel);

        var bilgiPanel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        bilgiPanel.Children.Add(new TextBlock
        {
            Text = $"Oda Kodu: {rapor.OdaKodu}",
            FontFamily = fontAilesi,
            Foreground = Brushes.White,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Right
        });
        bilgiPanel.Children.Add(new TextBlock
        {
            Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
            FontFamily = fontAilesi,
            Foreground = Firca("#CBD5E1"),
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 4, 0, 0)
        });
        bilgiPanel.Children.Add(new TextBlock
        {
            Text = $"Takım: {rapor.Matris.Count}  |  Tur: {soruSayisi}",
            FontFamily = fontAilesi,
            Foreground = Firca("#A7F3D0"),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(bilgiPanel, 2);
        ustGrid.Children.Add(bilgiPanel);

        ustBanner.Child = ustGrid;
        anaPanel.Children.Add(ustBanner);

        var podyumGrid = new Grid { Margin = new Thickness(0, 0, 0, 24) };
        podyumGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        podyumGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        podyumGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
        podyumGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        podyumGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var ilkUc = rapor.Siralama.Take(3).ToList();
        var ikinci = ilkUc.Count > 1 ? ilkUc[1] : null;
        var birinci = ilkUc.Count > 0 ? ilkUc[0] : null;
        var ucuncu = ilkUc.Count > 2 ? ilkUc[2] : null;

        var kart2 = PodyumKartiOlustur("2. TAKIM", ikinci, "#F1F5F9", "#64748B", 20, fontAilesi);
        Grid.SetColumn(kart2, 0);
        podyumGrid.Children.Add(kart2);

        var kart1 = PodyumKartiOlustur("1. TAKIM - ŞAMPİYON", birinci, "#FEF3C7", "#D97706", 24, fontAilesi);
        Grid.SetColumn(kart1, 2);
        podyumGrid.Children.Add(kart1);

        var kart3 = PodyumKartiOlustur("3. TAKIM", ucuncu, "#FFEDD5", "#B45309", 20, fontAilesi);
        Grid.SetColumn(kart3, 4);
        podyumGrid.Children.Add(kart3);

        anaPanel.Children.Add(podyumGrid);

        anaPanel.Children.Add(new TextBlock
        {
            Text = "TAKIM VE TUR BAZLI PUAN MATRİSİ",
            FontFamily = fontAilesi,
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = TemaVeAyarServisi.FircaUret(koyuRenkHex),
            Margin = new Thickness(0, 0, 0, 10)
        });

        var tabloCerceve = new Border
        {
            BorderBrush = Firca("#CBD5E1"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true
        };

        var tablo = new Grid();
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
        tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        for (int i = 0; i < soruSayisi; i++)
        {
            tablo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        int satirIndex = 0;
        tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        HucreEkle(tablo, satirIndex, 0, "SIRA", anaRenkHex, "#FFFFFF", true, HorizontalAlignment.Center, fontAilesi);
        HucreEkle(tablo, satirIndex, 1, "TAKIM ADI", anaRenkHex, "#FFFFFF", true, HorizontalAlignment.Left, fontAilesi);
        HucreEkle(tablo, satirIndex, 2, "TOPLAM", anaRenkHex, "#FFFFFF", true, HorizontalAlignment.Center, fontAilesi);
        for (int i = 0; i < soruSayisi; i++)
        {
            var s = rapor.SoruAnalizleri[i];
            HucreEkle(tablo, satirIndex, 3 + i, $"{s.SiraNo}. TUR ({s.TemelPuan}p)", anaRenkHex, "#FFFFFF", true, HorizontalAlignment.Center, fontAilesi);
        }

        foreach (var takim in rapor.Matris)
        {
            satirIndex++;
            tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var arka = satirIndex % 2 == 1 ? "#FFFFFF" : "#F8FAFC";

            HucreEkle(tablo, satirIndex, 0, $"{takim.Sira}.", arka, "#1E293B", true, HorizontalAlignment.Center, fontAilesi);
            HucreEkle(tablo, satirIndex, 1, takim.TakimAdi, arka, "#0F172A", takim.Sira <= 3, HorizontalAlignment.Left, fontAilesi);
            HucreEkle(tablo, satirIndex, 2, $"{takim.ToplamPuan}", arka, anaRenkHex, true, HorizontalAlignment.Center, fontAilesi);

            for (int i = 0; i < soruSayisi; i++)
            {
                var c = i < takim.Turlar.Count ? takim.Turlar[i] : null;
                if (c == null || c.Durum == CanliTurDurumu.Bos)
                {
                    HucreEkle(tablo, satirIndex, 3 + i, $"{ayar.RozetBosMetni} (0)", "#F1F5F9", ayar.RozetBosRenk, true, HorizontalAlignment.Center, fontAilesi);
                }
                else if (c.Durum == CanliTurDurumu.Dogru)
                {
                    var etiket = ayar.TurSonundaSecilenHarfiGoster && !string.IsNullOrEmpty(c.VerilenHarf)
                        ? $"{c.VerilenHarf} · {ayar.RozetDogruMetni} (+{c.Puan})"
                        : $"{ayar.RozetDogruMetni} (+{c.Puan})";
                    HucreEkle(tablo, satirIndex, 3 + i, etiket, "#DCFCE7", ayar.RozetDogruRenk, true, HorizontalAlignment.Center, fontAilesi);
                }
                else if (c.Durum == CanliTurDurumu.Yanlis)
                {
                    var puanEki = c.Puan < 0 ? $" ({c.Puan})" : " (0)";
                    var etiket = ayar.TurSonundaSecilenHarfiGoster && !string.IsNullOrEmpty(c.VerilenHarf)
                        ? $"{c.VerilenHarf} · {ayar.RozetYanlisMetni}{puanEki}"
                        : $"{ayar.RozetYanlisMetni}{puanEki}";
                    HucreEkle(tablo, satirIndex, 3 + i, etiket, "#FEE2E2", ayar.RozetYanlisRenk, true, HorizontalAlignment.Center, fontAilesi);
                }
                else if (c.Durum == CanliTurDurumu.CevapVerdi)
                {
                    HucreEkle(tablo, satirIndex, 3 + i, ayar.RozetCevapVerdiMetni, "#DBEAFE", ayar.RozetCevapVerdiRenk, true, HorizontalAlignment.Center, fontAilesi);
                }
                else
                {
                    HucreEkle(tablo, satirIndex, 3 + i, "-", arka, "#94A3B8", false, HorizontalAlignment.Center, fontAilesi);
                }
            }
        }

        satirIndex++;
        tablo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        HucreEkle(tablo, satirIndex, 0, "", koyuRenkHex, "#FFFFFF", true, HorizontalAlignment.Center, fontAilesi);
        HucreEkle(tablo, satirIndex, 1, "DOĞRU CEVAP ANAHTARI", koyuRenkHex, "#FFFFFF", true, HorizontalAlignment.Left, fontAilesi);
        HucreEkle(tablo, satirIndex, 2, "BAŞARI", koyuRenkHex, "#A7F3D0", true, HorizontalAlignment.Center, fontAilesi);

        for (int i = 0; i < soruSayisi; i++)
        {
            var s = rapor.SoruAnalizleri[i];
            HucreEkle(tablo, satirIndex, 3 + i, $"{s.DogruHarf} (%{s.DogruYuzdesi:0})", koyuRenkHex, "#FDE68A", true, HorizontalAlignment.Center, fontAilesi);
        }

        tabloCerceve.Child = tablo;
        anaPanel.Children.Add(tabloCerceve);

        var altGrid = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        if (ayar.AltImzaGoster)
        {
            altGrid.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(ayar.AltImzaMetni) ? Sabitler.GelistiriciImzasi : ayar.AltImzaMetni,
                FontFamily = fontAilesi,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Firca("#94A3B8"),
                HorizontalAlignment = HorizontalAlignment.Left
            });
        }
        altGrid.Children.Add(new TextBlock
        {
            Text = $"{ayar.KurumAdi} - {ayar.YarismaBasligi}",
            FontFamily = fontAilesi,
            FontSize = 11,
            Foreground = Firca("#64748B"),
            HorizontalAlignment = HorizontalAlignment.Right
        });
        anaPanel.Children.Add(altGrid);

        kok.Measure(new Size(genislik, double.PositiveInfinity));
        kok.Arrange(new Rect(0, 0, genislik, kok.DesiredSize.Height));
        kok.UpdateLayout();

        var olcek = 2.0;
        var pikselGenislik = (int)Math.Ceiling(kok.ActualWidth * olcek);
        var pikselYukseklik = (int)Math.Ceiling(kok.ActualHeight * olcek);

        var rtb = new RenderTargetBitmap(pikselGenislik, pikselYukseklik, 96 * olcek, 96 * olcek, PixelFormats.Pbgra32);
        rtb.Render(kok);

        var encoder = new JpegBitmapEncoder { QualityLevel = 95 };
        encoder.Frames.Add(BitmapFrame.Create(rtb));

        using var fs = new FileStream(dosyaYolu, FileMode.Create, FileAccess.Write);
        encoder.Save(fs);
    }

    private static Border PodyumKartiOlustur(string unvan, TakimDurumDto? takim, string arkaHex, string vurguHex, double isimBoyut, FontFamily font)
    {
        var kart = new Border
        {
            Background = Firca(arkaHex),
            BorderBrush = Firca(vurguHex),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16, 14, 16, 14),
            VerticalAlignment = VerticalAlignment.Bottom
        };

        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = unvan,
            FontFamily = font,
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = Firca(vurguHex),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        sp.Children.Add(new TextBlock
        {
            Text = takim?.TakimAdi ?? "-",
            FontFamily = font,
            FontSize = isimBoyut,
            FontWeight = FontWeights.Bold,
            Foreground = Firca("#0F172A"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 2)
        });
        sp.Children.Add(new TextBlock
        {
            Text = takim != null ? $"{takim.ToplamPuan} Puan  ({takim.DogruSayisi}D / {takim.YanlisSayisi}Y / {takim.BosSayisi}B)" : "0 Puan",
            FontFamily = font,
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = Firca("#1E293B"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0)
        });

        kart.Child = sp;
        return kart;
    }

    private static void HucreEkle(Grid tablo, int satir, int sutun, string metin, string arkaHex, string yaziHex, bool kalin, HorizontalAlignment hizalama, FontFamily font)
    {
        var border = new Border
        {
            Background = TemaVeAyarServisi.FircaUret(arkaHex, "#FFFFFF"),
            BorderBrush = Firca("#E2E8F0"),
            BorderThickness = new Thickness(0, 0, 1, 1),
            Padding = new Thickness(8, 7, 8, 7)
        };

        border.Child = new TextBlock
        {
            Text = metin,
            FontFamily = font,
            Foreground = TemaVeAyarServisi.FircaUret(yaziHex, "#1E293B"),
            FontSize = 12,
            FontWeight = kalin ? FontWeights.Bold : FontWeights.Normal,
            HorizontalAlignment = hizalama,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        Grid.SetRow(border, satir);
        Grid.SetColumn(border, sutun);
        tablo.Children.Add(border);
    }

    private static FontFamily YeniFont(string? ad)
    {
        try
        {
            return new FontFamily(string.IsNullOrWhiteSpace(ad) ? "Segoe UI" : ad);
        }
        catch
        {
            return new FontFamily("Segoe UI");
        }
    }

    private static SolidColorBrush Firca(string hex) => TemaVeAyarServisi.FircaUret(hex);
}
