using System.IO;
using System.Media;

namespace Istemci.Servisler;

/// <summary>
/// Harici ses dosyasına ihtiyaç duymadan .exe içinde gömülü olarak
/// yarışma zili ve geri sayım gerilim melodisi üreten ses servisi.
/// </summary>
public static class SesEfektServisi
{
    private const int OrnekHizi = 22050;
    private static readonly object _kilit = new();
    private static SoundPlayer? _gerilimOynatici;
    private static readonly byte[] _gerilimWav;
    private static readonly byte[] _baslangicZiliWav;
    private static readonly byte[] _bitisZiliWav;

    static SesEfektServisi()
    {
        _baslangicZiliWav = ZilOlustur(new[] { (659.25, 0.14), (880.0, 0.34) }); // Mi5 -> La5 parlak zil
        _bitisZiliWav = ZilOlustur(new[] { (783.99, 0.14), (523.25, 0.38) });     // Sol5 -> Do5 bitiş zili
        _gerilimWav = GerilimMelodisiOlustur();
    }

    public static void BaslangicZiliCal(bool sesAktif)
    {
        if (!sesAktif) return;
        GerilimMelodisiDurdur();
        OynatTek(_baslangicZiliWav);
    }

    public static void BitisZiliCal(bool sesAktif)
    {
        GerilimMelodisiDurdur();
        if (!sesAktif) return;
        OynatTek(_bitisZiliWav);
    }

    public static void GerilimMelodisiBaslat(bool sesAktif)
    {
        if (!sesAktif) return;
        lock (_kilit)
        {
            try
            {
                _gerilimOynatici?.Stop();
                _gerilimOynatici?.Dispose();
                var ms = new MemoryStream(_gerilimWav);
                _gerilimOynatici = new SoundPlayer(ms);
                _gerilimOynatici.PlayLooping();
            }
            catch
            {
            }
        }
    }

    public static void GerilimMelodisiDurdur()
    {
        lock (_kilit)
        {
            try
            {
                _gerilimOynatici?.Stop();
                _gerilimOynatici?.Dispose();
                _gerilimOynatici = null;
            }
            catch
            {
            }
        }
    }

    private static void OynatTek(byte[] wavVerisi)
    {
        _ = Task.Run(() =>
        {
            try
            {
                using var ms = new MemoryStream(wavVerisi);
                using var player = new SoundPlayer(ms);
                player.Play();
            }
            catch
            {
            }
        });
    }

    private static byte[] ZilOlustur((double Frekans, double SureSn)[] notalar)
    {
        var ornekler = new List<short>();
        foreach (var (frekans, sure) in notalar)
        {
            int adet = (int)(OrnekHizi * sure);
            for (int i = 0; i < adet; i++)
            {
                double t = (double)i / OrnekHizi;
                double zarf = Math.Exp(-t * 6.5) * Math.Min(1.0, i / 120.0);
                double dalga =
                    Math.Sin(2 * Math.PI * frekans * t) * 0.65 +
                    Math.Sin(2 * Math.PI * frekans * 2.0 * t) * 0.22 +
                    Math.Sin(2 * Math.PI * frekans * 3.0 * t) * 0.08;
                short val = (short)Math.Clamp(dalga * zarf * 26000, short.MinValue, short.MaxValue);
                ornekler.Add(val);
            }
        }
        return WavPaketle(ornekler.ToArray());
    }

    private static byte[] GerilimMelodisiOlustur()
    {
        // 2.0 saniyelik döngüsel gerilim ritmi (Bas vuruşu + tik-tak nabız + gizemli akor)
        double toplamSure = 2.0;
        int adet = (int)(OrnekHizi * toplamSure);
        var ornekler = new short[adet];
        double[] melodiNotalari = { 220.0, 261.63, 246.94, 293.66 }; // La3 - Do4 - Si3 - Re4

        for (int i = 0; i < adet; i++)
        {
            double t = (double)i / OrnekHizi;
            double vurusIci = t % 0.5; // Her 0.5 saniyede bir nabız
            int adim = (int)(t / 0.5) % 4;

            // Bas kalp atışı
            double basZarf = Math.Exp(-vurusIci * 12.0);
            double basFrekans = adim % 2 == 0 ? 110.0 : 98.0;
            double bas = Math.Sin(2 * Math.PI * basFrekans * t) * basZarf * 0.42;

            // Saat tik-tak gerilimi
            double tikZarf = vurusIci < 0.035 ? Math.Exp(-vurusIci * 90.0) : 0.0;
            double tikFrekans = adim % 2 == 0 ? 1320.0 : 990.0;
            double tik = Math.Sin(2 * Math.PI * tikFrekans * t) * tikZarf * 0.28;

            // Hafif gerilim melodisi
            double melZarf = Math.Exp(-vurusIci * 4.5) * Math.Min(1.0, vurusIci * 40.0);
            double mel = Math.Sin(2 * Math.PI * melodiNotalari[adim] * t) * melZarf * 0.20;

            double toplam = bas + tik + mel;
            ornekler[i] = (short)Math.Clamp(toplam * 24000, short.MinValue, short.MaxValue);
        }

        return WavPaketle(ornekler);
    }

    private static byte[] WavPaketle(short[] pcm)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        int veriBoyutu = pcm.Length * 2;
        bw.Write("RIFF".ToCharArray());
        bw.Write(36 + veriBoyutu);
        bw.Write("WAVE".ToCharArray());
        bw.Write("fmt ".ToCharArray());
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(OrnekHizi);
        bw.Write(OrnekHizi * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data".ToCharArray());
        bw.Write(veriBoyutu);
        foreach (var s in pcm)
        {
            bw.Write(s);
        }
        return ms.ToArray();
    }
}
