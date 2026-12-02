namespace Library.Domain.Insights;

/// <summary>
/// Shared bounds for list-style insight queries.
/// </summary>
public static class InsightLimits
{
    public const int Default = 10;

    public const int Maximum = 100;

    public static void EnsureValid(int limit)
    {
        if (limit < 1 || limit > Maximum)
        {
            throw new InsightValidationException($"limit must be between 1 and {Maximum}.");
        }
    }
}
