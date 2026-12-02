using Microsoft.EntityFrameworkCore;

namespace Library.Service.Data;

public static class LibraryDbContextOptionsExtensions
{
    public static DbContextOptionsBuilder UseLibraryDatabase(this DbContextOptionsBuilder options, DatabaseOptions database)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(database);

        if (!DatabaseProviderParser.TryParse(database.Provider, out var provider))
        {
            throw new InvalidOperationException($"Unknown database provider '{database.Provider}'.");
        }

        switch (provider)
        {
            case DatabaseProvider.Sqlite:
                options.UseSqlite(database.ConnectionString);
                break;
            case DatabaseProvider.Postgres:
                options.UseNpgsql(database.ConnectionString);
                break;
            default:
                throw new InvalidOperationException($"Unknown database provider '{database.Provider}'.");
        }

        options.UseSnakeCaseNamingConvention();
        return options;
    }
}
