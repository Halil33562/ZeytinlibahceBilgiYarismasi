using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Istemci.Servisler;
using Ortak;

namespace Istemci.GorunumModelleri;

public partial class SecenekGorunumModeli : ObservableObject
{
    public string Harf { get; init; } = string.Empty;
    public string Metin { get; init; } = string.Empty;

    [ObservableProperty] private bool _seciliMi;
    [ObservableProperty] private bool _dogruVurgula;
    [ObservableProperty] private bool _yanlisVurgula;
}

public partial class TopTakimSatirModeli : ObservableObject
{
    public int Sira { get; init; }
    public string TakimAdi { get; init; } = string.Empty;
    public int DogruSayisi { get; init; }
    public int YanlisSayisi { get; init; }
    public int ToplamPuan { get; init; }
}

public partial class YarismaciEkraniModeli : ObservableObject, IDisposable
{
    private readonly YarismaBaglantiServisi _baglanti;
    private readonly string _takimAdi;
    private readonly string _takimKodu;
    private readonly Action _cikisaDon;
    private readonly DispatcherTimer _gorselSayac;

    private int _aktifSoruId;
    private int _toplamSure = 20;
    private bool _temizlendi;

    public TemaVeAyarServisi Tema => TemaVeAyarServisi.Aktif;
    public string TakimAdi => _takimAdi;

    [ObservableProperty] private string _odaKodu = string.Empty;
    [ObservableProperty] private YarismaDurumu _durum = YarismaDurumu.Beklemede;
    [ObservableProperty] private string _soruBaslik = "Bekleme Lobisi";
    [ObservableProperty] private string _soruMetni = string.Empty;
    [ObservableProperty] private string _soruGorselUrl = string.Empty;
    [ObservableProperty] private bool _gorselVar;
    [ObservableProperty] private int _kalanSureSaniye;
    [ObservableProperty] private double _sureYuzdesi = 100;
    [ObservableProperty] private int _kendiPuani;
    [ObservableProperty] private int _kendiSirasi;
    [ObservableProperty] private bool _cevapKilitli;
    [ObservableProperty] private string _durumMesaji = string.Empty;
    [ObservableProperty] private string? _verilenHarf;
    [ObservableProperty] private string _turSonucRozeti = string.Empty;
    [ObservableProperty] private bool _turSonucGorunur;
    [ObservableProperty] private string _canliDuyuruMetni = string.Empty;
    [ObservableProperty] private bool _canliDuyuruVar;

    public bool BeklemedeMi => Durum == YarismaDurumu.Beklemede;
    public bool SoruEkraniGorunur => Durum == YarismaDurumu.SoruAcik || Durum == YarismaDurumu.SoruKapandi;
    public bool TamamlandiMi => Durum == YarismaDurumu.Tamamlandi;

    public ObservableCollection<SecenekGorunumModeli> Secenekler { get; } = new();
    public ObservableCollection<TopTakimSatirModeli> IlkOnListesi { get; } = new();

    public YarismaciEkraniModeli(
        YarismaBaglantiServisi baglanti,
        string takimAdi,
        SenkronDurumDto baslangic,
        Action cikisaDon)
    {
        _baglanti = baglanti;
        _takimAdi = takimAdi;
        _takimKodu = MetinYardimcisi.TakimKoduUret(takimAdi);
        _cikisaDon = cikisaDon;

        _gorselSayac = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _gorselSayac.Tick += (_, _) =>
        {
            if (Durum == YarismaDurumu.SoruAcik && KalanSureSaniye > 0)
            {
                KalanSureSaniye--;
                SureYuzdesi = _toplamSure > 0 ? Math.Max(0, KalanSureSaniye * 100.0 / _toplamSure) : 0;
            }
        };

        _baglanti.SoruYayinlandi += OnSoruYayinlandi;
        _baglanti.SoruSonuclandi += OnSoruSonuclandi;
        _baglanti.DurumGuncellendi += OnDurumGuncellendi;
        _baglanti.CanliDuyuruGuncellendi += OnCanliDuyuruGuncellendi;
        _baglanti.YarismaBitti += OnYarismaBitti;
        _baglanti.Atildiniz += OnAtildiniz;

        SenkronUygula(baslangic);
    }

    private void OnSoruYayinlandi(SoruDto s) =>
        App.Current.Dispatcher.Invoke(() => SoruYukle(s, s.SureSaniye, false, null, null));

    private void OnSoruSonuclandi(SoruSonucDto r) =>
        App.Current.Dispatcher.Invoke(() => SonucUygula(r));

    private void OnDurumGuncellendi(SenkronDurumDto d) =>
        App.Current.Dispatcher.Invoke(() => SenkronUygula(d));

    private void OnCanliDuyuruGuncellendi(string? m) =>
        App.Current.Dispatcher.Invoke(() => DuyuruGuncelle(m));

    private void OnYarismaBitti(List<TakimDurumDto> l) =>
        App.Current.Dispatcher.Invoke(() => BitisUygula(l));

    private void OnAtildiniz() =>
        App.Current.Dispatcher.Invoke(_cikisaDon);

    partial void OnDurumChanged(YarismaDurumu value)
    {
        OnPropertyChanged(nameof(BeklemedeMi));
        OnPropertyChanged(nameof(SoruEkraniGorunur));
        OnPropertyChanged(nameof(TamamlandiMi));
    }

    private void DuyuruGuncelle(string? m)
    {
        CanliDuyuruMetni = m ?? string.Empty;
        CanliDuyuruVar = !string.IsNullOrWhiteSpace(m);
    }

    private void SenkronUygula(SenkronDurumDto d)
    {
        OdaKodu = d.OdaKodu;
        DuyuruGuncelle(d.CanliDuyuru);

        var idx = d.Katilimcilar.FindIndex(k => string.Equals(k.TakimKodu, _takimKodu, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
        {
            KendiSirasi = idx + 1;
            KendiPuani = d.Katilimcilar[idx].ToplamPuan;
        }
        else if (d.KendiPuani > 0 || d.KendiSirasi > 0)
        {
            KendiPuani = d.KendiPuani;
            KendiSirasi = d.KendiSirasi;
        }

        Durum = d.Durum;

        if (d.Durum == YarismaDurumu.Beklemede)
        {
            _gorselSayac.Stop();
            TurSonucGorunur = false;
            DurumMesaji = Tema.Ayarlar.LobiBeklemeMesaji;
        }
        else if (d.AktifSoru != null && (d.Durum == YarismaDurumu.SoruAcik || d.Durum == YarismaDurumu.SoruKapandi))
        {
            SoruYukle(d.AktifSoru, d.KalanSureSaniye, d.BuSoruyuCevapladi, d.VerilenHarf, d.DogruHarf);
            if (d.Durum == YarismaDurumu.SoruKapandi)
            {
                _gorselSayac.Stop();
            }
        }
        else if (d.Durum == YarismaDurumu.Tamamlandi)
        {
            BitisUygula(d.Katilimcilar);
        }
    }

    private void SoruYukle(SoruDto soru, int kalanSn, bool cevapladi, string? verilen, string? dogruHarf)
    {
        _aktifSoruId = soru.Id;
        _toplamSure = Math.Max(1, soru.SureSaniye);
        KalanSureSaniye = kalanSn;
        SureYuzdesi = Math.Clamp(kalanSn * 100.0 / _toplamSure, 0, 100);

        SoruBaslik = $"{soru.SiraNo}. Tur · {soru.TemelPuan} Puan";
        SoruMetni = soru.Metin;

        var tamUrl = _baglanti.TamGorselUrl(soru.GorselUrl);
        SoruGorselUrl = tamUrl;
        GorselVar = !string.IsNullOrEmpty(tamUrl);

        VerilenHarf = verilen;
        bool izinVar = Tema.Ayarlar.CevapDegistirmeyeIzinVer;
        CevapKilitli = !string.IsNullOrEmpty(dogruHarf) || (cevapladi && !izinVar);
        TurSonucGorunur = !string.IsNullOrEmpty(dogruHarf);

        Secenekler.Clear();
        foreach (var sec in soru.Secenekler)
        {
            var secili = string.Equals(sec.Harf, verilen, StringComparison.OrdinalIgnoreCase);
            var dogruMu = !string.IsNullOrEmpty(dogruHarf) && string.Equals(sec.Harf, dogruHarf, StringComparison.OrdinalIgnoreCase);
            var yanlisMi = !string.IsNullOrEmpty(dogruHarf) && secili && !dogruMu;

            Secenekler.Add(new SecenekGorunumModeli
            {
                Harf = sec.Harf,
                Metin = sec.Metin,
                SeciliMi = secili,
                DogruVurgula = dogruMu,
                YanlisVurgula = yanlisMi
            });
        }

        if (!string.IsNullOrEmpty(dogruHarf))
        {
            var ayar = Tema.Ayarlar;
            if (string.IsNullOrEmpty(verilen))
            {
                TurSonucRozeti = ayar.RozetBosMetni;
                DurumMesaji = $"{ayar.RozetBosMetni} bırakıldı. Doğru şık: {dogruHarf}";
            }
            else if (string.Equals(verilen, dogruHarf, StringComparison.OrdinalIgnoreCase))
            {
                TurSonucRozeti = ayar.RozetDogruMetni;
                DurumMesaji = $"{ayar.RozetDogruMetni}! Güncel Puanınız: {KendiPuani}";
            }
            else
            {
                TurSonucRozeti = ayar.RozetYanlisMetni;
                DurumMesaji = $"{ayar.RozetYanlisMetni}. Doğru şık: {dogruHarf} · Güncel Puanınız: {KendiPuani}";
            }
            _gorselSayac.Stop();
        }
        else if (cevapladi)
        {
            DurumMesaji = izinVar
                ? $"{Tema.Ayarlar.RozetCevapVerdiMetni} ({verilen}) — süre bitmeden değiştirebilirsiniz."
                : $"{Tema.Ayarlar.RozetCevapVerdiMetni} ({verilen}) — diğer takımlar bekleniyor...";
            _gorselSayac.Start();
        }
        else
        {
            DurumMesaji = Tema.Ayarlar.KlavyeKisayollariAktif
                ? "Şıklardan birini seçin (Fare veya Klavye: A-E / 1-5)"
                : "Şıklardan birini seçin";
            _gorselSayac.Start();
        }
    }

    private void SonucUygula(SoruSonucDto sonuc)
    {
        _gorselSayac.Stop();
        Durum = YarismaDurumu.SoruKapandi;
        CevapKilitli = true;
        KalanSureSaniye = 0;
        SureYuzdesi = 0;
        TurSonucGorunur = true;

        foreach (var sec in Secenekler)
        {
            sec.DogruVurgula = string.Equals(sec.Harf, sonuc.DogruHarf, StringComparison.OrdinalIgnoreCase);
            sec.YanlisVurgula = sec.SeciliMi && !sec.DogruVurgula;
        }

        int sonTurPuan = 0;
        var idx = sonuc.Siralama.FindIndex(k => string.Equals(k.TakimKodu, _takimKodu, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
        {
            KendiSirasi = idx + 1;
            KendiPuani = sonuc.Siralama[idx].ToplamPuan;
            sonTurPuan = sonuc.Siralama[idx].SonTurPuani;
        }

        var ayar = Tema.Ayarlar;
        if (string.IsNullOrEmpty(VerilenHarf))
        {
            TurSonucRozeti = ayar.RozetBosMetni;
            DurumMesaji = $"{ayar.RozetBosMetni} · Doğru şık: {sonuc.DogruHarf} · Toplam Puan: {KendiPuani}";
        }
        else if (string.Equals(VerilenHarf, sonuc.DogruHarf, StringComparison.OrdinalIgnoreCase))
        {
            TurSonucRozeti = $"{ayar.RozetDogruMetni} (+{sonTurPuan})";
            DurumMesaji = $"{ayar.RozetDogruMetni}! +{sonTurPuan} Puan kazandınız · Toplam: {KendiPuani}";
        }
        else
        {
            var cezaMetin = sonTurPuan < 0 ? $" ({sonTurPuan} Puan)" : "";
            TurSonucRozeti = $"{ayar.RozetYanlisMetni}{cezaMetin}";
            DurumMesaji = $"{ayar.RozetYanlisMetni}{cezaMetin} · Doğru şık: {sonuc.DogruHarf} · Toplam: {KendiPuani}";
        }
    }

    private void BitisUygula(List<TakimDurumDto> siralama)
    {
        _gorselSayac.Stop();
        Durum = YarismaDurumu.Tamamlandi;
        IlkOnListesi.Clear();
        int maksGosterim = Math.Clamp(Tema.Ayarlar.BitisEkraniIlkKacTakim, 3, 100);
        for (int i = 0; i < Math.Min(maksGosterim, siralama.Count); i++)
        {
            var item = siralama[i];
            IlkOnListesi.Add(new TopTakimSatirModeli
            {
                Sira = i + 1,
                TakimAdi = item.TakimAdi,
                DogruSayisi = item.DogruSayisi,
                YanlisSayisi = item.YanlisSayisi,
                ToplamPuan = item.ToplamPuan
            });
        }

        var idx = siralama.FindIndex(k => string.Equals(k.TakimKodu, _takimKodu, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
        {
            KendiSirasi = idx + 1;
            KendiPuani = siralama[idx].ToplamPuan;
        }
    }

    [RelayCommand]
    private async Task SecenekSecAsync(string harf)
    {
        if (CevapKilitli || Durum != YarismaDurumu.SoruAcik) return;
        if (Tema.Ayarlar.CevapDegistirmeyeIzinVer && string.Equals(VerilenHarf, harf, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        bool kilitle = !Tema.Ayarlar.CevapDegistirmeyeIzinVer;
        if (kilitle) CevapKilitli = true;

        var oncekiHarf = VerilenHarf;
        VerilenHarf = harf;
        foreach (var s in Secenekler)
        {
            s.SeciliMi = string.Equals(s.Harf, harf, StringComparison.OrdinalIgnoreCase);
        }

        try
        {
            var res = await _baglanti.CevapGonderAsync(_aktifSoruId, harf);
            if (res.Basarili)
            {
                DurumMesaji = kilitle
                    ? $"{Tema.Ayarlar.RozetCevapVerdiMetni} ({harf}) — sürenin bitmesi bekleniyor..."
                    : $"{Tema.Ayarlar.RozetCevapVerdiMetni} ({harf}) — süre bitmeden değiştirebilirsiniz.";
            }
            else
            {
                DurumMesaji = res.Mesaj;
            }
        }
        catch (Exception ex)
        {
            CevapKilitli = false;
            VerilenHarf = oncekiHarf;
            DurumMesaji = $"Gönderim hatası: {ex.Message}";
        }
    }

    public void Dispose()
    {
        if (_temizlendi) return;
        _temizlendi = true;
        _gorselSayac.Stop();
        _baglanti.SoruYayinlandi -= OnSoruYayinlandi;
        _baglanti.SoruSonuclandi -= OnSoruSonuclandi;
        _baglanti.DurumGuncellendi -= OnDurumGuncellendi;
        _baglanti.CanliDuyuruGuncellendi -= OnCanliDuyuruGuncellendi;
        _baglanti.YarismaBitti -= OnYarismaBitti;
        _baglanti.Atildiniz -= OnAtildiniz;
    }
}
