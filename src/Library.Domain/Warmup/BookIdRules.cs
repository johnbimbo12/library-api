namespace Library.Domain.Warmup;

/// <summary>
/// Rules for numeric book identifiers.
/// </summary>
public static class BookIdRules
{
    /// <summary>
    /// Returns whether <paramref name="bookId"/> is a power of two.
    /// Zero and every negative id are not powers of two. One is two to the power of zero, so it is included.
    /// </summary>
    public static bool IsPowerOfTwo(int bookId)
    {
        // The bit test is only applied to positive ids. int.MinValue would overflow if it were negated,
        // and it is not a power of two anyway.
        return bookId > 0 && (bookId & (bookId - 1)) == 0;
    }
}
