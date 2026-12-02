using Library.Contracts.Insights;
using Library.Domain.Insights;

namespace Library.Api.Insights;

public static class AlsoBorrowedEndpoint
{
    public static RouteGroupBuilder MapAlsoBorrowed(this RouteGroupBuilder group)
    {
        group.MapGet("/books/{bookId:int}/also-borrowed", async (
                LibraryInsights.LibraryInsightsClient client,
                int bookId,
                int? limit,
                CancellationToken cancellationToken) =>
            {
                if (!InsightQuery.TryRequirePositiveId(bookId, "bookId", out var idError))
                {
                    return InsightResults.Invalid(idError!);
                }

                if (!InsightQuery.TryResolveLimit(limit, out var resolved, out var limitError))
                {
                    return InsightResults.Invalid(limitError!);
                }

                var reply = await client.GetAlsoBorrowedAsync(
                    new AlsoBorrowedRequest { BookId = bookId, Limit = resolved },
                    cancellationToken: cancellationToken);

                var body = reply.Books
                    .Select(book => new AlsoBorrowedResponse(book.BookId, book.Title, book.Author, book.SharedBorrowerCount))
                    .ToArray();
                return Results.Ok(body);
            })
            .WithName("GetAlsoBorrowed")
            .WithSummary("List other books borrowed by readers of a given book.")
            .WithDescription("Finds everyone who borrowed the given book, then ranks the other books those people borrowed. A person counts once toward each other book, even if they borrowed it twice. The given book is excluded.")
            .Produces<IReadOnlyList<AlsoBorrowedResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
