using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// Round 88s, view only: an ordinary creature's bite on a gate or the base. A blow on a gun has the whole
    /// <see cref="StrikeImpactView"/>; a bite had a few small chips and could not be seen under a swarm. This is the
    /// small version in the same theme and strike colour: a short flash before the gate, a handful of what the
    /// theme breaks off (torn metal for teeth and claws) and a small mark on the ground at the gate's foot that fades
    /// in about a second (three short gouges for claws, a burn star for the rest). Nothing stands over the gate
    /// (Remco: no floating rakes), no ring and no light: twenty biters at one gate must stay readable. One per
    /// creature, built at its first bite and reused; it goes off the field with its creature. Half the particles on
    /// the Low profile.
    /// </summary>
    public sealed class GateBiteView : MonoBehaviour
    {
        private const float FlashSeconds = 0.07f;
        private const float FlashSize = 1.1f;
        private const float FlashBrightness = 4f;
        private const float MarkSeconds = 1.2f;
        private const float MarkSize = 0.75f;
        private const float MarkGlow = 2.2f;
        private const float MarkPopSeconds = 0.05f;
        private const float MarkPopFrom = 0.5f;
        private const float MarkTurn = 50f;
        private const float MarkHeight = 0.075f;
        private const float MarkFadePower = 1.2f;
        private const float CooledShare = 0.55f;
        private const float ChipShare = 0.6f;
        private const float LowChipShare = 0.3f;
        private const float MinScale = 0.7f;
        private const float MaxScale = 1.4f;

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private StrikeLook _look;
        private Color _colour;
        private Color _hot;
        private MaterialPropertyBlock _block;
        private ParticleSystem _flash;
        private ParticleSystem _chips;
        private MeshRenderer _mark;
        private float _scale = 1f;
        private float _age = float.PositiveInfinity;

        public static GateBiteView Create(Transform parent, StrikeTheme theme, Color colour)
        {
            var go = new GameObject("GateBite");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<GateBiteView>();
            view._look = StrikeLook.For(theme);
            view._colour = colour;
            view._hot = view._look.Hot(colour);
            view.Build();
            go.SetActive(false);
            return view;
        }

        private void Build()
        {
            StrikeLook look = _look;
            _block = new MaterialPropertyBlock();
            _flash = ParticleKit.Create(transform, "Flash", Vector3.zero, _hot, FlashSeconds, FlashSeconds, 1f, 1f, 0f, 0f, 0f, 2, 0f);
            Brighten(_flash, FlashBrightness);
            _chips = ParticleKit.Create(transform, "Chips", Vector3.zero, look.ChipCovering ? look.Chip(_colour) : _hot, look.ChipSeconds * 0.5f, look.ChipSeconds * 0.8f, look.ChipSize * 0.4f, look.ChipSize * 0.8f, look.ChipSpeed * 0.3f, look.ChipSpeed * 0.8f, look.ChipGravity, look.Chips * 3, 0.14f);
            if (look.ChipCovering)
            {
                ParticleKit.UseCoveringCell(_chips, look.ChipCell);
            }
            else
            {
                Brighten(ParticleKit.UseCell(_chips, look.ChipCell), look.ChipGlow);
            }

            var go = new GameObject("Mark");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = GlowDecal.Quad();
            _mark = go.AddComponent<MeshRenderer>();
            // Teeth and claws gouge; everything else (charge, heat, acid, slivers, grit) burns a small star.
            _mark.sharedMaterial = look.Decal == StrikeDecal.Claw ? GlowDecal.ClawMaterial() : GlowDecal.StarMaterial();
            _mark.shadowCastingMode = ShadowCastingMode.Off;
            _mark.receiveShadows = false;
            _mark.lightProbeUsage = LightProbeUsage.Off;
            _mark.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
        }

        /// <summary>
        /// The bite lands at <paramref name="hit"/>, a point before the face of the gate on the creature's side; the
        /// mark lies on the ground at <paramref name="groundY"/> under it. <paramref name="scale"/> is the creature's size.
        /// </summary>
        public void Play(Vector3 hit, float groundY, float scale)
        {
            gameObject.SetActive(true);
            enabled = true;
            _scale = Mathf.Clamp(scale, MinScale, MaxScale);
            _age = 0f;
            _flash.Emit(new ParticleSystem.EmitParams { position = hit, startSize = FlashSize * _scale, startLifetime = FlashSeconds, velocity = Vector3.zero, applyShapeToPosition = false }, 1);
            _chips.transform.position = hit;
            _chips.Emit(Mathf.Max(3, Mathf.RoundToInt(_look.Chips * (ModelQuality.IsLow ? LowChipShare : ChipShare) * _scale)));
            _mark.transform.SetPositionAndRotation(new Vector3(hit.x, groundY + MarkHeight, hit.z), Quaternion.Euler(90f, Random.Range(-MarkTurn, MarkTurn), 0f));
            _mark.gameObject.SetActive(true);
            Drive();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age < MarkSeconds)
            {
                Drive();
                return;
            }

            // The particles live on by themselves; nothing here needs a frame until the next bite.
            _mark.gameObject.SetActive(false);
            enabled = false;
        }

        private void OnDisable()
        {
            if (_mark != null)
            {
                _mark.gameObject.SetActive(false);
            }
        }

        private void Drive()
        {
            float t = Mathf.Clamp01(_age / MarkSeconds);
            float pop = Mathf.Clamp01(_age / MarkPopSeconds);
            float size = MarkSize * _scale * Mathf.Lerp(MarkPopFrom, 1f, pop);
            _mark.transform.localScale = new Vector3(size, size, 1f);
            // Hot at first, then the strike colour deepening as it cools; gone by the end.
            Color colour = Color.Lerp(_hot, _colour * CooledShare, Mathf.Sqrt(t));
            GlowDecal.SetMarkColour(_mark, _block, colour * (MarkGlow * Mathf.Pow(1f - t, MarkFadePower)));
        }

        // A particle's own colour stops at white; the shared glow material's intensity, set for this renderer alone,
        // is what makes a burst bright enough for the bloom.
        private void Brighten(ParticleSystem system, float intensity)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.GetPropertyBlock(_block);
            _block.SetFloat(IntensityId, intensity);
            renderer.SetPropertyBlock(_block);
        }
    }
}
