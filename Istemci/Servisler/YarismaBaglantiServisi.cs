using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;
using Ortak;

namespace Istemci.Servisler;

public class IslemSonucu
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
}

public class YarismaBaglantiServisi : IAsyncDisposable
{
    private HubConnection? _hub;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private string _tabanUrl = $"http://127.0.0.1:{Sabitler.SunucuPort}";
    private string? _aktifTakimAdi;
    private string _aktifEkranAdi = "Giriş Ekranı";
    private bool _kilitModunda;
    private bool _yoneticiMi;

    public string TabanUrl => _tabanUrl;
    public bool BagliMi => _hub?.State == HubConnectionState.Connected;

    public event Action<SenkronDurumDto>? DurumGuncellendi;
    public event Action<SoruDto>? SoruYayinlandi;
    public event Action<SoruSonucDto>? SoruSonuclandi;
    public event Action<int, int>? CevapSayisiGuncellendi;
    public event Action<CanliAnalizDto>? CanliAnalizGuncellendi;
    public event Action<List<TakimDurumDto>>? KatilimciListesiGuncellendi;
    public event Action<SistemAyarlariDto>? AyarlarGuncellendi;
    public event Action<string?>? CanliDuyuruGuncellendi;
    public event Action<List<BagliCihazDto>>? BagliCihazlarGuncellendi;
    public event Action<SistemLogDto>? YeniLogEklendi;
    public event Action<UzaktanKomutDto>? UzaktanKomutAlindi;
    public event Action<List<TakimDurumDto>>? YarismaBitti;
    public event Action? Atildiniz;
    public event Action<string>? BaglantiDurumuDegisti;

    public async Task ArkaPlanCihazBaglanAsync(string ip, int port)
    {
        var hedefTaban = $"http://{ip.Trim()}:{port}";
        if (_hub != null &&
            (_hub.State == HubConnectionState.Connected || _hub.State == HubConnectionState.Connecting) &&
            string.Equals(_tabanUrl, hedefTaban, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            await BaglanAsync(ip, port, false, null, "Giriş Ekranı");
        }
        catch
        {
        }
    }

    public async Task BaglanAsync(string ip, int port, bool yoneticiMi, string? takimAdi = null, string? aktifEkran = null)
    {
        var hedefTaban = $"http://{ip.Trim()}:{port}";
        _yoneticiMi = yoneticiMi;
        _aktifTakimAdi = takimAdi;
        if (!string.IsNullOrWhiteSpace(aktifEkran))
        {
            _aktifEkranAdi = aktifEkran;
        }
        else if (yoneticiMi)
        {
            _aktifEkranAdi = "Yönetici / Admin Paneli";
        }
        else if (!string.IsNullOrWhiteSpace(takimAdi))
        {
            _aktifEkranAdi = "Yarışmacı Ekranı";
        }

        if (_hub != null &&
            _hub.State == HubConnectionState.Connected &&
            string.Equals(_tabanUrl, hedefTaban, StringComparison.OrdinalIgnoreCase))
        {
            if (_yoneticiMi)
            {
                await _hub.InvokeAsync(HubMetotlari.YoneticiBaglan);
            }
            else
            {
                await CihazDurumBildirAsync(_aktifEkranAdi, _aktifTakimAdi, _kilitModunda);
            }
            return;
        }

        await BaglantiyiKapatAsync();
        _tabanUrl = hedefTaban;

        _hub = new HubConnectionBuilder()
            .WithUrl($"{_tabanUrl}{Sabitler.HubYolu}")
            .WithAutomaticReconnect(new[]
            {
                TimeSpan.Zero,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(2),
                TimeSpan.FromSeconds(5),
                TimeSpan.FromSeconds(5)
            })
            .Build();

        _hub.On<SenkronDurumDto>(HubOlaylari.DurumGuncellendi, d => DurumGuncellendi?.Invoke(d));
        _hub.On<SoruDto>(HubOlaylari.SoruYayinlandi, s => SoruYayinlandi?.Invoke(s));
        _hub.On<SoruSonucDto>(HubOlaylari.SoruSonuclandi, r => SoruSonuclandi?.Invoke(r));
        _hub.On<int, int>(HubOlaylari.CevapSayisiGuncellendi, (c, t) => CevapSayisiGuncellendi?.Invoke(c, t));
        _hub.On<CanliAnalizDto>(HubOlaylari.CanliAnalizGuncellendi, a => CanliAnalizGuncellendi?.Invoke(a));
        _hub.On<List<TakimDurumDto>>(HubOlaylari.KatilimciListesiGuncellendi, l => KatilimciListesiGuncellendi?.Invoke(l));
        _hub.On<string?>(HubOlaylari.CanliDuyuruGuncellendi, m => CanliDuyuruGuncellendi?.Invoke(m));
        _hub.On<List<BagliCihazDto>>(HubOlaylari.BagliCihazlarGuncellendi, l => BagliCihazlarGuncellendi?.Invoke(l));
        _hub.On<SistemLogDto>(HubOlaylari.YeniLogEklendi, log => YeniLogEklendi?.Invoke(log));
        _hub.On<UzaktanKomutDto>(HubOlaylari.UzaktanKomutAlindi, async komut =>
        {
            if (komut.KomutTipi == UzaktanKomutTipleri.PingYoklama)
            {
                try
                {
                    if (_hub?.State == HubConnectionState.Connected)
                    {
                        await _hub.InvokeAsync(HubMetotlari.PingYaniti);
                    }
                }
                catch
                {
                }
                return;
            }
            UzaktanKomutAlindi?.Invoke(komut);
        });
        _hub.On<SistemAyarlariDto>(HubOlaylari.AyarlarGuncellendi, ayar =>
        {
            TemaVeAyarServisi.Aktif.Uygula(ayar, _tabanUrl);
            AyarlarGuncellendi?.Invoke(ayar);
        });
        _hub.On<List<TakimDurumDto>>(HubOlaylari.YarismaBitti, l => YarismaBitti?.Invoke(l));
        _hub.On(HubOlaylari.Atildiniz, () => Atildiniz?.Invoke());

        _hub.Reconnecting += _ =>
        {
            BaglantiDurumuDegisti?.Invoke("Yeniden bağlanıyor...");
            return Task.CompletedTask;
        };

        _hub.Reconnected += async _ =>
        {
            BaglantiDurumuDegisti?.Invoke("Bağlı");
            try
            {
                if (_yoneticiMi)
                {
                    await _hub.InvokeAsync(HubMetotlari.YoneticiBaglan);
                }
                else
                {
                    await CihazDurumBildirAsync(_aktifEkranAdi, _aktifTakimAdi, _kilitModunda);
                }

                var snap = await GetSyncSnapshotAsync(_aktifTakimAdi);
                if (snap != null)
                {
                    DurumGuncellendi?.Invoke(snap);
                }

                var canli = await CanliAnalizGetirHubAsync();
                if (canli != null)
                {
                    CanliAnalizGuncellendi?.Invoke(canli);
                }
            }
            catch
            {
            }
        };

        _hub.Closed += _ =>
        {
            BaglantiDurumuDegisti?.Invoke("Bağlantı kesildi");
            return Task.CompletedTask;
        };

        await _hub.StartAsync();
        BaglantiDurumuDegisti?.Invoke("Bağlı");

        try
        {
            var ayar = await AyarlariGetirAsync();
            if (ayar != null)
            {
                TemaVeAyarServisi.Aktif.Uygula(ayar, _tabanUrl);
            }
        }
        catch
        {
        }

        if (_yoneticiMi)
        {
            await _hub.InvokeAsync(HubMetotlari.YoneticiBaglan);
        }
        else
        {
            await _hub.InvokeAsync(HubMetotlari.CihazKaydet, Environment.MachineName, _aktifEkranAdi, _aktifTakimAdi, _kilitModunda);
        }
    }

    public async Task CihazDurumBildirAsync(string aktifEkran, string? takimAdi, bool kilitModunda)
    {
        _aktifEkranAdi = aktifEkran;
        _aktifTakimAdi = takimAdi;
        _kilitModunda = kilitModunda;
        if (_hub?.State == HubConnectionState.Connected)
        {
            try
            {
                await _hub.InvokeAsync(HubMetotlari.CihazDurumGuncelle, Environment.MachineName, aktifEkran, takimAdi, kilitModunda);
            }
            catch
            {
            }
        }
    }

    public async Task<List<BagliCihazDto>> BagliCihazlariAlAsync()
    {
        if (_hub?.State != HubConnectionState.Connected) return new();
        return await _hub.InvokeAsync<List<BagliCihazDto>>(HubMetotlari.BagliCihazlariAl) ?? new();
    }

    public Task<IslemSonucu> UzaktanKomutGonderAsync(string? hedefConnectionId, UzaktanKomutDto komut) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.UzaktanKomutGonder, hedefConnectionId, komut);

    public async Task<List<SistemLogDto>> LoglariAlAsync()
    {
        if (_hub?.State != HubConnectionState.Connected) return new();
        return await _hub.InvokeAsync<List<SistemLogDto>>(HubMetotlari.LoglariAl) ?? new();
    }

    public Task LoglariTemizleAsync() =>
        _hub!.InvokeAsync(HubMetotlari.LoglariTemizle);

    public async Task<IslemSonucu> TakimKatilAsync(string takimAdi, string odaKodu)
    {
        _aktifTakimAdi = takimAdi;
        return await _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.TakimKatil, takimAdi, odaKodu);
    }

    public async Task<SenkronDurumDto?> GetSyncSnapshotAsync(string? takimAdi)
    {
        if (_hub == null) return null;
        return await _hub.InvokeAsync<SenkronDurumDto>(HubMetotlari.SenkronDurumAl, takimAdi);
    }

    public async Task<CanliAnalizDto?> CanliAnalizGetirHubAsync()
    {
        if (_hub == null || _hub.State != HubConnectionState.Connected) return null;
        return await _hub.InvokeAsync<CanliAnalizDto>(HubMetotlari.CanliAnalizAl);
    }

    public Task<IslemSonucu> CevapGonderAsync(int soruId, string harf) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.CevapGonder, soruId, harf);

    public Task<string> YarismaOlusturAsync() =>
        _hub!.InvokeAsync<string>(HubMetotlari.YarismaOlustur);

    public Task<IslemSonucu> SoruyuBaslatAsync() =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.SoruyuBaslat);

    public Task SoruyuBitirAsync() =>
        _hub!.InvokeAsync(HubMetotlari.SoruyuBitir);

    public Task SonrakiSoruAsync() =>
        _hub!.InvokeAsync(HubMetotlari.SonrakiSoru);

    public Task YarismayiBitirAsync() =>
        _hub!.InvokeAsync(HubMetotlari.YarismayiBitir);

    public Task TakimAtAsync(string takimKodu) =>
        _hub!.InvokeAsync(HubMetotlari.TakimAt, takimKodu);

    public Task<IslemSonucu> BelirliSoruyaGecAsync(int hedefSiraNo) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.BelirliSoruyaGec, hedefSiraNo);

    public Task<IslemSonucu> TuruSifirlaVeTekrarlatAsync() =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.TuruSifirlaVeTekrarlat);

    public Task<IslemSonucu> EkSureEkleAsync(int ekSaniye) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.EkSureEkle, ekSaniye);

    public Task<IslemSonucu> TakimPuaniDuzenleAsync(string takimKodu, int deger, bool mutlakDegerMi) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.TakimPuaniDuzenle, takimKodu, deger, mutlakDegerMi);

    public Task<IslemSonucu> TakimAdiDuzenleAsync(string takimKodu, string yeniAd) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.TakimAdiDuzenle, takimKodu, yeniAd);

    public Task<IslemSonucu> ManuelTakimEkleAsync(string takimAdi) =>
        _hub!.InvokeAsync<IslemSonucu>(HubMetotlari.ManuelTakimEkle, takimAdi);

    public Task TumPuanlariSifirlaAsync() =>
        _hub!.InvokeAsync(HubMetotlari.TumPuanlariSifirla);

    public Task CanliDuyuruGonderAsync(string? duyuruMetni) =>
        _hub!.InvokeAsync(HubMetotlari.CanliDuyuruGonder, duyuruMetni);

    public async Task<GirisDogrulamaSonucu?> GirisDogrulaAsync(string girilenKimlik, string? ozelTaban = null)
    {
        var taban = ozelTaban ?? _tabanUrl;
        var resp = await _http.PostAsJsonAsync($"{taban}/api/giris-dogrula", new GirisDogrulamaIstegi(girilenKimlik));
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<GirisDogrulamaSonucu>();
    }

    public async Task<List<YoneticiSoruDto>> SorulariGetirAsync() =>
        await _http.GetFromJsonAsync<List<YoneticiSoruDto>>($"{_tabanUrl}/api/sorular") ?? new();

    public async Task SoruKaydetAsync(SoruKaydetIstegi istek)
    {
        var resp = await _http.PostAsJsonAsync($"{_tabanUrl}/api/sorular", istek);
        resp.EnsureSuccessStatusCode();
    }

    public async Task SoruSilAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_tabanUrl}/api/sorular/{id}");
        resp.EnsureSuccessStatusCode();
    }

    public async Task TumSorulariSilAsync()
    {
        var resp = await _http.DeleteAsync($"{_tabanUrl}/api/sorular/tumu");
        resp.EnsureSuccessStatusCode();
    }

    public async Task SoruSiraDegistirAsync(int soruId, int yon)
    {
        var resp = await _http.PostAsJsonAsync($"{_tabanUrl}/api/sorular/sirala", new SoruSiraDegistirIstegi(soruId, yon));
        resp.EnsureSuccessStatusCode();
    }

    public async Task<string> GorselYukleAsync(string dosyaYolu)
    {
        using var form = new MultipartFormDataContent();
        await using var fs = File.OpenRead(dosyaYolu);
        form.Add(new StreamContent(fs), "dosya", Path.GetFileName(dosyaYolu));
        var resp = await _http.PostAsync($"{_tabanUrl}/api/gorsel-yukle", form);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        return json?["url"] ?? string.Empty;
    }

    public async Task<byte[]> OrnekExcelIndirAsync() =>
        await _http.GetByteArrayAsync($"{_tabanUrl}/api/excel/sablon");

    public async Task<int> ExcelIceAktarAsync(string dosyaYolu)
    {
        using var form = new MultipartFormDataContent();
        await using var fs = File.OpenRead(dosyaYolu);
        form.Add(new StreamContent(fs), "dosya", Path.GetFileName(dosyaYolu));
        var resp = await _http.PostAsync($"{_tabanUrl}/api/excel/ice-aktar", form);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        return json?["eklenen"] ?? 0;
    }

    public async Task<CanliAnalizDto?> AnalizGetirAsync() =>
        await _http.GetFromJsonAsync<CanliAnalizDto>($"{_tabanUrl}/api/analiz");

    public async Task<SistemAyarlariDto?> AyarlariGetirAsync(string? ozelTaban = null) =>
        await _http.GetFromJsonAsync<SistemAyarlariDto>($"{ozelTaban ?? _tabanUrl}/api/ayarlar");

    public async Task<SistemAyarlariDto?> AyarlariKaydetAsync(SistemAyarlariDto ayarlar)
    {
        var resp = await _http.PutAsJsonAsync($"{_tabanUrl}/api/ayarlar", ayarlar);
        resp.EnsureSuccessStatusCode();
        var guncel = await resp.Content.ReadFromJsonAsync<SistemAyarlariDto>();
        if (guncel != null)
        {
            TemaVeAyarServisi.Aktif.Uygula(guncel, _tabanUrl);
        }
        return guncel;
    }

    public async Task<SistemAyarlariDto?> AyarlariSifirlaAsync()
    {
        var resp = await _http.PostAsync($"{_tabanUrl}/api/ayarlar/sifirla", null);
        resp.EnsureSuccessStatusCode();
        var varsayilan = await resp.Content.ReadFromJsonAsync<SistemAyarlariDto>();
        if (varsayilan != null)
        {
            TemaVeAyarServisi.Aktif.Uygula(varsayilan, _tabanUrl);
        }
        return varsayilan;
    }

    public async Task<byte[]> ExcelRaporIndirAsync() =>
        await _http.GetByteArrayAsync($"{_tabanUrl}/api/excel/rapor");

    public string TamGorselUrl(string? goreliYol)
    {
        if (string.IsNullOrWhiteSpace(goreliYol)) return string.Empty;
        if (goreliYol.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return goreliYol;
        return $"{_tabanUrl}{goreliYol}";
    }

    public async Task BaglantiyiKapatAsync()
    {
        if (_hub != null)
        {
            await _hub.DisposeAsync();
            _hub = null;
        }
    }

    public ValueTask DisposeAsync() => new(BaglantiyiKapatAsync());
}
