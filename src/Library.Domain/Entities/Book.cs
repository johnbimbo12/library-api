namespace Library.Domain.Entities;

/// <summary>
/// A catalogued book. Page count is the figure used when estimating reading pace.
/// </summary>
public sealed class Book
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string Author { get; set; }

    public int PageCount { get; set; }

    public ICollection<Loan> Loans { get; } = new List<Loan>();
}
