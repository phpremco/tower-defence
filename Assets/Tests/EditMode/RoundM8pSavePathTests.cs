using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// Ruling 121, for a batch run: the save path of the editor that really runs, checked in Edit Mode, before any PlayMode
    /// run. It touches no file. Explicit, because it is only meant for a worker copy and must fail in the project.
    /// </summary>
    public sealed class RoundM8pSavePathTests
    {
        [Test]
        [Explicit("Run by its full name in a worker copy, before any PlayMode run there.")]
        public void ThisWorkerCopy_HasASavePathOfItsOwn()
        {
            CollectionAssert.Contains(new[] { "Tower defense stage", "Tower defense worker w1", "Tower defense worker w2" }, Application.productName);
            string path = Application.persistentDataPath.Replace('\\', '/');
            StringAssert.EndsWith($"/{Application.companyName}/{Application.productName}", path);
            Debug.Log($"[M8p] {Application.dataPath} | {Application.companyName} | {Application.productName} | {path}");
        }
    }
}
