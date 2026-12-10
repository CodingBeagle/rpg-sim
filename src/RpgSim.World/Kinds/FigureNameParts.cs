using RpgSim.World.Figures;

namespace RpgSim.World.Kinds;

/// <summary>
/// Building blocks for figures' given names: one start joined to one end
/// that depends on the figure's sex, such as "Ed" + "ric" or "Ed" + "da".
/// </summary>
public sealed record FigureNameParts(IReadOnlyList<string> Starts, IReadOnlyList<string> MaleEnds, IReadOnlyList<string> FemaleEnds)
{
    /// <summary>The parts for a figure of <paramref name="sex"/>.</summary>
    public NameParts For(Sex sex) => new(Starts, sex == Sex.Male ? MaleEnds : FemaleEnds);
}
