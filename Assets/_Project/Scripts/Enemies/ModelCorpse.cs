using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// A dead imported creature: a pooled copy of its model takes the pose and place of the body at the moment it
    /// died and plays the death clip, held on its last frame, while its glow dies away over the frames the art names.
    /// A flyer falls to the ground as it plays (the clip rolls it, so nothing else spins it); the body lies a moment
    /// and then sinks into the ground. Ichor splashes where it fell. Pure view code, pooled per model by
    /// <see cref="EnemyDeathEffectPool"/>.
    /// </summary>
    public sealed class ModelCorpse : MonoBehaviour
    {
        private const float Gravity = 9.5f;
        private const float RestSeconds = 0.7f;
        private const float SinkSeconds = 0.8f;
        private const float SinkDepth = 0.6f;
        private const float SlideFriction = 3f;
        private const int SplashBase = 10;
        private const int SplashPerSize = 10;
        private const float SplashBrightness = 1.6f;

        private CreatureModel _model;
        private CreatureClips _clips;
        private ModelShedParts _shed;
        private CreatureVents _vents;
        private ParticleSystem _splash;
        private Action<ModelCorpse> _release;
        private EnemyDeathEffect.Request _request;
        private float _scale;
        private float _age;
        private float _clipSeconds;
        private float _fallSpeed;
        private Vector3 _slide;
        private bool _landed;
        private float _deathLookAt = -1f;
        private bool _deathLookShown;
        // Round F9: a kneeling body holds its last pose and breathes on until the level ends; it never sinks or goes back to the pool.
        private int _kneel = -1;
        private int _kneelLoop = -1;
        private float _kneelSeconds;
        private bool _kneeling;
        private bool _kneelLooping;

        public static ModelCorpse Create(Transform parent, ModelArtDefinition art, float scale, bool lowDetail)
        {
            var go = new GameObject($"{art.name}_corpse");
            go.transform.SetParent(parent, false);
            var corpse = go.AddComponent<ModelCorpse>();
            corpse._scale = scale;
            corpse._model = CreatureModel.Create(go.transform, art, scale, lowDetail);
            corpse._clips = new CreatureClips(corpse._model.Player, art, Array.Empty<string>());
            corpse._shed = art.ShedBones.Length > 0 ? new ModelShedParts(corpse._model) : null;
            corpse._vents = CreatureVents.Create(corpse._model, scale, lowDetail);
            int death = art.IndexOf(ModelClipRole.Death);
            corpse._clipSeconds = death >= 0 ? art.Clips[death].Length : 0f;
            // A body that releases its glow at its death (the Sealed One's white) swaps to that look at the clip's moment.
            corpse._kneel = art.IndexOf(ModelClipRole.Kneel);
            corpse._kneelLoop = art.IndexOf(ModelClipRole.KneelLoop);
            corpse._kneelSeconds = corpse._kneel >= 0 ? art.Clips[corpse._kneel].Length : 0f;
            corpse._deathLookAt = death >= 0 && art.EmissionSet(art.DeathEmissionSet) != null ? art.Clips[death].EventSeconds : -1f;
            return corpse;
        }

        /// <summary>Lays the corpse where the body was, facing the way it faced, and starts the fall.</summary>
        public void Play(Vector3 position, Quaternion rotation, float scale, EnemyDeathEffect.Request request, Action<ModelCorpse> release)
        {
            _request = request;
            _release = release;
            _age = 0f;
            _fallSpeed = 0f;
            _landed = position.y <= request.GroundY + 0.01f;
            _slide = new Vector3(request.Momentum.x, 0f, request.Momentum.z);
            transform.SetPositionAndRotation(position, rotation);
            _model.Root.localScale = Vector3.one * scale;
            _model.SetGlow(1f);
            _model.SetOverlay(Color.white, 0f);
            _model.SetEmissionSet(null, ModelQuality.IsLow);
            _deathLookShown = false;
            _clips.Restart();
            // The fall blends out of the pose the body died in (mid-stride, mid-flinch) rather than out of a fresh idle.
            _model.Player.CopyFrom(request.Pose);
            _kneeling = request.Kneel && _kneel >= 0;
            _kneelLooping = false;
            _clips.Scripted = _kneeling;
            if (_kneeling)
            {
                _model.Player.PlayOnce(_kneel, 0f, true);
            }
            else
            {
                _clips.Die();
            }

            _model.Player.Wake();
            _shed?.SetShed(request.Shed);
            _vents?.Restart();
            _model.Player.Evaluate();
            Splash(position);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            _clips.Tick(dt, 0f, false, false, _scale);
            FadeGlow();
            ShowDeathLook();
            FadeVents();
            Fall(dt);
            if (_kneeling)
            {
                Kneel();
                return;
            }

            float lieUntil = _clipSeconds + RestSeconds;
            if (_age <= lieUntil)
            {
                return;
            }

            float sink = Mathf.Clamp01((_age - lieUntil) / SinkSeconds);
            Vector3 position = transform.position;
            position.y = _request.GroundY - sink * sink * SinkDepth * _scale;
            transform.position = position;
            if (sink >= 1f)
            {
                _release?.Invoke(this);
            }
        }

        // Down on its knees, then breathing on that pose for as long as the level lasts.
        private void Kneel()
        {
            if (_kneelLooping || _age < _kneelSeconds || _kneelLoop < 0)
            {
                return;
            }

            _kneelLooping = true;
            _model.Player.StopOnce();
            _model.Player.Loop(_kneelLoop, 1f);
        }

        // The death clip keys the shed parts at full size; the ones the creature had lost stay off.
        private void LateUpdate() => _shed?.Apply();

        private void ShowDeathLook()
        {
            if (_deathLookShown || _deathLookAt < 0f || _age < _deathLookAt)
            {
                return;
            }

            _deathLookShown = true;
            _model.SetEmissionSet(_model.Art.EmissionSet(_model.Art.DeathEmissionSet), ModelQuality.IsLow);
        }

        // The craters keep smoking for a moment after the death and die down; the puffs already out live their life.
        private void FadeVents()
        {
            if (_vents != null)
            {
                _vents.SetStrength(1f - Mathf.Clamp01(_age / _vents.DeathFadeSeconds));
            }
        }

        private void FadeGlow()
        {
            Vector2 fade = _model.Art.DeathFade;
            if (!_model.Art.FadesOnDeath)
            {
                return;
            }

            float t = Mathf.Clamp01((_age - fade.x) / (fade.y - fade.x));
            // Ease out: the glow drops quickly at first and lingers faintly at the end.
            float left = 1f - t;
            _model.SetGlow(left * left);
        }

        // A flyer drops out of the air under gravity; a walker slides a little with its last step.
        private void Fall(float dt)
        {
            Vector3 position = transform.position;
            position += _slide * dt;
            _slide = Vector3.MoveTowards(_slide, Vector3.zero, SlideFriction * dt);
            if (!_landed)
            {
                _fallSpeed += Gravity * dt;
                position.y -= _fallSpeed * dt;
                if (position.y <= _request.GroundY)
                {
                    position.y = _request.GroundY;
                    _landed = true;
                    Splash(position);
                }
            }

            transform.position = position;
        }

        private void Splash(Vector3 at)
        {
            if (_splash == null)
            {
                _splash = ParticleKit.UseCell(ParticleKit.Create(transform, "Splash", Vector3.zero, Color.white, 0.45f, 0.9f, 0.05f, 0.13f, 1.5f, 3.5f, 1.6f, 80, 0.2f), MarkerArt.ParticleCell.Drip);
            }

            ParticleSystem.MainModule main = _splash.main;
            Color glow = _request.Blood * SplashBrightness;
            glow.a = 1f;
            main.startColor = glow;
            _splash.transform.position = at + Vector3.up * (0.2f * _scale);
            _splash.Emit(SplashBase + Mathf.RoundToInt(SplashPerSize * _request.Size));
        }

        private void OnDestroy() => _model?.Dispose();
    }
}
