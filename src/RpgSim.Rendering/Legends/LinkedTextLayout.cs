using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RpgSim.World.Legends;

namespace RpgSim.Rendering.Legends;

/// <summary>A piece of laid-out text: where it goes and, for links, where it leads.</summary>
/// <param name="Text">The text, without line breaks.</param>
/// <param name="Bounds">Where it is drawn, relative to the top-left of the paragraph.</param>
/// <param name="Link">The entry it leads to, or null for plain text.</param>
public sealed record TextRun(string Text, Rectangle Bounds, LegendRef? Link);

/// <summary>Word-wraps a <see cref="LinkedLine"/> to a width, keeping each link in as few pieces as possible.</summary>
public static partial class LinkedTextLayout
{
    /// <summary>Lays out <paramref name="line"/> in <paramref name="width"/> pixels and returns its runs and total height.</summary>
    public static (IReadOnlyList<TextRun> Runs, int Height) Layout(LinkedLine line, SpriteFont font, int width)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(font);

        var runs = new List<TextRun>();
        int lineHeight = font.LineSpacing;
        float x = 0;
        int y = 0;

        foreach (var span in line.Spans)
        {
            string pending = string.Empty;
            float pendingStart = x;

            foreach (Match word in WordPattern().Matches(span.Text))
            {
                float wordWidth = font.MeasureString(word.Value.TrimEnd()).X;
                // Punctuation such as the full stop after a name stays on its line rather than wrapping alone.
                bool punctuation = !word.Value.Any(char.IsLetterOrDigit);
                if (x > 0 && x + wordWidth > width && !punctuation)
                {
                    Flush(runs, pending, pendingStart, y, font, span.Link);
                    pending = string.Empty;
                    x = 0;
                    y += lineHeight;
                    pendingStart = 0;
                    if (string.IsNullOrWhiteSpace(word.Value))
                    {
                        continue;
                    }
                }

                pending += word.Value;
                x = pendingStart + font.MeasureString(pending).X;
            }

            Flush(runs, pending, pendingStart, y, font, span.Link);
        }

        return (runs, y + lineHeight);
    }

    private static void Flush(List<TextRun> runs, string text, float x, int y, SpriteFont font, LegendRef? link)
    {
        if (text.Length == 0)
        {
            return;
        }

        // Trailing spaces are part of the text but not of a link's clickable area.
        var size = font.MeasureString(link is null ? text : text.TrimEnd());
        runs.Add(new TextRun(text, new Rectangle((int)x, y, (int)Math.Ceiling(size.X), font.LineSpacing), link));
    }

    // A word with the spaces after it, or a run of leading spaces.
    [GeneratedRegex(@"\S+\s*|\s+")]
    private static partial Regex WordPattern();
}
