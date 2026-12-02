using Library.Domain.Insights;
using Library.Service.Data;

namespace Library.SystemTests;

/// <summary>
/// Expected insight figures derived from the demo catalog with LINQ, independent of EF and gRPC.
/// </summary>
internal static class DemoOracle
{
    public static IReadOnlyList<ExpectedBook> MostBorrowed(int limit)
    {
        var books = DemoCatalog.CreateBooks().ToDictionary(book => book.Id);
        return DemoCatalog.CreateLoans()
            .GroupBy(loan => loan.BookId)
            .Select(group => new ExpectedBook(
                group.Key,
                books[group.Key].Title,
                books[group.Key].Author,
                group.Count()))
            .OrderByDescending(row => row.Count)
            .ThenBy(row => row.Title, StringComparer.Ordinal)
            .Take(limit)
            .ToArray();
    }

    public static IReadOnlyList<ExpectedUser> MostActive(DateOnly from, DateOnly to, int limit)
    {
        if (!InsightQuery.TryResolveWindow(from, to, out var start, out var end, out var error))
        {
            throw new InvalidOperationException(error);
        }

        var borrowers = DemoCatalog.CreateBorrowers().ToDictionary(borrower => borrower.Id);
        return DemoCatalog.CreateLoans()
            .Where(loan => loan.BorrowedAt >= start && loan.BorrowedAt <= end)
            .GroupBy(loan => loan.BorrowerId)
            .Select(group => new ExpectedUser(group.Key, borrowers[group.Key].Name, group.Count()))
            .OrderByDescending(row => row.LoanCount)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .Take(limit)
            .ToArray();
    }

    public static ReadingPace Pace(int userId)
    {
        var pages = DemoCatalog.CreateBooks().ToDictionary(book => book.Id, book => book.PageCount);
        var intervals = DemoCatalog.CreateLoans()
            .Where(loan => loan.BorrowerId == userId)
            .Select(loan => new ReadingInterval(pages[loan.BookId], loan.BorrowedAt, loan.ReturnedAt));
        return ReadingPaceCalculator.Calculate(intervals);
    }

    public static IReadOnlyList<ExpectedBook> AlsoBorrowed(int bookId, int limit)
    {
        var books = DemoCatalog.CreateBooks().ToDictionary(book => book.Id);
        var borrowers = DemoCatalog.CreateLoans()
            .Where(loan => loan.BookId == bookId)
            .Select(loan => loan.BorrowerId)
            .Distinct()
            .ToHashSet();

        return DemoCatalog.CreateLoans()
            .Where(loan => loan.BookId != bookId && borrowers.Contains(loan.BorrowerId))
            .Select(loan => (loan.BookId, loan.BorrowerId))
            .Distinct()
            .GroupBy(pair => pair.BookId)
            .Select(group => new ExpectedBook(
                group.Key,
                books[group.Key].Title,
                books[group.Key].Author,
                group.Count()))
            .OrderByDescending(row => row.Count)
            .ThenBy(row => row.Title, StringComparer.Ordinal)
            .Take(limit)
            .ToArray();
    }
}

internal sealed record ExpectedBook(int BookId, string Title, string Author, int Count);

internal sealed record ExpectedUser(int UserId, string Name, int LoanCount);
