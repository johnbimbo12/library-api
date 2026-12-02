using Library.Domain.Insights;
using Library.Testing;

namespace Library.FunctionalTests;

public class InsightFeatureTests
{
    [Fact]
    public async Task Most_borrowed_orders_by_count_then_title_and_keeps_open_loans()
    {
        await using var library = new SqliteLibrary();
        await LibraryGraphs.SeedBorrowingCountsAsync(library.Context);

        var books = await library.Reader.GetMostBorrowedBooksAsync(10, CancellationToken.None);

        Assert.Equal(["Alpha", "Beta", "Gamma"], books.Select(book => book.Title).ToArray());
        Assert.Equal([2, 2, 1], books.Select(book => book.LoanCount).ToArray());
        Assert.DoesNotContain(books, book => book.Title == "Delta");
    }

    [Fact]
    public async Task Most_borrowed_respects_the_limit()
    {
        await using var library = new SqliteLibrary();
        await LibraryGraphs.SeedBorrowingCountsAsync(library.Context);

        var books = await library.Reader.GetMostBorrowedBooksAsync(1, CancellationToken.None);

        Assert.Equal(["Alpha"], books.Select(book => book.Title).ToArray());
    }

    [Fact]
    public async Task Most_borrowed_on_an_empty_library_is_empty()
    {
        await using var library = new SqliteLibrary();

        var books = await library.Reader.GetMostBorrowedBooksAsync(10, CancellationToken.None);

        Assert.Empty(books);
    }

    [Fact]
    public async Task Most_active_counts_repeat_checkouts_inside_an_inclusive_day()
    {
        await using var library = new SqliteLibrary();
        await LibraryGraphs.SeedActivityWindowAsync(library.Context);
        Assert.True(InsightQuery.TryResolveWindow(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 1), out var start, out var end, out _));

        var users = await library.Reader.GetMostActiveUsersAsync(start, end, 10, CancellationToken.None);

        var only = Assert.Single(users);
        Assert.Equal("Ada Lovelace", only.Name);
        Assert.Equal(2, only.LoanCount);
    }

    [Fact]
    public async Task Reading_pace_uses_completed_loans_and_reports_the_exclusions()
    {
        await using var library = new SqliteLibrary();
        var graph = await LibraryGraphs.SeedPaceAsync(library.Context);

        var report = await library.Reader.GetReadingPaceAsync(graph.AdaId, CancellationToken.None);

        Assert.NotNull(report);
        Assert.Equal("Ada Lovelace", report.Name);
        Assert.Equal(10, report.Pace.PagesPerDay);
        Assert.Equal(100, report.Pace.TotalPagesRead);
        Assert.Equal(10, report.Pace.TotalReadingDays);
        Assert.Equal(1, report.Pace.CompletedLoans);
        Assert.Equal(1, report.Pace.OpenLoansExcluded);
        Assert.Equal(2, report.Pace.InvalidLoansExcluded);
    }

    [Fact]
    public async Task Reading_pace_of_a_user_with_only_an_open_loan_is_unknown()
    {
        await using var library = new SqliteLibrary();
        var graph = await LibraryGraphs.SeedPaceAsync(library.Context);

        var report = await library.Reader.GetReadingPaceAsync(graph.GraceId, CancellationToken.None);

        Assert.NotNull(report);
        Assert.Null(report.Pace.PagesPerDay);
        Assert.Equal(0, report.Pace.CompletedLoans);
        Assert.Equal(1, report.Pace.OpenLoansExcluded);
    }

    [Fact]
    public async Task Reading_pace_of_an_unknown_user_is_missing()
    {
        await using var library = new SqliteLibrary();

        var report = await library.Reader.GetReadingPaceAsync(4242, CancellationToken.None);

        Assert.Null(report);
    }

    [Fact]
    public async Task Also_borrowed_ranks_distinct_readers_and_skips_the_source_book()
    {
        await using var library = new SqliteLibrary();
        var graph = await LibraryGraphs.SeedCoBorrowingAsync(library.Context);

        var books = await library.Reader.GetAlsoBorrowedAsync(graph.SourceId, 10, CancellationToken.None);

        Assert.NotNull(books);
        Assert.Equal(["Shared", "Only Grace"], books.Select(book => book.Title).ToArray());
        Assert.Equal([2, 1], books.Select(book => book.SharedBorrowerCount).ToArray());
    }

    [Fact]
    public async Task Also_borrowed_is_empty_when_nobody_else_shares_a_reader()
    {
        await using var library = new SqliteLibrary();
        var graph = await LibraryGraphs.SeedCoBorrowingAsync(library.Context);

        var untouched = await library.Reader.GetAlsoBorrowedAsync(graph.UntouchedId, 10, CancellationToken.None);
        var nobody = await library.Reader.GetAlsoBorrowedAsync(graph.NobodyId, 10, CancellationToken.None);

        Assert.NotNull(untouched);
        Assert.Empty(untouched);
        Assert.NotNull(nobody);
        Assert.Empty(nobody);
    }

    [Fact]
    public async Task Also_borrowed_of_an_unknown_book_is_missing()
    {
        await using var library = new SqliteLibrary();

        var books = await library.Reader.GetAlsoBorrowedAsync(4242, 10, CancellationToken.None);

        Assert.Null(books);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task An_illegal_limit_is_rejected(int limit)
    {
        await using var library = new SqliteLibrary();

        var exception = await Assert.ThrowsAsync<InsightValidationException>(() =>
            library.Reader.GetMostBorrowedBooksAsync(limit, CancellationToken.None));

        Assert.Contains("limit", exception.Message, StringComparison.Ordinal);
    }
}
