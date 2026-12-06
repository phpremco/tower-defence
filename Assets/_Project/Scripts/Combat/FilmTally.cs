using System;

namespace Game.Combat
{
    /// <summary>
    /// What the films on a crowd of creatures do, summed per creature over about a second, and which of those sums may
    /// be shown: a fixed number of places, the heaviest creatures first. A sum that finds every place taken by a
    /// creature at least as heavy is dropped, so hundreds of coated creatures never show more numbers than there are
    /// places. Plain arrays made once: nothing is allocated while it runs. The owner says which creature is which
    /// (<typeparamref name="T"/>) and how heavy it is; the views draw.
    /// </summary>
    public sealed class FilmTally<T> where T : class
    {
        private struct Entry
        {
            public T Owner;
            public float Sum;
            public float Age;
            public float Weight;
        }

        private readonly float _window;
        private readonly float _least;
        private readonly Entry[] _entries;
        private readonly float[] _placeWeights;
        private readonly float[] _placeLeft;
        private int _count;

        /// <param name="window">Seconds one sum runs over.</param>
        /// <param name="least">Sums under this are kept for the next window instead of shown.</param>
        /// <param name="capacity">Creatures followed at once; when full, a heavier one takes the place of the lightest.</param>
        /// <param name="places">Numbers that may show at once.</param>
        public FilmTally(float window, float least, int capacity, int places)
        {
            _window = window;
            _least = least;
            _entries = new Entry[capacity];
            _placeWeights = new float[places];
            _placeLeft = new float[places];
        }

        /// <summary>Raised for a sum that is shown: the creature, the sum, its weight and the place (0-based) it takes.</summary>
        public event Action<T, float, float, int> Shown;

        /// <summary>Creatures followed now.</summary>
        public int Count => _count;

        /// <summary>A pulse of film did this much to the creature.</summary>
        public void Add(T owner, float amount, float weight)
        {
            if (amount <= 0f)
            {
                return;
            }

            int at = IndexOf(owner);
            if (at < 0)
            {
                at = NewEntry(weight);
                if (at < 0)
                {
                    return;
                }

                _entries[at] = new Entry { Owner = owner, Weight = weight };
            }

            _entries[at].Sum += amount;
        }

        /// <summary>The creature is gone (dead or pooled): what it still had is shown now when it may be, and forgotten.</summary>
        /// <param name="showSeconds">How long a number keeps its place.</param>
        public void Remove(T owner, float showSeconds)
        {
            int at = IndexOf(owner);
            if (at >= 0)
            {
                Show(at, showSeconds);
                _entries[at] = _entries[--_count];
                _entries[_count] = default;
            }
        }

        /// <summary>One step: places come free and the sums whose window is over are shown or dropped.</summary>
        public void Tick(float deltaTime, float showSeconds)
        {
            for (int i = 0; i < _placeLeft.Length; i++)
            {
                _placeLeft[i] -= deltaTime;
            }

            for (int i = _count - 1; i >= 0; i--)
            {
                _entries[i].Age += deltaTime;
                if (_entries[i].Age < _window)
                {
                    continue;
                }

                if (_entries[i].Sum <= 0f)
                {
                    // Nothing in a whole window: its film is over.
                    _entries[i] = _entries[--_count];
                    _entries[_count] = default;
                    continue;
                }

                _entries[i].Age = 0f;
                if (_entries[i].Sum >= _least)
                {
                    Show(i, showSeconds);
                    _entries[i].Sum = 0f;
                }
            }
        }

        private void Show(int entry, float showSeconds)
        {
            Entry shown = _entries[entry];
            if (shown.Sum < _least)
            {
                return;
            }

            int place = PlaceFor(shown.Weight);
            if (place < 0)
            {
                return;
            }

            _placeWeights[place] = shown.Weight;
            _placeLeft[place] = showSeconds;
            Shown?.Invoke(shown.Owner, shown.Sum, shown.Weight, place);
        }

        // A free place, or the one of the lightest creature when this one is heavier.
        private int PlaceFor(float weight)
        {
            int lightest = -1;
            for (int i = 0; i < _placeLeft.Length; i++)
            {
                if (_placeLeft[i] <= 0f)
                {
                    return i;
                }

                if (_placeWeights[i] < weight && (lightest < 0 || _placeWeights[i] < _placeWeights[lightest]))
                {
                    lightest = i;
                }
            }

            return lightest;
        }

        private int IndexOf(T owner)
        {
            for (int i = 0; i < _count; i++)
            {
                if (ReferenceEquals(_entries[i].Owner, owner))
                {
                    return i;
                }
            }

            return -1;
        }

        private int NewEntry(float weight)
        {
            if (_count < _entries.Length)
            {
                return _count++;
            }

            int lightest = -1;
            for (int i = 0; i < _count; i++)
            {
                if (_entries[i].Weight < weight && (lightest < 0 || _entries[i].Weight < _entries[lightest].Weight))
                {
                    lightest = i;
                }
            }

            return lightest;
        }
    }
}
