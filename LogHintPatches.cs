using System.Collections.Generic;
using BBI.Unity.Game;
using HarmonyLib;

namespace LogHint
{
    [HarmonyPatch]
    internal static class LogHintPatches
    {
        private static readonly AccessTools.FieldRef<JobBoardScreenController, ShipCardController> sCurrentCardRef =
            Plugin.FieldRef<JobBoardScreenController, ShipCardController>("m_CurrentShipCardController");

        private static readonly AccessTools.FieldRef<JobBoardScreenController, List<ShipCardController>> sAvailableCardsRef =
            Plugin.FieldRef<JobBoardScreenController, List<ShipCardController>>("m_AvailableShipsCardControllers");

        [HarmonyPatch(typeof(ShipCardController), "SetShipPreview")]
        [HarmonyPostfix]
        private static void ShipCardController_SetShipPreview_Postfix(ShipCardController __instance) =>
            ShipCardLogBadge.AttachAndRefresh(__instance);

        [HarmonyPatch(typeof(ShipCardController), "SetCardType")]
        [HarmonyPostfix]
        private static void ShipCardController_SetCardType_Postfix(ShipCardController __instance) =>
            ShipCardLogBadge.AttachAndRefresh(__instance);

        [HarmonyPatch(typeof(JobBoardScreenController), "ShowJobBoard")]
        [HarmonyPostfix]
        private static void JobBoardScreenController_ShowJobBoard_Postfix(JobBoardScreenController __instance)
        {
            if (__instance == null)
            {
                return;
            }

            ShipCardLogBadge.AttachAndRefresh(sCurrentCardRef?.Invoke(__instance));

            var availableCards = sAvailableCardsRef?.Invoke(__instance);
            if (availableCards == null)
            {
                return;
            }

            foreach (var card in availableCards)
            {
                if (card != null && card.gameObject.activeSelf)
                {
                    ShipCardLogBadge.AttachAndRefresh(card);
                }
            }
        }

        [HarmonyPatch(typeof(NarrativeItemComponent), nameof(NarrativeItemComponent.Collect))]
        [HarmonyPostfix]
        private static void NarrativeItemComponent_Collect_Postfix(NarrativeItemComponent __instance) =>
            LogHintEvaluator.RecordCollectedComponent(__instance);

        [HarmonyPatch(typeof(SceneLoader), nameof(SceneLoader.TearDownAndLoadFrontEndAsync))]
        [HarmonyPrefix]
        private static void SceneLoader_TearDownAndLoadFrontEndAsync_Prefix()
        {
            LogHintTooltip.HideAll();
            LogHintEvaluator.ClearCollectedTracking();
        }

        [HarmonyPatch(typeof(ShipPreview), nameof(ShipPreview.DespawnModuleAsync))]
        [HarmonyPrefix]
        private static void ShipPreview_DespawnModuleAsync_Prefix() =>
            LogHintEvaluator.ClearCollectedTracking();
    }
}
