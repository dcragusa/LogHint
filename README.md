# LogHint

A mod for *Hardspace: Shipbreaker* (needs BepInEx 5) that adds a Data Drive icon to the top-right corner of Job Board ship cards when uncollected data logs can spawn on them.

## What it does

- **Available Ships**: Shows a Data Drive icon on any ship card where at least one uncollected one-time data log is eligible to spawn for that ship's type, theme, company, and affixes (such as Ghost Ships).
- **Current Ship in Progress**: Checks the active spawned ship in the bay for remaining uncollected log pickups (Data Drives, Tablets, or Ghost Ship helmets) and displays the icon on the Current Ship card if one is still there.
- **Hover Tooltip**: Hovering over the icon shows how many logs can spawn on that ship (or how many uncollected logs remain on the current ship).
- **Compatible with Shipbreaker Log Fix**: If *Shipbreaker Log Fix* is installed, its fixes for `Narrative_Entry_40` and `Narrative_Entry_77` (SCOG ships once Ghost Ships are unlocked) are automatically reflected on the Job Board.

## Installation

- Install BepInEx for Hardspace: Shipbreaker if you haven't already.
- Get LogHint from [Nexus Mods](https://www.nexusmods.com/games/hardspaceshipbreaker/mods/52) or the [Releases](https://github.com/dcragusa/LogHint/releases) page.
- Drop `LogHint.dll` into `BepInEx/plugins/` in your game directory.
- Launch the game.
