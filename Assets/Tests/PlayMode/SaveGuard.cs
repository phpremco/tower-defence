using System.Collections.Generic;
using Game.Core;
using Game.Economy;
using Game.Platform;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Ruling 121: a PlayMode test never runs where it could reach the player's save. The Boot scene opens its file save
    /// in Application.persistentDataPath before any test can replace it, so the path itself must be a clone's. Checked
    /// without touching a file, before anything loads the Boot scene. An allow-list, so an unknown copy is refused.
    /// </summary>
    internal static class SaveGuard
    {
        private static readonly string[] Clones = { "Tower defense stage", "Tower defense worker w1", "Tower defense worker w2" };

        private sealed class MemorySave : ISaveService
        {
            private readonly Dictionary<string, object> _data = new Dictionary<string, object>();

            public void Save<T>(string key, T data) => _data[key] = data;

            public bool TryLoad<T>(string key, out T data)
            {
                bool found = _data.TryGetValue(key, out object value) && value is T;
                data = found ? (T)value : default;
                return found;
            }
        }

        public static void AssertIsolated()
        {
            CollectionAssert.Contains(Clones, Application.productName, "not a worker copy: nothing may load Boot here");
            string path = Application.persistentDataPath.Replace('\\', '/');
            StringAssert.EndsWith($"/{Application.companyName}/{Application.productName}", path, "the save path is not this copy's own");
        }

        /// <summary>After Boot: every game starts with empty progress that is never written, so runs do not depend on each other.</summary>
        public static void UseMemoryProgress()
        {
            var save = new MemorySave();
            Services.Register<ISaveService>(save);
            var progress = new ProgressService(save, new List<string>());
            progress.MarkIntroSeen();
            Services.Register(progress);
        }
    }
}
