using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AirPlay.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UniversitySports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT dbo.Sports ON;
                IF NOT EXISTS (SELECT 1 FROM dbo.Sports WHERE Name='Basketball')
                    INSERT dbo.Sports(Id,Name,Description,Icon,Positions,Minimum,Maximum,PerSide,Sides,Subs,Minutes,Active,Created,Updated)
                    VALUES ((SELECT ISNULL(MAX(Id),0)+1 FROM dbo.Sports),'Basketball','','🏀','',1,1,1,1,0,60,1,SYSUTCDATETIME(),SYSUTCDATETIME());
                IF NOT EXISTS (SELECT 1 FROM dbo.Sports WHERE Name='Table Tennis')
                    INSERT dbo.Sports(Id,Name,Description,Icon,Positions,Minimum,Maximum,PerSide,Sides,Subs,Minutes,Active,Created,Updated)
                    VALUES ((SELECT ISNULL(MAX(Id),0)+1 FROM dbo.Sports),'Table Tennis','','🏓','',1,1,1,1,0,60,1,SYSUTCDATETIME(),SYSUTCDATETIME());
                IF NOT EXISTS (SELECT 1 FROM dbo.Sports WHERE Name='Badminton')
                    INSERT dbo.Sports(Id,Name,Description,Icon,Positions,Minimum,Maximum,PerSide,Sides,Subs,Minutes,Active,Created,Updated)
                    VALUES ((SELECT ISNULL(MAX(Id),0)+1 FROM dbo.Sports),'Badminton','','🏸','',1,2,1,2,0,60,1,SYSUTCDATETIME(),SYSUTCDATETIME());
                SET IDENTITY_INSERT dbo.Sports OFF;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve sport rows that might have facilities attached.
        }
    }
}
