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
    /// drops any item whose <see cref="ItemDefinition.includedInEarlyAccess"/> flag is off before
    /// building the buttons. That flag is read in exactly one place in the whole game - that filter
    /// - so an item shipped without the flag being flipped is a fully working item that only the
    /// developer overlay refuses to show. Dinner Jacket is one of seventeen such items in v0.18.5.
    ///
    /// Both gaps are closed here, right before the game turns its lists into buttons:
    ///
    /// 1. Every item in <see cref="ItemDatabase"/>, the registry <see cref="ItemId"/> indexes and
    ///    the authority on which items exist, is offered to the game's own categorisation. An item
    ///    the label pass missed gets filed; an item it already has is ignored; an item the game
    ///    leaves out on purpose - a weapon flagged as not usable by the player - stays out, because
    ///    the decision is still the game's own.
    /// 2. The early access filter is lifted for the length of that one method by turning the flag
    ///    on and turning it back off afterwards, so nothing outside the overlay ever sees a value
    ///    the game's data did not put there.
    ///
    /// The demo filter next to it is left alone: in a demo build an excluded item is genuinely
    /// absent, and the game refuses to spawn it anyway.
    /// </summary>
    internal sealed class SpawnMenuCatalog : IDisposable
    {
        /// <summary>
        /// The items whose early access flag this service turned on, in the order it turned them
        /// on, so the original value can be put back. Empty whenever the game is not inside
        /// <c>PopulateSpawnMenuItems</c>.
        /// </summary>
        private readonly List<ItemDefinition> lifted = new List<ItemDefinition>();

        /// <summary>
        /// The game is about to turn its item lists into buttons. This is the last moment where
        /// the list can still be completed and the only moment where the filter can be lifted.
        /// </summary>
        public void OnPopulatingItems(DevToolsManager manager)
        {
            // A previous pass that never reached its finalizer must not leave a flag lifted.
            RestoreEarlyAccessFlags();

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
            int unhidden = LiftEarlyAccessFilter(lists);

            Plugin.LogVerbose(
                "Spawn menu catalog: " + CountItems(lists) + " item(s) listed, " + added
                + " of them added from the item database, " + unhidden
                + " shown past the early access filter.");
        }

        /// <summary>The game has built its buttons; the item data goes back as it was.</summary>
        public void OnItemsPopulated()
        {
            RestoreEarlyAccessFlags();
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
        /// Turns the early access flag on for the items that are about to become buttons, and
        /// remembers every item it changed. Returns how many were changed.
        /// </summary>
        private int LiftEarlyAccessFilter(Dictionary<string, Dictionary<ItemId, ItemDefinition>> lists)
        {
            AsyncAssetLoading assets = StaticInstance<AsyncAssetLoading>.Instance;

            // The filter only bites in a full build; anywhere else there is nothing to lift.
            if (assets == null || !assets.IsFullGame)
            {
                return 0;
            }

            foreach (Dictionary<ItemId, ItemDefinition> category in lists.Values)
            {
                foreach (ItemDefinition item in category.Values)
                {
                    if (item == null || item.includedInEarlyAccess)
                    {
                        continue;
                    }

                    item.includedInEarlyAccess = true;
                    lifted.Add(item);
                }
            }

            return lifted.Count;
        }

        private void RestoreEarlyAccessFlags()
        {
            for (int i = 0; i < lifted.Count; i++)
            {
                if (lifted[i] != null)
                {
                    lifted[i].includedInEarlyAccess = false;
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
            RestoreEarlyAccessFlags();
        }
    }
}
