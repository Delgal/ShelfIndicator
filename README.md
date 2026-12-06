# Shelf Indicator

A [MelonLoader](https://github.com/LavaGang/MelonLoader) mod for **Schedule I** that shows how full your storage is, right above it.

Stop opening every shelf to check what's left: walk into your storage room and see colored percent labels above every shelf. Look at a shelf to see everything inside it.

## Features

- Colored percent label above storage racks, tables, wall shelves, cabinets, safes, briefcases and dead drops
- Look at a storage to see its full contents
- Cash shown in dollars (e.g. `$3,000`) instead of a stack count
- Percent, fill bar or both
- Turn each storage group on or off: racks, cabinets & lockers, tables & wall shelves, employee beds, cash, other
- Labels fade out after a few seconds and show up again when you turn back to the storage (or stay on with Auto-hide off)
- The storage you look at is never hidden behind walls or ceilings
- Works with your own product names
- Works on **both** game branches: default (IL2CPP) and alternate (Mono)
- Client-side: install it just for yourself, the host doesn't need it

## Customization

All settings can be changed in-game with [Mod Manager - Phone App](https://www.nexusmods.com/schedule1), or in `UserData/MelonPreferences.cfg`.

| Setting | What it does | Default |
| --- | --- | --- |
| Enabled | Turn labels on or off | On |
| Full mode | Show full contents when looking at a storage | On |
| Storage racks | Small, medium and large storage racks | On |
| Cabinets & lockers | Closets, lockers, display cabinets, safes | On |
| Tables & wall shelves | Tables, plastic tables, wall-mounted shelves | On |
| Employee beds | Beds with your employees' pay | On |
| Cash storage | Briefcases and other storage holding only cash | On |
| Other storage | Dead drops and built-in storage | On |
| Color preset | Classic, Colorblind, Soft, Neon, Monochrome or Custom | Classic |
| Label style | Percent, fill bar or both | Percent |
| Text size | Size of the label text | 1.5 |
| Label height (cm) | Height of the label above the storage | 15 |
| Label distance | How far percent labels are visible (m) | 8 |
| Aim distance | How far you can look at a storage to see details (m) | 4 |
| Auto-hide | Labels fade out after a few seconds | On |
| Hide after (sec) | How long labels stay visible | 5 |
| Show background | Dark background behind the text | On |
| Background opacity % | 0 = transparent, 100 = fully black | 80 |
| Text opacity % | 0 = invisible, 100 = fully visible | 100 |
| Sort order | Most first, least first or alphabetical | Most first |
| Max items | How many items to list (0 = all) | 10 |
| Full from % / Half from % | Color thresholds | 66 / 33 |
| Custom colors | HEX colors for the Custom preset | — |

**Colorblind preset** uses blue / white / orange instead of green / yellow / red.

## Requirements

- Schedule I (default or alternate branch)
- MelonLoader 0.7.x
- Optional: Mod Manager - Phone App for in-game settings (use the file that matches your branch)

## Installation

1. Install MelonLoader and run the game once.
2. Download the file for your branch:
   - **Default branch** (most players): `ShelfIndicator.Il2Cpp.dll`
   - **Alternate branch** (Steam → Properties → Betas → `alternate`): `ShelfIndicator.dll`
3. Put the DLL into the `Mods` folder in your Schedule I directory. Use only one of them.

Not sure which branch you're on? Open `MelonLoader/Latest.log` and look for `Game Type: Il2cpp` (default) or `Game Type: Mono` (alternate).

## Roadmap

- [x] Show money amount in cash briefcases
- [x] Version for the default (IL2CPP) branch
- [x] Storage groups by type: racks, cabinets, tables, beds, dead drops
- [x] Label height in centimeters, "Auto-hide" toggle
- [x] Show labels again when storage comes into view
- [x] Optional fill bar
- [x] Labels for empty storage right after loading a save
- [ ] Notification when a shelf is running low
- [ ] Item icons

## Building from source

Both projects build the same `Class1.cs`. The IL2CPP project defines the `IL2CPP` symbol; code that differs between branches is wrapped in `#if IL2CPP`.

**Default branch (IL2CPP)** — `ShelfIndicator.Il2Cpp/`
1. Run the game once with MelonLoader on the default branch so it generates `MelonLoader/Il2CppAssemblies`.
2. Open the project in Visual Studio (.NET 6). If your game is not in `D:\steam\steamapps\common\Schedule I`, change `GameDir` in `ShelfIndicator.Il2Cpp.csproj`.
3. Build and copy `ShelfIndicator.Il2Cpp.dll` to the game's `Mods` folder.

**Alternate branch (Mono)** — `ShelfIndicator/`
1. Open `ShelfIndicator.sln` in Visual Studio (.NET Framework 4.7.2).
2. Update the references to point to your game folder: `Schedule I_Data/Managed` and `MelonLoader/net35`.
3. Build in Release and copy `ShelfIndicator.dll` to the game's `Mods` folder.

## Changelog

**1.0.0**
- Empty storage gets a label right after loading a save, and new storage gets one within a few seconds
- One shared source file for both branches (`#if IL2CPP`)

**0.10.0**
- New storage groups: racks, cabinets & lockers, tables & wall shelves, employee beds, cash, other
- Label style: percent, fill bar or both
- Auto-hide toggle, label height in centimeters
- Labels show up again when storage comes into view; storage off screen is skipped
- The label you look at is drawn on top of walls and ceilings
- More reliable aiming

**0.9.0**
- New: version for the default (IL2CPP) branch
- New: works with all storage types — tables, wall shelves, safes, dead drops, built-in storage
- New: cash shown in dollars
- New: separate toggles for storage groups
- Faster: storage is counted once per frame instead of on every slot change; far labels are checked less often

**0.7.0**
- First public beta (alternate branch only)

## Feedback

Found a bug or have an idea? Open an issue here or leave a comment on Nexus.

## License

MIT
