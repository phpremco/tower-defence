// S5 round M7a: the number of the wave under way.
return Game.Core.Services.TryGet(out Game.Levels.LevelContext c) ? c.WaveNumber.ToString() : "0";
