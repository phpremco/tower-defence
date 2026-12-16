using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The snow of a squall (C3, Relay Nine), view only: while the schedule's whiteout hangs, flakes drive over the field
    /// as thick as the event asks (<see cref="LevelEvent.Snowfall"/>); a squall without snowfall has the fog of
    /// <see cref="LevelWeatherView"/> alone. The flakes are small, faint and quick, so creatures, health bars and build
    /// cells stay readable through the thickest of it. The wind blows the way the level's own motes drift.
    /// </summary>
    public sealed class SquallSnowView : MonoBehaviour
    {
        // At full snowfall. Low profile: fewer flakes, as the mist and the motes.
        private const float HeaviestRate = 900f;
        private const float LowProfileShare = 0.4f;
        private const int MaxFlakes = 2600;
        private const float MinSize = 0.1f;
        private const float MaxSize = 0.2f;
        private const float Alpha = 0.8f;
        private const float Height = 5f;
        private const float MarginCells = 4f;
        private const float MinLifetime = 1.8f;
        private const float MaxLifetime = 2.8f;
        private const float FallSpeed = 1.1f;
        private const float WindSpeed = 3.4f;
        private const float GustStrength = 0.5f;
        private const float GustFrequency = 0.25f;
        private static readonly Color Flake = new Color(0.92f, 0.96f, 1f, Alpha);

        private LevelEventSchedule _schedule;
        private LevelDefinition _level;
        private ParticleSystem _snow;

        /// <summary>The flakes; null until the first squall with snowfall.</summary>
        public ParticleSystem Snow => _snow;

        public void Initialize(LevelContext context)
        {
            _schedule = context.Events;
            _level = context.Level;
            _schedule.WhiteoutChanged += OnWhiteoutChanged;
            if (_schedule.Whiteout != null)
            {
                OnWhiteoutChanged(_schedule.Whiteout, true);
            }
        }

        private void OnDestroy()
        {
            if (_schedule != null)
            {
                _schedule.WhiteoutChanged -= OnWhiteoutChanged;
            }
        }

        // The flakes in the air finish their fall when the squall lifts: only the emission stops.
        private void OnWhiteoutChanged(LevelEvent squall, bool on)
        {
            if (squall.Snowfall <= 0f)
            {
                return;
            }

            if (_snow == null)
            {
                _snow = CreateSnow();
            }

            ParticleSystem.EmissionModule emission = _snow.emission;
            emission.rateOverTime = on ? HeaviestRate * squall.Snowfall * (ModelQuality.IsLow ? LowProfileShare : 1f) : 0f;
            if (on)
            {
                _snow.Play();
            }
        }

        private ParticleSystem CreateSnow()
        {
            var go = new GameObject("SquallSnow");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, Height, 0f);
            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(MinLifetime, MaxLifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(MinSize, MaxSize);
            main.startColor = Flake;
            main.maxParticles = MaxFlakes;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            Vector2 size = _level.WorldSize;
            float margin = MarginCells * _level.CellSize;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size.x + margin * 2f, Height, size.y + margin * 2f);

            VisualTheme theme = _level.Theme;
            float way = theme != null && theme.AmbientDrift.x < 0f ? -1f : 1f;
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = WindSpeed * way;
            velocity.y = -FallSpeed;
            velocity.z = 0f;

            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = GustStrength;
            noise.frequency = GustFrequency;

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            ParticleKit.UseCell(system, MarkerArt.ParticleCell.Mote);
            return system;
        }
    }
}
