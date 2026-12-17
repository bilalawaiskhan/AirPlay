using Microsoft.AspNetCore.Identity;
namespace AirPlay;

public class Player : IdentityUser
{
    public bool EmailAlerts { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string Name { get; set; } = "";
    public string Registration { get; set; } = "";
    public string Department { get; set; } = "";
    public string Degree { get; set; } = "";
    public string Photo { get; set; } = "";
    public string Bio { get; set; } = "";
    public string Sports { get; set; } = "";
    public string Positions { get; set; } = "";
    public string Days { get; set; } = "";
    public string Times { get; set; } = "";
    public string Restriction { get; set; } = "";
    public DateTime? BookingUntil { get; set; }
    public string? BookingReason { get; set; }
    public int Semester { get; set; }
    public int Skill { get; set; } = 2;
    public bool Visible { get; set; } = true;
    public bool Alerts { get; set; } = true;
    public DateTime? Until { get; set; }
}
public class Sport
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Positions { get; set; } = "";
    public int Minimum { get; set; } = 2;
    public int Maximum { get; set; } = 10;
    public int PerSide { get; set; } = 5;
    public int Sides { get; set; } = 2;
    public int Subs { get; set; }
    public int Minutes { get; set; } = 60;
    public bool Active { get; set; } = true;
}
public class Venue
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int SportId { get; set; }
    public Sport Sport { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Campus { get; set; } = "";
    public string Location { get; set; } = "";
    public string Description { get; set; } = "";
    public string Image { get; set; } = "";
    public string Rules { get; set; } = "";
    public string Status { get; set; } = "Available";
    public int Capacity { get; set; } = 10;
    public int Open { get; set; } = 8;
    public int Close { get; set; } = 20;
    public int Minutes { get; set; } = 60;
    public int Window { get; set; } = 7;
    public int Notice { get; set; } = 30;
    public int Daily { get; set; } = 1;
    public int Limit { get; set; } = 2;
    public int Deadline { get; set; } = 120;
    public bool Approval { get; set; }
}
public class Closure
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int VenueId { get; set; }
    public Venue Venue { get; set; } = null!;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Reason { get; set; } = "";
}
public class Booking
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int VenueId { get; set; }
    public Venue Venue { get; set; } = null!;
    public string OwnerId { get; set; } = "";
    public Player Owner { get; set; } = null!;
    public int SportId { get; set; }
    public Sport Sport { get; set; } = null!;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public DateTime? Requested { get; set; }
    public string Purpose { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public string Reason { get; set; } = "";
    public string Reviewer { get; set; } = "";
    public bool Reminded { get; set; }
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    public ICollection<BookingCard> Cards { get; set; } = new List<BookingCard>();
}
public class BookingCard
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string StudentId { get; set; } = "";
    public Player Student { get; set; } = null!;
    public string CardNumber { get; set; } = "";
    public bool Verified { get; set; }
    public string VerifiedBy { get; set; } = "";
    public DateTime? VerifiedAt { get; set; }
}
public class BasketballInventory
{
    public int Id { get; set; }
    public string Item { get; set; } = "Basketball";
    public int Total { get; set; }
    public int Available { get; set; }
}
public class BasketballIssue
{
    public int Id { get; set; }
    public string StudentId { get; set; } = "";
    public Player Student { get; set; } = null!;
    public string CardNumber { get; set; } = "";
    public DateTime? IssuedAt { get; set; }
    public string IssuedBy { get; set; } = "";
    public DateTime? ReturnedAt { get; set; }
    public string ReturnedTo { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public bool CardVerified { get; set; }
    public bool RegisterSigned { get; set; }
}
public class Game
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Policy { get; set; } = "Open";
    public string Kind { get; set; } = "Friendly";
    public string Positions { get; set; } = "";
    public string Result { get; set; } = "";
    public string? ResultNotes { get; set; }
    public int Skill { get; set; } = 2;
    public int Required { get; set; } = 10;
    public int Capacity { get; set; } = 10;
    public int Subs { get; set; }
    public bool Private { get; set; }
    public bool Cancelled { get; set; }
    public bool Reminded { get; set; }
}
public class Team
{
    public int MemberLimit { get; set; } = 20;
    public bool Recruiting { get; set; } = true;
    public int Skill { get; set; } = 2;

    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string CaptainId { get; set; } = "";
    public Player Captain { get; set; } = null!;
    public int SportId { get; set; }
    public Sport Sport { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Logo { get; set; } = "";
    public bool Private { get; set; }
    public bool Archived { get; set; }
}
public class Seat
{
    public DateTime? ChatRead { get; set; }
    public string SenderId { get; set; } = "";
    public string Invitation { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime? Sent { get; set; }
    public DateTime? Responded { get; set; }
    public bool Substitute { get; set; }

    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int? GameId { get; set; }
    public Game? Game { get; set; }
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    public string PlayerId { get; set; } = "";
    public Player Player { get; set; } = null!;
    public string Status { get; set; } = "";
    public string Side { get; set; } = "";
    public string Attendance { get; set; } = "";
    public string Position { get; set; } = "";
    public DateTime? Expires { get; set; }
}
public class Post
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public string AuthorId { get; set; } = "";
    public Player Author { get; set; } = null!;
    public string Body { get; set; } = "";
    public bool Hidden { get; set; }
}
public class Notice
{
    public string MailState { get; set; } = "New";
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string PlayerId { get; set; } = "";
    public Player Player { get; set; } = null!;
    public string Body { get; set; } = "";
    public bool Read { get; set; }
}
public class Bulletin
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Audience { get; set; } = "Everyone";
    public string Kind { get; set; } = "General";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool Sent { get; set; }
}
public class Ticket
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string AuthorId { get; set; } = "";
    public Player Author { get; set; } = null!;
    public string Kind { get; set; } = "";
    public string Body { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Response { get; set; } = "";
    public string? AssignedToId { get; set; }
    public Player? AssignedTo { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string Status { get; set; } = "Open";
}
public class Audit
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string ActorId { get; set; } = "";
    public Player Actor { get; set; } = null!;
    public string Action { get; set; } = "";
    public string Target { get; set; } = "";
    public string Detail { get; set; } = "";
}
public class Weights
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public int Sport { get; set; } = 25;
    public int Availability { get; set; } = 25;
    public int Position { get; set; } = 20;
    public int Skill { get; set; } = 15;
    public int History { get; set; } = 10;
    public int Space { get; set; } = 5;
}
public class Rating
{
    public int Id { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public string PlayerId { get; set; } = "";
    public Player Player { get; set; } = null!;
    public string Target { get; set; } = "";
    public string Choice { get; set; } = "";
}



