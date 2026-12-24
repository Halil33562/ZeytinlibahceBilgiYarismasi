using System.Net;
using System.Net.Sockets;
using System.Text;
using Ortak;

namespace Sunucu.Servisler;

public class UdpKesifServisi : BackgroundService
{
    private readonly YarismaMotoruServisi _motor;

    public UdpKesifServisi(YarismaMotoruServisi motor)
    {
        _motor = motor;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var udp = new UdpClient();
        udp.EnableBroadcast = true;
        var hedef = new IPEndPoint(IPAddress.Broadcast, Sabitler.UdpKesifPort);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var ip = YerelIpBul();
                var ayar = _motor.AyarlariAl();
                var kurum = string.IsNullOrWhiteSpace(ayar.KurumAdi) ? Environment.MachineName : ayar.KurumAdi.Replace("|", "-");
                var port = SunucuBaslatici.AktifPort;
                var mesaj = $"{Sabitler.UdpYayinOnEki}|{kurum} ({Environment.MachineName})|{ip}|{port}|{_motor.OdaKodu}";
                var bytes = Encoding.UTF8.GetBytes(mesaj);
                await udp.SendAsync(bytes, bytes.Length, hedef);
            }
            catch
            {
            }

            try
            {
                await Task.Delay(2000, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    private static string YerelIpBul()
    {
        try
        {
            using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
            s.Connect("8.8.8.8", 65530);
            if (s.LocalEndPoint is IPEndPoint ep)
            {
                return ep.Address.ToString();
            }
        }
        catch
        {
        }
        return "127.0.0.1";
    }
}
