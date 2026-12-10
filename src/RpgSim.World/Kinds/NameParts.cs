namespace RpgSim.World.Kinds;

/// <summary>
/// Building blocks for generated names: a name is one start joined to one
/// end, such as "Ash" + "ford". Each people has its own parts, so human and
/// orc places sound different.
/// </summary>
public sealed record NameParts(IReadOnlyList<string> Starts, IReadOnlyList<string> Ends);
