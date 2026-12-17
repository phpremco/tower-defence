using System.Collections.Generic;
using Game.Towers;

namespace Game.Bosses
{
    /// <summary>What one boss did in its fight, for the probes, the tests and the views: counts only, no behaviour.</summary>
    public sealed class BossRecord
    {
        public int Burrows { get; internal set; }

        /// <summary>
        /// S5 P2: how many signature burrows really took it under the ground, counted in the frame it is hidden.
        /// <see cref="Burrows"/> counts every burrow that came due, the called-off ones too.
        /// </summary>
        public int WentUnder { get; internal set; }

        public int Dives { get; internal set; }
        public int Climbs { get; internal set; }

        /// <summary>Rams at a gate it cannot climb (GateBehaviour.Batter).</summary>
        public int Rams { get; internal set; }
        public int Hunts { get; internal set; }
        public int EggsLaid { get; internal set; }
        public int EggsHatched { get; internal set; }
        public int EggsShot { get; internal set; }
        public int GatesFrozen { get; internal set; }
        public int GatesShattered { get; internal set; }
        public int GatesThawed { get; internal set; }
        public int ArmourCracks { get; internal set; }
        public bool ArmourBroken { get; internal set; }
        public int Rage { get; internal set; }
        public int Volleys { get; internal set; }
        public int PadsOvergrown { get; internal set; }
        public int PadsCleaned { get; internal set; }
        public int SporesShot { get; internal set; }
        public bool Uprooted { get; internal set; }
        public int Splits { get; internal set; }
        public int ShardsKilled { get; internal set; }
        public bool Rejoined { get; internal set; }

        /// <summary>The rejoined giant's health against its full health, at the moment it formed.</summary>
        public float RejoinedShare { get; internal set; }
        public bool RoseFromRift { get; internal set; }
        public int BaseCrushes { get; internal set; }

        /// <summary>
        /// Round FIX1: how often the brain found it standing off its road with no act and sent it back there. A boss whose
        /// acts all end on the road keeps this at zero; the tests read it to tell a stranded boss from a working one.
        /// </summary>
        public int RoadReturns { get; internal set; }

        /// <summary>Round F9: the Frost Warden's freeze rings in its finale, the guns they froze, and whether it marched on the base.</summary>
        public int Rings { get; internal set; }
        public int GunsFrozen { get; internal set; }
        public bool Marched { get; internal set; }

        /// <summary>Every tower type it learned, in order (one per phase change).</summary>
        public List<TowerDefinition> Learned { get; } = new List<TowerDefinition>();

        /// <summary>Every gate it drained, in order (one per phase).</summary>
        public List<Tower> Drained { get; } = new List<Tower>();

        /// <summary>Its shards, in order of the split.</summary>
        public List<Game.Enemies.Enemy> Shards { get; } = new List<Game.Enemies.Enemy>();

        /// <summary>Every tower it threw, in order.</summary>
        public List<Tower> Thrown { get; } = new List<Tower>();

        /// <summary>Every tower it smashed into a wreck, in order.</summary>
        public List<Tower> Smashed { get; } = new List<Tower>();

        /// <summary>The most towers its effects reached at one moment (smashed, frozen) against the towers standing then.</summary>
        public float MostFieldShare { get; internal set; }

        public void Clear()
        {
            Burrows = WentUnder = Dives = Climbs = Rams = Hunts = 0;
            EggsLaid = EggsHatched = EggsShot = 0;
            GatesFrozen = GatesShattered = GatesThawed = ArmourCracks = Rage = 0;
            ArmourBroken = false;
            Volleys = PadsOvergrown = PadsCleaned = SporesShot = Splits = ShardsKilled = BaseCrushes = RoadReturns = 0;
            Uprooted = Rejoined = RoseFromRift = Marched = false;
            Rings = GunsFrozen = 0;
            RejoinedShare = 0f;
            Learned.Clear();
            Drained.Clear();
            Shards.Clear();
            MostFieldShare = 0f;
            Thrown.Clear();
            Smashed.Clear();
        }
    }
}
