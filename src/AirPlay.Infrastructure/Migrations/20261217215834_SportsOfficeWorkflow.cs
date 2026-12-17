using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SportsOfficeWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE LEN(Registration)>450)
                    THROW 51000, 'A stored university card value exceeds the safe index length. Correct it before migrating.', 1;
                IF EXISTS (SELECT Registration FROM dbo.AspNetUsers WHERE Registration<>'' GROUP BY Registration HAVING COUNT(*)>1)
                    THROW 51001, 'Duplicate university card values exist. Resolve them before migrating.', 1;
                UPDATE dbo.AspNetRoles SET Name='STUDENT',NormalizedName='STUDENT' WHERE Name='Student' AND NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='STUDENT');
                UPDATE dbo.AspNetRoles SET Name='ADMIN',NormalizedName='ADMIN' WHERE Name='Administrator' AND NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='ADMIN');
                IF EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='STUDENT') AND EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='Student')
                BEGIN
                    DECLARE @student nvarchar(450)=(SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE Name='STUDENT');
                    INSERT dbo.AspNetUserRoles(UserId,RoleId) SELECT old.UserId,@student FROM dbo.AspNetUserRoles old JOIN dbo.AspNetRoles r ON r.Id=old.RoleId WHERE r.Name='Student' AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles x WHERE x.UserId=old.UserId AND x.RoleId=@student);
                    DELETE dbo.AspNetUserRoles WHERE RoleId IN (SELECT Id FROM dbo.AspNetRoles WHERE Name='Student');
                    DELETE dbo.AspNetRoles WHERE Name='Student';
                END;
                IF EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='ADMIN') AND EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='Administrator')
                BEGIN
                    DECLARE @admin nvarchar(450)=(SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE Name='ADMIN');
                    INSERT dbo.AspNetUserRoles(UserId,RoleId) SELECT old.UserId,@admin FROM dbo.AspNetUserRoles old JOIN dbo.AspNetRoles r ON r.Id=old.RoleId WHERE r.Name='Administrator' AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles x WHERE x.UserId=old.UserId AND x.RoleId=@admin);
                    DELETE dbo.AspNetUserRoles WHERE RoleId IN (SELECT Id FROM dbo.AspNetRoles WHERE Name='Administrator');
                    DELETE dbo.AspNetRoles WHERE Name='Administrator';
                END;
                IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='STUDENT') INSERT dbo.AspNetRoles(Id,Name,NormalizedName) VALUES (CONVERT(nvarchar(450),NEWID()),'STUDENT','STUDENT');
                IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='ADMIN') INSERT dbo.AspNetRoles(Id,Name,NormalizedName) VALUES (CONVERT(nvarchar(450),NEWID()),'ADMIN','ADMIN');
                IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Name='SPORTS_COURT_MANAGER') INSERT dbo.AspNetRoles(Id,Name,NormalizedName) VALUES (CONVERT(nvarchar(450),NEWID()),'SPORTS_COURT_MANAGER','SPORTS_COURT_MANAGER');
                DECLARE @sid nvarchar(450)=(SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE Name='STUDENT');
                DECLARE @mid nvarchar(450)=(SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE Name='SPORTS_COURT_MANAGER');
                DECLARE @aid nvarchar(450)=(SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE Name='ADMIN');
                ;WITH RoleChoice AS
                (
                    SELECT u.Id UserId,
                        CASE WHEN EXISTS(SELECT 1 FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoles r ON r.Id=ur.RoleId WHERE ur.UserId=u.Id AND r.Name='ADMIN') THEN @aid
                             WHEN EXISTS(SELECT 1 FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoles r ON r.Id=ur.RoleId WHERE ur.UserId=u.Id AND r.Name='SPORTS_COURT_MANAGER') THEN @mid
                             ELSE @sid END RoleId
                    FROM dbo.AspNetUsers u
                )
                SELECT UserId,RoleId INTO #AirPlayRoleChoice FROM RoleChoice;
                DELETE FROM dbo.AspNetUserRoles;
                INSERT dbo.AspNetUserRoles(UserId,RoleId) SELECT UserId,RoleId FROM #AirPlayRoleChoice;
                DROP TABLE #AirPlayRoleChoice;
                DELETE FROM dbo.AspNetRoles WHERE Name NOT IN ('STUDENT','SPORTS_COURT_MANAGER','ADMIN');
                """);
            migrationBuilder.AlterColumn<string>(
                name: "Registration",
                table: "AspNetUsers",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "BasketballInventory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Item = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Total = table.Column<int>(type: "int", nullable: false),
                    Available = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BasketballInventory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BasketballIssues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CardNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReturnedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReturnedTo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BasketballIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BasketballIssues_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });
            migrationBuilder.Sql("INSERT INTO dbo.BasketballInventory(Item,Total,Available) VALUES ('Basketball',0,0);");

            migrationBuilder.CreateTable(
                name: "BookingCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BookingId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CardNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Verified = table.Column<bool>(type: "bit", nullable: false),
                    VerifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingCards_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BookingCards_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_Registration",
                table: "AspNetUsers",
                column: "Registration",
                unique: true,
                filter: "[Registration] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_BasketballInventory_Item",
                table: "BasketballInventory",
                column: "Item",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BasketballIssues_StudentId_Status",
                table: "BasketballIssues",
                columns: new[] { "StudentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingCards_BookingId_StudentId",
                table: "BookingCards",
                columns: new[] { "BookingId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingCards_CardNumber",
                table: "BookingCards",
                column: "CardNumber");

            migrationBuilder.CreateIndex(
                name: "IX_BookingCards_StudentId",
                table: "BookingCards",
                column: "StudentId");
            migrationBuilder.Sql("""
                INSERT INTO dbo.BookingCards(BookingId,StudentId,CardNumber,Verified,VerifiedBy)
                SELECT b.Id,b.OwnerId,u.Registration,0,''
                FROM dbo.Bookings b JOIN dbo.AspNetUsers u ON u.Id=b.OwnerId
                WHERE u.Registration<>'' AND NOT EXISTS (SELECT 1 FROM dbo.BookingCards c WHERE c.BookingId=b.Id AND c.StudentId=b.OwnerId);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BasketballInventory");

            migrationBuilder.DropTable(
                name: "BasketballIssues");

            migrationBuilder.DropTable(
                name: "BookingCards");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_Registration",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "Registration",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
