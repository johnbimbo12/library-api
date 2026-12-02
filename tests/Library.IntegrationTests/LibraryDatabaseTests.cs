using Library.Domain.Insights;
using Library.Service.Data;
using Library.Service.Insights;
using Library.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Library.IntegrationTests;

[Collection(PostgresCollection.Name)]
public class LibraryDatabaseTests(PostgresDatabase postgres)
{
    [Fact]
    public async Task Migration_creates_the_library_tables()
    {
        await using var database = postgres.CreateContext();

        var migrations = await database.Database.GetAppliedMigrationsAsync();
        Assert.Contains(migrations, name => name.EndsWith("InitialCreate", StringComparison.Ordinal));

        var pending = await database.Database.GetPendingMigrationsAsync();
        Assert.Empty(pending);
    }

    [Fact]
    public async Task Most_borrowed_query_runs_against_postgres()
    {
        await postgres.ResetAsync();
        await using var database = postgres.CreateContext();
        await LibraryGraphs.SeedBorrowingCountsAsync(database);
        var reader = new LibraryInsightsReader(database);

        var books = await reader.GetMostBorrowedBooksAsync(10, CancellationToken.None);

        Assert.Equal(["Alpha", "Beta", "Gamma"], books.Select(book => book.Title).ToArray());
    }

    [Fact]
    public async Task Activity_window_is_applied_in_the_database()
    {
        await postgres.ResetAsync();
        await using var database = postgres.CreateContext();
        await LibraryGraphs.SeedActivityWindowAsync(database);
        Assert.True(InsightQuery.TryResolveWindow(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 1), out var start, out var end, out _));
        var reader = new LibraryInsightsReader(database);

        var users = await reader.GetMostActiveUsersAsync(start, end, 10, CancellationToken.None);

        var only = Assert.Single(users);
        Assert.Equal("Ada Lovelace", only.Name);
        Assert.Equal(2, only.LoanCount);
    }

    [Fact]
    public async Task Reading_pace_round_trips_timestamps_and_page_counts()
    {
        await postgres.ResetAsync();
        await using var database = postgres.CreateContext();
        var graph = await LibraryGraphs.SeedPaceAsync(database);
        var reader = new LibraryInsightsReader(database);

        var report = await reader.GetReadingPaceAsync(graph.AdaId, CancellationToken.None);

        Assert.NotNull(report);
        Assert.Equal(10, report.Pace.PagesPerDay);
        Assert.Equal(1, report.Pace.OpenLoansExcluded);
        Assert.Equal(2, report.Pace.InvalidLoansExcluded);
    }

    [Fact]
    public async Task Also_borrowed_distinct_pairs_run_against_postgres()
    {
        await postgres.ResetAsync();
        await using var database = postgres.CreateContext();
        var graph = await LibraryGraphs.SeedCoBorrowingAsync(database);
        var reader = new LibraryInsightsReader(database);

        var books = await reader.GetAlsoBorrowedAsync(graph.SourceId, 10, CancellationToken.None);

        Assert.NotNull(books);
        Assert.Equal(["Shared", "Only Grace"], books.Select(book => book.Title).ToArray());
        Assert.Equal(2, books[0].SharedBorrowerCount);
    }

    [Fact]
    public async Task A_book_with_loans_cannot_be_deleted()
    {
        await postgres.ResetAsync();
        int alphaId;
        await using (var seed = postgres.CreateContext())
        {
            var graph = await LibraryGraphs.SeedBorrowingCountsAsync(seed);
            alphaId = graph.AlphaId;
        }

        await using var database = postgres.CreateContext();
        var book = await database.Books.SingleAsync(candidate => candidate.Id == alphaId);
        database.Books.Remove(book);

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SaveChangesAsync());
    }

    [Fact]
    public async Task Demo_seed_is_idempotent()
    {
        await postgres.ResetAsync();
        await using var database = postgres.CreateContext();
        var logger = NullLogger.Instance;

        await LibrarySeeder.SeedAsync(database, logger, CancellationToken.None);
        await LibrarySeeder.SeedAsync(database, logger, CancellationToken.None);

        Assert.Equal(DemoCatalog.CreateBooks().Count, await database.Books.CountAsync());
        Assert.Equal(DemoCatalog.CreateBorrowers().Count, await database.Borrowers.CountAsync());
        Assert.Equal(DemoCatalog.CreateLoans().Count, await database.Loans.CountAsync());
    }
}
