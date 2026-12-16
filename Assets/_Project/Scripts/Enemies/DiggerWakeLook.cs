using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The colours of the ground a digger throws up while it travels under it (view only, <see cref="HiddenWindowView"/>).
    /// The ground belongs to the continent, not to the creature, so an environment set carries one; the defaults are the
    /// sand of Ashen Reach, where the first diggers live.
    /// </summary>
    [Serializable]
    public sealed class DiggerWakeLook
    {
        [Tooltip("Churned ground trailing behind the mound.")]
        [SerializeField] private Color _spray = new Color(0.45f, 0.36f, 0.25f, 0.55f);
        [Tooltip("The pale grit flicked off the mound.")]
        [SerializeField] private Color _clod = new Color(0.95f, 0.84f, 0.6f, 1f);
        [Tooltip("The dust lip round the mound's foot.")]
        [SerializeField] private Color _lip = new Color(0.9f, 0.82f, 0.66f, 0.7f);
        [Tooltip("The heap itself.")]
        [SerializeField] private Color _mound = new Color(0.62f, 0.5f, 0.35f, 1f);
        [Tooltip("The pale rim that holds the heap's outline on dark ground.")]
        [SerializeField] private Color _moundRim = new Color(1f, 0.9f, 0.7f, 1f);

        public Color Spray => _spray;
        public Color Clod => _clod;
        public Color Lip => _lip;
        public Color Mound => _mound;
        public Color MoundRim => _moundRim;
    }
}
