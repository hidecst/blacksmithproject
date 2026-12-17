using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class MineUpgradePlayModeTests
    {
        private static readonly string ShotDir =
            @"C:\Users\0hide\.gemini\antigravity\brain\4051d453-3023-4836-a4de-a741b189d80b\scratch\mine_upgrade_shots";

        [UnityTest]
        public IEnumerator VerifyDualMinePadsUpgradePopupAndProgression()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var gmType = Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
            var saveSystemType = Type.GetType("BlacksmithDream.Core.SaveSystem, Assembly-CSharp");
            var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
            var mineType = Type.GetType("BlacksmithDream.World.MineStation, Assembly-CSharp");
            var upgradeUiType = Type.GetType("BlacksmithDream.UI.MineUpgradePopupUI, Assembly-CSharp");
            var hudType = Type.GetType("BlacksmithDream.UI.GameHudController, Assembly-CSharp");

            var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            var mine = UnityEngine.Object.FindAnyObjectByType(mineType) as MonoBehaviour;
            var upgradeUi = UnityEngine.Object.FindAnyObjectByType(upgradeUiType) as MonoBehaviour;
            var hud = UnityEngine.Object.FindAnyObjectByType(hudType) as MonoBehaviour;

            Assert.IsNotNull(gm, "GameManager missing");
            Assert.IsNotNull(bs, "BlacksmithController missing");
            Assert.IsNotNull(mine, "MineStation missing");
            Assert.IsNotNull(upgradeUi, "MineUpgradePopupUI missing");
            Assert.IsNotNull(hud, "GameHudController missing");

            // Clean start: Mine Lv.1, 0 G, 0 ores
            gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
            yield return null;
            yield return null;

            var inv = gmType.GetProperty("Inventory").GetValue(gm);
            var repo = gmType.GetProperty("DataRepo").GetValue(gm);
            var miningPad = mineType.GetProperty("MiningPad").GetValue(mine) as MonoBehaviour;
            var upgradePad = mineType.GetProperty("UpgradePad").GetValue(mine) as MonoBehaviour;
            var visualCtrl = mineType.GetProperty("VisualController").GetValue(mine) as MonoBehaviour;

            Assert.IsNotNull(miningPad, "MineStation.MiningPad missing");
            Assert.IsNotNull(upgradePad, "MineStation.UpgradePad missing");
            Assert.IsNotNull(visualCtrl, "MineStation.VisualController missing");

            Vector3 miningPadPos = miningPad.transform.position;
            Vector3 upgradePadPos = upgradePad.transform.position;
            Vector3 dualFrontViewPos = new Vector3(0f, 0f, miningPadPos.z - 2.35f);

            // 1. Frame the 12 o'clock Mine + Dual Pads (MiningPad left, UpgradePad right) + EXP-free HUD
            bs.transform.position = dualFrontViewPos;
            for (int f = 0; f < 10; f++) yield return null;
            Assert.AreEqual("Lv.1", (string)hudType.GetProperty("DisplayedMineLevelText").GetValue(hud));
            Assert.AreEqual("0 G", (string)hudType.GetProperty("DisplayedGoldText").GetValue(hud));
            Assert.IsFalse((bool)mineType.GetProperty("IsMining").GetValue(mine));
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi));
            yield return CaptureShot("01_mine_dual_pads.png");

            // 2. Step onto UpgradePad with 0 G -> popup opens, game pauses, NO mining occurs, upgrade button disabled
            bs.transform.position = upgradePadPos;
            yield return null;
            yield return null;

            Assert.IsTrue((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi), "MineUpgradePopupUI must open on entering UpgradePad");
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Game must pause while MineUpgradePopupUI is open");
            Assert.IsFalse((bool)mineType.GetProperty("IsMining").GetValue(mine), "Standing on UpgradePad must NOT trigger mining");
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsUpgradeButtonInteractable").GetValue(upgradeUi), "Upgrade button must be disabled with 0 G");
            Assert.AreEqual("Lv. 1", (string)upgradeUiType.GetProperty("CurrentLevelDisplay").GetValue(upgradeUi));
            Assert.AreEqual("Lv. 2", (string)upgradeUiType.GetProperty("NextLevelDisplay").GetValue(upgradeUi));
            StringAssert.Contains("78/16/5/1% → 75/18/6/1%", (string)upgradeUiType.GetProperty("YieldChanceDisplay").GetValue(upgradeUi));
            StringAssert.Contains("10개 → 12개", (string)upgradeUiType.GetProperty("CapacityDisplay").GetValue(upgradeUi));
            var getChance = upgradeUiType.GetMethod("GetOreChanceDisplay");
            StringAssert.Contains("100% → 80%", (string)getChance.Invoke(upgradeUi, new object[] { 0 }));
            StringAssert.Contains("0% → 20%", (string)getChance.Invoke(upgradeUi, new object[] { 1 }));
            Assert.IsFalse((bool)upgradeUiType.GetMethod("TryUpgradeFromUi").Invoke(upgradeUi, null), "TryUpgradeFromUi must fail with insufficient gold");
            yield return CaptureShot("02_mine_upgrade_popup_short.png");

            // 3. Close popup while remaining on UpgradePad -> must NOT auto-reopen
            upgradeUiType.GetMethod("ClosePopup").Invoke(upgradeUi, null);
            yield return null;
            yield return null;
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi));
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            for (int f = 0; f < 6; f++) yield return null;
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi), "Popup must NOT reopen while staying on UpgradePad");

            // 4. Grant 300 G, step off and re-enter UpgradePad -> upgrade enabled -> upgrade Lv.1 -> Lv.2
            inv.GetType().GetMethod("AddGold").Invoke(inv, new object[] { 300 });
            bs.transform.position = dualFrontViewPos;
            yield return null;
            yield return null;
            bs.transform.position = upgradePadPos;
            yield return null;
            yield return null;

            Assert.IsTrue((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi));
            Assert.IsTrue((bool)upgradeUiType.GetProperty("IsUpgradeButtonInteractable").GetValue(upgradeUi), "Upgrade button must be enabled with 300 G");
            yield return CaptureShot("03_mine_upgrade_popup_ready.png");

            Assert.IsTrue((bool)upgradeUiType.GetMethod("TryUpgradeFromUi").Invoke(upgradeUi, null), "Upgrade Lv.1 -> Lv.2 must succeed");
            Assert.IsFalse((bool)upgradeUiType.GetMethod("TryUpgradeFromUi").Invoke(upgradeUi, null), "Duplicate click with 0 G left must fail");
            yield return null;

            Assert.AreEqual(2, (int)gmType.GetProperty("MineLevel").GetValue(gm));
            Assert.AreEqual(0, (int)inv.GetType().GetProperty("Gold").GetValue(inv), "300 G must be deducted exactly once");
            Assert.AreEqual(0.50f, (float)gmType.GetMethod("GetEffectiveMiningTickSeconds").Invoke(gm, null), 0.001f);
            Assert.AreEqual(12, (int)inv.GetType().GetProperty("OreBagCapacity").GetValue(inv));
            Assert.AreEqual(2, (int)visualCtrl.GetType().GetProperty("CurrentVisualLevel").GetValue(visualCtrl));
            Assert.AreEqual("Lv. 2", (string)upgradeUiType.GetProperty("CurrentLevelDisplay").GetValue(upgradeUi));
            Assert.AreEqual("Lv. 3", (string)upgradeUiType.GetProperty("NextLevelDisplay").GetValue(upgradeUi));
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsUpgradeButtonInteractable").GetValue(upgradeUi));

            // Verify persistence to SaveSystem
            var loadedSave = saveSystemType.GetMethod("Load").Invoke(null, new object[] { 0, 1 });
            Assert.AreEqual(2, (int)loadedSave.GetType().GetField("mineLevel").GetValue(loadedSave), "Persisted mineLevel must be 2");
            Assert.AreEqual(0, (int)loadedSave.GetType().GetField("gold").GetValue(loadedSave), "Persisted gold must be 0");

            // 5. Close popup & test MiningPad at Lv.2 (0.50s tick, 12 bag cap, Copper Ore unlock!)
            upgradeUiType.GetMethod("ClosePopup").Invoke(upgradeUi, null);
            yield return null;

            bs.transform.position = miningPadPos;
            yield return null;
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi), "MiningPad must NOT open UpgradePopup");
            Assert.IsTrue((bool)mineType.GetProperty("IsMining").GetValue(mine), "MiningPad must mine ores");

            yield return new WaitForSeconds(0.65f);
            int minedCount = (int)inv.GetType().GetMethod("GetTotalOreCount").Invoke(inv, null);
            Assert.GreaterOrEqual(minedCount, 1, "At least 1 ore should be mined after 0.65s at Lv.2 (0.50s tick)");

            // Verify Copper Ore drops in Lv.2 probability table
            bool sawCopper = false;
            var rollMethod = repo.GetType().GetMethod("RollMiningDrop");
            for (int i = 0; i < 200; i++)
            {
                var drop = rollMethod.Invoke(repo, new object[] { 2 });
                if ((int)drop.GetType().GetField("itemIdx").GetValue(drop) == 101002001)
                {
                    sawCopper = true;
                    break;
                }
            }
            Assert.IsTrue(sawCopper, "Mine Lv.2 must be able to drop Copper Ore (101002001)");

            // 6. Upgrade all the way to Lv.10 MAX and verify MAX popup & HUD badge
            inv.GetType().GetMethod("AddGold").Invoke(inv, new object[] { 15000 });
            bs.transform.position = upgradePadPos;
            yield return null;
            yield return null;
            Assert.IsTrue((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi));

            for (int lv = 2; lv < 10; lv++)
            {
                Assert.IsTrue((bool)upgradeUiType.GetMethod("TryUpgradeFromUi").Invoke(upgradeUi, null), $"Upgrade from Lv.{lv} failed");
            }
            yield return null;

            Assert.AreEqual(10, (int)gmType.GetProperty("MineLevel").GetValue(gm));
            Assert.AreEqual(0.50f, (float)gmType.GetMethod("GetEffectiveMiningTickSeconds").Invoke(gm, null), 0.001f);
            Assert.AreEqual(30, (int)inv.GetType().GetProperty("OreBagCapacity").GetValue(inv));
            Assert.AreEqual("MAX", (string)upgradeUiType.GetProperty("NextLevelDisplay").GetValue(upgradeUi));
            Assert.IsFalse((bool)upgradeUiType.GetProperty("IsUpgradeButtonInteractable").GetValue(upgradeUi), "Upgrade button must be disabled at Lv.10 MAX");
            Assert.IsFalse((bool)upgradeUiType.GetMethod("TryUpgradeFromUi").Invoke(upgradeUi, null), "Upgrade must reject at Lv.10 MAX");
            yield return CaptureShot("04_mine_upgrade_popup_max.png");

            upgradeUiType.GetMethod("ClosePopup").Invoke(upgradeUi, null);
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual("MAX", (string)hudType.GetProperty("DisplayedMineLevelText").GetValue(hud));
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
