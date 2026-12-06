using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The cameo shown as the boss's real way out of a rock: where it stands, and its course on the scene's clock (the
    /// rock heaves, it rears up, roars, waits reared up and sinks). Plain state, no view.
    /// </summary>
    public sealed class CameoRise
    {
        // The rock that bursts and the rock it rises from are one and the same within this.
        private const float SameRock = 0.05f;

        private readonly BossSceneTiming _timing;
        private readonly float _roarSeconds;

        private CameoRise(BurrowRise rise, BossSceneTiming timing, float showTo)
        {
            Start = rise.Start;
            Facing = rise.Facing;
            ShowTo = showTo;
            _timing = timing;
            _roarSeconds = timing.CameoRoar.y - timing.CameoRoar.x;
        }

        public Vector3 Start { get; }
        public Vector3 Facing { get; }

        /// <summary>The time in its rise clip at which it stands reared up.</summary>
        public float ShowTo { get; }

        public float HeaveSeconds => _timing.Full.HeaveSeconds;

        /// <summary>The time in its Roar clip at which the roar starts.</summary>
        public float RoarFrom => _timing.CameoRoar.x;

        private float RiseSeconds => _timing.Full.RiseSeconds(ShowTo);

        /// <summary>
        /// Its way out at the spot nearest a point, as in its fight. Null, so that the plain cameo is shown, when the spot,
        /// its rock, the rise, a safe stop or the roar is missing, or when another rock than its own would burst.
        /// </summary>
        /// <param name="rock">The rock that bursts in the cameo.</param>
        public static CameoRise For(LevelDefinition level, EnemyDefinition boss, Vector3 point, Vector3 rock)
        {
            if (level == null || boss == null || boss.Boss == null || boss.Art == null)
            {
                return null;
            }

            BossSceneTiming timing = boss.Boss.Scene;
            float scale = boss.Scale * boss.Art.Scale;
            if (!timing.TryStop(ModelClipRole.SurfaceThrow, boss.Art, scale, out float showTo) || !HasRoar(boss.Art, timing.CameoRoar))
            {
                return null;
            }

            var landings = new BurrowLandings(level, boss.Boss.Burrow.SpotBesideRoad, boss.Boss.Burrow.GateClearance);
            if (!TryNearest(landings, point, out BurrowLanding landing) || !landing.Rock.HasValue
                || BossGeometry.FlatDistance(landing.Rock.Value, rock) > SameRock)
            {
                return null;
            }

            ModelClip clip = boss.Art.Clips[boss.Art.IndexOf(ModelClipRole.SurfaceThrow)];
            return new CameoRise(BurrowRise.At(landing, landings.Road, clip.AnchorForward * scale, clip.EndOffset.x * scale), timing, showTo);
        }

        // The part shown must end before the clip starts to fade out by itself.
        private static bool HasRoar(ModelArtDefinition art, Vector2 part)
        {
            int index = art.IndexOf(ModelClipRole.Roar);
            return index >= 0 && part.x >= 0f && part.y > part.x && part.y <= art.Clips[index].Length - ClipMixer.OnceFadeOutSeconds;
        }

        private static bool TryNearest(BurrowLandings landings, Vector3 point, out BurrowLanding nearest)
        {
            nearest = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < landings.All.Count; i++)
            {
                float distance = BossGeometry.FlatDistance(landings.All[i].SpotPoint, point);
                if (distance < best)
                {
                    best = distance;
                    nearest = landings.All[i];
                }
            }

            return landings.All.Count > 0;
        }

        /// <summary>How long it is shown when it is to stand this long, up to the rest after it.</summary>
        public float SecondsFor(float stand) => StandEnd(stand) + _timing.CameoSinkSeconds + _timing.CameoRestSeconds;

        /// <summary>When it starts to sink: never before its roar is done.</summary>
        public float StandEnd(float stand) => RiseSeconds + Mathf.Max(stand, _roarSeconds);

        /// <summary>The time in its rise clip at this age, outside the roar.</summary>
        public float PoseAt(float age) => Mathf.Clamp((age - HeaveSeconds) * _timing.Full.RiseRate, 0f, ShowTo);

        public bool RoarsAt(float age) => age >= RiseSeconds && age < RiseSeconds + _roarSeconds;

        /// <summary>The share of its depth it is still under the ground while it comes up: one to zero.</summary>
        public float UnderAt(float age) => 1f - Mathf.Clamp01(PoseAt(age) / (ShowTo * _timing.CameoEmergeShare));

        /// <summary>How far it has sunk, zero to one, this long after it started to.</summary>
        public float SunkAt(float age) => Mathf.Clamp01(age / _timing.CameoSinkSeconds);
    }
}
