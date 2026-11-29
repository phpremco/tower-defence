// S5 round M6b: where the Gravemaw's cameo body is (BurrowSpotView's display child): "none", or its name, x z and height.
var view = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.BurrowSpotView>();
if (view == null) return "no burrow view";
var ic = System.Globalization.CultureInfo.InvariantCulture;
foreach (UnityEngine.Transform child in view.transform)
{
    if (child.name.EndsWith("_display"))
    {
        var p = child.position;
        return child.name + " at " + p.x.ToString("0.0", ic) + " " + p.z.ToString("0.0", ic) + " y " + p.y.ToString("0.00", ic) + " active " + child.gameObject.activeInHierarchy;
    }
}

return "none (t " + UnityEngine.Time.time.ToString("0.0", ic) + ")";
