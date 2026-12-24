using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Ortak;

namespace Istemci.Servisler;

public partial class TemaVeAyarServisi : ObservableObject
{
    public static TemaVeAyarServisi Aktif { get; } = new();

    private string _sonTabanUrl = $"http://127.0.0.1:{Sabitler.SunucuPort}";

    [ObservableProperty] private SistemAyarlariDto _ayarlar = SistemAyarlariDto.Varsayilan();
    [ObservableProperty] private string _kurumAdi = "ZEYTİNLİBAHÇE TİCARET MTAL";
    [ObservableProperty] private string _yarismaBasligi = "Gerçek Zamanlı Bilgi Yarışması";
    [ObservableProperty] private string _pencereBasligi = "ZeytinliBahçe Ticaret MTAL - Bilgi Yarışması";
    [ObservableProperty] private ImageSource _logoKaynagi;
    [ObservableProperty] private double _logoYuksekligi = 96;
    [ObservableProperty] private bool _ustBarLogoGoster = true;
    [ObservableProperty] private bool _filigranGoster = true;
    [ObservableProperty] private double _filigranOpakligi = 0.06;
    [ObservableProperty] private string _imzaMetni = Sabitler.GelistiriciImzasi;
    [ObservableProperty] private bool _imzaGoster = true;
    [ObservableProperty] private string _sonSistemHatasi = string.Empty;
    [ObservableProperty] private bool _hataVar;

    public event Action<SistemAyarlariDto>? AyarlarUygulandi;

    public void HataKaydet(string kaynak, string mesaj)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            SonSistemHatasi = $"[{DateTime.Now:HH:mm:ss}] ({kaynak}) {mesaj}";
            HataVar = true;
        });
    }

    public void HatayiTemizle()
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            SonSistemHatasi = string.Empty;
            HataVar = false;
        });
    }

    private TemaVeAyarServisi()
    {
        _logoKaynagi = VarsayilanLogoYukle();
    }

    public static ImageSource VarsayilanLogoYukle()
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.UriSource = new Uri("pack://application:,,,/Varliklar/okul_logosu.jpg", UriKind.Absolute);
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    public void Uygula(SistemAyarlariDto yeni, string? tabanUrl = null)
    {
        if (!string.IsNullOrWhiteSpace(tabanUrl))
        {
            _sonTabanUrl = tabanUrl;
        }

        if (Application.Current == null) return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            Ayarlar = yeni;
            KurumAdi = string.IsNullOrWhiteSpace(yeni.KurumAdi) ? "ZEYTİNLİBAHÇE TİCARET MTAL" : yeni.KurumAdi;
            YarismaBasligi = string.IsNullOrWhiteSpace(yeni.YarismaBasligi) ? "Gerçek Zamanlı Bilgi Yarışması" : yeni.YarismaBasligi;
            PencereBasligi = string.IsNullOrWhiteSpace(yeni.PencereBasligi) ? $"{KurumAdi} - Bilgi Yarışması" : yeni.PencereBasligi;
            LogoYuksekligi = Math.Clamp(yeni.LogoYuksekligi, 48, 220);
            UstBarLogoGoster = yeni.UstBarLogoGoster;
            FiligranGoster = yeni.FiligranGoster;
            FiligranOpakligi = yeni.FiligranGoster ? Math.Clamp(yeni.FiligranOpakligi, 0.0, 0.40) : 0.0;
            ImzaMetni = string.IsNullOrWhiteSpace(yeni.AltImzaMetni) ? Sabitler.GelistiriciImzasi : yeni.AltImzaMetni;
            ImzaGoster = yeni.AltImzaGoster;

            if (!string.IsNullOrWhiteSpace(yeni.OzelLogoUrl))
            {
                try
                {
                    var tamUrl = yeni.OzelLogoUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        ? yeni.OzelLogoUrl
                        : $"{_sonTabanUrl}{yeni.OzelLogoUrl}";
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(tamUrl, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    LogoKaynagi = bmp;
                }
                catch
                {
                    LogoKaynagi = VarsayilanLogoYukle();
                }
            }
            else
            {
                LogoKaynagi = VarsayilanLogoYukle();
            }

            var res = Application.Current.Resources;

            var anaRenk = RenkCoz(yeni.AnaVurguRenk, "#2E6F40");
            var koyuRenk = RenkCoz(yeni.KurumsalKoyuRenk, "#1E293B");
            var arkaRenk = RenkCoz(yeni.ArkaPlanRenk, "#F8FAFC");
            var kartRenk = RenkCoz(yeni.KartArkaPlanRenk, "#FFFFFF");
            var kenarRenk = RenkCoz(yeni.KenarlikRenk, "#E2E8F0");

            res["ZeytinYesilFirca"] = DonmusFirca(anaRenk);
            res["ZeytinYesilKoyuFirca"] = DonmusFirca(RenkTonla(anaRenk, 0.80));
            res["ZeytinYesilAcikFirca"] = DonmusFirca(AcikTonUret(anaRenk, 0.12));

            res["LacivertFirca"] = DonmusFirca(koyuRenk);
            res["LacivertHoverFirca"] = DonmusFirca(RenkAc(koyuRenk, 0.18));
            res["ArkaPlanFirca"] = DonmusFirca(arkaRenk);
            res["KartFirca"] = DonmusFirca(kartRenk);
            res["KenarlikFirca"] = DonmusFirca(kenarRenk);

            res["RozetCevapVerdiFirca"] = DonmusFirca(RenkCoz(yeni.RozetCevapVerdiRenk, "#2563EB"));
            res["RozetDogruFirca"] = DonmusFirca(RenkCoz(yeni.RozetDogruRenk, "#16A34A"));
            res["RozetYanlisFirca"] = DonmusFirca(RenkCoz(yeni.RozetYanlisRenk, "#DC2626"));
            res["RozetBosFirca"] = DonmusFirca(RenkCoz(yeni.RozetBosRenk, "#64748B"));

            try
            {
                res["AnaFontAilesi"] = new FontFamily(string.IsNullOrWhiteSpace(yeni.FontAilesi) ? "Segoe UI" : yeni.FontAilesi);
            }
            catch
            {
                res["AnaFontAilesi"] = new FontFamily("Segoe UI");
            }

            var kose = Math.Clamp(yeni.KartKoseYaricapi, 0, 26);
            res["DinamikKartKose"] = new CornerRadius(kose);
            res["DinamikButonKose"] = new CornerRadius(Math.Max(0, Math.Round(kose * 0.7, 1)));
            res["SoruMetinBoyutu"] = Math.Clamp(yeni.SoruYaziBoyutu, 13, 42);
            res["SecenekMetinBoyutu"] = Math.Clamp(yeni.SecenekYaziBoyutu, 12, 34);
            res["ProjeksiyonSoruBoyutu"] = Math.Clamp(yeni.ProjeksiyonSoruYaziBoyutu, 16, 48);
            res["ProjeksiyonTakimBoyutu"] = Math.Clamp(yeni.ProjeksiyonTakimKartBoyutu, 14, 42);
            res["ProjeksiyonTabloBoyutu"] = Math.Clamp(yeni.ProjeksiyonTabloYaziBoyutu, 11, 28);
            res["IcerikMaksGenislik"] = Math.Clamp(yeni.IcerikMaksGenislik, 580, 1400);
            res["ElemanAltBosluk"] = new Thickness(0, 0, 0, Math.Clamp(yeni.ElemanlarArasiBosluk, 4, 32));

            AyarlarUygulandi?.Invoke(yeni);
        });
    }

    public static Color RenkCoz(string? hex, string yedekHex)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
            {
                var temiz = hex.Trim();
                if (!temiz.StartsWith('#')) temiz = "#" + temiz;
                return (Color)ColorConverter.ConvertFromString(temiz);
            }
        }
        catch
        {
        }
        return (Color)ColorConverter.ConvertFromString(yedekHex);
    }

    public static SolidColorBrush FircaUret(string? hex, string yedekHex = "#1E293B") =>
        DonmusFirca(RenkCoz(hex, yedekHex));

    private static SolidColorBrush DonmusFirca(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static Color RenkTonla(Color c, double carpan) =>
        Color.FromRgb(
            (byte)Math.Clamp((int)(c.R * carpan), 0, 255),
            (byte)Math.Clamp((int)(c.G * carpan), 0, 255),
            (byte)Math.Clamp((int)(c.B * carpan), 0, 255));

    private static Color RenkAc(Color c, double oran) =>
        Color.FromRgb(
            (byte)Math.Clamp((int)(c.R + (255 - c.R) * oran), 0, 255),
            (byte)Math.Clamp((int)(c.G + (255 - c.G) * oran), 0, 255),
            (byte)Math.Clamp((int)(c.B + (255 - c.B) * oran), 0, 255));

    private static Color AcikTonUret(Color c, double renkAgirligi) =>
        Color.FromRgb(
            (byte)Math.Clamp((int)(255 * (1 - renkAgirligi) + c.R * renkAgirligi), 0, 255),
            (byte)Math.Clamp((int)(255 * (1 - renkAgirligi) + c.G * renkAgirligi), 0, 255),
            (byte)Math.Clamp((int)(255 * (1 - renkAgirligi) + c.B * renkAgirligi), 0, 255));
}
