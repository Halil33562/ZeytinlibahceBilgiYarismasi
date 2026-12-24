using System.Net;
using System.Net.Sockets;
using System.Text;
using Ortak;

namespace Istemci.Servisler;

public class LanKesifServisi : IDisposable
{
    private CancellationTokenSource? _cts;

    public event Action<SunucuKesifDto>? SunucuBulundu;

    public void Baslat()
    {
        Durdur();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                using var udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, Sabitler.UdpKesifPort));

                while (!token.IsCancellationRequested)
                {
                    var sonuc = await udp.ReceiveAsync(token);
                    var metin = Encoding.UTF8.GetString(sonuc.Buffer);
                    var parcalar = metin.Split('|');
                    if (parcalar.Length >= 5 && parcalar[0] == Sabitler.UdpYayinOnEki)
                    {
                        var ad = parcalar[1];
                        var ip = parcalar[2];
                        var port = int.TryParse(parcalar[3], out var p) ? p : Sabitler.SunucuPort;
                        var oda = parcalar[4];
                        SunucuBulundu?.Invoke(new SunucuKesifDto(ad, ip, port, oda));
                    }
                }
            }
            catch
            {
            }
        }, token);
    }

    public void Durdur()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public void Dispose()
    {
        Durdur();
    }
}
