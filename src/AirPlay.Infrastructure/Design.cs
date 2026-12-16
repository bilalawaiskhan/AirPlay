using Microsoft.EntityFrameworkCore;
namespace AirPlay;

public class Design : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<Store>
{
    public Store CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<Store>().UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__AirPlay") ?? Local).Options);
    public const string Local = @"Server=(localdb)\MSSQLLocalDB;Database=AirPlayAU;Integrated Security=true;TrustServerCertificate=true";
}
