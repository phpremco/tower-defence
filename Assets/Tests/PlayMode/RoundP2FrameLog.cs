using System.Collections.Generic;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using Game.UI;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2: what a boss's travel scene looked like at the end of every frame, after the LateUpdates (the focus
    /// director takes and gives back the hold in its own). <see cref="SceneFrameLog"/> plus the boss's place, the scene's
    /// stage, the unscaled step, the camera, the rig, the rocks and the HUD. A test that waits with "yield" sees a frame
    /// at another moment, so everything that must be exact per frame is read from here.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class RoundP2FrameLog : MonoBehaviour
    {
        public struct Entry
        {
            public int Frame;
            public float Real;
            public float Unscaled;
            public float SceneStep;
            public float Delta;
            public float Scale;
            public bool Held;
            public bool Paused;
            public bool Focus;
            public FocusTimeline.Stage Stage;
            public bool Line;
            public bool Beat;
            public int Asked;
            public string State;
            public float Clip;
            public bool HasBoss;
            public bool Hidden;
            public bool InScene;
            public Vector3 BossAt;
            public int WentUnder;
            public int Burrows;
            public int Thrown;
            public bool RigSmashed;
            public int Raised;
            public Vector3 CameraAt;
            public float CameraZoom;
            public bool Sheet;
            public float MaxHudAlpha;
            public int Barks;
        }

        private ContinentBossBrain _brain;
        private EnemyView _view;

        public List<Entry> Frames { get; } = new List<Entry>(16384);
        public LevelContext Context { get; set; }
        public BossDirector Director { get; set; }
        public BossIntroDirector Intro { get; set; }
        public CameraPanZoom Pan { get; set; }
        public ColonyRigView Rig { get; set; }
        public GameObject Sheet { get; set; }
        public List<CanvasGroup> Hud { get; set; }

        public void Watch(ContinentBossBrain brain)
        {
            _brain = brain;
            _view = brain.GetComponent<EnemyView>();
        }

        private void LateUpdate()
        {
            if (Director == null || Context == null)
            {
                return;
            }

            float alpha = 0f;
            if (Hud != null)
            {
                for (int i = 0; i < Hud.Count; i++)
                {
                    alpha = Hud[i] != null ? Mathf.Max(alpha, Hud[i].alpha) : alpha;
                }
            }

            FocusDirector focus = Context.Focus;
            bool boss = _brain != null;
            Frames.Add(new Entry
            {
                Frame = Time.frameCount,
                Real = Time.realtimeSinceStartup,
                Unscaled = Time.unscaledDeltaTime,
                SceneStep = focus != null ? focus.DeltaTime : 0f,
                Delta = Time.deltaTime,
                Scale = Time.timeScale,
                Held = Context.Held,
                Paused = Context.Paused,
                Focus = Context.FocusActive,
                Stage = focus != null && focus.IsActive ? focus.Stage : FocusTimeline.Stage.Idle,
                Line = Context.Dialogue != null && Context.Dialogue.IsPlaying,
                Beat = Intro != null && Intro.InBeat,
                Asked = Director.Scenes.Asked,
                State = boss ? _brain.State : string.Empty,
                Clip = _view != null ? _view.ScriptedTime : 0f,
                HasBoss = boss,
                Hidden = boss && _brain.Hidden,
                InScene = boss && _brain.InScene,
                BossAt = boss ? _brain.transform.position : Vector3.zero,
                WentUnder = boss ? _brain.Record.WentUnder : 0,
                Burrows = boss ? _brain.Record.Burrows : 0,
                Thrown = boss ? _brain.Thrown.Count : 0,
                RigSmashed = Rig != null && Rig.Smashed,
                Raised = Director.Spots != null ? Director.Spots.Raised : 0,
                CameraAt = Pan != null ? Pan.Focus : Vector3.zero,
                CameraZoom = Pan != null ? Pan.Zoom : 0f,
                Sheet = Sheet != null && Sheet.activeSelf,
                MaxHudAlpha = alpha,
                Barks = Intro != null ? Intro.Barks : 0,
            });
        }
    }
}
