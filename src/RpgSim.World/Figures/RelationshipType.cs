namespace RpgSim.World.Figures;

/// <summary>How one figure is tied to another. Ties are stored on both figures, each from its own side.</summary>
public enum RelationshipType
{
    /// <summary>The other figure is this figure's parent.</summary>
    Parent,

    /// <summary>The other figure is this figure's child.</summary>
    Child,

    /// <summary>The two figures are partners for life.</summary>
    Partner,

    /// <summary>The two figures are close friends.</summary>
    Friend,
}
