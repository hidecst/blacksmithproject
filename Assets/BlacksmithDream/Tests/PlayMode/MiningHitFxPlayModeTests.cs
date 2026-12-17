using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlacksmithDream.Tests
{
    public class MiningHitFxPlayModeTests
    {
        private const string IsolatedTestSaveFile = "blacksmith_save_test_mining_v2.json";

        [UnityTest]
        public IEnumerator VerifyMiningV2PickaxeHitFxAndOverflow()
        {
            var saveSystemType = Type.GetType("BlacksmithDream.Core.SaveSystem, Assembly-CSharp");
            Assert.IsNotNull(saveSystemType, "SaveSystem type missing");

            saveSystemType.GetMethod("SetSaveFileNameOverrideForTesting").Invoke(null, new object[] { IsolatedTestSaveFile });
            saveSystemType.GetMethod("DeleteSave").Invoke(null, null);

            try
            {
                SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
                yield return null;
                yield return null;
                yield return null;

                var gmType = Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
                var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
                var mineType = Type.GetType("BlacksmithDream.World.MineStation, Assembly-CSharp");
                var forgeType = Type.GetType("BlacksmithDream.World.ForgeStation, Assembly-CSharp");
                var hudType = Type.GetType("BlacksmithDream.UI.GameHudController, Assembly-CSharp");
                var hitFxType = Type.GetType("BlacksmithDream.MiningV2.MiningHitFeedback, Assembly-CSharp");
                var pickaxeType = Type.GetType("BlacksmithDream.MiningV2.MiningPickaxeVisual, Assembly-CSharp");

                var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
                var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
                var mine = UnityEngine.Object.FindAnyObjectByType(mineType) as MonoBehaviour;
                var forge = UnityEngine.Object.FindAnyObjectByType(forgeType) as MonoBehaviour;
                var hud = UnityEngine.Object.FindAnyObjectByType(hudType) as MonoBehaviour;

                Assert.IsNotNull(gm, "GameManager missing");
                Assert.IsNotNull(bs, "BlacksmithController missing");
                Assert.IsNotNull(mine, "MineStation missing");
                Assert.IsNotNull(forge, "ForgeStation missing");
                Assert.IsNotNull(hud, "GameHudController missing");

                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                yield return null;

                var inv = gmType.GetProperty("Inventory").GetValue(gm);
                var miningPad = mineType.GetProperty("MiningPad").GetValue(mine) as MonoBehaviour;
                var forgePad = forgeType.GetProperty("Pad").GetValue(forge) as MonoBehaviour;
                var pickaxe = mineType.GetProperty("PickaxeVisual").GetValue(mine) as MonoBehaviour;
                var hitFx = mineType.GetProperty("HitFeedback").GetValue(mine) as MonoBehaviour;
                var cart = bsType.GetProperty("ActiveCart").GetValue(bs) as MonoBehaviour;

                Assert.IsNotNull(miningPad, "MiningPad missing");
                Assert.IsNotNull(pickaxe, "MiningPickaxeVisual missing");
                Assert.IsNotNull(hitFx, "MiningHitFeedback missing");
                Assert.IsNotNull(cart, "ActiveCart missing");

                var labelField = hitFxType.GetField("label", BindingFlags.Instance | BindingFlags.NonPublic);
                var labelImg = labelField.GetValue(hitFx) as Image;
                Assert.IsNotNull(labelImg, "MiningHitFeedback.label missing");
                Assert.IsFalse(labelImg.raycastTarget, "MiningHitLabel raycastTarget must be false");

                var swingPivotField = pickaxeType.GetField("swingPivot", BindingFlags.Instance | BindingFlags.NonPublic);
                var swingPivot = swingPivotField.GetValue(pickaxe) as Transform;
                Assert.IsNotNull(swingPivot, "MiningPickaxeVisual.swingPivot missing");

                Vector3 miningPadPos = miningPad.transform.position;
                Vector3 offPadPos = new Vector3(0f, 0f, miningPadPos.z - 3.2f);

                // =========================================================================
                // TEST 1: Mid-tick exit cancellation (no grant, no UI, pickaxe hidden)
                // =========================================================================
                bs.transform.position = offPadPos;
                yield return null;
                Assert.IsFalse(swingPivot.gameObject.activeSelf, "Pickaxe must stay hidden off MiningPad");

                bs.transform.position = miningPadPos;
                yield return null;
                yield return new WaitForSeconds(0.22f); // mid-tick before 0.50s
                Assert.IsTrue((bool)mineType.GetProperty("IsMining").GetValue(mine), "Must be mining on MiningPad");
                Assert.IsTrue(swingPivot.gameObject.activeSelf, "Pickaxe must be visible while swinging");
                Assert.AreEqual(0, (int)mineType.GetProperty("TotalMiningHitsCount").GetValue(mine), "No ore grant before 0.50s");

                // Exit mid-tick
                bs.transform.position = offPadPos;
                yield return null;
                yield return null;
                Assert.IsFalse((bool)mineType.GetProperty("IsMining").GetValue(mine), "Mining must stop immediately on pad exit");
                Assert.IsFalse(swingPivot.gameObject.activeSelf, "Pickaxe must hide immediately on pad exit");
                Assert.AreEqual(0f, (float)mineType.GetProperty("TickProgress01").GetValue(mine), 0.001f);

                yield return new WaitForSeconds(0.70f);
                Assert.AreEqual(0, (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null), "No ore may be granted after mid-tick exit");
                Assert.AreEqual(0, (int)mineType.GetProperty("TotalMiningHitsCount").GetValue(mine), "No hit count after mid-tick exit");
                Assert.IsFalse(labelImg.enabled, "No hit FX label may appear after mid-tick exit");

                // =========================================================================
                // TEST 2: Four Hit FX variants (1=Hit!, 2=Good!, 3=Great!, 4=Perfect!)
                //         Deterministic test queue [1, 2, 3, 4] at Lv.1 (cap 10 -> 10/10)
                // =========================================================================
                var enqueueMethod = mineType.GetMethod("EnqueueForcedYieldCountsForTesting");
                enqueueMethod.Invoke(mine, new object[] { new int[] { 1, 2, 3, 4 } });

                var hitEvent = mineType.GetEvent("OnMiningHitGranted");
                var observedHits = new List<int>();
                var observedSpriteNames = new List<string>();
                var observedHeights = new List<float>();

                Action<int, int> onHit = (oreId, count) =>
                {
                    observedHits.Add(count);
                    observedSpriteNames.Add(labelImg.sprite != null ? labelImg.sprite.name : "<null>");
                    observedHeights.Add(labelImg.rectTransform.sizeDelta.y);
                };
                hitEvent.AddEventHandler(mine, onHit);

                // Track per-hit motion stats
                float[] maxAbsRotZ = new float[5];
                float perfectMinScaleY = 999f;
                float perfectMaxScaleYAfterImpact = 0f;
                float perfectElapsed = 0f;
                bool trackingPerfect = false;

                bs.transform.position = miningPadPos;
                float elapsedAll = 0f;
                while (observedHits.Count < 4 && elapsedAll < 3.5f)
                {
                    yield return null;
                    elapsedAll += Time.deltaTime;

                    int curHitCount = observedHits.Count;
                    if (curHitCount >= 1 && curHitCount <= 4 && labelImg.enabled)
                    {
                        float z = Mathf.Abs(Mathf.DeltaAngle(0f, labelImg.rectTransform.localEulerAngles.z));
                        if (z > maxAbsRotZ[curHitCount])
                            maxAbsRotZ[curHitCount] = z;

                        if (curHitCount == 4)
                        {
                            if (!trackingPerfect)
                            {
                                trackingPerfect = true;
                                perfectElapsed = 0f;
                            }
                            else
                            {
                                perfectElapsed += Time.deltaTime;
                            }

                            float sy = labelImg.rectTransform.localScale.y;
                            if (perfectElapsed <= 0.14f && sy < perfectMinScaleY)
                                perfectMinScaleY = sy;
                            if (perfectElapsed >= 0.10f && sy > perfectMaxScaleYAfterImpact)
                                perfectMaxScaleYAfterImpact = sy;
                        }
                    }
                }

                // Let Perfect! stamp impact + rebound finish (~0.35s)
                float postWait = 0f;
                while (postWait < 0.35f)
                {
                    yield return null;
                    postWait += Time.deltaTime;
                    if (labelImg.enabled)
                    {
                        perfectElapsed += Time.deltaTime;
                        float sy = labelImg.rectTransform.localScale.y;
                        if (perfectElapsed <= 0.14f && sy < perfectMinScaleY)
                            perfectMinScaleY = sy;
                        if (perfectElapsed >= 0.10f && sy > perfectMaxScaleYAfterImpact)
                            perfectMaxScaleYAfterImpact = sy;
                    }
                }

                hitEvent.RemoveEventHandler(mine, onHit);

                Assert.AreEqual(4, observedHits.Count, "Expected exactly 4 hits (1+2+3+4 = 10 ores)");
                CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, observedHits);
                CollectionAssert.AreEqual(
                    new[] { "Mining_Hit", "Mining_Good", "Mining_Great", "Mining_Perfect" },
                    observedSpriteNames,
                    "Hit FX sprite sequence mismatch");

                Assert.AreEqual(46.0f, observedHeights[0], 0.1f, "Hit! base height must be 46 (1.0x)");
                Assert.AreEqual(57.5f, observedHeights[1], 0.1f, "Good! base height must be 57.5 (1.25x)");
                Assert.AreEqual(69.0f, observedHeights[2], 0.1f, "Great! base height must be 69.0 (1.5x)");
                Assert.AreEqual(80.5f, observedHeights[3], 0.1f, "Perfect! base height must be 80.5 (1.75x)");

                Assert.Less(maxAbsRotZ[1], 0.05f, "Hit! must not rotate horizontally");
                Assert.Greater(maxAbsRotZ[2], 0.3f, "Good! must have light horizontal wobble");
                Assert.Greater(maxAbsRotZ[3], maxAbsRotZ[2], "Great! wobble angle must exceed Good!");
                Assert.Less(perfectMinScaleY, 0.90f, $"Perfect! must squash at impact (~0.09s), got minScaleY={perfectMinScaleY:F3}");
                Assert.Greater(perfectMaxScaleYAfterImpact, 1.01f, $"Perfect! must rebound after impact, got maxScaleY={perfectMaxScaleYAfterImpact:F3}");
                Assert.AreEqual(10, (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null), "Total ores must equal 10 after 1+2+3+4");

                // =========================================================================
                // TEST 3: Lv.10 Last-Hit Overflow (29/30 + 4 -> 33/30), Stop on Pad,
                //         Save/Restore without clamping, Forge Craft & Resume Mining
                // =========================================================================
                bs.transform.position = offPadPos;
                yield return null;
                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                yield return null;

                gmType.GetMethod("SetMineLevelForTesting").Invoke(gm, new object[] { 10 });
                yield return null;

                Assert.AreEqual(10, (int)gmType.GetProperty("MineLevel").GetValue(gm));
                Assert.AreEqual(30, (int)inv.GetType().GetProperty("OreBagCapacity").GetValue(inv), "Lv.10 OreCapacity must be 30");

                // Seed 29/30 iron ores
                var tryAddOre = inv.GetType().GetMethod("TryAddOre");
                for (int i = 0; i < 29; i++)
                    Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }), $"Seeding ore #{i + 1} failed");
                Assert.AreEqual(29, (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null));
                Assert.IsFalse((bool)inv.GetType().GetProperty("IsOreBagFull").GetValue(inv));

                // Enqueue 4 (Perfect!) for the final hit at 29/30
                enqueueMethod.Invoke(mine, new object[] { new int[] { 4 } });

                bs.transform.position = miningPadPos;
                yield return new WaitForSeconds(0.62f);

                Assert.AreEqual(33, (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null), "29/30 + 4 must overflow cleanly to 33/30");
                Assert.IsTrue((bool)inv.GetType().GetProperty("IsOreBagFull").GetValue(inv), "33/30 must be treated as FULL");
                Assert.IsFalse((bool)mineType.GetProperty("IsMining").GetValue(mine), "Mining must stop after 33/30 overflow hit");
                Assert.IsTrue((bool)mineType.GetProperty("IsBagFullBlocked").GetValue(mine));
                Assert.AreEqual(1, (int)mineType.GetProperty("TotalMiningHitsCount").GetValue(mine));
                Assert.AreEqual(4, (int)mineType.GetProperty("LastGrantedOreCount").GetValue(mine));
                Assert.AreEqual("Mining_Perfect", labelImg.sprite != null ? labelImg.sprite.name : string.Empty);

                string displayedOre = (string)hudType.GetProperty("DisplayedOreText").GetValue(hud);
                StringAssert.Contains("33 / 30", displayedOre, $"HUD must display exact 33 / 30, got '{displayedOre}'");
                StringAssert.Contains("FULL", displayedOre, $"HUD must indicate FULL at 33/30, got '{displayedOre}'");

                // Cart bed visual must be cleanly capped at 12 abbreviated slots while inventory preserves 33
                yield return null;
                Assert.AreEqual(12, (int)cart.GetType().GetProperty("VisibleOreCount").GetValue(cart),
                    "Cart ore visual must separate abbreviated bed slots (12) from real inventory count (33)");

                // Keep standing on MiningPad for 1.2s (> 2 full ticks): zero extra grants, zero extra hit UI, pickaxe hidden
                yield return new WaitForSeconds(1.20f);
                Assert.AreEqual(33, (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null), "Standing on pad at 33/30 must not grant extra ores");
                Assert.AreEqual(1, (int)mineType.GetProperty("TotalMiningHitsCount").GetValue(mine), "Standing on pad at 33/30 must not trigger extra hits");
                Assert.IsFalse(swingPivot.gameObject.activeSelf, "Pickaxe must stay hidden after final impact hold finishes");
                Assert.IsFalse(labelImg.enabled, "Hit FX must finish and stay hidden with no repeat popups at 33/30");

                // Verify persistence preserves full 33 overflow ores without clamping
                var loadedSave = saveSystemType.GetMethod("Load").Invoke(null, new object[] { 0, 1 });
                var savedOres = loadedSave.GetType().GetField("savedOres").GetValue(loadedSave) as IList;
                int persistedOreSum = 0;
                if (savedOres != null)
                {
                    foreach (var entry in savedOres)
                        persistedOreSum += (int)entry.GetType().GetField("count").GetValue(entry);
                }
                Assert.AreEqual(33, persistedOreSum, "SaveSystem must persist all 33 overflow ores without clamping to 30");

                // Move to ForgePad: craft 4 crates from overflow (33 -> 29 ores), then verify mining resumes at < 30!
                bs.transform.position = forgePad.transform.position;
                float forgeWait = 0f;
                while ((int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null) >= 30 && forgeWait < 3.0f)
                {
                    yield return null;
                    forgeWait += Time.deltaTime;
                }
                int oreAfterCraft = (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null);
                Assert.Less(oreAfterCraft, 30, $"Forge must craft overflow ores below 30, remaining={oreAfterCraft}");

                enqueueMethod.Invoke(mine, new object[] { new int[] { 1 } });
                bs.transform.position = miningPadPos;
                yield return null;
                Assert.IsTrue((bool)mineType.GetProperty("IsMining").GetValue(mine), "Mining must resume once ore count drops below 30");
                yield return new WaitForSeconds(0.60f);
                Assert.AreEqual(oreAfterCraft + 1, (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null),
                    "Resumed mining tick after crafting below 30 must succeed");
            }
            finally
            {
                saveSystemType.GetMethod("DeleteSave").Invoke(null, null);
                saveSystemType.GetMethod("ClearSaveFileNameOverrideForTesting").Invoke(null, null);
            }
        }
    }
}
