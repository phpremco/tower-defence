using System;
using System.Collections.Generic;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The short wordless scene each time a boss comes up: the game is held, the camera goes there, the ground heaves, and
    /// the boss's real body rears up in its hole; then the game plays the same rise from where it was, and the crawl out
    /// is live. View only: it never moves, hurts or spawns anything, and the game never waits for it. Without a focus
    /// director (bots, tools, the practice arena) only <see cref="Opened"/> is raised, at once.
    /// S5 P2 (rulings 178 and 180): a boss that asks for it (<see cref="ContinentBossBrain.SceneBegun"/>: its entrance, a
    /// burrow) gets one held travel scene instead, which follows it through the whole act on the scene's clock and gives
    /// the game back in the frame it lands; a rise inside it asks no scene of its own and only opens the ground.
    /// </summary>
    public sealed class BossRiseScenes : MonoBehaviour
    {
        private sealed class Scene
        {
            public ContinentBossBrain Brain;
            // Its own: the brain is gone when its boss object is.
            public EnemyView View;
            public BossRise Rise;
            public BossSceneLength Length;
            public float ShowTo;
            public float Age;
            public bool IsOpened;
        }

        private readonly List<ContinentBossBrain> _watched = new List<ContinentBossBrain>();
        // The bosses that have had a scene in this fight.
        private readonly HashSet<ContinentBossBrain> _shown = new HashSet<ContinentBossBrain>();
        private LevelContext _context;
        private Scene _scene;
        private BossTravelScene _travel;

        /// <summary>Raised when the ground gives way: as the pose starts to move, or at once without a scene. Once per rise at most.</summary>
        public event Action<BossRise> Opened;

        /// <summary>Raised instead of <see cref="Opened"/> when the boss or the level is gone before the ground gave way.</summary>
        public event Action Cancelled;

        /// <summary>How many scenes were asked for, for tests and probes.</summary>
        public int Asked { get; private set; }

        public void Initialize(LevelContext context) => _context = context;

        /// <summary>A boss enters. Called before its brain begins; a pooled boss is never listened to twice.</summary>
        public void Watch(ContinentBossBrain brain)
        {
            _shown.Remove(brain);
            if (!_watched.Contains(brain))
            {
                _watched.Add(brain);
                brain.Rising += OnRising;
                brain.SceneBegun += OnSceneBegun;
                brain.SceneLeaving += OnSceneLeaving;
                brain.SceneEnded += OnSceneEnded;
            }
        }

        // ---------------------------------------------------------------- the travel scene (S5 P2)

        private void OnSceneBegun(ContinentBossBrain brain, bool entrance)
        {
            FocusDirector focus = _context.Focus;
            if (focus == null || _context.Outcome != LevelOutcome.Running || _travel != null)
            {
                return;
            }

            var travel = new BossTravelScene(brain, brain.View, entrance);
            Vector3 last = brain.transform.position;
            travel.Moment = FocusMoment.Told(
                () => last = travel.Brain != null ? travel.Brain.transform.position : last,
                BossTravelScene.LongestSeconds,
                BossTravelScene.SkipGuardSeconds,
                () => travel.Started = true,
                () => EndTravel(travel),
                () => IsValid(travel),
                () => EndTravel(travel));
            _travel = travel;
            Asked++;
            _shown.Add(brain);
            brain.EnteredThroughScene |= entrance;
            System.Func<float> clock = () => BossTravelScene.Step(travel.Acting, focus != null && focus.WasSkipped(travel.Moment), focus != null ? focus.DeltaTime : 0f);
            brain.SetSceneClock(clock);
            if (travel.View != null)
            {
                travel.View.SceneClock = clock;
            }

            SceneBursts(true);
            focus.ShowNow(travel.Moment);
        }

        private void OnSceneLeaving(ContinentBossBrain brain)
        {
            if (_travel != null && _travel.Brain == brain)
            {
                _context.Focus?.Leave(_travel.Moment);
            }
        }

        private void OnSceneEnded(ContinentBossBrain brain)
        {
            if (_travel != null && _travel.Brain == brain)
            {
                BossTravelScene travel = _travel;
                ReleaseClocks(travel);
                _context.Focus?.Over(travel.Moment);
            }
        }

        private bool IsValid(BossTravelScene travel) =>
            this != null && !travel.Done && travel.Brain != null && travel.Brain.Alive && _context.Outcome == LevelOutcome.Running;

        // Finished (shown, skipped or cut short) or dropped before it began: the clocks go back and, when no ground was
        // opened in it, the rock it announced lies down again.
        private void EndTravel(BossTravelScene travel)
        {
            if (travel.Done)
            {
                return;
            }

            travel.Done = true;
            ReleaseClocks(travel);
            if (_travel == travel)
            {
                _travel = null;
            }

            if (!travel.OpenedRise && (travel.Brain == null || !travel.Brain.Alive))
            {
                Cancelled?.Invoke();
            }
        }

        private void ReleaseClocks(BossTravelScene travel)
        {
            if (travel.Brain != null)
            {
                travel.Brain.SetSceneClock(null);
            }

            if (travel.View != null)
            {
                travel.View.SceneClock = null;
            }

            SceneBursts(false);
        }

        private void SceneBursts(bool on)
        {
            if (_context.Projectiles != null)
            {
                _context.Projectiles.SceneTime = on;
            }
        }

        // ---------------------------------------------------------------- the rise's own short scene

        private void OnRising(ContinentBossBrain brain, BossRise rise)
        {
            if (_travel != null && _travel.Brain == brain)
            {
                // Inside its travel scene the rise is shown by that scene, on its clock: the ground opens at once.
                _travel.OpenedRise = true;
                Opened?.Invoke(rise);
                return;
            }

            FocusDirector focus = _context.Focus;
            if (rise.PlaysLive || focus == null || _context.Outcome != LevelOutcome.Running || !TryStop(brain, rise.Clip, out float showTo))
            {
                Opened?.Invoke(rise);
                return;
            }

            BossSceneTiming timing = brain.Boss.Scene;
            bool isFirst = _shown.Add(brain);
            var scene = new Scene
            {
                Brain = brain,
                View = brain.View,
                Rise = rise,
                Length = rise.Repeats && !isFirst ? timing.Repeat : timing.Full,
                ShowTo = showTo,
            };
            Asked++;
            focus.ShowNow(new FocusMoment(
                rise.Hole,
                scene.Length.SecondsFor(showTo),
                () => Begin(scene),
                () => Finish(scene),
                () => IsValid(scene),
                () => Cancelled?.Invoke()));
        }

        private static bool TryStop(ContinentBossBrain brain, ModelClipRole clip, out float showTo)
        {
            EnemyDefinition definition = brain.Enemy.Definition;
            showTo = 0f;
            return definition.Art != null
                && brain.Boss.Scene.TryStop(clip, definition.Art, definition.Scale * definition.Art.Scale, out showTo);
        }

        // Also false when this component itself is gone, so a scene without its director of bosses never holds the game.
        private bool IsValid(Scene scene) =>
            this != null && scene.Brain != null && scene.Brain.Alive && _context.Outcome == LevelOutcome.Running;

        private void Begin(Scene scene)
        {
            if (!IsValid(scene))
            {
                return;
            }

            _scene = scene;
            scene.View.BeginPoseLead(scene.Rise.Clip);
        }

        // Also after a skip on the way there, when it never began.
        private void Finish(Scene scene)
        {
            Settle(scene);
            if (_scene == scene)
            {
                _scene = null;
            }
        }

        private void Update()
        {
            if (_scene == null)
            {
                return;
            }

            FocusDirector focus = _context.Focus;
            if (focus == null || focus.Stage != FocusTimeline.Stage.Showing || !IsValid(_scene))
            {
                // Skipped, on its way back, or cut short: the pose stays where it is.
                Settle(_scene);
                _scene = null;
                return;
            }

            Play(_scene, focus.DeltaTime);
        }

        private void Play(Scene scene, float dt)
        {
            scene.Age += dt;
            float risen = Mathf.Min(dt, scene.Age - scene.Length.HeaveSeconds);
            if (risen > 0f)
            {
                Open(scene);
                scene.View.AdvancePoseLead(risen, scene.Length.RiseRate, scene.ShowTo);
            }
        }

        // The end of a scene, however it came: the ground is open before the game goes on, or nothing stays raised for it.
        private void Settle(Scene scene)
        {
            if (IsValid(scene))
            {
                Open(scene);
                return;
            }

            if (scene.View != null && (scene.Brain == null || !scene.Brain.Alive))
            {
                scene.View.EndPoseLead();
            }

            if (!scene.IsOpened)
            {
                scene.IsOpened = true;
                Cancelled?.Invoke();
            }
        }

        private void Open(Scene scene)
        {
            if (!scene.IsOpened)
            {
                scene.IsOpened = true;
                Opened?.Invoke(scene.Rise);
            }
        }

        // The focus director sees that its moment is no longer valid and lets the game go by itself; a pose that is
        // ahead is caught up with by the game's own clock.
        private void OnDestroy()
        {
            for (int i = 0; i < _watched.Count; i++)
            {
                if (_watched[i] != null)
                {
                    _watched[i].Rising -= OnRising;
                    _watched[i].SceneBegun -= OnSceneBegun;
                    _watched[i].SceneLeaving -= OnSceneLeaving;
                    _watched[i].SceneEnded -= OnSceneEnded;
                }
            }

            if (_travel != null)
            {
                _travel.Done = true;
                ReleaseClocks(_travel);
                _travel = null;
            }

            _watched.Clear();
            _scene = null;
            Opened = null;
            Cancelled = null;
        }
    }
}
