# KroolWorldUI

BepInEx 5 plugin for Valheim, shipped to Thunderstore as `Krool-Krool_World_UI` (team `Krool`).
Client-side, display-only HUD features, each behind its own `Enabled` config toggle.

## Rules

- **Never write game state.** Read skills/inventory/etc. for display only. `Skills.GetSkill()`
  creates a missing skill (which then saves to the character); use `SkillXpBars.FindExisting`
  (walks `GetSkillList()`) instead. One owner-approved exception (2026-10-15): Bench Pins adds a
  saved pin to the local player's own map via `Minimap.AddPin` when they build a workbench, and removes
  it (or moves it to a bench nearby) when they hammer-remove that bench (owner, 2026-10-20). A second (2026-10-19):
  Auto Repair repairs worn items when a crafting station opens, through InventoryGui's own CanRepair,
  matching RepairOneItem. Any other write needs the owner's explicit OK. Network: Boss Recap sends
  two routed RPCs per boss kill (`KroolWorldUI_BossDown` from the boss's owner, `KroolWorldUI_BossPart`
  from every mod user) to Everybody; vanilla peers drop unknown routed RPCs silently. No other traffic.
  Disk: besides the config, RecapStore writes the mod's own `BepInEx/config/KroolWorldUI/recaps_<name>_<playerID>.dat`
  (the Deaths and Bosses lists, per character: profile file name plus PlayerProfile.GetPlayerID; owner asked for
  saved history 2026-11-18), reloaded on every world entry. Each recap is length-prefixed: add new fields at the
  END of a recap and old versions still read it; bump `RecapStore.Format` only for a change old versions cannot
  skip (a version that meets another format leaves the file alone and keeps recaps for the session only).
  NewRecipes (0.20.0; owner asked for marks on unseen recipes 2026-12-08) writes `seen_<name>_<playerID>.txt`
  in the same folder: a `KroolWorldUI seen 1` header, then the Player.m_knownRecipes names (item names for
  recipes, piece names for pieces) the player has pointed at. Made from everything known at
  PlayerProfile.LoadPlayerData with no file, so an existing character gets no flood of dots (not Player.Load:
  the game never calls it for a brand new character, whose list then starts near empty). Another version's header: left
  alone, session-only list (this session's unlocks still get dots). Empty or damaged: copied to .bad, made again.
  Not testable in game by an agent: the store's Open/Save/Read/Write are plain file code, so check them from a
  console project that references the built DLL (name its assembly `SettingsDoc` for InternalsVisibleTo; the
  game has a global `Console` class, so write `System.Console`).
- **Patches must not throw into game code.** Wrap UI work called from Harmony postfixes in
  try/catch and log.
- **Test in the `KroolDev` r2modman profile**, never `BCCBoys` (the owner's play profile, which
  runs the Thunderstore version). `scripts\deploy-dev.ps1` builds the `Dev` configuration
  (DEV_BUILD: F7 title reads "vX dev") and installs it in KroolDev as a separate local mod,
  `Krool-Krool_World_UI_Dev`, removing the online copy from that profile so r2modman never
  updates over it. It refuses to edit the mod list while r2modman is running.
- **Every change to the mod gets a new version and a commit (owner, 2026-10-14).** Bump patch
  for fixes and tweaks, minor for a new feature; add the `## x.y.z` CHANGELOG entry and run
  `release.ps1 -Version x.y.z` (add `-Publish` once the token exists), which commits, tags and
  pushes. Never ship two different builds under one version number.
- **Releases go through `scripts\release.ps1 -Version x.y.z [-Publish]`.** It syncs the version
  in `thunderstore/manifest.json`, `thunderstore.toml` and `Plugin.Version` (the csproj gets it
  from build.ps1), requires a `## x.y.z` CHANGELOG section, builds, uploads with tcli, then
  commits, tags `vx.y.z` (annotated) and pushes. Write the changelog entry before running it.
  r2modman only offers updates for a strictly higher version of the same Thunderstore package.
- **Review the package description on every commit (owner, 2026-10-15).** r2modman's search
  matches only the package name and the description, and the name cannot change without breaking
  updates. Before committing, reread `description` in `thunderstore/manifest.json` and update it
  if a feature was added, renamed or removed: name every feature in the words players search
  for (HUD, UI, skill XP, carry weight, food timer...), max 250 characters, same text in
  `thunderstore.toml`. release.ps1 enforces the length and the match and prints it.
- **After a publish, r2modman needs a forced online-list refresh** (Settings > Refresh online
  mod list) before a new package or version shows up; its cached list lags Thunderstore. Link
  the mod as `thunderstore.io/c/valheim/p/Krool/Krool_World_UI/` - the community-less
  `/package/...` URL lands on Risk of Rain 2 and 404s.
- **release.ps1 commits only the version files, CHANGELOG and README.** Commit code changes
  yourself before running it, or the tag ships without them (0.13.0 did).
- **Every new or changed setting is designed for the F7 window, not just bound (owner, 2026-10-25).**
  Check it works with mouse, keyboard and controller; place it in a sensible order within its
  section, with grouping/gaps where that helps reading; pick the right control (slider for ranges,
  click-to-type for exact numbers, toggle for bools, cycle for enums); grey out settings whose
  parent setting makes them irrelevant; and keep its description current, brief and plain (no
  AI-sounding phrasing). Same brevity rule for the mod page text.
- **The Thunderstore token is `TCLI_AUTH_TOKEN` (user env var).** Never write it to a file or
  echo it; the owner sets it with `setx` in their own terminal.

## Layout

- `src/KroolWorldUI/Plugin.cs` - entry point; each feature exposes `BindConfig` and Harmony patches.
- `src/KroolWorldUI/SettingsWindow.cs` - built-in F7 settings window (IMGUI; also opened from the
  pause menu by `MenuButton.cs`). It renders every config entry generically in collapsible
  sections, in Bind order, so a new feature only needs `config.Bind` (with an
  `AcceptableValueRange` for a slider) plus a line in `Plugin.BindAll`. Use `ConfigText.Desc(...)`
  for the extras: `group` (sub-heading), `when`/`whenText` (greyed out unless; keep whenText in
  setting-name words, it is shown and translated), `step`. A section's `Enabled` bool becomes its
  header On/Off; the description shows in the window's description panel, so write it for players
  and use the window's spaced names ("Near Limit Percent"). Tag window-only state with
  `ConfigText.Hidden.Tag`. Sizes go through `P()` (no GUI.matrix scaling, so text stays sharp).
  Mouse, keyboard and controller (ZInput) all drive one focus model. No ConfigurationManager.
- `src/KroolWorldUI/L10n.cs` + `Translations/` - every player-visible string goes through
  `L10n.T(key, args)` (HUD and window chrome, keys in `English.txt`), `L10n.Game(token, fallback)`
  for words the game already translates, or `L10n.W` (settings window text, keys generated into
  `English.settings.txt` by SettingsDoc on every build; never hand-edit it). Other languages are
  `<ValheimLanguage>.txt` / `.settings.txt` with the same keys; a missing key falls back to English.
  **When you change English text, update every language's line for that key in the same change**
  (or delete it there so it falls back), and add new keys to all languages. Numbers on the HUD use
  `L10n.Num` (the language's decimal separator). HUD text boxes must size to their text.
- `General.cs` - the General section (settings key, window scale, hide key, volume, colorblind
  colors) and `Migrate()`: bump `CurrentConfigVersion` and add a step for any setting whose meaning
  changes, instead of breaking saved configs.
- `tools/SettingsDoc` - rewrites the README settings tables (between the `settings:begin/end`
  markers) from `Plugin.BindAll`; `build.ps1` runs it via `scripts/settings-doc.ps1`, and
  `release.ps1` commits README.md. Never hand-edit those tables.
- `src/KroolWorldUI/Features/` - one file per feature. `HudKit.cs` holds the shared toast look,
  game-font text cloning and synthesized sounds; new HUD toasts should use it. Static fields
  must not touch Harmony or game types in their initializers: SettingsDoc runs `BindConfig`
  outside the game.
- `thunderstore/` - manifest.json and icon.png (256x256). Package = these + DLL + README + CHANGELOG.
- `docs/wiki/FAQ.md` - the Thunderstore Wiki tab's page, pasted in by hand by the owner. FAQ and troubleshooting only,
  not a copy of the README; update it when a behavior it describes changes.

## Gotchas

- Commit from PowerShell 5.1 with `git commit -F <file>` (or no double quotes in the message):
  5.1 mangles embedded `"` in native arguments, the commit fails, and with stderr hidden the
  staged changes silently ride along into the next commit (happened in 0.2.0).
- After `git mv`, stage the NEW path only: `git add` with the old (deleted) path aborts the whole
  add, so the commit records just the rename (happened in 0.6.0).

- Target `netstandard2.1`: Valheim's Unity DLLs reference netstandard 2.1; `net462` fails to build.
- Game DLLs are referenced from the Steam install (`-p:ValheimDir=...` to override); BepInEx and
  HarmonyX come from nuget.bepinex.dev.
- HUD placement: the owner's mods (ExtraSlots panels, EpicLoot ability bar) all live bottom-left.
  Keep new HUD elements off that corner. Taken so far: skill XP tiles (default bottom right,
  growing left, just above the highest KeyHints graphic seen this session; key hints are one row,
  about 20-80 px up), weight bar (child of Hud.m_healthPanel, left of the
  food column: icon beside the fork, a clone of the health bar rising above it), the food
  decay segments (FoodDecay: children of Hud.m_healthBarRoot and of the stamina/eitr bars' inner "Stamina" rect, the parent of m_staminaBar2Slow / m_eitrBarSlow, past the far end; those panels hide when full and the segment hides with them). Below the hotbar is the
  raven tutorial text area: the owner saw overlap there, avoid it. Food reminder toast:
  top-center (0.5, 0.84), pushed below Hud.m_eventBar (raid banner) when that is up. The Buff
  Reminder (0.19.0) adds its rows to that same box (FoodCalloutHud), which runs while either
  feature is on and is always placed and sized by the Food Reminder settings. Save
  countdown: centered at (0.5, 0.72), below the food toast. Rested countdown: a child of Hud.m_statusEffectListRoot placed above the Resting icon's name label (owner: not center-screen, timer only, above the buff not beside it).
  Compass: top center of Hud.m_rootObject (8 px down, about 74 px tall), pushed below Hud.m_eventBar when
  that is up. It stays put for a boss bar (owner, 2026-11-10: they do not collide).
  Its wind arrow (0.21.0; owner asked for a subtle always-on element that wakes when someone nearby steers a boat)
  sits left of the heading. The game's own wind display shows only to the player steering (Hud.UpdateShipHud).
  Ship facts:
  - Wind is one value for the whole world: EnvMan.GetWindDir and GetWindIntensity. The exceptions are the
    world's edge, and Moder's power, which points the wind along your ship.
  - Ship.GetWindAngleFactor gives a sail no force within acos(0.8), 36.9 degrees, of heading into the wind,
    and full force from 41.4 degrees. With the force direction counted, wind from behind gives about the
    same push as wind from the side.
  - Who steers is ShipControlls.GetUser: the player ID in the ship's ZDO, which every client sees.
    HaveValidUser also wants that player inside the ship's trigger volume (Ship.m_players).
  - Ship.GetLocalShip is the ship whose volume you are in. Sitting keeps you in it.
  - Ship.Instances lists every enabled ship.
  Issue #1 ("the compass randomly stops showing up", 2026-10-29, against 0.15.1): cause NOT found.
  0.18.2 only makes it recover: `HudKit.FailFlag(3f, 3)` rebuilds it 3 s after an error. Checked and
  ruled out: `Player.GetPlayerName`/`IsDead` on a player being removed (both guard a null ZDO),
  `L10n.T`, the hide key (unset by default). The retry rule is checked from a console project
  (`FailFlag.Check`/`Mark` take the clock); the rebuild itself has not been run in game.
  Buff icons (BuffIcons): re-placed after Hud.UpdateStatusEffects every frame at Size scale, wrapping before the compass.
  Day/night bar: child of Minimap.m_smallRoot (its own canvas), in the 40 px above the minimap.
  Stats window: a clone of InventoryGui.m_skillsDialog (SkillsFrame, its scroll list, Closebuttons),
  sibling of the Skills dialog under the inventory's `root`; tabs cloned from m_tabCraft. Its root is
  added to every inventory UIGamePad's m_blockingElements, as the game's dialogs are. A clone copies
  whatever another UI mod left on the source: SeneaL UI hides m_skillsDialog with a CanvasGroup at
  alpha 0, blocksRaycasts and interactable off, so StatsPanel.Open turns both back on (0.21.1; before,
  the window drew but every click and hover went through to SeneaL's inventory). SeneaL also
  deactivates the vanilla `Armor` box, which takes our armor button with it: under SeneaL only the
  key (or controller button) opens the window. SeneaL's own overlays sit in nested canvases at sortingOrder 28000-32600. Armor button:
  an invisible raycast Image over the inventory's `Armor` box (ExtraSlots moves that box; ours moves
  with it), mark in its top-right corner. Quick Stack Store Sort Trash builds its trash can by
  Instantiate-ing the whole `Armor` box on the first InventoryGui.Show, children included, so
  anything parented there gets copied: ArmorBadge.Awake hides and destroys any copy of itself.
  TMP boxes cloned from the game's text need far more height than the font size: 15 px text in a
  26 px box rendered as a lone "…" (Ellipsis mode, line does not fit). StatsUi.Text grows every box
  to 2x size + 4 via StatsUi.Room; call Room again after re-Placing a text. The stats page wheel is
  WheelScroll (ScrollRect.scrollSensitivity is 0), notches via the input module's
  ConvertPointerEventScrollDeltaToTicks (dev builds log the first three wheel events, and any cut text).
  Death recap popup: last sibling of Hud.m_loadingScreen's
  parent (`HUD`), so it draws above the death fade to black. Boss recap popup: hudroot at (0.82, 0.55).
- Damage (Character.RPC_Damage) runs only on the target's ZDO owner: the local player for your own
  hits taken, usually the first player near a boss for the boss. ApplyDamage is the one place health
  drops. Fire, spirit and poison are zeroed before ApplyDamage and go into SE_Burning (adds up) /
  SE_Poison (a bigger dose replaces, smaller ignored), whose ticks call ApplyDamage with no attacker;
  DamageLog keeps per-target pools of who put what in. Which weapon or arrow a hit came from is known
  only on the attacker's machine (Attack/Projectile/Aoe context), never in HitData. ZRoutedRpc to
  Everybody runs the local handler first, synchronously, so anything sent from inside it reaches
  peers before the outer message: BossFights accepts parts before the announcement.
- A boss's owner may lack the mod (friends update on their own schedule). Character.OnDeath on the
  owner calls vanilla `Game.RPC_RegisterKill` for every player who hit it (ZDO `s_attackers`), after
  our OnDeath prefix has sent BossDown, so BossFights starts a fight still open at that point
  (0.17.5). When a remote object goes, ZNetScene calls ResetZDO and only then Object.Destroy (end of
  frame); in between, `GetHealth()` returns max health, so check `GetZDOID().IsNone()` first.
  Each boss death logs a few `Boss recap:` Info lines (all builds); read them after a failed recap.
  Routed RPCs register from `Game.Start` (where the game registers RPC_RegisterKill, and where
  MultiUserChest and ServerSync register theirs), plus a per-router check from the HUD tick.
  "Boss recap: listening for boss deaths." in the log confirms registration.
  Why every recap was empty from 0.17.0 to 0.18.0 (friends' Bonemass and Queen kills): `FightFor`
  pruned stale fights right after adding the new one, whose `Last` was still 0, so the new fight was
  dropped on every hit in any world older than 20 minutes. The 0.17.5 and 0.17.6 "fixes" (kill-count
  fallback, Game.Start registration) were guesses made without a run; neither was the cause. Found
  in one run of the in-game test (0.18.1).
- **In-game test: `scripts\ingame-test.ps1`** (after `deploy-dev.ps1`). Installs `tools\InGameTest` in
  KroolDev for one launch, starts Valheim windowed with no one at the keyboard (throwaway local
  character and world `kwuitest`), spawns and kills Eikthyr through `Character.Damage`, kills the
  player, logs out and in, checks the Bosses and Deaths lists each time, quits, prints the
  `[KWUITEST]` lines and exits 1 on a FAIL. About three minutes; needs Steam running, Valheim closed,
  and the owner's OK to take the screen. Run it before releasing anything that touches damage
  recording, recaps or their saved history: reading the code missed this bug for three releases.
  Solo only: it does not cover a boss run by another player's game.
- Epic Loot (0.15, read by reflection in EpicLootBridge, never referenced): its speed, max
  health/stamina/eitr, regen, carry weight, per-item armor and stamina-cost bonuses are postfixes on
  the game's own getters, so calling those includes them. Its resistances are not: an additive %,
  capped per type (`MaxResistance`), taken off in an RPC_Damage prefix before the game's modifier and
  armor. Effect values are whole percents (15 = 15%). Its area hits (explosive shot `EL_ExplosiveArrow`,
  `ChainLightning`, Firebrand `skeleton_firenova_aoe`) are Aoe objects owned by the shooter.
  Shardstones and runestones (0.15+) are not in `MagicItem.Effects`: they sit in `MagicItem.Sockets`
  (SocketedEffect), counted only when `IsActive()`, at `GetSocketEffect(i)`'s value; `SourcePrefab`
  names the stone (`<Color>_<Rarity>_ShardStone`, `EtchedRunestone<Rarity>`). Its totals include
  them. Conditional effects (by day, resting, low health, weight) are per-stat lists in its
  compendium, `Compendium/VitalsTextSection`; CharacterSheet copies them as `*Extras`.
- Health per tick: Player.UpdateFood heals every 10 s (unscaled dt), the foods' m_foodRegen summed,
  times SEMan.ModifyHealthRegen; no food, no tick. Epic Loot transpiles its flat `AddHealthRegen`
  into the sum before the multiply. Stamina per second (Player.UpdateStats): (m_staminaRegen +
  (1 - stamina/max) x m_staminaRegen x m_staminaRegenTimeMultiplier) x SEMan.ModifyStaminaRegen x
  Game.m_staminaRegenRate; 0 while attacking, dodging, swimming off ground, wall running or
  encumbered, x0.8 blocking, paused m_staminaRegenDelay after UseStamina. Eitr the same shape with
  m_eiterRegen (sic), no time multiplier or world rate, gear's eitr regen added to the multiplier.
  SE_Stats regen multipliers: above 1 adds its extra, below 1 multiplies the running total, so a
  penalty cuts only what came before it in the status effect list.
- Day timing (EnvMan): cycle m_dayLengthSec (1200 s) from midnight on ZNet.GetTimeSeconds();
  daylight from 15% to 85% of it, which EnvMan rescales to the sun's 0.25-0.75 (RescaleDayFraction).
  Build materials: in place mode, right of the build HUD's `SelectedInfo` box (found under
  Hud.m_buildHud by name, placed from its world corners), bottom-aligned with it. Build support
  note: centered above that same box.
- The build menu players use is `BuildUi` (Hud.m_buildUi): pooled `BuildUiPieceButton`s set up again per list
  (Setup), `BuildUiTagButton`s on the left, four `IPieceList` tabs (By Usage, By Material, Recent,
  Favorites; GetAvailablePiecesWithTag(-1) is a whole list). BuildUi.OnHoverPiece fires for mouse hover
  and controller moves, and also from the game's own selecting (OpenBuildMenu, and SelectFirstAvailableButton
  from Update on a controller in a list without tags), which NewRecipes ignores. A look counts after 0.4 s
  of rest. With the mouse the rest starts when the pointer moves onto the thing (ZInput.GetMouseDelta
  nonzero that frame) or after 6 px of travel over it: Unity sends pointer enter to rows scrolled or
  rebuilt under a still cursor, and a menu can open with the cursor already on a piece. Controller moves
  in the build menu are told apart by BuildUi.OnNavigatedToPieceButton, which calls OnHoverPiece. The
  gold "New crafting recipe" line is added in postfixes on InventoryGui.UpdateRecipe and
  Hud.SetupPieceInfo, which rewrite the description every frame; with the line added TMP rebuilds that
  text every frame while it shows (accepted: menus only). Crafting on a controller:
  only up/down presses count; CraftingTabs' D-pad left/right rebuilds the list and the game reselects row 0.
  Crafting rows are rebuilt on every UpdateRecipeList; `m_selectedRecipe` keeps its old pair (and old,
  destroyed InterfaceElement) across rebuilds when the same recipe stays selected, so go by its Recipe.
- Building support (WearNTear.UpdateSupport) is re-run about once a second per loaded piece by its
  owner (WearNTearUpdater) and synced in the ZDO; no "who rests on whom" is stored. SupportModel
  mirrors the rule read-only; keep it in step with the game's code after a game update. Piece tints
  go through MaterialMan (_Color/_EmissionColor), the same channel as the hammer's hover highlight
  and the ghost's red "can't place", which the game resets on the ghost every frame.
- Auto-save timing: Game.UpdateSaving adds unscaled time to `Game.m_saveTimer` and saves at the
  static `Game.m_saveInterval` (1800 s); the server broadcasts `$msg_worldsavewarning 30s` to
  everyone 30 s before. A client's own timer saves only its character, and the server's
  SavePlayerProfile RPC resets it. `Minimap.AddPin` needs a Splatform.dll reference (PlatformUserID).
- Vanilla bottom-left HUD (from the game's bundle): `healthpanel` holds a vertical health bar
  (`Health`, rotated 90 degrees, grows up, 32 px per 25 HP) with the heart under it, and the food
  column (`food0..2`, 45 px) with the fork (`foodicon (1)`, not referenced by Hud) under it. The
  stamina, adrenaline and eitr panels share one spot at bottom center; adrenaline draws 23 px
  below stamina. Decompile with ilspycmd 8.2 (`DOTNET_ROLL_FORWARD=Major`); GuiBar lives in
  assembly_guiutils.dll.
- Food health decays: Player.UpdateFood sets each food's health to max x (time/burn)^0.3, and
  Food.CanEatAgain() is time < burn/2. Vanilla, not a mod.
- Buffs: Player.CanConsumeItem refuses an item while its m_consumeStatusEffect, or any effect of the
  same m_category, is on, so a mead cannot be topped up early. Player.ActivateGuardianPower puts the
  user's GP_ effect on every player within 10 m and starts only the user's cooldown. A status effect's
  time left is GetRemaningTime() (sic), m_ttl minus elapsed; m_ttl 0 means no end. Restore meads
  (healing, stamina, eitr) heal over m_*OverTimeDuration (a minor healing mead: 10 s) but stay on
  for the whole m_ttl (2 min) as their cooldown, so BuffReminder.IsCooldown skips an SE_Stats whose
  restore ends more than a second before its m_ttl; it also needs m_ttl of 60 s or more.
- Sounds are synthesized at runtime (AudioClip.Create) and routed to AudioMan.m_guiMixer so they
  follow the game's volume. Keep them short and quiet; the owner asked for non-annoying.
- Skill XP bars are built from plain Images plus TMP text cloned from Hud.m_healthText (no
  Skills-tab prefab since 0.3.0). The floating XP text calls DamageText's private
  AddInworldText by reflection; DamageText.ShowText would broadcast an RPC to every player.
