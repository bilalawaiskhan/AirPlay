using AirPlay;
using Microsoft.EntityFrameworkCore;

public class Worker(IDbContextFactory<Store> factory, ILogger<Worker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await using var db = await factory.CreateDbContextAsync(token);
                await using var tx = await db.Gate();
                await Scheduled.Tick(db);
                await db.SaveChangesAsync(token);
                await tx.CommitAsync(token);
            }
            catch (Exception e) when (!token.IsCancellationRequested) { log.LogError(e, "Scheduled update failed"); }
        } while (await timer.WaitForNextTickAsync(token));
    }
}
