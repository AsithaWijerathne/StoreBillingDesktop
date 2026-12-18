using Microsoft.EntityFrameworkCore;

namespace StoreBilling.Infrastructure.Persistence;

/// <summary>
/// Configures SQLite production PRAGMAs (WAL journaling and foreign key enforcement).
/// </summary>
public static class SqlitePragmaHelper
{
    public static void ApplyPragmas(DbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        dbContext.Database.ExecuteSqlRaw("PRAGMA foreign_keys=ON;");
    }
}
