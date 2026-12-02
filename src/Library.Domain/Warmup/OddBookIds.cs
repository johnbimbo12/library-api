namespace Library.Domain.Warmup;

/// <summary>
/// Odd book identifiers in a fixed demonstration range.
/// </summary>
public static class OddBookIds
{
    /// <summary>
    /// Odd integers in the closed range from 0 to 100. Both endpoints are even, so the result is 1, 3, ..., 99.
    /// </summary>
    public static IReadOnlyList<int> BetweenZeroAndOneHundred()
    {
        var ids = new int[50];
        for (var index = 0; index < ids.Length; index++)
        {
            ids[index] = (index * 2) + 1;
        }

        return ids;
    }

    /// <summary>
    /// Writes each odd id from <see cref="BetweenZeroAndOneHundred"/> on its own line.
    /// </summary>
    public static void Print(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        foreach (var id in BetweenZeroAndOneHundred())
        {
            writer.WriteLine(id);
        }
    }
}
