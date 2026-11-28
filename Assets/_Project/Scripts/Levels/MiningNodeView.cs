using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// A mining node's look: golden crystals, or with imported art the full ore vein.
    /// Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit. A node never runs dry,
    /// so the sawn-off half and the dull stumps the imported vein also carries stay hidden.
    /// </summary>
    public sealed class MiningNodeView : MonoBehaviour
    {
        private const string FullSuffix = "_Full";
        private const string HalfSuffix = "_Half";
        private const string EmptySuffix = "_Empty";

        private ArtModel _art;

        public void Initialize(ModelArtDefinition art = null)
        {
            if (art == null)
            {
                return;
            }

            _art = ArtModel.Create(transform, art, ownMaterial: false);
            Enable(_art.RenderersEndingWith(FullSuffix), true);
            Enable(_art.RenderersEndingWith(HalfSuffix), false);
            Enable(_art.RenderersEndingWith(EmptySuffix), false);
        }

        private void OnDestroy() => _art?.Dispose();

        private static void Enable(Renderer[] renderers, bool enabled)
        {
            foreach (Renderer renderer in renderers)
            {
                renderer.enabled = enabled;
            }
        }
    }
}
