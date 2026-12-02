using Library.Domain.Warmup;

namespace Library.UnitTests;

public class OddBookIdsTests
{
    [Fact]
    public void Lists_the_odd_ids_from_1_through_99()
    {
        var ids = OddBookIds.BetweenZeroAndOneHundred();

        Assert.Equal(50, ids.Count);
        Assert.Equal(1, ids[0]);
        Assert.Equal(99, ids[^1]);
        Assert.All(ids, id => Assert.True(id is > 0 and < 100 && id % 2 == 1));
        Assert.DoesNotContain(0, ids);
        Assert.DoesNotContain(100, ids);
    }

    [Fact]
    public void Prints_one_id_per_line()
    {
        var writer = new StringWriter();
        OddBookIds.Print(writer);

        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(OddBookIds.BetweenZeroAndOneHundred().Select(id => id.ToString()), lines);
    }

    [Fact]
    public void Print_rejects_a_null_writer()
    {
        Assert.Throws<ArgumentNullException>(() => OddBookIds.Print(null!));
    }
}
