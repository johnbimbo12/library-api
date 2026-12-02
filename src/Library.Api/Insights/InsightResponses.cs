namespace Library.Api.Insights;

public sealed record BookBorrowCountResponse(int BookId, string Title, string Author, int LoanCount);

public sealed record UserBorrowCountResponse(int UserId, string Name, int LoanCount);

public sealed record ReadingPaceResponse(
    int UserId,
    string Name,
    double? PagesPerDay,
    int TotalPagesRead,
    double TotalReadingDays,
    int CompletedLoans,
    int OpenLoansExcluded,
    int InvalidLoansExcluded,
    string Assumption);

public sealed record AlsoBorrowedResponse(int BookId, string Title, string Author, int SharedBorrowerCount);
