using System.Collections.Generic;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The continent bosses (Docs/BOSSES.md): their boss data (phases, signature, climbing, diving, Codex text), their
    /// creature data with art and voice, their Codex rows, and the developer boss arena. Only Gravemaw is placed (in the
    /// arena, until the Crystal Plains finale exists); the other five are written so the Codex can describe them once
    /// they are met.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string BossFolder = DataRoot + "/Enemies/Bosses";
        private const string ArenaPath = DataRoot + "/Levels/BossArena.asset";

        // The arena level: Shard Ridge has quicksand for the burrow shortcut, solid rock formations to climb and two gates.
        private const string ArenaLevel = "Level_C1_03";
        private const int ArenaDifficulty = 1;

        // The signatures that run (all six since round 4c).
        private static readonly BossSignature[] Fightable =
        {
            BossSignature.Burrow, BossSignature.HuntTheCold, BossSignature.GateBreaker, BossSignature.Overgrowth, BossSignature.Splitting, BossSignature.Recognition,
        };

        // No Crystal Plains level has lava, ice or bog yet, so the bosses that need them are fought on a copy of a level whose
        // pools are turned into their liquid; the Shattered gets a copy of Fault Line (two roads, two flight paths) with a
        // sealed ruin gate as its boss entrance (arena only; the campaign never sees these copies).
        private static readonly (string Boss, string Source, string Id, string Name, TerrainKind[] From, TerrainKind To, bool Ruins)[] ArenaLevels =
        {
            ("CinderMatriarch", "Level_C1_06", "Arena_Lava", "Crysium Vein, molten", new[] { TerrainKind.Water }, TerrainKind.Lava, false),
            ("FrostWarden", "Level_C1_05", "Arena_Ice", "Quartz Flats, frozen", new[] { TerrainKind.Water }, TerrainKind.Ice, false),
            ("Rotbloom", "Level_C1_02", "Arena_Bog", "Glass Meadows, rotting", new[] { TerrainKind.Water }, TerrainKind.Bog, false),
            ("Shattered", "Level_C1_04", "Arena_Ruins", "Fault Line, the old ruins", new TerrainKind[0], TerrainKind.Ground, true),
        };

        // Rotbloom's roots spread over the waves before it: in the arena three short escort waves come first.
        private static readonly Dictionary<string, int> ArenaLeadWaves = new Dictionary<string, int> { { "Rotbloom", 3 } };

        private const string ArenaLevelFolder = DataRoot + "/Levels/Arena";

        // Where the sealed ruin gate's entrance lies: a straight walk of about this many cells (at most RuinLegMax) towards the
        // camera onto the road, joining it near this share of the main road's corners, clear of the field's sides and a cell
        // off the road. A cell's walk counts this much per cell it differs from RuinLegCells against its join distance.
        private const int RuinLegCells = 2;
        private const int RuinLegMax = 4;
        private const float RuinLegWeight = 0.5f;
        private const float RuinRoadShare = 0.12f;
        private const int RuinEdgeCells = 2;
        private const int RuinRoadMargin = 1;
        private const string BossFxArtPath = DataRoot + "/Vfx/BossFxArt.asset";
        // The Shattered's own Easy health factor (round 58, Tools/PlayTest/r58_finale_factors.sh): the smallest of the trials
        // that brings the Easy finale probe back to x1.80 (x1.1 changed nothing, x1.2 to x1.28 held x1.88, x1.3 holds x1.80): the
        // escorts scale with the probe's multiple but not with this factor, so the boss alone needs more than the 9% the ratio says.
        private const float ShatteredEasyHealth = 1.3f;

        private sealed class BossSpec
        {
            public string Id;
            public Creature Creature;
            public BossPhase[] Phases;
            public BossSignature Signature;
            public BossArrival Arrival;
            public PoolKinds Pools;
            public GateBehaviour Gates = GateBehaviour.Climb;

            // What a gate takes of its weight and blows, and whether walkers climb over a gate it stands on (ClimbPower's defaults).
            public float GateDamageShare = 1f;
            public bool WalkersFollowOverGates = true;
            public Color WakeGlow = new Color(1f, 0.35f, 0.6f, 0.8f);
            public string ArmourPart = string.Empty;

            // Half its body width in world units, legs included (the model's width at the titans' scale of 0.8).
            public float BodyHalfWidth = 1.1f;

            // Towers within this many world units of each other count as one cluster for a spore volley. Cells are 1 m and a
            // defence usually stands 2.7 to 3.2 m apart (a tower and its neighbours, diagonals included): at 2.6 nearly every
            // tower was a cluster of one and a volley hit one pad. At 3.5 the fullest cluster of a normal defence holds 3 to 5
            // towers, so a volley draws its 3 pods; the quarter cap (BossDefinition.MaxFieldShare) still limits small defences.
            public float ClusterRadius = 3.5f;

            // The victory panel waits for its death clip (the Sealed One's white Release) when true.
            public bool HoldResultForDeath;

            // Its own health factor per difficulty on top of the profile's boss share (BossDefinition.HealthOn); none listed is 1.
            public BossDifficultyHealth[] DifficultyHealth = new BossDifficultyHealth[0];

            // S5 P2 (ruling 178), a Burrow signature only: cells ahead it surfaces at the least, and the share of its whole
            // bar that breaks a weak-point window. The class defaults of BurrowPower are 6 and 0.04.
            public float BurrowMinAhead = 6f;
            public float BurrowWindowBreakShare = 0.04f;

            // Round B9 (ruling 193), a Burrow signature only: the share of a gun's full health its throw costs (class default 0.4).
            public float BurrowThrowHealthShare = 0.4f;

            // Ruling 196, a Burrow signature whose arrival is the start of its road: the cells into it where it breaks out (class default 3).
            public float BurrowEntranceRoadCells = 3f;

            // The packs that come in while it lives, per difficulty (round B9); none for most.
            public SupportSpec[] Support = new SupportSpec[0];

            // Round C2-F9: the share of its bar that ends its raid on a difficulty, where it differs from the class default.
            public DifficultyShare[] RaidShareOn = new DifficultyShare[0];

            // Round C2-F9, a HuntTheCold signature only: the phase from which it lays eggs, how many clutches, how far apart.
            public int BroodPhase = 1;
            public int Clutches = 2;
            public float ClutchInterval = 30f;

            // Round C2-F9: each rise out of a pool is one held scene ending with its roar.
            public bool HeldRise;

            // Remco 2026-11-09 (round 29): the finale player beat every boss at 5-15x its health, so each carries timed powers on
            // top of its signature: a ward that turns every hit away for a few seconds (telegraphed by the ability view), escorts
            // sent out of its body down the rest of its road to keep the turrets busy, and for the plated ones an armour pool
            // (Creature.Armor) that heavy fire must strip first. The ledger reads them through EnemyStats (BalanceLedger.AddPowers).
            public float WardSeconds;
            public float WardInterval = 18f;
            public string SummonMinion = string.Empty;
            public int SummonCount;
            public float SummonInterval = 20f;
            public string SignatureText;
            public string TelegraphText;
            public string CounterText;
            public VoiceSpec Voice;
        }

        // Health (round 29, 2026-11-09, Docs/BALANCE.md "Round 29"): the finale probe on the clones sets it (the `finale` stage,
        // Medium's holding multiple x the hold share 0.85) with the timed powers below in place; these numbers mirror the assets.
        // Earlier (2026-11-05, Docs/BALANCE.md "Continent bosses as played"): set at each boss's continent finale (level 20,
        // the roadmap's loadout, Medium money). The ledger's human lens keeps every boss alone under the hero cap
        // (ContinentFinaleTests); the finale probe on its arena field (a plain builder: level-1 guns spread along the road, no
        // upgrades, no hero play) set the numbers: it just beats Gravemaw, Rotbloom, the Warden and the Shattered, and beats the
        // Matriarch only when it plays her counter (no cold tower on the road), so a competent player has a margin.
        private static IEnumerable<BossSpec> ContinentBosses()
        {
            yield return new BossSpec
            {
                Id = "Gravemaw",
                Creature = new Creature
                {
                    Id = "Gravemaw", Description = "The planet's digging maw: it answers the colony's drill with a drill of its own.",
                    Layer = TargetLayers.Ground, Health = 43250f, Armor = 1200f, Speed = 0.55f, BaseDamage = 25, Boss = true,
                    // S5 P2 (ruling 178): its blows on the guns beside its road (two a stop, WalkerStrikes).
                    Attack = AttackStyle.Bite, AttackDamage = GravemawGunBlow, BlockadeDamage = 110f, AttackRange = 2.5f, AttackInterval = 1.4f,
                    Color = new Color(0.55f, 0.2f, 0.4f), Eyes = new Color(1f, 0.45f, 0.75f), Accent = new Color(1f, 0.4f, 0.8f), Blood = new Color(1f, 0.45f, 0.7f),
                    Scale = 0.8f, Shape = EnemyShape.None, Death = DeathStyle.Collapse,
                },
                Phases = new[] { new BossPhase("Surface", 1f), new BossPhase("Burrow", 0.75f), new BossPhase("Deep burrow", 0.5f), new BossPhase("Enraged", 0.25f) },
                Signature = BossSignature.Burrow,
                BurrowMinAhead = GravemawMinAhead,
                BurrowWindowBreakShare = GravemawWindowBreakShare,
                BurrowThrowHealthShare = GravemawThrowHealthShare,
                BurrowEntranceRoadCells = GravemawEntranceRoadCells,
                GateDamageShare = GravemawGateDamageShare,
                WalkersFollowOverGates = GravemawWalkersFollowOverGates,
                Support = GravemawSupport(),
                // Ruling 196: it breaks out at the start of its road; the colony rig stays standing.
                Arrival = BossArrival.Rift,
                Pools = PoolKinds.Quicksand | PoolKinds.Water | PoolKinds.Bog,
                // Round 30 (Remco): Gravemaw is the long health bar; its escorts come at a fixed, safe rate well off the cliff the
                // round-29 probe found (a call every 22 s lost Medium, every 30 s held), so they are never the deciding threat.
                SummonMinion = "Skitter", SummonCount = 5, SummonInterval = 30f,
                SignatureText = "Rock plates cover it: heavy fire must strip the armour before anything reaches the body, and now and then Skitters pour out of its flanks. At three quarters, half and a quarter of its health it dives under the ground. A crack line runs round your towers to the tower that hurt it most; it breaks out beside it and throws that tower. The tower lands tilted, loses 40% of its health and stays silent for a few seconds, but it is not destroyed. It takes quicksand as a shortcut, climbs over rocks and onto gates, and can hide in a pool for a few seconds.",
                TelegraphText = "The crack glows warm orange and runs ahead of it, the ground rumbles louder as it comes up, and the tower it is after gets a pulsing red ring three seconds before it breaks out.",
                CounterText = "Spread your damage over several towers, so no single tower draws it. Sell or move the ringed tower in time, or put a mine on the crack line: a mine that goes off while it burrows leaves it stunned on the surface. Below a quarter it moves faster and its cracks send up Skitters.",
                Voice = new VoiceSpec { Enemy = "Gravemaw", Move = "Bosses/Scorpion/scorpion_walk_loop_boss", Screech = "Bosses/Scorpion/scorpion_screech_boss", Growl = "Bosses/Scorpion/scorpion_screech_boss", Roar = "Bosses/Special/gravemaw_roar", Pulse = EnvironmentFolder + "earthquake" },
            };
            yield return new BossSpec
            {
                Id = "CinderMatriarch",
                Creature = Titan("CinderMatriarch", "The queen of the lava, and she hates the cold.", 10400f, 1800f, 0.4f, new Color(0.8f, 0.25f, 0.08f), new Color(1f, 0.6f, 0.2f)),
                Phases = new[] { new BossPhase("Hunting", 1f), new BossPhase("Enraged", 0.5f) },
                Signature = BossSignature.HuntTheCold,
                Arrival = BossArrival.Pool,
                Pools = PoolKinds.Lava,
                WakeGlow = new Color(1f, 0.45f, 0.1f, 0.9f),
                BodyHalfWidth = 1.8f,
                // Round C2-F9: a kinder raid on Easy and Medium. Gates take her in full (the Gravemaw's softer gate is his alone, ruling 215).
                RaidShareOn = MatriarchRaidShares,
                BroodPhase = MatriarchBroodPhase,
                Clutches = MatriarchClutches,
                ClutchInterval = MatriarchClutchInterval,
                HeldRise = true,
                WardSeconds = 5f, WardInterval = 16f,
                SummonMinion = "FireLarva", SummonCount = 4, SummonInterval = 20f,
                SignatureText = MatriarchSignatureText,
                TelegraphText = MatriarchTelegraphText,
                CounterText = MatriarchCounterText,
                Voice = new VoiceSpec { Enemy = "CinderMatriarch", Move = "Bosses/Ant/ant_walk_loop_boss", Screech = "Bosses/Ant/ant_screech_boss", Growl = "Bosses/Ant/ant_screech_boss", Roar = MatriarchRoar },
            };
            yield return new BossSpec
            {
                Id = "FrostWarden",
                // Its ice armour is the mechanic (a share of each hit lands until it breaks); round 29 adds a frost crust pool on top.
                Creature = Titan("FrostWarden", "A guardian of ice that freezes your defence in place.", 6950f, 1200f, 0.5f, new Color(0.55f, 0.75f, 0.9f), new Color(0.6f, 0.9f, 1f)),
                Phases = new[] { new BossPhase("Armoured", 1f), new BossPhase("Exposed", 0.4f) },
                Signature = BossSignature.GateBreaker,
                Arrival = BossArrival.Pool,
                Pools = PoolKinds.Ice | PoolKinds.Water,
                WakeGlow = new Color(0.55f, 0.85f, 1f, 0.8f),
                BodyHalfWidth = 2.0f,
                ArmourPart = "FrostWarden_IceArmour",
                SummonMinion = "Cragback", SummonCount = 2, SummonInterval = 25f,
                SignatureText = "A frost crust armours it until heavy fire has broken it, and it calls Cragbacks out of the frost around it as it walks. Every gate it reaches it breathes into an ice block: the gate keeps standing but holds its fire for eight seconds. It climbs onto the block, and the creatures behind it follow over, then it breaks down through it and the gate is a wreck you can rebuild. Each gate it breaks makes it angrier and faster. Its ice armour lets only half of every hit through; below 40% of its health the armour bursts off and it runs.",
                TelegraphText = "It breaks out of a frozen lake. Frost creeps over the ground in front of it, the gate it heads for gets a blue haze and the ice cracks, and icicles grow on its back as its rage rises.",
                CounterText = "Do not lean on gates: spread towers along the long road. A lava ball cracks its ice armour, and for five seconds every hit lands double. Spencer's repair thaws a frozen gate, and the Warden slips off without breaking it.",
                Voice = new VoiceSpec { Enemy = "FrostWarden", Move = "Bosses/IceBeetle/ice_beetle_walk_loop_boss", Screech = "Bosses/IceBeetle/ice_beetle_screech_boss", Growl = "Bosses/IceBeetle/ice_beetle_screech_boss" },
            };
            yield return new BossSpec
            {
                Id = "Rotbloom",
                Creature = Titan("Rotbloom", "A walking flower of rot that makes the map itself hostile.", 27200f, 0f, 0.3f, new Color(0.35f, 0.45f, 0.15f), new Color(0.75f, 1f, 0.3f)),
                Phases = new[] { new BossPhase("Rooted", 1f), new BossPhase("Uprooted", 0.5f) },
                Signature = BossSignature.Overgrowth,
                Arrival = BossArrival.Pool,
                Pools = PoolKinds.Bog,
                WakeGlow = new Color(0.55f, 1f, 0.3f, 0.8f),
                BodyHalfWidth = 1.6f,
                // A rigid round body on short legs cannot drape over a beam (ArtSource README round 33): it rams the gate with
                // its maw instead (Roar, the jaw wide at frame 16).
                Gates = GateBehaviour.Batter,
                WardSeconds = 3f, WardInterval = 20f,
                SummonMinion = "Oozer", SummonCount = 2, SummonInterval = 60f,
                SignatureText = "It closes its petals for three seconds at a time and takes nothing, and now and then Oozers drip out of it onto the road. Every twelve seconds it fires spore pods at the fullest cluster of towers within its reach: three pads at most, and never more than about a quarter of your towers overgrown at once. An overgrown pad cannot be built on, and the tower on it fires at 70% while vines grow over it, until the growth is burned away. Rooted, it creeps along the road on growing roots; below half its health it tears itself out, walks faster and leaves rot behind it. It sinks into the bog and comes up at another bank.",
                TelegraphText = "Roots spread at the bank of a bog over the three waves before it comes, and it grows out of that bog. Before a volley the flower opens its petals with a sweet rising sound, and the target pads glow green two seconds before the pods land.",
                CounterText = "Splash damage (cannon, mortar) that lands on a pad burns it clean, and Spencer's repair burns the vines off the tower it guards. The pods fly: air towers can shoot them down before they land. Do not stack all your towers in one cluster.",
                Voice = new VoiceSpec { Enemy = "Rotbloom", Move = "Bosses/Leech/leech_slime_loop_boss", Screech = "Bosses/Leech/leech_screech_boss", Growl = "Bosses/Leech/leech_screech_boss" },
            };
            yield return new BossSpec
            {
                Id = "Shattered",
                Creature = Titan("Shattered", "A crystal giant that splits apart when it takes damage.", 14100f, 2000f, 0.5f, new Color(0.6f, 0.7f, 0.85f), new Color(0.8f, 0.95f, 1f)),
                Phases = new[] { new BossPhase("Whole", 1f), new BossPhase("Split", 0.66f), new BossPhase("Rejoined", 0.33f) },
                Signature = BossSignature.Splitting,
                Arrival = BossArrival.Ruins,
                Pools = PoolKinds.Water,
                WakeGlow = new Color(0.7f, 0.88f, 1f, 0.8f),
                BodyHalfWidth = 1.4f,
                WardSeconds = 5f, WardInterval = 16f,
                SummonMinion = "ShardCrawler", SummonCount = 3, SummonInterval = 22f,
                // Round 58: the round-55b entrance gave the Easy finale player a little more time on it (the finale probe held
                // x1.96 instead of x1.80); this puts the Easy margin back without touching Medium, Hard or Psycho.
                DifficultyHealth = new[] { new BossDifficultyHealth("Easy", ShatteredEasyHealth) },
                SignatureText = "A crystal lattice shields it: heavy fire strips it first, and every so often the lattice locks for five seconds and turns every hit away; shard crawlers break off it as it walks. At two thirds of its health it bursts into three shards that each take a different route: one runs its own road, one flies the air route and one takes the second road, each with a third of what it had left. At a third the surviving shards pull back together where the one nearest your base stands. Each shard you killed takes 30% off the giant that forms.",
                TelegraphText = "It breaks out of a sealed gate in the old ruins. Near its split point cracks of light pulse on its body, and when it bursts each shard's route lights up briefly.",
                CounterText = "Cover every route: air defence and the second front matter. Kill one shard fast and the rejoined giant is weaker; let them run and it forms closer to your base.",
                Voice = new VoiceSpec { Enemy = "Shattered", Steps = "Bosses/DinoSoldier/dino_soldier_step_boss", StepSpacing = 1f, Screech = "Bosses/DinoSoldier/dino_soldier_death_boss" },
            };
            yield return new BossSpec
            {
                Id = "SealedOne",
                Creature = Titan("SealedOne", "The secret under the planet: its immune system, not an animal.", 31050f, 3500f, 0.25f, new Color(0.85f, 0.85f, 0.95f), Color.white),
                Phases = new[] { new BossPhase("First seal", 1f), new BossPhase("Second seal", 0.75f), new BossPhase("Third seal", 0.5f), new BossPhase("Release", 0.25f) },
                Signature = BossSignature.Recognition,
                Arrival = BossArrival.Rift,
                Pools = PoolKinds.Water | PoolKinds.Quicksand,
                WakeGlow = new Color(0.7f, 0.4f, 1f, 0.9f),
                BodyHalfWidth = 2.4f,
                Gates = GateBehaviour.Besiege,
                WardSeconds = 5f, WardInterval = 18f,
                SummonMinion = "Bulwark", SummonCount = 2, SummonInterval = 30f,
                SignatureText = "Its seal is an armour heavy fire must break, it closes for five seconds at a time and nothing lands, and Bulwarks are pushed out of it to hold your guns. It does not come to you: the ground near the start of the road cracks open and it rises out of the rift. It hauls itself down your road past your whole defence, ploughing a violet furrow behind it, biting through your gates, and climbs onto the base. It learns: the tower type that hurt it most in one phase does half damage in the next. Each phase drains one gate's gun (the gate still blocks) until the phase ends.",
                TelegraphText = "The ground rumbles and violet cracks open near the start of the road before it rises. At each phase change ORA names the dampened weapon, the boss bar shows its icon greyed out, and the sealed crystals at the rift turn that weapon's colour. A violet haze hangs over the drained gate.",
                CounterText = "Build a mix of three or four tower types; a single kind loses half its punch every phase. Do not lean on one gate's gun. Its last breath is a white release.",
                HoldResultForDeath = true,
                Voice = new VoiceSpec { Enemy = "SealedOne", Move = "Bosses/EnergyBall/energy_ball_static_loop_boss", Screech = "Bosses/EnergyBall/energy_ball_death_boss" },
            };
        }

        private static Creature Titan(string id, string description, float health, float armor, float speed, Color body, Color glow) => new Creature
        {
            Id = id, Description = description, Layer = TargetLayers.Ground, Health = health, Armor = armor, Speed = speed, BaseDamage = 25, Boss = true,
            Attack = AttackStyle.Slam, BlockadeDamage = 110f, AttackRange = 2.5f, AttackInterval = 1.4f,
            Color = body, Eyes = glow, Accent = glow, Blood = glow, Scale = 0.8f, Shape = EnemyShape.None, Death = DeathStyle.Collapse,
        };

        /// <summary>The generator step: every continent boss, its Codex row, and the developer boss arena on the campaign.</summary>
        private static void GenerateContinentBosses()
        {
            List<EnemyDefinition> bosses = ApplyContinentBosses();
            AddToCodex(bosses);
            CreateBossArena(bosses);
        }

        /// <summary>Writes the six continent bosses (boss data, creature data, art, voice) and returns their creatures.</summary>
        internal static List<EnemyDefinition> ApplyContinentBosses()
        {
            EnsureFolder(BossFolder);
            var skitter = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Skitter.asset");
            (EnemyDefinition egg, EnemyDefinition larva) = CreateBrood();
            var lavaBall = AssetDatabase.LoadAssetAtPath<Game.PathObjects.PathObjectDefinition>($"{DataRoot}/PathObjects/LavaBall.asset");
            if (lavaBall != null)
            {
                MarkBurning(lavaBall);
            }

            EnemyDefinition pod = CreateSporePod();
            ShardSpec[] shards = CreateShards();
            var made = new List<EnemyDefinition>();
            foreach (BossSpec spec in ContinentBosses())
            {
                BossDefinition boss = CreateBossData(spec, skitter, egg, larva, pod, shards);
                spec.Creature.Abilities = CreatePowers(spec);

                EnemyDefinition enemy = CreateEnemy(spec.Creature);
                var so = new SerializedObject(enemy);
                so.FindProperty("_boss").objectReferenceValue = boss;
                so.FindProperty("_art").objectReferenceValue = Art(spec.Id);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(enemy);
                CreateVoice(spec.Voice);
                made.Add(enemy);
            }

            AssetDatabase.SaveAssets();
            return made;
        }

        // The boss's timed powers as ability assets (round 29): a ward and an escort call, each named after the boss; the
        // escort is a creature of the bestiary by name (the brood larva included, which CreateBrood wrote before this runs).
        private static BossAbilityDefinition[] CreatePowers(BossSpec spec)
        {
            var powers = new List<BossAbilityDefinition>();
            Color color = spec.Creature.Accent;
            if (spec.WardSeconds > 0f)
            {
                powers.Add(CreateAbility($"{spec.Id}Ward", BossAbilityKind.Ward, spec.WardInterval, spec.WardInterval * 0.5f, 0f, 1f, spec.WardSeconds, 1f, null, 1, color));
            }

            if (spec.SummonCount > 0 && !string.IsNullOrEmpty(spec.SummonMinion))
            {
                var minion = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{spec.SummonMinion}.asset");
                if (minion == null)
                {
                    Debug.LogWarning($"Continent boss {spec.Id}: escort creature {spec.SummonMinion} has no asset; the call is skipped.");
                }
                else
                {
                    powers.Add(CreateAbility($"{spec.Id}Call", BossAbilityKind.Spawn, spec.SummonInterval, spec.SummonInterval * 0.5f, 0f, 1f, 1f, 1f, minion, spec.SummonCount, color));
                }
            }

            return powers.ToArray();
        }

        /// <summary>Rebuilds the arena copies that take their map from a campaign level (after a relayout of that level).</summary>
        internal static int RebuildArenaCopiesOf(string sourceLevelName)
        {
            int rebuilt = 0;
            foreach (var arena in ArenaLevels)
            {
                if (arena.Source == sourceLevelName && CreateArenaLevel(arena.Source, arena.Id, arena.Name, arena.From, arena.To, arena.Ruins ? arena.Boss : null, BossPoolsOf(arena.Boss)) != null)
                {
                    rebuilt++;
                }
            }

            return rebuilt;
        }

        // The Cinder Matriarch's brood (Docs/BOSSES.md): the egg she lays in the lava (it lies still, shootable, and hatches
        // unless shot) and the fire larva that crawls out of it, both wearing their round-28 Blender art.
        private static (EnemyDefinition Egg, EnemyDefinition Larva) CreateBrood()
        {
            EnemyDefinition larva = CreateEnemy(new Creature
            {
                Id = "FireLarva", Description = "A fire bug hatched from the Cinder Matriarch's eggs: small, quick and hot.", Layer = TargetLayers.Ground,
                Health = 24f, Speed = 1.3f, BaseDamage = 1, Element = Element.Fire, Attack = AttackStyle.Bite, BlockadeDamage = 4f, AttackRange = 2.5f, AttackInterval = 1f,
                Color = new Color(1f, 0.4f, 0.1f), Eyes = new Color(1f, 0.85f, 0.4f), Accent = new Color(1f, 0.55f, 0.15f), Blood = new Color(1f, 0.6f, 0.2f),
                Scale = 0.45f, Shape = EnemyShape.Skitter, Death = DeathStyle.Shatter,
            });
            EnemyDefinition egg = CreateEnemy(new Creature
            {
                Id = "CinderEgg", Description = "An egg of the Cinder Matriarch in the lava. Shoot it before it hatches.", Layer = TargetLayers.Ground,
                Health = 70f, Speed = 0.1f, BaseDamage = 0, Element = Element.Fire, Attack = AttackStyle.Bite, AttackRange = 0.5f, AttackInterval = 1f,
                Color = new Color(0.5f, 0.15f, 0.05f), Eyes = new Color(1f, 0.55f, 0.15f), Accent = new Color(1f, 0.5f, 0.1f), Blood = new Color(1f, 0.55f, 0.15f),
                Scale = 1f, Shape = EnemyShape.None, Death = DeathStyle.Shatter,
            });
            CreateVoice(new VoiceSpec { Enemy = "FireLarva", DeathVolume = SwarmDeathVolume, DeathInterval = SwarmDeathInterval, Move = "Monsters/Ant/ant_walk_loop", Screech = "Monsters/Ant/ant_screech", Pitch = 1.35f });
            // The egg never walks: its "move" is the lava bubbling round it.
            CreateVoice(new VoiceSpec { Enemy = "CinderEgg", Move = EnvironmentFolder + "lava_bubbling_loop" });
            foreach (EnemyDefinition brood in new[] { larva, egg })
            {
                var so = new SerializedObject(brood);
                so.FindProperty("_art").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{BlenderArtBuilder.ArtDataFolder}/{brood.name}.asset");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(brood);
            }

            return (egg, larva);
        }

        private static ModelArtDefinition Art(string id) => AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{BlenderArtBuilder.ArtDataFolder}/{id}.asset");

        // The length of the art's death clip as the corpse plays it, or zero without one.
        private static float DeathSeconds(string id)
        {
            ModelArtDefinition art = Art(id);
            int death = art != null ? art.IndexOf(ModelClipRole.Death) : -1;
            return death >= 0 ? art.Clips[death].Length : 0f;
        }

        // Rotbloom's spore pod (round 28): a small flyer, so the air towers can shoot it down before it lands on a pad.
        private static EnemyDefinition CreateSporePod()
        {
            EnemyDefinition pod = CreateEnemy(new Creature
            {
                Id = "RotSporePod", Description = "A spore pod Rotbloom fires at your pads. Shoot it down in the air and the pad stays clean.",
                Layer = TargetLayers.Air, Flies = true, Health = 20f, Speed = 1f, BaseDamage = 0, Attack = AttackStyle.Bite, AttackRange = 0.5f, AttackInterval = 1f,
                Color = new Color(0.45f, 0.6f, 0.2f), Eyes = new Color(0.75f, 1f, 0.35f), Accent = new Color(0.6f, 1f, 0.3f), Blood = new Color(0.6f, 1f, 0.35f),
                Scale = 1.5f, Shape = EnemyShape.None, Death = DeathStyle.Shatter,
            });
            CreateVoice(new VoiceSpec { Enemy = "RotSporePod", DeathVolume = SwarmDeathVolume, DeathInterval = SwarmDeathInterval, Move = "Monsters/Flying/wings_flapping_loop", Pitch = 1.6f });
            Wear(pod, "RotSporePod");
            return pod;
        }

        // The Shattered's three shards (round 28): the crawler keeps its road, the runner takes the second road, the flyer the air.
        // Their health is set at the split (a third of what the giant had left); the data value only prices them.
        private static ShardSpec[] CreateShards()
        {
            var crystal = new Color(0.6f, 0.75f, 0.95f);
            var glow = new Color(0.8f, 0.95f, 1f);
            EnemyDefinition crawler = CreateEnemy(new Creature
            {
                Id = "ShardCrawler", Description = "A shard of the Shattered on six legs: it keeps to the giant's road.", Layer = TargetLayers.Ground,
                Health = 300f, Speed = 0.6f, BaseDamage = 8, Attack = AttackStyle.Slam, BlockadeDamage = 40f, AttackRange = 2f, AttackInterval = 1.2f,
                Color = crystal, Eyes = glow, Accent = glow, Blood = glow, Scale = 0.8f, Shape = EnemyShape.None, Death = DeathStyle.Shatter,
            });
            EnemyDefinition runner = CreateEnemy(new Creature
            {
                Id = "ShardRunner", Description = "A shard of the Shattered on two long legs: it runs the second road.", Layer = TargetLayers.Ground,
                Health = 300f, Speed = 0.9f, BaseDamage = 8, Attack = AttackStyle.Slam, BlockadeDamage = 40f, AttackRange = 2f, AttackInterval = 1.2f,
                Color = crystal, Eyes = glow, Accent = glow, Blood = glow, Scale = 0.8f, Shape = EnemyShape.None, Death = DeathStyle.Shatter,
            });
            EnemyDefinition flyer = CreateEnemy(new Creature
            {
                Id = "ShardFlyer", Description = "A shard of the Shattered on crystal wings: it takes the air route.", Layer = TargetLayers.Air, Flies = true,
                Health = 300f, Speed = 0.8f, BaseDamage = 8, Attack = AttackStyle.Bite, AttackRange = 1f, AttackInterval = 1.2f,
                Color = crystal, Eyes = glow, Accent = glow, Blood = glow, Scale = 0.8f, Shape = EnemyShape.None, Death = DeathStyle.Shatter,
            });
            CreateVoice(new VoiceSpec { Enemy = "ShardCrawler", Move = "Monsters/Ant/ant_walk_loop", Screech = "Monsters/DinoSoldier/dino_soldier_death", Pitch = 0.8f });
            CreateVoice(new VoiceSpec { Enemy = "ShardRunner", Steps = "Monsters/DinoSoldier/dino_soldier_step", StepSpacing = 1.2f, Screech = "Monsters/DinoSoldier/dino_soldier_death" });
            CreateVoice(new VoiceSpec { Enemy = "ShardFlyer", Move = "Monsters/Flying/large_wings_flapping_loop", Screech = "Monsters/DinoSoldier/dino_soldier_death", Pitch = 1.2f });
            foreach (EnemyDefinition shard in new[] { crawler, runner, flyer })
            {
                Wear(shard, shard.name);
            }

            // Offsets and spires from the Shattered report's round-28 Split and Rejoin blocks.
            return new[]
            {
                new ShardSpec(crawler, ShardRoute.OwnRoad, new Vector3(-1.6f, 0f, -1.8f), "Core_Land"),
                new ShardSpec(runner, ShardRoute.OtherRoad, new Vector3(1.6f, 0f, 2.2f), "Core_Road"),
                new ShardSpec(flyer, ShardRoute.Air, new Vector3(0f, 3.2f, -0.4f), "Core_Air"),
            };
        }

        private static void Wear(EnemyDefinition enemy, string art)
        {
            var so = new SerializedObject(enemy);
            so.FindProperty("_art").objectReferenceValue = Art(art);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);
        }

        private static void WriteOvergrowth(SerializedObject so, EnemyDefinition pod)
        {
            so.FindProperty("_overgrowth._pod").objectReferenceValue = pod;
            so.FindProperty("_overgrowth._vines").objectReferenceValue = pod != null ? Art("RotOvergrowth") : null;
            so.FindProperty("_overgrowth._roots").objectReferenceValue = pod != null ? Art("RotbloomRoots") : null;
        }

        private static void WriteShards(SerializedObject so, ShardSpec[] shards)
        {
            SerializedProperty array = so.FindProperty("_split._shards");
            array.arraySize = shards.Length;
            for (int i = 0; i < shards.Length; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_enemy").objectReferenceValue = shards[i].Enemy;
                element.FindPropertyRelative("_route").enumValueIndex = (int)shards[i].Route;
                element.FindPropertyRelative("_offset").vector3Value = shards[i].Offset;
                element.FindPropertyRelative("_spire").stringValue = shards[i].Spire;
            }
        }

        private static BossDefinition CreateBossData(BossSpec spec, EnemyDefinition skitter, EnemyDefinition egg, EnemyDefinition larva, EnemyDefinition pod, ShardSpec[] shards)
        {
            var boss = LoadOrCreate<BossDefinition>($"{BossFolder}/{spec.Id}Boss.asset");
            var so = new SerializedObject(boss);
            SerializedProperty phases = so.FindProperty("_phases");
            phases.arraySize = spec.Phases.Length;
            for (int i = 0; i < spec.Phases.Length; i++)
            {
                SerializedProperty phase = phases.GetArrayElementAtIndex(i);
                phase.FindPropertyRelative("Name").stringValue = spec.Phases[i].Name;
                phase.FindPropertyRelative("StartsAt").floatValue = spec.Phases[i].StartsAt;
            }

            so.FindProperty("_arrival").enumValueIndex = (int)spec.Arrival;
            so.FindProperty("_signature").enumValueIndex = (int)spec.Signature;
            so.FindProperty("_burrow._crackMinion").objectReferenceValue = spec.Signature == BossSignature.Burrow ? skitter : null;
            so.FindProperty("_burrow._minionsPerCrack").intValue = spec.Signature == BossSignature.Burrow ? 4 : 0;
            if (spec.Signature == BossSignature.Burrow)
            {
                WriteBurrowNumbers(so, spec);
            }

            WriteSupport(so, spec.Support);
            so.FindProperty("_climb._gateBehaviour").enumValueIndex = (int)spec.Gates;
            WriteGateNumbers(so, spec);
            so.FindProperty("_dive._pools").intValue = (int)spec.Pools;
            so.FindProperty("_dive._wakeGlow").colorValue = spec.WakeGlow;
            so.FindProperty("_bodyHalfWidth").floatValue = spec.BodyHalfWidth;
            bool hunts = spec.Signature == BossSignature.HuntTheCold;
            so.FindProperty("_hunt._egg").objectReferenceValue = hunts ? egg : null;
            so.FindProperty("_hunt._hatchling").objectReferenceValue = hunts ? larva : null;
            so.FindProperty("_hunt._clutches").intValue = hunts ? spec.Clutches : 0;
            if (hunts)
            {
                WriteBrood(so, spec);
                WriteMarch(so);
            }

            WriteRaidShares(so, spec);
            so.FindProperty("_scene._heldRise").boolValue = spec.HeldRise;
            so.FindProperty("_gateBreaker._armourPart").stringValue = spec.ArmourPart;
            so.FindProperty("_signatureText").stringValue = spec.SignatureText;
            so.FindProperty("_telegraphText").stringValue = spec.TelegraphText;
            so.FindProperty("_counterText").stringValue = spec.CounterText;
            so.FindProperty("_overgrowth._clusterRadius").floatValue = spec.ClusterRadius;
            so.FindProperty("_resultHoldSeconds").floatValue = spec.HoldResultForDeath ? DeathSeconds(spec.Id) : 0f;
            WriteDifficultyHealth(so.FindProperty("_difficultyHealth"), spec.DifficultyHealth);
            // Written with the rest, so the boss validates whole.
            WriteOvergrowth(so, spec.Signature == BossSignature.Overgrowth ? pod : null);
            WriteShards(so, spec.Signature == BossSignature.Splitting ? shards : new ShardSpec[0]);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);
            return boss;
        }

        private static void WriteDifficultyHealth(SerializedProperty list, BossDifficultyHealth[] entries)
        {
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Difficulty").stringValue = entries[i].Difficulty;
                entry.FindPropertyRelative("Factor").floatValue = entries[i].Factor;
            }
        }

        // The Codex lists the continent bosses after the rest; it shows each only once the player has met it.
        private static void AddToCodex(List<EnemyDefinition> bosses)
        {
            var codex = AssetDatabase.LoadAssetAtPath<CodexCatalog>($"{DataRoot}/Levels/CodexCatalog.asset");
            if (codex == null)
            {
                return;
            }

            var so = new SerializedObject(codex);
            SerializedProperty enemies = so.FindProperty("_enemies");
            var listed = new List<Object>();
            for (int i = 0; i < enemies.arraySize; i++)
            {
                listed.Add(enemies.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            foreach (EnemyDefinition boss in bosses)
            {
                if (!listed.Contains(boss))
                {
                    listed.Add(boss);
                }
            }

            SetReferences(enemies, listed.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(codex);
        }

        // The level a boss is fought in: a copy with its pools turned into the liquid the boss needs, or none (the arena's own).
        private static LevelDefinition ArenaLevelFor(string boss)
        {
            foreach (var arena in ArenaLevels)
            {
                if (arena.Boss == boss)
                {
                    return CreateArenaLevel(arena.Source, arena.Id, arena.Name, arena.From, arena.To, arena.Ruins ? arena.Boss : null, BossPoolsOf(arena.Boss));
                }
            }

            return null;
        }

        // A copy of a campaign level (same asset GUID on every run, so the arena keeps pointing at it) with some pool
        // kinds turned into another and, for a boss out of the ruins, a sealed ruin gate as its boss entrance; everything
        // else, art included, stays the source's.
        private static PoolKinds BossPoolsOf(string boss)
        {
            foreach (BossSpec spec in ContinentBosses())
            {
                if (spec.Id == boss)
                {
                    return spec.Pools;
                }
            }

            return PoolKinds.None;
        }

        private static LevelDefinition CreateArenaLevel(string source, string id, string displayName, TerrainKind[] from, TerrainKind to, string ruinBoss, PoolKinds pools)
        {
            var original = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/{source}.asset");
            if (original == null)
            {
                return null;
            }

            EnsureFolder(ArenaLevelFolder);
            string path = $"{ArenaLevelFolder}/{id}.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (level == null)
            {
                level = Object.Instantiate(original);
                AssetDatabase.CreateAsset(level, path);
            }
            else
            {
                EditorUtility.CopySerialized(original, level);
            }

            level.name = id;
            var so = new SerializedObject(level);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(level, "_displayName", displayName);
            SerializedProperty terrain = so.FindProperty("_terrain");
            var turned = new HashSet<Vector2Int>();
            for (int i = 0; i < terrain.arraySize; i++)
            {
                SerializedProperty patch = terrain.GetArrayElementAtIndex(i);
                SerializedProperty kind = patch.FindPropertyRelative("Kind");
                if (System.Array.IndexOf(from, (TerrainKind)kind.intValue) >= 0)
                {
                    kind.intValue = (int)to;
                    turned.Add(patch.FindPropertyRelative("Cell").vector2IntValue);
                }
            }

            // A nest of the old liquid's element no longer has its home: the arena's own wave uses no nests, so it goes.
            SerializedProperty nests = so.FindProperty("_nests");
            for (int i = nests.arraySize - 1; i >= 0; i--)
            {
                if (turned.Contains(nests.GetArrayElementAtIndex(i).FindPropertyRelative("Cell").vector2IntValue))
                {
                    nests.DeleteArrayElementAtIndex(i);
                }
            }

            if (TerrainMap.IsLiquid(to))
            {
                ClearMidroadPools(original, terrain, pools, id);
                EnsureEntrancePool(original, terrain, turned, to, id);
            }

            if (ruinBoss != null)
            {
                PlaceRuinGate(original, so.FindProperty("_bossEntrance"), ruinBoss, id);
                ClearRuinThreshold(nests, so.FindProperty("_bossEntrance").FindPropertyRelative("Cell").vector2IntValue);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            // The copy's own pools and ruin gate may lie beside raised ground the source level had clear (round 65).
            ApplyPlateauSkirt(level);
            EditorUtility.SetDirty(level);
            return level;
        }

        // Round 53: the copied level's nest mound stood in the ruin gate's mouth (Arena_Ruins: two cells in front of the
        // threshold, the giant walked out over it). The arena's waves use no nests, so the ones in the threshold go.
        internal static void ClearRuinThreshold(SerializedProperty nests, Vector2Int gate)
        {
            for (int i = nests.arraySize - 1; i >= 0; i--)
            {
                if (GroundEntranceRules.CrowdsThreshold(gate, nests.GetArrayElementAtIndex(i).FindPropertyRelative("Cell").vector2IntValue))
                {
                    nests.DeleteArrayElementAtIndex(i);
                }
            }
        }

        // Round 55: the sealed ruin gate faces the way the giant walks out, so the giant leaves straight through its opening;
        // seen side on from the fixed camera it read as a slab (round 55 stills). So the entrance is open ground from which the
        // straight way to the road runs towards the camera (GroundEntranceRules.TowardCamera), joining the main road near its
        // start; the gate stands behind it (it may stand past the field's edge) and its footprint is kept from towers.
        private static void PlaceRuinGate(LevelDefinition level, SerializedProperty entrance, string boss, string arena)
        {
            Vector2Int exit = GroundEntranceRules.TowardCamera(level.Camera.YawDegrees);
            bool measured = RuinGateMeasure(boss, out Vector2 halfSize, out float setBack);
            Vector2Int cell = RuinGateCell(level, exit, measured, halfSize, setBack);
            List<Vector2Int> footprint = measured ? GroundEntranceRules.GateCells(level.Grid, cell, exit, setBack, halfSize) : new List<Vector2Int>();
            entrance.FindPropertyRelative("Kind").intValue = (int)EntranceKind.Ground;
            entrance.FindPropertyRelative("Cell").vector2IntValue = cell;
            SerializedProperty cells = entrance.FindPropertyRelative("Footprint");
            cells.arraySize = footprint.Count;
            for (int i = 0; i < footprint.Count; i++)
            {
                cells.GetArrayElementAtIndex(i).vector2IntValue = footprint[i];
            }

            Debug.Log($"[Generator] {arena}: ruin gate entrance {cell}, exit {exit}, {footprint.Count} footprint cells on the grid" + (measured ? string.Empty : " (no gate art or boss data yet: footprint left empty)"));
        }

        // The gate's half size on the ground (its art at the effect library's scale) and how far behind the entrance it stands
        // (the boss's split power); false while either does not exist yet (a first generator run builds them later).
        private static bool RuinGateMeasure(string boss, out Vector2 halfSize, out float setBack)
        {
            halfSize = Vector2.zero;
            setBack = 0f;
            var art = AssetDatabase.LoadAssetAtPath<BossFxArt>(BossFxArtPath);
            var definition = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{boss}Boss.asset");
            if (art == null || art.RuinGate == null || art.RuinGate.Model == null || definition == null || definition.Split == null)
            {
                return false;
            }

            halfSize = GroundEntranceRules.GateHalfSize(art.RuinGate.Model.transform, art.RuinGateScale);
            setBack = definition.Split.GateSetBack;
            return true;
        }

        // Open ground clear of the road, pools and the field's sides, from which a straight walk of a few cells towards the
        // camera reaches the road; of those, the one whose walk joins nearest the main road's early corner, with a walk close
        // to RuinLegCells. A gate that would stand on the road or a pool rules the cell out.
        private static Vector2Int RuinGateCell(LevelDefinition level, Vector2Int exit, bool measured, Vector2 halfSize, float setBack)
        {
            Vector2Int[] road = level.MainRoad;
            Vector2Int near = road[Mathf.Clamp(Mathf.RoundToInt(road.Length * RuinRoadShare), 0, road.Length - 1)];
            var roadCells = new HashSet<Vector2Int>(level.Road.Cells);
            var blocked = new HashSet<Vector2Int>(level.BlockedCells);
            GridMap grid = level.Grid;
            Vector2Int best = near;
            float bestScore = float.PositiveInfinity;
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    int side = exit.x == 0 ? x : y;
                    int sideSize = exit.x == 0 ? level.GridSize.x : level.GridSize.y;
                    if (side < RuinEdgeCells || side >= sideSize - RuinEdgeCells || !IsOpenGround(level, roadCells, blocked, cell) || NearAny(roadCells, cell, RuinRoadMargin))
                    {
                        continue;
                    }

                    int leg = StraightLegToRoad(level, roadCells, blocked, cell, exit);
                    if (leg < 0 || (measured && GateOnRoadOrPool(level, roadCells, GroundEntranceRules.GateCells(grid, cell, exit, setBack, halfSize))))
                    {
                        continue;
                    }

                    float score = Vector2Int.Distance(cell + exit * leg, near) + RuinLegWeight * Mathf.Abs(leg - RuinLegCells);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = cell;
                    }
                }
            }

            return best;
        }

        private static bool IsOpenGround(LevelDefinition level, HashSet<Vector2Int> roadCells, HashSet<Vector2Int> blocked, Vector2Int cell) =>
            level.Grid.Contains(cell) && !roadCells.Contains(cell) && !blocked.Contains(cell) && !level.Terrain.IsLiquid(cell);

        // Cells walked from the entrance along the exit until the road (the road cell counted), or -1 when open ground does
        // not lead there within RuinLegMax cells.
        private static int StraightLegToRoad(LevelDefinition level, HashSet<Vector2Int> roadCells, HashSet<Vector2Int> blocked, Vector2Int cell, Vector2Int exit)
        {
            for (int leg = 1; leg <= RuinLegMax; leg++)
            {
                Vector2Int step = cell + exit * leg;
                if (roadCells.Contains(step))
                {
                    return leg;
                }

                if (!IsOpenGround(level, roadCells, blocked, step))
                {
                    return -1;
                }
            }

            return -1;
        }

        private static bool GateOnRoadOrPool(LevelDefinition level, HashSet<Vector2Int> roadCells, List<Vector2Int> footprint)
        {
            foreach (Vector2Int cell in footprint)
            {
                if (roadCells.Contains(cell) || level.Terrain.IsLiquid(cell))
                {
                    return true;
                }
            }

            return false;
        }

        // Round 30: a boss that rises from a pool (BossArrival.Pool) wants one that joins the road in its first half, else the
        // brain takes the earliest pool there is and the fight skips most of the road (the Frost Warden rose beside the base on
        // the round-30 Quartz Flats copy, whose opening is kept clear of terrain, and lost every finale run at any health). When
        // the copied level has no pool joining the road before its first gate (the arena's plain builder stands its towers at that
        // gate, so a boss rising past it walks to the base unopposed), the arena gets its own small lake of the boss's liquid just
        // past the spawn, clear of the road, the gates and the field's edge. Arena only: the campaign level keeps its spots.
        private const float EntrancePoolRoadShare = 0.05f;
        private const float EntrancePoolLatest = 0.12f;
        private const int EntrancePoolOffRoad = 3;
        private const int EntrancePoolRoadClearance = 2;
        private const int EntrancePoolGateClearance = 3;
        private const int EntrancePoolIndexSlack = 10;

        // A two-by-two lake: the opening of a level may be only a few cells wide beside the field's edge (Quartz Flats).
        private static readonly Vector2Int[] EntrancePoolCells = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };

        // The brain rises from the largest pool of its kinds in the road's first half; a pool joining after the first gate but
        // before the middle would win over the small entrance lake and the boss would skip the arena's whole defence, so the
        // arena copy loses those pools (the ones past the middle stay: they are its dive shortcuts).
        private const float MidroadPoolLatest = 0.55f;

        private static void ClearMidroadPools(LevelDefinition original, SerializedProperty terrain, PoolKinds pools, string arena)
        {
            List<Vector2Int> walk = MainWalk(original);
            var kinds = new HashSet<TerrainKind>();
            if ((pools & PoolKinds.Water) != 0) kinds.Add(TerrainKind.Water);
            if ((pools & PoolKinds.Lava) != 0) kinds.Add(TerrainKind.Lava);
            if ((pools & PoolKinds.Quicksand) != 0) kinds.Add(TerrainKind.Quicksand);
            if ((pools & PoolKinds.Ice) != 0) kinds.Add(TerrainKind.Ice);
            if ((pools & PoolKinds.Bog) != 0) kinds.Add(TerrainKind.Bog);
            int cleared = 0;
            for (int i = terrain.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty patch = terrain.GetArrayElementAtIndex(i);
                if (!kinds.Contains((TerrainKind)patch.FindPropertyRelative("Kind").intValue))
                {
                    continue;
                }

                float share = (float)NearestWalkIndex(walk, patch.FindPropertyRelative("Cell").vector2IntValue) / Mathf.Max(1, walk.Count - 1);
                if (share > EntrancePoolLatest && share <= MidroadPoolLatest)
                {
                    terrain.DeleteArrayElementAtIndex(i);
                    cleared++;
                }
            }

            if (cleared > 0)
            {
                Debug.Log($"[Generator] {arena}: {cleared} pool cells between the first gate and the road's middle turned to ground (the boss rises before the first gate).");
            }
        }

        private static void EnsureEntrancePool(LevelDefinition original, SerializedProperty terrain, HashSet<Vector2Int> turned, TerrainKind to, string arena)
        {
            List<Vector2Int> walk = MainWalk(original);
            if (walk.Count < 2)
            {
                return;
            }

            foreach (Vector2Int cell in turned)
            {
                if (NearestWalkIndex(walk, cell) <= EntrancePoolLatest * (walk.Count - 1))
                {
                    return;
                }
            }

            var roadCells = new HashSet<Vector2Int>(original.Road.Cells);
            var blocked = new HashSet<Vector2Int>(original.BlockedCells);
            blocked.UnionWith(original.MineCells);
            var gates = new HashSet<Vector2Int>();
            foreach (BlockadeSpot gate in original.Blockades)
            {
                gates.Add(gate.Cell);
            }

            int target = Mathf.RoundToInt(EntrancePoolRoadShare * (walk.Count - 1));
            Vector2Int best = default;
            int bestDistance = int.MaxValue;
            for (int x = 0; x < original.GridSize.x - 1; x++)
            {
                for (int y = 0; y < original.GridSize.y - 1; y++)
                {
                    var centre = new Vector2Int(x, y);
                    if (!PoolCellsFree(original, centre, roadCells, blocked, gates))
                    {
                        continue;
                    }

                    int distance = Mathf.Abs(NearestWalkIndex(walk, centre) - target);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = centre;
                    }
                }
            }

            if (bestDistance > EntrancePoolIndexSlack)
            {
                Debug.LogWarning($"[Generator] {arena}: no room for an entrance pool near {EntrancePoolRoadShare:P0} of the road; the boss rises from the earliest pool there is.");
                return;
            }

            foreach (Vector2Int offset in EntrancePoolCells)
            {
                terrain.InsertArrayElementAtIndex(terrain.arraySize);
                SerializedProperty patch = terrain.GetArrayElementAtIndex(terrain.arraySize - 1);
                patch.FindPropertyRelative("Cell").vector2IntValue = best + offset;
                patch.FindPropertyRelative("Kind").intValue = (int)to;
            }

            Debug.Log($"[Generator] {arena}: entrance pool of {to} carved around {best} ({(float)NearestWalkIndex(walk, best) / (walk.Count - 1):P0} of the road).");
        }

        // The pool's cells must be plain, free ground two cells off the road (the liquid clearance) yet within a tower's reach of
        // it, away from the gates and the nests.
        private static bool PoolCellsFree(LevelDefinition level, Vector2Int corner, HashSet<Vector2Int> roadCells, HashSet<Vector2Int> blocked, HashSet<Vector2Int> gates)
        {
            bool nearRoad = false;
            foreach (Vector2Int offset in EntrancePoolCells)
            {
                Vector2Int cell = corner + offset;
                if (blocked.Contains(cell) || level.Terrain.KindAt(cell) != TerrainKind.Ground || NearAny(roadCells, cell, EntrancePoolRoadClearance - 1) || NearAny(gates, cell, EntrancePoolGateClearance))
                {
                    return false;
                }

                nearRoad |= NearAny(roadCells, cell, EntrancePoolOffRoad);
                foreach (ElementNest nest in level.Nests)
                {
                    if (Mathf.Max(Mathf.Abs(nest.Cell.x - cell.x), Mathf.Abs(nest.Cell.y - cell.y)) <= 2)
                    {
                        return false;
                    }
                }
            }

            return nearRoad;
        }

        // The main road's waypoints expanded to the cells walked, in order.
        private static List<Vector2Int> MainWalk(LevelDefinition level)
        {
            var walk = new List<Vector2Int>();
            Vector2Int[] road = level.MainRoad;
            for (int i = 0; i < road.Length; i++)
            {
                if (i == 0)
                {
                    walk.Add(road[i]);
                    continue;
                }

                var step = new Vector2Int(System.Math.Sign(road[i].x - road[i - 1].x), System.Math.Sign(road[i].y - road[i - 1].y));
                Vector2Int cell = road[i - 1];
                while (cell != road[i] && step != Vector2Int.zero)
                {
                    cell += step;
                    walk.Add(cell);
                }
            }

            return walk;
        }

        private static int NearestWalkIndex(List<Vector2Int> walk, Vector2Int cell)
        {
            int best = 0;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < walk.Count; i++)
            {
                int distance = (walk[i] - cell).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        private static bool NearAny(HashSet<Vector2Int> cells, Vector2Int cell, int reach)
        {
            for (int x = -reach; x <= reach; x++)
            {
                for (int y = -reach; y <= reach; y++)
                {
                    if (cells.Contains(cell + new Vector2Int(x, y)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The developer boss arena: Shard Ridge on Medium, a few Skitters, and every continent boss that can be fought yet.
        internal static void CreateBossArena(List<EnemyDefinition> bosses)
        {
            var arena = LoadOrCreate<BossArenaDefinition>(ArenaPath);
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>($"{DataRoot}/Levels/CampaignCatalog.asset");
            var so = new SerializedObject(arena);
            so.FindProperty("_level").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/{ArenaLevel}.asset");
            so.FindProperty("_difficulty").objectReferenceValue = catalog != null && catalog.Difficulties.Count > ArenaDifficulty ? catalog.Difficulties[ArenaDifficulty] : null;
            var playable = new List<BossArenaEntry>();
            foreach (EnemyDefinition boss in bosses)
            {
                // A boss is fightable once its signature runs; the others are Codex data until their round.
                if (boss.Boss != null && System.Array.IndexOf(Fightable, boss.Boss.Signature) >= 0)
                {
                    ArenaLeadWaves.TryGetValue(boss.name, out int lead);
                    playable.Add(new BossArenaEntry(boss, ArenaLevelFor(boss.name), lead));
                }
            }

            SerializedProperty entries = so.FindProperty("_entries");
            entries.arraySize = playable.Count;
            for (int i = 0; i < playable.Count; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_boss").objectReferenceValue = playable[i].Boss;
                entry.FindPropertyRelative("_level").objectReferenceValue = playable[i].Level;
                entry.FindPropertyRelative("_leadWaves").intValue = playable[i].LeadWaves;
            }

            so.FindProperty("_escort").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Skitter.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(arena);
            if (catalog != null)
            {
                var catalogSo = new SerializedObject(catalog);
                catalogSo.FindProperty("_bossArena").objectReferenceValue = arena;
                catalogSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
