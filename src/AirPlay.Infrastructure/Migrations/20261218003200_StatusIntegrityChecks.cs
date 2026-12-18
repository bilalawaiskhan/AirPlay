using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StatusIntegrityChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.Venues WHERE Status NOT IN ('Available','Temporarily unavailable','Under maintenance','Closed','Inactive'))
                    THROW 51010, 'Unknown venue status exists; correct it before applying StatusIntegrityChecks.', 1;
                IF EXISTS (SELECT 1 FROM dbo.Tickets WHERE Status NOT IN ('Open','In review','Resolved','Dismissed'))
                    THROW 51011, 'Unknown ticket status exists; correct it before applying StatusIntegrityChecks.', 1;
                IF EXISTS (SELECT 1 FROM dbo.Seats WHERE Status NOT IN ('Joined','Invited','Requested','Waiting','Offered','Declined','Left','Cancelled','Expired'))
                    THROW 51012, 'Unknown seat status exists; correct it before applying StatusIntegrityChecks.', 1;
                IF EXISTS (SELECT 1 FROM dbo.Bookings WHERE Status NOT IN ('Pending','Confirmed','Rejected','Cancelled','Completed','No-show','Expired'))
                    THROW 51013, 'Unknown booking status exists; correct it before applying StatusIntegrityChecks.', 1;
                """);
            migrationBuilder.AddCheckConstraint(
                name: "ValidVenueStatus",
                table: "Venues",
                sql: "[Status] IN ('Available','Temporarily unavailable','Under maintenance','Closed','Inactive')");

            migrationBuilder.AddCheckConstraint(
                name: "ValidTicketStatus",
                table: "Tickets",
                sql: "[Status] IN ('Open','In review','Resolved','Dismissed')");

            migrationBuilder.AddCheckConstraint(
                name: "ValidSeatStatus",
                table: "Seats",
                sql: "[Status] IN ('Joined','Invited','Requested','Waiting','Offered','Declined','Left','Cancelled','Expired')");

            migrationBuilder.AddCheckConstraint(
                name: "ValidBookingStatus",
                table: "Bookings",
                sql: "[Status] IN ('Pending','Confirmed','Rejected','Cancelled','Completed','No-show','Expired')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ValidVenueStatus",
                table: "Venues");

            migrationBuilder.DropCheckConstraint(
                name: "ValidTicketStatus",
                table: "Tickets");

            migrationBuilder.DropCheckConstraint(
                name: "ValidSeatStatus",
                table: "Seats");

            migrationBuilder.DropCheckConstraint(
                name: "ValidBookingStatus",
                table: "Bookings");
        }
    }
}
