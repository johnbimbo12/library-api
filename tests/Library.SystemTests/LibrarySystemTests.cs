using System.Net;

namespace Library.SystemTests;

[Collection(LibrarySystemCollection.Name)]
public class LibrarySystemTests(LibrarySystemFixture fixture)
{
    [Fact]
    public async Task Most_borrowed_matches_the_demo_catalog()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              mostBorrowedBooks(limit: 10) {
                book { id title author }
                loanCount
              }
            }
            """);

        Assert.Equal(
            DemoOracle.MostBorrowed(10),
            GraphQlClient.BorrowedBooks(document, "mostBorrowedBooks", "loanCount"));
    }

    [Fact]
    public async Task Most_active_in_2024_matches_the_demo_catalog()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              mostActiveUsers(from: "2024-01-01", to: "2024-12-31", limit: 10) {
                user { id name }
                loanCount
              }
            }
            """);

        Assert.Equal(
            DemoOracle.MostActive(new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31), 10),
            GraphQlClient.ActiveUsers(document));
    }

    [Fact]
    public async Task Most_active_in_2023_is_only_the_checkout_from_that_year()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              mostActiveUsers(from: "2023-01-01", to: "2023-12-31") {
                user { id name }
                loanCount
              }
            }
            """);

        var users = GraphQlClient.ActiveUsers(document);
        Assert.Equal(DemoOracle.MostActive(new DateOnly(2023, 1, 1), new DateOnly(2023, 12, 31), 10), users);
        var only = Assert.Single(users);
        Assert.Equal("Grace Hopper", only.Name);
    }

    [Fact]
    public async Task Reading_pace_for_ada_matches_the_calculator_and_excludes_her_open_loan()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              readingPace(userId: 1) {
                user { id name }
                pagesPerDay
                totalPagesRead
                totalReadingDays
                completedLoans
                openLoansExcluded
                invalidLoansExcluded
                assumption
              }
            }
            """);
        var pace = document.RootElement.GetProperty("data").GetProperty("readingPace");
        var expected = DemoOracle.Pace(1);

        Assert.Equal("Ada Lovelace", pace.GetProperty("user").GetProperty("name").GetString());
        Assert.Equal(expected.PagesPerDay, pace.GetProperty("pagesPerDay").GetDouble());
        Assert.Equal(expected.TotalPagesRead, pace.GetProperty("totalPagesRead").GetInt32());
        Assert.Equal(expected.TotalReadingDays, pace.GetProperty("totalReadingDays").GetDouble());
        Assert.Equal(expected.CompletedLoans, pace.GetProperty("completedLoans").GetInt32());
        Assert.Equal(1, pace.GetProperty("openLoansExcluded").GetInt32());
        Assert.Equal(expected.OpenLoansExcluded, pace.GetProperty("openLoansExcluded").GetInt32());
        Assert.Equal(ReadingPaceCalculatorAssumption(), pace.GetProperty("assumption").GetString());
    }

    [Fact]
    public async Task Reading_pace_for_a_single_completed_loan_is_exact()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              readingPace(userId: 5) {
                user { name }
                pagesPerDay
                openLoansExcluded
              }
            }
            """);
        var pace = document.RootElement.GetProperty("data").GetProperty("readingPace");
        var expected = DemoOracle.Pace(5);

        Assert.Equal("Barbara Liskov", pace.GetProperty("user").GetProperty("name").GetString());
        Assert.Equal(expected.PagesPerDay, pace.GetProperty("pagesPerDay").GetDouble());
        Assert.Equal(0, pace.GetProperty("openLoansExcluded").GetInt32());
    }

    [Fact]
    public async Task Also_borrowed_for_dune_matches_the_demo_catalog()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              alsoBorrowed(bookId: 2, limit: 10) {
                book { id title author }
                sharedBorrowerCount
              }
            }
            """);

        Assert.Equal(
            DemoOracle.AlsoBorrowed(2, 10),
            GraphQlClient.BorrowedBooks(document, "alsoBorrowed", "sharedBorrowerCount"));
    }

    [Fact]
    public async Task Also_borrowed_is_empty_when_the_only_reader_borrowed_nothing_else()
    {
        using var document = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            """
            query {
              alsoBorrowed(bookId: 7) {
                book { id }
                sharedBorrowerCount
              }
            }
            """);

        Assert.Empty(GraphQlClient.BorrowedBooks(document, "alsoBorrowed", "sharedBorrowerCount"));
    }

    [Fact]
    public async Task Unknown_user_and_book_are_graphql_not_found_errors()
    {
        using var user = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            "query { readingPace(userId: 999) { pagesPerDay } }");
        using var book = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            "query { alsoBorrowed(bookId: 999) { sharedBorrowerCount } }");

        Assert.Equal("NOT_FOUND", GraphQlClient.RequireErrorCode(user));
        Assert.Contains("999", GraphQlClient.RequireErrorMessage(user), StringComparison.Ordinal);
        Assert.Equal("NOT_FOUND", GraphQlClient.RequireErrorCode(book));
        Assert.Contains("999", GraphQlClient.RequireErrorMessage(book), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("query { mostBorrowedBooks(limit: 0) { loanCount } }")]
    [InlineData("query { mostBorrowedBooks(limit: 101) { loanCount } }")]
    [InlineData("query { mostActiveUsers(from: \"2024-05-01\", to: \"2024-01-01\") { loanCount } }")]
    [InlineData("query { readingPace(userId: 0) { pagesPerDay } }")]
    [InlineData("query { alsoBorrowed(bookId: 0) { sharedBorrowerCount } }")]
    public async Task Invalid_queries_use_the_bad_user_input_code(string query)
    {
        using var document = await GraphQlClient.ExecuteAsync(fixture.Client, query);

        Assert.Equal("BAD_USER_INPUT", GraphQlClient.RequireErrorCode(document));
    }

    [Fact]
    public async Task Health_and_the_graphql_playground_are_available()
    {
        var health = await fixture.Client.GetAsync("/health");
        using var playgroundRequest = new HttpRequestMessage(HttpMethod.Get, "/graphql");
        playgroundRequest.Headers.Accept.ParseAdd("text/html");
        var playground = await fixture.Client.SendAsync(playgroundRequest);
        var html = await playground.Content.ReadAsStringAsync();

        using var schema = await GraphQlClient.ExecuteAsync(
            fixture.Client,
            "{ __schema { queryType { fields { name } } } }");
        var fields = schema.RootElement
            .GetProperty("data").GetProperty("__schema").GetProperty("queryType").GetProperty("fields")
            .EnumerateArray()
            .Select(field => field.GetProperty("name").GetString())
            .ToArray();

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, playground.StatusCode);
        Assert.Contains("Nitro", html, StringComparison.Ordinal);
        Assert.Contains("mostBorrowedBooks", fields);
        Assert.Contains("mostActiveUsers", fields);
        Assert.Contains("readingPace", fields);
        Assert.Contains("alsoBorrowed", fields);
    }

    private static string ReadingPaceCalculatorAssumption() =>
        Library.Domain.Insights.ReadingPaceCalculator.Assumption;
}
