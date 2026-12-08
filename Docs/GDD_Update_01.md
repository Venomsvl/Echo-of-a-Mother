# GDD Update 1 (8 Dec)

Applies on top of the original Game Design Document. The heroine is **Clara** (renamed from Layla).

## 1. Room 4 puzzle: Adam's game on the TV

Comes right after the 15 s approach and before the Shadow fight. Target time: **1 minute**.

**Story.** The heart of the fort is locked. The only thing powered on is an old TV running "Robo & Mom", a 2D pixel game Adam made: a tiny pixel robot in a red scarf trying to reach a pixel mom. Winning the game starts the boss fight.

**Setup.**
- At Clara's scale, a giant game controller lies on the floor like a platform.
- It has three huge buttons several metres apart: LEFT, RIGHT and JUMP.
- A thick controller cable runs from it to the TV and works as a grapple path.

**How it plays (all three tools):**
- The buttons are too heavy for Small or Normal Clara. She must **grow** and stomp a button to send that input to the pixel robot.
- To move and jump at the same time, she **freezes** a pressed arrow button with the Chrono-Amber so it stays held for 5 s, then **shrinks** and **grapples** along the cable to reach JUMP in time.
- Three short screens:
  1. Walk right to a gap (one arrow press).
  2. Jump the gap (frozen arrow plus jump).
  3. Climb two platforms to the pixel mom (two freezes in a row).

**Payoff cutscene (about 15 s).**
1. The robot reaches the pixel mom. She turns into a giant black shape and the game glitches.
2. The TV cuts to grainy security footage of the lab on the kidnapping night: a figure in a **lab coat** carries Adam into the portal, its face hidden by static.
3. The static pours out of the screen and forms the Shadow. Phase 1 of the boss fight begins.

This is the biggest clue before the reveal: players see the lab coat but not the face. Note: Clara's lab coat is one of the customization options, so the figure on the tape copies whatever the player chose.

**Technical.**
- The mini-game is a small separate 2D setup rendered to the TV screen through a Render Texture.
- Each giant button is a trigger zone that only registers a press when the player is Big. It sends Left, Right or Jump to the mini-game.
- A frozen button stays pressed for the freeze duration (5 s).

## 2. Full controller support (Xbox, PS4, PS5)

- Unity Input System with a **Keyboard&Mouse** scheme and a **Gamepad** scheme. Gamepad covers Xbox, PS4 DualShock 4 and PS5 DualSense over USB or Bluetooth.
- On-screen button prompts switch automatically between Xbox letters and PlayStation shapes, based on the last device used.
- Rumble on grow, on landing as Big, and on boss hits.
- Every menu is fully navigable with the D-pad or stick; no mouse needed.

| Action | Keyboard/Mouse | Xbox | PlayStation |
|---|---|---|---|
| Move | WASD | Left stick | Left stick |
| Look | Mouse | Right stick | Right stick |
| Jump | Space | A | Cross |
| Shrink | Q | LB | L1 |
| Grow | E | RB | R1 |
| Use tool (grapple/freeze) | Left click | RT | R2 |
| Switch tool | Mouse wheel | Y | Triangle |
| Interact/push | F | X | Square |
| Pause | Esc | Menu | Options |

Sprint (from the foundation build) stays on Left Shift / left stick click.

## 3. Timing (game stays about 10 minutes)

| Part | Time |
|---|---|
| Opening cutscene | 0:30 |
| Room 1: Future city lab | 1:30 |
| Room 2: Prehistoric jungle | 1:30 (was 2:00) |
| Room 3: Victorian clocktower | 1:30 (was 2:00) |
| Portal transitions and toy-robot scene | 0:35 |
| Room 4 approach (0:15) and TV puzzle (1:00) | 1:15 |
| Shadow fight | 1:15 |
| Reveal, Adam flashback, ending | 1:50 |
| **Total** | **about 10:00** |

Room 4 total: 4:30, including the TV puzzle, the Shadow fight, the reveal and the flashback.
