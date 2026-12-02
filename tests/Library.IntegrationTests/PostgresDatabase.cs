using Library.Service.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Library.IntegrationTests;

public sealed class PostgresDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("library")
        .WithUsername("library")
        .WithPassword("library")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var database = CreateContext();
        await database.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    public LibraryDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<LibraryDbContext>();
        builder.UseLibraryDatabase(new DatabaseOptions
        {
            Provider = "Postgres",
            ConnectionString = _container.GetConnectionString(),
        });
        return new LibraryDbContext(builder.Options);
    }

    public async Task ResetAsync()
    {
        await using var database = CreateContext();
        await database.Loans.ExecuteDeleteAsync();
        await database.Books.ExecuteDeleteAsync();
        await database.Borrowers.ExecuteDeleteAsync();
    }
}

[CollectionDefinition(PostgresCollection.Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresDatabase>
{
    public const string Name = "PostgreSQL";
}
