// Round 88s: the gate-bite views on the field right now (active, the mark, where), for a diagnosis of the stills.
var sb = new System.Text.StringBuilder();
foreach (var bite in UnityEngine.Object.FindObjectsByType<Game.Enemies.GateBiteView>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var mark = bite.transform.Find("Mark");
    var chips = bite.transform.Find("Chips").GetComponent<UnityEngine.ParticleSystem>();
    sb.Append("bite active=").Append(bite.gameObject.activeSelf).Append(" mark=").Append(mark.gameObject.activeSelf).Append(" at ").Append(mark.position.ToString("0.0")).Append(" size ").Append(mark.localScale.x.ToString("0.00")).Append(" age=").Append(((float)typeof(Game.Enemies.GateBiteView).GetField("_age", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(bite)).ToString("0.00")).Append(" chips=").Append(chips.particleCount).Append(" | ");
}
foreach (var enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    var view = enemy.GetComponent<Game.Enemies.EnemyView>();
    if (enemy.IsAlive && enemy.IsBesieging) sb.Append(" cooldown=").Append(((float)typeof(Game.Enemies.Enemy).GetField("_attackCooldown", f).GetValue(enemy)).ToString("0.00")).Append(" attackTime=").Append(((float)typeof(Game.Enemies.EnemyView).GetField("_attackTime", f).GetValue(view)).ToString("0.00")).Append(" pending=").Append(typeof(Game.Enemies.EnemyView).GetField("_impactPending", f).GetValue(view)).Append(" secs=").Append(((float)typeof(Game.Enemies.EnemyView).GetField("_attackSeconds", f).GetValue(view)).ToString("0.00")).Append(" ");
    if (enemy.IsAlive && enemy.IsBesieging) sb.Append(enemy.Definition.name).Append(" at ").Append(enemy.Position.ToString("0.0")).Append(" besieging=").Append(enemy.IsBesieging).Append(" | ");
}
return sb.Length == 0 ? "no bite view" : sb.ToString();
