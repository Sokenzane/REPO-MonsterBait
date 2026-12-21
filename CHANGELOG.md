# Changelog

All notable changes to this mod are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the mod uses [Semantic Versioning](https://semver.org/).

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
