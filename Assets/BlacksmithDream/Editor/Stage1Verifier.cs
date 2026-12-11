using System;
using BlacksmithDream.Core;
using BlacksmithDream.Data;
using BlacksmithDream.Player;
using BlacksmithDream.UI;
using BlacksmithDream.World;
using UnityEditor;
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

            // 2. Verify Data Tables
            var repo = new GameDataRepository();
            Assert(repo.Load(), "GameDataRepository failed to load GameTables.json");
            Assert(Mathf.Approximately(repo.MiningTickSeconds, 0.3f), $"Expected MiningTickSeconds=0.3, got {repo.MiningTickSeconds}");
            Assert(repo.GetActionExp("Mining") == 1, "Mining EXP must be 1");
            Assert(repo.GetActionExp("Craft") == 1, "Craft EXP must be 1");
            Assert(repo.GetActionExp("Donate") == 10, "Donate EXP must be 10");

            for (int i = 0; i < 50; i++)
            {
                var drop = repo.RollMiningDrop(1);
                Assert(drop != null && drop.itemIdx == ItemIds.IronOre && drop.cnt == 1,
                    "Mine Level 1 must always drop 1 Iron Ore");
            }

            // 3. Verify Ore Bag Cap (10) + Mining EXP (+10)
            var inv = new InventoryManager(10, 0, 0);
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
            Assert(inv.FindNextCraftableRecipe(repo.GetAllCraftRows()) == null, "No craftable recipe should remain");
            Assert(prog.TotalExp == 20, $"Expected 20 EXP after 10 mine + 10 craft, got {prog.TotalExp}");

            // 5. Verify Level-up & Max Level Cap
            prog.AddActionExp("Donate"); // +10 => 30 => Level 2
            Assert(prog.CurrentLevel == 2 && prog.CurrentLevelExp == 0 && prog.CurrentLevelNeedExp == 70,
                $"Expected Level 2 (0/70) at 30 EXP, got Lv.{prog.CurrentLevel} ({prog.CurrentLevelExp}/{prog.CurrentLevelNeedExp})");

            prog.AddExp(5000);
            Assert(prog.CurrentLevel == 10 && prog.IsMaxLevel, $"Expected Max Level 10, got Lv.{prog.CurrentLevel} (IsMax={prog.IsMaxLevel})");
            Assert(!prog.AddExp(100), "AddExp at Max Level must return false");

            // 6. Verify Scene Wiring
            var scene = EditorSceneManager.OpenScene("Assets/BlacksmithDream/Scenes/MainGame.unity", OpenSceneMode.Single);
            Assert(scene.IsValid(), "MainGame.unity failed to open");
            Assert(UnityEngine.Object.FindAnyObjectByType<GameManager>() != null, "Missing GameManager in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<BlacksmithController>() != null, "Missing BlacksmithController in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<QuarterViewCameraFollow>() != null, "Missing QuarterViewCameraFollow in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<MineStation>() != null, "Missing MineStation in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<ForgeStation>() != null, "Missing ForgeStation in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<GameHudController>() != null, "Missing GameHudController in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<ForgeProgressBarUI>() != null, "Missing ForgeProgressBarUI in scene");
            Assert(UnityEngine.Object.FindAnyObjectByType<DragJoystickUI>() != null, "Missing DragJoystickUI in scene");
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
