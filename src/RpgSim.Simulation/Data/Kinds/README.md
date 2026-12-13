# Kind definitions

Each `.json` file here defines one kind of creature or people. The simulation
loads every file in this folder at start-up (`KindLoader.LoadBundled`), and a
file that breaks a rule stops the load with a message naming the file and
the problem. To add a kind, add a file; no code change is needed for the
fields below.

| Field | Meaning | Rules |
| --- | --- | --- |
| `id` | Stable identifier used in data and saves | Unique; lowercase letters, digits and `-` |
| `name`, `pluralName` | Display names | Required |
| `category` | `people` (settlements and populations, born in them) or `monster` (lone legendary individuals that appear grown, as `spawning` says, and live in lairs) | Required |
| `lifespanYears` | `{ "min", "max" }` age of death from old age, rolled per individual | 0 < min ≤ max |
| `adultAgeYears` | Age at which a member acts on its own | 0 ≤ value ≤ 60% of lifespan min (the oldest a figure can be when it rises from its people) |
| `strength` | Fighting power of one adult; an adult human is 10 | Above 0 |
| `traits` | `{ "min", "max" }` for each of `aggression`, `greed`, `courage`, `ambition`, `sociability`, `loyalty` | All six; 0 ≤ min ≤ max ≤ 100 |
| `goals` | Goals members can have: `survive`, `gainWealth`, `gainGlory`, `protectHome`, `takeRevenge` | At least one, no repeats |
| `settlementNames` | `{ "starts": [...], "ends": [...] }`; a settlement name is one start joined to one end, such as "Ash" + "ford" | Required for `people`, ignored for monsters; both lists non-empty, no repeats |
| `figureNames` | `{ "starts": [...], "maleEnds": [...], "femaleEnds": [...] }`; a figure's given name is one start joined to one end for its sex, such as "Ed" + "ric" | Required for every kind; all three lists non-empty, no repeats |
| `actions` | `["rest", ...]`; the actions members can choose between each month. Known actions are in `src/RpgSim.Simulation/Decisions/ActionCatalog.cs`: `rest` (stay home), `explore`, `visit` (trade in a known settlement), `move-home`, `go-home` (back to a settlement or lair), `move-lair` (monsters: fly off to make a new lair), `raid` (monsters: attack a known settlement), `hunt` (people: lead a party against a monster in a known lair) | Required; non-empty, no repeats, every id must be a known action |
| `travel` | `{ "regionsPerMonth": 2, "flies": false, "restMonths": 12 }`; how many regions a member covers in a month, whether it flies (fliers go straight over sea, walkers keep to land), and how many months after coming home it takes to be fully keen to set out again | Required; regionsPerMonth above 0, restMonths 0 or more |
| `spawning` | `{ "everyYears": 50, "chance": 0.2 }`; monsters do not breed: once every `everyYears` years a grown one appears with probability `chance` (the history settings also say how many appear in year 1) | Required for `monster`, not allowed for `people`; everyYears above 0, chance from 0 to 1 |
| `habitats` | Biomes the kind likes to live in: `ocean`, `glacier`, `tundra`, `taiga`, `grassland`, `forest`, `desert`, `savanna`, `jungle`, `mountain` | At least one, no repeats |

Unknown fields are an error, so a typo cannot silently do nothing.
