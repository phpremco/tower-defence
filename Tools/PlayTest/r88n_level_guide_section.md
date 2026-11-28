<!-- Round 88n: for Docs/LEVEL_GUIDE.md, "Forward defence and defence in depth" (replaces the "Flight routes ... NOT BUILT"
     bullet of r88m_level_guide_section.md). -->

## Round 88n additions

- **Flight routes on a map of fronts are written, not drawn** (`ForwardDefenceSpec.NorthAirVia` / `SouthAirVia`: the
  cells a route flies over between its corner of the map and the base). The rule, held by
  `LayoutChecks.CheckFlightRoutes` for every level that writes its routes:
  1. every route crosses a gate group's kill zone (within `KillZoneReach` 4 cells of one of its gates), and the two
     routes cross different groups;
  2. no ground a gun can stand on (open ground, the second line's cells, the spots before the base) covers both routes
     before the ring round the base (`BaseRing` 4 cells; a sky gun reaches `SkyGunReach` 5.5 cells, 10 % more from
     high ground). Inside the ring every route ends at the base, so that part is the base's own to answer.
  In practice: the north route flies the length of the long road's front, over its gates, then along the east edge
  down to the base; the south route follows the track over its gates and comes up the east edge. The two last legs
  are a straight north-south line through the base, so the block south of the stretch covers the south route only
  and the two spots north of the road reach neither route before the ring.
- **The script names the front under each route** (`WaveScriptSpec.AirRouteFronts`, north then south; `Round88nTests`
  holds it to the layout and the level asset). With it the raids are positional (`WaveGrammarRules.RaidLean`).
- **Writing or moving a route is a data-only change**: `stage.sh run ApplyRound88n.cs ApplyRound88n.Run` writes the
  flying paths of every level that authors them from the layout attempt the level was written from, and refuses a
  level whose roads or gates no longer match its spec. No relayout, no terrain bake. The terrain's bake hash reads
  every path, so the next full generator run bakes those levels' ground again (the same pictures).
- **The arena copies keep the routes they were copied with** (a boss fight has no raid).
