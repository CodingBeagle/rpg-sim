using System.Globalization;
using RpgSim.World.Local;

namespace RpgSim.Game;

/// <summary>The status line shown while playing: the date and time, the part of the day, and where the character is.</summary>
public static class PlayStatusText
{
    /// <summary>For example "Year 501, month 1, day 3, 08:15 · Morning · Region (40, 43), Grassland".</summary>
    public static string For(Adventure adventure)
    {
        ArgumentNullException.ThrowIfNull(adventure);

        var clock = adventure.Clock;
        var region = adventure.Position.Region;
        var biome = adventure.Field.At(adventure.Position).Biome;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Year {clock.Year}, month {clock.Month}, day {clock.Day}, {clock.Hour:00}:{clock.Minute:00} · {Daylight.PhaseAt(clock)} · Region {region}, {MapHoverText.BiomeName(biome)}");
    }
}
