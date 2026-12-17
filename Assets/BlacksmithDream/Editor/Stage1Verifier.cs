using System;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Effects;
using BlacksmithDream.MiningV2;
using BlacksmithDream.Player;
using BlacksmithDream.SideGrip;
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
            Debug.Log("[Stage1Verifier] === Starting Stage 1 + Mine Upgrade Automated Verification ===");

            // 1. Build Stage 1 Scene
            BlacksmithSceneBuilder.BuildStage1SceneBatch();

            // 2. Verify ALL Drive Tables (Item, Mining, MiningConfig, MineLevel, Craft, SellPrice, Donate*)
            var repo = new GameDataRepository();
            Assert(repo.Load(), "GameDataRepository failed to load GameTables.json");
            Assert(repo.Root.itemList.Count == 11, $"Expected 11 ItemList rows, got {repo.Root.itemList.Count}");
            Assert(Mathf.Approximately(repo.MiningTickSeconds, 0.5f), $"Expected MiningTickSeconds=0.5, got {repo.MiningTickSeconds}");
            Assert(repo.Root.miningRows.Count == 50, $"Expected 50 Mining rows (10 levels x 5 ores), got {repo.Root.miningRows.Count}");
            Assert(repo.GetAllMiningYields() != null && repo.GetAllMiningYields().Count == 10,
                $"Expected 10 MiningYield rows, got {(repo.GetAllMiningYields() != null ? repo.GetAllMiningYields().Count : 0)}");

            var allMineLevels = repo.GetAllMineLevels();
            Assert(allMineLevels != null && allMineLevels.Count == 10, $"Expected 10 MineLevel rows, got {(allMineLevels != null ? allMineLevels.Count : 0)}");
            var lv1 = repo.GetMineLevelRow(1);
            var lv2 = repo.GetMineLevelRow(2);
            var lv10 = repo.GetMineLevelRow(10);
            Assert(lv1 != null && lv1.needGold == 0 && Mathf.Approximately(lv1.tickCnt, 0.50f) && lv1.oreCapacity == 10 && lv1.levelGroupIdx == 1 && lv1.nextLevel == 2,
                "MineLevel Lv.1 mismatch");
            Assert(lv2 != null && lv2.needGold == 300 && Mathf.Approximately(lv2.tickCnt, 0.50f) && lv2.oreCapacity == 12 && lv2.levelGroupIdx == 2 && lv2.nextLevel == 3,
                "MineLevel Lv.2 mismatch");
            Assert(lv10 != null && lv10.needGold == 2700 && Mathf.Approximately(lv10.tickCnt, 0.50f) && lv10.oreCapacity == 30 && lv10.levelGroupIdx == 10 && lv10.nextLevel == -1,
                "MineLevel Lv.10 MAX mismatch");

            var y1 = repo.GetMiningYieldRow(1);
            var y2 = repo.GetMiningYieldRow(2);
            var y10 = repo.GetMiningYieldRow(10);
            Assert(y1 != null && y1.OreCapacity == 10 && y1.OneOreChance == 78000 && y1.TwoOreChance == 16000 && y1.ThreeOreChance == 5000 && y1.FourOreChance == 1000,
                "MiningYield Lv.1 mismatch");
            Assert(y2 != null && y2.OreCapacity == 12 && y2.OneOreChance == 75000 && y2.TwoOreChance == 18000 && y2.ThreeOreChance == 6000 && y2.FourOreChance == 1000,
                "MiningYield Lv.2 mismatch");
            Assert(y10 != null && y10.OreCapacity == 30 && y10.OneOreChance == 51000 && y10.TwoOreChance == 29000 && y10.ThreeOreChance == 15000 && y10.FourOreChance == 5000,
                "MiningYield Lv.10 mismatch");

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
            Assert(Mathf.Approximately(repo.GetOreDropPercent(2, ItemIds.IronOre), 80f) &&
                   Mathf.Approximately(repo.GetOreDropPercent(2, ItemIds.CopperOre), 20f),
                "Mine Level 2 drop group must be 80% Iron / 20% Copper");

            // 3. Verify Independent MineLevel Class + Ore Bag Cap (10 -> 11 -> 19) + Crate Cap (10)
            var mineLevel = new MineLevel(repo, 1);
            var inv = new InventoryManager(mineLevel.CurrentOreCapacity, 10, 0);

            Assert(mineLevel.CurrentLevel == 1 && !mineLevel.IsMaxLevel && mineLevel.UpgradeCostGold == 300,
                "MineLevel Lv.1 initial state mismatch");
            Assert(!mineLevel.CanUpgrade(inv) && !mineLevel.TryUpgrade(inv), "Upgrade must fail with 0 G");

            for (int i = 0; i < 10; i++)
                Assert(inv.TryAddOre(ItemIds.IronOre, 1), $"Failed adding ore #{i + 1}");
            Assert(inv.IsOreBagFull, "Ore bag should be full at 10 (Mine Lv.1)");
            Assert(!inv.TryAddOre(ItemIds.IronOre, 1), "11th ore must be rejected at Mine Lv.1");

            // 4. Verify Atomic Crafting (10 -> 10 crates) & Crate Capacity Cap (10)
            for (int i = 0; i < 10; i++)
            {
                var recipe = inv.FindNextCraftableRecipe(repo.GetAllCraftRows());
                Assert(recipe != null && recipe.needItemIdx == ItemIds.IronOre && recipe.resultItemIdx == ItemIds.IronCrate,
                    $"Expected Iron craft recipe at step {i + 1}");
                Assert(inv.TryConsumeAndCraft(recipe), $"Craft #{i + 1} failed");
            }
            Assert(inv.GetCount(ItemIds.IronOre) == 0, "Iron ore must be 0 after crafting all 10");
            Assert(inv.GetCount(ItemIds.IronCrate) == 10, "Iron crate must be 10 after crafting all 10");
            Assert(!inv.CanAddCrate(1), "11th crate must be rejected when CrateCapacity is 10");

            // 4b. Verify Shop Auto-Sell (5 iron crates -> 75 gold)
            for (int i = 0; i < 5; i++)
            {
                Assert(inv.TryConsumeItem(ItemIds.IronCrate, 1), $"Sell consume #{i + 1} failed");
                inv.AddGold(repo.GetSellPrice(ItemIds.IronCrate));
            }
            Assert(inv.GetCount(ItemIds.IronCrate) == 5, "5 Iron crates must remain after selling 5 of 10");
            Assert(inv.Gold == 75, $"Expected 75 gold after selling 5 Iron crates, got {inv.Gold}");

            // 5. Verify Mine Upgrade Gold Deduction, Capacity Expansion & Lv.10 MAX Cap
            inv.AddGold(224); // total 299 G
            Assert(!mineLevel.CanUpgrade(inv) && !mineLevel.TryUpgrade(inv) && inv.Gold == 299,
                "Upgrade must reject 299 G without deducting gold");
            inv.AddGold(1); // total 300 G
            Assert(mineLevel.CanUpgrade(inv) && mineLevel.TryUpgrade(inv), "Upgrade Lv.1 -> Lv.2 must succeed at 300 G");
            Assert(inv.Gold == 0 && mineLevel.CurrentLevel == 2 && Mathf.Approximately(mineLevel.CurrentTickSeconds, 0.50f) && inv.OreBagCapacity == 12,
                "Post-upgrade Lv.2 state mismatch");
            for (int i = 0; i < 12; i++)
                Assert(inv.TryAddOre(ItemIds.IronOre, 1), $"Lv.2 bag must accept ore #{i + 1}");
            Assert(!inv.TryAddOre(ItemIds.IronOre, 1), "13th ore must be rejected at Mine Lv.2");

            inv.AddGold(20000);
            int upgradesToMax = 0;
            while (!mineLevel.IsMaxLevel)
            {
                Assert(mineLevel.TryUpgrade(inv), $"Upgrade failed at Lv.{mineLevel.CurrentLevel}");
                upgradesToMax++;
                Assert(upgradesToMax <= 10, "Infinite upgrade loop detected");
            }
            Assert(mineLevel.CurrentLevel == 10 && mineLevel.IsMaxLevel &&
                   Mathf.Approximately(mineLevel.CurrentTickSeconds, 0.50f) &&
                   mineLevel.CurrentOreCapacity == 30 && inv.OreBagCapacity == 30,
                "Mine Lv.10 MAX state mismatch");
            Assert(!mineLevel.CanUpgrade(inv) && !mineLevel.TryUpgrade(inv), "Upgrade must be disabled at Lv.10 MAX");

            // 5b. Verify Mining V2 Final-Hit Overflow (29/30 + 4 -> 33/30, then blocked, and craftable)
            inv.ResetItemsForTesting(0);
            for (int i = 0; i < 29; i++)
                Assert(inv.TryAddOre(ItemIds.IronOre, 1), $"Failed seeding ore #{i + 1} for Lv.10 overflow test");
            Assert(inv.GetTotalOreCount() == 29 && !inv.IsOreBagFull, "Expected 29/30 before final overflow hit");
            Assert(inv.TryAddMinedOreAllowingFinalOverflow(ItemIds.IronOre, 4, y10), "Final valid hit at 29/30 must credit all 4 ores");
            Assert(inv.GetTotalOreCount() == 33 && inv.IsOreBagFull, $"Expected 33/30 FULL after overflow hit, got {inv.GetTotalOreCount()}");
            Assert(!inv.TryAddMinedOreAllowingFinalOverflow(ItemIds.IronOre, 1, y10), "Additional mining hit at 33/30 must be rejected");
            var overflowRecipe = inv.FindNextCraftableRecipe(repo.GetAllCraftRows());
            Assert(overflowRecipe != null && inv.TryConsumeAndCraft(overflowRecipe), "Overflow ore at 33/30 must be craftable at Forge");
            Assert(inv.GetTotalOreCount() == 32, "Total ore must decrement cleanly from 33 to 32 after crafting 1 crate");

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
            }

            var ironOrePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.IronOrePrefabPath);

            // 7. Verify MiningPad Visual Prefab & Shared UpgradePad Prefab
            var miningPadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.MiningPadVisualPrefabPath);
            var upgradePadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.UpgradePadPrefabPath);
            Assert(miningPadPrefab != null, $"Missing MiningPad visual prefab at {BlacksmithSceneBuilder.MiningPadVisualPrefabPath}");
            Assert(upgradePadPrefab != null, $"Missing shared UpgradePad prefab at {BlacksmithSceneBuilder.UpgradePadPrefabPath}");
            Assert(miningPadPrefab.GetComponentsInChildren<Collider>(true).Length == 0, "MiningPad_Visual must have no colliders");
            Assert(upgradePadPrefab.GetComponentsInChildren<Collider>(true).Length == 0, "UpgradePad prefab must have no colliders");
            Assert(upgradePadPrefab.GetComponent<FacilityUpgradePad>() != null && upgradePadPrefab.GetComponent<WorkPad>() != null,
                "Shared UpgradePad.prefab must include WorkPad and FacilityUpgradePad");

            // 8. Verify Scene Structure, Dual Non-Overlapping Mine Pads, and UI
            var scene = EditorSceneManager.OpenScene("Assets/BlacksmithDream/Scenes/MainGame.unity", OpenSceneMode.Single);
            Assert(scene.IsValid(), "MainGame.unity failed to open");
            Assert(UnityEngine.Object.FindAnyObjectByType<GameManager>() != null, "Missing GameManager in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<MovementFeedbackAudio>() != null, "Missing MovementFeedbackAudio in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<MovementDustPool>() != null, "Missing MovementDustPool in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<BlacksmithController>() != null, "Missing BlacksmithController in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<QuarterViewCameraFollow>() != null, "Missing QuarterViewCameraFollow in scene");

            var mine = UnityEngine.Object.FindAnyObjectByType<MineStation>();
            var forge = UnityEngine.Object.FindAnyObjectByType<ForgeStation>();
            var shop = UnityEngine.Object.FindAnyObjectByType<ShopStation>();
            var mercenary = UnityEngine.Object.FindAnyObjectByType<MercenaryOfficeStation>();
            Assert(mine != null && mine.MiningPad != null && mine.UpgradePad != null && mine.UpgradePad.Pad != null,
                "MineStation must have separate MiningPad and shared UpgradePad wired");
            Assert(mine.PickaxeVisual != null && mine.MiningHitAnchor != null && mine.HitFeedback != null,
                "MineStation must have MiningPickaxeVisual, MiningHitAnchor, and MiningHitFeedback wired");
            var fxSo = new SerializedObject(mine.HitFeedback);
            Assert(fxSo.FindProperty("label").objectReferenceValue != null && fxSo.FindProperty("cartLabel").objectReferenceValue != null,
                "MiningHitFeedback must have both label and cartLabel wired");
            Assert(fxSo.FindProperty("hit").objectReferenceValue != null &&
                   fxSo.FindProperty("good").objectReferenceValue != null &&
                   fxSo.FindProperty("great").objectReferenceValue != null &&
                   fxSo.FindProperty("perfect").objectReferenceValue != null &&
                   fxSo.FindProperty("cartPlusOne").objectReferenceValue != null &&
                   fxSo.FindProperty("cartPlusTwo").objectReferenceValue != null &&
                   fxSo.FindProperty("cartPlusThree").objectReferenceValue != null &&
                   fxSo.FindProperty("cartPlusFour").objectReferenceValue != null,
                "MiningHitFeedback must have all 4 bubble sprites and all 4 cart +1~+4 sprites assigned");
            Assert(mine.MiningHitAnchor.parent == mine.transform && mine.PickaxeVisual.transform.parent == mine.transform,
                "MiningPickaxeAnchor and MiningHitAnchor must live under MineStation root so facility visual swaps preserve them");
            Assert(mine.UpgradePad.FacilityId == "Mine", $"Mine UpgradePad facilityId must be 'Mine', got '{mine.UpgradePad.FacilityId}'");

            float padGap = Vector3.Distance(mine.MiningPad.transform.position, mine.UpgradePad.transform.position);
            float combinedRadii = mine.MiningPad.GetEffectiveRadius() + mine.UpgradePad.Pad.GetEffectiveRadius();
            Assert(padGap > combinedRadii + 0.25f,
                $"Mine MiningPad and UpgradePad triggers overlap or are too close! dist={padGap:F2}m, r1+r2={combinedRadii:F2}m");

            Assert(forge != null && shop != null && mercenary != null && mercenary.Pad != null, "Missing Forge/Shop/MercenaryOffice in scene");
            Assert(forge.Pad != null && shop.Pad != null, "Forge/Shop WorkPads missing");

            // P0: Verify 6 o'clock Shop pad sits unobstructed BETWEEN Central Plaza (0,0) and Shop building (-Z)
            Assert(shop.Pad.transform.position.z < -2.0f && shop.Pad.transform.position.z > shop.transform.position.z,
                $"P0 Shop pad must sit between Central Plaza and Shop building! padZ={shop.Pad.transform.position.z:F2}, shopZ={shop.transform.position.z:F2}");
            Assert(shop.CounterReceivePoint != null && shop.CounterReceivePoint.position.z > shop.transform.position.z,
                "P0 Shop CounterReceivePoint must face North (+Z) toward ShopWorkPad");

            // P2: Verify slide feedback allowed ONLY on normal work pads (Mine/Forge/Shop), disabled on modal pads (Upgrade/Mercenary)
            Assert(mine.MiningPad.AllowSlideEntryFeedback && forge.Pad.AllowSlideEntryFeedback && shop.Pad.AllowSlideEntryFeedback,
                "Mine/Forge/Shop pads must allow P2 slide entry feedback");
            Assert(!mine.UpgradePad.Pad.AllowSlideEntryFeedback && !mercenary.Pad.AllowSlideEntryFeedback,
                "Modal-opening Upgrade/Mercenary pads must disable P2 slide entry feedback");
            Assert(mine.IronOrePrefab == ironOrePrefab, "MineStation must reference IronOre_101001001.prefab");
            Assert(forge.IronOrePrefab == ironOrePrefab, "ForgeStation must reference IronOre_101001001.prefab");

            // 9. Verify ALL 5 Crate Prefabs
            int[] allCrateIds = { ItemIds.IronCrate, ItemIds.CopperCrate, ItemIds.SilverCrate, ItemIds.GoldCrate, ItemIds.MythrilCrate };
            string[] allCratePaths =
            {
                BlacksmithSceneBuilder.IronCratePrefabPath,
                BlacksmithSceneBuilder.CopperCratePrefabPath,
                BlacksmithSceneBuilder.SilverCratePrefabPath,
                BlacksmithSceneBuilder.GoldCratePrefabPath,
                BlacksmithSceneBuilder.MithrilCratePrefabPath
            };
            for (int c = 0; c < allCrateIds.Length; c++)
            {
                var cratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(allCratePaths[c]);
                Assert(cratePrefab != null && visualCatalog.GetPrefab(allCrateIds[c]) == cratePrefab,
                    $"Crate prefab missing or not registered in ItemVisualCatalog: {allCrateIds[c]}");
            }

            // 10. Verify Blacksmith Rig, Animator & Two-Hand IK
            var bsCtrl = UnityEngine.Object.FindAnyObjectByType<BlacksmithController>();
            Assert(bsCtrl.CharacterAnimator != null && !bsCtrl.CharacterAnimator.applyRootMotion, "Blacksmith Animator invalid");
            var animController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BlacksmithSceneBuilder.BlacksmithAnimatorPath);
            Assert(animController != null && animController.layers.Length > 0 && animController.layers[0].iKPass, "AnimatorController IK Pass missing");
            var handIk = bsCtrl.CharacterAnimator.GetComponent<BlacksmithCarryHandIK>();
            Assert(handIk != null && handIk.LeftHandHandle != null && handIk.RightHandHandle != null, "Two-Hand IK missing");

            // 10b. Verify Hand Cart Lv.1 Prefabs (V1 preserved + V2 active in slot 0), Contract Anchors & 10-slot Upgrade Structure
            var cartVisPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.CartLv01VisualPrefabPath);
            var cartV2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.CartLv01V2VisualPrefabPath);
            var cartPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlacksmithSceneBuilder.BlacksmithCartPrefabPath);
            Assert(cartVisPrefab != null && cartV2Prefab != null && cartPrefab != null,
                "Missing Cart_Lv01_Visual.prefab, Cart_Lv01_V2.prefab, or BlacksmithCart.prefab");
            Assert(cartPrefab.GetComponentsInChildren<Collider>(true).Length == 0, "BlacksmithCart.prefab must not contain colliders");
            Assert(bsCtrl.ActiveCart != null, "BlacksmithController.ActiveCart must be wired in scene");
            var cart = bsCtrl.ActiveCart;
            Assert(cart.transform.parent == null, "BlacksmithCart must be an independent root/sibling prefab, never parented to Animator bones");
            Assert(cart.WheelLeft != null && cart.WheelRight != null, "Cart missing WheelLeft or WheelRight");
            Assert(cart.LeftHandHandle != null && cart.RightHandHandle != null, "Cart missing LeftHandHandle or RightHandHandle");
            Assert(cart.CargoSocket != null, "Cart missing CargoSocket");
            var oreGainAnchor = cart.OreGainFxAnchor;
            Assert(oreGainAnchor != null && !oreGainAnchor.IsChildOf(cart.WheelLeft) && !oreGainAnchor.IsChildOf(cart.WheelRight),
                "Cart OreGainFxAnchor must exist on cargo bed and never be parented to spinning wheels");
            Assert(cart.LevelVisualPrefabs != null && cart.LevelVisualPrefabs.Length == 10 && cart.LevelVisualPrefabs[0] == cartV2Prefab,
                "Cart must have 10-slot upgradeable LevelVisualPrefabs with Cart_Lv01_V2 assigned to slot 0");
            var v2Driver = cart.GetComponentInChildren<CartV2DistanceDriver>(true);
            Assert(v2Driver != null && v2Driver.rider != null && v2Driver.riderOrigin != null && v2Driver.idle != null && v2Driver.run != null,
                "Cart V2 active visual must carry a fully wired CartV2DistanceDriver");

            // 11. Verify UI (No EXP HUD or LevelUpPopup; MineUpgradePopupUI, MercenaryOfficeUI & SaleFeedbackController present)
            var hudCtrl = UnityEngine.Object.FindAnyObjectByType<GameHudController>();
            Assert(hudCtrl != null && hudCtrl.GoldPanelRect != null, "Missing GameHudController or GoldPanelRect");
            Assert(UnityEngine.Object.FindAnyObjectByType<SaleFeedbackController>() != null, "Missing SaleFeedbackController in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<ForgeProgressBarUI>() != null, "Missing ForgeProgressBarUI");
            Assert(UnityEngine.Object.FindAnyObjectByType<ShopProgressBarUI>() != null, "Missing ShopProgressBarUI");
            Assert(UnityEngine.Object.FindAnyObjectByType<DragJoystickUI>() != null, "Missing DragJoystickUI");
            Assert(GameObject.Find("TopLeft_LevelHud") == null, "Deprecated TopLeft_LevelHud (EXP HUD) must be removed");
            Assert(GameObject.Find("LevelUpDimOverlay") == null, "Deprecated LevelUpPopup must be removed");

            var mercUi = UnityEngine.Object.FindAnyObjectByType<MercenaryOfficeUI>();
            var expHud = UnityEngine.Object.FindAnyObjectByType<ExpeditionHudWidget>();
            var mineUpgradeUi = UnityEngine.Object.FindAnyObjectByType<MineUpgradePopupUI>();
            var zoomUi = UnityEngine.Object.FindAnyObjectByType<CameraZoomUiWidget>();
            Assert(mercUi != null && !mercUi.IsOverlayVisible, "Missing MercenaryOfficeUI or overlay should start hidden");
            Assert(expHud != null && !expHud.IsWidgetVisible, "Missing ExpeditionHudWidget or widget should start hidden");
            Assert(mineUpgradeUi != null && !mineUpgradeUi.IsOpen, "Missing MineUpgradePopupUI or popup should start closed");
            Assert(zoomUi != null && zoomUi.ZoomSlider != null &&
                   Mathf.Approximately(zoomUi.ZoomSlider.minValue, QuarterViewCameraFollow.MinZoomPercent) &&
                   Mathf.Approximately(zoomUi.ZoomSlider.maxValue, QuarterViewCameraFollow.MaxZoomPercent) &&
                   Mathf.Approximately(zoomUi.ZoomSlider.value, QuarterViewCameraFollow.MaxZoomPercent) &&
                   zoomUi.PercentLabelText == "100%",
                "CameraZoomUiWidget missing or misconfigured (expected 20%~100%, initial 100%)");

            // Verify reusable UiStylePalette
            var palette = AssetDatabase.LoadAssetAtPath<UiStylePalette>(FantasyUiBuilder.PaletteAssetPath);
            Assert(palette != null && palette.fontBold != null &&
                   palette.primaryGreenButtonPrefab != null && palette.secondaryBlueButtonPrefab != null && palette.confirmGoldButtonPrefab != null,
                "UiStylePalette missing font or reusable button prefabs");

            // 12. Verify ALL 4 Building Visual Controllers (10-slot Lv.1~10 upgrade structure)
            var visualControllers = UnityEngine.Object.FindObjectsByType<FacilityVisualController>();
            Assert(visualControllers.Length == 4, $"Expected 4 FacilityVisualControllers, got {visualControllers.Length}");
            for (int v = 0; v < visualControllers.Length; v++)
            {
                var vc = visualControllers[v];
                Assert(vc.VisualMount != null && vc.VisualMount.childCount == 1, $"Facility '{vc.FacilityId}' must have dedicated Visual child");
                Assert(vc.LevelVisualPrefabs != null && vc.LevelVisualPrefabs.Length == 10 && vc.LevelVisualPrefabs[0] != null,
                    $"Facility '{vc.FacilityId}' must have 10-slot LevelVisualPrefabs with Lv.1 assigned");
                Assert(vc.ResolvePrefabForLevel(10) == vc.LevelVisualPrefabs[0],
                    $"Facility '{vc.FacilityId}' must gracefully fall back to Lv.1 prefab when Lv.10 art is not yet assigned");
            }

            // 13. Verify Movement Feedback Prototype default switches (Stage B ON, Stage C & Phase 2 experimental OFF by default)
            var cfg = AssetDatabase.LoadAssetAtPath<PrototypeConfig>("Assets/BlacksmithDream/Resources/PrototypeConfig.asset");
            Assert(cfg != null, "Missing PrototypeConfig.asset");
            Assert(cfg.enableFootstepDustAndAudio && cfg.enableMotionTiltFeedback &&
                   cfg.enableCrateStackFeedback && cfg.enableWorkPadImpactFeedback,
                "Stage B movement feedback switches must default to ON");
            Assert(!cfg.enableCompletionDepartureBoost,
                "Stage C departure boost must default to OFF until enabled for comparison testing");
            Assert(!cfg.enableEnhancedStackInertia && !cfg.enablePadSlideFeedback && !cfg.enableSaleFeedback,
                "Phase 2 experimental switches (P1/P2/P3) must default to OFF until enabled via comparison preset");

            // 14. Verify Ground Splat Material & Gradient Skybox
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(BlacksmithSceneBuilder.GroundSplatMatPath);
            Assert(groundMat != null && groundMat.GetTexture("_GrassMap") != null && groundMat.GetTexture("_DirtMap") != null &&
                   groundMat.GetTexture("_StoneMap") != null && groundMat.GetTexture("_SplatMap") != null,
                "Mat_GroundSplat missing textures");
            Assert(RenderSettings.skybox != null, "MainGame.unity must have a gradient Skybox assigned");
            Assert(EditorBuildSettings.scenes.Length >= 1 && EditorBuildSettings.scenes[0].path == "Assets/BlacksmithDream/Scenes/MainGame.unity",
                "MainGame.unity is not registered in EditorBuildSettings");

            Debug.Log("[Stage1Verifier] === ALL STAGE 1 + MINE UPGRADE VERIFICATIONS PASSED ===");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception("[Stage1Verifier] ASSERTION FAILED: " + message);
        }
    }
}
