using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BasketballActiveIssueUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT StudentId FROM dbo.BasketballIssues WHERE Status IN ('Requested','Issued') GROUP BY StudentId HAVING COUNT(*) > 1)
                    THROW 51020, 'Students with duplicate active basketball issues must be resolved before applying this migration.', 1;
                """);
            migrationBuilder.CreateIndex(
                name: "IX_BasketballIssues_StudentId",
                table: "BasketballIssues",
                column: "StudentId",
                unique: true,
                filter: "[Status] IN ('Requested','Issued')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BasketballIssues_StudentId",
                table: "BasketballIssues");
        }
    }
}
