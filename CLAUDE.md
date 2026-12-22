# NineKingsAccess

Screen-reader mod for 9 Kings. A BepInEx plugin in C#.

## Game

- 9 Kings by Sad Socket, Steam app 2784470. Unity 6000.3.8f1, Mono on the Mac, IL2CPP on Windows.
- The Mac build is universal. Native libraries must be universal (arm64 and x86_64).
- Loader: BepInEx 5.4.23.6, macOS universal build, started by `run_bepinex.sh`. Target `net472`. Harmony is HarmonyX.
- The Windows build is x64 IL2CPP (it runs under emulation in the Windows on Arm VM). Loader: BepInEx 6.0.0-be.793 for IL2CPP, which runs plugins on its own .NET 6 and reaches the game through Il2CppInterop. Target `net6.0`. See "IL2CPP" below.
- UI: uGUI and TextMeshPro, localized with I2 Localization (`I2.Loc.LocalizationManager`).
- Input: the Unity Input System (`GameInput`, behind the static `Core.Input`). The legacy `UnityEngine.Input` is also enabled; the mod reads keys through it.
- The decompiled game is in `game-source/` (gitignored, never committed). Rebuild it with `ilspycmd -p -o game-source/<asm> -r <Managed> <Managed>/<asm>.dll`. The Windows interop assemblies, decompiled the same way from `refs/windows/interop`, are in `game-source/il2cpp/`; check there what IL2CPP kept.
- Saves: `~/Library/Application Support/SadSocket/9Kings/` on the Mac, `%USERPROFILE%\AppData\LocalLow\SadSocket\9Kings\` on Windows.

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
- A build never copies into a game folder. Copying is a separate script: `tools/rig/deploy.sh` for the rig, `tools/install-steam.sh` for Steam's copy, `tools/install-steam.ps1` for Steam's copy on Windows.

## Layout

- `host/` builds `NineKingsAccess.dll` from `src/Host`: plugin entry (`Plugin.cs`), tick, module loader, dev server core. Changes need a game restart.
- `module/` builds `NineKingsAccess.Module.dll` from the rest of `src/`. The host loads it from bytes, so it hot-reloads. Debug builds put a timestamp in its assembly name; without it Mono returns the old image and the reload does nothing.
- `tests/` compiles `src/UI/Graph` by link and tests it.
- `windows/host/` and `windows/module/` build the same two DLLs for Windows from the same `src/`, with `IL2CPP` defined. Their settings are in `windows/Directory.Build.props`, which also gives the VM its own `obj\win` and `bin\win`, since both machines build in the shared folder.
- `src/Il2Cpp/`: `Interop` (`As`, `Is`, `ToManaged`, `Children`, `Get`: one name for what each runtime needs), built for both; `NewtonsoftShim`, Windows only.
- `src/Screens/`: the screen framework and the mod's own screens (mod menu, settings, details pages, choice lists). A screen declares when it is shown (`IsActive`), builds its graph each frame (`Build`), says what Escape does (`OnBack`) and sits on a layer from `Layers`.
- `src/GameScreens/`: screens over the game's UI, one folder per area (`FrontEnd/` for the intro and main menu, `KingSelect/` for the king carousel, a king's page and perks, `RunStart/` for the banish screen and year showcase, `Gameplay/` for a run: `KingdomScreen` with the hand, the kingdom grid and the Pit, `Battle`, `Hud` for the timeline (the enemy king's reroll at its top), decrees and Pit, and the speed controls' keys (Backquote pauses, 1 to 3 set the speed, 4 toggles auto attack), `CardDrag`, which drags cards through the game's own gamepad drag, the views between years (shop, merchant, decree, prophet, diplomat; `OfferView` brings one back when its eye button hid it), the pause menu, the run's end, and the multiplayer pieces of a run; `AfterGame/` for the pages after a run; `Multiplayer/` for the multiplayer hub; `Challenges/` for quest mode), registered from that area's `*Screens.Register`. `TutorialPopups` reads the game's tutorial boxes from the module tick, whatever screen is up. Shared pieces sit at the top: `GameUi` (find, read, press and highlight the game's widgets, and the nodes over them; `GameUi.SceneLookup<T>` finds a scene's controller again only when a scene loads or unloads), `PanelScreen<T>` (a screen over one game panel: active while shown, Escape presses its back button), `ConfirmScreen<T>`, `TextPanelScreen<T>`, and graphs used by more than one screen (`OptionsGraph`, `CompendiumGraph`, `CardReader`).
- `Build` runs every frame while the screen is focused. Don't search the scene or re-split text there every frame: cache the lookup (the object, renewed when the scene or the text changes), never the game's state.
- `src/UI/`: navigator, graph builder, announcer, node factories (`GraphNodes`).
- `src/Input/`: actions, bindings, categories (`InputCategory`).
- `src/Speech/`, `src/Audio/Loadstar/`: speech through Loadstar, which drives Prism. `vendor/macos/` holds the universal `libloadstar.dylib` and `libprism.dylib`. `scripts/macos/build-loadstar.sh` rebuilds Loadstar from `external/loadstar` (gitignored clone, branch `prism-plugins`). `vendor/windows/` holds the x64 `loadstar.dll`, from the same clone, and `prism.dll`, the release of the Prism tag Loadstar pins; `scripts/windows/build-loadstar.ps1` rebuilds both in the VM. `MacNative` and `WindowsNative` load Loadstar from the plugin's `Native/` folder by absolute path.
- `src/Looks/`: picture descriptions. `LookBook` reads `assets/looks/<language>/<kind>.json` (key "kings/Nature card"); `Looks` builds the keys. A node names its picture with `WithLook(() => key)` for F2; a screen names the picture behind it with `Scene` for Shift+F2.
- `art-descriptions/`: how the descriptions are made. `extract.py` pulls the game's art into `out/` (gitignored, never committed) with `manifest.json`; `GUIDE.md` is the writing rules; `check.py` checks a description file against them.
- `src/Settings/`: the settings tree, saved to `NineKingsAccess/settings.json` in the saves folder.

## Build

From the repo root:

- `dotnet build` builds both targets: host, module and tests for the Mac, and `windows/host` and `windows/module` for Windows. A change that does not compile for Windows fails it. `dotnet build module/NineKingsAccess.Module.csproj` builds the Mac module alone, `dotnet build windows/module/NineKingsAccess.Module.Windows.csproj` the Windows module.
- `dotnet test` runs the unit tests.
- Output is staged in `build/<Configuration>/` for the Mac and `build/windows/<Configuration>/` for Windows.
- The Mac projects compile against the rig's game (`Paths.props`), or a `GameDir` set in a gitignored `Directory.Build.props`.
- The Windows projects compile against `refs/windows/` (gitignored, never committed): the Il2CppInterop assemblies and BepInEx's. `tools/windows-refs.ps1` copies them from the game in the VM, after BepInEx 6 has started the game once. Run it again after a game or BepInEx update. Without them the Windows projects fail and say so.
- In the VM, build with `powershell -NoProfile -ExecutionPolicy Bypass -File tools/windows-build.ps1 [-Release]`, not a plain `dotnet build`. `-Mac` also builds the Mac target against the Mac rig over the share (`\\Mac\Home\9kings-rig.noindex`) and runs the tests, with its output kept apart from the Mac's own: run it before committing from the VM.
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

- After every change, install it into the owner's copy without asking, always as the Debug build: `dotnet build`, then `sh tools/install-steam.sh --debug` (dev server on, speech not muted). If the game is running, hot-reload the module instead (below). Install Release there only when asked for it.
- `dotnet build -c Release`, then `tools/install-steam.sh` installs the Release build into Steam's copy of the game (default library, or a game folder as the argument). The game must be closed.
- `--debug` installs the Debug build with the dev server on and speech not muted, for changing things while the owner plays. Hot reload: `dotnet build module/NineKingsAccess.Module.csproj`, then `sh tools/install-steam.sh --debug --module-only`, then `curl -X POST --data '' 127.0.0.1:8774/reload`.
- Never launch, stop or send input to the owner's copy unless asked. Reading it through the dev server is fine.
- It copies the loader from `vendor/bepinex/` (BepInEx 5.4.23.6, macOS universal), the mod, and the launcher from `macos/`: `run-modded.sh` and `NineKingsAccess.app` beside `9Kings.app`.
- Steam launch option: `"<game folder>/NineKingsAccess.app" %command%`. Steam starts a script launch option under Rosetta but opens an app bundle natively; the bundle runs `run-modded.sh --open`, which opens the game with Doorstop's variables and Steam's. The header of `run-modded.sh` has the details.

## Steam install on Windows

The Windows VM has its own Steam copy of the game. Scripts run as `powershell -NoProfile -ExecutionPolicy Bypass -File <script> <args>`.

- `tools/windows-build.ps1 -Release`, then `tools/install-steam.ps1` installs the Release build (Steam's library for app 2784470, or a game folder as the argument). The game must be closed. `--debug` and `--module-only` work as on the Mac.
- It copies the loader from `vendor/bepinex/` (BepInEx 6.0.0-be.793 for IL2CPP, x64, with its .NET runtime in `dotnet/`) and the mod, with `loadstar.dll` and `prism.dll` in the plugin's `Native/` and, in a Debug install, Roslyn in `dev/`. It keeps `BepInEx/config`, `BepInEx/interop` and `BepInEx/unity-libs`. No launch option: the loader's `winhttp.dll` starts it.
- BepInEx's first start after a game or loader update regenerates `BepInEx/interop`, which takes a few minutes. Then rerun `tools/windows-refs.ps1`.
- Hot reload: `tools/windows-build.ps1`, then `tools/install-steam.ps1 --debug --module-only`, then `curl -X POST --data '' 127.0.0.1:8774/reload`.
- Logs: `<game folder>/BepInEx/LogOutput.log`.
- The saves are the owner's (Steam Cloud syncs them): back up the saves folder before testing and put it back with the game stopped. Starting the game rewrites `9KingsSettings.json`.

## Dev server

Debug builds only, loopback, port 8774.

- `POST /eval`: C# run on the main thread. REPL state persists until a reload. The last statement must be an expression.
- `GET /speech?since=N`: what the mod has said, muted or not.
- `GET /gui`: the current screen's graph as the announcer reads it, focus marked.
- `POST /input` with an action key (`ui.down`, `ui.activate`, `mod.menu`): fires the action as a key press would.
- `POST /reload`: loads the deployed module. `GET /module`: the loaded generation.
- `POST /mute` with `on`, `off`, `speech on` or `speech off`. `GET /health`. `POST /assets` reloads the string tables. `GET /screenshot`.

Hot reload: `dotnet build module/NineKingsAccess.Module.csproj`, then `sh tools/rig/deploy.sh ~/9kings-rig.noindex --module-only`, then `curl -X POST --data '' 127.0.0.1:8774/reload`.

On Windows `/eval` is Roslyn scripting (`CSharpEvaluator.Il2Cpp.cs`), since Mono.CSharp cannot emit on .NET 6, with the same contract. The game's objects are interop wrappers there: a private field is a property, a game list is an IL2CPP list.

## IL2CPP

The Windows game is IL2CPP. The Windows build catches what does not compile there, but the things below compile and still break at run time, on Windows only. A change that touches one of them needs a check in the Windows VM: a Harmony patch, reflection, a type test or cast on a game object, a call to a generic game method, a game method with a `ref` or `out` parameter, a game list given to LINQ or a mod helper, a delegate given to the game, a game interface, a new Newtonsoft call, or a new class deriving from a Unity type.

- Patches on stripped or inlined methods. IL2CPP strips methods the game never calls, and its C++ compiler inlines small ones into their callers; a Harmony patch on an inlined method never runs. Find the method in `game-source/il2cpp/` first. If it is missing, it was stripped, and the Windows build fails. If it is there, read its `[CallerCount(n)]`: 0 for a method the game calls means its calls were inlined. Unity messages such as `Update`, and virtual methods, are called through pointers, so 0 is normal for them. Then check that the patch fires in the VM.
- Stripping removes Unity APIs too: most of the Input System's binding-override methods are gone, which is why `FocusMode` switches the keyboard device off on Windows instead of overriding bindings.
- Patches on methods with a small struct parameter. Il2CppInterop's trampoline for a Harmony patch reads every value-type parameter as a pointer, but the native code passes a struct of 8 bytes or less (a `HitEffectColor?`, say) by value. The trampoline throws on every call, logs "During invoking native->managed trampoline", and returns without running the game's method. Hook such a method with a native detour that declares the native signature, as `TroopDamageDetour` does for `Troop.Damage`, and check the log after the patched code has run.
- Private fields. In the interop assemblies every field is a public property of the same name, so direct access compiles and works on both. Reflection does not: `GetField` finds nothing on Windows. Use direct access, under `#if IL2CPP` where the Mac reaches the field by reflection.
- Type tests and casts on game and Unity objects. A wrapper's C# type is the type it was fetched as, not the object's class, so `x is Button`, `x as RectTransform` and `(Button)x` fail when x was fetched as a base type. Use `x.As<T>()` and `x.Is<T>()`. Tests on the mod's own types are fine.
- Generic types. A game `List<T>` is an IL2CPP list, not an `IEnumerable<T>`: `foreach`, `Count` and indexing work, but LINQ and the mod's list helpers need `.ToManaged()`. `foreach (Transform c in t)` throws; use `t.Children()`.
- Generic methods. IL2CPP builds a game generic method only for the type arguments the game uses, and the interop throws for any other. The game's `GetSubController<T>` and `Q<T>(name)` are such methods: use `GameUi.Sub` and `panel.Q(name).Get<T>()`. Prefer a non-generic overload.
- By-ref structs. For a `ref` or `out` parameter whose type is a game struct the interop made a class (one deriving from `Il2CppSystem.ValueType`; `game-source/il2cpp/` shows which), the wrapper hands the game an 8-byte slot. The game writes the whole struct into it, the overrun smashes the stack, and the process dies with no log line. Don't call such a wrapper: invoke the method with a boxed instance as the storage, as `PlotStats.PopupData` does. The method's MethodInfo is in the wrapper class's private static `NativeMethodInfoPtr_*` field, which reflection does find. `ref` and `out` of a plain struct, a class or a string are fine.
- Interfaces. An interop class does not implement the game's interfaces, so a game object cannot be passed as one of them (see `CardReader.Mentions`).
- Delegates given to the game. A Unity event takes an interop delegate, which converts from a `System.Action`: write `new System.Action<string>(Handler)` under `#if IL2CPP`, and keep that object to remove the listener (see `TextEntry`). A game delegate field is an object: call it with `.Invoke()`, which works on both.
- Wrapper identity. The interop returns the same wrapper for an object only while it is fetched as the same type, so a dictionary keyed by game objects can miss when one lookup has the object as a base type and another as its class.
- Newtonsoft.Json. The game's copy is unusable from managed code on Windows; `NewtonsoftShim` provides the calls the mod makes, and a new call fails the Windows build until the shim has it.
- Unity types. A class deriving from MonoBehaviour or another Unity type needs `ClassInjector.RegisterTypeInIl2Cpp` on Windows, and registering it again after a hot reload is untested: keep such classes in the host. `DefaultExecutionOrder` does nothing for an injected class, so on Windows `FrameHook` runs the host's frame from Unity's player loop, just before the game's scripts' Update, and the Ticker component runs it only on a frame the hook missed (then puts the hook back).

## Writing

Everything here is read with a screen reader: headings, plain lists, short sentences. No tables, no diagrams.
