# Voice recording list

The 19 silent placeholders preserve subtitle timing. Replace each WAV in place. Keep the Unity .meta files and avoid duplicate MP3s. See VoiceTakes.csv for delivery notes and target lengths. Save each one with the exact file name, as `.wav`, in:

`Assets\Audio\Resources\Voice`

Use mono 48 kHz 16-bit PCM WAV. Stop Play Mode before replacing files, wait for Unity to import, then play again. The game finds the file by its name, plays it, times the subtitle to it and turns the music down while it plays. Silent placeholders still duck the music. Dialogue-driven shots follow the new take length. Keep chase lines close to the target times because the bike keeps moving.

**How to record:** phone close to the mouth, quiet room, blanket over your head. Say each line three times and keep the best one. Cut the silence at the start and end.

## Bilal

| File name | Line | How to say it |
|---|---|---|
| `VO_Home_02.wav` | Neend hi kahan aayi. Aaj pehli tankhwah milegi, Sana. | Excited, trying to stay calm |
| `VO_Home_04.wav` | Kiraya bhi, aur tumhare liye naya jora bhi. InshaAllah, ab hamare halaat behtar ho jayenge. | Warm, proud, full of hope |
| `VO_Office_02.wav` | Shukriya, sir. Aap ko andaza nahi yeh mere liye kya hai. | Voice almost breaking |
| `VO_Bike_01.wav` | Mil gayi, Sana! Mil gayi! Bas, nikal raha hoon. | Pure joy, on the phone |
| `VO_Ride_01.wav` | Kuch nahi hai. Kuch nahi hai. | Whisper, telling himself |
| `VO_Ride_03.wav` | Bach gaya. Ya Allah, bach gaya. | Laughing and crying, out of breath |
| `VO_Lane_02.wav` | Bhai, pehli tankhwah hai. Khuda ka wasta. | Begging, quiet |
| `VO_Refuse_01.wav` | Nahi. Yeh meri mehnat hai. | Afraid, but firm |
| `VO_Give_01.wav` | Main ghar kya le ke jaunga? Main usay kya bataunga? | Breaking down, louder and louder |

## Sana

| File name | Line | How to say it |
|---|---|---|
| `VO_Home_01.wav` | Aaj jaldi uth gaye? | Sleepy, teasing |
| `VO_Home_03.wav` | Sab se pehle kiraya dena hai. | Practical, smiling |
| `VO_Home_05.wav` | Mujhe jora nahi chahiye. Bas time pe ghar aa jana. | Soft, a little worried |
| `VO_Home_06.wav` | *(only laughing, no words)* | Teasing laugh from the door, about 2 seconds |
| `VO_Bike_02.wav` | Main ne aap ki pasand ka khana banaya hai. Jaldi aana. | Happy, on the phone |

## Boss

| File name | Line | How to say it |
|---|---|---|
| `VO_Office_01.wav` | Bilal. Yeh lo, tumhari pehli tankhwah. Mehnat ki hai tum ne. | Strict, but kind |
| `VO_Office_03.wav` | Raat ho gayi hai. Seedha ghar jana. Halaat theek nahi hain. | Serious warning |

## Robber 2

| File name | Line | How to say it |
|---|---|---|
| `VO_Ride_02.wav` | Oye! Gaari side pe laga! | Shout, over engine noise |
| `VO_Lane_01.wav` | Phone de! Paise nikaal! Jaldi! | Harsh, rushed, cloth over mouth |
| `VO_Give_02.wav` | Chup! Chup kar! Log aa jayenge! | Panicking, more scared than angry |

## One sound that is not a voice line

| File name | Folder | What |
|---|---|---|
| `azaan.wav` | `Assets\Audio\Resources\SFX` | A real Fajr azaan, recorded far away (from a rooftop or window). Plays over the opening. Without it, the opening has only city sound. |

