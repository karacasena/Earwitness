# Earwitness

A first-person horror puzzle in which you identify objects only by the sound they make. Made in Unity 2022.3.62f3.

## Team

| Full name | Student number | GitHub username | Tasks |
|---|---|---|---|
| Senanur Karaca | 2504040206 | [karacasena](https://github.com/karacasena) | Everything: game design, sound recording, sound design, implementation (with AI assistance, see Credits) |

## Gameplay video

https://github.com/user-attachments/assets/b9552341-db80-4a8b-8da4-5b3587166bca

If the player does not load: [download the video (2:39, 9 MB)](https://github.com/karacasena/Earwitness/raw/main/Video/earwitness_gameplay.mp4) or the [1080p version (21 MB)](https://github.com/karacasena/Earwitness/raw/main/Video/earwitness_gameplay_1080p.mp4). Both files are in the `Video/` folder.

## 1. Concept

You are locked in a dark house at night. A tape recorder plays the sound of one object in the house, and you must search the rooms and find that object by ear. Five correct guesses open the front door. Walk out to win. Three mistakes end the game.

- **Replay value:** the five answers are picked at random from eleven objects in every game.
- **Difficulty:** each round changes the tape sound: normal, a half-second fragment, half speed, muffled (1000 Hz low-pass filter), reversed.

### Rooms

| Room | Objects to guess | Room's own sound | Footsteps |
|---|---|---|---|
| Living room (tape recorder) | Book, clock, bell, keys, telephone | Rain, clock ticking | Wood |
| Kitchen | Glass, pan | Fridge hum | Tile |
| Bathroom | Rubber duck, tap | Dripping tap | Tile |
| Bedroom | Drawer, music box | None, left quiet | Carpet |

## 2. Genre & Mood

- **Genre:** horror, puzzle, exploration.
- **Mood:** dark, lonely and tense. Night, rain, dim lamps. Every mistake makes the house darker and the heartbeat faster.

## 3. Core Loop

Play the tape → Search the rooms → Listen to objects → Choose one → A bulb lights up, or the house gets darker → Next, harder tape → The door opens → Escape

## 4. Controls

Open `Assets/Scenes/Earwitness.unity` and press Play.

| Key | Action |
|---|---|
| WASD or arrow keys / mouse | Move / look |
| E | Play the tape, or listen to an object |
| F | Choose the object that made the sound |
| Esc | Release the mouse |

## 5. Scope

- **Included:** one house with four rooms, eleven objects, five rounds, a menu, and win and lose endings. One game takes about 3 minutes.
- **Not included:** enemies, combat, multiplayer, dialogue, save system, more levels.

## 6. Audio Vision

Sound is the game mechanic: the answer can only be found by listening.

**Three most important sounds**

1. **The tape:** the clue of every round. It is made at runtime from the sound of the object itself.
2. **The clock:** an own recording. It ticks from its real position on the wall, so it is both a landmark and a possible answer.
3. **The heartbeat:** starts after the first mistake and gets faster, so the player hears how close losing is.

**How sound helps gameplay:** 3D sound shows where things are, walls muffle sounds from other rooms, footsteps tell which floor you are on, and music and ambience drop while the tape plays so the player can concentrate.

### How it is built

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

## 7. Sound List

| # | Sound | File | Category | Trigger | Where / When | 2D/3D | Source | Why | Status |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Keys | `foley_keys_shake_01` | Foley | Key press | Living room table, on listening; tape | 3D | Own recording (Senanur Karaca) | Bright, busy sound: easy when normal, hard when reversed | Final |
| 2 | Glass | `foley_glass_tap_01` | Foley | Key press | Kitchen counter, on listening; tape | 3D | Own recording (Senanur Karaca) | Clear ring, close to the bell on purpose | Final |
| 3 | Drawer | `foley_drawer_open_01` | Foley | Key press | Bedroom, on listening; tape | 3D | AI: Claude (script) | Wooden slide and bang, a two-part sound | Final |
| 4 | Book pages | `foley_book_page_01` | Foley | Key press | Living room table, on listening; tape | 3D | Own recording (Senanur Karaca) | Soft, noisy sound that contrasts with the metal ones | Final |
| 5 | Footsteps on wood (4 variations) | `foley_footstep_wood_01`–`04` | Foley | Movement | Walking in the living room | 3D | AI: Claude (script) | Shows movement and the room you are in | Final |
| 6 | Tin can (3 variations) | `foley_can_hit_01`–`03` | Foley | Collision | When the player kicks the can | 3D | AI: Claude (script) | Physical reaction, small scare in the dark | Final |
| 7 | Clock ticking | `sfx_clock_tick_loop_01` | SFX | Distance, key press | Living room wall, always; on listening; tape | 3D | Own recording (Senanur Karaca) | Time pressure, and a landmark for direction | Final |
| 8 | Bell | `sfx_bell_ring_01` | SFX | Key press | Living room table, on listening; tape | 3D | Own recording (Senanur Karaca) | Long tail, easy to confuse with the glass | Final |
| 9 | Music box | `sfx_musicbox_play_01` | SFX | Key press | Bedroom, on listening; tape | 3D | AI: Claude (script) | Childlike melody that is uncanny in a dark house | Final |
| 10 | Tape button | `sfx_tape_button_01` | SFX | Key press | When the tape starts | 3D | AI: Claude (script) | Confirms the key press | Final |
| 11 | Tape hiss | `sfx_tape_hiss_loop_01` | SFX | Key press | While the tape plays | 3D | AI: Claude (script) | Makes the clue feel old and hard to hear | Final |
| 12 | Correct guess | `sfx_guess_correct_01` | SFX | Game state | After a correct guess | 2D | AI: Claude (script) | Reward | Final |
| 13 | Wrong guess | `sfx_guess_wrong_01` | SFX | Game state | After a wrong guess | 2D | AI: Claude (script) | Warning | Final |
| 14 | Heartbeat | `sfx_heartbeat_loop_01` | SFX | Game state | After the first mistake, faster with each one | 2D | AI: Claude (script) | Tells the player how close losing is | Final |
| 15 | Door opening | `sfx_door_open_01` | SFX | Game state | After the fifth correct guess | 3D | AI: Claude (script) | Leads the player to the exit | Final |
| 16 | Thunder | `sfx_thunder_strike_01` | SFX | Entering an area | Walking near the window | 3D | AI: Claude (script) | Surprise that breaks the calm | Final |
| 17 | Light bulb | `sfx_bulb_on_01` | SFX | Game state | Above the door, after a correct guess | 3D | AI: Claude (script) | Progress heard from the direction of the exit | Final |
| 18 | Rain at the window | `amb_rain_window_loop_01` | Ambience | Distance | Living room window | 3D | AI: Claude (script) | Sets the night mood and helps with direction | Final |
| 19 | Room tone | `amb_room_tone_loop_01` | Ambience | Always on | Whole house | 2D | AI: Claude (script) | Fills the silence so the house feels alive | Final |
| 20 | Tension music | `mus_tension_loop_01` | Music | Game state | From the menu until the door opens | 2D | AI: Claude (script) | Builds tension; its stop is a relief | Final |
| 21 | Button hover | `ui_button_hover_01` | UI | UI hover | Menu and end screen | 2D | AI: Claude (script) | Shows the button can be used | Final |
| 22 | Button click | `ui_button_click_01` | UI | UI click | Menu and end screen | 2D | AI: Claude (script) | Confirms the click | Final |
| 23 | Win | `ui_game_win_01` | UI | Game state | End screen after escaping | 2D | AI: Claude (script) | Closes the game with relief | Final |
| 24 | Lose | `ui_game_lose_01` | UI | Game state | End screen after three mistakes | 2D | AI: Claude (script) | Closes the game with failure | Final |
| 25 | Footsteps on tile (4 variations) | `foley_footstep_tile_01`–`04` | Foley | Movement | Walking in the kitchen and bathroom | 3D | AI: Claude (script) | Hard, bright steps for tiled rooms | Final |
| 26 | Footsteps on carpet (4 variations) | `foley_footstep_carpet_01`–`04` | Foley | Movement | Walking in the bedroom | 3D | AI: Claude (script) | Quiet steps, so other sounds stand out | Final |
| 27 | Pan | `foley_pan_hit_01` | Foley | Key press | Kitchen counter, on listening; tape | 3D | AI: Claude (script) | Loud metal hit, a strong shape on the tape | Final |
| 28 | Rubber duck | `foley_duck_squeak_01` | Foley | Key press | Bathroom, on listening; tape | 3D | Own recording (Senanur Karaca) | Funny sound that breaks the tension | Final |
| 29 | Telephone | `sfx_phone_ring_01` | SFX | Key press | Living room table, on listening; tape | 3D | AI: Claude (script) | Familiar sound that changes a lot at half speed | Final |
| 30 | Running tap | `sfx_tap_water_01` | SFX | Key press | Bathroom sink, on listening; tape | 3D | AI: Claude (script) | Constant noise, hard to tell from a fragment | Final |
| 31 | Dripping tap | `sfx_tap_drip_loop_01` | SFX | Distance | Bathroom | 3D | AI: Claude (script) | Makes the bathroom recognisable through the door | Final |
| 32 | Fridge | `amb_fridge_hum_loop_01` | Ambience | Distance | Kitchen | 3D | AI: Claude (script) | Makes the kitchen recognisable by ear | Final |

**AI: Claude (script)** = made by `Tools/generate_sounds.py`, see section 8 for the tool and the prompt.

### How I recorded my own sounds

| Sound in the game | What I really recorded | Original file |
|---|---|---|
| Keys | Shaking my house keys | `Recordings/anahtar.m4a` |
| Glass | Hitting a plate with my charm bracelet | `Recordings/zil_bardak.m4a` |
| Book pages | Turning the pages of a notebook | `Recordings/kitap.m4a` |
| Clock ticking | The timer of my oven while it was running | `Recordings/saat.m4a` |
| Bell | The oven timer knob snapping back when the time was up | `Recordings/zil_ring_turuncu.m4a` |
| Rubber duck | A toy duck | `Recordings/ordek_oyuncak.m4a` |

## 8. Credits & Licences

- **AI use:** The C# scripts, the scene builder and the sound synthesis script were written with Claude (Anthropic) in Claude Code.
- **Sounds marked AI (26):** AI tool: Claude, which wrote `Tools/generate_sounds.py`. The script builds each sound from sine waves and filtered noise. No samples were used. Task given to the AI (summary): "Build the game Earwitness, a house where the player guesses which object made the sound on a tape, and prepare all sounds that are not own recordings."
- **Own recordings (6):** keys, glass, book pages, clock, bell and rubber duck. Recorded with a phone by Senanur Karaca on 24 December 2026. The original files are in `Recordings/`. For the game they were cut, denoised, normalised to -1 dB and exported as 48 kHz, 16-bit mono WAV.
- **3D models:** Unity primitive shapes. No external assets.
