using System.Globalization;

namespace RpgSim.World.Legends;

/// <summary>A piece of text that, when <c>Link</c> is set, leads to another legends entry.</summary>
public readonly record struct LinkedSpan(string Text, LegendRef? Link);

/// <summary>
/// A sentence or paragraph made of plain and linked pieces, such as
/// "Famine struck [Ashford]; 14 starved." The viewer wraps it to its width
/// and makes the links clickable.
/// </summary>
public sealed class LinkedLine
{
    public LinkedLine(IReadOnlyList<LinkedSpan> spans)
    {
        ArgumentNullException.ThrowIfNull(spans);
        Spans = [.. spans];
    }

    public IReadOnlyList<LinkedSpan> Spans { get; }

    /// <summary>The whole text without links.</summary>
    public string PlainText => string.Concat(Spans.Select(span => span.Text));

    /// <summary>A line with no links.</summary>
    public static LinkedLine Plain(string text) => new([new LinkedSpan(text, null)]);

    public override string ToString() => PlainText;
}

/// <summary>Builds a <see cref="LinkedLine"/> piece by piece.</summary>
public sealed class LinkedLineBuilder
{
    private readonly List<LinkedSpan> _spans = [];

    /// <summary>Adds plain text.</summary>
    public LinkedLineBuilder Text(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > 0)
        {
            _spans.Add(new LinkedSpan(text, null));
        }

        return this;
    }

    /// <summary>Adds a whole number, written the same way on every machine.</summary>
    public LinkedLineBuilder Number(int value) => Text(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Adds text that links to <paramref name="target"/>.</summary>
    public LinkedLineBuilder Link(string text, LegendRef target)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        _spans.Add(new LinkedSpan(text, target));
        return this;
    }

    /// <summary>Adds <paramref name="items"/> as a list such as "A, B and C", each item written by <paramref name="write"/>.</summary>
    public LinkedLineBuilder List<T>(IReadOnlyList<T> items, Action<LinkedLineBuilder, T> write)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(write);
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0)
            {
                Text(i == items.Count - 1 ? " and " : ", ");
            }

            write(this, items[i]);
        }

        return this;
    }

    public LinkedLine Build() => new(_spans);
}
