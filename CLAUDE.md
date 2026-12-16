# NineKingsAccess

Screen-reader mod for 9 Kings. A BepInEx plugin in C#.

## Game

- 9 Kings by Sad Socket, Steam app 2784470. Unity 6000.3.8f1, Mono on the Mac, IL2CPP on Windows.
- The Mac build is universal. Native libraries must be universal (arm64 and x86_64).
- Loader: BepInEx 5.4.23.6, macOS universal build, started by `run_bepinex.sh`. Target `net472`. Harmony is HarmonyX.
- UI: uGUI and TextMeshPro, localized with I2 Localization (`I2.Loc.LocalizationManager`).
- Input: the Unity Input System (`GameInput`, behind the static `Core.Input`). The legacy `UnityEngine.Input` is also enabled; the mod reads keys through it.
- The decompiled game is in `game-source/` (gitignored, never committed). Rebuild it with `ilspycmd -p -o game-source/<asm> -r <Managed> <Managed>/<asm>.dll`.

## Rules

- The mod owns all input. Screens never read the game's selection or use its UI navigation. Each screen is a graph the mod builds over the live widgets.
- The game's highlight follows the mod: when focus lands on a node, its `OnFocus` makes the game highlight the same thing (select the widget, focus the tile, preview the card, scroll it into view), using the game's own methods where it has them.
- A grid on screen (the perk board, the plots) is a grid: open it with `GraphNodes.GridContext(b, name)`, read "<name>, grid", and give each cell `GraphNodes.GridPosition(x, y)`, column then row, 1, 1 at the bottom left, never "n of m".
- A Tab stop gets a name (a context) when its items alone don't say what it is, as with the perk board, the perks in hand, the loadouts and a king's cards. Stops of plain buttons need none.
- Menu layout: a tabbed game menu stays tabbed. An untabbed menu with sections is a tree of groups, as in wotr. Menu sections are never headings.
- Focus mode (`FocusMode`) removes the keyboard bindings from every input map the game has enabled, and hides keys from the game's "press any key" checks, while the mod owns the keyboard. A screen whose only control is the game's any key opts in with `GameReadsAnyKey`.
- Do everything the way the game does, whenever at all possible: select, highlight, press, set values, scroll, open and close through the game's own controls and the same methods the game's own input uses (press the live button, set the live toggle, slider or field, call the game's select and focus methods). Reach past them into other game code only when the game has no such path.
- Read state from the game when speaking. Cache nothing the game can change.
- Every spoken string is localized. Speech uses `Loc.T(key)` with an entry in `assets/locale/en/ui.json`. Settings labels, and the lines the settings screens speak, use `assets/locale/en/settings.json`. Game text is already localized and is passed through.
- Use the game's own text. Before writing any mod string, search the game's I2 terms for one that says it, and use that term. Mod strings are only for things the game never words. Never speak names from the code.
- Short tooltips (about two sentences) are read with the control. Long tooltips with mentions (cards) open in the details reader on Space; Space on a mention follows it.
- Role words and positions come from the control type and the announcer. Never write them into a label.
- Only speech answering the player's key press interrupts. Everything else queues. `Tts.Speak` queues by default.
- `Dispose` undoes every hook, or a hot reload doubles it.
- Commit to main after each change.
- A build never copies into a game folder. Copying is a separate script: `tools/rig/deploy.sh` for the rig, `tools/install-steam.sh` for Steam's copy.

## Layout

- `host/` builds `NineKingsAccess.dll` from `src/Host`: plugin entry (`Plugin.cs`), tick, module loader, dev server core. Changes need a game restart.
- `module/` builds `NineKingsAccess.Module.dll` from the rest of `src/`. The host loads it from bytes, so it hot-reloads. Debug builds put a timestamp in its assembly name; without it Mono returns the old image and the reload does nothing.
- `tests/` compiles `src/UI/Graph` by link and tests it.
- `src/Screens/`: the screen framework and the mod's own screens (mod menu, settings, details pages, choice lists). A screen declares when it is shown (`IsActive`), builds its graph each frame (`Build`), says what Escape does (`OnBack`) and sits on a layer from `Layers`.
- `src/GameScreens/`: screens over the game's UI, one folder per area (`FrontEnd/` for the intro and main menu, `KingSelect/` for the king carousel, a king's page and perks, `RunStart/` for the banish screen and year showcase, `Gameplay/` for a run: `KingdomScreen` with the hand, the kingdom grid and the Pit, `Battle`, `Hud` for the timeline (the enemy king's reroll at its top), decrees and Pit, and the speed controls' keys (Backquote pauses, 1 to 3 set the speed, 4 toggles auto attack), `CardDrag`, which drags cards through the game's own gamepad drag, the views between years (shop, merchant, decree, prophet, diplomat; `OfferView` brings one back when its eye button hid it), the pause menu, the run's end, and the multiplayer pieces of a run; `AfterGame/` for the pages after a run; `Multiplayer/` for the multiplayer hub; `Challenges/` for quest mode), registered from that area's `*Screens.Register`. `TutorialPopups` reads the game's tutorial boxes from the module tick, whatever screen is up. Shared pieces sit at the top: `GameUi` (find, read, press and highlight the game's widgets, and the nodes over them; `GameUi.SceneLookup<T>` finds a scene's controller again only when a scene loads or unloads), `PanelScreen<T>` (a screen over one game panel: active while shown, Escape presses its back button), `ConfirmScreen<T>`, `TextPanelScreen<T>`, and graphs used by more than one screen (`OptionsGraph`, `CompendiumGraph`, `CardReader`).
- `Build` runs every frame while the screen is focused. Don't search the scene or re-split text there every frame: cache the lookup (the object, renewed when the scene or the text changes), never the game's state.
- `src/UI/`: navigator, graph builder, announcer, node factories (`GraphNodes`).
- `src/Input/`: actions, bindings, categories (`InputCategory`).
- `src/Speech/`, `src/Audio/Loadstar/`: speech through Loadstar, which drives Prism. `vendor/macos/` holds the universal `libloadstar.dylib` and `libprism.dylib`. `scripts/macos/build-loadstar.sh` rebuilds Loadstar from `external/loadstar` (gitignored clone, branch `prism-plugins`).
- `src/Looks/`: picture descriptions. `LookBook` reads `assets/looks/<language>/<kind>.json` (key "kings/Nature card"); `Looks` builds the keys. A node names its picture with `WithLook(() => key)` for F2; a screen names the picture behind it with `Scene` for Shift+F2.
- `art-descriptions/`: how the descriptions are made. `extract.py` pulls the game's art into `out/` (gitignored, never committed) with `manifest.json`; `GUIDE.md` is the writing rules; `check.py` checks a description file against them.
- `src/Settings/`: the settings tree, saved to `~/Library/Application Support/SadSocket/9Kings/NineKingsAccess/settings.json`.

## Build

From the repo root:

- `dotnet build` builds host, module and tests. `dotnet build module/NineKingsAccess.Module.csproj` builds the module alone.
- `dotnet test` runs the unit tests.
- Output is staged in `build/<Configuration>/`.
- The projects compile against the rig's game (`Paths.props`), or a `GameDir` set in a gitignored `Directory.Build.props`.
- `Assembly-CSharp` is referenced publicized. The module has `AllowUnsafeBlocks` so Mono skips access checks at run time; do not remove it.
- Dev code is inside `#if DEBUG`. Release builds have no dev server and no mute.

## Test rig

`~/9kings-rig.noindex` is a private copy of the game with BepInEx: `game/9Kings.app`, `game/BepInEx`, `game/run_bepinex.sh`, `game/steam_appid.txt`. Steam must be running.

- `tools/rig/deploy.sh ~/9kings-rig.noindex` copies the build into `game/BepInEx/plugins/NineKingsAccess`. `--module-only` copies only the module and assets and is safe while the game runs. A full deploy needs the game stopped.
- Every deploy writes the `dev-server` and `dev-mute` markers. `dev-mute` mutes speech and game audio from the first frame.
- `tools/rig/launch.sh ~/9kings-rig.noindex` starts the game and waits for the dev server. `tools/rig/stop.sh ~/9kings-rig.noindex` stops it.
- The rig shares saves and settings with the owner's copy (`~/Library/Application Support/SadSocket/9Kings/`). Put back any game setting changed while testing.
- Pressing Play starts a run, and starting one saves at once: played games (three unlock Multiplayer), the king's times played, the last king. Opening a king's perks clears its new-perk mark. Copy `9KingsSettings.json` aside before testing past the king's page, and put it back with the game stopped.
- The rig scripts refuse paths under Steam's folder. The owner's copy and the rig cannot run at once.
- Logs: `game/BepInEx/LogOutput.log` (mod lines prefixed `NineKingsAccess`), `~/9kings-rig.noindex/logs/player.log` (Unity), `~/9kings-rig.noindex/logs/launch.log`.

## Steam install

- `dotnet build -c Release`, then `tools/install-steam.sh` installs the Release build into Steam's copy of the game (default library, or a game folder as the argument). The game must be closed.
- `--debug` installs the Debug build with the dev server on and speech not muted, for changing things while the owner plays. Hot reload: `dotnet build module/NineKingsAccess.Module.csproj`, then `sh tools/install-steam.sh --debug --module-only`, then `curl -X POST --data '' 127.0.0.1:8774/reload`.
- Never launch, stop or send input to the owner's copy unless asked. Reading it through the dev server is fine.
- It copies the loader from `vendor/bepinex/` (BepInEx 5.4.23.6, macOS universal), the mod, and the launcher from `macos/`: `run-modded.sh` and `NineKingsAccess.app` beside `9Kings.app`.
- Steam launch option: `"<game folder>/NineKingsAccess.app" %command%`. Steam starts a script launch option under Rosetta but opens an app bundle natively; the bundle runs `run-modded.sh --open`, which opens the game with Doorstop's variables and Steam's. The header of `run-modded.sh` has the details.

## Dev server

Debug builds only, loopback, port 8774.

- `POST /eval`: C# run on the main thread. REPL state persists until a reload. The last statement must be an expression.
- `GET /speech?since=N`: what the mod has said, muted or not.
- `GET /gui`: the current screen's graph as the announcer reads it, focus marked.
- `POST /input` with an action key (`ui.down`, `ui.activate`, `mod.menu`): fires the action as a key press would.
- `POST /reload`: loads the deployed module. `GET /module`: the loaded generation.
- `POST /mute` with `on`, `off`, `speech on` or `speech off`. `GET /health`. `POST /assets` reloads the string tables. `GET /screenshot`.

Hot reload: `dotnet build module/NineKingsAccess.Module.csproj`, then `sh tools/rig/deploy.sh ~/9kings-rig.noindex --module-only`, then `curl -X POST --data '' 127.0.0.1:8774/reload`.

## Writing

Everything here is read with a screen reader: headings, plain lists, short sentences. No tables, no diagrams.
