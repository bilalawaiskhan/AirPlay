using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MatchNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResultNotes",
                table: "Games",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResultNotes",
                table: "Games");
        }
    }
}
