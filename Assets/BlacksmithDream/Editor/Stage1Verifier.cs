using System;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using BlacksmithDream.UI;
using BlacksmithDream.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlacksmithDream.EditorTools
{
    public static class Stage1Verifier
    {
        public static void RunAllVerificationsBatch()
        {
            Debug.Log("[Stage1Verifier] === Starting Stage 1 Automated Verification ===");

            // 1. Build Stage 1 Scene
            BlacksmithSceneBuilder.BuildStage1SceneBatch();

            // 2. Verify ALL Drive Tables (Item, Mining, MiningConfig, Level, ActionConfig, Craft, SellPrice, Donate*)
            var repo = new GameDataRepository();
            Assert(repo.Load(), "GameDataRepository failed to load GameTables.json");
            Assert(repo.Root.itemList.Count == 11, $"Expected 11 ItemList rows, got {repo.Root.itemList.Count}");
            Assert(Mathf.Approximately(repo.MiningTickSeconds, 0.3f), $"Expected MiningTickSeconds=0.3, got {repo.MiningTickSeconds}");
            Assert(repo.Root.miningRows.Count == 50, $"Expected 50 Mining rows (10 levels x 5 ores), got {repo.Root.miningRows.Count}");
            Assert(repo.GetActionExp("Mining") == 1, "Mining EXP must be 1");
            Assert(repo.GetActionExp("Craft") == 1, "Craft EXP must be 1");
            Assert(repo.GetActionExp("Donate") == 10, "Donate EXP must be 10");
            Assert(repo.GetActionExp("Sell") == 0, "Sell EXP must be 0");

            // Verify SellPrice table matches BlackSmith.SellPrice
            Assert(repo.GetSellPrice(ItemIds.IronCrate) == 15, "IronCrate SellPrice must be 15");
            Assert(repo.GetSellPrice(ItemIds.CopperCrate) == 60, "CopperCrate SellPrice must be 60");
            Assert(repo.GetSellPrice(ItemIds.SilverCrate) == 90, "SilverCrate SellPrice must be 90");
            Assert(repo.GetSellPrice(ItemIds.GoldCrate) == 130, "GoldCrate SellPrice must be 130");
            Assert(repo.GetSellPrice(ItemIds.MythrilCrate) == 180, "MythrilCrate SellPrice must be 180");

            // Verify Donate tables match BlackSmith.Donate*
            Assert(repo.DonateConfig.comeBackTime == 5 && repo.DonateConfig.coolTime == 3, "DonateConfig must be ComeBackTime=5, CoolTime=3");
            Assert(repo.GetDonateList().Count >= 1 && repo.GetDonateList()[0].mercenaryGroupIdx == 1001 && repo.GetDonateList()[0].needItemCnt == 5,
                "DonateList must include MercenaryGroup 1001 requiring 5 Iron Crates");
            Assert(Mathf.Approximately(repo.GetDonateSuccessRatePercent(1001), 90f), "Group 1001 Donate success rate must be 90%");
            Assert(repo.GetDonateReward(1001001).itemCnt == 0 && repo.GetDonateReward(1001002).itemCnt == 100 &&
                   repo.GetDonateReward(1001003).itemCnt == 250 && repo.GetDonateReward(1001004).itemCnt == 1000,
                "DonateRewardGroup 1001001..1001004 gold amounts must be 0, 100, 250, 1000");
            repo.GetDonateSuccessRewardRange(1001, out int minReward, out int maxReward);
            Assert(minReward == 100 && maxReward == 1000, $"Expected group 1001 reward range 100~1000, got {minReward}~{maxReward}");

            for (int i = 0; i < 50; i++)
            {
                var drop = repo.RollMiningDrop(1);
                Assert(drop != null && drop.itemIdx == ItemIds.IronOre && drop.cnt == 1,
                    "Mine Level 1 must always drop 1 Iron Ore");
            }

            // 3. Verify Ore Bag Cap (10) + Crate Capacity Cap (10) + Mining EXP (+10)
            var inv = new InventoryManager(10, 10, 0);
            var prog = new ProgressionManager(repo, 0);

            for (int i = 0; i < 10; i++)
            {
                Assert(inv.TryAddOre(ItemIds.IronOre, 1), $"Failed adding ore #{i + 1}");
                prog.AddActionExp("Mining");
            }
            Assert(inv.IsOreBagFull, "Ore bag should be full at 10");
            Assert(!inv.TryAddOre(ItemIds.IronOre, 1), "11th ore must be rejected");
            Assert(inv.GetCount(ItemIds.IronOre) == 10, "Iron ore count must remain 10");
            Assert(prog.TotalExp == 10, $"Expected 10 EXP after 10 mining ticks, got {prog.TotalExp}");

            // 4. Verify Atomic Crafting (10 -> 10 crates) + Craft EXP (+10 => total 20)
            for (int i = 0; i < 10; i++)
            {
                var recipe = inv.FindNextCraftableRecipe(repo.GetAllCraftRows());
                Assert(recipe != null && recipe.needItemIdx == ItemIds.IronOre && recipe.resultItemIdx == ItemIds.IronCrate,
                    $"Expected Iron craft recipe at step {i + 1}");
                Assert(inv.TryConsumeAndCraft(recipe), $"Craft #{i + 1} failed");
                prog.AddActionExp("Craft");
            }
            Assert(inv.GetCount(ItemIds.IronOre) == 0, "Iron ore must be 0 after crafting all 10");
            Assert(inv.GetCount(ItemIds.IronCrate) == 10, "Iron crate must be 10 after crafting all 10");
            Assert(!inv.CanAddCrate(1), "11th crate must be rejected when CrateCapacity is 10");
            Assert(inv.TryAddOre(ItemIds.IronOre, 1), "Adding 1 test ore should succeed");
            Assert(inv.FindNextCraftableRecipe(repo.GetAllCraftRows()) == null, "Craft must pause when crate stack is full (10/10)");
            Assert(inv.TryConsumeItem(ItemIds.IronOre, 1), "Cleanup test ore");
            Assert(prog.TotalExp == 20, $"Expected 20 EXP after 10 mine + 10 craft, got {prog.TotalExp}");

            // 4b. Verify Shop Auto-Sell (5 iron crates -> 75 gold, 0 EXP added)
            for (int i = 0; i < 5; i++)
            {
                Assert(inv.TryConsumeItem(ItemIds.IronCrate, 1), $"Sell consume #{i + 1} failed");
                inv.AddGold(repo.GetSellPrice(ItemIds.IronCrate));
            }
            Assert(inv.GetCount(ItemIds.IronCrate) == 5, "5 Iron crates must remain after selling 5 of 10");
            Assert(inv.Gold == 75, $"Expected 75 gold after selling 5 Iron crates, got {inv.Gold}");
            Assert(prog.TotalExp == 20, "Selling crates must grant 0 EXP");

            // 5. Verify Level-up & Max Level Cap
            prog.AddActionExp("Donate"); // +10 => 30 => Level 2
            Assert(prog.CurrentLevel == 2 && prog.CurrentLevelExp == 0 && prog.CurrentLevelNeedExp == 70,
                $"Expected Level 2 (0/70) at 30 EXP, got Lv.{prog.CurrentLevel} ({prog.CurrentLevelExp}/{prog.CurrentLevelNeedExp})");

            prog.AddExp(5000);
            Assert(prog.CurrentLevel == 10 && prog.IsMaxLevel, $"Expected Max Level 10, got Lv.{prog.CurrentLevel} (IsMax={prog.IsMaxLevel})");
            Assert(!prog.AddExp(100), "AddExp at Max Level must return false");

            // 6. Verify ALL 5 Ore Prefabs (101001001..101005001) & ItemVisualCatalog
            var visualCatalog = AssetDatabase.LoadAssetAtPath<ItemVisualCatalog>(BlacksmithSceneBuilder.VisualCatalogAssetPath);
            Assert(visualCatalog != null, $"Missing ItemVisualCatalog at {BlacksmithSceneBuilder.VisualCatalogAssetPath}");

            int[] allOreIds = { ItemIds.IronOre, ItemIds.CopperOre, ItemIds.SilverOre, ItemIds.GoldOre, ItemIds.MythrilOre };
            string[] allOrePaths =
            {
                BlacksmithSceneBuilder.IronOrePrefabPath,
                BlacksmithSceneBuilder.CopperOrePrefabPath,
                BlacksmithSceneBuilder.SilverOrePrefabPath,
                BlacksmithSceneBuilder.GoldOrePrefabPath,
                BlacksmithSceneBuilder.MithrilOrePrefabPath
            };

            for (int o = 0; o < allOreIds.Length; o++)
            {
                int expectedId = allOreIds[o];
                var orePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(allOrePaths[o]);
                Assert(orePrefab != null, $"Missing ore prefab at {allOrePaths[o]}");
                Assert(visualCatalog.GetPrefab(expectedId) == orePrefab, $"ItemVisualCatalog missing or mismatched entry for {expectedId}");

                var tag = orePrefab.GetComponent<ItemVisualTag>();
                Assert(tag != null && tag.ItemIdx == expectedId, $"Ore prefab {allOrePaths[o]} must carry ItemVisualTag with ItemIdx={expectedId}");
                Assert(orePrefab.GetComponentsInChildren<Collider>(true).Length == 0, $"Ore prefab {allOrePaths[o]} must not contain colliders");

                var tempInst = UnityEngine.Object.Instantiate(orePrefab);
                var renderers = tempInst.GetComponentsInChildren<MeshRenderer>(true);
                Assert(renderers.Length > 0, $"Ore prefab {allOrePaths[o]} must have MeshRenderer");
                Bounds b = renderers[0].bounds;
                for (int i = 0; i < renderers.Length; i++)
                {
                    var mat = renderers[i].sharedMaterial;
                    Assert(mat != null && mat.GetTexture("_BaseMap") != null, $"Ore prefab {allOrePaths[o]} material missing _BaseMap");
                    b.Encapsulate(renderers[i].bounds);
                }
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                Debug.Log($"[Stage1Verifier] Ore {expectedId} verified bounds={b.size} (maxDim={maxDim:F3}m)");
                UnityEngine.Object.DestroyImmediate(tempInst);
                Assert(maxDim >= 0.35f && maxDim <= 0.60f, $"Ore {expectedId} maxDim {maxDim:F3}m outside expected range");
            }

            var ironOrePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.IronOrePrefabPath);

            var scene = EditorSceneManager.OpenScene("Assets/BlacksmithDream/Scenes/MainGame.unity", OpenSceneMode.Single);
            Assert(scene.IsValid(), "MainGame.unity failed to open");
            Assert(UnityEngine.Object.FindAnyObjectByType<GameManager>() != null, "Missing GameManager in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<BlacksmithController>() != null, "Missing BlacksmithController in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<QuarterViewCameraFollow>() != null, "Missing QuarterViewCameraFollow in scene");

            var mine = UnityEngine.Object.FindAnyObjectByType<MineStation>();
            var forge = UnityEngine.Object.FindAnyObjectByType<ForgeStation>();
            var shop = UnityEngine.Object.FindAnyObjectByType<ShopStation>();
            var mercenary = UnityEngine.Object.FindAnyObjectByType<MercenaryOfficeStation>();
            Assert(mine != null, "Missing MineStation in scene");
            Assert(forge != null, "Missing ForgeStation in scene");
            Assert(shop != null, "Missing ShopStation in scene");
            Assert(mercenary != null && mercenary.Pad != null, "Missing MercenaryOfficeStation or WorkPad in scene");
            Assert(mine.IronOrePrefab == ironOrePrefab, "MineStation must reference IronOre_101001001.prefab");
            Assert(forge.IronOrePrefab == ironOrePrefab, "ForgeStation must reference the exact same IronOre_101001001.prefab");

            // 7. Verify ALL 5 Crate Prefabs (201001001..201005001), Shared Mesh, White BaseColor & ItemVisualCatalog
            int[] allCrateIds = { ItemIds.IronCrate, ItemIds.CopperCrate, ItemIds.SilverCrate, ItemIds.GoldCrate, ItemIds.MythrilCrate };
            string[] allCratePaths =
            {
                BlacksmithSceneBuilder.IronCratePrefabPath,
                BlacksmithSceneBuilder.CopperCratePrefabPath,
                BlacksmithSceneBuilder.SilverCratePrefabPath,
                BlacksmithSceneBuilder.GoldCratePrefabPath,
                BlacksmithSceneBuilder.MithrilCratePrefabPath
            };

            Mesh sharedCrateMesh = null;
            for (int c = 0; c < allCrateIds.Length; c++)
            {
                int expectedId = allCrateIds[c];
                var cratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(allCratePaths[c]);
                Assert(cratePrefab != null, $"Missing crate prefab at {allCratePaths[c]}");
                Assert(visualCatalog.GetPrefab(expectedId) == cratePrefab, $"ItemVisualCatalog missing or mismatched entry for {expectedId}");

                var cTag = cratePrefab.GetComponent<ItemVisualTag>();
                Assert(cTag != null && cTag.ItemIdx == expectedId, $"Crate prefab {allCratePaths[c]} must carry ItemVisualTag={expectedId}");
                Assert(cratePrefab.GetComponentsInChildren<Collider>(true).Length == 0, $"Crate prefab {allCratePaths[c]} must have no colliders");

                var mf = cratePrefab.GetComponentInChildren<MeshFilter>(true);
                var mr = cratePrefab.GetComponentInChildren<MeshRenderer>(true);
                Assert(mf != null && mf.sharedMesh != null && mr != null && mr.sharedMaterial != null, $"Crate prefab {expectedId} missing mesh or material");
                Assert(mr.sharedMaterial.GetTexture("_BaseMap") != null, $"Crate prefab {expectedId} material missing _BaseMap");
                Assert(mr.sharedMaterial.GetColor("_BaseColor") == Color.white, $"Crate prefab {expectedId} _BaseColor must be white (no tint)");

                if (sharedCrateMesh == null)
                    sharedCrateMesh = mf.sharedMesh;
                else
                    Assert(mf.sharedMesh == sharedCrateMesh, $"Crate prefab {expectedId} must share the exact IronCrate mesh");
            }

            var ironCratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.IronCratePrefabPath);
            Assert(forge.IronCratePrefab == ironCratePrefab, "ForgeStation must reference IronCrate_201001001.prefab");
            Assert(shop.IronCratePrefab == ironCratePrefab, "ShopStation must reference IronCrate_201001001.prefab");
            Assert(UnityEngine.Object.FindAnyObjectByType<ShopProgressBarUI>() != null, "Missing ShopProgressBarUI in scene");

            var blacksmithPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.BlacksmithPrefabPath);
            Assert(blacksmithPrefab != null, $"Missing Blacksmith prefab at {BlacksmithSceneBuilder.BlacksmithPrefabPath}");

            var bsCtrl = UnityEngine.Object.FindAnyObjectByType<BlacksmithController>();
            Assert(bsCtrl.CharacterAnimator != null, "BlacksmithController must have rigged Animator wired");
            Assert(bsCtrl.CarryCrateSocket != null && bsCtrl.IronCratePrefab == ironCratePrefab,
                "BlacksmithController must have CarryCrateSocket and IronCratePrefab wired for 10-crate vertical stack");
            Assert(!bsCtrl.CharacterAnimator.applyRootMotion, "Blacksmith Animator applyRootMotion must be disabled");
            Assert(bsCtrl.CharacterAnimator.avatar != null && bsCtrl.CharacterAnimator.avatar.isHuman && bsCtrl.CharacterAnimator.avatar.isValid,
                "Blacksmith Animator must have a valid Humanoid Avatar");

            var animController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BlacksmithSceneBuilder.BlacksmithAnimatorPath);
            Assert(animController != null, $"Missing AnimatorController at {BlacksmithSceneBuilder.BlacksmithAnimatorPath}");
            Assert(animController.layers.Length > 0 && animController.layers[0].iKPass,
                "BlacksmithAnimator Base Layer must have IK Pass enabled for Two-Hand Carry IK");
            var states = animController.layers[0].stateMachine.states;
            Assert(states.Length == 5, $"Expected 5 Animator states (Idle/Run/CarryIdle/CarryRun/Pickup), got {states.Length}");
            for (int i = 0; i < states.Length; i++)
                Assert(states[i].state.motion != null, $"Animator state '{states[i].state.name}' has null AnimationClip");

            var handIk = bsCtrl.CharacterAnimator.GetComponent<BlacksmithCarryHandIK>();
            Assert(handIk != null, "BlacksmithCarryHandIK must be attached directly on the Animator GameObject");
            Assert(handIk.LeftHandHandle != null && handIk.RightHandHandle != null,
                "BlacksmithCarryHandIK must have both LeftHandHandle and RightHandHandle wired");
            Assert(handIk.LeftHandHandle.parent == bsCtrl.CarryCrateSocket && handIk.RightHandHandle.parent == bsCtrl.CarryCrateSocket,
                "Hand handles must be children of CarryCrateSocket so hands never detach during bob/stop");

            Assert(UnityEngine.Object.FindAnyObjectByType<GameHudController>() != null, "Missing GameHudController in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<ForgeProgressBarUI>() != null, "Missing ForgeProgressBarUI in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<DragJoystickUI>() != null, "Missing DragJoystickUI in scene");

            var mercUi = UnityEngine.Object.FindAnyObjectByType<MercenaryOfficeUI>();
            var expHud = UnityEngine.Object.FindAnyObjectByType<ExpeditionHudWidget>();
            var levelUpUi = UnityEngine.Object.FindAnyObjectByType<LevelUpPopupUI>();
            Assert(mercUi != null && !mercUi.IsOverlayVisible, "Missing MercenaryOfficeUI or overlay should start hidden");
            Assert(expHud != null && !expHud.IsWidgetVisible, "Missing ExpeditionHudWidget or widget should start hidden");
            Assert(levelUpUi != null && !levelUpUi.IsOpen, "Missing LevelUpPopupUI or popup should start closed");

            // Verify reusable UiStylePalette (TMP NotoSansKR SDF, 5 outline materials, 3 button prefabs)
            var palette = AssetDatabase.LoadAssetAtPath<UiStylePalette>(FantasyUiBuilder.PaletteAssetPath);
            Assert(palette != null && palette.fontBold != null, "Missing UiStylePalette or NotoSansKR TMP_FontAsset");
            Assert(palette.tmpOutlineLargeLight != null && palette.tmpOutlineMediumLight != null &&
                   palette.tmpOutlineSmallLight != null && palette.tmpOutlineMediumDark != null &&
                   palette.tmpOutlineConfirmDark != null,
                "UiStylePalette missing one or more reusable TMP outline materials");
            Assert(palette.primaryGreenButtonPrefab != null && palette.secondaryBlueButtonPrefab != null &&
                   palette.confirmGoldButtonPrefab != null,
                "UiStylePalette missing one or more reusable FantasyButton prefabs");

            var cfg = AssetDatabase.LoadAssetAtPath<PrototypeConfig>("Assets/BlacksmithDream/Resources/PrototypeConfig.asset");
            Assert(cfg != null && cfg.initialMineLevel == 1, "PrototypeConfig.initialMineLevel must be 1 for Iron Ore / Mercenary inspection");

            // 8. Verify ALL 4 Lv01 Building Prefabs & Upgradeable FacilityVisualController mounts
            string[] buildingPaths =
            {
                BlacksmithSceneBuilder.MineLv01PrefabPath,
                BlacksmithSceneBuilder.ForgeLv01PrefabPath,
                BlacksmithSceneBuilder.ShopLv01PrefabPath,
                BlacksmithSceneBuilder.MercenaryLv01PrefabPath
            };
            for (int b = 0; b < buildingPaths.Length; b++)
            {
                var bp = AssetDatabase.LoadAssetAtPath<GameObject>(buildingPaths[b]);
                Assert(bp != null, $"Missing building visual prefab at {buildingPaths[b]}");
                Assert(bp.GetComponentsInChildren<Collider>(true).Length == 0, $"Building visual prefab {buildingPaths[b]} must not contain colliders");
                var renderers = bp.GetComponentsInChildren<MeshRenderer>(true);
                Assert(renderers.Length > 0, $"Building visual prefab {buildingPaths[b]} missing MeshRenderer");
                for (int r = 0; r < renderers.Length; r++)
                {
                    var mat = renderers[r].sharedMaterial;
                    Assert(mat != null && mat.GetTexture("_BaseMap") != null, $"Building prefab {buildingPaths[b]} missing _BaseMap");
                    Assert(mat.GetColor("_BaseColor") == Color.white, $"Building prefab {buildingPaths[b]} _BaseColor must be white");
                }
            }

            var visualControllers = UnityEngine.Object.FindObjectsByType<FacilityVisualController>();
            Assert(visualControllers.Length == 4, $"Expected 4 FacilityVisualControllers (Mine/Forge/Shop/MercenaryOffice), got {visualControllers.Length}");
            for (int v = 0; v < visualControllers.Length; v++)
            {
                var vc = visualControllers[v];
                Assert(vc.VisualMount != null && vc.VisualMount.childCount == 1, $"Facility '{vc.FacilityId}' must have dedicated Visual child with Lv01 model");
                Assert(vc.LevelVisualPrefabs != null && vc.LevelVisualPrefabs.Length >= 1 && vc.LevelVisualPrefabs[0] != null,
                    $"Facility '{vc.FacilityId}' missing Lv01 prefab reference for future upgrades");
            }

            // 9. Verify Ground Splat Material (Grass/Dirt/StonePlaza) & Gradient Skybox
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(BlacksmithSceneBuilder.GroundSplatMatPath);
            Assert(groundMat != null && groundMat.GetTexture("_GrassMap") != null && groundMat.GetTexture("_DirtMap") != null &&
                   groundMat.GetTexture("_StoneMap") != null && groundMat.GetTexture("_SplatMap") != null,
                "Mat_GroundSplat missing one or more ground BaseColor or SplatMap textures");
            Assert(RenderSettings.skybox != null, "MainGame.unity must have a gradient Skybox assigned");

            Assert(EditorBuildSettings.scenes.Length >= 1 && EditorBuildSettings.scenes[0].path == "Assets/BlacksmithDream/Scenes/MainGame.unity",
                "MainGame.unity is not registered in EditorBuildSettings");

            Debug.Log("[Stage1Verifier] === ALL STAGE 1 VERIFICATIONS PASSED ===");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception("[Stage1Verifier] ASSERTION FAILED: " + message);
        }
    }
}
