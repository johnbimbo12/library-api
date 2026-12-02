namespace Library.Api.GraphQL;

public sealed record Book(int Id, string Title, string Author);

public sealed record User(int Id, string Name);

public sealed record BorrowedBook(Book Book, int LoanCount);

public sealed record ActiveUser(User User, int LoanCount);

public sealed record CoBorrowedBook(Book Book, int SharedBorrowerCount);

public sealed record ReadingPace(
    User User,
    double? PagesPerDay,
    int TotalPagesRead,
    double TotalReadingDays,
    int CompletedLoans,
    int OpenLoansExcluded,
    int InvalidLoansExcluded,
    string Assumption);
