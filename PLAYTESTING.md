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

RimWorld finds local mods in its `Mods` folder. Rather than copying files after every build, link them, so builds and edits show up in RimWorld straight away. It doesn't need administrator rights. From the repository folder:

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

Note anything that feels off, plus any red errors in the log.

**The tool**
- [ ] **Architect → Orders** has a **No swimming** tool at the end: a duck with a red cross. Its tooltip makes sense.
- [ ] With the tool in hand, the duck and cross follow the cursor. Over water, the text beside it says "Disallow swimming" or "Allow swimming". Over land, there's no text.
- [ ] Clicking land says "Must click on water." and changes nothing. So does clicking undiscovered (black) map.
- [ ] Clicking a big ocean or lake doesn't freeze the game noticeably.

**Each kind of water.** For each, click once: the whole body turns red. Click again: the red goes, and the parts colonists can swim in turn yellow.
- [ ] Lake
- [ ] River
- [ ] Ocean
- [ ] Marsh
- [ ] Hot spring
- [ ] Where a river meets the ocean, only the one you click changes.
- [ ] Where a lake touches a marsh, both change together. With **Shift** held, the text names the terrain ("Disallow swimming (marsh only)") and only the marsh changes.
- [ ] After marking a lake and marsh together, Shift-clicking the marsh allows swimming in just the marsh.
- [ ] A river with a bridge over it is marked on both sides of the bridge.

**The highlight**
- [ ] On a marshy map, mark every pool the tool shows in yellow near a colonist. **Swim now** then never sends them to a small pool you missed.
- [ ] The red is easy to see on every kind of water, and you can still see the water through it.
- [ ] With nothing marked, picking up the tool turns every pool colonists can swim in yellow, including the small ones on a marshy map. Deep water has no tint.
- [ ] Red and yellow are easy to tell apart, and yellow is easy to see on marsh.
- [ ] It shows only while the tool is in use, and goes away when you right-click or press Esc.

**Where colonists swim**
- [ ] With nothing marked, colonists swim as usual.
- [ ] **A marked lake closest, an unmarked one further away:** colonists walk past the marked lake and swim in the other one. This is the most important check.
- [ ] Two bodies of different kinds side by side (lake and ocean, or a Shift-marked marsh beside a lake), one marked: colonists swim only in the unmarked one, and don't stray over the edge.
- [ ] All water marked: **Swim now** says there's no allowed water, and over a day or two colonists choose other recreation without standing around or logging errors.
- [ ] Allow swimming again: colonists swim there again.
- [ ] An allowed area (Schedule tab) that leaves out the only unmarked water: colonists with that area don't swim.

**Already swimming**
- [ ] Mark the water while a colonist is swimming in it: they stop straight away and do something else. Try it paused too.
- [ ] Mark water while a colonist is still walking to it for a swim: they turn to something else.
- [ ] Mark one lake while a colonist swims in another: they carry on.

**Everything else in marked water**
- [ ] A fishing zone in marked water still works, and you can still make a new one there.
- [ ] Colonists still walk through marked water when it's on their way, haul things out of it, and build bridges over it.
- [ ] A drafted colonist can be sent into marked water.

**Save and load**
- [ ] Mark some water, save, and load: the same water is red when you pick up the tool, and colonists still avoid it.
- [ ] Restart RimWorld and load: the same.
- [ ] Two maps (a second colony or a caravan camp): marking water on one doesn't change the other.
- [ ] Adding the mod to an existing save works, with no errors.

**Changing water**
- [ ] Mark a lake, then use **Set terrain (rect)** to turn part of it into soil and then back into `WaterShallow`: that part is still marked.
- [ ] Add new water beside a marked lake: it isn't red. Clicking the new water marks it along with the lake.
- [ ] Mark a lake, then cool the map below freezing until it ices over, and thaw it: it's still marked.

**Only if you use them**
- [ ] Don't Swim in Marsh: both mods load without errors, and colonists avoid both the marsh and your marked water.
- [ ] A mod that adds new water terrain: its water can be marked too.

## Iterating

1. Close RimWorld. Code and XML are only read at startup.
2. Rebuild: `dotnet build Source\NoSwimmingHere -c Release`.
3. Start RimWorld again. The links mean it picks up the new build automatically.

Tip: make a save beside the water and name it `autostart`. With Development mode on, RimWorld loads it straight away at launch.

## Reporting problems

The most useful things to send back:
- what you did and what happened
- the full log. Copy it from the in-game log window, or use this file, which is rewritten every launch: `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log`
