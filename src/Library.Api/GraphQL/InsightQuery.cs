using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using HotChocolate;
using Library.Contracts.Insights;
using Library.Domain.Insights;
using DomainQuery = Library.Domain.Insights.InsightQuery;

namespace Library.Api.GraphQL;

/// <summary>
/// Public GraphQL queries. Each one calls the library service over gRPC and does not open a database connection.
/// </summary>
public sealed class InsightQuery
{
    [GraphQLDescription("Books borrowed at least once, most borrowed first. An open loan still counts as a borrow. Ties are broken by title.")]
    public async Task<IReadOnlyList<BorrowedBook>> MostBorrowedBooks(
        [GraphQLDescription("How many books to return. Defaults to 10. Must be from 1 to 100.")] int? limit,
        [Service] LibraryInsights.LibraryInsightsClient client,
        CancellationToken cancellationToken)
    {
        if (!DomainQuery.TryResolveLimit(limit, out var resolved, out var error))
        {
            throw Invalid(error!);
        }

        var reply = await CallAsync(() => client.GetMostBorrowedBooksAsync(
            new MostBorrowedBooksRequest { Limit = resolved },
            cancellationToken: cancellationToken).ResponseAsync);

        return reply.Books
            .Select(book => new BorrowedBook(new Book(book.BookId, book.Title, book.Author), book.LoanCount))
            .ToArray();
    }

    [GraphQLDescription("Borrowers with the most checkouts whose borrow instant falls in the inclusive UTC day window. Each checkout counts, including a repeat of the same book.")]
    public async Task<IReadOnlyList<ActiveUser>> MostActiveUsers(
        [GraphQLDescription("First UTC calendar day of the window, inclusive.")] DateOnly from,
        [GraphQLDescription("Last UTC calendar day of the window, inclusive.")] DateOnly to,
        [GraphQLDescription("How many borrowers to return. Defaults to 10. Must be from 1 to 100.")] int? limit,
        [Service] LibraryInsights.LibraryInsightsClient client,
        CancellationToken cancellationToken)
    {
        if (!DomainQuery.TryResolveLimit(limit, out var resolved, out var limitError))
        {
            throw Invalid(limitError!);
        }

        if (!DomainQuery.TryResolveWindow(from, to, out var start, out var end, out var windowError))
        {
            throw Invalid(windowError!);
        }

        var reply = await CallAsync(() => client.GetMostActiveUsersAsync(
            new MostActiveUsersRequest
            {
                From = Timestamp.FromDateTimeOffset(start),
                To = Timestamp.FromDateTimeOffset(end),
                Limit = resolved,
            },
            cancellationToken: cancellationToken).ResponseAsync);

        return reply.Users
            .Select(user => new ActiveUser(new User(user.UserId, user.Name), user.LoanCount))
            .ToArray();
    }

    [GraphQLDescription(ReadingPaceCalculator.Assumption)]
    public async Task<ReadingPace> ReadingPace(
        [GraphQLDescription("Borrower id.")] int userId,
        [Service] LibraryInsights.LibraryInsightsClient client,
        CancellationToken cancellationToken)
    {
        if (!DomainQuery.TryRequirePositiveId(userId, "userId", out var error))
        {
            throw Invalid(error!);
        }

        var reply = await CallAsync(() => client.GetReadingPaceAsync(
            new ReadingPaceRequest { UserId = userId },
            cancellationToken: cancellationToken).ResponseAsync);

        return new ReadingPace(
            new User(reply.UserId, reply.Name),
            reply.HasPagesPerDay ? reply.PagesPerDay : null,
            reply.TotalPagesRead,
            reply.TotalReadingDays,
            reply.CompletedLoans,
            reply.OpenLoansExcluded,
            reply.InvalidLoansExcluded,
            string.IsNullOrWhiteSpace(reply.Assumption) ? ReadingPaceCalculator.Assumption : reply.Assumption);
    }

    [GraphQLDescription("Other books borrowed by people who borrowed this book. A person counts once per other book. The given book is excluded.")]
    public async Task<IReadOnlyList<CoBorrowedBook>> AlsoBorrowed(
        [GraphQLDescription("Book id.")] int bookId,
        [GraphQLDescription("How many books to return. Defaults to 10. Must be from 1 to 100.")] int? limit,
        [Service] LibraryInsights.LibraryInsightsClient client,
        CancellationToken cancellationToken)
    {
        if (!DomainQuery.TryRequirePositiveId(bookId, "bookId", out var idError))
        {
            throw Invalid(idError!);
        }

        if (!DomainQuery.TryResolveLimit(limit, out var resolved, out var limitError))
        {
            throw Invalid(limitError!);
        }

        var reply = await CallAsync(() => client.GetAlsoBorrowedAsync(
            new AlsoBorrowedRequest { BookId = bookId, Limit = resolved },
            cancellationToken: cancellationToken).ResponseAsync);

        return reply.Books
            .Select(book => new CoBorrowedBook(new Book(book.BookId, book.Title, book.Author), book.SharedBorrowerCount))
            .ToArray();
    }

    private static GraphQLException Invalid(string message) =>
        new(ErrorBuilder.New().SetMessage(message).SetCode("BAD_USER_INPUT").Build());

    private static async Task<T> CallAsync<T>(Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        catch (RpcException exception)
        {
            var code = exception.StatusCode switch
            {
                StatusCode.NotFound => "NOT_FOUND",
                StatusCode.InvalidArgument => "BAD_USER_INPUT",
                StatusCode.Unavailable => "SERVICE_UNAVAILABLE",
                _ => "BAD_GATEWAY",
            };
            var message = string.IsNullOrWhiteSpace(exception.Status.Detail)
                ? "The library service call failed."
                : exception.Status.Detail;
            throw new GraphQLException(ErrorBuilder.New().SetMessage(message).SetCode(code).Build());
        }
    }
}
