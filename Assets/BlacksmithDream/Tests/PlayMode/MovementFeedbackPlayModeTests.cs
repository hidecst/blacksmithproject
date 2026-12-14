using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class MovementFeedbackPlayModeTests
    {
        private static readonly string ShotDir =
            @"C:\Users\0hide\.gemini\antigravity\brain\4051d453-3023-4836-a4de-a741b189d80b\scratch\movement_feedback_shots";

        [UnityTest]
        public IEnumerator VerifyStageBMovementFeedbackAndStageCDepartureBoost()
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
            var upgradeUiType = Type.GetType("BlacksmithDream.UI.MineUpgradePopupUI, Assembly-CSharp");

            var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
            var audio = UnityEngine.Object.FindAnyObjectByType(audioType) as MonoBehaviour;
            var dust = UnityEngine.Object.FindAnyObjectByType(dustType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            var mine = UnityEngine.Object.FindAnyObjectByType(mineType) as MonoBehaviour;
            var forge = UnityEngine.Object.FindAnyObjectByType(forgeType) as MonoBehaviour;
            var upgradeUi = UnityEngine.Object.FindAnyObjectByType(upgradeUiType) as MonoBehaviour;

            Assert.IsNotNull(gm, "GameManager missing");
            Assert.IsNotNull(audio, "MovementFeedbackAudio missing");
            Assert.IsNotNull(dust, "MovementDustPool missing");
            Assert.IsNotNull(bs, "BlacksmithController missing");
            Assert.IsNotNull(mine, "MineStation missing");
            Assert.IsNotNull(forge, "ForgeStation missing");
            Assert.IsNotNull(upgradeUi, "MineUpgradePopupUI missing");

            var cfg = gmType.GetProperty("Config").GetValue(gm);
            var cfgType = cfg.GetType();
            bool origBoostSwitch = (bool)cfgType.GetField("enableCompletionDepartureBoost").GetValue(cfg);
            float origMineOverride = (float)cfgType.GetField("overrideMiningTickSeconds").GetValue(cfg);

            try
            {
                // Fresh baseline
                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                audioType.GetMethod("ResetCounters").Invoke(audio, null);
                dustType.GetMethod("ResetCounters").Invoke(dust, null);
                yield return null;
                yield return null;

                var inv = gmType.GetProperty("Inventory").GetValue(gm);
                var repo = gmType.GetProperty("DataRepo").GetValue(gm);
                var animator = bsType.GetProperty("CharacterAnimator").GetValue(bs) as Animator;
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                var setSim = bsType.GetMethod("SetSimulatedMoveInput");

                // 1) IDLE GUARD: Standing still must produce ZERO footsteps and ZERO dust
                bs.transform.position = new Vector3(-2.0f, 0f, 0f);
                for (int f = 0; f < 10; f++) yield return null;
                float idleHipsY = hips.position.y;
                Assert.AreEqual(0, (int)audioType.GetProperty("FootstepPlayCount").GetValue(audio), "Idle must produce 0 footsteps");
                Assert.AreEqual(0, (int)dustType.GetProperty("FootstepDustBurstCount").GetValue(dust), "Idle must produce 0 dust bursts");

                // 2) STAGE B (3.1 + 3.2B): Running emits distance-based dust & footsteps + subtle start lean/turn bank, then recovers cleanly on stop
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(1f, 0f) });
                float runTime = 0f;
                float peakPitch = 0f;
                float minRunHipsY = float.MaxValue;
                while (runTime < 0.75f)
                {
                    yield return null;
                    runTime += Time.deltaTime;
                    peakPitch = Mathf.Max(peakPitch, (float)bsType.GetProperty("CurrentLeanPitchDegrees").GetValue(bs));
                    minRunHipsY = Mathf.Min(minRunHipsY, hips.position.y);
                }

                yield return CaptureShot("01_running_dust_and_lean.png");

                // Sharp 90-degree turn to test opposite-side banking within <= 5 deg limit
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, 1f) });
                float turnTime = 0f;
                float maxAbsRoll = 0f;
                while (turnTime < 0.30f)
                {
                    yield return null;
                    turnTime += Time.deltaTime;
                    maxAbsRoll = Mathf.Max(maxAbsRoll, Mathf.Abs((float)bsType.GetProperty("CurrentLeanRollDegrees").GetValue(bs)));
                    minRunHipsY = Mathf.Min(minRunHipsY, hips.position.y);
                }

                int footstepsAfterRun = (int)audioType.GetProperty("FootstepPlayCount").GetValue(audio);
                int dustAfterRun = (int)dustType.GetProperty("FootstepDustBurstCount").GetValue(dust);
                Assert.GreaterOrEqual(footstepsAfterRun, 2, $"Expected >=2 footsteps after running, got {footstepsAfterRun}");
                Assert.GreaterOrEqual(dustAfterRun, 2, $"Expected >=2 dust bursts after running, got {dustAfterRun}");
                Assert.Greater(peakPitch, 0.5f, "Forward start/run lean should be active");
                Assert.LessOrEqual(peakPitch, 4.2f, "Forward lean must stay within <= 4 deg spec");
                Assert.LessOrEqual(maxAbsRoll, 5.2f, "Turn bank roll must stay within <= 5 deg spec");
                Assert.GreaterOrEqual(minRunHipsY, idleHipsY - 0.12f, "Hips must never sink during run/turn with lean enabled");

                // Stop -> brake dust fires once, lean returns cleanly to 0, zero new footsteps while stopped
                setSim.Invoke(bs, new object[] { (Vector2?)null });
                yield return new WaitForSeconds(0.32f);
                Assert.GreaterOrEqual((int)dustType.GetProperty("BrakeDustBurstCount").GetValue(dust), 1, "Brake dust must trigger on stop");
                Assert.AreEqual(footstepsAfterRun, (int)audioType.GetProperty("FootstepPlayCount").GetValue(audio), "Stopped character must not emit footsteps");
                Assert.LessOrEqual(Mathf.Abs((float)bsType.GetProperty("CurrentLeanPitchDegrees").GetValue(bs)), 0.1f, "Pitch lean must return cleanly to 0");
                Assert.LessOrEqual(Mathf.Abs((float)bsType.GetProperty("CurrentLeanRollDegrees").GetValue(bs)), 0.1f, "Roll bank must return cleanly to 0");

                // 3) STAGE B (3.3): Crate Stack Tiered Visuals (0, 1, 3, 6, 9, 10) + 1-time 10-crate celebration
                var ironRecipe = repo.GetType().GetMethod("GetCraftByOre").Invoke(repo, new object[] { 101001001 });
                var tryAddOre = inv.GetType().GetMethod("TryAddOre");
                var tryCraft = inv.GetType().GetMethod("TryConsumeAndCraft");
                int[] checkpoints = { 1, 3, 6, 9 };
                int craftedSoFar = 0;

                for (int c = 0; c < checkpoints.Length; c++)
                {
                    while (craftedSoFar < checkpoints[c])
                    {
                        Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                        Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
                        craftedSoFar++;
                    }
                    yield return null;
                    Assert.AreEqual(checkpoints[c], (int)bsType.GetProperty("VisibleCarriedCrateCount").GetValue(bs));
                    Assert.AreEqual(0, (int)bsType.GetProperty("MaxCrateCelebrationCount").GetValue(bs),
                        $"10-crate celebration must NOT fire at {checkpoints[c]} crates");
                }

                // Transition 9 -> 10 triggers celebration EXACTLY ONCE
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
                yield return null;
                yield return null;

                Assert.AreEqual(10, (int)bsType.GetProperty("VisibleCarriedCrateCount").GetValue(bs));
                Assert.AreEqual(1, (int)bsType.GetProperty("MaxCrateCelebrationCount").GetValue(bs), "10-crate celebration must fire once on 9->10");
                Assert.GreaterOrEqual((int)dustType.GetProperty("MaxCrateSparkleCount").GetValue(dust), 1, "10-crate sparkle must fire");
                Assert.GreaterOrEqual((int)audioType.GetProperty("MaxCrateChimePlayCount").GetValue(audio), 1, "10-crate chime SFX must play");

                // Staying at 10 crates must NOT repeat celebration
                for (int f = 0; f < 10; f++) yield return null;
                Assert.AreEqual(1, (int)bsType.GetProperty("MaxCrateCelebrationCount").GetValue(bs), "10-crate celebration must NOT repeat while holding 10");

                // Move & turn with 10 crates -> capture screenshot, then stop and verify quick settle <= 0.20s
                bs.transform.position = new Vector3(-1.5f, 0f, -1.5f);
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(1f, 0f) });
                yield return new WaitForSeconds(0.28f);
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, 1f) });
                yield return new WaitForSeconds(0.14f);
                yield return CaptureShot("02_carry_10_crates_feedback.png");

                setSim.Invoke(bs, new object[] { (Vector2?)null });
                yield return new WaitForSeconds(0.25f);
                Assert.LessOrEqual(Mathf.Abs((float)bsType.GetProperty("CurrentTopCrateTiltDegrees").GetValue(bs)), 0.25f,
                    "Upper crate stack tilt must settle cleanly after stop");

                // Consume 5 crates -> stack shrinks cleanly to 5
                var tryConsume = inv.GetType().GetMethod("TryConsumeItem");
                for (int i = 0; i < 5; i++)
                    Assert.IsTrue((bool)tryConsume.Invoke(inv, new object[] { 201001001, 1 }));
                yield return null;
                Assert.AreEqual(5, (int)bsType.GetProperty("VisibleCarriedCrateCount").GetValue(bs));

                // 4) STAGE B (3.4): WorkPad entry impact, anti-spam cooldown, and unscaled recovery during Time.timeScale==0 modal
                var forgePad = forgeType.GetProperty("Pad").GetValue(forge) as MonoBehaviour;
                Assert.IsNotNull(forgePad, "ForgeStation.Pad missing");
                var padType = forgePad.GetType();
                Vector3 forgePadPos = forgePad.transform.position;

                bs.transform.position = Vector3.zero;
                yield return null;
                yield return null;

                int padSfxBefore = (int)audioType.GetProperty("PadImpactPlayCount").GetValue(audio);
                int padDustBefore = (int)dustType.GetProperty("PadLandingDustBurstCount").GetValue(dust);

                bs.transform.position = forgePadPos;
                yield return null;
                Assert.AreEqual(1, (int)padType.GetProperty("EntryFeedbackCount").GetValue(forgePad), "Pad impact must fire once on entry");
                Assert.IsTrue((bool)padType.GetProperty("IsPressAnimating").GetValue(forgePad), "Pad press animation should start on entry");
                Assert.Greater((int)audioType.GetProperty("PadImpactPlayCount").GetValue(audio), padSfxBefore, "Pad impact SFX must play");
                Assert.Greater((int)dustType.GetProperty("PadLandingDustBurstCount").GetValue(dust), padDustBefore, "Pad landing dust must emit");

                // Rapid edge jitter within 0.35s cooldown must NOT spam impact feedback
                bs.transform.position = Vector3.zero;
                yield return null;
                bs.transform.position = forgePadPos;
                yield return null;
                Assert.AreEqual(1, (int)padType.GetProperty("EntryFeedbackCount").GetValue(forgePad), "Rapid boundary jitter must be blocked by 0.35s cooldown");

                // Modal-opening UpgradePad (Time.timeScale == 0) must still finish press animation cleanly via unscaled time
                var upgradePadComp = mineType.GetProperty("UpgradePad").GetValue(mine) as MonoBehaviour;
                var upgradeWorkPad = upgradePadComp.GetType().GetProperty("Pad").GetValue(upgradePadComp) as MonoBehaviour;
                int footstepsBeforeModal = (int)audioType.GetProperty("FootstepPlayCount").GetValue(audio);

                bs.transform.position = Vector3.zero;
                yield return null;
                bs.transform.position = upgradeWorkPad.transform.position;
                yield return null;
                yield return null;

                Assert.IsTrue((bool)upgradeUiType.GetProperty("IsOpen").GetValue(upgradeUi), "MineUpgradePopupUI must open on UpgradePad");
                Assert.AreEqual(0f, Time.timeScale, 0.001f);
                yield return new WaitForSecondsRealtime(0.24f);
                yield return null;
                Assert.IsFalse((bool)padType.GetProperty("IsPressAnimating").GetValue(upgradeWorkPad), "UpgradePad press animation must finish even when Time.timeScale==0");
                Assert.AreEqual(1.0f, (float)padType.GetProperty("CurrentVisualScaleMultiplier").GetValue(upgradeWorkPad), 0.001f);
                Assert.AreEqual(footstepsBeforeModal, (int)audioType.GetProperty("FootstepPlayCount").GetValue(audio), "No footsteps during modal pause");

                upgradeUiType.GetMethod("ClosePopup").Invoke(upgradeUi, null);
                yield return null;

                // 5) STAGE C (3.2C): Departure Boost — OFF by default, +30% for 0.5s when enabled after REAL work completion
                var miningPad = mineType.GetProperty("MiningPad").GetValue(mine) as MonoBehaviour;
                Vector3 miningPadPos = miningPad.transform.position;

                // Verify Stage C is OFF by default
                Assert.IsFalse((bool)cfgType.GetField("enableCompletionDepartureBoost").GetValue(cfg), "Stage C must be OFF by default");
                cfgType.GetField("overrideMiningTickSeconds").SetValue(cfg, 0.12f);

                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                yield return null;
                for (int i = 0; i < 9; i++)
                    Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));

                bs.transform.position = miningPadPos;
                yield return new WaitForSeconds(0.25f);
                Assert.IsTrue((bool)inv.GetType().GetProperty("IsOreBagFull").GetValue(inv), "10th ore should fill bag");
                Assert.IsFalse((bool)bsType.GetProperty("IsDepartureBoostReserved").GetValue(bs), "Boost must NOT reserve when Stage C switch is OFF");

                // Enable Stage C and verify: empty pad -> NO boost; real mining completion -> +30% boost for 0.5s -> smooth return to 1.0x
                cfgType.GetField("enableCompletionDepartureBoost").SetValue(cfg, true);

                // Empty Forge pad visit (0 ores) must NOT reserve boost
                gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
                yield return null;
                bs.transform.position = forgePadPos;
                yield return new WaitForSeconds(0.20f);
                Assert.IsFalse((bool)bsType.GetProperty("IsDepartureBoostReserved").GetValue(bs), "Empty pad must NEVER reserve boost");

                // Real mining completion (9 -> 10 ores) reserves boost
                for (int i = 0; i < 9; i++)
                    Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                bs.transform.position = miningPadPos;
                yield return new WaitForSeconds(0.25f);
                Assert.IsTrue((bool)inv.GetType().GetProperty("IsOreBagFull").GetValue(inv));
                Assert.IsTrue((bool)bsType.GetProperty("IsDepartureBoostReserved").GetValue(bs), "Real mining completion must reserve Stage C boost");

                // Depart south -> boost activates immediately at +30% (1.30x)
                setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, -1f) });
                yield return null;
                yield return null;
                Assert.IsTrue((bool)bsType.GetProperty("IsDepartureBoostActive").GetValue(bs), "Departure boost must activate on departure move");
                float peakMult = (float)bsType.GetProperty("CurrentSpeedMultiplier").GetValue(bs);
                Assert.GreaterOrEqual(peakMult, 1.28f, $"Expected ~1.30x speed multiplier, got {peakMult:F3}");
                yield return CaptureShot("03_stage_c_departure_boost.png");

                // After 0.58s, boost finishes smoothly back to 1.0x
                yield return new WaitForSeconds(0.58f);
                Assert.IsFalse((bool)bsType.GetProperty("IsDepartureBoostActive").GetValue(bs), "Boost must end after 0.5s");
                Assert.AreEqual(1.0f, (float)bsType.GetProperty("CurrentSpeedMultiplier").GetValue(bs), 0.001f);

                setSim.Invoke(bs, new object[] { (Vector2?)null });
                yield return null;
            }
            finally
            {
                cfgType.GetField("enableCompletionDepartureBoost").SetValue(cfg, origBoostSwitch);
                cfgType.GetField("overrideMiningTickSeconds").SetValue(cfg, origMineOverride);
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
