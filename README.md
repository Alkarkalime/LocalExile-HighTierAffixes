# High Tier Affixes (LocalExile Mod)

A standalone **LocalExile** mod that restricts explicit affixes on high item level gear to top tiers (default: `T1–T3` on `ilvl 80+`). Requires no core patches.

## Features
- **Configurable Tier Window:** Set any allowed tier range (e.g., `T1` only, `T1–T3`, `T2–T4`) and item level threshold.
- **Full Coverage:** **ground drops & quest rewards**, **currency & bench crafting**, and **gambling** (each toggleable separately) (each toggleable separately).
- **Live Sync:** Configure via **Waypoint** mod settings or in-game chat commands.

## Installation
1. Place `mod.json`, `settings.json`, and `HighTierAffixesMod.cs` into:
   ```
   <LocalExile>\Mods\Binaries\hightieraffixes\
   ```
2. Enable **High Tier Affixes** in **Waypoint** and launch the game.

## Chat Commands

| Command | Action |
| :--- | :--- |
| `/hta` | Show current settings |
| `/hta_toggle` | Toggle mod ON/OFF |
| `/hta_reset` | Reset all settings to defaults |
| `/hta_ilvl 80` | Set minimum item level (`1–100`) |
| `/hta_tiers 1 3`  | Set allowed tier range (`1–15`, e.g. `/hta_tiers 1` for T1 only, `/hta_tiers 1 3` for T1-T3 or `/hta_tiers 2 4` for T2 T3 and T4) |
| `/hta_drops` | Toggle drops & league mechanics |
| `/hta_craft` | Toggle currency & bench crafting |
| `/hta_gamble` | Toggle Faustus gambling |

