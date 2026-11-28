// S5 round M4e: how many creatures are within seven units of the level's first gate, and where that gate stands
// ("count x z"), for the play still (rM4e_stills.sh).
int gateIndex = System.IO.File.Exists("Tools/PlayTest/rM4e_gate_arg.txt") ? int.Parse(System.IO.File.ReadAllText("Tools/PlayTest/rM4e_gate_arg.txt").Trim()) : 0;
var session = Game.Core.Services.Get<Game.Levels.LevelSession>();
Game.Levels.LevelDefinition level = session.Level;
UnityEngine.Vector3 gate = level.Blockades.Length > gateIndex ? level.Road.CentreOf(level.Blockades[gateIndex].Cell) : UnityEngine.Vector3.zero;
int count = 0;
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (e.IsAlive && (e.Position - gate).sqrMagnitude < 49f) count++;
}
var inv = System.Globalization.CultureInfo.InvariantCulture;
return count + " " + gate.x.ToString("0.0", inv) + " " + gate.z.ToString("0.0", inv);
