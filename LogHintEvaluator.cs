using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BBI.Unity.Game;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace LogHint
{
    internal static class LogHintEvaluator
    {
        private const string ShipbreakerLogFixGuid = "com.dcragusa.shipbreakerlogfix";
        private const string Entry77Name = "Narrative_Entry_77";
        private const string ScogCompanyName = "Company_SCOG_ModulePropertyAsset";
        private const string GhostShipAffixName = "GhostShip_ModulePropertyAsset";

        private static readonly string[] FreeModeGhostDifficulties = { "_5", "_6", "_7", "_8", "_9", "_10" };
        private static readonly HashSet<int> sCollectedComponentIds = new HashSet<int>();

        private static readonly AccessTools.FieldRef<NarrativeItemComponent, NarrativeEntryAsset> sOverrideEntryRef =
            Plugin.FieldRef<NarrativeItemComponent, NarrativeEntryAsset>("m_OverrideNarrativeEntryAsset");

        internal static void RecordCollectedComponent(NarrativeItemComponent comp)
        {
            if (comp != null)
            {
                sCollectedComponentIds.Add(comp.GetInstanceID());
            }
        }

        internal static void ClearCollectedTracking() => sCollectedComponentIds.Clear();

        internal static int CountAvailableLogsForShipType(ShipPreview preview)
        {
            var entries = Main.Instance?.MainSettings?.NarrativeSettings?.NarrativeAssetList?.NarrativeEntries;
            var profile = PlayerProfileService.Instance?.Profile;
            if (preview?.Properties == null || entries == null || profile == null)
            {
                return 0;
            }

            bool logFixInstalled = Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(ShipbreakerLogFixGuid);
            return entries.Count(e => IsEntrySpawnableForPreview(e, preview, profile, logFixInstalled));
        }

        internal static int CountUncollectedLogsOnCurrentShip(ShipPreview currentPreview, out bool usedLiveBayCheck)
        {
            if (currentPreview == null)
            {
                usedLiveBayCheck = false;
                return 0;
            }

            if (currentPreview.SpawnedShipRoot == null)
            {
                usedLiveBayCheck = false;
                return CountAvailableLogsForShipType(currentPreview);
            }

            usedLiveBayCheck = true;

            var profile = PlayerProfileService.Instance?.Profile;
            if (profile == null)
            {
                return 0;
            }

            var pickups = UnityEngine.Object.FindObjectsOfType<NarrativeItemComponent>();
            int overrideCount = 0;
            int genericPickupCount = 0;

            foreach (var nic in pickups)
            {
                if (nic == null || !nic.enabled || !nic.gameObject.activeInHierarchy ||
                    sCollectedComponentIds.Contains(nic.GetInstanceID()))
                {
                    continue;
                }

                NarrativeEntryAsset overrideEntry = sOverrideEntryRef?.Invoke(nic);
                if (overrideEntry != null)
                {
                    if (!overrideEntry.OneTimeCollectible || !IsEntryCollected(profile, overrideEntry))
                    {
                        overrideCount++;
                    }
                }
                else
                {
                    genericPickupCount++;
                }
            }

            if (genericPickupCount > 0)
            {
                return overrideCount + Math.Min(genericPickupCount, CountAvailableLogsForShipType(currentPreview));
            }

            return overrideCount;
        }

        private static bool IsEntryCollected(PlayerProfile profile, NarrativeEntryAsset entry)
        {
            var inv = profile?.NarrativeInventory;
            return inv != null && entry != null &&
                   (HasEntry(inv.CollectedUnidentifiedNarrativeEntries, entry.ID) ||
                    HasEntry(inv.CollectedIdentifiedNarrativeEntries, entry.ID));
        }

        private static bool HasEntry<TKey, TCollection>(IDictionary<TKey, TCollection> dict, TKey id)
            where TCollection : ICollection =>
            dict != null && dict.TryGetValue(id, out var items) && items != null && items.Count > 0;

        private static bool IsEntrySpawnableForPreview(
            NarrativeEntryAsset entry,
            ShipPreview preview,
            PlayerProfile profile,
            bool logFixInstalled)
        {
            PropertyContainer props = preview?.Properties;
            if (entry?.Category == null || props == null || !entry.OneTimeCollectible || IsEntryCollected(profile, entry))
            {
                return false;
            }

            if (logFixInstalled && entry.name == Entry77Name)
            {
                return IsScogCompany(props) && (HasGhostShipAffix(props) || AreGhostShipsUnlocked(props, profile));
            }

            string shipKey = preview.ConstructionAssetRef?.RuntimeKey as string;
            var possibleShips = entry.PossibleShipsRef;
            if (!string.IsNullOrEmpty(shipKey) && possibleShips is { Length: > 0 } &&
                !possibleShips.Any(s => (s?.RuntimeKey as string) == shipKey))
            {
                return false;
            }

            // Read PossibleThemes and PossibleCompanies via their C# property getters so ShipbreakerLogFix's Entry 40 patch runs.
            var themes = entry.PossibleThemes;
            var difficulties = entry.PossibleDifficulties;
            var valueRanges = entry.PossibleValueRanges;
            var companies = entry.PossibleCompanies;
            var affixes = entry.PossibleAffixes;

            if (!Matches(props, PropertyContainer.Property.Theme, themes) ||
                !Matches(props, PropertyContainer.Property.Difficulty, difficulties) ||
                !Matches(props, PropertyContainer.Property.ValueRange, valueRanges) ||
                !Matches(props, PropertyContainer.Property.Company, companies) ||
                (affixes is { Length: > 0 } && !affixes.Any(a => HasAsset(props.Affixes, a))))
            {
                return false;
            }

            if (props.TryGetHighestPriorityProperty(out ModulePropertyAsset highest))
            {
                // Matches vanilla NarrativeEntryIsSpawnable IL: non-empty PossibleAffixes checks props.Affixes.
                return (themes is { Length: > 0 } && HasAsset(themes, highest)) ||
                       (difficulties is { Length: > 0 } && HasAsset(difficulties, highest)) ||
                       (valueRanges is { Length: > 0 } && HasAsset(valueRanges, highest)) ||
                       (companies is { Length: > 0 } && HasAsset(companies, highest)) ||
                       (affixes is { Length: > 0 } && HasAsset(props.Affixes, highest));
            }

            return true;
        }

        private static bool Matches(PropertyContainer props, PropertyContainer.Property prop, ModulePropertyAsset[] allowed) =>
            allowed == null || allowed.Length == 0 || props.ContainsAny(prop, allowed);

        private static bool HasAsset(IEnumerable<ModulePropertyAsset> source, ModulePropertyAsset target) =>
            source != null && target != null && source.Any(x => x == target);

        private static bool IsScogCompany(PropertyContainer props) =>
            props.GetPropertyAsset(PropertyContainer.Property.Company)?.name == ScogCompanyName;

        private static bool HasGhostShipAffix(PropertyContainer props) =>
            props.Affixes != null && props.Affixes.Any(a => a != null && a.name == GhostShipAffixName);

        private static bool AreGhostShipsUnlocked(PropertyContainer props, PlayerProfile profile)
        {
            switch (GameSession.CurrentSessionType)
            {
                case GameSession.SessionType.Career:
                    return profile?.CertificationTiers != null &&
                           profile.CertificationTiers.TryGetValue(CertificationType.WorkPermit, out int workPermit) &&
                           workPermit >= 15;
                case GameSession.SessionType.FreeMode:
                    string diffName = props.GetPropertyAsset(PropertyContainer.Property.Difficulty)?.name;
                    return diffName != null && FreeModeGhostDifficulties.Any(diffName.Contains);
                default:
                    return false;
            }
        }
    }
}
