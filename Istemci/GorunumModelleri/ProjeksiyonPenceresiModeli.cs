using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Istemci.Servisler;
using Ortak;

namespace Istemci.GorunumModelleri;

public class CanliTakimRozetModeli
{
    public string TakimAdi { get; init; } = string.Empty;
    public string DurumMetni { get; init; } = string.Empty;
    public SolidColorBrush RozetArkaFirca { get; init; } = Brushes.Gray;
    public SolidColorBrush KartKenarFirca { get; init; } = Brushes.LightGray;
    public SolidColorBrush KartArkaFirca { get; init; } = Brushes.White;
    public bool Cevrimici { get; init; }
}

public class ProjeksiyonSecenekModeli
{
    public string Harf { get; init; } = string.Empty;
    public string Metin { get; init; } = string.Empty;
    public bool DogruMu { get; init; }
    public SolidColorBrush KartArkaFirca => DogruMu
        ? TemaVeAyarServisi.FircaUret("#DCFCE7")
        : TemaVeAyarServisi.FircaUret("#FFFFFF");
    public SolidColorBrush KartKenarFirca => DogruMu
        ? TemaVeAyarServisi.FircaUret("#16A34A")
        : TemaVeAyarServisi.FircaUret("#CBD5E1");
    public SolidColorBrush HarfKutuFirca => DogruMu
        ? TemaVeAyarServisi.FircaUret("#16A34A")
        : TemaVeAyarServisi.FircaUret("#1E293B");
}

public partial class ProjeksiyonPenceresiModeli : ObservableObject, IDisposable
{
    private readonly YarismaBaglantiServisi _baglanti;
    private readonly DispatcherTimer _sayac;
    private bool _temizlendi;
    private int _toplamSure;
    private YarismaDurumu _oncekiDurum = YarismaDurumu.Beklemede;

    public TemaVeAyarServisi Tema => TemaVeAyarServisi.Aktif;

    [ObservableProperty] private int _aktifSekmeIndex;
    [ObservableProperty] private string _analizButonMetni = "Analiz Gör";

    [ObservableProperty] private string _odaKodu = "-";
    [ObservableProperty] private string _turDurumBasligi = "BEKLEME LOBİSİ";
    [ObservableProperty] private string _sahneUstMesaj = "KATILAN TAKIMLAR — YARIŞMA BAŞLAMAK ÜZERE";
    [ObservableProperty] private string _aktifSoruBaslik = string.Empty;
    [ObservableProperty] private string _aktifSoruMetni = string.Empty;
    [ObservableProperty] private string _aktifSoruGorselUrl = string.Empty;
    [ObservableProperty] private bool _aktifGorselVar;

    [ObservableProperty] private bool _turAcikTakimSahnesiGorunur = true;
    [ObservableProperty] private bool _turSonuSoruCevapSahnesiGorunur;

    [ObservableProperty] private string _canliDuyuruMetni = string.Empty;
    [ObservableProperty] private bool _canliDuyuruVar;

    [ObservableProperty] private int _kalanSure;
    [ObservableProperty] private double _sureYuzdesi = 100;
    [ObservableProperty] private string _cevapSayacMetni = "0 / 0 takım işaretledi";
    [ObservableProperty] private bool _cevapSayacGorunur = true;

    [ObservableProperty] private string _aciklananDogruMetni = string.Empty;

    [ObservableProperty] private string _birinciTakimAdi = "-";
    [ObservableProperty] private string _birinciTakimDetay = "0 Puan";
    [ObservableProperty] private string _ikinciTakimAdi = "-";
    [ObservableProperty] private string _ikinciTakimDetay = "0 Puan";
    [ObservableProperty] private string _ucuncuTakimAdi = "-";
    [ObservableProperty] private string _ucuncuTakimDetay = "0 Puan";

    [ObservableProperty] private bool _gerilimModuAktif;

    public ObservableCollection<CanliTakimRozetModeli> CanliTakimRozetleri { get; } = new();
    public ObservableCollection<ProjeksiyonSecenekModeli> TurSonuSecenekleri { get; } = new();

    public event Action<CanliAnalizDto, SistemAyarlariDto>? MatrisYenilendi;

    private CanliAnalizDto? _sonAnaliz;

    public ProjeksiyonPenceresiModeli(YarismaBaglantiServisi baglanti)
    {
        _baglanti = baglanti;

        _sayac = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _sayac.Tick += (_, _) =>
        {
            if (_sonAnaliz?.Durum == YarismaDurumu.SoruAcik && KalanSure > 0)
            {
                KalanSure--;
                SureYuzdesi = _toplamSure > 0 ? Math.Max(0, KalanSure * 100.0 / _toplamSure) : 0;
            }
        };

        _baglanti.CanliAnalizGuncellendi += OnCanliAnalizGuncellendi;
        _baglanti.CanliDuyuruGuncellendi += OnCanliDuyuruGuncellendi;
        Tema.AyarlarUygulandi += OnAyarlarUygulandi;

        _ = IlkVeriyiYukleAsync();
    }

    partial void OnAktifSekmeIndexChanged(int value)
    {
        AnalizButonMetni = value == 1 ? "← Canlı Tur Ekranı" : "Analiz Gör";
    }

    [RelayCommand]
    private void AnalizGorunumuDegistir()
    {
        AktifSekmeIndex = AktifSekmeIndex == 0 ? 1 : 0;
    }

    private async Task IlkVeriyiYukleAsync()
    {
        try
        {
            var analiz = await _baglanti.CanliAnalizGetirHubAsync() ?? await _baglanti.AnalizGetirAsync();
            if (analiz != null)
            {
                App.Current.Dispatcher.Invoke(() => AnaliziUygula(analiz));
            }
        }
        catch
        {
        }
    }

    private void OnCanliAnalizGuncellendi(CanliAnalizDto analiz) =>
        App.Current.Dispatcher.Invoke(() => AnaliziUygula(analiz));

    private void OnCanliDuyuruGuncellendi(string? duyuru) =>
        App.Current.Dispatcher.Invoke(() =>
        {
            CanliDuyuruMetni = duyuru ?? string.Empty;
            CanliDuyuruVar = !string.IsNullOrWhiteSpace(duyuru);
        });

    private void OnAyarlarUygulandi(SistemAyarlariDto ayar)
    {
        if (!ayar.SesEfektleriAktif)
        {
            SesEfektServisi.GerilimMelodisiDurdur();
        }
        if (_sonAnaliz != null)
        {
            App.Current.Dispatcher.Invoke(() => AnaliziUygula(_sonAnaliz));
        }
    }

    public void AnaliziUygula(CanliAnalizDto a)
    {
        _sonAnaliz = a;
        var ayar = Tema.Ayarlar;

        // Ses yönetimi: Tur başladığında gerilim melodisi, tur bittiğinde bitiş zili
        if (a.Durum == YarismaDurumu.SoruAcik && _oncekiDurum != YarismaDurumu.SoruAcik)
        {
            AktifSekmeIndex = 0;
            SesEfektServisi.GerilimMelodisiBaslat(ayar.SesEfektleriAktif);
        }
        else if (a.Durum != YarismaDurumu.SoruAcik && _oncekiDurum == YarismaDurumu.SoruAcik)
        {
            SesEfektServisi.GerilimMelodisiDurdur();
        }

        if (a.Durum == YarismaDurumu.Tamamlandi && _oncekiDurum != YarismaDurumu.Tamamlandi)
        {
            AktifSekmeIndex = 1;
        }
        _oncekiDurum = a.Durum;

        CanliDuyuruMetni = a.CanliDuyuru ?? string.Empty;
        CanliDuyuruVar = !string.IsNullOrWhiteSpace(a.CanliDuyuru);

        OdaKodu = string.IsNullOrWhiteSpace(a.OdaKodu) ? "-" : a.OdaKodu;
        GerilimModuAktif = a.GerilimModuAktif;
        CevapSayacGorunur = ayar.ProjeksiyondaCevapSayaciGoster;
        CevapSayacMetni = $"{a.CevaplayanTakimSayisi} / {a.ToplamTakimSayisi} takım işaretledi";

        _toplamSure = Math.Max(1, a.ToplamSureSaniye);
        KalanSure = a.KalanSureSaniye;
        SureYuzdesi = a.ToplamSureSaniye > 0 ? Math.Clamp(KalanSure * 100.0 / _toplamSure, 0, 100) : 0;

        if (a.Durum == YarismaDurumu.SoruAcik) _sayac.Start();
        else _sayac.Stop();

        TurDurumBasligi = a.Durum switch
        {
            YarismaDurumu.Beklemede => "BEKLEME LOBİSİ",
            YarismaDurumu.SoruAcik => $"{a.AktifTurNo}. TUR / {a.ToplamTurSayisi} · CANLI",
            YarismaDurumu.SoruKapandi => $"{a.AktifTurNo}. TUR SONUCU",
            YarismaDurumu.Tamamlandi => "YARIŞMA TAMAMLANDI",
            _ => "CANLI EKRAN"
        };

        // Kopya olmasın diye Soru açıkken yalnızca Sayaç + Takım Kartları görünür;
        // Süre bittiğinde Soru + A-B-C-D-E Şıkları + Doğru Cevap + Takım Sonuçları görünür!
        TurAcikTakimSahnesiGorunur = a.Durum == YarismaDurumu.Beklemede || a.Durum == YarismaDurumu.SoruAcik;
        TurSonuSoruCevapSahnesiGorunur = a.Durum == YarismaDurumu.SoruKapandi || a.Durum == YarismaDurumu.Tamamlandi;

        SahneUstMesaj = a.Durum == YarismaDurumu.Beklemede
            ? $"KATILAN TAKIMLAR ({a.ToplamTakimSayisi}) — YARIŞMA BAŞLAMAK ÜZERE"
            : $"{a.AktifTurNo}. TUR DEVAM EDİYOR — TAKIM HAREKETLERİ";

        AktifSoruBaslik = $"{a.AktifTurNo}. TUR SORUSU ({a.AktifSoruTemelPuan} PUAN) — CEVAP ANAHTARI";
        AktifSoruMetni = a.AktifSoruMetni;
        var tamGorsel = _baglanti.TamGorselUrl(a.AktifSoruGorselUrl);
        AktifSoruGorselUrl = tamGorsel;
        AktifGorselVar = !string.IsNullOrEmpty(tamGorsel);

        TurSonuSecenekleri.Clear();
        if (a.AktifSoruSecenekleri != null)
        {
            foreach (var sec in a.AktifSoruSecenekleri)
            {
                bool dogru = !string.IsNullOrEmpty(a.AciklananDogruHarf) &&
                             string.Equals(sec.Harf, a.AciklananDogruHarf, StringComparison.OrdinalIgnoreCase);
                TurSonuSecenekleri.Add(new ProjeksiyonSecenekModeli
                {
                    Harf = sec.Harf,
                    Metin = sec.Metin,
                    DogruMu = dogru
                });
            }
        }

        AciklananDogruMetni = !string.IsNullOrEmpty(a.AciklananDogruHarf)
            ? $"DOĞRU ŞIK:  {a.AciklananDogruHarf}"
            : string.Empty;

        var s = a.Siralama;
        BirinciTakimAdi = s.Count > 0 ? s[0].TakimAdi : "-";
        BirinciTakimDetay = s.Count > 0 ? $"{s[0].ToplamPuan} Puan ({s[0].DogruSayisi}D / {s[0].YanlisSayisi}Y)" : "0 Puan";

        IkinciTakimAdi = s.Count > 1 ? s[1].TakimAdi : "-";
        IkinciTakimDetay = s.Count > 1 ? $"{s[1].ToplamPuan} Puan ({s[1].DogruSayisi}D / {s[1].YanlisSayisi}Y)" : "0 Puan";

        UcuncuTakimAdi = s.Count > 2 ? s[2].TakimAdi : "-";
        UcuncuTakimDetay = s.Count > 2 ? $"{s[2].ToplamPuan} Puan ({s[2].DogruSayisi}D / {s[2].YanlisSayisi}Y)" : "0 Puan";

        CanliTakimRozetleri.Clear();
        var rozetKaynak = a.GerilimModuAktif || a.Durum == YarismaDurumu.SoruAcik || a.Durum == YarismaDurumu.Beklemede
            ? a.Siralama.OrderBy(t => t.TakimAdi).ToList()
            : a.Siralama;

        foreach (var t in rozetKaynak)
        {
            var (etiket, rozetHex, arkaHex) = t.AktifTurDurumu switch
            {
                CanliTurDurumu.CevapVerdi => (
                    $"✓ {ayar.RozetCevapVerdiMetni}",
                    ayar.RozetCevapVerdiRenk,
                    "#DBEAFE"),
                CanliTurDurumu.Dogru => (
                    a.GerilimModuAktif
                        ? "Gizli"
                        : (t.SonTurPuani > 0 ? $"✓ {ayar.RozetDogruMetni} (+{t.SonTurPuani})" : $"✓ {ayar.RozetDogruMetni}"),
                    a.GerilimModuAktif ? "#D97706" : ayar.RozetDogruRenk,
                    a.GerilimModuAktif ? "#FEF3C7" : "#DCFCE7"),
                CanliTurDurumu.Yanlis => (
                    a.GerilimModuAktif
                        ? "Gizli"
                        : (t.SonTurPuani < 0 ? $"✗ {ayar.RozetYanlisMetni} ({t.SonTurPuani})" : $"✗ {ayar.RozetYanlisMetni}"),
                    a.GerilimModuAktif ? "#D97706" : ayar.RozetYanlisRenk,
                    a.GerilimModuAktif ? "#FEF3C7" : "#FEE2E2"),
                CanliTurDurumu.Bos => (
                    ayar.RozetBosMetni,
                    ayar.RozetBosRenk,
                    "#F1F5F9"),
                _ => (
                    a.Durum == YarismaDurumu.Beklemede ? "Hazır" : ayar.RozetBekleniyorMetni,
                    "#64748B",
                    "#FFFFFF")
            };

            CanliTakimRozetleri.Add(new CanliTakimRozetModeli
            {
                TakimAdi = t.TakimAdi,
                DurumMetni = etiket,
                RozetArkaFirca = TemaVeAyarServisi.FircaUret(rozetHex, "#64748B"),
                KartKenarFirca = TemaVeAyarServisi.FircaUret(rozetHex, "#CBD5E1"),
                KartArkaFirca = TemaVeAyarServisi.FircaUret(arkaHex, "#FFFFFF"),
                Cevrimici = t.Cevrimici
            });
        }

        MatrisYenilendi?.Invoke(a, ayar);
    }

    public void Dispose()
    {
        if (_temizlendi) return;
        _temizlendi = true;
        _sayac.Stop();
        SesEfektServisi.GerilimMelodisiDurdur();
        _baglanti.CanliAnalizGuncellendi -= OnCanliAnalizGuncellendi;
        _baglanti.CanliDuyuruGuncellendi -= OnCanliDuyuruGuncellendi;
        Tema.AyarlarUygulandi -= OnAyarlarUygulandi;
    }
}
