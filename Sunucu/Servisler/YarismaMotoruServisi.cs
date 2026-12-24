using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Ortak;
using Ortak.Oop;
using Sunucu.Hublar;
using Sunucu.Veritabani;

namespace Sunucu.Servisler;

public class BagliCihazBellek
{
    public string ConnectionId { get; set; } = string.Empty;
    public string BilgisayarAdi { get; set; } = string.Empty;
    public string IpAdresi { get; set; } = string.Empty;
    public string AktifEkran { get; set; } = "Giriş Ekranı";
    public string? TakimAdi { get; set; }
    public bool KilitModunda { get; set; }
    public bool YoneticiVeyaAdminMi { get; set; }
    public DateTime BaglanmaZamani { get; set; } = DateTime.Now;
    public DateTime SonGorulmeZamani { get; set; } = DateTime.Now;
    public int SonPingMs { get; set; } = 1;
    public long SonPingGonderimTick { get; set; }
}

public class TakimBellek
{
    public int DbId { get; set; }
    public string TakimKodu { get; set; } = string.Empty;
    public string TakimAdi { get; set; } = string.Empty;
    public int ToplamPuan { get; set; }
    public int ManuelEkPuan { get; set; }
    public int DogruSayisi { get; set; }
    public int YanlisSayisi { get; set; }
    public int ArdisikDogru { get; set; }
    public int SonTurPuani { get; set; }
    public long ToplamTepkiMs { get; set; }
    public string? ConnectionId { get; set; }
}

public class CevapBellek
{
    public int SoruId { get; set; }
    public string TakimKodu { get; set; } = string.Empty;
    public string SecilenHarf { get; set; } = string.Empty;
    public bool DogruMu { get; set; }
    public long TepkiMs { get; set; }
    public int VerilenPuan { get; set; }
}

public class YarismaMotoruServisi
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KayitKuyruguServisi _kuyruk;
    private readonly IHubContext<YarismaHub> _hub;

    private readonly object _durumKilidi = new();
    private readonly ConcurrentDictionary<string, BagliCihazBellek> _cihazlar = new();
    private readonly ConcurrentDictionary<string, TakimBellek> _katilimcilar = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _baglantiToTakimKodu = new();
    private readonly ConcurrentDictionary<(int SoruId, string TakimKodu), CevapBellek> _cevaplar = new();
    private readonly HashSet<int> _puanlananSorular = new();
    private readonly List<SistemLogDto> _loglar = new();
    private long _logSayaci;

    private SistemAyarlariDto _ayarlar = SistemAyarlariDto.Varsayilan();
    private int _aktifOturumId;
    private string _odaKodu = string.Empty;
    private YarismaDurumu _durum = YarismaDurumu.Beklemede;
    private List<YoneticiSoruDto> _sorular = new();
    private int _aktifSoruIndex = -1;
    private long _soruBaslangicTick;
    private int _aktifTurEkSureSaniye;
    private string? _canliDuyuru;
    private CancellationTokenSource? _zamanlayiciCts;
    private CancellationTokenSource? _otoGecisCts;
    private List<SecenekDagilimiDto> _sonDagilim = new();
    private string? _yoneticiConnectionId;

    public YarismaMotoruServisi(
        IServiceScopeFactory scopeFactory,
        KayitKuyruguServisi kuyruk,
        IHubContext<YarismaHub> hub)
    {
        _scopeFactory = scopeFactory;
        _kuyruk = kuyruk;
        _hub = hub;
    }

    public string OdaKodu => _odaKodu;

    public SistemAyarlariDto AyarlariAl()
    {
        lock (_durumKilidi)
        {
            return _ayarlar;
        }
    }

    public void BaslangicAyarlariniYukle(SistemAyarlariDto ayarlar)
    {
        lock (_durumKilidi)
        {
            _ayarlar = ayarlar;
        }
    }

    public async Task AyarlariGuncelleVeYayinlaAsync(SistemAyarlariDto yeniAyarlar)
    {
        lock (_durumKilidi)
        {
            _ayarlar = yeniAyarlar;
        }

        await LogEkleAsync("AYAR", "Admin/Yönetici", $"Görünüm ve sistem ayarları tüm açık ekranlara uygulandı (Soru: {yeniAyarlar.SoruYaziBoyutu}pt, Projeksiyon: {yeniAyarlar.ProjeksiyonSoruYaziBoyutu}pt).");
        await _hub.Clients.All.SendAsync(HubOlaylari.AyarlarGuncellendi, yeniAyarlar);
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
    }

    public async Task LogEkleAsync(string kategori, string kaynak, string mesaj)
    {
        SistemLogDto yeniLog;
        lock (_durumKilidi)
        {
            _logSayaci++;
            yeniLog = new SistemLogDto(
                _logSayaci,
                DateTime.Now.ToString("HH:mm:ss"),
                kategori,
                kaynak,
                mesaj);
            _loglar.Insert(0, yeniLog);
            if (_loglar.Count > 500)
            {
                _loglar.RemoveAt(_loglar.Count - 1);
            }
        }

        try
        {
            var logDosya = Path.Combine(AppContext.BaseDirectory, "veri", "sistem_loglari.txt");
            await File.AppendAllTextAsync(logDosya, $"[{DateTime.Now:dd.MM.yyyy HH:mm:ss}] [{kategori}] ({kaynak}) {mesaj}{Environment.NewLine}");
        }
        catch
        {
        }

        await _hub.Clients.All.SendAsync(HubOlaylari.YeniLogEklendi, yeniLog);
    }

    public List<SistemLogDto> LoglariGetir()
    {
        lock (_durumKilidi)
        {
            return _loglar.ToList();
        }
    }

    public async Task LoglariTemizleAsync()
    {
        lock (_durumKilidi)
        {
            _loglar.Clear();
        }
        await LogEkleAsync("SİSTEM", "Admin", "Sistem log listesi temizlendi.");
    }

    public async Task CihazKaydetVeyaGuncelleAsync(
        string connectionId,
        string ipAdresi,
        string bilgisayarAdi,
        string aktifEkran,
        string? takimAdi,
        bool kilitModunda,
        bool yoneticiMi = false)
    {
        bool yeniCihaz = false;
        var cihaz = _cihazlar.GetOrAdd(connectionId, _ =>
        {
            yeniCihaz = true;
            return new BagliCihazBellek
            {
                ConnectionId = connectionId,
                BaglanmaZamani = DateTime.Now
            };
        });

        cihaz.IpAdresi = string.IsNullOrWhiteSpace(ipAdresi) ? "127.0.0.1" : ipAdresi;
        cihaz.BilgisayarAdi = string.IsNullOrWhiteSpace(bilgisayarAdi) ? "Bilinmeyen-PC" : bilgisayarAdi.Trim();
        cihaz.AktifEkran = string.IsNullOrWhiteSpace(aktifEkran) ? "Giriş Ekranı" : aktifEkran.Trim();
        cihaz.TakimAdi = string.IsNullOrWhiteSpace(takimAdi) ? cihaz.TakimAdi : takimAdi.Trim();
        if (aktifEkran == "Giriş Ekranı") cihaz.TakimAdi = null;
        cihaz.KilitModunda = kilitModunda;
        if (yoneticiMi) cihaz.YoneticiVeyaAdminMi = true;
        cihaz.SonGorulmeZamani = DateTime.Now;

        if (yeniCihaz)
        {
            await LogEkleAsync("BAĞLANTI", $"{cihaz.BilgisayarAdi} ({cihaz.IpAdresi})", $"Uygulama açıldı ve ağa bağlandı [{cihaz.AktifEkran}].");
        }

        await YayinlaBagliCihazlarAsync();
    }

    public async Task PingYanitiIsleAsync(string connectionId)
    {
        if (_cihazlar.TryGetValue(connectionId, out var cihaz))
        {
            cihaz.SonGorulmeZamani = DateTime.Now;
            if (cihaz.SonPingGonderimTick > 0)
            {
                cihaz.SonPingMs = Math.Max(1, (int)Stopwatch.GetElapsedTime(cihaz.SonPingGonderimTick).TotalMilliseconds);
            }
            await YayinlaBagliCihazlarAsync();
        }
    }

    public List<BagliCihazDto> BagliCihazlariGetir()
    {
        return _cihazlar.Values
            .OrderByDescending(c => !c.YoneticiVeyaAdminMi)
            .ThenBy(c => c.BilgisayarAdi)
            .Select(c => new BagliCihazDto(
                c.ConnectionId,
                c.BilgisayarAdi,
                c.IpAdresi,
                c.AktifEkran,
                c.TakimAdi,
                c.KilitModunda,
                c.BaglanmaZamani.ToString("HH:mm:ss"),
                c.SonGorulmeZamani.ToString("HH:mm:ss"),
                c.SonPingMs))
            .ToList();
    }

    public async Task<(bool Basarili, string Mesaj)> UzaktanKomutGonderAsync(string gonderenConnectionId, string? hedefConnectionId, UzaktanKomutDto komut)
    {
        if (string.IsNullOrWhiteSpace(_odaKodu) && komut.KomutTipi == UzaktanKomutTipleri.ZorlaOdayaSok)
        {
            await YarismaOlusturAsync();
        }

        if (komut.KomutTipi == UzaktanKomutTipleri.PingYoklama)
        {
            var simdi = Stopwatch.GetTimestamp();
            foreach (var c in _cihazlar.Values)
            {
                c.SonPingGonderimTick = simdi;
            }
            await _hub.Clients.All.SendAsync(HubOlaylari.UzaktanKomutAlindi, komut);
            await LogEkleAsync("YOKLAMA", "Admin", $"Ağdaki {_cihazlar.Count} cihaza anlık bağlantı (ping) yoklaması gönderildi.");
            return (true, $"{_cihazlar.Count} cihaza bağlantı yoklaması gönderildi.");
        }

        if (hedefConnectionId == "GIRIS_BEKLEYENLER" && komut.KomutTipi == UzaktanKomutTipleri.ZorlaOdayaSok)
        {
            var bekleyenler = _cihazlar.Values
                .Where(c => !c.YoneticiVeyaAdminMi &&
                            c.ConnectionId != gonderenConnectionId &&
                            string.IsNullOrWhiteSpace(c.TakimAdi) &&
                            !c.AktifEkran.Contains("Projeksiyon", StringComparison.OrdinalIgnoreCase) &&
                            !c.AktifEkran.Contains("Yönetici", StringComparison.OrdinalIgnoreCase) &&
                            !c.AktifEkran.Contains("Admin", StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.BilgisayarAdi)
                .ToList();

            if (bekleyenler.Count == 0)
            {
                return (false, "Giriş ekranında bekleyen boş bilgisayar bulunamadı.");
            }

            int sayac = _katilimcilar.Count + 1;
            foreach (var c in bekleyenler)
            {
                var otomatikAd = string.IsNullOrWhiteSpace(komut.Parametre1)
                    ? $"{c.BilgisayarAdi}"
                    : $"{komut.Parametre1.Trim()} {sayac}";
                sayac++;
                var ozelKomut = new UzaktanKomutDto(UzaktanKomutTipleri.ZorlaOdayaSok, otomatikAd, _odaKodu);
                await _hub.Clients.Client(c.ConnectionId).SendAsync(HubOlaylari.UzaktanKomutAlindi, ozelKomut);
            }

            await LogEkleAsync("KOMUT", "Admin", $"Girişte bekleyen {bekleyenler.Count} bilgisayar otomatik takım atanarak odaya sokuldu.");
            return (true, $"{bekleyenler.Count} bilgisayar otomatik olarak odaya sokuldu.");
        }

        if (string.IsNullOrWhiteSpace(hedefConnectionId) || hedefConnectionId == "TUMU")
        {
            var hedefler = _cihazlar.Values
                .Where(c => !c.YoneticiVeyaAdminMi &&
                            c.ConnectionId != gonderenConnectionId &&
                            !c.AktifEkran.Contains("Yönetici", StringComparison.OrdinalIgnoreCase) &&
                            !c.AktifEkran.Contains("Admin", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.ConnectionId)
                .ToList();

            if (hedefler.Count == 0)
            {
                return (false, "Komut gönderilecek bağlı yarışmacı bilgisayarı yok.");
            }

            await _hub.Clients.Clients(hedefler).SendAsync(HubOlaylari.UzaktanKomutAlindi, komut);
            await LogEkleAsync("KOMUT", "Admin", $"Tüm bilgisayarlara ({hedefler.Count} cihaz) '{komut.KomutTipi}' komutu gönderildi.");
            return (true, $"{hedefler.Count} bilgisayara komut uygulandı.");
        }

        if (!_cihazlar.TryGetValue(hedefConnectionId, out var tekCihaz))
        {
            return (false, "Seçili bilgisayar artık bağlı değil.");
        }

        var gonderilecek = komut.KomutTipi == UzaktanKomutTipleri.ZorlaOdayaSok
            ? new UzaktanKomutDto(
                UzaktanKomutTipleri.ZorlaOdayaSok,
                string.IsNullOrWhiteSpace(komut.Parametre1) ? tekCihaz.BilgisayarAdi : komut.Parametre1.Trim(),
                _odaKodu)
            : komut;

        await _hub.Clients.Client(hedefConnectionId).SendAsync(HubOlaylari.UzaktanKomutAlindi, gonderilecek);
        await LogEkleAsync("KOMUT", "Admin", $"'{tekCihaz.BilgisayarAdi}' bilgisayarına '{komut.KomutTipi}' komutu gönderildi.");
        return (true, $"'{tekCihaz.BilgisayarAdi}' bilgisayarına komut gönderildi.");
    }

    private Task YayinlaBagliCihazlarAsync()
    {
        return _hub.Clients.All.SendAsync(HubOlaylari.BagliCihazlarGuncellendi, BagliCihazlariGetir());
    }

    public void YoneticiKaydet(string connectionId)
    {
        _yoneticiConnectionId = connectionId;
    }

    public static string TakimKoduUret(string takimAdi) => MetinYardimcisi.TakimKoduUret(takimAdi);

    public async Task SorulariBellekteTazeleAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<YarismaDbContext>();
        var qs = await db.Questions
            .Include(q => q.Options)
            .OrderBy(q => q.OrderIndex)
            .ThenBy(q => q.Id)
            .ToListAsync();

        var guncel = qs.Select((q, idx) =>
        {
            var opts = q.Options.OrderBy(o => o.Letter).ToList();
            var dogru = opts.FirstOrDefault(o => o.IsCorrect)?.Letter ?? "A";
            return new YoneticiSoruDto(
                q.Id,
                idx + 1,
                q.Text,
                q.ImagePath,
                q.DurationSeconds,
                q.BasePoints,
                dogru,
                opts.Select(o => new SecenekDto(o.Id, o.Letter, o.Text)).ToList()
            );
        }).ToList();

        lock (_durumKilidi)
        {
            if (_durum == YarismaDurumu.Beklemede && _aktifSoruIndex < 0)
            {
                _sorular = guncel;
            }
        }
        await YayinlaCanliAnalizAsync();
    }

    public async Task<string> YarismaOlusturAsync()
    {
        List<YoneticiSoruDto> yuklenenSorular;
        int kodUzunlugu;
        lock (_durumKilidi)
        {
            kodUzunlugu = Math.Clamp(_ayarlar.OdaKoduUzunlugu, 4, 8);
        }

        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YarismaDbContext>();
            var qs = await db.Questions
                .Include(q => q.Options)
                .OrderBy(q => q.OrderIndex)
                .ThenBy(q => q.Id)
                .ToListAsync();

            yuklenenSorular = qs.Select((q, idx) =>
            {
                var opts = q.Options.OrderBy(o => o.Letter).ToList();
                var dogru = opts.FirstOrDefault(o => o.IsCorrect)?.Letter ?? "A";
                return new YoneticiSoruDto(
                    q.Id,
                    idx + 1,
                    q.Text,
                    q.ImagePath,
                    q.DurationSeconds,
                    q.BasePoints,
                    dogru,
                    opts.Select(o => new SecenekDto(o.Id, o.Letter, o.Text)).ToList()
                );
            }).ToList();

            var kod = RastgeleOdaKodu(kodUzunlugu);
            var oturum = new QuizSession
            {
                OdaKodu = kod,
                OlusturulmaUtc = DateTime.UtcNow,
                Durum = (int)YarismaDurumu.Beklemede
            };
            db.QuizSessions.Add(oturum);
            await db.SaveChangesAsync();

            lock (_durumKilidi)
            {
                _zamanlayiciCts?.Cancel();
                _otoGecisCts?.Cancel();
                _aktifOturumId = oturum.Id;
                _odaKodu = kod;
                _durum = YarismaDurumu.Beklemede;
                _sorular = yuklenenSorular;
                _aktifSoruIndex = -1;
                _aktifTurEkSureSaniye = 0;
                _canliDuyuru = null;
                _sonDagilim = new();
                _katilimcilar.Clear();
                _baglantiToTakimKodu.Clear();
                _cevaplar.Clear();
                _puanlananSorular.Clear();
            }
        }

        await LogEkleAsync("ODA", "Yönetici", $"Yeni yarışma odası açıldı: {_odaKodu} ({_sorular.Count} soru).");
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
        return _odaKodu;
    }

    public async Task<(bool Basarili, string Mesaj)> TakimKatilAsync(
        string? connectionId,
        string takimAdi,
        string odaKodu,
        bool yoneticiManuelEkledi = false)
    {
        var temizAd = Regex.Replace((takimAdi ?? string.Empty).Trim(), @"\s+", " ");
        var takimKodu = TakimKoduUret(temizAd);
        odaKodu = (odaKodu ?? string.Empty).Trim().ToUpperInvariant();

        if (string.IsNullOrEmpty(temizAd))
        {
            return (false, "Takım Adı boş olamaz.");
        }

        if (!yoneticiManuelEkledi &&
            (string.IsNullOrEmpty(_odaKodu) || !string.Equals(_odaKodu, odaKodu, StringComparison.OrdinalIgnoreCase)))
        {
            return (false, "Oda kodu geçersiz veya aktif yarışma yok.");
        }

        SistemAyarlariDto ayar;
        YarismaDurumu durum;
        int aktifIdx;
        lock (_durumKilidi)
        {
            ayar = _ayarlar;
            durum = _durum;
            aktifIdx = _aktifSoruIndex;
        }

        if (durum == YarismaDurumu.Tamamlandi)
        {
            return (false, "Bu yarışma tamamlandı.");
        }

        var mevcut = _katilimcilar.GetValueOrDefault(takimKodu);
        if (mevcut == null)
        {
            if (!yoneticiManuelEkledi && !ayar.TakimGirisiAcik)
            {
                return (false, string.IsNullOrWhiteSpace(ayar.GirisKilitMesaji)
                    ? "Takım girişleri şu anda yönetici tarafından kilitlenmiştir."
                    : ayar.GirisKilitMesaji);
            }

            if (!yoneticiManuelEkledi && !ayar.GecKatilimaIzinVer && (durum != YarismaDurumu.Beklemede || aktifIdx >= 0))
            {
                return (false, "Yarışma başladıktan sonra yeni takım katılımı kapalıdır.");
            }

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<YarismaDbContext>();
            var dbKat = await db.TeamParticipants
                .FirstOrDefaultAsync(p => p.QuizSessionId == _aktifOturumId && p.TeamCode == takimKodu);

            if (dbKat == null)
            {
                dbKat = new TeamParticipant
                {
                    QuizSessionId = _aktifOturumId,
                    TeamCode = takimKodu,
                    TeamName = temizAd,
                    JoinedAtUtc = DateTime.UtcNow
                };
                db.TeamParticipants.Add(dbKat);
                await db.SaveChangesAsync();
            }

            mevcut = new TakimBellek
            {
                DbId = dbKat.Id,
                TakimKodu = takimKodu,
                TakimAdi = temizAd,
                ToplamPuan = dbKat.TotalPoints,
                DogruSayisi = dbKat.CorrectCount,
                YanlisSayisi = dbKat.WrongCount,
                ToplamTepkiMs = dbKat.TotalReactionMs,
                ConnectionId = connectionId
            };
            _katilimcilar[takimKodu] = mevcut;
        }
        else if (!string.IsNullOrWhiteSpace(connectionId))
        {
            if (!string.IsNullOrEmpty(mevcut.ConnectionId) && mevcut.ConnectionId != connectionId)
            {
                _baglantiToTakimKodu.TryRemove(mevcut.ConnectionId, out _);
            }
            mevcut.TakimAdi = temizAd;
            mevcut.ConnectionId = connectionId;
        }

        if (!string.IsNullOrWhiteSpace(connectionId))
        {
            _baglantiToTakimKodu[connectionId] = takimKodu;
            if (_cihazlar.TryGetValue(connectionId, out var c))
            {
                c.TakimAdi = temizAd;
                c.AktifEkran = "Yarışmacı (Lobide/Turda)";
                c.SonGorulmeZamani = DateTime.Now;
            }
        }

        await LogEkleAsync("TAKIM", temizAd, $"Odaya katıldı (Oda: {_odaKodu}).");
        await _hub.Clients.All.SendAsync(HubOlaylari.KatilimciListesiGuncellendi, SiralamaListesiGetir());
        await YayinlaBagliCihazlarAsync();
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
        return (true, "Katılım başarılı.");
    }

    public async Task BaglantiKoptuAsync(string connectionId)
    {
        if (_yoneticiConnectionId == connectionId)
        {
            _yoneticiConnectionId = null;
        }

        if (_cihazlar.TryRemove(connectionId, out var c))
        {
            await LogEkleAsync("BAĞLANTI", $"{c.BilgisayarAdi} ({c.IpAdresi})", $"Bağlantı kesildi {(string.IsNullOrEmpty(c.TakimAdi) ? "" : $"[{c.TakimAdi}]")}.");
            await YayinlaBagliCihazlarAsync();
        }

        if (_baglantiToTakimKodu.TryRemove(connectionId, out var takimKodu))
        {
            if (_katilimcilar.TryGetValue(takimKodu, out var kat) && kat.ConnectionId == connectionId)
            {
                kat.ConnectionId = null;
                await _hub.Clients.All.SendAsync(HubOlaylari.KatilimciListesiGuncellendi, SiralamaListesiGetir());
                await YayinlaCanliAnalizAsync();
            }
        }
    }

    public async Task TakimAtAsync(string takimKodu)
    {
        var anahtar = TakimKoduUret(takimKodu);
        if (_katilimcilar.TryRemove(anahtar, out var kat))
        {
            if (!string.IsNullOrEmpty(kat.ConnectionId))
            {
                _baglantiToTakimKodu.TryRemove(kat.ConnectionId, out _);
                await _hub.Clients.Client(kat.ConnectionId).SendAsync(HubOlaylari.Atildiniz);
            }
            await _hub.Clients.All.SendAsync(HubOlaylari.KatilimciListesiGuncellendi, SiralamaListesiGetir());
            await YayinlaDurumAsync();
            await YayinlaCanliAnalizAsync();
        }
    }

    // --- CANLI MÜDAHALE (GOD-MODE) METOTLARI ---

    public async Task<(bool Basarili, string Mesaj)> TakimPuaniDuzenleAsync(string takimKodu, int deger, bool mutlakDegerMi)
    {
        var anahtar = TakimKoduUret(takimKodu);
        if (!_katilimcilar.TryGetValue(anahtar, out var kat))
        {
            return (false, "Takım bulunamadı.");
        }

        int yeniPuan;
        lock (_durumKilidi)
        {
            if (mutlakDegerMi)
            {
                yeniPuan = _ayarlar.EksiPuanaIzinVer ? deger : Math.Max(0, deger);
            }
            else
            {
                var aday = kat.ToplamPuan + deger;
                yeniPuan = _ayarlar.EksiPuanaIzinVer ? aday : Math.Max(0, aday);
            }

            kat.ManuelEkPuan += (yeniPuan - kat.ToplamPuan);
            kat.ToplamPuan = yeniPuan;
        }

        var dbId = kat.DbId;
        _kuyruk.Ekle(async db =>
        {
            var p = await db.TeamParticipants.FindAsync(dbId);
            if (p != null)
            {
                p.TotalPoints = yeniPuan;
                await db.SaveChangesAsync();
            }
        });

        await _hub.Clients.All.SendAsync(HubOlaylari.KatilimciListesiGuncellendi, SiralamaListesiGetir());
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
        return (true, $"{kat.TakimAdi} puanı {yeniPuan} olarak güncellendi.");
    }

    public async Task<(bool Basarili, string Mesaj)> TakimAdiDuzenleAsync(string takimKodu, string yeniAd)
    {
        var temizYeni = Regex.Replace((yeniAd ?? string.Empty).Trim(), @"\s+", " ");
        if (string.IsNullOrEmpty(temizYeni))
        {
            return (false, "Yeni takım adı boş olamaz.");
        }

        var eskiAnahtar = TakimKoduUret(takimKodu);
        if (!_katilimcilar.TryGetValue(eskiAnahtar, out var kat))
        {
            return (false, "Takım bulunamadı.");
        }

        kat.TakimAdi = temizYeni;
        var dbId = kat.DbId;
        _kuyruk.Ekle(async db =>
        {
            var p = await db.TeamParticipants.FindAsync(dbId);
            if (p != null)
            {
                p.TeamName = temizYeni;
                await db.SaveChangesAsync();
            }
        });

        await _hub.Clients.All.SendAsync(HubOlaylari.KatilimciListesiGuncellendi, SiralamaListesiGetir());
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
        return (true, $"Takım adı '{temizYeni}' olarak güncellendi.");
    }

    public async Task TumPuanlariSifirlaAsync()
    {
        int oturumId;
        lock (_durumKilidi)
        {
            _zamanlayiciCts?.Cancel();
            _otoGecisCts?.Cancel();
            _durum = YarismaDurumu.Beklemede;
            _aktifSoruIndex = -1;
            _aktifTurEkSureSaniye = 0;
            _sonDagilim = new();
            _cevaplar.Clear();
            _puanlananSorular.Clear();
            oturumId = _aktifOturumId;

            foreach (var kat in _katilimcilar.Values)
            {
                kat.ToplamPuan = 0;
                kat.ManuelEkPuan = 0;
                kat.DogruSayisi = 0;
                kat.YanlisSayisi = 0;
                kat.ArdisikDogru = 0;
                kat.SonTurPuani = 0;
                kat.ToplamTepkiMs = 0;
            }
        }

        _kuyruk.Ekle(async db =>
        {
            var cvplar = await db.AnswerRecords.Where(a => a.QuizSessionId == oturumId).ToListAsync();
            db.AnswerRecords.RemoveRange(cvplar);
            var katlar = await db.TeamParticipants.Where(p => p.QuizSessionId == oturumId).ToListAsync();
            foreach (var p in katlar)
            {
                p.TotalPoints = 0;
                p.CorrectCount = 0;
                p.WrongCount = 0;
                p.TotalReactionMs = 0;
            }
            await db.SaveChangesAsync();
        });

        await _hub.Clients.All.SendAsync(HubOlaylari.KatilimciListesiGuncellendi, SiralamaListesiGetir());
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
    }

    public async Task<(bool Basarili, string Mesaj)> EkSureEkleAsync(int ekSaniye)
    {
        if (ekSaniye <= 0) return (false, "Ek süre pozitif olmalıdır.");

        CancellationTokenSource yeniCts;
        int kalanToplamMs;
        int soruIndex;

        lock (_durumKilidi)
        {
            if (_durum != YarismaDurumu.SoruAcik || _aktifSoruIndex < 0 || _aktifSoruIndex >= _sorular.Count)
            {
                return (false, "Ek süre yalnızca aktif açık bir tur varken eklenebilir.");
            }

            _aktifTurEkSureSaniye += ekSaniye;
            var soru = _sorular[_aktifSoruIndex];
            var toplamSureMs = (soru.SureSaniye + _aktifTurEkSureSaniye) * 1000L;
            var gecenMs = (long)Stopwatch.GetElapsedTime(_soruBaslangicTick).TotalMilliseconds;
            var tolerans = Math.Clamp(_ayarlar.AgGecikmeToleransiMs, 0, 2000);
            kalanToplamMs = (int)Math.Max(500, (toplamSureMs - gecenMs) + tolerans);
            soruIndex = _aktifSoruIndex;

            _zamanlayiciCts?.Cancel();
            yeniCts = new CancellationTokenSource();
            _zamanlayiciCts = yeniCts;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(kalanToplamMs, yeniCts.Token);
                await SoruyuBitirAsync(soruIndex);
            }
            catch (TaskCanceledException)
            {
            }
        });

        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
        return (true, $"Aktif tura +{ekSaniye} saniye eklendi.");
    }

    public async Task<(bool Basarili, string Mesaj)> BelirliSoruyaGecAsync(int hedefSiraNo)
    {
        int hedefIndex = hedefSiraNo - 1;
        bool onceBitir = false;
        int mevcutIdx;

        lock (_durumKilidi)
        {
            if (_sorular.Count == 0) return (false, "Soru havuzu boş.");
            if (hedefIndex < 0 || hedefIndex >= _sorular.Count)
            {
                return (false, $"Geçersiz tur numarası (1 - {_sorular.Count}).");
            }

            _otoGecisCts?.Cancel();
            mevcutIdx = _aktifSoruIndex;
            if (_durum == YarismaDurumu.SoruAcik)
            {
                onceBitir = true;
            }
        }

        if (onceBitir)
        {
            await SoruyuBitirAsync(mevcutIdx);
        }

        lock (_durumKilidi)
        {
            _aktifSoruIndex = hedefIndex;
        }

        return await SoruyuBaslatAsync();
    }

    public async Task<(bool Basarili, string Mesaj)> TuruSifirlaVeTekrarlatAsync()
    {
        int soruId;
        int oturumId;
        lock (_durumKilidi)
        {
            if (_aktifSoruIndex < 0 || _aktifSoruIndex >= _sorular.Count)
            {
                return (false, "Tekrarlatılacak aktif bir tur yok.");
            }

            _zamanlayiciCts?.Cancel();
            _otoGecisCts?.Cancel();

            var soru = _sorular[_aktifSoruIndex];
            soruId = soru.Id;
            oturumId = _aktifOturumId;
            bool puanlanmisti = _puanlananSorular.Remove(soruId);

            foreach (var kat in _katilimcilar.Values)
            {
                if (_cevaplar.TryRemove((soruId, kat.TakimKodu), out var eskiCvp) && puanlanmisti)
                {
                    kat.ToplamPuan = _ayarlar.EksiPuanaIzinVer
                        ? kat.ToplamPuan - eskiCvp.VerilenPuan
                        : Math.Max(0, kat.ToplamPuan - eskiCvp.VerilenPuan);
                    if (eskiCvp.DogruMu) kat.DogruSayisi = Math.Max(0, kat.DogruSayisi - 1);
                    else kat.YanlisSayisi = Math.Max(0, kat.YanlisSayisi - 1);
                    kat.ToplamTepkiMs = Math.Max(0, kat.ToplamTepkiMs - eskiCvp.TepkiMs);
                }
                kat.SonTurPuani = 0;
            }
        }

        _kuyruk.Ekle(async db =>
        {
            var silinecek = await db.AnswerRecords
                .Where(a => a.QuizSessionId == oturumId && a.QuestionId == soruId)
                .ToListAsync();
            if (silinecek.Count > 0)
            {
                db.AnswerRecords.RemoveRange(silinecek);
                await db.SaveChangesAsync();
            }
        });

        return await SoruyuBaslatAsync();
    }

    public async Task CanliDuyuruGonderAsync(string? duyuruMetni)
    {
        var temiz = string.IsNullOrWhiteSpace(duyuruMetni) ? null : duyuruMetni.Trim();
        lock (_durumKilidi)
        {
            _canliDuyuru = temiz;
        }

        await _hub.Clients.All.SendAsync(HubOlaylari.CanliDuyuruGuncellendi, temiz);
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
    }

    // --- STANDART TUR AKIŞ METOTLARI ---

    public async Task<(bool Basarili, string Mesaj)> SoruyuBaslatAsync()
    {
        YoneticiSoruDto? seciliSoru;
        CancellationTokenSource cts;
        int soruIndex;
        int toleransMs;

        lock (_durumKilidi)
        {
            if (_sorular.Count == 0)
            {
                return (false, "Yarışmada hiç soru yok. Önce soru ekleyin.");
            }

            if (_aktifSoruIndex < 0)
            {
                _aktifSoruIndex = 0;
            }

            if (_aktifSoruIndex >= _sorular.Count)
            {
                return (false, "Tüm sorular tamamlandı.");
            }

            _otoGecisCts?.Cancel();
            _zamanlayiciCts?.Cancel();
            cts = new CancellationTokenSource();
            _zamanlayiciCts = cts;
            _durum = YarismaDurumu.SoruAcik;
            _soruBaslangicTick = Stopwatch.GetTimestamp();
            _aktifTurEkSureSaniye = 0;
            _sonDagilim = new();
            seciliSoru = _sorular[_aktifSoruIndex];
            soruIndex = _aktifSoruIndex;
            toleransMs = Math.Clamp(_ayarlar.AgGecikmeToleransiMs, 0, 2000);

            foreach (var k in _katilimcilar.Values)
            {
                k.SonTurPuani = 0;
            }
        }

        var istemciSoru = IstemciSoruDonustur(seciliSoru, 0);
        await LogEkleAsync("YARIŞMA", $"Tur #{seciliSoru.SiraNo}", $"Soru başlatıldı ({seciliSoru.SureSaniye} sn, {seciliSoru.TemelPuan} puan).");
        await _hub.Clients.All.SendAsync(HubOlaylari.SoruYayinlandi, istemciSoru);
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();

        _ = Task.Run(async () =>
        {
            try
            {
                var toplamBeklemeMs = (seciliSoru.SureSaniye * 1000) + toleransMs;
                await Task.Delay(toplamBeklemeMs, cts.Token);
                await SoruyuBitirAsync(soruIndex);
            }
            catch (TaskCanceledException)
            {
            }
        });

        return (true, "Soru başlatıldı.");
    }

    public async Task SoruyuBitirAsync(int? beklenenIndex = null)
    {
        YoneticiSoruDto? soru;
        SistemAyarlariDto ayar;
        int oturumId;
        bool yeniPuanlandi = false;
        int aktifIdx;
        int ekSure;

        lock (_durumKilidi)
        {
            if (_durum != YarismaDurumu.SoruAcik)
            {
                return;
            }
            if (beklenenIndex.HasValue && beklenenIndex.Value != _aktifSoruIndex)
            {
                return;
            }

            _zamanlayiciCts?.Cancel();
            _durum = YarismaDurumu.SoruKapandi;
            ayar = _ayarlar;
            oturumId = _aktifOturumId;
            aktifIdx = _aktifSoruIndex;
            ekSure = _aktifTurEkSureSaniye;
            soru = (_aktifSoruIndex >= 0 && _aktifSoruIndex < _sorular.Count)
                ? _sorular[_aktifSoruIndex]
                : null;

            if (soru != null && _puanlananSorular.Add(soru.Id))
            {
                yeniPuanlandi = true;
                TurPuanlariniHesapla(soru, ekSure, ayar);
            }
        }

        if (soru == null)
        {
            return;
        }

        if (yeniPuanlandi)
        {
            TurKayitlariniKuyrugaEkle(oturumId, soru.Id);
        }

        var harfler = new[] { "A", "B", "C", "D", "E" };
        var soruCevaplari = _cevaplar.Values.Where(c => c.SoruId == soru.Id).ToList();
        var dagilim = harfler.Select(h =>
            new SecenekDagilimiDto(h, soruCevaplari.Count(c => c.SecilenHarf == h))).ToList();

        _sonDagilim = dagilim;
        var sonuc = new SoruSonucDto(soru.Id, soru.DogruHarf, dagilim, SiralamaListesiGetir());
        await LogEkleAsync("YARIŞMA", $"Tur #{soru.SiraNo}", $"Tur sona erdi. Doğru Şık: {soru.DogruHarf} ({soruCevaplari.Count} takım yanıtladı).");
        await _hub.Clients.All.SendAsync(HubOlaylari.SoruSonuclandi, sonuc);
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();

        if (ayar.OtomatikSonrakiSoruyaGec)
        {
            CancellationTokenSource otoCts;
            lock (_durumKilidi)
            {
                _otoGecisCts?.Cancel();
                otoCts = new CancellationTokenSource();
                _otoGecisCts = otoCts;
            }

            var beklemeSn = Math.Clamp(ayar.OtomatikGecisBeklemeSaniye, 2, 60);
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(beklemeSn * 1000, otoCts.Token);
                    bool halaAyniTur;
                    lock (_durumKilidi)
                    {
                        halaAyniTur = _durum == YarismaDurumu.SoruKapandi && _aktifSoruIndex == aktifIdx;
                    }
                    if (halaAyniTur)
                    {
                        await SonrakiSoruAsync();
                    }
                }
                catch (TaskCanceledException)
                {
                }
            });
        }
    }

    private void TurPuanlariniHesapla(YoneticiSoruDto soru, int ekSureSn, SistemAyarlariDto ayar)
    {
        // OOP Polimorfizm: Fabrika deseni ile aktif IPuanlamaStratejisi nesnesini oluştur
        IPuanlamaStratejisi strateji = PuanlamaStratejiFabrikasi.Olustur(ayar.PuanlamaStratejiKodu);
        int toplamSure = soru.SureSaniye + ekSureSn;

        foreach (var kat in _katilimcilar.Values)
        {
            if (_cevaplar.TryGetValue((soru.Id, kat.TakimKodu), out var cvp))
            {
                bool dogruMu = string.Equals(cvp.SecilenHarf, soru.DogruHarf, StringComparison.OrdinalIgnoreCase);
                cvp.DogruMu = dogruMu;

                if (dogruMu)
                {
                    kat.ArdisikDogru++;
                }
                else
                {
                    kat.ArdisikDogru = 0;
                }

                int puanDegisimi = strateji.PuanHesapla(
                    soru.TemelPuan,
                    toplamSure,
                    cvp.TepkiMs,
                    dogruMu,
                    kat.ArdisikDogru,
                    ayar);

                cvp.VerilenPuan = puanDegisimi;
                var adayPuan = kat.ToplamPuan + puanDegisimi;
                kat.ToplamPuan = ayar.EksiPuanaIzinVer ? adayPuan : Math.Max(0, adayPuan);

                if (dogruMu) kat.DogruSayisi++;
                else kat.YanlisSayisi++;

                kat.ToplamTepkiMs += cvp.TepkiMs;
                kat.SonTurPuani = puanDegisimi;
            }
            else
            {
                kat.ArdisikDogru = 0;
                kat.SonTurPuani = 0;
            }
        }
    }

    private void TurKayitlariniKuyrugaEkle(int oturumId, int soruId)
    {
        var cevapSnapshotlari = new List<(int KatDbId, string Harf, bool DogruMu, long TepkiMs, int VerilenPuan, int ToplamPuan, int DogruSayisi, int YanlisSayisi, long ToplamTepki)>();

        foreach (var kat in _katilimcilar.Values)
        {
            if (_cevaplar.TryGetValue((soruId, kat.TakimKodu), out var cvp))
            {
                cevapSnapshotlari.Add((
                    kat.DbId,
                    cvp.SecilenHarf,
                    cvp.DogruMu,
                    cvp.TepkiMs,
                    cvp.VerilenPuan,
                    kat.ToplamPuan,
                    kat.DogruSayisi,
                    kat.YanlisSayisi,
                    kat.ToplamTepkiMs));
            }
        }

        if (cevapSnapshotlari.Count == 0) return;

        _kuyruk.Ekle(async db =>
        {
            foreach (var item in cevapSnapshotlari)
            {
                var mevcutKayit = await db.AnswerRecords
                    .FirstOrDefaultAsync(a => a.QuestionId == soruId && a.TeamParticipantId == item.KatDbId);

                if (mevcutKayit == null)
                {
                    db.AnswerRecords.Add(new AnswerRecord
                    {
                        QuizSessionId = oturumId,
                        QuestionId = soruId,
                        TeamParticipantId = item.KatDbId,
                        SelectedLetter = item.Harf,
                        IsCorrect = item.DogruMu,
                        ReactionTimeMs = item.TepkiMs,
                        AwardedPoints = item.VerilenPuan,
                        SubmittedAtUtc = DateTime.UtcNow
                    });
                }
                else
                {
                    mevcutKayit.SelectedLetter = item.Harf;
                    mevcutKayit.IsCorrect = item.DogruMu;
                    mevcutKayit.ReactionTimeMs = item.TepkiMs;
                    mevcutKayit.AwardedPoints = item.VerilenPuan;
                    mevcutKayit.SubmittedAtUtc = DateTime.UtcNow;
                }

                var p = await db.TeamParticipants.FindAsync(item.KatDbId);
                if (p != null)
                {
                    p.TotalPoints = item.ToplamPuan;
                    p.CorrectCount = item.DogruSayisi;
                    p.WrongCount = item.YanlisSayisi;
                    p.TotalReactionMs = item.ToplamTepki;
                }
            }

            await db.SaveChangesAsync();
        });
    }

    public async Task SonrakiSoruAsync()
    {
        bool bittiMi = false;
        bool onceBitir = false;
        int mevcutIdx;

        lock (_durumKilidi)
        {
            _otoGecisCts?.Cancel();
            _zamanlayiciCts?.Cancel();
            mevcutIdx = _aktifSoruIndex;
            if (_durum == YarismaDurumu.SoruAcik)
            {
                onceBitir = true;
            }
        }

        if (onceBitir)
        {
            await SoruyuBitirAsync(mevcutIdx);
        }

        lock (_durumKilidi)
        {
            _otoGecisCts?.Cancel();
            _aktifSoruIndex++;
            if (_aktifSoruIndex >= _sorular.Count)
            {
                bittiMi = true;
            }
        }

        if (bittiMi)
        {
            await YarismayiBitirAsync();
        }
        else
        {
            await SoruyuBaslatAsync();
        }
    }

    public async Task YarismayiBitirAsync()
    {
        bool onceBitir = false;
        int mevcutIdx;
        lock (_durumKilidi)
        {
            _otoGecisCts?.Cancel();
            mevcutIdx = _aktifSoruIndex;
            if (_durum == YarismaDurumu.SoruAcik)
            {
                onceBitir = true;
            }
        }

        if (onceBitir)
        {
            await SoruyuBitirAsync(mevcutIdx);
        }

        int oturumId;
        lock (_durumKilidi)
        {
            _otoGecisCts?.Cancel();
            _zamanlayiciCts?.Cancel();
            _durum = YarismaDurumu.Tamamlandi;
            oturumId = _aktifOturumId;
        }

        _kuyruk.Ekle(async db =>
        {
            var oturum = await db.QuizSessions.FindAsync(oturumId);
            if (oturum != null)
            {
                oturum.Durum = (int)YarismaDurumu.Tamamlandi;
                await db.SaveChangesAsync();
            }
        });

        await _hub.Clients.All.SendAsync(HubOlaylari.YarismaBitti, SiralamaListesiGetir());
        await YayinlaDurumAsync();
        await YayinlaCanliAnalizAsync();
    }

    public async Task<(bool Basarili, string Mesaj)> CevapGonderAsync(
        string connectionId,
        int soruId,
        string secilenHarf)
    {
        if (!_baglantiToTakimKodu.TryGetValue(connectionId, out var takimKodu) ||
            !_katilimcilar.TryGetValue(takimKodu, out _))
        {
            return (false, "Takım kaydı bulunamadı. Lütfen yeniden bağlanın.");
        }

        YoneticiSoruDto? soru;
        long tepkiMs;
        SistemAyarlariDto ayar;
        int aktifIndex;

        lock (_durumKilidi)
        {
            ayar = _ayarlar;
            if (_durum != YarismaDurumu.SoruAcik)
            {
                return (false, "Soru şu anda cevaplamaya açık değil.");
            }
            if (_aktifSoruIndex < 0 || _aktifSoruIndex >= _sorular.Count)
            {
                return (false, "Aktif soru yok.");
            }
            aktifIndex = _aktifSoruIndex;
            soru = _sorular[_aktifSoruIndex];
            if (soru.Id != soruId)
            {
                return (false, "Soru süresi doldu veya değişti.");
            }

            var toplamSureSn = soru.SureSaniye + _aktifTurEkSureSaniye;
            var hamTepkiMs = (long)Stopwatch.GetElapsedTime(_soruBaslangicTick).TotalMilliseconds;
            var maksMs = (toplamSureSn * 1000L) + Math.Clamp(ayar.AgGecikmeToleransiMs, 0, 2000);
            if (hamTepkiMs > maksMs)
            {
                return (false, "Süre doldu.");
            }

            tepkiMs = Math.Clamp(hamTepkiMs, 0, toplamSureSn * 1000L);
        }

        secilenHarf = (secilenHarf ?? string.Empty).Trim().ToUpperInvariant();
        if (secilenHarf is not ("A" or "B" or "C" or "D" or "E"))
        {
            return (false, "Geçersiz şık.");
        }

        var kayit = new CevapBellek
        {
            SoruId = soru.Id,
            TakimKodu = takimKodu,
            SecilenHarf = secilenHarf,
            DogruMu = string.Equals(secilenHarf, soru.DogruHarf, StringComparison.OrdinalIgnoreCase),
            TepkiMs = tepkiMs,
            VerilenPuan = 0
        };

        if (!ayar.CevapDegistirmeyeIzinVer)
        {
            if (!_cevaplar.TryAdd((soru.Id, takimKodu), kayit))
            {
                return (false, "Bu soruyu zaten cevapladınız.");
            }
        }
        else
        {
            _cevaplar[(soru.Id, takimKodu)] = kayit;
        }

        var cevaplayan = _cevaplar.Values.Count(c => c.SoruId == soru.Id);
        var toplamTakim = _katilimcilar.Count;
        var takimGorunenAd = _katilimcilar.TryGetValue(takimKodu, out var tBilgi) ? tBilgi.TakimAdi : takimKodu;
        await LogEkleAsync("CEVAP", takimGorunenAd, $"{soru.SiraNo}. tura yanıt gönderdi ({tepkiMs / 1000.0:0.1} sn).");
        await _hub.Clients.All.SendAsync(HubOlaylari.CevapSayisiGuncellendi, cevaplayan, toplamTakim);
        await YayinlaCanliAnalizAsync();

        if (ayar.HerkesCevaplayincaOtomatikBitir && toplamTakim > 0 && cevaplayan >= toplamTakim)
        {
            await SoruyuBitirAsync(aktifIndex);
        }

        return (true, ayar.CevapDegistirmeyeIzinVer
            ? $"Cevabınız ({secilenHarf}) güncellendi."
            : "Cevabınız kaydedildi.");
    }

    public SenkronDurumDto GetSyncSnapshot(string? connectionId, string? takimAdiVeyaKodu)
    {
        string? takimKodu = string.IsNullOrWhiteSpace(takimAdiVeyaKodu) ? null : TakimKoduUret(takimAdiVeyaKodu);

        if (!string.IsNullOrWhiteSpace(connectionId) && !string.IsNullOrWhiteSpace(takimKodu))
        {
            if (_katilimcilar.TryGetValue(takimKodu, out var bagliKat))
            {
                if (!string.IsNullOrEmpty(bagliKat.ConnectionId) && bagliKat.ConnectionId != connectionId)
                {
                    _baglantiToTakimKodu.TryRemove(bagliKat.ConnectionId, out _);
                }
                bagliKat.ConnectionId = connectionId;
                _baglantiToTakimKodu[connectionId] = takimKodu;
            }
        }

        YoneticiSoruDto? aktifSoru;
        YarismaDurumu durum;
        int index;
        int toplamSoru;
        int kalanSure = 0;
        int ekSure;
        string? duyuru;

        lock (_durumKilidi)
        {
            durum = _durum;
            index = _aktifSoruIndex;
            toplamSoru = _sorular.Count;
            ekSure = _aktifTurEkSureSaniye;
            duyuru = _canliDuyuru;
            aktifSoru = (index >= 0 && index < _sorular.Count) ? _sorular[index] : null;
            if (durum == YarismaDurumu.SoruAcik && aktifSoru != null)
            {
                var gecenSn = Stopwatch.GetElapsedTime(_soruBaslangicTick).TotalSeconds;
                kalanSure = Math.Max(0, (int)Math.Ceiling((aktifSoru.SureSaniye + ekSure) - gecenSn));
            }
        }

        var siralama = SiralamaListesiGetir();
        int kendiPuani = 0;
        int kendiSirasi = 0;
        bool cevapladi = false;
        string? verilenHarf = null;

        if (!string.IsNullOrWhiteSpace(takimKodu))
        {
            var idx = siralama.FindIndex(k => string.Equals(k.TakimKodu, takimKodu, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                kendiSirasi = idx + 1;
                kendiPuani = siralama[idx].ToplamPuan;
            }
            if (aktifSoru != null && _cevaplar.TryGetValue((aktifSoru.Id, takimKodu), out var cvp))
            {
                cevapladi = true;
                verilenHarf = cvp.SecilenHarf;
            }
        }

        var cevaplayan = aktifSoru != null ? _cevaplar.Values.Count(c => c.SoruId == aktifSoru.Id) : 0;
        string? acikDogruHarf = (durum == YarismaDurumu.SoruKapandi || durum == YarismaDurumu.Tamamlandi)
            ? aktifSoru?.DogruHarf
            : null;

        return new SenkronDurumDto(
            _odaKodu,
            durum,
            index,
            toplamSoru,
            aktifSoru != null ? IstemciSoruDonustur(aktifSoru, ekSure) : null,
            kalanSure,
            kendiPuani,
            kendiSirasi,
            cevapladi,
            verilenHarf,
            acikDogruHarf,
            cevaplayan,
            _katilimcilar.Count,
            siralama,
            _sonDagilim,
            duyuru
        );
    }

    public CanliAnalizDto CanliAnalizGetir()
    {
        YoneticiSoruDto? aktifSoru;
        YarismaDurumu durum;
        int index;
        List<YoneticiSoruDto> siraliSorular;
        SistemAyarlariDto ayar;
        int kalanSure = 0;
        int ekSure;
        string? duyuru;
        HashSet<int> tamamlananSoruIdleri;

        lock (_durumKilidi)
        {
            ayar = _ayarlar;
            durum = _durum;
            index = _aktifSoruIndex;
            ekSure = _aktifTurEkSureSaniye;
            duyuru = _canliDuyuru;
            siraliSorular = _sorular.OrderBy(s => s.SiraNo).ToList();
            aktifSoru = (index >= 0 && index < _sorular.Count) ? _sorular[index] : null;
            tamamlananSoruIdleri = new HashSet<int>(_puanlananSorular);

            if (durum == YarismaDurumu.SoruAcik && aktifSoru != null)
            {
                var gecenSn = Stopwatch.GetElapsedTime(_soruBaslangicTick).TotalSeconds;
                kalanSure = Math.Max(0, (int)Math.Ceiling((aktifSoru.SureSaniye + ekSure) - gecenSn));
            }
        }

        var tamamlananTurSayisi = tamamlananSoruIdleri.Count;
        var siralama = SiralamaListesiGetir(aktifSoru?.Id, durum, tamamlananTurSayisi);

        var soruAnalizleri = siraliSorular.Select(s =>
        {
            bool kapandi = tamamlananSoruIdleri.Contains(s.Id);
            var cevaplar = _cevaplar.Values.Where(c => c.SoruId == s.Id).ToList();
            var dogru = kapandi ? cevaplar.Count(c => c.DogruMu) : 0;
            var toplam = cevaplar.Count;
            var yuzde = (kapandi && toplam > 0) ? Math.Round(dogru * 100.0 / toplam, 1) : 0.0;
            var acikHarf = kapandi ? s.DogruHarf : "?";
            return new SoruAnalizDto(s.Id, s.SiraNo, s.Metin, dogru, toplam, yuzde, acikHarf, s.TemelPuan);
        }).ToList();

        var matris = siralama.Select((k, idx) =>
        {
            var turHucreleri = siraliSorular.Select(s =>
            {
                bool buTurKapandi = tamamlananSoruIdleri.Contains(s.Id);
                bool buTurAcik = aktifSoru != null && aktifSoru.Id == s.Id && durum == YarismaDurumu.SoruAcik;

                if (buTurKapandi)
                {
                    if (_cevaplar.TryGetValue((s.Id, k.TakimKodu), out var c))
                    {
                        var d = c.DogruMu ? CanliTurDurumu.Dogru : CanliTurDurumu.Yanlis;
                        return new CanliTurHucresiDto(s.Id, s.SiraNo, d, c.SecilenHarf, c.VerilenPuan, c.TepkiMs);
                    }
                    return new CanliTurHucresiDto(s.Id, s.SiraNo, CanliTurDurumu.Bos, "-", 0, 0);
                }

                if (buTurAcik)
                {
                    bool cevapladi = _cevaplar.ContainsKey((s.Id, k.TakimKodu));
                    return new CanliTurHucresiDto(
                        s.Id,
                        s.SiraNo,
                        cevapladi ? CanliTurDurumu.CevapVerdi : CanliTurDurumu.Bekleniyor,
                        null,
                        0,
                        0);
                }

                return new CanliTurHucresiDto(s.Id, s.SiraNo, CanliTurDurumu.Bekleniyor, null, 0, 0);
            }).ToList();

            return new CanliTakimMatrisSatiriDto(
                idx + 1,
                k.TakimKodu,
                k.TakimAdi,
                k.ToplamPuan,
                k.DogruSayisi,
                k.YanlisSayisi,
                k.BosSayisi,
                k.OrtalamaTepkiMs,
                k.Cevrimici,
                k.AktifTurDurumu,
                turHucreleri);
        }).ToList();

        string? acikDogruHarf = null;
        string? acikDogruMetin = null;
        if (aktifSoru != null && (durum == YarismaDurumu.SoruKapandi || durum == YarismaDurumu.Tamamlandi))
        {
            acikDogruHarf = aktifSoru.DogruHarf;
            acikDogruMetin = aktifSoru.Secenekler.FirstOrDefault(o => o.Harf == aktifSoru.DogruHarf)?.Metin;
        }

        int cevaplayanSayisi = aktifSoru != null ? _cevaplar.Values.Count(c => c.SoruId == aktifSoru.Id) : 0;
        int sonN = Math.Clamp(ayar.GerilimModuSonKacSoru, 1, 10);
        bool gerilimModu = ayar.SonIkiSorudaGerilimModu &&
                           durum != YarismaDurumu.Tamamlandi &&
                           siraliSorular.Count > sonN &&
                           index >= siraliSorular.Count - sonN;

        return new CanliAnalizDto(
            _odaKodu,
            durum,
            aktifSoru?.SiraNo ?? 0,
            siraliSorular.Count,
            aktifSoru?.Metin ?? "Yarışma başlamak üzere...",
            aktifSoru?.GorselYolu,
            aktifSoru?.TemelPuan ?? 0,
            kalanSure,
            (aktifSoru?.SureSaniye ?? 0) + ekSure,
            acikDogruHarf,
            acikDogruMetin,
            cevaplayanSayisi,
            _katilimcilar.Count,
            gerilimModu,
            siralama,
            soruAnalizleri,
            matris,
            _sonDagilim,
            duyuru,
            aktifSoru?.Secenekler ?? new List<SecenekDto>()
        );
    }

    public List<TakimDurumDto> SiralamaListesiGetir(int? aktifSoruId = null, YarismaDurumu? durumOverride = null, int? tamamlananTurOverride = null)
    {
        int? soruId = aktifSoruId;
        YarismaDurumu durum;
        int tamamlananTur;

        lock (_durumKilidi)
        {
            durum = durumOverride ?? _durum;
            tamamlananTur = tamamlananTurOverride ?? _puanlananSorular.Count;
            if (soruId == null && _aktifSoruIndex >= 0 && _aktifSoruIndex < _sorular.Count)
            {
                soruId = _sorular[_aktifSoruIndex].Id;
            }
        }

        return _katilimcilar.Values
            .Select(k =>
            {
                var toplamCevap = k.DogruSayisi + k.YanlisSayisi;
                var bosSayisi = Math.Max(0, tamamlananTur - toplamCevap);
                var ortTepki = toplamCevap > 0 ? Math.Round((double)k.ToplamTepkiMs / toplamCevap, 0) : 0;

                var aktifDurum = CanliTurDurumu.Bekleniyor;
                if (soruId.HasValue)
                {
                    if (durum == YarismaDurumu.SoruAcik)
                    {
                        aktifDurum = _cevaplar.ContainsKey((soruId.Value, k.TakimKodu))
                            ? CanliTurDurumu.CevapVerdi
                            : CanliTurDurumu.Bekleniyor;
                    }
                    else if (durum == YarismaDurumu.SoruKapandi || durum == YarismaDurumu.Tamamlandi)
                    {
                        if (_cevaplar.TryGetValue((soruId.Value, k.TakimKodu), out var cvp))
                        {
                            aktifDurum = cvp.DogruMu ? CanliTurDurumu.Dogru : CanliTurDurumu.Yanlis;
                        }
                        else
                        {
                            aktifDurum = CanliTurDurumu.Bos;
                        }
                    }
                }

                return new TakimDurumDto(
                    k.TakimKodu,
                    k.TakimAdi,
                    k.ToplamPuan,
                    k.DogruSayisi,
                    k.YanlisSayisi,
                    bosSayisi,
                    ortTepki,
                    !string.IsNullOrEmpty(k.ConnectionId),
                    aktifDurum,
                    k.SonTurPuani
                );
            })
            .OrderByDescending(k => k.ToplamPuan)
            .ThenBy(k => k.OrtalamaTepkiMs == 0 ? double.MaxValue : k.OrtalamaTepkiMs)
            .ThenBy(k => k.TakimAdi)
            .ToList();
    }

    private Task YayinlaDurumAsync()
    {
        return _hub.Clients.All.SendAsync(HubOlaylari.DurumGuncellendi, GetSyncSnapshot(null, null));
    }

    private Task YayinlaCanliAnalizAsync()
    {
        return _hub.Clients.All.SendAsync(HubOlaylari.CanliAnalizGuncellendi, CanliAnalizGetir());
    }

    private static SoruDto IstemciSoruDonustur(YoneticiSoruDto s, int ekSureSn) =>
        new(s.Id, s.SiraNo, s.Metin, s.GorselYolu, s.SureSaniye + ekSureSn, s.TemelPuan, s.Secenekler);

    private static string RastgeleOdaKodu(int uzunluk)
    {
        const string karakterler = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        return new string(Enumerable.Range(0, uzunluk)
            .Select(_ => karakterler[Random.Shared.Next(karakterler.Length)])
            .ToArray());
    }
}
