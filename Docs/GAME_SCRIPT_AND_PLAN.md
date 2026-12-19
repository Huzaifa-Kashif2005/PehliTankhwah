# PEHLI TANKHWAH (First Salary)

Working title. A 6-8 minute 3D psychological horror game set in Karachi.

**The idea in one line:** A man gets his first salary and has to bring it home. The player believes they can save him. They cannot.

**Where the horror comes from:** There is no monster. The fear is a headlight in the mirror, a bike that won't start, and a wife who keeps calling.

---

## 1. Decisions to lock before starting

| Item | Choice | Why |
|---|---|---|
| Main machine | **Hamza's PC** | Holds the main project: all models, lighting, cutscenes, final build |
| Code machine | Huzaifa's PC (Intel Iris Xe) | Scripts tested on grey boxes only, no heavy assets |
| Engine | Unity 6000.6.11f1 on **both** PCs, HDRP on Hamza's | Same version avoids broken files. HDRP gives the best lighting |
| 3D tool | Blender 5.2 | Already installed |
| Cutscenes | Timeline + Cinemachine | Built for this; no custom camera code |
| Time of day | Dawn, then daytime office, then night chase | Night hides low-detail buildings |
| Chase | One fixed road, about 2 minutes | An open city cannot be built in a day |
| Language | Urdu voices, English subtitles | Feels real, and judges can follow it |
| Target | 1080p, 60 fps in the chase, 30 fps minimum in cutscenes | Measured on Hamza's PC |

### About "GTA 5 level graphics"

GTA 5 took a very large studio years, so one day will not match it. Hamza's PC does let us get much closer to the look:

- HDRP volumetric fog, so headlights and street lights make visible beams
- Wet road with screen-space reflections (ray-traced only if the card is RTX and still holds 60 fps)
- Realtime shadows from both headlights, the street lights near the player and the muzzle flash
- 2K textures everywhere, 4K on Bilal, his bike and the phone
- Depth of field, motion blur, film grain, vignette, letterbox bars, slight handheld shake

### Check Hamza's PC first (2 minutes)

The specs are not confirmed yet. Run this in PowerShell on **that** PC:

```powershell
Get-CimInstance Win32_VideoController | Select-Object Name; Get-CimInstance Win32_ComputerSystem | Select-Object @{n='RAM_GB';e={[math]::Round($_.TotalPhysicalMemory/1GB)}}; Get-PSDrive C | Select-Object @{n='FreeGB';e={[math]::Round($_.Free/1GB)}}
```

| Graphics card | Do this |
|---|---|
| RTX, 8 GB or more | Plan as written; try ray-traced reflections last |
| RTX or GTX, 6 GB | HDRP, no ray tracing, 2K textures at most |
| 4 GB or less, or Intel graphics | Use URP, 1K textures and baked lighting |

Also have at least 100 GB free. Install Unity 6000.6.11f1, Blender and Git **the night before**; downloads can eat hours.

The two PCs share scripts only. The full rules are in **section 8**.

---

## 2. Cast

| Character | Look | Personality |
|---|---|---|
| **Bilal**, 24 | Thin, ironed but faded shirt, old shoes | Hopeful, shy, counts every rupee |
| **Sana**, 22, his wife | Simple shalwar kameez, dupatta | Warm, worried, teases him |
| **Boss**, 50 | Waistcoat, glasses | Strict but decent |
| **Robber 1**, the rider | All black, mouth covered | Never speaks |
| **Robber 2**, the gunman | All black, mouth covered, holding a snatched phone | Young, shaky, more scared than he shows |

---

## 3. The script

### Scene 1: Karachi wakes up (35 s, cutscene)

**EXT. KARACHI SKYLINE - DAWN**

Black screen. Fajr azaan, far away. Fade in.

- **Shot 1:** Slow drone glide over packed rooftops, water tanks and tangled wires. Orange haze, sea on the horizon.
- **Shot 2:** Street level. A chai stall opens its shutter. A rickshaw passes the lens.
- **Shot 3:** Camera rises to one small window with a yellow bulb on.

**TITLE: PEHLI TANKHWAH**

### Scene 2: Home (50 s, cutscene)

**INT. ONE-ROOM HOME - MORNING**

Cracked paint. A slow fan. Bilal buttons his shirt. Sana pours chai. On the wall calendar, today's date is circled in red.

> **SANA:** Aaj jaldi uth gaye?
> *(You're up early today?)*
>
> **BILAL:** Neend hi kahan aayi. Aaj pehli tankhwah milegi, Sana.
> *(Who could sleep? Today I get my first salary, Sana.)*
>
> **SANA:** Sab se pehle kiraya dena hai.
> *(First we have to pay the rent.)*
>
> **BILAL:** Kiraya bhi, aur tumhare liye naya jora bhi. InshaAllah, ab hamare halaat behtar ho jayenge.
> *(The rent, and a new dress for you too. InshaAllah, things will get better for us now.)*
>
> **SANA:** Mujhe jora nahi chahiye. Bas time pe ghar aa jana.
> *(I don't need a dress. Just come home on time.)*

She hands him his tiffin. **Close-up:** his old phone, cracked screen, her photo as wallpaper.

**EXT. LANE.** He kicks his old bike. Nothing. Again. Nothing. The third kick starts it. Sana laughs from the door.

> *Plant: the bike needs three kicks. This kills him later.*

### Scene 3: The salary (45 s, cutscene)

**INT. SMALL OFFICE - EVENING**

Tube light flickers. Boss counts notes and slides an envelope across the desk.

> **BOSS:** Bilal. Yeh lo, tumhari pehli tankhwah. Mehnat ki hai tum ne.
> *(Bilal. Here, your first salary. You worked hard for it.)*
>
> **BILAL:** Shukriya, sir. Aap ko andaza nahi yeh mere liye kya hai.
> *(Thank you, sir. You have no idea what this means to me.)*
>
> **BOSS:** Raat ho gayi hai. Seedha ghar jana. Halaat theek nahi hain.
> *(It's dark now. Go straight home. Things aren't safe.)*

**Close-up:** his hands shake as he holds the envelope. He smells the notes and smiles.

### Scene 4: The bike (30 s, first player control)

**EXT. OFFICE PARKING - NIGHT**

The player walks Bilal to his bike. Phone rings.

> **BILAL:** Mil gayi, Sana! Mil gayi! Bas, nikal raha hoon.
> *(I got it, Sana! I got it! I'm leaving now.)*
>
> **SANA:** Main ne aap ki pasand ka khana banaya hai. Jaldi aana.
> *(I made your favourite food. Come soon.)*

**Player action:** press `SPACE` three times to kick-start. It starts on the third. This teaches the mechanic.

### Scene 5: Being followed (40 s, gameplay)

**EXT. MAIN ROAD - NIGHT**

Calm ride. Shops and traffic, soft music. Then, bit by bit:

1. One headlight appears in the mirror.
2. Bilal changes lane. The headlight changes lane.
3. Traffic thins out. Street lights go off one by one (load-shedding).
4. Music fades. Only the engine and his breathing are left.

> **BILAL** *(whisper)*: Kuch nahi hai. Kuch nahi hai.
> *(It's nothing. It's nothing.)*

**CINEMATIC, three hard cuts, a low drum on each:**

- **Shot 1:** the headlight rushing at us, low to the road. Two black shapes behind it.
- **Shot 2:** the rider's face, very close. Cloth over the mouth. Only the eyes.
- **Shot 3:** the gunman's face over the rider's shoulder, the pistol beside it.

**CUT TO, in slow motion:** the bike pulls level. Two men in black, mouths covered. The one at the back holds a glowing snatched phone in one hand. He looks at Bilal's pocket. He lifts his shirt to show a pistol.

> **ROBBER 2:** Oye! Gaari side pe laga!
> *(Hey! Pull over!)*

**PROMPT: `RUN`**

### Scene 6: The chase (2 min, gameplay)

| Time | Beat | What the player does |
|---|---|---|
| 0:00-0:30 | **Main road** | Dodge cars, a rickshaw and a minibus. Robbers stay close behind |
| 0:30-0:35 | *Mini cutscene:* a truck cuts across; Bilal slides under its nose | One `SPACE` press in slow motion |
| 0:35-1:10 | **Narrow market lane** | Dodge fruit carts and speed breakers. Robber 2 grabs at him; press left or right to shake him off |
| 1:10-1:15 | *Mini cutscene:* a warning shot breaks the mirror | None. He can no longer see behind him |
| 1:15-1:40 | **Under the flyover** | Full speed. The robbers hit a barrier and fall back |
| 1:40-2:00 | **The false escape** | Silence. No headlight. Breathing slows. Warm music returns |

> **BILAL** *(laughing and crying)*: Bach gaya. Ya Allah, bach gaya.
> *(I made it. Oh God, I made it.)*

He turns into a dark lane. **HUD: "Home: 400 m"**

The bike coughs and stops.

**Player action:** kick-start. One. Two. Then his phone rings loudly and lights up his face in the dark. It is **Sana**.

A headlight switches on at the end of the lane.

Third kick. **It does not start.**

> **Rule for the coder:** the player never outruns them for good. Hitting things only lets the robbers get closer. Every run reaches this same lane, so there is one ending to build.

### Scene 7: The choice (45 s, interactive cutscene)

**EXT. DARK LANE - NIGHT**

The headlight blinds him. Two silhouettes walk through it. Close on one face, then the other: only eyes above the cloth. The phone is still ringing.

> **ROBBER 2:** Phone de! Paise nikaal! Jaldi!
> *(Give the phone! Get the money out! Quick!)*
>
> **BILAL:** Bhai, pehli tankhwah hai. Khuda ka wasta.
> *(Brother, it's my first salary. For God's sake.)*

**CHOICE, 8 seconds, heartbeat gets faster:**

- **`1` GIVE IT**
- **`2` REFUSE** (also chosen if time runs out)

#### 7A: Refuse

Bilal holds the envelope to his chest.

> **BILAL:** Nahi. Yeh meri mehnat hai.
> *(No. I earned this.)*

Robber 2's hand shakes. **Cut to black. One gunshot.**

#### 7B: Give it

He hands over the envelope, then the phone. Robber 2 turns to leave. It looks over. Bilal drops to his knees and breaks down, crying louder and louder.

> **BILAL:** Main ghar kya le ke jaunga? Main usay kya bataunga?
> *(What will I take home? What will I tell her?)*
>
> **ROBBER 2** *(panicking)*: Chup! Chup kar! Log aa jayenge!
> *(Quiet! Shut up! People will come!)*

A window light turns on above. Robber 2 flinches. **Cut to black. One gunshot.**

> Keep the shot off screen in both versions. Black screen plus sound is stronger than blood, and needs no extra animation.

### Scene 8: After (25 s, cutscene)

The bike engine fades away. On the wet ground, the snatched phone lies where they dropped it. The screen lights up. The camera moves down until the phone fills the view. On its own screen: **"Sana calling..."** It rings out. Missed call. One message arrives, inside the same screen:

> **SANA:** *Khana thanda ho raha hai. Kahan ho?*
> *(The food is getting cold. Where are you?)*

**CUT TO:** the home. Two plates on the floor. Sana looks at the door. The fan turns.

### Scene 9: The facts (40 s)

White text on black, one card at a time, no music:

1. **This was a game. For Karachi, it is not.**
2. **2025: 64,323 street crimes reported in Karachi.**
   *Official data, reported by Dawn*
3. **January to November 2026: 18,209 mobile phones snatched.**
   *Reported by Daily Times*
4. **In those same 11 months, 67 people were shot dead and 200 injured during robberies.**
   *Reported by Daily Times*
5. **He gave them everything. It was not enough.** *(only if the player chose GIVE)*
   **He said no once.** *(only if the player chose REFUSE)*

### Scene 10: Real footage (15-20 s)

Screen: **"The following footage is real. Press SPACE to skip."** Then the clip, then credits.

- Use a CCTV clip of a snatching that **stops before anyone is shot**.
- Blur every face and number plate. Mute any names.
- Get permission from the news channel or owner. A clip being on YouTube or Facebook does not make it free to use.
- Do not show a real person dying. Their family may see it, and it can get the game removed or disqualified.
- **Backup if you have no permission by hour 10:** replay your own lane scene from a high corner with a CCTV filter, labelled "Re-enactment".

---

## 4. Asset list: 60 models (about 50 are must-have, see section 5)

Format: `.fbx` or `.glb`. Textures: 2K for most, 4K for Bilal, his bike and the phone. All models are downloaded and imported on Hamza's PC.

### Characters (7)

| # | Asset | Where to get it |
|---|---|---|
| 1 | Bilal (best quality of all) | Character Creator, Sketchfab or Mixamo |
| 2 | Sana | Sketchfab, or a base female plus a Blender dupatta |
| 3 | Boss | Mixamo, retextured |
| 4 | Robber (one model used twice, different build and shoes) | Mixamo, black clothes, cloth mask made in Blender |
| 5-7 | Three background people | Mixamo, retextured |

### Vehicles (6)

| # | Asset | Note |
|---|---|---|
| 8 | Bilal's old 70cc bike | **Hero asset.** Rust, torn seat, mirrors as separate parts |
| 9 | Robbers' 125cc bike | Dark, working headlight |
| 10 | Auto rickshaw | Traffic |
| 11 | Small hatchback | Three colours |
| 12 | Minibus | Pakistani truck-art texture |
| 13 | Truck or water tanker | The near-miss in the chase |

Remove real brand logos from every vehicle.

### Street kit (16)

| # | Asset | Count |
|---|---|---|
| 14-21 | Building fronts, 3-5 floors, balconies, AC units | 8 |
| 22-25 | Road straight, road bend, junction, narrow lane | 4 |
| 26 | Flyover section with pillars | 1 |
| 27-29 | Shop fronts, with open and closed shutters | 3 |

### Interiors (14)

| # | Asset | Count |
|---|---|---|
| 30-31 | Home room shell, office room shell | 2 |
| 32-37 | Home: charpai, stove, chai set, plates, wall calendar, shelf | 6 |
| 38-43 | Office: desk, chair, old computer, file stack, ceiling fan, tube light | 6 |

The ceiling fan is reused in the home.

### Street props (12)

| # | Asset |
|---|---|
| 44 | Electric pole with tangled wires |
| 45 | Street light |
| 46 | Chai stall |
| 47 | Fruit cart |
| 48 | Concrete barrier |
| 49 | Rooftop water tank |
| 50 | Garbage pile |
| 51 | Billboard with made-up Urdu ads |
| 52 | Speed breaker |
| 53 | Road sign |
| 54 | Plastic chairs |
| 55 | Crates and sacks |

### Hero props (5)

| # | Asset |
|---|---|
| 56 | Cracked phone with a screen you can change |
| 57 | Salary envelope with notes |
| 58 | Pistol |
| 59 | Tiffin |
| 60 | Helmet, hanging on the bike |

### Animations (16)

1. Idle 2. Walk 3. Sit and talk 4. Button shirt 5. Pour chai 6. Hand over object 7. Take envelope 8. Phone call 9. Kick-start bike 10. Ride pose with left and right lean 11. Passenger sit and grab 12. Aim pistol, shaky 13. Robber walk 14. Hands up 15. Kneel and cry 16. Flinch and turn

Mixamo covers most general ones. Make 4, 5, 9, 10 and 11 in Blender; simple poses are enough.

### Sound (20)

- **Voice (3 voices):** a friend or relative plays Sana; you two share Bilal, Boss and Robber 2. Record on phones in a quiet room under a blanket.
- **Effects (14):** azaan, city ambience, night dogs, fan, tube-light buzz, old bike engine, failed kick, 125cc engine, horn, skid, glass break, gunshot, phone ringtone, breathing and heartbeat
- **Music (3):** warm home theme, chase drums, low drone

### 2D and UI (8)

Title logo, subtitle bar, choice screen, distance-to-home text, phone screens (wallpaper, call, message), calendar page, stat cards, skyline background

### Free sources

| Need | Source | Check |
|---|---|---|
| Characters, animations | Mixamo | Free with an Adobe account |
| Vehicles, props | Sketchfab, filter "Downloadable" | Licence per model; CC-BY needs credit |
| City kits | Unity Asset Store, free filter | HDRP support, or materials you can convert |
| Road, wall, rust textures | Poly Haven, ambientCG | CC0 |
| Sound | Freesound, Pixabay | Licence per file |

Keep a `CREDITS.txt` from the first download. **Search words:** "auto rickshaw", "CG125", "70cc motorcycle", "Indian street", "South Asian building", "chai stall".

---

## 5. One-day build plan (14 hours, 2 people)

- **Huzaifa (code PC):** all scripts, voices, sound, subtitles, stat cards
- **Hamza (main PC):** models, rooms, street, lighting, cutscenes, final build

### Already cut, so two people can finish

| Cut | Instead |
|---|---|
| Truck near-miss mini cutscene | The truck is normal traffic |
| Walking in the parking area | Scene 4 starts with Bilal already on the bike |
| Skyline flyover | One wide still image with a slow zoom and the azaan |
| Three background people | Empty streets, which also feels scarier |
| Full office room | One desk corner, close-ups of hands and envelope |

This lowers the must-have models from 60 to about **50**: skip the background people (5-7), office shell, shelf, file stack, road sign, plastic chairs and crates. Add them back only if you are ahead at hour 9.

### Night before

Install everything on both PCs. Record the voices: ask a friend or relative to play Sana; you two cover Bilal, Boss and Robber 2. Download the models, animations and sounds.

| Hour | Huzaifa | Hamza |
|---|---|---|
| 0-1 | Grey-box project, Git repo, agree on names | Main HDRP project, import models |
| 1-3 | Bike controller, follow camera, kick-start | Fix scale and materials, home room, road pieces |
| **3** | **SYNC: bike drives in the main project** | |
| 3-5 | Robber chase logic, traffic, obstacles | Lay out the full chase road and dark lane |
| **5** | **SYNC / CHECK 1: chase playable start to end** | |
| 5-7 | Chase beats, scripted stall, choice screen | Rider poses, home cutscene, desk corner |
| **7** | **SYNC** | |
| 7-9 | Both endings, scene loading, stat cards, video player | Salary cutscene, choice cutscenes 7A and 7B |
| **9** | **SYNC / CHECK 2: whole game runs from title to credits, even if ugly** | |
| 9-11 | Subtitles, sound triggers, cleaned-up voice and music files | Night lighting, fog, wet road, scene 8 |
| **11** | **SYNC: all sound goes in** | |
| 11-12 | Fix slow scripts, test every ending | Colour grading, 60 fps in the chase |
| **12** | **FEATURE FREEZE: only bug fixes from here** | |
| 12-14 | Fix code bugs, write `CREDITS.txt` | Build `.exe`, fix visual bugs, record backup video |

### If you still fall behind, cut in this order

1. Speed breakers and the shake-off prompt
2. The mirror-breaking shot
3. The home scene at the end of scene 8 (keep the phone message)
4. The salary cutscene (use voice over a still image)

**Never cut:** the false escape, the phone ringing, the choice, the final message from Sana.

---

## 6. Scripts to write in Unity

| Script | Job |
|---|---|
| `GameFlow.cs` | Loads each scene in order, remembers the choice |
| `BikeController.cs` | Speed, steering, lean, crash slowdown |
| `KickStart.cs` | Counts kicks; works in scene 4, fails in scene 6 |
| `ChaserAI.cs` | Follows the road spline, keeps the right distance |
| `ChaseDirector.cs` | Fires chase beats by road position |
| `TrafficSpawner.cs` | Pools and moves cars |
| `QTEPrompt.cs` | Dodge and shake-off prompts |
| `ChoiceUI.cs` | 8-second timer, picks ending 7A or 7B |
| `SubtitlePlayer.cs` | Urdu voice with English text |
| `StatCards.cs` | Facts screen and real footage with skip |

**How the chaser works (keep it simple).** Each beat has a target gap. The robbers speed up or slow down to hold it:

```
targetGap   = beat.gap - (recentCrashes * 3)      // metres, minimum 4
chaserSpeed = playerSpeed + (currentGap - targetGap) * 0.8
```

Gaps: main road 15, market lane 8, flyover 25, false escape hidden at 80.

**Performance limits for Hamza's PC (starting point, adjust after checking the graphics card):** about 3 million triangles on screen, 20 pooled traffic vehicles, fog hides everything past 200 m, 4 shadow-casting lights at once. If the chase drops below 60 fps, lower volumetric fog quality first, then shadows, then reflections.

**Presentation:** demo the game on Hamza's PC. This build will not run well on Intel graphics, so also bring the recorded gameplay video.

---

## 7. Content warning at the start

> This game shows armed robbery, a gunshot and grief. It is based on what happens to real people in Karachi.

---

## 8. How we work without clashes

**The one rule: every file has one owner. If it is not yours, ask the owner to change it.**

### Who owns what

| Person | Owns | Never touches |
|---|---|---|
| **Huzaifa** | `Scripts/`, voice files, sound files, subtitle text, the stat card text | Scenes, models or materials in the main project |
| **Hamza** | Everything else in the main project: scenes, models, lighting, cutscenes, settings, final build | Scripts |

### Folders in the main project

```
Assets/
  Scripts/       Huzaifa   (this folder is the Git repo)
  Audio/         Huzaifa   (files copied in at each sync)
  Art/           Hamza     Characters, Vehicles, Street, Interiors, Props
  Animation/     Hamza
  Prefabs/       Hamza     (Huzaifa says which scripts go on them)
  Scenes/World/  Hamza     W_Title, W_Home, W_Office, W_Chase, W_Lane
  Scenes/Cuts/   Hamza     C_Home, C_Office, C_Choice, C_After
```

A cutscene scene loads **on top of** its world scene, so changing a wall in `W_Home` cannot break the cameras in `C_Home`.

### How files move

| What | How | Direction |
|---|---|---|
| Scripts | Private Git repo | Huzaifa pushes, Hamza **only pulls** |
| Voices, sound | Shared Drive folder or USB, as finished files | Huzaifa to Hamza's PC |
| Models, animation | Stay on Hamza's PC | Nowhere |

- Only one person pushes to Git, so there are no merge conflicts.
- Commit each `.cs` file **with its `.meta` file**. Never rename or delete a script without telling Hamza.
- Scripts must not use HDRP- or URP-only code.
- Install the same packages in both projects: Input System, Cinemachine, Timeline, Splines.
- Found a bug in a script on Hamza's PC? Do not fix it there. Send Huzaifa the error text.
- **Do not keep either Unity project inside OneDrive** (this folder is). Syncing locks and corrupts Unity files. Use something like `C:\Dev\PehliTankhwah`.

### Agree on these names in hour 0

With the names fixed, code and art can be built separately and still fit together.

| Thing | Agreed name or size |
|---|---|
| Scale | 1 Unity unit = 1 metre, forward is +Z |
| Bikes | `Bike_Player`, `Bike_Robber`, pivot on the ground between the wheels |
| Bike parts | `FrontWheel`, `RearWheel`, `Handle`, `Mirror_L`, `Mirror_R`, `Headlight`, `Seat_Rider`, `Seat_Passenger` |
| Chase road | One spline named `ChasePath`; road is 8 m wide, market lane 4 m |
| Chase beats | Empty objects `Beat_01_Main` to `Beat_05_FalseEscape` |
| Layers | `Player`, `Robber`, `Traffic`, `Obstacle`, `Road` |
| File names | `SM_` model, `M_` material, `A_` animation, `VO_` voice, `SFX_` sound |

### No waiting on each other

- Huzaifa never needs finished models. Boxes with the agreed names are enough.
- Hamza never needs finished code. Cutscenes run on Timeline without scripts.
- After each script push, Huzaifa sends one message: **what changed, which object it goes on, what values to set.**
- Only Hamza uses Hamza's PC, except at syncs when you test together.

### Sync: 10 minutes at hours 3, 5, 7, 9 and 11

1. Both stop and save.
2. Huzaifa pushes. Hamza closes Play mode and pulls.
3. Copy in new sound files.
4. Play the game from the start on Hamza's PC.
5. Write down bugs, one owner each.
6. If it works, copy the whole project to USB as `Backup_H03`, `Backup_H05` and so on (skip the `Library` folder).

If the sync breaks the game and it is not fixed in 15 minutes, go back to the last backup and carry on.

### Task board

One shared list (a WhatsApp pinned message is enough): **To do / Doing / Ready to add / Done**. One "Doing" task per person. If you are stuck for 20 minutes, tell the other person.

**Who decides?** Code and sound: Huzaifa. Visuals and cameras: Hamza. Story: follow the script in section 3; if you disagree, pick the faster option. After hour 12, nobody adds anything new.

---

## Sources for the numbers

- 2025 total, 64,323: https://www.dawn.com/news/1964351
- January-November 2026, phones, deaths and injuries: https://dailytimes.com.pk/1593043/karachi-records-over-50000-street-crime-incidents-in-eleven-months-of-2026/

Other reports differ. One citing CPLC data gives 18,316 phones for the same months, and police records count 52 people killed specifically while resisting. Open both articles and confirm the numbers before the final build.
