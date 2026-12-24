using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Ortak;
using Sunucu.Hublar;
using Sunucu.Servisler;
using Sunucu.Veritabani;

namespace Sunucu;

public static class SunucuBaslatici
{
    private static WebApplication? _app;
    private static readonly object _kilit = new();
    public static int AktifPort { get; private set; } = Sabitler.SunucuPort;

    private static readonly JsonSerializerOptions JsonSecenekleri = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static SistemAyarlariDto DosyadanAyarlariOku(string veriKlasoru)
    {
        var yol = Path.Combine(veriKlasoru, "ayarlar.json");
        if (File.Exists(yol))
        {
            try
            {
                var okunan = JsonSerializer.Deserialize<SistemAyarlariDto>(File.ReadAllText(yol), JsonSecenekleri);
                if (okunan != null)
                {
                    AyarlariNormalizeEt(okunan);
                    return okunan;
                }
            }
            catch
            {
            }
        }
        return SistemAyarlariDto.Varsayilan();
    }

    public static void DosyayaAyarlariYaz(string veriKlasoru, SistemAyarlariDto ayarlar)
    {
        AyarlariNormalizeEt(ayarlar);
        var yol = Path.Combine(veriKlasoru, "ayarlar.json");
        File.WriteAllText(yol, JsonSerializer.Serialize(ayarlar, JsonSecenekleri));
    }

    private static void AyarlariNormalizeEt(SistemAyarlariDto a)
    {
        if (string.IsNullOrWhiteSpace(a.KurumAdi)) a.KurumAdi = "ZEYTİNLİBAHÇE TİCARET MTAL";
        if (string.IsNullOrWhiteSpace(a.YarismaBasligi)) a.YarismaBasligi = "Gerçek Zamanlı Bilgi Yarışması";
        if (string.IsNullOrWhiteSpace(a.PencereBasligi)) a.PencereBasligi = "ZeytinliBahçe Ticaret MTAL - Bilgi Yarışması";
        if (string.IsNullOrWhiteSpace(a.AltImzaMetni)) a.AltImzaMetni = Sabitler.GelistiriciImzasi;
        if (string.IsNullOrWhiteSpace(a.FontAilesi)) a.FontAilesi = "Segoe UI";
        if (string.IsNullOrWhiteSpace(a.AnaVurguRenk)) a.AnaVurguRenk = "#2E6F40";
        if (string.IsNullOrWhiteSpace(a.KurumsalKoyuRenk)) a.KurumsalKoyuRenk = "#1E293B";
        if (string.IsNullOrWhiteSpace(a.ArkaPlanRenk)) a.ArkaPlanRenk = "#F8FAFC";
        if (string.IsNullOrWhiteSpace(a.KartArkaPlanRenk)) a.KartArkaPlanRenk = "#FFFFFF";
        if (string.IsNullOrWhiteSpace(a.KenarlikRenk)) a.KenarlikRenk = "#E2E8F0";
        if (string.IsNullOrWhiteSpace(a.PuanlamaStratejiKodu)) a.PuanlamaStratejiKodu = "DinamikMotor";
        if (string.IsNullOrWhiteSpace(a.TakimAdiAlanEtiketi)) a.TakimAdiAlanEtiketi = "Takım Adı";
        if (string.IsNullOrWhiteSpace(a.OdaKoduAlanEtiketi)) a.OdaKoduAlanEtiketi = "Oda Kodu";
        if (string.IsNullOrWhiteSpace(a.KatilButonMetni)) a.KatilButonMetni = "Takım Olarak Yarışmaya Katıl";
        if (string.IsNullOrWhiteSpace(a.LobiBaslikMetni)) a.LobiBaslikMetni = "Bekleme Lobisine Katıldınız";
        if (string.IsNullOrWhiteSpace(a.LobiBeklemeMesaji)) a.LobiBeklemeMesaji = "Yöneticinin turu başlatması bekleniyor...";
        if (string.IsNullOrWhiteSpace(a.RozetBekleniyorMetni)) a.RozetBekleniyorMetni = "Bekleniyor";
        if (string.IsNullOrWhiteSpace(a.RozetCevapVerdiMetni)) a.RozetCevapVerdiMetni = "Cevap Verdi";
        if (string.IsNullOrWhiteSpace(a.RozetCevapVerdiRenk)) a.RozetCevapVerdiRenk = "#2563EB";
        if (string.IsNullOrWhiteSpace(a.RozetDogruMetni)) a.RozetDogruMetni = "Doğru";
        if (string.IsNullOrWhiteSpace(a.RozetDogruRenk)) a.RozetDogruRenk = "#16A34A";
        if (string.IsNullOrWhiteSpace(a.RozetYanlisMetni)) a.RozetYanlisMetni = "Yanlış";
        if (string.IsNullOrWhiteSpace(a.RozetYanlisRenk)) a.RozetYanlisRenk = "#DC2626";
        if (string.IsNullOrWhiteSpace(a.RozetBosMetni)) a.RozetBosMetni = "Boş";
        if (string.IsNullOrWhiteSpace(a.RozetBosRenk)) a.RozetBosRenk = "#64748B";
        if (string.IsNullOrWhiteSpace(a.YoneticiSifresi)) a.YoneticiSifresi = Sabitler.VarsayilanYoneticiSifresi;
        if (string.IsNullOrWhiteSpace(a.SuperAdminKimligi)) a.SuperAdminKimligi = Sabitler.VarsayilanSuperAdminKimligi;

        a.LogoYuksekligi = Math.Clamp(a.LogoYuksekligi, 48, 220);
        a.FiligranOpakligi = Math.Clamp(a.FiligranOpakligi, 0.0, 0.40);
        a.SoruYaziBoyutu = Math.Clamp(a.SoruYaziBoyutu, 13, 42);
        a.SecenekYaziBoyutu = Math.Clamp(a.SecenekYaziBoyutu, 12, 34);
        a.ProjeksiyonSoruYaziBoyutu = Math.Clamp(a.ProjeksiyonSoruYaziBoyutu, 16, 48);
        a.ProjeksiyonTakimKartBoyutu = Math.Clamp(a.ProjeksiyonTakimKartBoyutu, 14, 42);
        a.ProjeksiyonTabloYaziBoyutu = Math.Clamp(a.ProjeksiyonTabloYaziBoyutu, 11, 28);
        a.ElemanlarArasiBosluk = Math.Clamp(a.ElemanlarArasiBosluk, 4, 32);
        a.IcerikMaksGenislik = Math.Clamp(a.IcerikMaksGenislik, 580, 1400);
        if (string.IsNullOrWhiteSpace(a.YarismaciDuzenSirasi)) a.YarismaciDuzenSirasi = "SureBar,SoruKarti,Secenekler,DurumCubugu";
        a.KartKoseYaricapi = Math.Clamp(a.KartKoseYaricapi, 0, 26);
        a.SoruGorselMaksYukseklik = Math.Clamp(a.SoruGorselMaksYukseklik, 100, 460);
        a.BitisEkraniIlkKacTakim = Math.Clamp(a.BitisEkraniIlkKacTakim, 3, 100);
        a.GerilimModuSonKacSoru = Math.Clamp(a.GerilimModuSonKacSoru, 1, 10);
        a.OdaKoduUzunlugu = Math.Clamp(a.OdaKoduUzunlugu, 4, 8);
        a.VarsayilanSure = Math.Clamp(a.VarsayilanSure, 5, 300);
        a.VarsayilanPuan = Math.Clamp(a.VarsayilanPuan, 10, 10000);
        a.MaksHizBonusuYuzdesi = Math.Clamp(a.MaksHizBonusuYuzdesi, 0, 100);
        a.SeriBasinaBonusPuan = Math.Clamp(a.SeriBasinaBonusPuan, 0, 500);
        a.YanlisCezaYuzdesi = Math.Clamp(a.YanlisCezaYuzdesi, 0, 100);
        a.OtomatikGecisBeklemeSaniye = Math.Clamp(a.OtomatikGecisBeklemeSaniye, 2, 60);
        a.AgGecikmeToleransiMs = Math.Clamp(a.AgGecikmeToleransiMs, 0, 2000);
        a.VarsayilanPort = a.VarsayilanPort is >= 1024 and <= 65535 ? a.VarsayilanPort : Sabitler.SunucuPort;
    }

    private static async Task<SistemAyarlariDto> VeritabanindanAyarlariYukleAsync(YarismaDbContext db, string veriKlasoru)
    {
        var kayit = await db.SystemSettings.FirstOrDefaultAsync(s => s.Key == "Global");
        if (kayit != null && !string.IsNullOrWhiteSpace(kayit.JsonValue))
        {
            try
            {
                var okunan = JsonSerializer.Deserialize<SistemAyarlariDto>(kayit.JsonValue, JsonSecenekleri);
                if (okunan != null)
                {
                    AyarlariNormalizeEt(okunan);
                    DosyayaAyarlariYaz(veriKlasoru, okunan);
                    return okunan;
                }
            }
            catch
            {
            }
        }

        var baslangic = DosyadanAyarlariOku(veriKlasoru);
        await VeritabaninaAyarlariKaydetAsync(db, veriKlasoru, baslangic);
        return baslangic;
    }

    private static async Task VeritabaninaAyarlariKaydetAsync(YarismaDbContext db, string veriKlasoru, SistemAyarlariDto ayarlar)
    {
        AyarlariNormalizeEt(ayarlar);
        var json = JsonSerializer.Serialize(ayarlar, JsonSecenekleri);
        var kayit = await db.SystemSettings.FirstOrDefaultAsync(s => s.Key == "Global");
        if (kayit == null)
        {
            db.SystemSettings.Add(new SystemSetting
            {
                Key = "Global",
                JsonValue = json,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            kayit.JsonValue = json;
            kayit.UpdatedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        DosyayaAyarlariYaz(veriKlasoru, ayarlar);
    }

    public static async Task BaslatAsync(string[]? args = null)
    {
        lock (_kilit)
        {
            if (_app != null) return;
        }

        var veriKlasoru = Path.Combine(AppContext.BaseDirectory, "veri");
        var gorselKlasoru = Path.Combine(veriKlasoru, "gorseller");
        Directory.CreateDirectory(veriKlasoru);
        Directory.CreateDirectory(gorselKlasoru);

        var onAyar = DosyadanAyarlariOku(veriKlasoru);
        AktifPort = onAyar.VarsayilanPort;

        var builder = WebApplication.CreateBuilder(args ?? Array.Empty<string>());
        builder.Logging.ClearProviders();

        var dbYolu = Path.Combine(veriKlasoru, "yarisma.db");
        builder.Services.AddDbContext<YarismaDbContext>(opt =>
            opt.UseSqlite($"Data Source={dbYolu}"));

        builder.Services.AddSignalR();
        builder.Services.AddSingleton<KayitKuyruguServisi>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<KayitKuyruguServisi>());
        builder.Services.AddSingleton<YarismaMotoruServisi>();
        builder.Services.AddHostedService<UdpKesifServisi>();

        builder.WebHost.UseUrls($"http://0.0.0.0:{AktifPort}");

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<YarismaDbContext>();
            await db.Database.EnsureCreatedAsync();
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
            await db.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout=5000;");
            await db.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;");

            // Mevcut yarisma.db varsa yeni tablo ve sütunların sorunsuz eklenmesini garanti et
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS SystemSettings (
                    Id INTEGER NOT NULL CONSTRAINT PK_SystemSettings PRIMARY KEY AUTOINCREMENT,
                    Key TEXT NOT NULL,
                    JsonValue TEXT NOT NULL,
                    UpdatedAtUtc TEXT NOT NULL
                );
                CREATE UNIQUE INDEX IF NOT EXISTS IX_SystemSettings_Key ON SystemSettings (Key);
            ");

            try
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE Participants ADD COLUMN JoinedAtUtc TEXT NOT NULL DEFAULT '2026-01-01T00:00:00Z';");
            }
            catch
            {
                // Sütun zaten mevcutsa yoksay
            }

            var yuklenenAyar = await VeritabanindanAyarlariYukleAsync(db, veriKlasoru);
            var motor = scope.ServiceProvider.GetRequiredService<YarismaMotoruServisi>();
            motor.BaslangicAyarlariniYukle(yuklenenAyar);
        }

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(gorselKlasoru),
            RequestPath = "/gorseller"
        });

        app.MapGet("/api/saglik", () => Results.Ok(new { durum = "hazir", port = AktifPort }));

        app.MapPost("/api/giris-dogrula", async (GirisDogrulamaIstegi istek, HttpContext ctx, YarismaMotoruServisi motor) =>
        {
            var girilen = (istek.GirilenKimlik ?? string.Empty).Trim();
            var ayar = motor.AyarlariAl();
            var ip = ctx.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "127.0.0.1";

            if (!string.IsNullOrEmpty(ayar.SuperAdminKimligi) &&
                string.Equals(girilen, ayar.SuperAdminKimligi, StringComparison.Ordinal))
            {
                await motor.LogEkleAsync("GÜVENLİK", ip, "Gizli Admin Paneli girişi yapıldı.");
                return Results.Ok(new GirisDogrulamaSonucu(true, "superadmin", "Admin girişi doğrulandı."));
            }

            if (string.Equals(girilen, ayar.YoneticiSifresi, StringComparison.Ordinal))
            {
                await motor.LogEkleAsync("GÜVENLİK", ip, "Öğretmen / Yönetici girişi yapıldı.");
                return Results.Ok(new GirisDogrulamaSonucu(true, "yonetici", "Yönetici girişi doğrulandı."));
            }

            await motor.LogEkleAsync("UYARI", ip, "Hatalı yönetici/admin şifre denemesi!");
            return Results.Ok(new GirisDogrulamaSonucu(false, string.Empty, "Giriş şifresi hatalı."));
        });

        app.MapGet("/api/ayarlar", (YarismaMotoruServisi motor) => Results.Ok(motor.AyarlariAl()));

        app.MapPut("/api/ayarlar", async (SistemAyarlariDto ayarlar, YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            await VeritabaninaAyarlariKaydetAsync(db, veriKlasoru, ayarlar);
            await motor.AyarlariGuncelleVeYayinlaAsync(ayarlar);
            return Results.Ok(ayarlar);
        });

        app.MapPost("/api/ayarlar/sifirla", async (YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            var varsayilan = SistemAyarlariDto.Varsayilan();
            await VeritabaninaAyarlariKaydetAsync(db, veriKlasoru, varsayilan);
            await motor.AyarlariGuncelleVeYayinlaAsync(varsayilan);
            return Results.Ok(varsayilan);
        });

        app.MapGet("/api/sorular", async (YarismaDbContext db) =>
        {
            var sorular = await db.Questions
                .Include(q => q.Options)
                .OrderBy(q => q.OrderIndex)
                .ThenBy(q => q.Id)
                .ToListAsync();

            var sonuc = sorular.Select((q, i) =>
            {
                var opts = q.Options.OrderBy(o => o.Letter).ToList();
                var dogru = opts.FirstOrDefault(o => o.IsCorrect)?.Letter ?? "A";
                return new YoneticiSoruDto(
                    q.Id,
                    i + 1,
                    q.Text,
                    q.ImagePath,
                    q.DurationSeconds,
                    q.BasePoints,
                    dogru,
                    opts.Select(o => new SecenekDto(o.Id, o.Letter, o.Text)).ToList()
                );
            }).ToList();

            return Results.Ok(sonuc);
        });

        app.MapPost("/api/sorular", async (SoruKaydetIstegi istek, YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            if (string.IsNullOrWhiteSpace(istek.Metin) || istek.Secenekler.Count != 5)
            {
                return Results.BadRequest("Soru metni ve 5 şık zorunludur.");
            }

            Question soru;
            if (istek.Id.HasValue && istek.Id.Value > 0)
            {
                var mevcut = await db.Questions.Include(q => q.Options).FirstOrDefaultAsync(q => q.Id == istek.Id.Value);
                if (mevcut == null) return Results.NotFound();
                soru = mevcut;
                db.QuestionOptions.RemoveRange(soru.Options);
                soru.Options.Clear();
            }
            else
            {
                var sonSira = await db.Questions.Select(q => (int?)q.OrderIndex).MaxAsync() ?? 0;
                soru = new Question { OrderIndex = sonSira + 1 };
                db.Questions.Add(soru);
            }

            soru.Text = istek.Metin.Trim();
            soru.ImagePath = string.IsNullOrWhiteSpace(istek.GorselYolu) ? null : istek.GorselYolu.Trim();
            soru.DurationSeconds = Math.Clamp(istek.SureSaniye, 5, 300);
            soru.BasePoints = Math.Clamp(istek.TemelPuan, 10, 10000);

            var dogruHarf = istek.DogruHarf.Trim().ToUpperInvariant();
            foreach (var sec in istek.Secenekler)
            {
                var h = sec.Harf.Trim().ToUpperInvariant();
                soru.Options.Add(new QuestionOption
                {
                    Letter = h,
                    Text = sec.Metin.Trim(),
                    IsCorrect = h == dogruHarf
                });
            }

            await db.SaveChangesAsync();
            await motor.SorulariBellekteTazeleAsync();
            return Results.Ok(new { id = soru.Id });
        });

        app.MapDelete("/api/sorular/{id:int}", async (int id, YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            var soru = await db.Questions.FindAsync(id);
            if (soru == null) return Results.NotFound();
            db.Questions.Remove(soru);
            await db.SaveChangesAsync();
            await motor.SorulariBellekteTazeleAsync();
            return Results.Ok();
        });

        app.MapDelete("/api/sorular/tumu", async (YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            var tumu = await db.Questions.ToListAsync();
            db.Questions.RemoveRange(tumu);
            await db.SaveChangesAsync();
            await motor.SorulariBellekteTazeleAsync();
            return Results.Ok();
        });

        app.MapPost("/api/sorular/sirala", async (SoruSiraDegistirIstegi istek, YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            var liste = await db.Questions
                .OrderBy(q => q.OrderIndex)
                .ThenBy(q => q.Id)
                .ToListAsync();

            for (int i = 0; i < liste.Count; i++)
            {
                liste[i].OrderIndex = i + 1;
            }

            var idx = liste.FindIndex(q => q.Id == istek.SoruId);
            if (idx < 0) return Results.NotFound();

            int hedef = idx + (istek.Yon < 0 ? -1 : 1);
            if (hedef >= 0 && hedef < liste.Count)
            {
                (liste[idx].OrderIndex, liste[hedef].OrderIndex) = (liste[hedef].OrderIndex, liste[idx].OrderIndex);
                await db.SaveChangesAsync();
                await motor.SorulariBellekteTazeleAsync();
            }

            return Results.Ok();
        });

        app.MapPost("/api/gorsel-yukle", async (HttpRequest request) =>
        {
            if (!request.HasFormContentType) return Results.BadRequest("Form verisi gerekli.");
            var form = await request.ReadFormAsync();
            var dosya = form.Files.GetFile("dosya");
            if (dosya == null || dosya.Length == 0) return Results.BadRequest("Dosya boş.");

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (uzanti != ".png" && uzanti != ".jpg" && uzanti != ".jpeg")
            {
                return Results.BadRequest("Sadece PNG veya JPG yüklenebilir.");
            }

            var ad = $"{Guid.NewGuid():N}{uzanti}";
            var yol = Path.Combine(gorselKlasoru, ad);
            await using var fs = File.Create(yol);
            await dosya.CopyToAsync(fs);
            return Results.Ok(new { url = $"/gorseller/{ad}" });
        });

        app.MapGet("/api/excel/sablon", (YarismaMotoruServisi motor) =>
        {
            var ayar = motor.AyarlariAl();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Sorular");
            var basliklar = new[] { "Soru Metni", "A", "B", "C", "D", "E", "Doğru Şık", "Süre (sn)", "Puan" };
            for (int i = 0; i < basliklar.Length; i++)
            {
                var c = ws.Cell(1, i + 1);
                c.Value = basliklar[i];
                c.Style.Font.Bold = true;
                c.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                c.Style.Font.FontColor = XLColor.White;
            }

            ws.Cell(2, 1).Value = "Örnek: Hangisi .NET 8 masaüstü arayüz çatısıdır?";
            ws.Cell(2, 2).Value = "Swing";
            ws.Cell(2, 3).Value = "WPF";
            ws.Cell(2, 4).Value = "Tkinter";
            ws.Cell(2, 5).Value = "React";
            ws.Cell(2, 6).Value = "Flutter";
            ws.Cell(2, 7).Value = "B";
            ws.Cell(2, 8).Value = ayar.VarsayilanSure;
            ws.Cell(2, 9).Value = ayar.VarsayilanPuan;
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return Results.File(
                ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "soru_sablonu.xlsx");
        });

        app.MapPost("/api/excel/ice-aktar", async (HttpRequest request, YarismaDbContext db, YarismaMotoruServisi motor) =>
        {
            if (!request.HasFormContentType) return Results.BadRequest("Form verisi gerekli.");
            var form = await request.ReadFormAsync();
            var dosya = form.Files.GetFile("dosya");
            if (dosya == null || dosya.Length == 0) return Results.BadRequest("Dosya boş.");

            var ayar = motor.AyarlariAl();
            await using var ms = new MemoryStream();
            await dosya.CopyToAsync(ms);
            ms.Position = 0;

            using var wb = new XLWorkbook(ms);
            var ws = wb.Worksheets.First();
            var sonSira = await db.Questions.Select(q => (int?)q.OrderIndex).MaxAsync() ?? 0;
            int eklenen = 0;

            foreach (var row in ws.RowsUsed().Skip(1))
            {
                var metin = row.Cell(1).GetString().Trim();
                var a = row.Cell(2).GetString().Trim();
                var b = row.Cell(3).GetString().Trim();
                var c = row.Cell(4).GetString().Trim();
                var d = row.Cell(5).GetString().Trim();
                var e = row.Cell(6).GetString().Trim();
                var dogru = row.Cell(7).GetString().Trim().ToUpperInvariant();
                if (string.IsNullOrEmpty(metin) || string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) ||
                    string.IsNullOrEmpty(c) || string.IsNullOrEmpty(d) || string.IsNullOrEmpty(e))
                {
                    continue;
                }
                if (!new[] { "A", "B", "C", "D", "E" }.Contains(dogru)) dogru = "A";

                var sure = row.Cell(8).TryGetValue<int>(out var sVal) ? Math.Clamp(sVal, 5, 300) : ayar.VarsayilanSure;
                var puan = row.Cell(9).TryGetValue<int>(out var pVal) ? Math.Clamp(pVal, 10, 10000) : ayar.VarsayilanPuan;

                sonSira++;
                db.Questions.Add(new Question
                {
                    OrderIndex = sonSira,
                    Text = metin,
                    DurationSeconds = sure,
                    BasePoints = puan,
                    Options = new()
                    {
                        new QuestionOption { Letter = "A", Text = a, IsCorrect = dogru == "A" },
                        new QuestionOption { Letter = "B", Text = b, IsCorrect = dogru == "B" },
                        new QuestionOption { Letter = "C", Text = c, IsCorrect = dogru == "C" },
                        new QuestionOption { Letter = "D", Text = d, IsCorrect = dogru == "D" },
                        new QuestionOption { Letter = "E", Text = e, IsCorrect = dogru == "E" }
                    }
                });
                eklenen++;
            }

            await db.SaveChangesAsync();
            await motor.SorulariBellekteTazeleAsync();
            return Results.Ok(new { eklenen });
        });

        app.MapGet("/api/analiz", (YarismaMotoruServisi motor) => Results.Ok(motor.CanliAnalizGetir()));

        app.MapGet("/api/excel/rapor", (YarismaMotoruServisi motor) =>
        {
            var rapor = motor.CanliAnalizGetir();
            var ayar = motor.AyarlariAl();
            using var wb = new XLWorkbook();

            var ws1 = wb.Worksheets.Add("Takım Sıralaması");
            var h1 = new[] { "Sıra", "Takım Adı", "Toplam Puan", "Doğru", "Yanlış", "Boş", "Ort. Tepki (ms)" };
            for (int i = 0; i < h1.Length; i++)
            {
                var cell = ws1.Cell(1, i + 1);
                cell.Value = h1[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                cell.Style.Font.FontColor = XLColor.White;
            }

            for (int i = 0; i < rapor.Siralama.Count; i++)
            {
                var k = rapor.Siralama[i];
                ws1.Cell(i + 2, 1).Value = i + 1;
                ws1.Cell(i + 2, 2).Value = k.TakimAdi;
                ws1.Cell(i + 2, 3).Value = k.ToplamPuan;
                ws1.Cell(i + 2, 4).Value = k.DogruSayisi;
                ws1.Cell(i + 2, 5).Value = k.YanlisSayisi;
                ws1.Cell(i + 2, 6).Value = k.BosSayisi;
                ws1.Cell(i + 2, 7).Value = k.OrtalamaTepkiMs;
            }
            ws1.Columns().AdjustToContents();

            var ws2 = wb.Worksheets.Add("Tur Bazlı Matris");
            ws2.Cell(1, 1).Value = "Sıra";
            ws2.Cell(1, 2).Value = "Takım Adı";
            ws2.Cell(1, 3).Value = "Toplam Puan";
            for (int t = 0; t < rapor.SoruAnalizleri.Count; t++)
            {
                ws2.Cell(1, 4 + t).Value = $"{t + 1}. Tur";
            }
            var baslikAraligi = ws2.Range(1, 1, 1, 3 + rapor.SoruAnalizleri.Count);
            baslikAraligi.Style.Font.Bold = true;
            baslikAraligi.Style.Fill.BackgroundColor = XLColor.FromHtml("#2E6F40");
            baslikAraligi.Style.Font.FontColor = XLColor.White;

            for (int r = 0; r < rapor.Matris.Count; r++)
            {
                var satir = rapor.Matris[r];
                ws2.Cell(r + 2, 1).Value = satir.Sira;
                ws2.Cell(r + 2, 2).Value = satir.TakimAdi;
                ws2.Cell(r + 2, 3).Value = satir.ToplamPuan;
                for (int t = 0; t < satir.Turlar.Count; t++)
                {
                    var h = satir.Turlar[t];
                    var c = ws2.Cell(r + 2, 4 + t);
                    c.Value = h.Durum switch
                    {
                        CanliTurDurumu.Dogru => $"{ayar.RozetDogruMetni} ({h.VerilenHarf} +{h.Puan})",
                        CanliTurDurumu.Yanlis => $"{ayar.RozetYanlisMetni} ({h.VerilenHarf} {h.Puan})",
                        CanliTurDurumu.Bos => ayar.RozetBosMetni,
                        CanliTurDurumu.CevapVerdi => ayar.RozetCevapVerdiMetni,
                        _ => "-"
                    };
                }
            }
            ws2.Columns().AdjustToContents();

            var ws3 = wb.Worksheets.Add("Soru Analizi");
            var h3 = new[] { "Tur No", "Soru Metni", "Doğru Şık", "Doğru Sayısı", "Toplam Cevap", "Başarı (%)" };
            for (int i = 0; i < h3.Length; i++)
            {
                var cell = ws3.Cell(1, i + 1);
                cell.Value = h3[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                cell.Style.Font.FontColor = XLColor.White;
            }

            for (int i = 0; i < rapor.SoruAnalizleri.Count; i++)
            {
                var s = rapor.SoruAnalizleri[i];
                ws3.Cell(i + 2, 1).Value = s.SiraNo;
                ws3.Cell(i + 2, 2).Value = s.Metin;
                ws3.Cell(i + 2, 3).Value = s.DogruHarf;
                ws3.Cell(i + 2, 4).Value = s.DogruSayisi;
                ws3.Cell(i + 2, 5).Value = s.ToplamCevap;
                ws3.Cell(i + 2, 6).Value = s.DogruYuzdesi;
            }
            ws3.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return Results.File(
                ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"yarisma_raporu_{rapor.OdaKodu}.xlsx");
        });

        app.MapHub<YarismaHub>(Sabitler.HubYolu);

        lock (_kilit)
        {
            _app = app;
        }

        await app.StartAsync();
    }

    public static async Task DurdurAsync()
    {
        WebApplication? app;
        lock (_kilit)
        {
            app = _app;
            _app = null;
        }
        if (app != null)
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
