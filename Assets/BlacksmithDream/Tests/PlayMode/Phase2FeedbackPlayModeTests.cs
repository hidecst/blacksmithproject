using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class Phase2FeedbackPlayModeTests
    {
        private static readonly string ShotDir =
            @"C:\Users\0hide\.gemini\antigravity\brain\4051d453-3023-4836-a4de-a741b189d80b\scratch\phase2_shots";

        [UnityTest]
        public IEnumerator VerifyP0ShopAccessP1InertiaP2SlideAndP3SaleFeedback()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var gmType = Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
            var audioType = Type.GetType("BlacksmithDream.Core.MovementFeedbackAudio, Assembly-CSharp");
            var dustType = Type.GetType("BlacksmithDream.Effects.MovementDustPool, Assembly-CSharp");
            var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
            var mineType = Type.GetType("BlacksmithDream.World.MineStation, Assembly-CSharp");
            var forgeType = Type.GetType("BlacksmithDream.World.ForgeStation, Assembly-CSharp");
            var shopType = Type.GetType("BlacksmithDream.World.ShopStation, Assembly-CSharp");
            var saleFxType = Type.GetType("BlacksmithDream.UI.SaleFeedbackController, Assembly-CSharp");
            var hudType = Type.GetType("BlacksmithDream.UI.GameHudController, Assembly-CSharp");
            var upgradeUiType = Type.GetType("BlacksmithDream.UI.MineUpgradePopupUI, Assembly-CSharp");

            var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
            var audio = UnityEngine.Object.FindAnyObjectByType(audioType) as MonoBehaviour;
            var dust = UnityEngine.Object.FindAnyObjectByType(dustType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            var mine = UnityEngine.Object.FindAnyObjectByType(mineType) as MonoBehaviour;
            var forge = UnityEngine.Object.FindAnyObjectByType(forgeType) as MonoBehaviour;
            var shop = UnityEngine.Object.FindAnyObjectByType(shopType) as MonoBehaviour;
            var saleFx = UnityEngine.Object.FindAnyObjectByType(saleFxType) as MonoBehaviour;
            var hud = UnityEngine.Object.FindAnyObjectByType(hudType) as MonoBehaviour;
            var upgradeUi = UnityEngine.Object.FindAnyObjectByType(upgradeUiType) as MonoBehaviour;

            Assert.IsNotNull(gm);
            Assert.IsNotNull(audio);
            Assert.IsNotNull(dust);
            Assert.IsNotNull(bs);
            Assert.IsNotNull(mine);
            Assert.IsNotNull(forge);
            Assert.IsNotNull(shop);
            Assert.IsNotNull(saleFx);
            Assert.IsNotNull(hud);

            var cfg = gmType.GetProperty("Config").GetValue(gm);
            var cfgType = cfg.GetType();
            bool origP1 = (bool)cfgType.GetField("enableEnhancedStackInertia").GetValue(cfg);
            bool origP2 = (bool)cfgType.GetField("enablePadSlideFeedback").GetValue(cfg);
            bool origP3 = (bool)cfgType.GetField("enableSaleFeedback").GetValue(cfg);
            float origSellTick = (float)cfgType.GetField("sellTickSeconds").GetValue(cfg);

            try
            {
                // Verify Phase 2 switches default OFF
                Assert.IsFalse(origP1, "enableEnhancedStackInertia must default OFF");
                Assert.IsFalse(origP2, "enablePadSlideFeedback must default OFF");
                Assert.IsFalse(origP3, "enableSaleFeedback must default OFF");

                // Enable Phase 2 Comparison Preset (Stage B ON, Stage C OFF, P1/P2/P3 ON)
                cfgType.GetField("enableEnhancedStackInertia").SetValue(cfg, true);
                cfgType.GetField("enablePadSlideFeedback").SetValue(cfg, true);
                cfgType.GetField("enableSaleFeedback").SetValue(cfg, true);

                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                audioType.GetMethod("ResetCounters").Invoke(audio, null);
                dustType.GetMethod("ResetCounters").Invoke(dust, null);
                yield return null;
                yield return null;

                var inv = gmType.GetProperty("Inventory").GetValue(gm);
                var repo = gmType.GetProperty("DataRepo").GetValue(gm);
                var setSim = bsType.GetMethod("SetSimulatedMoveInput");
                var animator = bsType.GetProperty("CharacterAnimator").GetValue(bs) as Animator;
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);

                var forgePad = forgeType.GetProperty("Pad").GetValue(forge) as MonoBehaviour;
                var shopPad = shopType.GetProperty("Pad").GetValue(shop) as MonoBehaviour;
                var upgradePadComp = mineType.GetProperty("UpgradePad").GetValue(mine) as MonoBehaviour;
                var upgradeWorkPad = upgradePadComp.GetType().GetProperty("Pad").GetValue(upgradePadComp) as MonoBehaviour;
                var padType = shopPad.GetType();

                // === P0: Verify unobstructed straight approach from Central Plaza (0,0) -> ShopWorkPad -> Shop building ===
                Assert.Greater(shopPad.transform.position.z, shop.transform.position.z,
                    "P0 ShopWorkPad must sit north of Shop building (between Central Plaza and Shop)");
                bs.transform.position = new Vector3(0f, 0f, -3.2f);
                bs.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                for (int f = 0; f < 10; f++) yield return null;
                float idleHipsY = hips.position.y;
                yield return CaptureShot("01_shop_p0_unobstructed.png");

                // === P2: Slow walk onto ForgePad -> NO slide; Full sprint onto ShopPad -> slide + shockwave + 1 SFX ===
                bs.transform.position = forgePad.transform.position + new Vector3(2.0f, 0f, 0f);
                yield return null;
                yield return null;
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(-0.30f, 0f) }); // ~1.56 m/s (< 60% of 5.2)
                yield return new WaitForSeconds(0.55f);
                setSim.Invoke(bs, new object[] { (Vector2?)null });
                Assert.IsTrue((bool)padType.GetProperty("IsOccupied").GetValue(forgePad), "Slow walk should enter ForgePad");
                Assert.AreEqual(0, (int)padType.GetProperty("SlideEntryCount").GetValue(forgePad), "Slow entry must NOT trigger P2 slide");

                // Sprint straight south from plaza into ShopWorkPad -> triggers P2 slide & shockwave once
                bs.transform.position = new Vector3(0f, 0f, -2.5f);
                yield return null;
                yield return null;
                int padSfxBeforeSlide = (int)audioType.GetProperty("PadImpactPlayCount").GetValue(audio);
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, -1f) });
                float waitSlide = 0f;
                while (waitSlide < 1.0f && !(bool)padType.GetProperty("IsOccupied").GetValue(shopPad))
                {
                    yield return null;
                    waitSlide += Time.deltaTime;
                }
                setSim.Invoke(bs, new object[] { (Vector2?)null });
                yield return null;

                Assert.IsTrue((bool)padType.GetProperty("IsOccupied").GetValue(shopPad), "Sprint south must reach ShopPad directly");
                Assert.AreEqual(1, (int)padType.GetProperty("SlideEntryCount").GetValue(shopPad), "High-speed entry on ShopPad must trigger P2 slide once");
                Assert.GreaterOrEqual((int)dustType.GetProperty("PadShockwaveCount").GetValue(dust), 1, "P2 shockwave ring must emit");
                Assert.AreEqual(padSfxBeforeSlide + 1, (int)audioType.GetProperty("PadImpactPlayCount").GetValue(audio), "Pad impact SFX must play ONCE (no duplicate)");

                // Empty Shop visit -> 0 throws, 0 summary popup
                yield return new WaitForSeconds(0.25f);
                Assert.AreEqual(0, (int)saleFxType.GetProperty("CommittedVisualThrows").GetValue(saleFx));
                Assert.AreEqual(0, (int)saleFxType.GetProperty("FinalSummaryPopupCount").GetValue(saleFx));

                // Modal-opening UpgradePad must NEVER trigger slide even at high speed
                bs.transform.position = upgradeWorkPad.transform.position + new Vector3(0f, 0f, -2.8f);
                yield return null;
                yield return null;
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, 1f) });
                float waitUp = 0f;
                while (waitUp < 0.8f && !(bool)padType.GetProperty("IsOccupied").GetValue(upgradeWorkPad))
                {
                    yield return null;
                    waitUp += Time.deltaTime;
                }
                setSim.Invoke(bs, new object[] { (Vector2?)null });
                Assert.AreEqual(0, (int)padType.GetProperty("SlideEntryCount").GetValue(upgradeWorkPad), "Modal UpgradePad must NOT trigger slide");
                upgradeUiType.GetMethod("ClosePopup").Invoke(upgradeUi, null);
                yield return null;

                // === P1: Enhanced Stack Inertia (0, 1, 5, 10 crates; sharp turns + brake; bounds + IK + settle) ===
                var tryAddOre = inv.GetType().GetMethod("TryAddOre");
                var tryCraft = inv.GetType().GetMethod("TryConsumeAndCraft");
                var getCraftByOre = repo.GetType().GetMethod("GetCraftByOre");
                var ironRecipe = getCraftByOre.Invoke(repo, new object[] { 101001001 });

                bs.transform.position = new Vector3(-2.5f, 0f, 0f);
                yield return null;

                // Craft 10 Iron Crates
                for (int i = 0; i < 10; i++)
                {
                    Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                    Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
                }
                yield return null;
                Assert.AreEqual(10, (int)bsType.GetProperty("VisibleCarriedCrateCount").GetValue(bs));

                // Run east then sharp 90° turn north then stop -> verify bounded spring displacement & tilt + clean settle
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(1f, 0f) });
                float peakDisp = 0f;
                float peakTilt = 0f;
                float minHipsY = float.MaxValue;
                float tRun = 0f;
                while (tRun < 0.35f)
                {
                    yield return null;
                    tRun += Time.deltaTime;
                    peakDisp = Mathf.Max(peakDisp, (float)bsType.GetProperty("CurrentTopCrateHorizontalOffset").GetValue(bs));
                    peakTilt = Mathf.Max(peakTilt, Mathf.Abs((float)bsType.GetProperty("CurrentTopCrateTiltDegrees").GetValue(bs)));
                    peakTilt = Mathf.Max(peakTilt, Mathf.Abs((float)bsType.GetProperty("CurrentTopCratePitchDegrees").GetValue(bs)));
                    minHipsY = Mathf.Min(minHipsY, hips.position.y);
                }

                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, 1f) });
                float tTurn = 0f;
                while (tTurn < 0.18f)
                {
                    yield return null;
                    tTurn += Time.deltaTime;
                    peakDisp = Mathf.Max(peakDisp, (float)bsType.GetProperty("CurrentTopCrateHorizontalOffset").GetValue(bs));
                    peakTilt = Mathf.Max(peakTilt, Mathf.Abs((float)bsType.GetProperty("CurrentTopCrateTiltDegrees").GetValue(bs)));
                    peakTilt = Mathf.Max(peakTilt, Mathf.Abs((float)bsType.GetProperty("CurrentTopCratePitchDegrees").GetValue(bs)));
                    minHipsY = Mathf.Min(minHipsY, hips.position.y);
                }
                yield return CaptureShot("02_p1_stack_inertia_turn.png");

                // Stop & verify settle within ~0.40s
                setSim.Invoke(bs, new object[] { (Vector2?)null });
                yield return new WaitForSeconds(0.45f);
                float settledDisp = (float)bsType.GetProperty("CurrentTopCrateHorizontalOffset").GetValue(bs);
                float settledTilt = Mathf.Max(
                    Mathf.Abs((float)bsType.GetProperty("CurrentTopCrateTiltDegrees").GetValue(bs)),
                    Mathf.Abs((float)bsType.GetProperty("CurrentTopCratePitchDegrees").GetValue(bs)));

                Assert.Greater(peakDisp, 0.015f, "P1 enhanced inertia should visibly displace top crate on start/turn");
                Assert.LessOrEqual(peakDisp, 0.125f, $"P1 top displacement must stay <= 0.12m cap, got {peakDisp:F3}");
                Assert.LessOrEqual(peakTilt, 9.2f, $"P1 top tilt must stay <= 9 deg cap, got {peakTilt:F2}");
                Assert.LessOrEqual(settledDisp, 0.018f, $"P1 stack must settle cleanly after stop, got {settledDisp:F3}");
                Assert.LessOrEqual(settledTilt, 1.2f, $"P1 tilt must settle cleanly after stop, got {settledTilt:F2}");
                Assert.GreaterOrEqual(minHipsY, idleHipsY - 0.12f, "Hips must not sink with P1 stack inertia");

                // === P3A: Full 10 Iron Crates Sale -> exact 150 G, 10 throws, rising pitch, +150 G summary, HUD pop ===
                cfgType.GetField("sellTickSeconds").SetValue(cfg, 0.14f);
                audioType.GetMethod("ResetCounters").Invoke(audio, null);
                bs.transform.position = shopPad.transform.position;
                yield return new WaitForSeconds(0.60f);
                yield return CaptureShot("03_p3_sale_throw_and_coins.png");

                // Wait until all 10 crates sold
                float waitSale = 0f;
                while (waitSale < 2.2f && (int)inv.GetType().GetMethod("GetTotalCrateCount").Invoke(inv, null) > 0)
                {
                    yield return null;
                    waitSale += Time.deltaTime;
                }
                yield return null;
                yield return CaptureShot("04_p3_sale_summary_150g.png");

                Assert.AreEqual(0, (int)inv.GetType().GetMethod("GetTotalCrateCount").Invoke(inv, null), "All 10 crates must be sold");
                Assert.AreEqual(150, (int)inv.GetType().GetProperty("Gold").GetValue(inv), "10 Iron Crates must yield exact 150 G");
                Assert.AreEqual(10, (int)saleFxType.GetProperty("CommittedVisualThrows").GetValue(saleFx));
                Assert.AreEqual(10, (int)audioType.GetProperty("SaleTickPlayCount").GetValue(audio));
                Assert.GreaterOrEqual((float)audioType.GetProperty("LastSaleTickPitch").GetValue(audio), 1.18f, "Sale pitch must climb up to 1.20");
                Assert.AreEqual(1, (int)audioType.GetProperty("SaleCompletePlayCount").GetValue(audio));
                Assert.AreEqual(1, (int)saleFxType.GetProperty("FinalSummaryPopupCount").GetValue(saleFx));
                Assert.AreEqual(150, (int)saleFxType.GetProperty("LastSummaryGold").GetValue(saleFx));
                Assert.AreEqual("+150 G", (string)saleFxType.GetProperty("LastSummaryText").GetValue(saleFx));
                Assert.GreaterOrEqual((int)hudType.GetProperty("GoldPopCount").GetValue(hud), 1);

                // === P3B: Partial Sale (3 crates) -> Exit mid-sale (NO summary popup) -> Re-enter & finish 7 crates (+105 G) ===
                bs.transform.position = Vector3.zero;
                yield return null;
                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                yield return null;
                for (int i = 0; i < 10; i++)
                {
                    Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                    Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
                }
                yield return null;

                bs.transform.position = shopPad.transform.position;
                float partialWait = 0f;
                while (partialWait < 1.5f && (int)inv.GetType().GetMethod("GetTotalCrateCount").Invoke(inv, null) > 7)
                {
                    yield return null;
                    partialWait += Time.deltaTime;
                }
                int remainingAfterPartial = (int)inv.GetType().GetMethod("GetTotalCrateCount").Invoke(inv, null);
                int goldAfterPartial = (int)inv.GetType().GetProperty("Gold").GetValue(inv);
                int soldInFirstVisit = 10 - remainingAfterPartial;
                Assert.GreaterOrEqual(soldInFirstVisit, 3, "Should have sold at least 3 crates in first visit");
                Assert.AreEqual(soldInFirstVisit * 15, goldAfterPartial);

                // Exit pad mid-sale -> MUST NOT show completion summary!
                bs.transform.position = Vector3.zero;
                yield return new WaitForSeconds(0.25f);
                Assert.AreEqual(0, (int)saleFxType.GetProperty("FinalSummaryPopupCount").GetValue(saleFx),
                    "Partial sale exit must NOT trigger completion summary popup");

                // Re-enter pad & finish remaining crates -> summary must show ONLY the second visit's sum!
                bs.transform.position = shopPad.transform.position;
                float waitFinish = 0f;
                while (waitFinish < 2.2f && (int)inv.GetType().GetMethod("GetTotalCrateCount").Invoke(inv, null) > 0)
                {
                    yield return null;
                    waitFinish += Time.deltaTime;
                }
                yield return null;

                int expectedSecondVisitGold = remainingAfterPartial * 15;
                Assert.AreEqual(150, (int)inv.GetType().GetProperty("Gold").GetValue(inv), "Total gold across split visits must remain exact 150 G");
                Assert.AreEqual(1, (int)saleFxType.GetProperty("FinalSummaryPopupCount").GetValue(saleFx));
                Assert.AreEqual(expectedSecondVisitGold, (int)saleFxType.GetProperty("LastSummaryGold").GetValue(saleFx),
                    "Re-entry summary must display ONLY the new visit's sold gold total");

                // === P3C: Mixed-Grade Sale (1 Iron 15G + 1 Copper 60G + 1 Silver 90G = 165 G) ===
                bs.transform.position = Vector3.zero;
                yield return null;
                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                yield return null;
                var copperRecipe = getCraftByOre.Invoke(repo, new object[] { 101002001 });
                var silverRecipe = getCraftByOre.Invoke(repo, new object[] { 101003001 });
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101002001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { copperRecipe }));
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101003001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { silverRecipe }));
                yield return null;

                bs.transform.position = shopPad.transform.position;
                float waitMixed = 0f;
                while (waitMixed < 1.5f && (int)inv.GetType().GetMethod("GetTotalCrateCount").Invoke(inv, null) > 0)
                {
                    yield return null;
                    waitMixed += Time.deltaTime;
                }
                yield return null;
                Assert.AreEqual(165, (int)inv.GetType().GetProperty("Gold").GetValue(inv), "Mixed crates (15+60+90) must yield exact 165 G");
                Assert.AreEqual("+165 G", (string)saleFxType.GetProperty("LastSummaryText").GetValue(saleFx));
            }
            finally
            {
                cfgType.GetField("enableEnhancedStackInertia").SetValue(cfg, origP1);
                cfgType.GetField("enablePadSlideFeedback").SetValue(cfg, origP2);
                cfgType.GetField("enableSaleFeedback").SetValue(cfg, origP3);
                cfgType.GetField("sellTickSeconds").SetValue(cfg, origSellTick);
                bsType.GetMethod("SetSimulatedMoveInput").Invoke(bs, new object[] { (Vector2?)null });
                Time.timeScale = 1f;
            }
        }

        private static IEnumerator CaptureShot(string fileName)
        {
            Directory.CreateDirectory(ShotDir);
            yield return null;

            var cam = Camera.main;
            if (cam == null)
                yield break;

            var hudCanvasGo = GameObject.Find("GameHUDCanvas");
            var hudCanvas = hudCanvasGo != null ? hudCanvasGo.GetComponent<Canvas>() : null;
            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            Camera prevCam = null;
            float prevPlaneDist = 100f;

            if (hudCanvas != null)
            {
                prevMode = hudCanvas.renderMode;
                prevCam = hudCanvas.worldCamera;
                prevPlaneDist = hudCanvas.planeDistance;
                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = cam;
                hudCanvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
            }

            const int width = 720;
            const int height = 1280;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;

            if (hudCanvas != null)
            {
                hudCanvas.renderMode = prevMode;
                hudCanvas.worldCamera = prevCam;
                hudCanvas.planeDistance = prevPlaneDist;
                Canvas.ForceUpdateCanvases();
            }

            File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }
    }
}
