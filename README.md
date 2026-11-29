# Hue Out — Color Block Jam vertical slice

Unity **2022.3.62f2**, portrait, reference resolution 1080 × 1920.

- **APK:** [Google Drive](https://drive.google.com/drive/folders/1ZzOXqluadK2ABRce0Fh_V4ubvnxReCpD?usp=sharing)
- **Screen recording:** [Google Drive](https://drive.google.com/drive/folders/1ZzOXqluadK2ABRce0Fh_V4ubvnxReCpD?usp=sharing)

## Open and run

1. Open the repository folder with Unity Hub (Unity 2022.3.62f2). UniTask is resolved from Git by the Package Manager on the first open.
2. Press Play in any scene. The editor always starts from `Loader.unity`, which boots the managers and then opens the scene you were in (Main or Game).
3. Build order: `Loader` → `Main` → `Game` (already set in Build Settings).

## Make a level

1. Open **_Game > Level Editor**.
2. Pick a level from the list or create a new one, then set the board width, height, timer and coin reward.
3. Use the **Block** tool (shape and colour palette) and the **Door** tool (colour and length) and click on the board. Use **Select** to move, rotate or recolour. Shortcuts: B / D / S, R, 1–8, Del.
4. The **Problems** panel lists errors and warnings. Click one to select the block or door that causes it.
5. **Check Solvable** runs the solver. **Save** and **Save & Play** warn before they save a level with errors or one that cannot be solved. **Save & Play** opens the Game scene with that level.
6. To put a level into the game order, add it to `Assets/_Game/Resources/LevelCatalog.asset`.

## Architecture decisions

- **Manager bootstrap (ManagerController → ManagerLocator → `App` facade).** Global managers (level, persistence, UI, sound, vibration) are created once in the Loader scene and initialized in order with UniTask. Scene controllers register scene-scoped managers. Each system has one entry point, and there are no scene singletons.
- **Model / view split in gameplay only.** `BoardModel`, `BlockModel`, `MoveController`, `ExitRule` and `LevelSession` are plain C# with no Unity scene dependency. Views (`BoardView`, `BlockView`, `DoorView`) only listen to session events. The rules can be tested and reused, for example by the editor solver. Pure UI screens are plain MonoBehaviours, because a model there would add code without adding value.
- **One level format.** The `LevelData` ScriptableObject (size, timer, reward, blocks, doors) is written by the editor and read by the game. There is no second format and no conversion step.
- **Editor solver built on the runtime rules.** `LevelSolver` uses the same `BoardModel` and `ExitRule` as the game, so the editor and the game cannot disagree about what is solvable.
- **Command queue for popups and level end.** Popups and level-end sequences are queued commands, so popups never stack and the win/fail animation always plays before its popup.
- **Typed persistence over PlayerPrefs.** `BasePersistence` with typed classes (progress, resources, settings) and bit-packed data. Coins and progress survive scene changes and restarts.
- **Pooling and no per-frame allocation.** Blocks, doors and exit effects are pooled. Block meshes are built once per shape and rotation and cached. Colours go through a `MaterialPropertyBlock`.
- **Feel tuned from a reference game.** Drag smoothing, touch radius, snap and exit timings, and camera fit follow measured values from a similar published game. All values live in `BoardVisualConfig`.
- **Board art baked in the editor.** The supplied FBX pieces have different axes and units, so **_Game > Bake Board Art** turns them into normalized meshes (1 unit = 1 cell, floor at y = 0) in `Art/Generated` and fills `BoardVisualConfig`. **_Game > Create Board Prefabs** then builds the Block, Door and block-exit effect prefabs from code and links them to the same config. Both are already run and their output is committed, so you only need them again if the FBX files change.
- **Debug menu in every build.** SRDebugger and its options call the same managers as normal play, so testers can reach any level or state quickly (see below).

## In-game debug menu (SRDebugger)

Open SRDebugger with a triple tap at the centre left of the screen (Ctrl + Shift + F3 in the editor), then use the **Options** tab to change the game while it runs:

- **Level:** see the current level, jump to any level, previous / next level.
- **Gameplay:** restart, win or fail the current level, add 10 seconds, set the timer to 5 seconds.
- **Resource:** set the coin count directly or add 1000 coins.

These actions use the same managers as normal play. Level and coin changes are saved immediately and stay after the app restarts.

## Tests

Edit-mode tests for movement, exit rules, level session and persistence are in `Assets/_Game/Tests/Editor`. Run them from **Window > General > Test Runner > EditMode**.

## Decisions on unclear requirements

- **Lives** are a placeholder. Failing a level does not cost a life.
- **Coins** are earned only by winning a level (reward set per level in the editor). Nothing spends them yet.
- After the last level the catalog wraps to Level 1, and the level number keeps counting up.
- **Boosters** and the other placeholder buttons give press feedback only.

## Optional scope

- **Done:** level validation. The editor lists problems on the board, checks solvability, and warns before it saves an invalid or unsolvable level.
- **Not done:** functional boosters, ice blocker, arrow block.

## Known problems and incomplete parts

- **Check Solvable** shows a move count from a greedy search. It is an upper bound and can be higher than the true minimum.
- The sound and music toggles save and show their state, but the game has no audio clips yet.

## Asset feedback

- The FBX files use different axes and units: `BlockParts` faces -Z, `WallAndDoor` faces -Y, `GroundGrid` faces +Y, and their scales differ. The **Bake Board Art** step exists only to normalize this. One shared up axis and 1 unit = 1 cell would remove that step.
- Some supplied UI sprites are not used. They are kept in `Art/UI/Unused`.

## LLM tools

- **Claude:** most of the code, the level editor, scene and prefab setup, and the level generator for levels 2–5.
- **ChatGPT / Codex:** code review and small fixes.

## Work time

About 6–8 hours.
