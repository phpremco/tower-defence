namespace Game.Economy
{
    /// <summary>
    /// What the upgrade screen may show and sell. An upgrade is listed when it is in the campaign and, for a tower's
    /// upgrade, the tower exists as data: a tower whose upgrades are budgeted ahead of it (S5 Pre-A) has nothing to
    /// show yet. A listed tower's upgrades are sold only once the player owns the tower.
    /// </summary>
    public static class UpgradeOffer
    {
        /// <summary>True when the upgrade gets a place on the upgrade screen.</summary>
        public static bool IsListed(UpgradeDefinition upgrade, bool towerExists) =>
            upgrade.IsInCampaign && (string.IsNullOrEmpty(upgrade.TowerId) || towerExists);

        /// <summary>True when the upgrade can be bought: listed, and a tower's upgrade only for a tower the player owns.</summary>
        public static bool IsForSale(UpgradeDefinition upgrade, bool towerExists, ProgressService progress) =>
            IsListed(upgrade, towerExists) && (string.IsNullOrEmpty(upgrade.TowerId) || progress.IsTowerUnlocked(upgrade.TowerId));
    }
}
