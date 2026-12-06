using Game.Enemies;
using Game.Levels;

namespace Game.Bosses
{
    /// <summary>
    /// S5 P2 (rulings 178 and 180): one held scene that shows a boss's whole act, its entrance from the break-out at the rig
    /// or a burrow from the dive, to the frame it stands on its road. The boss acts on <see cref="Step"/>: an entrance waits
    /// while the camera glides there (the game is held, so the act waits), a burrow already dives (<see cref="Acting"/>),
    /// then the scene's own seconds while it shows, and big steps after a skip, so the rest of the act runs by the same
    /// code behind the quick glide home. State only; shown by
    /// <see cref="BossRiseScenes"/>.
    /// </summary>
    public sealed class BossTravelScene
    {
        /// <summary>Seconds of the act per frame after a skip: a whole entrance runs out within about a second.</summary>
        public const float SkipStep = 0.5f;

        /// <summary>The longest a travel scene may show; only a guard, its end is always told.</summary>
        public const float LongestSeconds = 30f;

        /// <summary>Seconds in which no press skips it, so the click that was placing a gun never does.</summary>
        public const float SkipGuardSeconds = 0.5f;

        public BossTravelScene(ContinentBossBrain brain, EnemyView view, bool entrance)
        {
            Brain = brain;
            View = view;
            Entrance = entrance;
        }

        public ContinentBossBrain Brain { get; }

        /// <summary>Its own: the brain is gone when its boss object is.</summary>
        public EnemyView View { get; }

        public bool Entrance { get; }

        public FocusMoment Moment { get; set; }

        /// <summary>True once the camera is there.</summary>
        public bool Started { get; set; }

        /// <summary>
        /// True when its act runs on the scene's seconds. An entrance waits for the camera, because its break-out is the first
        /// thing to be seen; a burrow dives while the camera glides there, so a fight burrow holds the game a glide shorter.
        /// </summary>
        public bool Acting => Started || !Entrance;

        /// <summary>True once a rise inside it has opened the ground.</summary>
        public bool OpenedRise { get; set; }

        /// <summary>True once it is finished, dropped or left with the level.</summary>
        public bool Done { get; set; }

        /// <summary>The act's seconds this frame, from the director's seconds this frame and whether the moment was skipped.</summary>
        public static float Step(bool started, bool skipped, float sceneSeconds)
        {
            if (skipped)
            {
                return sceneSeconds > 0f ? SkipStep : 0f;
            }

            return started ? sceneSeconds : 0f;
        }
    }
}
