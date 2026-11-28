// S5 round M4e: for stills only. EnvironmentInstancer culls its groups against the game camera in LateUpdate, so a still
// whose camera is moved for the one render (rM2_shot.cs) lost every group outside the game's own view (Hollow Strata's
// sinkhole "did not show" in M4's stills for this reason). This gives every group bounds no frustum misses; step a
// frame afterwards. Nothing is put back: leave Play Mode after the stills.
var instancer = UnityEngine.Object.FindFirstObjectByType<Game.Levels.EnvironmentInstancer>();
if (instancer == null) return "no instancer";
var batches = (System.Collections.IList)typeof(Game.Levels.EnvironmentInstancer).GetField("_batches", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(instancer);
foreach (object batch in batches) batch.GetType().GetField("Bounds").SetValue(batch, new UnityEngine.Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.one * 4000f));
return "uncull " + batches.Count;
