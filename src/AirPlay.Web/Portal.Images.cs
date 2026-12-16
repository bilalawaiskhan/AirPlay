using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    async Task Upload(InputFileChangeEventArgs e, string kind)
    {
        try
        {
            await using var db = await Factory.CreateDbContextAsync();
            var user = await Actor(db);
            Require(kind != "venue" || admin);
            var file = e.File;
            Require(file.Size <= Pictures.Limit && file.ContentType == "image/png" && file.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase), "Select a PNG up to 2 MB.");
            await using var input = file.OpenReadStream(Pictures.Limit);
            using var ms = new MemoryStream();
            await input.CopyToAsync(ms);
            var bytes = Pictures.Clean(ms.ToArray());
            var dir = Directory.CreateDirectory(Path.Combine(Hosting.ContentRootPath, "App_Data"));
            var key = Guid.NewGuid().ToString("N") + ".png";
            await File.WriteAllBytesAsync(Path.Combine(dir.FullName, key), bytes);
            var url = "/pictures/" + key;
            if (kind == "venue") venue.Image = url; else if (kind == "team") team.Logo = url; else draft.Photo = url;
            message = "PNG ready. Save your changes to use it.";
        }
        catch (Refused error) { message = error.Message; }
        catch (Exception) { message = "Upload failed. Check PNG format and storage."; }
    }

    IEnumerable<Group> Owned() => games.Where(g => g.Booking.OwnerId == id && !g.Cancelled && g.Booking.Start > Now).Select(g => new Group(g.Id, false, g.Title, "", id, g.Private, true)).Concat(teams.Where(t => t.CaptainId == id).Select(t => new Group(t.Id, true, t.Name, "", id, t.Private, true)));
    Task WithdrawInvite(Seat row) => Change("Withdraw invite", row.Id.ToString(), async (db, p) =>
    {
        Require(await db.Seats.AnyAsync(s => s.Id == row.Id && s.Status == "Invited" && s.SenderId == id));
        await Rosters.Update(db, p, row.GameId ?? row.TeamId!.Value, row.TeamId != null, row.PlayerId, "Remove");
    });
    void EditGroup(Group group)
    {
        if (group.IsTeam) { team = teams.Single(t => t.Id == group.Key); Go("Teams"); }
        else { game = games.Single(g => g.Id == group.Key); Go("Matches"); }
    }
    Task Assign(int key) => Change("Position", key.ToString(), async (db, p) =>
    {
        var r = await db.Seats.Include(x => x.Game!).ThenInclude(g => g.Booking).SingleAsync(x => x.Id == key);
        Require(r.Game?.Booking.OwnerId == id && r.Status == "Joined" && !r.Game.Cancelled && r.Game.Booking.Start > Now);
        var choices = await db.Sports.Where(x => x.Id == r.Game!.Booking.SportId).Select(x => x.Positions).SingleAsync();
        Require(!position.Contains(',') && Recommendations.Common(position, choices), "Assign a single position listed for this sport.");
        r.Position = position;
    });

    int chatLimit = 50;
    Dictionary<int, int> unread = [];
    async Task MorePosts() { chatLimit += 50; await Refresh(); }
    Task MarkChat(int key) => Change("Chat read", key.ToString(), async (db, p) =>
    {
        var row = await db.Seats.SingleAsync(x => x.GameId == key && x.PlayerId == id && x.Status == "Joined");
        row.ChatRead = Now;
    });
    Task Mark(int key) => Change("Read", key.ToString(), async (db, p) =>
    {
        var row = await db.Notices.SingleAsync(x => x.Id == key && x.PlayerId == id); row.Read = true;
    });
    Task Flag(int key) => Change("Report message", key.ToString(), async (db, p) =>
    {
        var post = await db.Posts.SingleAsync(x => x.Id == key);
        Require(await db.Seats.AnyAsync(s => s.PlayerId == id && s.GameId == post.GameId && s.Status == "Joined"));
        db.Tickets.Add(new() { AuthorId = id, Kind = "Chat report", Subject = $"Message #{key} in match #{post.GameId}", Body = post.Body });
    });
    Task Moderate(int key) => Change("Hide message", key.ToString(), async (db, p) =>
    {
        var post = await db.Posts.Include(x => x.Game).ThenInclude(x => x.Booking).SingleAsync(x => x.Id == key);
        Require(admin || post.Game.Booking.OwnerId == id);
        post.Hidden = true;
    });

}
