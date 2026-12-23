# Playtesting No Swimming Here locally

This guide assumes no RimWorld modding experience. Steps 1–3 happen only once. After that, each round of testing is just the "Iterating" loop at the end.

Paths assume the default Steam install: `C:\Program Files (x86)\Steam\steamapps\common\RimWorld`.

## 1. Build the mod

From the repository folder, in PowerShell:

```powershell
dotnet build Source\NoSwimmingHere -c Release
```

This compiles the C# code to `1.7\Assemblies\NoSwimmingHere.dll`. RimWorld loads every DLL in that folder. You need the .NET SDK 10 or newer.

**RimWorld must be closed when you build.** While RimWorld is running, it locks the DLL and the build fails with a "file is being used" error.

## 2. Link the mod into RimWorld's Mods folder (once)

RimWorld finds local mods in its `Mods` folder. Rather than copying files after every build, link them, so RimWorld always sees the latest files the next time it starts. Changes to C# code still need a build first. It doesn't need administrator rights. From the repository folder:

```powershell
powershell -ExecutionPolicy Bypass -File ./Tools/LinkMod.ps1
```

It makes `Publish\NoSwimmingHere` in the repository, a folder of links to only the files that get published (`About`, `1.7`, `Languages`, `Patches`, and `LICENSE`), and points `Mods\NoSwimmingHere` at it. RimWorld's Workshop uploader uploads everything in the mod's folder, so linking the whole repository would publish `.git`, the tests, and build files that hold your local file paths.

Run it again if you add a new top-level folder to the mod (and add the folder to the script's list). If RimWorld is installed elsewhere, pass `-RimWorldDir "D:\Games\RimWorld"`.

To remove it later, delete only the link. This leaves the repository alone:

```powershell
(Get-Item "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\NoSwimmingHere").Delete()
```

Don't use `Remove-Item` for this. `Mods\NoSwimmingHere` is a junction, and Windows PowerShell 5.1 can follow it and delete the files it points to. If a prompt says the item "has children", answer **No**.

## 3. Turn on Development mode and the mod (once)

1. Start RimWorld.
2. **Options → General → Development mode**: tick it. It adds a debug toolbar at the top of the screen and opens the log window automatically whenever an error happens.
3. **Mods** on the main menu: find **No Swimming Here** in the inactive list (its icon is a swimming duck) and activate it. It must load **after Odyssey**. Click **Auto-sort** if the list complains.
4. Close the Mods window. RimWorld restarts to load the mod.

The mod writes nothing to the log when all is well. A yellow `[No Swimming Here]` warning means another mod has replaced the swimming recreation.

## 4. Set up a test map

1. Start a **new colony** on a warm tile with water, or load a save of one. It must be at least 10 °C outside, or nobody swims.
2. To make water where you need it, open **Debug actions**, search for "terrain", choose **Set terrain (rect)**, pick a terrain, and drag. Useful ones: `WaterShallow` (a lake), `Marsh`, `WaterMovingShallow` (a river), `WaterOceanShallow`, and `HotSpring`. Make each at least 6×6: a swim doesn't fit in a lone puddle.
3. To send a colonist swimming right away: open **Debug actions**, search for **Swim now** (under "No Swimming Here"), and click the colonist. Repeat it a few times, because the spot is random.
   - It runs the same search the colonist would, so it shows where they'd choose to swim, and never picks marked water. First it fills their food and rest and sets their recreation low. It undrafts them, and ignores their schedule.
   - If they can't swim, a message says why. It can't get around cold (below 10 °C outside), toxic fallout and the like, or having no allowed water nearby.
   - To keep the action handy, pin it: click the pin beside it in the debug actions list, then turn on the **dev palette** from the debug toolbar.
   - RimWorld's own **Try joy giver → GoSwimming** also works, but says only "Failed to give job" when the colonist is hungry or tired. The **Lost Tribe** scenario starts everyone starving, so there it fails for all of them until they've eaten.
   - Don't use RimWorld's **Swim at** debug action for this. It sends them exactly where you click, marked or not.
   - Check the ordinary way at least once too: in the **Schedule** tab, set a fed and rested colonist to **Recreation** all day and speed up time. Swimming is only one of the choices, so it's quickest with no other recreation around.
   - The colonist's info panel says "going swimming" while they do it.

## 5. What to check

Watch for red errors in the log while you go through these.

- [ ] **Marking:** click a lake, a river, and a marsh with the **No swimming** tool (**Architect → Orders**). Each turns red, and turns back when you click it again.
- [ ] **Shift:** where a marsh touches a lake, Shift-clicking the marsh changes only the marsh.
- [ ] **Ctrl:** Ctrl-clicking a lake turns all other water on the map red. Ctrl-clicking it again clears all the red.
- [ ] **Colors:** all discovered water, deep water included, is either blue (swimming allowed) or red (disallowed). Both are easy to see and to tell apart.
- [ ] **Colonists obey:** with the closest water marked, **Swim now** sends them to other water. With all water marked, it says there's none.
- [ ] **Guests (with Hospitality):** with the closest water marked, **Swim now** sends a guest to other water, and marking the water they're swimming in makes them stop.
- [ ] **Already swimming:** marking the water a colonist is swimming in makes them stop.
- [ ] **Only swimming changes:** colonists still fish in marked water and walk through it.
- [ ] **Saving:** save and load. The same water is still marked.

## Iterating

1. Close RimWorld. Code and XML are only read at startup.
2. Rebuild: `dotnet build Source\NoSwimmingHere -c Release`. Without this, changes to text and XML show up in the game, but changes to C# code don't.
3. Start RimWorld again. The links mean it picks up the new build automatically.

Tip: make a save beside the water and name it `autostart`. With Development mode on, RimWorld loads it straight away at launch.

## Reporting problems

The most useful things to send back:
- what you did and what happened
- the full log. Copy it from the in-game log window, or use this file, which is rewritten every launch: `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log`
