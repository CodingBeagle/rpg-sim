namespace RpgSim.World.Sites;

/// <summary>Identifies a site (a settlement or a lair). Ids count up from 0 in the order sites were made.</summary>
public readonly record struct SiteId(int Value)
{
    public override string ToString() => $"site {Value}";
}
