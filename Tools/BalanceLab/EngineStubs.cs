// BalanceLab compiles the level specs outside Unity, as LayoutLab does. The specs name engine-side types (a level's
// events since S5 round B, its boss raid since round B9b); these stand-ins carry their shape and nothing else, so the
// balance tool needs no engine assembly. Same stand-ins as Tools/LayoutLab/EngineStubs.cs: change both together.
namespace UnityEngine
{
    public struct Vector2Int
    {
        public int x;
        public int y;

        public Vector2Int(int x, int y)
        {
            this.x = x;
            this.y = y;
        }
    }
}

namespace Game.Levels
{
    public enum LevelEventKind
    {
        Lightning = 0,
        Surge = 1,

        // S5, levels 11 to 20 (spec 3.9): as Game.Levels.LevelEventKind has them (the level-runtime draft); BossCameo
        // is the mechanics draft's.
        /// <summary>The wave preview and the lean call are blank for the span (level 12).</summary>
        Whiteout = 2,

        /// <summary>A pod lands on the first cell when the span's wave is cleared: Amount coins (level 15).</summary>
        SupplyDrop = 3,

        /// <summary>The ground shakes at the span's wave: decor cracks, no damage (levels 17, 19, 20).</summary>
        Quake = 4,

        /// <summary>The level's last boss shows itself on the first cell, takes fire for its window and leaves (level 20).</summary>
        BossCameo = 5,
    }

    public sealed class LevelEvent
    {
        public LevelEvent(LevelEventKind kind, int fromWave, int toWave, UnityEngine.Vector2Int[] cells = null, float delay = 6f, float seconds = 2f, float radius = 1.5f, float amount = 3f, int energy = 0)
        {
            Energy = energy;
            Amount = amount;
            Kind = kind;
            FromWave = fromWave;
            ToWave = toWave;
            Cells = cells ?? new UnityEngine.Vector2Int[0];
        }

        public static LevelEvent Whiteout(int fromWave, int toWave) => new LevelEvent(LevelEventKind.Whiteout, fromWave, toWave);

        public static LevelEvent SupplyDrop(int wave, UnityEngine.Vector2Int cell, int coins, int energy, float delay = 4f, float seconds = 5f) =>
            new LevelEvent(LevelEventKind.SupplyDrop, wave, wave, new[] { cell }, delay, seconds, amount: coins, energy: energy);

        // Specs v2 (Lichen Terraces): a pod whose coins differ per difficulty (Easy to Psycho); Amount keeps Medium's.
        public static LevelEvent SupplyDrop(int wave, UnityEngine.Vector2Int cell, int[] coinsPerDifficulty, int energy, float delay = 4f, float seconds = 5f) =>
            new LevelEvent(LevelEventKind.SupplyDrop, wave, wave, new[] { cell }, delay, seconds, amount: coinsPerDifficulty[coinsPerDifficulty.Length > 1 ? 1 : 0], energy: energy) { CoinsPerDifficulty = coinsPerDifficulty };

        public int[] CoinsPerDifficulty { get; private set; } = new int[0];

        public static LevelEvent Quake(int wave, float strength = 0.8f, float delay = 8f, float rumble = 3f, UnityEngine.Vector2Int[] cells = null) =>
            new LevelEvent(LevelEventKind.Quake, wave, wave, cells, delay, rumble, amount: strength);

        public static LevelEvent BossCameo(int wave, UnityEngine.Vector2Int cell, float delay = 8f, float telegraph = 6f, float exposed = 2.5f) =>
            new LevelEvent(LevelEventKind.BossCameo, wave, wave, new[] { cell }, delay, telegraph, amount: exposed);

        public int Energy { get; }
        public float Amount { get; }
        public LevelEventKind Kind { get; }
        public int FromWave { get; }
        public int ToWave { get; }
        public UnityEngine.Vector2Int[] Cells { get; }
    }

    /// <summary>Stand-in for Game.Levels.BossRaidSpot (ruling 196, round B9b): a level spec's raid wave and its road.</summary>
    public struct BossRaidSpot
    {
        public int Wave;
        public int PathIndex;

        public BossRaidSpot(int wave, int pathIndex)
        {
            Wave = wave;
            PathIndex = pathIndex;
        }

        public bool Exists => Wave > 0;
    }
}
