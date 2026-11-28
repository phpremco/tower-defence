namespace Game.Editor
{
    /// <summary>
    /// A tower that is not built yet but whose permanent upgrades its continent's research budget already counts
    /// (<see cref="LevelSpecs.Planned"/>): the id its upgrades are filed under and the name of their group.
    /// </summary>
    public readonly struct PlannedUpgradeTower
    {
        public PlannedUpgradeTower(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        /// <summary>The id the tower will have; its upgrades are named after it.</summary>
        public string Id { get; }

        /// <summary>The tower's name as the upgrade group shows it.</summary>
        public string DisplayName { get; }
    }
}
