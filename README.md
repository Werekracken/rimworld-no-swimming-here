# No Swimming Here

A RimWorld 1.7 mod that lets you choose where pawns swim for recreation. Pick the **No swimming** tool in the Orders menu and click any body of water: the whole lake, river, ocean, marsh, or hot spring is off limits for swimming. Click it again to allow it.

**[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861759438)**

## Requirements

- RimWorld 1.7
- Odyssey DLC (it provides swimming)

## How it works

- **One click, the whole body.** The tool covers all connected water of the same kind, however big. The text beside the cursor says what a click would do: **Disallow swimming** or **Allow swimming**.
- **Hold Shift for just one kind of terrain.** Shift-clicking a marsh beside a lake covers the marsh and leaves the lake alone.
- **Hold Ctrl to swim only here.** Ctrl-clicking allows swimming in that body and disallows it in all other water on the map, including water you haven't discovered yet. That's quicker than clicking lots of tiny pools. To allow more places, click them as usual. Ctrl-click the only allowed body to allow swimming everywhere again.
- **See it while you use it.** While the tool is in use, water where swimming is disallowed is tinted red, and all other water is tinted blue. Even a one-cell pool can be part of a swim if there's more water within about 3 cells, because pawns hop between pools.
- **Pawns go elsewhere.** A pawn who wants a swim goes to the closest water where it's allowed. If there isn't any, they pick other recreation.
- **Deep water is still too deep.** RimWorld doesn't normally let pawns swim in deep water, and this mod doesn't change that, even where deep water is marked as allowed (blue). Allowing or disallowing it only matters if another mod makes deep water passable.
- **Only swimming for recreation changes.** Fishing, hauling, building, and walking through the water work as normal, and so do animals. A pawn on the way to a swim may wade through disallowed water, and RimWorld shows them swimming while they do.
- **Anyone already swimming in an area you disallow gets out.** When you disallow swimming, pawns who are swimming in that water, or are on their way there, stop and find something else to do. They keep the recreation they've gained.
- **It applies to everyone on the map** who swims for recreation: colonists, slaves, and guests from the Hospitality mod. RimWorld's own visitors don't swim for recreation.
- **It's saved with each map.**

### What counts as one body of water

From here on, "marked" water is water where swimming is disallowed.

The tool groups water the way Odyssey does:

| Kind | Terrain | Notes |
|---|---|---|
| Fresh | Lakes, rivers, and marsh | If they touch, they're one body. Use Shift to tell them apart. |
| Salt | Ocean | Separate from a river that runs into it. |
| Other | Hot springs, toxic water | |
| No kind | Floodwater, and water from some mods | Connected water without a kind forms its own body. |

Cells that only touch at a corner aren't connected.

Bridged and frozen water still belongs to its body. A marked cell stays marked if it dries up, so the setting is still there if the water comes back. Water that appears later isn't marked: click it to add it. Because it isn't marked, that click disallows swimming in the whole body again, and doesn't undo anything.

## Compatibility

- **No Harmony needed.** The mod swaps Odyssey's swimming recreation for its own version. On a map where nothing is marked, Odyssey's own code runs unchanged.
- **Hospitality:** its guests choose recreation the same way colonists do, so they stay out of disallowed water too.
- **Mods that change where pawns swim**, such as Don't Swim in Marsh: designed to work together, because Odyssey's own route planner still runs first and their changes to it count. This hasn't been tested in-game.
- **Mods that replace the swimming recreation itself:** only the last one loaded takes effect. If that isn't this mod, it logs a warning. Load No Swimming Here after the other mod.
- **Water from other mods:** works for any terrain RimWorld treats as water.
- **Existing saves:** safe to add. If you remove it, RimWorld logs errors for each map the first time you load the save, then carries on without it.

## Translations

All player-facing text can be translated, and translations are welcome. The [TRANSLATING.md](TRANSLATING.md) guide explains how.

## AI disclosure

Sometimes AI assistance is used for code and documentation, but not for art or audio.

## Layout

```
About/About.xml                  Mod metadata
About/Preview.png                The Workshop preview: an animated GIF under the name RimWorld uploads
CHANGELOG.md                     What changed in each release
PLAYTESTING.md                   How to build the mod and test it in RimWorld
TRANSLATING.md                   How to translate the mod
Workshop/Description.bbcode      The Steam Workshop page text (Steam's BBCode)
LICENSE                          MIT
1.7/Assemblies/                  Build output (not committed)
Patches/                         Adds the tool to the Orders menu, and swaps in the swimming recreation
Languages/English/Keyed/         All player-facing text
Source/NoSwimmingHere/           C# project
  Designator_NoSwimming.cs       The tool: clicking, cursor text, icon
  WaterFinder.cs                 Finds the whole body of water at a cell
  NoSwimMap.cs                   Remembers the marked cells of a map, and saves them
  NoSwimHighlight.cs             The red and blue tint
  JoyGiver_GoSwimmingWhereAllowed.cs  Odyssey's swimming recreation, minus marked water
  SwimRoutePlanner.cs            Plans a swim around marked water (no RimWorld code)
  Swimmers.cs                    Stops pawns who are already swimming
  DebugActions_Swimming.cs       The "Swim now" action in development mode
  Startup.cs                     Pictures, and a warning if another mod takes over swimming
Tests/NoSwimmingHere.Tests/      Unit and integration tests (not part of the mod)
Tools/LinkMod.ps1                Links the mod into RimWorld's Mods folder, publishable files only
Tools/Check.ps1                  Runs every check: formatting, analyzers, build, tests
.github/workflows/ci.yml         The same checks on pull requests, minus the mod build
.github/workflows/actions.lock   Pins each GitHub Action to a commit (update with gh actions-lock)
.github/workflows/actions-lock.yml  Checks that actions.lock is up to date
```

## How pawns are kept out

Odyssey picks a swim in three steps: find the closest region (a chunk of the map) with water, pick a random cell there, then plan 12 more stops nearby. Rejecting a finished swim that strays into marked water would be simpler, but then pawns would stop swimming altogether whenever the closest water is marked. So `JoyGiver_GoSwimmingWhereAllowed` leaves marked water out of each step:

1. Regions are searched from the closest outwards, and one counts only if a whole swim fits in its allowed water.
2. The swim starts at a random allowed cell.
3. Odyssey's own planner runs first. If its swim strays into marked water, such as at a river mouth, `SwimRoutePlanner` plans one that doesn't.

## Building and testing

See [PLAYTESTING.md](PLAYTESTING.md) for building the mod and testing it in RimWorld.

Before committing, run every check from the repo folder:

```powershell
powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1
```

It checks formatting and code style (`.editorconfig`), runs .NET's analyzers with warnings treated as errors, builds the mod, and runs the tests. `powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1 -Fix` applies formatting fixes. The tests cover:

- **The route planner:** swims never enter marked water, get out of dead ends, and give up in water that's too small.
- **The mod's XML and text:** every file is valid, every text key the code uses exists in English, translations use only keys and arguments that English has, the mod list and the Workshop page open with the same words, and the preview is a GIF that Steam accepts.
- **RimWorld itself** (integration tests): what the mod relies on that the compiler can't check, such as the rules of Odyssey's own swimming search, the XML the mod patches, how water is grouped, that only deep water is impassable, and the pictures it borrows. Run the checks after every RimWorld update. These read the installed RimWorld, so they're skipped where RimWorld isn't installed. Set `RIMWORLD_DIR` if it isn't in the default Steam folder.

Everything except the integration tests needs only the .NET SDK: those are the unit tests. The tool, the highlight, saving, and what pawns really do can only be checked in-game, with the checklist in [PLAYTESTING.md](PLAYTESTING.md).

GitHub CI runs the same checks on every pull request, except building the mod itself and the integration tests, which need RimWorld installed. Run the script before each release to cover those.

## Publishing

The published mod is `About/`, `1.7/`, `Languages/`, `Patches/`, and `LICENSE`. RimWorld's Workshop uploader uploads everything in the mod's folder, so upload from the folder that `Tools/LinkMod.ps1` sets up (see [PLAYTESTING.md](PLAYTESTING.md)), which holds only those. Never upload the whole repository: when you build, `Source/NoSwimmingHere/obj/` holds build metadata with local file paths.

The first upload writes `About/PublishedFileId.txt`. Commit it: it ties future uploads to the same Workshop page.

RimWorld uploads `About/Preview.png` as the Workshop preview, but not the page text. The preview is really a GIF: Steam keeps GIFs animated but shows PNGs as still JPEGs. RimWorld 1.7 can't read GIFs, so its own mod list can't show the preview, the same trade-off other mods with animated covers make. On the Workshop page, paste `Workshop/Description.bbcode` into the description. Update it whenever the README changes, so they stay in step.

For each release, bump `<modVersion>` in `About/About.xml` and add the release's notes to [CHANGELOG.md](CHANGELOG.md). RimWorld's uploader only sends an automatic change note, so after uploading, replace it with the release's notes on the Workshop page's **Change Notes** tab.

## License

[MIT](LICENSE).

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
