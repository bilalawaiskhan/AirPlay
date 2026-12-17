using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Seats_Expires",
                table: "Seats",
                column: "Expires",
                filter: "[Expires] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_End",
                table: "Bookings",
                column: "End");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Start",
                table: "Bookings",
                column: "Start");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Seats_Expires",
                table: "Seats");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_End",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_Start",
                table: "Bookings");
        }
    }
}
