namespace RpgSim.World.Knowledge;

/// <summary>
/// The facts one settlement or figure holds. Facts about the holder's own
/// ties (a settlement's trade partners, a figure's home) can be pinned:
/// they are never forgotten and do not count toward <see cref="Capacity"/>.
/// When the other facts reach the capacity, the least interesting one is
/// forgotten, and on a tie the oldest news, so only big stories last. Old
/// news that was forgotten cannot push out newer news of the same interest
/// when it is told again.
/// </summary>
public sealed class KnowledgeStore
{
    private readonly Dictionary<FactSubject, Fact> _facts = [];
    private readonly HashSet<FactSubject> _pinned = [];

    // How many held facts are not pinned, and so count toward the capacity.
    private int _unpinnedHeld;

    // The facts most interesting first; rebuilt only after a change.
    private List<Fact>? _byInterest;

    // The place facts, by site id; rebuilt only after a change.
    private List<PlaceFact>? _places;

    public KnowledgeStore(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Capacity = capacity;
    }

    /// <summary>The most facts this holder remembers, besides pinned ones.</summary>
    public int Capacity { get; }

    /// <summary>Every fact held, most interesting first (see <see cref="MostInteresting"/>).</summary>
    public IReadOnlyList<Fact> Facts => MostInteresting();

    /// <summary>Whether a fact about <paramref name="subject"/> is held.</summary>
    public bool Knows(FactSubject subject) => _facts.ContainsKey(subject);

    /// <summary>The fact held about <paramref name="subject"/>, or null.</summary>
    public Fact? About(FactSubject subject) => _facts.GetValueOrDefault(subject);

    /// <summary>The place facts held, in site id order.</summary>
    public IReadOnlyList<PlaceFact> Places
    {
        get
        {
            if (_places is null)
            {
                _places = [.. _facts.Values.OfType<PlaceFact>()];
                _places.Sort((a, b) => a.Site.Value.CompareTo(b.Site.Value));
            }

            return _places;
        }
    }

    /// <summary>Whether <paramref name="subject"/> is pinned.</summary>
    public bool IsPinned(FactSubject subject) => _pinned.Contains(subject);

    /// <summary>
    /// The facts in the order a holder passes them on: most interesting
    /// first, then the newest news, then by subject so the order is always
    /// the same.
    /// </summary>
    public IReadOnlyList<Fact> MostInteresting()
    {
        if (_byInterest is null)
        {
            _byInterest = [.. _facts.Values];
            _byInterest.Sort((a, b) => IsDuller(a, b) ? 1 : IsDuller(b, a) ? -1 : 0);
        }

        return _byInterest;
    }

    /// <summary>
    /// Whether <paramref name="fact"/> would tell this holder something new:
    /// its subject is unknown, or it is fresher news of a place.
    /// </summary>
    public bool WouldLearnFrom(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        return About(fact.Subject) switch
        {
            null => true,
            PlaceFact known when fact is PlaceFact told => known.AsOf.IsBefore(told.AsOf),
            _ => false,
        };
    }

    /// <summary>
    /// Learns <paramref name="fact"/> if it is new (see <see cref="WouldLearnFrom"/>),
    /// replacing staler news of the same place. When full, forgets the least
    /// interesting unpinned fact to make room, or does not keep the new one
    /// if it is the least interesting. Returns whether it was kept.
    /// </summary>
    public bool Learn(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (!WouldLearnFrom(fact))
        {
            return false;
        }

        bool isNew = !_facts.ContainsKey(fact.Subject);
        bool counts = !_pinned.Contains(fact.Subject);
        if (isNew && counts && _unpinnedHeld >= Capacity)
        {
            var dullest = Dullest();
            if (IsDuller(fact, dullest))
            {
                return false;
            }

            _facts.Remove(dullest.Subject);
            _unpinnedHeld--;
        }

        if (isNew && counts)
        {
            _unpinnedHeld++;
        }

        _facts[fact.Subject] = fact;
        _byInterest = null;
        _places = null;
        return true;
    }

    /// <summary>Learns <paramref name="fact"/> and pins its subject so it is never forgotten.</summary>
    public void LearnPinned(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (_pinned.Add(fact.Subject) && _facts.ContainsKey(fact.Subject))
        {
            _unpinnedHeld--;
        }

        Learn(fact);
    }

    /// <summary>
    /// Stops keeping <paramref name="subject"/> safe from forgetting, as when
    /// a figure moves away from its old home. If that leaves more facts than
    /// the capacity, the least interesting is forgotten.
    /// </summary>
    public void Unpin(FactSubject subject)
    {
        if (!_pinned.Remove(subject) || !_facts.ContainsKey(subject))
        {
            return;
        }

        _unpinnedHeld++;
        if (_unpinnedHeld > Capacity)
        {
            _facts.Remove(Dullest().Subject);
            _unpinnedHeld--;
            _byInterest = null;
            _places = null;
        }
    }

    /// <summary>Forgets everything, as when the holder dies or its settlement is abandoned.</summary>
    public void Clear()
    {
        _facts.Clear();
        _pinned.Clear();
        _unpinnedHeld = 0;
        _byInterest = null;
        _places = null;
    }

    private Fact Dullest()
    {
        Fact? dullest = null;
        foreach (var fact in _facts.Values)
        {
            if (!_pinned.Contains(fact.Subject) && (dullest is null || IsDuller(fact, dullest)))
            {
                dullest = fact;
            }
        }

        return dullest!;
    }

    // Less interesting, or as interesting and older news; on a full tie, the higher subject.
    private static bool IsDuller(Fact fact, Fact than) =>
        fact.Salience != than.Salience ? fact.Salience < than.Salience
        : fact.Dated != than.Dated ? fact.Dated.IsBefore(than.Dated)
        : (fact.Subject.Kind, fact.Subject.Id).CompareTo((than.Subject.Kind, than.Subject.Id)) > 0;
}
