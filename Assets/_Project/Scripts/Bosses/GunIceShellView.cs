using Game.Combat;
using Game.Core;
using Game.Towers;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The ice shell over a gun the Frost Warden's freeze ring took (round F9, art rC3ART2 section 5c): a collar gripping the
    /// pad and spikes leaning in over the gun with gaps, so the gun, its stars and its colour still read. It snaps in out of
    /// the ring, swaps to its cracked twin for the last moments and bursts into shards when the gun is free again. Sized to
    /// the gun as the gate's ice block is to its gate. It follows the gun's own freeze, so whatever ends it, the shell goes.
    /// Without the art there is no shell: the gun simply holds its fire.
    /// </summary>
    public sealed class GunIceShellView : MonoBehaviour
    {
        private const float GrowSeconds = 0.3f;
        private const float StartScale = 0.9f;
        private const float CrackedSeconds = 0.8f;
        // The export's inner clear width at scale 1 against the gun pads (IMPORT.md 5c: footprint / 0.74, height x 1.08).
        private const float FootprintUnit = 0.74f;
        private const float HeightOverGun = 1.08f;
        private const float MinScale = 0.55f;
        private const float MaxScale = 1.6f;
        private const float ShardRadius = 1.1f;
        private const float ShardHeight = 0.5f;
        private static readonly Color Shards = new Color(0.8f, 0.95f, 1f);

        private Tower _gun;
        private ProjectilePool _projectiles;
        private FrostCreepView _frost;
        private int _rime = -1;
        private Transform _whole;
        private Transform _cracked;
        private Vector3 _full;
        private float _age;

        /// <summary>Shells a frozen gun with rime under it, or does nothing without the art.</summary>
        public static GunIceShellView Create(Tower gun, ProjectilePool projectiles, FrostCreepView frost, float rimeSize)
        {
            BossFxArt art = BossFxArt.Active;
            if (gun == null || art == null || art.GunIceShell == null)
            {
                return null;
            }

            var go = new GameObject("GunIceShell");
            go.transform.SetParent(gun.transform, false);
            var view = go.AddComponent<GunIceShellView>();
            view._gun = gun;
            view._projectiles = projectiles;
            view._full = Fit(gun);
            view._whole = Still(go.transform, art.GunIceShell, "Whole");
            view._cracked = art.GunIceShellCracked != null ? Still(go.transform, art.GunIceShellCracked, "Cracked") : null;
            view._cracked?.gameObject.SetActive(false);
            view.Scale(StartScale);
            view._frost = frost;
            view._rime = frost != null ? frost.Hold(gun.Position, rimeSize) : -1;
            gun.FrozenChanged += view.OnFrozenChanged;
            gun.Smashed += view.OnSmashed;
            return view;
        }

        private static Transform Still(Transform parent, ModelArtDefinition art, string name)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            ArtModel model = ArtModel.CreateStill(holder, art);
            foreach (Renderer renderer in model.Renderers)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return holder;
        }

        // As wide as the gun's pad and as tall as the gun with a little ice above it, measured on its own renderers.
        private static Vector3 Fit(Tower gun)
        {
            Vector3 foot = gun.transform.position;
            var bounds = new Bounds(foot, Vector3.zero);
            foreach (Renderer renderer in gun.GetComponentsInChildren<Renderer>())
            {
                if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            float wide = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) / FootprintUnit, MinScale, MaxScale);
            float tall = Mathf.Clamp((bounds.max.y - foot.y) * HeightOverGun, MinScale, MaxScale);
            return new Vector3(wide, tall, wide);
        }

        private void Scale(float share)
        {
            Vector3 scale = _full * share;
            _whole.localScale = scale;
            if (_cracked != null)
            {
                _cracked.localScale = scale;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Scale(Mathf.Lerp(StartScale, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_age / GrowSeconds))));
            if (_cracked != null && !_cracked.gameObject.activeSelf && _gun != null && _gun.FrozenRemaining <= CrackedSeconds)
            {
                _cracked.gameObject.SetActive(true);
                _whole.gameObject.SetActive(false);
            }
        }

        private void OnFrozenChanged(Tower gun, bool frozen)
        {
            if (!frozen)
            {
                Burst();
            }
        }

        private void OnSmashed(Tower gun, Vector3 from) => Burst();

        private void Burst()
        {
            if (_projectiles != null && _gun != null)
            {
                _projectiles.PlayBurst(_gun.Position + Vector3.up * ShardHeight, ShardRadius, _projectiles.Vfx.Death, Shards);
            }

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            _frost?.Release(_rime);
            if (_gun != null)
            {
                _gun.FrozenChanged -= OnFrozenChanged;
                _gun.Smashed -= OnSmashed;
            }
        }
    }
}
