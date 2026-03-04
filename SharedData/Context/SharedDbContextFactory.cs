using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SharedData.Context;

namespace SharedData.Context;

public class SharedDbContextFactory : IDesignTimeDbContextFactory<SharedDbContext>
{
    public SharedDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SharedDbContext>();
        
        // Sostituisci UseSqlServer con UseMySql
        var connectionString = "Server=localhost;Port=3306;Database=SharedDb;User=a;Password=a;";
        
        optionsBuilder.UseMySql(
            connectionString, 
            ServerVersion.AutoDetect(connectionString)
        );

        return new SharedDbContext(optionsBuilder.Options);
    }
}