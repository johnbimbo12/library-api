namespace Library.Domain.Insights;

/// <summary>
/// Validates the public shape of an insight query and turns calendar dates into an inclusive UTC window.
/// </summary>
public static class InsightQuery
{
    public static bool TryResolveLimit(int? requested, out int limit, out string? error)
    {
        limit = requested ?? InsightLimits.Default;
        if (limit < 1 || limit > InsightLimits.Maximum)
        {
            error = $"limit must be between 1 and {InsightLimits.Maximum}.";
            return false;
        }

        error = null;
        return true;
    }

    public static bool TryRequirePositiveId(int id, string name, out string? error)
    {
        if (id > 0)
        {
            error = null;
            return true;
        }

        error = $"{name} must be a positive id.";
        return false;
    }

    /// <summary>
    /// Interprets <paramref name="from"/> and <paramref name="to"/> as inclusive UTC calendar days.
    /// A date-only <c>to</c> therefore includes checkouts later that same day.
    /// </summary>
    public static bool TryResolveWindow(
        DateOnly? from,
        DateOnly? to,
        out DateTimeOffset start,
        out DateTimeOffset end,
        out string? error)
    {
        start = default;
        end = default;

        if (from is null || to is null)
        {
            error = "from and to are required dates.";
            return false;
        }

        if (from.Value > to.Value)
        {
            error = "from must be on or before to.";
            return false;
        }

        start = new DateTimeOffset(from.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        end = new DateTimeOffset(to.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);
        error = null;
        return true;
    }
}
