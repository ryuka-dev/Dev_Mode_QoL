using System;
using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.Items;

namespace DevModeQoL
{
    /// <summary>
    /// Makes the spawn menu list every item the game has, not only the ones that survive the two
    /// gaps in the way the overlay collects them.
    ///
    /// The overlay does not read the game's item registry. It asks the asset system for everything
    /// carrying the <c>ItemDefinitions</c> label, files each result under a category, and then
    /// drops, among others, every item flagged <see cref="ItemDefinition.unreleased"/> or
    /// <see cref="ItemDefinition.hideFromDevtools"/> before building the buttons.
    ///
    /// Both gaps are closed here, right before the game turns its lists into buttons:
    ///
    /// 1. Every item in <see cref="ItemDatabase"/>, the registry <see cref="ItemId"/> indexes and
    ///    the authority on which items exist, is offered to the game's own categorisation. An item
    ///    the label pass missed gets filed; an item it already has is ignored; an item the game
    ///    leaves out on purpose - a weapon flagged as not usable by the player - stays out, because
    ///    the decision is still the game's own.
    /// 2. The two flags are cleared for the length of that one method and put back afterwards.
    ///    <c>unreleased</c> also decides <see cref="ItemDefinition.AllowedInGame"/>, which keeps an
    ///    item out of shops, loot and the inventory, so it must never stay cleared: outside the
    ///    method the game still treats the item as unreleased, and refuses to spawn it.
    ///
    /// The other filters are left alone: a deprecated item, or one that belongs to a different
    /// edition of the game, stays out of the menu.
    /// </summary>
    internal sealed class SpawnMenuCatalog : IDisposable
    {
        /// <summary>An item's flags as the game's data had them.</summary>
        private struct OriginalFlags
        {
            public ItemDefinition Item;
            public bool Unreleased;
            public bool HideFromDevtools;
        }

        /// <summary>
        /// The items whose flags this service cleared, with the values to put back. Empty whenever
        /// the game is not inside <c>PopulateSpawnMenuItems</c>.
        /// </summary>
        private readonly List<OriginalFlags> lifted = new List<OriginalFlags>();

        /// <summary>
        /// The game is about to turn its item lists into buttons. This is the last moment where
        /// the list can still be completed and the only moment where the filter can be lifted.
        /// </summary>
        public void OnPopulatingItems(DevToolsManager manager)
        {
            // A previous pass that never reached its finalizer must not leave a flag cleared.
            RestoreHidingFlags();

            if (!Plugin.ShowEveryItem.Value || manager == null)
            {
                return;
            }

            Dictionary<string, Dictionary<ItemId, ItemDefinition>> lists =
                DevToolsInternals.GetItemLists(manager);
            if (lists == null)
            {
                return;
            }

            int added = AddItemsTheLabelPassMissed(manager, lists);
            int unhidden = LiftHidingFlags(lists);

            Plugin.LogVerbose(
                "Spawn menu catalog: " + CountItems(lists) + " item(s) listed, " + added
                + " of them added from the item database, " + unhidden
                + " shown past the unreleased and hidden flags.");
        }

        /// <summary>The game has built its buttons; the item data goes back as it was.</summary>
        public void OnItemsPopulated()
        {
            RestoreHidingFlags();
        }

        /// <summary>
        /// Offers the game every item its registry knows about. Returns how many the game accepted
        /// that it did not already have.
        /// </summary>
        private static int AddItemsTheLabelPassMissed(
            DevToolsManager manager, Dictionary<string, Dictionary<ItemId, ItemDefinition>> lists)
        {
            AsyncAssetLoading assets = StaticInstance<AsyncAssetLoading>.Instance;
            ItemDatabase database = assets == null ? null : assets.itemDatabase;
            if (database == null)
            {
                return 0;
            }

            List<ItemDefinition> everyItem = database.GetRawList();
            if (everyItem == null)
            {
                return 0;
            }

            HashSet<ItemDefinition> alreadyListed = CollectItems(lists);
            int before = alreadyListed.Count;

            for (int i = 0; i < everyItem.Count; i++)
            {
                ItemDefinition item = everyItem[i];

                // The registry is indexed by item id, so it has a hole wherever an id was retired.
                if (item == null || alreadyListed.Contains(item))
                {
                    continue;
                }

                DevToolsInternals.AddToItemList(manager, item);
            }

            return CountItems(lists) - before;
        }

        /// <summary>
        /// Clears the flags that would keep an item from becoming a button, and remembers what
        /// every changed item had. Returns how many items were changed.
        /// </summary>
        private int LiftHidingFlags(Dictionary<string, Dictionary<ItemId, ItemDefinition>> lists)
        {
            foreach (Dictionary<ItemId, ItemDefinition> category in lists.Values)
            {
                foreach (ItemDefinition item in category.Values)
                {
                    if (item == null || (!item.unreleased && !item.hideFromDevtools))
                    {
                        continue;
                    }

                    // Recorded before the change, so a failure in between cannot lose the original.
                    lifted.Add(new OriginalFlags
                    {
                        Item = item,
                        Unreleased = item.unreleased,
                        HideFromDevtools = item.hideFromDevtools
                    });

                    item.unreleased = false;
                    item.hideFromDevtools = false;
                }
            }

            return lifted.Count;
        }

        private void RestoreHidingFlags()
        {
            // Newest first: should an item ever be recorded twice, its first record is the original.
            for (int i = lifted.Count - 1; i >= 0; i--)
            {
                OriginalFlags original = lifted[i];
                if (original.Item != null)
                {
                    original.Item.unreleased = original.Unreleased;
                    original.Item.hideFromDevtools = original.HideFromDevtools;
                }
            }

            lifted.Clear();
        }

        private static HashSet<ItemDefinition> CollectItems(
            Dictionary<string, Dictionary<ItemId, ItemDefinition>> lists)
        {
            HashSet<ItemDefinition> items = new HashSet<ItemDefinition>();

            foreach (Dictionary<ItemId, ItemDefinition> category in lists.Values)
            {
                foreach (ItemDefinition item in category.Values)
                {
                    if (item != null)
                    {
                        items.Add(item);
                    }
                }
            }

            return items;
        }

        private static int CountItems(Dictionary<string, Dictionary<ItemId, ItemDefinition>> lists)
        {
            return CollectItems(lists).Count;
        }

        public void Dispose()
        {
            RestoreHidingFlags();
        }
    }
}
