using System.Globalization;

namespace Library.Domain.Warmup;

/// <summary>
/// String helpers for book titles.
/// </summary>
public static class BookTitleRules
{
    /// <summary>
    /// Reverses a title by Unicode text elements, so combining marks and surrogate pairs stay intact.
    /// </summary>
    /// <example>"Moby Dick" becomes "kciD yboM".</example>
    public static string Reverse(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var elements = new List<string>();
        var enumerator = StringInfo.GetTextElementEnumerator(title);
        while (enumerator.MoveNext())
        {
            elements.Add(enumerator.GetTextElement());
        }

        elements.Reverse();
        return string.Concat(elements);
    }

    /// <summary>
    /// Repeats <paramref name="title"/> exactly <paramref name="times"/> times.
    /// A count of zero, or an empty title, produces an empty string. A negative count is rejected.
    /// </summary>
    /// <example>("Read", 3) becomes "ReadReadRead".</example>
    public static string Repeat(string title, int times)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (times < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(times), times, "Repeat count must be zero or greater.");
        }

        if (times == 0 || title.Length == 0)
        {
            return string.Empty;
        }

        return string.Create(checked(title.Length * times), (title, times), static (span, state) =>
        {
            var titleSpan = state.title.AsSpan();
            for (var copy = 0; copy < state.times; copy++)
            {
                titleSpan.CopyTo(span.Slice(copy * titleSpan.Length, titleSpan.Length));
            }
        });
    }
}
