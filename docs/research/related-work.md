# Related work: agents that share a cable

First search, 2026-12-29, to find inspiration before step 4. It is not the literature review
([step 9](../backlog.md#step-9-literature-and-final-questions)). For papers, only the **abstract** was
read unless noted: read them in full before citing.

## Bottom line

- The setting is well known: electric cars and a street transformer are a standard example for
  games, auctions and multi-agent simulation.
- This first search found **no study that compares selfish behaviour, an auction and a price
  negotiation on the same homes, including messages, failures and lying**. That may still exist; a
  first search can't rule it out.
- Theory gives us something to check our simulation against: in several charging games, selfish agents
  get close to the ideal as their number grows.

## Closest work

| Work | What it does | What we can use |
|---|---|---|
| Christensen, Jørgensen & Ma (2024), [decentralised](https://arxiv.org/abs/2408.10790) and [centralised](https://arxiv.org/abs/2408.10773) charging | Multi-agent simulation of 126 Danish homes with electric cars; reacting to real-time prices overloads the grid earlier than ordinary charging | The closest match in setting. Simple rules such as "earliest deadline first" as an extra comparison |
| Christensen, Jørgensen & Ma (2025), [laxity-based aggregator](https://arxiv.org/abs/2504.17575) | A coordinator shifts charging with a simple urgency rule and removes all overloads of a 400 kVA transformer | "Laxity" (how long a car can still wait) as a simple way to bid |
| Beaude, Lasaulce & Hennebel (2015), [Charging games](https://arxiv.org/abs/1509.07349) | Cars behind one residential transformer choose when to start charging, as a potential game | The model for our selfish agents |
| Paccagnan, Parise & Lygeros (2018), [Efficiency of Nash equilibria](https://arxiv.org/abs/1803.02583) | Price of anarchy in charging games; for some price functions it approaches 1 as the number of cars grows | A theoretical result to compare ours with |
| Gerding et al. (2011), [Online mechanism design for electric vehicle charging](https://research.tue.nl/p/en/research-outputs/online-mechanism-design-for-electric-vehicle-charging), AAMAS | An auction in which telling the truth is the best strategy (search result only, paper not read) | The honesty question |
| [Auction for charging capacity between fleets](https://aamas.csc.liv.ac.uk/Proceedings/aamas2025/pdfs/p2759.pdf), AAMAS 2025 | Compares an auction with no coordination (search result only, paper not read) | Auction design |
| Kok et al. (2012), [PowerMatcher field experiences](https://flexiblepower.github.io/download/PES2012_Kok_et_al_PM_Achievements_Preprint.pdf) | Device agents bid to an auctioneer; tried in about 22 real homes in Groningen (search result only) | Bids as demand curves, and scalability tests |
| Nimalsiri & Ratnam (2023), [charging despite communication failures](https://arxiv.org/abs/2310.10949) | Cars coordinate with their neighbours and tolerate lost messages | The robustness question |
| Qin et al. (2025), [Resilient charging infrastructure](https://arxiv.org/abs/2511.20943) | Decentralised coordination with station outages and hostile cars | How to set up failure and lying experiments |

## Open-source projects

For ideas, not to build on: they appear to be Python projects, and ours is ActressMAS on .NET.

| Project | What it is | Licence | Worth a look for |
|---|---|---|---|
| [EV2Gym](https://github.com/StavrosOrf/EV2Gym) | Simulator for charging many cars, with a power limit per transformer | MIT | How it models cars and limits |
| [Grid Singularity gsy-e](https://github.com/gridsingularity/gsy-e) | Simulates energy marketplaces; a separate web map belongs to it | AGPL-3.0 | The dashboard: homes on a map |
| [lemlab](https://github.com/tum-ewk/lemlab) | Agent-based local energy markets; no longer developed, successor HAMLET | GPL-3.0 | Structure of market agents |
| [MARLEM (Oxford)](https://github.com/PSALOxford/MARLEM) | Learning agents in local energy markets | Apache-2.0 | Only if we add learning agents |

Look at ideas freely, but don't copy code: AGPL and GPL would put conditions on ours.
