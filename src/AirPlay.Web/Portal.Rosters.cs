using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    List<Seat> invitations = [];
    readonly Dictionary<(bool Team, int Key), string> inviteNotes = [];
    readonly Dictionary<int, string> positions = [];
    List<Game> games = [];
    List<Team> teams = [];
    List<Player> players = [];
    List<Seat> seats = [];
    List<Post> posts = [];
    Game game = new();
    Team team = new() { SportId = 1 };
    bool mine;
    int chat;
    readonly Dictionary<int, string> messages = [];
    async Task LoadMore(Store db)
    {
        invitations = await db.Seats.Include(s => s.Game).Include(s => s.Team).Include(s => s.Player).Where(s => s.Sent != null && (s.SenderId == id || s.PlayerId == id)).OrderByDescending(s => s.Sent).Take(100).ToListAsync();
        var permitted = db.Seats.Where(s => s.PlayerId == id && (s.Status == "Joined" || s.Status == "Invited" && s.Expires > Now));
        games = await db.Games.Include(g => g.Booking).ThenInclude(b => b.Venue)
        .Where(g => admin || !g.Private && !g.Cancelled || g.Booking.OwnerId == id || permitted.Any(s => s.GameId == g.Id))
        .OrderByDescending(g => g.Booking.Start).Take(300).ToListAsync();
        teams = await db.Teams.Where(t => !t.Archived && (admin || !t.Private || permitted.Any(s => s.TeamId == t.Id))).Take(300).ToListAsync();
        var gs = games.Select(g => g.Id).ToArray(); var ts = teams.Select(t => t.Id).ToArray();
        seats = await db.Seats.Include(s => s.Player).Where(s => gs.Contains(s.GameId ?? 0) || ts.Contains(s.TeamId ?? 0)).ToListAsync();
        players = await db.Users.Where(p => admin || p.Visible && p.Department != "" && (p.Until == null || p.Until < Now)).OrderBy(p => p.Name).Take(200).ToListAsync();
        var memberships = Rosters.ChatMemberships(db, id);
        unread = await db.Posts.Where(x => !x.Hidden && x.AuthorId != id && memberships.Any(s => s.GameId == x.GameId && (s.ChatRead == null || s.ChatRead < x.Created))).GroupBy(x => x.GameId).Select(g => new { Key = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        var selected = chat;
        var visible = selected == 0 ? new List<Post>() : await db.Posts.Include(x => x.Author)
            .Where(x => x.GameId == selected && !x.Hidden && memberships.Any(s => s.GameId == selected))
            .OrderByDescending(x => x.Id).Take(chatLimit).ToListAsync();
        if (selected == chat) posts = visible;
        bulletins = await db.Bulletins.Where(a => a.End > Now && (admin || a.Start <= Now && a.Audience != "Administrators")).OrderByDescending(a => a.Start).Take(50).ToListAsync();
        await Recommend(db); await LoadExtras(db);
    }
    record Group(int Key, bool IsTeam, string Title, string Description, string Owner, bool Hidden, bool Open);
    List<Seat> Members(int key, bool team) => seats.Where(s => team ? s.TeamId == key : s.GameId == key).ToList();
    IEnumerable<Group> Groups()
    {
        var matches = games.OrderBy(g => g.Booking.Start).Select(g => new Group(g.Id, false, g.Title, g.Description + " · " + g.Booking.Venue.Name + " " + g.Positions, g.Booking.OwnerId, g.Private, !g.Cancelled && g.Booking.Start > Now && g.Booking.Status == "Confirmed"));
        var clubs = teams.Select(t => new Group(t.Id, true, t.Name, t.Description + " · " + sports.First(s => s.Id == t.SportId).Name + (t.Recruiting ? " Recruiting" : " Closed"), t.CaptainId, t.Private, true));
        var all = page == "Teams" ? clubs : page == "Inbox" ? matches.Concat(clubs) : matches;
        return all.Where(x =>
        {
            var status = Members(x.Key, x.IsTeam).FirstOrDefault(s => s.PlayerId == id)?.Status;
            if (page == "Inbox") return x.Open && status is "Invited" or "Offered";
            if (page == "Dashboard") return x.Open && status == "Joined";
            return (x.Open || admin || status == "Joined" || x.Owner == id) && (!mine || status == "Joined") && Fits(x.Title + x.Description);
        }).Take(page == "Dashboard" ? 2 : 50);
    }
    void Prepare(Booking b) { game = new() { BookingId = b.Id, Private = b.Purpose == "Private match" }; Go("Matches"); }
    async Task Publish()
    {
        await Change("Publish", game.Title, async (db, p) =>
        {
            if (game.Id == 0) { await Rosters.Publish(db, p, game); return; }
            var old = await db.Games.Include(g => g.Booking).ThenInclude(b => b.Sport).Include(g => g.Booking).ThenInclude(b => b.Venue).SingleAsync(g => g.Id == game.Id);
            Require(old.Booking.OwnerId == id && old.Booking.Start > Now && !old.Cancelled && game.Title.Trim() != "" && game.Skill is >= 1 and <= 3);
            Validation.Match(game, old.Booking);
            Require(old.Required == game.Required && old.Capacity == game.Capacity && old.Subs == game.Subs && old.BookingId == game.BookingId, "Booking and roster limits are fixed after publishing.");
            old.Title = game.Title; old.Description = game.Description; old.Positions = game.Positions; old.Skill = game.Skill; old.Kind = game.Kind; old.Policy = game.Policy; old.Private = game.Private;
        });
        if (message.StartsWith("Saved")) game = new();
    }
    async Task CreateTeam()
    {
        await Change("Team", team.Name, async (db, p) =>
        {
            Validation.TeamSettings(team);
            Require(await db.Sports.AnyAsync(s => s.Id == team.SportId && s.Active), "Choose an active sport.");
            if (team.Id != 0)
            {
                var old = await db.Teams.SingleAsync(t => t.Id == team.Id);
                Require(old.CaptainId == id && !old.Archived && old.SportId == team.SportId && await db.Seats.CountAsync(x => x.TeamId == team.Id && x.Status == "Joined") <= team.MemberLimit, "Keep the original sport and enough room for members.");
                db.Entry(old).CurrentValues.SetValues(team); return;
            }
            team.CaptainId = id; db.Add(team); db.Seats.Add(new() { Team = team, Player = p, Status = "Joined" });
        });
        if (message.StartsWith("Saved")) team = new() { SportId = 1 };
    }
    Task Respond(Group group, string user, string action)
    {
        var note = inviteNotes.GetValueOrDefault((group.IsTeam, group.Key), "");
        return Change(action, group.Title, (db, p) => Rosters.Update(db, p, group.Key, group.IsTeam, user, action, "", note));
    }
    Task Close(Group group) => Change("Close", group.Title, async (db, p) =>
    {
        if (group.IsTeam) { var t = await db.Teams.SingleAsync(t => t.Id == group.Key); Require(admin || t.CaptainId == id); t.Archived = true; }
        else { var g = await db.Games.Include(x => x.Booking).SingleAsync(g => g.Id == group.Key); Require((admin || g.Booking.OwnerId == id) && g.Booking.Start > Now); await Reservations.CancelGame(db, g.BookingId, p); }
    });
    async Task OpenChat(int key) { chat = chat == key ? 0 : key; chatLimit = 50; posts = []; await Refresh(); }
    async Task Send(int key)
    {
        var text = messages.GetValueOrDefault(key, "");
        await Change("Post", key.ToString(), (db, p) => Rosters.Chat(db, p, key, text));
        if (message.StartsWith("Saved") && messages.GetValueOrDefault(key) == text) messages.Remove(key);
    }
    Task ReadAll() => Change("Read", id, async (db, p) => { await db.Notices.Where(x => x.PlayerId == id && !x.Read).ExecuteUpdateAsync(s => s.SetProperty(x => x.Read, true)); });


}
