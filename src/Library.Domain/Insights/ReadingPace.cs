namespace Library.Domain.Insights;

/// <summary>
/// The outcome of <see cref="ReadingPaceCalculator"/>. <see cref="PagesPerDay"/> is null when nothing completed can be measured.
/// </summary>
public sealed record ReadingPace(
    double? PagesPerDay,
    int TotalPagesRead,
    double TotalReadingDays,
    int CompletedLoans,
    int OpenLoansExcluded,
    int InvalidLoansExcluded);
