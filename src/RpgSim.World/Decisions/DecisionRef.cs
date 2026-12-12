using RpgSim.World.Figures;

namespace RpgSim.World.Decisions;

/// <summary>
/// Points at one entry of a figure's decision log, so an event can cite the
/// decision that led to it (a fight cites the choice to hunt).
/// </summary>
public readonly record struct DecisionRef(FigureId Figure, int Index)
{
    public override string ToString() => $"{Figure} decision {Index}";
}
