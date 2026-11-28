<!-- Round 88q: this text belongs at the end of Docs/STATUS.md (after the round 88p section). The agent may not write
     Docs/. -->

## Round 88q: a blow on a gun, the look fixed (2026-11-26, late evening)

Not committed. View only: no logic, no data, no balance. All work in the stage, copied back once at the end. The
curator's review of `Logs/r88p/strike_sheet.png` named four faults; each was traced, fixed and looked at again.

### 1. The body keeps its own colours during a wind-up

- **Cause, two things together.** `CreatureModel.SetGlow` scaled the whole emission map up to 4.5 times, and a
  Cragback's map is not only cracks: it carries wide dim gradients over the plates and one filled slab, so at 2-4 times
  the plates themselves glowed. On top of that `EnemyView` laid the strike colour over the whole surface
  (`SetOverlay`, 10 %), which on a dark body is a visible gold film. Its look at rest was never the fault (dark rock,
  orange cracks, as in `Logs/r88o/cragback_zoom.png`).
- **Fix.** `Game/UnitLit` has a new float `_EmissionHeat` (0 at rest): it multiplies the emission only where the
  emission map is near its full brightness (`HEAT_FROM` 0.6 to `HEAT_FULL` 0.95 of the map's peak), so the cores of
  cracks and veins burn brighter and the dim spill and the albedo stay as they are. `CreatureModel.SetHeat` sets it;
  `EnemyView` calls it with `brace.Glow x StrikeHeat` (2.2, so the cores reach about 3 times at the blow). The tint
  over the body is gone altogether. `SetGlow` is left to the corpse fade.
- It is one code path for every creature that strikes, so the Skyray's pale wash went with it.

### 2. A slam's shock runs to the gun

- The expanding ring (the range band scaled to the creature-gun distance around the creature) is gone. A slam now
  sends a short broken arc along the ground from its feet to the gun, with a jagged glowing crack behind it
  (`GlowDecal.ShockFrontMaterial`, `FissureMaterial`: two procedural textures, two shared additive materials, each
  card coloured through a property block). It leaves 0.16 s before the blow, is at the gun when the blow lands, swells
  a little there and fades in 0.3 s. It never passes the gun; the arc is at most 0.7 of the distance wide.

### 3. A lash's spit

- A creature's own glob or splinter (`EnemyBoltView.Lob` without the shell) draws a thin streak in the beam profile
  (`LineKit.UseBeam`: bright core, soft edge), 0.12 wide, in its strike colour, deeper towards the tail, instead of
  the lit transparent ribbon 0.22 wide that bleached to yellow-white. A boss's volley bolts (with the shell) keep
  their old wake.

### 4. The red ring around the Crystal Warlord

- It is `BossAuraView`, the ground mark every level boss wears since round 88a (thinned in 88c: one dull-red ring and
  two chevrons that point the way it walks). It is there all the time, not only in a wind-up, and it is not a
  telegraph. The only telegraph is the rose mark under the gun. Nothing changed.

### 5. The other creatures that strike

- Looked at near rest and at 93 % of the wind-up (`Logs/r88q/others_1.png`, `others_2.png`, `others_3.png`):
  Bulwark, Stinger, Pack Alpha, Acid Empress, Slime Monarch, the seven bats, Sky Sovereign, Storm Matriarch. None
  washes out; each keeps its body colours and only its veins or cracks are brighter. Several of these stills are
  cluttered (the corpse and death burst of the creature shot before, a gate the flying bosses broke), so the Slime
  Monarch and the Storm Matriarch are judged through smoke.

### Stills (stage, 1920x1080, `Logs/r88q/`)

- `strike_sheet.png`: six frames each of Cragback, Skyray, Shardback, Crystal Warlord. `rest_main.png` and
  `crag_rest_vs_blow.png`: near rest. `crag_zoom.png`, `skyray_zoom.png`: enlarged.
- Cragback: dark plates with orange cracks from the first frame to the last; at the blow the cracks are brighter and
  a few nodules white-hot, the plates still dark. The crack runs from its feet across the road to the gun in three
  frames and is a thin fading line one frame after the blow.
- Skyray: purple-blue wings with its own pale stripes in every frame; a thin green streak with a yellow-green head
  arcs to the gun. The head is more yellow than green at its brightest.
- Shardback: unchanged body; its splinter is now a thin rose streak with a white head (thinner than in 88p).
- Crystal Warlord: dark body, green veins, its own blade; the boss ring and the rose mark as described above.
- Not judged: motion, the Low profile, the gameplay zoom (the stills are closer than play).

### Open

1. A boss's volley bolts still draw the wide pale wake of round 88c (seen on the Storm Matriarch at 93 %): the same
   kind of band the curator disliked on the Skyray. Not touched, because it is the boss's own volley and was not in
   the list.
2. The rest stills of the probe show a freshly spawned creature only from about ten frames on; a true first-frame
   rest still needs the probe to wait for the model.

### Checks

- Compile clean in the stage. EditMode, targeted: Round88pTests 7/7, Round88oTests 7/7, CreatureArtTests 32/32,
  MarkerArtTests 11/11, VfxArtTests 7/7, BossFxArtTests 7/7, ParticleMaterialTests 5/5, AudioTests 3/3,
  AudioContentTests 5/5, EnemyBehaviourTests 19/19. No full suite, no PlayMode test.

### Files

Changed: `Art/Shaders/UnitLit.shader`, `Scripts/Core/GlowDecal.cs`, `Scripts/Enemies/CreatureModel.cs`,
`EnemyView.cs`, `EnemyBraceView.cs`, `EnemyBoltView.cs`. New: `Tools/PlayTest/r88q_status_section.md`.
