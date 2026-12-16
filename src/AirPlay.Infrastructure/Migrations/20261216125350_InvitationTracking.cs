using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InvitationTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MemberLimit",
                table: "Teams",
                type: "int",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<bool>(
                name: "Recruiting",
                table: "Teams",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "Skill",
                table: "Teams",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<string>(
                name: "Invitation",
                table: "Seats",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "Seats",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "Responded",
                table: "Seats",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SenderId",
                table: "Seats",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "Sent",
                table: "Seats",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Substitute",
                table: "Seats",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MemberLimit",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Recruiting",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Skill",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Invitation",
                table: "Seats");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "Seats");

            migrationBuilder.DropColumn(
                name: "Responded",
                table: "Seats");

            migrationBuilder.DropColumn(
                name: "SenderId",
                table: "Seats");

            migrationBuilder.DropColumn(
                name: "Sent",
                table: "Seats");

            migrationBuilder.DropColumn(
                name: "Substitute",
                table: "Seats");
        }
    }
}
