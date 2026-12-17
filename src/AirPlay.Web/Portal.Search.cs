using static AirPlay.Rules;
using Microsoft.AspNetCore.Components;
namespace AirPlay.Web;

public partial class Portal
{
    static readonly string[] Periods = ["Any time", "Morning", "Afternoon", "Evening"];
    string periodChoice = Periods[0];
    DateTime searchDate = Local(DateTime.UtcNow).Date;
    int sportFilter, courtFilter;
    bool searched;

    ElementReference pageTop, calendarPanel, reviewPanel, mainContent;
    string focusTarget = "";
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var target = focusTarget;
        focusTarget = "";
        if (me == null || target == "") return;
        if (target == "review" && page == "Facilities" && slot != default &&
            venues.Any(v => v.Id == chosen && SlotStatus(v, slot) == "Open"))
            await reviewPanel.FocusAsync();
        else if (target == "calendar" && page == "Facilities" && venues.Any(v => v.Id == chosen))
            await calendarPanel.FocusAsync();
        else await pageTop.FocusAsync();
    }

    void ChooseSlot(DateTime time) { slot = time; focusTarget = "review"; }
    void ClearSlot() => slot = default;
    void ClearSearch() => searched = false;
    void ResetVenue() { courtFilter = 0; ClearSearch(); }
    void ChoosePeriod(string part) { periodChoice = part; ClearSearch(); }
    IEnumerable<Venue> SearchVenues() => venues.Where(v => v.Sport.Active &&
        v.Status == "Available" && (sportFilter == 0 || v.SportId == sportFilter));

    string SlotStatus(Venue v, DateTime start)
    {
        var end = start.AddMinutes(v.Minutes);
        var reservation = schedule.FirstOrDefault(b => b.VenueId == v.Id && Overlap(start,end,b.Start,b.End));
        if (reservation != null) return (reservation.OwnerId == id ? "Mine · " : "") + reservation.Status;
        if (blocks.Any(c => c.VenueId == v.Id && Overlap(start,end,c.Start,c.End))) return "Blocked";
        if (v.Status != "Available" || !v.Sport.Active || start < Now.AddMinutes(v.Notice) || start > Now.AddDays(v.Window)) return "Unavailable";
        return "Open";
    }

    IEnumerable<DateTime> OpenTimes(Venue v)
    {
        if (searchDate < Today || searchDate > Today.AddDays(v.Window)) yield break;
        for (int m = v.Open * 60; m + v.Minutes <= v.Close * 60; m += v.Minutes)
        {
            var part = m < 720 ? "Morning" : m < 1020 ? "Afternoon" : "Evening";
            if (periodChoice != Periods[0] && part != periodChoice) continue;
            var start = Utc(searchDate.Date.AddMinutes(m));
            if (SlotStatus(v,start) == "Open") yield return start;
        }
    }

    void Pick(int key, DateTime time)
    {
        SelectCourt(key);
        slot = time;
        date = Local(time).Date;
        week = false;
        Go("Facilities");
        focusTarget = "review";
    }
}
