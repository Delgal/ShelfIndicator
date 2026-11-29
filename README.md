# Shelf Indicator

A [MelonLoader](https://github.com/LavaGang/MelonLoader) mod for **Schedule I** that shows how full your storage is, right above it.

Stop opening every shelf to check what's left: walk into your storage room and see colored percent labels above every shelf. Look at a shelf to see everything inside it.

> **Beta** — this mod is in active development. Feedback and ideas are welcome!

## Features

- Colored percent label above every shelf and container (full / half / low / empty)
- Look at a shelf to see its full contents
- Labels fade out after a few seconds so they don't clutter your view
- Works with your own product names
- Client-side: install it just for yourself, the host doesn't need it

## Customization

All settings can be changed in-game with [Mod Manager - Phone App](https://www.nexusmods.com/schedule1), or in `UserData/MelonPreferences.cfg`.

| Setting | What it does | Default |
| --- | --- | --- |
| Enabled | Turn labels on or off | On |
| Full mode | Show full contents when looking at a shelf | On |
| Color preset | Classic, Colorblind, Soft, Neon, Monochrome or Custom | Classic |
| Text size | Size of the label text | 1.5 |
| Label height | Height of the label above the shelf (m) | 0.15 |
| Label distance | How far percent labels are visible (m) | 8 |
| Aim distance | How far you can look at a shelf to see details (m) | 4 |
| Hide after (sec) | Labels fade out after this time (0 = never) | 5 |
| Show background | Dark background behind the text | On |
| Background opacity % | 0 = transparent, 100 = fully black | 80 |
| Text opacity % | 0 = invisible, 100 = fully visible | 100 |
| Sort order | Most first, least first or alphabetical | Most first |
| Max items | How many items to list (0 = all) | 10 |
| Full from % / Half from % | Color thresholds | 66 / 33 |
| Custom colors | HEX colors for the Custom preset | — |

**Colorblind preset** uses blue / white / orange instead of green / yellow / red.

## Requirements

- Schedule I on the **alternate** (Mono) branch: Steam → Schedule I → Properties → Betas → `alternate`
- MelonLoader 0.7.x
- Optional: Mod Manager - Phone App for in-game settings

## Installation

1. Install MelonLoader and run the game once.
2. Download the latest release.
3. Put `ShelfIndicator.dll` into the `Mods` folder in your Schedule I directory.

## Roadmap

- [ ] Show money amount in cash briefcases
- [ ] Version for the default (IL2CPP) branch
- [ ] Notification when a shelf is running low
- [ ] "Low stock only" mode

## Building from source

1. Clone the repository and open `ShelfIndicator.sln` in Visual Studio (.NET Framework 4.7.2).
2. Update the references to point to your game folder: `Schedule I_Data/Managed` and `MelonLoader/net35`.
3. Build in Release and copy `bin/Release/ShelfIndicator.dll` to the game's `Mods` folder.

## Feedback

Found a bug or have an idea? Open an issue here or leave a comment on Nexus.

## License

MIT
