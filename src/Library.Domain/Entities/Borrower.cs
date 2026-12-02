namespace Library.Domain.Entities;

/// <summary>
/// A person who can borrow books. Authentication is intentionally out of scope.
/// </summary>
public sealed class Borrower
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Email { get; set; }

    public ICollection<Loan> Loans { get; } = new List<Loan>();
}
