# Earwitness

A short first-person sound-guessing game made in Unity 2022.3.62f3.

## Team

| Full name | Student number | GitHub username | Tasks |
|---|---|---|---|
| Senanur Karaca | 2504040206 | [karacasena](https://github.com/karacasena) | Everything: game design, sound recording, sound design, implementation (with AI assistance, see Credits) |

## Gameplay video


Uploading earwitness_gameplay.mp4…



https://github.com/user-attachments/assets/b9552341-db80-4a8b-8da4-5b3587166bca


[![Gameplay video: click to download](Video/thumbnail.jpg)](https://github.com/karacasena/Earwitness/raw/main/Video/earwitness_gameplay.mp4)

**▶ [Download the gameplay video (2:39, 9 MB)](https://github.com/karacasena/Earwitness/raw/main/Video/earwitness_gameplay.mp4)** | [1080p version (21 MB)](https://github.com/karacasena/Earwitness/raw/main/Video/earwitness_gameplay_1080p.mp4)

GitHub does not play videos of this size on the file page, so the links download them. Both files are in the `Video/` folder.

## How to play

Open `Assets/Scenes/Earwitness.unity` and press Play.

| Key | Action |
|---|---|
| WASD or arrow keys / mouse | Move / look |
| E | Play the tape, or listen to an object |
| F | Choose the object that made the sound |
| Esc | Release the mouse |

## Mini GDD

- **Idea:** You are locked in a dark house. A tape recorder plays sounds, and you must search the rooms for the object that made each one.
- **Goal:** Five correct guesses open the door. Walk out to win. Three mistakes end the game.
- **Rooms:** Living room (tape, book, clock, bell, keys, telephone), kitchen (glass, pan), bathroom (rubber duck, tap), bedroom (drawer, music box).
- **Replay value:** The five answers are picked at random from eleven objects in every game.
- **Difficulty:** Each round changes the tape sound:
  1. normal
  2. a half-second fragment only
  3. half speed
  4. muffled (1000 Hz low-pass filter)
  5. reversed
- **Mood:** Night, rain, dim lamps. Every mistake makes the house darker and the heartbeat faster.

## Sound design

- **Silence and dynamics:** Music and room tone drop while the tape plays, so the player has to listen. The music stops when the door opens.
- **Layers:** room tone (2D) + music (2D) + a 3D sound for each area: rain and clock in the living room, fridge in the kitchen, dripping tap in the bathroom. The bedroom is left quiet on purpose.
- **Occlusion:** A wall between the player and the rain, clock, fridge or dripping tap makes that sound quieter and muffled (`SoundOcclusion`).
- **Surfaces:** Footsteps change with the floor: wood, tile or carpet (`FloorSurface`).
- **Variation:** Footsteps use 4 clips per surface with random pitch and volume, never the same clip twice in a row. The can uses 3 clips, random pitch, and volume based on impact speed.
- **Mixer:** Master > Music, Ambience, SFX, Foley, UI. Every AudioSource is routed to a group.

### Trigger types

| Trigger | Example | Script |
|---|---|---|
| UI hover / click | Menu buttons | `UIButtonSound` |
| Key press / interaction | Tape, objects | `PlayerController`, `SoundObject`, `TapeRecorder` |
| Movement | Footsteps, based on distance walked and floor type | `PlayerController`, `FloorSurface` |
| Distance (3D) | Clock, rain, fridge, dripping tap | AudioSource 3D settings, `SoundOcclusion` |
| Entering an area | Thunder near the window | `ThunderZone` |
| Collision | Kicking the tin can | `CollisionSound` |
| Game state | Heartbeat, door, light bulbs, win / lose | `GameManager` |

## Sound list

Source **Script** = synthesised by `Tools/generate_sounds.py`, see Credits & Licences.

| # | Sound | File | Category | Trigger | 2D/3D | Source | Status |
|---|---|---|---|---|---|---|---|
| 1 | Keys | `foley_keys_shake_01` | Foley | Key press | 3D | Own recording (Senanur Karaca) | Implemented |
| 2 | Glass | `foley_glass_tap_01` | Foley | Key press | 3D | Own recording (Senanur Karaca) | Implemented |
| 3 | Drawer | `foley_drawer_open_01` | Foley | Key press | 3D | Script | Implemented |
| 4 | Book pages | `foley_book_page_01` | Foley | Key press | 3D | Own recording (Senanur Karaca) | Implemented |
| 5 | Footsteps on wood (4 variations) | `foley_footstep_wood_01`–`04` | Foley | Movement | 3D | Script | Implemented |
| 6 | Tin can (3 variations) | `foley_can_hit_01`–`03` | Foley | Collision | 3D | Script | Implemented |
| 7 | Clock ticking | `sfx_clock_tick_loop_01` | SFX | Distance, key press | 3D | Own recording (Senanur Karaca) | Implemented |
| 8 | Bell | `sfx_bell_ring_01` | SFX | Key press | 3D | Own recording (Senanur Karaca) | Implemented |
| 9 | Music box | `sfx_musicbox_play_01` | SFX | Key press | 3D | Script | Implemented |
| 10 | Tape button | `sfx_tape_button_01` | SFX | Key press | 3D | Script | Implemented |
| 11 | Tape hiss | `sfx_tape_hiss_loop_01` | SFX | Key press | 3D | Script | Implemented |
| 12 | Correct guess | `sfx_guess_correct_01` | SFX | Game state | 2D | Script | Implemented |
| 13 | Wrong guess | `sfx_guess_wrong_01` | SFX | Game state | 2D | Script | Implemented |
| 14 | Heartbeat | `sfx_heartbeat_loop_01` | SFX | Game state | 2D | Script | Implemented |
| 15 | Door opening | `sfx_door_open_01` | SFX | Game state | 3D | Script | Implemented |
| 16 | Thunder | `sfx_thunder_strike_01` | SFX | Entering an area | 3D | Script | Implemented |
| 17 | Light bulb | `sfx_bulb_on_01` | SFX | Game state | 3D | Script | Implemented |
| 18 | Rain at the window | `amb_rain_window_loop_01` | Ambience | Distance | 3D | Script | Implemented |
| 19 | Room tone | `amb_room_tone_loop_01` | Ambience | Always on | 2D | Script | Implemented |
| 20 | Tension music | `mus_tension_loop_01` | Music | Game state | 2D | Script | Implemented |
| 21 | Button hover | `ui_button_hover_01` | UI | UI hover | 2D | Script | Implemented |
| 22 | Button click | `ui_button_click_01` | UI | UI click | 2D | Script | Implemented |
| 23 | Win | `ui_game_win_01` | UI | Game state | 2D | Script | Implemented |
| 24 | Lose | `ui_game_lose_01` | UI | Game state | 2D | Script | Implemented |
| 25 | Footsteps on tile (4 variations) | `foley_footstep_tile_01`–`04` | Foley | Movement | 3D | Script | Implemented |
| 26 | Footsteps on carpet (4 variations) | `foley_footstep_carpet_01`–`04` | Foley | Movement | 3D | Script | Implemented |
| 27 | Pan | `foley_pan_hit_01` | Foley | Key press | 3D | Script | Implemented |
| 28 | Rubber duck | `foley_duck_squeak_01` | Foley | Key press | 3D | Own recording (Senanur Karaca) | Implemented |
| 29 | Telephone | `sfx_phone_ring_01` | SFX | Key press | 3D | Script | Implemented |
| 30 | Running tap | `sfx_tap_water_01` | SFX | Key press | 3D | Script | Implemented |
| 31 | Dripping tap | `sfx_tap_drip_loop_01` | SFX | Distance | 3D | Script | Implemented |
| 32 | Fridge | `amb_fridge_hum_loop_01` | Ambience | Distance | 3D | Script | Implemented |

## Credits & Licences

- **AI use:** The C# scripts, the scene builder and the sound synthesis script were written with Claude (Anthropic) in Claude Code.
- **Sounds marked Script:** AI tool: Claude, which wrote `Tools/generate_sounds.py`. The script builds each sound from sine waves and filtered noise. No samples were used. Task given to the AI (summary): "Build the game Earwitness, a house where the player guesses which object made the sound on a tape, and prepare all sounds that are not own recordings."
- **Own recordings (6):** keys, glass, book pages, clock, bell and rubber duck. Recorded with a phone by Senanur Karaca on 24 December 2026. The original files are in `Recordings/`. For the game they were cut, denoised, normalised to -1 dB and exported as 48 kHz, 16-bit mono WAV.
- **3D models:** Unity primitive shapes. No external assets.
