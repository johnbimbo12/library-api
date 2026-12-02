using Library.Domain.Entities;
using Library.Domain.Insights;
using Library.Service.Data;

namespace Library.Testing;

public static class LibraryGraphs
{
    public static DateTimeOffset Utc(int year, int month, int day) =>
        new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    public static async Task<BorrowingCountGraph> SeedBorrowingCountsAsync(LibraryDbContext database)
    {
        var alpha = Book("Alpha");
        var beta = Book("Beta");
        var gamma = Book("Gamma");
        var delta = Book("Delta");
        var ada = Person("Ada", "ada-counts@example.com");
        var alan = Person("Alan", "alan-counts@example.com");
        database.AddRange(alpha, beta, gamma, delta, ada, alan);
        await database.SaveChangesAsync();

        database.Loans.AddRange(
            Loan(alpha, ada, Utc(2024, 1, 1), Utc(2024, 1, 5)),
            Loan(alpha, alan, Utc(2024, 2, 1), Utc(2024, 2, 5)),
            Loan(beta, ada, Utc(2024, 3, 1), Utc(2024, 3, 5)),
            Loan(beta, alan, Utc(2024, 4, 1), Utc(2024, 4, 5)),
            Loan(gamma, ada, Utc(2024, 5, 1), returned: null));
        await database.SaveChangesAsync();

        return new BorrowingCountGraph(alpha.Id, beta.Id, gamma.Id, delta.Id);
    }

    public static async Task SeedActivityWindowAsync(LibraryDbContext database)
    {
        var book = Book("Window");
        var ada = Person("Ada Lovelace", "ada-window@example.com");
        var alan = Person("Alan Turing", "alan-window@example.com");
        var grace = Person("Grace Hopper", "grace-window@example.com");
        database.AddRange(book, ada, alan, grace);
        await database.SaveChangesAsync();

        if (!InsightQuery.TryResolveWindow(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 1), out var start, out var end, out _))
        {
            throw new InvalidOperationException("The activity-window scenario could not build its date range.");
        }

        database.Loans.AddRange(
            Loan(book, ada, start, start.AddDays(1)),
            Loan(book, ada, end, end.AddDays(1)),
            Loan(book, alan, start.AddTicks(-1), start.AddDays(1)),
            Loan(book, grace, end.AddTicks(1), end.AddDays(2)));
        await database.SaveChangesAsync();
    }

    public static async Task<PaceGraph> SeedPaceAsync(LibraryDbContext database)
    {
        var readable = Book("Readable", pages: 100);
        var openBook = Book("Open", pages: 50);
        var invalidBook = Book("Invalid", pages: 80);
        var zeroBook = Book("Zero", pages: 40);
        var ada = Person("Ada Lovelace", "ada-pace@example.com");
        var grace = Person("Grace Hopper", "grace-pace@example.com");
        database.AddRange(readable, openBook, invalidBook, zeroBook, ada, grace);
        await database.SaveChangesAsync();

        var start = Utc(2024, 1, 1);
        database.Loans.AddRange(
            Loan(readable, ada, start, start.AddDays(10)),
            Loan(openBook, ada, start, returned: null),
            Loan(invalidBook, ada, start, start.AddDays(-1)),
            Loan(zeroBook, ada, start, start),
            Loan(openBook, grace, start, returned: null));
        await database.SaveChangesAsync();

        return new PaceGraph(ada.Id, grace.Id);
    }

    public static async Task<CoBorrowingGraph> SeedCoBorrowingAsync(LibraryDbContext database)
    {
        var source = Book("Source");
        var shared = Book("Shared");
        var onlyGrace = Book("Only Grace");
        var untouched = Book("Untouched");
        var nobody = Book("Nobody");
        var ada = Person("Ada", "ada-also@example.com");
        var grace = Person("Grace", "grace-also@example.com");
        database.AddRange(source, shared, onlyGrace, untouched, nobody, ada, grace);
        await database.SaveChangesAsync();

        var start = Utc(2024, 1, 1);
        database.Loans.AddRange(
            Loan(source, ada, start, start.AddDays(2)),
            Loan(shared, ada, start, start.AddDays(2)),
            Loan(shared, ada, start.AddDays(3), start.AddDays(4)),
            Loan(source, grace, start, start.AddDays(2)),
            Loan(shared, grace, start, start.AddDays(2)),
            Loan(onlyGrace, grace, start, returned: null));
        await database.SaveChangesAsync();

        return new CoBorrowingGraph(source.Id, shared.Id, onlyGrace.Id, untouched.Id, nobody.Id);
    }

    private static Book Book(string title, int pages = 120) => new()
    {
        Title = title,
        Author = "Test Author",
        PageCount = pages,
    };

    private static Borrower Person(string name, string email) => new()
    {
        Name = name,
        Email = email,
    };

    private static Loan Loan(Book book, Borrower borrower, DateTimeOffset borrowed, DateTimeOffset? returned) => new()
    {
        Book = book,
        Borrower = borrower,
        BorrowedAt = borrowed,
        ReturnedAt = returned,
    };
}

public sealed record BorrowingCountGraph(int AlphaId, int BetaId, int GammaId, int DeltaId);

public sealed record PaceGraph(int AdaId, int GraceId);

public sealed record CoBorrowingGraph(int SourceId, int SharedId, int OnlyGraceId, int UntouchedId, int NobodyId);
