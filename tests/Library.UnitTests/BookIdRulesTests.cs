using Library.Domain.Warmup;

namespace Library.UnitTests;

public class BookIdRulesTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(1024)]
    [InlineData(1 << 30)]
    public void Positive_powers_of_two_are_accepted(int bookId)
    {
        Assert.True(BookIdRules.IsPowerOfTwo(bookId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(-8)]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void Zero_negatives_and_other_integers_are_rejected(int bookId)
    {
        Assert.False(BookIdRules.IsPowerOfTwo(bookId));
    }
}
