<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-MonsterBait/main/icon.png" alt="" width="160">
</p>

# Monster Bait

**Adds a wind-up robot that puts on a show. Monsters come to watch while you walk out with the loot.**

The robot is the size of a plush toy and you buy it in the shop. Switch it on and throw it. Every monster within 30 m walks over to watch, and while they stand next to it they don't notice you.

Every player needs the mod. The host's settings are used.

## How to use it

1. Buy it in the shop ($3K, up to 2 per visit). It goes in your inventory like a grenade.
2. Hold it and press **E**. The robot winds itself up for a second and a half.
3. Throw it where you want the monsters to go. It stands up and starts its show.
4. The show lasts 25 seconds. Grab it and press **E** again, or put it back in your inventory, to pause it: the time left is kept. When the time runs out it slows down, falls over and breaks.

In the shop you can try it: it plays a 6-second demo and never breaks.

## The shows and the monsters

Each bait picks one of four shows at random: cymbals, disco, fanfare or breakdance. A monster that is already chasing someone ignores it.

<details>
<summary>The four shows</summary>

Each bait picks one at random. They all lure monsters the same way; only the look and the sound change.

- **Cymbals**: it claps two cymbals, like the old monkey toy.
- **Disco**: a disco beat, and its eyes throw coloured mirror-ball spots on the walls.
- **Fanfare**: it plays a little tune on a toy trumpet, with confetti.
- **Breakdance**: it flips onto its head and spins to a breakbeat, with sparks and siren lights.

</details>

<details>
<summary>What the monsters do</summary>

- When the show starts, every monster within 30 m heads for the robot. They are sent again every 1.5 seconds, so they stay as long as it plays.
- If no monster is in range, the nearest one in the level comes instead.
- A monster standing within 5 m of the robot is distracted: it doesn't see players. Hurting it still makes it fight back.
- A monster that is already chasing someone is left alone.

</details>

## With Taxman Contracts

[Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/) 1.6.0 adds a **Bait & Kill** contract ($5K): kill a monster while it is lured by a bait, or in the 6 seconds after. It is only offered when the team owns a bait.

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx and REPOLib. By hand, copy `MonsterBait.dll` into `BepInEx/plugins/`.

## Configuration

All settings are in the BepInEx config (REPOConfig shows them in game).

<details>
<summary>All settings</summary>

| Section | Settings |
|---|---|
| General | Enabled, Volume |
| Shop | PriceK (3), MaxInShop (2), MaxOwned (4) |
| Bait | FuseSeconds (1.5), ShowSeconds (25), Cymbals, Disco, Fanfare, Breakdance |
| Lure | Radius (30), CallNearest, Distract, DistractRadius (5), DistractedGrace (6) |
| Dev | DevMenuEnabled, DevMenuKey (End) |

Enabled and the Shop settings take effect after a game restart.

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over. The item's name in the shop follows the setting too.

</details>

<details>
<summary>Host test menu (off by default)</summary>

The host test menu (End, or through the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**)) can spawn a bait in front of you, start a chosen show on the nearest bait, count a lured kill to test the contract, move the nearest monster 20 m away, and show what is lured.

</details>

## For modders

<details>
<summary>API for other mods</summary>

`MonsterBait.MonsterBaitApi` has `IsEnabled()`, `LuredKills()`, `ActiveBaits()`, `OwnedBaits()` and `IsLured(GameObject)` (host side).

</details>

<details>
<summary>How it is built</summary>

The mod ships no Unity asset bundle. At startup it copies one of the game's grenades (for its physics, inventory slot, on/off switch and networking), removes the grenade's behaviour and looks, puts the robot in, and registers the copy as a new item through REPOLib. The music and sounds are synthesized in code.

</details>

## AI disclosure

This mod was made with generative AI. The code and texts were written by Anthropic's Claude. The 3D model of the robot was made by OpenAI GPT-6.3 Astra. Sokenzane designed, directed and tested it.

## Source and license

Source code: [github.com/Sokenzane/REPO-MonsterBait](https://github.com/Sokenzane/REPO-MonsterBait). MIT license. Made by Sokenzane.
