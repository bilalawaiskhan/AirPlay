using AirPlay;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Mail;

// Opt-in, at-most-once SMTP handoff. An interrupted send stays claimed for operator review.
public sealed class MailWorker(IConfiguration config, IDbContextFactory<Store> factory, ILogger<MailWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        var host = config["Smtp:Host"]; var sender = config["Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sender)) return;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await using var db = await factory.CreateDbContextAsync(token);
                var notices = await db.Notices.AsNoTracking().Where(n => n.MailState == "New" && n.Created > DateTime.UtcNow.AddHours(-1) && n.Player.EmailAlerts && n.Player.EmailConfirmed && !n.Player.UserName!.StartsWith("demo-") && (n.Player.Until == null || n.Player.Until < DateTime.UtcNow))
                .OrderBy(n => n.Id).Select(n => new { n.Id, n.Player.Email }).Take(30).ToListAsync(token);
                foreach (var item in notices)
                {
                    var target = db.Notices.Where(n => n.Id == item.Id);
                    if (await target.Where(n => n.MailState == "New").ExecuteUpdateAsync(x => x.SetProperty(n => n.MailState, "Claimed"), token) != 1) continue;
                    var status = "Failed";
                    try
                    {
                        using var client = new SmtpClient(host, config.GetValue("Smtp:Port", 587)) { EnableSsl = true };
                        if (config["Smtp:Username"] is string username) client.Credentials = new NetworkCredential(username, config["Smtp:Password"]);
                        using var mail = new MailMessage(sender, item.Email!, "AirPlay update", "There is a new notification in your AirPlay inbox. Sign in to view the details.");
                        await client.SendMailAsync(mail, token); status = "Accepted";
                    }
                    catch (Exception) when (!token.IsCancellationRequested) { log.LogWarning("SMTP handoff failed for notice {NoticeId}", item.Id); }
                    await target.ExecuteUpdateAsync(x => x.SetProperty(n => n.MailState, status), token);
                }
            }
            catch (Exception) when (!token.IsCancellationRequested) { log.LogWarning("Unable to process outbound notices"); }
        } while (await timer.WaitForNextTickAsync(token));
    }
}
