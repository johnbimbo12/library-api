namespace Library.Domain.Insights;

/// <summary>
/// Estimates pages per day from completed loans. The wording of the rule is <see cref="Assumption"/>.
/// </summary>
public static class ReadingPaceCalculator
{
    public const string Assumption =
        "Pages per day equals the total page count of completed loans divided by the sum of each loan's duration in days. " +
        "Reading is assumed to be continuous from the borrow instant until the return instant, and overlapping loans are counted separately rather than merged. " +
        "Unreturned loans are excluded because the number of pages read is unknown. " +
        "Loans with a non-positive duration or a negative page count are excluded. " +
        "The pace is rounded to two decimal places and the total number of days is rounded to four decimal places, both away from zero.";

    public static ReadingPace Calculate(IEnumerable<ReadingInterval> loans)
    {
        ArgumentNullException.ThrowIfNull(loans);

        var totalPages = 0;
        var totalTicks = 0L;
        var completed = 0;
        var open = 0;
        var invalid = 0;

        foreach (var loan in loans)
        {
            if (loan.ReturnedAt is null)
            {
                open++;
                continue;
            }

            var duration = loan.ReturnedAt.Value - loan.BorrowedAt;
            if (loan.PageCount < 0 || duration <= TimeSpan.Zero)
            {
                invalid++;
                continue;
            }

            totalPages += loan.PageCount;
            totalTicks += duration.Ticks;
            completed++;
        }

        if (completed == 0)
        {
            return new ReadingPace(null, 0, 0, 0, open, invalid);
        }

        var totalDays = (decimal)totalTicks / TimeSpan.TicksPerDay;
        var pagesPerDay = decimal.Round(totalPages / totalDays, 2, MidpointRounding.AwayFromZero);
        var roundedDays = decimal.Round(totalDays, 4, MidpointRounding.AwayFromZero);

        return new ReadingPace((double)pagesPerDay, totalPages, (double)roundedDays, completed, open, invalid);
    }
}
