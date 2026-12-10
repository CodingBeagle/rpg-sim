namespace RpgSim.World.Sites;

/// <summary>Identifies a site (a settlement, and later lairs and ruins). Ids count up from 0 in founding order.</summary>
public readonly record struct SiteId(int Value)
{
    public override string ToString() => $"site {Value}";
}
