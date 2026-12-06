// S5 round M7b-1c: what harvest drones really bring on a level: the real scene, docks, nodes, drones and purse, waves off, so
// the ore is the only income. Arg file rM7b1c_harvest_arg.txt: "start <drones>" works out, from the level's own wave clock
// and drone energy, when each drone could first be launched (nothing else bought) and when the last creature comes; then
// "<frames>" steps on. Launches go round the energy (the waves are off). The clock starts at the first wave. Runs on old
// and new code; state in Logs/rM7b1c_harvest.txt.
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1c_harvest_arg.txt").Trim().Split(' ');
var ic = System.Globalization.CultureInfo.InvariantCulture;
string statePath = "Logs/rM7b1c_harvest.txt";
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var drones = UnityEngine.Object.FindAnyObjectByType<Game.Levels.DroneController>();
if (a[0] == "start")
{
    UnityEngine.Time.captureDeltaTime = 0.05f;
    var starts = Game.Editor.WaveTiming.Starts(c.Level, c.Difficulty, out float end);
    end -= Game.Editor.WaveTiming.ClearSeconds;
    var d = c.Difficulty;
    int want = int.Parse(a[1]), wave = 1;
    float energy = Game.Levels.StartEnergyRule.For(c.Level, d);
    var launches = new System.Collections.Generic.List<string>();
    for (float t = 0f; t < end - starts[0] && launches.Count < want; t += 0.05f)
    {
        if (wave < starts.Count && t + starts[0] >= starts[wave]) { wave++; energy += d.DroneEnergyPerWave; }
        energy = System.Math.Min(d.DroneEnergyCap, energy + d.DroneEnergyPerSecond * 0.05f);
        if (energy >= c.Level.HarvestDrone.EnergyCost) { energy -= c.Level.HarvestDrone.EnergyCost; launches.Add(t.ToString("0.00", ic) + ":" + wave); }
    }
    System.IO.File.WriteAllText(statePath, "0 " + c.Wallet.Money + " " + (end - starts[0]).ToString("0.00", ic) + " " + string.Join(" ", launches));
    return c.Level.name + " " + d.name + ": " + (end - starts[0]).ToString("0", ic) + " s, launches at second:wave " + string.Join(" ", launches);
}
string[] s = System.IO.File.ReadAllText(statePath).Split(' ');
float clock = float.Parse(s[0], ic);
int money = int.Parse(s[1]);
float total = float.Parse(s[2], ic);
var queue = new System.Collections.Generic.List<string>();
for (int i = 3; i < s.Length; i++) queue.Add(s[i]);
UnityEditor.EditorApplication.isPaused = true;
for (int i = 0; i < int.Parse(a[0]) && clock < total; i++)
{
    while (queue.Count > 0 && clock >= float.Parse(queue[0].Split(':')[0], ic))
    {
        queue.RemoveAt(0);
        typeof(Game.Levels.DroneController).GetMethod("Launch", flags).Invoke(drones, new object[] { c.Level.HarvestDrone });
    }
    UnityEditor.EditorApplication.Step();
    clock += UnityEngine.Time.deltaTime;
}
System.IO.File.WriteAllText(statePath, clock.ToString("0.00", ic) + " " + money + " " + total.ToString("0.00", ic) + (queue.Count > 0 ? " " + string.Join(" ", queue) : ""));
return (clock >= total ? "end" : "on") + " at " + clock.ToString("0", ic) + " s: " + (c.Wallet.Money - money) + " coins with " + drones.Drones.Count + " drones";
