using Game.Core;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>The procedural mesh behind each path object look, shared by the field view and the HUD cards.</summary>
    public static class PathObjectModels
    {
        // The beacon's hull is ours (cool blue-white); its lamp and its call wear the definition's colour.
        private static readonly Color BeaconHull = new Color(0.7f, 0.86f, 1f);

        /// <summary>The four machine materials a path object's procedural model wears.</summary>
        public static Material[] MaterialsFor(PathObjectDefinition definition) =>
            definition.Look == PathObjectLook.Beacon ? ModelPalette.Create(BeaconHull, definition.Color) : ModelPalette.Create(definition.Color);

        public static Mesh MeshFor(PathObjectLook look)
        {
            switch (look)
            {
                case PathObjectLook.Mine: return StructureModelFactory.Mine();
                case PathObjectLook.FieldEmitter: return StructureModelFactory.FieldEmitter();
                case PathObjectLook.Chrono: return StructureModelFactory.FieldEmitter();
                case PathObjectLook.LavaBall: return StructureModelFactory.LavaBall();
                case PathObjectLook.GroundDrone: return StructureModelFactory.GroundDrone();
                case PathObjectLook.Barrel: return StructureModelFactory.Barrel();
                case PathObjectLook.Beacon: return StructureModelFactory.Beacon();
                default: return StructureModelFactory.FieldEmitter();
            }
        }

        /// <summary>A display copy of the path object, standing on y = 0 under <paramref name="parent"/>: the imported model when it has one.</summary>
        public static GameObject Build(Transform parent, PathObjectDefinition definition)
        {
            var go = new GameObject(definition.DisplayName);
            go.transform.SetParent(parent, false);
            if (definition.Art != null)
            {
                ArtModel.CreateStill(go.transform, definition.Art);
                return go;
            }

            go.AddComponent<MeshFilter>().sharedMesh = MeshFor(definition.Look);
            go.AddComponent<MeshRenderer>().sharedMaterials = MaterialsFor(definition);
            return go;
        }
    }
}
