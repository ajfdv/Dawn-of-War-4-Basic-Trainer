using System;
using Assets.Code.Entities;
using Assets.Code.Vision;
using HarmonyLib;
using KingArt.Application;
using KingArt.BattleLib;
using KingArt.BattleLib.Config;
using KingArt.BattleLib.Factions;
using KingArt.BattleLib.Public.Combat;
using KingArt.BattleLib.Resources;

namespace BasicTrainer
{
    [HarmonyPatch(typeof(BattleParticipantService), nameof(BattleParticipantService.GetLocalPlayerBattleSlotId))]
    internal static class LocalPlayerSlotPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BattleParticipantService __instance, ref BattleSlotId __result)
        {
            TrainerState.BattleParticipantService = __instance;
            TrainerState.SetLocalSlot(__result);
        }
    }

    [HarmonyPatch(typeof(BattleView), "get_LocalPlayerBattleSlotId")]
    internal static class BattleViewLocalSlotPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref BattleSlotId __result)
        {
            TrainerState.SetLocalSlot(__result);
        }
    }

    [HarmonyPatch(typeof(ResourceSystem), nameof(ResourceSystem.GetResource))]
    internal static class ResourceSystemCapturePatch
    {
        [HarmonyPostfix]
        private static void Postfix(ResourceSystem __instance)
        {
            TrainerState.ResourceSystem = __instance;
        }
    }

    [HarmonyPatch(typeof(ServiceGame), "OnTimedUpdate")]
    internal static class ServiceGameUpdatePatch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            HotkeyService.Update();
        }
    }

    [HarmonyPatch(typeof(VisionService), nameof(VisionService.SetupClient))]
    internal static class VisionServiceSetupPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref bool fogOfWarEnable)
        {
            if (Plugin.Enabled.Value && TrainerState.FogRevealed)
            {
                fogOfWarEnable = false;
            }
        }

        [HarmonyPostfix]
        private static void Postfix(VisionService __instance)
        {
            TrainerState.CaptureVisionService(__instance);
        }
    }

    [HarmonyPatch(typeof(VisionService), "OnTimedLateUpdate")]
    internal static class VisionServiceLateUpdatePatch
    {
        [HarmonyPostfix]
        private static void Postfix(VisionService __instance)
        {
            TrainerState.CaptureVisionService(__instance);
        }
    }

    [HarmonyPatch(typeof(VisionService), "ToggleFogOfWar", new Type[] { typeof(bool) })]
    internal static class VisionServiceTogglePatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref bool value)
        {
            if (Plugin.Enabled.Value && TrainerState.FogRevealed)
            {
                value = false;
            }
        }
    }

    [HarmonyPatch(typeof(BattleSlotsVision), nameof(BattleSlotsVision.HasVision))]
    internal static class BattleSlotsVisionPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BattleSlotId battleSlotId, ref bool __result)
        {
            if (Plugin.ShouldApplyFog(battleSlotId))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(BattleSlotsVision), "SetObjectVisionStatus")]
    internal static class BattleSlotsVisionSetStatusPatch
    {
        [HarmonyPrefix]
        private static void Prefix(BattleSlotId battleSlotId, ref BattleSlotsVision.VisibilityStatus visibility)
        {
            if (Plugin.ShouldApplyFog(battleSlotId))
            {
                visibility = BattleSlotsVision.VisibilityStatus.Visible;
            }
        }
    }

    [HarmonyPatch(typeof(ScenarioConfig), "get_FogOfWarEnabled")]
    internal static class ScenarioConfigFogPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            if (Plugin.Enabled.Value && TrainerState.FogRevealed)
            {
                __result = false;
            }
        }
    }
}
