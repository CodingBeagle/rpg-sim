using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RpgSim.World.History;
using RpgSim.World.Legends;

namespace RpgSim.Rendering.Legends;

/// <summary>What a click in the legends viewer asks for: open an entry, go back, open or collapse a group of the list, or show a tab.</summary>
public readonly record struct LegendsClick(LegendRef? Open, bool Back, LegendCategory? Toggle = null, LegendsTab? Tab = null);

/// <summary>
/// Draws the legends viewer: two tabs over a searchable list on the left
/// (the world's entries, and its tales, legends and myths),
/// and the open entry's page, with its description and history, on the
/// right. Names in the text are links. It keeps the scroll positions and
/// the selected row, and tells the host what a click at a point means; the
/// host owns the input and the <see cref="LegendsBrowser"/>.
/// </summary>
public sealed class LegendsView : IDisposable
{
    private const int HeaderHeight = 48;
    private const int ListWidth = 330;
    private const int Padding = 20;
    private const int SearchBoxHeight = 34;
    private const int TabBarHeight = 34;
    private const int ParagraphGap = 8;
    private const int TimelineGap = 5;

    private static readonly Color _background = new(20, 22, 28);
    private static readonly Color _panel = new(28, 31, 39);
    private static readonly Color _header = new(14, 15, 20);
    private static readonly Color _rowHover = new(42, 46, 58);
    private static readonly Color _rowSelected = new(55, 62, 82);
    private static readonly Color _text = new(230, 225, 211);
    private static readonly Color _muted = new(140, 138, 128);
    private static readonly Color _decision = new(190, 186, 172);
    private static readonly Color _gone = new(110, 108, 102);
    private static readonly Color _accent = new(217, 179, 106);
    private static readonly Color _link = new(127, 178, 229);
    private static readonly Color _linkHover = new(178, 211, 245);
    private static readonly Color _goneLink = new(98, 128, 160);

    private static readonly RasterizerState _clipped = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    private readonly LegendsFonts _fonts;
    private readonly Texture2D _pixel;
    private readonly HashSet<LegendRef> _goneLinks = [];

    // The open page, laid out once per entry and width rather than every frame.
    private List<PageText> _page = [];
    private int _pageHeight;
    private LegendRef? _pageRef;
    private int _pageWidth;

    // Where things were drawn last frame, for clicks.
    private Rectangle _listArea;
    private Rectangle _pageArea;
    private Rectangle _backButton;
    private Rectangle _entriesTab;
    private Rectangle _talesTab;

    public LegendsView(GraphicsDevice graphicsDevice, LegendsFonts fonts)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        ArgumentNullException.ThrowIfNull(fonts);

        _fonts = fonts;
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>How far the list is scrolled, in pixels.</summary>
    public int ListScroll { get; private set; }

    /// <summary>How far the open page is scrolled, in pixels.</summary>
    public int PageScroll { get; private set; }

    /// <summary>The highlighted row of the list, as an index into <see cref="LegendsBrowser.Rows"/>.</summary>
    public int SelectedIndex { get; private set; }

    private int RowHeight => _fonts.Body.LineSpacing + 6;

    /// <summary>Tells the view which entries no longer exist, so links to them can be drawn dimmer.</summary>
    public void SetLegends(WorldLegends legends)
    {
        ArgumentNullException.ThrowIfNull(legends);
        _goneLinks.Clear();
        _goneLinks.UnionWith(legends.Entries.Where(entry => entry.IsGone).Select(entry => entry.Ref));
        _pageRef = null;
        ResetList();
        PageScroll = 0;
    }

    /// <summary>Moves the highlighted row by <paramref name="rows"/> and scrolls the list to keep it in view.</summary>
    public void MoveSelection(LegendsBrowser browser, int rows)
    {
        ArgumentNullException.ThrowIfNull(browser);
        if (browser.Rows.Count == 0)
        {
            return;
        }

        SelectedIndex = Math.Clamp(SelectedIndex + rows, 0, browser.Rows.Count - 1);
        int rowTop = SelectedIndex * RowHeight;
        int visible = Math.Max(RowHeight, _listArea.Height);
        if (rowTop < ListScroll)
        {
            ListScroll = rowTop;
        }
        else if (rowTop + RowHeight > ListScroll + visible)
        {
            ListScroll = rowTop + RowHeight - visible;
        }
    }

    /// <summary>Puts the highlight back on the first row and scrolls the list to the top, after the search changes.</summary>
    public void ResetList()
    {
        SelectedIndex = 0;
        ListScroll = 0;
    }

    /// <summary>Scrolls whichever pane is under <paramref name="mouse"/> by <paramref name="pixels"/> (positive scrolls down).</summary>
    public void Scroll(Point mouse, int pixels)
    {
        if (_listArea.Contains(mouse))
        {
            ListScroll += pixels;
        }
        else
        {
            ScrollPage(pixels);
        }
    }

    /// <summary>Scrolls the open page by <paramref name="pixels"/>.</summary>
    public void ScrollPage(int pixels) => PageScroll += pixels;

    /// <summary>The height of the visible part of the page, for paging with Page Up and Page Down.</summary>
    public int PageViewHeight => Math.Max(1, _pageArea.Height);

    /// <summary>What a click at <paramref name="point"/> means, as of the last frame drawn.</summary>
    public LegendsClick ClickAt(LegendsBrowser browser, Point point)
    {
        ArgumentNullException.ThrowIfNull(browser);

        if (browser.CanGoBack && _backButton.Contains(point))
        {
            return new LegendsClick(null, Back: true);
        }

        if (_entriesTab.Contains(point))
        {
            return new LegendsClick(null, false, Tab: LegendsTab.Entries);
        }

        if (_talesTab.Contains(point))
        {
            return new LegendsClick(null, false, Tab: LegendsTab.Tales);
        }

        if (_listArea.Contains(point))
        {
            int row = (point.Y - _listArea.Y + ListScroll) / RowHeight;
            return browser.Rows.ElementAtOrDefault(row) switch
            {
                { Entry: { } entry } => new LegendsClick(entry.Ref, false),
                { IsHeading: true } heading => new LegendsClick(null, false, heading.Category),
                _ => default,
            };
        }

        if (_pageArea.Contains(point))
        {
            var local = new Point(point.X - _pageArea.X, point.Y - _pageArea.Y + PageScroll);
            var link = _page.FirstOrDefault(text => text.Link is not null && text.Bounds.Contains(local));
            return link is null ? default : new LegendsClick(link.Link, false);
        }

        return default;
    }

    /// <summary>Draws the whole viewer over the screen. Begins and ends its own sprite batches.</summary>
    /// <param name="spriteBatch">The batch to draw with.</param>
    /// <param name="browser">What to show.</param>
    /// <param name="mouse">The mouse position, for hover highlights.</param>
    /// <param name="caption">A short line about the world shown in the header, such as the seed.</param>
    public void Draw(SpriteBatch spriteBatch, LegendsBrowser browser, Point mouse, string caption)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(browser);
        ArgumentNullException.ThrowIfNull(caption);

        var screen = spriteBatch.GraphicsDevice.Viewport.Bounds;
        int listTop = HeaderHeight + TabBarHeight + SearchBoxHeight + (Padding / 2);
        _listArea = new Rectangle(0, listTop, ListWidth, screen.Height - listTop);
        _pageArea = new Rectangle(ListWidth + Padding + 8, HeaderHeight + Padding, screen.Width - ListWidth - (Padding * 2) - 16, screen.Height - HeaderHeight - (Padding * 2));

        EnsurePageLayout(browser.Current, _pageArea.Width);
        ListScroll = Math.Clamp(ListScroll, 0, Math.Max(0, (browser.Rows.Count * RowHeight) - _listArea.Height));
        SelectedIndex = Math.Clamp(SelectedIndex, 0, Math.Max(0, browser.Rows.Count - 1));
        PageScroll = Math.Clamp(PageScroll, 0, Math.Max(0, _pageHeight - _pageArea.Height));

        spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        Fill(spriteBatch, screen, _background);
        Fill(spriteBatch, new Rectangle(0, HeaderHeight, ListWidth, screen.Height - HeaderHeight), _panel);
        DrawHeader(spriteBatch, browser, screen, mouse, caption);
        DrawTabs(spriteBatch, browser, mouse);
        DrawSearchBox(spriteBatch, browser);
        spriteBatch.End();

        DrawClipped(spriteBatch, _listArea, () => DrawList(spriteBatch, browser, mouse));
        DrawClipped(spriteBatch, _pageArea, () => DrawPage(spriteBatch, mouse));
    }

    public void Dispose() => _pixel.Dispose();

    private void DrawHeader(SpriteBatch spriteBatch, LegendsBrowser browser, Rectangle screen, Point mouse, string caption)
    {
        Fill(spriteBatch, new Rectangle(0, 0, screen.Width, HeaderHeight), _header);
        int textY = (HeaderHeight - _fonts.Bold.LineSpacing) / 2;
        DrawString(spriteBatch, _fonts.Bold, "LEGENDS", new Vector2(Padding, textY), _accent);

        float x = Padding + _fonts.Bold.MeasureString("LEGENDS").X + 24;
        DrawString(spriteBatch, _fonts.Body, caption, new Vector2(x, textY), _muted);
        x += _fonts.Body.MeasureString(caption).X + 32;

        _backButton = Rectangle.Empty;
        if (browser.CanGoBack)
        {
            const string BackLabel = "< Back";
            var size = _fonts.Bold.MeasureString(BackLabel);
            _backButton = new Rectangle((int)x - 10, 8, (int)size.X + 20, HeaderHeight - 16);
            Fill(spriteBatch, _backButton, _backButton.Contains(mouse) ? _rowSelected : _rowHover);
            DrawString(spriteBatch, _fonts.Bold, BackLabel, new Vector2(x, textY), _text);
        }

        const string Hints = "Type to search   Enter: open   Tab: tales   Backspace: back   Esc: map";
        float hintsX = screen.Width - Padding - _fonts.Body.MeasureString(Hints).X;
        DrawString(spriteBatch, _fonts.Body, Hints, new Vector2(hintsX, textY), _muted);
    }

    // Two tabs side by side across the list panel; the shown one is underlined.
    private void DrawTabs(SpriteBatch spriteBatch, LegendsBrowser browser, Point mouse)
    {
        int half = ListWidth / 2;
        _entriesTab = new Rectangle(0, HeaderHeight, half, TabBarHeight);
        _talesTab = new Rectangle(half, HeaderHeight, ListWidth - half, TabBarHeight);
        DrawTab(spriteBatch, _entriesTab, "Entries", browser.Tab == LegendsTab.Entries, mouse);
        DrawTab(spriteBatch, _talesTab, "Tales and legends", browser.Tab == LegendsTab.Tales, mouse);
    }

    private void DrawTab(SpriteBatch spriteBatch, Rectangle bounds, string label, bool shown, Point mouse)
    {
        if (!shown && bounds.Contains(mouse))
        {
            Fill(spriteBatch, bounds, _rowHover);
        }

        var font = shown ? _fonts.Bold : _fonts.Body;
        var size = font.MeasureString(label);
        var position = new Vector2(bounds.X + ((bounds.Width - size.X) / 2), bounds.Y + ((bounds.Height - font.LineSpacing) / 2));
        DrawString(spriteBatch, font, label, position, shown ? _accent : _muted);
        if (shown)
        {
            Fill(spriteBatch, new Rectangle(bounds.X + 8, bounds.Bottom - 3, bounds.Width - 16, 3), _accent);
        }
    }

    private void DrawSearchBox(SpriteBatch spriteBatch, LegendsBrowser browser)
    {
        var box = new Rectangle(Padding / 2, HeaderHeight + TabBarHeight + (Padding / 2), ListWidth - Padding, SearchBoxHeight - 4);
        Fill(spriteBatch, box, _background);
        var textPosition = new Vector2(box.X + 10, box.Y + ((box.Height - _fonts.Body.LineSpacing) / 2));
        if (browser.Query.Length == 0)
        {
            DrawString(spriteBatch, _fonts.Body, "Search names...", textPosition, _muted);
        }
        else
        {
            string matches = $"{browser.Matches.Count}";
            DrawString(spriteBatch, _fonts.Body, browser.Query + "|", textPosition, _text);
            DrawString(spriteBatch, _fonts.Body, matches, new Vector2(box.Right - 10 - _fonts.Body.MeasureString(matches).X, textPosition.Y), _muted);
        }
    }

    private void DrawList(SpriteBatch spriteBatch, LegendsBrowser browser, Point mouse)
    {
        var rows = browser.Rows;
        int first = ListScroll / RowHeight;
        int last = Math.Min(rows.Count - 1, (ListScroll + _listArea.Height) / RowHeight);

        for (int i = first; i <= last; i++)
        {
            var row = rows[i];
            var bounds = new Rectangle(_listArea.X, _listArea.Y + (i * RowHeight) - ListScroll, _listArea.Width, RowHeight);
            float textY = bounds.Y + ((RowHeight - _fonts.Body.LineSpacing) / 2);
            bool highlighted = i == SelectedIndex || bounds.Contains(mouse);

            if (row.Entry is not { } entry)
            {
                if (highlighted)
                {
                    Fill(spriteBatch, bounds, _rowHover);
                }

                DrawDisclosure(spriteBatch, new Point(bounds.X + Padding, bounds.Y + (RowHeight / 2)), row.IsCollapsed);
                string heading = Heading(row.Category);
                var headingPosition = new Vector2(bounds.X + Padding + 16, textY);
                DrawString(spriteBatch, _fonts.Bold, heading, headingPosition, _accent);
                DrawString(spriteBatch, _fonts.Body, $"{row.Count}", headingPosition + new Vector2(_fonts.Bold.MeasureString(heading).X + 8, 0), _muted);
                continue;
            }

            if (entry == browser.Current)
            {
                Fill(spriteBatch, bounds, _rowSelected);
                Fill(spriteBatch, new Rectangle(bounds.X, bounds.Y, 4, bounds.Height), _accent);
            }
            else if (highlighted)
            {
                Fill(spriteBatch, bounds, _rowHover);
            }

            int indent = row.Category == LegendCategory.World ? 8 : 24;
            DrawString(spriteBatch, _fonts.Body, entry.Title, new Vector2(bounds.X + Padding + indent, textY), entry.IsGone ? _gone : _text);
        }

        if (rows.Count == 0)
        {
            string empty = browser.Query.Trim().Length == 0 && browser.Tab == LegendsTab.Tales ? "No tales are told yet." : "Nothing matches.";
            DrawString(spriteBatch, _fonts.Body, empty, new Vector2(_listArea.X + Padding, _listArea.Y + 4), _muted);
        }
    }

    private void DrawPage(SpriteBatch spriteBatch, Point mouse)
    {
        var local = new Point(mouse.X - _pageArea.X, mouse.Y - _pageArea.Y + PageScroll);
        foreach (var text in _page)
        {
            int y = _pageArea.Y + text.Bounds.Y - PageScroll;
            if (y + text.Bounds.Height < _pageArea.Y || y > _pageArea.Bottom)
            {
                continue;
            }

            var position = new Vector2(_pageArea.X + text.Bounds.X, y);
            bool hovered = text.Link is not null && text.Bounds.Contains(local);
            DrawString(spriteBatch, text.Font, text.Text, position, hovered ? _linkHover : text.Color);
            if (hovered)
            {
                Fill(spriteBatch, new Rectangle((int)position.X, y + text.Bounds.Height - 3, text.Bounds.Width, 1), _linkHover);
            }
        }
    }

    // Lays out the open entry: title, subtitle, description, then its history with a date column.
    private void EnsurePageLayout(LegendEntry entry, int width)
    {
        if (_pageRef == entry.Ref && _pageWidth == width)
        {
            return;
        }

        if (_pageRef != entry.Ref)
        {
            PageScroll = 0;
        }

        _pageRef = entry.Ref;
        _pageWidth = width;
        _page = [];
        int y = 0;

        _page.Add(new PageText(entry.Title, _fonts.Title, entry.IsGone ? _gone : _text, new Rectangle(0, y, width, _fonts.Title.LineSpacing), null));
        y += _fonts.Title.LineSpacing;
        _page.Add(new PageText(entry.Subtitle, _fonts.Body, _muted, new Rectangle(0, y, width, _fonts.Body.LineSpacing), null));
        y += _fonts.Body.LineSpacing + (ParagraphGap * 2);

        foreach (var line in entry.Description)
        {
            y += AddLinked(line, 0, y, width, _text, entry.Ref) + ParagraphGap;
        }

        y += ParagraphGap * 2;
        _page.Add(new PageText($"History ({entry.Timeline.Count})", _fonts.Bold, _accent, new Rectangle(0, y, width, _fonts.Bold.LineSpacing), null));
        y += _fonts.Bold.LineSpacing + ParagraphGap;

        if (entry.Timeline.Count == 0)
        {
            _page.Add(new PageText("Nothing recorded.", _fonts.Body, _muted, new Rectangle(0, y, width, _fonts.Body.LineSpacing), null));
            y += _fonts.Body.LineSpacing;
        }

        // Wide enough for the longest date history can have.
        int dateColumn = (int)_fonts.Body.MeasureString(DateText(GameDate.FromMonths((1000 * GameDate.MonthsPerYear) - 1))).X + Padding;
        foreach (var item in entry.Timeline)
        {
            _page.Add(new PageText(DateText(item.Date), _fonts.Body, _muted, new Rectangle(0, y, dateColumn, _fonts.Body.LineSpacing), null));
            // A decision reads quieter than an event, with why it was made underneath.
            y += AddLinked(item.Text, dateColumn, y, width - dateColumn, item.IsDecision ? _decision : _text, entry.Ref);
            if (item.Detail is { } detail)
            {
                y += AddLinked(detail, dateColumn + 16, y, width - dateColumn - 16, _muted, entry.Ref);
            }

            y += TimelineGap;
        }

        _pageHeight = y + Padding;
    }

    // Adds a wrapped paragraph and returns its height. Links to the page
    // itself are shown as plain text, since following them goes nowhere.
    private int AddLinked(LinkedLine line, int x, int y, int width, Color color, LegendRef page)
    {
        var (runs, height) = LinkedTextLayout.Layout(line, _fonts.Body, width);
        foreach (var run in runs)
        {
            var link = run.Link == page ? null : run.Link;
            var bounds = new Rectangle(x + run.Bounds.X, y + run.Bounds.Y, run.Bounds.Width, run.Bounds.Height);
            _page.Add(new PageText(run.Text, _fonts.Body, LinkColor(link) ?? color, bounds, link));
        }

        return height;
    }

    // Links to entries that no longer exist, such as abandoned settlements, are dimmer.
    private Color? LinkColor(LegendRef? link) => link switch
    {
        null => null,
        { } target => _goneLinks.Contains(target) ? _goneLink : _link,
    };

    private static string DateText(GameDate date) => $"Year {date.Year}, month {date.Month}";

    // A small triangle: pointing right when the group is collapsed, down when open.
    private void DrawDisclosure(SpriteBatch spriteBatch, Point centreLeft, bool collapsed)
    {
        const int Size = 9;
        for (int step = 0; step < (Size + 1) / 2; step++)
        {
            int length = Size - (step * 2);
            var line = collapsed
                ? new Rectangle(centreLeft.X + step, centreLeft.Y - (length / 2), 1, length)
                : new Rectangle(centreLeft.X, centreLeft.Y - 2 + step, length, 1);
            if (!collapsed)
            {
                line.X += step;
            }

            Fill(spriteBatch, line, _accent);
        }
    }

    private static string Heading(LegendCategory category) => category switch
    {
        LegendCategory.People => "PEOPLES",
        LegendCategory.Creature => "CREATURES",
        LegendCategory.Settlement => "SETTLEMENTS",
        LegendCategory.Lair => "LAIRS",
        LegendCategory.Figure => "FIGURES",
        LegendCategory.Tale => "TALES",
        _ => category.ToString().ToUpperInvariant(),
    };

    private static void DrawClipped(SpriteBatch spriteBatch, Rectangle area, Action draw)
    {
        var device = spriteBatch.GraphicsDevice;
        var previous = device.ScissorRectangle;
        device.ScissorRectangle = area;
        spriteBatch.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clipped);
        draw();
        spriteBatch.End();
        device.ScissorRectangle = previous;
    }

    private void Fill(SpriteBatch spriteBatch, Rectangle area, Color color) => spriteBatch.Draw(_pixel, area, color);

    // Whole-pixel positions keep the bitmap font sharp.
    private static void DrawString(SpriteBatch spriteBatch, SpriteFont font, string text, Vector2 position, Color color) =>
        spriteBatch.DrawString(font, text, new Vector2(MathF.Round(position.X), MathF.Round(position.Y)), color);

    private sealed record PageText(string Text, SpriteFont Font, Color Color, Rectangle Bounds, LegendRef? Link);

}
