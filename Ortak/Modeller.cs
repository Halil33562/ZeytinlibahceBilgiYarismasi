namespace Ortak;

public record SecenekDto(int Id, string Harf, string Metin);

public record SoruDto(
    int Id,
    int SiraNo,
    string Metin,
    string? GorselUrl,
    int SureSaniye,
    int TemelPuan,
    List<SecenekDto> Secenekler
);

public record YoneticiSoruDto(
    int Id,
    int SiraNo,
    string Metin,
    string? GorselYolu,
    int SureSaniye,
    int TemelPuan,
    string DogruHarf,
    List<SecenekDto> Secenekler
);

public record SoruKaydetIstegi(
    int? Id,
    string Metin,
    string? GorselYolu,
    int SureSaniye,
    int TemelPuan,
    string DogruHarf,
    List<SecenekDto> Secenekler
);

public record SoruSiraDegistirIstegi(int SoruId, int Yon);

public record BagliCihazDto(
    string ConnectionId,
    string BilgisayarAdi,
    string IpAdresi,
    string AktifEkran,
    string? TakimAdi,
    bool KilitModunda,
    string BaglanmaSaati,
    string SonGorulmeSaati,
    int SonPingMs
);

public record UzaktanKomutDto(
    string KomutTipi,
    string? Parametre1 = null,
    string? Parametre2 = null
);

public record SistemLogDto(
    long Id,
    string Saat,
    string Kategori,
    string Kaynak,
    string Mesaj
);

public record TakimDurumDto(
    string TakimKodu,
    string TakimAdi,
    int ToplamPuan,
    int DogruSayisi,
    int YanlisSayisi,
    int BosSayisi,
    double OrtalamaTepkiMs,
    bool Cevrimici,
    CanliTurDurumu AktifTurDurumu = CanliTurDurumu.Bekleniyor,
    int SonTurPuani = 0
);

public record SecenekDagilimiDto(string Harf, int Adet);

public record SoruSonucDto(
    int SoruId,
    string DogruHarf,
    List<SecenekDagilimiDto> Dagilim,
    List<TakimDurumDto> Siralama
);

public record SenkronDurumDto(
    string OdaKodu,
    YarismaDurumu Durum,
    int AktifSoruIndex,
    int ToplamSoruSayisi,
    SoruDto? AktifSoru,
    int KalanSureSaniye,
    int KendiPuani,
    int KendiSirasi,
    bool BuSoruyuCevapladi,
    string? VerilenHarf,
    string? DogruHarf,
    int CevaplayanSayisi,
    int ToplamKatilimci,
    List<TakimDurumDto> Katilimcilar,
    List<SecenekDagilimiDto> SonDagilim,
    string? CanliDuyuru = null
);

public record SunucuKesifDto(string Ad, string Ip, int Port, string OdaKodu);

public record SoruAnalizDto(
    int SoruId,
    int SiraNo,
    string Metin,
    int DogruSayisi,
    int ToplamCevap,
    double DogruYuzdesi,
    string DogruHarf = "",
    int TemelPuan = 100
);

public record CanliTurHucresiDto(
    int SoruId,
    int TurNo,
    CanliTurDurumu Durum,
    string? VerilenHarf,
    int Puan,
    long TepkiMs
);

public record CanliTakimMatrisSatiriDto(
    int Sira,
    string TakimKodu,
    string TakimAdi,
    int ToplamPuan,
    int DogruSayisi,
    int YanlisSayisi,
    int BosSayisi,
    double OrtalamaTepkiMs,
    bool Cevrimici,
    CanliTurDurumu AktifTurDurumu,
    List<CanliTurHucresiDto> Turlar
);

public record CanliAnalizDto(
    string OdaKodu,
    YarismaDurumu Durum,
    int AktifTurNo,
    int ToplamTurSayisi,
    string AktifSoruMetni,
    string? AktifSoruGorselUrl,
    int AktifSoruTemelPuan,
    int KalanSureSaniye,
    int ToplamSureSaniye,
    string? AciklananDogruHarf,
    string? AciklananDogruMetin,
    int CevaplayanTakimSayisi,
    int ToplamTakimSayisi,
    bool GerilimModuAktif,
    List<TakimDurumDto> Siralama,
    List<SoruAnalizDto> SoruAnalizleri,
    List<CanliTakimMatrisSatiriDto> Matris,
    List<SecenekDagilimiDto> SonDagilim,
    string? CanliDuyuru = null,
    List<SecenekDto>? AktifSoruSecenekleri = null
);

public class SistemAyarlariDto
{
    // Kurum & Marka
    public string KurumAdi { get; set; } = "ZEYTİNLİBAHÇE TİCARET MTAL";
    public string YarismaBasligi { get; set; } = "Gerçek Zamanlı Bilgi Yarışması";
    public string PencereBasligi { get; set; } = "ZeytinliBahçe Ticaret MTAL - Bilgi Yarışması";
    public string? OzelLogoUrl { get; set; }
    public double LogoYuksekligi { get; set; } = 96;
    public bool UstBarLogoGoster { get; set; } = true;
    public bool FiligranGoster { get; set; } = true;
    public double FiligranOpakligi { get; set; } = 0.06;
    public string AltImzaMetni { get; set; } = Sabitler.GelistiriciImzasi;
    public bool AltImzaGoster { get; set; } = true;

    // Giriş Ekranı
    public bool TakimGirisiAcik { get; set; } = true;
    public string GirisKilitMesaji { get; set; } = "Yarışma hazırlık aşamasındadır. Lütfen öğretmenin odayı açmasını bekleyin.";
    public string TakimAdiAlanEtiketi { get; set; } = "Takım Adı";
    public string OdaKoduAlanEtiketi { get; set; } = "Oda Kodu";
    public string KatilButonMetni { get; set; } = "Yarışmaya Katıl";
    public bool GelismisIpSecimiGoster { get; set; } = true;

    // Yarışmacı Ekranı & Sürüklenebilir Blok Dizilimi
    public string LobiBaslikMetni { get; set; } = "Bekleme Lobisine Katıldınız";
    public string LobiBeklemeMesaji { get; set; } = "Öğretmenin soruyu başlatması bekleniyor...";
    public bool YarismaciPuanRozetiGoster { get; set; } = true;
    public bool YarismaciSureCubuguGoster { get; set; } = true;
    public double SoruGorselMaksYukseklik { get; set; } = 230;
    public int BitisEkraniIlkKacTakim { get; set; } = 10;
    public bool KlavyeKisayollariAktif { get; set; } = true;
    public bool CevapDegistirmeyeIzinVer { get; set; } = false;

    // Sürüklenebilir Ekran Eleman Sırası ve Konum Ofsetleri ("SureBar,SoruKarti,Secenekler,DurumCubugu")
    public string YarismaciDuzenSirasi { get; set; } = "SureBar,SoruKarti,Secenekler,DurumCubugu";
    public double ElemanlarArasiBosluk { get; set; } = 12;
    public double IcerikMaksGenislik { get; set; } = 880;

    // Projeksiyon (2. Pencere)
    public bool ProjeksiyonUstBannerGoster { get; set; } = true;
    public bool ProjeksiyonSoruKartiGoster { get; set; } = true;
    public bool ProjeksiyonTakimRozetSeridiGoster { get; set; } = true;
    public bool ProjeksiyonMatrisTablosuGoster { get; set; } = true;
    public bool ProjeksiyondaCevapSayaciGoster { get; set; } = true;
    public bool TurSonundaSecilenHarfiGoster { get; set; } = true;
    public bool SonIkiSorudaGerilimModu { get; set; } = false;
    public int GerilimModuSonKacSoru { get; set; } = 2;
    public bool ProjeksiyonOtomatikTamEkran { get; set; } = false;

    // Tema, Yazı Tipi ve Punto (pt) Boyutları
    public string FontAilesi { get; set; } = "Segoe UI";
    public double SoruYaziBoyutu { get; set; } = 20;
    public double SecenekYaziBoyutu { get; set; } = 16;
    public double ProjeksiyonSoruYaziBoyutu { get; set; } = 28;
    public double ProjeksiyonTakimKartBoyutu { get; set; } = 22;
    public double ProjeksiyonTabloYaziBoyutu { get; set; } = 15;
    public string AnaVurguRenk { get; set; } = "#2E6F40";
    public string KurumsalKoyuRenk { get; set; } = "#1E293B";
    public string ArkaPlanRenk { get; set; } = "#F8FAFC";
    public string KartArkaPlanRenk { get; set; } = "#FFFFFF";
    public string KenarlikRenk { get; set; } = "#E2E8F0";
    public double KartKoseYaricapi { get; set; } = 10;

    // Durum Etiketleri ve Renkleri
    public string RozetBekleniyorMetni { get; set; } = "Cevap Bekleniyor";
    public string RozetCevapVerdiMetni { get; set; } = "İşaretlendi";
    public string RozetCevapVerdiRenk { get; set; } = "#2563EB";
    public string RozetDogruMetni { get; set; } = "Doğru";
    public string RozetDogruRenk { get; set; } = "#16A34A";
    public string RozetYanlisMetni { get; set; } = "Yanlış";
    public string RozetYanlisRenk { get; set; } = "#DC2626";
    public string RozetBosMetni { get; set; } = "Boş";
    public string RozetBosRenk { get; set; } = "#64748B";

    // Puanlama Kuralları
    public string PuanlamaStratejiKodu { get; set; } = "DinamikMotor";
    public bool HizBonusuAktif { get; set; } = true;
    public int MaksHizBonusuYuzdesi { get; set; } = 25;
    public bool SeriBonusuAktif { get; set; } = false;
    public int SeriBasinaBonusPuan { get; set; } = 15;
    public bool YanlisCezaAktif { get; set; } = false;
    public int YanlisCezaYuzdesi { get; set; } = 25;
    public bool EksiPuanaIzinVer { get; set; } = false;
    public int VarsayilanSure { get; set; } = 20;
    public int VarsayilanPuan { get; set; } = 100;

    // Akış, Ağ & Güvenlik
    public int OdaKoduUzunlugu { get; set; } = 5;
    public bool HerkesCevaplayincaOtomatikBitir { get; set; } = false;
    public bool OtomatikSonrakiSoruyaGec { get; set; } = false;
    public int OtomatikGecisBeklemeSaniye { get; set; } = 6;
    public bool GecKatilimaIzinVer { get; set; } = true;
    public bool SesEfektleriAktif { get; set; } = true;
    public string YoneticiSifresi { get; set; } = Sabitler.VarsayilanYoneticiSifresi;
    public string SuperAdminKimligi { get; set; } = Sabitler.VarsayilanSuperAdminKimligi;
    public int AgGecikmeToleransiMs { get; set; } = Sabitler.VarsayilanAgGecikmeToleransiMs;
    public int VarsayilanPort { get; set; } = Sabitler.SunucuPort;

    public static SistemAyarlariDto Varsayilan() => new();
}

public record GirisDogrulamaIstegi(string GirilenKimlik);

public record GirisDogrulamaSonucu(bool Basarili, string Rol, string Mesaj);
