// S5 round M7b-1b: which cells under the Gravemaw's return (rock to stand) the real placement would take a gun or a
// blockade tower on: under its middle line, and under its body (BodyHalfWidth either side).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var boss = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/Gravemaw.asset").Boss;
var art = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Core.ModelArtDefinition>("Assets/_Project/Data/Art/Gravemaw.asset");
var clip = art.Clips[art.IndexOf(Game.Core.ModelClipRole.SurfaceThrow)];
var landings = new Game.Levels.BurrowLandings(c.Level, boss.Burrow.SpotBesideRoad, boss.Burrow.GateClearance);
if (!landings.TryReturn(boss.Burrow.ReturnToRoadShare, out var back)) return "no return landing";
var rise = Game.Bosses.BurrowRise.At(back, landings.Road, clip.AnchorForward * 0.8f, clip.EndOffset.x * 0.8f);
var placement = UnityEngine.Object.FindAnyObjectByType<Game.Levels.PlacementController>();
var can = typeof(Game.Levels.PlacementController).GetMethod("CanBuildTower", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var line = new System.Collections.Generic.SortedSet<string>(); var body = new System.Collections.Generic.SortedSet<string>(); var free = new System.Collections.Generic.SortedSet<string>();
c.Wallet.Add(5000);
for (float s = 0f; s <= 1f; s += 0.01f)
{
    var at = UnityEngine.Vector3.Lerp(rise.Start, rise.Stand, s);
    var side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, rise.Facing);
    for (float w = -boss.BodyHalfWidth; w <= boss.BodyHalfWidth + 0.01f; w += boss.BodyHalfWidth / 4f)
    {
        var cell = c.Level.Grid.WorldToCell(at + side * w);
        bool middle = UnityEngine.Mathf.Abs(w) < 0.01f;
        (middle ? line : body).Add(cell.ToString());
        if ((bool)can.Invoke(placement, new object[] { cell })) free.Add(cell + (middle ? " ON THE LINE" : " under its flank"));
    }
}
return "line " + string.Join(" ", line) + "; half width " + boss.BodyHalfWidth + "; buildable: " + (free.Count == 0 ? "none" : string.Join(" ", free)) + "; start cell " + c.Level.Grid.WorldToCell(rise.Start) + " hole " + c.Level.Grid.WorldToCell(rise.Hole) + " stand " + c.Level.Grid.WorldToCell(rise.Stand);
