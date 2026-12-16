using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The fire of an enraged boss (the Cinder Matriarch's march, round PT2): the cracks between its plates stand open and
    /// white-hot (hits count for more then), a wide pool of light lies on the ground under it, a warm light on its body beats
    /// fast, and embers stream off it. It follows the boss and goes out while the boss is hidden or gone. One per boss, reused
    /// for every fight.
    /// </summary>
    public sealed class RageGlowView : MonoBehaviour
    {
        private const float PoolRadius = 3.2f;
        private const float LightHeight = 2.2f;
        private const float LightRange = 7.5f;
        private const float LightIntensity = 5f;
        private const float BeatSpeed = 7f;
        private const float BeatDepth = 0.3f;
        private const float EmberRate = 46f;
        // Heat of the open cracks: above what a strike's wind-up shows (2.2), so an open shell never reads as a strike.
        private const float OpenHeat = 3.2f;
        private static readonly Color Fire = new Color(1f, 0.32f, 0.06f);
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private MeshRenderer _pool;
        private MaterialPropertyBlock _block;
        private Light _light;
        private ParticleSystem _embers;
        private Transform _followed;
        private Enemy _enemy;
        private EnemyView _view;
        private float _phase;

        /// <summary>True while it burns.</summary>
        public bool Burning => gameObject.activeSelf;

        public static RageGlowView Create(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<RageGlowView>();
            view._pool = GlowDecal.PlacePool(go.transform, Color.white, PoolRadius).GetComponent<MeshRenderer>();
            view._block = new MaterialPropertyBlock();
            var lightObject = new GameObject("RageLight");
            lightObject.transform.SetParent(go.transform, false);
            lightObject.transform.localPosition = Vector3.up * LightHeight;
            view._light = lightObject.AddComponent<Light>();
            view._light.type = LightType.Point;
            view._light.range = LightRange;
            view._light.color = Fire;
            view._light.shadows = LightShadows.None;
            view._embers = ParticleKit.UseCell(ParticleKit.Create(go.transform, "Embers", Vector3.up, Fire, 0.7f, 1.5f, 0.06f, 0.16f, 0.6f, 1.6f, -0.5f, 120, PoolRadius * 0.6f), MarkerArt.ParticleCell.Ember);
            go.SetActive(false);
            return view;
        }

        public void Follow(Transform boss, Enemy enemy, EnemyView view)
        {
            _view = view;
            _followed = boss;
            _enemy = enemy;
            gameObject.SetActive(true);
            LateUpdate();
        }

        public void Hide()
        {
            if (_view != null)
            {
                _view.Heat = 0f;
                _view = null;
            }

            _followed = null;
            _enemy = null;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_followed == null)
            {
                return;
            }

            bool seen = !_enemy.IsConcealed;
            transform.position = _followed.position;
            _phase += Time.deltaTime * BeatSpeed;
            float beat = 1f + Mathf.Sin(_phase) * BeatDepth;
            _view.Heat = OpenHeat * beat;
            _light.enabled = seen;
            _light.intensity = LightIntensity * beat;
            _pool.enabled = seen;
            ParticleKit.SetRate(_embers, seen ? EmberRate : 0f);
            Color glow = Fire * beat;
            _pool.GetPropertyBlock(_block);
            _block.SetColor(MarkerArt.Tint, glow);
            _block.SetColor(EmissionColorId, glow);
            _pool.SetPropertyBlock(_block);
        }
    }
}
