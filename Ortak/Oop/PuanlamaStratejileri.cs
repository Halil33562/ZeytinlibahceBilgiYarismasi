namespace Ortak.Oop;

/// <summary>
/// Puanlama davranışını soyutlayan OOP arayüzü (Interface).
/// </summary>
public interface IPuanlamaStratejisi
{
    string StratejiKodu { get; }
    string StratejiAdi { get; }
    string MimariAciklama { get; }

    int PuanHesapla(
        int temelPuan,
        int sureSaniye,
        long tepkiMs,
        bool dogruMu,
        int ardisikDogruSayisi,
        SistemAyarlariDto ayarlar);
}

/// <summary>
/// Tüm puanlama sınıflarının türediği soyut temel sınıf (Abstract Base Class - Kalıtım &amp; Kapsülleme).
/// </summary>
public abstract class PuanlamaStratejisiBase : IPuanlamaStratejisi
{
    public abstract string StratejiKodu { get; }
    public abstract string StratejiAdi { get; }
    public abstract string MimariAciklama { get; }

    public int PuanHesapla(
        int temelPuan,
        int sureSaniye,
        long tepkiMs,
        bool dogruMu,
        int ardisikDogruSayisi,
        SistemAyarlariDto ayarlar)
    {
        var guvenliTemelPuan = Math.Max(0, temelPuan);
        var guvenliSureMs = Math.Max(1000.0, sureSaniye * 1000.0);
        var guvenliTepkiMs = Math.Clamp(tepkiMs, 0L, (long)guvenliSureMs);

        if (dogruMu)
        {
            return DogruCevapPuaniHesapla(guvenliTemelPuan, guvenliSureMs, guvenliTepkiMs, ardisikDogruSayisi, ayarlar);
        }

        return YanlisCevapCezasiHesapla(guvenliTemelPuan, ayarlar);
    }

    // Alt sınıfların ezebileceği (Polymorphism - virtual/override) metotlar
    protected abstract int DogruCevapPuaniHesapla(
        int temelPuan,
        double toplamSureMs,
        long tepkiMs,
        int ardisikDogruSayisi,
        SistemAyarlariDto ayarlar);

    protected virtual int YanlisCevapCezasiHesapla(int temelPuan, SistemAyarlariDto ayarlar)
    {
        if (!ayarlar.YanlisCezaAktif || ayarlar.YanlisCezaYuzdesi <= 0)
        {
            return 0;
        }

        return -(int)Math.Round(temelPuan * (ayarlar.YanlisCezaYuzdesi / 100.0));
    }

    protected int HizBonusuHesapla(int temelPuan, double toplamSureMs, long tepkiMs, int maksYuzde)
    {
        if (maksYuzde <= 0) return 0;
        var kalanOran = Math.Clamp(1.0 - (tepkiMs / toplamSureMs), 0.0, 1.0);
        return (int)Math.Round(temelPuan * (maksYuzde / 100.0) * kalanOran);
    }

    protected int SeriBonusuHesapla(int ardisikDogruSayisi, int seriBasinaPuan)
    {
        if (ardisikDogruSayisi < 2 || seriBasinaPuan <= 0) return 0;
        return (ardisikDogruSayisi - 1) * seriBasinaPuan;
    }
}

/// <summary>
/// 1. Türetilmiş Sınıf: Klasik sabit puanlama (Hız veya seri bonusu yok).
/// </summary>
public sealed class KlasikSabitPuanlamaStratejisi : PuanlamaStratejisiBase
{
    public override string StratejiKodu => "KlasikSabit";
    public override string StratejiAdi => "Klasik Sabit Puanlama";
    public override string MimariAciklama => "Doğru cevaba yalnızca sorunun temel puanını verir; hız veya seri farkı uygulanmaz.";

    protected override int DogruCevapPuaniHesapla(int temelPuan, double toplamSureMs, long tepkiMs, int ardisikDogruSayisi, SistemAyarlariDto ayarlar)
    {
        return temelPuan;
    }
}

/// <summary>
/// 2. Türetilmiş Sınıf: Hız odaklı rekabetçi puanlama.
/// </summary>
public sealed class HizOdakliPuanlamaStratejisi : PuanlamaStratejisiBase
{
    public override string StratejiKodu => "HizOdakli";
    public override string StratejiAdi => "Hız Odaklı Rekabetçi Puanlama";
    public override string MimariAciklama => "Tepki süresine göre kalan süre oranında dinamik hız bonusu ekler.";

    protected override int DogruCevapPuaniHesapla(int temelPuan, double toplamSureMs, long tepkiMs, int ardisikDogruSayisi, SistemAyarlariDto ayarlar)
    {
        var yuzde = Math.Max(10, ayarlar.MaksHizBonusuYuzdesi);
        return temelPuan + HizBonusuHesapla(temelPuan, toplamSureMs, tepkiMs, yuzde);
    }
}

/// <summary>
/// 3. Türetilmiş Sınıf: Seri (Streak) Kombo puanlama.
/// </summary>
public sealed class SeriKomboPuanlamaStratejisi : PuanlamaStratejisiBase
{
    public override string StratejiKodu => "SeriKombo";
    public override string StratejiAdi => "Seri (Streak) Kombo Puanlama";
    public override string MimariAciklama => "Üst üste yapılan her doğru cevap serisinde katlanarak artan kombo bonusu verir.";

    protected override int DogruCevapPuaniHesapla(int temelPuan, double toplamSureMs, long tepkiMs, int ardisikDogruSayisi, SistemAyarlariDto ayarlar)
    {
        var seriPuan = Math.Max(10, ayarlar.SeriBasinaBonusPuan);
        return temelPuan + SeriBonusuHesapla(ardisikDogruSayisi, seriPuan);
    }
}

/// <summary>
/// 4. Türetilmiş Sınıf: Dinamik Kural Motoru (Tüm aktif kuralları birleştiren polimorfik strateji).
/// </summary>
public sealed class DinamikKuralMotoruStratejisi : PuanlamaStratejisiBase
{
    public override string StratejiKodu => "DinamikMotor";
    public override string StratejiAdi => "Dinamik Kural Motoru (Tam Kontrol)";
    public override string MimariAciklama => "Nesne Denetçisi'ndeki Hız, Seri ve Ceza özelliklerini birlikte değerlendiren esnek strateji.";

    protected override int DogruCevapPuaniHesapla(int temelPuan, double toplamSureMs, long tepkiMs, int ardisikDogruSayisi, SistemAyarlariDto ayarlar)
    {
        int hiz = ayarlar.HizBonusuAktif
            ? HizBonusuHesapla(temelPuan, toplamSureMs, tepkiMs, ayarlar.MaksHizBonusuYuzdesi)
            : 0;

        int seri = ayarlar.SeriBonusuAktif
            ? SeriBonusuHesapla(ardisikDogruSayisi, ayarlar.SeriBasinaBonusPuan)
            : 0;

        return temelPuan + hiz + seri;
    }
}

/// <summary>
/// Factory Pattern (Fabrika Deseni): Seçilen strateji koduna göre ilgili polimorfik nesneyi üretir.
/// </summary>
public static class PuanlamaStratejiFabrikasi
{
    private static readonly IReadOnlyList<IPuanlamaStratejisi> TumStratejiler = new IPuanlamaStratejisi[]
    {
        new DinamikKuralMotoruStratejisi(),
        new KlasikSabitPuanlamaStratejisi(),
        new HizOdakliPuanlamaStratejisi(),
        new SeriKomboPuanlamaStratejisi()
    };

    public static IReadOnlyList<IPuanlamaStratejisi> Listele() => TumStratejiler;

    public static IPuanlamaStratejisi Olustur(string? stratejiKodu)
    {
        return TumStratejiler.FirstOrDefault(s =>
                   string.Equals(s.StratejiKodu, stratejiKodu, StringComparison.OrdinalIgnoreCase))
               ?? TumStratejiler[0];
    }
}
