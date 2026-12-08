# Dev Log: Echo of a Mother

Every step taken on the project, in order, newest last. Each entry says what was done, how, and the result.
Rule from the lead: **everything must be free**: Unity registry packages and CC0 (public domain) assets only.

---

## Before 8 Dec: foundation (already committed in `d04c15c`)

1. Connected Claude to Unity with the **Unity CLI 1.3.0** plus the **Unity Pipeline package** (`com.unity.pipeline` 1.0.1).
2. Switched the project from the built-in renderer to **URP 17.4** (`Assets/_Game/Settings/URP_Asset`) and to the **new Input System only** (1.20.2). This needed one Editor restart.
3. Wrote `PlayerController.cs` (CharacterController, camera-relative movement, sprint, jump, gravity) and `ThirdPersonCamera.cs` (orbit follow camera that pulls in near walls).
4. Built `Room01_Bedroom` (toy-scale night bedroom) and `Room02_PillowFort` (pillow fort at dusk) from primitives, with lighting and post-processing.
5. Wrote the `SoftenEdges` editor tool (Tools > Shrink & Grow > Soften Edges In Scene), which replaces sharp cubes with rounded meshes, and applied it to the pillow fort.
6. Committed and pushed everything to https://github.com/Venomsvl/Workshop (Git + LFS).

## 8 Dec: production start

### Step 1: Read the Game Design Document
- Source: `Shrink & Grow — Game Design Document.pdf` (17 pages).
- Extracted the text with `pdftotext` and read it in full: story, the three sizes (0.3 / 1.0 / 2.5), energy cells, controls, Tinies, four rooms, four bosses, cutscenes, team roles and schedule.

### Step 2: Renamed the heroine
- **Dr. Layla Nour → Dr. Clara Wren**, as the lead asked (a name that isn't Layla or Arabic-leaning). A wren is a tiny songbird, which fits a hero who shrinks. Adam keeps his name.
- Recorded in `Docs/ProductionPlan.md`. All new scripts, UI text and dialogue use "Clara".

### Step 3: Wrote the production plan
- `Docs/ProductionPlan.md`: package list, free asset sources, folder and scene structure, build order, the character customization design, and how the existing scenes are reused.

### Step 4: Installed free Unity packages
Command used for each: `unity command package add --name <package> --confirm true --wait true`.

| Package | Version | Result |
|---|---|---|
| Cinemachine | 3.1.8 | Installed |
| ProBuilder | 6.1.4 | Installed |
| AI Navigation | 2.0.17 | Installed |
| Splines | 2.9.2 | Installed |
| Recorder | 5.1.8 | Installed |
| Animation Rigging | 1.x | First try failed on a Windows file lock (`EPERM` in `Library/PackageCache`); the retry installed it |

### Step 5: Downloaded free Kenney asset packs (CC0)
- Saved outside the project, in `C:\Users\Lanah\Desktop\Uni\_AssetDownloads\Kenney\`, so only the needed files get copied into `Assets/`.
- Kenney's site hands out a signed download link from `https://kenney.nl/download-link/<pack>`; each zip was fetched from that link.

| Pack | Size | Used for |
|---|---|---|
| Prototype Textures | 0.4 MB | Greybox materials |
| Furniture Kit | 4.9 MB | Pillow fort, home, epilogue |
| Particle Pack | 14.3 MB | Dust, sparks, spores, ash |
| Interface Sounds | 0.8 MB | Menus |
| Impact Sounds | 0.8 MB | Stomps, landings, pops |
| Sci-fi Sounds | 5.6 MB | Size device, lab, portal |
| UI Pack | 1.2 MB | Menus and HUD |
| Nature Kit | not downloaded | Room 2 jungle |
| Space Kit | not downloaded | Room 1 future lab |

- Nature Kit and Space Kit: the first download hung, and the retry got **HTTP 403 Forbidden** from Kenney's server (most likely a rate limit after seven downloads). Not retried, to avoid hammering their server. Room 1 and Room 2 art will come from Quaternius's free packs instead (next step), or these two can be downloaded by hand from kenney.nl.

### Step 6: Set up the project structure from the GDD
Script: `AgentScripts/SetupStructure.cs` (run with `unity command script run`; safe to re-run).

- **Folders.** `Assets/_Game/Systems/{Player, Size, Tools, Puzzles, Tinies, Bosses, Character, Flow, UI}` (lead), `Assets/_Game/Environment/{Art, Materials, Prefabs, Lighting}` and `Assets/_Game/Audio/{Music, SFX, Ambience}` (partner), plus `Characters`, `Cutscenes`, `UI`.
- **Tags.** `PuzzleCritical`, `Tiny`, `GrappleAnchor`, `Freezable`, `EnergyCore`.
- **Layers.** 8 `Player`, 9 `Tiny`, 10 `Interactable`, 11 `SmallOnly`, 12 `CameraIgnore`.
- **Scenes renamed to their GDD roles:**
  - `Room02_PillowFort` → `Room04_Env` (Room 4, the pillow fort)
  - `Room01_Bedroom` → `Home_Env` (opening cutscene and epilogue)
  - The builder scripts in `AgentScripts/` were updated to the new paths.
- **New scenes.** `Boot`, `Title`, `Room01_Env` … `Room04_Gameplay` (an Env scene for the partner and a Gameplay scene for the lead per room), `Home_Gameplay`. Env scenes start with an empty `Environment` parent object.
- **Build Settings order.** Boot, Title, Home, Room 1 → Room 4.

### Step 7: Made Clara customizable (code foundation)
Files in `Assets/_Game/Systems/Character/`:

- `StoryNames.cs`: the single place for character names (`Dr. Clara Wren`, `Adam`, "Mom").
- `CharacterProfile.cs`: the saved appearance (skin tone, hairstyle, hair colour, outfit colour, glasses, lab coat), with six-colour palettes. Stored as JSON in PlayerPrefs; raises a `Changed` event.
- `CharacterAppearance.cs`: put on any character model. It colours the skin, hair and outfit renderers (without creating new materials), switches hairstyles, glasses and lab coat, and has a `shadowVersion` toggle so the Shadow copies Clara's look in black.

Verified in the Editor: compiles with no errors; `StoryNames.HeroineFull` returns "Dr. Clara Wren".

### Step 8: Imported the Kenney packs
Copied only the needed files from the downloads (FBX models, PNG textures, OGG sounds, fonts, licence files) into the project:

| Folder | Contents |
|---|---|
| `Environment/Art/Kenney_FurnitureKit` | 140 furniture models (FBX) and textures |
| `Environment/Art/Kenney_PrototypeTextures` | Greybox grid textures in 6 colours |
| `Environment/Art/Kenney_Particles` | Transparent particle sprites |
| `Audio/SFX/Kenney_ImpactSounds`, `Kenney_InterfaceSounds`, `Kenney_SciFiSounds`, `Kenney_UISounds` | 309 sound effects (OGG) |
| `UI/Kenney_UIPack` | UI sprites and fonts |

Unity imported everything with 0 errors and 0 warnings.

### Step 9: Recorded GDD Update 1
- `Docs/GDD_Update_01.md`: the Room 4 TV puzzle ("Robo & Mom"), full controller support, and the new timings. "Layla" is written as Clara.
- Design note added: the security-tape figure wears a lab coat, and since the lab coat is a customization option, the tape copies the player's choice.

### Step 10: Full controller support (Xbox, PS4, PS5)
- **Input actions asset.** Generated from code by `AgentScripts/BuildInput.cs` into `Assets/_Game/Systems/Player/Resources/GameControls.inputactions`.
  - Two control schemes: **Keyboard&Mouse** and **Gamepad**.
  - **Gameplay** map: Move, Look, Jump, Sprint, Shrink, Grow, UseTool, SwitchTool, Interact, Pause, bound exactly as in the GDD table.
  - **UI** map: Navigate (stick, D-pad, WASD, arrows), Submit, Cancel, Point, Click, ScrollWheel, Unpause, so every menu works without a mouse.
- **New scripts in `Assets/_Game/Systems/Player/`:**
  - `GameInput.cs`: one shared copy of the actions for every script; `UseMenus(true/false)` swaps between gameplay and menu controls.
  - `InputDeviceTracker.cs`: remembers the last device used (keyboard/mouse, Xbox, or PlayStation) and raises `Changed`. DualShock 4 and DualSense count as PlayStation.
  - `ButtonPrompts.cs`: prompt text per action and device, for example Grow is "E", "RB" or "R1" and Jump is "Space", "A" or "✕".
  - `Rumble.cs`: `Rumble.Grow()`, `Rumble.BigLanding()`, `Rumble.BossHit()`. Motors always stop afterwards.
- `PlayerController` and `ThirdPersonCamera` now read `GameInput` instead of devices directly, and both moved to `Systems/Player` (GUIDs kept, so scene references still work). The SoftenEdges tool moved to `Systems/Editor`.
- **Play-mode test** in `Room04_Env` with simulated devices:

| Device | Test | Result |
|---|---|---|
| Keyboard | Hold W | Moved 2.48 m; prompts show keyboard keys |
| Xbox controller | Push left stick | Moved 1.24 m; prompts switch to "RB" / "A" |
| PS4 DualShock 4 | Press Cross | Jumped 0.63 m; prompts switch to "R1" / "✕" / "□" |

- Console: 0 errors, 0 warnings.
