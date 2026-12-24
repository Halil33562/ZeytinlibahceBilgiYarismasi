using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Istemci.Servisler;
using Microsoft.Win32;
using Ortak;

namespace Istemci.GorunumModelleri;

public partial class SuruklenebilirBlokModeli : ObservableObject
{
    public string Kod { get; init; } = string.Empty;
    public string Baslik { get; init; } = string.Empty;
    public string Aciklama { get; init; } = string.Empty;
    public string OrnekIcerik { get; init; } = string.Empty;
}

public partial class SuperAdminEkraniModeli : ObservableObject, IDisposable
{
    private readonly YarismaBaglantiServisi _baglanti;
    private readonly Action _yoneticiPanelineGec;
    private readonly List<SistemLogDto> _tumLoglar = new();
    private bool _temizlendi;

    public TemaVeAyarServisi Tema => TemaVeAyarServisi.Aktif;

    public ObservableCollection<BagliCihazDto> BagliCihazlar { get; } = new();
    public ObservableCollection<SuruklenebilirBlokModeli> DuzenBloklari { get; } = new();
    public ObservableCollection<SistemLogDto> FiltreliLoglar { get; } = new();
    public ObservableCollection<string> FontListesi { get; } = new();

    [ObservableProperty] private BagliCihazDto? _seciliCihaz;
    [ObservableProperty] private string _aktifOdaKodu = "-";
    [ObservableProperty] private int _bagliCihazSayisi;
    [ObservableProperty] private string _durumNotu = "Ağdaki tüm açık bilgisayarları buradan anlık izleyebilir, odaya sokabilir ve tüm ekranları canlı değiştirebilirsiniz.";

    // 1. Sekme: Uzaktan Bilgisayar Kontrolü ("Forma Sokma")
    [ObservableProperty] private string _topluTakimOnEki = "Takım";
    [ObservableProperty] private string _tekilTakimAdi = string.Empty;
    [ObservableProperty] private string _anlikMesajMetni = string.Empty;

    // 2. Sekme: Sürüklenebilir Düzen ve Tam Özelleştirme
    [ObservableProperty] private string _kurumAdi = "ZEYTİNLİBAHÇE TİCARET MTAL";
    [ObservableProperty] private string _yarismaBasligi = "Gerçek Zamanlı Bilgi Yarışması";
    [ObservableProperty] private string _pencereBasligi = "ZeytinliBahçe Ticaret MTAL - Bilgi Yarışması";
    [ObservableProperty] private string? _ozelLogoUrl;
    [ObservableProperty] private string _altImzaMetni = Sabitler.GelistiriciImzasi;
    [ObservableProperty] private bool _altImzaGoster = true;

    [ObservableProperty] private string _fontAilesi = "Segoe UI";
    [ObservableProperty] private string _anaVurguRenk = "#2E6F40";
    [ObservableProperty] private string _kurumsalKoyuRenk = "#1E293B";
    [ObservableProperty] private double _soruYaziBoyutu = 20;
    [ObservableProperty] private double _secenekYaziBoyutu = 16;
    [ObservableProperty] private double _projeksiyonSoruYaziBoyutu = 28;
    [ObservableProperty] private double _projeksiyonTakimKartBoyutu = 22;
    [ObservableProperty] private double _projeksiyonTabloYaziBoyutu = 15;
    [ObservableProperty] private double _elemanlarArasiBosluk = 12;
    [ObservableProperty] private double _icerikMaksGenislik = 880;
    [ObservableProperty] private double _kartKoseYaricapi = 10;

    [ObservableProperty] private string _rozetBekleniyorMetni = "Cevap Bekleniyor";
    [ObservableProperty] private string _rozetCevapVerdiMetni = "İşaretlendi";
    [ObservableProperty] private string _rozetDogruMetni = "Doğru";
    [ObservableProperty] private string _rozetYanlisMetni = "Yanlış";
    [ObservableProperty] private string _rozetBosMetni = "Boş";

    [ObservableProperty] private bool _takimGirisiAcik = true;
    [ObservableProperty] private bool _cevapDegistirmeyeIzinVer;
    [ObservableProperty] private bool _klavyeKisayollariAktif = true;
    [ObservableProperty] private bool _herkesCevaplayincaOtomatikBitir;
    [ObservableProperty] private bool _otomatikSonrakiSoruyaGec;
    [ObservableProperty] private int _otomatikGecisBeklemeSaniye = 6;
    [ObservableProperty] private bool _hizBonusuAktif = true;
    [ObservableProperty] private bool _seriBonusuAktif;
    [ObservableProperty] private bool _yanlisCezaAktif;
    [ObservableProperty] private bool _sonIkiSorudaGerilimModu;
    [ObservableProperty] private string _yoneticiSifresi = Sabitler.VarsayilanYoneticiSifresi;
    [ObservableProperty] private string _superAdminKimligi = Sabitler.VarsayilanSuperAdminKimligi;

    // 3. Sekme: Sistem Logları
    [ObservableProperty] private string _logAramaMetni = string.Empty;

    public SuperAdminEkraniModeli(YarismaBaglantiServisi baglanti, Action yoneticiPanelineGec)
    {
        _baglanti = baglanti;
        _yoneticiPanelineGec = yoneticiPanelineGec;

        FontlariHazirla();
        AyarlariModeleYukle(Tema.Ayarlar);

        _baglanti.BagliCihazlarGuncellendi += OnBagliCihazlarGuncellendi;
        _baglanti.YeniLogEklendi += OnYeniLogEklendi;
        _baglanti.DurumGuncellendi += OnDurumGuncellendi;

        _ = BaslangicVerileriniCekAsync();
    }

    partial void OnSeciliCihazChanged(BagliCihazDto? value)
    {
        if (value != null)
        {
            TekilTakimAdi = string.IsNullOrWhiteSpace(value.TakimAdi) ? value.BilgisayarAdi : value.TakimAdi;
        }
    }

    partial void OnLogAramaMetniChanged(string value) => LoglariFiltrele();

    private void FontlariHazirla()
    {
        var populer = new[] { "Segoe UI", "Calibri", "Arial", "Verdana", "Tahoma", "Trebuchet MS", "Georgia", "Consolas" };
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

    private void BloklariSirala(string? siraMetni)
    {
        var tumBloklar = new Dictionary<string, SuruklenebilirBlokModeli>(StringComparer.OrdinalIgnoreCase)
        {
            ["SureBar"] = new SuruklenebilirBlokModeli
            {
                Kod = "SureBar",
                Baslik = "☰  1. Süre ve Puan Çubuğu",
                Aciklama = "Fareyle tutup yukarı/aşağı sürükleyin",
                OrnekIcerik = "1. Tur · 100 Puan          [Puan: 240]   [18 sn]"
            },
            ["SoruKarti"] = new SuruklenebilirBlokModeli
            {
                Kod = "SoruKarti",
                Baslik = "☰  2. Soru Metni ve Görsel Kutusu",
                Aciklama = "Fareyle tutup yukarı/aşağı sürükleyin",
                OrnekIcerik = "Örnek Soru: Türkiye Cumhuriyeti'nin başkenti neresidir?"
            },
            ["Secenekler"] = new SuruklenebilirBlokModeli
            {
                Kod = "Secenekler",
                Baslik = "☰  3. Şıklar Listesi (A - B - C - D - E)",
                Aciklama = "Fareyle tutup yukarı/aşağı sürükleyin",
                OrnekIcerik = "[A] İstanbul   |   [B] Ankara   |   [C] İzmir   |   [D] Bursa   |   [E] Antalya"
            },
            ["DurumCubugu"] = new SuruklenebilirBlokModeli
            {
                Kod = "DurumCubugu",
                Baslik = "☰  4. Alt Bilgi ve Durum Çubuğu",
                Aciklama = "Fareyle tutup yukarı/aşağı sürükleyin",
                OrnekIcerik = "Şıklardan birini seçin (Fare veya Klavye: A-E / 1-5)"
            }
        };

        DuzenBloklari.Clear();
        var parcalar = (siraMetni ?? "SureBar,SoruKarti,Secenekler,DurumCubugu")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var p in parcalar)
        {
            if (tumBloklar.TryGetValue(p, out var b) && !DuzenBloklari.Contains(b))
            {
                DuzenBloklari.Add(b);
            }
        }
        foreach (var b in tumBloklar.Values)
        {
            if (!DuzenBloklari.Contains(b)) DuzenBloklari.Add(b);
        }
    }

    public void BlokTasi(SuruklenebilirBlokModeli kaynak, SuruklenebilirBlokModeli hedef)
    {
        int eskiIdx = DuzenBloklari.IndexOf(kaynak);
        int yeniIdx = DuzenBloklari.IndexOf(hedef);
        if (eskiIdx < 0 || yeniIdx < 0 || eskiIdx == yeniIdx) return;

        DuzenBloklari.Move(eskiIdx, yeniIdx);
        DurumNotu = $"'{kaynak.Baslik}' bloğu yeni sıraya taşındı. Açık tüm bilgisayarlara yansıtmak için 'Tüm Açık Bilgisayarlara Anlık Uygula'ya basın.";
    }

    private async Task BaslangicVerileriniCekAsync()
    {
        try
        {
            var ayar = await _baglanti.AyarlariGetirAsync();
            if (ayar != null) AyarlariModeleYukle(ayar);

            var snap = await _baglanti.GetSyncSnapshotAsync(null);
            if (snap != null) AktifOdaKodu = string.IsNullOrWhiteSpace(snap.OdaKodu) ? "-" : snap.OdaKodu;

            await CihaziVeLoglariYenileAsync();
        }
        catch
        {
        }
    }

    private void OnDurumGuncellendi(SenkronDurumDto d) =>
        App.Current?.Dispatcher.Invoke(() => AktifOdaKodu = string.IsNullOrWhiteSpace(d.OdaKodu) ? "-" : d.OdaKodu);

    private void OnBagliCihazlarGuncellendi(List<BagliCihazDto> liste) =>
        App.Current?.Dispatcher.Invoke(() => CihazListesiniUygula(liste));

    private void OnYeniLogEklendi(SistemLogDto log) =>
        App.Current?.Dispatcher.Invoke(() =>
        {
            _tumLoglar.Insert(0, log);
            if (_tumLoglar.Count > 500) _tumLoglar.RemoveAt(_tumLoglar.Count - 1);
            LoglariFiltrele();
        });

    private void CihazListesiniUygula(List<BagliCihazDto> liste)
    {
        var seciliId = SeciliCihaz?.ConnectionId;
        BagliCihazlar.Clear();
        foreach (var c in liste) BagliCihazlar.Add(c);
        BagliCihazSayisi = BagliCihazlar.Count;
        if (!string.IsNullOrEmpty(seciliId))
        {
            SeciliCihaz = BagliCihazlar.FirstOrDefault(x => x.ConnectionId == seciliId);
        }
    }

    private void LoglariFiltrele()
    {
        FiltreliLoglar.Clear();
        var q = LogAramaMetni.Trim();
        foreach (var l in _tumLoglar)
        {
            if (string.IsNullOrEmpty(q) ||
                l.Kategori.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                l.Kaynak.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                l.Mesaj.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                FiltreliLoglar.Add(l);
            }
        }
    }

    private void AyarlariModeleYukle(SistemAyarlariDto a)
    {
        KurumAdi = a.KurumAdi;
        YarismaBasligi = a.YarismaBasligi;
        PencereBasligi = a.PencereBasligi;
        OzelLogoUrl = a.OzelLogoUrl;
        AltImzaMetni = a.AltImzaMetni;
        AltImzaGoster = a.AltImzaGoster;

        FontAilesi = FontListesi.FirstOrDefault(f => string.Equals(f, a.FontAilesi, StringComparison.OrdinalIgnoreCase)) ?? "Segoe UI";
        AnaVurguRenk = a.AnaVurguRenk;
        KurumsalKoyuRenk = a.KurumsalKoyuRenk;
        SoruYaziBoyutu = a.SoruYaziBoyutu;
        SecenekYaziBoyutu = a.SecenekYaziBoyutu;
        ProjeksiyonSoruYaziBoyutu = a.ProjeksiyonSoruYaziBoyutu;
        ProjeksiyonTakimKartBoyutu = a.ProjeksiyonTakimKartBoyutu;
        ProjeksiyonTabloYaziBoyutu = a.ProjeksiyonTabloYaziBoyutu;
        ElemanlarArasiBosluk = a.ElemanlarArasiBosluk;
        IcerikMaksGenislik = a.IcerikMaksGenislik;
        KartKoseYaricapi = a.KartKoseYaricapi;

        RozetBekleniyorMetni = a.RozetBekleniyorMetni;
        RozetCevapVerdiMetni = a.RozetCevapVerdiMetni;
        RozetDogruMetni = a.RozetDogruMetni;
        RozetYanlisMetni = a.RozetYanlisMetni;
        RozetBosMetni = a.RozetBosMetni;

        TakimGirisiAcik = a.TakimGirisiAcik;
        CevapDegistirmeyeIzinVer = a.CevapDegistirmeyeIzinVer;
        KlavyeKisayollariAktif = a.KlavyeKisayollariAktif;
        HerkesCevaplayincaOtomatikBitir = a.HerkesCevaplayincaOtomatikBitir;
        OtomatikSonrakiSoruyaGec = a.OtomatikSonrakiSoruyaGec;
        OtomatikGecisBeklemeSaniye = a.OtomatikGecisBeklemeSaniye;
        HizBonusuAktif = a.HizBonusuAktif;
        SeriBonusuAktif = a.SeriBonusuAktif;
        YanlisCezaAktif = a.YanlisCezaAktif;
        SonIkiSorudaGerilimModu = a.SonIkiSorudaGerilimModu;
        YoneticiSifresi = a.YoneticiSifresi;
        SuperAdminKimligi = a.SuperAdminKimligi;

        BloklariSirala(a.YarismaciDuzenSirasi);
    }

    private SistemAyarlariDto DtoOlustur()
    {
        var baz = Tema.Ayarlar;
        baz.KurumAdi = KurumAdi.Trim();
        baz.YarismaBasligi = YarismaBasligi.Trim();
        baz.PencereBasligi = PencereBasligi.Trim();
        baz.OzelLogoUrl = string.IsNullOrWhiteSpace(OzelLogoUrl) ? null : OzelLogoUrl.Trim();
        baz.AltImzaMetni = AltImzaMetni.Trim();
        baz.AltImzaGoster = AltImzaGoster;

        baz.FontAilesi = FontAilesi;
        baz.AnaVurguRenk = AnaVurguRenk.Trim();
        baz.KurumsalKoyuRenk = KurumsalKoyuRenk.Trim();
        baz.SoruYaziBoyutu = Math.Round(SoruYaziBoyutu, 0);
        baz.SecenekYaziBoyutu = Math.Round(SecenekYaziBoyutu, 0);
        baz.ProjeksiyonSoruYaziBoyutu = Math.Round(ProjeksiyonSoruYaziBoyutu, 0);
        baz.ProjeksiyonTakimKartBoyutu = Math.Round(ProjeksiyonTakimKartBoyutu, 0);
        baz.ProjeksiyonTabloYaziBoyutu = Math.Round(ProjeksiyonTabloYaziBoyutu, 0);
        baz.ElemanlarArasiBosluk = Math.Round(ElemanlarArasiBosluk, 0);
        baz.IcerikMaksGenislik = Math.Round(IcerikMaksGenislik, 0);
        baz.KartKoseYaricapi = Math.Round(KartKoseYaricapi, 0);
        baz.YarismaciDuzenSirasi = string.Join(",", DuzenBloklari.Select(b => b.Kod));

        baz.RozetBekleniyorMetni = RozetBekleniyorMetni.Trim();
        baz.RozetCevapVerdiMetni = RozetCevapVerdiMetni.Trim();
        baz.RozetDogruMetni = RozetDogruMetni.Trim();
        baz.RozetYanlisMetni = RozetYanlisMetni.Trim();
        baz.RozetBosMetni = RozetBosMetni.Trim();

        baz.TakimGirisiAcik = TakimGirisiAcik;
        baz.CevapDegistirmeyeIzinVer = CevapDegistirmeyeIzinVer;
        baz.KlavyeKisayollariAktif = KlavyeKisayollariAktif;
        baz.HerkesCevaplayincaOtomatikBitir = HerkesCevaplayincaOtomatikBitir;
        baz.OtomatikSonrakiSoruyaGec = OtomatikSonrakiSoruyaGec;
        baz.OtomatikGecisBeklemeSaniye = OtomatikGecisBeklemeSaniye;
        baz.HizBonusuAktif = HizBonusuAktif;
        baz.SeriBonusuAktif = SeriBonusuAktif;
        baz.YanlisCezaAktif = YanlisCezaAktif;
        baz.SonIkiSorudaGerilimModu = SonIkiSorudaGerilimModu;
        baz.YoneticiSifresi = YoneticiSifresi.Trim();
        baz.SuperAdminKimligi = SuperAdminKimligi.Trim();
        return baz;
    }

    // --- 1. SEKME KOMUTLARI: ANLIK BAĞLANTI VE BİLGİSAYAR KONTROLÜ ---

    [RelayCommand]
    private async Task CihaziVeLoglariYenileAsync()
    {
        var cihazlar = await _baglanti.BagliCihazlariAlAsync();
        CihazListesiniUygula(cihazlar);

        var loglar = await _baglanti.LoglariAlAsync();
        _tumLoglar.Clear();
        _tumLoglar.AddRange(loglar);
        LoglariFiltrele();
    }

    [RelayCommand]
    private async Task PingYoklamasiYapAsync()
    {
        var res = await _baglanti.UzaktanKomutGonderAsync("TUMU", new UzaktanKomutDto(UzaktanKomutTipleri.PingYoklama));
        DurumNotu = res.Mesaj;
    }

    [RelayCommand]
    private async Task BekleyenTumBilgisayarlariOdayaSokAsync()
    {
        var res = await _baglanti.UzaktanKomutGonderAsync(
            "GIRIS_BEKLEYENLER",
            new UzaktanKomutDto(UzaktanKomutTipleri.ZorlaOdayaSok, TopluTakimOnEki.Trim()));
        DurumNotu = res.Mesaj;
    }

    [RelayCommand]
    private async Task SeciliBilgisayariOdayaSokAsync()
    {
        if (SeciliCihaz == null)
        {
            DurumNotu = "Önce soldaki tablodan bir bilgisayar seçin.";
            return;
        }
        var ad = string.IsNullOrWhiteSpace(TekilTakimAdi) ? SeciliCihaz.BilgisayarAdi : TekilTakimAdi.Trim();
        var res = await _baglanti.UzaktanKomutGonderAsync(
            SeciliCihaz.ConnectionId,
            new UzaktanKomutDto(UzaktanKomutTipleri.ZorlaOdayaSok, ad));
        DurumNotu = res.Mesaj;
    }

    [RelayCommand]
    private async Task TumEkranlariKilitleAsync()
    {
        var res = await _baglanti.UzaktanKomutGonderAsync("TUMU", new UzaktanKomutDto(UzaktanKomutTipleri.TamEkranKilitle));
        DurumNotu = $"Öğrenci bilgisayarları tam ekran kilit moduna alındı ({res.Mesaj}).";
    }

    [RelayCommand]
    private async Task TumEkranlarinKilidiniAcAsync()
    {
        var res = await _baglanti.UzaktanKomutGonderAsync("TUMU", new UzaktanKomutDto(UzaktanKomutTipleri.KilitKaldir));
        DurumNotu = $"Öğrenci bilgisayarlarının tam ekran kilidi kaldırıldı ({res.Mesaj}).";
    }

    [RelayCommand]
    private async Task SeciliCihaziGiriseDondurAsync()
    {
        if (SeciliCihaz == null) return;
        var res = await _baglanti.UzaktanKomutGonderAsync(SeciliCihaz.ConnectionId, new UzaktanKomutDto(UzaktanKomutTipleri.GirisEkraninaDondur));
        DurumNotu = res.Mesaj;
    }

    [RelayCommand]
    private async Task TumCihazlariGiriseDondurAsync()
    {
        var res = await _baglanti.UzaktanKomutGonderAsync("TUMU", new UzaktanKomutDto(UzaktanKomutTipleri.GirisEkraninaDondur));
        DurumNotu = res.Mesaj;
    }

    [RelayCommand]
    private async Task AnlikDuyuruGonderAsync()
    {
        await _baglanti.CanliDuyuruGonderAsync(AnlikMesajMetni);
        DurumNotu = string.IsNullOrWhiteSpace(AnlikMesajMetni)
            ? "Canlı duyuru kaldırıldı."
            : "Tüm açık ekranlara ve projeksiyona canlı duyuru gönderildi.";
    }

    [RelayCommand]
    private async Task AnlikDuyuruKaldirAsync()
    {
        AnlikMesajMetni = string.Empty;
        await _baglanti.CanliDuyuruGonderAsync(null);
        DurumNotu = "Canlı duyuru ekranlardan kaldırıldı.";
    }

    [RelayCommand]
    private async Task EkSureVerAsync()
    {
        var s = await _baglanti.EkSureEkleAsync(15);
        DurumNotu = s.Mesaj;
    }

    [RelayCommand]
    private async Task TuruTekrarlatAsync()
    {
        var s = await _baglanti.TuruSifirlaVeTekrarlatAsync();
        DurumNotu = s.Mesaj;
    }

    [RelayCommand]
    private async Task TumPuanlariSifirlaAsync()
    {
        await _baglanti.TumPuanlariSifirlaAsync();
        DurumNotu = "Odadaki tüm puanlar sıfırlandı.";
    }

    // --- 2. SEKME KOMUTLARI: SÜRÜKLENEBİLİR ÖNİZLEME, ANLIK UYGULAMA VE FABRİKA AYARLARI ---

    [RelayCommand]
    private void HazirTemaUygula(string tema)
    {
        switch (tema)
        {
            case "yesil": AnaVurguRenk = "#2E6F40"; KurumsalKoyuRenk = "#1E293B"; break;
            case "mavi": AnaVurguRenk = "#2563EB"; KurumsalKoyuRenk = "#0F172A"; break;
            case "bordo": AnaVurguRenk = "#991B1B"; KurumsalKoyuRenk = "#1F2937"; break;
            case "mor": AnaVurguRenk = "#6D28D9"; KurumsalKoyuRenk = "#1E1B4B"; break;
            case "kehribar": AnaVurguRenk = "#D97706"; KurumsalKoyuRenk = "#1C1917"; break;
        }
        Tema.Uygula(DtoOlustur(), _baglanti.TabanUrl);
    }

    [RelayCommand]
    private async Task OzelLogoSecAsync()
    {
        var dlg = new OpenFileDialog { Filter = "Görseller|*.png;*.jpg;*.jpeg" };
        if (dlg.ShowDialog() != true) return;

        try
        {
            OzelLogoUrl = await _baglanti.GorselYukleAsync(dlg.FileName);
            Tema.Uygula(DtoOlustur(), _baglanti.TabanUrl);
            DurumNotu = "Yeni logo yüklendi; tüm bilgisayarlara göndermek için 'Tüm Açık Bilgisayarlara Anlık Uygula'ya basın.";
        }
        catch (Exception ex)
        {
            DurumNotu = $"Logo hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private void VarsayilanLogoyaDon()
    {
        OzelLogoUrl = null;
        Tema.Uygula(DtoOlustur(), _baglanti.TabanUrl);
        DurumNotu = "Varsayılan okul logosuna dönüldü.";
    }

    [RelayCommand]
    private async Task TumProgramlaraAnlikUygulaAsync()
    {
        try
        {
            var guncel = await _baglanti.AyarlariKaydetAsync(DtoOlustur());
            if (guncel != null) AyarlariModeleYukle(guncel);
            DurumNotu = $"Değişiklikler ağdaki tüm açık bilgisayarlara ve projeksiyona ANLIK uygulandı ({DateTime.Now:HH:mm:ss})!";
        }
        catch (Exception ex)
        {
            DurumNotu = $"Uygulama hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task FabrikaAyarlarinaDonAsync()
    {
        try
        {
            var varsayilan = await _baglanti.AyarlariSifirlaAsync();
            if (varsayilan != null) AyarlariModeleYukle(varsayilan);
            DurumNotu = "Tüm tasarım, boyut, kural ve sıralamalar fabrika ayarlarına döndürüldü ve tüm cihazlara uygulandı!";
        }
        catch (Exception ex)
        {
            DurumNotu = $"Fabrika ayarlarına dönme hatası: {ex.Message}";
        }
    }

    // --- 3. SEKME KOMUTLARI: SİSTEM LOGLARI ---

    [RelayCommand]
    private async Task LoglariTxtKaydetAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Metin Dosyası|*.txt",
            FileName = $"sistem_loglari_{DateTime.Now:yyyyMMdd_HHmm}.txt"
        };
        if (dlg.ShowDialog() != true) return;

        var satirlar = FiltreliLoglar.Select(l => $"[{l.Saat}] [{l.Kategori}] ({l.Kaynak}) {l.Mesaj}");
        await File.WriteAllLinesAsync(dlg.FileName, satirlar);
        DurumNotu = "Sistem logları TXT dosyası olarak kaydedildi.";
    }

    [RelayCommand]
    private async Task LoglariTemizleAsync()
    {
        await _baglanti.LoglariTemizleAsync();
        await CihaziVeLoglariYenileAsync();
        DurumNotu = "Log kayıtları temizlendi.";
    }

    [RelayCommand]
    private void HatayiKapat() => Tema.HatayiTemizle();

    [RelayCommand]
    private void YoneticiPanelineGit() => _yoneticiPanelineGec();

    public void Dispose()
    {
        if (_temizlendi) return;
        _temizlendi = true;
        _baglanti.BagliCihazlarGuncellendi -= OnBagliCihazlarGuncellendi;
        _baglanti.YeniLogEklendi -= OnYeniLogEklendi;
        _baglanti.DurumGuncellendi -= OnDurumGuncellendi;
    }
}
