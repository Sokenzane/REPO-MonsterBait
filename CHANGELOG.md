# Changelog

All notable changes to this mod are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the mod uses [Semantic Versioning](https://semver.org/).

## [1.0.7] - 2026-12-25

### Changed
- With [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0, the test commands are lines of its **F9** menu. Without it, the mod's own test menu works as before.

## [1.0.6] - 2026-12-25

### Changed
- New first line and introduction on the mod page. The mod itself is the same as 1.0.5.

## [1.0.5] - 2026-12-23

### Changed
- Shorter page: the full guide, settings and test menu open with a click.

No gameplay change.

## [1.0.4] - 2026-12-22

### Fixed
- Test menu: when you are dead, the nearest bait and monster are measured from your ghost or camera instead of your body.

## [1.0.3] - 2026-12-22

### Fixed
- No more "Failed to fix AudioMixerGroup" warnings from REPOLib at startup.

## [1.0.2] - 2026-12-22

### Added
- The test menu lists the last commands used, across all the Sokenzane test menus.

### Changed
- The test menu has the same look as the other Sokenzane mods: same place, same layout, only the accent colour changes. Values and ON / OFF states line up on the right, and the panel scales with the screen height.

### Fixed
- The bait no longer logs "Only custom filters can be played" warnings when it appears.

## [1.0.1] - 2026-12-22

### Fixed
- The bait no longer fills the game log with `StunExplosion` errors while it is in the level.

## [1.0.0] - 2026-12-21

### Added
- French translation. New `Language` setting (Auto, English, French) in "1. General": Auto follows the game's language. Local to each player and applied right away. The item's shop name follows it.
- In French, the option names in REPOConfig and the option descriptions in the config file are translated too.
- The bait robot, sold in the shop ($3K, up to 2 per visit, 4 owned at most).
- Four shows picked at random: Cymbals, Disco, Fanfare, Breakdance.
- Monsters within 30 m walk to it; the nearest one comes if none is in range. Monsters at the robot don't see players.
- 25-second show that can be paused by picking it up; in the shop a 6-second demo that never breaks.
- Public `MonsterBaitApi` for other mods (Taxman Contracts 1.6.0 uses it for the Bait & Kill contract).
- Host test menu (End) and an entry in the Sokenzane Dev Hub (F9).
