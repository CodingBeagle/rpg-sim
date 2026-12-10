namespace RpgSim.Simulation.Kinds;

/// <summary>
/// A kind definition file is malformed or breaks a rule. The message names
/// the file and the problem, so it can be fixed without reading code.
/// </summary>
public sealed class KindDefinitionException : Exception
{
    public KindDefinitionException()
    {
    }

    public KindDefinitionException(string message)
        : base(message)
    {
    }

    public KindDefinitionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
