# History generation by example

How the history simulation works today, told through things that happen to
settlements and figures. Each example says what happens, then shows how it
comes out of the code, with the real class and method names. The design and
its reasons are in [History simulation](history-simulation.md); this page
only describes what the code does now. Parts that are planned but not built
are listed at the end, under [Not built yet](#not-built-yet).

Where an example quotes a name, a date or a score, it comes from seed 1, as
recorded in the ten-year snapshot
(`tests/RpgSim.Simulation.Tests/History/Snapshots/seed-1-ten-years.txt`).
Where nothing in those ten years shows a rule at work, the example says
"say figure A" and is made up, but the rules it follows are the real ones.

## The shape of a run

`HistorySimulation.Run` generates the world, begins the first age, lets the
first dragon appear, then calls `AdvanceMonth` once per month. The agreed run
(`HistorySettings.Prototype`) is 500 years: a 300-year Age of Legends with
only dragons, then the peoples appear and found their first settlements, and
200 years of the Age of Peoples follow. Short runs and tests use the default
settings, which start the peoples in year 1 with no Age of Legends. Each
month first checks whether the peoples appear or a new dragon may appear,
then runs four phases in a fixed order, then moves the calendar on.

```mermaid
flowchart TD
    Run["HistorySimulation.Run(seed, settings, kinds)"] --> Begin["HistorySimulation.Begin"]
    Begin --> Gen["RegionMapGenerator.Generate: ElevationStage, ClimateStage, BiomeClassifier"]
    Gen --> Age["BeginAge: the Age of Legends (or straight to the Age of Peoples)"]
    Age --> Monsters["MonsterSpawning.AppearAtStart: 1 dragon with its lair"]
    Monsters --> Loop{"More months?"}
    Loop -- yes --> Peoples{"Age of Legends over this month?"}
    Peoples -- yes --> First["PeoplesAppear: the Age of Peoples begins; FoundFirstSettlements, 4 per people"]
    Peoples -- no --> Spawn
    First --> Spawn["MonsterSpawning.Run: every 50 years, a 20% chance of another dragon"]
    Spawn --> S["1. SettlementPhase.Run: food, population, wealth, abandoning, settlers"]
    S --> F["2. FigurePhase.Run: old age, healing, leaving abandoned homes, leaders, notables, yearly friends, couples and children"]
    F --> D["3. DecisionPhase.Run: every adult figure decides and acts for the month (raids are fought here)"]
    D --> K["4. KnowledgePhase.Run: witnesses learn the month's events, dragons watch from their lairs, then news is shared"]
    K --> Next["World.Date = World.Date.Next()"]
    Next --> Loop
    Loop -- no --> Done["WorldState: map, ages, sites, figures, event log, decision logs, knowledge"]
```

Some rules hold everywhere:

- **Order is fixed.** Phases run in the order above; inside a phase,
  settlements and figures are taken in id order.
- **Dice are per thing and month.** Each phase gets its own random stream
  (`SeededRandom.Fork("settlements")` and so on), and each settlement or
  figure forks its own dice from that, by its id and the month
  (`StableHash.Combine`). Adding a settlement does not change another's luck.
- **Changes are written as events.** Anything others should be able to read
  about later goes into the `EventLog` as a typed `HistoryEvent` with its
  causes. A figure's own choices go into its `DecisionLog` instead.

What the simulation reads and writes, all in `RpgSim.World`:

```mermaid
classDiagram
    class WorldState {
        RegionMap Map
        GameDate Date
        EventLog Events
        Ages
        Sites: Settlements and Lairs
        Figures
    }
    class Lair {
        Owner, Position
        Hoard, LeftBy
    }
    class Settlement {
        People, Position
        Population, Food, Wealth
        TradePartners
        Residents, LeaderId
        Knowledge: KnowledgeStore, 40 facts
        Tales: KnowledgeStore, 10 tales
    }
    class Figure {
        Kind, Sex, Personality
        Born, LifespanMonths
        Home, Position, Wealth
        Relationships, Grudges
        Health
        Journey
        Knowledge: KnowledgeStore, 15 facts
        Decisions: DecisionLog
    }
    class EventLog {
        HistoryEvent records, append only
    }
    class KnowledgeStore {
        EventFact and PlaceFact
        pinned facts
    }
    class DecisionLog {
        DecisionLogEntry spans
    }
    WorldState --> Settlement
    WorldState --> Lair
    WorldState --> Figure
    WorldState --> EventLog
    Settlement --> KnowledgeStore
    Figure --> KnowledgeStore
    Figure --> DecisionLog
    Figure --> Journey
```

## Example 1: a world begins

**What happens.** In seed 1, year 1, month 1 (the ten-year snapshot runs
with the peoples from the start), the dragon Morvex appears first (Example
7). Then the Age of Peoples begins and 157 humans found Wolfby at (18, 44).
The same month Wenric of Wolfby, a 26-year-old man, rises to prominence and
becomes Wolfby's first leader. Three more human towns and four orc towns are
founded the same way.

**How it comes out of the code.** `PeoplesAppear` begins the Age of Peoples,
then for each people (kinds whose category is `people`, in id order) picks
the most fertile free regions of its habitats (a lair's region is taken),
at least 10 steps from any other settlement, and
founds a settlement of 80 to 160 people on each. Founding opens the
leadership but does not fill it: the figure phase does that in the first
month, and finds nobody to inherit, so someone rises from the people.

```mermaid
sequenceDiagram
    participant HS as HistorySimulation
    participant SP as SettlementPlacement
    participant SF as SettlementFounding
    participant W as WorldState
    participant FP as FigurePhase
    participant FC as FigureCreation
    participant KP as KnowledgePhase

    HS->>SP: InitialSites(world, human, 4, dice)
    SP-->>HS: fertile habitat regions, 10+ steps apart
    HS->>SF: Found(world, human, (18,44), 157 settlers, origin none)
    SF->>W: AddSettlement(Wolfby), food for 6 months
    SF->>W: Events.Add(SettlementFounded)
    SF->>W: settlement.OpenLeadership(founding event)
    SF->>W: OpenTrade: same-people neighbours within 6 steps, else the nearest reachable one
    Note over HS: month 1 starts, SettlementPhase runs first
    HS->>FP: Run(world, dice)
    FP->>FP: FillLeadership(Wolfby): no former leader
    FP->>FC: Emerge(world, Wolfby, causes, dice)
    FC->>W: new Figure: sex, name, lifespan, RollPersonality
    FC->>W: Beliefs.PinHome, Wolfby.AddResident
    FC->>W: Events.Add(FigureEmerged)
    FP->>W: Wolfby.SetLeader(Wenric), Events.Add(BecameLeader)
    HS->>KP: Run(world, first new event)
    KP->>W: Wolfby learns its own events first-hand
```

Two consequences worth knowing:

- **No settlement is left without a trade partner.** The first settlements
  start at least `SettlementPlacement.InitialSpacing` (10) steps apart, out of
  `SettlementFounding.TradeRange` (6), so each links instead with the nearest
  settlement of its people that it can reach by land: in seed 1, *"Wolfby and
  Hollowham began to trade."* in the same month. A settlement whose last
  standing partner is abandoned is relinked the same way
  (`RelinkLonelyPartners`).
- **Leaders never travel** (`Trips.MayTravel`), so the first leaders' decision
  logs are one long "Stayed home" span with no alternatives:
  *"Stayed home in Wolfby (until year 10, month 12). Chosen (0.59): protect
  home (loyalty 42), survive (always)."*

## Example 2: a settlement grows and sends out settlers

This example is made up (no town sends out settlers in the snapshot's ten
years); the rules are the real ones.

**What happens.** Say Skar-Zar, an orc town, grows for nine years. Then 41
of its people leave and found Mor-Gul a few regions away. Skar-Zar and
Mor-Gul begin to trade, and Grukh of Mor-Gul rises to lead the new town.

**How it comes out of the code.** Every month, `SettlementPhase.Run` takes
each settlement that is not abandoned through the same steps, with dice
forked from its id and the month.

```mermaid
flowchart TD
    Start["SettlementPhase.Run: each settlement, id order"] --> Feed["Feed: harvest = population x RegionFood.HarvestPerPerson(biome, population); eat 1 per person"]
    Feed --> Short{"Food below zero?"}
    Short -- yes --> Starve["30% of the unfed die; if 2% or more of the people die, log FamineStruck once"]
    Short -- no --> Store["Store food, at most 12 months' worth"]
    Starve --> Pop
    Store --> Pop["ChangePopulation: 0.15% die each month; births of 0.4% only if the harvest covers everyone and 2 months of food are stored"]
    Pop --> Earn["EarnWealth: crafts 0.01 per person, plus 0.005 per person of the smaller side for each trade partner, minus 1% upkeep"]
    Earn --> Empty{"Fewer than 10 people?"}
    Empty -- yes --> Abandon["Log SettlementAbandoned; settlement.Abandon"]
    Empty -- no --> Crowded{"90% of the stable population, 2 months of food, and a 1% roll?"}
    Crowded -- no --> End["next settlement"]
    Crowded -- yes --> Dest["SettlementPlacement.SettlerDestination: best free habitat region within 8 steps, 3+ from standing settlements, not on an abandoned one's site"]
    Dest --> Found["25% of the people leave with 6 months of food each; SettlementFounding.Found"]
    Found --> Trade["OpenTrade: up to 3 nearest same-people settlements within 6 steps that have fewer than 5 partners, else the nearest reachable one; log TradeBegan"]
```

A settlement levels off where its harvest just feeds it
(`RegionFood.StablePopulation`): each extra worker adds a little less food,
so growth slows and stops instead of tipping into famine. Wealth levels off
too, at about 100 months of income, because upkeep is a share of wealth.

The new settlement is added to the list but is not run until next month (the
phase loops over a copy). The figure phase runs after the settlement phase in
the same month, so Mor-Gul gets its first leader, Grukh, straight away,
exactly as Wolfby did. Its founding and the trade link are then news (see
Example 5).

## Example 3: a figure is born, grows up, pairs up and dies

**What happens.** Thoksha leads Mor-Nak. In year 7 she and Nargul of
Mor-Nak become close friends; in year 8 they become partners, and the same
month their daughter Rokza of Mor-Nak is born. Rokza takes after her
parents. At 12, an orc's adult age, she starts making her own decisions.
Say that decades later Thoksha dies of old age: her eldest adult child,
Rokza, inherits the leadership.

**How it comes out of the code.** `FigurePhase.Run` handles life and death.
Death and succession are checked every month; friendships, couples and
children are rolled once a year, in month 1.

```mermaid
flowchart TD
    Run["FigurePhase.Run"] --> Die["DieOfOldAge: age reached LifespanMonths? log FigureDied, settlement.RemoveResident (a dead leader leaves the seat open)"]
    Die --> Leave["LeaveAbandonedHomes: residents of an abandoned settlement move to its first standing trade partner, or become homeless; log FigureMoved"]
    Leave --> Each["Each standing settlement, id order"]
    Each --> Lead["FillLeadership if the seat is open"]
    Lead --> Succ{"Successor"}
    Succ --> C1["1. former leader's eldest adult child living here"]
    Succ --> C2["2. else their partner living here"]
    Succ --> C3["3. else the adult with the highest ambition + loyalty"]
    Succ --> C4["4. else FigureCreation.Emerge: someone rises from the people"]
    C1 --> BL["log BecameLeader, citing what opened the seat"]
    C2 --> BL
    C3 --> BL
    C4 --> BL
    BL --> Notable["MaybeRaiseNotable: fewer than 2 adults besides the leader? 2% a month, Emerge"]
    Notable --> NY{"Month 1?"}
    NY -- yes --> Friends["MakeFriends: each pair of adults, not family, at most 3 friends; 8% a year x average sociability"]
    Friends --> Couples["FormCouples: unpartnered man and woman, not family; 3% + 12% x average sociability a year"]
    Couples --> Kids["HaveChildren: each mother with a partner at home, both under 80% of the kind's shortest lifespan, under 4 children together, settlement under 8 figures; 25% a year"]
    Kids --> Birth["FigureCreation.Birth: InheritPersonality = parents' average +/- 15, kept in the kind's range; link Parent and Child; log FigureBorn"]
    NY -- no --> End["next settlement"]
    Birth --> End
```

Every new figure, born or emerged, goes through `FigureCreation.Create`: a
50/50 sex roll, a given name unique among figures born in that settlement
(`NameGenerator`), a lifespan rolled in the kind's range, a pinned place fact
about its home (`Beliefs.PinHome`), and a place in the settlement's
`Residents`. A figure who emerges is rolled as an adult, from the kind's
adult age to 60% of its shortest lifespan, with traits rolled evenly in the
kind's ranges (`RollPersonality`).

Children do nothing until they are adults (`Figure.IsAdult`, from the kind's
`adultAgeYears`). From then on the decision phase picks them up every month
(Example 4). When a figure dies, `KnowledgePhase.Witness` clears what it
knew: a figure's knowledge dies with it.

## Example 4: a figure goes exploring and comes home

**What happens.** Thokok of Skar-Zar, an orc with ambition 85, courage 52,
greed 43 and loyalty 34, rises to prominence in year 3. His decision log
reads (shortened):

| When | Decision | Score | Next best |
| --- | --- | --- | --- |
| Year 3, month 6 | Set out to explore toward (12, 21); went through (13, 23), (12, 22) | 0.51 | staying home 0.50, trading in Vog-Ghaz 0.17 |
| Year 3, month 7 | Kept exploring; went through (12, 21); arrived | 0.67 | heading home 0.50 |
| Year 3, month 8 | Turned for home to Skar-Zar | 0.52 | |
| Year 3, month 9 | Travelled on toward home; arrived | 0.65 | |
| Year 3, month 10 to year 4, month 9 | Stayed home in Skar-Zar | 0.54 | exploring 0.05, moving to Mor-Nak 0.04 |

The world's event log gets one line for the whole trip: *"Thokok of Skar-Zar
came home to Skar-Zar. (decided in figure 16 decision 2, figure 16 decision
3)"*.

**How it comes out of the code.** Every month, `DecisionPhase.Decide` runs
for every living adult figure, in id order:

```mermaid
sequenceDiagram
    participant DP as DecisionPhase
    participant GW as GoalWeights
    participant A as FigureAction subclasses
    participant TA as TravelAction
    participant Log as DecisionLog
    participant B as Beliefs

    DP->>DP: DropTripIfPointless (heard the destination was abandoned, or home changed)
    DP->>GW: For(figure): weight per goal from personality
    loop each action id the kind lists in its JSON
        DP->>A: Options(context)
        A-->>DP: ActionOptions with GoalContributions and ScoreFactors
    end
    DP->>DP: +0.15 commitment if an option carries on the current Journey
    DP->>DP: + random nudge up to 0.05, pick the highest
    DP->>A: ToDecision(context, chosen, score, 2 best alternatives, reasons)
    Note over TA: a TravelAction picks the goal (ChooseGoal), the route (TravelMap.Route), this month's path and the Sightings
    DP->>Log: Record(decision): extend the last span if same choice for same reasons
    Log-->>DP: DecisionRef
    DP->>A: Perform(context, decision, ref)
    Note over TA: SetOut: new Journey, Advance along the route, move the figure
    TA->>B: Sees(each settlement within 1 region of the path)
    Note over TA: on arrival: EndJourney, Arrive, Gossip.Swap with the settlement there
```

The scores in the table can be worked out by hand. A goal's weight comes
from `GoalWeights`: survive is always 0.3, gain wealth is greed ÷ 100, gain
glory is (ambition + courage) ÷ 200, protect home is loyalty ÷ 100, and take
revenge is 0 until grudges exist. An option's score is the sum of weight ×
how much it serves each goal, times every holding-back factor, plus the
commitment bonus.

| Option | Sum | Factors | Score before the nudge |
| --- | --- | --- | --- |
| Stay home (`StayHomeAction`) | protect home 0.34 × 1 + survive 0.3 × 0.5 = 0.49 | none | 0.49 |
| Explore (`ExploreAction`) | glory 0.685 × 0.6 + wealth 0.43 × 0.2 = 0.50 | none (no partner or children yet) | 0.50 |
| Keep exploring | 0.50 | none | 0.50 + 0.15 = 0.65 |
| Go home (`GoHomeAction`) | same as staying home | none | 0.49 |
| Explore, a month after coming home | 0.50 | back home only 1 month: × 1/12 | 0.04 |

The nudge (0 to 0.05) decides close calls, which is why Thokok's very first
choice went to exploring, 0.51 against 0.50. Once he arrived at his goal,
`ExploreAction.Arrive` did nothing and the journey ended. With no trip to
carry on and away from home, going home was his only option: visiting and
moving are open only from home or while still outbound, which is why those
months show no alternatives. Arriving home sets
`Figure.CameHome`, which holds him back for his kind's `restMonths` (12 for
orcs and humans, 240 for dragons), and
`GoHomeAction.Arrive` logs `FigureReturned`, citing the decision that began
the way home and the one that finished it.

The rest of the explore rules: it is only open from home (or to carry on),
not to leaders or the old (`Trips.MayTravel`), and its goal is a random land
region one and a half to three months away (`ExploreAction.ChooseGoal`,
using `TravelMap.LandWithin`). Orcs and humans walk 2 regions a month and
keep to land; dragons fly 8 and go straight. A partner at home and
young children at home each halve the score of setting out
(`Trips.SettingOutFactors`).

Months of staying home merge into one log entry because
`FigureDecision.IsSameChoiceAs` matches on the decision type, target,
reasons and causes, not on the score. Months on the road never merge
(`TravelDecision.IsSameChoiceAs` is always false), since the figure is
somewhere new each month.

## Example 5: news of a new town travels

**What happens.** When Mor-Gul is founded (Example 2), Skar-Zar and Mor-Gul
both know of it at once, and each knows where the other is. In the same
month Skar-Zar tells Mor-Gul its two most interesting pieces of news that
Mor-Gul does not have yet. From then on the founding is news that can travel
one trade link further each month. Grukh, who rose to lead Mor-Gul, knows of
his own rise first-hand. (Like Example 2, this one is made up.)

**How it comes out of the code.** The knowledge phase runs last, after every
event of the month is in the log.

```mermaid
flowchart TD
    Run["KnowledgePhase.Run(world, first event of this month)"] --> W["Witness: each new event, in log order"]
    W --> Sal["Salience.Of(event): abandoned 90, famine 60, new leader 50, founding 40, trade 20 ... birth 5, friendship 3; returning home 0"]
    Sal --> Who{"Which settlements witness it?"}
    Who -- "SettlementAbandoned" --> P["the abandoned settlement's trade partners"]
    Who -- "any other event" --> Sites["the settlements in event.Sites"]
    P --> Learn["each standing witness: Learn(EventFact, first-hand, 0 hops) if salience above 0; a PlaceFact about every other site in the event, pinned if it is a trade partner"]
    Sites --> Learn
    Learn --> Figs["each living figure in event.Figures learns it first-hand too, and the places in it"]
    Figs --> Clear["abandoned settlement or dead figure: Knowledge.Clear()"]
    Clear --> Share["Share: gather every telling first"]
    Share --> T1["each standing settlement to each standing trade partner: Gossip.Tellings, 2 facts it would learn from"]
    Share --> T2["each adult figure at home and its settlement: 1 fact each way"]
    T1 --> Hear["then every listener Learns what it was told: Fact.RetoldBy, one more hop"]
    T2 --> Hear
    Hear --> Tales["Tales.Run: news of salience 85+ becomes a tale in Settlement.Tales, grown once per retelling; in month 1, each settlement tells each trade partner 1 tale, grown once more"]
```

What a holder remembers is a `KnowledgeStore`: settlements hold 40 facts and
figures 15, not counting pinned ones (a settlement's trade partners, a
figure's home, and a traveller's destination until the trip ends). When a
store is full, it forgets the least interesting fact, and among equals the
oldest news (`IsDuller`). A place fact (salience 55) only replaces an older
one about the same place if it is fresher (`WouldLearnFrom`). Because all
tellings are gathered before any is heard, news moves one trade link a
month. Nothing in this phase is random.

Great news also becomes a tale (`Tales.Remember`): a settlement that holds
news of salience 85 or more (a monster slain, a town burned or abandoned)
starts telling it in its own store of 10 tales, which newer news can never
push out. Once a year tales also cross trade links on their own
(`Tales.Share`), and when a town is abandoned its tales go to its first
standing trade partner (`Tales.CarryAway`). `TaleStages` names a tale a
legend at 50 years and a myth at 200. Tales drift where news does not: each
retelling multiplies a tale's numbers by a random 0.9 to 1.4
(`TaleFact.Scale`), and `TaleText.Version` blurs its places and names by
its hops: the exact site up to 2, "near" a settlement the teller knows up
to 6, then a biome and a direction from the teller; the monster's name
goes after 5, the hero's after 9.

Travellers spread news too, outside this phase: on arrival
(`TravelAction.SwapNews`) a figure and the settlement it reaches swap 2
facts each way, and everything a traveller passes within one region of its
way, it sees for itself (`Beliefs.Sees`), including that a place lies
abandoned.

## Example 6: figure A hears of a richer town, visits and moves there

This example is made up; the rules are the real ones.

**What happens.** Say figure A is an unpartnered, greedy human in a small
village. A trader arrives from a big, rich town, B, and tells the village
about it. At home, A knows what the village knows, so A now knows of B. A
decides to visit B to trade, earns 1% of B's wealth (and the village earns
as much), swaps news in B, and heads home. Some months later, with low
loyalty, A sets out again, this time to live in B, and moves there.

**How it comes out of the code.** Figures decide on beliefs, not the truth.
`Beliefs.KnownPlaces` combines the figure's own place facts with its home
settlement's while it is at home, keeps the freshest fact about each place,
and leaves out places it has heard were abandoned.

```mermaid
flowchart TD
    News["Trader arrives: TravelAction.SwapNews, the village learns a PlaceFact about B"] --> Known["From then on: Beliefs.KnownPlaces(A) includes B, via the village's store"]
    Known --> Kin["Trips.ReachableKin: own people, not home, reachable by TravelMap.CanReach"]
    Kin --> V["VisitAction.Options: wealth x 1.0, x Trips.Distance = 1 / (1 + months / 6), x setting-out factors"]
    Kin --> M["MoveHomeAction.Options (no partner): richer per head serves wealth, bigger serves glory, by how much better than home, x (1 - loyalty / 100), x distance"]
    V --> Pick["DecisionPhase picks visiting B"]
    Pick --> Pin["Perform: TakeKnowledgeOf(B) pins it in A's own store for the trip"]
    Pin --> Road["Each month: TravelledToTrade decision, move 2 regions, see settlements near the way"]
    Road --> Arr["VisitAction.Arrive: A.Wealth and home Wealth += 1% of B's wealth; log FigureTraded citing the decisions; swap 2 facts with B"]
    Arr --> Home["Next months: GoHomeAction, FigureReturned"]
    Home --> M
    M --> Move["MoveHomeAction.Arrive: log FigureMoved; RemoveResident from the village; Home = B; Beliefs.PinHome(B, unpin the village)"]
```

What can go wrong for A, all from the same rules:

- **B is abandoned while A is on the road.** If A hears of it (the
  abandonment is in A's own store, or its settlement's while at home),
  `DecisionPhase.DropTripIfPointless` ends the trip and A rethinks. If A has
  not heard, A walks on, finds B empty (`Arrive` does nothing), sees the
  ruins first-hand, and heads home.
- **A's own village is abandoned.** `FigurePhase.LeaveAbandonedHomes` moves
  its figures to its first standing trade partner. If A is at home, A goes
  at once; if A is away, A only has a new home to return to, and a way home
  to the old one is dropped.
- **A has no home at all** (the village had no standing trade partner).
  `MoveHomeAction` is then A's only option, and any known settlement of its
  people serves it.

## Example 7: a dragon in the Age of Legends

**What happens.** In seed 1, year 1, month 1, Morvex, a female dragon aged
181, appears in the mountains at (35, 29) and makes her lair there,
Morvex's Mountain Lair, with no hoard: gold only comes from raids, and in the
Age of Legends there is nobody to raid. She flies out to explore at once,
comes home after six months, and rests in her lair for years before the next
flight. In the full 500-year run she moves her lair three times, and in year
401 a second dragon, Tharvex, appears. When the peoples appear in year 301,
nobody knows of the lairs: a town can be founded right next to one.

**How it comes out of the code.**

```mermaid
flowchart TD
    Appear["MonsterSpawning.Appear(world, dragon kind, dice)"] --> Sites["LairSites: habitat regions (mountain, glacier, desert) with no site, 12+ steps from lairs still lived in"]
    Sites --> Pick["pick one at random; roll sex, name, traits; age from grown (50) to 10% of the shortest lifespan"]
    Pick --> Fig["new Figure with no birthplace; MonsterAppeared"]
    Fig --> Lair["MakeLair: new Lair site (hoard 0), LairMade citing the appearance; figure.Home = lair"]
    Lair --> Month["every month: DecisionPhase, like any figure"]
    Month --> Rest["rest (StayHomeAction): serves survive"]
    Month --> Explore["explore: serves glory and wealth, held back by the 240-month rest ramp after each trip"]
    Month --> Move["move-lair (MoveLairAction): only after 20 years in a lair, on a 1-in-1,200 monthly restless roll"]
    Move --> Fly["fly up to 3 months to a free lair region; on arrival MakeLair: hoard moves, old lair is left (LairMade cites the decisions)"]
```

A dragon is an ordinary figure with an unusual kind. Its home is a `Lair`
instead of a `Settlement`: both are `Site`s and share one id sequence and
the rule of one site per region (`WorldState.AddLair`, `SiteAt`). The same
decision phase runs it, with the actions its JSON lists (`rest`, `explore`, `raid`,
`go-home`, `move-lair`), so its flights show up in its decision log like
anyone's trips. On its flights it sees settlements and learns of them, but it
never swaps news with anyone (`TravelAction.SwapNews` skips monsters). Events
at lairs are witnessed by nobody (`KnowledgePhase.Witness` only counts
settlements); a traveller only learns of a lair by passing within a region of
it (`Beliefs.SeesLair`), and nobody acts on that yet. Dragons live 2,000 to
5,000 years, so none dies of age in a run.

The ages are `WorldAge` records in `WorldState.Ages`, each begun by an
`AgeBegan` event. The legends overview lists them, and dragons and lairs
get their own pages (the Creatures and Lairs groups).

## Example 8: a dragon burns a town

**What happens.** In seed 1, a century after the peoples appear, Morvex
rests in her third lair at (35, 35). She had seen the human town of Wolfby,
at (18, 44), on an earlier flight: a dragon learns of towns only by seeing
them, from its lair (3 regions around) or on the way. In year 401, month 11,
she sets out to raid it: *"Set out to raid Wolfby ... Chosen (0.17) over
staying home (0.16) and exploring (0.15): gain wealth (greed 98), gain glory
(ambition 40, courage 86), back home only 58 months, 3 months away."* She
flies 8 regions a month, and each month on the way is its own decision. In
year 402, month 1 she arrives: *"Morvex burned Wolfby, killing 215 and
carrying off 591 gold."* Two named figures at home die, Rowyn and Celeth of
Wolfby, each in a `FigureKilled` event that cites the raid. Rowyn's friend
Celeth gains a grudge against Morvex before dying too, and the leader,
Celilda, gains one for her destroyed home. One survivor, Ela of Wolfby, rises
to prominence because of the burning and holds the same grudge. About 200 people survive, so
Wolfby stays and regrows. Morvex flies home with the gold in her hoard, and
the news spreads along the trade links: a burning has salience 85, so a
century later Wolfby still remembers it alongside the later raids. In the
500-year run Morvex and Tharvex make 18 raids; once, in year 478, Hollowham
drives Morvex off badly wounded.

**How it comes out of the code.**

```mermaid
flowchart TD
    Watch["KnowledgePhase.WatchFromLairs: a dragon at home sees towns within 3 regions; TravelAction sees towns along a flight"] --> Options
    Options["RaidAction.Options: every known, reachable town; not when badly wounded"] --> Score["serves gain wealth by believed gold (full at 1,500) + glory 0.5; × aggression, distance, rest ramp, fear"]
    Score --> Decide["DecisionPhase picks the best option; the trip is logged month by month (TravelledToRaid)"]
    Decide --> Arrive["RaidAction.Arrive -> Raids.Resolve(world, raider, town, roll, decisions, dice)"]
    Arrive --> Win["Combat.WinChance: 1,200 vs 10% of people × 10 × 1.25, r^1.5 / (1 + r^1.5)"]
    Win --> Outcome["Raids.Outcome: burned, looted, repelled (wounded or badly) or raider slain, by the roll's margin"]
    Outcome --> Apply["people killed, gold to the lair's hoard, SettlementRaided event citing the decisions"]
    Apply --> Promote["burned: FigureCreation.Emerge 1 survivor (2 if ruined), citing the raid"]
    Apply --> Named["KillFigures: residents at home die at the killed share (leader at twice); FigureKilled cites the raid"]
    Named --> Grudges["Grudges.Killed: partner, parents, children and friends of each dead figure; burned: Grudges.Harmed for every resident"]
    Apply --> Lair["KnowledgePhase.Witness: the town learns the raid and the raider's lair"]
    Apply --> Ruin{"fewer than 10 people left?"}
    Ruin -- yes --> Abandon["survivors join the first standing trade partner; SettlementPhase.Abandon cites the raid; gold stays in the ruins"]
    Apply --> Slain{"raider slain?"}
    Slain -- yes --> Dead["raider dies, FigureKilled with no killer; its hoard stays in the lair"]
```

The grudge rules know nothing about dragons: `Grudges.Harmed(world, holder,
offender, cause, harm)` takes any figure, any offender and any harm, and a
new harm (such as a stolen sword in a later step) is one new `Harm` value
and one row in `Grudges.BaseStrength`. A repelled dragon flies home wounded;
`FigurePhase` heals one step every 6 months, and a badly wounded dragon is
not offered raids until it is only wounded.

## Example 9: a hunting party attacks a dragon

**What happens.** In seed 1, Morvex has burned Hollowham in year 442 and
looted it before, and a raided town learns its raider's lair. In year 447,
month 3, Joreth of Hollowham leads a party of 22 (with 5% of the town as
fighters) to Morvex's Mountain Lair IV: *"Joreth of
Hollowham and a party of 22 from Hollowham attacked Morvex in Morvex's
Mountain Lair IV and were driven off, losing 11."* Morvex now holds an
"attacked" grudge against Joreth, which makes Hollowham a likelier target
for her next raid. Across seeds 1 to 6 there are 12 hunts over 200 years of
the Age of Peoples, none successful yet: a party of about 20 has about 4%
against a healthy dragon, and parties seldom hear of a wounded one in time.

**How it comes out of the code.**

```mermaid
flowchart TD
    Know["Beliefs.KnownLairs: lair facts from raids or sightings, not known to be left or ownerless"] --> Options
    Options["HuntAction.Options: revenge (grudge against the owner), glory 1.0, wealth by believed hoard"] --> Fear["× distance, family at home, fear = p + courage² × (1 − p), p from the party it would lead vs the monster's believed health"]
    Fear --> Set["set out: grudge-holders at home join (Figure.Following); each month AfterMove moves them and logs FollowedHunt"]
    Set --> Arrive{"HuntAction.Arrive at the lair"}
    Arrive -- "left or owner dead" --> Learn["learn why, disband, go home"]
    Arrive -- "owner out" --> Wait["wait (Journey.WaitingSince), up to 3 months"]
    Arrive -- "owner home" --> Fight["Hunts.Resolve: one roll, party vs monster × 1.25"]
    Fight --> Out["slain / wounded and driven off / driven off; deaths, hoard share, LairAttacked event"]
    Out --> Grudge["survivor monster: Grudges.Harmed(monster, hunter, Attacked); RaidAction adds revenge for the hunter's town"]
```

## Not built yet

The design describes more than the code does. As of build step 10 (ages, dragons,
lairs, raids, wounds, grudges, revenge and hunts), none of these exist in the
code:

- **Fights between figures on the road.** Hunts only happen at a lair, and
  figures are not tracked per region, so a hunter never meets its quarry
  elsewhere. Only monsters can be wounded. Nobody loots an unguarded hoard.
- **Meetings on the road.** Figures are not tracked per region, never meet
  each other, and do not swap news with each other; they only swap news with
  settlements.
- **Decisions that cite facts or events.** `FigureDecision.Causes` exists but
  nothing fills it yet, and decisions do not record the facts they relied on.
- **Distorted rumours.** News is always true; only tales drift, and tales
  change no decision.
- **Wild food, foraging and fleeing.** Food comes only from a settlement's
  biome yield (`RegionFood`); regions hold no food of their own.
- **A text export and a map with sites.** The legends viewer is in the app
  (built early, for step 11), but the world map draws only biomes, and there
  is no export command (`HistoryText.DescribeAll` is used by the snapshot
  test).
- **Performance work** (step 12): no per-region lists, no measured budget in
  the tests.
