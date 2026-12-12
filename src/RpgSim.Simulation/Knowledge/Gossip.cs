using RpgSim.World.History;
using RpgSim.World.Knowledge;

namespace RpgSim.Simulation.Knowledge;

/// <summary>One holder telling another its most interesting news.</summary>
public static class Gossip
{
    /// <summary>
    /// Up to <paramref name="count"/> of <paramref name="teller"/>'s most
    /// interesting facts that <paramref name="listener"/> would learn from,
    /// retold by <paramref name="source"/>, leaving out facts about
    /// <paramref name="aboutListener"/> (a settlement needs no news of itself).
    /// Nothing is learned yet, so tellings can be gathered first and heard together.
    /// </summary>
    public static List<Fact> Tellings(
        KnowledgeStore teller, FactSource source, KnowledgeStore listener, FactSubject? aboutListener, int count, GameDate date)
    {
        ArgumentNullException.ThrowIfNull(teller);
        ArgumentNullException.ThrowIfNull(listener);

        var told = new List<Fact>(count);
        foreach (var fact in teller.MostInteresting())
        {
            if (told.Count == count)
            {
                break;
            }

            if (fact.Subject != aboutListener && listener.WouldLearnFrom(fact))
            {
                told.Add(fact.RetoldBy(source, date));
            }
        }

        return told;
    }

    /// <summary>Two holders tell each other up to <paramref name="count"/> facts at once.</summary>
    public static void Swap(
        KnowledgeStore first, FactSource firstSource, FactSubject? aboutFirst,
        KnowledgeStore second, FactSource secondSource, FactSubject? aboutSecond,
        int count, GameDate date)
    {
        var toSecond = Tellings(first, firstSource, second, aboutSecond, count, date);
        var toFirst = Tellings(second, secondSource, first, aboutFirst, count, date);
        toSecond.ForEach(fact => second.Learn(fact));
        toFirst.ForEach(fact => first.Learn(fact));
    }
}
