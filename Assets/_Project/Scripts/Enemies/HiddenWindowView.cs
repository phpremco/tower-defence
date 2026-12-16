using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// Shows a <see cref="HiddenWindow"/> (view only). The telegraph is the creature's own dig clip, timed so that it
    /// is under exactly when the logic says it is gone, with sand thrown up around it. While it is hidden the body, its
    /// shadow and its bar are off and a sand wake travels where it is: a moving mound of earth with a pale dust lip round
    /// its foot, pale clods flicked off it and a thin trail of churned dust behind, so the player always sees where it
    /// will come up (C2-F3, ruling 224: the plume alone read as a faint dark smudge). Coming up is the emerge clip in a
    /// burst of pale dust and clods as the mound sinks; a creature forced up at a gate comes up the same way. The wake
    /// hangs beside the creature (it must not scale with the body) and is cleared whenever the creature leaves the field.
    /// </summary>
    [RequireComponent(typeof(HiddenWindow))]
    public sealed class HiddenWindowView : MonoBehaviour
    {
        // Churned earth trailing behind (a mid tone), the pale grit and the dust lip thrown out of it: all matte, never
        // glowing (the wake is ground, not energy). The mound carries the read on any ground: lit from above it has a pale
        // crown and a dark flank and casts a shadow. Its colours are the continent's ground (DiggerWakeLook).
        private static readonly DiggerWakeLook Sand = new DiggerWakeLook();

        private const float SprayRate = 18f;
        private const float ClodRate = 40f;
        private const float LipRate = 34f;
        private const float DigRateShare = 0.6f;
        // The Low profile throws about half of the sand; the mound itself is never thinned, so the wake still reads there.
        private const float LowRateShare = 0.55f;
        private const int SurfaceBurst = 16;
        private const int DiveBurst = 8;
        private const int MaxSpray = 60;
        private const int MaxClods = 90;
        private const int MaxLip = 70;
        private const float EmergeFallbackSeconds = 0.5f;
        private const float WakeLift = 0.04f;

        // The mound, in cells of the creature's own scale: wider than its body, longer along its way, about a third as high.
        private const float MoundWidth = 1.05f;
        private const float MoundLength = 1.4f;
        private const float MoundHeight = 0.38f;
        private const float MoundRimStrength = 0.3f;
        private const float MoundSmoothness = 0.05f;
        // How much of the mound the dig raises before the creature is gone, and how fast it rises and sinks (shares a second).
        private const float DigMound = 0.35f;
        private const float MoundRise = 4f;
        private const float MoundSink = 2.5f;
        // A churning pulse that makes a still heap read as something moving under it.
        private const float ChurnRate = 9f;
        private const float ChurnDepth = 0.08f;
        private const float TurnMinMove = 0.0005f;

        // One matte material per ground, shared by every digger that wears it.
        private static readonly Dictionary<Color, Material> MoundMaterials = new Dictionary<Color, Material>();

        // Clumps of turned earth riding the mound (in the mound's unit space: x and z across, y up the dome), of the heap's
        // own earth: their light and shadow break its face into ground, where a darker colour read as spots on a cap.
        private static readonly Vector4[] Clumps =
        {
            new Vector4(0.12f, 0.8f, 0.1f, 0.24f), new Vector4(-0.18f, 0.75f, -0.05f, 0.2f), new Vector4(0.02f, 0.66f, -0.27f, 0.18f),
            new Vector4(-0.05f, 0.7f, 0.24f, 0.16f), new Vector4(0.24f, 0.62f, -0.14f, 0.15f),
        };

        private const float ClumpHeight = 1.6f;

        private readonly EnemyAttachments _attachments = new EnemyAttachments();
        private HiddenWindow _window;
        private Enemy _enemy;
        private EnemyView _view;
        private ParticleSystem _spray;
        private ParticleSystem _clods;
        private ParticleSystem _lip;
        private Transform _mound;
        private float _moundNow;
        private float _moundTarget;
        private Vector3 _lastAt;
        private float _scale = 1f;
        private float _emergeLeft;
        private bool _scripted;
        private bool _wake;
        private DiggerWakeLook _look = Sand;

        /// <summary>The colours of the ground it digs through; without a call (or with none) it is sand. Call it before the first window.</summary>
        public void Wear(DiggerWakeLook look) => _look = look ?? Sand;

        private void Awake()
        {
            _window = GetComponent<HiddenWindow>();
            _enemy = GetComponent<Enemy>();
            _view = GetComponent<EnemyView>();
            _window.Warned += OnWarned;
            _window.Hid += OnHid;
            _window.Surfaced += OnSurfaced;
            _enemy.Initialized += OnInitialized;
            _enemy.Deactivated += OnDeactivated;
        }

        private void OnDestroy()
        {
            if (_window != null)
            {
                _window.Warned -= OnWarned;
                _window.Hid -= OnHid;
                _window.Surfaced -= OnSurfaced;
            }

            if (_enemy != null)
            {
                _enemy.Initialized -= OnInitialized;
                _enemy.Deactivated -= OnDeactivated;
            }

            // The wake lies beside the creature on the field, so it does not go with the creature's own object.
            if (_spray != null)
            {
                Destroy(_spray.gameObject);
            }

            if (_clods != null)
            {
                Destroy(_clods.gameObject);
            }

            if (_lip != null)
            {
                Destroy(_lip.gameObject);
            }

            if (_mound != null)
            {
                Destroy(_mound.gameObject);
            }
        }

        private void OnInitialized(Enemy enemy)
        {
            _scale = Mathf.Max(0.3f, enemy.Definition.Scale);
            ResetLook();
        }

        // A creature that dies or is pooled under the sand gets no surfacing event: everything is put back here.
        private void OnDeactivated(Enemy enemy) => ResetLook();

        private void ResetLook()
        {
            _attachments.Clear();
            _wake = false;
            _emergeLeft = 0f;
            _moundNow = 0f;
            _moundTarget = 0f;
            if (_view != null)
            {
                _view.SetHidden(false);
                Release();
            }
        }

        private void OnWarned(float seconds)
        {
            Build();
            ModelClip dig = _view != null ? _view.ClipOf(ModelClipRole.Burrow) : null;
            if (dig != null && seconds > 0f)
            {
                // The clip's moment (the frame it is under) falls on the moment the logic hides it.
                float under = dig.EventSeconds > 0f ? dig.EventSeconds : seconds;
                _view.PlayScripted(ModelClipRole.Burrow, under / seconds, true);
                _scripted = true;
            }

            _emergeLeft = 0f;
            SetWake(DigRateShare);
            RaiseMound(DigMound);
        }

        private void OnHid(float seconds)
        {
            Build();
            _view?.SetHidden(true);
            Place();
            _spray.Emit(Burst(DiveBurst));
            _lip.Emit(Burst(DiveBurst));
            SetWake(1f);
            RaiseMound(1f);
        }

        private void OnSurfaced(bool forced)
        {
            Build();
            SetWake(0f);
            _moundTarget = 0f;
            if (_view == null)
            {
                return;
            }

            _view.SetHidden(false);
            Place();
            // Coming up throws pale dust and clods out of the sinking mound; only a little of the dark churn.
            _lip.Emit(Burst(SurfaceBurst));
            _clods.Emit(Burst(SurfaceBurst));
            _spray.Emit(Burst(SurfaceBurst / 4));
            ModelClip rise = _view.ClipOf(ModelClipRole.Emerge);
            if (rise == null)
            {
                Release();
                return;
            }

            _view.PlayScripted(ModelClipRole.Emerge);
            _scripted = true;
            _emergeLeft = rise.Length > 0f ? rise.Length : EmergeFallbackSeconds;
        }

        private void Update()
        {
            if (_wake)
            {
                Place();
            }

            ShapeMound(Time.deltaTime);

            if (_emergeLeft > 0f)
            {
                _emergeLeft -= Time.deltaTime;
                if (_emergeLeft <= 0f)
                {
                    Release();
                }
            }
        }

        private void Release()
        {
            if (_scripted && _view != null)
            {
                _view.ReleaseScript();
            }

            _scripted = false;
        }

        private void SetWake(float share)
        {
            _wake = share > 0f;
            float quality = ModelQuality.IsLow ? LowRateShare : 1f;
            ParticleKit.SetRate(_spray, SprayRate * share * quality);
            ParticleKit.SetRate(_clods, ClodRate * share * quality);
            ParticleKit.SetRate(_lip, LipRate * share * quality);
            if (_wake)
            {
                Place();
            }
        }

        private static int Burst(int count) => ModelQuality.IsLow ? Mathf.Max(2, Mathf.RoundToInt(count * LowRateShare)) : count;

        private void Place()
        {
            Vector3 at = _enemy.Position;
            at.y = WakeLift;
            _spray.transform.position = at;
            _clods.transform.position = at;
            _lip.transform.position = at;
            Vector3 moved = at - _lastAt;
            moved.y = 0f;
            if (moved.sqrMagnitude > TurnMinMove)
            {
                // The heap is pushed along the creature's way: its long side follows the road.
                _mound.rotation = Quaternion.LookRotation(moved.normalized, Vector3.up);
                _lastAt = at;
            }

            at.y = 0f;
            _mound.position = at;
        }

        private void RaiseMound(float share)
        {
            _moundTarget = share;
            if (_moundNow <= 0f)
            {
                _lastAt = _enemy.Position;
                _mound.gameObject.SetActive(true);
            }
        }

        // The mound rises to its target and sinks to nothing, then switches off; while up it churns gently.
        private void ShapeMound(float deltaTime)
        {
            if (_mound == null || (_moundNow <= 0f && _moundTarget <= 0f))
            {
                return;
            }

            float speed = _moundTarget > _moundNow ? MoundRise : MoundSink;
            _moundNow = Mathf.MoveTowards(_moundNow, _moundTarget, speed * deltaTime);
            if (_moundNow <= 0f)
            {
                _mound.gameObject.SetActive(false);
                return;
            }

            float churn = 1f + ChurnDepth * Mathf.Sin(Time.time * ChurnRate);
            float grow = Mathf.Sqrt(_moundNow);
            _mound.localScale = new Vector3(MoundWidth * _scale * grow, MoundHeight * _scale * _moundNow * churn, MoundLength * _scale * grow);
        }

        // Built on the first window and kept with the pooled creature. Both systems live beside it in world space, so the
        // sand a moving creature throws up stays behind it as a wake.
        private void Build()
        {
            if (_spray != null)
            {
                return;
            }

            Transform field = transform.parent;
            // The plume is the ragged dust puff the crack lines use, low and drifting, big enough to read from the
            // game's camera; the clods are thrown up out of it and fall back.
            _spray = _attachments.Track(ParticleKit.UseSmoke(
                ParticleKit.Create(field, "SandWakePlume", Vector3.zero, _look.Spray, 0.9f, 1.6f, 0.4f * _scale, 0.75f * _scale, 0.1f, 0.5f, -0.02f, MaxSpray, 0.36f * _scale)));
            _clods = _attachments.Track(ParticleKit.UseCoveringCell(
                ParticleKit.Create(field, "SandWakeClods", Vector3.zero, _look.Clod, 0.5f, 0.9f, 0.16f * _scale, 0.3f * _scale, 1.6f, 3.2f, 1.6f, MaxClods, 0.3f * _scale), MarkerArt.ParticleCell.Mote));
            // The lip: pale dust that rolls off the mound's foot and settles beside it, low and short-lived.
            _lip = _attachments.Track(ParticleKit.UseSmoke(
                ParticleKit.Create(field, "SandWakeLip", Vector3.zero, _look.Lip, 0.45f, 0.85f, 0.28f * _scale, 0.5f * _scale, 0.4f, 0.9f, 0.15f, MaxLip, 0.55f * _scale)));
            _mound = _attachments.Track(BuildMound(field)).transform;
        }

        private GameObject BuildMound(Transform field)
        {
            var mound = new GameObject("SandWakeMound");
            mound.transform.SetParent(field, false);
            mound.AddComponent<MeshFilter>().sharedMesh = SandMoundMesh.Shared;
            var renderer = mound.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MoundMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            foreach (Vector4 clump in Clumps)
            {
                AddClump(mound.transform, clump);
            }

            mound.SetActive(false);
            return mound;
        }

        // The mound is scaled flat (height under half its width), so a clump stands taller in its local space to stay round.
        private void AddClump(Transform mound, Vector4 clump)
        {
            var go = new GameObject("SandWakeClump");
            go.transform.SetParent(mound, false);
            go.transform.localPosition = new Vector3(clump.x, clump.y, clump.z);
            go.transform.localScale = new Vector3(clump.w, clump.w * ClumpHeight, clump.w);
            go.AddComponent<MeshFilter>().sharedMesh = SandMoundMesh.Shared;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MoundMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Matte earth with a pale rim, so the heap's outline holds on dark ground.
        private Material MoundMaterial()
        {
            if (!MoundMaterials.TryGetValue(_look.Mound, out Material material) || material == null)
            {
                material = SurfaceMaterials.SetRim(SurfaceMaterials.Create(_look.Mound, 0f, MoundSmoothness), _look.MoundRim, MoundRimStrength);
                material.name = "SandWakeMound";
                MoundMaterials[_look.Mound] = material;
            }

            return material;
        }
    }
}
