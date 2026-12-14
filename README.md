# High Tier Affixes (LocalExile Mod)

A standalone **LocalExile** mod that restricts explicit affixes on high item level gear to top tiers (default: `T1–T3` on `ilvl 80+`). Requires no core patches.

## Features
- **Configurable Tier Window:** Set any allowed tier range (e.g., `T1` only, `T1–T3`, `T2–T4`) and item level threshold.
- **Full Coverage:** Applies to ground drops, chests, league mechanics (**Genesis Tree**), quest rewards, currency/bench crafting, and **Faustus Gambling** (each toggleable separately).
- **Live Sync:** Configure via **Waypoint** mod settings or in-game chat commands.

## Installation
1. Place `mod.json`, `settings.json`, and `HighTierAffixesMod.cs` into:
   ```text
   <LocalExile>\Mods\Binaries\hightieraffixes\
   ```
2. Enable **High Tier Affixes** in **Waypoint** and launch the game.

## Chat Commands

| Command | Action | Example |
| :--- | :--- | :--- |
| `/hta` | Show current settings | `/hta` |
| `/hta_toggle` | Toggle mod ON/OFF | `/hta_toggle` |
| `/hta_ilvl <1-100>` | Set minimum item level | `/hta_ilvl 80` |
| `/hta_tiers <min> [max]` | Set allowed tier range (`1–15`) | `/hta_tiers 1 3` |
| `/hta_drops` | Toggle drops & league mechanics | `/hta_drops` |
| `/hta_craft` | Toggle currency & bench crafting | `/hta_craft` |
| `/hta_gamble` | Toggle Faustus gambling | `/hta_gamble` |
