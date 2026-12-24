using System.Collections.ObjectModel;
using System.IO;
using System.Media;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Istemci.Gorunumler;
using Istemci.Servisler;
using Microsoft.Win32;
using Ortak;

namespace Istemci.GorunumModelleri;

public class YoneticiTakimSatiriModeli
{
    public string TakimKodu { get; init; } = string.Empty;
    public string TakimAdi { get; init; } = string.Empty;
    public int ToplamPuan { get; init; }
    public bool Cevrimici { get; init; }
    public SolidColorBrush CevrimiciFirca => Cevrimici
        ? TemaVeAyarServisi.FircaUret("#16A34A")
        : TemaVeAyarServisi.FircaUret("#94A3B8");
    public string TurDurumMetni { get; init; } = "Bekleniyor";
    public SolidColorBrush TurDurumFirca { get; init; } = Brushes.Gray;
}

public partial class YoneticiEkraniModeli : ObservableObject, IDisposable
{
    private readonly YarismaBaglantiServisi _baglanti;
    private readonly DispatcherTimer _canliSayac;
    private ProjeksiyonPenceresi? _projeksiyonPenceresi;
    private bool _temizlendi;

    public TemaVeAyarServisi Tema => TemaVeAyarServisi.Aktif;

    [ObservableProperty] private int _aktifSekmeIndex;
    [ObservableProperty] private string _odaKodu = "-";
    [ObservableProperty] private YarismaDurumu _durum = YarismaDurumu.Beklemede;
    [ObservableProperty] private string _canliBilgi = "1) Oda kodunu takımlarla paylaşın.  2) Sağ üstten Projeksiyon Ekranını açın.  3) Soruyu Başlat'a tıklayın.";
    [ObservableProperty] private int _cevaplayanSayisi;
    [ObservableProperty] private int _toplamKatilimci;
    [ObservableProperty] private int _kalanSure;
    [ObservableProperty] private string _aktifSoruOzeti = "Henüz soru başlatılmadı.";

    // 1. Sekme: Soru Ekle/Düzenle
    [ObservableProperty] private int? _duzenlenenSoruId;
    [ObservableProperty] private string _formSoruMetni = string.Empty;
    [ObservableProperty] private string _formSecenekA = string.Empty;
    [ObservableProperty] private string _formSecenekB = string.Empty;
    [ObservableProperty] private string _formSecenekC = string.Empty;
    [ObservableProperty] private string _formSecenekD = string.Empty;
    [ObservableProperty] private string _formSecenekE = string.Empty;
    [ObservableProperty] private string _formDogruHarf = "A";
    [ObservableProperty] private int _formSure = 20;
    [ObservableProperty] private int _formPuan = 100;
    [ObservableProperty] private string? _formGorselYolu;
    [ObservableProperty] private string _soruDurumNotu = string.Empty;

    // 3. Sekme: Sonuçlar
    [ObservableProperty] private string _birinciText = "-";
    [ObservableProperty] private string _ikinciText = "-";
    [ObservableProperty] private string _ucuncuText = "-";

    // 4. Sekme: Öğretmen Görünüm, Tema ve Punto (pt) Ayarları
    [ObservableProperty] private string _ayarBaslik = "Gerçek Zamanlı Bilgi Yarışması";
    [ObservableProperty] private string _ayarFontAilesi = "Segoe UI";
    [ObservableProperty] private string _ayarAnaRenk = "#2E6F40";
    [ObservableProperty] private string _ayarKoyuRenk = "#1E293B";
    [ObservableProperty] private double _ayarSoruPunto = 20;
    [ObservableProperty] private double _ayarSecenekPunto = 16;
    [ObservableProperty] private double _ayarProjeksiyonSoruPunto = 28;
    [ObservableProperty] private double _ayarProjeksiyonTakimPunto = 22;
    [ObservableProperty] private double _ayarProjeksiyonTabloPunto = 15;
    [ObservableProperty] private int _ayarVarsayilanSure = 20;
    [ObservableProperty] private int _ayarVarsayilanPuan = 100;
    [ObservableProperty] private bool _ayarHizBonusu = true;
    [ObservableProperty] private bool _ayarCevapDegistirme;
    [ObservableProperty] private bool _ayarSesAktif = true;
    [ObservableProperty] private string _ayarDurumNotu = string.Empty;

    public ObservableCollection<YoneticiSoruDto> Sorular { get; } = new();
    public ObservableCollection<YoneticiTakimSatiriModeli> Katilimcilar { get; } = new();
    public ObservableCollection<BagliCihazDto> BagliCihazlar { get; } = new();
    public ObservableCollection<SecenekDagilimiDto> SonDagilim { get; } = new();
    public ObservableCollection<TakimDurumDto> Siralama { get; } = new();
    public ObservableCollection<SoruAnalizDto> SoruAnalizleri { get; } = new();
    public ObservableCollection<string> FontListesi { get; } = new();

    public string[] HarfSecenekleri { get; } = { "A", "B", "C", "D", "E" };

    public YoneticiEkraniModeli(
        YarismaBaglantiServisi baglanti,
        SenkronDurumDto baslangic)
    {
        _baglanti = baglanti;
        FontlariHazirla();
        AyarlariModeldenOku(Tema.Ayarlar);

        _canliSayac = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _canliSayac.Tick += (_, _) =>
        {
            if (Durum == YarismaDurumu.SoruAcik && KalanSure > 0)
            {
                KalanSure--;
            }
        };

        _baglanti.DurumGuncellendi += OnDurumGuncellendi;
        _baglanti.KatilimciListesiGuncellendi += OnKatilimciListesiGuncellendi;
        _baglanti.BagliCihazlarGuncellendi += OnBagliCihazlarGuncellendi;
        _baglanti.CanliAnalizGuncellendi += OnCanliAnalizGuncellendi;
        _baglanti.CevapSayisiGuncellendi += OnCevapSayisiGuncellendi;
        _baglanti.SoruSonuclandi += OnSoruSonuclandi;
        _baglanti.AyarlarGuncellendi += OnAyarlarGuncellendi;
        _baglanti.YarismaBitti += OnYarismaBitti;

        SenkronUygula(baslangic);
        _ = SorulariYenileAsync();
        _ = AnalizYenileAsync();
        _ = CihazlariYenileAsync();
    }

    private void FontlariHazirla()
    {
        var populer = new[] { "Segoe UI", "Calibri", "Arial", "Verdana", "Tahoma", "Trebuchet MS", "Georgia" };
        var sistem = Fonts.SystemFontFamilies.Select(f => f.Source).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        foreach (var p in populer)
        {
            if (sistem.Contains(p, StringComparer.OrdinalIgnoreCase)) FontListesi.Add(p);
        }
        foreach (var s in sistem)
        {
            if (!FontListesi.Contains(s, StringComparer.OrdinalIgnoreCase)) FontListesi.Add(s);
        }
        if (FontListesi.Count == 0) FontListesi.Add("Segoe UI");
    }

    private void AyarlariModeldenOku(SistemAyarlariDto a)
    {
        AyarBaslik = a.YarismaBasligi;
        AyarFontAilesi = FontListesi.FirstOrDefault(f => string.Equals(f, a.FontAilesi, StringComparison.OrdinalIgnoreCase)) ?? "Segoe UI";
        AyarAnaRenk = a.AnaVurguRenk;
        AyarKoyuRenk = a.KurumsalKoyuRenk;
        AyarSoruPunto = a.SoruYaziBoyutu;
        AyarSecenekPunto = a.SecenekYaziBoyutu;
        AyarProjeksiyonSoruPunto = a.ProjeksiyonSoruYaziBoyutu;
        AyarProjeksiyonTakimPunto = a.ProjeksiyonTakimKartBoyutu;
        AyarProjeksiyonTabloPunto = a.ProjeksiyonTabloYaziBoyutu;
        AyarVarsayilanSure = a.VarsayilanSure;
        AyarVarsayilanPuan = a.VarsayilanPuan;
        AyarHizBonusu = a.HizBonusuAktif;
        AyarCevapDegistirme = a.CevapDegistirmeyeIzinVer;
        AyarSesAktif = a.SesEfektleriAktif;

        if (DuzenlenenSoruId == null)
        {
            FormSure = a.VarsayilanSure;
            FormPuan = a.VarsayilanPuan;
        }
    }

    private void OnAyarlarGuncellendi(SistemAyarlariDto a) =>
        App.Current.Dispatcher.Invoke(() => AyarlariModeldenOku(a));

    private void OnDurumGuncellendi(SenkronDurumDto d) =>
        App.Current.Dispatcher.Invoke(() => SenkronUygula(d));

    private void OnKatilimciListesiGuncellendi(List<TakimDurumDto> l) =>
        App.Current.Dispatcher.Invoke(() => KatilimcilariYenile(l));

    private void OnCanliAnalizGuncellendi(CanliAnalizDto a) =>
        App.Current.Dispatcher.Invoke(() =>
        {
            CevaplayanSayisi = a.CevaplayanTakimSayisi;
            ToplamKatilimci = a.ToplamTakimSayisi;
            KatilimcilariYenile(a.Siralama);
        });

    private void OnCevapSayisiGuncellendi(int c, int t) =>
        App.Current.Dispatcher.Invoke(() =>
        {
            CevaplayanSayisi = c;
            ToplamKatilimci = t;
        });

    private void OnBagliCihazlarGuncellendi(List<BagliCihazDto> liste) =>
        App.Current.Dispatcher.Invoke(() =>
        {
            BagliCihazlar.Clear();
            foreach (var c in liste) BagliCihazlar.Add(c);
        });

    private async Task CihazlariYenileAsync()
    {
        try
        {
            var liste = await _baglanti.BagliCihazlariAlAsync();
            OnBagliCihazlarGuncellendi(liste);
        }
        catch
        {
        }
    }

    [RelayCommand]
    private async Task BaglantiYoklamasiYapAsync()
    {
        try
        {
            await _baglanti.UzaktanKomutGonderAsync("TUMU", new UzaktanKomutDto(UzaktanKomutTipleri.PingYoklama));
            await CihazlariYenileAsync();
            CanliBilgi = "Ağdaki bilgisayarlara bağlantı yoklaması gönderildi.";
        }
        catch (Exception ex)
        {
            Tema.HataKaydet("Yönetici", ex.Message);
        }
    }

    private void OnSoruSonuclandi(SoruSonucDto r) =>
        App.Current.Dispatcher.Invoke(() =>
        {
            SesEfektServisi.BitisZiliCal(Tema.Ayarlar.SesEfektleriAktif);
            SonDagilim.Clear();
            foreach (var d in r.Dagilim) SonDagilim.Add(d);
            KatilimcilariYenile(r.Siralama);
            _ = AnalizYenileAsync();
        });

    private void OnYarismaBitti(List<TakimDurumDto> l) =>
        App.Current.Dispatcher.Invoke(async () =>
        {
            SesEfektServisi.BitisZiliCal(Tema.Ayarlar.SesEfektleriAktif);
            KatilimcilariYenile(l);
            await AnalizYenileAsync();
        });

    private void SenkronUygula(SenkronDurumDto d)
    {
        OdaKodu = string.IsNullOrWhiteSpace(d.OdaKodu) ? "-" : d.OdaKodu;
        Durum = d.Durum;
        CevaplayanSayisi = d.CevaplayanSayisi;
        ToplamKatilimci = d.ToplamKatilimci;
        KalanSure = d.KalanSureSaniye;

        AktifSoruOzeti = d.AktifSoru != null
            ? $"Soru {d.AktifSoru.SiraNo} / {d.ToplamSoruSayisi}: {d.AktifSoru.Metin}"
            : "Henüz soru başlatılmadı.";

        if (d.Durum == YarismaDurumu.SoruAcik) _canliSayac.Start();
        else _canliSayac.Stop();

        KatilimcilariYenile(d.Katilimcilar);

        if (d.SonDagilim.Count > 0)
        {
            SonDagilim.Clear();
            foreach (var x in d.SonDagilim) SonDagilim.Add(x);
        }
    }

    private void KatilimcilariYenile(List<TakimDurumDto> liste)
    {
        var ayar = Tema.Ayarlar;
        Katilimcilar.Clear();
        foreach (var k in liste)
        {
            var (etiket, renk) = k.AktifTurDurumu switch
            {
                CanliTurDurumu.CevapVerdi => (ayar.RozetCevapVerdiMetni, ayar.RozetCevapVerdiRenk),
                CanliTurDurumu.Dogru => (ayar.RozetDogruMetni, ayar.RozetDogruRenk),
                CanliTurDurumu.Yanlis => (ayar.RozetYanlisMetni, ayar.RozetYanlisRenk),
                CanliTurDurumu.Bos => (ayar.RozetBosMetni, ayar.RozetBosRenk),
                _ => (Durum == YarismaDurumu.Beklemede ? "Hazır" : ayar.RozetBekleniyorMetni, "#64748B")
            };

            Katilimcilar.Add(new YoneticiTakimSatiriModeli
            {
                TakimKodu = k.TakimKodu,
                TakimAdi = k.TakimAdi,
                ToplamPuan = k.ToplamPuan,
                Cevrimici = k.Cevrimici,
                TurDurumMetni = etiket,
                TurDurumFirca = TemaVeAyarServisi.FircaUret(renk, "#64748B")
            });
        }
        ToplamKatilimci = liste.Count;
    }

    [RelayCommand]
    public void ProjeksiyonAc()
    {
        if (_projeksiyonPenceresi != null && _projeksiyonPenceresi.IsLoaded)
        {
            if (_projeksiyonPenceresi.WindowState == System.Windows.WindowState.Minimized)
            {
                _projeksiyonPenceresi.WindowState = System.Windows.WindowState.Normal;
            }
            _projeksiyonPenceresi.Activate();
            return;
        }

        var vm = new ProjeksiyonPenceresiModeli(_baglanti);
        _projeksiyonPenceresi = new ProjeksiyonPenceresi(vm);
        _projeksiyonPenceresi.Closed += (_, _) => _projeksiyonPenceresi = null;
        _projeksiyonPenceresi.Show();
    }

    [RelayCommand]
    private async Task SorulariYenileAsync()
    {
        try
        {
            var list = await _baglanti.SorulariGetirAsync();
            Sorular.Clear();
            foreach (var s in list) Sorular.Add(s);
        }
        catch (Exception ex)
        {
            SoruDurumNotu = $"Sorular alınamadı: {ex.Message}";
        }
    }

    [RelayCommand]
    private void SoruDuzenle(YoneticiSoruDto s)
    {
        DuzenlenenSoruId = s.Id;
        FormSoruMetni = s.Metin;
        FormGorselYolu = s.GorselYolu;
        FormSure = s.SureSaniye;
        FormPuan = s.TemelPuan;
        FormDogruHarf = s.DogruHarf;
        FormSecenekA = s.Secenekler.FirstOrDefault(o => o.Harf == "A")?.Metin ?? "";
        FormSecenekB = s.Secenekler.FirstOrDefault(o => o.Harf == "B")?.Metin ?? "";
        FormSecenekC = s.Secenekler.FirstOrDefault(o => o.Harf == "C")?.Metin ?? "";
        FormSecenekD = s.Secenekler.FirstOrDefault(o => o.Harf == "D")?.Metin ?? "";
        FormSecenekE = s.Secenekler.FirstOrDefault(o => o.Harf == "E")?.Metin ?? "";
        SoruDurumNotu = $"Soru #{s.SiraNo} düzenleniyor.";
    }

    [RelayCommand]
    private void FormTemizle()
    {
        DuzenlenenSoruId = null;
        FormSoruMetni = string.Empty;
        FormSecenekA = string.Empty;
        FormSecenekB = string.Empty;
        FormSecenekC = string.Empty;
        FormSecenekD = string.Empty;
        FormSecenekE = string.Empty;
        FormDogruHarf = "A";
        FormSure = Tema.Ayarlar.VarsayilanSure;
        FormPuan = Tema.Ayarlar.VarsayilanPuan;
        FormGorselYolu = null;
        SoruDurumNotu = string.Empty;
    }

    [RelayCommand]
    private void GorselTemizle()
    {
        FormGorselYolu = null;
        SoruDurumNotu = "Görsel kaldırıldı.";
    }

    [RelayCommand]
    private async Task GorselSecYukleAsync()
    {
        var dlg = new OpenFileDialog { Filter = "Resim Dosyaları|*.png;*.jpg;*.jpeg" };
        if (dlg.ShowDialog() != true) return;

        try
        {
            FormGorselYolu = await _baglanti.GorselYukleAsync(dlg.FileName);
            SoruDurumNotu = "Görsel yüklendi.";
        }
        catch (Exception ex)
        {
            SoruDurumNotu = $"Görsel yüklenemedi: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SoruKaydetAsync()
    {
        if (string.IsNullOrWhiteSpace(FormSoruMetni) ||
            string.IsNullOrWhiteSpace(FormSecenekA) ||
            string.IsNullOrWhiteSpace(FormSecenekB) ||
            string.IsNullOrWhiteSpace(FormSecenekC) ||
            string.IsNullOrWhiteSpace(FormSecenekD) ||
            string.IsNullOrWhiteSpace(FormSecenekE))
        {
            SoruDurumNotu = "Lütfen soru metnini ve 5 şıkkın tamamını doldurun.";
            return;
        }

        try
        {
            var istek = new SoruKaydetIstegi(
                DuzenlenenSoruId,
                FormSoruMetni,
                FormGorselYolu,
                FormSure,
                FormPuan,
                FormDogruHarf,
                new()
                {
                    new SecenekDto(0, "A", FormSecenekA),
                    new SecenekDto(0, "B", FormSecenekB),
                    new SecenekDto(0, "C", FormSecenekC),
                    new SecenekDto(0, "D", FormSecenekD),
                    new SecenekDto(0, "E", FormSecenekE),
                });
            await _baglanti.SoruKaydetAsync(istek);
            FormTemizle();
            SoruDurumNotu = "Soru başarıyla kaydedildi.";
            await SorulariYenileAsync();
        }
        catch (Exception ex)
        {
            SoruDurumNotu = $"Kayıt hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SoruSilAsync(YoneticiSoruDto s)
    {
        try
        {
            await _baglanti.SoruSilAsync(s.Id);
            await SorulariYenileAsync();
            SoruDurumNotu = "Soru silindi.";
        }
        catch (Exception ex)
        {
            SoruDurumNotu = $"Silme hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task OrnekExcelIndirAsync()
    {
        var dlg = new SaveFileDialog { Filter = "Excel Dosyası|*.xlsx", FileName = "ornek_soru_sablonu.xlsx" };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var bytes = await _baglanti.OrnekExcelIndirAsync();
            await File.WriteAllBytesAsync(dlg.FileName, bytes);
            SoruDurumNotu = "Örnek Excel şablonu kaydedildi.";
        }
        catch (Exception ex)
        {
            SoruDurumNotu = $"İndirme hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExcelTopluYukleAsync()
    {
        var dlg = new OpenFileDialog { Filter = "Excel Dosyası|*.xlsx" };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var adet = await _baglanti.ExcelIceAktarAsync(dlg.FileName);
            await SorulariYenileAsync();
            SoruDurumNotu = $"Excel'den {adet} soru başarıyla yüklendi.";
        }
        catch (Exception ex)
        {
            SoruDurumNotu = $"Excel yükleme hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task YarismaOlusturAsync()
    {
        var kod = await _baglanti.YarismaOlusturAsync();
        OdaKodu = kod;
        SonDagilim.Clear();
        CanliBilgi = $"Yeni oda açıldı: {kod}. Takımlar bu kod ile katılabilir.";
        await AnalizYenileAsync();
    }

    [RelayCommand]
    private async Task SoruyuBaslatAsync()
    {
        var res = await _baglanti.SoruyuBaslatAsync();
        if (res.Basarili)
        {
            SesEfektServisi.BaslangicZiliCal(Tema.Ayarlar.SesEfektleriAktif);
            CanliBilgi = "Soru başlatıldı, takımların cevapları bekleniyor...";
        }
        else
        {
            CanliBilgi = res.Mesaj;
        }
    }

    [RelayCommand]
    private async Task SoruyuBitirAsync()
    {
        await _baglanti.SoruyuBitirAsync();
        CanliBilgi = "Süre bitirildi; soru ve doğru cevap Projeksiyon ekranında gösteriliyor.";
    }

    [RelayCommand]
    private async Task SonrakiSoruAsync()
    {
        SesEfektServisi.BaslangicZiliCal(Tema.Ayarlar.SesEfektleriAktif);
        await _baglanti.SonrakiSoruAsync();
    }

    [RelayCommand]
    private async Task YarismayiBitirAsync()
    {
        await _baglanti.YarismayiBitirAsync();
        await AnalizYenileAsync();
        AktifSekmeIndex = 2;
    }

    [RelayCommand]
    private async Task KatilimciAtAsync(YoneticiTakimSatiriModeli k)
    {
        await _baglanti.TakimAtAsync(k.TakimKodu);
    }

    [RelayCommand]
    private async Task AnalizYenileAsync()
    {
        try
        {
            var rapor = await _baglanti.AnalizGetirAsync();
            if (rapor == null) return;

            Siralama.Clear();
            foreach (var k in rapor.Siralama) Siralama.Add(k);

            SoruAnalizleri.Clear();
            foreach (var s in rapor.SoruAnalizleri) SoruAnalizleri.Add(s);

            BirinciText = rapor.Siralama.Count > 0 ? $"{rapor.Siralama[0].TakimAdi} ({rapor.Siralama[0].ToplamPuan} P)" : "-";
            IkinciText = rapor.Siralama.Count > 1 ? $"{rapor.Siralama[1].TakimAdi} ({rapor.Siralama[1].ToplamPuan} P)" : "-";
            UcuncuText = rapor.Siralama.Count > 2 ? $"{rapor.Siralama[2].TakimAdi} ({rapor.Siralama[2].ToplamPuan} P)" : "-";
        }
        catch
        {
        }
    }

    [RelayCommand]
    private async Task ExcelRaporIndirAsync()
    {
        var dlg = new SaveFileDialog { Filter = "Excel Dosyası|*.xlsx", FileName = $"yarisma_sonucu_{OdaKodu}.xlsx" };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var bytes = await _baglanti.ExcelRaporIndirAsync();
            await File.WriteAllBytesAsync(dlg.FileName, bytes);
            CanliBilgi = "Excel sonuç raporu kaydedildi.";
        }
        catch (Exception ex)
        {
            CanliBilgi = $"Rapor hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task JpgRaporIndirAsync()
    {
        var dlg = new SaveFileDialog { Filter = "JPG Görseli|*.jpg", FileName = $"sonuc_tablosu_{OdaKodu}.jpg" };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var rapor = await _baglanti.AnalizGetirAsync();
            if (rapor == null) return;
            JpgRaporServisi.RaporKaydet(dlg.FileName, Tema.Ayarlar, rapor);
            CanliBilgi = "JPG sonuç tablosu kaydedildi.";
        }
        catch (Exception ex)
        {
            CanliBilgi = $"JPG rapor hatası: {ex.Message}";
        }
    }

    // --- 4. SEKME: ÖĞRETMEN GÖRÜNÜM VE PUNTO AYARLARI ---

    [RelayCommand]
    private void TemaSec(string temaKodu)
    {
        switch (temaKodu)
        {
            case "yesil": AyarAnaRenk = "#2E6F40"; AyarKoyuRenk = "#1E293B"; break;
            case "mavi": AyarAnaRenk = "#2563EB"; AyarKoyuRenk = "#0F172A"; break;
            case "bordo": AyarAnaRenk = "#991B1B"; AyarKoyuRenk = "#1F2937"; break;
            case "mor": AyarAnaRenk = "#6D28D9"; AyarKoyuRenk = "#1E1B4B"; break;
            case "kehribar": AyarAnaRenk = "#D97706"; AyarKoyuRenk = "#1C1917"; break;
        }
        AyarDurumNotu = "Tema rengi seçildi; kalıcı olması için 'Ayarları Uygula' butonuna tıklayın.";
    }

    [RelayCommand]
    private async Task OgretmenAyarlariniKaydetAsync()
    {
        try
        {
            var mevcut = await _baglanti.AyarlariGetirAsync() ?? Tema.Ayarlar;
            mevcut.YarismaBasligi = string.IsNullOrWhiteSpace(AyarBaslik) ? "Gerçek Zamanlı Bilgi Yarışması" : AyarBaslik.Trim();
            mevcut.FontAilesi = AyarFontAilesi;
            mevcut.AnaVurguRenk = AyarAnaRenk;
            mevcut.KurumsalKoyuRenk = AyarKoyuRenk;
            mevcut.SoruYaziBoyutu = Math.Round(AyarSoruPunto, 0);
            mevcut.SecenekYaziBoyutu = Math.Round(AyarSecenekPunto, 0);
            mevcut.ProjeksiyonSoruYaziBoyutu = Math.Round(AyarProjeksiyonSoruPunto, 0);
            mevcut.ProjeksiyonTakimKartBoyutu = Math.Round(AyarProjeksiyonTakimPunto, 0);
            mevcut.ProjeksiyonTabloYaziBoyutu = Math.Round(AyarProjeksiyonTabloPunto, 0);
            mevcut.VarsayilanSure = Math.Clamp(AyarVarsayilanSure, 5, 300);
            mevcut.VarsayilanPuan = Math.Clamp(AyarVarsayilanPuan, 10, 10000);
            mevcut.HizBonusuAktif = AyarHizBonusu;
            mevcut.CevapDegistirmeyeIzinVer = AyarCevapDegistirme;
            mevcut.SesEfektleriAktif = AyarSesAktif;

            await _baglanti.AyarlariKaydetAsync(mevcut);
            AyarDurumNotu = "Görünüm, tema ve yazı boyutları (pt) açık olan tüm bilgisayarlara ve projeksiyona uygulandı!";
        }
        catch (Exception ex)
        {
            AyarDurumNotu = $"Ayarlar kaydedilemedi: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task VarsayilanBoyutlaraDonAsync()
    {
        AyarFontAilesi = "Segoe UI";
        AyarAnaRenk = "#2E6F40";
        AyarKoyuRenk = "#1E293B";
        AyarSoruPunto = 20;
        AyarSecenekPunto = 16;
        AyarProjeksiyonSoruPunto = 28;
        AyarProjeksiyonTakimPunto = 22;
        AyarProjeksiyonTabloPunto = 15;
        await OgretmenAyarlariniKaydetAsync();
    }

    public void ProjeksiyonuKapat()
    {
        if (_projeksiyonPenceresi != null)
        {
            try { _projeksiyonPenceresi.Close(); } catch { }
            _projeksiyonPenceresi = null;
        }
    }

    public void Dispose()
    {
        if (_temizlendi) return;
        _temizlendi = true;
        _canliSayac.Stop();
        _baglanti.DurumGuncellendi -= OnDurumGuncellendi;
        _baglanti.KatilimciListesiGuncellendi -= OnKatilimciListesiGuncellendi;
        _baglanti.BagliCihazlarGuncellendi -= OnBagliCihazlarGuncellendi;
        _baglanti.CanliAnalizGuncellendi -= OnCanliAnalizGuncellendi;
        _baglanti.CevapSayisiGuncellendi -= OnCevapSayisiGuncellendi;
        _baglanti.SoruSonuclandi -= OnSoruSonuclandi;
        _baglanti.AyarlarGuncellendi -= OnAyarlarGuncellendi;
        _baglanti.YarismaBitti -= OnYarismaBitti;
        SesEfektServisi.GerilimMelodisiDurdur();
        ProjeksiyonuKapat();
    }
}
