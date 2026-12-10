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

### Step 11: Size device, energy and size-change feel
- `Systems/Size/SizeDevice.cs`: Small 0.3x, Normal 1x and Big 2.5x on Q/E (LB/RB).
  - 5 energy cells. Each change costs 1 cell; one cell refills every 6 s. `AddCell` and `StealCell` are there for Tinies and energy cores.
  - 0.25 s tween with overshoot plus squash and stretch.
  - Growing is blocked by a capsule check: a "bonk" sound, a red flash, a shake and the `GrowBlocked` event, and no cell is spent.
  - Events for other systems: `SizeChanged`, `GrowBlocked`, `EnergyChanged`.
- `SizeFeedback.cs`: runtime post-processing. Small adds depth of field; Big adds a dark purple vignette and lower saturation; a blocked grow flashes red.
- `CameraShake.cs` (trauma-based shake) and `DustPuff.cs` (dust burst using Kenney particle sprites copied into `Systems/Player/Resources/Particles`).
- `PlayerController` rewritten with tuning per size (speed, jump, gravity), acceleration, air control, coyote time and jump buffering. A Big landing gives rumble, shake, dust and a heavy thud.
- `ThirdPersonCamera` rewritten:
  - Distance per size: 1 m Small, 4 m Normal, 8.5 m Big.
  - Pivot and near clip plane scale with the player, so the camera sits low to the floor when Small.
  - Wall collision ignores the player and Tinies.

### Step 12: HUD
- `Systems/UI/GameHUD.cs`, built entirely in code (TextMeshPro):
  - Energy cells with a refill bar.
  - Size label, blue when Small and orange when Big.
  - Shrink/grow prompts that follow the device in use (Q/E, LB/RB or L1/R1).
  - A fading hint line that rooms call with `GameHUD.Hint("...")`.
- The HUD spawns itself in any scene that has the player, so no scene setup is needed.
- Imported the TextMeshPro essentials (`Assets/TextMesh Pro`).

### Step 13: Original music and sound effects, all generated in-project (free, no licences)
- `Systems/Editor/AudioSynth.cs` (menu **Tools > Shrink & Grow > Generate Audio**) writes WAV files from code.
  - It has a small set of synth voices (piano, pad, bell, music box, marimba, strings, brass, chiptune square, hum, bass), drums and a reverb.
- **The lullaby:** an original 16-bar melody in 3/4, with a major version and a minor version for the Shadow.
- **Music,** each piece the lullaby in that room's style:
  - Title: piano
  - Room 1: lab synth
  - Room 2: jungle drums
  - Room 3: clocktower music box, plus a boss chase
  - Room 4: fort lullaby, plus the minor-key Shadow theme
  - Robo & Mom: chiptune
  - Ending: solo piano
- **SFX:** shrink "zwip", grow "whomp", blocked bonk, no-energy, energy pickup, Tiny pop, Tiny chatter, a hummed lullaby phrase, and a portal whoosh.
- Import settings are set automatically: music streams, SFX decompress on load, Vorbis compression.

### Step 14: Clara, the customizable heroine (plus Adam and the Shadow)
- `Systems/Editor/CharacterBuilder.cs` (menu **Tools > Shrink & Grow > Build Characters**) builds stylized characters from rounded primitives. No paid or external models are used.
  - `Characters/ClaraModel.prefab`:
    - 5 hairstyles (bun, ponytail, bob, long, pixie).
    - Glasses and lab coat that can be switched on and off.
    - The size device on her belt, with a glowing core.
    - Colours for skin, hair and outfit come from `CharacterProfile` through `CharacterAppearance`.
  - `Characters/AdamModel.prefab`: the 8-year-old son with his red scarf.
  - `Characters/ShadowModel.prefab`: Clara's shape in black with glowing violet eyes. It copies the player's chosen hairstyle, glasses and coat, which sets up the reveal.
- `Systems/Character/ProceduralAnimator.cs`: walk and run cycle, body bob, idle breathing, leaning into turns, and an airborne pose. It needs no rig or animation files and also drives NPCs.
- `FollowTransform.cs` keeps the lab-coat sleeves on the arms. `ScaleLightWithSize.cs` keeps Clara's soft personal light in proportion to her size.
- **`Prefabs/Player.prefab` rebuilt** from: the CharacterController, PlayerController, SizeDevice and SizeFeedback; the Clara model; and the Glow light. Sounds are assigned. The Room 4 scene instance updates automatically.
- **Play-mode test in `Room04_Env`** (simulated keyboard):

| Input | Result |
|---|---|
| E | Normal to Big, scale 2.50, 5 to 4 cells; HUD shows BIG in orange |
| Q, Q | Big to Normal to Small, scale 0.30; low camera with background depth of field; HUD shows SMALL in blue |

- Fixed while testing:
  - The personal light blew Clara out when Small; it now scales with her.
  - The camera was too far away when Small (1.5 m, now 1 m).
  - The HUD prompt wrapped onto two lines; the panel is now wider.
  - Replaced the `FindFirstObjectByType` calls, which are deprecated in Unity 6.4.
- Console: 0 new errors.

### Step 15: Asset Store art pass (every room rebuilt)
- The team found the greybox rooms too low quality, so every room was rebuilt from free Asset Store packs. Links and the job of each pack are in `Docs/AssetChecklist.md`.
- `Systems/Editor/AssetStoreImport.cs` downloads the owned packs through the Package Manager and imports them in one batch. `ConvertFolder` converts older Standard/Legacy materials to URP Lit, keeping textures, colours, cutout and transparency (110 materials converted).
- The Courtyard sample ships its own `Packages/manifest.json`, so the manifest and render settings were backed up before importing and checked afterwards (unchanged).
- Not used: Free High-Poly Drone (the download kept failing, so Warden-7 is built in code), Genies Avatar SDK (needs a Genies account), Epic Fantasy and Medieval music, Cliff Stone.

### Step 16: New Clara and humanoid animation
- Clara now uses the `Ch22_nonPBR` humanoid model (`Characters/Clara/Clara_Ch22.fbx`), imported as Humanoid. She is female only, as the brief asks.
- Starter Assets clips (idle, walk, run, jump, fall, land) and their animator were copied in with their original GUIDs (`Characters/Animations`).
- `Character/HumanoidAnimDriver.cs` feeds Speed, Grounded, Jump and FreeFall from `PlayerController`, or from movement for NPCs. It also plays footsteps from the clips' animation events.
- The Tinies and Adam are the Battle Royale Duo polyart characters, re-rigged to the same animator. Their weapons are removed, the Tinies are tinted, and Adam has his red scarf.
- The Shadow is Clara's model blacked out, with glowing violet eyes.
- `Character/SizeChangeFX.cs`: every size change makes Clara flicker as a ghost for about a second (Ghost Effect Shader), with a burst of sparks (Hovl Magic Effects).

### Step 17: Game flow, cutscenes and bosses
- `Flow/Game.cs` is a persistent manager. It handles fades, letterbox bars, subtitles, title cards, music crossfades, the boss health bar and loading the next scene.
- `Flow/StorySequence.cs` plays cutscenes made of beats: a speaker, a line, a camera shot and a push-in. Jump or Interact skips a beat.
- `Flow/RoomDirector.cs` runs each room: title card, intro, then objectives in order. Each objective can have its own mini cutscene, hint text and music. The room ends with an outro and the exit portal.
- `Puzzles/`:
  - `SizeZone`: needs a set size, optionally opens a door.
  - `SmashNode`: a Big ground-pound weak point.
  - `EnergyCore`, `ExitPortal`, `Tiny` (flee from Big, gather around Small).
  - `ThiefChase`: tag the red-scarf thief 3 times.
  - `Boss`: Drone, Stalker or Giant patterns.
- `UI/`:
  - `TitleScreen`: New Game, Customize Clara, Quit.
  - `MenuList`: keyboard, gamepad and mouse menus.
  - `PauseMenu`: added automatically.
  - `ClaraLook`: profile colours and glasses on the new model.
  - `Flow/Credits.cs`: the closing credits roll.

### Step 18: The level builder
`Systems/Editor/GameBuilder.cs` (**Tools > Shrink & Grow > Build Game**) builds every scene into `Scenes/Game` and sets the build order.

For each room it:
1. Opens the pack's demo scene.
2. Removes demo cameras, controllers and UI.
3. Adds mesh colliders (skipping foliage, glass and water).
4. Gives copied scenes a trilight ambient and a sun, because their baked lighting doesn't carry over.
5. Adds a post-processing volume.
6. Finds open floor by raycasting.
7. Places the player, the puzzles, the boss, energy cores (gems), Tinies, the cutscenes and the portal.

| Scene | Environment | Content |
|---|---|---|
| Title | Apartment Kit | Orbiting camera, Clara preview, customization |
| Home | Apartment Kit | Adam's robot, the Shadow takes him, Clara grabs the device |
| Room 1: Future Lab | Sci-Fi Styled Modular (desert outpost) | Small-only vent switch; Warden-7 drone boss with 3 floor nodes; Grapple Glove |
| Room 2: Jungle | Stylized Nature Kit Lite | Big-only pressure plate drops the log barrier; Ripjaw stalker boss with 3 dead trees; Chrono-Amber |
| Room 3: Clocktower | The Courtyard | Small-only hatch; chase the red-scarf thief; the toy robot drops |
| Room 4: Pillow Fort | Our fort, scaled to human size | "Password: robot" gate; the Shadow (giant Clara) with 3 tower lights; reading nook; the reveal and Clara's choice |
| Ending | Apartment Kit, morning | She watches the robot walk; she hums the lullaby; credits |

- Fixed while testing:
  - `GetComponent<T>() ?? AddComponent<T>()` never adds the component in Unity, because a missing component isn't a true null. This left the pause menu stuck on screen. It is replaced everywhere.
  - Event fields are now initialized, so the builder can wire cutscene events.
  - Room 3 originally spawned under a floating demo camera; the spawn is now set on the courtyard steps.
  - The hint line was moved up so it no longer overlaps the size HUD.

### Step 19: One continuous journey (start scene, transitions, pause)
- **Play always starts at the Title.** `Systems/Editor/PlayFromTitle.cs` sets the editor's play-mode start scene to `Scenes/Game/Title.unity`, whatever scene is open. To test a single room, untick **Tools > Shrink & Grow > Play From Title**.
- **How the rooms connect.** In the story, the Shadow is always one room ahead and Clara follows its trail through time. The game now shows that on screen:
  1. **Clearing a room:** after the outro, the Shadow appears, walks into the exit portal and vanishes (`Flow/ShadowGlimpse.cs`). The hint says to follow it.
  2. **Entering the portal:** a portal-white flash, then a journey card on black while the next room loads (`Game.Journey`).
  3. **Arriving:** Clara drops out of a portal burst with a whoosh and a camera bump (`RoomDirector.Arrive`). Then come the room's title card and intro.

| Into | Journey card |
|---|---|
| Home | "It began on an ordinary night." |
| Room 1 | "Clara steps through the tear after the Shadow. Year 2149." |
| Room 2 | "The Shadow is always one step ahead... Sixty-six million years ago." |
| Room 3 | "Every jump costs her a memory... London, 1889." |
| Room 4 | "The last portal doesn't lead to a time at all. It leads to a memory." |
| Ending | "She breaks the device. Time folds back on itself." |

- **Continue:** the furthest room reached is saved. The title shows **Continue (room name)** above New Game. Finishing the game clears the save.
- **Pause screen** (Esc / Start): Paused, the current room's name, Resume / Restart room / Quit to title, and the controls for the current device.
- The HUD hides during cutscenes.
- Cutscene cameras pull in front of any wall between them and the subject.
- **Tested in play mode:**
  - Pressing Play with Room 2 open starts at the Title.
  - Title → Home → Room 1 (white flash and journey card) → arrival portal.
  - Room 1: vent, then Warden-7, then the Shadow glimpse; through the exit into Room 2.
  - Progress saved; the pause screen shows; the cards into Room 4 and the Ending show.

### Step 20: Play-test fixes (home, getting stuck small, finding the vent)
- **Home is a real home now.** It moved from the building's ground-floor lobby to the furnished flat upstairs in the Apartment Kit (living room, sofa, TV, kitchen, bedrooms). Adam plays on the rug, and the size device glows on Clara's workbench (the computer desk). Warm lamps were added. The Title and Ending use the same flat.
- **No more getting stuck small.**
  - Growing needs room, and small Clara often stands against a wall or under a shelf.
  - Pressing grow now steps her to the nearest clear spot within about 1.5 m and grows there.
  - If there's no space nearby, a hint says "No room to grow here. Step out into the open first."
  - The headroom check is a little more forgiving.
- **Safe spawns.** The builder never starts Clara under a container or shelf. Room 1's spawn was under one, so she couldn't grow at the start.
- **Objective marker.** A small orange diamond with a distance ("7 m") marks the current goal: the vent, Adam, the workbench, the nearest boss weak point, the thief, then the exit portal. Off screen it sits on the edge and points the way. It hides during cutscenes and once you arrive.
- **Creator layout.** The text moved further from the left edge.
- **Tested in play mode:**
  - Shrink, then grow at the Room 1 spawn, inside the vent, and pressed against a wall (stepped out 0.35 m and grew); Big works too.
  - The marker points to the vent in Room 1 and to Adam, then the workbench, in Home.

### Step 21: New Clara and Adam, clothes customization, crawling
- **New characters.**
  - Clara is now `Woman_01` (cropped jacket, top, cargo pants, trainers).
  - Adam is the new Mixamo-rigged boy (open jacket, tee, jeans, trainers). His idle, walk, run and sitting clips were imported as humanoid.
- **Rigging Woman_01** (`Systems/Editor/CharacterRigger.cs`, menu **Tools > Shrink & Grow > Rig New Characters**).
  - The sculpt had no skeleton and 590k vertices.
  - It's simplified to 50k vertices, lined up with the old Ch22 Clara (same T-pose, best of 4 facings, 1.8% fit error), and given that rig's skin weights.
  - Weights come from the nearest 8 template vertices and are never taken across left/right limbs.
  - The result plays every existing humanoid animation.
- **Garment parts.** Both models are split into Skin / Hair / Jacket / Top / Pants / Shoes materials by bone and position.
- **Customizer:** skin tone, hair colour, jacket, top, pants, shoes and glasses. The choices apply to Clara everywhere: Title, gameplay, cutscenes and the Shadow.
- **Supplied clothing FBXs** (jacket, pants, t-shirts) are imported under `Characters/Source/Clothes`. They are unrigged meshes in a different pose, so they can't be worn yet. The clothes sculpted onto Woman_01 are what the customizer recolours.
- **Crawling.**
  - Press **C / Left Ctrl** (B on Xbox, ○ on PlayStation) to crawl. Clara also drops into a crawl automatically when walking into a low opening, and stands back up once there's headroom.
  - While crawling: a lower collision capsule, 42% speed, no sprint, and jump means stand up. If there's no room, a hint says "Not enough room to stand up here."
  - `Player/CrawlPose.cs` is a procedural hands-and-knees pose that works on any humanoid rig. Hips drop to knee height, the torso tips forward, the head stays up, and arms and legs swing in a diagonal gait.
  - Room 1's vent is now a crawl-height duct (0.95 m opening), and crawling inside counts. Room 3's mouse-hole is still shrink-only.
- **Title and creator text** sit further in from the left edge.
- **Tested in play mode:** Title margin; creator options; Home with both new characters animating; crawl pose in Room 1; zones, prompts and hints.

### Step 22: Health, a fair Warden-7 fight, reachable nodes, Clara's arms, Adam as supplied
- **Health** (`Player/PlayerHealth.cs`).
  - Clara has 5 hearts, shown on the HUD above the energy cells.
  - A hit costs a heart, knocks her back and makes her flicker, invulnerable, for 1.3 s.
  - Hearts slowly regenerate after 7 s without damage.
  - At zero she's knocked down and gets up at the start of the current objective. Boss progress is kept.
  - Bosses used to only steal an energy cell, so a hit seemed to do nothing.
- **Dodgeable shots** (`Boss.cs`).
  - Warden-7's orb now charges for 0.9 s under the drone, then flies in a straight line at where Clara was. It no longer homes in.
  - Walls and furniture stop it. Sidestep it, or duck under it by crawling or shrinking.
- **Nodes you can reach and break.**
  - Unity's cylinder primitive carries a capsule collider. Flattened into a floor pad, it became an invisible 1.2 m ball, so Clara couldn't stand on a node.
  - `BuildKit.Prim` now gives cylinders a convex mesh collider that matches the visible shape.
  - Room 1's arena, its 3 power nodes and its exit portal were partly placed on the backdrop ground plane outside the lab's walls. They're now chosen only from the lab's own floor.
  - A node breaks if Clara jumps onto it at any size, or presses Interact next to it.
- **Room 1 story.**
  - The vent holds the lab's power switch.
  - Flipping it wakes Warden-7.
  - The hint explains how to dodge and how to break the nodes.
- **Clara's arms** (`Player/ArmSpace.cs`).
  - Woman_01 is a static sculpt (her T-pose has no skeleton), bound to the old Ch22 skeleton. The shared animations were made for a slimmer body, so her hanging arms sank into her padded jacket.
  - The rigger now moves the upper-arm joints out to her real shoulders.
  - ArmSpace swings hanging arms a few degrees outward after the animation runs.
- **Adam** is used as supplied, without the added scarf. The story lines now mention his blue jacket.
  - His download has texture coordinates but no texture image, so the face paint and print details aren't in the files.
- **Tested in play mode:**
  - Shots cost hearts when Clara stands in the open.
  - Clara stands on a node pad (y 0.01) and smashing a node by landing works.
  - All 3 nodes and the exit are on the lab floor.
  - Clara's arms hang clear of her jacket.

### Step 23: Clara as supplied (Ch22), simpler customization, vents you can enter, HUD margin
- **Clara is the Ch22 model exactly as supplied** (`Ch22_nonPBR.fbx`, the same file as `Characters/Clara/Clara_Ch22.fbx`).
  - Her textures were embedded in the FBX and had never been extracted, so before this she rendered with flat colours and a blank face.
  - They're now in `Characters/Clara/Textures`: diffuse, normal, gloss and specular maps for her body and her hair.
  - Her materials (`Characters/Clara/Materials`) use them, and the hair uses alpha-clip.
  - The Woman_01 swap, the arm refit and the added glasses are no longer used.
- **Customization:** Skin tone, Hair colour, Shirt, Pants.
  - Each choice is a gentle tint on her own textures (per renderer: Ch22_Body, Ch22_Hair/Eyelashes, Ch22_Shirt, Ch22_Pants). Her face, eyes and clothing detail are never replaced.
  - Option 1 of every choice is her original look.
  - The save key moved to `Clara.Appearance.v2`, so old saved colours don't carry over.
- **Vents.**
  - Root cause: CharacterController step height doesn't scale with the transform, so a shrunken Clara stepped up by her full-size 0.35 m and bumped the top of the opening. `PlayerController` now scales step offset with her size.
  - Room 3's mouse-hole is 0.7 m tall: Small Clara (~0.52 m) fits standing; Normal doesn't.
  - Every vent has its own smooth floor.
  - The switch zone now covers the whole inside up to the opening.
  - Tinies no longer spawn in or around vents.
- **HUD** sits 230 px in from the left edge (matching the title page). The hint line moved up so it doesn't overlap.
- **Tested in play mode:**
  - Small Clara walks into the Room 3 vent, completes it, and the thief chase starts.
  - Crawling into it works too.
  - Clara shows her real face and clothes in the creator and in Home.

### Step 24: The little boy as Adam, a thief who stays on the ground, live cutscene framing, harder bosses
- **Adam is the RigModels "little boy"** (`Characters/Source/LittleBoy`, licence: free for personal/student use).
  - He's a static OBJ, so `CharacterRigger.RigLittleBoy` (menu **Tools > Shrink & Grow > Rig Little Boy (Adam)**) keeps every vertex, UV and material part as supplied: cloth, eyes, hair, face, mouth, with his own textures.
  - He's lined up with the Mixamo boy (best of 4 facings, 2.5% fit error) and given that rig's skin weights, so he plays all the humanoid animations.
  - The story lines mention his overalls.
- **Thief chase (Room 3).**
  - Each step used to snap the thief onto whatever surface was below him, so he "climbed" walls and furniture.
  - He now only steps where the floor is within 18 cm of his feet and nothing blocks him at knee height. He steers around obstacles, and if he's boxed in he picks another hiding spot.
  - His 5 hiding spots are on his own ground level.
- **Cutscene camera.**
  - Clara's shots used to be fixed spots placed at the room start and aimed at chest height. Once she'd moved, they framed empty floor or her chest.
  - Any beat where Clara speaks (or a "Shot_Clara" shot) is now framed live: a medium close-up from the front-side at eye level, looking at her face. It tries several angles to find one with no wall in the way.
- **Harder puzzles.**
  - Warden-7: 4 nodes, attacks every 2.6 s.
  - Ripjaw: 4 trees, attacks every 3.3 s.
  - The Shadow: 4 towers, attacks every 3.6 s.
  - Every boss attacks 18% faster and moves 12% faster after each weak point.
  - The thief must be tagged 4 times and gets 12% faster each time.
  - Room 2's Big pressure plate must be held for 2 s.
- **Tested in play mode:**
  - The boy rigs and walks with his own face and clothes.
  - The thief stays at 0.10–0.16 m for the whole chase.
  - Clara's lines are framed on her face.

## Step 25: A dinosaur boss for the jungle, and cutscenes that show who Clara is talking to

- **Dinosaur boss (Room 2).**
  - Imported the free "PBR Animated Dinosaurs" pack (Ferocious Industries, Asset Store 256019). Only the Pachycephalosaurus is committed; the Stegosaurus and Raptor stay local to keep the repo small.
  - `DinoKit` (editor) places the dinosaur, converts its materials to URP, scales it to about 3.6 m, and builds `Dino_Boss.controller` from the pack's own clips: Idle, Walk, Run, Headbutt, Roar, HurtHigh, KnockedOut.
  - It replaces the primitive Ripjaw and is named SKULLCRUSHER. If the pack is missing, the builder falls back to Ripjaw.
  - New attack: it roars (the warning), locks onto Clara, then charges in a straight line. Sidestepping the charge avoids it. After a charge it is winded for a moment, which is the time to run for a dead tree.
  - The Boss script drives the Animator: "Speed" from movement, plus Attack / Roar / Hurt / Die triggers. On the last tree it plays its knock-out animation instead of shrinking away.
- **Cutscenes with someone to talk to.**
  - Story beats can name a subject. Narration beats frame the subject (sized to how big it is). Clara's lines become a two-shot of her and the subject.
  - Room 3: the thief is brought a few metres in front of Clara for the intro and the reveal, so she is visibly talking to him.
  - Room 2: the dinosaur intro and outro frame the dinosaur itself, seen from Clara's side.
  - Live shots push the camera's near clip out a little, so a fern or a pickup right at the lens no longer blocks the view.
- **Tested in play mode:**
  - The dinosaur roars, charges and animates; its health bar shows.
  - The Room 3 intro shows the thief, then Clara and the thief together.

## Step 26: Home acted out, a harder lab, and a tool earned in every room

- **Home.**
  - Adam looks at Clara (a head turn on top of his animation) and follows her around the flat. His "watch my robot" spot stays on the rug.
  - The abduction plays on screen, paced to the lines: a tear opens, the Shadow steps out, Clara and Adam turn to it, it walks over, lifts Adam (he struggles) and carries him back into the tear.
  - Clara has no size device until she picks it up: shrink/grow do nothing and the HUD says NO DEVICE. The device is a glowing wrist cuff hovering over the desk (it used to sit on a shelf 2 m up). When she reaches it, it flies into her hand and stays on her left wrist in every room.
  - Auto-crawl is off in the flat (every table triggered it), and elsewhere it needs both chest and head height blocked.
- **Adam's hands.** The little boy's finger weights came from template fingers of a different size and twisted in the idle pose. His fingers now move rigidly with his hand.
- **Room 1 (the lab), harder.**
  - Laser gate near the start: four rows (jump the low one, crawl/shrink under the high one, time two sweeping ones). Touching a beam costs a heart.
  - Warden-7 hovers at 3.4 m so it stays in view, larger and lit, with a searchlight. Caught in the light at Normal/Big it fires much faster; Small hides from it.
  - The pink crystals are gone. Its 4 weak points are power pylons: at normal size, hold Interact for 2 s to overload one. The searchlight interrupts an overload, and Small Clara can't reach the panel.
  - The crash cutscene frames the wreck on the floor.
- **One tool per room, needed in the next.**
  - Room 1 reward: the Grapple Glove, an object that appears at the wreck (the marker points to it). The exit portal sits on a ledge only the grapple reaches. The grapple pulls Clara along a fixed arc, so beams overhead can't snag her.
  - Room 2: the pressure plate is on a rock pillar (grapple up, then grow). Reward: the Chrono-Amber, which freezes a moving thing for 5 s.
  - Room 3: the thief is too fast to catch, so freeze him, then tag him. Reward: Adam's toy robot (a keepsake).
  - Room 4: the Shadow can be frozen. The towers are toy blocks that topple; Room 2's weak points are real dead trees that fall.
  - Tools show on Clara (the glove on her right hand, the amber at her belt) and on the HUD (name, button, READY when aimed at something usable).
- **Subtitles** sit higher and narrower, so two-line captions clear the letterbox bar.
- **Tested in play mode:** Adam follows; device pickup and wrist cuff; abduction shots; Room 1 vent, pylons, reward pickup, grapple onto the ledge and through the portal into Room 2.

## Step 27: No grapple; Room 1 goes outside

- **Grapple Glove removed.** It never handled well in the cramped lab. The game now ignores it if a room still lists it. Room 2's pressure plate is back on the ground.
- **Room 1's reward is the Stasis Beam** (the freeze tool, renamed; it used to be Room 2's Chrono-Amber). When Warden-7 falls, its emitter drops by the wreck; pick it up.
- **The airlock.** Picking it up unlocks a sliding door in the lab's outer wall. The builder finds a wall with open ground behind it. Walking through fades out and puts Clara outside.
- **The yard puzzle outside.**
  - A walled yard. Its only gap has a laser fence: five rows sweeping fast and out of step, too quick to run through. Freeze it with the Stasis Beam, then walk through.
  - Inside, with room to grow at last: stand Big on the heavy plate to drop the shutter of the cage holding the exit portal.
- **Room 2's reward** is now one of Adam's sneakers, a keepsake.
- **Warden-7's shots** pass through lab clutter (they used to fizzle on struts and tables). Only the floor stops them, and they're a bit faster. Dodge or hide Small.
- **Continue** is always on the title screen. It resumes the room you were last in, or starts at Home with no save. New Game clears the save.

## Step 28: No tools at all, a real door, a dangerous jungle

- **Stasis Beam removed** (players found aiming tools frustrating). Rewards are plain objects you pick up:
  - Room 1: Warden-7's keycard, which unlocks the lab door.
  - Room 2: Adam's sneaker.
  - Room 3: his toy robot, which drops at Clara's feet.
- **Room 1's way out is the lab's own door** (`door_3` on the east wall). It's red until you have the keycard, then its panels slide open and you walk out into the yard. No fade, no cutscene.
- **The yard's laser fence** is timed: jump the low beam, crawl under the high one, time the two sweepers.
- **Warden-7.**
  - It crashes onto open floor in the middle of its arena (not into furniture), and the keycard drops within reach.
  - The crash is filmed from a wide shot, and cutscene cameras never sit below the floor.
  - The boss bar is shorter and starts full (sized by width; the old Image fill needed a sprite).
- **Room 2 is harder.**
  - Skullcrusher hurts Big Clara too, and follows her out of its clearing over uneven ground.
  - It moves and charges faster.
  - It walks forwards now (its model was turned 180° inside the steered parent).
  - A raptor pack, from the PBR Velociraptor pack: one guards the plate and three join the fight. They crouch (the tell), lunge, bite, then circle facing where they move.
- **Room 3** is back in the courtyard, renamed "The Stopped Courtyard". Adam starts well away from the hatch box and never hides near it.
- **Energy cores removed.** The size device refills on its own.
- **Falling out of the world** puts Clara back at the last checkpoint.

## Step 29: The fort's castle, keycard and TV; a longer jungle

- **Raptors face forward.** Their model is authored head-to-−Z. All 7 are turned 180° inside their steered root (head·forward = 1.00 for each).
- **The jungle is longer and harder.** Four stages instead of two:
  1. A Big plate with a raptor guarding it.
  2. A hollow log raptor nest: crawl or shrink inside, which wakes two raptors.
  3. A sunken stone: hold it down Big for 6 seconds while the pack attacks.
  4. Skullcrusher, now with 5 trees, faster and attacking more often, plus a 3-raptor pack.
  The outro now finds Adam's sneaker.
- **Fort gate (`KeypadLock`).**
  - A cardboard castle wall now spans the whole fort, with a door. A keypad panel is mounted flat on the wall beside the door, with a card reader.
  - The keypad stays dead until Clara swipes **Warden-7's keycard** from Room 1. The swipe also switches on **Adam's TV**.
  - The TV flashes a 4-digit password with decoys mixed in; only the **blue** numbers count. A wrong code buzzes and the TV scrambles a new password.
  - Input: number keys, mouse, or gamepad (stick plus A).
- **The Shadow.**
  - Its shockwave is now a LineRenderer ring raycast onto the floor, so it follows every bump instead of slicing through raised mattresses.
  - In the second half of the fight it double-slams and throws shadow orbs.
  - **Adam's toy robot** (`ShadowToy`, the Use key) makes it reel back, stunned for 4 seconds, with an 8-second recharge.
  - In the reveal, the robot brings the Shadow back to Clara.
- **Fort camera.** Clutter is on the CameraIgnore layer, and cutscene shots are pulled wider.
- **Credits:** "Story, design & direction: Lana and Siraj".

## Step 30: Jungle solvable again; pylons only fall to the overload

- **Hollow log fixed.**
  - The problem: it had landed on a slope with two scenery boulders inside its far end, leaving about 30 cm of headroom, so the nest couldn't be reached.
  - The builder now searches nearby for flat ground (under 0.3 m of height difference along the log), avoids obstacles, and clears any small rock still poking in.
  - It lays a level bark floor (1.1 m of headroom), and the nest counts anywhere in the back half of the log.
  - Play-tested: crawl in shrunk → nest done → hold the stone Big for 6 s → done → Skullcrusher begins.
- **Room 1 pylons.**
  - Overload-only nodes (`holdToSmash > 0`) now ignore landings. Before, any hop at any size broke every pylon in range.
  - Only the nearest unbroken pylon responds to a hold, so one hold never breaks two.

## Step 31: Continue saves again; pylons are winnable

- **Continue never updated.** In `Game.LoadRoutine`, the save line had ended up inside a `//` comment, so the room index was never written. Worse, the comment made the `if` swallow the next line. Fixed, and verified that loading Room 1 saves progress 2.
- **Pylons and F.** Warden-7's searchlight chased Clara at 3.4 m/s and sat on her the whole time (8/8 samples), and being spotted silently resets the overload. So F seemed to do nothing. Until now this was hidden by the jump exploit removed in Step 30.
  - Shrinking now makes the light *lose* her: it sweeps random spots away from her, and keeps searching for 3.5 s after she grows back. Measured: about 4 s free, enough for the 2 s overload.
  - Pressing F while in the light now explains what to do.

## Step 32: Jungle stone and log fixes

- **Sleeping raptor on the sunken stone.** The stone could land on the edge of Skullcrusher's clearing, right where a pack raptor sleeps until the boss fight. Now:
  - The stone is chosen from open ground at least 14 m from the clearing (it ended up 21 m away), and away from the log and the plate.
  - Pack raptors spawn at least 8 m from the stone. The only raptor near it is the one that attacks while you hold it.
- **The hollow log was hard to enter.**
  - The level floor made a lip of up to about 0.4 m, and Small Clara's step is about 0.11 m. The floor is removed, since the site is flat to within 0.3 m anyway.
  - The solid end discs, which looked closed, are replaced with open cut-wood frames, and there's a warm light at each opening.
  - Tested: Small Clara walks in from the ground (nest done), and crawling at normal size passes all the way through.

## Step 33: Our own music

Five tracks from the team, in `Assets/_Game/Audio/Music`, imported as streamed Vorbis:

| Track | Plays in |
|---|---|
| Futuristic music | Room 1: The Lab |
| Jungle music | Room 2: The Jungle (the stone hold and the boss keep the chase track) |
| Courtyard music | Room 3: The Stopped Courtyard (the thief chase keeps the chase track) |
| Fort music | Room 4: The Pillow Fort (the Shadow fight keeps its minor-key track; the fort music returns after) |
| Lullaby | The time rewind: it starts on "She chooses it." (a new `EndingMusic.Play` cue on the reveal's last beat) and carries on into the Ending scene without restarting |

`EndingMusic` can now start on cue as well as on Start. Tested: the fort track plays → the cue swaps to the lullaby → after loading the Ending it is the same playthrough (7.5 s → 30.3 s), not a restart.

## Step 34: Main theme on the title; music cuts between rooms

- **Main music** (`Music_Title_Main`) plays only on the title screen. It loops quietly (volume 0.22) and isn't used anywhere else in the game.
- **Room music starts at once and fades in.**
  - `RoomDirector` starts its track on the first frame, fading in over 6 s (measured 0.14 → 0.39 → 0.45).
  - Leaving a scene calls `Game.StopMusicNow()` at the start of `LoadRoutine`, so the old music cuts immediately instead of crossfading.
  - Loading the Ending is the exception: the lullaby from the time rewind carries on.
- `Game.PlayMusic` gained a `loop` flag. Interrupted crossfades are stopped cleanly.

## Step 35: Main theme for the title and Home

- Home (the first scene) now uses `Music_Title_Main` at volume 0.22, replacing the old fort lullaby.
- Going from the title to Home doesn't cut the music, so the main theme simply carries on (tested 6.7 s → 34.3 s, same play-through).
- Leaving Home cuts it immediately, as with every other room.

## Step 36: Size-change edges, new credits, quieter effects, only the team's music, fairer stone

- **Black edges on shrink and grow.** `SizeFeedback` adds a black vignette volume (priority 53, intensity 0.68). It creeps in over 0.5 s on every size change, then eases out over 1.9 s. It has to be strong to show over each room's own 0.25 look vignette.
- **Credits** (`Credits.RollRoutine`):
  1. The scene slowly darkens to black.
  2. THE END fades in and out.
  3. "Done by:\nLana and Siraj" floats up from the bottom like a credit roll (hold Jump to speed it up).
  4. Back to the title.
  The text is a code constant, because an earlier rebuild had saved an older wording into the Ending scene.
- **Sound effects lowered.** `AudioListener.volume = 0.45` lowers every effect. The two music sources set `ignoreListenerVolume`, so the music level is unchanged.
- **Only the team's music.**
  - The 9 tracks `AudioSynth` generated are deleted and no longer generated.
  - Every room plays its own track throughout: `objectiveMusic` is empty everywhere, so there are no boss-fight swaps. That swap is what cut Room 1's Futuristic track after the switch, and why the jungle mostly played the chase track.
  - Scene music now: Title/Home → Main, Room 1 → Futuristic, Room 2 → Jungle, Room 3 → Courtyard, Room 4 → Fort, rewind + Ending → Lullaby.
- **Sunken stone fairness.**
  - The raptor pack takes turns: after any lunge, none may lunge for 4 s (`RaptorHunter.PackGap`).
  - Each raptor waits 1.6× longer between lunges while Clara is Big.
  - The stone keeps hold progress when you're knocked off (`SizeZone.keepProgress`; it drains at half speed), and shows a "Holding... Ns left" countdown. The stone zone is slightly bigger.

## Step 37: Fort ending staged properly; the "go small" nook removed

- **Removed** the reading-nook objective (shrink and crawl in). Room 4 is now: castle gate, then the Shadow. The reveal plays straight after the fight.
- **`RevealStage`** (new) runs on the reveal's beats:
  - **First beat:** Clara is forced to Normal size and placed facing the Shadow. The Shadow figure is scaled to exactly her height (measured 1.69 m each) and starts with its back turned. Both are snapped to the real floor (the fort's mattress sits above its base).
  - **"It turns":** the Shadow turns to face her (direction check 1.00 both ways).
  - **Adam speaks:** he appears beside them, at a normal child's size instead of 0.22 scale, on the floor and facing Clara. The old tiny Adam spawned under the mattress, which is why the camera couldn't see him.
- **New reveal shots** built around the staging spots: both in profile, over Clara's shoulder, over the Shadow's shoulder, and on Adam. Lines that mentioned "tiny" Adam were reworded.

## Step 38: Asset credits and AI disclosure in the end credits

- After THE END, the roll now shows "Done by: Lana and Siraj", then **External assets** (only the packs the 7 scenes actually depend on, checked with `AssetDatabase.GetDependencies`), then **How AI was used**, then "Thank you for playing."
- The roll measures its own text height, so it always scrolls fully off the top before returning to the title. Speed is 110 (hold Jump to go faster).
- Removed the old unused `text` field from `Credits`.
