using Library.Domain.Entities;

namespace Library.Service.Data;

/// <summary>
/// Deterministic catalog used to demonstrate the insight endpoints. Identifiers are stable so the README examples stay valid.
/// </summary>
public static class DemoCatalog
{
    public static IReadOnlyList<Book> CreateBooks() =>
    [
        Book(1, "The Hobbit", "J.R.R. Tolkien", 310),
        Book(2, "Dune", "Frank Herbert", 688),
        Book(3, "Pride and Prejudice", "Jane Austen", 432),
        Book(4, "Kindred", "Octavia E. Butler", 264),
        Book(5, "Neuromancer", "William Gibson", 271),
        Book(6, "The Left Hand of Darkness", "Ursula K. Le Guin", 304),
        Book(7, "Frankenstein", "Mary Shelley", 280),
    ];

    public static IReadOnlyList<Borrower> CreateBorrowers() =>
    [
        Borrower(1, "Ada Lovelace", "ada@example.com"),
        Borrower(2, "Alan Turing", "alan@example.com"),
        Borrower(3, "Grace Hopper", "grace@example.com"),
        Borrower(4, "Katherine Johnson", "katherine@example.com"),
        Borrower(5, "Barbara Liskov", "barbara@example.com"),
    ];

    public static IReadOnlyList<Loan> CreateLoans() =>
    [
        Loan(1, bookId: 1, borrowerId: 1, new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 11)),
        Loan(2, bookId: 2, borrowerId: 1, new DateOnly(2024, 2, 1), new DateOnly(2024, 2, 21)),
        Loan(3, bookId: 5, borrowerId: 1, new DateOnly(2024, 6, 1), new DateOnly(2024, 6, 11)),
        Loan(4, bookId: 6, borrowerId: 1, new DateOnly(2025, 3, 1), returned: null),

        Loan(5, bookId: 1, borrowerId: 2, new DateOnly(2024, 3, 1), new DateOnly(2024, 3, 16)),
        Loan(6, bookId: 2, borrowerId: 2, new DateOnly(2024, 4, 1), new DateOnly(2024, 5, 1)),
        Loan(7, bookId: 5, borrowerId: 2, new DateOnly(2025, 1, 10), new DateOnly(2025, 1, 20)),

        Loan(8, bookId: 1, borrowerId: 3, new DateOnly(2024, 7, 1), new DateOnly(2024, 7, 8)),
        Loan(9, bookId: 2, borrowerId: 3, new DateOnly(2024, 8, 1), new DateOnly(2024, 8, 15)),
        Loan(10, bookId: 4, borrowerId: 3, new DateOnly(2023, 11, 1), new DateOnly(2023, 11, 20)),

        Loan(11, bookId: 2, borrowerId: 4, new DateOnly(2024, 12, 1), new DateOnly(2024, 12, 20)),
        Loan(12, bookId: 3, borrowerId: 4, new DateOnly(2025, 2, 1), new DateOnly(2025, 2, 15)),

        Loan(13, bookId: 7, borrowerId: 5, new DateOnly(2024, 5, 1), new DateOnly(2024, 5, 15)),
    ];

    private static Book Book(int id, string title, string author, int pageCount) => new()
    {
        Id = id,
        Title = title,
        Author = author,
        PageCount = pageCount,
    };

    private static Borrower Borrower(int id, string name, string email) => new()
    {
        Id = id,
        Name = name,
        Email = email,
    };

    private static Loan Loan(int id, int bookId, int borrowerId, DateOnly borrowed, DateOnly? returned) => new()
    {
        Id = id,
        BookId = bookId,
        BorrowerId = borrowerId,
        BorrowedAt = AtMidnightUtc(borrowed),
        ReturnedAt = returned is null ? null : AtMidnightUtc(returned.Value),
    };

    private static DateTimeOffset AtMidnightUtc(DateOnly date) =>
        new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
