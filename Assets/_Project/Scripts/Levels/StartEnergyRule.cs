namespace Game.Levels
{
    /// <summary>
    /// The drone energy a level starts with on a difficulty (S5 Pre-A): the level's own figure when it sets one
    /// (<see cref="LevelDefinition.TryGetStartEnergy"/>), else the difficulty's (<see cref="DifficultyProfile.DroneEnergyStart"/>,
    /// nought: no drone is free at the start). As with the start money (<see cref="StartMoneyRule"/>) this is the one
    /// place the figure is made: the level's store, the balance model and the checks read it here.
    /// </summary>
    public static class StartEnergyRule
    {
        public static int For(LevelDefinition level, DifficultyProfile difficulty)
        {
            if (difficulty == null)
            {
                return 0;
            }

            return level != null && level.TryGetStartEnergy(difficulty, out int own) ? own : difficulty.DroneEnergyStart;
        }
    }
}
