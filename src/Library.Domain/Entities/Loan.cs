namespace Library.Domain.Entities;

/// <summary>
/// One checkout of a book by a borrower. <see cref="ReturnedAt"/> is null while the book is still out.
/// </summary>
public sealed class Loan
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public Book Book { get; set; } = null!;

    public int BorrowerId { get; set; }

    public Borrower Borrower { get; set; } = null!;

    public DateTimeOffset BorrowedAt { get; set; }

    public DateTimeOffset? ReturnedAt { get; set; }
}
