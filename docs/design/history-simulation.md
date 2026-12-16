# History simulation design

History is a loop that runs once per in-game month for 500 years: a 300-year Age of Legends, when only legendary monsters such as dragons live, then 200 years after the peoples appear. Each month, settlements grow or starve, every named figure decides what to do from its personality, goals and what it believes, and every meaningful change is written to an event log together with what caused it. Nothing is scripted: the dragon-and-orc story happens only if these rules make it happen, and the log can show why it did.

**Status.** This is the design, and it is built step by step (see [the build steps](#how-this-maps-onto-the-build-steps)). Steps 1 to 10 are built (step 9: ages, dragons, lairs, raids, wounds and grudges; step 10: revenge and hunts), and so are tales, legends and myths, with drift. Each section says what the code does today and marks what is still planned; anything marked *planned* does not exist in the code yet. For how the built parts work, traced through the code with diagrams, see [History generation by example](history-by-example.md).

## Data model

The world state is plain data in `RpgSim.World`; the rules that change it live in `RpgSim.Simulation`. Everything with identity has a numeric id handed out in order, so ids are the same in every run of a seed.

| Thing | What it holds | Status |
| --- | --- | --- |
| Calendar | The date (`GameDate`), counted in minutes on the shared calendar of [Play](play.md): 12 months of 4 weeks of 7 days | Built. One tick = one month, always at the first minute of the month; 500 years = 6,000 ticks |
| Age | A named age of the world and the month it began (`WorldAge`), begun by an `AgeBegan` event | Built: the Age of Legends, then the Age of Peoples |
| Region | Elevation, temperature, rainfall, biome | Built by world generation. Wild food that regrows each month is planned; today a settlement's food comes from its biome's yield (`RegionFood`) |
| Site | A place figures live in, travel to and know about, with its region (`Site`, `SiteId`) | Built for settlements and lairs, which share one id sequence; a region holds at most one site. Ruins are planned |
| Settlement (a site) | People kind, population, food stock, wealth, leader, residents, trade partners, knowledge | Built. Ordinary people are numbers here, not individuals |
| Lair (a site) | Owner monster, hoard (wealth), when it was made and left | Built (step 9). The hoard starts at 0 and only raids fill it |
| Ruin (a site) | What it was, who destroyed it, when, any wealth left | Not a separate site (decided 2026-12-13): a settlement burned below 10 people is marked abandoned, its page reads "In ruins: burned by X" and its leftover gold stays there |
| Figure | Name, sex, kind, birth and death, lifespan, region, home, six trait values, carried wealth, relationships, current trip (`Journey`), own knowledge, decision log | Built for leaders, notables and their children, and for dragons. Health (healthy, wounded, badly wounded), grudges and survivors promoted after a burning are built; adventurers are planned |
| Relationship | Another figure and a type: parent, child, partner or close friend | Built. A figure's grudges are kept apart from its ties: who it is against, the harm, the event that caused it and a strength (step 9) |
| Fact | One thing a holder knows: an event (pointing at the true event) or a place (location, population and wealth as last seen), with its source, hop count and when it was learned | Built for events, settlements and lairs (a lair fact holds its hoard as last seen). Facts about figures are planned |
| Event | Month, a typed record with its own details (the settlements and figures involved), the earlier events that caused it, and the decisions that led to it | Built. A raid names its raider and settlement; each named death is its own `FigureKilled` event citing the raid |

Settlements, not individual villagers, hold most knowledge: each settlement keeps a pool of facts that "everyone there" talks about. Figures keep their own facts as well.

Ids are handed out in order: a settlement's or figure's id is its index in the world's list, and an event's id is its place in the log.

## The monthly tick

Every month runs the same phases in the same order. Inside each phase, things are processed in id order. The fixed order is what makes a seed reproduce exactly, and it gives a clear answer to questions like "does the raid happen before the village hears the warning?"

**As built**, `HistorySimulation.AdvanceMonth` first lets the peoples appear if the Age of Legends ends this month, and lets a new monster appear if its kind's chance comes round (`MonsterSpawning.Run`). Then it runs four phases and advances the calendar:

1. **Settlements** (`SettlementPhase`): food, growth or starvation, wealth from crafts and trade, abandoning, and settlers founding new settlements.
2. **Figures** (`FigurePhase`): death of old age, leaving abandoned homes, filling empty leaderships, new notables, and once a year friendships, couples and children.
3. **Decisions** (`DecisionPhase`): every living adult figure decides and carries out one month of its choice, which covers what the plan below calls "decide" and "act". Travellers swap news when they arrive.
4. **Knowledge** (`KnowledgePhase`): witnesses learn the month's events, then news moves along trade links and between figures and their homes.

**The full plan** adds nature, monster spawning and bookkeeping, and splits figures' life, decisions and actions:

1. **Advance the calendar.**
2. **Nature.** Wild food regrows in every region according to its biome.
3. **Settlements.** Each one gathers and eats food, then grows on a surplus or shrinks on a shortfall. It trades with known partners, which raises the wealth of both. When crowded, it sends settlers to found a new settlement in a suitable known region nearby. It replaces a dead leader, and sometimes a new figure emerges from the population, such as a restless youngster who becomes an adventurer.
4. **Monster spawning.** Rarely, a new dragon appears in a remote region of a habitat biome.
5. **Figures: life.** Each figure ages and may die of old age. Wounds heal.
6. **Figures: decide.** An idle figure, or one hit by a reason to reconsider, scores its possible actions and commits to the best one (see Decisions).
7. **Figures: act.** Each figure takes one step of its current action, such as moving along its route (a dragon flies several regions a month, an orc walks one). When it arrives, the action resolves: a raid or hunt becomes a fight, and a visit trades news.
8. **Knowledge.** Witnesses record what they saw. Settlements swap news with their trade partners, and figures exchange news with the settlement they are in (see Knowledge and rumors).
9. **Bookkeeping.** Forgotten facts are dropped, and dead figures are moved out of the active lists.

Steps 2 (wild food) and wounds in step 5 are planned; monster spawning (step 4) is built, at the start of the month. A phase only reads the world as it stands and writes changes through clearly named operations that also log events. No phase reaches into another phase's internals.

## Decisions

Figures decide with utility AI: list the actions open to them, give each a score, and pick the best, with a small random nudge so two similar figures don't act identically.

**Actions in the prototype:** rest at home, forage, explore (travel to unknown regions and discover what is there), go home, trade or visit a known settlement, raid a known settlement, hunt a known monster, defend home against a known threat, take revenge on a known grudge target, flee from danger, and, for monsters, guard the hoard. Built so far: rest, explore, go home, visit to trade, move home (see Trips below), and for monsters move lair and raid (see Conflict). The rest are planned.

**An action is only on the list if the figure knows its target.** A dragon can only consider raiding Goldmere once it has a fact saying Goldmere exists. This single rule is what makes knowledge, and therefore rumors, matter.

**The score** is the sum, over the goals the figure's kind allows, of three things multiplied together:

- *How much the figure wants that goal right now.* Personality sets the base: greed drives gain wealth, ambition drives gain glory, loyalty drives protect home. Situation raises urgency: hunger and wounds raise survive, and a fresh grudge raises take revenge.
- *How much the action serves the goal*, using what the figure believes. A raid on a village believed to hold 4,000 gold serves gain wealth a lot.
- *Whether it is worth the risk and the distance.* Each action has a believed chance of success, judged from the figure's own strength against the target's believed strength. Courage sets how much risk is acceptable. Distance lowers the score.

As built, the score is the sum over goals of *weight × how much the option serves the goal*, multiplied by factors that hold it back (distance, family at home, just back from a trip, loyalty when moving), plus a commitment bonus for carrying on the current trip, plus a random nudge of up to 0.05. The weights come from personality alone (`GoalWeights`): survive 0.3, gain wealth from greed, gain glory from ambition and courage together, protect home from loyalty, and take revenge 0 until grudges exist. Situation (hunger, wounds, grudges) and risk are planned.

**Every month, every adult decides, and every decision is kept (decided 2026-12-12).** Each living adult figure makes one decision per month, which covers that month's movement. Decisions live in the figure's own **decision log**, separate from the world event log: a trip is not one summary line but the decision made each month along the way. When a figure makes the same choice for the same reasons as the month before, the log extends the last entry's span instead of adding a new one ("Stayed home, year 12 month 3 to year 15 month 8"), so long quiet stretches stay one entry. A decision can list the events that caused it (the killing behind a grudge), and events can cite the decision that led to them, so causal chains run through decisions.

**Actions are extendable.** Each action is its own class with one shape: which options it offers a figure this month (its targets), a score per option built from goal contributions with readable reasons, and what one month of it does. Each kind lists in its JSON the actions its members may take. Adding an action means one new class and adding its id to the kinds that may use it. Decisions are typed records, one type per action, each with its own sentence in the legends.

**Commitment.** Without it, figures would dither from month to month. As built, a figure still decides every month, but the option that carries on its current trip earns a bonus (+0.15), so it keeps going unless something else has become clearly better. A trip whose destination the figure has heard was abandoned is dropped before it decides. Forced rethinks for wounds or threats nearby are planned.

**Trips, as built in step 7.** A figure is always in some region, and travels its kind's `regionsPerMonth` along a route: walkers keep to land, fliers go straight. Which settlements it can choose between is decided by what it believes (step 8, below): its own facts, and its settlement's while it is at home. The actions are:

- *Stay home* (`rest`): only at home. Serves protecting home fully and surviving by half.
- *Explore*: from home, toward a random land region one and a half to three months away. Serves glory (0.6) and wealth (0.2).
- *Visit* (`visit`): travel to a known settlement of one's own people to trade. Serves wealth fully. On arrival the figure earns 1% of that settlement's wealth, and its home earns as much.
- *Move home*: only figures without a partner. A richer settlement (wealth per head) serves wealth, a bigger one serves glory, by how much better it is than home; loyalty holds it back. A figure with no home may settle anywhere it knows.
- *Go home*: open whenever the figure is away. Scores like staying home.

What holds a figure back from setting out from home: a partner (×0.5), young children (×0.5), and having just come back (from ×0 to full over twelve months). Distance divides a destination's score by 1 + months away ÷ 6. Leaders and figures past three quarters of their kind's shortest lifespan never set out, but can come home. A trip is one goal and the way back: while outbound, a figure may switch to visiting or settling in any settlement it knows of, such as one it has just seen; once it arrives (and has not moved there), heading home is its only option. Carrying on the current trip earns +0.15. A trip to a settlement the figure has heard was abandoned, or home to a home the figure no longer has, is given up. Figures at home when their settlement is abandoned move with the others at once; those away just have a new home to return to. These numbers are first guesses, to be tuned.

**Every decision is explainable.** The chosen action and the next best two are stored with their scores and the reasons that drove it: the top two goals with the traits behind them, the commitment bonus, and the two strongest holding-back factors. Recording the facts a decision relied on, and the events behind it (`FigureDecision.Causes`, which exists but nothing fills yet), is planned. A future decision could read, for example: *Grukh chose hunt Vyrnax (0.82) over raid Hollowford (0.41). Glory weight 0.9 from ambition 88; believed win chance 30% against a dragon of strength 600; courage 91 accepts that risk.* The legends viewer shows each decision with its reasons on the figure's page.

Utility AI suits this game better than the alternatives. Behaviour trees are close to scripting. GOAP planners are good at long plans but heavier to build and harder to read. If we later need multi-step plans (gather a warband, then attack), a small planner can sit under a single utility action.

## Knowledge and rumors

Nobody knows everything. Every fact an entity holds came from somewhere.

**How facts are gained** (as built; the details are under "As built in step 8" below)

- *Birth:* a figure knows its home settlement (pinned). A settlement knows its trade partners (pinned) from the events that tie them, such as its founding and the start of trade.
- *Seeing:* travelling past a settlement, within one region of the way, reveals it as it is now. Taking part in an event, or being a settlement where it happened, creates an accurate fact about it.
- *Being told:* each month, settlements share a few facts with each trade partner. A figure at home swaps a fact with its settlement, and a traveller swaps two with the settlement it arrives in. Figures swapping facts with each other is planned, for when figures can meet.

**What a fact looks like:** a fact about an event points to the true event in the log, which holds the details, for example *"Goldmere was destroyed by a dragon called Vyrnax in year 112."* A fact about a place carries its own copy of the place's position, population and wealth as last seen, which grow stale as the news travels. Once distortion exists, event facts will carry their own, possibly wrong, copy of the details too.

**Salience decides what travels.** Each fact has an interest score: a destroyed village or a slain dragon is high, a birth is low. Facts with higher salience are shared more often and remembered longer. Each settlement and figure keeps a limited number of facts and forgets the least interesting old ones first. That keeps memory bounded and lets only big stories survive for centuries.

**Rumors are always true, for now (decided 2026-12-10).** A retold fact keeps the details of the event exactly. What makes rumors matter in the prototype is *who knows what, and when*, not whether it is accurate. Each fact still counts its hops and points to the true event, so distortion can be added later without changing the model. When it is, the plan is:

- *Numbers drift, mostly upward:* gold, casualties and monster strength are multiplied by a random factor that favours exaggeration.
- *Details drop:* "Vyrnax" becomes "a great dragon", and "region 43,15" becomes "somewhere in the eastern mountains" (a neighbouring region, or just a direction).
- *Hops are counted.* A fact heard first-hand is trusted more than one passed through ten mouths.

With distortion, myths would appear on their own: after 80 years and 15 hops, *"a dragon burned Goldmere and took 1,200 gold"* could become *"a beast the size of a mountain sleeps on ten thousand gold somewhere in the east"*.

**As built in step 8 (first part).** Every settlement holds up to 40 facts, plus pinned place facts about its trade partners, which it never forgets. Facts rank by salience, then by how recent the news is, so old news that was forgotten cannot come back and push out newer news. After the month's other phases, the settlements where each new event happened learn it first-hand, along with place facts about the other settlements it involved. An abandonment is seen by the abandoned settlement's trade partners (its figures move to the first of them that still stands), and the abandoned settlement forgets everything. Then each settlement passes its 2 most interesting facts that a trade partner would learn from to that partner. All tellings are chosen before any is heard, so news crosses one trade link a month. Nothing in this phase is random. 

**As built in step 8 (second part).** Each figure holds up to 15 facts. Its home is pinned, and so is a trip's destination until the trip ends. At home it also knows what its settlement knows. Decisions use only these beliefs: trading and moving consider only places the figure knows and doesn't believe abandoned, and a move weighs the believed population and wealth. A trip is given up once the figure hears its destination was abandoned. If it hasn't heard, it travels on, finds the place empty (no trade, no move), and heads home. Travellers see every settlement within one region of their way: they learn the place as it is now, and that it was abandoned if it was. Figures learn first-hand the events they take part in. Each month a figure at home and its settlement swap one fact each way, and a traveller and the settlement it arrives in swap two. A figure's knowledge dies with it. Knowing a place is worth 55, above news of a new leader, so that discovered places are remembered and passed on. Settlement and figure legends pages list what they know and how they learned it. Learning is not logged as history.

**Tales, legends and myths (decided and built 2026-12-13).** The idea: a rare, great event such as the slaying of a dragon should be told far and wide and for generations, until it is a legend or a myth, so that a player can later hear it and track down where it happened. As built:

- *What becomes a tale:* news of an event with salience 85 or more (a monster slain, a town burned, a town abandoned). The threshold is `Salience.Tale`, so a new kind of event qualifies by its salience alone.
- *Stages,* by the age of the event: a recent tale under 50 years, a legend from 50, a myth from 200 (`TaleStages`). The stage is a label for now; it will set how far a tale has drifted.
- *Survival:* every settlement keeps up to 10 tales in a store of their own (`Settlement.Tales`), apart from its 40 news facts, so newer news never pushes a tale out; age never does. A new tale only pushes out a less interesting one.
- *Spread:* a settlement turns qualifying news into a tale the month it hears it. Tales also pass along trade links on their own, one per link a year (in the first month), so they keep spreading after the news of them is forgotten. Travellers carry them as news (their facts are the news they hold).
- *When a town is abandoned,* its tales go with its people to its first trade partner still standing, one more retelling. A tale is lost only when no town tells it.
- *Drift (decided and built 2026-12-16):* news stays true, but each town keeps its own version of a tale (`TaleFact`), which drifts with every retelling between towns. A tale seen first-hand is exact. Its numbers (gold, the dead, a party's size) are multiplied by a random 0.9 to 1.4 at each retelling, so a copy 13 retellings away tells about 6 times the truth (in the measured seeds, the farthest copies tell 7 to 23 times). Its places blur by retellings: up to 2 the exact site, 3 to 6 "near" the settlement the teller knows that lies closest, 7 or more only the biome and the direction from the teller ("in the hills far to the east"), so tellers in different places point different ways and a player can cross-check them. After 5 retellings the monster is "a great dragon"; after 9 the hero (a hunter, or the town that slew a raider) is forgotten too. A slaying tale also says where the dead monster's hoard lies, blurred the same way. A blurred tale gives only a rough year. The dice depend only on the event, the listener and the retelling (`TaleDrift`, `TaleText`).
- *Not yet:* tales change no decision. Legendary items are a later step.
- *Legends viewer:* a separate tab, "Tales and legends", lists every event ever told as a tale, oldest first, including forgotten ones. A tale's page tells what really happened, how many settlements tell it (by people), how far it travelled, which settlements tell it closest to the source, and how it is told in up to three of them (the closest, a middle one and the farthest); each settlement's page lists its own versions of the tales told there.

In the prototype run, great news reaches nearly every settlement within a few years, because news itself is fast (2 facts per link a month) and tales sit at the top of every store; and since the peoples live only 200 years, no tale is old enough to be a myth (see [Balance](balance.md)).

**Rumors change behaviour.** Decisions use only what a figure knows. Until the story of Goldmere reaches an orc town, no orc there can hunt its dragon. Once distortion exists, believed numbers will also differ from the true ones, so an inflated dragon will scare off the timid and attract the brave.

## Ages and legendary monsters

*Built (step 9, first part).* History runs through ages. In the **Age of Legends** (years 1 to 300 in the prototype, `HistorySettings.AgeOfLegendsYears`) only legendary monsters live. At its end the **Age of Peoples** begins: every people founds its first settlements, exactly as it used to in year 1. The settings' defaults (used by tests and short runs) have no Age of Legends.

Dragons are very rare. One appears in year 1 (`HistorySettings.InitialMonstersPerKind`), and every 50 years there is a 20% chance of another (the kind's `spawning` data). They do not breed: a grown dragon appears in a free region of its habitat at least 12 steps from any lair still lived in, makes its **lair** there, and lives 2,000 to 5,000 years. A new lair has no hoard: gold only comes from raids, so lairs in the Age of Legends hold none.

A dragon is a figure whose home is its lair. It decides every month like anyone else: it rests, raids towns it knows of (see Conflict), flies out to explore now and then (its rest after a trip is 240 months, so about every five years), and rarely grows restless and moves its lair (after at least 20 years in it, a 1-in-1,200 chance a month, so about once a century). Moving takes the hoard along and leaves the old lair empty on the map. When the peoples appear, nobody knows of any lair, so a town can be founded right next to one; dragons learn of towns by seeing them from their lair (3 regions around) and on their flights. Travellers who pass within a region of a lair learn of it, its owner and its hoard; nobody heads for a lair yet. Lairs and dragons have legends pages.

## Conflict

*Built (step 9, second part), as decided on 2026-12-13.* Fights are resolved abstractly with strength and dice. There is no tactical simulation in history generation. The code is in `src/RpgSim.Simulation/Conflict` (`Combat`, `Raids`, `Grudges`) and `Decisions/RaidAction.cs`.

- **Raiding.** Dragons have a `raid` action. From its lair (or carrying on a raid), a dragon scores a raid on every town it knows of: it serves gain wealth by the town's believed gold (fully at 1,500 or more) and gain glory a little (0.5), times aggression / 100, the distance factor, the rest after its last trip, and fear: 1 − (1 − courage)(1 − believed win chance), using the town's believed population. A badly wounded dragon does not raid. A dragon only raids towns it knows of: it sees every town within 3 regions of its lair each month, and those along its flights. It may raid the same town again; it raids any people, and never another lair. There is no separate "guard hoard" action until adventurers can steal (step 10).
- **Strength.** A dragon fights with strength 1,200, halved when wounded and quartered when badly wounded. A settlement fights with 10% of its population times its kind's strength, times 1.25 for defending its home, so a full town of about 412 humans is about 515.
- **Who wins.** With r the dragon's strength divided by the town's, the dragon wins with probability r^1.5 / (1 + r^1.5): 50/50 when equal, about 78% against a full town, 97% against a town of 100. One roll decides the fight and how badly.
- **How badly.** With p the win chance and u the roll: if u < p the dragon wins by d = 1 − u/p, burning the town when d ≥ 0.6 (50% of its gold to the hoard, 40–70% of the people killed) and otherwise looting it (30% of the gold, 5–15% killed). Otherwise the town wins by e = (u − p)/(1 − p): the dragon is slain when e ≥ 0.8, else driven off badly wounded (e ≥ 0.4) or wounded; 1–5% of the people still die. Against a full town that is about: looted 47%, burned 31%, repelled 18%, slain 4%. A raid is one `SettlementRaided` event citing the raid decisions.
- **Named figures.** Figures at home die with chance equal to the share of people killed; the leader with twice it (at most certain). Figures away on a trip are safe. Each death is a `FigureKilled` event citing the raid; a dead leader is replaced the next month. A slain dragon gets a `FigureKilled` with no killer ("slain by the people of X"); its hoard stays in its lair, unguarded.
- **Ruins.** A town left with fewer than 10 people is abandoned at once, citing the raid. Its last survivors join its first standing trade partner, its named figures move there in the next figure phase, and its gold stays in the ruins. A burned town with 10 or more people stays and regrows (about 3% a year, back towards about 412).
- **Wounds.** Only monsters are wounded. Wounded heals to healthy after 6 months; badly wounded heals to wounded after 6 months, so 12 in all. A wound never kills. The figure's page shows "Wounded since ...".
- **News.** A raid is big news: burned 85, raider slain 90, looted 70, repelled 50, a named figure killed 40. The raided town learns first-hand who attacked it, and where its lair is: people watched where it flew (changed in step 10, decided 2026-12-13).

**Grudges are generic.** A grudge is a holder, the figure it is against, the harm, the event that caused it and a strength (`Grudge`, `Harm`). Any system that harms a figure calls one entry point, `Grudges.Harmed(world, holder, offender, cause, harm)`, or `Grudges.Killed` for a death, which gives the partner, parents, children and close friends of the dead a grudge each. Nothing in it knows about dragons: a later harm, such as a stolen legendary sword, is one new `Harm` value and one row in the strength table.

| Harm | Base strength |
| --- | --- |
| Partner killed | 100 |
| Child killed | 100 |
| Parent killed | 80 |
| Close friend killed | 60 |
| Home destroyed (every named resident of a burned town) | 40 |

The strength is the base times (aggression + loyalty + courage) / 150, from 1 to 100. Grudges are not inherited and do not fade; one stops mattering when either side dies (the legends only show grudges while both live). **Revenge** (step 10, first part): the take revenge goal weighs as much as the figure's strongest grudge against someone still alive (strength / 100); the hunt action (below) serves it, and so does a monster's raid on the home of someone it holds a grudge against. **Survivors of a burning get promoted** (step 10, first part): one survivor becomes a named figure, two if the town is left in ruins, through the normal `FigureCreation.Emerge`, citing the raid; as residents of a burned town they hold its home-destroyed grudge.

| Fight | Possible outcomes | Status |
| --- | --- | --- |
| Monster vs settlement | Repelled, looted, burned, or the monster slain | Built, as above |
| Hunting party vs monster in its lair | Monster slain, monster wounded and the party driven off, or the party driven off | Built (step 10), see Hunts |
| Figure vs figure on the road | Loser killed, wounded or fled | Planned |

### Hunts

*Built (step 10, second part), as decided on 2026-12-13.* People (`hunt` in the human and orc kind files) can set out from home to kill a monster in a lair they know of (`HuntAction`, `Conflict/Hunts`).

- **Who goes.** A hunt serves take revenge (if the figure holds a grudge against the lair's owner), gain glory (fully: nothing is more glorious) and gain wealth (the believed hoard, fully at 2,000 gold). Distance, family at home and fear hold it back. Fear multiplies the score by win chance + courage² × (1 − win chance) (decided after the first runs: with the raid formula, brave figures made near-hopeless hunts), judged on the party the figure would lead against the monster's health as last heard (from a raid or hunt it knows of from the last 12 months). Leaders and the old don't hunt. A hunt driven by a grudge cites the grudge's event as its cause.
- **The party.** The hunter, every named figure at home who holds a grudge against the same monster (free, grown, not the leader), and 5% of its town's people as anonymous fighters. The named companions travel with the hunter: each month their log records "Went with X toward Y", and they make no choices of their own until the party breaks up.
- **At the lair.** If the monster is home, the party attacks. If it is out, the party waits up to 3 months. If the lair is empty (the monster moved or died), the hunter learns why and everyone goes home.
- **The fight.** Party strength is each named figure's kind strength plus each follower's people strength; the monster fights at its strength for its health × 1.25 at home. One roll against the win chance r^1.5 / (1 + r^1.5): a party win by a margin of 0.5 or more slays the monster, a narrower win wounds it one step and the party is driven off; otherwise the monster drives the party off. 30–70% of the party dies when driven off, 5–20% otherwise; named figures die at that chance and the hunter at twice it. Every death is a `FigureKilled` citing the `LairAttacked` event, and the dead figure's family and friends hold grudges against the monster.
- **The hoard.** A slain monster's party carries home 25% of the hoard: 10% to the hunter (to its town if it died) and 15% to its town. The rest stays in the lair.
- **The monster's grudge.** A monster that survives holds an "attacked" grudge (base 50) against the hunter. It learns the hunter's town from the attack, and its raids on that town gain a take revenge contribution.
- **News.** Monster slain by hunters 95, any other hunt 60. The hunter's town learns of it first-hand.

## Events and causality

The event log is the true history. Every event records **why it happened** as a list of earlier events, filled in by the code that creates it:

- An action's events cite the decision that led to it, and that decision cites the facts and grudges it used. As built, the events at the end of a trip (`FigureTraded`, `FigureMoved`, `FigureReturned`) cite the decision that began the trip and the one that finished it; decisions do not cite facts or events yet.
- A fact remembers the event it describes, however distorted it has become.
- So a chain of links runs back through the log: this hunt happened because of this decision, which relied on this rumor, which describes this destruction.

For the dragon and orc, the recorded chain reads:

1. Year 112: *Vyrnax raids Goldmere* (cause: Vyrnax's decision, which used the fact "Goldmere is rich", learned while flying past).
2. *Goldmere destroyed; becomes a ruin* (cause: 1).
3. *Survivors flee to Hollowford; Edda promoted to a figure* (cause: 2).
4. Year 190: *Grukh decides to hunt the dragon* (cause: the rumor Grukh heard, which describes 2).
5. Year 191: *Grukh slays Vyrnax* (cause: 4).

Nobody wrote this chain. Each link was recorded because each rule says what triggered it. That gives us three things for free:

- **Timelines.** A figure's or site's life is every event it took part in, in order.
- **Legends.** The viewer can follow causes back from any event and tell its story.
- **The success test.** We can measure the longest causal chains in a seed automatically, and check that most seeds produce chains of 3 or more steps. This measurement is planned (step 12).

Events are immutable and only ever appended. Later systems, such as the player's own deeds, simply add more events to the same log.

## Determinism and performance

**Determinism.** The same seed and version must give a bit-identical history. The rules:

- One thread, phases in a fixed order, and entities processed in id order.
- All randomness comes from `SeededRandom`. Each phase forks its own stream, and each settlement or figure forks its dice for the month from that stream by its id and the month, so adding a settlement, or a new kind of roll for dragons, doesn't change every orc's life.
- Floating-point math uses only addition, subtraction, multiplication, division and comparisons. `Math.Pow`, `Exp` and `Sin` can differ in the last bit between operating systems, so where we need curves we use our own simple versions.
- No dictionaries or hash sets are iterated where order matters. Lists sorted by id are used instead.
- A snapshot test runs seed 1 for ten years and compares the event log with a checked-in file, so any change to history shows up in review as a diff. Other tests run short spans on small worlds; there is no full-history snapshot, so the suite stays fast.

**Performance.** The budget is under 30 seconds for 2,400 months. Expected scale is about 4,000 regions, 100 to 300 settlements and 1,000 to 3,000 living figures at a time. That comes to a few million figure updates, each a few dozen cheap scores, which fits. Two measures keep it that way: per-region lists of who and what is there, so "what's nearby" never scans the whole world (planned; today there is only a lookup of the settlement in a region), and the caps on remembered facts (built). Step 12 measures this and fixes the hot spots.

## The dragon and the orc, mechanic by mechanic

This is one way the reference story could come out of the rules once step 10 is built. The first half (up to the raid, the promoted survivor and the grudge) can happen today; hunts and fights between figures cannot yet. The names and years are illustrative. In a real seed the same rules may produce this, a variant (the orc dies, the hoard lies unclaimed), or something else entirely.

| When | What happens | Which rule makes it happen |
| --- | --- | --- |
| Year 1–90 | Goldmere, a human village on a river plain, trades with three neighbours and builds up 1,200 wealth | Settlement phase: food surplus grows population; trade with known partners grows wealth |
| Year 64 | Vyrnax appears in the Ashpeak mountains: greed 94, aggression 81, courage 77 | Monster spawning in a remote habitat region; traits rolled within the dragon's ranges |
| Year 109 | Flying out to explore, Vyrnax passes over Goldmere and sees it | Explore action; seeing a region creates an accurate fact about its sites, including their wealth |
| Year 110 | Vyrnax commits to raiding Goldmere | Utility: gain wealth weight is high (greed 94), believed win chance is about 97% (1,200 strength against a small town of about 100), distance is short |
| Year 112 | The raid: Goldmere is destroyed, Vyrnax takes 1,100 gold to its lair, 40 survivors flee to Hollowford | Conflict resolution; the settlement falls below the population threshold and becomes a ruin; loot goes to the hoard |
| Year 112 | Edda, a survivor, becomes a named figure with a grudge against Vyrnax | Survivors of a notable event are promoted; harm creates a grudge citing the event |
| Year 112–180 | The story spreads through the trade network. Decades later it reaches the orc town of Gor-Tash, still saying 1,100 gold and the Ashpeak mountains | Knowledge phase: high salience means wide sharing, one trade link at a time |
| Year 186 | Grukh is born in Gor-Tash: ambition 88, courage 91, greed 60 | A figure emerges from the settlement's population |
| Year 190 | Grukh, now an adult, hears the tale in Gor-Tash and commits to hunting the dragon | Utility: high glory and wealth weights; believed win chance is low, but his courage accepts the risk |
| Year 190–191 | Grukh explores the eastern mountains, finds the lair, fights and wins | He travels to the known lair region; then one combat roll, which he could just as well have lost |
| Year 191 | Grukh takes part of the hoard; the rest stays in the lair. Grukh's deed starts spreading as a new story | Loot depends on greed and carrying capacity; a slain dragon is a high-salience event |

Edda's grudge also opens other branches: had she been bold, she might have hunted Vyrnax herself, and her children inherit a weaker form of the grudge (see Open questions).

## Target scenario: a revenge hunt

A second story the rules must be able to produce, agreed on 2026-12-12. It exercises grudges, knowledge, travel decisions, meeting and combat together. Only the travel decisions and the news (steps 7 and 8) are built; grudges, hunts, meetings in a region and combat are planned.

1. **The grudge.** Figure B kills A's brother. The killing is an event; A gains a grudge against B that cites it. The take revenge goal gets weight from the grudge, scaled by A's aggression, loyalty and courage.
2. **The choice.** Each month A scores a "hunt B" option against everything else. A revenge-minded figure picks it, and the decision is logged with its reasons, citing the grudge's event.
3. **The search.** A heads for where it *believes* B is, from news and rumours (step 8). Every month on the road is its own logged decision: press on, follow a fresher rumour, ask around in a town, or give up and go home. If B has moved, A's belief is stale and the hunt goes on.
4. **The meeting.** Figures are tracked per region. When A and B are in the same region in the same month, A's hunt resolves into a fight.
5. **The fight.** Abstract combat (step 9) leaves one of them killed, wounded or fled. The fight event cites A's decision, so the legends can follow the chain: killed, because of the hunt, because of the grudge, because of the brother's death.
6. **The echo.** If B dies, B's family may now hold a grudge against A.

Nothing here is scripted: each link happens only if the figures' goals, personalities, knowledge and positions make it happen.

## How this maps onto the build steps

Steps 1 to 8 are done: random numbers and noise, the region map, the map view, kind definitions, the history loop with settlements, figures, decisions with travel, and knowledge with rumours. A first legends viewer (step 11) was built before figures, so the history could be read early. Step 9 is done: ages, dragons, lairs, raids, wounds, ruins and grudges. Step 10 (adventurers, hunts and revenge) is done too, and tales, legends and myths, with drift, were added after it. The remaining steps each add one layer, and the story becomes possible piece by piece.

| Step | Adds | Story progress | Status |
| --- | --- | --- | --- |
| 5 | Calendar and monthly loop, event log with causes, sites and settlements (placement, food, growth, trade, founding), determinism snapshot | Goldmere exists, grows rich and trades | Done |
| 6 | Figures: birth, ageing, death, names, rolled traits, families, leaders, figures emerging from populations | Grukh and Edda can exist | Done |
| 7 | Utility AI with per-figure decision logs, travel between regions, known sites, explore, visit, move home, personal wealth | Figures wander and discover places | Done |
| 8 | Facts, settlement news pools, sharing, salience, forgetting (no distortion yet) | The tale of Goldmere spreads and grows | Done |
| 9 | Dragons, lairs and hoards, spawning, raids, combat, ruins, fleeing survivors, grudges | Vyrnax burns Goldmere | Done (PRs 23 and 25): ages, dragon spawning, lairs, raids, combat, wounds, ruins and grudges. Survivor promotion moved to step 10 |
| 10 | Adventurers: glory hunts, revenge, promotion of survivors | Grukh hunts Vyrnax | Done (PRs 26 and 27): revenge, promoted survivors, raided towns learning the lair, hunts, hunting parties, lair fights, hoard shares and monster grudges |
| 11 | Legends viewer (click a site or figure, read its timeline and causes) and text export | You can read the story | Partly done: the legends viewer is a searchable wiki in the app; there is no text export and the world map does not show sites |
| 12 | Performance pass and causal-chain measurement | It runs in under 30 seconds, and we can tune for richer stories | Planned |

## Open questions for the maintainer

All four were decided on 2026-12-10. The guiding preference: start simple and add complexity step by step.

- [x] **Families, friendships and revenge.** Decided: figures track family (parents, children, partners) and close friendships. When a family member or close friend is killed, there is a chance the figure takes revenge, and that chance rises with aggression, loyalty and courage. A calm, timid figure grieves; a loyal, aggressive one hunts the killer. Friendships form between figures who spend time together and get along.
- [x] **Rumors.** Decided: no distortion for now; rumors are always true (see Knowledge and rumors).
- [x] **Notable figures per settlement.** Decided: a leader plus a couple of notables on average.
- [x] **Group raids.** Decided: not for now. Leaders cannot lead war parties; in the prototype, settlements are attacked only by individual figures such as dragons. Leader-led raids can come later.
