using System.Globalization;
using System.Text.RegularExpressions;

namespace Ortak;

public static class MetinYardimcisi
{
    private static readonly CultureInfo TrKultur = CultureInfo.GetCultureInfo("tr-TR");

    public static string TakimKoduUret(string? takimAdi)
    {
        var temiz = Regex.Replace((takimAdi ?? string.Empty).Trim(), @"\s+", " ");
        return temiz.ToUpper(TrKultur);
    }
}

public static class Sabitler
{
    public const int SunucuPort = 5088;
    public const int UdpKesifPort = 5089;
    public const string HubYolu = "/yarismahub";
    public const string VarsayilanYoneticiSifresi = "ogretmen1!";
    public const string VarsayilanSuperAdminKimligi = "Z3ytN1i86c3";
    public const int VarsayilanAgGecikmeToleransiMs = 250;
    public const string UdpYayinOnEki = "ZMTAL_YARISMA_SUNUCU";
    public const string GelistiriciImzasi = "Developed by Halil Türkan";
}

public enum YarismaDurumu
{
    Beklemede = 0,
    SoruAcik = 1,
    SoruKapandi = 2,
    Tamamlandi = 3
}

public enum CanliTurDurumu
{
    Bekleniyor = 0,
    CevapVerdi = 1,
    Dogru = 2,
    Yanlis = 3,
    Bos = 4
}

public static class UzaktanKomutTipleri
{
    public const string ZorlaOdayaSok = "ZorlaOdayaSok";
    public const string TamEkranKilitle = "TamEkranKilitle";
    public const string KilitKaldir = "KilitKaldir";
    public const string GirisEkraninaDondur = "GirisEkraninaDondur";
    public const string AnlikMesajGoster = "AnlikMesajGoster";
    public const string PingYoklama = "PingYoklama";
}

public static class HubMetotlari
{
    public const string CihazKaydet = "CihazKaydet";
    public const string CihazDurumGuncelle = "CihazDurumGuncelle";
    public const string PingYaniti = "PingYaniti";
    public const string BagliCihazlariAl = "BagliCihazlariAl";
    public const string UzaktanKomutGonder = "UzaktanKomutGonder";
    public const string LoglariAl = "LoglariAl";
    public const string LoglariTemizle = "LoglariTemizle";

    public const string YoneticiBaglan = "YoneticiBaglan";
    public const string ProjeksiyonBaglan = "ProjeksiyonBaglan";
    public const string TakimKatil = "TakimKatil";
    public const string SenkronDurumAl = "GetSyncSnapshot";
    public const string CanliAnalizAl = "GetLiveAnalytics";
    public const string CevapGonder = "CevapGonder";
    public const string YarismaOlustur = "YarismaOlustur";
    public const string SoruyuBaslat = "SoruyuBaslat";
    public const string SoruyuBitir = "SoruyuBitir";
    public const string SonrakiSoru = "SonrakiSoru";
    public const string YarismayiBitir = "YarismayiBitir";
    public const string TakimAt = "TakimAt";

    public const string BelirliSoruyaGec = "BelirliSoruyaGec";
    public const string TuruSifirlaVeTekrarlat = "TuruSifirlaVeTekrarlat";
    public const string EkSureEkle = "EkSureEkle";
    public const string TakimPuaniDuzenle = "TakimPuaniDuzenle";
    public const string TakimAdiDuzenle = "TakimAdiDuzenle";
    public const string ManuelTakimEkle = "ManuelTakimEkle";
    public const string TumPuanlariSifirla = "TumPuanlariSifirla";
    public const string CanliDuyuruGonder = "CanliDuyuruGonder";
}

public static class HubOlaylari
{
    public const string DurumGuncellendi = "DurumGuncellendi";
    public const string SoruYayinlandi = "SoruYayinlandi";
    public const string SoruSonuclandi = "SoruSonuclandi";
    public const string CevapSayisiGuncellendi = "CevapSayisiGuncellendi";
    public const string CanliAnalizGuncellendi = "CanliAnalizGuncellendi";
    public const string KatilimciListesiGuncellendi = "KatilimciListesiGuncellendi";
    public const string AyarlarGuncellendi = "AyarlarGuncellendi";
    public const string CanliDuyuruGuncellendi = "CanliDuyuruGuncellendi";
    public const string BagliCihazlarGuncellendi = "BagliCihazlarGuncellendi";
    public const string UzaktanKomutAlindi = "UzaktanKomutAlindi";
    public const string YeniLogEklendi = "YeniLogEklendi";
    public const string YarismaBitti = "YarismaBitti";
    public const string Atildiniz = "Atildiniz";
}
