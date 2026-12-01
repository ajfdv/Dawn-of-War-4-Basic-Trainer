# BasicTrainer

Single-player trainer for Dawn of War IV, built as a BepInEx 6 IL2CPP plugin.

## Requirements

- Dawn of War IV.
- BepInEx 6 IL2CPP pack from Nexus Mods:
  <https://www.nexusmods.com/warhammer40000dawnofwariv/mods/2>

This project does not redistribute BepInEx.

## Download and install

1. Install the BepInEx 6 IL2CPP pack from the Nexus link above.
2. Extract it into the game folder that contains `DawnOfWar4.exe`.

   On a typical Steam install this is the inner folder:

   ```text
   <Steam library>\steamapps\common\DawnOfWar4\DawnOfWar4\
   ```

   After extraction, `BepInEx\` and `DawnOfWar4.exe` should be side by side.

3. Download `BasicTrainer.zip` from the latest release:
   <https://github.com/ajfdv/Dawn-of-War-4-Basic-Trainer/releases/latest>
4. Extract the `BasicTrainer` folder from the zip into:

   ```text
   <Dawn of War IV game folder>\BepInEx\plugins\
   ```

   The final path should be:

   ```text
   <Dawn of War IV game folder>\BepInEx\plugins\BasicTrainer\BasicTrainer.dll
   ```

5. Start the game. The trainer writes its config to:

   ```text
   <Dawn of War IV game folder>\BepInEx\config\com.ajfdv.dow4.basictrainer.cfg
   ```

## Hotkeys

- `Alt + Numpad 0` - toggle fog of war.
- `Alt + Numpad 1` - add 1000 to the local player's faction resources.
- Fog starts in its normal enabled state; the trainer does not reveal it by default.

Faction resource sets:

- Space Marines: Requisition, Power, Command Points
- Orks: Requisition, Power, Waaagh, Command Points
- Necrons: Requisition, Power, Dominion, Command Points
- Adeptus Mechanicus: Requisition, Power, Research Points, Command Points
- Other/unknown: Requisition, Power

## How it works

- Resources use the real `ResourceSystem.SetResource` path, not a display-only override.
- Fog uses `VisionService.SetupClient` and `VisionService.ToggleFogOfWar(bool)`.
- The local player slot is pinned to `1` by default.
- Hotkeys are read through `UnityEngine.InputSystem`.
- Fog toggles are deferred safely until the game configuration is ready.

## Build from source

Set `DOW4_GAME_DIR` to the folder containing `DawnOfWar4.exe`, then run:

```powershell
$env:DOW4_GAME_DIR = '<Dawn of War IV game folder>'
.\deploy.ps1
```

Or pass the path directly:

```powershell
.\deploy.ps1 -GameDir '<Dawn of War IV game folder>'
```

The project file also accepts the MSBuild property:

```powershell
dotnet build .\BasicTrainer.csproj -c Release -p:GameDir='<Dawn of War IV game folder>'
```

`deploy.ps1` builds and copies the DLL to:

```text
BepInEx\plugins\BasicTrainer\BasicTrainer.dll
```

Close Dawn of War IV before deploying; the DLL is locked while the game is running.

## Configuration

The config is generated at `BepInEx\config\com.ajfdv.dow4.basictrainer.cfg`.

```ini
[General]
Enabled = true
LocalBattleSlotId = 1
DebugLog = true

[FogOfWar]
StartRevealed = false

[Hotkeys]
ResourcePerPress = 1000
FogKey = Numpad0
ResourceKey = Numpad1
RequireAltModifier = true
```

## Notes

- Single-player only. Do not use in multiplayer.
- The debug shortcut list (`F1: Toggle FoW`, etc.) belongs to the missing `com.kingart.debugview` UI package and is inert in this install.
- The BepInEx console native audio-plugin `Accuracy`/`errtol` messages are unrelated to this plugin.
