using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Istemci.Servisler;
using Ortak;

namespace Istemci.GorunumModelleri;

public partial class AnaPencereModeli : ObservableObject
{
    private readonly YarismaBaglantiServisi _baglanti = new();
    private readonly LanKesifServisi _kesif = new();
    private SenkronDurumDto? _sonSenkron;

    public TemaVeAyarServisi Tema => TemaVeAyarServisi.Aktif;

    [ObservableProperty] private ObservableObject _aktifGorunum;
    [ObservableProperty] private string _baglantiDurumu = "Hazır";
    [ObservableProperty] private bool _ustBarGorunur;
    [ObservableProperty] private bool _cikisButonuGorunur = true;
    [ObservableProperty] private string _kullaniciEtiketi = string.Empty;
    [ObservableProperty] private bool _superAdminYetkili;
    [ObservableProperty] private string _superAdminGecisButonMetni = "Gizli Admin Paneli";
    [ObservableProperty] private bool _kilitModunda;

    public event Action<bool>? KilitModuDegisti;

    public AnaPencereModeli()
    {
        _baglanti.BaglantiDurumuDegisti += durum =>
        {
            App.Current?.Dispatcher.Invoke(() => BaglantiDurumu = durum);
        };

        _baglanti.UzaktanKomutAlindi += komut =>
        {
            App.Current?.Dispatcher.Invoke(async () => await UzaktanKomutUygulaAsync(komut));
        };

        _aktifGorunum = YeniGirisModeli();
    }

    private GirisEkraniModeli YeniGirisModeli() =>
        new(_baglanti, _kesif, YarismaciyaGec, YoneticiyeGec, SuperAdmineGec);

    private async Task UzaktanKomutUygulaAsync(UzaktanKomutDto komut)
    {
        if (SuperAdminYetkili || AktifGorunum is YoneticiEkraniModeli or SuperAdminEkraniModeli)
        {
            return;
        }

        switch (komut.KomutTipi)
        {
            case UzaktanKomutTipleri.ZorlaOdayaSok:
            {
                var takimAdi = string.IsNullOrWhiteSpace(komut.Parametre1)
                    ? Environment.MachineName
                    : komut.Parametre1.Trim();
                var odaKodu = komut.Parametre2?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(odaKodu)) return;

                try
                {
                    var sonuc = await _baglanti.TakimKatilAsync(takimAdi, odaKodu);
                    if (sonuc.Basarili)
                    {
                        var snap = await _baglanti.GetSyncSnapshotAsync(takimAdi);
                        if (snap != null)
                        {
                            _kesif.Durdur();
                            YarismaciyaGec(takimAdi, snap);
                        }
                    }
                }
                catch
                {
                }
                break;
            }

            case UzaktanKomutTipleri.TamEkranKilitle:
                KilitModunda = true;
                CikisButonuGorunur = false;
                KilitModuDegisti?.Invoke(true);
                await _baglanti.CihazDurumBildirAsync(
                    AktifGorunum is YarismaciEkraniModeli ? "Yarışmacı (Kilitli)" : "Giriş Ekranı (Kilitli)",
                    (AktifGorunum as YarismaciEkraniModeli)?.TakimAdi,
                    true);
                break;

            case UzaktanKomutTipleri.KilitKaldir:
                KilitModunda = false;
                CikisButonuGorunur = true;
                KilitModuDegisti?.Invoke(false);
                await _baglanti.CihazDurumBildirAsync(
                    AktifGorunum is YarismaciEkraniModeli ? "Yarışmacı Ekranı" : "Giriş Ekranı",
                    (AktifGorunum as YarismaciEkraniModeli)?.TakimAdi,
                    false);
                break;

            case UzaktanKomutTipleri.GirisEkraninaDondur:
                GiriseDon();
                await _baglanti.CihazDurumBildirAsync("Giriş Ekranı", null, KilitModunda);
                break;

            case UzaktanKomutTipleri.AnlikMesajGoster:
                if (!string.IsNullOrWhiteSpace(komut.Parametre1))
                {
                    MessageBox.Show(
                        komut.Parametre1,
                        $"{Tema.KurumAdi} - Yönetici Mesajı",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                break;
        }
    }

    private void MevcutGorunumuTemizle()
    {
        if (AktifGorunum is IDisposable disp)
        {
            disp.Dispose();
        }
    }

    private void YarismaciyaGec(string takimAdi, SenkronDurumDto baslangicDurum)
    {
        MevcutGorunumuTemizle();
        SuperAdminYetkili = false;
        UstBarGorunur = true;
        KullaniciEtiketi = $"Takım: {takimAdi}";
        AktifGorunum = new YarismaciEkraniModeli(_baglanti, takimAdi, baslangicDurum, GiriseDon);
        _ = _baglanti.CihazDurumBildirAsync("Yarışmacı Ekranı", takimAdi, KilitModunda);
    }

    private void YoneticiyeGec(SenkronDurumDto baslangicDurum, bool superAdmindenGeldi)
    {
        MevcutGorunumuTemizle();
        _sonSenkron = baslangicDurum;
        SuperAdminYetkili = superAdmindenGeldi;
        SuperAdminGecisButonMetni = "Gizli Admin Paneli";
        UstBarGorunur = true;
        CikisButonuGorunur = true;
        KullaniciEtiketi = "Öğretmen Yönetim Paneli";
        AktifGorunum = new YoneticiEkraniModeli(_baglanti, baslangicDurum);
    }

    private void SuperAdmineGec(SenkronDurumDto baslangicDurum)
    {
        MevcutGorunumuTemizle();
        _sonSenkron = baslangicDurum;
        SuperAdminYetkili = true;
        SuperAdminGecisButonMetni = "Öğretmen Paneline Geç";
        UstBarGorunur = true;
        CikisButonuGorunur = true;
        KullaniciEtiketi = "Halil Türkan · Gizli Admin Paneli";
        AktifGorunum = new SuperAdminEkraniModeli(_baglanti, async () =>
        {
            var guncelSnap = await _baglanti.GetSyncSnapshotAsync(null) ?? _sonSenkron!;
            YoneticiyeGec(guncelSnap, true);
        });
    }

    [RelayCommand]
    private async Task SuperAdminGorunumDegistirAsync()
    {
        if (!SuperAdminYetkili) return;
        var snap = await _baglanti.GetSyncSnapshotAsync(null) ?? _sonSenkron;
        if (snap == null) return;

        if (AktifGorunum is SuperAdminEkraniModeli)
        {
            YoneticiyeGec(snap, true);
        }
        else
        {
            SuperAdmineGec(snap);
        }
    }

    [RelayCommand]
    private async Task CikisYapAsync()
    {
        if (KilitModunda) return;
        MevcutGorunumuTemizle();
        await _baglanti.BaglantiyiKapatAsync();
        GiriseDon();
    }

    private void GiriseDon()
    {
        MevcutGorunumuTemizle();
        UstBarGorunur = false;
        SuperAdminYetkili = false;
        KullaniciEtiketi = string.Empty;
        BaglantiDurumu = _baglanti.BagliMi ? "Bağlı" : "Hazır";
        AktifGorunum = YeniGirisModeli();
    }

    public void KapanisTemizligi()
    {
        MevcutGorunumuTemizle();
        _kesif.Dispose();
    }
}
