using System;
using Assets.Code.Entities;
using Assets.Code.Vision;
using KingArt.BattleLib.Config;
using KingArt.BattleLib.Factions;
using KingArt.BattleLib.Messages.Public;
using KingArt.BattleLib.Resources;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BasicTrainer
{
    internal static class TrainerState
    {
        internal static bool HasLocalSlot { get; private set; }
        internal static BattleSlotId LocalPlayerBattleSlotId { get; private set; } = BattleSlotId.Invalid;
        internal static ResourceSystem ResourceSystem { get; set; }
        internal static VisionService VisionService { get; set; }
        internal static BattleParticipantService BattleParticipantService { get; set; }
        internal static bool FogRevealed { get; set; }
        internal static bool FogStateDirty { get; set; }
        internal static bool FogErrorLogged { get; set; }

        internal static bool HasEffectiveSlot => Plugin.LocalBattleSlotId.Value > 0 || HasLocalSlot;

        internal static BattleSlotId EffectiveLocalSlot => Plugin.LocalBattleSlotId.Value > 0
            ? (BattleSlotId)Plugin.LocalBattleSlotId.Value
            : LocalPlayerBattleSlotId;

        internal static void SetLocalSlot(BattleSlotId battleSlotId)
        {
            var value = (int)battleSlotId;
            if (value <= 0 || value > 16)
            {
                return;
            }

            if (HasLocalSlot && LocalPlayerBattleSlotId == battleSlotId)
            {
                return;
            }

            HasLocalSlot = true;
            LocalPlayerBattleSlotId = battleSlotId;

            if (Plugin.DebugLog.Value && Plugin.LocalBattleSlotId.Value <= 0)
            {
                Plugin.Logger.LogInfo($"Auto-captured local BattleSlotId: {battleSlotId}");
            }
        }

        internal static void CaptureVisionService(VisionService visionService)
        {
            if (visionService == null)
            {
                return;
            }

            VisionService = visionService;
            if (!Plugin.Enabled.Value || !FogStateDirty)
            {
                return;
            }

            if (TryToggleVisionFog(visionService, !FogRevealed))
            {
                FogStateDirty = false;
                if (Plugin.DebugLog.Value)
                {
                    Plugin.Logger.LogInfo($"Fog state applied: {(FogRevealed ? "revealed" : "normal")}");
                }
            }
        }

        internal static bool TryToggleVisionFog(VisionService visionService, bool enableFog)
        {
            if (visionService == null)
            {
                return false;
            }

            try
            {
                visionService.ToggleFogOfWar(enableFog);
                FogErrorLogged = false;
                return true;
            }
            catch (Exception ex)
            {
                if (!FogErrorLogged)
                {
                    FogErrorLogged = true;
                    Plugin.Logger.LogWarning($"Fog toggle deferred until game config is ready: {ex.GetType().Name}");
                }
                return false;
            }
        }
    }

    internal static class HotkeyService
    {
        private static int _lastFrame = -1;
        private static bool _requireAlt = true;
        private static bool _warnedNoKeyboard;
        private static Key _fogKey = Key.Numpad0;
        private static Key _resourceKey = Key.Numpad1;

        internal static void Initialize()
        {
            _fogKey = ParseKey(Plugin.FogKey.Value, Key.Numpad0);
            _resourceKey = ParseKey(Plugin.ResourceKey.Value, Key.Numpad1);
            _requireAlt = Plugin.RequireAltModifier.Value;
        }

        internal static void Update()
        {
            if (!Plugin.Enabled.Value || Time.frameCount == _lastFrame)
            {
                return;
            }

            _lastFrame = Time.frameCount;
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                if (!_warnedNoKeyboard)
                {
                    _warnedNoKeyboard = true;
                    Plugin.Logger.LogWarning("InputSystem keyboard is not available; hotkeys are inactive.");
                }
                return;
            }

            if (_requireAlt && !keyboard.altKey.isPressed)
            {
                return;
            }

            if (keyboard[_fogKey].wasPressedThisFrame)
            {
                ToggleFog();
            }

            if (keyboard[_resourceKey].wasPressedThisFrame)
            {
                AddFactionResources();
            }
        }

        private static void ToggleFog()
        {
            TrainerState.FogRevealed = !TrainerState.FogRevealed;
            TrainerState.FogStateDirty = true;

            var visionService = TrainerState.VisionService;
            if (visionService == null)
            {
                Plugin.Logger.LogWarning("VisionService is not captured yet; the fog toggle will be applied when it is available.");
                return;
            }

            if (TrainerState.TryToggleVisionFog(visionService, !TrainerState.FogRevealed))
            {
                TrainerState.FogStateDirty = false;
                if (Plugin.DebugLog.Value)
                {
                    Plugin.Logger.LogInfo($"Fog of war {(TrainerState.FogRevealed ? "revealed" : "enabled")}");
                }
            }
        }

        private static void AddFactionResources()
        {
            var resourceSystem = TrainerState.ResourceSystem;
            if (resourceSystem == null || !TrainerState.HasEffectiveSlot)
            {
                Plugin.Logger.LogWarning("Resource system or local slot is not ready yet.");
                return;
            }

            var slot = TrainerState.EffectiveLocalSlot;
            var faction = Faction.Neutral;
            TrainerState.BattleParticipantService?.TryGetFaction(slot, out faction);

            var amount = Plugin.ResourcePerPress.Value;
            foreach (var type in GetFactionResources(faction))
            {
                var current = resourceSystem.GetResource(slot, type);
                resourceSystem.SetResource(slot, type, ResourceChangeReason.Cheat, current + amount);
                if (Plugin.DebugLog.Value)
                {
                    Plugin.Logger.LogInfo($"Added {amount} {type} to slot {slot} ({faction}): {current} -> {current + amount}");
                }
            }
        }

        private static ResourceType[] GetFactionResources(Faction faction)
        {
            switch (faction)
            {
                case Faction.SpaceMarine:
                    return new[] { ResourceType.Requisition, ResourceType.Power, ResourceType.CommandPoints };
                case Faction.Ork:
                    return new[] { ResourceType.Requisition, ResourceType.Power, ResourceType.Waaagh, ResourceType.CommandPoints };
                case Faction.Necron:
                    return new[] { ResourceType.Requisition, ResourceType.Power, ResourceType.Dominion, ResourceType.CommandPoints };
                case Faction.AdeptusMechanicus:
                    return new[] { ResourceType.Requisition, ResourceType.Power, ResourceType.ResearchPoints, ResourceType.CommandPoints };
                default:
                    return new[] { ResourceType.Requisition, ResourceType.Power };
            }
        }

        private static Key ParseKey(string value, Key fallback)
        {
            if (Enum.TryParse(value, true, out Key parsed))
            {
                return parsed;
            }

            Plugin.Logger.LogWarning($"Invalid hotkey '{value}'; using {fallback}");
            return fallback;
        }
    }
}
