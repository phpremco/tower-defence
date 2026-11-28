using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The parts of an imported creature that come off as its armour is chipped away (a Shardback's prism clusters):
    /// bones named by its art, in shedding order, scaled to zero once shed. Every clip keys those bones at full size, so
    /// the owner re-applies the hidden ones each LateUpdate, after the animation has written the pose. Pure view code.
    /// A part that comes back (a Lichenhide's rosettes, S5 3.3) grows from a stub to full size over a moment instead of
    /// popping in: every part has a size between 0 and 1 that <see cref="Grow"/> moves and <see cref="Apply"/> lays over
    /// the clip's own scale.
    /// </summary>
    public sealed class ModelShedParts
    {
        private readonly Transform[][] _bones;
        private readonly float[] _size;
        // Each bone's own scale and what this wrote on it last. The walking takes do not key these bones every frame
        // (measured in play, S5 M2: a part put back kept the zero it was given), so a part that is whole again is put
        // back to its own scale once, and one that is shed or growing is written from that scale, never multiplied.
        private readonly Vector3[][] _rest;
        private readonly Vector3[][] _written;
        private readonly Transform _fallback;

        public ModelShedParts(CreatureModel model)
        {
            string[] names = model.Art.ShedBones;
            _bones = new Transform[names.Length][];
            _size = new float[names.Length];
            _rest = new Vector3[names.Length][];
            _written = new Vector3[names.Length][];
            for (int i = 0; i < names.Length; i++)
            {
                _bones[i] = model.Bones(names[i]);
                _rest[i] = new Vector3[_bones[i].Length];
                _written[i] = new Vector3[_bones[i].Length];
                for (int b = 0; b < _bones[i].Length; b++)
                {
                    _rest[i][b] = _bones[i][b].localScale;
                    _written[i][b] = _rest[i][b];
                }

                _size[i] = 1f;
            }

            _fallback = model.Root;
        }

        /// <summary>How many parts the model sheds in all.</summary>
        public int Count => _bones.Length;

        /// <summary>How many parts have come off, the first ones in shedding order first.</summary>
        public int Shed { get; private set; }

        /// <summary>Where a part sits right now (its bone in the near rig), for the debris it throws.</summary>
        public Vector3 Position(int index)
        {
            Transform[] bones = _bones[index];
            return bones.Length > 0 ? bones[0].position : _fallback.position;
        }

        /// <summary>Hides the first parts in shedding order from the next <see cref="Apply"/> on (zero puts them all back).</summary>
        public void SetShed(int count)
        {
            Shed = Mathf.Clamp(count, 0, _bones.Length);
            for (int i = 0; i < _size.Length; i++)
            {
                _size[i] = i < Shed ? 0f : 1f;
            }
        }

        /// <summary>
        /// As <see cref="SetShed"/>, but a part that comes back starts as a stub of this size and waits for
        /// <see cref="Grow"/>; parts that were on the body keep the size they have.
        /// </summary>
        public void SetShed(int count, float stub)
        {
            int was = Shed;
            Shed = Mathf.Clamp(count, 0, _bones.Length);
            for (int i = 0; i < _size.Length; i++)
            {
                _size[i] = i < Shed ? 0f : i < was ? Mathf.Clamp01(stub) : _size[i];
            }
        }

        /// <summary>Lets every part on the body that is not full size yet grow towards it; a whole part takes this many seconds.</summary>
        public void Grow(float deltaTime, float seconds)
        {
            float step = seconds > 0f ? deltaTime / seconds : 1f;
            for (int i = Shed; i < _size.Length; i++)
            {
                if (_size[i] < 1f)
                {
                    _size[i] = Mathf.Min(1f, _size[i] + step);
                }
            }
        }

        /// <summary>
        /// Scales the shed parts to zero and the growing ones to their size; a part that is whole again gets its own
        /// scale back once and is then left alone.
        /// </summary>
        public void Apply()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                float size = i < Shed ? 0f : Mathf.Min(1f, _size[i]);
                Transform[] bones = _bones[i];
                for (int b = 0; b < bones.Length; b++)
                {
                    Vector3 wanted = _rest[i][b] * size;
                    // A whole part is left to its clips once it has its own scale back.
                    if (size < 1f || _written[i][b] != wanted)
                    {
                        bones[b].localScale = wanted;
                        _written[i][b] = wanted;
                    }
                }
            }
        }
    }
}
