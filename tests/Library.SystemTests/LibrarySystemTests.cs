using System.Net;
using System.Net.Http.Json;
using Library.Api.Insights;

namespace Library.SystemTests;

[Collection(LibrarySystemCollection.Name)]
public class LibrarySystemTests(LibrarySystemFixture fixture)
{
    [Fact]
    public async Task Most_borrowed_matches_the_demo_catalog()
    {
        var books = await fixture.GetAsync<BookBorrowCountResponse[]>("/api/books/most-borrowed?limit=10");

        Assert.Equal(DemoOracle.MostBorrowed(10), books);
    }

    [Fact]
    public async Task Most_active_in_2024_matches_the_demo_catalog()
    {
        var users = await fixture.GetAsync<UserBorrowCountResponse[]>(
            "/api/users/most-active?from=2024-01-01&to=2024-12-31&limit=10");

        Assert.Equal(DemoOracle.MostActive(new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31), 10), users);
    }

    [Fact]
    public async Task Most_active_in_2023_is_only_the_checkout_from_that_year()
    {
        var users = await fixture.GetAsync<UserBorrowCountResponse[]>(
            "/api/users/most-active?from=2023-01-01&to=2023-12-31");

        Assert.Equal(DemoOracle.MostActive(new DateOnly(2023, 1, 1), new DateOnly(2023, 12, 31), 10), users);
        var only = Assert.Single(users!);
        Assert.Equal("Grace Hopper", only.Name);
    }

    [Fact]
    public async Task Reading_pace_for_ada_matches_the_calculator_and_excludes_her_open_loan()
    {
        var body = await fixture.GetAsync<ReadingPaceResponse>("/api/users/1/reading-pace");
        var expected = DemoOracle.Pace(1);

        Assert.NotNull(body);
        Assert.Equal("Ada Lovelace", body.Name);
        Assert.Equal(expected.PagesPerDay, body.PagesPerDay);
        Assert.Equal(expected.TotalPagesRead, body.TotalPagesRead);
        Assert.Equal(expected.TotalReadingDays, body.TotalReadingDays);
        Assert.Equal(expected.CompletedLoans, body.CompletedLoans);
        Assert.Equal(expected.OpenLoansExcluded, body.OpenLoansExcluded);
        Assert.Equal(1, body.OpenLoansExcluded);
        Assert.Equal(ReadingPaceCalculatorAssumption(), body.Assumption);
    }

    [Fact]
    public async Task Reading_pace_for_a_single_completed_loan_is_exact()
    {
        var body = await fixture.GetAsync<ReadingPaceResponse>("/api/users/5/reading-pace");
        var expected = DemoOracle.Pace(5);

        Assert.NotNull(body);
        Assert.Equal("Barbara Liskov", body.Name);
        Assert.Equal(expected.PagesPerDay, body.PagesPerDay);
        Assert.Equal(0, body.OpenLoansExcluded);
    }

    [Fact]
    public async Task Also_borrowed_for_dune_matches_the_demo_catalog()
    {
        var books = await fixture.GetAsync<AlsoBorrowedResponse[]>("/api/books/2/also-borrowed?limit=10");

        Assert.Equal(DemoOracle.AlsoBorrowed(2, 10), books);
    }

    [Fact]
    public async Task Also_borrowed_is_empty_when_the_only_reader_borrowed_nothing_else()
    {
        var books = await fixture.GetAsync<AlsoBorrowedResponse[]>("/api/books/7/also-borrowed");

        Assert.NotNull(books);
        Assert.Empty(books);
    }

    [Fact]
    public async Task Unknown_user_and_book_are_problem_details()
    {
        var user = await fixture.Client.GetAsync("/api/users/999/reading-pace");
        var book = await fixture.Client.GetAsync("/api/books/999/also-borrowed");

        Assert.Equal(HttpStatusCode.NotFound, user.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, book.StatusCode);
        Assert.Equal("application/problem+json", user.Content.Headers.ContentType?.MediaType);
        Assert.Contains("999", await user.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/api/books/most-borrowed?limit=0")]
    [InlineData("/api/books/most-borrowed?limit=101")]
    [InlineData("/api/users/most-active?from=2024-05-01&to=2024-01-01")]
    [InlineData("/api/users/most-active?to=2024-01-01")]
    [InlineData("/api/users/0/reading-pace")]
    public async Task Invalid_queries_are_problem_details(string url)
    {
        var response = await fixture.Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Health_and_the_open_api_document_are_available()
    {
        var health = await fixture.Client.GetAsync("/health");
        var swagger = await fixture.Client.GetAsync("/swagger/v1/swagger.json");
        var document = await swagger.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        Assert.Contains("/api/books/most-borrowed", document, StringComparison.Ordinal);
        Assert.Contains("/api/users/most-active", document, StringComparison.Ordinal);
        Assert.Contains("/api/users/{userId}/reading-pace", document, StringComparison.Ordinal);
        Assert.Contains("/api/books/{bookId}/also-borrowed", document, StringComparison.Ordinal);
    }

    private static string ReadingPaceCalculatorAssumption() =>
        Library.Domain.Insights.ReadingPaceCalculator.Assumption;
}
