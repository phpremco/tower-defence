// S5 round M5c: where the harvest drone is and what it does, for the mining still (rM5c_stills.sh): "x z work|none carrying".
foreach (var drone in UnityEngine.Object.FindObjectsByType<Game.Drones.Drone>(UnityEngine.FindObjectsSortMode.None))
{
    if (drone.Definition.Kind.ToString() != "Harvest") continue;
    var p = drone.transform.position;
    var ic = System.Globalization.CultureInfo.InvariantCulture;
    string work = "none";
    if (drone.WorkPoint.HasValue)
    {
        var w = drone.WorkPoint.Value;
        float dx = w.x - p.x, dz = w.z - p.z;
        work = UnityEngine.Mathf.Sqrt(dx * dx + dz * dz).ToString("0.0", ic);
    }
    return p.x.ToString("0.0", ic) + " " + p.z.ToString("0.0", ic) + " " + work + " " + drone.IsCarrying;
}
return "0 0 none nodrone";
