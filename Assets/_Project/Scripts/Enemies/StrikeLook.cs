using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Round 88r, view only: the look of one <see cref="StrikeTheme"/>, in one table. What is thrown (the shape of
    /// the head, its streak, what it sheds on the way) and what the blow leaves (sparks, what breaks or splashes off,
    /// what rises after it, the mark on the ground). The strike colour of the creature tints all of it; the theme
    /// only says how hot the core burns. Nothing here knows a creature by name.
    /// </summary>
    public sealed class StrikeLook
    {
        /// <summary>The thrown head, as a scale on the model of the bolt (z along its flight).</summary>
        public Vector3 Head = Vector3.one;

        /// <summary>The streak behind the head: width in world units and how many seconds of flight it holds.</summary>
        public float StreakWidth = 0.12f;
        public float StreakSeconds = 0.22f;

        /// <summary>No head at all: a forked arc creeps to the target and snaps bright when it lands.</summary>
        public bool Lightning;

        /// <summary>What the head sheds on its way: cell, per second, how it falls (negative rises), size, seconds.</summary>
        public MarkerArt.ParticleCell ShedCell = MarkerArt.ParticleCell.Mote;
        public bool ShedCovering;
        public float ShedRate;
        public float ShedGravity = 1f;
        public float ShedSize = 0.1f;
        public float ShedSeconds = 0.5f;

        /// <summary>Thin bright streaks thrown off by the blow.</summary>
        public int Sparks = 20;
        public float SparkLength = 2.6f;
        public float SparkSpeed = 7f;
        public float SparkSeconds = 0.5f;

        /// <summary>What breaks or splashes off the target.</summary>
        public MarkerArt.ParticleCell ChipCell = MarkerArt.ParticleCell.Ember;
        public bool ChipCovering;
        public int Chips = 10;
        public float ChipGravity = 2.4f;
        public float ChipSpeed = 4f;
        public float ChipSize = 0.28f;
        public float ChipSeconds = 0.9f;
        public float ChipGlow = 4f;

        /// <summary>Chips that cover (no glow) take the strike colour mixed this far towards <see cref="ChipTint"/> (torn metal is grey).</summary>
        public float ChipTintShare;
        public Color ChipTint = Color.white;

        /// <summary>What rises off the target after the blow (smoke, steam, a spore cloud); zero for none.</summary>
        public int Wisps;
        public float WispSize = 0.5f;
        public float WispSeconds = 1.4f;

        /// <summary>The colour of the wisps: the strike colour mixed this far towards <see cref="WispTint"/>.</summary>
        public float WispTintShare = 0.7f;
        public Color WispTint = new Color(0.16f, 0.14f, 0.13f);

        /// <summary>The mark that stays under the target: its size in cells, the seconds it takes to fade, how bright it starts.</summary>
        public StrikeDecal Decal = StrikeDecal.Scorch;
        public float DecalSize = 1.5f;
        public float DecalSeconds = 1.6f;
        public float DecalGlow = 2.2f;

        /// <summary>How far the hottest part of the effect goes from the strike colour to <see cref="HotColour"/>.</summary>
        public float HotShare = 0.35f;
        public Color HotColour = new Color(1f, 0.96f, 0.88f);

        /// <summary>The edge of the mark under the target: it says what is coming.</summary>
        public MarkEdge Edge = MarkEdge.Fangs;

        /// <summary>What a slam sends along the ground.</summary>
        public StrikeRunner Runner = StrikeRunner.Fissure;

        private static readonly StrikeLook[] Looks =
        {
            // Claw: a spine or a bite. A short red flash, sparks, torn metal flying off the target and three short
            // gouges scored into the ground at its foot (round 88s: nothing stands over the target).
            new StrikeLook
            {
                Head = new Vector3(0.4f, 0.4f, 2.2f), StreakWidth = 0.07f, StreakSeconds = 0.12f,
                Sparks = 18, SparkLength = 2.4f, SparkSpeed = 6.5f, SparkSeconds = 0.32f,
                ChipCell = MarkerArt.ParticleCell.Mote, ChipCovering = true, Chips = 10, ChipGravity = 3.2f, ChipSpeed = 4.6f, ChipSize = 0.15f, ChipSeconds = 0.75f, ChipGlow = 1f,
                ChipTintShare = 0.8f, ChipTint = new Color(0.6f, 0.64f, 0.7f),
                Decal = StrikeDecal.Claw, DecalSize = 1f, DecalSeconds = 1.5f, DecalGlow = 1.3f,
                HotShare = 0.08f, Runner = StrikeRunner.Gouge, Edge = MarkEdge.Fangs,
            },
            // Molten: a bomb of lava that drips fire; it splashes in heavy burning drops and leaves a scorch that cools slowly.
            new StrikeLook
            {
                Head = new Vector3(1.15f, 1.15f, 1.15f), StreakWidth = 0.16f, StreakSeconds = 0.2f,
                ShedCell = MarkerArt.ParticleCell.Ember, ShedRate = 34f, ShedGravity = 1.6f, ShedSize = 0.12f, ShedSeconds = 0.45f,
                Sparks = 14, SparkLength = 2f, SparkSpeed = 5f, SparkSeconds = 0.45f,
                ChipCell = MarkerArt.ParticleCell.Ember, Chips = 16, ChipGravity = 3.4f, ChipSpeed = 4.6f, ChipSize = 0.3f, ChipSeconds = 1f, ChipGlow = 4.5f,
                Wisps = 5, WispSize = 0.55f, WispSeconds = 1.5f,
                Decal = StrikeDecal.Scorch, DecalSize = 1.7f, DecalSeconds = 2.4f, DecalGlow = 2.6f,
                HotShare = 0.45f, HotColour = new Color(1f, 0.93f, 0.55f), Edge = MarkEdge.Molten,
            },
            // Arc: nothing is thrown; the charge jumps. Many short hard sparks, a burn star that is gone in a blink.
            new StrikeLook
            {
                Lightning = true, StreakWidth = 0.17f,
                Sparks = 34, SparkLength = 3.4f, SparkSpeed = 9f, SparkSeconds = 0.28f,
                ChipCell = MarkerArt.ParticleCell.Mote, Chips = 8, ChipGravity = 0.4f, ChipSpeed = 2.2f, ChipSize = 0.12f, ChipSeconds = 0.4f, ChipGlow = 5f,
                Decal = StrikeDecal.Star, DecalSize = 2.1f, DecalSeconds = 1f, DecalGlow = 3.4f,
                HotShare = 0.6f, HotColour = new Color(1f, 0.9f, 0.97f), Edge = MarkEdge.Arc,
            },
            // Acid: a fat glob that drips on the way; it splats, clings, pools under the target and steams.
            new StrikeLook
            {
                Head = new Vector3(1.1f, 0.95f, 1.25f), StreakWidth = 0.13f, StreakSeconds = 0.16f,
                ShedCell = MarkerArt.ParticleCell.Drip, ShedCovering = true, ShedRate = 26f, ShedGravity = 2.2f, ShedSize = 0.16f, ShedSeconds = 0.5f,
                Sparks = 6, SparkLength = 1.6f, SparkSpeed = 4f, SparkSeconds = 0.35f,
                ChipCell = MarkerArt.ParticleCell.IchorSplat, ChipCovering = true, Chips = 9, ChipGravity = 1.1f, ChipSpeed = 2.2f, ChipSize = 0.5f, ChipSeconds = 1.15f, ChipGlow = 1f,
                Wisps = 7, WispSize = 0.4f, WispSeconds = 1.6f, WispTintShare = 0.45f, WispTint = new Color(0.8f, 0.9f, 0.6f),
                Decal = StrikeDecal.Pool, DecalSize = 1.5f, DecalSeconds = 2.6f, DecalGlow = 1f,
                HotShare = 0.2f, HotColour = new Color(1f, 1f, 0.6f), Runner = StrikeRunner.Ooze, Edge = MarkEdge.Drip,
            },
            // Crystal: a long faceted shard; it shatters into bright slivers and leaves a star of them.
            new StrikeLook
            {
                Head = new Vector3(0.5f, 0.5f, 2f), StreakWidth = 0.08f, StreakSeconds = 0.14f,
                ShedCell = MarkerArt.ParticleCell.Mote, ShedRate = 18f, ShedGravity = 0.2f, ShedSize = 0.07f, ShedSeconds = 0.3f,
                Sparks = 26, SparkLength = 3.6f, SparkSpeed = 8f, SparkSeconds = 0.5f,
                ChipCell = MarkerArt.ParticleCell.FrostMote, Chips = 12, ChipGravity = 1.8f, ChipSpeed = 4.4f, ChipSize = 0.22f, ChipSeconds = 0.7f, ChipGlow = 4.5f,
                Decal = StrikeDecal.Star, DecalSize = 1.8f, DecalSeconds = 1.6f, DecalGlow = 2.8f,
                HotShare = 0.6f, HotColour = Color.white, Edge = MarkEdge.Shards,
            },
            // Ember: a ball of flame with a tail of embers; a lick of flame stands on the target, then smoke.
            new StrikeLook
            {
                Head = new Vector3(1.25f, 1.25f, 1.5f), StreakWidth = 0.2f, StreakSeconds = 0.24f,
                ShedCell = MarkerArt.ParticleCell.Ember, ShedRate = 46f, ShedGravity = -0.5f, ShedSize = 0.14f, ShedSeconds = 0.5f,
                Sparks = 10, SparkLength = 1.8f, SparkSpeed = 4f, SparkSeconds = 0.4f,
                ChipCell = MarkerArt.ParticleCell.Ember, Chips = 18, ChipGravity = -1.4f, ChipSpeed = 1.6f, ChipSize = 0.34f, ChipSeconds = 0.7f, ChipGlow = 4.5f,
                Wisps = 7, WispSize = 0.6f, WispSeconds = 1.6f,
                Decal = StrikeDecal.Scorch, DecalSize = 1.4f, DecalSeconds = 1.6f, DecalGlow = 2.2f,
                HotShare = 0.5f, HotColour = new Color(1f, 0.95f, 0.5f), Edge = MarkEdge.Flames,
            },
            // Frost: a pale shard; it bursts into rime and leaves a frost star that lingers.
            new StrikeLook
            {
                Head = new Vector3(0.55f, 0.55f, 1.8f), StreakWidth = 0.09f, StreakSeconds = 0.16f,
                ShedCell = MarkerArt.ParticleCell.FrostMote, ShedRate = 24f, ShedGravity = 0.3f, ShedSize = 0.1f, ShedSeconds = 0.5f,
                Sparks = 18, SparkLength = 3f, SparkSpeed = 6.5f, SparkSeconds = 0.45f,
                ChipCell = MarkerArt.ParticleCell.FrostMote, Chips = 14, ChipGravity = 0.5f, ChipSpeed = 2.4f, ChipSize = 0.26f, ChipSeconds = 0.9f, ChipGlow = 3.5f,
                Wisps = 5, WispSize = 0.45f, WispSeconds = 1.3f, WispTintShare = 0.6f, WispTint = new Color(0.9f, 0.85f, 0.95f),
                Decal = StrikeDecal.Star, DecalSize = 1.7f, DecalSeconds = 1.8f, DecalGlow = 1.9f,
                HotShare = 0.55f, HotColour = new Color(1f, 0.95f, 1f), Edge = MarkEdge.Shards,
            },
            // Spore: a pod that trails dust and bursts into a slow cloud.
            new StrikeLook
            {
                Head = new Vector3(0.95f, 0.95f, 1.1f), StreakWidth = 0.1f, StreakSeconds = 0.14f,
                ShedCell = MarkerArt.ParticleCell.Spore, ShedRate = 30f, ShedGravity = -0.1f, ShedSize = 0.12f, ShedSeconds = 0.8f,
                Sparks = 4, SparkLength = 1.4f, SparkSpeed = 3f, SparkSeconds = 0.3f,
                ChipCell = MarkerArt.ParticleCell.Spore, Chips = 22, ChipGravity = -0.15f, ChipSpeed = 1.5f, ChipSize = 0.2f, ChipSeconds = 1.5f, ChipGlow = 2.2f,
                Wisps = 6, WispSize = 0.55f, WispSeconds = 1.8f, WispTintShare = 0.5f, WispTint = new Color(0.35f, 0.4f, 0.2f),
                Decal = StrikeDecal.Scorch, DecalSize = 1.3f, DecalSeconds = 1.5f, DecalGlow = 1.2f,
                HotShare = 0.2f, HotColour = new Color(1f, 1f, 0.7f), Edge = MarkEdge.Dots,
            },
            // Dust: a blast of grit; grains scatter and a cloud of sand hangs.
            new StrikeLook
            {
                Head = new Vector3(0.8f, 0.8f, 1.4f), StreakWidth = 0.14f, StreakSeconds = 0.14f,
                ShedCell = MarkerArt.ParticleCell.Mote, ShedCovering = true, ShedRate = 40f, ShedGravity = 0.4f, ShedSize = 0.16f, ShedSeconds = 0.5f,
                Sparks = 18, SparkLength = 1.5f, SparkSpeed = 5f, SparkSeconds = 0.4f,
                ChipCell = MarkerArt.ParticleCell.Mote, ChipCovering = true, Chips = 14, ChipGravity = 1.2f, ChipSpeed = 3f, ChipSize = 0.3f, ChipSeconds = 0.8f, ChipGlow = 1f,
                Wisps = 8, WispSize = 0.7f, WispSeconds = 1.5f, WispTintShare = 0.55f, WispTint = new Color(0.5f, 0.42f, 0.3f),
                Decal = StrikeDecal.None,
                HotShare = 0.25f, HotColour = new Color(1f, 0.95f, 0.75f), Edge = MarkEdge.Dots,
            },
        };

        public static StrikeLook For(StrikeTheme theme) => Looks[Mathf.Clamp((int)theme, 0, Looks.Length - 1)];

        /// <summary>How many themes have a look (for tests).</summary>
        public static int Count => Looks.Length;

        /// <summary>The hottest part of an effect in a strike colour.</summary>
        public Color Hot(Color strike) => Color.Lerp(strike, HotColour, HotShare);

        /// <summary>What breaks off the target, in a strike colour (covering chips only).</summary>
        public Color Chip(Color strike)
        {
            Color chip = Color.Lerp(strike, ChipTint, ChipTintShare);
            chip.a = 1f;
            return chip;
        }

        /// <summary>What rises after the blow, in a strike colour.</summary>
        public Color Wisp(Color strike)
        {
            Color wisp = Color.Lerp(strike, WispTint, WispTintShare);
            wisp.a = 1f;
            return wisp;
        }
    }
}
