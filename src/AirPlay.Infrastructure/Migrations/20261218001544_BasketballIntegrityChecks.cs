using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BasketballIntegrityChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ValidBasketballIssueStatus",
                table: "BasketballIssues",
                sql: "[Status] IN ('Requested','Issued','Returned')");

            migrationBuilder.AddCheckConstraint(
                name: "ValidBasketballStock",
                table: "BasketballInventory",
                sql: "[Total] >= 0 AND [Available] >= 0 AND [Available] <= [Total]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ValidBasketballIssueStatus",
                table: "BasketballIssues");

            migrationBuilder.DropCheckConstraint(
                name: "ValidBasketballStock",
                table: "BasketballInventory");
        }
    }
}
