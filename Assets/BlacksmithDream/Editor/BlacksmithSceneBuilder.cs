using System.IO;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using BlacksmithDream.UI;
using BlacksmithDream.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlacksmithDream.EditorTools
{
    public static class BlacksmithSceneBuilder
    {
        private const string RootDir = "Assets/BlacksmithDream";
        private const string MaterialsDir = RootDir + "/Materials";
        private const string SpritesDir = RootDir + "/Sprites";
        private const string ResourcesDir = RootDir + "/Resources";
        private const string ScenesDir = RootDir + "/Scenes";
        private const string ConfigAssetPath = ResourcesDir + "/PrototypeConfig.asset";
        private const string MainScenePath = ScenesDir + "/MainGame.unity";

        [MenuItem("BlacksmithDream/Build Stage 1 Prototype Scene")]
        public static void BuildStage1SceneMenu()
        {
            BuildStage1SceneInternal();
            Debug.Log("[BlacksmithSceneBuilder] Stage 1 prototype scene built successfully.");
        }

        public static void BuildStage1SceneBatch()
        {
            BuildStage1SceneInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BlacksmithSceneBuilder] Batch build completed.");
        }

        private static void BuildStage1SceneInternal()
        {
            EnsureDirectories();
            ConfigureProjectSettings();

            var config = LoadOrCreateConfig();
            var mats = CreateOrLoadMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Environment
            SetupLighting();
            BuildEnvironment(mats, config);

            // 2. Core GameManager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            SetPrivateField(gm, "config", config);

            // 3. Blacksmith Player
            var blacksmith = BuildBlacksmith(mats);

            // 4. Camera (3D Quarter-View Follow)
            BuildCamera(blacksmith.transform, config);

            // 5. Stations (12 o'clock Mine, 9 o'clock Forge)
            var mineStation = BuildMineStation(mats, config, blacksmith);
            var forgeStation = BuildForgeStation(mats, config, blacksmith);

            // 6. UI Canvas & EventSystem
            BuildEventSystem();
            BuildUiCanvas(blacksmith, mineStation, forgeStation);

            // 7. Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            AssetDatabase.SaveAssets();
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(SpritesDir);
            Directory.CreateDirectory(ResourcesDir);
            Directory.CreateDirectory(ScenesDir);
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.companyName = "BlacksmithStudio";
            PlayerSettings.productName = "BlacksmithDream";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        private static PrototypeConfig LoadOrCreateConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<PrototypeConfig>(ConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<PrototypeConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
                EditorUtility.SetDirty(cfg);
            }
            return cfg;
        }

        private class PaletteMaterials
        {
            public Material Grass;
            public Material Dirt;
            public Material Stone;
            public Material StoneDark;
            public Material PadRing;
            public Material Wood;
            public Material WoodDark;
            public Material RoofTerracotta;
            public Material FireGlow;
            public Material IronMetal;
            public Material BrassGold;
            public Material Skin;
            public Material RedHair;
            public Material TealShirt;
            public Material LeatherApron;
            public Material Foliage;
            public Material BannerRed;
        }

        private static PaletteMaterials CreateOrLoadMaterials()
        {
            return new PaletteMaterials
            {
                Grass = CreateMat("Mat_Grass", new Color(0.42f, 0.72f, 0.23f)),
                Dirt = CreateMat("Mat_Dirt", new Color(0.84f, 0.62f, 0.34f)),
                Stone = CreateMat("Mat_Stone", new Color(0.62f, 0.64f, 0.68f)),
                StoneDark = CreateMat("Mat_StoneDark", new Color(0.36f, 0.39f, 0.45f)),
                PadRing = CreateMat("Mat_PadRing", new Color(0.84f, 0.78f, 0.66f), enableEmission: true),
                Wood = CreateMat("Mat_Wood", new Color(0.58f, 0.35f, 0.16f)),
                WoodDark = CreateMat("Mat_WoodDark", new Color(0.36f, 0.21f, 0.10f)),
                RoofTerracotta = CreateMat("Mat_RoofTerracotta", new Color(0.84f, 0.35f, 0.19f)),
                FireGlow = CreateMat("Mat_FireGlow", new Color(1.0f, 0.52f, 0.08f), enableEmission: true, emission: new Color(1.6f, 0.65f, 0.08f)),
                IronMetal = CreateMat("Mat_IronMetal", new Color(0.33f, 0.37f, 0.44f), metallic: 0.65f, smoothness: 0.55f),
                BrassGold = CreateMat("Mat_BrassGold", new Color(0.95f, 0.76f, 0.22f), metallic: 0.5f, smoothness: 0.65f),
                Skin = CreateMat("Mat_Skin", new Color(0.95f, 0.73f, 0.56f)),
                RedHair = CreateMat("Mat_RedHair", new Color(0.78f, 0.28f, 0.12f)),
                TealShirt = CreateMat("Mat_TealShirt", new Color(0.14f, 0.64f, 0.69f)),
                LeatherApron = CreateMat("Mat_LeatherApron", new Color(0.45f, 0.24f, 0.12f)),
                Foliage = CreateMat("Mat_Foliage", new Color(0.24f, 0.58f, 0.20f)),
                BannerRed = CreateMat("Mat_BannerRed", new Color(0.76f, 0.18f, 0.16f))
            };
        }

        private static Material CreateMat(string name, Color color, float metallic = 0f, float smoothness = 0.25f, bool enableEmission = false, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");

            var mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (enableEmission)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", emission ?? Color.black);
            }

            if (existing == null)
                AssetDatabase.CreateAsset(mat, path);
            else
                EditorUtility.SetDirty(mat);

            return mat;
        }

        private static void SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.87f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.66f, 0.60f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.42f, 0.28f);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.95f, 0.84f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
        }

        private static void BuildEnvironment(PaletteMaterials mats, PrototypeConfig config)
        {
            var env = new GameObject("Environment");

            // Main grass ground
            var ground = CreatePrim(PrimitiveType.Cube, "GrassGround", env.transform, new Vector3(0f, -0.25f, 0f), new Vector3(28f, 0.5f, 28f), mats.Grass);
            DestroyImmediateSafe(ground.GetComponent<Collider>());

            // Dirt central plaza + paths to 12 o'clock Mine and 9 o'clock Forge
            CreatePrimNoCol(PrimitiveType.Cylinder, "CenterPlaza", env.transform, new Vector3(0f, 0.01f, 0f), new Vector3(5.6f, 0.02f, 5.6f), mats.Dirt);
            CreatePrimNoCol(PrimitiveType.Cube, "PathNorth", env.transform, new Vector3(0f, 0.015f, config.minePadPosition.z * 0.5f), new Vector3(2.4f, 0.03f, config.minePadPosition.z + 1.0f), mats.Dirt);
            CreatePrimNoCol(PrimitiveType.Cube, "PathWest", env.transform, new Vector3(config.forgePadPosition.x * 0.5f, 0.015f, 0f), new Vector3(Mathf.Abs(config.forgePadPosition.x) + 1.0f, 0.03f, 2.4f), mats.Dirt);
            // Subtle path hints for Stage 2 stations (3 o'clock Mercenary Office & 6 o'clock Shop)
            CreatePrimNoCol(PrimitiveType.Cube, "PathEastHint", env.transform, new Vector3(2.2f, 0.012f, 0f), new Vector3(3.2f, 0.024f, 1.8f), mats.Dirt);
            CreatePrimNoCol(PrimitiveType.Cube, "PathSouthHint", env.transform, new Vector3(0f, 0.012f, -2.2f), new Vector3(1.8f, 0.024f, 3.2f), mats.Dirt);

            // Decorative trees around village perimeter
            Vector3[] treePositions =
            {
                new Vector3(-6.8f, 0f, 6.2f),
                new Vector3(5.8f, 0f, 6.6f),
                new Vector3(7.2f, 0f, 2.4f),
                new Vector3(6.4f, 0f, -5.8f),
                new Vector3(-6.8f, 0f, -6.0f),
                new Vector3(-7.6f, 0f, 3.8f)
            };

            for (int i = 0; i < treePositions.Length; i++)
            {
                BuildTree(env.transform, $"Tree_{i + 1}", treePositions[i], mats);
            }
        }

        private static void BuildTree(Transform parent, string name, Vector3 pos, PaletteMaterials mats)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;

            CreatePrimNoCol(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.45f, 0.6f, 0.45f), mats.WoodDark);
            CreatePrimNoCol(PrimitiveType.Sphere, "CrownBottom", tree.transform, new Vector3(0f, 1.55f, 0f), new Vector3(1.9f, 1.35f, 1.9f), mats.Foliage);
            CreatePrimNoCol(PrimitiveType.Sphere, "CrownTop", tree.transform, new Vector3(0f, 2.45f, 0f), new Vector3(1.25f, 1.15f, 1.25f), mats.Foliage);
        }

        private static BlacksmithController BuildBlacksmith(PaletteMaterials mats)
        {
            var root = new GameObject("Blacksmith");
            root.transform.position = Vector3.zero;
            var controller = root.AddComponent<BlacksmithController>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            // Chunky stylized blacksmith matching concept art
            CreatePrimNoCol(PrimitiveType.Cube, "LeftBoot", visual.transform, new Vector3(-0.22f, 0.16f, 0f), new Vector3(0.28f, 0.32f, 0.36f), mats.WoodDark);
            CreatePrimNoCol(PrimitiveType.Cube, "RightBoot", visual.transform, new Vector3(0.22f, 0.16f, 0f), new Vector3(0.28f, 0.32f, 0.36f), mats.WoodDark);
            CreatePrimNoCol(PrimitiveType.Capsule, "TorsoTeal", visual.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.86f, 0.56f, 0.68f), mats.TealShirt);
            CreatePrimNoCol(PrimitiveType.Cube, "LeatherApron", visual.transform, new Vector3(0f, 0.72f, 0.14f), new Vector3(0.68f, 0.72f, 0.48f), mats.LeatherApron);

            // Head, red hair, beard, brass goggles
            CreatePrimNoCol(PrimitiveType.Sphere, "Head", visual.transform, new Vector3(0f, 1.52f, 0.02f), new Vector3(0.64f, 0.62f, 0.64f), mats.Skin);
            CreatePrimNoCol(PrimitiveType.Sphere, "RedHair", visual.transform, new Vector3(0f, 1.72f, -0.08f), new Vector3(0.74f, 0.42f, 0.72f), mats.RedHair);
            CreatePrimNoCol(PrimitiveType.Sphere, "RedBeard", visual.transform, new Vector3(0f, 1.32f, 0.22f), new Vector3(0.58f, 0.38f, 0.44f), mats.RedHair);
            CreatePrimNoCol(PrimitiveType.Cube, "GoggleBand", visual.transform, new Vector3(0f, 1.66f, 0.20f), new Vector3(0.56f, 0.14f, 0.24f), mats.BrassGold);

            // Left arm
            CreatePrimNoCol(PrimitiveType.Capsule, "LeftArm", visual.transform, new Vector3(-0.56f, 0.88f, 0.04f), new Vector3(0.28f, 0.34f, 0.28f), mats.Skin);

            // Right arm pivot with Hammer
            var rightArmPivot = new GameObject("RightArmPivot");
            rightArmPivot.transform.SetParent(visual.transform, false);
            rightArmPivot.transform.localPosition = new Vector3(0.54f, 1.02f, 0.05f);
            CreatePrimNoCol(PrimitiveType.Capsule, "RightArm", rightArmPivot.transform, new Vector3(0f, -0.18f, 0.06f), new Vector3(0.28f, 0.34f, 0.28f), mats.Skin);
            CreatePrimNoCol(PrimitiveType.Cylinder, "HammerHandle", rightArmPivot.transform, new Vector3(0f, -0.26f, 0.36f), new Vector3(0.08f, 0.34f, 0.08f), mats.Wood, Quaternion.Euler(78f, 0f, 0f));
            CreatePrimNoCol(PrimitiveType.Cube, "HammerHead", rightArmPivot.transform, new Vector3(0f, -0.16f, 0.66f), new Vector3(0.26f, 0.32f, 0.44f), mats.IronMetal);

            // Ore spawn point (for parabolic throw into forge)
            var oreSpawn = new GameObject("OreSpawnPoint");
            oreSpawn.transform.SetParent(root.transform, false);
            oreSpawn.transform.localPosition = new Vector3(0f, 1.15f, 0.3f);

            SetPrivateField(controller, "visualRoot", visual.transform);
            SetPrivateField(controller, "rightArmPivot", rightArmPivot.transform);
            SetPrivateField(controller, "oreSpawnPoint", oreSpawn.transform);

            return controller;
        }

        private static void BuildCamera(Transform target, PrototypeConfig config)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.78f, 0.94f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();

            var follow = camGo.AddComponent<QuarterViewCameraFollow>();
            follow.SetTarget(target);
        }

        private static WorkPad CreateCommonWorkPad(Transform parent, string padName, string label, Vector3 worldPos, PaletteMaterials mats, BlacksmithController blacksmith, float radius)
        {
            var padGo = new GameObject(padName);
            padGo.transform.SetParent(parent, false);
            padGo.transform.position = worldPos;

            float diameter = radius * 2f;
            // Outer stone platform
            CreatePrimNoCol(PrimitiveType.Cylinder, "StoneBase", padGo.transform, new Vector3(0f, 0.04f, 0f), new Vector3(diameter, 0.08f, diameter), mats.Stone);
            // Active status ring (turns glowing green when blacksmith stands on it)
            var ring = CreatePrimNoCol(PrimitiveType.Cylinder, "ActiveRing", padGo.transform, new Vector3(0f, 0.065f, 0f), new Vector3(diameter * 0.86f, 0.06f, diameter * 0.86f), mats.PadRing);
            // Inner stone floor
            CreatePrimNoCol(PrimitiveType.Cylinder, "InnerStone", padGo.transform, new Vector3(0f, 0.075f, 0f), new Vector3(diameter * 0.68f, 0.06f, diameter * 0.68f), mats.Stone);

            var pad = padGo.AddComponent<WorkPad>();
            SetPrivateField(pad, "stationLabel", label);
            SetPrivateField(pad, "blacksmith", blacksmith);
            SetPrivateField(pad, "ringRenderer", ring.GetComponent<Renderer>());
            return pad;
        }

        private static MineStation BuildMineStation(PaletteMaterials mats, PrototypeConfig config, BlacksmithController blacksmith)
        {
            var stationGo = new GameObject("MineStation_12OClock");
            stationGo.transform.position = config.minePadPosition + new Vector3(0f, 0f, 2.3f);

            // Rock mountain backdrop
            CreatePrimNoCol(PrimitiveType.Sphere, "RockMain", stationGo.transform, new Vector3(0f, 1.5f, 1.3f), new Vector3(4.8f, 3.4f, 3.0f), mats.StoneDark);
            CreatePrimNoCol(PrimitiveType.Sphere, "RockLeft", stationGo.transform, new Vector3(-2.1f, 0.9f, 0.4f), new Vector3(2.2f, 2.0f, 2.0f), mats.Stone);
            CreatePrimNoCol(PrimitiveType.Sphere, "RockRight", stationGo.transform, new Vector3(2.0f, 0.85f, 0.5f), new Vector3(2.0f, 1.8f, 1.9f), mats.Stone);

            // Timber tunnel arch
            CreatePrimNoCol(PrimitiveType.Cube, "PostLeft", stationGo.transform, new Vector3(-1.05f, 1.15f, -0.3f), new Vector3(0.38f, 2.3f, 0.42f), mats.Wood);
            CreatePrimNoCol(PrimitiveType.Cube, "PostRight", stationGo.transform, new Vector3(1.05f, 1.15f, -0.3f), new Vector3(0.38f, 2.3f, 0.42f), mats.Wood);
            CreatePrimNoCol(PrimitiveType.Cube, "TopBeam", stationGo.transform, new Vector3(0f, 2.25f, -0.3f), new Vector3(2.6f, 0.42f, 0.54f), mats.Wood);
            CreatePrimNoCol(PrimitiveType.Cube, "TunnelDark", stationGo.transform, new Vector3(0f, 1.0f, 0.1f), new Vector3(1.7f, 2.0f, 0.8f), mats.WoodDark);
            CreatePrimNoCol(PrimitiveType.Cube, "LanternGlow", stationGo.transform, new Vector3(1.05f, 1.65f, -0.62f), new Vector3(0.26f, 0.34f, 0.26f), mats.FireGlow);

            // Wooden ore cart with iron ore chunks
            CreatePrimNoCol(PrimitiveType.Cube, "OreCart", stationGo.transform, new Vector3(-1.8f, 0.45f, -0.9f), new Vector3(1.1f, 0.72f, 0.9f), mats.Wood);
            CreatePrimNoCol(PrimitiveType.Sphere, "OrePile1", stationGo.transform, new Vector3(-1.95f, 0.9f, -0.9f), new Vector3(0.55f, 0.48f, 0.52f), mats.IronMetal);
            CreatePrimNoCol(PrimitiveType.Sphere, "OrePile2", stationGo.transform, new Vector3(-1.55f, 0.88f, -0.82f), new Vector3(0.5f, 0.44f, 0.48f), mats.IronMetal);

            var oreOrigin = new GameObject("OreOriginPoint");
            oreOrigin.transform.SetParent(stationGo.transform, false);
            oreOrigin.transform.localPosition = new Vector3(0f, 1.0f, -0.4f);

            var pad = CreateCommonWorkPad(stationGo.transform, "MineWorkPad", "광산", config.minePadPosition, mats, blacksmith, config.workPadRadius);

            var mine = stationGo.AddComponent<MineStation>();
            SetPrivateField(mine, "workPad", pad);
            SetPrivateField(mine, "oreOriginPoint", oreOrigin.transform);
            SetPrivateField(mine, "oreChunkMaterial", mats.IronMetal);

            return mine;
        }

        private static ForgeStation BuildForgeStation(PaletteMaterials mats, PrototypeConfig config, BlacksmithController blacksmith)
        {
            var stationGo = new GameObject("ForgeStation_9OClock");
            stationGo.transform.position = config.forgePadPosition + new Vector3(-2.3f, 0f, 0f);

            // Stone forge furnace body & chimney
            CreatePrimNoCol(PrimitiveType.Cube, "ForgeBase", stationGo.transform, new Vector3(-0.2f, 1.0f, 0f), new Vector3(2.4f, 2.0f, 2.8f), mats.Stone);
            CreatePrimNoCol(PrimitiveType.Cube, "Chimney", stationGo.transform, new Vector3(-0.6f, 2.8f, 0.3f), new Vector3(1.1f, 2.2f, 1.1f), mats.StoneDark);
            CreatePrimNoCol(PrimitiveType.Cube, "TerracottaRoof", stationGo.transform, new Vector3(0.1f, 2.25f, 0f), new Vector3(3.0f, 0.36f, 3.4f), mats.RoofTerracotta, Quaternion.Euler(0f, 0f, -14f));

            // Glowing fire mouth facing the pad (+X)
            CreatePrimNoCol(PrimitiveType.Cube, "FurnaceFire", stationGo.transform, new Vector3(0.95f, 0.88f, 0f), new Vector3(0.32f, 0.92f, 1.1f), mats.FireGlow);

            // Anvil on wooden stump beside pad
            CreatePrimNoCol(PrimitiveType.Cylinder, "AnvilStump", stationGo.transform, new Vector3(1.1f, 0.35f, -1.25f), new Vector3(0.78f, 0.35f, 0.78f), mats.Wood);
            CreatePrimNoCol(PrimitiveType.Cube, "AnvilBody", stationGo.transform, new Vector3(1.1f, 0.82f, -1.25f), new Vector3(0.56f, 0.36f, 0.92f), mats.IronMetal);

            // Forge banner
            CreatePrimNoCol(PrimitiveType.Cube, "ForgeBanner", stationGo.transform, new Vector3(1.05f, 1.2f, 1.35f), new Vector3(0.12f, 0.9f, 0.56f), mats.BannerRed);

            var mouth = new GameObject("FurnaceMouthPoint");
            mouth.transform.SetParent(stationGo.transform, false);
            mouth.transform.localPosition = new Vector3(1.0f, 1.0f, 0f);

            var crateSpawn = new GameObject("CrateSpawnOrigin");
            crateSpawn.transform.SetParent(stationGo.transform, false);
            crateSpawn.transform.localPosition = new Vector3(1.2f, 1.6f, 0f);

            var stackRoot = new GameObject("CrateOutputStackRoot");
            stackRoot.transform.SetParent(stationGo.transform, false);
            stackRoot.transform.position = config.forgePadPosition + new Vector3(0.2f, 0f, -2.35f);

            var progressAnchor = new GameObject("ProgressBarAnchor");
            progressAnchor.transform.SetParent(stationGo.transform, false);
            progressAnchor.transform.localPosition = new Vector3(0.3f, 0f, 0f);

            var pad = CreateCommonWorkPad(stationGo.transform, "ForgeWorkPad", "대장간", config.forgePadPosition, mats, blacksmith, config.workPadRadius);

            var forge = stationGo.AddComponent<ForgeStation>();
            SetPrivateField(forge, "workPad", pad);
            SetPrivateField(forge, "furnaceMouthPoint", mouth.transform);
            SetPrivateField(forge, "crateSpawnOrigin", crateSpawn.transform);
            SetPrivateField(forge, "crateOutputStackRoot", stackRoot.transform);
            SetPrivateField(forge, "progressBarAnchor", progressAnchor.transform);
            SetPrivateField(forge, "oreChunkMaterial", mats.IronMetal);
            SetPrivateField(forge, "crateWoodMaterial", mats.Wood);
            SetPrivateField(forge, "crateIronMaterial", mats.IronMetal);

            return forge;
        }

        private static void BuildEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static void BuildUiCanvas(BlacksmithController blacksmith, MineStation mine, ForgeStation forge)
        {
            var canvasGo = new GameObject("GameHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<UiFontInitializer>();

            var canvasRect = canvasGo.GetComponent<RectTransform>();
            var defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var whiteRectSprite = CreateOrLoadRectSprite();
            var circleSprite = CreateOrLoadCircleSprite();

            // --- TOP-LEFT: Level Badge + Cyan XP Bar ---
            var levelPanel = CreateUiRect("TopLeft_LevelPanel", canvasRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -48f), new Vector2(430f, 96f));
            var badgeBg = CreateUiImage("LevelBadge", levelPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(92f, 92f), new Color(0.12f, 0.44f, 0.92f, 1f), whiteRectSprite);
            var levelNumText = CreateUiText("LevelText", badgeBg.rectTransform, "1", 44, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(levelNumText.rectTransform);

            var xpBg = CreateUiImage("ExpBarBg", levelPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 0f), new Vector2(310f, 46f), new Color(0.10f, 0.14f, 0.22f, 0.92f), whiteRectSprite);
            var xpFill = CreateUiImage("ExpBarFill", xpBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.16f, 0.80f, 0.96f, 1f), whiteRectSprite);
            xpFill.rectTransform.offsetMin = new Vector2(5f, 5f);
            xpFill.rectTransform.offsetMax = new Vector2(-5f, -5f);
            xpFill.type = Image.Type.Filled;
            xpFill.fillMethod = Image.FillMethod.Horizontal;
            xpFill.fillAmount = 0f;

            var xpLabel = CreateUiText("ExpLabel", xpBg.rectTransform, "0 / 30", 24, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(xpLabel.rectTransform);

            // --- TOP-RIGHT: Gold Counter ---
            var goldBg = CreateUiImage("TopRight_GoldPanel", canvasRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -56f), new Vector2(270f, 80f), new Color(0.10f, 0.14f, 0.22f, 0.92f), whiteRectSprite);
            var coinIcon = CreateUiImage("CoinIcon", goldBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(56f, 56f), new Color(0.98f, 0.78f, 0.16f, 1f), circleSprite);
            var coinMark = CreateUiText("CoinMark", coinIcon.rectTransform, "G", 30, TextAnchor.MiddleCenter, new Color(0.45f, 0.25f, 0.02f, 1f), defaultFont, true);
            StretchFull(coinMark.rectTransform);

            var goldText = CreateUiText("GoldAmountText", goldBg.rectTransform, "0", 38, TextAnchor.MiddleRight, Color.white, defaultFont, true);
            goldText.rectTransform.anchorMin = Vector2.zero;
            goldText.rectTransform.anchorMax = Vector2.one;
            goldText.rectTransform.offsetMin = new Vector2(82f, 0f);
            goldText.rectTransform.offsetMax = new Vector2(-22f, 0f);

            // --- TOP-CENTER STATUS & STAGE 1 GOAL ---
            var statusBg = CreateUiImage("TopCenter_StatusPanel", canvasRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(980f, 134f), new Color(0.12f, 0.16f, 0.24f, 0.84f), whiteRectSprite);
            var oreText = CreateUiText("OreCountText", statusBg.rectTransform, "광석 주머니: 0 / 10", 30, TextAnchor.MiddleLeft, Color.white, defaultFont, true);
            oreText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            oreText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            oreText.rectTransform.offsetMin = new Vector2(28f, 4f);
            oreText.rectTransform.offsetMax = new Vector2(-10f, -8f);

            var crateText = CreateUiText("CrateCountText", statusBg.rectTransform, "철제 장비 상자: 0", 30, TextAnchor.MiddleRight, new Color(0.88f, 0.94f, 1f, 1f), defaultFont, true);
            crateText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            crateText.rectTransform.anchorMax = new Vector2(1f, 1f);
            crateText.rectTransform.offsetMin = new Vector2(10f, 4f);
            crateText.rectTransform.offsetMax = new Vector2(-28f, -8f);

            var goalText = CreateUiText("GoalStatusText", statusBg.rectTransform, "1단계 목표: 광산(12시) 채광 → 대장간(9시) 상자 0/5", 26, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.62f, 1f), defaultFont, true);
            goalText.rectTransform.anchorMin = new Vector2(0f, 0f);
            goalText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            goalText.rectTransform.offsetMin = new Vector2(20f, 8f);
            goalText.rectTransform.offsetMax = new Vector2(-20f, -4f);

            // --- FORGE WORLD-TRACKED PROGRESS BAR ---
            var forgeBarBg = CreateUiImage("ForgeProgressBar", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 34f), new Color(0.12f, 0.12f, 0.14f, 0.92f), whiteRectSprite);
            var forgeBarFill = CreateUiImage("Fill", forgeBarBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.58f, 0.12f, 1f), whiteRectSprite);
            forgeBarFill.rectTransform.offsetMin = new Vector2(4f, 4f);
            forgeBarFill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            forgeBarFill.type = Image.Type.Filled;
            forgeBarFill.fillMethod = Image.FillMethod.Horizontal;
            forgeBarFill.fillAmount = 0f;

            var forgeBarCtrl = canvasGo.AddComponent<ForgeProgressBarUI>();
            SetPrivateField(forgeBarCtrl, "forgeStation", forge);
            SetPrivateField(forgeBarCtrl, "canvasRect", canvasRect);
            SetPrivateField(forgeBarCtrl, "barRoot", forgeBarBg.rectTransform);
            SetPrivateField(forgeBarCtrl, "fillImage", forgeBarFill);

            // --- FLOATING DRAG JOYSTICK ---
            var joyRoot = CreateUiRect("DragJoystick", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 180f));
            var joyGroup = joyRoot.gameObject.AddComponent<CanvasGroup>();
            joyGroup.blocksRaycasts = false;
            joyGroup.interactable = false;

            var joyRing = CreateUiImage("Ring", joyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 180f), new Color(1f, 1f, 1f, 0.24f), circleSprite);
            joyRing.raycastTarget = false;
            var joyKnob = CreateUiImage("Knob", joyRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f), new Color(1f, 0.94f, 0.72f, 0.78f), circleSprite);
            joyKnob.raycastTarget = false;

            var joyCtrl = canvasGo.AddComponent<DragJoystickUI>();
            SetPrivateField(joyCtrl, "blacksmith", blacksmith);
            SetPrivateField(joyCtrl, "canvasRect", canvasRect);
            SetPrivateField(joyCtrl, "ringTransform", joyRing.rectTransform);
            SetPrivateField(joyCtrl, "knobTransform", joyKnob.rectTransform);
            SetPrivateField(joyCtrl, "canvasGroup", joyGroup);

            // --- BOTTOM-LEFT RESET QA BUTTON ---
            var resetBg = CreateUiImage("ResetTestButton", canvasRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 44f), new Vector2(190f, 68f), new Color(0.24f, 0.28f, 0.36f, 0.88f), whiteRectSprite);
            var resetBtn = resetBg.gameObject.AddComponent<Button>();
            var resetTxt = CreateUiText("Label", resetBg.rectTransform, "테스트 초기화", 24, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(resetTxt.rectTransform);

            // --- HUD CONTROLLER WIRING ---
            var hud = canvasGo.AddComponent<GameHudController>();
            SetPrivateField(hud, "levelNumberText", levelNumText);
            SetPrivateField(hud, "expFillImage", xpFill);
            SetPrivateField(hud, "expLabelText", xpLabel);
            SetPrivateField(hud, "goldAmountText", goldText);
            SetPrivateField(hud, "oreCountText", oreText);
            SetPrivateField(hud, "crateCountText", crateText);
            SetPrivateField(hud, "goalStatusText", goalText);
            SetPrivateField(hud, "goalBannerBg", statusBg);
            SetPrivateField(hud, "resetTestButton", resetBtn);
            SetPrivateField(hud, "mineStation", mine);
            SetPrivateField(hud, "forgeStation", forge);
        }

        private static GameObject CreatePrim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreatePrimNoCol(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = CreatePrim(type, name, parent, localPos, scale, mat, rot);
            DestroyImmediateSafe(go.GetComponent<Collider>());
            return go;
        }

        private static void DestroyImmediateSafe(Object obj)
        {
            if (obj != null)
                Object.DestroyImmediate(obj);
        }

        private static RectTransform CreateUiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Sprite CreateOrLoadRectSprite()
        {
            string assetPath = SpritesDir + "/UI_WhiteRect.png";
            if (!File.Exists(assetPath))
            {
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                var cols = new Color[64];
                for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
                tex.SetPixels(cols);
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite CreateOrLoadCircleSprite()
        {
            string assetPath = SpritesDir + "/UI_Circle.png";
            if (!File.Exists(assetPath))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float radius = size * 0.48f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        float alpha = Mathf.Clamp01((radius - dist) * 0.8f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Image CreateUiImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
        {
            var rt = CreateUiRect(name, parent, anchorMin, anchorMax, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
                img.sprite = sprite;
            return img;
        }

        private static Text CreateUiText(string name, Transform parent, string text, int fontSize, TextAnchor align, Color color, Font font, bool bold = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var t = go.AddComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            if (font != null) t.font = font;
            t.raycastTarget = false;
            return t;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
                field.SetValue(target, value);
            else
                Debug.LogWarning($"[BlacksmithSceneBuilder] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
