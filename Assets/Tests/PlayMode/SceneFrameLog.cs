using System.Collections.Generic;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using Game.UI;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// What the game looked like at the end of every frame, after the LateUpdates. A test that waits with "yield" sees a
    /// frame at another moment, so nothing that must be exact per frame is checked that way.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class SceneFrameLog : MonoBehaviour
    {
        public struct Entry
        {
            public float Real;
            public float Delta;
            public float Scale;
            public bool Held;
            public bool Focus;
            public bool Line;
            public bool Beat;
            public int Asked;
            public string State;
            public float Clip;
            public bool HasBody;
            public float BodyY;
        }

        private ContinentBossBrain _brain;
        private EnemyView _view;

        public List<Entry> Frames { get; } = new List<Entry>(8192);
        public LevelContext Context { get; set; }
        public BossDirector Director { get; set; }
        public BossIntroDirector Intro { get; set; }

        public void Watch(ContinentBossBrain brain)
        {
            _brain = brain;
            _view = brain.GetComponent<EnemyView>();
        }

        private void LateUpdate()
        {
            if (Director == null)
            {
                return;
            }

            Transform body = Director.Spots != null ? Director.Spots.CameoBody : null;
            Frames.Add(new Entry
            {
                Real = Time.realtimeSinceStartup,
                Delta = Time.deltaTime,
                Scale = Time.timeScale,
                Held = Context.Held,
                Focus = Context.FocusActive,
                Line = Context.Dialogue != null && Context.Dialogue.IsPlaying,
                Beat = Intro != null && Intro.InBeat,
                Asked = Director.Scenes.Asked,
                State = _brain != null ? _brain.State : string.Empty,
                Clip = _view != null ? _view.ScriptedTime : 0f,
                HasBody = body != null,
                BodyY = body != null ? body.position.y : 0f,
            });
        }
    }
}
