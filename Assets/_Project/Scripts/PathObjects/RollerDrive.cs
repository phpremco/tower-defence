using System;

namespace Game.PathObjects
{
    /// <summary>
    /// How a roller gets down its road (S5 3.6, the R.A.T.): it is dropped and inert for a moment, then drives with the
    /// creatures towards the base, never past the foremost creature at or ahead of it in its pace range (it escorts the
    /// head of a leak instead of driving through it), and at the road's end it either is used up, as every roller was,
    /// or parks there as a turret for a while. Two rules keep the escort from becoming a turret that never leaves:
    /// a creature behind it never holds it (it drives on), and the time it spends held back by a leader comes out of
    /// an escort budget; when that is spent it drives through to the road's end. Its life is therefore bounded by its
    /// drop, its escort budget, its road and its park time. Plain state and arithmetic without a scene;
    /// <see cref="PathObject"/> moves the object by what <see cref="Advance"/> returns. A roller with no drop, no pace
    /// range and no park time (the Lava Ball) drives exactly as before.
    /// </summary>
    public sealed class RollerDrive
    {
        /// <summary>The value of <c>leaderToGoal</c> for "no creature of its own road within the pace range".</summary>
        public const float NoLeader = float.NegativeInfinity;

        /// <summary>
        /// Cells a creature may be behind the roller and still count as level with it. Without it the creature it
        /// stands level with would read as behind by a rounding error, and the escort would drive off.
        /// </summary>
        public const float LevelTolerance = 0.05f;

        private float _dropRemaining;
        private float _parkSeconds;
        private float _parkRemaining;
        private float _escortRemaining;

        /// <summary>Raised once when the drop is over and the roller starts to work.</summary>
        public event Action Deployed;

        /// <summary>Raised once when it reaches the end of its road and stays there as a turret.</summary>
        public event Action Parked;

        /// <summary>Raised once when its escort budget is spent: from here it drives through to the end of its road.</summary>
        public event Action EscortSpent;

        /// <summary>True while it is being dropped: it does not move, ram or shoot.</summary>
        public bool IsDropping => _dropRemaining > 0f;

        /// <summary>True once it stands at the end of its road, until its park time is up.</summary>
        public bool IsParked { get; private set; }

        /// <summary>True when it is used up: at the road's end without a park time, or after it.</summary>
        public bool IsExpired { get; private set; }

        /// <summary>Seconds it may still be held back by a leader; zero for a roller that keeps nobody's pace.</summary>
        public float EscortRemaining => _escortRemaining;

        /// <summary>A new roller (a pooled object placed again). Raises nothing.</summary>
        /// <param name="dropSeconds">Seconds it is inert after it is placed; zero works at once.</param>
        /// <param name="parkSeconds">Seconds it stays at the road's end as a turret; zero is used up there.</param>
        /// <param name="escortSeconds">Seconds in all it may be held back by a leader; zero never holds back.</param>
        public void Reset(float dropSeconds, float parkSeconds, float escortSeconds)
        {
            _dropRemaining = dropSeconds > 0f ? dropSeconds : 0f;
            _parkSeconds = parkSeconds > 0f ? parkSeconds : 0f;
            _escortRemaining = escortSeconds > 0f ? escortSeconds : 0f;
            _parkRemaining = 0f;
            IsParked = false;
            IsExpired = false;
        }

        /// <summary>
        /// One step. Returns the distance to drive along the road now: nothing while it drops or stands parked, its
        /// speed otherwise, held back so it does not pass the leader for as long as its escort budget lasts.
        /// </summary>
        /// <param name="toGoal">Road still ahead of the roller to the end of its road.</param>
        /// <param name="leaderToGoal">
        /// Road still ahead, on the roller's own road, of the foremost creature within its pace range, or
        /// <see cref="NoLeader"/>: with nothing near it drives on at full speed.
        /// </param>
        public float Advance(float deltaTime, float speed, float toGoal, float leaderToGoal)
        {
            if (IsExpired || deltaTime <= 0f)
            {
                return 0f;
            }

            if (_dropRemaining > 0f)
            {
                _dropRemaining -= deltaTime;
                if (_dropRemaining <= 0f)
                {
                    _dropRemaining = 0f;
                    Deployed?.Invoke();
                }

                return 0f;
            }

            if (IsParked)
            {
                _parkRemaining -= deltaTime;
                IsExpired = _parkRemaining <= 0f;
                return 0f;
            }

            float full = speed * deltaTime;
            if (_escortRemaining <= 0f)
            {
                return full > 0f ? full : 0f;
            }

            float step = PacedStep(full, toGoal, leaderToGoal);
            if (step < full)
            {
                // Held back by a leader: this step is escort time, whether the leader walks or stands at a gate.
                _escortRemaining -= deltaTime;
                if (_escortRemaining <= 0f)
                {
                    _escortRemaining = 0f;
                    EscortSpent?.Invoke();
                }
            }

            return step;
        }

        /// <summary>The roller has reached the end of its road: it parks when it has a park time, and is used up when not.</summary>
        public void Arrive()
        {
            if (IsParked || IsExpired)
            {
                return;
            }

            if (_parkSeconds <= 0f)
            {
                IsExpired = true;
                return;
            }

            IsParked = true;
            _parkRemaining = _parkSeconds;
            Parked?.Invoke();
        }

        /// <summary>
        /// The step a roller takes with a leader in its pace range: as far as its speed allows, but never past a
        /// leader that is at or ahead of it. Level with it, it moves as the leader moves. A creature behind it is no
        /// leader: only what is at or ahead of the roller may hold it, so it drives on.
        /// </summary>
        public static float PacedStep(float step, float toGoal, float leaderToGoal)
        {
            if (step <= 0f)
            {
                return 0f;
            }

            if (float.IsNegativeInfinity(leaderToGoal))
            {
                return step;
            }

            float room = toGoal - leaderToGoal;
            if (room < -LevelTolerance)
            {
                return step;
            }

            return room <= 0f ? 0f : room < step ? room : step;
        }
    }
}
