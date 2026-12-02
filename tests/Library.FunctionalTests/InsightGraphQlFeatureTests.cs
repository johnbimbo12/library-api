using System.Text.Json;
using Library.Testing;

namespace Library.FunctionalTests;

public class InsightGraphQlFeatureTests
{
    [Fact]
    public async Task Most_borrowed_orders_by_count_then_title_through_graphql()
    {
        await using var stack = await GraphQlStack.StartAsync();
        await stack.SeedAsync(async database => await LibraryGraphs.SeedBorrowingCountsAsync(database));

        using var document = await stack.QueryAsync(
            """
            query {
              mostBorrowedBooks(limit: 10) {
                book { title }
                loanCount
              }
            }
            """);

        var books = document.RootElement.GetProperty("data").GetProperty("mostBorrowedBooks").EnumerateArray().ToArray();
        Assert.Equal(["Alpha", "Beta", "Gamma"], books.Select(book => book.GetProperty("book").GetProperty("title").GetString()!).ToArray());
        Assert.Equal([2, 2, 1], books.Select(book => book.GetProperty("loanCount").GetInt32()).ToArray());
    }

    [Fact]
    public async Task Most_active_keeps_only_checkouts_inside_the_utc_day()
    {
        await using var stack = await GraphQlStack.StartAsync();
        await stack.SeedAsync(LibraryGraphs.SeedActivityWindowAsync);

        using var document = await stack.QueryAsync(
            """
            query {
              mostActiveUsers(from: "2024-01-01", to: "2024-01-01") {
                user { name }
                loanCount
              }
            }
            """);

        var only = Assert.Single(document.RootElement.GetProperty("data").GetProperty("mostActiveUsers").EnumerateArray());
        Assert.Equal("Ada Lovelace", only.GetProperty("user").GetProperty("name").GetString());
        Assert.Equal(2, only.GetProperty("loanCount").GetInt32());
    }

    [Fact]
    public async Task Reading_pace_reports_exclusions_and_a_null_pace_when_nothing_was_returned()
    {
        await using var stack = await GraphQlStack.StartAsync();
        await stack.SeedAsync(async database => await LibraryGraphs.SeedPaceAsync(database));

        using var ada = await stack.QueryAsync(
            """
            query {
              readingPace(userId: 1) {
                pagesPerDay
                totalPagesRead
                completedLoans
                openLoansExcluded
                invalidLoansExcluded
              }
            }
            """);
        using var grace = await stack.QueryAsync(
            """
            query {
              readingPace(userId: 2) {
                pagesPerDay
                completedLoans
                openLoansExcluded
              }
            }
            """);

        var adaPace = ada.RootElement.GetProperty("data").GetProperty("readingPace");
        Assert.Equal(10, adaPace.GetProperty("pagesPerDay").GetDouble());
        Assert.Equal(100, adaPace.GetProperty("totalPagesRead").GetInt32());
        Assert.Equal(1, adaPace.GetProperty("completedLoans").GetInt32());
        Assert.Equal(1, adaPace.GetProperty("openLoansExcluded").GetInt32());
        Assert.Equal(2, adaPace.GetProperty("invalidLoansExcluded").GetInt32());

        var gracePace = grace.RootElement.GetProperty("data").GetProperty("readingPace");
        Assert.Equal(JsonValueKind.Null, gracePace.GetProperty("pagesPerDay").ValueKind);
        Assert.Equal(0, gracePace.GetProperty("completedLoans").GetInt32());
        Assert.Equal(1, gracePace.GetProperty("openLoansExcluded").GetInt32());
    }

    [Fact]
    public async Task Also_borrowed_counts_each_reader_once_and_rejects_an_unknown_book()
    {
        await using var stack = await GraphQlStack.StartAsync();
        var sourceId = 0;
        await stack.SeedAsync(async database =>
        {
            var graph = await LibraryGraphs.SeedCoBorrowingAsync(database);
            sourceId = graph.SourceId;
        });

        using var found = await stack.QueryAsync(
            $$"""
            query {
              alsoBorrowed(bookId: {{sourceId}}, limit: 10) {
                book { title }
                sharedBorrowerCount
              }
            }
            """);
        using var missing = await stack.QueryAsync(
            "query { alsoBorrowed(bookId: 4242) { sharedBorrowerCount } }");

        var books = found.RootElement.GetProperty("data").GetProperty("alsoBorrowed").EnumerateArray().ToArray();
        Assert.Equal(["Shared", "Only Grace"], books.Select(book => book.GetProperty("book").GetProperty("title").GetString()!).ToArray());
        Assert.Equal(2, books[0].GetProperty("sharedBorrowerCount").GetInt32());
        Assert.Equal("NOT_FOUND", missing.RootElement.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
    }
}
