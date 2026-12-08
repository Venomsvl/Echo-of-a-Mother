# Echo of a Mother: Production Plan

Companion to the Game Design Document (GDD). This file records the decisions made while building, so the lead and the partner always work from the same facts.

## Name change

The heroine is now **Dr. Clara Wren** (was Dr. Layla Nour). A wren is one of the smallest songbirds, which fits a hero who shrinks. Her son keeps the name **Adam**.

Every line of dialogue, UI text and file name uses the new name. Use "Clara" in prompts and scripts.

## Player customization

Players customize Clara on the title screen before the opening cutscene:

- skin tone
- hairstyle and hair colour
- outfit colour (lab coat on or off)
- glasses on or off

The choice is saved and used everywhere Clara appears: gameplay, cutscenes, and the **Shadow**. The Shadow uses Clara's customized silhouette and hairstyle in dark material. When the figure in the reading nook turns around, it has the face the player built. This makes the reveal personal.

Implementation: `Assets/_Game/Systems/Character/` holds a `CharacterProfile` (ScriptableObject plus a saved JSON copy) and a `CharacterAppearance` component that applies it to a modular character rig.

## Unity packages

| Package | Why we need it | Status |
|---|---|---|
| Universal RP 17.4 | Rendering, post-processing, Shader Graph | Installed |
| Input System 1.20 | Keyboard, mouse and gamepad controls from the GDD | Installed |
| Cinemachine 3.1.8 | Follow camera, size-based camera distance, cutscene cameras | Installed |
| Timeline | All six cutscenes | Installed |
| ProBuilder 6.1.4 | Greybox for every room (GDD art rule) | Installed |
| AI Navigation 2.0.17 | Tinies, the Thief, Ripjaw and Warden-7 pathfinding | Installed |
| Splines 2.9.2 | Grapple line, fairy-light strings, Tiny escape routes | Installed |
| Animation Rigging | Clara holding the toy robot, looking at targets | Installed |
| Recorder 5.1.8 | Capturing trailer and pitch footage | Installed |

Every package and asset is free. No paid tiers are used.
| Unity Pipeline | Lets Claude drive the Editor through the Unity CLI | Installed |

## Free assets (CC0: free to use, no credit required)

All art comes from two low-poly sources so the style stays consistent (GDD art rule):

| Source | Packs | Used for |
|---|---|---|
| Quaternius | Ultimate Modular Women / Men, Universal Animation Library | Clara (customizable), Adam, the Shadow, animations |
| Quaternius | Animated Dinosaurs, Ultimate Nature | Ripjaw, Room 2 jungle |
| Quaternius | Sci-Fi Essentials, Mech / robots | Room 1 lab, Warden-7, toy robot |
| Kenney | Prototype Textures | Greybox materials |
| Kenney | Furniture Kit, Toy Car / Mini kits | Room 4 pillow fort, epilogue home |
| Kenney | UI Pack, Interface Sounds, Impact Sounds, Sci-Fi Sounds | Menus, size-change sounds, feedback |
| Kenney | Particle Pack | Dust, sparks, spores, ash |

Music: the lullaby is composed for this game (simple piano melody, rendered per room: synth, drums, music box, minor-key strings). Any outside track must be CC0 or CC-BY with credit in the end credits. **Check the competition's asset-licence rules before submission** (open question in the GDD).

## Project structure (from the GDD "working together" rules)

```
Assets/_Game/
  Systems/        lead only: player, size device, tools, Tinies, bosses, game flow
  Environment/    partner only: room art, props, lighting assets
  Audio/          partner finds and places; lead triggers from gameplay
  Scenes/         RoomXX_Env (partner) + RoomXX_Gameplay (lead), loaded together
  Prefabs/  Materials/  Settings/  Meshes/
Docs/             this plan
```

Scenes per room: `Room01_Env` and `Room01_Gameplay`, through `Room04_Env` and `Room04_Gameplay`, plus `Boot`, `Title`, `Cutscene_Opening` and `Epilogue`.

Tag `PuzzleCritical` plus orange material: never moved or resized during the art pass.

Size rules: Small-only gaps 0.6 m, Big-only ledges 2.5 m, Big cannot pass doors under 3 m.

## Build order (deadline Wed 9 Dec)

Polish comes from finishing a smaller game well, so this follows the GDD's own cut order from the start.

1. **Core feel**: Clara controller, shrink and grow (0.25 s tween with overshoot, camera, sounds), energy cells, Cinemachine camera.
2. **Puzzle kit**: vent, laser grid, pressure plate, pushable block, grapple anchor, freezable object, portal, energy core.
3. **Room 1** fully playable with the Warden-7 boss, then **Room 4** (the twist is the reason judges remember the game).
4. **Room 3** and the Thief boss, then **Room 2** (2-hit bosses if time is short).
5. **Story**: opening, reveal, Adam flashback, ending, epilogue in Timeline.
6. **Polish**: title screen with character creator, pause menu, credits, audio pass, playtests, final build.

Never cut: the red-scarf Tiny, the Room 3 boss, the reveal, the Adam flashback and the ending.

## Existing scenes

- `Room02_PillowFort` is the starting point for **Room 4: the pillow fort**. It already has blanket walls, cushion towers and a soft, rounded look.
- `Room01_Bedroom` becomes the **epilogue home** (morning version) and the opening cutscene set (night version).
- The temporary robot player is replaced by Clara.
