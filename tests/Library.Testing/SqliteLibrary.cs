using Library.Service.Data;
using Library.Service.Insights;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Library.Testing;

/// <summary>
/// A real SQLite database kept alive for one test. The connection has to stay open for the in-memory file to survive.
/// </summary>
public sealed class SqliteLibrary : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteLibrary()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Context = new LibraryDbContext(new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite(_connection)
            .UseSnakeCaseNamingConvention()
            .Options);
        Context.Database.EnsureCreated();
        Reader = new LibraryInsightsReader(Context);
    }

    public LibraryDbContext Context { get; }

    public LibraryInsightsReader Reader { get; }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
