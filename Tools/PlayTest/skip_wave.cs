// Starts the next wave at once. With developer mode on this is the game's own fast-forward (the rest of the running
// wave comes out first). Without it (the stage's stills) the level controller's StartNextWave is called directly: the
// rest of the running wave is dropped, the next wave starts on the real path (routes, events, HUD).
// S5 round C3: LevelContext.SkipWaveRequested is gone; the HUD's own button (CallWaveRequested) refuses mid-wave.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext context))
{
    return "no context";
}

if (context.Outcome != Game.Levels.LevelOutcome.Running)
{
    return "level over: " + context.Outcome;
}

if (context.FastForwardAllowed)
{
    context.FastForwardWaveRequested.Raise();
    return "wave " + context.WaveNumber;
}

var controller = UnityEngine.Object.FindAnyObjectByType<Game.Levels.LevelController>();
if (controller == null)
{
    return "no level controller";
}

var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var clock = (Game.Levels.WaveClock)typeof(Game.Levels.LevelController).GetField("_clock", flags).GetValue(controller);
if (clock.AllStarted)
{
    return "last wave already started: " + context.WaveNumber;
}

typeof(Game.Levels.LevelController).GetMethod("StartNextWave", flags).Invoke(controller, null);
return "wave " + context.WaveNumber;
