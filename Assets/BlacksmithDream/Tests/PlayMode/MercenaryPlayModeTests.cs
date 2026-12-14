using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class MercenaryPlayModeTests
    {
        private static readonly string ShotDir =
            @"C:\Users\0hide\.gemini\antigravity\brain\4051d453-3023-4836-a4de-a741b189d80b\scratch\mercenary_shots";

        [UnityTest]
        public IEnumerator VerifyFullMercenaryOfficeFlowAndChecklist()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var gmType = Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
            var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
            var mercType = Type.GetType("BlacksmithDream.World.MercenaryOfficeStation, Assembly-CSharp");
            var mercUiType = Type.GetType("BlacksmithDream.UI.MercenaryOfficeUI, Assembly-CSharp");
            var hudWidgetType = Type.GetType("BlacksmithDream.UI.ExpeditionHudWidget, Assembly-CSharp");
            var levelUpType = Type.GetType("BlacksmithDream.UI.LevelUpPopupUI, Assembly-CSharp");
            var hudType = Type.GetType("BlacksmithDream.UI.GameHudController, Assembly-CSharp");

            var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            var merc = UnityEngine.Object.FindAnyObjectByType(mercType) as MonoBehaviour;
            var mercUi = UnityEngine.Object.FindAnyObjectByType(mercUiType) as MonoBehaviour;
            var hudWidget = UnityEngine.Object.FindAnyObjectByType(hudWidgetType) as MonoBehaviour;
            var levelUpUi = UnityEngine.Object.FindAnyObjectByType(levelUpType) as MonoBehaviour;
            var hud = UnityEngine.Object.FindAnyObjectByType(hudType) as MonoBehaviour;

            Assert.IsNotNull(gm, "GameManager missing");
            Assert.IsNotNull(bs, "BlacksmithController missing");
            Assert.IsNotNull(merc, "MercenaryOfficeStation missing");
            Assert.IsNotNull(mercUi, "MercenaryOfficeUI missing");
            Assert.IsNotNull(hudWidget, "ExpeditionHudWidget missing");
            Assert.IsNotNull(levelUpUi, "LevelUpPopupUI missing");
            Assert.IsNotNull(hud, "GameHudController missing");

            // Ensure clean fresh state (0 gold, 0 ores, 0 crates, 0 EXP, MineLevel 1)
            gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
            yield return null;
            yield return null;

            var inv = gmType.GetProperty("Inventory").GetValue(gm);
            var prog = gmType.GetProperty("Progression").GetValue(gm);
            var repo = gmType.GetProperty("DataRepo").GetValue(gm);
            var pad = mercType.GetProperty("Pad").GetValue(merc) as MonoBehaviour;
            Assert.IsNotNull(pad, "MercenaryOfficeStation.Pad missing");

            Vector3 padPos = pad.transform.position;
            Vector3 outsidePos = Vector3.zero;

            // 1. Capture world view near 3 o'clock Mercenary Office
            bs.transform.position = padPos + new Vector3(-2.0f, 0f, 0f);
            for (int f = 0; f < 8; f++) yield return null;
            yield return CaptureShot("01_office_world.png");

            // 2. Enter pad with 0 crates -> Offer UI opens, Time.timeScale == 0, Sponsor button disabled
            bs.transform.position = padPos;
            yield return null;
            yield return null;

            Assert.AreEqual("OfferOpen", mercType.GetProperty("Phase").GetValue(merc).ToString());
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Game must pause while Offer UI is open");
            Assert.IsTrue((bool)mercUiType.GetProperty("IsOverlayVisible").GetValue(mercUi));
            Assert.IsTrue((bool)mercUiType.GetProperty("IsOfferPanelVisible").GetValue(mercUi));
            Assert.IsFalse((bool)mercUiType.GetProperty("IsSponsorButtonInteractable").GetValue(mercUi), "Sponsor must be disabled when < 5 Iron Crates");
            Assert.AreEqual("보통 용병단", (string)mercUiType.GetProperty("OfferPartyTitle").GetValue(mercUi));
            StringAssert.Contains("100~1,000 G", (string)mercUiType.GetProperty("OfferRewardRangeText").GetValue(mercUi));
            Assert.IsFalse((bool)mercType.GetMethod("TrySponsor").Invoke(merc, null), "TrySponsor must reject when < 5 Iron Crates");

            // 3. Close Offer UI -> resumes game, consumes nothing, does NOT auto-reopen while standing on pad
            mercType.GetMethod("CloseOfferUi").Invoke(merc, null);
            yield return null;
            yield return null;
            Assert.AreEqual("Idle", mercType.GetProperty("Phase").GetValue(merc).ToString());
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Game must resume after closing Offer UI");
            Assert.IsFalse((bool)mercUiType.GetProperty("IsOverlayVisible").GetValue(mercUi));

            // Wait a few frames still on pad -> must remain Idle (entry-only trigger)
            for (int f = 0; f < 5; f++) yield return null;
            Assert.AreEqual("Idle", mercType.GetProperty("Phase").GetValue(merc).ToString(), "Offer UI must NOT reopen while standing on pad");

            // 4. Produce 10 Iron Ores -> 10 Iron Crates (+10 mine EXP + 10 craft EXP = 20 EXP)
            bs.transform.position = outsidePos;
            yield return null;
            yield return null;

            var ironRecipe = repo.GetType().GetMethod("GetCraftByOre").Invoke(repo, new object[] { 101001001 });
            var tryAddOre = inv.GetType().GetMethod("TryAddOre");
            var tryCraft = inv.GetType().GetMethod("TryConsumeAndCraft");
            var addActionExp = prog.GetType().GetMethod("AddActionExp");
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                addActionExp.Invoke(prog, new object[] { "Mining" });
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
                addActionExp.Invoke(prog, new object[] { "Craft" });
            }
            Assert.AreEqual(10, (int)inv.GetType().GetMethod("GetCount").Invoke(inv, new object[] { 201001001 }));
            Assert.AreEqual(20, (int)prog.GetType().GetProperty("TotalExp").GetValue(prog));

            // 5. Re-enter 3 o'clock pad -> Offer UI opens with Sponsor enabled -> capture screenshot
            bs.transform.position = padPos;
            yield return null;
            yield return null;

            Assert.AreEqual("OfferOpen", mercType.GetProperty("Phase").GetValue(merc).ToString());
            Assert.IsTrue((bool)mercUiType.GetProperty("IsSponsorButtonInteractable").GetValue(mercUi), "Sponsor must be enabled with 10 Iron Crates");
            yield return CaptureShot("02_offer_ui.png");

            // 6. Spam-click TrySponsor twice -> only processed ONCE (5 crates consumed, +10 EXP -> Lv.2, Running)
            Assert.IsTrue((bool)mercType.GetMethod("TrySponsor").Invoke(merc, null), "First TrySponsor must succeed");
            Assert.IsFalse((bool)mercType.GetMethod("TrySponsor").Invoke(merc, null), "Duplicate TrySponsor must be rejected");
            yield return null;
            yield return null;

            Assert.AreEqual("Running", mercType.GetProperty("Phase").GetValue(merc).ToString());
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Expedition timer must keep running even when Level-Up popup opens");
            Assert.AreEqual(5, (int)inv.GetType().GetMethod("GetCount").Invoke(inv, new object[] { 201001001 }), "Exactly 5 Iron Crates must remain");
            Assert.AreEqual(30, (int)prog.GetType().GetProperty("TotalExp").GetValue(prog), "Total EXP must be 30 (20 + 10 Donate)");
            Assert.AreEqual(2, (int)prog.GetType().GetProperty("CurrentLevel").GetValue(prog), "Player must level up to Lv.2 at 30 EXP");
            Assert.IsTrue((bool)hudWidgetType.GetProperty("IsWidgetVisible").GetValue(hudWidget), "Bottom-right ExpeditionHudWidget must show while Running");

            // 6b. Verify Level-Up Popup opened cleanly AFTER Offer UI closed (never overlapping!) & keeps expedition timer running
            Assert.IsTrue((bool)levelUpType.GetProperty("IsOpen").GetValue(levelUpUi), "Level-Up popup must open after reaching Lv.2");
            Assert.IsTrue((bool)gmType.GetProperty("IsGameplayInputBlocked").GetValue(gm), "Character drag input must be blocked while Level-Up popup is open");
            Assert.AreEqual("Lv. 1", (string)levelUpType.GetProperty("BeforeLevelDisplay").GetValue(levelUpUi));
            Assert.AreEqual("Lv. 2", (string)levelUpType.GetProperty("NewLevelDisplay").GetValue(levelUpUi));
            StringAssert.Contains("70 EXP", (string)levelUpType.GetProperty("NextExpDisplay").GetValue(levelUpUi));
            for (int f = 0; f < 10; f++) yield return null;
            yield return CaptureShot("05_levelup_ui.png");

            // Confirm Level-Up popup -> restores gameplay input while expedition continues
            levelUpType.GetMethod("ConfirmClose").Invoke(levelUpUi, null);
            yield return null;
            Assert.IsFalse((bool)levelUpType.GetProperty("IsOpen").GetValue(levelUpUi));
            Assert.IsFalse((bool)gmType.GetProperty("IsGameplayInputBlocked").GetValue(gm), "Drag input must recover after closing Level-Up popup");

            // 7. Re-entering pad during Running must NOT open any UI; sell remaining 5 crates (+75 G, 0 EXP)
            bs.transform.position = outsidePos;
            yield return null;
            bs.transform.position = padPos;
            yield return null;
            Assert.IsFalse((bool)mercUiType.GetProperty("IsOverlayVisible").GetValue(mercUi), "No UI may open while expedition is Running");

            // Sell remaining 5 Iron Crates (15 G each -> 75 G, 0 EXP)
            var tryConsumeItem = inv.GetType().GetMethod("TryConsumeItem");
            var addGold = inv.GetType().GetMethod("AddGold");
            int sellPrice = (int)repo.GetType().GetMethod("GetSellPrice").Invoke(repo, new object[] { 201001001 });
            Assert.AreEqual(15, sellPrice);
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue((bool)tryConsumeItem.Invoke(inv, new object[] { 201001001, 1 }));
                addGold.Invoke(inv, new object[] { sellPrice });
            }
            Assert.AreEqual(75, (int)inv.GetType().GetProperty("Gold").GetValue(inv));
            Assert.AreEqual(0, (int)inv.GetType().GetMethod("GetCount").Invoke(inv, new object[] { 201001001 }));
            Assert.AreEqual(30, (int)prog.GetType().GetProperty("TotalExp").GetValue(prog), "Selling must grant 0 EXP");

            // Capture mid-expedition running screenshot (shows pad radial fill + bottom-right HUD)
            bs.transform.position = padPos + new Vector3(-2.1f, 0f, 0f);
            yield return new WaitForSeconds(2.0f);
            yield return CaptureShot("03_running_hud.png");

            // 8. Stand on pad while expedition finishes -> enters Ready with NO auto-popup!
            bs.transform.position = padPos;
            yield return new WaitForSeconds(3.4f);

            Assert.AreEqual("Ready", mercType.GetProperty("Phase").GetValue(merc).ToString(), "Expedition must reach Ready after 5s");
            Assert.IsFalse((bool)mercUiType.GetProperty("IsOverlayVisible").GetValue(mercUi), "Ready must NOT auto-open result popup!");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(1f, (float)hudWidgetType.GetProperty("DisplayedFillAmount").GetValue(hudWidget), 0.01f);

            // 9. Step off pad & re-enter -> starts 3s black-box Revealing while Time.timeScale == 0
            bs.transform.position = outsidePos;
            yield return null;
            yield return null;
            bs.transform.position = padPos;
            yield return null;
            yield return null;

            Assert.AreEqual("Revealing", mercType.GetProperty("Phase").GetValue(merc).ToString());
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Game must pause during 3s reveal");
            Assert.IsTrue((bool)mercUiType.GetProperty("IsOverlayVisible").GetValue(mercUi));
            Assert.IsTrue((bool)mercUiType.GetProperty("IsResultPanelVisible").GetValue(mercUi));
            Assert.IsFalse((bool)mercUiType.GetProperty("IsResultContentVisible").GetValue(mercUi), "Result title/gold must stay hidden during 3s shake");
            Assert.IsFalse((bool)mercUiType.GetProperty("IsConfirmButtonVisible").GetValue(mercUi), "Confirm button must stay hidden during 3s shake");
            Assert.IsFalse((bool)mercType.GetMethod("ConfirmAndClaimResult").Invoke(merc, null), "Cannot claim reward during 3s shake");

            // Mid-reveal check (1.5s unscaled realtime) -> still Revealing & hidden
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual("Revealing", mercType.GetProperty("Phase").GetValue(merc).ToString(), "Must still be Revealing at 1.5s");
            Assert.IsFalse((bool)mercUiType.GetProperty("IsResultContentVisible").GetValue(mercUi));

            // Finish 3.0s unscaled reveal -> transitions to ResultOpen with title, gold & [확인] visible
            yield return new WaitForSecondsRealtime(1.75f);
            yield return null;

            Assert.AreEqual("ResultOpen", mercType.GetProperty("Phase").GetValue(merc).ToString(), "Must transition to ResultOpen after 3.0s unscaled time");
            Assert.IsTrue((bool)mercUiType.GetProperty("IsResultContentVisible").GetValue(mercUi), "Result content must be visible after 3s shake");
            Assert.IsTrue((bool)mercUiType.GetProperty("IsConfirmButtonVisible").GetValue(mercUi), "Confirm button must be active after 3s shake");
            yield return CaptureShot("04_result_ui.png");

            // 10. Double-click Confirm -> reward claimed ONCE, Time.timeScale restored to 1, gold in {75, 175, 325, 1075}
            Assert.IsTrue((bool)mercType.GetMethod("ConfirmAndClaimResult").Invoke(merc, null), "First Confirm must succeed");
            Assert.IsFalse((bool)mercType.GetMethod("ConfirmAndClaimResult").Invoke(merc, null), "Duplicate Confirm must be rejected");
            yield return null;

            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Game must resume after confirming result");
            Assert.IsFalse((bool)mercUiType.GetProperty("IsOverlayVisible").GetValue(mercUi));

            int finalGold = (int)inv.GetType().GetProperty("Gold").GetValue(inv);
            bool validFinalGold = finalGold == 75 || finalGold == 175 || finalGold == 325 || finalGold == 1075;
            Assert.IsTrue(validFinalGold, $"Final gold must be one of {{75, 175, 325, 1075}}, got {finalGold}");

            // Because 3s reveal elapsed since Ready, 3s cooldown has already finished -> Idle immediately, and staying on pad must NOT auto-open Offer UI
            Assert.AreEqual("Idle", mercType.GetProperty("Phase").GetValue(merc).ToString());
            for (int f = 0; f < 5; f++) yield return null;
            Assert.AreEqual("Idle", mercType.GetProperty("Phase").GetValue(merc).ToString(), "Offer UI must NOT auto-open on pad after closing Result UI");

            // Step off and re-enter -> Offer UI opens cleanly again!
            bs.transform.position = outsidePos;
            yield return null;
            yield return null;
            bs.transform.position = padPos;
            yield return null;
            yield return null;
            Assert.AreEqual("OfferOpen", mercType.GetProperty("Phase").GetValue(merc).ToString(), "Re-entering pad after cooldown must open Offer UI again");

            // Cleanup pause state and verify Lv.10 MAX HUD state + coalesced multi-level popup!
            mercType.GetMethod("CloseOfferUi").Invoke(merc, null);
            yield return null;

            prog.GetType().GetMethod("AddExp").Invoke(prog, new object[] { 2000 });
            yield return null;
            yield return null;
            Assert.AreEqual(10, (int)prog.GetType().GetProperty("CurrentLevel").GetValue(prog));
            Assert.AreEqual("MAX", (string)hudType.GetProperty("DisplayedExpLabel").GetValue(hud));
            Assert.IsTrue((bool)levelUpType.GetProperty("IsOpen").GetValue(levelUpUi), "Coalesced multi-level jump to MAX must open Level-Up popup");
            Assert.AreEqual("Lv. 2", (string)levelUpType.GetProperty("BeforeLevelDisplay").GetValue(levelUpUi));
            Assert.AreEqual("Lv. 10", (string)levelUpType.GetProperty("NewLevelDisplay").GetValue(levelUpUi));
            levelUpType.GetMethod("ConfirmClose").Invoke(levelUpUi, null);
            yield return null;
            yield return CaptureShot("06_max_level_hud.png");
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
