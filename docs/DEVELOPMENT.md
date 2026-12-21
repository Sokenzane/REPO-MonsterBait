# Monster Bait — development notes

## Build
- `scripts\build.ps1` builds against the game's DLLs (`REPOManagedDir`), the Taxman Dev profile's BepInEx core and
  its REPOLib (`REPOLibDir`), then installs `BepInEx\plugins\Sokenzane-MonsterBait\` in that profile and keeps
  `mods.yml` in sync (backup `mods.yml.bak-bait`). `scripts\package.ps1` writes `dist\MonsterBait-<version>.zip`.
- In a Linux container: `dotnet build -c Release -p:REPOManagedDir=<dir> -p:BepInExCoreDir=<dir> -p:REPOLibDir=<dir>`.

## Files
- `Plugin.cs` config (sections 1–5). `BaitPrefab.cs` builds the item in a postfix of `StatsManager.LoadItemsFromFolder` (from the game's item list) and registers it with REPOLib.
  `BaitItem.cs` the item's rules on the host (states Idle / Winding / Show / Done, RPC `MonsterBaitStateRPC`).
  `BaitView.cs` the four shows, lights, confetti/sparks and music on every client. `BaitModel.cs` loads
  `assets\bait_mesh.bin.gz` + `bait_atlas.bin.gz` (BMV1/BMA1, embedded) or builds a stand-in.
  `Lure.cs` host luring, distraction, lured-kill count (Harmony prefix on `EnemyHealth.Death`).
  `Sfx.cs` synthesized sounds. `MonsterBaitApi.cs` public API. `DevMenu.cs` + `DevHubEntry.cs`.

## How the item is made (no asset bundle)
1. Take the game's item list (`StatsManager.itemDictionary`, filled by `LoadItemsFromFolder`), pick "Item Grenade Stun" (fallbacks: other grenades), load its prefab through its `PrefabRef`.
2. Instantiate it under an inactive DontDestroyOnLoad holder (so no Awake runs), rename "Item Monster Bait".
3. Destroy `ItemGrenade*`, `ParticleScriptExplosion`, `HurtCollider`; disable every renderer, light and particle system.
4. Replace the solid colliders with one `BoxCollider` (0.19 x 0.30 x 0.15, + `PhysGrabObjectCollider`).
5. Add "BaitVisual" (model, feet at y = -0.15) and `BaitItem`.
6. Copy the grenade's `Item`, rename, clear `itemNameLocalized`, new `Value` (PriceK * 1000 / 4: the shop multiplies by 4),
   then `REPOLib.Modules.Items.RegisterItem(itemAttributes)`.
The full hierarchy of the copied grenade is written to the BepInEx log at startup.

## Game hooks used
- Lure: `Enemy.StateInvestigate.Set(pos, false)` every 1.5 s for monsters in `Radius` not chasing (`Enemy.CheckChase()`).
- Distraction: `Enemy.Vision.DisableVision(t)` + `Enemy.DisableChaseTimer` every 0.25 s within `DistractRadius`.
- End of show in a level: `StatsManager.ItemRemove(instanceName)` then `PhysGrabObjectImpactDetector.DestroyObject`
  (same as a grenade). In the shop it resets instead.

## Model conventions (see MODEL.md from Astra)
Unity metres from the floor between the feet, front +Z. Nodes Body, Head, Eyes, ArmL, ArmR, CymbalL, CymbalR,
Trumpet, Key; pivots in `BaitModel.cs`. Arms hang down at rest; poses in `BaitView.Arm()`
(Euler(-forward, sign * inward, -sign * side), sign +1 for the left arm).
