using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PehliTankhwah.EditorTools
{
    /// <summary>Builds the whole chase out of boxes, so the code can be tested without any art.</summary>
    public static partial class GreyBoxBuilder
    {
        public const string ScenePath = "Assets/GreyBox/W_Chase.unity";
        const string Folder = "Assets/GreyBox";

        static Material road, kerb, building, window, lampOn, bikeRed, black, skin, car, cart, eye;

        static void BuildChase()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Random.InitState(7);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 15f;
            RenderSettings.fogEndDistance = 110f;
            RenderSettings.fogColor = new Color(0.035f, 0.03f, 0.045f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.11f, 0.16f);
            RenderSettings.skybox = null;

            var path = MakePath();
            var player = MakePlayer(path);
            var chaser = MakeChaser(path, player);
            var director = MakeDirector(path, player, chaser);
            var traffic = MakeTraffic(path, player, director);
            chaser.traffic = traffic;
            var lamps = MakeStreet(path, director);
            MakeObstacles(path);
            var follow = MakeCameras(player, director);
            MakeIntro(director, chaser, traffic, follow);

            var shedding = director.gameObject.AddComponent<LoadShedding>();
            shedding.director = director;
            shedding.player = player;
            shedding.lamps = lamps;

            var shake = director.gameObject.AddComponent<ShakeOff>();
            shake.director = director;
            shake.bike = player;
            var sound = director.gameObject.AddComponent<ChaseAudio>();
            sound.director = director;
            sound.bike = player;
            sound.kick = director.kick;
            sound.shakeOff = shake;
            sound.traffic = traffic;

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Grey-box chase built. Road length {path.Length:0} m.");
        }

        // ---------- road ----------

        static ChasePath MakePath()
        {
            var root = new GameObject("ChasePath");
            var path = root.AddComponent<ChasePath>();
            Vector3 p = Vector3.zero;
            for (int i = 0; i <= 52; i++)
            {
                Child(root.transform, $"P_{i:00}").position = p;
                float heading = Mathf.Sin(i * 0.62f) * 42f + Mathf.Sin(i * 0.23f) * 18f;
                p += Quaternion.Euler(0f, heading, 0f) * Vector3.forward * 60f;
            }
            path.Rebuild();
            return path;
        }

        static float HalfWidthAt(ChaseDirector director, float d)
        {
            // BeatAt only works in Play mode, so read the beats directly.
            float width = 4f, best = float.MinValue;
            foreach (var beat in director.GetComponentsInChildren<ChaseBeat>())
            {
                float start = director.path.ClosestDistance(beat.transform.position);
                if (start <= d && start > best) { best = start; width = beat.halfWidth; }
            }
            return width;
        }

        static Transform MakeStreet(ChasePath path, ChaseDirector director)
        {
            var street = new GameObject("Street").transform;
            var lamps = new GameObject("StreetLights").transform;
            const float chunk = 40f;
            var container = ScriptableObject.CreateInstance<MeshHolder>();
            AssetDatabase.CreateAsset(container, Folder + "/RoadMeshes.asset");
            for (float s = 0f; s < path.Length - 1f; s += chunk)
            {
                float end = Mathf.Min(s + chunk, path.Length);
                var mesh = RoadChunk(path, s, end, HalfWidthAt(director, s), HalfWidthAt(director, end));
                AssetDatabase.AddObjectToAsset(mesh, container);
                var go = Child(street, $"Road_{s:0000}").gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = road;
                go.isStatic = true;
            }

            for (float s = 0f; s < path.Length; s += 13f)
            {
                float half = HalfWidthAt(director, s);
                for (int side = -1; side <= 1; side += 2)
                {
                    float depth = Random.Range(8f, 12f), height = Random.Range(7f, 20f);
                    var facing = Quaternion.LookRotation(path.Forward(s));
                    Vector3 at = path.Position(s, side * (half + 1.6f + depth / 2f));
                    var block = Box(street, "Building", at + Vector3.up * height / 2f,
                        new Vector3(depth, height, 12.4f), building, facing);
                    block.isStatic = true;
                    Vector3 face = path.Position(s, side * (half + 1.55f));
                    for (int floor = 0; floor < 4; floor++)
                    {
                        if (Random.value > 0.35f) continue;
                        float y = 3.5f + floor * 3.2f;
                        if (y > height - 1f) break;
                        Box(street, "Window", face + Vector3.up * y + facing * Vector3.forward * Random.Range(-4f, 4f),
                            new Vector3(0.1f, 1.1f, 1.3f), window, facing).isStatic = true;
                    }
                    Box(street, "Kerb", path.Position(s, side * (half + 0.6f)) + Vector3.up * 0.1f,
                        new Vector3(1.2f, 0.2f, 13.2f), kerb, facing).isStatic = true;
                }
            }

            // No lamps in the last lane: that darkness is the point.
            int index = 0;
            for (float s = 20f; s < director.path.ClosestDistance(director.stallPoint.position) - 60f; s += 36f, index++)
            {
                int side = index % 2 == 0 ? -1 : 1;
                float half = HalfWidthAt(director, s);
                var lamp = Child(lamps, $"Lamp_{index:00}");
                lamp.position = path.Position(s, side * (half + 0.7f));
                lamp.rotation = Quaternion.LookRotation(path.Forward(s));
                Box(lamp, "Pole", lamp.position + Vector3.up * 3f, new Vector3(0.14f, 6f, 0.14f), kerb, lamp.rotation);
                Vector3 head = path.Position(s, side * (half - 0.4f)) + Vector3.up * 6f;
                Box(lamp, "Head", head, new Vector3(0.9f, 0.12f, 0.3f), lampOn, lamp.rotation);
                var light = Child(lamp, "Light");
                light.position = head + Vector3.down * 0.2f;
                light.rotation = Quaternion.Euler(90f, 0f, 0f);
                AddSpot(light, new Color(1f, 0.62f, 0.28f), 90f, 15f, 125f);
            }
            return lamps;
        }

        static Mesh RoadChunk(ChasePath path, float from, float to, float widthFrom, float widthTo)
        {
            const int steps = 10;
            var vertices = new Vector3[(steps + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[steps * 6];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, s = Mathf.Lerp(from, to, t), half = Mathf.Lerp(widthFrom, widthTo, t) + 0.3f;
                vertices[i * 2] = path.Position(s, -half);
                vertices[i * 2 + 1] = path.Position(s, half);
                normals[i * 2] = normals[i * 2 + 1] = Vector3.up;
                uv[i * 2] = new Vector2(0f, s / 8f);
                uv[i * 2 + 1] = new Vector2(1f, s / 8f);
                if (i == steps) break;
                int v = i * 2, k = i * 6;
                triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
            }
            var mesh = new Mesh { name = $"Road_{from:0000}", vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        static void MakeObstacles(ChasePath path)
        {
            var root = new GameObject("Obstacles").transform;
            int i = 0;
            for (float s = 1350f; s < 1860f; s += 34f, i++) // market carts
            {
                if (s > 1550f && s < 1690f) continue; // clear road for the grab
                AddHazard(Box(root, "Cart", path.Position(s, i % 2 == 0 ? -1.2f : 1.2f) + Vector3.up * 0.6f,
                    new Vector3(1.2f, 1.2f, 1.9f), cart, Quaternion.LookRotation(path.Forward(s))), 0.45f);
            }
            i = 0;
            for (float s = 2050f; s < 2420f; s += 52f, i++) // flyover barriers
                AddHazard(Box(root, "Barrier", path.Position(s, i % 2 == 0 ? 1.9f : -1.9f) + Vector3.up * 0.5f,
                    new Vector3(3.2f, 1f, 0.6f), kerb, Quaternion.LookRotation(path.Forward(s))), 0.5f);
        }

        // ---------- actors ----------

        static BikeController MakePlayer(ChasePath path)
        {
            var bike = new GameObject("Bike_Player").AddComponent<BikeController>();
            bike.path = path;
            var lean = Child(bike.transform, "LeanRoot");
            var parts = MakeBike(lean, bikeRed);
            MakeRider(lean, "Seat_Rider", 0.05f, skin, window);
            bike.leanRoot = lean;
            bike.handle = parts.handle;
            bike.frontWheel = parts.front;
            bike.rearWheel = parts.rear;

            var hit = bike.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0f, 0.8f, 0f);
            hit.size = new Vector3(0.6f, 1.4f, 1.9f);
            return bike;
        }

        static ChaserAI MakeChaser(ChasePath path, BikeController player)
        {
            var chaser = new GameObject("Bike_Robber").AddComponent<ChaserAI>();
            chaser.path = path;
            chaser.player = player;
            var visuals = Child(chaser.transform, "Visuals");
            var parts = MakeBike(visuals, black);
            MakeRider(visuals, "Seat_Rider", 0.2f, skin, black, true);
            var gunman = MakeRider(visuals, "Seat_Passenger", -0.4f, skin, black, true);
            LocalBox(gunman, "Arm", new Vector3(0.3f, 0.63f, 0.12f), new Vector3(0.11f, 0.11f, 0.35f), black);
            LocalBox(gunman, "Pistol", new Vector3(0.3f, 0.72f, 0.35f), new Vector3(0.04f, 0.13f, 0.2f), kerb);
            LocalBox(gunman, "SnatchedPhone", new Vector3(-0.3f, 0.5f, 0.3f), new Vector3(0.08f, 0.15f, 0.015f), lampOn);
            chaser.visuals = visuals.gameObject;
            chaser.headlight = parts.headlight;
            return chaser;
        }

        static (Transform front, Transform rear, Transform handle, GameObject headlight) MakeBike(Transform parent, Material body)
        {
            Transform Wheel(string name, float z)
            {
                var pivot = Child(parent, name);
                pivot.localPosition = new Vector3(0f, 0.3f, z);
                var tyre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(tyre.GetComponent<Collider>());
                tyre.name = "Tyre";
                tyre.transform.SetParent(pivot, false);
                tyre.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tyre.transform.localScale = new Vector3(0.6f, 0.05f, 0.6f);
                tyre.GetComponent<Renderer>().sharedMaterial = black;
                return pivot;
            }

            var front = Wheel("FrontWheel", 0.62f);
            var rear = Wheel("RearWheel", -0.62f);
            LocalBox(parent, "Body", new Vector3(0f, 0.68f, 0.05f), new Vector3(0.24f, 0.32f, 0.9f), body);
            LocalBox(parent, "Seat", new Vector3(0f, 0.86f, -0.3f), new Vector3(0.26f, 0.08f, 0.75f), black);
            var handle = Child(parent, "Handle");
            handle.localPosition = new Vector3(0f, 1.05f, 0.45f);
            LocalBox(handle, "Bar", Vector3.zero, new Vector3(0.75f, 0.05f, 0.05f), black);
            LocalBox(handle, "Mirror_L", new Vector3(-0.34f, 0.2f, 0f), new Vector3(0.12f, 0.1f, 0.02f), window);
            LocalBox(handle, "Mirror_R", new Vector3(0.34f, 0.2f, 0f), new Vector3(0.12f, 0.1f, 0.02f), window);

            var headlight = Child(handle, "Headlight");
            headlight.localPosition = new Vector3(0f, -0.08f, 0.16f);
            LocalBox(headlight, "Glow", Vector3.zero, new Vector3(0.16f, 0.16f, 0.04f), lampOn);
            var beam = Child(headlight, "Beam");
            beam.localPosition = new Vector3(0f, 0f, 0.05f);
            beam.localRotation = Quaternion.Euler(6f, 0f, 0f);
            AddSpot(beam, new Color(0.85f, 0.92f, 1f), 260f, 45f, 55f);
            return (front, rear, handle, headlight.gameObject);
        }

        static Transform MakeRider(Transform parent, string name, float z, Material head, Material shirt, bool masked = false)
        {
            var seat = Child(parent, name);
            seat.localPosition = new Vector3(0f, 0.9f, z - 0.2f);
            LocalBox(seat, "Torso", new Vector3(0f, 0.33f, 0.05f), new Vector3(0.4f, 0.6f, 0.24f), shirt);
            LocalBox(seat, "Head", new Vector3(0f, 0.8f, 0.1f), new Vector3(0.22f, 0.26f, 0.24f), head);
            if (masked) MaskedFace(seat, new Vector3(0f, 0.8f, 0.1f));
            return seat;
        }

        /// <summary>Cloth over the mouth and head. Only the eyes show.</summary>
        static void MaskedFace(Transform parent, Vector3 head)
        {
            LocalBox(parent, "Cloth", head + new Vector3(0f, -0.07f, 0.005f), new Vector3(0.24f, 0.15f, 0.26f), black);
            LocalBox(parent, "Hood", head + new Vector3(0f, 0.11f, -0.005f), new Vector3(0.25f, 0.09f, 0.27f), black);
            for (int side = -1; side <= 1; side += 2)
            {
                LocalBox(parent, "Eye", head + new Vector3(side * 0.05f, 0.03f, 0.121f), new Vector3(0.05f, 0.022f, 0.006f), eye);
                LocalBox(parent, "Pupil", head + new Vector3(side * 0.05f, 0.03f, 0.125f), new Vector3(0.018f, 0.022f, 0.006f), black);
                LocalBox(parent, "Brow", head + new Vector3(side * 0.05f, 0.052f, 0.124f), new Vector3(0.062f, 0.014f, 0.01f), black);
            }
        }

        static void MakeIntro(ChaseDirector director, ChaserAI chaser, TrafficSpawner traffic, ChaseCamera follow)
        {
            Transform View(string name, Vector3 from, Vector3 to)
            {
                var view = Child(chaser.transform, name);
                view.localPosition = from;
                view.localRotation = Quaternion.LookRotation(to - from);
                return view;
            }

            var lamp = Child(chaser.transform, "FaceLight").gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.transform.localPosition = new Vector3(0.6f, 1.9f, 1.0f);
            lamp.color = new Color(0.75f, 0.85f, 1f);
            lamp.intensity = 5f;
            lamp.range = 4f;
            lamp.gameObject.SetActive(false);

            var intro = director.gameObject.AddComponent<RobberIntro>();
            intro.director = director;
            intro.cam = follow;
            intro.traffic = traffic;
            intro.faceLight = lamp.gameObject;
            // Heads are near (0, 1.7, 0.1) for the rider and (0, 1.7, -0.5) for the gunman.
            intro.shots = new[]
            {
                new RobberIntro.FaceShot { view = View("Shot_Arrive", new Vector3(1.1f, 0.6f, 7f), new Vector3(0f, 1.2f, 0f)), seconds = 2.4f, fieldOfView = 34f, creep = 2.2f },
                new RobberIntro.FaceShot { view = View("Shot_Rider", new Vector3(0.22f, 1.72f, 1.35f), new Vector3(0f, 1.7f, 0.1f)), seconds = 1.8f, fieldOfView = 26f, creep = 0.2f },
                new RobberIntro.FaceShot { view = View("Shot_Gunman", new Vector3(0.8f, 1.82f, 0.45f), new Vector3(0.08f, 1.74f, -0.45f)), seconds = 2.2f, fieldOfView = 28f, creep = 0.15f },
            };
            director.intro = intro;
        }

        static ChaseDirector MakeDirector(ChasePath path, BikeController player, ChaserAI chaser)
        {
            var director = new GameObject("ChaseDirector").AddComponent<ChaseDirector>();
            director.path = path;
            director.bike = player;
            director.chaser = chaser;
            director.kick = player.gameObject.AddComponent<KickStart>();

            void Beat(string name, float at, ChasePhase phase, float gap, float speed, float half, float cars, bool mirror = false, bool grab = false)
            {
                var beat = Child(director.transform, name).gameObject.AddComponent<ChaseBeat>();
                beat.transform.position = path.Position(at);
                beat.phase = phase;
                beat.targetGap = gap;
                beat.maxSpeed = speed;
                beat.halfWidth = half;
                beat.traffic = cars;
                beat.breaksMirror = mirror;
                beat.grab = grab;
            }

            Beat("Beat_00_Calm", 0f, ChasePhase.Calm, 60f, 15f, 4f, 0.5f);
            Beat("Beat_00_Followed", 300f, ChasePhase.Followed, 32f, 16f, 4f, 0.25f);
            Beat("Beat_01_Main", 700f, ChasePhase.Chase, 15f, 25f, 4f, 0.7f);
            Beat("Beat_02_Market", 1300f, ChasePhase.Chase, 8f, 20f, 2f, 0f);
            Beat("Beat_02_Grab", 1560f, ChasePhase.Chase, 8f, 20f, 2f, 0f, false, true);
            Beat("Beat_03_Mirror", 1900f, ChasePhase.Chase, 8f, 24f, 4f, 0f, true);
            Beat("Beat_04_Flyover", 2000f, ChasePhase.Chase, 25f, 28f, 4f, 0f);
            Beat("Beat_05_FalseEscape", 2450f, ChasePhase.FalseEscape, 80f, 16f, 2.5f, 0f);

            var stall = new GameObject("StallPoint").transform;
            stall.position = path.Position(2800f);
            director.stallPoint = stall;
            return director;
        }

        static TrafficSpawner MakeTraffic(ChasePath path, BikeController player, ChaseDirector director)
        {
            var spawner = new GameObject("Traffic").AddComponent<TrafficSpawner>();
            spawner.path = path;
            spawner.player = player;
            spawner.director = director;
            spawner.prefabs = new[]
            {
                VehiclePrefab("Rickshaw", new Vector3(1.3f, 1.7f, 2.6f), cart),
                VehiclePrefab("Hatchback", new Vector3(1.6f, 1.4f, 3.6f), car),
                VehiclePrefab("Minibus", new Vector3(2f, 2.6f, 6.5f), bikeRed),
            };
            return spawner;
        }

        static TrafficVehicle VehiclePrefab(string name, Vector3 size, Material material)
        {
            var root = new GameObject(name);
            root.AddComponent<Rigidbody>().isKinematic = true;
            root.AddComponent<Hazard>();
            var vehicle = root.AddComponent<TrafficVehicle>();
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * size.y / 2f;
            collider.size = size;
            LocalBox(root.transform, "Body", Vector3.up * (size.y / 2f + 0.15f), size, material);
            LocalBox(root.transform, "Lamps", new Vector3(0f, 0.7f, size.z / 2f), new Vector3(size.x * 0.8f, 0.14f, 0.05f), lampOn);
            LocalBox(root.transform, "TailLamps", new Vector3(0f, 0.7f, -size.z / 2f), new Vector3(size.x * 0.8f, 0.14f, 0.05f), bikeRed);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<TrafficVehicle>();
        }

        static ChaseCamera MakeCameras(BikeController player, ChaseDirector director)
        {
            var main = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = main.AddComponent<Camera>();
            Dark(cam, 160f);
            main.AddComponent<AudioListener>();
            var follow = main.AddComponent<ChaseCamera>();
            follow.bike = player;
            follow.director = director;

            var mirror = Child(player.transform, "MirrorCamera");
            mirror.localPosition = new Vector3(0f, 1.6f, -1.2f);
            mirror.localRotation = Quaternion.Euler(3f, 180f, 0f);
            var back = mirror.gameObject.AddComponent<Camera>();
            Dark(back, 110f);
            back.fieldOfView = 24f;
            back.depth = -2;

            var hud = new GameObject("ChaseHud").AddComponent<ChaseHud>();
            hud.director = director;
            hud.bike = player;
            hud.mirrorCamera = back;
            return follow;
        }

        static void Dark(Camera cam, float far)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = far;
        }

        // ---------- helpers ----------

        static void AddHazard(GameObject go, float loss)
        {
            go.AddComponent<BoxCollider>();
            go.AddComponent<Hazard>().speedLoss = loss;
        }

        static void AddSpot(Transform at, Color colour, float intensity, float range, float angle)
        {
            var light = at.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = colour;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.5f;
            light.shadows = LightShadows.None;
        }

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = size;
            go.transform.SetParent(parent, true);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static void LocalBox(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = Box(parent, name, Vector3.zero, size, material, Quaternion.identity);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.identity;
        }

        static void MakeMaterials()
        {
            road = Mat("Road", new Color(0.12f, 0.12f, 0.13f), 0.55f);
            kerb = Mat("Concrete", new Color(0.35f, 0.34f, 0.32f));
            building = Mat("Building", new Color(0.3f, 0.26f, 0.23f));
            window = Mat("Window", new Color(0.85f, 0.75f, 0.55f), 0f, new Color(0.5f, 0.33f, 0.12f));
            lampOn = Mat("LampOn", Color.white, 0f, new Color(3f, 2.4f, 1.6f));
            bikeRed = Mat("Red", new Color(0.5f, 0.08f, 0.06f), 0.4f);
            black = Mat("Black", new Color(0.02f, 0.02f, 0.02f), 0.3f);
            skin = Mat("Skin", new Color(0.5f, 0.33f, 0.22f));
            car = Mat("Car", new Color(0.5f, 0.52f, 0.55f), 0.6f);
            eye = Mat("Eye", new Color(0.9f, 0.88f, 0.84f), 0.5f);
            cart = Mat("Cart", new Color(0.25f, 0.4f, 0.16f));
        }

        static Material Mat(string name, Color colour, float smoothness = 0.1f, Color? glow = null)
        {
            string file = $"{Folder}/GB_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit"));
                AssetDatabase.CreateAsset(material, file);
            }
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", smoothness);
            if (glow.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", glow.Value);
                material.SetColor("_EmissiveColor", glow.Value);
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
