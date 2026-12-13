using RpgSim.World.History;

namespace RpgSim.World.Knowledge;

/// <summary>
/// How a tale is told, by the age of the event it tells of: a recent tale
/// is still news, a legend is told by people who never knew anyone who saw
/// it, and a myth is from so long ago that it has become part of the world.
/// </summary>
public enum TaleStage
{
    /// <summary>Under <see cref="TaleStages.LegendAfterYears"/> years old.</summary>
    Recent,

    /// <summary>From <see cref="TaleStages.LegendAfterYears"/> to <see cref="TaleStages.MythAfterYears"/> years old.</summary>
    Legend,

    /// <summary>Over <see cref="TaleStages.MythAfterYears"/> years old.</summary>
    Myth,
}

/// <summary>When a tale becomes a legend, and then a myth.</summary>
public static class TaleStages
{
    /// <summary>A tale of an event at least this many years old is a legend.</summary>
    public const int LegendAfterYears = 50;

    /// <summary>A tale of an event at least this many years old is a myth.</summary>
    public const int MythAfterYears = 200;

    /// <summary>The stage of a tale of an event that <paramref name="happened"/>, told on <paramref name="now"/>.</summary>
    public static TaleStage Of(GameDate happened, GameDate now)
    {
        int years = (now.MonthsSinceStart - happened.MonthsSinceStart) / GameDate.MonthsPerYear;
        return years >= MythAfterYears ? TaleStage.Myth
            : years >= LegendAfterYears ? TaleStage.Legend
            : TaleStage.Recent;
    }

    /// <summary>"a recent tale", "a legend" or "a myth".</summary>
    public static string Name(TaleStage stage) => stage switch
    {
        TaleStage.Legend => "a legend",
        TaleStage.Myth => "a myth",
        _ => "a recent tale",
    };
}
