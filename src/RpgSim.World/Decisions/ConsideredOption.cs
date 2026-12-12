using RpgSim.World.Sites;

namespace RpgSim.World.Decisions;

/// <summary>
/// An option a figure weighed but did not take, kept with a decision so the
/// legends can say what it was chosen over.
/// </summary>
/// <param name="Action">The action's id, such as <c>"rest"</c>.</param>
/// <param name="Target">The site the option was about, if any.</param>
/// <param name="Score">How well it scored.</param>
public sealed record ConsideredOption(string Action, SiteId? Target, double Score);
