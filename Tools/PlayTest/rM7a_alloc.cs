// S5 round M7a: GC allocations (as Is.Not.AllocatingGCMemory counts them) of the film's numbers (its LateUpdate) and of
// every coated creature's view (its Update), 60 calls each; the control must count 3.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
recorder.FilterToCurrentThread();
System.Func<System.Action, int, int> count = (action, times) =>
{
    recorder.enabled = false; recorder.enabled = true;
    for (int i = 0; i < times; i++) action();
    recorder.enabled = false;
    return recorder.sampleBlockCount;
};
object keep = null;
System.Action control = () => keep = new byte[100];
control();
var numbers = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FilmNumbersView>();
var late = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), numbers, typeof(Game.Levels.FilmNumbersView).GetMethod("LateUpdate", flags));
late();
var sb = new System.Text.StringBuilder();
sb.Append("control ").Append(count(control, 3)).Append("; numbers shown ").Append(numbers.Count).Append(", 60 frames: ").Append(count(late, 60)).Append(" allocations");
int total = 0, n = 0;
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!e.IsAlive || !e.IsConditioned) continue;
    var view = e.GetComponent<Game.Enemies.EnemyView>();
    var update = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), view, typeof(Game.Enemies.EnemyView).GetMethod("Update", flags));
    update();
    total += count(update, 60);
    n++;
}
sb.Append("; views of ").Append(n).Append(" coated creatures, 60 frames each: ").Append(total).Append(" allocations");
return sb.ToString();
