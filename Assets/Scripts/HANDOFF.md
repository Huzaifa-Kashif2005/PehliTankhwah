# Handoff for Hamza

The whole game already runs with boxes, from the warning to the credits. Your job is to replace each box scene with a real one. Anything you have not finished keeps working as boxes.

## First time (10 minutes)

1. Create the HDRP project in Unity **6000.6.11f1**, outside OneDrive.
2. Packages needed: Input System, Timeline, Cinemachine, Unity UI, and the built-in Video module.
   In Project Settings > Player, set Active Input Handling to **Input System Package**.
3. Copy `Scripts` and `Audio` into `Assets`, **with their .meta files**.
4. Menu **Pehli Tankhwah > Build all grey-box scenes**. It writes to `Assets/GreyBox` only.
5. Open `Assets/GreyBox/F_Warning` and press Play. The full game should run.

The box scenes were made for URP. In HDRP their lights may look far too dark. That does not matter: they are only for testing.

## Replacing a scene

1. Copy the box scene to `Assets/Scenes/...`, **keeping the same name** (for example `W_Home`).
2. Swap the boxes for your models. Do not rename the objects listed below.
3. Put it in Build Settings, then use menu **Pehli Tankhwah > Fill Build Settings**. It puts everything in story order and prefers your scene to the box one.

| Order | World scene | Cutscene loaded on top | What happens |
|---|---|---|---|
| 1 | `F_Warning` | | Content warning. Finished, leave it |
| 2 | `W_Title` | | Karachi at dawn, title |
| 3 | `W_Home` | `C_Home` | Morning talk |
| 4 | `W_Street` | `C_Morning` | Outside the house: three kicks, Sana laughs, Bilal rides off |
| 5 | `W_Office` | `C_Office` | First salary |
| 6 | `W_Chase` | | Phone call, ride, robbers arrive, chase, stall |
| 7 | `W_Lane` | `C_Choice` | Robbers walk in, give or refuse |
| 8 | `W_Lane` | `C_After` | The dropped phone |
| 9 | `W_Home` | `C_Waiting` | Two plates |
| 10 | `F_Facts` | | Facts, real footage, credits. Finished, leave it |

**One camera rule:** every row with a `C_` scene has its camera there. Do not put a camera or Audio Listener in `W_Home`, `W_Street`, `W_Office` or `W_Lane`.

## Chase scene: what goes where

| Object | Script | What you change |
|---|---|---|
| `ChasePath` | ChasePath | Move its child points to bend the road. Keep their order |
| `Bike_Player` | BikeController, KickStart | Put the model under `LeanRoot`. Assign `handle`, `frontWheel`, `rearWheel`. Keep the trigger BoxCollider |
| `Bike_Robber` | ChaserAI | Put the models under `Visuals`. `headlight` is switched on and off by code |
| `ChaseDirector` children | ChaseBeat | Each marks where a part starts. `onEnter` can start anything |
| `StallPoint` | | Where the bike dies. Keep it dark |
| `Traffic` | TrafficSpawner | Your vehicles in `prefabs`; `poolSize` 20 on your PC. Each needs TrafficVehicle, Hazard and a Collider. Names starting with `Minibus` or `Truck` get the deep horn |
| `StreetLights` | | Each child is one lamp. They go out one by one while he is followed |
| Anything the bike can hit | Hazard + a Collider | `speedLoss` 0.45 is a hard hit |
| `MirrorCamera` | | Back view for the mirror. If the chase is slow, lower its far plane first |

**Robber faces (most important shots in the game).** `RobberIntro` on `ChaseDirector` cuts between `Shot_Arrive`, `Shot_Rider` and `Shot_Gunman`, which are children of `Bike_Robber`. Move them to fit your models: the eyes should fill the frame. `FaceLight` is on only during these shots. In HDRP, raise its brightness.

Keep 100 m of road clear of obstacles after `Beat_02_Grab`.

## Cutscenes

`CutscenePlayer` (home, office, waiting) says each line, cuts between the `Shot_` objects, then loads the next scene. Move the `Shot_` objects to change the cameras. To animate people, put a Timeline in the `timeline` slot. If you use Cinemachine instead, empty the `cam` slot.

`SimpleMove` is only stand-in motion for boxes (kick, laugh, walk). Remove it when you have real animation.

`AfterScene` moves the camera to `CloseUp`, right above the phone. The call and message are drawn on the phone itself by `PhoneDisplay`: place that object on your phone model's glass, blue arrow pointing into the phone, green arrow to its top, and set `glassWidth`.

`ChoiceScene` has slots for each camera position, and events to start animations: `onArrive`, `onChoiceOpens`, `onGive`, `onCry`, `onWindowLight`, `onRefuse`. The shot is never shown: the code cuts to black first.

## Real footage

Put clips in `Assets/StreamingAssets/Footage` as `1.mp4`, `2.mp4`, `3.mp4`, `4.mp4` (H.264). Each plays for up to 15 seconds, one after each statement: 1 after the crimes reported, 2 after the phones snatched, 3 after the people killed, 4 after the last line about Bilal. Put the source in a text file with the same name (`1.txt`) and it shows under the clip. With no clips the game skips that part. Blur faces and plates, stop before anyone is shot, and have permission.

## Building

Menu **Pehli Tankhwah > Make final .exe**.

## Do not edit scripts here

Send Huzaifa the red error text from the Console instead.
