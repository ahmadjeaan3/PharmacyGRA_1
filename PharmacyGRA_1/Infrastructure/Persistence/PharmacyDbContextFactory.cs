using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public class PharmacyDbContextFactory : IDesignTimeDbContextFactory<PharmacyDbContext>
{
    public PharmacyDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PharmacyDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=PharmacyGRA_DB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True",
            sql => sql.MigrationsAssembly(typeof(PharmacyDbContext).Assembly.FullName));
        optionsBuilder.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));

        return new PharmacyDbContext(optionsBuilder.Options);
    }
}
