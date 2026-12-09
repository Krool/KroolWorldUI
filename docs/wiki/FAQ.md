# FAQ and troubleshooting

Quick answers for Krool World UI. The full feature list is on the mod's main page; every setting is in the in-game window (**F7**).

## Settings

**Where are the settings?**
Press **F7** in game, or open the pause menu and pick **Krool World UI**. Every feature has its own section with an On/Off switch on the header; point at or select any setting to see what it does, its default and its range. Turn on **Preview on HUD** to see every feature's sample while you adjust it.

**Can I use it with a controller or on a Steam Deck?**
Yes. Open the settings from the pause menu. The D-pad moves and changes values, A selects, B closes, X turns the preview on, Y resets a setting, and the bumpers jump between sections.

**Is it in my language?**
It follows the language you picked in Valheim's own settings, in every language the game offers. If a line reads oddly, open an issue with a better wording.

**Can I hide everything the mod draws for a moment?**
Set **General > Hide Key** to a key. It hides and shows all of the mod's elements.

**F7 is taken by another mod. Can I change it?**
Yes: **General > Settings Key** in the F7 window, or `SettingsKey` in the config file.

**Where is the config file?**
`BepInEx/config/krool.kroolworldui.cfg` in your r2modman profile (r2modman: Settings > Browse profile folder). You never need to edit it; the F7 window writes it for you.

**How do I put everything back to default?**
Each section header in F7 has a **Reset all** button. To reset the whole mod, delete the config file while the game is closed.

**Can I move things that overlap another mod's HUD?**
Most panels can be moved in F7: the compass, the build materials panel, the food reminder, the save countdown, the skill XP tiles and the weight bar each have position settings. Anything you do not want can be switched off.

## Multiplayer and servers

**Does the server need it?**
No. It is client-side only. Install it on your own game; the server and other players do not need it.

**Can friends without the mod play with me?**
Yes. Players with and without it, or on different versions of it, play together normally.

**Will it cause an "incompatible version" or "incompatible mods" error?**
No. It takes no part in server version checks (it does not use Jotunn's or ServerSync's compatibility check), so a server never turns you away for having it or not having it. If you see that error, it comes from a mod that has to match on both sides.

**My dedicated server host's mod browser does not list it.**
That is expected: it is a client-side mod, and server hosts usually list server-side mods only. Add it to your own r2modman profile instead.

**Does the boss recap send anything over the network?**
One small message per boss kill, from each player with the mod, holding their damage numbers for that boss. Players and servers without the mod ignore it.

## Updating

**r2modman does not show the new version yet.**
Thunderstore rebuilds the mod list r2modman downloads on a schedule, so a new version can take up to an hour or so to appear there, even though the mod page already shows it. Use **Settings > Refresh online mod list** in r2modman, and try again a little later if it is not there yet.

## Features

**How do I open the stats window?**
Press **K**, or click the armor value in your inventory. On a controller, open the inventory and press the right stick. Both can be changed under **Stats Window** in F7, if K is taken by another mod.

**Do the Deaths and Bosses tabs keep their lists when I quit?**
Yes. Each character's last ten deaths and last ten boss kills are saved in `BepInEx/config/KroolWorldUI` in your r2modman profile and come back next session. To clear a character's lists, delete its file there while the game is closed. Another r2modman profile starts with empty lists.

**What are the gold dots in the crafting list and the build menu?**
Recipes and build pieces you have unlocked but not looked at yet. Move the pointer onto one and rest a moment, click it, craft it, or move onto it with a controller, and its dot fades out. Scrolling past, or a menu opening under a still pointer, doesn't count. A new recipe's description also starts with the game's own "New crafting recipe" line, for the rest of the session. The first time you play an existing character with the mod, everything it already knows counts as seen; a new character starts with nothing seen. What each character has seen is kept in a `seen_` file in `BepInEx/config/KroolWorldUI`; delete it with the game closed to start over (everything known then counts as seen again). Turn the dots off under **New Recipes** in F7.

**The boss recap says part of the fight was not recorded, or a friend's weapons show as a skill name.**
Only the game that runs a boss (usually the player who reached it first) sees every hit it takes after its resistances. If that player does not have the mod, those hits are missing. A friend without the mod shows by weapon skill (Bows, Clubs) instead of by weapon, since only their own game knows which weapon they swung.

**The compass does not show a friend.**
Friends nearby always show. Friends far away show only if they have **Visible on map** turned on, the same as on the game's map.

**The compass shows no pins, and I got no bench pin.**
On a world with the No Map modifier (or with your map turned off), the compass shows only your heading and friends in sight, and Bench Pins adds nothing: the world takes the map away on purpose. The day/night bar moves to the top right corner.

**What is the small arrow left of the compass heading?**
The wind: it points where the wind blows, and up is the way you are facing. It brightens while anyone within 50 m steers a ship, and a red line on the scale then marks the headings a sail can't use. It hides in dungeons. **Compass > Wind** in F7 shows it only while sailing, or turns it off.

**The compass disappeared.**
It hides with the map open, in menus, and with the game's HUD off (Ctrl+F3). If it goes at another time, it hit an error: since 0.18.2 it comes back within a few seconds, and the error is in your log file (see Reporting a problem).

**The fall preview missed a piece that fell, or marked one that stayed up.**
It uses the game's own support rule, but support values for pieces another player owns reach you up to a second late, and on very large builds it looks at the 500 nearest affected pieces (the count then ends in +). Point at the piece again after a moment. It shows nothing on worlds with No Building Fall.

**Holding Left Alt does something else for me.**
Pick another key in **Build Support > Preview Key**, or set **Show When** to Always.

**Auto repair did not fix one of my items.**
It follows the same rules as the repair button: a workbench fixes what a workbench can, a forge fixes metal, and some items need a higher station level. Open the right station and it repairs on the spot.

**I built a bench and got no pin.**
No new pin is added within 50 meters of a pin you already have (adjustable in **Bench Pins > Skip Near Pin Meters**), so one base gets one pin. By default only workbenches get pins; set **Pin Stations** to **All Crafting Stations** to pin forges and the rest too.

**I took a bench down and the pin went with it.**
That is on purpose, so a bench dropped to fix a boat leaves no trace. If another bench stands nearby, the pin moves to it instead. Turn off **Bench Pins > Remove With Bench** to keep pins. A bench lost to monsters or decay keeps its pin.

**What is the red X on a mead buff?**
That is the game's own cooldown marker, not this mod: you cannot drink another mead of that kind until its timer runs out.

**The buff icons got smaller.**
Krool World UI shows them at 90% and wraps them into a new row before they reach the compass. Set **Buffs > Size** to 1 for the game's own size, or turn the Buffs section off.

## Reporting a problem

Open an issue at [github.com/Krool/KroolWorldUI/issues](https://github.com/Krool/KroolWorldUI/issues) with:

- what you expected and what happened,
- a screenshot if it is about the HUD,
- your log file: `BepInEx/LogOutput.log` in your r2modman profile. Krool World UI logs any error with its feature name, and turns off only the feature that failed.
