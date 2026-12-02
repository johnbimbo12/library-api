using Microsoft.EntityFrameworkCore;

namespace Library.Service.Data;

public static class LibrarySeeder
{
    public static async Task SeedAsync(LibraryDbContext database, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(logger);

        if (await database.Books.AnyAsync(cancellationToken))
        {
            logger.LogDebug("Demo catalog already present; seed skipped.");
            return;
        }

        database.Books.AddRange(DemoCatalog.CreateBooks());
        database.Borrowers.AddRange(DemoCatalog.CreateBorrowers());
        database.Loans.AddRange(DemoCatalog.CreateLoans());
        await database.SaveChangesAsync(cancellationToken);
        await ResetIdentityAsync(database, cancellationToken);
        logger.LogInformation("Seeded the demo library catalog.");
    }

    private static string PostgresIdentityResetSql(string table) => table switch
    {
        "books" => "SELECT setval(pg_get_serial_sequence('books', 'id'), COALESCE((SELECT MAX(id) FROM books), 1));",
        "borrowers" => "SELECT setval(pg_get_serial_sequence('borrowers', 'id'), COALESCE((SELECT MAX(id) FROM borrowers), 1));",
        "loans" => "SELECT setval(pg_get_serial_sequence('loans', 'id'), COALESCE((SELECT MAX(id) FROM loans), 1));",
        _ => throw new InvalidOperationException($"Unexpected table '{table}'."),
    };

    private static string SqliteIdentityResetSql(string table) => table switch
    {
        "books" => "UPDATE sqlite_sequence SET seq = (SELECT MAX(id) FROM \"books\") WHERE name = 'books';",
        "borrowers" => "UPDATE sqlite_sequence SET seq = (SELECT MAX(id) FROM \"borrowers\") WHERE name = 'borrowers';",
        "loans" => "UPDATE sqlite_sequence SET seq = (SELECT MAX(id) FROM \"loans\") WHERE name = 'loans';",
        _ => throw new InvalidOperationException($"Unexpected table '{table}'."),
    };

    private static async Task ResetIdentityAsync(LibraryDbContext database, CancellationToken cancellationToken)
    {
        var provider = database.Database.ProviderName ?? string.Empty;
        var tables = new[] { "books", "borrowers", "loans" };

        if (provider.Contains("Npgsql", StringComparison.Ordinal))
        {
            var connection = database.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken);
            }

            foreach (var table in tables)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = PostgresIdentityResetSql(table);
                await command.ExecuteScalarAsync(cancellationToken);
            }

            return;
        }

        foreach (var table in tables)
        {
            try
            {
                await database.Database.ExecuteSqlRawAsync(SqliteIdentityResetSql(table), cancellationToken);
            }
            catch (Microsoft.Data.Sqlite.SqliteException)
            {
                // sqlite_sequence is created with the first AUTOINCREMENT insert. A fresh explicit-id seed may not need it.
            }
        }
    }
}
