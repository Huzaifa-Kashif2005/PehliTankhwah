# Handoff: realism pass (characters, props, animation)

Branch: `art/realism-pass` (nothing committed yet). Unity 6000.6.11f1, HDRP, project `E:\Dev\PehliTankhwah`.
The open Unity editor is driven with the `unity` CLI (unity-pipeline package): `unity command script run --file <file.cs> --entry Class.Method --args '[...]'`.
Blender 5.2 headless: `"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P <script> -- <args>`.
Meshy CLI is signed in (`meshy`, npm `@meshy-ai/cli`); about 630 credits left. Tripo CLI is signed in but its API account has 0 credits.

Codex's earlier uncommitted work (Closeups, Performances, prefab edits) is still in the working tree; a backup copy is in a temp folder, not needed.

## Done

### Cash and office (scene `Assets/Playable/W_Office.unity`)
- `Tools/blender/cash.py` paints Rs 5000 / Rs 1000 notes (both sides, Urdu text, prop-safe artwork) and models notes, a bundle and a kraft salary envelope ("Bilal", "Rs 37,000/-"). Output: `Assets/Art/Props/Cash`.
- `Tools/unity/CashSetup.cs` (`CashSetup.All`) makes HDRP materials and prefabs and puts them in W_Office. `SalaryEnvelope` object kept (timeline `T_Office_Props` animates its position); `Note_0..3` are now Rs 5000 notes.
- `Tools/blender/office_props.py` models CRT monitor, keyboard, chai cup, tied file stack, phone, pen stand, tube light, ceiling fan, executive chair -> `Assets/Art/Props/Office`.
- `Tools/unity/OfficeSetup.cs` (`OfficeSetup.All`) places them under "Office props", hides the old box objects, cuts the old cup/files out of the merged `Assets/Art/Karachi/Office_*.asset` meshes. `Assets/Art/Props/PropSpin.cs` turns the fan.

### Cast (all five regenerated with Meshy)
- Source: `SourceArt/Meshy/<Name>/` (Bilal, Sana, Boss [v2, no glasses], RobberRider, RobberGunman). Each: text-to-3d (meshy-7.5, 4K PBR) -> remesh 300k triangles -> Meshy auto-rig with fingers. Scripts: `Tools/meshy_cast.sh`, `Tools/meshy_prep.sh`.
- `Tools/blender/face_rig.py <rigged.glb> <Name> [--masked] [--eye-y=..] [--eye-x=L,R]`: project bone names, real eyeballs (EyeL/EyeR + eye bones), lip cut + teeth + mouth interior, 52 ARKit shapes + 15 visemes + legacy names (BlinkL, Smile_L, JawLower...). Exports `Assets/Art/Characters/Cast/<Name>/<Name>.fbx`. Robbers use `--masked`; RobberRider needed `--masked --eye-y=0.047 --eye-x=0.0325,-0.0262`.
- `Tools/blender/add_glasses.py Boss` adds modelled glasses to the Boss and re-exports.
- `Tools/blender/face_check.py`, `mouth_check.py`: render expression sheets to check faces.
- `Tools/unity/CastImport.cs` (`CastImport.Run <Name> <actor>`): Humanoid import, HDRP materials (mask map built from glTF metal/rough), zeroes blend-shape defaults (FBX carries 100!), eye pivots, prefab `<Name>_Cast.prefab` with CastPerformance + CastPose + CastFace + Animator(Cast.controller).
- Runtime: `Assets/Art/Performances/CastFace.cs` (blink, gaze, eyelid follow, viseme lip sync), `CastPose.cs` (which clip plays, follow-on clips), `CastPerformance.cs` edited to act on top of the Animator.

### Animation
- 20 Meshy library clips + 13 text-to-motion clips (HandsUp, ButtonShirt, PourChai, KickStart, RideBike, GiveEnvelope, TakeEnvelope, AimPistol, KneelCry, HandOver, WaitAnxious, SanaLaugh, RidePillion) in `SourceArt/Meshy/Anim`.
- `Tools/blender/anim_convert.py` -> `Assets/Art/Characters/Cast/Animations/*.fbx` (project bone names; Blender 5 layered-action fix inside).
- `Tools/unity/AnimImport.cs` (`AnimImport.Run`) -> Humanoid clips + `Cast.controller` (33 states). Run it twice after adding new files (first run reads empty defaults).

### Scenes
- `Tools/unity/CastSwap.cs` (`CastSwap.Scene <scene>`) replaced old cast in W_Office, C_Home, C_Morning, C_Waiting, W_Chase, C_Choice with the new prefabs and set CastPose clips (see the Plans table in that file).
- `Tools/unity/Shot.cs` renders a still from any scene (samples CastPose clips first).

## Left to do (in order)
1. Play-mode test from F_Warning through the whole game; fix console errors (was in progress when cut off; it may have left Unity in Play Mode — stop it first: `unity command editor.playmode stop`).
2. C_Choice: RobberRider floats ~10 cm; gunman needs a pistol prop in Right_Hand (and the snatched phone). Model in Blender, attach under the hand bone.
3. Riding: hands sit wide of the bike grips (W_Chase, C_Morning). Add hand IK (Animator OnAnimatorIK or Animation Rigging) to the handlebar points.
4. Check C_Home, C_Morning, C_Waiting renders with Shot.cs; adjust positions/clips in CastSwap Plans if anyone floats, clips into furniture, or faces the wrong way. Sana's seated clip needs a chair at her position in C_Waiting.
5. Timing: CastPose plays clips on load; beat-specific actions (Boss GiveEnvelope, Bilal TakeEnvelope, HandOver, KneelCry after Give/Refuse) should be triggered from CutscenePlayer / ChoiceScene events via `CastPose.Go("ClipName")`.
6. Environment pass for Home, Street, Chase and Lane (same method as the office: Blender-modelled props replacing boxes).
7. UI pass (prefabs in `Assets/Art/UI`).
8. Commit on `art/realism-pass` (only after the user asks).

Any file in the project may be edited, including `Assets/Scripts`; the project owner has agreed to this.
