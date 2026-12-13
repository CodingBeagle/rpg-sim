namespace RpgSim.World.History;

/// <summary>
/// An age of the world, such as the Age of Legends before any people lived.
/// An age lasts until the next one begins.
/// </summary>
/// <param name="Name">The age's name, such as "the Age of Legends".</param>
/// <param name="Began">The month the age began.</param>
/// <param name="BeganBy">The event that marks its beginning.</param>
public sealed record WorldAge(string Name, GameDate Began, EventId BeganBy);
