using Microsoft.AspNetCore.SignalR;
using Ortak;
using Sunucu.Servisler;

namespace Sunucu.Hublar;

public class YarismaHub : Hub
{
    private readonly YarismaMotoruServisi _motor;

    public YarismaHub(YarismaMotoruServisi motor)
    {
        _motor = motor;
    }

    private string IstemciIpAl() =>
        Context.GetHttpContext()?.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "127.0.0.1";

    public Task CihazKaydet(string bilgisayarAdi, string aktifEkran, string? takimAdi, bool kilitModunda)
    {
        return _motor.CihazKaydetVeyaGuncelleAsync(
            Context.ConnectionId,
            IstemciIpAl(),
            bilgisayarAdi,
            aktifEkran,
            takimAdi,
            kilitModunda);
    }

    public Task CihazDurumGuncelle(string bilgisayarAdi, string aktifEkran, string? takimAdi, bool kilitModunda)
    {
        return _motor.CihazKaydetVeyaGuncelleAsync(
            Context.ConnectionId,
            IstemciIpAl(),
            bilgisayarAdi,
            aktifEkran,
            takimAdi,
            kilitModunda);
    }

    public Task PingYaniti()
    {
        return _motor.PingYanitiIsleAsync(Context.ConnectionId);
    }

    public Task<List<BagliCihazDto>> BagliCihazlariAl()
    {
        return Task.FromResult(_motor.BagliCihazlariGetir());
    }

    public async Task<object> UzaktanKomutGonder(string? hedefConnectionId, UzaktanKomutDto komut)
    {
        var (basarili, mesaj) = await _motor.UzaktanKomutGonderAsync(Context.ConnectionId, hedefConnectionId, komut);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public Task<List<SistemLogDto>> LoglariAl()
    {
        return Task.FromResult(_motor.LoglariGetir());
    }

    public Task LoglariTemizle()
    {
        return _motor.LoglariTemizleAsync();
    }

    public async Task YoneticiBaglan()
    {
        _motor.YoneticiKaydet(Context.ConnectionId);
        await _motor.CihazKaydetVeyaGuncelleAsync(
            Context.ConnectionId,
            IstemciIpAl(),
            Environment.MachineName,
            "Yönetici / Admin Paneli",
            null,
            false,
            yoneticiMi: true);
    }

    public async Task<CanliAnalizDto> ProjeksiyonBaglan()
    {
        await _motor.CihazKaydetVeyaGuncelleAsync(
            Context.ConnectionId,
            IstemciIpAl(),
            Environment.MachineName,
            "Projeksiyon (2. Pencere)",
            null,
            false,
            yoneticiMi: true);
        return _motor.CanliAnalizGetir();
    }

    public async Task<object> TakimKatil(string takimAdi, string odaKodu)
    {
        var (basarili, mesaj) = await _motor.TakimKatilAsync(Context.ConnectionId, takimAdi, odaKodu);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public Task<SenkronDurumDto> GetSyncSnapshot(string? takimAdiVeyaKodu)
    {
        return Task.FromResult(_motor.GetSyncSnapshot(Context.ConnectionId, takimAdiVeyaKodu));
    }

    public Task<CanliAnalizDto> GetLiveAnalytics()
    {
        return Task.FromResult(_motor.CanliAnalizGetir());
    }

    public async Task<object> CevapGonder(int soruId, string secilenHarf)
    {
        var (basarili, mesaj) = await _motor.CevapGonderAsync(Context.ConnectionId, soruId, secilenHarf);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public async Task<string> YarismaOlustur()
    {
        return await _motor.YarismaOlusturAsync();
    }

    public async Task<object> SoruyuBaslat()
    {
        var (basarili, mesaj) = await _motor.SoruyuBaslatAsync();
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public Task SoruyuBitir()
    {
        return _motor.SoruyuBitirAsync();
    }

    public Task SonrakiSoru()
    {
        return _motor.SonrakiSoruAsync();
    }

    public Task YarismayiBitir()
    {
        return _motor.YarismayiBitirAsync();
    }

    public Task TakimAt(string takimKodu)
    {
        return _motor.TakimAtAsync(takimKodu);
    }

    public async Task<object> BelirliSoruyaGec(int hedefSiraNo)
    {
        var (basarili, mesaj) = await _motor.BelirliSoruyaGecAsync(hedefSiraNo);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public async Task<object> TuruSifirlaVeTekrarlat()
    {
        var (basarili, mesaj) = await _motor.TuruSifirlaVeTekrarlatAsync();
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public async Task<object> EkSureEkle(int ekSaniye)
    {
        var (basarili, mesaj) = await _motor.EkSureEkleAsync(ekSaniye);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public async Task<object> TakimPuaniDuzenle(string takimKodu, int deger, bool mutlakDegerMi)
    {
        var (basarili, mesaj) = await _motor.TakimPuaniDuzenleAsync(takimKodu, deger, mutlakDegerMi);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public async Task<object> TakimAdiDuzenle(string takimKodu, string yeniAd)
    {
        var (basarili, mesaj) = await _motor.TakimAdiDuzenleAsync(takimKodu, yeniAd);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public async Task<object> ManuelTakimEkle(string takimAdi)
    {
        var (basarili, mesaj) = await _motor.TakimKatilAsync(null, takimAdi, _motor.OdaKodu, true);
        return new { Basarili = basarili, Mesaj = mesaj };
    }

    public Task TumPuanlariSifirla()
    {
        return _motor.TumPuanlariSifirlaAsync();
    }

    public Task CanliDuyuruGonder(string? duyuruMetni)
    {
        return _motor.CanliDuyuruGonderAsync(duyuruMetni);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await _motor.BaglantiKoptuAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
