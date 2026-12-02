using Library.Domain.Insights;
using Library.Service.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Service.Insights;

/// <summary>
/// Business queries behind the gRPC service. Reads go to the database; the pace figure itself is a pure calculation.
/// </summary>
public sealed class LibraryInsightsReader(LibraryDbContext database)
{
    /// <summary>
    /// Books that have been borrowed at least once, most borrowed first. An open loan still counts as a borrow.
    /// Ties are broken by title using the database collation.
    /// </summary>
    public async Task<IReadOnlyList<BookLoanCount>> GetMostBorrowedBooksAsync(int limit, CancellationToken cancellationToken)
    {
        InsightLimits.EnsureValid(limit);

        var rows = await database.Books
            .AsNoTracking()
            .Where(book => book.Loans.Any())
            .Select(book => new
            {
                book.Id,
                book.Title,
                book.Author,
                LoanCount = book.Loans.Count,
            })
            .OrderByDescending(book => book.LoanCount)
            .ThenBy(book => book.Title)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return rows
            .Select(book => new BookLoanCount(book.Id, book.Title, book.Author, book.LoanCount))
            .ToList();
    }

    /// <summary>
    /// Borrowers with the most checkouts whose borrow instant falls inside the inclusive window.
    /// Each checkout counts, including a second checkout of a book the person has borrowed before.
    /// </summary>
    public async Task<IReadOnlyList<UserLoanCount>> GetMostActiveUsersAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int limit,
        CancellationToken cancellationToken)
    {
        InsightLimits.EnsureValid(limit);
        if (from > to)
        {
            throw new InsightValidationException("from must be on or before to.");
        }

        var counts = database.Loans
            .AsNoTracking()
            .Where(loan => loan.BorrowedAt >= from && loan.BorrowedAt <= to)
            .GroupBy(loan => loan.BorrowerId)
            .Select(group => new { BorrowerId = group.Key, LoanCount = group.Count() });

        var rows = await counts
            .Join(
                database.Borrowers.AsNoTracking(),
                count => count.BorrowerId,
                borrower => borrower.Id,
                (count, borrower) => new { borrower.Id, borrower.Name, count.LoanCount })
            .OrderByDescending(row => row.LoanCount)
            .ThenBy(row => row.Name)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new UserLoanCount(row.Id, row.Name, row.LoanCount))
            .ToList();
    }

    /// <summary>
    /// Returns null when the user does not exist. A known user with no measurable loans still returns a report.
    /// </summary>
    public async Task<ReadingPaceReport?> GetReadingPaceAsync(int userId, CancellationToken cancellationToken)
    {
        if (userId <= 0)
        {
            throw new InsightValidationException("userId must be a positive id.");
        }

        var borrower = await database.Borrowers
            .AsNoTracking()
            .Include(candidate => candidate.Loans)
            .ThenInclude(loan => loan.Book)
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (borrower is null)
        {
            return null;
        }

        var intervals = borrower.Loans.Select(loan => new ReadingInterval(
            loan.Book.PageCount,
            loan.BorrowedAt,
            loan.ReturnedAt));
        var pace = ReadingPaceCalculator.Calculate(intervals);
        return new ReadingPaceReport(borrower.Id, borrower.Name, pace);
    }

    /// <summary>
    /// Other books borrowed by people who borrowed <paramref name="bookId"/>, ranked by how many of those people also borrowed each one.
    /// A person counts once per other book. Returns null when the book does not exist.
    /// </summary>
    public async Task<IReadOnlyList<AlsoBorrowedBook>?> GetAlsoBorrowedAsync(
        int bookId,
        int limit,
        CancellationToken cancellationToken)
    {
        if (bookId <= 0)
        {
            throw new InsightValidationException("bookId must be a positive id.");
        }

        InsightLimits.EnsureValid(limit);

        var bookExists = await database.Books.AsNoTracking().AnyAsync(book => book.Id == bookId, cancellationToken);
        if (!bookExists)
        {
            return null;
        }

        var borrowerIds = database.Loans
            .AsNoTracking()
            .Where(loan => loan.BookId == bookId)
            .Select(loan => loan.BorrowerId);

        // One row per borrower per other book. Counting those rows is the number of shared borrowers.
        // The reduced set is small, so the ranking stays in memory and does not depend on provider-specific grouping.
        var pairs = await database.Loans
            .AsNoTracking()
            .Where(loan => loan.BookId != bookId && borrowerIds.Contains(loan.BorrowerId))
            .Select(loan => new { loan.BookId, loan.Book.Title, loan.Book.Author, loan.BorrowerId })
            .Distinct()
            .ToListAsync(cancellationToken);

        return pairs
            .GroupBy(pair => new { pair.BookId, pair.Title, pair.Author })
            .Select(group => new AlsoBorrowedBook(group.Key.BookId, group.Key.Title, group.Key.Author, group.Count()))
            .OrderByDescending(book => book.SharedBorrowerCount)
            .ThenBy(book => book.Title, StringComparer.Ordinal)
            .Take(limit)
            .ToList();
    }
}
