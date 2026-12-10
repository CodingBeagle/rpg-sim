namespace RpgSim.World.Figures;

/// <summary>A tie from one figure to <paramref name="Other"/>, as seen from the first figure's side.</summary>
public readonly record struct Relationship(FigureId Other, RelationshipType Type);
