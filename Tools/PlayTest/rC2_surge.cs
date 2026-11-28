// S5 round C2: the level's own surge switched on for a still of its HUD (the contact counter), without playing to its
// first wave. Calls the schedule's private SetSurge with the level's surge event.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
Game.Levels.LevelEvent surge = null;
foreach (var e in c.Level.Events) { if (e.Kind == Game.Levels.LevelEventKind.Surge) surge = e; }
if (surge == null) return "the level has no surge";
var method = typeof(Game.Levels.LevelEventSchedule).GetMethod("SetSurge", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
if (method == null) return "no SetSurge";
method.Invoke(c.Events, new object[] { surge });
return "surge on";
