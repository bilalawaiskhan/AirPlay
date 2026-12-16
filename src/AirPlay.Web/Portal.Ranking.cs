using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    IRecommendations ai = new Recommendations();
    int suggestedTeam;
    List<Suggestion> suggestions = [];
    List<string> dismissed = [];
    async Task Recommend(Store db)
    {
        var p = me!;
        var w = await db.Weightss.SingleAsync();
        dismissed = await db.Ratings.Where(r => r.PlayerId == id && r.Choice == "Dismiss").Select(r => r.Target).ToListAsync();
        var now = Now;
        var candidates = players.Where(x => x.Visible && x.Department != "" && x.Id != id && !x.Suspended()).ToArray();
        var shared = await Participation.WithTeammates(db, p, candidates.Select(x => x.Id).ToArray(), now);
        suggestions = candidates.Select(x => ai.Partner(p, x, shared.GetValueOrDefault(x.Id))).ToList();
        var joined = db.Seats.Where(s => s.PlayerId == id && s.Status == "Joined" && s.GameId != null && !s.Game!.Cancelled);
        var commitments = await joined.Where(s => s.Game!.Booking.End > now)
            .Select(s => new Booking { Start = s.Game!.Booking.Start, End = s.Game.Booking.End }).ToListAsync();
        var familiar = (await db.Bookings.Where(b => b.OwnerId == id && b.Status == "Completed" && b.End <= now)
            .Select(b => b.VenueId).Union(joined.Where(s => s.Attendance == "Present" && s.Game!.Booking.End <= now
                && (s.Game.Booking.Status == "Confirmed" || s.Game.Booking.Status == "Completed"))
                .Select(s => s.Game!.Booking.VenueId)).ToListAsync()).ToHashSet();
        var my = schedule.Where(x => x.OwnerId == id).ToArray();
        bool Busy(DateTime start, DateTime end) => my.Any(b => Overlap(b.Start, b.End, start, end)) || commitments.Any(b => Overlap(b.Start, b.End, start, end));
        var rosters = seats.ToLookup(s => s.GameId);
        foreach (var g in games)
        {
            var rows = rosters[g.Id].ToArray();
            if (!Recommendations.Eligible(p, g, rows, now, Busy(g.Booking.Start, g.Booking.End))) continue;
            var count = rows.Count(s => s.Status is "Joined" or "Offered");
            suggestions.Add(ai.Match(p, g, sports.First(s => s.Id == g.Booking.SportId).Name, count,
                familiar.Count == 0 ? null : familiar.Contains(g.Booking.VenueId), w));
        }
        var team = teams.SingleOrDefault(t => t.Id == suggestedTeam && t.CaptainId == id && !t.Archived);
        if (team == null) suggestedTeam = 0;
        var hours = await db.Bookings.Where(b => b.OwnerId == id && b.Status == "Completed" && b.End <= now)
            .Select(b => b.Start.Hour).Distinct().ToArrayAsync();
        suggestions.AddRange(CourtTimes.Recommend(p, now, venues, schedule, blocks, commitments,
            hours.Select(h => Local(now.Date.AddHours(h)).Hour), team, seats));
    }
    void Explore(Suggestion a)
    {
        if (a.Key[0] == 'S')
        {
            var parts = a.Key[1..].Split('/');
            teamId = suggestedTeam;
            purpose = teamId == 0 ? "Practice" : "Team";
            Pick(int.Parse(parts[0]), new DateTime(long.Parse(parts[1]), DateTimeKind.Utc));
        }
        else { mine = false; Go(a.Key[0] == 'P' ? "Players" : "Matches"); query = a.Title.Split(" / ")[0]; }
    }
    Task Rate(string key, string choice) => Change("Feedback", key, (db, p) => { Require(choice is "Dismiss" or "Helpful" && suggestions.Any(s => s.Key == key), "Choose a current suggestion."); db.Ratings.Add(new() { PlayerId = id, Target = key, Choice = choice }); return Task.CompletedTask; });
    Task Balance(int key) => Change("Balance", key.ToString(), async (db, p) =>
    {
        Require(await db.Games.AnyAsync(g => g.Id == key && g.Booking.OwnerId == id && !g.Cancelled && g.Booking.Start > Now));
        var rows = await db.Seats.Include(x => x.Player).Where(x => x.GameId == key && x.Status == "Joined" && !x.Substitute).OrderBy(x => x.Id).ToListAsync();
        var sides = ai.Balance(rows.Select(x => x.Player).ToArray());
        for (int i = 0; i < rows.Count; i++) rows[i].Side = sides[i];
    });
    Task Switch(int key) => Change("Side", key.ToString(), async (db, p) =>
    {
        var r = await db.Seats.Include(s => s.Game!).ThenInclude(g => g.Booking).SingleAsync(x => x.Id == key);
        Require(r.Game?.Booking.OwnerId == id && r.Game.Booking.Start > Now && r.Status == "Joined"); r.Side = r.Side == "Blue" ? "Green" : "Blue";
    });


}
