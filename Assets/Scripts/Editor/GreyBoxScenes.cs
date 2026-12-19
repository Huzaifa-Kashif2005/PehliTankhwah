using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PehliTankhwah.EditorTools
{
    /// <summary>Box versions of every other scene, so the game runs from warning to credits before any art exists.</summary>
    public static partial class GreyBoxBuilder
    {
        [MenuItem("Pehli Tankhwah/Build all grey-box scenes")]
        public static void BuildAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            MakeMaterials();

            BuildChase();
            Screen<WarningScreen>("F_Warning");
            Screen<FactsScreen>("F_Facts");
            BuildTitle();
            BuildHome();
            BuildHomeCut();
            BuildWaitingCut();
            BuildStreet();
            BuildMorningCut();
            BuildOffice();
            BuildOfficeCut();
            BuildLane();
            BuildChoiceCut();
            BuildAfterCut();
            FillBuildSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{Folder}/F_Warning.unity");
            Debug.Log("All grey-box scenes built.");
        }

        /// <summary>Lists scenes in story order. A finished scene already listed is kept instead of its box version.</summary>
        [MenuItem("Pehli Tankhwah/Fill Build Settings")]
        public static void FillBuildSettings()
        {
            var listed = EditorBuildSettings.scenes.Select(s => s.path).ToList();
            var result = new List<string>();
            foreach (var name in GameFlow.Steps.SelectMany(s => new[] { s.World, s.Cut }).Where(n => n != null).Distinct())
            {
                string real = listed.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name
                                                         && !p.StartsWith(Folder) && File.Exists(p));
                string box = $"{Folder}/{name}.unity";
                if (real != null) result.Add(real);
                else if (File.Exists(box)) result.Add(box);
                else Debug.LogWarning($"No scene called {name} yet. The game will skip it.");
            }
            EditorBuildSettings.scenes = result.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }

        // ---------- scene helpers ----------

        static Scene Begin(Color ambient, float fogEnd = 0f)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fogEnd > 0f;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 5f;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.fogColor = new Color(0.035f, 0.03f, 0.045f);
            return scene;
        }

        static void End(Scene scene, string name) => EditorSceneManager.SaveScene(scene, $"{Folder}/{name}.unity");

        static void Screen<T>(string name) where T : Component
        {
            var scene = Begin(Color.black);
            NewCamera(Color.black);
            new GameObject(name).AddComponent<T>();
            End(scene, name);
        }

        static Camera NewCamera(Color background, float fov = 42f)
        {
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = fov;
            return cam;
        }

        static Transform Shot(Transform parent, string name, Vector3 from, Vector3 lookAt)
        {
            var shot = Child(parent, name);
            shot.position = from;
            shot.rotation = Quaternion.LookRotation(lookAt - from);
            return shot;
        }

        static GameObject Put(string name, Vector3 position, Vector3 size, Material material, float yaw = 0f) =>
            Box(null, name, position, size, material, Quaternion.Euler(0f, yaw, 0f));

        static void Bulb(Vector3 position, Color colour, float intensity, float range)
        {
            var light = new GameObject("Bulb").AddComponent<Light>();
            light.type = LightType.Point;
            light.transform.position = position;
            light.color = colour;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
        }

        static Transform Person(string name, Vector3 feet, float yaw, Material shirt, Material legs, bool sitting = false, Material mask = null)
        {
            var person = new GameObject(name).transform;
            float drop = sitting ? 0.45f : 0f;
            if (sitting) LocalBox(person, "Legs", new Vector3(0f, 0.45f, 0.22f), new Vector3(0.36f, 0.2f, 0.6f), legs);
            else LocalBox(person, "Legs", new Vector3(0f, 0.42f, 0f), new Vector3(0.32f, 0.84f, 0.22f), legs);
            LocalBox(person, "Torso", new Vector3(0f, 1.14f - drop, 0f), new Vector3(0.44f, 0.62f, 0.24f), shirt);
            LocalBox(person, "ArmL", new Vector3(-0.28f, 1.12f - drop, 0.08f), new Vector3(0.11f, 0.56f, 0.13f), shirt);
            LocalBox(person, "ArmR", new Vector3(0.28f, 1.12f - drop, 0.08f), new Vector3(0.11f, 0.56f, 0.13f), shirt);
            LocalBox(person, "Head", new Vector3(0f, 1.6f - drop, 0.02f), new Vector3(0.21f, 0.26f, 0.23f), skin);
            LocalBox(person, "Hair", new Vector3(0f, 1.72f - drop, -0.01f), new Vector3(0.23f, 0.09f, 0.25f), black);
            if (mask) MaskedFace(person, new Vector3(0f, 1.6f - drop, 0.02f));
            person.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            return person;
        }

        static CutscenePlayer.Moment Say(string line, int shot = -1, string sound = "", float pause = 0.5f) =>
            new CutscenePlayer.Moment { line = line, shot = shot, sound = sound, pause = pause };

        // ---------- scene 1 ----------

        static void BuildTitle()
        {
            var scene = Begin(new Color(0.42f, 0.3f, 0.26f));
            var haze = new Color(0.86f, 0.52f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = haze;
            Random.InitState(3);
            for (int x = -9; x <= 9; x++)
            for (int z = 0; z < 20; z++)
            {
                float h = Random.Range(6f, 17f) * (Random.value < 0.08f ? 1.8f : 1f);
                var at = new Vector3(x * 11f + Random.Range(-1f, 1f), h / 2f, z * 12f);
                Put("Block", at, new Vector3(Random.Range(7f, 10f), h, Random.Range(8f, 11f)), z % 3 == 0 ? kerb : building);
                if (Random.value < 0.6f) // rooftop water tank
                    Put("Tank", new Vector3(at.x + Random.Range(-2f, 2f), h + 0.8f, at.z), new Vector3(1.6f, 1.6f, 1.6f), car);
                if (Random.value < 0.15f)
                    Put("Window", new Vector3(at.x, h * 0.7f, at.z - 5.6f), new Vector3(1f, 1.2f, 0.1f), window);
            }
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.62f, 0.35f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(9f, 205f, 0f);

            var cam = NewCamera(haze, 48f);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 27f, -22f), Quaternion.Euler(11f, 4f, 0f));
            new GameObject("TitleScene").AddComponent<TitleScene>().cam = cam.transform;
            End(scene, "W_Title");
        }

        // ---------- scene 2 and the end of scene 8 ----------

        static void BuildHome()
        {
            var scene = Begin(new Color(0.16f, 0.14f, 0.15f));
            Room(4.4f, 4f, building);
            Put("Charpai", new Vector3(-1.4f, 0.4f, 1f), new Vector3(1f, 0.12f, 2f), cart);
            Put("Stove", new Vector3(1.6f, 0.4f, 1.5f), new Vector3(0.8f, 0.8f, 0.6f), kerb);
            Put("Shelf", new Vector3(1.6f, 1.7f, 1.85f), new Vector3(1f, 0.06f, 0.25f), cart);
            Put("Calendar", new Vector3(0.2f, 1.7f, 1.97f), new Vector3(0.4f, 0.5f, 0.02f), car);
            Put("CalendarMark", new Vector3(0.27f, 1.62f, 1.95f), new Vector3(0.07f, 0.07f, 0.02f), bikeRed);
            Put("Window", new Vector3(-2.18f, 1.6f, 0.2f), new Vector3(0.04f, 0.9f, 0.8f), window);
            Bulb(new Vector3(0.2f, 2.4f, 0.2f), new Color(1f, 0.72f, 0.4f), 5f, 8f);
            End(scene, "W_Home");
        }

        static void Room(float width, float depth, Material wall)
        {
            Put("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(width, 0.1f, depth), kerb);
            Put("Ceiling", new Vector3(0f, 2.75f, 0f), new Vector3(width, 0.1f, depth), wall);
            Put("WallBack", new Vector3(0f, 1.35f, depth / 2f + 0.05f), new Vector3(width, 2.7f, 0.1f), wall);
            Put("WallFront", new Vector3(0f, 1.35f, -depth / 2f - 0.05f), new Vector3(width, 2.7f, 0.1f), wall);
            Put("WallLeft", new Vector3(-width / 2f - 0.05f, 1.35f, 0f), new Vector3(0.1f, 2.7f, depth), wall);
            Put("WallRight", new Vector3(width / 2f + 0.05f, 1.35f, 0f), new Vector3(0.1f, 2.7f, depth), wall);
        }

        static void BuildHomeCut()
        {
            var scene = Begin(Color.black);
            Person("Bilal", new Vector3(-0.35f, 0f, 0.9f), 100f, car, black);
            Person("Sana", new Vector3(0.9f, 0f, 0.9f), -95f, cart, cart);
            var player = Cutscene("home", 0.45f, "fan", 0.35f,
                ("Wide", new Vector3(0.1f, 1.5f, -1.8f), new Vector3(0.25f, 1.2f, 1f)),
                ("Sana", new Vector3(-0.75f, 1.6f, 0.2f), new Vector3(0.9f, 1.5f, 0.95f)),
                ("Bilal", new Vector3(1.2f, 1.6f, 0.2f), new Vector3(-0.35f, 1.55f, 0.95f)),
                ("Calendar", new Vector3(0.25f, 1.7f, 1.1f), new Vector3(0.2f, 1.7f, 2f)));
            player.moments = new[]
            {
                Say("", 3, "", 2.5f),
                Say("Home_01", 0),
                Say("Home_02", 2),
                Say("Home_03", 1),
                Say("Home_04", 2),
                Say("Home_05", 1, "", 1f),
            };
            End(scene, "C_Home");
        }

        static void BuildWaitingCut()
        {
            var scene = Begin(Color.black);
            Person("Sana", new Vector3(0.55f, 0f, 0.5f), 200f, cart, cart, true);
            Put("Cloth", new Vector3(0.1f, 0.01f, 0.1f), new Vector3(1.2f, 0.02f, 0.9f), bikeRed);
            Put("PlateHers", new Vector3(0.4f, 0.04f, 0.1f), new Vector3(0.28f, 0.03f, 0.28f), car);
            Put("PlateHis", new Vector3(-0.25f, 0.04f, 0.1f), new Vector3(0.28f, 0.03f, 0.28f), car);
            var player = Cutscene("after", 0.55f, "fan", 0.5f,
                ("Plates", new Vector3(-0.3f, 0.75f, -0.9f), new Vector3(0.1f, 0f, 0.15f)),
                ("Sana", new Vector3(-0.7f, 1.1f, -1.2f), new Vector3(0.5f, 1.0f, 0.5f)));
            player.moments = new[] { Say("", 0, "", 4.5f), Say("", 1, "", 5f) };
            player.endHold = 1.5f;
            End(scene, "C_Waiting");
        }

        // ---------- leaving home ----------

        static SimpleMove Walk(Transform who, float metres)
        {
            var move = who.gameObject.AddComponent<SimpleMove>();
            move.offset = Vector3.forward * metres;
            move.seconds = 3f;
            return move;
        }

        static void BuildStreet()
        {
            var scene = Begin(new Color(0.72f, 0.64f, 0.58f));
            RenderSettings.fog = true;
            RenderSettings.fogStartDistance = 10f;
            RenderSettings.fogEndDistance = 70f;
            RenderSettings.fogColor = new Color(0.9f, 0.68f, 0.48f);
            Put("Lane", new Vector3(0f, -0.05f, 10f), new Vector3(5f, 0.1f, 60f), kerb);
            for (int i = 0; i < 6; i++)
            {
                Put("House", new Vector3(-4.5f, 3f, i * 9f - 12f), new Vector3(4f, 6f + i % 3, 8.8f), building);
                if (i != 1) Put("House", new Vector3(4.5f, 3f, i * 9f - 12f), new Vector3(4f, 7f - i % 2, 8.8f), building);
            }
            // Their home, with the open door Sana stands in.
            Put("HomeWallA", new Vector3(4.5f, 3f, -5.6f), new Vector3(4f, 6f, 3.7f), building);
            Put("HomeWallB", new Vector3(4.5f, 3f, -0.4f), new Vector3(4f, 6f, 3.7f), building);
            Put("HomeTop", new Vector3(4.5f, 4.1f, -3f), new Vector3(4f, 3.8f, 1.6f), building);
            Put("DoorInside", new Vector3(4f, 1.1f, -3f), new Vector3(0.1f, 2.2f, 1.5f), black);
            Put("Step", new Vector3(2.35f, 0.08f, -3f), new Vector3(0.5f, 0.16f, 1.4f), kerb);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.78f, 0.52f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, 150f, 0f);
            End(scene, "W_Street");
        }

        static void BuildMorningCut()
        {
            var scene = Begin(Color.black);
            var bike = new GameObject("Bike_Player").transform;
            MakeBike(bike, bikeRed).headlight.SetActive(false);
            bike.position = new Vector3(-0.2f, 0f, -2.6f);
            var rider = MakeRider(bike, "Bilal", 0.05f, skin, car);
            LocalBox(rider, "Hair", new Vector3(0f, 0.94f, 0.08f), new Vector3(0.24f, 0.08f, 0.26f), black);
            var leg = Child(bike, "KickLeg");
            LocalBox(leg, "Leg", new Vector3(0.22f, 0.6f, -0.05f), new Vector3(0.13f, 0.6f, 0.16f), black);
            var kick = leg.gameObject.AddComponent<SimpleMove>();
            kick.offset = new Vector3(0f, -0.28f, -0.1f);
            kick.seconds = 0.4f;
            kick.andBack = true;
            var leave = bike.gameObject.AddComponent<SimpleMove>();
            leave.offset = Vector3.forward * 26f;
            leave.seconds = 4f;

            var sana = Person("Sana", new Vector3(2.45f, 0.16f, -3f), -80f, cart, cart);
            var laugh = sana.gameObject.AddComponent<SimpleMove>();
            laugh.offset = Vector3.up * 0.035f;
            laugh.seconds = 0.22f;
            laugh.andBack = true;
            laugh.repeats = 9;

            var player = Cutscene("home", 0.45f, "city_day", 0.4f,
                ("Wide", new Vector3(-1.9f, 1.5f, -6.6f), new Vector3(0.9f, 1f, -2.4f)),
                ("Kick", new Vector3(1.1f, 0.6f, -1.7f), new Vector3(-0.1f, 0.5f, -2.6f)),
                ("Bilal", new Vector3(0.65f, 1.65f, -0.9f), new Vector3(-0.2f, 1.6f, -2.5f)),
                ("Sana", new Vector3(0.75f, 1.65f, -2.2f), new Vector3(2.4f, 1.65f, -3f)),
                ("Leaving", new Vector3(1.3f, 1.7f, -4.6f), new Vector3(-0.2f, 1f, 4f)));
            player.cam.backgroundColor = new Color(0.9f, 0.68f, 0.48f); // same as the haze in W_Street
            CutscenePlayer.Moment Kick(int shot, string sound, float pause)
            {
                var moment = Say("", shot, sound, pause);
                UnityEventTools.AddPersistentListener(moment.onStart, kick.Play);
                return moment;
            }
            var laughing = Say("Home_06", 3, "", 0.6f);
            UnityEventTools.AddPersistentListener(laughing.onStart, laugh.Play);
            var leaving = Say("", 4, "", 4f);
            UnityEventTools.AddPersistentListener(leaving.onStart, leave.Play);
            player.moments = new[]
            {
                Say("", 0, "", 1.2f),
                Kick(1, "kick_fail", 1.5f),
                Kick(2, "kick_fail", 1.7f),
                laughing,
                Kick(1, "engine_start", 1.9f),
                leaving,
            };
            End(scene, "C_Morning");
        }

        // ---------- scene 3 ----------

        static void BuildOffice()
        {
            var scene = Begin(new Color(0.12f, 0.14f, 0.16f));
            Room(4f, 3.6f, kerb);
            Put("Desk", new Vector3(0f, 0.72f, 0.4f), new Vector3(1.7f, 0.08f, 0.8f), cart);
            Put("DeskFront", new Vector3(0f, 0.36f, 0.1f), new Vector3(1.6f, 0.7f, 0.05f), cart);
            Put("Computer", new Vector3(-0.55f, 0.98f, 0.55f), new Vector3(0.45f, 0.42f, 0.4f), car, 20f);
            Put("Files", new Vector3(0.6f, 0.86f, 0.55f), new Vector3(0.3f, 0.2f, 0.36f), building, 8f);
            Put("TubeLight", new Vector3(0f, 2.6f, 0.4f), new Vector3(1.2f, 0.06f, 0.08f), lampOn);
            Bulb(new Vector3(0f, 2.4f, 0.3f), new Color(0.82f, 0.95f, 1f), 5f, 8f);
            End(scene, "W_Office");
        }

        static void BuildOfficeCut()
        {
            var scene = Begin(Color.black);
            Person("Boss", new Vector3(0f, 0f, 1.1f), 180f, building, black, true);
            Person("Bilal", new Vector3(0.1f, 0f, -0.55f), 0f, car, black);
            Put("Envelope", new Vector3(0.1f, 0.775f, 0.2f), new Vector3(0.24f, 0.02f, 0.12f), window, 12f);
            var player = Cutscene("", 0f, "tube_buzz", 0.35f,
                ("Envelope", new Vector3(0.45f, 1.25f, -0.35f), new Vector3(0.1f, 0.78f, 0.22f)),
                ("Boss", new Vector3(0.12f, 1.5f, -0.3f), new Vector3(0f, 1.1f, 1.1f)),
                ("Bilal", new Vector3(-0.5f, 1.4f, 1.0f), new Vector3(0.1f, 1.5f, -0.55f)));
            player.moments = new[]
            {
                Say("Office_01", 1, "paper"),
                Say("", 0, "paper", 1.6f),
                Say("Office_02", 2),
                Say("Office_03", 1),
                Say("", 2, "", 1.6f),
            };
            End(scene, "C_Office");
        }

        static CutscenePlayer Cutscene(string music, float musicVolume, string ambience, float ambienceVolume,
            params (string name, Vector3 from, Vector3 to)[] shots)
        {
            var player = new GameObject("CutscenePlayer").AddComponent<CutscenePlayer>();
            player.music = music;
            player.musicVolume = musicVolume;
            player.ambience = ambience;
            player.ambienceVolume = ambienceVolume;
            player.cam = NewCamera(Color.black);
            player.shots = shots.Select(s => Shot(player.transform, "Shot_" + s.name, s.from, s.to)).ToArray();
            return player;
        }

        // ---------- scenes 7 and 8 ----------

        static void BuildLane()
        {
            var scene = Begin(new Color(0.07f, 0.07f, 0.11f), 45f);
            Put("Road", new Vector3(0f, -0.05f, 8f), new Vector3(5f, 0.1f, 50f), road);
            for (int i = 0; i < 5; i++)
            {
                Put("Wall", new Vector3(-4.5f, 4f, i * 10f - 10f), new Vector3(4f, 8f + i % 2 * 3f, 9.8f), building);
                Put("Wall", new Vector3(4.5f, 4f, i * 10f - 10f), new Vector3(4f, 9f - i % 3 * 2f, 9.8f), building);
            }
            End(scene, "W_Lane");
        }

        static void BuildChoiceCut()
        {
            var scene = Begin(Color.black);
            var bilalBike = new GameObject("Bike_Player").transform;
            MakeBike(bilalBike, bikeRed).headlight.SetActive(false);
            bilalBike.SetPositionAndRotation(new Vector3(-0.9f, 0f, 0.2f), Quaternion.Euler(0f, 8f, 0f));
            var bilal = Person("Bilal", new Vector3(0f, 0f, 0f), 0f, car, black);
            var kneeling = Person("Bilal_Kneeling", new Vector3(0f, -0.35f, 0f), 0f, car, black, true);
            kneeling.gameObject.SetActive(false);
            var rider = Person("Robber_1", new Vector3(-0.75f, 0f, 6.4f), 180f, black, black, false, black);
            var gunman = Person("Robber_2", new Vector3(0.35f, 0f, 5.2f), 180f, black, black, false, black);
            LocalBox(gunman, "Pistol", new Vector3(0.28f, 1.35f, 0.55f), new Vector3(0.04f, 0.12f, 0.2f), kerb);
            LocalBox(gunman, "PistolArm", new Vector3(0.28f, 1.33f, 0.25f), new Vector3(0.11f, 0.11f, 0.5f), black);

            var robberBike = new GameObject("Bike_Robber").transform;
            foreach (var lamp in MakeBike(robberBike, black).headlight.GetComponentsInChildren<Light>()) lamp.intensity = 35f;
            Bulb(new Vector3(1.6f, 3.2f, 1.2f), new Color(0.55f, 0.65f, 0.95f), 3f, 7f);
            // Enough light on the two faces to read the eyes.
            Bulb(new Vector3(0.3f, 2.1f, 1.8f), new Color(0.7f, 0.8f, 1f), 2.5f, 4f);
            Bulb(new Vector3(-0.4f, 2f, 3.4f), new Color(0.7f, 0.8f, 1f), 1.5f, 2.5f);
            robberBike.SetPositionAndRotation(new Vector3(0.1f, 0f, 8f), Quaternion.Euler(0f, 180f, 0f));

            var lit = new GameObject("WindowLight").transform;
            var pane = Put("Pane", new Vector3(2.46f, 4.2f, 3.5f), new Vector3(0.06f, 1f, 0.9f), window);
            pane.transform.SetParent(lit, true);
            var glow = Child(lit, "Glow").gameObject.AddComponent<Light>();
            glow.transform.position = new Vector3(1.9f, 4f, 3.4f);
            glow.color = new Color(1f, 0.75f, 0.4f);
            glow.intensity = 12f;
            glow.range = 9f;

            var choice = new GameObject("ChoiceScene").AddComponent<ChoiceScene>();
            choice.cam = NewCamera(RenderSettings.fogColor);
            choice.windowLight = lit.gameObject;
            var walk1 = Walk(rider, 2f);
            var walk2 = Walk(gunman, 2.5f);
            UnityEventTools.AddPersistentListener(choice.onArrive, walk1.Play);
            UnityEventTools.AddPersistentListener(choice.onArrive, walk2.Play);
            choice.shotArrive = Shot(choice.transform, "Shot_Arrive", new Vector3(1.3f, 0.7f, 0.3f), new Vector3(-0.1f, 1.2f, 6f));
            choice.shotFace1 = Shot(choice.transform, "Shot_Face1", new Vector3(-0.55f, 1.62f, 3.45f), new Vector3(-0.75f, 1.6f, 4.4f));
            choice.shotFace2 = Shot(choice.transform, "Shot_Face2", new Vector3(0.12f, 1.62f, 1.85f), new Vector3(0.35f, 1.6f, 2.7f));
            choice.shotRobbers = Shot(choice.transform, "Shot_Robbers", new Vector3(0.95f, 1.65f, -0.9f), new Vector3(0f, 1.25f, 3.2f));
            choice.shotBilal = Shot(choice.transform, "Shot_Bilal", new Vector3(0.75f, 1.55f, 1.6f), new Vector3(0f, 1.5f, 0f));
            choice.shotChoice = Shot(choice.transform, "Shot_Choice", new Vector3(0.05f, 1.55f, 0.35f), new Vector3(0.3f, 1.4f, 2.7f));
            choice.shotGive = Shot(choice.transform, "Shot_Give", new Vector3(-2.2f, 1.5f, 2.6f), new Vector3(0.2f, 1.1f, 1.2f));
            choice.shotCry = Shot(choice.transform, "Shot_Cry", new Vector3(0.5f, 0.9f, 1.5f), new Vector3(0f, 0.75f, 0f));
            choice.shotRefuse = Shot(choice.transform, "Shot_Refuse", new Vector3(0.4f, 1.5f, 1.1f), new Vector3(0f, 1.5f, 0f));
            UnityEventTools.AddBoolPersistentListener(choice.onCry, bilal.gameObject.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(choice.onCry, kneeling.gameObject.SetActive, true);
            End(scene, "C_Choice");
        }

        static void BuildAfterCut()
        {
            var scene = Begin(Color.black);
            var phone = Put("Phone", new Vector3(0f, 0.015f, 0f), new Vector3(0.09f, 0.015f, 0.18f), black, 24f);
            Put("Tiffin", new Vector3(0.42f, 0.09f, 0.35f), new Vector3(0.18f, 0.18f, 0.18f), car, 35f);
            var glow = new GameObject("PhoneGlow").transform;
            var light = Child(glow, "Light").gameObject.AddComponent<Light>();
            light.transform.position = new Vector3(0f, 0.3f, 0f);
            light.color = new Color(0.6f, 0.8f, 1f);
            light.intensity = 0.05f;
            light.range = 3f;

            var cam = NewCamera(RenderSettings.fogColor, 38f);
            cam.nearClipPlane = 0.01f;
            cam.transform.position = new Vector3(0.35f, 0.55f, -1.25f);
            cam.transform.LookAt(new Vector3(0f, 0.0245f, 0f));

            var display = Child(null, "PhoneDisplay");
            display.SetPositionAndRotation(new Vector3(0f, 0.0245f, 0f), Quaternion.LookRotation(Vector3.down, phone.transform.forward));
            var after = new GameObject("AfterScene").AddComponent<AfterScene>();
            after.cam = cam;
            after.phone = display.gameObject.AddComponent<PhoneDisplay>();
            after.phoneGlow = glow.gameObject;
            // Straight above the glass, turned so the phone stands upright in the picture.
            after.closeUp = Child(after.transform, "CloseUp");
            after.closeUp.position = new Vector3(0f, 0.0245f, 0f) + new Vector3(0f, 0.36f, 0f) - phone.transform.forward * 0.03f;
            after.closeUp.rotation = Quaternion.LookRotation(new Vector3(0f, 0.0245f, 0f) - after.closeUp.position, phone.transform.forward);
            End(scene, "C_After");
        }
    }
}
