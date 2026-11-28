using System;

namespace Game.Bosses
{
    /// <summary>
    /// The weak-point window of a burrowing boss (S5 3.8, decision D6): after each surfacing it is exposed for a few
    /// seconds with a glowing weak point, and the damage it takes in that time, as a share of its full health, decides
    /// its next burrow: some shortens its reach, enough breaks the window and cancels the burrow
    /// (<see cref="BurrowTarget"/>). A mine that stunned it lengthens the window. Plain state without a scene; the
    /// signature feeds it the boss's damage and its views listen to the events.
    /// </summary>
    public sealed class WeakPointWindow
    {
        private float _remaining;
        private float _taken;
        private float _fullHealth;
        private float _breakShare;

        /// <summary>Raised with the seconds it stays exposed when the window opens (the weak point lights up).</summary>
        public event Action<float> Opened;

        /// <summary>Raised with the seconds added when a stun lengthens an open window.</summary>
        public event Action<float> Extended;

        /// <summary>Raised once when the damage in the window reaches the break share: the next burrow is cancelled.</summary>
        public event Action Broken;

        /// <summary>Raised with how far it was broken (0 to 1) when the window closes.</summary>
        public event Action<float> Closed;

        public bool IsOpen => _remaining > 0f;

        public float SecondsLeft => _remaining > 0f ? _remaining : 0f;

        /// <summary>
        /// How far the weak point was broken in the window that is open or was open last, from 0 (untouched) to 1
        /// (broken: the next burrow is cancelled). It stands until the next window opens.
        /// </summary>
        public float Break { get; private set; }

        public bool IsBroken => Break >= 1f;

        /// <summary>A fresh fight: no window, nothing broken.</summary>
        public void Reset()
        {
            _remaining = 0f;
            _taken = 0f;
            Break = 0f;
        }

        /// <summary>Opens the window as the boss surfaces.</summary>
        /// <param name="fullHealth">Its full bar (body and armour), which the break share is a share of.</param>
        /// <param name="breakShare">Share of the full bar that, taken within the window, breaks it.</param>
        public void Open(float seconds, float fullHealth, float breakShare)
        {
            if (seconds <= 0f || fullHealth <= 0f || breakShare <= 0f)
            {
                return;
            }

            _remaining = seconds;
            _taken = 0f;
            _fullHealth = fullHealth;
            _breakShare = breakShare;
            Break = 0f;
            Opened?.Invoke(seconds);
        }

        /// <summary>Lengthens an open window (the mine stun: it stands dazed with the weak point showing).</summary>
        public void Extend(float seconds)
        {
            if (!IsOpen || seconds <= 0f)
            {
                return;
            }

            _remaining += seconds;
            Extended?.Invoke(seconds);
        }

        /// <summary>Damage the boss took (what the hit was worth, as its damage event reports it); counted only while the window is open.</summary>
        public void Hit(float dealt)
        {
            if (!IsOpen || dealt <= 0f || IsBroken)
            {
                return;
            }

            _taken += dealt;
            float share = _taken / (_fullHealth * _breakShare);
            Break = share >= 1f ? 1f : share;
            if (IsBroken)
            {
                Broken?.Invoke();
            }
        }

        /// <summary>Runs the window down; it closes by itself.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsOpen)
            {
                return;
            }

            _remaining -= deltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                Closed?.Invoke(Break);
            }
        }
    }
}
