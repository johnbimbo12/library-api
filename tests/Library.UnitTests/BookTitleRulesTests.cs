using Library.Domain.Warmup;

namespace Library.UnitTests;

public class BookTitleRulesTests
{
    [Fact]
    public void Reverses_the_sample_title()
    {
        Assert.Equal("kciD yboM", BookTitleRules.Reverse("Moby Dick"));
    }

    [Fact]
    public void Reverse_keeps_a_combining_mark_with_its_base_character()
    {
        var title = "ae\u0301";
        Assert.Equal("e\u0301a", BookTitleRules.Reverse(title));
    }

    [Fact]
    public void Reverse_keeps_a_surrogate_pair_emoji_intact()
    {
        Assert.Equal("😀iH", BookTitleRules.Reverse("Hi😀"));
    }

    [Fact]
    public void Reverse_of_an_empty_title_is_empty()
    {
        Assert.Equal(string.Empty, BookTitleRules.Reverse(string.Empty));
    }

    [Fact]
    public void Reverse_rejects_a_null_title()
    {
        Assert.Throws<ArgumentNullException>(() => BookTitleRules.Reverse(null!));
    }

    [Fact]
    public void Repeats_a_title_the_requested_number_of_times()
    {
        Assert.Equal("ReadReadRead", BookTitleRules.Repeat("Read", 3));
    }

    [Theory]
    [InlineData("Read", 0)]
    [InlineData("", 4)]
    public void Repeat_of_zero_or_an_empty_title_is_empty(string title, int times)
    {
        Assert.Equal(string.Empty, BookTitleRules.Repeat(title, times));
    }

    [Fact]
    public void Repeat_rejects_a_negative_count()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => BookTitleRules.Repeat("Read", -1));
        Assert.Equal("times", exception.ParamName);
    }

    [Fact]
    public void Repeat_rejects_a_null_title()
    {
        Assert.Throws<ArgumentNullException>(() => BookTitleRules.Repeat(null!, 2));
    }
}
