using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Generator part for the creatures: every species with its own skill and colour, the boss of each species
    /// with its powers, and the nests the element creatures rise from. Stats are starting points for balancing.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Every enemy kind the levels can draw on.</summary>
        private sealed class Bestiary
        {
            public EnemyDefinition Skitter;
            public EnemyDefinition Stinger;
            public EnemyDefinition Emberbat;
            public EnemyDefinition Tidebat;
            public EnemyDefinition Mossbat;
            public EnemyDefinition Dustbat;
            public EnemyDefinition Bulwark;
            public EnemyDefinition Prowler;
            public EnemyDefinition Wisp;
            public EnemyDefinition Skyray;
            public EnemyDefinition Oozer;
            public EnemyDefinition Roller;
            public EnemyDefinition Frostbat;
            public EnemyDefinition Mirebat;
            public EnemyDefinition Shardback;
            public EnemyDefinition Mireleech;
            public EnemyDefinition BroodMother;
            public EnemyDefinition AcidEmpress;
            public EnemyDefinition StormMatriarch;
            public EnemyDefinition CrystalWarlord;
            public EnemyDefinition PackAlpha;
            public EnemyDefinition CoreWisp;
            public EnemyDefinition SkySovereign;
            public EnemyDefinition SlimeMonarch;
            public EnemyDefinition RollerKing;
            public EnemyDefinition Cragback;
            public EnemyDefinition Shalebat;
            public EnemyDefinition Queen;
            public EnemyDefinition Lichenhide;
            public EnemyDefinition Slagstrider;
            public EnemyDefinition Siftjaw;
            public EnemyDefinition Kilnstrider;
            public EnemyDefinition Sandreaver;
            public EnemyDefinition Shiverling;
            public EnemyDefinition Hoarweaver;
            public EnemyDefinition HoarMatron;
            public EnemyDefinition Floebreaker;
            public EnemyDefinition Glazeback;

            public EnemyDefinition[] All => new[]
            {
                Skitter, Stinger, Emberbat, Tidebat, Mossbat, Dustbat, Bulwark, Prowler, Wisp, Skyray, Oozer, Roller, Frostbat, Mirebat,
                Shardback, Mireleech, BroodMother, AcidEmpress, StormMatriarch, CrystalWarlord, PackAlpha, CoreWisp, SkySovereign,
                SlimeMonarch, RollerKing, Queen, Cragback, Shalebat, Lichenhide, Slagstrider, Siftjaw, Kilnstrider, Sandreaver,
                Shiverling, Hoarweaver, HoarMatron, Floebreaker, Glazeback,
            };

            public EnemyDefinition ById(string id)
            {
                foreach (EnemyDefinition enemy in All)
                {
                    if (enemy != null && enemy.name == id)
                    {
                        return enemy;
                    }
                }

                // S5 M5: a creature the bestiary does not list (the Fire Larva is made with the bosses, as the Cinder
                // Matriarch's brood) walks Ember Shelf in files: its asset by name.
                return UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{id}.asset");
            }
        }

        /// <summary>The stats of one species or boss, so the creation reads as a table.</summary>
        private struct Creature
        {
            public string Id;
            public string Description;
            public TargetLayers Layer;
            public bool Flies;
            public float Health;
            public float Armor;
            public float Speed;
            public int BaseDamage;
            public Element Element;
            public AttackStyle Attack;
            public float AttackDamage;
            public float BlockadeDamage;
            public float AttackRange;
            public float AttackInterval;
            public int GateStrikes;
            public float WalkSeconds;
            public float RollSeconds;
            public float RollSpeed;
            public float TrailSeconds;
            public float TrailHaste;
            public float TrailDamage;
            public bool SlimeImmune;
            public float BodyHalfWidth;
            public bool GroundBody;
            public float RageSeconds;
            public float RageSpeed;
            public float RageRadius;
            public bool Boss;
            public Color Color;
            public Color Eyes;
            public Color Accent;
            public Color Blood;
            public float Scale;
            public EnemyShape Shape;
            public DeathStyle Death;
            public BossAbilityDefinition[] Abilities;

            /// <summary>C2: its hidden window (all zero: it never hides), its burning trail (a view) and whether lava lets it through.</summary>
            public HiddenWindowSpec Hidden;
            public float BurnTrailSeconds;
            public float BurnTrailWidth;
            public bool WadesLava;

            /// <summary>C3: how it shelters in its pack (all zero: it never huddles).</summary>
            public HuddleSpec Huddle;

            /// <summary>C3: how it mends the creatures beside it (all zero: it mends nobody).</summary>
            public MendSpec Mend;

            /// <summary>C3-F7: the clear ice it is sealed in (all zero: it has none).</summary>
            public SealSpec Seal;
        }

        // Armour is a pool in front of the body (round 24, Remco): a shell strips it point for point, a light pulse works on it
        // at its damage type's armour factor (0.2). Round 64 (Remco: "the Laser melts them"): a troop's toughness (what a shell
        // must deal) stays, but most of it is armour now (BalanceSheet.TroopArmourShare), so against the Gun Turret or the Laser
        // a Cragback is worth 60 + 160 / 0.2 = 860 hit points and against the Cannon 220 (it was 460 against 220, which the
        // Laser's rate of fire made up for). Its waves ask for the Cannon; the light guns finish what the shells have stripped.
        public const float CragbackToughness = 220f;
        public const float StingerToughness = 290f;
        public const float ShardbackToughness = 330f;
        public const float BulwarkToughness = 560f;

        /// <summary>The armoured troops and their toughness, for the round's targeted apply step.</summary>
        public static readonly (string Id, float Toughness)[] ArmouredTroops =
        {
            ("Cragback", CragbackToughness), ("Stinger", StingerToughness), ("Shardback", ShardbackToughness), ("Bulwark", BulwarkToughness),
        };

        private static readonly Color VenomGreen = new Color(0.62f, 1f, 0.2f);
        private static readonly Color GooGreen = new Color(0.35f, 1f, 0.25f);
        private static readonly Color RedBlood = new Color(0.9f, 0.2f, 0.2f);
        private static readonly Color WispLight = new Color(0.8f, 0.9f, 1f);
        private static readonly Color RayBlue = new Color(0.3f, 0.8f, 1f);
        private static readonly Color SlimeGreen = new Color(0.45f, 1f, 0.15f);
        private static readonly Color RollerOchre = new Color(0.8f, 0.6f, 0.2f);

        // The whole roster. Each species has one skill that asks for a different answer: crowds for area damage,
        // plates for heavy single shots, flyers for air defence, a trail that must be crossed, a pack that runs
        // when one falls, a glass cannon that both gun kinds can hit.
        private static Bestiary CreateBestiary()
        {
            var b = new Bestiary();

            b.Skitter = CreateEnemy(new Creature
            {
                Id = "Skitter", Description = "Ant swarm. Weak alone and dangerous in crowds: a shell thins a pack, but a long stream of ants asks for rate of fire along the road. Bites gates and Spencer.", Layer = TargetLayers.Ground, Health = 11f, Speed = 1.6f, BaseDamage = 1,
                Attack = AttackStyle.Bite, BlockadeDamage = 3f, AttackRange = 2.5f, AttackInterval = 1.1f,
                Color = new Color(1f, 0.5f, 0.14f), Eyes = new Color(1f, 0.95f, 0.5f), Accent = new Color(0.75f, 1f, 0.25f), Blood = VenomGreen,
                Scale = 0.45f, Shape = EnemyShape.Skitter, Death = DeathStyle.Shatter,
            });
            b.Stinger = CreateEnemy(new Creature
            {
                Id = "Stinger", Description = "Scorpion in glowing armour plates. Its acid tail stings the towers it passes; heavy single shots strip the armour.", Layer = TargetLayers.Ground, Health = BalanceSheet.BodyOf(StingerToughness), Armor = BalanceSheet.ArmourOf(StingerToughness), Speed = 0.9f, BaseDamage = 3,
                Attack = AttackStyle.Sting, AttackDamage = 3f, BlockadeDamage = 10f, AttackRange = 2.6f, AttackInterval = 2f,
                Color = new Color(0.6f, 0.2f, 0.85f), Eyes = new Color(1f, 0.5f, 1f), Accent = new Color(1f, 0.35f, 0.9f), Blood = new Color(0.55f, 1f, 0.35f),
                Scale = 0.8f, Shape = EnemyShape.Stinger, Death = DeathStyle.Shatter,
            });
            b.Emberbat = CreateBat(b, "Emberbat", Element.Fire, new Color(1f, 0.4f, 0.12f), new Color(1f, 0.9f, 0.5f), new Color(1f, 0.6f, 0.2f));
            b.Tidebat = CreateBat(b, "Tidebat", Element.Water, new Color(0.25f, 0.65f, 1f), new Color(0.8f, 1f, 1f), new Color(0.4f, 0.9f, 1f));
            b.Mossbat = CreateBat(b, "Mossbat", Element.Wood, new Color(0.35f, 0.85f, 0.3f), new Color(0.9f, 1f, 0.6f), new Color(0.6f, 1f, 0.4f));
            b.Dustbat = CreateBat(b, "Dustbat", Element.Sand, new Color(0.9f, 0.75f, 0.4f), new Color(1f, 0.95f, 0.7f), new Color(1f, 0.9f, 0.5f));
            b.Frostbat = CreateBat(b, "Frostbat", Element.Ice, new Color(0.7f, 0.9f, 1f), new Color(0.9f, 1f, 1f), new Color(0.8f, 0.95f, 1f));
            b.Mirebat = CreateBat(b, "Mirebat", Element.Bog, new Color(0.4f, 0.55f, 0.22f), new Color(0.95f, 1f, 0.6f), new Color(0.6f, 0.9f, 0.3f));
            // The ice beetle: slow and heavily plated under its ice, spitting frost at the towers it passes.
            b.Shardback = CreateEnemy(new Creature
            {
                Id = "Shardback", Description = "Ice beetle under a crust of shards. Slow and heavily armoured; spits frost at the towers it passes.", Layer = TargetLayers.Ground, Health = BalanceSheet.BodyOf(ShardbackToughness), Armor = BalanceSheet.ArmourOf(ShardbackToughness), Speed = 0.75f, BaseDamage = 4,
                Attack = AttackStyle.Sting, AttackDamage = 4f, BlockadeDamage = 14f, AttackRange = 2.6f, AttackInterval = 1.9f, Element = Element.Ice,
                Color = new Color(0.55f, 0.75f, 0.9f), Eyes = new Color(0.85f, 1f, 1f), Accent = new Color(0.8f, 0.95f, 1f), Blood = new Color(0.75f, 0.9f, 1f),
                Scale = 0.8f, Shape = EnemyShape.Shardback, Death = DeathStyle.Shatter,
            });
            // The marsh leech: quick and low, it leaves a slick of mud that hurries everything behind it.
            b.Mireleech = CreateEnemy(new Creature
            {
                Id = "Mireleech", Description = "Marsh leech. Quick and low, it leaves a slick of mud that hurries everything that follows it.", Layer = TargetLayers.Ground, Health = 80f, Speed = 1.15f, BaseDamage = 2,
                Attack = AttackStyle.Bite, BlockadeDamage = 8f, AttackRange = 2.4f, AttackInterval = 1.1f, Element = Element.Bog,
                TrailSeconds = 7f, TrailHaste = 1.35f, TrailDamage = 2f,
                Color = new Color(0.32f, 0.3f, 0.2f), Eyes = new Color(1f, 0.95f, 0.5f), Accent = new Color(0.6f, 0.9f, 0.3f), Blood = new Color(0.45f, 0.35f, 0.2f),
                Scale = 0.7f, Shape = EnemyShape.Mireleech, Death = DeathStyle.Shatter,
            });
            b.Bulwark = CreateEnemy(new Creature
            {
                Id = "Bulwark", BodyHalfWidth = 0.9f, Description = "Shield bearer with a crystal sword. Natural shields soak damage; it hacks at towers and gates in its way.", Layer = TargetLayers.Ground, Health = BalanceSheet.BodyOf(BulwarkToughness), Armor = BalanceSheet.ArmourOf(BulwarkToughness), Speed = 0.7f, BaseDamage = 5,
                Attack = AttackStyle.Slash, AttackDamage = 9f, BlockadeDamage = 24f, AttackRange = 1.6f, AttackInterval = 1.6f,
                Color = new Color(0.3f, 0.6f, 0.35f), Eyes = new Color(1f, 0.9f, 0.4f), Accent = new Color(0.4f, 1f, 0.95f), Blood = GooGreen,
                Scale = 0.9f, Shape = EnemyShape.Bulwark, Death = DeathStyle.Collapse,
            });
            b.Lichenhide = CreateLichenhide();
            b.Prowler = CreateEnemy(new Creature
            {
                Id = "Prowler", Description = "Pack hunter. When a pack mate falls the rest run in a rage; kill them fast or not at all.", Layer = TargetLayers.Ground, Health = 62f, Speed = 1.5f, BaseDamage = 2,
                Attack = AttackStyle.Bite, BlockadeDamage = 7f, AttackRange = 2.5f, AttackInterval = 1f,
                RageSeconds = 3f, RageSpeed = 1.6f, RageRadius = 3f,
                Color = new Color(0.8f, 0.28f, 0.15f), Eyes = new Color(1f, 0.35f, 0.2f), Accent = new Color(1f, 0.6f, 0.2f), Blood = RedBlood,
                Scale = 0.62f, Shape = EnemyShape.Prowler, Death = DeathStyle.Shatter,
            });
            b.Wisp = CreateEnemy(new Creature
            {
                Id = "Wisp", Description = "Ball of energy walking the road. Low health, high damage, stopped by gates, hit by ground and air guns alike; a beam overloads it for extra damage.", Layer = TargetLayers.Ground | TargetLayers.Air, Health = 36f, Speed = 1.2f, BaseDamage = 4,
                Attack = AttackStyle.Slam, BlockadeDamage = 14f, AttackRange = 2.5f, AttackInterval = 1.2f,
                Color = new Color(0.7f, 0.85f, 1f), Eyes = Color.white, Accent = new Color(0.75f, 0.9f, 1f), Blood = WispLight,
                Scale = 0.5f, Shape = EnemyShape.Wisp, Death = DeathStyle.Burst,
            });
            b.Skyray = CreateEnemy(new Creature
            {
                Id = "Skyray", Description = "Flying ray with a spiked tail. Lashes gates from the air; only anti-air weapons reach it.", Layer = TargetLayers.Air, Flies = true, Health = 80f, Speed = 1.3f, BaseDamage = 3,
                Attack = AttackStyle.Whip, AttackDamage = 8f, BlockadeDamage = 8f, AttackRange = 2.2f, AttackInterval = 1.4f, GateStrikes = 3,
                Color = new Color(0.25f, 0.35f, 0.65f), Eyes = new Color(0.5f, 1f, 1f), Accent = new Color(0.4f, 0.95f, 1f), Blood = RayBlue,
                Scale = 0.7f, Shape = EnemyShape.Skyray, Death = DeathStyle.Crash,
            });
            b.Oozer = CreateEnemy(new Creature
            {
                Id = "Oozer", BodyHalfWidth = 0.55f, GroundBody = true, Description = "Slug on a toxic slime foot. Its trail speeds up other species and burns Spencer and the gates, never towers.", Layer = TargetLayers.Ground, Health = 100f, Speed = 0.75f, BaseDamage = 2,
                Attack = AttackStyle.Slam, BlockadeDamage = 9f, AttackRange = 2.5f, AttackInterval = 1.5f,
                TrailSeconds = 9f, TrailHaste = 1.45f, TrailDamage = 2.5f, SlimeImmune = true,
                Color = new Color(0.55f, 0.8f, 0.15f), Eyes = new Color(1f, 1f, 0.5f), Accent = new Color(0.5f, 1f, 0.2f), Blood = SlimeGreen,
                Scale = 0.7f, Shape = EnemyShape.Oozer, Death = DeathStyle.Shatter,
            });
            b.Roller = CreateEnemy(new Creature
            {
                Id = "Roller", BodyHalfWidth = 0.6f, Description = "Sand-coloured digger that curls into a ball and shoots down the road, about three times as fast as anything else; slow it before it rolls.", Layer = TargetLayers.Ground, Health = 110f, Speed = 1.4f, BaseDamage = 2,
                Attack = AttackStyle.Bite, BlockadeDamage = 8f, AttackRange = 2.5f, AttackInterval = 1.2f,
                WalkSeconds = 1f, RollSeconds = 3f, RollSpeed = 3.6f,
                Color = new Color(0.95f, 0.8f, 0.48f), Eyes = new Color(1f, 0.8f, 0.3f), Accent = new Color(1f, 0.7f, 0.3f), Blood = RollerOchre,
                Scale = 0.7f, Shape = EnemyShape.Roller, Death = DeathStyle.Shatter,
            });

            // Stone (S4): heavy and slow. The Cragback's dense hide is a light armour from level 1 (Dlg_L01_Stone: "heavy shells
            // for heavy hides"), so the Cannon is wanted from the first level (round 21a); the heavy plates come in level 11.
            b.Cragback = CreateEnemy(new Creature
            {
                Id = "Cragback", BodyHalfWidth = 0.65f, Description = "Stone crawler. A walking boulder: slow, heavy and very tough, it slams the gates in its way. Heavy shells crack it best.", Layer = TargetLayers.Ground, Health = BalanceSheet.BodyOf(CragbackToughness), Armor = BalanceSheet.ArmourOf(CragbackToughness), Speed = 0.6f, BaseDamage = 4,
                Attack = AttackStyle.Slam, AttackDamage = CragbackAttackDamage, BlockadeDamage = 16f, AttackRange = 2.4f, AttackInterval = 1.8f, Element = Element.Stone,
                Color = new Color(0.4f, 0.36f, 0.32f), Eyes = new Color(1f, 0.75f, 0.3f), Accent = new Color(0.85f, 0.42f, 0.14f), Blood = new Color(0.9f, 0.55f, 0.25f),
                Scale = 0.85f, Shape = EnemyShape.Cragback, Death = DeathStyle.Shatter,
            });
            b.Shalebat = CreateBat(b, "Shalebat", Element.Stone, new Color(0.38f, 0.4f, 0.46f), new Color(1f, 0.8f, 0.4f), new Color(0.95f, 0.6f, 0.25f), health: 40f, speed: 1.3f);

            CreateBosses(b);
            return b;
        }

        // One bat per element: the same creature in a different light, born in a different nest.
        // "CrystalWarlord" reads as "Crystal Warlord" wherever the player sees the name.
        private static string Spaced(string id)
        {
            var text = new System.Text.StringBuilder(id.Length + 4);
            for (int i = 0; i < id.Length; i++)
            {
                if (i > 0 && char.IsUpper(id[i]) && !char.IsUpper(id[i - 1]))
                {
                    text.Append(' ');
                }

                text.Append(id[i]);
            }

            return text.ToString();
        }

        private static EnemyDefinition CreateBat(Bestiary b, string id, Element element, Color color, Color eyes, Color accent, float health = 31f, float speed = 1.5f)
        {
            return CreateEnemy(new Creature
            {
                Id = id, Description = $"Element bat. Rises from {element.ToString().ToLowerInvariant()} nests, spits bolts of its element at the towers it passes and crashes back into its element when it falls. Air only.", Layer = TargetLayers.Air, Flies = true, Health = health, Speed = speed, BaseDamage = 2, Element = element,
                Attack = AttackStyle.Bolt, AttackDamage = 4f, BlockadeDamage = 4f, AttackRange = 2.8f, AttackInterval = 1.3f, GateStrikes = 2,
                Color = color, Eyes = eyes, Accent = accent, Blood = accent,
                Scale = 0.65f, Shape = EnemyShape.Bat, Death = DeathStyle.Crash,
            });
        }

        // The queen or king of every species: the same silhouette grown huge, with the species' skill turned into a
        // power, and a pace of its own. The brood mother is slow and endless, the pack alpha fast and loud, the
        // core wisp breaks apart as it dies, the sky sovereign burns from above.
        private static void CreateBosses(Bestiary b)
        {
            BossAbilityDefinition brood = CreateAbility("Brood", BossAbilityKind.Spawn, 10f, 6f, 0f, 1f, 1f, 1f, b.Skitter, 5, new Color(1f, 0.7f, 0.2f));
            BossAbilityDefinition venomBurst = CreateAbility("VenomBurst", BossAbilityKind.Pulse, 7f, 4f, 12f, 2.4f, 1f, 1f, null, 1, new Color(0.75f, 1f, 0.25f));
            BossAbilityDefinition venomSpit = BossVolley("VenomSpit");
            BossAbilityDefinition acidRain = CreateAbility("AcidRain", BossAbilityKind.Volley, 9f, 5f, 12f, 1f, 1f, 6f, null, 1, new Color(1f, 0.35f, 0.9f), targets: 4);
            BossAbilityDefinition plateRegrowth = CreateAbility("PlateRegrowth", BossAbilityKind.Regrow, 16f, 10f, 50f, 1f, 1f, 1f, null, 1, new Color(1f, 0.5f, 1f));
            BossAbilityDefinition elementStorm = CreateAbility("ElementStorm", BossAbilityKind.Volley, 7f, 4f, 12f, 1f, 1f, 7f, null, 1, new Color(0.6f, 1f, 0.4f), targets: 5);
            BossAbilityDefinition batSwarm = CreateAbility("BatSwarm", BossAbilityKind.Spawn, 14f, 8f, 0f, 1f, 1f, 1f, b.Mossbat, 3, new Color(0.6f, 1f, 0.4f));
            BossAbilityDefinition swordSweep = CreateAbility("SwordSweep", BossAbilityKind.Pulse, 8f, 5f, 40f, 2.8f, 1f, 1f, null, 1, new Color(0.5f, 1f, 1f));
            BossAbilityDefinition crystalRegrowth = CreateAbility("CrystalRegrowth", BossAbilityKind.Regrow, 14f, 8f, 120f, 1f, 1f, 1f, null, 1, new Color(0.5f, 1f, 1f));
            BossAbilityDefinition howl = CreateAbility("Howl", BossAbilityKind.Rally, 12f, 5f, 0f, 1f, 5f, 1f, null, 1, new Color(1f, 0.5f, 0.15f), speedFactor: 1.6f);
            BossAbilityDefinition spineVolley = BossVolley("SpineVolley");
            BossAbilityDefinition corePulse = CreateAbility("CorePulse", BossAbilityKind.Pulse, 7f, 4f, 30f, 3f, 1f, 1f, null, 1, new Color(0.85f, 0.9f, 1f));
            BossAbilityDefinition arcDischarge = BossVolley("ArcDischarge");
            BossAbilityDefinition fission = CreateAbility("Fission", BossAbilityKind.Split, 1f, 0f, 0f, 1f, 1f, 1f, b.Wisp, 3, new Color(0.85f, 0.9f, 1f), trigger: 0.25f);
            BossAbilityDefinition tailLaser = CreateAbility("TailLaser", BossAbilityKind.Laser, 10f, 5f, 16f, 1f, 3.5f, 6f, null, 1, new Color(0.5f, 1f, 1f));
            BossAbilityDefinition slimeFlood = CreateAbility("SlimeFlood", BossAbilityKind.Pulse, 9f, 5f, 15f, 3.5f, 1f, 1f, null, 1, new Color(0.6f, 1f, 0.2f));
            BossAbilityDefinition spawnOozers = CreateAbility("SpawnOozers", BossAbilityKind.Spawn, 15f, 9f, 0f, 1f, 1f, 1f, b.Oozer, 2, new Color(0.6f, 1f, 0.2f));
            BossAbilityDefinition quake = CreateAbility("Quake", BossAbilityKind.Pulse, 8f, 5f, 30f, 2.5f, 1f, 1f, null, 1, new Color(1f, 0.7f, 0.3f));
            BossAbilityDefinition queenPulse = CreateAbility("QueenPulse", BossAbilityKind.Pulse, 14f, 9f, 45f, 3.5f, 1f, 1f, null, 1, new Color(1f, 0.3f, 0.4f));
            BossAbilityDefinition queenBrood = CreateAbility("QueenBrood", BossAbilityKind.Spawn, 12f, 6f, 0f, 1f, 1f, 1f, b.Skitter, 6, new Color(1f, 0.3f, 0.35f));

            b.BroodMother = CreateEnemy(new Creature
            {
                Id = "BroodMother", BodyHalfWidth = 1.3f, Description = "Queen of the ants: an endless brood and a burst of venom.", Layer = TargetLayers.Ground, Health = 900f, Speed = 0.55f, BaseDamage = 10, Boss = true,
                Attack = AttackStyle.Bite, BlockadeDamage = 45f, AttackRange = 2.5f, AttackInterval = 1.3f,
                Color = new Color(0.95f, 0.45f, 0.08f), Eyes = new Color(1f, 0.95f, 0.5f), Accent = new Color(0.9f, 1f, 0.3f), Blood = VenomGreen,
                Scale = 1.3f, Shape = EnemyShape.BroodMother, Death = DeathStyle.Shatter, Abilities = new[] { brood, venomBurst, venomSpit },
            });
            b.AcidEmpress = CreateEnemy(new Creature
            {
                Id = "AcidEmpress", BodyHalfWidth = 1.6f, Description = "The scorpion queen: acid rain on the towers and plates that grow back.", Layer = TargetLayers.Ground, Health = 1300f, Armor = 700f, Speed = 0.6f, BaseDamage = 12, Boss = true,
                Attack = AttackStyle.Sting, AttackDamage = 14f, BlockadeDamage = 60f, AttackRange = 3.5f, AttackInterval = 1f,
                Color = new Color(0.45f, 0.1f, 0.7f), Eyes = new Color(1f, 0.4f, 1f), Accent = new Color(1f, 0.3f, 0.8f), Blood = new Color(0.6f, 1f, 0.3f),
                Scale = 1.5f, Shape = EnemyShape.AcidEmpress, Death = DeathStyle.Shatter, Abilities = new[] { acidRain, plateRegrowth },
            });
            b.StormMatriarch = CreateEnemy(new Creature
            {
                Id = "StormMatriarch", Description = "Mother of bats: a storm of element bolts and a swarm at her call.", Layer = TargetLayers.Air, Flies = true, Health = 700f, Speed = 1.1f, BaseDamage = 10, Element = Element.Wood, Boss = true,
                Attack = AttackStyle.Bolt, AttackDamage = 10f, BlockadeDamage = 10f, AttackRange = 3f, AttackInterval = 0.8f, GateStrikes = 6,
                Color = new Color(0.3f, 0.75f, 0.35f), Eyes = new Color(0.95f, 1f, 0.6f), Accent = new Color(0.6f, 1f, 0.4f), Blood = new Color(0.6f, 1f, 0.4f),
                Scale = 1.2f, Shape = EnemyShape.StormMatriarch, Death = DeathStyle.Crash, Abilities = new[] { elementStorm, batSwarm },
            });
            b.CrystalWarlord = CreateEnemy(new Creature
            {
                Id = "CrystalWarlord", BodyHalfWidth = 1.8f, Description = "The shield king: a sweeping sword and crystal that regrows.", Layer = TargetLayers.Ground, Health = 1800f, Armor = 700f, Speed = 0.5f, BaseDamage = 15, Boss = true,
                Attack = AttackStyle.Slash, AttackDamage = 30f, BlockadeDamage = 90f, AttackRange = 2f, AttackInterval = 1.4f,
                Color = new Color(0.2f, 0.45f, 0.3f), Eyes = new Color(1f, 0.85f, 0.3f), Accent = new Color(0.5f, 1f, 1f), Blood = GooGreen,
                Scale = 1.6f, Shape = EnemyShape.CrystalWarlord, Death = DeathStyle.Collapse, Abilities = new[] { swordSweep, crystalRegrowth },
            });
            b.PackAlpha = CreateEnemy(new Creature
            {
                Id = "PackAlpha", BodyHalfWidth = 1.2f, Description = "The alpha: a howl that sends the whole pack running.", Layer = TargetLayers.Ground, Health = 800f, Speed = 1.3f, BaseDamage = 8, Boss = true,
                Attack = AttackStyle.Bite, AttackDamage = 12f, BlockadeDamage = 40f, AttackRange = 2f, AttackInterval = 0.9f,
                WalkSeconds = 4f, RollSeconds = 1.5f, RollSpeed = 2.2f, RageSeconds = 4f, RageSpeed = 1.7f, RageRadius = 5f,
                Color = new Color(0.6f, 0.15f, 0.1f), Eyes = new Color(1f, 0.3f, 0.15f), Accent = new Color(1f, 0.5f, 0.15f), Blood = RedBlood,
                Scale = 1.3f, Shape = EnemyShape.PackAlpha, Death = DeathStyle.Shatter, Abilities = new[] { howl, spineVolley },
            });
            b.CoreWisp = CreateEnemy(new Creature
            {
                Id = "CoreWisp", Description = "A core of raw energy: pulses of damage, and it splits into wisps as it dies. Beams overload it for extra damage.", Layer = TargetLayers.Ground | TargetLayers.Air, Health = 600f, Speed = 0.9f, BaseDamage = 10, Boss = true,
                Attack = AttackStyle.Slam, BlockadeDamage = 40f, AttackRange = 2.5f, AttackInterval = 1.2f,
                Color = new Color(0.8f, 0.75f, 1f), Eyes = Color.white, Accent = new Color(0.85f, 0.8f, 1f), Blood = new Color(0.85f, 0.8f, 1f),
                Scale = 1.3f, Shape = EnemyShape.CoreWisp, Death = DeathStyle.Burst, Abilities = new[] { corePulse, fission, arcDischarge },
            });
            b.SkySovereign = CreateEnemy(new Creature
            {
                Id = "SkySovereign", Description = "The ray sovereign: a tail laser swept across the field from the air.", Layer = TargetLayers.Air, Flies = true, Health = 1000f, Speed = 1f, BaseDamage = 12, Boss = true,
                Attack = AttackStyle.Whip, AttackDamage = 22f, BlockadeDamage = 22f, AttackRange = 2.5f, AttackInterval = 1.1f, GateStrikes = 8,
                Color = new Color(0.15f, 0.25f, 0.55f), Eyes = new Color(0.6f, 1f, 1f), Accent = new Color(0.5f, 1f, 1f), Blood = RayBlue,
                Scale = 1.4f, Shape = EnemyShape.SkySovereign, Death = DeathStyle.Crash, Abilities = new[] { tailLaser },
            });
            b.SlimeMonarch = CreateEnemy(new Creature
            {
                Id = "SlimeMonarch", BodyHalfWidth = 0.95f, GroundBody = true, Description = "The slug monarch: floods of slime and more oozers.", Layer = TargetLayers.Ground, Health = 1100f, Speed = 0.45f, BaseDamage = 12, Boss = true,
                Attack = AttackStyle.Slam, AttackDamage = 20f, BlockadeDamage = 70f, AttackRange = 2f, AttackInterval = 1.6f,
                TrailSeconds = 14f, TrailHaste = 1.6f, TrailDamage = 5f, SlimeImmune = true,
                Color = new Color(0.45f, 0.7f, 0.1f), Eyes = new Color(1f, 1f, 0.5f), Accent = new Color(0.6f, 1f, 0.2f), Blood = SlimeGreen,
                Scale = 1.5f, Shape = EnemyShape.SlimeMonarch, Death = DeathStyle.Shatter, Abilities = new[] { spawnOozers, slimeFlood },
            });
            b.RollerKing = CreateEnemy(new Creature
            {
                Id = "RollerKing", BodyHalfWidth = 1.4f, Description = "The roller king: a quake with every landing.", Layer = TargetLayers.Ground, Health = 1100f, Armor = 500f, Speed = 0.9f, BaseDamage = 10, Boss = true,
                // S5 round B: its rolling slam reaches a gun (AttackStyle.Shockwave; the blows are in WalkerStrikes), so it can be a level's boss.
                Attack = AttackStyle.Shockwave, AttackDamage = RollerKingSlamDamage, BlockadeDamage = 60f, AttackRange = 2.5f, AttackInterval = 1.2f,
                WalkSeconds = 3f, RollSeconds = 3f, RollSpeed = 2.8f,
                Color = new Color(0.7f, 0.4f, 0.15f), Eyes = new Color(1f, 0.75f, 0.3f), Accent = new Color(1f, 0.6f, 0.2f), Blood = RollerOchre,
                Scale = 1.3f, Shape = EnemyShape.RollerKing, Death = DeathStyle.Shatter, Abilities = new[] { quake },
            });
            b.Queen = CreateEnemy(new Creature
            {
                Id = "HiveQueen", BodyHalfWidth = 2.2f, Description = "The hive queen: pulses that shake the field and an endless brood.", Layer = TargetLayers.Ground, Health = 3200f, Speed = 0.55f, BaseDamage = 20, Boss = true,
                Attack = AttackStyle.Bite, BlockadeDamage = 120f, AttackRange = 2.5f, AttackInterval = 1.2f,
                Color = new Color(0.6f, 0.05f, 0.1f), Eyes = new Color(1f, 0.4f, 0.4f), Accent = new Color(1f, 0.3f, 0.4f), Blood = new Color(0.7f, 0.1f, 0.2f),
                Scale = 2.7f, Shape = EnemyShape.Queen, Death = DeathStyle.Shatter, Abilities = new[] { queenBrood, queenPulse },
            });
            CreateFireAndSandCreatures(b);
            b.Shiverling = CreateShiverling();
            CreateWeaversAndBreaker(b);
            // Round 88b: every level boss sends a brood; the ones without a Spawn power of their own get one here.
            ApplyEscortAbilities();
        }

        private static EnemyStats StatsOf(Creature c) => new EnemyStats
        {
            Id = c.Id,
            Layer = (int)c.Layer,
            Flies = c.Flies,
            Health = c.Health,
            Armor = ArmourOf(c),
            Speed = c.Speed,
            BaseDamage = c.BaseDamage,
            AttackDamage = c.AttackDamage,
            AttackInterval = c.AttackInterval,
            BlockadeDamage = c.BlockadeDamage,
            IsBoss = c.Boss,
            HiddenShare = c.Hidden.HiddenShare,
            HiddenBlastShare = c.Hidden.BlastShare,
        };

        // Every boss walks in armour (BalanceRules.BossArmourShare, round 85): its own pool, or the rule's share of its body.
        private static float ArmourOf(Creature c) => c.Boss ? BalanceSheet.Rules.BossArmourFor(c.Health, c.Armor) : c.Armor;

        /// <summary>
        /// Round 88n, a flyer has one target at a time (EnemyDefinition.GunStrikes): the blows each flying kind has for the
        /// guns beside its route and what one of them does to a gun. Remco lost Shard Ridge on Hard twice to raids that
        /// "shoot my air defence at the base to pieces": a Skyray hit the nearest gun every 1.4 s in passing, four blows
        /// of 8 on a gun beside its route, so ten of them dealt 320 to a sky gun of 156. Two blows of 4 each is 80 from
        /// the same ten when the gun kills none of them: a raid costs repair money and leaves the gun standing. A boss
        /// keeps its own damage and has more blows; a flyer not listed here never strikes a gun.
        /// </summary>
        private static readonly (string Id, int Strikes, float Damage)[] FlyerStrikes =
        {
            ("Skyray", 2, 4f),
            ("StormMatriarch", 4, 0f),
            ("SkySovereign", 4, 0f),
        };

        // The element bats spit at a tower from afar: two bolts of 3 (their bolt on a gate stays 4).
        private const string BatSuffix = "bat";
        private const int BatStrikes = 2;
        private const float BatGunDamage = 3f;

        /// <summary>
        /// Round 88o, the same rule for the walkers that fire at guns (Remco: "when they attack the tower, that costs
        /// time"; "at that moment the enemy stands still for a bit"): the blows of one stop at a gun, what one does
        /// (zero: its attack damage) and the seconds it walks on before it may brace again. A stop takes the blows times
        /// its attack interval (wind-up, blow, recovery). Until this round each fired every interval at full walking
        /// speed: a Cragback seven blows on a gun a cell beside the road, now two or three, and each stop is 1.8 s it
        /// stands under the guns. A walker with attack damage that is not listed strikes once per stop and rests two
        /// and a half stops (EnemyDefinition's defaults).
        /// S5 round B: a kind may give its stop a tempo of its own (seconds between its blows on a gun and the wind-up
        /// of each; zero: its attack interval, half of it the wind-up). The Roller King's rolling slam is the first: it
        /// curls up and spins on the spot for a long wind-up, so the blow is seen coming, and lies still after it.
        /// </summary>
        private static readonly (string Id, int Strikes, float Damage, float RestSeconds, float Interval, float WindUp)[] WalkerStrikes =
        {
            ("Cragback", 1, 0f, 5f, 0f, 0f),
            ("Shardback", 1, 0f, 5f, 0f, 0f),
            (GlazebackId, 1, 0f, 5f, 0f, 0f),
            ("Stinger", 1, 0f, 5f, 0f, 0f),
            ("Bulwark", 1, 0f, 5f, 0f, 0f),
            ("Lichenhide", 1, 0f, 5f, 0f, 0f),
            ("Kilnstrider", 1, 0f, 4f, 0f, 0f),
            // C2-L2: the Sandreaver heaves the ground under a gun beside its road (it is a level's boss from C2_09 on).
            ("Sandreaver", 1, 0f, 4f, 0f, 0f),
            // C3-B1: Northern Crown's two level bosses, as Ashen Reach's.
            (FloebreakerId, 1, 0f, 4f, 0f, 0f),
            (HoarMatronId, 1, 0f, 4f, 0f, 0f),
            ("AcidEmpress", 1, 0f, 4f, 0f, 0f),
            ("CrystalWarlord", 1, 0f, 4f, 0f, 0f),
            ("PackAlpha", 1, 0f, 4f, 0f, 0f),
            ("SlimeMonarch", 1, 0f, 4f, 0f, 0f),
            ("RollerKing", 1, 0f, RollerKingSlamRest, RollerKingSlamInterval, RollerKingSlamWindUp),
            // S5 P2 (ruling 178): the Gravemaw stops at a gun beside its road for two blows of its attack damage.
            ("Gravemaw", GravemawGunStrikes, 0f, GravemawStrikeRest, GravemawGunStrikeInterval, 0f),
        };

        /// <summary>
        /// S5 round B, the Roller King's rolling slam at a gun: what one does, the seconds one stop takes (wind-up, blow,
        /// recovery), the wind-up within it and the seconds it rolls on before the next. One gun per slam, at most a
        /// third of what a volley boss lands in the same time: its weight is in its plates and its pack.
        /// </summary>
        public const float RollerKingSlamDamage = 22f;
        public const float RollerKingSlamInterval = 2.8f;
        public const float RollerKingSlamWindUp = 1.6f;
        public const float RollerKingSlamRest = 5f;

        // Declared before the table that uses them: static fields are set in the order they are written.
        private static readonly Color Amber = new Color(1f, 0.55f, 0.12f);
        private static readonly Color AcidGreen = new Color(0.62f, 1f, 0.14f);
        private static readonly Color Venom = new Color(0.75f, 1f, 0.25f);
        private static readonly Color HotRed = new Color(1f, 0.22f, 0.12f);
        private static readonly Color CrystalRose = new Color(1f, 0.3f, 0.5f);
        private static readonly Color Flame = new Color(1f, 0.42f, 0.1f);
        // Round 88r. A charge burns magenta, never the blue-white of the colony's own arcs; rime has a violet rim.
        private static readonly Color HotMagenta = new Color(1f, 0.35f, 0.88f);
        private static readonly Color RimeViolet = new Color(0.92f, 0.58f, 1f);
        private static readonly Color Sand = new Color(1f, 0.78f, 0.42f);
        private static readonly Color SporeGreen = new Color(0.45f, 1f, 0.2f);
        private static readonly Color DefaultStrikeColor = Amber;

        /// <summary>
        /// How an attack looks per kind (view only). Round 88p: the body's move (EnemyDefinition.StrikeStyle) and the
        /// colour (StrikeColor), the aliens' own: amber, acid green, hot red, the crystal's rose. Never teal or blue,
        /// which are the colony's (the first version took the accent colour, and a Skyray charged a teal ball that
        /// read as the player's). Round 88r: what the attack is made of (StrikeTheme), and every kind that can hurt
        /// anything is listed, the gate biters and the bosses that only fight through their powers too. A kind that
        /// is not listed lunges with teeth and claws in <see cref="DefaultStrikeColor"/>.
        /// </summary>
        private static readonly (string Id, StrikeStyle Style, StrikeTheme Theme, Color Colour)[] StrikeLooks =
        {
            // Lava and hot stone.
            ("Cragback", StrikeStyle.Slam, StrikeTheme.Molten, Amber),
            ("Shalebat", StrikeStyle.Lash, StrikeTheme.Molten, new Color(1f, 0.5f, 0.15f)),
            // Charge.
            ("Wisp", StrikeStyle.Lunge, StrikeTheme.Arc, HotMagenta),
            ("CoreWisp", StrikeStyle.Volley, StrikeTheme.Arc, HotMagenta),
            ("StormMatriarch", StrikeStyle.Volley, StrikeTheme.Arc, new Color(1f, 0.74f, 0.2f)),
            ("SealedOne", StrikeStyle.Slam, StrikeTheme.Arc, new Color(1f, 0.5f, 0.82f)),
            // Acid, slime, venom, brine.
            ("Stinger", StrikeStyle.Lash, StrikeTheme.Acid, AcidGreen),
            ("Skyray", StrikeStyle.Lash, StrikeTheme.Acid, AcidGreen),
            ("SkySovereign", StrikeStyle.Lash, StrikeTheme.Acid, AcidGreen),
            ("Mirebat", StrikeStyle.Lash, StrikeTheme.Acid, AcidGreen),
            ("Tidebat", StrikeStyle.Lash, StrikeTheme.Acid, Venom),
            ("Mireleech", StrikeStyle.Lunge, StrikeTheme.Acid, AcidGreen),
            ("Oozer", StrikeStyle.Lunge, StrikeTheme.Acid, AcidGreen),
            ("SlimeMonarch", StrikeStyle.Slam, StrikeTheme.Acid, AcidGreen),
            ("AcidEmpress", StrikeStyle.Lash, StrikeTheme.Acid, AcidGreen),
            ("BroodMother", StrikeStyle.Lunge, StrikeTheme.Acid, Venom),
            // Crystal.
            ("Shardback", StrikeStyle.Volley, StrikeTheme.Crystal, CrystalRose),
            (GlazebackId, StrikeStyle.Volley, StrikeTheme.Crystal, CrystalRose),
            ("CrystalWarlord", StrikeStyle.Volley, StrikeTheme.Crystal, CrystalRose),
            ("ShardCrawler", StrikeStyle.Lunge, StrikeTheme.Crystal, CrystalRose),
            ("ShardRunner", StrikeStyle.Lunge, StrikeTheme.Crystal, CrystalRose),
            ("Shattered", StrikeStyle.Slam, StrikeTheme.Crystal, CrystalRose),
            // Fire.
            ("Emberbat", StrikeStyle.Lash, StrikeTheme.Ember, Flame),
            ("FireLarva", StrikeStyle.Lunge, StrikeTheme.Ember, Flame),
            ("CinderMatriarch", StrikeStyle.Slam, StrikeTheme.Ember, Flame),
            ("Slagstrider", StrikeStyle.Slam, StrikeTheme.Ember, Flame),
            ("Kilnstrider", StrikeStyle.Slam, StrikeTheme.Ember, Flame),
            // Ice.
            ("Frostbat", StrikeStyle.Lash, StrikeTheme.Frost, RimeViolet),
            ("FrostWarden", StrikeStyle.Slam, StrikeTheme.Frost, RimeViolet),
            (ShiverlingId, StrikeStyle.Lunge, StrikeTheme.Frost, RimeViolet),
            (HoarweaverId, StrikeStyle.Lunge, StrikeTheme.Frost, RimeViolet),
            (HoarMatronId, StrikeStyle.Slam, StrikeTheme.Frost, RimeViolet),
            (FloebreakerId, StrikeStyle.Slam, StrikeTheme.Frost, RimeViolet),
            // Spores and rot.
            ("Mossbat", StrikeStyle.Lash, StrikeTheme.Spore, SporeGreen),
            ("Rotbloom", StrikeStyle.Slam, StrikeTheme.Spore, Venom),
            // Sand and grit.
            ("Dustbat", StrikeStyle.Lash, StrikeTheme.Dust, Sand),
            ("Roller", StrikeStyle.Lunge, StrikeTheme.Dust, Sand),
            ("RollerKing", StrikeStyle.Slam, StrikeTheme.Dust, Sand),
            ("Siftjaw", StrikeStyle.Lunge, StrikeTheme.Dust, Sand),
            ("Sandreaver", StrikeStyle.Slam, StrikeTheme.Dust, Sand),
            // Teeth, blades and spines.
            ("Skitter", StrikeStyle.Lunge, StrikeTheme.Claw, Amber),
            ("Prowler", StrikeStyle.Lunge, StrikeTheme.Claw, HotRed),
            ("Bulwark", StrikeStyle.Slam, StrikeTheme.Claw, HotRed),
            ("Lichenhide", StrikeStyle.Slam, StrikeTheme.Claw, Amber),
            ("PackAlpha", StrikeStyle.Lunge, StrikeTheme.Claw, HotRed),
            ("HiveQueen", StrikeStyle.Lunge, StrikeTheme.Claw, HotRed),
            ("Gravemaw", StrikeStyle.Lunge, StrikeTheme.Claw, new Color(1f, 0.3f, 0.7f)),
        };

        /// <summary>The kinds whose attack has a look of its own (for the tests: every kind that attacks must be here).</summary>
        public static bool HasStrikeLook(string id)
        {
            foreach ((string listed, StrikeStyle _, StrikeTheme _, Color _) in StrikeLooks)
            {
                if (listed == id)
                {
                    return true;
                }
            }

            return false;
        }

        private static void WriteStrikeLook(SerializedObject so, string id)
        {
            StrikeStyle style = StrikeStyle.Lunge;
            StrikeTheme theme = StrikeTheme.Claw;
            Color colour = DefaultStrikeColor;
            foreach ((string listed, StrikeStyle look, StrikeTheme made, Color tint) in StrikeLooks)
            {
                if (listed == id)
                {
                    style = look;
                    theme = made;
                    colour = tint;
                }
            }

            so.FindProperty("_strikeStyle").enumValueIndex = (int)style;
            so.FindProperty("_strikeTheme").enumValueIndex = (int)theme;
            so.FindProperty("_strikeColor").colorValue = colour;
        }

        private static void WriteStrikes(SerializedObject so, string id, bool flies)
        {
            WriteStrikeLook(so, id);
            int strikes = 0;
            float damage = 0f;
            float rest = 0f;
            float interval = 0f;
            float windUp = 0f;
            foreach ((string listed, int blows, float each, float walk, float tempo, float brace) in WalkerStrikes)
            {
                if (!flies && listed == id)
                {
                    strikes = blows;
                    damage = each;
                    rest = walk;
                    interval = tempo;
                    windUp = brace;
                }
            }

            if (flies && id.EndsWith(BatSuffix, System.StringComparison.Ordinal))
            {
                strikes = BatStrikes;
                damage = BatGunDamage;
            }

            foreach ((string listed, int blows, float each) in FlyerStrikes)
            {
                if (flies && listed == id)
                {
                    strikes = blows;
                    damage = each;
                }
            }

            so.FindProperty("_gunStrikes").intValue = strikes;
            so.FindProperty("_gunDamage").floatValue = damage;
            so.FindProperty("_strikeRest").floatValue = rest;
            so.FindProperty("_gunStrikeInterval").floatValue = interval;
            so.FindProperty("_strikeWindUp").floatValue = windUp;
        }

        /// <summary>Rounds 88n and 88o without the full generator: the blows on guns of every enemy asset, flyers and walkers. Safe to run again.</summary>
        public static string ApplyStrikes()
        {
            var report = new System.Text.StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { $"{DataRoot}/Enemies" }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(enemy);
                WriteStrikes(so, enemy.name, enemy.Flies);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(enemy);
                if (enemy.GunStrikes > 0)
                {
                    report.Append(enemy.name).Append(' ').Append(enemy.GunStrikes).Append(" x ").Append(enemy.GunDamage).Append(enemy.Flies ? string.Empty : $" rest {enemy.StrikeRest}").Append("; ");
                }
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static EnemyDefinition CreateEnemy(Creature c)
        {
            var enemy = LoadOrCreate<EnemyDefinition>($"{DataRoot}/Enemies/{c.Id}.asset");
            var so = new SerializedObject(enemy);
            so.FindProperty("_displayName").stringValue = Spaced(c.Id);
            so.FindProperty("_description").stringValue = c.Description ?? string.Empty;
            so.FindProperty("_layer").intValue = (int)c.Layer;
            so.FindProperty("_flies").boolValue = c.Flies;
            so.FindProperty("_maxHealth").floatValue = c.Health;
            so.FindProperty("_armor").floatValue = ArmourOf(c);
            so.FindProperty("_speed").floatValue = c.Speed;
            // Kill money follows threat, so a new or retuned creature never needs a hand-set reward.
            so.FindProperty("_reward").intValue = Threat.Reward(StatsOf(c), BalanceSheet.Rules);
            so.FindProperty("_baseDamage").intValue = c.BaseDamage;
            so.FindProperty("_element").enumValueIndex = (int)c.Element;
            so.FindProperty("_family").enumValueIndex = (int)FamilyOf(c.Id);
            so.FindProperty("_attackStyle").enumValueIndex = (int)c.Attack;
            so.FindProperty("_attackDamage").floatValue = c.AttackDamage;
            so.FindProperty("_blockadeDamage").floatValue = c.BlockadeDamage;
            so.FindProperty("_attackRange").floatValue = c.AttackRange;
            so.FindProperty("_attackInterval").floatValue = c.AttackInterval;
            so.FindProperty("_gateStrikes").intValue = c.GateStrikes;
            WriteStrikes(so, c.Id, c.Flies);
            so.FindProperty("_rules").objectReferenceValue = RulesAsset();
            so.FindProperty("_walkSeconds").floatValue = c.WalkSeconds;
            so.FindProperty("_rollSeconds").floatValue = c.RollSeconds;
            so.FindProperty("_rollSpeedMultiplier").floatValue = c.RollSpeed > 0f ? c.RollSpeed : 2.5f;
            so.FindProperty("_trailSeconds").floatValue = c.TrailSeconds;
            so.FindProperty("_trailHaste").floatValue = c.TrailHaste > 0f ? c.TrailHaste : 1.4f;
            so.FindProperty("_trailDamagePerSecond").floatValue = c.TrailDamage;
            so.FindProperty("_slimeImmune").boolValue = c.SlimeImmune;
            so.FindProperty("_rageSeconds").floatValue = c.RageSeconds;
            so.FindProperty("_rageSpeedMultiplier").floatValue = c.RageSpeed > 0f ? c.RageSpeed : 1.5f;
            so.FindProperty("_rageRadius").floatValue = c.RageRadius > 0f ? c.RageRadius : 3f;
            so.FindProperty("_isBoss").boolValue = c.Boss;
            SetReferences(so.FindProperty("_abilities"), c.Abilities ?? new BossAbilityDefinition[0]);
            so.FindProperty("_color").colorValue = c.Color;
            so.FindProperty("_eyeColor").colorValue = c.Eyes;
            so.FindProperty("_accentColor").colorValue = c.Accent;
            so.FindProperty("_bloodColor").colorValue = c.Blood;
            so.FindProperty("_scale").floatValue = c.Scale;
            so.FindProperty("_bodyHalfWidth").floatValue = c.BodyHalfWidth;
            so.FindProperty("_groundBody").boolValue = c.GroundBody;
            so.FindProperty("_shape").intValue = (int)c.Shape;
            so.FindProperty("_deathStyle").enumValueIndex = (int)c.Death;
            WriteHidden(so.FindProperty("_hidden"), c.Hidden);
            so.FindProperty("_burnTrailSeconds").floatValue = c.BurnTrailSeconds;
            so.FindProperty("_burnTrailWidth").floatValue = c.BurnTrailWidth > 0f ? c.BurnTrailWidth : DefaultBurnTrailWidth;
            so.FindProperty("_wadesLava").boolValue = c.WadesLava;
            SerializedProperty huddle = so.FindProperty("_huddle");
            huddle.FindPropertyRelative("Radius").floatValue = c.Huddle.Radius;
            huddle.FindPropertyRelative("Mates").intValue = c.Huddle.Mates;
            huddle.FindPropertyRelative("BlastShare").floatValue = c.Huddle.BlastShare;
            WriteMend(so.FindProperty("_mend"), c.Mend);
            WriteSeal(so.FindProperty("_seal"), c.Seal);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);
            return enemy;
        }

        // What EnemyDefinition holds for a creature without a trail of its own.
        private const float DefaultBurnTrailWidth = 0.35f;

        private static void WriteHidden(SerializedProperty hidden, HiddenWindowSpec spec)
        {
            hidden.FindPropertyRelative("OpenSeconds").floatValue = spec.OpenSeconds;
            hidden.FindPropertyRelative("WarnSeconds").floatValue = spec.WarnSeconds;
            hidden.FindPropertyRelative("HiddenSeconds").floatValue = spec.HiddenSeconds;
            hidden.FindPropertyRelative("BlastShare").floatValue = spec.BlastShare;
            hidden.FindPropertyRelative("Stagger").floatValue = spec.Stagger;
        }

        private static BossAbilityDefinition CreateAbility(
            string id,
            BossAbilityKind kind,
            float interval,
            float firstDelay,
            float damage,
            float radius,
            float sweepSeconds,
            float range,
            EnemyDefinition minion,
            int minionCount,
            Color color,
            int targets = 3,
            float speedFactor = 1.5f,
            float trigger = 0.25f)
        {
            var ability = LoadOrCreate<BossAbilityDefinition>($"{DataRoot}/Enemies/Abilities/{id}.asset");
            var so = new SerializedObject(ability);
            so.FindProperty("_displayName").stringValue = Spaced(id);
            so.FindProperty("_kind").enumValueIndex = (int)kind;
            so.FindProperty("_interval").floatValue = interval;
            so.FindProperty("_firstDelay").floatValue = firstDelay;
            so.FindProperty("_damage").floatValue = damage;
            so.FindProperty("_radius").floatValue = radius;
            so.FindProperty("_sweepSeconds").floatValue = sweepSeconds;
            so.FindProperty("_range").floatValue = range;
            so.FindProperty("_minion").objectReferenceValue = minion;
            so.FindProperty("_minionCount").intValue = minionCount;
            so.FindProperty("_targetCount").intValue = targets;
            so.FindProperty("_speedFactor").floatValue = speedFactor;
            so.FindProperty("_triggerFraction").floatValue = trigger;
            so.FindProperty("_color").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ability);
            return ability;
        }

        // Nests of a liquid element snap to the nearest cell of that liquid that survived erosion; the others stay put.
        private static void WriteNests(SerializedProperty array, ElementNest[] nests, TerrainPatch[] kept)
        {
            array.arraySize = nests.Length;
            for (int i = 0; i < nests.Length; i++)
            {
                // A sinkhole (C2-F6) breaks open in plain ground: it stays where it is written, never moved into a liquid.
                TerrainKind wanted = LevelValidator.NestTerrain(nests[i].Element);
                Vector2Int cell = TerrainMap.IsLiquid(wanted) && !nests[i].IsSinkhole ? NearestOfKind(kept, nests[i].Cell, wanted) : nests[i].Cell;
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Cell").vector2IntValue = cell;
                element.FindPropertyRelative("Element").enumValueIndex = (int)nests[i].Element;
                element.FindPropertyRelative("OpensAtWave").intValue = nests[i].OpensAtWave;
            }
        }

        private static Vector2Int NearestOfKind(TerrainPatch[] patches, Vector2Int wanted, TerrainKind kind)
        {
            Vector2Int best = wanted;
            float bestSqr = float.MaxValue;
            foreach (TerrainPatch patch in patches)
            {
                if (patch.Kind != kind || patch.Cell.x < 0 || patch.Cell.y < 0)
                {
                    continue;
                }

                float sqr = (patch.Cell - wanted).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = patch.Cell;
                }
            }

            return best;
        }

        private static Vector2Int[] NestCells(ElementNest[] nests)
        {
            var cells = new Vector2Int[nests.Length];
            for (int i = 0; i < nests.Length; i++)
            {
                cells[i] = nests[i].Cell;
            }

            return cells;
        }
    }
}
