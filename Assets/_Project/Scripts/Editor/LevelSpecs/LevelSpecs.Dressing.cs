namespace Game.Editor
{
    /// <summary>
    /// Round ART2: the hand-placed dressing of the campaign's maps (rBLD's Blender pieces, view only: see
    /// <see cref="SetPieceSpec"/>), added to each level's look by <see cref="Dressed"/>, and the looks of the Crystal Plains
    /// levels that wore their tint alone. Every piece matches its level's biome (no ember or ash on ice, no ice on lava), stands
    /// off the roads, build cells, gates, base, nests and entrances, and only low pieces stand where a boss leaves the road.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The look with the level's dressing after the pieces it already had.</summary>
        private static LookSpec Dressed(string key, LookSpec look)
        {
            SetPieceSpec[] more = Dressing(key);
            if (more.Length == 0)
            {
                return look;
            }

            var all = new SetPieceSpec[look.SetPieces.Length + more.Length];
            look.SetPieces.CopyTo(all, 0);
            more.CopyTo(all, look.SetPieces.Length);
            look.SetPieces = all;
            return look;
        }

        /// <summary>A Crystal Plains level's own look on top of its tint (levels 1 to 7 and 9 had none), with its dressing.</summary>
        private static LookSpec CrystalLook(string key) => Dressed(key, CrystalAccent(key));
    }
}
