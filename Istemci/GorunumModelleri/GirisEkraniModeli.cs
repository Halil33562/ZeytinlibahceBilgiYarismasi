using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Istemci.Servisler;
using Ortak;

namespace Istemci.GorunumModelleri;

public partial class GirisEkraniModeli : ObservableObject
{
    private readonly YarismaBaglantiServisi _baglanti;
    private readonly LanKesifServisi _kesif;
    private readonly Action<string, SenkronDurumDto> _yarismaciAc;
    private readonly Action<SenkronDurumDto, bool> _yoneticiAc;
    private readonly Action<SenkronDurumDto> _superAdminAc;

    public TemaVeAyarServisi Tema => TemaVeAyarServisi.Aktif;

    [ObservableProperty]
    private bool _yoneticiSekmesiAktif;

    [ObservableProperty]
    private string _sunucuIp = "127.0.0.1";

    [ObservableProperty]
    private int _sunucuPort = Sabitler.SunucuPort;

    [ObservableProperty]
    private string _takimAdi = string.Empty;

    [ObservableProperty]
    private string _odaKodu = string.Empty;

    [ObservableProperty]
    private string _yoneticiSifresi = string.Empty;

    [ObservableProperty]
    private string _hataMesaji = string.Empty;

    [ObservableProperty]
    private bool _yukleniyor;

    [ObservableProperty]
    private string _kesifDurumu = "Yerel ağda yarışma sunucusu aranıyor...";

    [ObservableProperty]
    private SunucuKesifDto? _seciliSunucu;

    public ObservableCollection<SunucuKesifDto> BulunanSunucular { get; } = new();

    public GirisEkraniModeli(
        YarismaBaglantiServisi baglanti,
        LanKesifServisi kesif,
        Action<string, SenkronDurumDto> yarismaciAc,
        Action<SenkronDurumDto, bool> yoneticiAc,
        Action<SenkronDurumDto> superAdminAc)
    {
        _baglanti = baglanti;
        _kesif = kesif;
        _yarismaciAc = yarismaciAc;
        _yoneticiAc = yoneticiAc;
        _superAdminAc = superAdminAc;

        _kesif.SunucuBulundu += SunucuEkleVeyaGuncelle;
        _kesif.Baslat();
    }

    partial void OnSeciliSunucuChanged(SunucuKesifDto? value)
    {
        if (value == null) return;
        SunucuIp = value.Ip;
        SunucuPort = value.Port;
        if (!string.IsNullOrWhiteSpace(value.OdaKodu) && string.IsNullOrWhiteSpace(OdaKodu))
        {
            OdaKodu = value.OdaKodu;
        }
        _ = UzakTemayiOnYukleAsync(value.Ip, value.Port);
    }

    private async Task UzakTemayiOnYukleAsync(string ip, int port)
    {
        try
        {
            var taban = $"http://{ip}:{port}";
            var ayar = await _baglanti.AyarlariGetirAsync(taban);
            if (ayar != null)
            {
                TemaVeAyarServisi.Aktif.Uygula(ayar, taban);
            }
            await _baglanti.ArkaPlanCihazBaglanAsync(ip, port);
        }
        catch
        {
        }
    }

    private void SunucuEkleVeyaGuncelle(SunucuKesifDto s)
    {
        App.Current.Dispatcher.Invoke(() =>
        {
            var mevcut = BulunanSunucular.FirstOrDefault(x => x.Ip == s.Ip && x.Port == s.Port);
            if (mevcut != null)
            {
                if (mevcut.OdaKodu != s.OdaKodu || mevcut.Ad != s.Ad)
                {
                    var idx = BulunanSunucular.IndexOf(mevcut);
                    BulunanSunucular[idx] = s;
                    if (!string.IsNullOrWhiteSpace(s.OdaKodu) && string.IsNullOrWhiteSpace(OdaKodu))
                    {
                        OdaKodu = s.OdaKodu;
                    }
                }
            }
            else
            {
                BulunanSunucular.Add(s);
                KesifDurumu = $"Sunucu bulundu: {s.Ad} ({s.Ip})";
                if (BulunanSunucular.Count == 1)
                {
                    SeciliSunucu = s;
                }
            }
        });
    }

    [RelayCommand]
    private void ModSec(string mod)
    {
        YoneticiSekmesiAktif = mod == "yonetici";
        HataMesaji = string.Empty;
    }

    [RelayCommand]
    private async Task YarismaciGirisAsync()
    {
        HataMesaji = string.Empty;
        if (string.IsNullOrWhiteSpace(TakimAdi) || string.IsNullOrWhiteSpace(OdaKodu))
        {
            HataMesaji = "Lütfen Takım Adı ve Oda Kodu alanlarını doldurun.";
            return;
        }

        Yukleniyor = true;
        try
        {
            var temizTakim = TakimAdi.Trim();
            await _baglanti.BaglanAsync(SunucuIp, SunucuPort, false, temizTakim);
            var sonuc = await _baglanti.TakimKatilAsync(temizTakim, OdaKodu.Trim());
            if (!sonuc.Basarili)
            {
                HataMesaji = sonuc.Mesaj;
                await _baglanti.BaglantiyiKapatAsync();
                return;
            }

            var snap = await _baglanti.GetSyncSnapshotAsync(temizTakim);
            _kesif.Durdur();
            _yarismaciAc(temizTakim, snap!);
        }
        catch (Exception ex)
        {
            HataMesaji = $"Sunucuya bağlanılamadı: {ex.Message}";
        }
        finally
        {
            Yukleniyor = false;
        }
    }

    [RelayCommand]
    private async Task YoneticiGirisAsync()
    {
        HataMesaji = string.Empty;
        if (string.IsNullOrWhiteSpace(YoneticiSifresi))
        {
            HataMesaji = "Lütfen yönetici şifresini veya özel kimliği girin.";
            return;
        }

        Yukleniyor = true;
        try
        {
            await Sunucu.SunucuBaslatici.BaslatAsync();
            var aktifPort = Sunucu.SunucuBaslatici.AktifPort;
            var yerelTaban = $"http://127.0.0.1:{aktifPort}";

            var dogrulama = await _baglanti.GirisDogrulaAsync(YoneticiSifresi.Trim(), yerelTaban);
            if (dogrulama == null || !dogrulama.Basarili)
            {
                HataMesaji = dogrulama?.Mesaj ?? "Yönetici şifresi veya özel kimlik hatalı.";
                return;
            }

            await _baglanti.BaglanAsync("127.0.0.1", aktifPort, true);
            var snap = await _baglanti.GetSyncSnapshotAsync(null);
            if (snap != null && string.IsNullOrWhiteSpace(snap.OdaKodu))
            {
                await _baglanti.YarismaOlusturAsync();
                snap = await _baglanti.GetSyncSnapshotAsync(null);
            }

            _kesif.Durdur();
            if (dogrulama.Rol == "superadmin")
            {
                _superAdminAc(snap!);
            }
            else
            {
                _yoneticiAc(snap!, false);
            }
        }
        catch (Exception ex)
        {
            HataMesaji = $"Sunucu başlatılamadı veya bağlantı kurulamadı: {ex.Message}";
        }
        finally
        {
            Yukleniyor = false;
        }
    }
}
