using System.Collections.Generic;
using System.IO;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Effects;
using BlacksmithDream.MiningV2;
using BlacksmithDream.Player;
using BlacksmithDream.UI;
using BlacksmithDream.World;
using UnityEditor;
using UnityEditor.Animations;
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
        private const string PrefabsItemsDir = RootDir + "/Prefabs/Items";
        private const string PrefabsCharactersDir = RootDir + "/Prefabs/Characters";
        private const string PrefabsBuildingsDir = RootDir + "/Prefabs/Buildings";
        private const string PrefabsEnvironmentDir = RootDir + "/Prefabs/Environment";
        private const string PrefabsVehiclesDir = RootDir + "/Prefabs/Vehicles";
        private const string ResourcesDir = RootDir + "/Resources";
        private const string ScenesDir = RootDir + "/Scenes";
        private const string ConfigAssetPath = ResourcesDir + "/PrototypeConfig.asset";
        public const string VisualCatalogAssetPath = ResourcesDir + "/ItemVisualCatalog.asset";
        private const string MainScenePath = ScenesDir + "/MainGame.unity";

        private struct OreAssetSpec
        {
            public int ItemIdx;
            public string Name;
            public string FbxPath;
            public string TexPath;
            public string MatPath;
            public string PrefabPath;
        }

        private static readonly OreAssetSpec[] AllOreSpecs =
        {
            new OreAssetSpec
            {
                ItemIdx = ItemIds.IronOre,
                Name = "IronOre",
                FbxPath = RootDir + "/Art/Items/IronOre/IronOre_101001001.fbx",
                TexPath = RootDir + "/Art/Items/IronOre/IronOre_101001001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_IronOre_101001001.mat",
                PrefabPath = PrefabsItemsDir + "/IronOre_101001001.prefab"
            },
            new OreAssetSpec
            {
                ItemIdx = ItemIds.CopperOre,
                Name = "CopperOre",
                FbxPath = RootDir + "/Art/Items/CopperOre/CopperOre_101002001.fbx",
                TexPath = RootDir + "/Art/Items/CopperOre/CopperOre_101002001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_CopperOre_101002001.mat",
                PrefabPath = PrefabsItemsDir + "/CopperOre_101002001.prefab"
            },
            new OreAssetSpec
            {
                ItemIdx = ItemIds.SilverOre,
                Name = "SilverOre",
                FbxPath = RootDir + "/Art/Items/SilverOre/SilverOre_101003001.fbx",
                TexPath = RootDir + "/Art/Items/SilverOre/SilverOre_101003001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_SilverOre_101003001.mat",
                PrefabPath = PrefabsItemsDir + "/SilverOre_101003001.prefab"
            },
            new OreAssetSpec
            {
                ItemIdx = ItemIds.GoldOre,
                Name = "GoldOre",
                FbxPath = RootDir + "/Art/Items/GoldOre/GoldOre_101004001.fbx",
                TexPath = RootDir + "/Art/Items/GoldOre/GoldOre_101004001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_GoldOre_101004001.mat",
                PrefabPath = PrefabsItemsDir + "/GoldOre_101004001.prefab"
            },
            new OreAssetSpec
            {
                ItemIdx = ItemIds.MythrilOre,
                Name = "MithrilOre",
                FbxPath = RootDir + "/Art/Items/MithrilOre/MithrilOre_101005001.fbx",
                TexPath = RootDir + "/Art/Items/MithrilOre/MithrilOre_101005001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_MithrilOre_101005001.mat",
                PrefabPath = PrefabsItemsDir + "/MithrilOre_101005001.prefab"
            }
        };

        public const string IronOrePrefabPath = PrefabsItemsDir + "/IronOre_101001001.prefab";
        public const string CopperOrePrefabPath = PrefabsItemsDir + "/CopperOre_101002001.prefab";
        public const string SilverOrePrefabPath = PrefabsItemsDir + "/SilverOre_101003001.prefab";
        public const string GoldOrePrefabPath = PrefabsItemsDir + "/GoldOre_101004001.prefab";
        public const string MithrilOrePrefabPath = PrefabsItemsDir + "/MithrilOre_101005001.prefab";

        private const string SharedCrateFbxPath = RootDir + "/Art/Items/IronCrate/IronCrate_201001001.fbx";

        private struct CrateAssetSpec
        {
            public int ItemIdx;
            public string Name;
            public string TexPath;
            public string MatPath;
            public string PrefabPath;
        }

        private static readonly CrateAssetSpec[] AllCrateSpecs =
        {
            new CrateAssetSpec
            {
                ItemIdx = ItemIds.IronCrate,
                Name = "IronCrate",
                TexPath = RootDir + "/Art/Items/IronCrate/IronCrate_201001001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_IronCrate_201001001.mat",
                PrefabPath = PrefabsItemsDir + "/IronCrate_201001001.prefab"
            },
            new CrateAssetSpec
            {
                ItemIdx = ItemIds.CopperCrate,
                Name = "CopperCrate",
                TexPath = RootDir + "/Art/Items/IronCrate/CopperCrate_201002001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_CopperCrate_201002001.mat",
                PrefabPath = PrefabsItemsDir + "/CopperCrate_201002001.prefab"
            },
            new CrateAssetSpec
            {
                ItemIdx = ItemIds.SilverCrate,
                Name = "SilverCrate",
                TexPath = RootDir + "/Art/Items/IronCrate/SilverCrate_201003001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_SilverCrate_201003001.mat",
                PrefabPath = PrefabsItemsDir + "/SilverCrate_201003001.prefab"
            },
            new CrateAssetSpec
            {
                ItemIdx = ItemIds.GoldCrate,
                Name = "GoldCrate",
                TexPath = RootDir + "/Art/Items/IronCrate/GoldCrate_201004001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_GoldCrate_201004001.mat",
                PrefabPath = PrefabsItemsDir + "/GoldCrate_201004001.prefab"
            },
            new CrateAssetSpec
            {
                ItemIdx = ItemIds.MythrilCrate,
                Name = "MithrilCrate",
                TexPath = RootDir + "/Art/Items/IronCrate/MithrilCrate_201005001_BaseMap.png",
                MatPath = MaterialsDir + "/Mat_MithrilCrate_201005001.mat",
                PrefabPath = PrefabsItemsDir + "/MithrilCrate_201005001.prefab"
            }
        };

        public const string IronCratePrefabPath = PrefabsItemsDir + "/IronCrate_201001001.prefab";
        public const string CopperCratePrefabPath = PrefabsItemsDir + "/CopperCrate_201002001.prefab";
        public const string SilverCratePrefabPath = PrefabsItemsDir + "/SilverCrate_201003001.prefab";
        public const string GoldCratePrefabPath = PrefabsItemsDir + "/GoldCrate_201004001.prefab";
        public const string MithrilCratePrefabPath = PrefabsItemsDir + "/MithrilCrate_201005001.prefab";

        private const string BlacksmithArtDir = RootDir + "/Art/Characters/Blacksmith";
        private const string BlacksmithRigFbxPath = BlacksmithArtDir + "/Blacksmith-Rig.fbx";
        private const string BlacksmithTexPath = BlacksmithArtDir + "/Blacksmith-BaseColor.png";
        private const string BlacksmithIdleFbxPath = BlacksmithArtDir + "/Blacksmith-Idle.fbx";
        private const string BlacksmithRunFbxPath = BlacksmithArtDir + "/Blacksmith-Run.fbx";
        private const string BlacksmithCarryIdleFbxPath = BlacksmithArtDir + "/Blacksmith-CarryIdle.fbx";
        private const string BlacksmithCarryRunFbxPath = BlacksmithArtDir + "/Blacksmith-CarryRun.fbx";
        private const string BlacksmithPickupFbxPath = BlacksmithArtDir + "/Blacksmith-Pickup.fbx";
        private const string BlacksmithMatPath = MaterialsDir + "/Mat_Blacksmith.mat";
        public const string BlacksmithAnimatorPath = BlacksmithArtDir + "/BlacksmithAnimator.controller";
        public const string BlacksmithCartUpperBodyMaskPath = BlacksmithArtDir + "/BlacksmithCartUpperBody.mask";
        public const string BlacksmithPrefabPath = PrefabsCharactersDir + "/Blacksmith.prefab";

        private const string CartLv01ArtDir = RootDir + "/Art/Vehicles/Cart/Lv01";
        private const string CartLv01FbxPath = CartLv01ArtDir + "/Blacksmith-Cart-Lv01.fbx";
        private const string CartLv01TexPath = CartLv01ArtDir + "/Blacksmith-Cart-Lv01-BaseColor.png";
        private const string CartPullIdleFbxPath = CartLv01ArtDir + "/Blacksmith-CartPull-Idle.fbx";
        private const string CartPullRunFbxPath = CartLv01ArtDir + "/Blacksmith-CartPull-Run.fbx";
        private const string CartPullIdlePrimeGripFbxPath = CartLv01ArtDir + "/Blacksmith-CartPull-Idle-Prime-Grip.fbx";
        private const string CartPullRunPrimeGripFbxPath = CartLv01ArtDir + "/Blacksmith-CartPull-Run-Prime-Grip.fbx";
        private const string CartLv01MatPath = MaterialsDir + "/Mat_Cart_Lv01.mat";
        public const string CartLv01VisualPrefabPath = PrefabsVehiclesDir + "/Cart_Lv01_Visual.prefab";
        public const string CartLv01V2VisualPrefabPath = CartLv01ArtDir + "/CartV2/Cart_Lv01_V2.prefab";
        public const string BlacksmithCartPrefabPath = PrefabsVehiclesDir + "/BlacksmithCart.prefab";

        private struct BuildingAssetSpec
        {
            public string Key;
            public string FbxPath;
            public string TexPath;
            public string MatPath;
            public string PrefabPath;
        }

        private static readonly BuildingAssetSpec[] AllBuildingSpecs =
        {
            new BuildingAssetSpec
            {
                Key = "Mine_Lv01",
                FbxPath = RootDir + "/Art/Buildings/Mine/Lv01/Mine-Lv01.fbx",
                TexPath = RootDir + "/Art/Buildings/Mine/Lv01/Mine-Lv01-BaseColor.png",
                MatPath = MaterialsDir + "/Mat_Mine_Lv01.mat",
                PrefabPath = PrefabsBuildingsDir + "/Mine_Lv01_Visual.prefab"
            },
            new BuildingAssetSpec
            {
                Key = "Forge_Lv01",
                FbxPath = RootDir + "/Art/Buildings/Forge/Lv01/Forge-Lv01.fbx",
                TexPath = RootDir + "/Art/Buildings/Forge/Lv01/Forge-Lv01-BaseColor.png",
                MatPath = MaterialsDir + "/Mat_Forge_Lv01.mat",
                PrefabPath = PrefabsBuildingsDir + "/Forge_Lv01_Visual.prefab"
            },
            new BuildingAssetSpec
            {
                Key = "Shop_Lv01",
                FbxPath = RootDir + "/Art/Buildings/Shop/Lv01/Shop-Lv01.fbx",
                TexPath = RootDir + "/Art/Buildings/Shop/Lv01/Shop-Lv01-BaseColor.png",
                MatPath = MaterialsDir + "/Mat_Shop_Lv01.mat",
                PrefabPath = PrefabsBuildingsDir + "/Shop_Lv01_Visual.prefab"
            },
            new BuildingAssetSpec
            {
                Key = "MercenaryOffice_Lv01",
                FbxPath = RootDir + "/Art/Buildings/MercenaryOffice/Lv01/MercenaryOffice-Lv01.fbx",
                TexPath = RootDir + "/Art/Buildings/MercenaryOffice/Lv01/MercenaryOffice-Lv01-BaseColor.png",
                MatPath = MaterialsDir + "/Mat_MercenaryOffice_Lv01.mat",
                PrefabPath = PrefabsBuildingsDir + "/MercenaryOffice_Lv01_Visual.prefab"
            }
        };

        public const string MineLv01PrefabPath = PrefabsBuildingsDir + "/Mine_Lv01_Visual.prefab";
        public const string ForgeLv01PrefabPath = PrefabsBuildingsDir + "/Forge_Lv01_Visual.prefab";
        public const string ShopLv01PrefabPath = PrefabsBuildingsDir + "/Shop_Lv01_Visual.prefab";
        public const string MercenaryLv01PrefabPath = PrefabsBuildingsDir + "/MercenaryOffice_Lv01_Visual.prefab";

        private const string GroundArtDir = RootDir + "/Art/Environment/Ground";
        private const string PadsArtDir = RootDir + "/Art/Environment/Pads";
        private const string MiningPadFbxPath = PadsArtDir + "/MiningPad.fbx";
        private const string MiningPadTopTexPath = PadsArtDir + "/MiningPad-Top.png";
        private const string UpgradePadFbxPath = PadsArtDir + "/UpgradePad.fbx";
        private const string UpgradePadTopTexPath = PadsArtDir + "/UpgradePad-Top.png";
        public const string MiningPadVisualPrefabPath = PrefabsEnvironmentDir + "/MiningPad_Visual.prefab";
        public const string UpgradePadPrefabPath = PrefabsEnvironmentDir + "/UpgradePad.prefab";
        private const float MineDualPadRadius = 1.32f;
        private const float MineMiningPadTriggerRadius = 1.55f;

        private const string GrassTexPath = GroundArtDir + "/Grass-BaseColor.png";
        private const string DirtTexPath = GroundArtDir + "/Dirt-BaseColor.png";
        private const string StonePlazaTexPath = GroundArtDir + "/StonePlaza-BaseColor.png";
        private const string GroundSplatTexPath = GroundArtDir + "/GroundSplatMap.png";
        public const string GroundSplatMatPath = MaterialsDir + "/Mat_GroundSplat.mat";
        public const string VillageSkyboxMatPath = MaterialsDir + "/Mat_VillageSkybox.mat";
        private const float GroundWorldSize = 56f;

        [MenuItem("BlacksmithDream/Build All 5 Ore & 5 Crate Prefabs")]
        public static void BuildAllOrePrefabsMenu()
        {
            EnsureDirectories();
            var config = LoadOrCreateConfig();
            var orePrefabs = CreateOrUpdateAllOrePrefabs(config);
            var cratePrefabs = CreateOrUpdateAllCratePrefabs(config);
            CreateOrUpdateVisualCatalog(orePrefabs, cratePrefabs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("BlacksmithDream/Build Blacksmith Rig & Animator")]
        public static void BuildBlacksmithRigMenu()
        {
            EnsureDirectories();
            var config = LoadOrCreateConfig();
            var cratePrefabs = CreateOrUpdateAllCratePrefabs(config);
            cratePrefabs.TryGetValue(ItemIds.IronCrate, out var ironCratePrefab);
            CreateOrUpdateBlacksmithPrefab(config, ironCratePrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("BlacksmithDream/Build Stage 1 Prototype Scene")]
        public static void BuildStage1SceneMenu()
        {
            BuildStage1SceneInternal();
            Debug.Log("[BlacksmithSceneBuilder] Stage 1 prototype scene built successfully.");
        }

        [MenuItem("BlacksmithDream/Presets/Phase 2 Feedback — Comparison ON")]
        public static void EnablePhase2FeedbackPresetMenu()
        {
            var cfg = LoadOrCreateConfig();
            cfg.enableEnhancedStackInertia = true;
            cfg.enablePadSlideFeedback = true;
            cfg.enableSaleFeedback = true;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log("[BlacksmithSceneBuilder] Applied Phase 2 Feedback Comparison Preset (P1/P2/P3 ON; Stage B ON; Stage C unchanged).");
        }

        [MenuItem("BlacksmithDream/Presets/Phase 2 Feedback — Baseline Stage B Only (OFF)")]
        public static void DisablePhase2FeedbackPresetMenu()
        {
            var cfg = LoadOrCreateConfig();
            cfg.enableEnhancedStackInertia = false;
            cfg.enablePadSlideFeedback = false;
            cfg.enableSaleFeedback = false;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log("[BlacksmithSceneBuilder] Restored Baseline Stage B Preset (P1/P2/P3 OFF; Stage B ON; Stage C unchanged).");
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
            var orePrefabs = CreateOrUpdateAllOrePrefabs(config);
            orePrefabs.TryGetValue(ItemIds.IronOre, out var ironOrePrefab);
            var cratePrefabs = CreateOrUpdateAllCratePrefabs(config);
            cratePrefabs.TryGetValue(ItemIds.IronCrate, out var ironCratePrefab);
            var visualCatalog = CreateOrUpdateVisualCatalog(orePrefabs, cratePrefabs);
            var blacksmithPrefab = CreateOrUpdateBlacksmithPrefab(config, ironCratePrefab);
            var cartPrefab = CreateOrUpdateCartPrefabs(config, ironOrePrefab, ironCratePrefab);
            var buildingPrefabs = CreateOrUpdateAllBuildingPrefabs(config);
            buildingPrefabs.TryGetValue("Mine_Lv01", out var mineLv01Prefab);
            buildingPrefabs.TryGetValue("Forge_Lv01", out var forgeLv01Prefab);
            buildingPrefabs.TryGetValue("Shop_Lv01", out var shopLv01Prefab);
            buildingPrefabs.TryGetValue("MercenaryOffice_Lv01", out var mercenaryLv01Prefab);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Environment
            SetupLighting();
            BuildEnvironment(mats, config);

            // 2. Core GameManager & Pooled Movement Feedback Systems (preserved across scene rebuilds)
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            SetPrivateField(gm, "config", config);
            SetPrivateField(gm, "visualCatalog", visualCatalog);

            var audioGo = new GameObject("MovementFeedbackAudio");
            audioGo.AddComponent<MovementFeedbackAudio>();

            var dustPoolGo = new GameObject("MovementDustPool");
            dustPoolGo.AddComponent<MovementDustPool>();

            // 3. Blacksmith Player (uses rigged humanoid prefab if available, else stylized placeholder)
            BlacksmithController blacksmith = null;
            if (blacksmithPrefab != null)
            {
                var bsInstance = (GameObject)PrefabUtility.InstantiatePrefab(blacksmithPrefab);
                bsInstance.name = "Blacksmith";
                bsInstance.transform.position = Vector3.zero;
                bsInstance.transform.rotation = Quaternion.identity;
                blacksmith = bsInstance.GetComponent<BlacksmithController>();
            }
            if (blacksmith == null)
                blacksmith = BuildBlacksmith(mats);

            // 3b. Trailing Hand Cart (independent sibling prefab, never parented to Animator bones)
            if (cartPrefab != null)
            {
                var cartInst = (GameObject)PrefabUtility.InstantiatePrefab(cartPrefab);
                cartInst.name = "BlacksmithCart";
                var cartCtrl = cartInst.GetComponent<BlacksmithCartController>();
                if (cartCtrl != null)
                {
                    SetPrivateField(cartCtrl, "blacksmith", blacksmith);
                    SetPrivateField(blacksmith, "activeCart", cartCtrl);
                    cartCtrl.BindAnchorsFromActiveVisual();
                    cartCtrl.SnapBehindBlacksmith();
                }
            }

            // 4. Camera (3D Quarter-View Follow)
            BuildCamera(blacksmith.transform, config);

            // 5. Stations (12 o'clock Mine + Dual Pads, 9 o'clock Forge, 6 o'clock Shop, 3 o'clock Mercenary Office)
            var uiPalette = FantasyUiBuilder.CreateOrUpdateUiStylePalette();
            var miningPadVisualPrefab = CreateOrUpdateMiningPadVisualPrefab(MineDualPadRadius);
            var sharedUpgradePadPrefab = CreateOrUpdateSharedUpgradePadPrefab(MineDualPadRadius);
            var ringSprite = CreateOrLoadRingSprite();
            var mineStation = BuildMineStation(mats, config, blacksmith, ironOrePrefab, mineLv01Prefab, miningPadVisualPrefab, sharedUpgradePadPrefab, uiPalette);
            var forgeStation = BuildForgeStation(mats, config, blacksmith, ironOrePrefab, ironCratePrefab, forgeLv01Prefab);
            var shopStation = BuildShopStation(mats, config, blacksmith, ironCratePrefab, shopLv01Prefab);
            var mercenaryStation = BuildMercenaryOfficeStation(mats, config, blacksmith, ringSprite, mercenaryLv01Prefab, uiPalette);

            // 6. UI Canvas & EventSystem (Figma Casual Fantasy UI + TextMeshPro Outlines)
            BuildEventSystem();
            FantasyUiBuilder.BuildFullFantasyUiCanvas(
                uiPalette,
                blacksmith,
                mineStation,
                forgeStation,
                shopStation,
                mercenaryStation,
                CreateOrLoadRectSprite(),
                CreateOrLoadCircleSprite());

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
            Directory.CreateDirectory(PrefabsItemsDir);
            Directory.CreateDirectory(PrefabsCharactersDir);
            Directory.CreateDirectory(PrefabsBuildingsDir);
            Directory.CreateDirectory(PrefabsEnvironmentDir);
            Directory.CreateDirectory(PrefabsVehiclesDir);
            Directory.CreateDirectory(ResourcesDir);
            Directory.CreateDirectory(ScenesDir);
        }

        public static Dictionary<int, GameObject> CreateOrUpdateAllOrePrefabs(PrototypeConfig config)
        {
            var result = new Dictionary<int, GameObject>();
            for (int i = 0; i < AllOreSpecs.Length; i++)
            {
                var spec = AllOreSpecs[i];
                var prefab = CreateOrUpdateOrePrefab(spec, config);
                if (prefab != null)
                    result[spec.ItemIdx] = prefab;
            }
            return result;
        }

        private static GameObject CreateOrUpdateOrePrefab(OreAssetSpec spec, PrototypeConfig config)
        {
            // 1. Configure BaseMap texture import settings for mobile URP
            var texImporter = AssetImporter.GetAtPath(spec.TexPath) as TextureImporter;
            if (texImporter != null)
            {
                bool dirty = false;
                if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; dirty = true; }
                if (texImporter.maxTextureSize != 512) { texImporter.maxTextureSize = 512; dirty = true; }
                if (!texImporter.mipmapEnabled) { texImporter.mipmapEnabled = true; dirty = true; }
                if (dirty) texImporter.SaveAndReimport();
            }

            // 2. Configure FBX import settings cleanly (static prop, no embedded legacy materials/animations)
            var modelImporter = AssetImporter.GetAtPath(spec.FbxPath) as ModelImporter;
            if (modelImporter != null)
            {
                bool dirty = false;
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; dirty = true; }
                if (modelImporter.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                    dirty = true;
                }
                if (dirty) modelImporter.SaveAndReimport();
            }

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.FbxPath);
            var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.TexPath);
            if (fbxAsset == null || texAsset == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] {spec.Name} FBX/Texture not found at {spec.FbxPath}; skipping.");
                return null;
            }

            // 3. Create/update URP Lit material bound to BaseMap
            var mat = CreateOrUpdateTexturedUrpMat(spec.MatPath, texAsset, 0.25f, 0.42f);

            // 4. Build normalized prefab centered on geometric bounds and matched to IronOre target world size
            float targetSize = config != null && config.ironOreTargetWorldSize > 0.05f
                ? config.ironOreTargetWorldSize
                : 0.46f;

            var root = new GameObject($"{spec.Name}_{spec.ItemIdx}");
            var tag = root.AddComponent<ItemVisualTag>();
            tag.SetItemIdx(spec.ItemIdx);

            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            modelInstance.name = "Model";
            modelInstance.transform.SetParent(root.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            // IronCrate FBX is exported Z-up; rotate -90 on X so wooden crate sits flat and helmet faces UP (+Y)
            modelInstance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            modelInstance.transform.localScale = Vector3.one;

            foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                DestroyImmediateSafe(col);

            if (ApplyMaterialAndComputeBounds(modelInstance, mat, out Bounds rawBounds))
            {
                float maxDim = Mathf.Max(rawBounds.size.x, Mathf.Max(rawBounds.size.y, rawBounds.size.z));
                float uniformScale = maxDim > 0.0001f ? (targetSize / maxDim) : 1f;
                modelInstance.transform.localScale = Vector3.one * uniformScale;
                modelInstance.transform.localPosition = -rawBounds.center * uniformScale;

                Debug.Log($"[BlacksmithSceneBuilder] {spec.Name}_{spec.ItemIdx} rawSize={rawBounds.size} -> uniformScale={uniformScale:F4}, targetMaxDim={targetSize:F2}m");
            }

            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        public static ItemVisualCatalog CreateOrUpdateVisualCatalog(
            Dictionary<int, GameObject> orePrefabs,
            Dictionary<int, GameObject> cratePrefabs)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemVisualCatalog>(VisualCatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ItemVisualCatalog>();
                AssetDatabase.CreateAsset(catalog, VisualCatalogAssetPath);
            }

            var entries = new List<ItemVisualEntry>();
            if (orePrefabs != null)
            {
                foreach (var kv in orePrefabs)
                {
                    if (kv.Value != null)
                        entries.Add(new ItemVisualEntry { itemIdx = kv.Key, prefab = kv.Value });
                }
            }

            if (cratePrefabs != null)
            {
                foreach (var kv in cratePrefabs)
                {
                    if (kv.Value != null)
                        entries.Add(new ItemVisualEntry { itemIdx = kv.Key, prefab = kv.Value });
                }
            }

            catalog.SetEntries(entries);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        public static Dictionary<int, GameObject> CreateOrUpdateAllCratePrefabs(PrototypeConfig config)
        {
            var result = new Dictionary<int, GameObject>();

            // Configure shared crate FBX once
            var modelImporter = AssetImporter.GetAtPath(SharedCrateFbxPath) as ModelImporter;
            if (modelImporter != null)
            {
                bool dirty = false;
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; dirty = true; }
                if (modelImporter.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                    dirty = true;
                }
                if (dirty) modelImporter.SaveAndReimport();
            }

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SharedCrateFbxPath);
            if (fbxAsset == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] Shared Crate FBX not found at {SharedCrateFbxPath}; skipping crate prefabs.");
                return result;
            }

            float targetSize = config != null && config.ironCrateTargetWorldSize > 0.1f
                ? config.ironCrateTargetWorldSize
                : 0.72f;

            for (int i = 0; i < AllCrateSpecs.Length; i++)
            {
                var spec = AllCrateSpecs[i];

                // Configure sRGB BaseColor texture (no tint multiplication; white BaseColor)
                var texImporter = AssetImporter.GetAtPath(spec.TexPath) as TextureImporter;
                if (texImporter != null)
                {
                    bool dirty = false;
                    if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                    if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; dirty = true; }
                    if (texImporter.maxTextureSize != 512) { texImporter.maxTextureSize = 512; dirty = true; }
                    if (!texImporter.mipmapEnabled) { texImporter.mipmapEnabled = true; dirty = true; }
                    if (dirty) texImporter.SaveAndReimport();
                }

                var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.TexPath);
                if (texAsset == null)
                {
                    Debug.LogWarning($"[BlacksmithSceneBuilder] Crate texture not found at {spec.TexPath}; skipping {spec.Name}.");
                    continue;
                }

                var mat = CreateOrUpdateTexturedUrpMat(spec.MatPath, texAsset, 0.2f, 0.35f);

                var root = new GameObject($"{spec.Name}_{spec.ItemIdx}");
                var tag = root.AddComponent<ItemVisualTag>();
                tag.SetItemIdx(spec.ItemIdx);

                var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                modelInstance.name = "Model";
                modelInstance.transform.SetParent(root.transform, false);
                modelInstance.transform.localPosition = Vector3.zero;
                // Shared crate FBX is exported Z-up; rotate -90 on X so wooden base sits flat and helmet faces UP (+Y)
                modelInstance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                modelInstance.transform.localScale = Vector3.one;

                foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                    DestroyImmediateSafe(col);

                if (ApplyMaterialAndComputeBounds(modelInstance, mat, out Bounds rawBounds))
                {
                    float maxDim = Mathf.Max(rawBounds.size.x, Mathf.Max(rawBounds.size.y, rawBounds.size.z));
                    float uniformScale = maxDim > 0.0001f ? (targetSize / maxDim) : 1f;
                    modelInstance.transform.localScale = Vector3.one * uniformScale;
                    modelInstance.transform.localPosition = new Vector3(
                        -rawBounds.center.x * uniformScale,
                        -rawBounds.min.y * uniformScale,
                        -rawBounds.center.z * uniformScale
                    );
                    Debug.Log($"[BlacksmithSceneBuilder] {spec.Name}_{spec.ItemIdx} rawSize={rawBounds.size} -> uniformScale={uniformScale:F4}, targetMaxDim={targetSize:F2}m");
                }

                var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
                Object.DestroyImmediate(root);
                result[spec.ItemIdx] = savedPrefab;
            }

            return result;
        }

        public static GameObject CreateOrUpdateBlacksmithPrefab(PrototypeConfig config, GameObject ironCratePrefab)
        {
            // 1. Configure Blacksmith base texture (1024px mobile-ready)
            var texImporter = AssetImporter.GetAtPath(BlacksmithTexPath) as TextureImporter;
            if (texImporter != null)
            {
                bool dirty = false;
                if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; dirty = true; }
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; dirty = true; }
                if (!texImporter.mipmapEnabled) { texImporter.mipmapEnabled = true; dirty = true; }
                if (dirty) texImporter.SaveAndReimport();
            }

            // 2. Configure Blacksmith-Rig.fbx as Humanoid (Create From This Model)
            var rigImporter = AssetImporter.GetAtPath(BlacksmithRigFbxPath) as ModelImporter;
            if (rigImporter == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] Blacksmith-Rig.fbx not found at {BlacksmithRigFbxPath}");
                return null;
            }

            bool rigDirty = false;
            if (rigImporter.animationType != ModelImporterAnimationType.Human) { rigImporter.animationType = ModelImporterAnimationType.Human; rigDirty = true; }
            if (rigImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { rigImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; rigDirty = true; }
            if (rigImporter.importAnimation) { rigImporter.importAnimation = false; rigDirty = true; }
            if (rigImporter.materialImportMode != ModelImporterMaterialImportMode.None) { rigImporter.materialImportMode = ModelImporterMaterialImportMode.None; rigDirty = true; }
            if (rigDirty) rigImporter.SaveAndReimport();

            Avatar rigAvatar = LoadAvatarFromAsset(BlacksmithRigFbxPath);
            if (rigAvatar == null || !rigAvatar.isValid || !rigAvatar.isHuman)
            {
                Debug.LogError($"[BlacksmithSceneBuilder] Failed to extract valid Humanoid Avatar from {BlacksmithRigFbxPath}");
                return null;
            }

            // 3. Configure all motion FBXs reusing rigAvatar + Loop & Root Bake settings
            var idleClip = ImportHumanoidClip(BlacksmithIdleFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_Idle");
            var runClip = ImportHumanoidClip(BlacksmithRunFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_Run");
            var carryIdleClip = ImportHumanoidClip(BlacksmithCarryIdleFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_CarryIdle");
            var carryRunClip = ImportHumanoidClip(BlacksmithCarryRunFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_CarryRun");
            var pickupClip = ImportHumanoidClip(BlacksmithPickupFbxPath, rigAvatar, isLoop: false, clipName: "Blacksmith_Pickup");

            // Import Blender-corrected Prime-Grip CartPull clips using CreateFromThisModel so Blender's cm fileScale (0.01)
            // normalizes cleanly into Humanoid muscle/root space before retargeting onto Blacksmith-Rig.fbx's unchanged Avatar.
            // Previous Swift clips (Blacksmith-CartPull-Idle/Run.fbx) are preserved untouched for rollback.
            var cartPullIdlePrimeClip = ImportHumanoidClip(CartPullIdlePrimeGripFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_CartPullIdle_PrimeGrip", createOwnAvatar: true);
            var cartPullRunPrimeClip = ImportHumanoidClip(CartPullRunPrimeGripFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_CartPullRun_PrimeGrip", createOwnAvatar: true);
            var cartPullIdleLegacyClip = ImportHumanoidClip(CartPullIdleFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_CartPullIdle");
            ImportHumanoidClip(CartPullRunFbxPath, rigAvatar, isLoop: true, clipName: "Blacksmith_CartPullRun");

            var effectiveCartIdleClip = cartPullIdlePrimeClip != null
                ? cartPullIdlePrimeClip
                : (cartPullIdleLegacyClip != null ? cartPullIdleLegacyClip : idleClip);
            var effectiveCartRunClip = cartPullRunPrimeClip != null ? cartPullRunPrimeClip : runClip;
            var cartUpperBodyMask = CreateOrUpdateCartUpperBodyMask();

            // 4. Build AnimatorController (Base Layer: CartPullIdle/CartPullRun + legacy Idle/Run/CarryIdle/CarryRun/Pickup + optional Layer 1 CartGripUpperBody)
            var effectiveCarryRunClip = (config != null && config.useCleanRunClipForCarryRun && runClip != null)
                ? runClip
                : carryRunClip;
            var animController = CreateOrRebuildBlacksmithAnimator(
                idleClip,
                runClip,
                carryIdleClip,
                effectiveCarryRunClip,
                pickupClip,
                effectiveCartIdleClip,
                effectiveCartRunClip,
                cartUpperBodyMask);

            // 5. Create URP Lit material with Blacksmith-BaseColor.png
            var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(BlacksmithTexPath);
            var mat = CreateOrUpdateTexturedUrpMat(BlacksmithMatPath, texAsset, 0.08f, 0.28f);

            var rigPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithRigFbxPath);
            if (rigPrefabAsset == null)
            {
                Debug.LogError($"[BlacksmithSceneBuilder] Failed to load GameObject from {BlacksmithRigFbxPath}");
                return null;
            }

            // 6. Assemble Blacksmith.prefab
            float targetHeight = config != null && config.blacksmithTargetHeight > 0.4f
                ? config.blacksmithTargetHeight
                : 1.90f;
            float yawOffset = config != null ? config.blacksmithModelYawOffset : 0f;

            var root = new GameObject("Blacksmith");
            var controller = root.AddComponent<BlacksmithController>();

            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefabAsset);
            modelInstance.name = "Model";
            modelInstance.transform.SetParent(root.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
            modelInstance.transform.localScale = Vector3.one;

            foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                DestroyImmediateSafe(col);

            if (ApplyMaterialAndComputeBounds(modelInstance, mat, out Bounds rawBounds))
            {
                float height = rawBounds.size.y > 0.0001f ? rawBounds.size.y : 1f;
                float uniformScale = targetHeight / height;
                modelInstance.transform.localScale = Vector3.one * uniformScale;
                // Because Humanoid clips use heightFromFeet=true, feet rest near local Y=0 (~0.11m lower than raw T-pose bounds)
                modelInstance.transform.localPosition = new Vector3(
                    -rawBounds.center.x * uniformScale,
                    Mathf.Max(0f, -rawBounds.min.y * uniformScale - 0.11f),
                    -rawBounds.center.z * uniformScale
                );
                Debug.Log($"[BlacksmithSceneBuilder] Blacksmith-Rig rawSize={rawBounds.size} -> uniformScale={uniformScale:F4}, targetHeight={targetHeight:F2}m, modelLocalY={modelInstance.transform.localPosition.y:F3}");
            }

            var animator = modelInstance.GetComponent<Animator>();
            if (animator == null)
                animator = modelInstance.AddComponent<Animator>();
            animator.avatar = rigAvatar;
            animator.runtimeAnimatorController = animController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Carry socket directly under Blacksmith root at fixed chest-front anchor
            var carrySocket = new GameObject("CarryCrateSocket");
            carrySocket.transform.SetParent(root.transform, false);
            carrySocket.transform.localPosition = config != null ? config.carriedCrateLocalOffset : new Vector3(0f, 0.84f, 0.54f);
            carrySocket.transform.localRotation = Quaternion.identity;
            carrySocket.transform.localScale = Vector3.one;

            // Left & Right bottom-side handle anchors on the carried crate for palm-up Two-Hand IK
            var leftHandle = new GameObject("LeftHandHandle");
            leftHandle.transform.SetParent(carrySocket.transform, false);
            leftHandle.transform.localPosition = config != null ? config.leftHandHandleLocalOffset : new Vector3(-0.24f, 0.10f, -0.04f);
            leftHandle.transform.localRotation = Quaternion.Euler(config != null ? config.leftHandHandleLocalEuler : new Vector3(165f, 80f, 0f));

            var rightHandle = new GameObject("RightHandHandle");
            rightHandle.transform.SetParent(carrySocket.transform, false);
            rightHandle.transform.localPosition = config != null ? config.rightHandHandleLocalOffset : new Vector3(0.24f, 0.10f, -0.04f);
            rightHandle.transform.localRotation = Quaternion.Euler(config != null ? config.rightHandHandleLocalEuler : new Vector3(165f, -80f, 0f));

            // Soft elbow hints to keep arms bending naturally outward while holding crates
            var leftElbowHint = new GameObject("LeftElbowHint");
            leftElbowHint.transform.SetParent(root.transform, false);
            leftElbowHint.transform.localPosition = new Vector3(-0.78f, 0.78f, 0.15f);

            var rightElbowHint = new GameObject("RightElbowHint");
            rightElbowHint.transform.SetParent(root.transform, false);
            rightElbowHint.transform.localPosition = new Vector3(0.78f, 0.78f, 0.15f);

            // Attach Two-Hand IK directly on the Animator GameObject (required by Unity OnAnimatorIK)
            var handIk = modelInstance.GetComponent<BlacksmithCarryHandIK>();
            if (handIk == null)
                handIk = modelInstance.AddComponent<BlacksmithCarryHandIK>();
            SetPrivateField(handIk, "controller", controller);
            SetPrivateField(handIk, "leftHandHandle", leftHandle.transform);
            SetPrivateField(handIk, "rightHandHandle", rightHandle.transform);
            SetPrivateField(handIk, "leftElbowHint", leftElbowHint.transform);
            SetPrivateField(handIk, "rightElbowHint", rightElbowHint.transform);

            // Ore spawn point (mining pickup target & forge throw origin)
            var oreSpawn = new GameObject("OreSpawnPoint");
            oreSpawn.transform.SetParent(root.transform, false);
            oreSpawn.transform.localPosition = new Vector3(0f, targetHeight * 0.58f, 0.35f);

            SetPrivateField(controller, "animator", animator);
            SetPrivateField(controller, "carryCrateSocket", carrySocket.transform);
            SetPrivateField(controller, "leftHandHandle", leftHandle.transform);
            SetPrivateField(controller, "rightHandHandle", rightHandle.transform);
            SetPrivateField(controller, "ironCratePrefab", ironCratePrefab);
            SetPrivateField(controller, "visualRoot", modelInstance.transform);
            SetPrivateField(controller, "oreSpawnPoint", oreSpawn.transform);

            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, BlacksmithPrefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        public static GameObject CreateOrUpdateCartPrefabs(PrototypeConfig config, GameObject fallbackOrePrefab, GameObject fallbackCratePrefab)
        {
            // 1. Configure 2K BaseColor texture (1024px mobile-ready sRGB)
            var texImporter = AssetImporter.GetAtPath(CartLv01TexPath) as TextureImporter;
            if (texImporter != null)
            {
                bool dirty = false;
                if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; dirty = true; }
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; dirty = true; }
                if (!texImporter.mipmapEnabled) { texImporter.mipmapEnabled = true; dirty = true; }
                if (dirty) texImporter.SaveAndReimport();
            }

            // 2. Configure Cart FBX (static meshes with separated wheels & anchor empties, no animations)
            var modelImporter = AssetImporter.GetAtPath(CartLv01FbxPath) as ModelImporter;
            if (modelImporter != null)
            {
                bool dirty = false;
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; dirty = true; }
                if (modelImporter.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                    dirty = true;
                }
                if (dirty) modelImporter.SaveAndReimport();
            }

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CartLv01FbxPath);
            var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(CartLv01TexPath);
            if (fbxAsset == null || texAsset == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] Cart Lv01 FBX or Texture missing at {CartLv01FbxPath}; skipping cart prefab.");
                return null;
            }

            var cartMat = CreateOrUpdateTexturedUrpMat(CartLv01MatPath, texAsset, 0.08f, 0.28f);

            // 3. Build Cart_Lv01_Visual.prefab preserving exact contract (CartBody, WheelLeft, WheelRight, LeftHandHandle, RightHandHandle, CargoSocket)
            var visRoot = new GameObject("Cart_Lv01_Visual");
            var modelInst = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            modelInst.name = "Model";
            modelInst.transform.SetParent(visRoot.transform, false);
            modelInst.transform.localPosition = Vector3.zero;
            modelInst.transform.localRotation = Quaternion.identity;
            modelInst.transform.localScale = Vector3.one;

            foreach (var col in modelInst.GetComponentsInChildren<Collider>(true))
                DestroyImmediateSafe(col);

            // Log raw imported hierarchy for exact axis/anchor verification
            foreach (var t in modelInst.GetComponentsInChildren<Transform>(true))
                Debug.Log($"[BlacksmithSceneBuilder] CartRaw child='{t.name}' localPos={t.localPosition} localRot={t.localEulerAngles}");

            // Apply URP Lit textured material (white _BaseColor) to all renderers
            ApplyMaterialAndComputeBounds(modelInst, cartMat, out Bounds rawBounds);

            Transform lHandle = FindChildByNameRecursive(modelInst.transform, "LeftHandHandle");
            Transform rHandle = FindChildByNameRecursive(modelInst.transform, "RightHandHandle");
            Transform cartBody = FindChildByNameRecursive(modelInst.transform, "CartBody");
            Transform wheelL = FindChildByNameRecursive(modelInst.transform, "WheelLeft");
            Transform wheelR = FindChildByNameRecursive(modelInst.transform, "WheelRight");
            Transform cargoSock = FindChildByNameRecursive(modelInst.transform, "CargoSocket");

            // Blender Z-up FBX fix: if handles are pointing vertically along +Y (or raw height >> horizontal length),
            // rotate -90 deg around X then 180 deg around Y so +Z(bed up) -> +Y(up) and +Y(handles) -> +Z(forward).
            if (lHandle != null && rHandle != null)
            {
                Vector3 rawHandleMid = (lHandle.position + rHandle.position) * 0.5f;
                Vector3 rawDelta = rawHandleMid - rawBounds.center;
                if (Mathf.Abs(rawDelta.y) > Mathf.Max(Mathf.Abs(rawDelta.x), Mathf.Abs(rawDelta.z)))
                {
                    modelInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                    ComputeHierarchyBounds(modelInst, out rawBounds);
                    Debug.Log($"[BlacksmithSceneBuilder] Applied Blender Z-up -> Unity Y-up fix to Cart_Lv01. New rawSize={rawBounds.size}");
                }
            }

            // Ensure wheels are BELOW the cargo bed (never upside-down)
            if (wheelL != null && cargoSock != null)
            {
                var wheelMr = wheelL.GetComponentInChildren<MeshRenderer>(true);
                float wheelCenterY = wheelMr != null ? wheelMr.bounds.center.y : wheelL.position.y;
                if (wheelCenterY > cargoSock.position.y)
                {
                    modelInst.transform.localRotation = Quaternion.Euler(0f, 0f, 180f) * modelInst.transform.localRotation;
                    ComputeHierarchyBounds(modelInst, out rawBounds);
                    Debug.Log("[BlacksmithSceneBuilder] Flipped Cart_Lv01 upright so wheels are beneath CargoSocket.");
                }
            }

            // Orient handles straight +Z (toward Blacksmith) using Left/Right handle midpoint relative to CartBody center
            if (lHandle != null && rHandle != null)
            {
                Vector3 handleMid = (lHandle.position + rHandle.position) * 0.5f;
                Vector3 bodyRef = rawBounds.center;
                if (cartBody != null)
                {
                    var bodyMr = cartBody.GetComponentInChildren<MeshRenderer>(true);
                    if (bodyMr != null) bodyRef = bodyMr.bounds.center;
                }
                Vector3 toHandles = handleMid - bodyRef;
                toHandles.y = 0f;
                if (toHandles.sqrMagnitude > 0.00001f)
                {
                    float currentHandleAngle = Mathf.Atan2(toHandles.x, toHandles.z) * Mathf.Rad2Deg;
                    float snapYaw = Mathf.Round(-currentHandleAngle / 90f) * 90f;
                    if (Mathf.Abs(snapYaw) > 1f)
                    {
                        modelInst.transform.localRotation = Quaternion.Euler(0f, snapYaw, 0f) * modelInst.transform.localRotation;
                        ComputeHierarchyBounds(modelInst, out rawBounds);
                    }
                }
            }

            // Uniformly scale Cart Lv01 along its +Z length (~2.15m) and widen along local X (the wheel axle, ~1.56x)
            // so wheels stay 100% circular while the two handle shafts sit comfortably wide (±0.35m) around the Blacksmith.
            float targetLen = config != null && config.cartLv01TargetLength > 0.5f ? config.cartLv01TargetLength : 2.15f;
            float widthMult = config != null ? Mathf.Clamp(config.cartLv01WidthMultiplier, 0.9f, 2.2f) : 1.56f;
            float rawLen = rawBounds.size.z > 0.0005f ? rawBounds.size.z : Mathf.Max(rawBounds.size.z, rawBounds.size.x);
            float uniformScale = rawLen > 0.0005f ? (targetLen / rawLen) : 1.9f;
            modelInst.transform.localScale = new Vector3(uniformScale * widthMult, uniformScale, uniformScale);

            // Pitch the 2-wheeled cart slightly nose-up around its X axis (-pitchUp deg in Unity left-handed X)
            // so the wooden handles sit cleanly at relaxed side-grip height (~0.74m) while wheels stay flush at Y=0!
            float pitchUpDeg = config != null ? Mathf.Clamp(config.cartPullPitchUpDegrees, 0f, 25f) : 11.5f;
            if (pitchUpDeg > 0.1f)
                modelInst.transform.localRotation = Quaternion.Euler(-pitchUpDeg, 0f, 0f) * modelInst.transform.localRotation;

            // Ground lowest actual mesh vertex (circular wheel bottoms, not rotated AABB corners) flush to Y = 0
            if (ComputeExactMeshBounds(modelInst, out Bounds scaledBounds) || ComputeHierarchyBounds(modelInst, out scaledBounds))
            {
                modelInst.transform.localPosition = new Vector3(
                    -scaledBounds.center.x,
                    -scaledBounds.min.y,
                    -scaledBounds.center.z);
                ComputeExactMeshBounds(modelInst, out Bounds finalBounds);
                Debug.Log($"[BlacksmithSceneBuilder] Cart_Lv01 rawSize={rawBounds.size} -> scale=({uniformScale * widthMult:F3}, {uniformScale:F3}, {uniformScale:F3}), pitchUp={pitchUpDeg:F1}deg, finalSize={finalBounds.size}, minY={finalBounds.min.y:F3}");
            }

            // Create clean UNSCALED (1,1,1) contract anchors directly under visRoot at the exact measured positions
            // of the FBX empties (renaming inner scaled empties to *_Raw so children of CargoSocket never inherit ~120x FBX cm-scale!).
            Vector3 leftPos = lHandle != null ? lHandle.position : new Vector3(-0.22f, 0.72f, 0.90f);
            Vector3 rightPos = rHandle != null ? rHandle.position : new Vector3(0.22f, 0.72f, 0.90f);
            Vector3 cargoPos = cargoSock != null ? cargoSock.position : new Vector3(0f, 0.50f, -0.40f);

            // Guarantee LeftHandHandle is on -X (left) and RightHandHandle on +X (right)
            if (leftPos.x > rightPos.x)
            {
                Vector3 tmp = leftPos;
                leftPos = rightPos;
                rightPos = tmp;
            }

            if (lHandle != null) lHandle.name = "LeftHandHandle_Raw";
            if (rHandle != null) rHandle.name = "RightHandHandle_Raw";
            if (cargoSock != null) cargoSock.name = "CargoSocket_Raw";

            Quaternion handleShaftRot = Quaternion.Euler(-pitchUpDeg, 0f, 0f);

            var cleanLeftHandle = new GameObject("LeftHandHandle");
            cleanLeftHandle.transform.SetParent(visRoot.transform, false);
            cleanLeftHandle.transform.position = leftPos;
            cleanLeftHandle.transform.localRotation = handleShaftRot;
            cleanLeftHandle.transform.localScale = Vector3.one;

            var cleanRightHandle = new GameObject("RightHandHandle");
            cleanRightHandle.transform.SetParent(visRoot.transform, false);
            cleanRightHandle.transform.position = rightPos;
            cleanRightHandle.transform.localRotation = handleShaftRot;
            cleanRightHandle.transform.localScale = Vector3.one;

            var cleanCargoSocket = new GameObject("CargoSocket");
            cleanCargoSocket.transform.SetParent(visRoot.transform, false);
            cleanCargoSocket.transform.position = cargoPos;
            // Keep CargoSocket upright (0 deg pitch) so tall 10-crate stacks stand balanced & vertical
            cleanCargoSocket.transform.localRotation = Quaternion.identity;
            cleanCargoSocket.transform.localScale = Vector3.one;

            float wheelLPosY = wheelL != null ? wheelL.position.y : -1f;
            Debug.Log($"[BlacksmithSceneBuilder] Cart_Lv01 clean anchors L={leftPos}, R={rightPos}, Cargo={cargoPos}, wheelL.y={wheelLPosY:F3}");

            // Determine wheel spin axis in WheelLeft's local space (world +X = Vector3.right transformed into wheel local space)
            Vector3 wheelSpinLocalAxis = Vector3.right;
            if (wheelL != null)
            {
                Vector3 localRight = wheelL.InverseTransformDirection(Vector3.right);
                if (Mathf.Abs(localRight.x) >= Mathf.Abs(localRight.y) && Mathf.Abs(localRight.x) >= Mathf.Abs(localRight.z))
                    wheelSpinLocalAxis = localRight.x >= 0f ? Vector3.right : Vector3.left;
                else if (Mathf.Abs(localRight.y) >= Mathf.Abs(localRight.z))
                    wheelSpinLocalAxis = localRight.y >= 0f ? Vector3.up : Vector3.down;
                else
                    wheelSpinLocalAxis = localRight.z >= 0f ? Vector3.forward : Vector3.back;
                Debug.Log($"[BlacksmithSceneBuilder] Cart_Lv01 wheelSpinLocalAxis={wheelSpinLocalAxis} (wheelL localRight={localRight})");
            }

            var v1VisualPrefab = PrefabUtility.SaveAsPrefabAsset(visRoot, CartLv01VisualPrefabPath);
            Object.DestroyImmediate(visRoot);

            // 3b. Build Cart V2 visual prefab (side-grip extended handles + sculpted gloves + distance-driven walk/run)
            // preserving V1 Cart_Lv01_Visual.prefab untouched as backup and assigning V2 to level slot 0.
            GameObject activeLv01VisualPrefab = v1VisualPrefab;
            string v2CartFbx = BlacksmithDream.SideGrip.Editor.CartV2Builder.Folder + "Cart_Lv01_SideGrip.fbx";
            string v2SmithFbx = BlacksmithDream.SideGrip.Editor.CartV2Builder.Folder + "Smith_CartV2.fbx";
            if (File.Exists(v2CartFbx) && File.Exists(v2SmithFbx))
            {
                BlacksmithDream.SideGrip.Editor.CartV2Builder.Build();
                var v2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CartLv01V2VisualPrefabPath);
                if (v2Prefab != null)
                {
                    activeLv01VisualPrefab = v2Prefab;
                    Debug.Log($"[BlacksmithSceneBuilder] Wired Cart V2 visual prefab to Lv.1 slot 0: {CartLv01V2VisualPrefabPath}");
                }
            }

            // 4. Build BlacksmithCart.prefab with 10-slot upgradeable Visual mount (equal scale 1,1,1)
            var cartRoot = new GameObject("BlacksmithCart");
            var visualMount = new GameObject("Visual");
            visualMount.transform.SetParent(cartRoot.transform, false);
            visualMount.transform.localPosition = Vector3.zero;
            visualMount.transform.localRotation = Quaternion.identity;
            visualMount.transform.localScale = Vector3.one;

            var visInst = (GameObject)PrefabUtility.InstantiatePrefab(activeLv01VisualPrefab, visualMount.transform);
            visInst.name = activeLv01VisualPrefab.name;
            visInst.transform.localPosition = Vector3.zero;
            visInst.transform.localRotation = Quaternion.identity;
            visInst.transform.localScale = Vector3.one;
            foreach (var col in visInst.GetComponentsInChildren<Collider>(true))
                DestroyImmediateSafe(col);

            var levelSlots = new GameObject[10];
            levelSlots[0] = activeLv01VisualPrefab;

            var cartCtrl = cartRoot.AddComponent<BlacksmithCartController>();
            SetPrivateField(cartCtrl, "visualMount", visualMount.transform);
            SetPrivateField(cartCtrl, "levelVisualPrefabs", levelSlots);
            SetPrivateField(cartCtrl, "currentVisualLevel", 1);
            SetPrivateField(cartCtrl, "wheelSpinLocalAxis", wheelSpinLocalAxis);
            SetPrivateField(cartCtrl, "bakedTargetLength", targetLen);
            SetPrivateField(cartCtrl, "bakedWidthMultiplier", widthMult);
            SetPrivateField(cartCtrl, "fallbackOrePrefab", fallbackOrePrefab);
            SetPrivateField(cartCtrl, "fallbackCratePrefab", fallbackCratePrefab);
            // Auto-binds WheelLeft/Right, Left/RightHandHandle, CargoSocket, wheelSpinLocalAxis (+X for V2, -X for V1), and CartV2DistanceDriver
            cartCtrl.BindAnchorsFromActiveVisual();

            var savedCartPrefab = PrefabUtility.SaveAsPrefabAsset(cartRoot, BlacksmithCartPrefabPath);
            Object.DestroyImmediate(cartRoot);
            return savedCartPrefab;
        }

        private static Transform FindChildByNameRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildByNameRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        public static Dictionary<string, GameObject> CreateOrUpdateAllBuildingPrefabs(PrototypeConfig config)
        {
            var result = new Dictionary<string, GameObject>();
            for (int i = 0; i < AllBuildingSpecs.Length; i++)
            {
                var spec = AllBuildingSpecs[i];
                var prefab = CreateOrUpdateBuildingPrefab(spec, config);
                if (prefab != null)
                    result[spec.Key] = prefab;
            }
            return result;
        }

        private static GameObject CreateOrUpdateBuildingPrefab(BuildingAssetSpec spec, PrototypeConfig config)
        {
            // 1. Configure BaseColor PNG texture (sRGB, 1024px mobile-ready URP)
            var texImporter = AssetImporter.GetAtPath(spec.TexPath) as TextureImporter;
            if (texImporter != null)
            {
                bool dirty = false;
                if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; dirty = true; }
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; dirty = true; }
                if (!texImporter.mipmapEnabled) { texImporter.mipmapEnabled = true; dirty = true; }
                if (dirty) texImporter.SaveAndReimport();
            }

            // 2. Configure static building FBX cleanly (no legacy materials/animations)
            var modelImporter = AssetImporter.GetAtPath(spec.FbxPath) as ModelImporter;
            if (modelImporter != null)
            {
                bool dirty = false;
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; dirty = true; }
                if (modelImporter.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                    dirty = true;
                }
                if (dirty) modelImporter.SaveAndReimport();
            }

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.FbxPath);
            var texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.TexPath);
            if (fbxAsset == null || texAsset == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] Building FBX/Texture not found for {spec.Key} at {spec.FbxPath}; falling back to placeholder.");
                return null;
            }

            var mat = CreateOrUpdateTexturedUrpMat(spec.MatPath, texAsset, 0.05f, 0.25f);
            float targetHeight = GetTargetBuildingHeight(spec.Key, config);

            var root = new GameObject($"{spec.Key}_Visual");
            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            modelInstance.name = "Model";
            modelInstance.transform.SetParent(root.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            // Meshy building FBXs are exported Z-up with front on +Y; rotate -90 on X so building stands upright (+Y) and front faces +Z (North)
            modelInstance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            modelInstance.transform.localScale = Vector3.one;

            foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                DestroyImmediateSafe(col);

            if (ApplyMaterialAndComputeBounds(modelInstance, mat, out Bounds rawBounds))
            {
                float height = rawBounds.size.y > 0.0001f ? rawBounds.size.y : 1f;
                float uniformScale = targetHeight / height;
                modelInstance.transform.localScale = Vector3.one * uniformScale;
                modelInstance.transform.localPosition = new Vector3(
                    -rawBounds.center.x * uniformScale,
                    -rawBounds.min.y * uniformScale,
                    -rawBounds.center.z * uniformScale
                );
                Vector3 finalSize = rawBounds.size * uniformScale;
                Debug.Log($"[BlacksmithSceneBuilder] Building {spec.Key} rawSize={rawBounds.size} -> scale={uniformScale:F4}, finalSize={finalSize}");
            }

            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static float GetTargetBuildingHeight(string key, PrototypeConfig config)
        {
            if (config == null) return 3.2f;
            switch (key)
            {
                case "Mine_Lv01": return config.mineLv01TargetHeight > 0.5f ? config.mineLv01TargetHeight : 3.20f;
                case "Forge_Lv01": return config.forgeLv01TargetHeight > 0.5f ? config.forgeLv01TargetHeight : 3.45f;
                case "Shop_Lv01": return config.shopLv01TargetHeight > 0.5f ? config.shopLv01TargetHeight : 2.60f;
                case "MercenaryOffice_Lv01": return config.mercenaryLv01TargetHeight > 0.5f ? config.mercenaryLv01TargetHeight : 3.45f;
                default: return 3.2f;
            }
        }

        private static Transform AttachUpgradeableVisualMount(GameObject stationGo, string facilityId, GameObject lv01Prefab, float yawDegrees)
        {
            var visualMount = new GameObject("Visual");
            visualMount.transform.SetParent(stationGo.transform, false);
            visualMount.transform.localPosition = Vector3.zero;
            visualMount.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            visualMount.transform.localScale = Vector3.one;

            if (lv01Prefab != null)
            {
                var visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(lv01Prefab, visualMount.transform);
                visualInstance.name = $"{facilityId}_Lv01_Visual";
                visualInstance.transform.localPosition = Vector3.zero;
                visualInstance.transform.localRotation = Quaternion.identity;
                visualInstance.transform.localScale = Vector3.one;
            }

            // 10-slot level visual array (Lv.1 assigned, Lv.2~Lv.10 slots ready for future level models)
            var levelSlots = new GameObject[10];
            levelSlots[0] = lv01Prefab;

            var visualCtrl = stationGo.AddComponent<FacilityVisualController>();
            SetPrivateField(visualCtrl, "facilityId", facilityId);
            SetPrivateField(visualCtrl, "visualMount", visualMount.transform);
            SetPrivateField(visualCtrl, "levelVisualPrefabs", levelSlots);
            SetPrivateField(visualCtrl, "currentVisualLevel", 1);

            return visualMount.transform;
        }

        private static GameObject CreateOrUpdateMiningPadVisualPrefab(float padRadius)
        {
            var stoneMat = CreateMat("Mat_Pad_Stone", new Color(0.62f, 0.59f, 0.54f), metallic: 0.05f, smoothness: 0.24f);
            var bottomMat = CreateMat("Mat_Pad_Bottom", new Color(0.36f, 0.34f, 0.31f), metallic: 0.05f, smoothness: 0.16f);
            var ringMat = CreateMat("Mat_MiningPad_AccentRing", new Color(0.92f, 0.72f, 0.22f), metallic: 0.35f, smoothness: 0.58f, enableEmission: true);

            return BuildPadVisualPrefabInternal(
                "MiningPad_Visual",
                MiningPadFbxPath,
                MiningPadTopTexPath,
                MaterialsDir + "/Mat_MiningPad_Icon.mat",
                MiningPadVisualPrefabPath,
                stoneMat,
                bottomMat,
                ringMat,
                padRadius * 2f,
                out _);
        }

        private static GameObject CreateOrUpdateSharedUpgradePadPrefab(float padRadius)
        {
            var stoneMat = CreateMat("Mat_Pad_Stone", new Color(0.62f, 0.59f, 0.54f), metallic: 0.05f, smoothness: 0.24f);
            var bottomMat = CreateMat("Mat_Pad_Bottom", new Color(0.36f, 0.34f, 0.31f), metallic: 0.05f, smoothness: 0.16f);
            var ringMat = CreateMat("Mat_UpgradePad_AccentRing", new Color(0.28f, 0.85f, 0.36f), metallic: 0.28f, smoothness: 0.58f, enableEmission: true);

            var root = new GameObject("UpgradePad");
            Renderer accentRing = BuildPadVisualHierarchy(
                root.transform,
                "Visual",
                UpgradePadFbxPath,
                UpgradePadTopTexPath,
                MaterialsDir + "/Mat_UpgradePad_Icon.mat",
                stoneMat,
                bottomMat,
                ringMat,
                padRadius * 2f);

            var pad = root.AddComponent<WorkPad>();
            SetPrivateField(pad, "stationLabel", "업그레이드");
            SetPrivateField(pad, "overrideRadius", padRadius);
            SetPrivateField(pad, "ringRenderer", accentRing);
            SetPrivateField(pad, "idleRingColor", new Color(0.30f, 0.86f, 0.38f, 1f));
            SetPrivateField(pad, "activeRingColor", new Color(0.55f, 1.0f, 0.62f, 1f));
            SetPrivateField(pad, "activeEmissionColor", new Color(0.22f, 0.90f, 0.34f, 1f));

            var upgradePad = root.AddComponent<FacilityUpgradePad>();
            SetPrivateField(upgradePad, "facilityId", "Mine");
            SetPrivateField(upgradePad, "workPad", pad);
            // Modal-opening UpgradePad keeps normal entry feedback without slide skid
            SetPrivateField(pad, "allowSlideEntryFeedback", false);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, UpgradePadPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildPadVisualPrefabInternal(
            string rootName,
            string fbxPath,
            string topTexPath,
            string iconMatPath,
            string prefabPath,
            Material stoneMat,
            Material bottomMat,
            Material ringMat,
            float targetDiameter,
            out Renderer accentRing)
        {
            var root = new GameObject(rootName);
            accentRing = BuildPadVisualHierarchy(root.transform, "Model", fbxPath, topTexPath, iconMatPath, stoneMat, bottomMat, ringMat, targetDiameter);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Renderer BuildPadVisualHierarchy(
            Transform parent,
            string childName,
            string fbxPath,
            string topTexPath,
            string iconMatPath,
            Material stoneMat,
            Material bottomMat,
            Material ringMat,
            float targetDiameter)
        {
            // 1. Configure Top BaseColor texture (512x512 sRGB)
            var texImporter = AssetImporter.GetAtPath(topTexPath) as TextureImporter;
            if (texImporter != null)
            {
                bool dirty = false;
                if (texImporter.textureType != TextureImporterType.Default) { texImporter.textureType = TextureImporterType.Default; dirty = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; dirty = true; }
                if (texImporter.maxTextureSize != 512) { texImporter.maxTextureSize = 512; dirty = true; }
                if (!texImporter.mipmapEnabled) { texImporter.mipmapEnabled = true; dirty = true; }
                if (dirty) texImporter.SaveAndReimport();
            }

            // 2. Configure Pad FBX (static, no animations, no embedded materials)
            var modelImporter = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (modelImporter != null)
            {
                bool dirty = false;
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; dirty = true; }
                if (modelImporter.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                    dirty = true;
                }
                if (dirty) modelImporter.SaveAndReimport();
            }

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var topTex = AssetDatabase.LoadAssetAtPath<Texture2D>(topTexPath);
            if (fbxAsset == null || topTex == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] Pad FBX or Top texture missing at {fbxPath}; falling back to primitive ring.");
                var fallback = CreatePrimNoCol(PrimitiveType.Cylinder, "AccentRing", parent, new Vector3(0f, 0.06f, 0f), new Vector3(targetDiameter, 0.08f, targetDiameter), ringMat);
                return fallback.GetComponent<Renderer>();
            }

            var iconMat = CreateOrUpdateTexturedUrpMat(iconMatPath, topTex, 0.08f, 0.34f);

            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            modelInstance.name = childName;
            modelInstance.transform.SetParent(parent, false);
            modelInstance.transform.localPosition = Vector3.zero;
            // Rotate 180 deg around Y so Blender-exported pad icons (up-arrow & pickaxe) face upright toward the camera (+Z)
            modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            modelInstance.transform.localScale = Vector3.one;

            foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                DestroyImmediateSafe(col);

            Renderer accentRingRenderer = null;
            var renderers = modelInstance.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                string lower = r.gameObject.name.ToLowerInvariant();
                if (lower.Contains("icon"))
                {
                    r.sharedMaterial = iconMat;
                }
                else if (lower.Contains("ring") || lower.Contains("accent"))
                {
                    r.sharedMaterial = ringMat;
                    accentRingRenderer = r;
                }
                else if (lower.Contains("bottom"))
                {
                    r.sharedMaterial = bottomMat;
                }
                else
                {
                    r.sharedMaterial = stoneMat;
                }
            }

            // Detect orientation automatically: a flat circular pad has height (~0.174) much smaller than horizontal diameter (~1.8)
            if (ComputeHierarchyBounds(modelInstance, out Bounds rawBounds))
            {
                if (rawBounds.size.z < rawBounds.size.y * 0.45f && rawBounds.size.z < rawBounds.size.x * 0.45f)
                {
                    modelInstance.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    ComputeHierarchyBounds(modelInstance, out rawBounds);
                }

                float horizDim = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
                float uniformScale = horizDim > 0.0001f ? (targetDiameter / horizDim) : 1f;
                modelInstance.transform.localScale = Vector3.one * uniformScale;

                if (ComputeHierarchyBounds(modelInstance, out Bounds scaledBounds))
                {
                    modelInstance.transform.localPosition = new Vector3(
                        -scaledBounds.center.x,
                        -scaledBounds.min.y + 0.008f,
                        -scaledBounds.center.z);
                }

                Debug.Log($"[BlacksmithSceneBuilder] Pad '{fbxPath}' rawSize={rawBounds.size} -> scale={uniformScale:F4}, targetDia={targetDiameter:F2}m, accentRing={(accentRingRenderer != null ? accentRingRenderer.name : "NONE")}");
            }

            return accentRingRenderer;
        }

        private static bool ComputeHierarchyBounds(GameObject root, out Bounds totalBounds)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                totalBounds = new Bounds(Vector3.zero, Vector3.one);
                return false;
            }

            totalBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                totalBounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        private static bool ComputeExactMeshBounds(GameObject root, out Bounds totalBounds)
        {
            totalBounds = default;
            bool hasPoint = false;
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf == null || mf.sharedMesh == null)
                    continue;

                var verts = mf.sharedMesh.vertices;
                if (verts == null || verts.Length == 0)
                    continue;

                Matrix4x4 l2w = mf.transform.localToWorldMatrix;
                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 wp = l2w.MultiplyPoint3x4(verts[v]);
                    if (!hasPoint)
                    {
                        totalBounds = new Bounds(wp, Vector3.zero);
                        hasPoint = true;
                    }
                    else
                    {
                        totalBounds.Encapsulate(wp);
                    }
                }
            }

            return hasPoint;
        }

        private static AvatarMask CreateOrUpdateCartUpperBodyMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(BlacksmithCartUpperBodyMaskPath);
            bool isNew = mask == null;
            if (isNew)
                mask = new AvatarMask();

            // Mask strictly the arms/shoulders/hands so lower-body Run locomotion stays 100% grounded
            // while CartGripUpperBody eliminates running arm-swing & shoulder-shrug conflicts with cart grip IK.
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool active = part == AvatarMaskBodyPart.LeftArm
                           || part == AvatarMaskBodyPart.RightArm
                           || part == AvatarMaskBodyPart.LeftFingers
                           || part == AvatarMaskBodyPart.RightFingers
                           || part == AvatarMaskBodyPart.LeftHandIK
                           || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, active);
            }

            if (isNew)
                AssetDatabase.CreateAsset(mask, BlacksmithCartUpperBodyMaskPath);
            else
                EditorUtility.SetDirty(mask);

            return mask;
        }

        private static Avatar LoadAvatarFromAsset(string assetPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Avatar av)
                    return av;
            }
            return null;
        }

        private static AnimationClip ImportHumanoidClip(string fbxPath, Avatar sourceAvatar, bool isLoop, string clipName, bool createOwnAvatar = false)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[BlacksmithSceneBuilder] Motion FBX not found: {fbxPath}");
                return null;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            if (createOwnAvatar || sourceAvatar == null)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = sourceAvatar;
            }
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;

            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips.Length == 1 && !string.IsNullOrEmpty(clipName))
                        clips[i].name = clipName;
                    clips[i].loopTime = isLoop;
                    clips[i].loopPose = isLoop;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    // Anchor Root Transform Position (Y) to Feet so CarryRun/Run never sink below Y=0
                    clips[i].keepOriginalPositionY = false;
                    clips[i].heightFromFeet = true;
                    clips[i].heightOffset = 0f;
                    clips[i].keepOriginalPositionXZ = false;
                }
                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();

            var subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }

            Debug.LogWarning($"[BlacksmithSceneBuilder] No AnimationClip found inside {fbxPath}");
            return null;
        }

        private static AnimatorController CreateOrRebuildBlacksmithAnimator(
            AnimationClip idleClip,
            AnimationClip runClip,
            AnimationClip carryIdleClip,
            AnimationClip carryRunClip,
            AnimationClip pickupClip,
            AnimationClip cartPullIdleClip,
            AnimationClip cartPullRunClip,
            AvatarMask cartUpperBodyMask)
        {
            if (File.Exists(BlacksmithAnimatorPath))
                AssetDatabase.DeleteAsset(BlacksmithAnimatorPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(BlacksmithAnimatorPath);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsCarrying", AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "IsCartMode",
                type = AnimatorControllerParameterType.Bool,
                defaultBool = true
            });
            controller.AddParameter("Pickup", AnimatorControllerParameterType.Trigger);

            // Enable IK Pass on Base Layer so OnAnimatorIK runs for pelvis Y-lock, Prime-Grip gentle Hand Cart IK,
            // and legacy Two-Hand Crate Carry IK.
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            var sm = controller.layers[0].stateMachine;

            // Dedicated Hand Cart locomotion states (default ON using Blender-corrected Prime-Grip clips)
            var cartIdleState = sm.AddState("CartPullIdle", new Vector3(260f, -40f, 0f));
            cartIdleState.motion = cartPullIdleClip != null ? cartPullIdleClip : idleClip;

            var cartRunState = sm.AddState("CartPullRun", new Vector3(540f, -40f, 0f));
            cartRunState.motion = cartPullRunClip != null ? cartPullRunClip : runClip;

            // Preserved legacy chest-carry & empty-hand states (used when useHandCartMode == false)
            var idleState = sm.AddState("Idle", new Vector3(260f, 110f, 0f));
            idleState.motion = idleClip;

            var runState = sm.AddState("Run", new Vector3(540f, 110f, 0f));
            runState.motion = runClip;

            var carryIdleState = sm.AddState("CarryIdle", new Vector3(260f, 250f, 0f));
            carryIdleState.motion = carryIdleClip;

            var carryRunState = sm.AddState("CarryRun", new Vector3(540f, 250f, 0f));
            carryRunState.motion = carryRunClip;

            var pickupState = sm.AddState("Pickup", new Vector3(400f, -190f, 0f));
            pickupState.motion = pickupClip;

            sm.defaultState = cartIdleState;

            // Fast cross-fade loop transitions without waiting for clip exit
            const float blend = 0.12f;

            // Hand Cart Idle <-> Run
            AddCartLoopTransition(cartIdleState, cartRunState, blend, isMoving: true);
            AddCartLoopTransition(cartRunState, cartIdleState, blend, isMoving: false);

            // Switch from Hand Cart states -> Legacy states when IsCartMode becomes false
            AddLegacyFromAnyTransition(cartIdleState, idleState, blend, isMoving: false, isCarrying: false);
            AddLegacyFromAnyTransition(cartIdleState, runState, blend, isMoving: true, isCarrying: false);
            AddLegacyFromAnyTransition(cartIdleState, carryIdleState, blend, isMoving: false, isCarrying: true);
            AddLegacyFromAnyTransition(cartIdleState, carryRunState, blend, isMoving: true, isCarrying: true);

            AddLegacyFromAnyTransition(cartRunState, idleState, blend, isMoving: false, isCarrying: false);
            AddLegacyFromAnyTransition(cartRunState, runState, blend, isMoving: true, isCarrying: false);
            AddLegacyFromAnyTransition(cartRunState, carryIdleState, blend, isMoving: false, isCarrying: true);
            AddLegacyFromAnyTransition(cartRunState, carryRunState, blend, isMoving: true, isCarrying: true);

            // Switch from Legacy states -> Hand Cart states when IsCartMode becomes true
            AddCartLoopTransition(idleState, cartIdleState, blend, isMoving: false);
            AddCartLoopTransition(idleState, cartRunState, blend, isMoving: true);
            AddCartLoopTransition(runState, cartIdleState, blend, isMoving: false);
            AddCartLoopTransition(runState, cartRunState, blend, isMoving: true);
            AddCartLoopTransition(carryIdleState, cartIdleState, blend, isMoving: false);
            AddCartLoopTransition(carryIdleState, cartRunState, blend, isMoving: true);
            AddCartLoopTransition(carryRunState, cartIdleState, blend, isMoving: false);
            AddCartLoopTransition(carryRunState, cartRunState, blend, isMoving: true);

            // Legacy state transitions (active when IsCartMode == false)
            AddLegacyFromAnyTransition(idleState, runState, blend, isMoving: true, isCarrying: false);
            AddLegacyFromAnyTransition(idleState, carryIdleState, blend, isMoving: false, isCarrying: true);
            AddLegacyFromAnyTransition(idleState, carryRunState, blend, isMoving: true, isCarrying: true);

            AddLegacyFromAnyTransition(runState, idleState, blend, isMoving: false, isCarrying: false);
            AddLegacyFromAnyTransition(runState, carryRunState, blend, isMoving: true, isCarrying: true);
            AddLegacyFromAnyTransition(runState, carryIdleState, blend, isMoving: false, isCarrying: true);

            AddLegacyFromAnyTransition(carryIdleState, carryRunState, blend, isMoving: true, isCarrying: true);
            AddLegacyFromAnyTransition(carryIdleState, idleState, blend, isMoving: false, isCarrying: false);
            AddLegacyFromAnyTransition(carryIdleState, runState, blend, isMoving: true, isCarrying: false);

            AddLegacyFromAnyTransition(carryRunState, carryIdleState, blend, isMoving: false, isCarrying: true);
            AddLegacyFromAnyTransition(carryRunState, runState, blend, isMoving: true, isCarrying: false);
            AddLegacyFromAnyTransition(carryRunState, idleState, blend, isMoving: false, isCarrying: false);

            // One-shot Pickup trigger from AnyState
            var toPickup = sm.AddAnyStateTransition(pickupState);
            toPickup.canTransitionToSelf = false;
            toPickup.hasExitTime = false;
            toPickup.hasFixedDuration = true;
            toPickup.duration = 0.08f;
            toPickup.AddCondition(AnimatorConditionMode.If, 0f, "Pickup");

            // Exit from Pickup back into appropriate loop (Cart mode or Legacy mode)
            AddCartPickupExitTransition(pickupState, cartRunState, isMoving: true);
            AddCartPickupExitTransition(pickupState, cartIdleState, isMoving: false);
            AddPickupExitTransition(pickupState, carryRunState, isMoving: true, isCarrying: true);
            AddPickupExitTransition(pickupState, carryIdleState, isMoving: false, isCarrying: true);
            AddPickupExitTransition(pickupState, runState, isMoving: true, isCarrying: false);
            AddPickupExitTransition(pickupState, idleState, isMoving: false, isCarrying: false);

            // Layer 1: Optional upper-body AvatarMask layer (weight defaults to 0 because Prime-Grip clips already bake
            // behind-the-waist pulling arms; can be blended in via PrototypeConfig.cartUpperBodyLayerWeight if desired).
            if (cartUpperBodyMask != null)
            {
                var upperSm = new AnimatorStateMachine
                {
                    name = BlacksmithCarryHandIK.CartUpperBodyLayerName,
                    hideFlags = HideFlags.HideInHierarchy
                };
                AssetDatabase.AddObjectToAsset(upperSm, controller);

                var gripState = upperSm.AddState("CartGripPose", new Vector3(260f, 80f, 0f));
                gripState.motion = cartPullIdleClip != null ? cartPullIdleClip : idleClip;
                upperSm.defaultState = gripState;

                var upperLayer = new AnimatorControllerLayer
                {
                    name = BlacksmithCarryHandIK.CartUpperBodyLayerName,
                    stateMachine = upperSm,
                    avatarMask = cartUpperBodyMask,
                    blendingMode = AnimatorLayerBlendingMode.Override,
                    defaultWeight = 0f,
                    iKPass = true,
                    syncedLayerIndex = -1
                };
                controller.AddLayer(upperLayer);
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddCartLoopTransition(AnimatorState from, AnimatorState to, float duration, bool isMoving)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = duration;
            t.AddCondition(AnimatorConditionMode.If, 0f, "IsCartMode");
            t.AddCondition(isMoving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsMoving");
        }

        private static void AddLegacyFromAnyTransition(AnimatorState from, AnimatorState to, float duration, bool isMoving, bool isCarrying)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = duration;
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCartMode");
            t.AddCondition(isMoving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsMoving");
            t.AddCondition(isCarrying ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsCarrying");
        }

        private static void AddCartPickupExitTransition(AnimatorState pickupState, AnimatorState to, bool isMoving)
        {
            var t = pickupState.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = 0.90f;
            t.hasFixedDuration = true;
            t.duration = 0.10f;
            t.AddCondition(AnimatorConditionMode.If, 0f, "IsCartMode");
            t.AddCondition(isMoving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsMoving");
        }

        private static void AddPickupExitTransition(AnimatorState pickupState, AnimatorState to, bool isMoving, bool isCarrying)
        {
            var t = pickupState.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = 0.90f;
            t.hasFixedDuration = true;
            t.duration = 0.10f;
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCartMode");
            t.AddCondition(isMoving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsMoving");
            t.AddCondition(isCarrying ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsCarrying");
        }

        private static Material CreateOrUpdateTexturedUrpMat(string matPath, Texture2D baseMap, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var existingMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var mat = existingMat != null ? existingMat : new Material(shader);
            mat.shader = shader;

            if (baseMap != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseMap);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (existingMat == null)
                AssetDatabase.CreateAsset(mat, matPath);
            else
                EditorUtility.SetDirty(mat);

            return mat;
        }

        private static bool ApplyMaterialAndComputeBounds(GameObject modelRoot, Material mat, out Bounds combinedBounds)
        {
            combinedBounds = default;
            bool hasBounds = false;
            var renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                var matsArr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int m = 0; m < matsArr.Length; m++) matsArr[m] = mat;
                r.sharedMaterials = matsArr;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;

                if (r is SkinnedMeshRenderer smr)
                    smr.updateWhenOffscreen = true;

                if (!hasBounds)
                {
                    combinedBounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(r.bounds);
                }
            }
            return hasBounds;
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.companyName = "BlacksmithStudio";
            PlayerSettings.productName = "BlacksmithDream";
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.defaultIsNativeResolution = false;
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
            public Material PlasterWall;
            public Material BannerBlue;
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
                BannerRed = CreateMat("Mat_BannerRed", new Color(0.76f, 0.18f, 0.16f)),
                PlasterWall = CreateMat("Mat_PlasterWall", new Color(0.83f, 0.74f, 0.53f)),
                BannerBlue = CreateMat("Mat_BannerBlue", new Color(0.15f, 0.24f, 0.48f))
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
            var skyboxMat = CreateOrUpdateSkyboxMaterial();
            RenderSettings.skybox = skyboxMat;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.87f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.70f, 0.63f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.48f, 0.34f);

            // Subtle pastel horizon fog so far edges of the meadow melt smoothly into the gradient skybox
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.80f, 0.93f, 0.99f, 1f);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 60f;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.96f, 0.87f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            lightGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            RenderSettings.sun = light;
        }

        private static Material CreateOrUpdateSkyboxMaterial()
        {
            Shader shader = Shader.Find("BlacksmithDream/SkyboxGradient") ?? Shader.Find("Skybox/Procedural");
            var existing = AssetDatabase.LoadAssetAtPath<Material>(VillageSkyboxMatPath);
            var mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;

            if (mat.HasProperty("_TopColor")) mat.SetColor("_TopColor", new Color(0.31f, 0.65f, 0.93f, 1f));
            if (mat.HasProperty("_HorizonColor")) mat.SetColor("_HorizonColor", new Color(0.80f, 0.93f, 0.99f, 1f));
            if (mat.HasProperty("_BottomColor")) mat.SetColor("_BottomColor", new Color(0.54f, 0.76f, 0.44f, 1f));
            if (mat.HasProperty("_TopExponent")) mat.SetFloat("_TopExponent", 0.85f);
            if (mat.HasProperty("_BottomExponent")) mat.SetFloat("_BottomExponent", 1.2f);
            if (mat.HasProperty("_SunColor")) mat.SetColor("_SunColor", new Color(1.0f, 0.96f, 0.82f, 1f));
            if (mat.HasProperty("_SunGlowStrength")) mat.SetFloat("_SunGlowStrength", 0.28f);

            if (existing == null)
                AssetDatabase.CreateAsset(mat, VillageSkyboxMatPath);
            else
                EditorUtility.SetDirty(mat);

            return mat;
        }

        private static Texture2D ConfigureRepeatingGroundTexture(string assetPath, int maxSize = 1024)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
                if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
                if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D CreateOrUpdateGroundSplatMap(PrototypeConfig config)
        {
            const int res = 512;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false, linear: true);
            var pixels = new Color[res * res];

            Vector2 minePad = new Vector2(config.minePadPosition.x, config.minePadPosition.z);
            Vector2 mineUpgradePad = new Vector2(config.mineUpgradePadPosition.x, config.mineUpgradePadPosition.z);
            Vector2 mineCenter = (minePad + mineUpgradePad) * 0.5f;
            Vector2 forgePad = new Vector2(config.forgePadPosition.x, config.forgePadPosition.z);
            Vector2 shopPad = new Vector2(config.shopPadPosition.x, config.shopPadPosition.z);
            Vector2 mercPad = new Vector2(config.mercenaryPadPosition.x, config.mercenaryPadPosition.z);

            Vector2 mineFront = mineCenter + new Vector2(0f, 2.75f);
            Vector2 forgeFront = forgePad + new Vector2(0f, 2.65f);
            // P0: 6 o'clock Shop sits SOUTH (-Z) of ShopWorkPad so players walk straight from Central Plaza onto the pad!
            Vector2 shopFront = shopPad + new Vector2(0f, -2.20f);
            Vector2 mercFront = mercPad + new Vector2(0f, 2.45f);

            for (int y = 0; y < res; y++)
            {
                float v = (y + 0.5f) / res;
                float wz = (v - 0.5f) * GroundWorldSize;

                for (int x = 0; x < res; x++)
                {
                    float u = (x + 0.5f) / res;
                    float wx = (u - 0.5f) * GroundWorldSize;
                    Vector2 p = new Vector2(wx, wz);

                    // Subtle organic edge wobble so transitions look hand-painted rather than geometric
                    float wobble = (Mathf.PerlinNoise(wx * 0.42f + 13.7f, wz * 0.42f + 5.3f) - 0.5f) * 0.45f;

                    // 1) Central cobblestone plaza (StonePlaza = Green channel)
                    float centerDist = p.magnitude + wobble * 0.55f;
                    float stoneWeight = 1f - SmoothStep(3.05f, 3.65f, centerDist);

                    // 2) Organic dirt roads & pad aprons (Dirt = Red channel)
                    float dirtDist = centerDist - 3.95f; // gentle dirt collar around stone plaza
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, Vector2.zero, mineCenter) - 1.35f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, minePad, mineUpgradePad) - 1.55f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, mineCenter, mineFront) - 1.65f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, Vector2.zero, forgePad) - 1.25f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, forgePad, forgeFront) - 1.35f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, Vector2.zero, mercPad) - 1.25f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, mercPad, mercFront) - 1.35f);

                    // Straight unobstructed southern dirt road from Central Plaza directly onto 6 o'clock Shop pad
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, Vector2.zero, shopPad) - 1.30f);
                    dirtDist = Mathf.Min(dirtDist, DistToSegment(p, shopPad, shopFront) - 1.35f);

                    // Rounded dirt clearings beneath all WorkPads (including dual 12 o'clock Mine & Upgrade pads)
                    dirtDist = Mathf.Min(dirtDist, Vector2.Distance(p, minePad) - 1.95f);
                    dirtDist = Mathf.Min(dirtDist, Vector2.Distance(p, mineUpgradePad) - 1.95f);
                    dirtDist = Mathf.Min(dirtDist, Vector2.Distance(p, forgePad) - 2.05f);
                    dirtDist = Mathf.Min(dirtDist, Vector2.Distance(p, shopPad) - 2.05f);
                    dirtDist = Mathf.Min(dirtDist, Vector2.Distance(p, mercPad) - 2.05f);

                    float dirtWeight = 1f - SmoothStep(0.0f, 0.72f, dirtDist + wobble);

                    pixels[y * res + x] = new Color(dirtWeight, stoneWeight, 0f, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            Directory.CreateDirectory(GroundArtDir);
            File.WriteAllBytes(GroundSplatTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(GroundSplatTexPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(GroundSplatTexPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (importer.sRGBTexture) { importer.sRGBTexture = false; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(GroundSplatTexPath);
        }

        private static Material CreateOrUpdateGroundSplatMaterial(PrototypeConfig config)
        {
            var grassTex = ConfigureRepeatingGroundTexture(GrassTexPath, 1024);
            var dirtTex = ConfigureRepeatingGroundTexture(DirtTexPath, 1024);
            var stoneTex = ConfigureRepeatingGroundTexture(StonePlazaTexPath, 1024);
            var splatTex = CreateOrUpdateGroundSplatMap(config);

            Shader shader = Shader.Find("BlacksmithDream/URP_GroundSplat") ?? Shader.Find("Universal Render Pipeline/Lit");
            var existing = AssetDatabase.LoadAssetAtPath<Material>(GroundSplatMatPath);
            var mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;

            if (mat.HasProperty("_GrassMap") && grassTex != null) mat.SetTexture("_GrassMap", grassTex);
            if (mat.HasProperty("_DirtMap") && dirtTex != null) mat.SetTexture("_DirtMap", dirtTex);
            if (mat.HasProperty("_StoneMap") && stoneTex != null) mat.SetTexture("_StoneMap", stoneTex);
            if (mat.HasProperty("_SplatMap") && splatTex != null) mat.SetTexture("_SplatMap", splatTex);

            // Tile sizes matched to 1.90m Blacksmith scale (cobblestones ~0.45m, grass & dirt organic non-repetitive)
            if (mat.HasProperty("_GrassTileMeters")) mat.SetFloat("_GrassTileMeters", 4.0f);
            if (mat.HasProperty("_DirtTileMeters")) mat.SetFloat("_DirtTileMeters", 3.6f);
            if (mat.HasProperty("_StoneTileMeters")) mat.SetFloat("_StoneTileMeters", 2.25f);
            if (mat.HasProperty("_GroundWorldSize")) mat.SetFloat("_GroundWorldSize", GroundWorldSize);
            if (mat.HasProperty("_GrassTint")) mat.SetColor("_GrassTint", new Color(0.95f, 0.97f, 0.92f, 1f));
            if (mat.HasProperty("_DirtTint")) mat.SetColor("_DirtTint", Color.white);
            if (mat.HasProperty("_StoneTint")) mat.SetColor("_StoneTint", Color.white);
            if (mat.HasProperty("_ShadowStrength")) mat.SetFloat("_ShadowStrength", 0.72f);

            if (existing == null)
                AssetDatabase.CreateAsset(mat, GroundSplatMatPath);
            else
                EditorUtility.SetDirty(mat);

            return mat;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static void BuildEnvironment(PaletteMaterials mats, PrototypeConfig config)
        {
            var env = new GameObject("Environment");

            // Single seamless 3-layer splat-blended ground (Grass + Dirt Roads + StonePlaza, 1 draw call, zero Z-fighting)
            var groundMat = CreateOrUpdateGroundSplatMaterial(config);
            float planeScale = GroundWorldSize / 10f; // Unity Plane primitive is 10x10 units
            var ground = CreatePrim(PrimitiveType.Plane, "VillageGround", env.transform, Vector3.zero, new Vector3(planeScale, 1f, planeScale), groundMat);
            DestroyImmediateSafe(ground.GetComponent<Collider>());

            // Soft rolling meadow horizon hills far outside the playable area (ShadowCastingMode.Off so they never shadow the village)
            var hillMat = CreateMat("Mat_HorizonHill", new Color(0.45f, 0.72f, 0.28f), metallic: 0f, smoothness: 0.05f);
            GameObject[] hills =
            {
                CreatePrimNoCol(PrimitiveType.Sphere, "HorizonHill_NorthLeft", env.transform, new Vector3(-16f, -3.5f, 26f), new Vector3(28f, 12f, 18f), hillMat),
                CreatePrimNoCol(PrimitiveType.Sphere, "HorizonHill_NorthCenter", env.transform, new Vector3(2f, -4.0f, 30f), new Vector3(34f, 13f, 20f), hillMat),
                CreatePrimNoCol(PrimitiveType.Sphere, "HorizonHill_NorthRight", env.transform, new Vector3(20f, -3.5f, 25f), new Vector3(26f, 11.5f, 18f), hillMat),
                CreatePrimNoCol(PrimitiveType.Sphere, "HorizonHill_FarWest", env.transform, new Vector3(-28f, -4.2f, 10f), new Vector3(22f, 11f, 28f), hillMat),
                CreatePrimNoCol(PrimitiveType.Sphere, "HorizonHill_FarEast", env.transform, new Vector3(28f, -4.2f, 10f), new Vector3(22f, 11f, 28f), hillMat)
            };
            for (int h = 0; h < hills.Length; h++)
            {
                var r = hills[h].GetComponent<Renderer>();
                if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Decorative trees around expanded village perimeter (well clear of all 4 buildings)
            Vector3[] treePositions =
            {
                new Vector3(-9.2f, 0f, 9.6f),
                new Vector3(8.6f, 0f, 9.8f),
                new Vector3(12.2f, 0f, 4.8f),
                new Vector3(9.4f, 0f, -7.8f),
                new Vector3(-9.4f, 0f, -7.8f),
                new Vector3(-12.2f, 0f, 4.6f),
                new Vector3(-5.2f, 0f, 11.4f),
                new Vector3(5.2f, 0f, 11.4f)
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
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.56f, 0.78f, 0.94f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 260f;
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

        private static MineStation BuildMineStation(
            PaletteMaterials mats,
            PrototypeConfig config,
            BlacksmithController blacksmith,
            GameObject ironOrePrefab,
            GameObject mineLv01Prefab,
            GameObject miningPadVisualPrefab,
            GameObject sharedUpgradePadPrefab,
            UiStylePalette uiPalette)
        {
            var stationGo = new GameObject("MineStation_12OClock");
            Vector3 dualCenter = (config.minePadPosition + config.mineUpgradePadPosition) * 0.5f;
            stationGo.transform.position = new Vector3(dualCenter.x, 0f, dualCenter.z + 3.85f);

            // Upgradeable Visual child (1~10 level slots under dedicated Visual child)
            var visualMount = AttachUpgradeableVisualMount(stationGo, "Mine", mineLv01Prefab, config.mineLv01Yaw);
            var visualCtrl = stationGo.GetComponent<FacilityVisualController>();
            if (mineLv01Prefab == null)
            {
                CreatePrimNoCol(PrimitiveType.Sphere, "RockMain", visualMount, new Vector3(0f, 1.5f, 1.3f), new Vector3(4.8f, 3.4f, 3.0f), mats.StoneDark);
                CreatePrimNoCol(PrimitiveType.Cube, "TopBeam", visualMount, new Vector3(0f, 2.25f, -0.3f), new Vector3(2.6f, 0.42f, 0.54f), mats.Wood);
            }

            var oreOrigin = new GameObject("OreOriginPoint");
            oreOrigin.transform.SetParent(stationGo.transform, false);
            oreOrigin.transform.localPosition = new Vector3(0f, 1.0f, -1.35f);

            // Mining V2 Pickaxe Visual & Hit Feedback Anchor placed under station root so Lv.1~10 visual swaps preserve anchors
            var pickaxeAnchorGo = new GameObject("MiningPickaxeAnchor");
            pickaxeAnchorGo.transform.SetParent(stationGo.transform, false);
            pickaxeAnchorGo.transform.localPosition = new Vector3(-0.95f, 1.85f, -1.65f);
            pickaxeAnchorGo.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            pickaxeAnchorGo.transform.localScale = Vector3.one;

            var swingPivotGo = new GameObject("SwingPivot");
            swingPivotGo.transform.SetParent(pickaxeAnchorGo.transform, false);
            swingPivotGo.transform.localPosition = Vector3.zero;
            swingPivotGo.transform.localRotation = Quaternion.identity;
            swingPivotGo.transform.localScale = Vector3.one;

            var pickaxeSprite = FantasyUiBuilder.LoadOrConfigureFullRectSprite(PadsArtDir + "/MiningPad-Icon.png", 100f);
            var pickaxeSpriteGo = new GameObject("PickaxeIcon");
            pickaxeSpriteGo.transform.SetParent(swingPivotGo.transform, false);
            pickaxeSpriteGo.transform.localPosition = new Vector3(0.23f, 0.33f, 0f);
            pickaxeSpriteGo.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
            pickaxeSpriteGo.transform.localScale = Vector3.one * 0.25f;
            var pickaxeSr = pickaxeSpriteGo.AddComponent<SpriteRenderer>();
            pickaxeSr.sprite = pickaxeSprite;
            pickaxeSr.sortingOrder = 2;

            var pickaxeVisual = pickaxeAnchorGo.AddComponent<MiningPickaxeVisual>();
            SetPrivateField(pickaxeVisual, "swingPivot", swingPivotGo.transform);
            SetPrivateField(pickaxeVisual, "localSwingAxis", Vector3.forward);
            SetPrivateField(pickaxeVisual, "liftAngle", 68f);

            var hitAnchorGo = new GameObject("MiningHitAnchor");
            hitAnchorGo.transform.SetParent(stationGo.transform, false);
            hitAnchorGo.transform.localPosition = new Vector3(-0.75f, 2.75f, -1.65f);
            hitAnchorGo.transform.localRotation = Quaternion.identity;
            hitAnchorGo.transform.localScale = Vector3.one;

            // 1) Left Pad: Dedicated MiningPad (golden pickaxe FBX, auto-mining only)
            var miningPadGo = new GameObject("MineWorkPad");
            miningPadGo.transform.SetParent(stationGo.transform, false);
            miningPadGo.transform.position = config.minePadPosition;

            Renderer miningRingRenderer = null;
            if (miningPadVisualPrefab != null)
            {
                var visualInst = (GameObject)PrefabUtility.InstantiatePrefab(miningPadVisualPrefab, miningPadGo.transform);
                visualInst.name = "MiningPad_Visual";
                visualInst.transform.localPosition = Vector3.zero;
                visualInst.transform.localRotation = Quaternion.identity;
                visualInst.transform.localScale = Vector3.one;
                foreach (var r in visualInst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string lower = r.gameObject.name.ToLowerInvariant();
                    if (lower.Contains("ring") || lower.Contains("accent"))
                    {
                        miningRingRenderer = r;
                        break;
                    }
                }
            }
            else
            {
                var fallback = CreateCommonWorkPad(stationGo.transform, "MineWorkPadFallback", "채광", config.minePadPosition, mats, blacksmith, MineDualPadRadius);
                DestroyImmediateSafe(miningPadGo);
                miningPadGo = fallback.gameObject;
            }

            var miningPad = miningPadGo.GetComponent<WorkPad>();
            if (miningPad == null)
                miningPad = miningPadGo.AddComponent<WorkPad>();
            SetPrivateField(miningPad, "stationLabel", "채광");
            // Keep visual pad diameter at MineDualPadRadius (1.32m) while giving front-rim trigger forgiveness (1.55m)
            // without overlapping MineUpgradePad (1.55 + 1.32 = 2.87m < 3.50m center spacing).
            SetPrivateField(miningPad, "overrideRadius", MineMiningPadTriggerRadius);
            SetPrivateField(miningPad, "blacksmith", blacksmith);
            if (miningRingRenderer != null)
            {
                SetPrivateField(miningPad, "ringRenderer", miningRingRenderer);
                SetPrivateField(miningPad, "idleRingColor", new Color(0.92f, 0.72f, 0.22f, 1f));
                SetPrivateField(miningPad, "activeRingColor", new Color(0.28f, 0.94f, 0.39f, 1f));
                SetPrivateField(miningPad, "activeEmissionColor", new Color(0.18f, 0.85f, 0.28f, 1f));
            }
            AttachPadWorldLabel(miningPadGo.transform, "채광", FantasyUiBuilder.Hex("#FFE48F"), MineDualPadRadius, uiPalette);

            // 2) Right Pad: Shared Reusable UpgradePad (green up-arrow FBX, opens Mine Upgrade Popup only)
            FacilityUpgradePad upgradePadComp = null;
            if (sharedUpgradePadPrefab != null)
            {
                var upgradePadGo = (GameObject)PrefabUtility.InstantiatePrefab(sharedUpgradePadPrefab, stationGo.transform);
                upgradePadGo.name = "MineUpgradePad";
                upgradePadGo.transform.position = config.mineUpgradePadPosition;
                upgradePadGo.transform.rotation = Quaternion.identity;

                var upWorkPad = upgradePadGo.GetComponent<WorkPad>();
                if (upWorkPad != null)
                {
                    SetPrivateField(upWorkPad, "stationLabel", "업그레이드");
                    SetPrivateField(upWorkPad, "overrideRadius", MineDualPadRadius);
                    SetPrivateField(upWorkPad, "blacksmith", blacksmith);
                    SetPrivateField(upWorkPad, "allowSlideEntryFeedback", false);
                }

                upgradePadComp = upgradePadGo.GetComponent<FacilityUpgradePad>();
                if (upgradePadComp != null)
                {
                    SetPrivateField(upgradePadComp, "facilityId", "Mine");
                    SetPrivateField(upgradePadComp, "workPad", upWorkPad);
                }

                AttachPadWorldLabel(upgradePadGo.transform, "업그레이드", FantasyUiBuilder.Hex("#9EFFA8"), MineDualPadRadius, uiPalette);
            }

            var mine = stationGo.AddComponent<MineStation>();
            SetPrivateField(mine, "workPad", miningPad);
            SetPrivateField(mine, "upgradePad", upgradePadComp);
            SetPrivateField(mine, "visualController", visualCtrl);
            SetPrivateField(mine, "oreOriginPoint", oreOrigin.transform);
            SetPrivateField(mine, "ironOrePrefab", ironOrePrefab);
            SetPrivateField(mine, "oreChunkMaterial", mats.IronMetal);
            SetPrivateField(mine, "pickaxeVisual", pickaxeVisual);
            SetPrivateField(mine, "miningHitAnchor", hitAnchorGo.transform);

            return mine;
        }

        private static void AttachPadWorldLabel(Transform padTransform, string labelText, Color textColor, float padRadius, UiStylePalette uiPalette)
        {
            if (uiPalette == null) return;
            var labelCanvasGo = new GameObject("PadLabelCanvas");
            labelCanvasGo.transform.SetParent(padTransform, false);
            labelCanvasGo.transform.localPosition = new Vector3(0f, 0.24f, -(padRadius + 0.36f));
            labelCanvasGo.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);

            var canvas = labelCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 6;

            var rt = labelCanvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(220f, 52f);
            rt.localScale = Vector3.one * 0.0082f;

            var plate = CreateUiImage("LabelPlate", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, FantasyUiBuilder.Hex("#0D2138", 0.88f), uiPalette.rounded12Sprite);
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;

            var txt = FantasyUiBuilder.CreateTmpText("LabelText", plate.rectTransform, labelText, 30f, TMPro.TextAlignmentOptions.Center, textColor, uiPalette.fontBold, uiPalette.tmpOutlineSmallLight);
            StretchFull(txt.rectTransform);
        }

        private static ForgeStation BuildForgeStation(PaletteMaterials mats, PrototypeConfig config, BlacksmithController blacksmith, GameObject ironOrePrefab, GameObject ironCratePrefab, GameObject forgeLv01Prefab)
        {
            var stationGo = new GameObject("ForgeStation_9OClock");
            // Placed directly at 12 o'clock (+Z) of the 9 o'clock pad facing South (180 deg) for full front visibility & zero pad occlusion
            stationGo.transform.position = config.forgePadPosition + new Vector3(0f, 0f, 3.75f);

            // Upgradeable Visual child (Forge-Lv01 includes stone arch, roof, chimney, and static anvil prop)
            var visualMount = AttachUpgradeableVisualMount(stationGo, "Forge", forgeLv01Prefab, config.forgeLv01Yaw);
            if (forgeLv01Prefab == null)
            {
                CreatePrimNoCol(PrimitiveType.Cube, "ForgeBase", visualMount, new Vector3(-0.2f, 1.0f, 0f), new Vector3(2.4f, 2.0f, 2.8f), mats.Stone);
                CreatePrimNoCol(PrimitiveType.Cube, "TerracottaRoof", visualMount, new Vector3(0.1f, 2.25f, 0f), new Vector3(3.0f, 0.36f, 3.4f), mats.RoofTerracotta, Quaternion.Euler(0f, 0f, -14f));
            }

            // Gameplay furnace fire glow & throw anchors aligned along the Forge's facing direction (separate from upgradeable Visual)
            var forgeAnchors = new GameObject("ForgeAnchors");
            forgeAnchors.transform.SetParent(stationGo.transform, false);
            forgeAnchors.transform.localPosition = Vector3.zero;
            forgeAnchors.transform.localRotation = Quaternion.Euler(0f, config.forgeLv01Yaw, 0f);

            CreatePrimNoCol(PrimitiveType.Cube, "FurnaceCoalBed", forgeAnchors.transform, new Vector3(0f, 0.40f, -0.36f), new Vector3(0.95f, 0.20f, 0.55f), mats.FireGlow);
            var hearthLightGo = new GameObject("FurnaceHearthLight");
            hearthLightGo.transform.SetParent(forgeAnchors.transform, false);
            hearthLightGo.transform.localPosition = new Vector3(0f, 0.78f, -0.05f);
            var hearthLight = hearthLightGo.AddComponent<Light>();
            hearthLight.type = LightType.Point;
            hearthLight.color = new Color(1.0f, 0.56f, 0.14f);
            hearthLight.intensity = 2.4f;
            hearthLight.range = 3.6f;

            var mouth = new GameObject("FurnaceMouthPoint");
            mouth.transform.SetParent(forgeAnchors.transform, false);
            mouth.transform.localPosition = new Vector3(0f, 0.95f, 0.45f);

            var crateSpawn = new GameObject("CrateSpawnOrigin");
            crateSpawn.transform.SetParent(forgeAnchors.transform, false);
            crateSpawn.transform.localPosition = new Vector3(0f, 1.55f, 1.05f);

            var stackRoot = new GameObject("CrateOutputStackRoot");
            stackRoot.transform.SetParent(stationGo.transform, false);
            stackRoot.transform.position = config.forgePadPosition + new Vector3(0.2f, 0f, -2.45f);

            var progressAnchor = new GameObject("ProgressBarAnchor");
            progressAnchor.transform.SetParent(stationGo.transform, false);
            progressAnchor.transform.localPosition = new Vector3(0.2f, 0f, -0.35f);

            var pad = CreateCommonWorkPad(stationGo.transform, "ForgeWorkPad", "대장간", config.forgePadPosition, mats, blacksmith, config.workPadRadius);

            var forge = stationGo.AddComponent<ForgeStation>();
            SetPrivateField(forge, "workPad", pad);
            SetPrivateField(forge, "furnaceMouthPoint", mouth.transform);
            SetPrivateField(forge, "crateSpawnOrigin", crateSpawn.transform);
            SetPrivateField(forge, "crateOutputStackRoot", stackRoot.transform);
            SetPrivateField(forge, "progressBarAnchor", progressAnchor.transform);
            SetPrivateField(forge, "ironOrePrefab", ironOrePrefab);
            SetPrivateField(forge, "ironCratePrefab", ironCratePrefab);
            SetPrivateField(forge, "oreChunkMaterial", mats.IronMetal);
            SetPrivateField(forge, "crateWoodMaterial", mats.Wood);
            SetPrivateField(forge, "crateIronMaterial", mats.IronMetal);

            return forge;
        }

        private static ShopStation BuildShopStation(PaletteMaterials mats, PrototypeConfig config, BlacksmithController blacksmith, GameObject ironCratePrefab, GameObject shopLv01Prefab)
        {
            var stationGo = new GameObject("ShopStation_6OClock");
            // P0: Place Shop building SOUTH (-Z) of ShopWorkPad facing NORTH (+Z, yaw=0) so ShopWorkPad sits unobstructed between Central Plaza and Shop!
            stationGo.transform.position = config.shopPadPosition + new Vector3(0f, 0f, -2.55f);

            // Upgradeable Visual child (Shop-Lv01 stall facing North toward pad & plaza)
            var visualMount = AttachUpgradeableVisualMount(stationGo, "Shop", shopLv01Prefab, config.shopLv01Yaw);
            if (shopLv01Prefab == null)
            {
                CreatePrimNoCol(PrimitiveType.Cube, "ShopCounterBase", visualMount, new Vector3(0f, 0.48f, 0f), new Vector3(3.2f, 0.96f, 1.25f), mats.Wood);
                CreatePrimNoCol(PrimitiveType.Cube, "AwningMain", visualMount, new Vector3(0f, 1.85f, 0.35f), new Vector3(3.55f, 0.22f, 1.55f), mats.BannerRed, Quaternion.Euler(-14f, 0f, 0f));
            }

            // Counter target sits on the North side (+Z) facing ShopWorkPad for crisp crate throw landings
            var counterReceive = new GameObject("CounterReceivePoint");
            counterReceive.transform.SetParent(stationGo.transform, false);
            counterReceive.transform.localPosition = new Vector3(0f, 1.08f, 0.55f);

            var progressAnchor = new GameObject("ProgressBarAnchor");
            progressAnchor.transform.SetParent(stationGo.transform, false);
            progressAnchor.transform.localPosition = new Vector3(0f, 0f, 0f);

            var pad = CreateCommonWorkPad(stationGo.transform, "ShopWorkPad", "판매소", config.shopPadPosition, mats, blacksmith, config.workPadRadius);
            SetPrivateField(pad, "allowSlideEntryFeedback", true);

            var shop = stationGo.AddComponent<ShopStation>();
            SetPrivateField(shop, "workPad", pad);
            SetPrivateField(shop, "counterReceivePoint", counterReceive.transform);
            SetPrivateField(shop, "progressBarAnchor", progressAnchor.transform);
            SetPrivateField(shop, "ironCratePrefab", ironCratePrefab);
            SetPrivateField(shop, "goldCoinMaterial", mats.BrassGold);

            return shop;
        }

        private static MercenaryOfficeStation BuildMercenaryOfficeStation(PaletteMaterials mats, PrototypeConfig config, BlacksmithController blacksmith, Sprite ringSprite, GameObject mercenaryLv01Prefab, UiStylePalette uiPalette)
        {
            var stationGo = new GameObject("MercenaryOfficeStation_3OClock");
            // Placed directly at 12 o'clock (+Z) of the 3 o'clock pad facing South (180 deg) for full front doorway, lantern & banner
            stationGo.transform.position = config.mercenaryPadPosition + new Vector3(0f, 0f, 3.45f);

            // Upgradeable Visual child (MercenaryOffice-Lv01 blue-tile roof cabin, lantern & banner)
            var visualMount = AttachUpgradeableVisualMount(stationGo, "MercenaryOffice", mercenaryLv01Prefab, config.mercenaryLv01Yaw);
            if (mercenaryLv01Prefab == null)
            {
                CreatePrimNoCol(PrimitiveType.Cube, "OfficeWalls", visualMount, new Vector3(0.20f, 1.32f, 0f), new Vector3(2.42f, 1.86f, 2.82f), mats.PlasterWall);
                CreatePrimNoCol(PrimitiveType.Cube, "TerracottaRoof", visualMount, new Vector3(0.10f, 2.46f, 0f), new Vector3(3.15f, 0.36f, 3.45f), mats.RoofTerracotta, Quaternion.Euler(0f, 0f, 14f));
            }

            // Common WorkPad at 3 o'clock (modal-opening pad keeps normal feedback without slide skid)
            var pad = CreateCommonWorkPad(stationGo.transform, "MercenaryWorkPad", "용병소", config.mercenaryPadPosition, mats, blacksmith, config.workPadRadius);
            SetPrivateField(pad, "allowSlideEntryFeedback", false);

            // World-Space Radial Progress Gauge & TMP Outlined Status Label on top of the pad (above InnerStone top y=0.135)
            var padCanvasGo = new GameObject("MercenaryPadGaugeCanvas");
            padCanvasGo.transform.SetParent(pad.transform, false);
            padCanvasGo.transform.localPosition = new Vector3(0f, 0.148f, 0f);
            padCanvasGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var padCanvas = padCanvasGo.AddComponent<Canvas>();
            padCanvas.renderMode = RenderMode.WorldSpace;
            padCanvas.sortingOrder = 5;

            var padCanvasRect = padCanvasGo.GetComponent<RectTransform>();
            padCanvasRect.sizeDelta = new Vector2(320f, 320f);
            float worldSpan = config.workPadRadius * 2.02f;
            padCanvasRect.localScale = Vector3.one * (worldSpan / 320f);

            var radialBg = CreateUiImage("PadRadialBg", padCanvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(316f, 316f), new Color(0.16f, 0.19f, 0.17f, 0.92f), ringSprite);
            radialBg.raycastTarget = false;

            var radialFill = CreateUiImage("PadRadialFill", radialBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.95f, 0.77f, 0.24f, 1f), ringSprite);
            radialFill.raycastTarget = false;
            radialFill.type = Image.Type.Filled;
            radialFill.fillMethod = Image.FillMethod.Radial360;
            radialFill.fillOrigin = (int)Image.Origin360.Top;
            radialFill.fillClockwise = true;
            radialFill.fillAmount = 0f;
            radialBg.gameObject.SetActive(false);

            var padStatusText = FantasyUiBuilder.CreateTmpText("PadWorldStatusText", padCanvasRect, "후원", 50f, TMPro.TextAlignmentOptions.Center, Color.white, uiPalette.fontBold, uiPalette.tmpOutlineMediumLight);
            padStatusText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            padStatusText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            padStatusText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            padStatusText.rectTransform.anchoredPosition = new Vector2(0f, -172f);
            padStatusText.rectTransform.sizeDelta = new Vector2(340f, 74f);

            // Overhead building title sign floating cleanly centered above the Lv01 roof (Fantasy navy plate + TMP outline)
            var signCanvasGo = new GameObject("OfficeTitleCanvas");
            signCanvasGo.transform.SetParent(stationGo.transform, false);
            signCanvasGo.transform.localPosition = new Vector3(0f, 3.85f, 0f);
            signCanvasGo.transform.localRotation = Quaternion.Euler(42f, 0f, 0f);
            var signCanvas = signCanvasGo.AddComponent<Canvas>();
            signCanvas.renderMode = RenderMode.WorldSpace;
            signCanvas.sortingOrder = 6;
            var signRect = signCanvasGo.GetComponent<RectTransform>();
            signRect.sizeDelta = new Vector2(260f, 64f);
            signRect.localScale = Vector3.one * 0.0095f;

            var signBgImg = CreateUiImage("SignPlate", signRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, FantasyUiBuilder.Hex("#102640", 0.94f), uiPalette.rounded12Sprite);
            signBgImg.type = Image.Type.Sliced;
            signBgImg.raycastTarget = false;
            var signText = FantasyUiBuilder.CreateTmpText("SignText", signBgImg.rectTransform, "용병 사무소", 32f, TMPro.TextAlignmentOptions.Center, FantasyUiBuilder.Hex("#FFE5A6"), uiPalette.fontBold, uiPalette.tmpOutlineSmallLight);
            StretchFull(signText.rectTransform);

            var mercenary = stationGo.AddComponent<MercenaryOfficeStation>();
            SetPrivateField(mercenary, "workPad", pad);
            SetPrivateField(mercenary, "padRadialFillImage", radialFill);
            SetPrivateField(mercenary, "padRadialBgImage", radialBg);
            SetPrivateField(mercenary, "padWorldStatusText", padStatusText);

            return mercenary;
        }

        private static void BuildEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static void BuildUiCanvas(BlacksmithController blacksmith, MineStation mine, ForgeStation forge, ShopStation shop, MercenaryOfficeStation mercenary)
        {
            var canvasGo = new GameObject("GameHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1280f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<UiFontInitializer>();

            var canvasRect = canvasGo.GetComponent<RectTransform>();
            var defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var whiteRectSprite = CreateOrLoadRectSprite();
            var circleSprite = CreateOrLoadCircleSprite();

            // --- TOP-LEFT: Level Badge + Cyan XP Bar (720x1280 Portrait Reference) ---
            var levelPanel = CreateUiRect("TopLeft_LevelPanel", canvasRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -32f), new Vector2(290f, 64f));
            var badgeBg = CreateUiImage("LevelBadge", levelPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(62f, 62f), new Color(0.12f, 0.44f, 0.92f, 1f), whiteRectSprite);
            var levelNumText = CreateUiText("LevelText", badgeBg.rectTransform, "1", 30, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(levelNumText.rectTransform);

            var xpBg = CreateUiImage("ExpBarBg", levelPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(210f, 32f), new Color(0.10f, 0.14f, 0.22f, 0.92f), whiteRectSprite);
            var xpFill = CreateUiImage("ExpBarFill", xpBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.16f, 0.80f, 0.96f, 1f), whiteRectSprite);
            xpFill.rectTransform.offsetMin = new Vector2(4f, 4f);
            xpFill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            xpFill.type = Image.Type.Filled;
            xpFill.fillMethod = Image.FillMethod.Horizontal;
            xpFill.fillAmount = 0f;

            var xpLabel = CreateUiText("ExpLabel", xpBg.rectTransform, "EXP 0 / 30", 16, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(xpLabel.rectTransform);

            // --- TOP-RIGHT: Gold Counter ---
            var goldBg = CreateUiImage("TopRight_GoldPanel", canvasRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -36f), new Vector2(184f, 54f), new Color(0.10f, 0.14f, 0.22f, 0.92f), whiteRectSprite);
            var coinIcon = CreateUiImage("CoinIcon", goldBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(38f, 38f), new Color(0.98f, 0.78f, 0.16f, 1f), circleSprite);
            var coinMark = CreateUiText("CoinMark", coinIcon.rectTransform, "G", 20, TextAnchor.MiddleCenter, new Color(0.45f, 0.25f, 0.02f, 1f), defaultFont, true);
            StretchFull(coinMark.rectTransform);

            var goldText = CreateUiText("GoldAmountText", goldBg.rectTransform, "0", 26, TextAnchor.MiddleRight, Color.white, defaultFont, true);
            goldText.rectTransform.anchorMin = Vector2.zero;
            goldText.rectTransform.anchorMax = Vector2.one;
            goldText.rectTransform.offsetMin = new Vector2(56f, 0f);
            goldText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // --- TOP-CENTER STATUS & STAGE 1-2 GOAL ---
            var statusBg = CreateUiImage("TopCenter_StatusPanel", canvasRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(672f, 92f), new Color(0.12f, 0.16f, 0.24f, 0.84f), whiteRectSprite);
            var oreText = CreateUiText("OreCountText", statusBg.rectTransform, "광석 주머니: 0 / 10", 20, TextAnchor.MiddleLeft, Color.white, defaultFont, true);
            oreText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            oreText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            oreText.rectTransform.offsetMin = new Vector2(18f, 2f);
            oreText.rectTransform.offsetMax = new Vector2(-8f, -6f);

            var crateText = CreateUiText("CrateCountText", statusBg.rectTransform, "장비 상자: 0 / 10", 20, TextAnchor.MiddleRight, new Color(0.88f, 0.94f, 1f, 1f), defaultFont, true);
            crateText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            crateText.rectTransform.anchorMax = new Vector2(1f, 1f);
            crateText.rectTransform.offsetMin = new Vector2(8f, 2f);
            crateText.rectTransform.offsetMax = new Vector2(-18f, -6f);

            var goalText = CreateUiText("GoalStatusText", statusBg.rectTransform, "광산(12시) 채광 → 대장간(9시) 제작 → 판매소(6시) 판매", 17, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.62f, 1f), defaultFont, true);
            goalText.rectTransform.anchorMin = new Vector2(0f, 0f);
            goalText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            goalText.rectTransform.offsetMin = new Vector2(14f, 6f);
            goalText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            // --- FORGE WORLD-TRACKED PROGRESS BAR ---
            var forgeBarBg = CreateUiImage("ForgeProgressBar", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 24f), new Color(0.12f, 0.12f, 0.14f, 0.92f), whiteRectSprite);
            var forgeBarFill = CreateUiImage("Fill", forgeBarBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.58f, 0.12f, 1f), whiteRectSprite);
            forgeBarFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            forgeBarFill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            forgeBarFill.type = Image.Type.Filled;
            forgeBarFill.fillMethod = Image.FillMethod.Horizontal;
            forgeBarFill.fillAmount = 0f;

            var forgeBarCtrl = canvasGo.AddComponent<ForgeProgressBarUI>();
            SetPrivateField(forgeBarCtrl, "forgeStation", forge);
            SetPrivateField(forgeBarCtrl, "canvasRect", canvasRect);
            SetPrivateField(forgeBarCtrl, "barRoot", forgeBarBg.rectTransform);
            SetPrivateField(forgeBarCtrl, "fillImage", forgeBarFill);

            // --- SHOP WORLD-TRACKED SELL PROGRESS BAR ---
            var shopBarBg = CreateUiImage("ShopProgressBar", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 22f), new Color(0.12f, 0.12f, 0.14f, 0.92f), whiteRectSprite);
            var shopBarFill = CreateUiImage("Fill", shopBarBg.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.80f, 0.18f, 1f), whiteRectSprite);
            shopBarFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            shopBarFill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            shopBarFill.type = Image.Type.Filled;
            shopBarFill.fillMethod = Image.FillMethod.Horizontal;
            shopBarFill.fillAmount = 0f;

            var shopBarCtrl = canvasGo.AddComponent<ShopProgressBarUI>();
            SetPrivateField(shopBarCtrl, "shopStation", shop);
            SetPrivateField(shopBarCtrl, "canvasRect", canvasRect);
            SetPrivateField(shopBarCtrl, "barRoot", shopBarBg.rectTransform);
            SetPrivateField(shopBarCtrl, "fillImage", shopBarFill);

            // --- FLOATING DRAG JOYSTICK ---
            var joyRoot = CreateUiRect("DragJoystick", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 124f));
            var joyGroup = joyRoot.gameObject.AddComponent<CanvasGroup>();
            joyGroup.blocksRaycasts = false;
            joyGroup.interactable = false;

            var joyRing = CreateUiImage("Ring", joyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 124f), new Color(1f, 1f, 1f, 0.24f), circleSprite);
            joyRing.raycastTarget = false;
            var joyKnob = CreateUiImage("Knob", joyRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f), new Color(1f, 0.94f, 0.72f, 0.78f), circleSprite);
            joyKnob.raycastTarget = false;

            var joyCtrl = canvasGo.AddComponent<DragJoystickUI>();
            SetPrivateField(joyCtrl, "blacksmith", blacksmith);
            SetPrivateField(joyCtrl, "canvasRect", canvasRect);
            SetPrivateField(joyCtrl, "ringTransform", joyRing.rectTransform);
            SetPrivateField(joyCtrl, "knobTransform", joyKnob.rectTransform);
            SetPrivateField(joyCtrl, "canvasGroup", joyGroup);

            // --- BOTTOM-LEFT RESET QA BUTTON ---
            var resetBg = CreateUiImage("ResetTestButton", canvasRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 30f), new Vector2(134f, 46f), new Color(0.24f, 0.28f, 0.36f, 0.88f), whiteRectSprite);
            var resetBtn = resetBg.gameObject.AddComponent<Button>();
            var resetTxt = CreateUiText("Label", resetBg.rectTransform, "테스트 초기화", 16, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(resetTxt.rectTransform);

            // --- BOTTOM-RIGHT EXPEDITION HUD WIDGET ---
            BuildExpeditionHudWidget(canvasGo, canvasRect, mercenary, defaultFont, whiteRectSprite, circleSprite);

            // --- FULLSCREEN MERCENARY OFFICE MODAL UI (Topmost Sibling) ---
            BuildMercenaryOfficeModalUi(canvasGo, canvasRect, mercenary, defaultFont, whiteRectSprite, circleSprite);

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

        private static void BuildExpeditionHudWidget(
            GameObject canvasGo,
            RectTransform canvasRect,
            MercenaryOfficeStation mercenary,
            Font defaultFont,
            Sprite whiteRectSprite,
            Sprite circleSprite)
        {
            var widgetBg = CreateUiImage(
                "BottomRight_ExpeditionWidget",
                canvasRect,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-24f, 30f),
                new Vector2(242f, 62f),
                new Color(0.10f, 0.14f, 0.22f, 0.92f),
                whiteRectSprite);
            widgetBg.raycastTarget = false;

            var badgeCircle = CreateUiImage(
                "BadgeCircle",
                widgetBg.rectTransform,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(10f, 0f),
                new Vector2(44f, 44f),
                new Color(0.80f, 0.22f, 0.20f, 1f),
                circleSprite);
            badgeCircle.raycastTarget = false;

            var badgeText = CreateUiText("BadgeText", badgeCircle.rectTransform, "원정", 15, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            StretchFull(badgeText.rectTransform);

            var statusLabel = CreateUiText("StatusLabel", widgetBg.rectTransform, "원정 5.0초", 16, TextAnchor.MiddleLeft, Color.white, defaultFont, true);
            statusLabel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            statusLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusLabel.rectTransform.offsetMin = new Vector2(64f, 0f);
            statusLabel.rectTransform.offsetMax = new Vector2(-12f, -4f);

            var barBg = CreateUiImage(
                "ProgressBarBg",
                widgetBg.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.05f, 0.07f, 0.11f, 0.95f),
                whiteRectSprite);
            barBg.raycastTarget = false;
            barBg.rectTransform.offsetMin = new Vector2(64f, 10f);
            barBg.rectTransform.offsetMax = new Vector2(-12f, 24f);

            var barFill = CreateUiImage(
                "ProgressBarFill",
                barBg.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.91f, 0.74f, 0.29f, 1f),
                whiteRectSprite);
            barFill.raycastTarget = false;
            barFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            barFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillAmount = 0f;

            widgetBg.gameObject.SetActive(false);

            var widgetCtrl = canvasGo.AddComponent<ExpeditionHudWidget>();
            SetPrivateField(widgetCtrl, "station", mercenary);
            SetPrivateField(widgetCtrl, "widgetRoot", widgetBg.gameObject);
            SetPrivateField(widgetCtrl, "badgeCircleImage", badgeCircle);
            SetPrivateField(widgetCtrl, "badgeIconText", badgeText);
            SetPrivateField(widgetCtrl, "progressFillImage", barFill);
            SetPrivateField(widgetCtrl, "statusLabelText", statusLabel);
        }

        private static void BuildMercenaryOfficeModalUi(
            GameObject canvasGo,
            RectTransform canvasRect,
            MercenaryOfficeStation mercenary,
            Font defaultFont,
            Sprite whiteRectSprite,
            Sprite circleSprite)
        {
            // Fullscreen dimmed modal backdrop (#080A0BDD)
            var dimOverlay = CreateUiImage(
                "MercenaryDimOverlay",
                canvasRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.031f, 0.039f, 0.043f, 0.87f),
                whiteRectSprite);
            dimOverlay.raycastTarget = true;

            // --- 1) OFFER PANEL ---
            var offerBorder = CreateUiImage(
                "OfferPanel",
                dimOverlay.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(548f, 412f),
                new Color(0.341f, 0.325f, 0.282f, 1f), // #575348 border
                whiteRectSprite);

            var offerInner = CreateUiImage(
                "InnerCard",
                offerBorder.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.071f, 0.078f, 0.082f, 1f), // #121415 card bg
                whiteRectSprite);
            offerInner.rectTransform.offsetMin = new Vector2(3f, 3f);
            offerInner.rectTransform.offsetMax = new Vector2(-3f, -3f);

            var partyTitle = CreateUiText("PartyTitleText", offerInner.rectTransform, "보통 용병단", 34, TextAnchor.MiddleCenter, Color.white, defaultFont, true);
            partyTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            partyTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            partyTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            partyTitle.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            partyTitle.rectTransform.sizeDelta = new Vector2(-48f, 52f);

            var divider = CreateUiImage("Divider", offerInner.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-56f, 2f), new Color(0.28f, 0.27f, 0.24f, 0.9f), whiteRectSprite);
            divider.raycastTarget = false;

            // Info Rows (Success Rate, Required Crates, Reward Range)
            var rateValue = CreateOfferRow(offerInner.rectTransform, "Row_SuccessRate", "원정 성공률", "90%", -108f, Color.white, defaultFont);
            var crateValue = CreateOfferRow(offerInner.rectTransform, "Row_RequiredCrates", "필요 장비 상자", "철제 상자 0 / 5", -166f, Color.white, defaultFont);
            var rewardValue = CreateOfferRow(offerInner.rectTransform, "Row_RewardRange", "예상 보상", "성공 시 100~1,000 G", -224f, new Color(1.0f, 0.83f, 0.39f, 1f), defaultFont);

            // Bottom Action Buttons: [후원하기] & [닫기]
            var sponsorBtnImg = CreateUiImage(
                "SponsorButton",
                offerInner.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 0f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.757f, 0.604f, 0.298f, 1f), // #C19A4C
                whiteRectSprite);
            sponsorBtnImg.rectTransform.offsetMin = new Vector2(28f, 28f);
            sponsorBtnImg.rectTransform.offsetMax = new Vector2(-10f, 100f);
            var sponsorBtn = sponsorBtnImg.gameObject.AddComponent<Button>();
            var sponsorTxt = CreateUiText("Label", sponsorBtnImg.rectTransform, "후원하기", 24, TextAnchor.MiddleCenter, new Color(0.09f, 0.086f, 0.059f, 1f), defaultFont, true);
            StretchFull(sponsorTxt.rectTransform);

            var closeBtnImg = CreateUiImage(
                "CloseButton",
                offerInner.rectTransform,
                new Vector2(0.5f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.267f, 0.278f, 0.290f, 1f), // #44474A
                whiteRectSprite);
            closeBtnImg.rectTransform.offsetMin = new Vector2(10f, 28f);
            closeBtnImg.rectTransform.offsetMax = new Vector2(-28f, 100f);
            var closeBtn = closeBtnImg.gameObject.AddComponent<Button>();
            var closeTxt = CreateUiText("Label", closeBtnImg.rectTransform, "닫기", 24, TextAnchor.MiddleCenter, new Color(0.945f, 0.945f, 0.945f, 1f), defaultFont, true);
            StretchFull(closeTxt.rectTransform);

            // --- 2) RESULT / 3s REVEAL BLACK BOX PANEL ---
            var resultBorder = CreateUiImage(
                "ResultBlackBoxPanel",
                dimOverlay.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(492f, 332f),
                new Color(0.341f, 0.325f, 0.282f, 1f), // #575348 subtle border
                whiteRectSprite);

            var resultInner = CreateUiImage(
                "BlackBoxInner",
                resultBorder.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.035f, 0.035f, 0.035f, 1f), // #090909 pitch black
                whiteRectSprite);
            resultInner.rectTransform.offsetMin = new Vector2(3f, 3f);
            resultInner.rectTransform.offsetMax = new Vector2(-3f, -3f);

            var resultContentGo = new GameObject("ResultContentGroup");
            resultContentGo.transform.SetParent(resultInner.rectTransform, false);
            var resultContentRect = resultContentGo.AddComponent<RectTransform>();
            StretchFull(resultContentRect);

            var resultTitle = CreateUiText("ResultTitleText", resultContentRect, "대박", 48, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.37f, 1f), defaultFont, true);
            resultTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            resultTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            resultTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            resultTitle.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            resultTitle.rectTransform.sizeDelta = new Vector2(-32f, 70f);

            var goldRowRect = CreateUiRect("ResultGoldRow", resultContentRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(360f, 58f));
            var resultCoinIcon = CreateUiImage("ResultCoinIcon", goldRowRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(44f, 44f), new Color(0.98f, 0.78f, 0.16f, 1f), circleSprite);
            resultCoinIcon.raycastTarget = false;
            var resultCoinMark = CreateUiText("Mark", resultCoinIcon.rectTransform, "G", 22, TextAnchor.MiddleCenter, new Color(0.42f, 0.24f, 0.02f, 1f), defaultFont, true);
            StretchFull(resultCoinMark.rectTransform);

            var resultGoldText = CreateUiText("ResultGoldText", goldRowRect, "1,000 G", 38, TextAnchor.MiddleLeft, new Color(1.0f, 0.83f, 0.39f, 1f), defaultFont, true);
            resultGoldText.rectTransform.anchorMin = Vector2.zero;
            resultGoldText.rectTransform.anchorMax = Vector2.one;
            resultGoldText.rectTransform.offsetMin = new Vector2(138f, 0f);
            resultGoldText.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var confirmBtnImg = CreateUiImage(
                "ConfirmButton",
                resultInner.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.757f, 0.604f, 0.298f, 1f), // #C19A4C
                whiteRectSprite);
            confirmBtnImg.rectTransform.offsetMin = new Vector2(28f, 28f);
            confirmBtnImg.rectTransform.offsetMax = new Vector2(-28f, 100f);
            var confirmBtn = confirmBtnImg.gameObject.AddComponent<Button>();
            var confirmTxt = CreateUiText("Label", confirmBtnImg.rectTransform, "확인", 24, TextAnchor.MiddleCenter, new Color(0.09f, 0.086f, 0.059f, 1f), defaultFont, true);
            StretchFull(confirmTxt.rectTransform);

            // Start hidden
            offerBorder.gameObject.SetActive(false);
            resultBorder.gameObject.SetActive(false);
            dimOverlay.gameObject.SetActive(false);

            var mercUi = canvasGo.AddComponent<MercenaryOfficeUI>();
            SetPrivateField(mercUi, "station", mercenary);
            SetPrivateField(mercUi, "dimOverlayRoot", dimOverlay.gameObject);
            SetPrivateField(mercUi, "offerPanelRoot", offerBorder.gameObject);
            SetPrivateField(mercUi, "partyTitleText", partyTitle);
            SetPrivateField(mercUi, "successRateValueText", rateValue);
            SetPrivateField(mercUi, "requiredCrateValueText", crateValue);
            SetPrivateField(mercUi, "rewardRangeValueText", rewardValue);
            SetPrivateField(mercUi, "sponsorButton", sponsorBtn);
            SetPrivateField(mercUi, "sponsorButtonImage", sponsorBtnImg);
            SetPrivateField(mercUi, "sponsorButtonText", sponsorTxt);
            SetPrivateField(mercUi, "closeButton", closeBtn);
            SetPrivateField(mercUi, "resultPanelRoot", resultBorder.gameObject);
            SetPrivateField(mercUi, "resultBoxRect", resultBorder.rectTransform);
            SetPrivateField(mercUi, "resultContentGroup", resultContentGo);
            SetPrivateField(mercUi, "resultTitleText", resultTitle);
            SetPrivateField(mercUi, "resultGoldRow", goldRowRect.gameObject);
            SetPrivateField(mercUi, "resultGoldText", resultGoldText);
            SetPrivateField(mercUi, "confirmButton", confirmBtn);
        }

        private static Text CreateOfferRow(Transform parent, string name, string label, string value, float anchoredY, Color valueColor, Font font)
        {
            var row = CreateUiRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, anchoredY), new Vector2(-56f, 44f));

            var labelText = CreateUiText("Label", row, label, 21, TextAnchor.MiddleLeft, new Color(0.725f, 0.733f, 0.757f, 1f), font, false);
            labelText.rectTransform.anchorMin = new Vector2(0f, 0f);
            labelText.rectTransform.anchorMax = new Vector2(0.46f, 1f);
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;

            var valueText = CreateUiText("Value", row, value, 22, TextAnchor.MiddleRight, valueColor, font, true);
            valueText.rectTransform.anchorMin = new Vector2(0.46f, 0f);
            valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueText.rectTransform.offsetMin = Vector2.zero;
            valueText.rectTransform.offsetMax = Vector2.zero;

            return valueText;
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

        private static Sprite CreateOrLoadRingSprite()
        {
            string assetPath = SpritesDir + "/UI_Ring.png";
            if (!File.Exists(assetPath))
            {
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float outerRadius = size * 0.48f;
                float innerRadius = size * 0.33f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        float outerAlpha = Mathf.Clamp01((outerRadius - dist) * 0.85f);
                        float innerAlpha = Mathf.Clamp01((dist - innerRadius) * 0.85f);
                        float alpha = outerAlpha * innerAlpha;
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
