# Changelog

## 0.22.0

- **Send feedback:** a new button at the bottom of the F7 window (and the pause menu's Krool World UI window), next to Preview on HUD, opens the feedback page in your browser. Works with mouse, keyboard and controller (select it, press A). The mod sends nothing itself; it only opens the page, and the button is translated into every language the mod supports.

## 0.21.1

- **Stats window with SeneaL UI:** the window now takes clicks, scrolling and hovers. Before, with SeneaL UI installed it showed up but everything went through to SeneaL's inventory behind it, whose tooltips popped up instead.
- **Skill XP tiles:** the level number now sits on top of the right end of the XP bar, and the bar keeps its full width. Before, the bar was shortened to make room for the number beside it.

## 0.21.0

- **Compass wind (new, on by default):** a small faint arrow left of the heading points where the wind blows, with up being the way you face. It's a little bigger in a strong wind. The wind is the same everywhere in the world, so you can check it from the dock before you set off.
- While anyone within 50 m is steering a ship, you included, the arrow brightens and a red line on the compass scale marks the headings a sail can't use (within about 40 degrees of straight into the wind). Passengers see it too. Under **Compass > Wind** in F7: Always (the default), Sailing (only while a ship is steered near you) or Off, and **Wind Range** for how near counts.

## 0.20.1

- New recipes: a brand-new character's first recipes now get dots. Before, everything it had picked up by the time you first opened a menu counted as seen.
- New recipes: a menu that opens with the cursor already over a new recipe or piece no longer clears its dot after half a second, and neither does a list scrolling under a still cursor. The pointer has to move onto it.
- New recipes: a dot now fades out when your look counts, so you can see it land. While a recipe or piece is new, and for the rest of the session after you look at it, its description starts with the game's own "New crafting recipe" or "New build piece" line, in every language the game has.

## 0.20.0

- **New recipes (new, on by default):** a gold dot marks each recipe and build piece you have unlocked but not looked at yet. In crafting, the new recipe's row glows and the crafting tab holding it gets a dot, with how many are new when you point at the tab. In the build menu, the category on the left and the tab at the top that hold a new piece get a dot too. Rest the pointer on it for a moment, click it, craft it, or move onto it with a controller, and the dot goes; scrolling past it doesn't count.
- The first time you play a character with this version, everything it already knows counts as seen, so only what you unlock from then on gets a dot. What each character has seen is one small file in `BepInEx/config/KroolWorldUI`; delete it to start over. Turn it off under New Recipes in the F7 window.
- To fit, the mod page's one-line description is a little shorter.

## 0.19.2

- **Stats window: stamina and eitr per second.** New rows under each regen line show how much comes back each second, from slowest when the bar is nearly full to fastest when it is empty. Point at one for when it pauses (after you use stamina, while attacking, dodging, swimming or carrying too much) and when it slows (while blocking).
- **Health per tick:** pointing at it shows the sum worked out, such as "(3 + 3 + 2) × 1.5 = 12". While you are hurt, a "Full in 0:40" beside it counts down to full health at that rate.
- **Regen tooltips** now say what the game really does: bonuses add together, and a penalty such as Wet multiplies the base and everything listed before it, not bonuses that come after it.
- **Epic Loot:** Giant's Blood now shows with its own picture in Health regen and Max carry weight instead of "Other mods". A socketed stone the game has no picture for can no longer leave the Stats page blank, and one unreadable socket no longer hides the others on that item.

## 0.19.1

- **Stats window: health per tick.** A new row under Health regen shows how much you heal every 10 seconds: each food's healing added up, plus Epic Loot's flat bonus, times your health regen, with a picture for each food.
- **Stats window: Epic Loot shardstones.** Shardstones and runestones socketed in your gear now show as their own pictures beside the stats they change, and in the Epic Loot list, with which item they sit in. Before, they were left out of the Epic Loot list and lumped into "Other mods". Effects that only work some of the time, such as by day or while resting, show with the shardstone's picture instead of "Other mods".

## 0.19.0

- **Buff reminders (new, on by default):** when your Forsaken power or a mead has 30 seconds left, a row in the food reminder's box shows its icon and name and counts down until it ends. The game won't let you drink a mead again while its effect lasts, so 0:00 is when you can drink the next one. Also covers a Forsaken power a friend used near you. A falling chime marks it apart from the food chime. Settings under Buff Reminder in the F7 window: which buffs, how many seconds before, and the sound.

## 0.18.3

- **Skill XP:** each tile shows the skill's level at the right end of its XP bar. Tile Level used to be off by default and put the number over the icon's corner; it is now on, and this update turns it on once in existing settings too. Turn it off under Skill XP Bars in the F7 window.

## 0.18.2

- **Compass:** it comes back by itself after an error. Before, one error turned it off until you logged out and in again, which looked like the compass vanishing at random. Now it is rebuilt a few seconds later, and the error is written to `BepInEx/LogOutput.log`. If the same error repeats four times in a row it stays off for the session.

## 0.18.1

- **Boss recap:** fix: the Bosses tab stayed empty and no summary appeared after a boss kill, in any world more than 20 minutes old. The mod was dropping its record of the fight after every hit, so there was nothing to show when the boss died. Present since the recap was added in 0.17.0.

## 0.18.0

- **Deaths and Bosses tabs keep their history.** The stats window's lists no longer empty when you quit: each character's last ten deaths and last ten boss kills are saved and come back next session. Recaps older than a day show their date.
- The saved history is one small file per character in `BepInEx/config/KroolWorldUI` in your profile. Delete a file to clear that character's lists.

## 0.17.6

- **Boss recap:** fix: a boss kill could show nothing on any player's game, even with everyone on 0.17.4. The recap's network messages are now set up when the world starts, the way the game sets up its own, and the log says "Boss recap: listening for boss deaths." when they are. A dedicated server still needs nothing installed.

## 0.17.5

- **Boss recap:** fix: when a friend without this mod (or with an older version) was running the boss, its death could go unnoticed and the Bosses tab stayed empty. The recap now starts from the game's own kill count, which reaches everyone who hit the boss, and the backup check no longer misreads a dead boss's health as full.
- **Boss recap:** each boss death leaves a few lines in the BepInEx log saying which game announced it and how many games sent their numbers.

## 0.17.4

- **Stats window without Epic Loot:** the Resistances note leaves out the sentence about Epic Loot, and the log no longer gets a Harmony warning about missing Epic Loot types.
- **Stats window:** a column header shows only when something in that section fills its column.

## 0.17.3

- **Stats window:** fix: the sources next to each total (what gear, food, potions and Rested add) and the column headers showed only "…". Text boxes now always have room for a full line.
- **Stats window:** the mouse wheel scrolls much faster: about four rows per notch, eased.

## 0.17.2

- **Stats window:** the Deaths and Bosses tabs get column headers too (Hits, Damage, Share, Damage types). The window resizes to the screen each time it opens, so changing the resolution or the game's GUI scale mid-session no longer leaves it the wrong size. Long names and values in some languages shrink to fit instead of being cut off.

## 0.17.1

- **Stats window:** bigger, with tighter rows so more fits on screen. Each section has column headers (Total, Sources, Damage taken, Time left), and every total sits in its own dark box in bold. Damage per hit is now a small table: hit sizes on top, what is left after armor under them.
- Fix: with Quick Stack Store Sort Trash, the trash can no longer shows the stats mark (it copies the armor box, and copied our button with it).

## 0.17.0

- **Stats window (new).** Press **K**, click the armor value in your inventory, or press the right stick there on a controller. Shows max health, stamina and eitr, regen, movement and run speed, carry weight, stamina costs, armor and resistances, each with pictures of what adds to it: gear, food, potions, Rested, Epic Loot enchantments. Resistances show which one counts and which do nothing, because only the strongest of each type applies. Also lists your active effects and your Epic Loot enchantments.
- **Death recap (new).** On the death screen: every source of damage in the fight that killed you, by damage type, with the killing blow. Kept in the stats window under Deaths.
- **Boss recap (new).** When a boss dies: each player's share of the damage, and in the stats window the breakdown by weapon, arrow, enchantment and fire or poison over time. Friends with the mod share their numbers automatically.

## 0.16.1

- **Build support is on by default now.** Updating turns it on once; to switch it off, use F7 under Build Support.

## 0.16.0

- **Build support (new, off by default).** Still being tested: turn it on in F7 under Build Support to try it. With the hammer out, a piece that would break as soon as you build it (stone on wood, stone held from one side) flashes red, with a note above the build menu. Hold Left Alt and point at a built piece to see what would fall if you removed it (red) and what would stand with clearly less support (orange), with a count. Both follow the game's own support rule. Optional: color the piece you are placing by the support it will have. Settings: show the removal preview always instead of on a key, the key, the note's size, opacity and position.
- Compass: stays in place when a boss health bar appears instead of moving down. It still moves under a raid banner.

## 0.15.1

- **Low ammo warning.** A short toast and tone when a shot leaves your equipped stack of arrows, bolts or bait at 25, and again in red at 10. Both counts are settings.
- **Buff rows** that wrap sit further apart, leaving room for the rested countdown so it no longer covers the row above.

## 0.15.0

- **Crafting tabs.** Every crafting station (and hand crafting) gets a row of tabs above the recipe list: Weapons, Armor, Tools, Ammo, Food and meads, Materials, Other. Only the tabs a station has recipes for are shown (none when it has one kind), and each station remembers its tab. On a controller, the D-pad left and right switch tabs.
- **Sort the crafting list** by the game's order, name, type or station level, with a button under the list (right-click goes back) or in the settings window. What you can craft now stays on top unless you turn that off.

## 0.14.0

- **Every language Valheim offers.** All text on screen and in the settings window follows the game's language setting. Where the game already has the words (World save in, Repaired, Day), its own translation is used. Numbers use your language's format.
- **Controller and Steam Deck.** Open the settings from the pause menu (Krool World UI, under Settings). The window works with the D-pad, A, B, X, Y and the bumpers, and with the keyboard (arrows, Enter, Esc).
- **Settings window, rebuilt.** Search; settings grouped under sub-headings; settings that don't apply right now greyed out with the reason; click a slider's number to type a value; arrows on choices; a color picker; descriptions in a panel that also works with touch. Text stays sharp at any resolution and the window follows the game's GUI scale. It can be resized and remembers where you put it. Clicks no longer reach the inventory behind it.
- **New settings:** opacity and size for every element; offsets everywhere (compass X too); hide key for everything the mod draws; one volume for all its sounds; colorblind-friendly warning colors; skills to leave out (Run, Jump); friend names on the compass always; day/night bar placement (under the compass, or anywhere); a final-minute food reminder; a controller button to dismiss the no-food message; buffs per row; character save countdown on/off; auto repair for worn and held items only.
- **No Map worlds:** the compass shows no pins, tombstone, bed or bosses there, and Bench Pins adds none. The day/night bar stays on screen without a minimap.
- Compass: height arrows no longer point the wrong way between dungeons and the surface; narrows itself on small screens instead of running under the minimap. Compass Offset Y now moves up with + like every other offset; saved values are converted.
- Text boxes (build materials, food reminder, save countdown, rested countdown) widen to fit longer words, and the day/night bar's text no longer overlaps.
- Fixes: a low disk space warning on a server no longer starts a false save countdown; a server save warning no longer carries over to the next world; a feature that hit an error tries again after you log back in instead of staying off until restart; removing a bench removes its pin even after you changed the pin icon, never touches a friend's shared pin, and never leaves two pins on one base; small memory leaks on logout.
- Build materials: Cost Only became Common With Cost (off), which reads the right way round.

## 0.13.0

- Build materials: with a piece selected, the panel lists only what that piece costs. Your common materials show when nothing is selected. New setting Cost Only (on) to go back to listing both.
- Mod page: shorter, plainer text.

## 0.12.6

- Mod page: a full-screen picture of every element at once (the F7 window's Preview on HUD), so you can see where each one sits. The skill XP clip is back to a still.

## 0.12.5

- Mod page: the day/night bar and the XP popups added to the pictures at the top.

## 0.12.4

- Mod page: the preview pictures are a list, one feature per line with a caption, instead of a grid.

## 0.12.3

- Mod page: screenshots and short clips of the compass, weight bar, food reminders, build materials, rested countdown and the other features.

## 0.12.2

- Mod page: says up front that these are quality-of-life additions only, that every feature and option is adjustable in the F7 window, and that players with and without the mod can play together.

## 0.12.1

- Buff icons: default size is now 90% (was 70%). If you were on 70%, you move to 90%; any other size you chose is kept.

## 0.12.0

- New: buff icons. The game's buff icons at the top right show at 70% size (adjustable, 100% is the game's own), and wrap into a new row before they reach the compass instead of running under it. The wrap point follows your screen, the compass's width and size, and goes back to the game's 7 per row with the compass off.

## 0.11.1

- Compass: finished animations. Markers spring in and fade out instead of popping, keep their place as they leave, and the one you look at grows while its name and distance ease in. Pings ripple. Friends held at the edge get a chevron pointing the way to turn. Labels swell slightly as they pass the center. The strip fades with the map and glides under a boss bar or raid banner.
- Compass: distances round to steady steps (5 m past 50 m, 10 m past 200 m, km past 1000) and the readout shows how many markers are stacked (+2 more).
- Compass: new settings: Size, Heading Direction (212 SW), Distance (Focused, All Markers with a number under each icon, or Off), separate switches for Bed, Tombstone, Bosses and Pings, Max Markers (12), and Animations.

## 0.11.0

- New: compass. A strip at the top center with your heading for call-outs, friends in their own colors (held at the edge when behind you), map pins within 300 meters (yours, bench pins, bed, tombstone, bosses) and map pings. Look at a marker to see its name and distance. Height arrows for markers well above or below you; overlapping markers fold into a count; moves below a boss bar or raid banner. Window, width, range and opacity are adjustable.
- Bench pins: the Portal icon now makes a portal pin. It was making a tombstone-type pin, because the game lists Death and Bed before the fifth icon.

## 0.10.1

- Bench pins: taking a bench down with the hammer removes its pin, so a bench dropped to fix a boat leaves no trace. If another bench still stands within the skip distance, the pin moves to it instead. New setting Remove With Bench (on).
- Bench pins: the name bank grows to 100 prefixes and 100 suffixes, 10,000 names (Lokihollow, Sleipnirstrand, Frostcairn). If you edited the lists, yours are kept.

## 0.10.0

- New: auto repair, on by default. Opening a workbench, forge or other crafting station repairs every item it can, as if you clicked its repair button once per item: the same station and level rules and the same Crafting skill XP. One repair sound and a single Repaired N items message (can be turned off).

## 0.9.3

- Weight bar: easier to read. A dark backing behind the bar, a black outline on the numbers, a brighter max-weight line and a brighter default fill (a fill color you changed is kept).
- Weight bar: the fill now slides to your new weight right away instead of pausing first.

## 0.9.2

- Rested countdown: now sits just above the Resting buff icon, on one line (Rested in 14s), instead of in the slot beside it.

## 0.9.1

- Rested countdown: moved from the middle of the screen to the buff row, in the next slot left of your buff icons, and trimmed to just the timer (Rested 14s). The comfort and duration text, the progress line, the green Rested flash and the position settings are gone.

## 0.9.0

- New: rested countdown. While you rest by a fire, a box below the middle of the screen counts down the seconds until you are Rested, with a fill line, your comfort level and how long Rested will last at it. A soft chime when it lands (can be turned off). Timing comes from the game's own Resting effect.

## 0.8.0

- New: day/night bar above the minimap. Night at both ends with a moon, day in the middle with a sun, a marker for now, the day number, and the time until dusk or dawn (orange in the last minute before dark). Optional 24-hour clock. Uses the game's synced clock; hides with the minimap.

## 0.7.1

- Build materials: each common building material has its own setting (Always, When Known, When Carried or Never) in place of the single list. Defaults: Wood, Stone, Core Wood and Fine Wood once your character has found them; Resin, Bronze and Iron Nails, Black Marble, Yggdrasil Wood, Grausten and Ashwood only while carried. Other Materials takes any item by the name the game shows. With the hoe or cultivator out, only the selected piece's cost is listed.
- Bench pins: the default skip distance is now 50 meters (was 30), since a workbench alone covers 20. A value you saved earlier is kept.

## 0.7.0

- New: build materials. While the hammer, hoe or cultivator is out, a panel right of the build menu's piece box counts the materials you carry: what the selected piece costs (red when short), an always-shown list (Wood and Stone by default, editable in F7), and how many of the piece you can build. Counts match what the game checks when you place.
## 0.6.0

- Food decay: the stamina and eitr bars now get the same faint segment as the health bar, showing the max your food has lost as it wears off (the game shrinks all three alike). Gold on stamina, purple on eitr; each bar has its own switch and color. The stamina and eitr segments show while those bars do (when not full).
- The Food Max Health settings section is now Food Decay. A health segment color you had changed starts from the default again.
## 0.5.0

- New: save countdown. A box near the top of the screen counts down the last 5 seconds (adjustable, 3 to 30) before the auto-save, then shows Saving..., with a soft tick each second. Exact in single player and as host; on a dedicated server it times the world save from the server's 30-second warning. A client's own character save shows as Character save.
- New: bench pins. Building a workbench adds a map pin with a random Norse-sounding name (Hrafnvik, Trollhaven, Odinheim). Choose the icon, the naming (random, station name or none) and whether all crafting stations get pins; no new pin within 30 meters of an existing one. The name bank is two editable lists in F7. This is the mod's first change to anything: it adds pins to your own map, as you would by hand.
- Settings window: the title no longer overlaps the Expand all / Collapse all row; long setting names and section titles stay on one line instead of wrapping over the next row; long text values (the name lists) fit the window instead of widening it.
- Preview on HUD also shows a looping save countdown.
## 0.4.0

- Skill XP: new default Tiles style, the skill icon with its XP bar underneath, a third taller than wide, side by side at the bottom right just above the key hints. It only moves up to make room for them, so it does not hop when you equip something. Rows (the bar with the name on it) is still a choice. New settings: Style, Tile Size, Tile Level (level number in the corner, off by default), and Bottom Right placement. The placement setting is now named Placement, so it starts from the new default.
- Settings window: one collapsible section per feature, with the feature's On/Off and a Reset all on the header; it remembers which are open. Hover a setting to see what it does, its default and its range. The mouse wheel scrolls the window instead of zooming the camera.
- Setting descriptions use the names shown in the window.
- Mod page rewritten: banner, an at-a-glance table, bulleted features, install steps and tips. The settings tables are generated from the code, so they always match the window.

## 0.3.1

- Floating XP text: the last gain of a burst now shows about a second later instead of waiting for that skill's next XP; tiny gains no longer print as +0%; leftover gains are dropped on a new character or respawn; an error disables it once instead of logging on every XP tick.
- Skill XP bars: a new bar is placed before its first frame is drawn; the skill name makes room for the level text after a settings change; the stack no longer follows the stamina bar's show/hide animation more than 40 pixels down.
- No-food message: Backspace only hides it while you can see it; the 3-second wait and the hidden state reset with each respawn.

## 0.3.0

- Weight moved beside the food icons and rebuilt like the health bar: a weight icon next to the fork, a vertical bar rising above it, and your weight over your max on top. New settings for colors (thresholds, gradient or single, with all three colors editable), bar length and thickness, text style and size, growth with max weight, and a nudge offset. The old hotbar placement is gone.
- New: the health bar continues in a faint red segment showing the max health your foods have lost as they wear off (a food at half time gives about 81% of its health).
- Skill XP bars rebuilt as slim bars centered under the stamina bar, stacking down. New settings: name-and-level or icon-only labels, width, height, color, and position (below stamina, right side or custom) with nudge offsets. Default max bars is now 4.
- New: blue floating XP text over your character, like a damage number, only on your screen. Every gain, level-ups only, or off.
- Food reminders: separate switches for running out (on) and can eat again (off, new). New no-food message that stays up until you eat or press Backspace; it waits for the arrival on a new character and shows again after a respawn.
- Settings window: colors show a swatch and an editable hex value. Preview also shows a sample max-health segment.

## 0.2.3

- Food reminder: removed the "eat again" text; the time left is right-aligned with fixed-width digits so the countdown no longer jiggles.

## 0.2.2

- Weight bar has a steady size and position: about two hotbar slots wide at 300 max weight, growing with your carry capacity (Megingjord makes it 50% longer), anchored to the first hotbar slot. It no longer stretches or shifts with the items and gear you have.

## 0.2.1

- Fixed the food reminder text showing rotated 90 degrees.

## 0.2.0

- Food reminder: when a food drops under 4 minutes, a small reminder with its icon, time left and "eat again" appears at the top of the screen, with a soft chime. Once per food, fades after 6 seconds.
- The settings window's Preview button now previews every feature on the HUD (XP bars and the food reminder, with the chime).

## 0.1.2

- The F7 settings window title shows the installed version, so you can see which one you are running.

## 0.1.1

- Mod page shows only player information; build and release notes moved to GitHub.

## 0.1.0

- Skill XP bars: a Skills-tab style bar appears while you earn XP in a skill, shows the XP gained since it appeared in a lighter shade, and fades out after 3 seconds without XP. Up to 5 stack on the right side of the screen.
- Built-in settings window (F7) with on/off buttons, sliders, per-setting reset and a live preview of the XP bars. No ConfigurationManager needed.
- Weight on the HUD: a slim bar above the hotbar with current / max inside, matching the inventory screen, with near-limit and over-limit colors, Always / Near Limit / When Changed modes and Above / Below Hotbar / Custom placement.
