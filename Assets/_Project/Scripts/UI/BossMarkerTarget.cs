using Game.Enemies;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// What the boss marker points at: the boss, or, from the warning of a surfacing until it breaks the ground, the
    /// place it will come up (ruling 193: burrows play live, the marker says where). A warning that is never answered
    /// lets go by itself a little after its seconds. Plain state without a scene.
    /// </summary>
    public sealed class BossMarkerTarget
    {
        /// <summary>Seconds past its own time a warning still holds the marker when no surfacing was told.</summary>
        public const float Grace = 1.5f;

        private float _left;
        private bool _wentUnder;

        /// <summary>
        /// True when the alarm's arrow may point at the level's boss entrance before the boss is there (ruling 195): not
        /// for a boss that comes up out of the ground elsewhere, which the arrow picks up once it is on the field.
        /// </summary>
        public static bool PointsAtEntrance(EnemyDefinition coming) => coming == null || coming.Boss == null || !coming.Boss.EntersFromTheGround;

        /// <summary>True while the marker points at a place it will come up.</summary>
        public bool Warning { get; private set; }

        /// <summary>That place; meaningful while <see cref="Warning"/>.</summary>
        public Vector3 Point { get; private set; }

        public void Warn(Vector3 point, float seconds)
        {
            Warning = true;
            Point = point;
            _left = seconds + Grace;
        }

        /// <summary>
        /// True from the moment a boss that comes up out of the ground is sent until it has broken out: the marker shows
        /// nothing meanwhile.
        /// </summary>
        public bool AwaitsEntrance { get; private set; }

        /// <summary>A boss is sent: one that enters from under the ground is waited for.</summary>
        public void Await(bool fromUnderTheGround)
        {
            AwaitsEntrance = fromUnderTheGround;
            _wentUnder = false;
        }

        /// <summary>Told each frame whether the boss is hidden: once it has been under and is up again the wait is over.</summary>
        public void See(bool concealed)
        {
            if (concealed)
            {
                _wentUnder = true;
            }
            else if (_wentUnder)
            {
                AwaitsEntrance = false;
            }
        }

        /// <summary>It broke the ground (or is gone): the marker follows the boss again.</summary>
        public void Clear()
        {
            Warning = false;
            AwaitsEntrance = false;
        }

        public void Tick(float deltaTime)
        {
            if (!Warning)
            {
                return;
            }

            _left -= deltaTime;
            if (_left <= 0f)
            {
                Warning = false;
            }
        }

        /// <summary>The point the marker follows now.</summary>
        public Vector3 Resolve(Vector3 boss) => Warning ? Point : boss;
    }
}
