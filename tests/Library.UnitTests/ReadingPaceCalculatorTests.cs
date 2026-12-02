using Library.Domain.Insights;

namespace Library.UnitTests;

public class ReadingPaceCalculatorTests
{
    private static readonly DateTimeOffset Start = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Divides_pages_by_the_loan_duration()
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(310, Start, Start.AddDays(10)),
        ]);

        Assert.Equal(31, pace.PagesPerDay);
        Assert.Equal(310, pace.TotalPagesRead);
        Assert.Equal(10, pace.TotalReadingDays);
        Assert.Equal(1, pace.CompletedLoans);
        Assert.Equal(0, pace.OpenLoansExcluded);
        Assert.Equal(0, pace.InvalidLoansExcluded);
    }

    [Fact]
    public void Sums_pages_and_durations_across_loans()
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(100, Start, Start.AddDays(10)),
            new ReadingInterval(50, Start.AddDays(20), Start.AddDays(25)),
        ]);

        Assert.Equal(10, pace.PagesPerDay);
        Assert.Equal(150, pace.TotalPagesRead);
        Assert.Equal(15, pace.TotalReadingDays);
        Assert.Equal(2, pace.CompletedLoans);
    }

    [Fact]
    public void Overlapping_loans_are_counted_separately()
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(100, Start, Start.AddDays(10)),
            new ReadingInterval(100, Start.AddDays(5), Start.AddDays(15)),
        ]);

        Assert.Equal(10, pace.PagesPerDay);
        Assert.Equal(20, pace.TotalReadingDays);
        Assert.Equal(2, pace.CompletedLoans);
    }

    [Fact]
    public void Unreturned_and_non_positive_loans_are_excluded()
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(100, Start, Start.AddDays(10)),
            new ReadingInterval(500, Start, ReturnedAt: null),
            new ReadingInterval(80, Start, Start.AddDays(-1)),
            new ReadingInterval(40, Start, Start),
            new ReadingInterval(-5, Start, Start.AddDays(2)),
        ]);

        Assert.Equal(10, pace.PagesPerDay);
        Assert.Equal(100, pace.TotalPagesRead);
        Assert.Equal(1, pace.CompletedLoans);
        Assert.Equal(1, pace.OpenLoansExcluded);
        Assert.Equal(3, pace.InvalidLoansExcluded);
    }

    [Fact]
    public void A_known_reader_with_no_completed_loan_has_no_pace()
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(200, Start, ReturnedAt: null),
        ]);

        Assert.Null(pace.PagesPerDay);
        Assert.Equal(0, pace.TotalPagesRead);
        Assert.Equal(0, pace.TotalReadingDays);
        Assert.Equal(0, pace.CompletedLoans);
        Assert.Equal(1, pace.OpenLoansExcluded);
    }

    [Fact]
    public void An_empty_history_has_no_pace()
    {
        var pace = ReadingPaceCalculator.Calculate([]);

        Assert.Null(pace.PagesPerDay);
        Assert.Equal(0, pace.CompletedLoans);
    }

    [Fact]
    public void Zero_pages_is_a_completed_loan()
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(0, Start, Start.AddDays(4)),
        ]);

        Assert.Equal(0, pace.PagesPerDay);
        Assert.Equal(1, pace.CompletedLoans);
    }

    [Theory]
    [InlineData(1, 8, 0.13)]
    [InlineData(1, 6, 0.17)]
    public void Rounds_half_away_from_zero_to_two_decimal_places(int pages, int days, double expected)
    {
        var pace = ReadingPaceCalculator.Calculate(
        [
            new ReadingInterval(pages, Start, Start.AddDays(days)),
        ]);

        Assert.Equal(expected, pace.PagesPerDay);
    }

    [Fact]
    public void Rejects_a_null_loan_sequence()
    {
        Assert.Throws<ArgumentNullException>(() => ReadingPaceCalculator.Calculate(null!));
    }

    [Fact]
    public void Assumption_states_how_open_and_overlapping_loans_are_treated()
    {
        Assert.Contains("Unreturned", ReadingPaceCalculator.Assumption, StringComparison.Ordinal);
        Assert.Contains("overlapping", ReadingPaceCalculator.Assumption, StringComparison.OrdinalIgnoreCase);
    }
}
