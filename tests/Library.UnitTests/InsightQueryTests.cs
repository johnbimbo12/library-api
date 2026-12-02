using Library.Domain.Insights;

namespace Library.UnitTests;

public class InsightQueryTests
{
    [Fact]
    public void A_missing_limit_uses_the_default()
    {
        var resolved = InsightQuery.TryResolveLimit(null, out var limit, out var error);

        Assert.True(resolved);
        Assert.Null(error);
        Assert.Equal(InsightLimits.Default, limit);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    public void Limits_inside_the_bounds_are_accepted(int requested)
    {
        Assert.True(InsightQuery.TryResolveLimit(requested, out var limit, out var error));
        Assert.Equal(requested, limit);
        Assert.Null(error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Limits_outside_the_bounds_are_rejected(int requested)
    {
        Assert.False(InsightQuery.TryResolveLimit(requested, out _, out var error));
        Assert.Equal("limit must be between 1 and 100.", error);
    }

    [Theory]
    [InlineData(0, "userId")]
    [InlineData(-4, "bookId")]
    public void Non_positive_ids_are_rejected(int id, string name)
    {
        Assert.False(InsightQuery.TryRequirePositiveId(id, name, out var error));
        Assert.Equal($"{name} must be a positive id.", error);
    }

    [Fact]
    public void A_window_requires_both_dates_in_order()
    {
        Assert.False(InsightQuery.TryResolveWindow(null, new DateOnly(2024, 1, 2), out _, out _, out var missing));
        Assert.Equal("from and to are required dates.", missing);

        Assert.False(InsightQuery.TryResolveWindow(new DateOnly(2024, 2, 1), new DateOnly(2024, 1, 1), out _, out _, out var reversed));
        Assert.Equal("from must be on or before to.", reversed);
    }

    [Fact]
    public void A_single_calendar_day_covers_that_entire_utc_day()
    {
        var day = new DateOnly(2024, 6, 15);
        Assert.True(InsightQuery.TryResolveWindow(day, day, out var start, out var end, out var error));

        Assert.Null(error);
        Assert.Equal(new DateTimeOffset(2024, 6, 15, 0, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(TimeOnly.MaxValue, TimeOnly.FromDateTime(end.UtcDateTime));
        Assert.True(start <= end);
    }
}
