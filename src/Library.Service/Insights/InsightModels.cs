using Library.Domain.Insights;

namespace Library.Service.Insights;

public sealed record BookLoanCount(int BookId, string Title, string Author, int LoanCount);

public sealed record UserLoanCount(int UserId, string Name, int LoanCount);

public sealed record AlsoBorrowedBook(int BookId, string Title, string Author, int SharedBorrowerCount);

public sealed record ReadingPaceReport(int UserId, string Name, ReadingPace Pace);
