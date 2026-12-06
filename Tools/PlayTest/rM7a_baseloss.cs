// S5 round M7a, stage only: the base takes all its health at once (the real end of a lost level).
if (!UnityEngine.Application.productName.Contains("stage")) return "not the stage";
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
c.BaseHealth.TakeDamage(c.BaseHealth.Current + 1f);
return "base " + c.BaseHealth.Current + " outcome " + c.Outcome;
