namespace RpgSim.World.Figures;

/// <summary>Identifies a named figure. Ids count up from 0 in the order figures appear.</summary>
public readonly record struct FigureId(int Value)
{
    public override string ToString() => $"figure {Value}";
}
