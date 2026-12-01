using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using KingArt.BattleLib.Factions;

namespace BasicTrainer
{
    internal static class PluginInfo
    {
        public const string Guid = "com.ajfdv.dow4.basictrainer";
        public const string Name = "BasicTrainer";
        public const string Version = "0.5.1";
    }

    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public sealed class Plugin : BasePlugin
    {
        internal static ManualLogSource Logger;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<int> LocalBattleSlotId;
        internal static ConfigEntry<bool> StartRevealed;
        internal static ConfigEntry<bool> DebugLog;
        internal static ConfigEntry<float> ResourcePerPress;
        internal static ConfigEntry<string> FogKey;
        internal static ConfigEntry<string> ResourceKey;
        internal static ConfigEntry<bool> RequireAltModifier;

        public override void Load()
        {
            Logger = Log;

            Enabled = Config.Bind("General", "Enabled", true, "Enable or disable all trainer effects.");
            LocalBattleSlotId = Config.Bind("General", "LocalBattleSlotId", 1, new ConfigDescription("Local player battle slot. Set to 0 to auto-capture from the game.", new AcceptableValueRange<int>(0, 64)));
            DebugLog = Config.Bind("General", "DebugLog", true, "Log load messages, resource adds, and fog changes.");

            StartRevealed = Config.Bind("FogOfWar", "StartRevealed", false, "Start with fog of war revealed. The default keeps normal fog enabled; Alt+Numpad0 toggles it at runtime.");

            ResourcePerPress = Config.Bind("Hotkeys", "ResourcePerPress", 1000f, new ConfigDescription("Amount added to each faction resource per hotkey press.", new AcceptableValueRange<float>(1f, 100000f)));
            FogKey = Config.Bind("Hotkeys", "FogKey", "Numpad0", "Toggle fog of war. Uses UnityEngine.InputSystem key names.");
            ResourceKey = Config.Bind("Hotkeys", "ResourceKey", "Numpad1", "Add resources for the local player's faction. Uses UnityEngine.InputSystem key names.");
            RequireAltModifier = Config.Bind("Hotkeys", "RequireAltModifier", true, "Require Alt to be held for trainer hotkeys.");

            TrainerState.FogRevealed = StartRevealed.Value;
            TrainerState.FogStateDirty = StartRevealed.Value;
            HotkeyService.Initialize();

            new Harmony(PluginInfo.Guid).PatchAll(typeof(Plugin).Assembly);

            Logger.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded and patches applied.");
            Logger.LogInfo($"LocalBattleSlotId: {(LocalBattleSlotId.Value > 0 ? LocalBattleSlotId.Value.ToString() : "auto")}");
            Logger.LogInfo($"Fog start revealed: {StartRevealed.Value}");
            Logger.LogInfo($"Hotkeys: {(RequireAltModifier.Value ? "Alt+" : "")}{FogKey.Value}=toggle fog, {(RequireAltModifier.Value ? "Alt+" : "")}{ResourceKey.Value}=+{ResourcePerPress.Value} faction resources");
            Logger.LogInfo("Single-player only.");
        }

        internal static bool ShouldApplyFog(BattleSlotId battleSlotId)
        {
            if (!Enabled.Value || !TrainerState.FogRevealed || !TrainerState.HasEffectiveSlot)
            {
                return false;
            }

            return battleSlotId == TrainerState.EffectiveLocalSlot;
        }
    }
}
