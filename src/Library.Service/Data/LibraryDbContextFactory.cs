using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Library.Service.Data;

/// <summary>
/// Design-time factory for the PostgreSQL migration. SQLite uses <c>EnsureCreated</c> and does not use this migration.
/// </summary>
public sealed class LibraryDbContextFactory : IDesignTimeDbContextFactory<LibraryDbContext>
{
    public LibraryDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<LibraryDbContext>();
        builder.UseLibraryDatabase(new DatabaseOptions
        {
            Provider = "Postgres",
            ConnectionString = "Host=localhost;Database=library;Username=library;Password=library",
        });

        return new LibraryDbContext(builder.Options);
    }
}
