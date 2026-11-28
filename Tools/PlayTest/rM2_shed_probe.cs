// S5 round M2: what the shed parts of the scene's Lichenhides say (the view's flag, the count, each part's size and
// its bones' scale right now). Read-only.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var text = new System.Text.StringBuilder();
foreach (var view in UnityEngine.Object.FindObjectsByType<Game.Enemies.EnemyView>(UnityEngine.FindObjectsSortMode.None))
{
    if (!view.gameObject.activeInHierarchy) continue;
    object shed = typeof(Game.Enemies.EnemyView).GetField("_shed", flags).GetValue(view);
    bool byBody = (bool)typeof(Game.Enemies.EnemyView).GetField("_shedByBody", flags).GetValue(view);
    text.Append(view.name + " byBody " + byBody + " shed " + (shed == null ? "null" : ((Game.Enemies.ModelShedParts)shed).Shed + "/" + ((Game.Enemies.ModelShedParts)shed).Count));
    if (shed != null)
    {
        var bones = (UnityEngine.Transform[][])typeof(Game.Enemies.ModelShedParts).GetField("_bones", flags).GetValue(shed);
        var size = (float[])typeof(Game.Enemies.ModelShedParts).GetField("_size", flags).GetValue(shed);
        for (int i = 0; i < bones.Length; i++)
        {
            text.Append(" [" + i + " size " + size[i].ToString("0.00") + " bones " + bones[i].Length + (bones[i].Length > 0 ? " scale " + bones[i][0].localScale.ToString("0.00") + " lossy " + bones[i][0].lossyScale.ToString("0.00") : "") + "]");
        }
    }
    text.Append("; ");
    break;
}
return text.ToString();
