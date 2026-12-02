namespace Library.Domain.Insights;

/// <summary>
/// The facts the pace calculation needs from a single loan. Persistence types stay outside this record.
/// </summary>
public readonly record struct ReadingInterval(int PageCount, DateTimeOffset BorrowedAt, DateTimeOffset? ReturnedAt);
