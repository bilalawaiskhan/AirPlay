using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BookingPause : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BookingReason",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BookingUntil",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BookingReason",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "BookingUntil",
                table: "AspNetUsers");
        }
    }
}
