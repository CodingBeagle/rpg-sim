# Balance: how often things happen

A record of how rare or common the simulated events are today, so balance
can be tracked over time and tuned later. These are measurements, not
targets: when a change moves them on purpose, measure again and update this
page in the same pull request, with a line in the change history below.

**How it was measured.** Full prototype histories (`HistorySettings.Prototype`:
500 years, of which the first 300 are the Age of Legends, so the peoples live
200 years) for seeds 1 to 10, on the code as of step 10 plus tales with drift (December 2026). To
reproduce, from the repository root:

```sh
dotnet run -c Release tools/balance-stats.cs -- 1 2 3 4 5 6 7 8 9 10
```

It prints the table below (about three minutes for ten seeds). Run times
depend on the machine; these are from the cloud development container.

## Current numbers

| | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | Mean |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Run time, seconds (Release, one machine) | 14.1 | 13.3 | 16.3 | 16.8 | 15.2 | 19 | 13.1 | 12.1 | 16.2 | 22.1 | 15.8 |
| **Settlements** | | | | | | | | | | | |
| Settlements founded | 135 | 113 | 121 | 116 | 105 | 132 | 99 | 93 | 107 | 147 | 116.8 |
| Standing at the end | 135 | 113 | 121 | 116 | 105 | 132 | 99 | 93 | 107 | 147 | 116.8 |
| Abandoned (starvation) | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Abandoned (ruined by a raid) | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Famines | 0 | 0 | 0 | 1 | 0 | 0 | 0 | 0 | 0 | 0 | 0.1 |
| Trade links begun | 292 | 244 | 264 | 248 | 221 | 272 | 212 | 196 | 229 | 330 | 250.8 |
| Mean population at the end | 217 | 201 | 169 | 207 | 232 | 192 | 213 | 286 | 215 | 196 | 212.8 |
| Mean wealth at the end | 638 | 593 | 514 | 623 | 677 | 540 | 627 | 862 | 650 | 590 | 631.4 |
| **Figures (peoples)** | | | | | | | | | | | |
| Figures ever | 1230 | 1183 | 1331 | 1195 | 1148 | 1434 | 1082 | 879 | 1224 | 1567 | 1227.3 |
| Alive at the end | 436 | 352 | 368 | 360 | 343 | 401 | 323 | 312 | 345 | 445 | 368.5 |
| Born | 252 | 213 | 229 | 243 | 223 | 250 | 224 | 212 | 217 | 287 | 235 |
| Rose from the people | 826 | 827 | 964 | 824 | 796 | 1027 | 746 | 563 | 880 | 1103 | 855.6 |
| Rose as survivors of a burning | 5 | 7 | 0 | 1 | 5 | 0 | 2 | 2 | 2 | 9 | 3.3 |
| Became leader | 578 | 584 | 668 | 603 | 575 | 744 | 551 | 402 | 615 | 795 | 611.5 |
| Couples formed | 395 | 381 | 433 | 388 | 357 | 457 | 349 | 293 | 404 | 484 | 394.1 |
| Friendships formed | 656 | 629 | 717 | 635 | 629 | 740 | 587 | 524 | 689 | 809 | 661.5 |
| Died of old age | 772 | 803 | 962 | 833 | 781 | 1030 | 750 | 561 | 872 | 1090 | 845.4 |
| Killed | 22 | 28 | 1 | 2 | 24 | 3 | 9 | 6 | 7 | 32 | 13.4 |
| Trading visits | 486 | 483 | 518 | 423 | 570 | 571 | 359 | 427 | 575 | 436 | 484.8 |
| Moved home | 43 | 30 | 26 | 22 | 28 | 28 | 17 | 28 | 27 | 39 | 28.8 |
| Grudges held (ever) | 36 | 54 | 0 | 12 | 39 | 2 | 18 | 15 | 8 | 55 | 23.9 |
| **Dragons** | | | | | | | | | | | |
| Dragons appeared | 2 | 3 | 2 | 3 | 2 | 4 | 2 | 1 | 1 | 4 | 2.4 |
| Lairs made (first lairs and moves) | 6 | 11 | 11 | 12 | 7 | 13 | 8 | 4 | 4 | 16 | 9.2 |
| Dragons alive at the end | 1 | 1 | 2 | 2 | 2 | 3 | 2 | 0 | 0 | 3 | 1.6 |
| Gold in hoards at the end | 6160 | 4916 | 0 | 570 | 3835 | 788 | 1827 | 1884 | 2081 | 8448 | 3050.9 |
| **Raids** | | | | | | | | | | | |
| Raids | 21 | 18 | 0 | 2 | 9 | 6 | 5 | 5 | 8 | 25 | 9.9 |
| Raids: Repelled | 4 | 4 | 0 | 0 | 2 | 2 | 1 | 0 | 2 | 3 | 1.8 |
| Raids: Looted | 11 | 5 | 0 | 0 | 2 | 3 | 2 | 2 | 3 | 12 | 4 |
| Raids: Burned | 5 | 7 | 0 | 1 | 5 | 0 | 2 | 2 | 2 | 9 | 3.3 |
| Raids: RaiderSlain | 1 | 2 | 0 | 1 | 0 | 1 | 0 | 1 | 1 | 1 | 0.8 |
| People killed in raids | 1450 | 1909 | 0 | 242 | 1281 | 169 | 480 | 464 | 574 | 2173 | 874.2 |
| **Hunts** | | | | | | | | | | | |
| Hunts (fights at a lair) | 4 | 1 | 1 | 0 | 6 | 0 | 2 | 0 | 1 | 1 | 1.6 |
| Hunts: MonsterSlain | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Hunts: MonsterWounded | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Hunts: PartyDrivenOff | 4 | 1 | 1 | 0 | 6 | 0 | 2 | 0 | 1 | 1 | 1.6 |
| Hunters' party members killed | 39 | 12 | 6 | 0 | 30 | 0 | 5 | 0 | 11 | 2 | 10.5 |
| Monster grudges (ever) | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| **Tales** | | | | | | | | | | | |
| Events that became tales (ever) | 6 | 9 | 0 | 2 | 5 | 1 | 2 | 3 | 3 | 10 | 4.1 |
| Tales still told at the end | 6 | 9 | 0 | 2 | 5 | 1 | 2 | 3 | 3 | 10 | 4.1 |
| Still told: Recent | 3 | 3 | 0 | 0 | 5 | 0 | 1 | 0 | 0 | 7 | 1.9 |
| Still told: Legend | 3 | 6 | 0 | 2 | 0 | 1 | 1 | 3 | 3 | 3 | 2.2 |
| Still told: Myth | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Mean settlements telling a tale | 123.7 | 113 | 0 | 116 | 95.8 | 132 | 78.5 | 93 | 107 | 130.6 | 99 |
| Most retellings of a tale | 19 | 15 | 0 | 16 | 16 | 11 | 13 | 12 | 13 | 17 | 13.2 |
| Mean growth of numbers, all tellings (x) | 3.3 | 3 | 0 | 2.5 | 3.1 | 2.4 | 2.1 | 2.2 | 2.6 | 3.2 | 2.4 |
| Largest growth of numbers (x) | 22.9 | 17.7 | 0 | 14.4 | 19.2 | 7.1 | 8.9 | 9.1 | 10.4 | 21.5 | 13.1 |

## What stands out

- **Dragons are legendary, as intended.** About 2.4 dragons per world, and
  about 10 raids per world over 200 years of peoples, but the spread is wide:
  seed 3 has no raids at all, seed 10 has 25. Roughly 4 in 10 raids loot,
  3 in 10 burn, 2 in 10 are repelled and 1 in 12 ends with the dragon slain by
  the town.
- **Dragons die to towns, not to hunters.** In ten seeds, 8 dragons are slain
  defending towns and none by hunting parties. Hunts are rare (1.6 per world)
  and all have failed: a party of about 20 has about a 4% chance against a
  healthy dragon. The maintainer decided on 2026-12-13 to keep slayings by hunters
  rare for now.
- **Hunters rarely survive to be remembered.** No dragon ended up with a
  grudge against a hunter, because the hunter (who dies at twice the party's
  death rate) died in every failed hunt so far.
- **Ruins never happen.** No settlement is abandoned, by starvation or by a
  raid: a burning kills 40–70% of the people, and towns are rarely small
  enough to drop below 10. Famine is almost absent (one in ten seeds).
- **Raids are the main source of grudges and violent deaths:** about 24
  grudges and 13 named people killed per world, against about 845 deaths of
  old age.
- **Tales travel everywhere, and fast.** About 4 events per world become
  tales (burnings and slayings), and every one is still told at the end, in
  almost every settlement, including those of the other people: explorers
  who reach a town of another people swap news there. Great news crosses the
  whole map within a few years, because news moves 2 facts a link a month and
  tales are the most interesting news. No tale is a myth yet: the peoples
  live only 200 years, so the oldest tale is under 200 years old.
- **Tales grow a lot.** On average a telling's numbers are 2.4 times the
  truth, and the farthest copies (13 to 19 retellings) tell 7 to 23 times the
  truth: each retelling grows them by 15% on average, which compounds.
- **Towns trade and move little:** about 2 trade links per settlement, about
  485 trading visits and 29 moves of home per world.

## Change history

| Date | Change | Effect |
| --- | --- | --- |
| 2026-12-13 | First measurement, after step 10 (hunts) | Baseline |
| 2026-12-16 | Tale drift; two new rows on how much tales' numbers grow | Nothing else changed: the drift dice are a separate stream |
| 2026-12-13 | Tales, legends and myths (first part, no drift); new rows under Tales | Nothing else changed: tales do not affect the simulation, and the same seeds give the same histories |
