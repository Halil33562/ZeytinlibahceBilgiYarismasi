using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Sunucu.Veritabani;

namespace Sunucu.Servisler;

public class KayitKuyruguServisi : BackgroundService
{
    private readonly Channel<Func<YarismaDbContext, Task>> _kanal =
        Channel.CreateUnbounded<Func<YarismaDbContext, Task>>(new UnboundedChannelOptions
        {
            SingleReader = true
        });

    private readonly IServiceScopeFactory _scopeFactory;

    public KayitKuyruguServisi(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public void Ekle(Func<YarismaDbContext, Task> islem)
    {
        _kanal.Writer.TryWrite(islem);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var islem in _kanal.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<YarismaDbContext>();
                await islem(db);
            }
            catch
            {
            }
        }
    }
}
