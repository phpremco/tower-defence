using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// What a squall looks like (S5, <see cref="LevelEventKind.Whiteout"/>), view only: while the schedule's whiteout
    /// hangs over the field the fog thickens and pales, and it thins again when the squall lifts. PLACEHOLDER, written
    /// outside Unity (needs Unity verification): the snow wall and the wind sound of the brief are still to be made;
    /// this is the least that lets a player see why the preview is blank.
    /// The view borrows the scene's fog: it notes what the fog was the moment a squall starts to close in, writes
    /// the fog only while it holds it, and hands back exactly what it took when the air is clear again or the view is
    /// destroyed. Whoever else sets the fog (the theme's lighting today) is never overwritten outside a squall.
    /// </summary>
    public sealed class LevelWeatherView : MonoBehaviour
    {
        // S5 M2: a veil, not a wall. At 3.5 times the level's fog (0.034 on Shard Ridge) the guns and gates were hard
        // to find at play zoom; the squall's cost is the blank preview, the field must stay readable. Under half of that.
        private const float FogFactor = 1.6f;
        private const float MinSquallFog = 0.016f;
        private const float PaleShare = 0.5f;
        private const float BlendSeconds = 4f;
        private static readonly Color SquallColour = new Color(0.78f, 0.84f, 0.92f);
        // The sheets outside the scene fog (liquids, boss marks) take this share of it (SquallFog.hlsl): the ice lakes
        // showed dark through the squall.
        private static readonly int SquallFogShareId = Shader.PropertyToID("_SquallFogShare");

        private LevelEventSchedule _schedule;
        private bool _held;
        private bool _clearFog;
        private Color _clearColour;
        private float _clearDensity;
        private float _ownDensity;
        private float _blend;
        private float _target;

        // The share of the squall's fog this squall brings (LevelEvent.FogThinned); kept while it lifts.
        private float _weight = 1f;

        public void Initialize(LevelContext context)
        {
            _schedule = context.Events;
            _schedule.WhiteoutChanged += OnWhiteoutChanged;
            // A squall over the first wave hangs before the level starts; the fog is taken in the first Update, once
            // the scene's own lighting has been set up.
            _target = _schedule.Whiteout != null ? 1f : 0f;
            _weight = _schedule.Whiteout != null ? 1f - _schedule.Whiteout.FogThinned : 1f;
            enabled = _target > 0f;
        }

        private void OnDestroy()
        {
            if (_schedule != null)
            {
                _schedule.WhiteoutChanged -= OnWhiteoutChanged;
            }

            Release();
        }

        private void OnWhiteoutChanged(LevelEvent squall, bool on)
        {
            _target = on ? 1f : 0f;
            _weight = 1f - squall.FogThinned;
            enabled = true;
        }

        private void Update()
        {
            if (!_held)
            {
                _held = true;
                _clearFog = RenderSettings.fog;
                _clearColour = RenderSettings.fogColor;
                _ownDensity = RenderSettings.fogDensity;
                // A scene without fog starts the squall from clear air, whatever density lies unused in its settings.
                _clearDensity = _clearFog ? _ownDensity : 0f;
            }

            _blend = Mathf.MoveTowards(_blend, _target, Time.deltaTime / BlendSeconds);
            if (_blend <= 0f && _target <= 0f)
            {
                // The air is as it was: hand the fog back and sleep until the next squall.
                Release();
                enabled = false;
                return;
            }

            float eased = Mathf.SmoothStep(0f, 1f, _blend) * _weight;
            RenderSettings.fog = true;
            RenderSettings.fogDensity = Mathf.Lerp(_clearDensity, Mathf.Max(MinSquallFog, _clearDensity * FogFactor), eased);
            RenderSettings.fogColor = Color.Lerp(_clearColour, SquallColour, eased * PaleShare);
            Shader.SetGlobalFloat(SquallFogShareId, eased);
        }

        // Gives the fog back as it was taken. Nothing to give back when no squall has touched it.
        private void Release()
        {
            if (!_held)
            {
                return;
            }

            _held = false;
            Shader.SetGlobalFloat(SquallFogShareId, 0f);
            RenderSettings.fog = _clearFog;
            RenderSettings.fogColor = _clearColour;
            RenderSettings.fogDensity = _ownDensity;
        }
    }
}
