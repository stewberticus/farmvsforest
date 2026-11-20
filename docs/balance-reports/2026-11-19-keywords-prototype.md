# Interaction keywords prototype (2026-11-19)

Alexander asked for interaction that works the same against all four teams. Prototype: four shared keywords, each team
gets its own card for each (see `Core/Content/KeywordCards.cs`). Everything is off by default
(`MatchConfig.keywordCopies = 0`).

| Keyword | Rule | Cost |
| --- | --- | --- |
| Sleepy | Enemy cards touching it skip their effects every other round (`sleepyEvery`). | 2 basic |
| Fence | Enemies can't build on empty squares touching it. | 1 basic |
| Nosy | Every day, gain 1 basic resource per enemy card touching it. | 2 basic |
| Friendly | Every card touching it, anyone's, fires its day/night effects twice (`friendlyExtraFires`). | 3 basic |

Options tried: `keywordReach` (1 = touching, 2 = two steps), `keywordPlaceAnywhere` (keyword cards may go next to any
card, not just your own), `keywordSet` (only some keywords).

## Results (greedy bots, 300 games per matchup, 9x9)

| Setup | Keyword plays per game (next to an enemy) | Lead changes per game | Last lead change | Dark Forest win rate | Mean rounds |
| --- | --- | --- | --- | --- | --- |
| Off (today) | 0 | 0.6 to 1.0 | 29 to 49% | 50 to 51% | 19.8 to 20.5 |
| 1 copy, touching | 0.9 to 1.5 (0.0 to 0.2) | 0.5 to 1.0 | 24 to 49% | 56 to 63% | 20.6 to 21.6 |
| 1 copy, reach 2 | 1.3 to 2.0 (0.1 to 0.5) | 0.5 to 1.0 | 24 to 50% | 61 to 63% | 19.7 to 21.1 |
| 1 copy, place anywhere | 1.4 to 2.3 (0.9 to 1.5) | 0.6 to 1.0 | 29 to 54% | 59 to 67% | 20.8 to 21.9 |
| 3 copies, place anywhere | 4.9 to 8.1 (3.2 to 5.4) | 0.6 to 1.0 | 26 to 49% | 68 to 76% | 22.4 to 25.3 |

## What it shows

* Touching-only keywords almost never meet an enemy: teams touch late, so the cards get used on your own side.
* "Place anywhere" fixes that: with 3 copies, 3 to 5 keyword cards a game land next to the other team.
* But lead changes and how late the game is decided don't move at all. Slowing effects slow both players about
  equally, so the race order stays the same; games just get longer.
* Dark Forest gains 6 to 25 points in every setup, even with only Friendly or only Fence. Not yet understood; likely
  that it plays after both day turns and its Bats are both its basic resource and Ghoul food.

Takeaway: the keywords work as a clean, universal rule set, but symmetric "slow them down" interaction doesn't create
comebacks. For lead changes, interaction needs to be aimed at whoever is ahead, or reward the player behind.
