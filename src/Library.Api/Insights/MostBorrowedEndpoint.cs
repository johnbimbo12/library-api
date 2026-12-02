using Library.Contracts.Insights;
using Library.Domain.Insights;

namespace Library.Api.Insights;

public static class MostBorrowedEndpoint
{
    public static RouteGroupBuilder MapMostBorrowed(this RouteGroupBuilder group)
    {
        group.MapGet("/books/most-borrowed", async (
                LibraryInsights.LibraryInsightsClient client,
                int? limit,
                CancellationToken cancellationToken) =>
            {
                if (!InsightQuery.TryResolveLimit(limit, out var resolved, out var error))
                {
                    return InsightResults.Invalid(error!);
                }

                var reply = await client.GetMostBorrowedBooksAsync(
                    new MostBorrowedBooksRequest { Limit = resolved },
                    cancellationToken: cancellationToken);

                var body = reply.Books
                    .Select(book => new BookBorrowCountResponse(book.BookId, book.Title, book.Author, book.LoanCount))
                    .ToArray();
                return Results.Ok(body);
            })
            .WithName("GetMostBorrowedBooks")
            .WithSummary("List the most borrowed books.")
            .WithDescription("Books borrowed at least once, ordered by loan count and then by title. An open loan still counts as a borrow.")
            .Produces<IReadOnlyList<BookBorrowCountResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return group;
    }
}
