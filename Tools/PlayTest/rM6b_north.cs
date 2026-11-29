// S5 round M6b: is the north road of Kestrel Drop closed, and does anything stand on its span? Prints the road's state
// at the wave that runs and the living creatures within three cells of the north span's centre (rM6b_stills.sh).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var level = c.Level;
if (level.Spans.Length < 2) return "no spans";
var span = level.Spans[1];
UnityEngine.Vector3 centre = (level.Road.CentreOf(span.From) + level.Road.CentreOf(span.To)) * 0.5f;
float reach = 3f * level.CellSize;
int near = 0, alive = 0;
foreach (var enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!enemy.IsAlive) continue;
    alive++;
    UnityEngine.Vector3 d = enemy.transform.position - centre;
    d.y = 0f;
    if (d.magnitude <= reach) near++;
}

return "wave " + c.WaveNumber + ", north road open " + c.Routes.IsOpen(span.PathIndex) + ", alive " + alive + ", on the north span " + near;
