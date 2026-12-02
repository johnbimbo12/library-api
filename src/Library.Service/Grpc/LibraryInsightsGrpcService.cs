using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Library.Contracts.Insights;
using Library.Domain.Insights;
using Library.Service.Insights;
using ContractAlsoBorrowed = Library.Contracts.Insights.AlsoBorrowedBook;

namespace Library.Service.Grpc;

public sealed class LibraryInsightsGrpcService(LibraryInsightsReader reader) : LibraryInsights.LibraryInsightsBase
{
    public override async Task<MostBorrowedBooksReply> GetMostBorrowedBooks(
        MostBorrowedBooksRequest request,
        ServerCallContext context)
    {
        var books = await reader.GetMostBorrowedBooksAsync(RequireLimit(request.Limit), context.CancellationToken);
        var reply = new MostBorrowedBooksReply();
        reply.Books.AddRange(books.Select(book => new BookBorrowCount
        {
            BookId = book.BookId,
            Title = book.Title,
            Author = book.Author,
            LoanCount = book.LoanCount,
        }));
        return reply;
    }

    public override async Task<MostActiveUsersReply> GetMostActiveUsers(
        MostActiveUsersRequest request,
        ServerCallContext context)
    {
        if (request.From is null || request.To is null)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "from and to are required dates."));
        }

        var from = request.From.ToDateTimeOffset();
        var to = request.To.ToDateTimeOffset();
        var users = await reader.GetMostActiveUsersAsync(from, to, RequireLimit(request.Limit), context.CancellationToken);
        var reply = new MostActiveUsersReply();
        reply.Users.AddRange(users.Select(user => new UserBorrowCount
        {
            UserId = user.UserId,
            Name = user.Name,
            LoanCount = user.LoanCount,
        }));
        return reply;
    }

    public override async Task<ReadingPaceReply> GetReadingPace(ReadingPaceRequest request, ServerCallContext context)
    {
        var report = await reader.GetReadingPaceAsync(request.UserId, context.CancellationToken);
        if (report is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"User {request.UserId} was not found."));
        }

        var reply = new ReadingPaceReply
        {
            UserId = report.UserId,
            Name = report.Name,
            TotalPagesRead = report.Pace.TotalPagesRead,
            TotalReadingDays = report.Pace.TotalReadingDays,
            CompletedLoans = report.Pace.CompletedLoans,
            OpenLoansExcluded = report.Pace.OpenLoansExcluded,
            InvalidLoansExcluded = report.Pace.InvalidLoansExcluded,
            Assumption = ReadingPaceCalculator.Assumption,
        };

        if (report.Pace.PagesPerDay is double pagesPerDay)
        {
            reply.PagesPerDay = pagesPerDay;
        }

        return reply;
    }

    public override async Task<AlsoBorrowedReply> GetAlsoBorrowed(AlsoBorrowedRequest request, ServerCallContext context)
    {
        var books = await reader.GetAlsoBorrowedAsync(request.BookId, RequireLimit(request.Limit), context.CancellationToken);
        if (books is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Book {request.BookId} was not found."));
        }

        var reply = new AlsoBorrowedReply();
        reply.Books.AddRange(books.Select(book => new ContractAlsoBorrowed
        {
            BookId = book.BookId,
            Title = book.Title,
            Author = book.Author,
            SharedBorrowerCount = book.SharedBorrowerCount,
        }));
        return reply;
    }

    private static int RequireLimit(int limit)
    {
        try
        {
            InsightLimits.EnsureValid(limit);
            return limit;
        }
        catch (InsightValidationException exception)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, exception.Message));
        }
    }
}
