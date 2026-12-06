using System;

namespace Game.Core
{
    /// <summary>
    /// Keeps the game's random stream where it stands while a view draws its own numbers: seeded games read that stream
    /// (a harvest drone's choice of ore), so a picture must never move it. <c>using (RandomHold.Begin()) { ... }</c>
    /// </summary>
    public readonly struct RandomHold : IDisposable
    {
        private readonly UnityEngine.Random.State _state;

        private RandomHold(UnityEngine.Random.State state)
        {
            _state = state;
        }

        public static RandomHold Begin() => new RandomHold(UnityEngine.Random.state);

        public void Dispose() => UnityEngine.Random.state = _state;
    }
}
