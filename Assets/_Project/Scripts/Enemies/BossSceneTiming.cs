using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The scenes a boss gets each time it comes up. View only. A boss without a stop for a clip gets no scene for it.
    /// </summary>
    [Serializable]
    public sealed class BossSceneTiming
    {
        // The travel of a clip is measured once a frame, at 30 a second.
        private const float TravelStep = 1f / 30f;

        [SerializeField] private RiseStop[] _stops = new RiseStop[0];
        [Tooltip("World units the body may have travelled anywhere up to a stop. A clip whose travel was not measured has no safe stop.")]
        [SerializeField] [Min(0f)] private float _maxTravel = 0.06f;
        [SerializeField] private BossSceneLength _full = new BossSceneLength(0.5f, 0.8f, 1.2f);
        [Tooltip("A rise that can repeat, after the first scene of the fight.")]
        [SerializeField] private BossSceneLength _repeat = new BossSceneLength(0.2f, 1f, 0.5f);
        [Tooltip("Round C2-F9: each rise out of a pool is one held scene that ends with its roar (the Cinder Matriarch). Off: the rise plays on the game's clock.")]
        [SerializeField] private bool _heldRise;
        [Header("The cameo (its stand time is in the level event)")]
        [SerializeField] [Min(0.1f)] private float _cameoSinkSeconds = 0.9f;
        [SerializeField] [Min(0f)] private float _cameoRestSeconds = 0.3f;
        [Tooltip("Its first pose already stands above the ground: it slides up over this first share of its rise.")]
        [SerializeField] [Range(0.05f, 1f)] private float _cameoEmergeShare = 0.35f;
        [Tooltip("Clip seconds of its Roar shown once it stands, from and to: the roar without the clip's start and end, which are close to its idle. The end lies before the clip's own fade out.")]
        [SerializeField] private Vector2 _cameoRoar = new Vector2(0.4f, 1.6f);

        public BossSceneLength Full => _full;
        public BossSceneLength Repeat => _repeat;
        public bool HeldRise => _heldRise;
        public float CameoSinkSeconds => _cameoSinkSeconds;
        public float CameoRestSeconds => _cameoRestSeconds;
        public float CameoEmergeShare => _cameoEmergeShare;
        public Vector2 CameoRoar => _cameoRoar;

        /// <summary>The clip time a scene may show this rise clip to; false when it has none, or none that is safe.</summary>
        /// <param name="scale">World units per model unit.</param>
        public bool TryStop(ModelClipRole clip, ModelArtDefinition art, float scale, out float showTo)
        {
            for (int i = 0; i < _stops.Length; i++)
            {
                if (_stops[i].Clip == clip && ProblemOf(_stops[i], art, scale) == null)
                {
                    showTo = _stops[i].ShowTo;
                    return true;
                }
            }

            showTo = 0f;
            return false;
        }

        /// <summary>What is wrong with the stops against this boss's clips, or null.</summary>
        public string Problem(ModelArtDefinition art, float scale)
        {
            for (int i = 0; i < _stops.Length; i++)
            {
                string problem = ProblemOf(_stops[i], art, scale);
                if (problem != null)
                {
                    return problem;
                }
            }

            return null;
        }

        private string ProblemOf(RiseStop stop, ModelArtDefinition art, float scale)
        {
            int index = art != null ? art.IndexOf(stop.Clip) : -1;
            if (index < 0)
            {
                return $"no {stop.Clip} clip to stop";
            }

            ModelClip clip = art.Clips[index];
            if (stop.ShowTo <= 0f || stop.ShowTo >= clip.EventSeconds || stop.ShowTo >= clip.Length)
            {
                return $"{stop.Clip} must stop after its start and before its main moment";
            }

            // Not zero travel: unknown travel.
            if (!clip.HasTravel)
            {
                return $"the travel of {stop.Clip} was not measured, so no stop in it is known to be safe";
            }

            return MostTravel(clip, stop.ShowTo) * scale > _maxTravel ? $"the body travels more than {_maxTravel} before the stop of {stop.Clip}" : null;
        }

        // Anywhere on the way there, not only at the end: the pose is shown at every time up to the stop.
        private static float MostTravel(ModelClip clip, float until)
        {
            float most = Mathf.Abs(clip.TravelAt(until));
            for (float seconds = 0f; seconds < until; seconds += TravelStep)
            {
                most = Mathf.Max(most, Mathf.Abs(clip.TravelAt(seconds)));
            }

            return most;
        }
    }
}
