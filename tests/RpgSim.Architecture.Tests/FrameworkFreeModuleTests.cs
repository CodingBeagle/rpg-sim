using System.Reflection;

namespace RpgSim.Architecture.Tests;

/// <summary>
/// Checks that the framework-free modules stay free of MonoGame and of the
/// layers above them. The build already blocks MonoGame references
/// (Directory.Build.targets); these tests also catch references between our
/// own modules that point the wrong way.
/// </summary>
public sealed class FrameworkFreeModuleTests
{
    private static readonly string[] _frameworkPrefixes = ["MonoGame", "Microsoft.Xna"];

    // "RpgSim" is the assembly name of the RpgSim.DesktopGL executable.
    private static readonly string[] _higherLayers = ["RpgSim.Rendering", "RpgSim"];

    public static TheoryData<string> FrameworkFreeModules => ["RpgSim.World", "RpgSim.Simulation", "RpgSim.Game"];

    [Theory]
    [MemberData(nameof(FrameworkFreeModules))]
    public void Module_does_not_reference_MonoGame(string moduleName)
    {
        var references = ReferencedAssemblyNames(moduleName);

        Assert.DoesNotContain(references, name =>
            _frameworkPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("RpgSim.World")]
    [InlineData("RpgSim.Simulation")]
    public void World_and_simulation_do_not_reference_the_game_layer(string moduleName)
    {
        Assert.DoesNotContain("RpgSim.Game", ReferencedAssemblyNames(moduleName));
    }

    [Theory]
    [MemberData(nameof(FrameworkFreeModules))]
    public void Module_does_not_reference_rendering_or_platform(string moduleName)
    {
        var references = ReferencedAssemblyNames(moduleName);

        Assert.DoesNotContain(references, _higherLayers.Contains);
    }

    private static List<string> ReferencedAssemblyNames(string moduleName) =>
        [.. Assembly.Load(moduleName).GetReferencedAssemblies().Select(reference => reference.Name ?? string.Empty)];
}
