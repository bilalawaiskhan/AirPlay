using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
namespace AirPlay;

public class Store(DbContextOptions<Store> options) : IdentityDbContext<Player>(options)
{
    public DbSet<Sport> Sports => Set<Sport>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Closure> Closures => Set<Closure>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingCard> BookingCards => Set<BookingCard>();
    public DbSet<BasketballInventory> BasketballInventory => Set<BasketballInventory>();
    public DbSet<BasketballIssue> BasketballIssues => Set<BasketballIssue>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Notice> Notices => Set<Notice>();
    public DbSet<Bulletin> Bulletins => Set<Bulletin>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Audit> Audits => Set<Audit>();
    public DbSet<Weights> Weightss => Set<Weights>();
    public DbSet<Rating> Ratings => Set<Rating>();

    void ProtectAudit()
    {
        Rules.Require(!ChangeTracker.Entries<Audit>().Any(e => e.State is EntityState.Modified or EntityState.Deleted),
            "Audit records cannot be edited or removed.");
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ProtectAudit();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ProtectAudit();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        foreach (var fk in model.Model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.NoAction;
        model.Entity<Player>().HasIndex(x => x.NormalizedEmail).IsUnique();
        model.Entity<Player>().HasIndex(x => x.Registration).IsUnique().HasFilter("[Registration] <> ''");
        model.Entity<Game>().HasIndex(x => x.BookingId).IsUnique();
        model.Entity<Booking>().HasIndex(x => new { x.VenueId, x.Start, x.End });
        model.Entity<Booking>().HasIndex(x => new { x.OwnerId, x.Start });
        model.Entity<Booking>().HasIndex(x => x.Start);
        model.Entity<Booking>().HasIndex(x => x.End);
        model.Entity<BookingCard>().HasIndex(x => new { x.BookingId, x.StudentId }).IsUnique();
        model.Entity<BookingCard>().HasIndex(x => x.CardNumber);
        model.Entity<BasketballIssue>().HasIndex(x => new { x.StudentId, x.Status });
        model.Entity<BasketballIssue>().HasIndex(x => x.StudentId).IsUnique().HasFilter("[Status] IN ('Requested','Issued')");
        model.Entity<BasketballInventory>().HasIndex(x => x.Item).IsUnique();
        model.Entity<BasketballInventory>().ToTable(t => t.HasCheckConstraint("ValidBasketballStock", "[Total] >= 0 AND [Available] >= 0 AND [Available] <= [Total]"));
        model.Entity<BasketballIssue>().ToTable(t => t.HasCheckConstraint("ValidBasketballIssueStatus", "[Status] IN ('Requested','Issued','Returned')"));
        model.Entity<Venue>().ToTable(t => t.HasCheckConstraint("ValidVenueStatus", "[Status] IN ('Available','Temporarily unavailable','Under maintenance','Closed','Inactive')"));
        model.Entity<Ticket>().ToTable(t => t.HasCheckConstraint("ValidTicketStatus", "[Status] IN ('Open','In review','Resolved','Dismissed')"));
        model.Entity<Seat>().HasIndex(x => x.Expires).HasFilter("[Expires] IS NOT NULL");
        model.Entity<Booking>().ToTable(t =>
        {
            t.HasCheckConstraint("ValidInterval", "[End]>[Start]");
            t.HasCheckConstraint("ValidBookingStatus", "[Status] IN ('Pending','Confirmed','Rejected','Cancelled','Completed','No-show','Expired')");
        });
        model.Entity<Seat>().HasIndex(x => new { x.PlayerId, x.GameId }).IsUnique();
        model.Entity<Seat>().HasIndex(x => new { x.PlayerId, x.TeamId }).IsUnique();
        model.Entity<Seat>().ToTable(t =>
        {
            t.HasCheckConstraint("SingleRoster", "([TeamId] IS NULL AND [GameId] IS NOT NULL) OR ([GameId] IS NULL AND [TeamId] IS NOT NULL)");
            t.HasCheckConstraint("ValidSeatStatus", "[Status] IN ('Joined','Invited','Requested','Waiting','Offered','Declined','Left','Cancelled','Expired')");
        });
        model.Entity<Notice>().HasIndex(x => new { x.PlayerId, x.Created });
        model.Entity<Sport>().HasData(new Sport { Id = 1, Name = "Futsal", Icon = "⚽", Positions = "Goalkeeper, Defender, Winger, Pivot, Universal", Created = default, Updated = default });
        model.Entity<Sport>().HasData(
            new Sport { Id = 2, Name = "Basketball", Icon = "🏀", Minimum = 1, Maximum = 1, PerSide = 1, Sides = 1, Minutes = 60, Created = default, Updated = default },
            new Sport { Id = 3, Name = "Table Tennis", Icon = "🏓", Minimum = 1, Maximum = 1, PerSide = 1, Sides = 1, Minutes = 60, Created = default, Updated = default },
            new Sport { Id = 4, Name = "Badminton", Icon = "🏸", Minimum = 1, Maximum = 2, PerSide = 1, Sides = 2, Minutes = 60, Created = default, Updated = default });
        model.Entity<Weights>().HasData(new Weights { Id = 1, Created = default, Updated = default });
    }
    // A transaction-owned lock also protects gaps where a reservation doesn't yet exist.
    public async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> Gate()
    {
        var transaction = await Database.BeginTransactionAsync();
        await Database.ExecuteSqlRawAsync("""
            DECLARE @rc int;
            EXEC @rc=sys.sp_getapplock @Resource='AirPlayWorkflows',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @rc<0 THROW 50001,'Busy',1;
            """);
        return transaction;
    }
}

