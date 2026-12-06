// S5 round M7a: everything that must stand still during a focus moment, and the camera, in one line.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
var pan = UnityEngine.Object.FindAnyObjectByType<Game.Levels.CameraPanZoom>();
double hash = 0; int n = 0;
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.InstanceID))
    if (e.IsAlive) { n++; hash += e.Position.x * 1.37 + e.Position.z * 2.11 + e.Health.Current * 0.013; }
double shots = 0; int np = 0;
foreach (var p in UnityEngine.Object.FindObjectsByType<Game.Combat.Projectile>(UnityEngine.FindObjectsSortMode.InstanceID)) { np++; shots += p.transform.position.x + 3 * p.transform.position.z; }
double drones = 0; int nd = 0;
foreach (var d in UnityEngine.Object.FindObjectsByType<Game.Drones.Drone>(UnityEngine.FindObjectsSortMode.InstanceID)) { nd++; drones += d.transform.position.x + 3 * d.transform.position.z; }
var f = c.Focus;
var spots = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.BurrowSpotView>();
var body = spots != null ? spots.CameoBody : null;
return "t " + UnityEngine.Time.time.ToString("0.000", ic) + " x" + UnityEngine.Time.timeScale.ToString("0.0", ic) + " wave " + c.WaveNumber + " next " + c.NextWaveCountdown.ToString("0.000", ic)
 + " money " + c.Wallet.Money + " energy " + c.DroneEnergy.Fill.ToString("0.0000", ic) + " base " + c.BaseHealth.Current.ToString("0.0", ic) + " enemies " + n + ":" + hash.ToString("0.0000", ic) + " shots " + np + ":" + shots.ToString("0.000", ic)
 + " drones " + nd + ":" + drones.ToString("0.000", ic) + " hero " + (c.Hero != null ? c.Hero.transform.position.ToString("0.00", ic) : "-") + " mode " + c.Mode + " tower " + (c.SelectedTower != null ? c.SelectedTower.name : "-") + " cursor " + c.CursorCell
 + " | cam " + pan.Focus.ToString("0.000", ic) + " z" + pan.Zoom.ToString("0.000", ic) + " size " + UnityEngine.Camera.main.orthographicSize.ToString("0.000", ic) + " aspect " + UnityEngine.Camera.main.aspect.ToString("0.000", ic) + " at " + UnityEngine.Camera.main.transform.position.ToString("0.00", ic) + " screen " + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height + " lock " + pan.Locked + " | focus " + (f != null ? f.Stage + " active " + f.IsActive + " n" + f.Count : "none") + " body " + (body != null ? body.position.y.ToString("0.00", ic) : "-")
 + " | held " + c.Held + " paused " + c.Paused + " talk " + (c.Dialogue != null && c.Dialogue.IsPlaying ? c.Dialogue.Current.name : "-");
