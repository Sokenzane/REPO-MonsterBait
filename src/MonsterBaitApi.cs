namespace MonsterBait
{
    /// <summary>
    /// Small read-only API for other mods (Taxman Contracts reads it through reflection, so neither mod needs
    /// the other). Meaningful on the host. Keep names and signatures stable.
    /// </summary>
    public static class MonsterBaitApi
    {
        /// <summary>Bumped if a member changes meaning.</summary>
        public const int Version = 1;

        /// <summary>True when the bait is turned on in the config and was added to the shop.</summary>
        public static bool IsEnabled() => ModConfig.Enabled.Value && BaitPrefab.Item != null;

        /// <summary>Monsters killed in the current level while lured by a bait (or a few seconds after).</summary>
        public static int LuredKills() => Lure.InLevel ? Lure.Kills : 0;

        /// <summary>Baits playing right now in the current level.</summary>
        public static int ActiveBaits()
        {
            int n = 0;
            foreach (var b in BaitItem.All) if (b && b.Luring) n++;
            return n;
        }

        /// <summary>Baits the team owns (bought and not used up yet), or 0 if unknown.</summary>
        public static int OwnedBaits()
        {
            var stats = StatsManager.instance;
            if (!stats || stats.itemsPurchased == null) return 0;
            return stats.itemsPurchased.TryGetValue(BaitPrefab.PrefabName, out int n) ? n : 0;
        }

        /// <summary>True if this monster (any object of its hierarchy) is lured by a bait right now or was a moment ago.</summary>
        public static bool IsLured(UnityEngine.GameObject enemy)
        {
            if (!enemy) return false;
            var e = enemy.GetComponentInParent<Enemy>() ?? enemy.GetComponentInChildren<Enemy>();
            return Lure.IsLured(e);
        }
    }
}
