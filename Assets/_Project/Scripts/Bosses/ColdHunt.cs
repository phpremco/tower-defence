using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Which tower a boss that hates the cold goes for (Docs/BOSSES.md, Cinder Matriarch): the nearest standing tower that
    /// chills, or none (then she walks the road), and how many she may smash in one fight: one per approach and never more
    /// than about a quarter of the towers. Round C2-F9 (ruling 179): only a cold tower the player can answer, one with a
    /// gun that shoots ground standing near it, and only within her hunting reach, so a hunt never takes her where nothing
    /// fires. Pure logic over plain candidates, so the tests need no scene.
    /// </summary>
    public static class ColdHunt
    {
        /// <summary>One tower as the hunt sees it.</summary>
        public readonly struct Candidate
        {
            public Candidate(Vector3 position, bool cold, bool standing)
                : this(position, cold, standing, true)
            {
            }

            public Candidate(Vector3 position, bool cold, bool standing, bool answered)
            {
                Position = position;
                Cold = cold;
                Standing = standing;
                Answered = answered;
            }

            public Vector3 Position { get; }

            /// <summary>It slows what it hits (a Cryo, a Cryo Beam): what she hunts.</summary>
            public bool Cold { get; }

            /// <summary>Not wrecked, not thrown, not already marked for another boss effect.</summary>
            public bool Standing { get; }

            /// <summary>Guns that shoot ground stand near it (<see cref="IsAnswered"/>): the fight there is one the player can take.</summary>
            public bool Answered { get; }
        }

        /// <summary>True for a tower that chills what it hits, at any of its levels.</summary>
        public static bool IsCold(float slowFactor, IReadOnlyList<float> levelSlowFactors)
        {
            if (slowFactor < 1f)
            {
                return true;
            }

            for (int i = 0; i < levelSlowFactors.Count; i++)
            {
                if (levelSlowFactors[i] > 0f && levelSlowFactors[i] < 1f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True when she has come far enough along the road since she last left it to hunt again (round PT2): the fight
        /// moves on between two hunts. Nothing is asked of her before her first one (<see cref="NeverLeft"/>).
        /// </summary>
        /// <param name="leftAt">How far along the road she was when she set out last.</param>
        public static bool HasAdvanced(float leftAt, float now, float needed) => leftAt <= NeverLeft || now - leftAt >= needed;

        /// <summary>The place on the road of a boss that has not left it yet.</summary>
        public const float NeverLeft = -1f;

        /// <summary>Index of the nearest standing cold tower, or -1: no cold on the field, she takes the road.</summary>
        public static int Choose(Vector3 from, IReadOnlyList<Candidate> towers) => Choose(from, towers, float.PositiveInfinity);

        /// <summary>
        /// Index of the nearest standing, answered cold tower no further than <paramref name="reach"/> (flat), or -1: she
        /// takes the road on to the base.
        /// </summary>
        public static int Choose(Vector3 from, IReadOnlyList<Candidate> towers, float reach)
        {
            int best = -1;
            float bestSqr = float.PositiveInfinity;
            for (int i = 0; i < towers.Count; i++)
            {
                Candidate tower = towers[i];
                if (!tower.Cold || !tower.Standing || !tower.Answered)
                {
                    continue;
                }

                float dx = tower.Position.x - from.x;
                float dz = tower.Position.z - from.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr && sqr <= reach * reach)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>
        /// True when at least <paramref name="minGuns"/> of the guns (positions of standing guns that shoot ground, cold ones
        /// and gates left out by the caller) stand within <paramref name="reach"/> of a point (flat): a place she may be
        /// drawn to, because the player has an answer there (ruling 179).
        /// </summary>
        public static bool IsAnswered(Vector3 at, IReadOnlyList<Vector3> guns, float reach, int minGuns)
        {
            int count = 0;
            float reachSqr = reach * reach;
            for (int i = 0; i < guns.Count; i++)
            {
                float dx = guns[i].x - at.x;
                float dz = guns[i].z - at.z;
                if (dx * dx + dz * dz <= reachSqr && ++count >= minGuns)
                {
                    return true;
                }
            }

            return minGuns <= 0;
        }

        /// <summary>How many towers she may smash in one fight with this many towers standing: at least one, else a quarter.</summary>
        public static int SmashCap(int towers) => Mathf.Max(1, Mathf.FloorToInt(towers * BossDefinition.MaxFieldShare));

        /// <summary>True while she may set out again: below the cap and her cooldown since the last smash run out.</summary>
        public static bool MayHunt(int smashed, int towersAtStart, float sinceLastSmash, float cooldown) =>
            smashed < SmashCap(towersAtStart) && sinceLastSmash >= cooldown;
    }
}
