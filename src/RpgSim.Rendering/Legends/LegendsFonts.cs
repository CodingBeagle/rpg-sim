using Microsoft.Xna.Framework.Graphics;

namespace RpgSim.Rendering.Legends;

/// <summary>The fonts the legends viewer writes with. The host loads them from content.</summary>
/// <param name="Body">Running text and lists.</param>
/// <param name="Bold">Headings within a page and list group headers.</param>
/// <param name="Title">The open entry's title.</param>
public sealed record LegendsFonts(SpriteFont Body, SpriteFont Bold, SpriteFont Title);
