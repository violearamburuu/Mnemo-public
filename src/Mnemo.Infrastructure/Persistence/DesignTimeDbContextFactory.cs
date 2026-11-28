using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mnemo.Infrastructure.Persistence;

/// <summary>Used only by "dotnet ef migrations add"; the app configures the real path at startup.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MnemoDbContext>
{
    public MnemoDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MnemoDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;
        return new MnemoDbContext(options);
    }
}
