using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class HandCartPlayModeTests
    {
        private static readonly string ShotDir =
            @"C:\Users\0hide\.gemini\antigravity\brain\4051d453-3023-4836-a4de-a741b189d80b\scratch\cart_shots";

        [UnityTest]
        public IEnumerator VerifyHandCartAlwaysEquippedWheelsIKCargoAndSwap()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var gmType = Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
            var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
            var cartType = Type.GetType("BlacksmithDream.Player.BlacksmithCartController, Assembly-CSharp");
            var shopType = Type.GetType("BlacksmithDream.World.ShopStation, Assembly-CSharp");

            var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            var cart = UnityEngine.Object.FindAnyObjectByType(cartType) as MonoBehaviour;
            var shop = UnityEngine.Object.FindAnyObjectByType(shopType) as MonoBehaviour;

            Assert.IsNotNull(gm);
            Assert.IsNotNull(bs);
            Assert.IsNotNull(cart);
            Assert.IsNotNull(shop);

            gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
            yield return null;
            yield return null;

            Assert.IsTrue((bool)bsType.GetProperty("IsHandCartModeActive").GetValue(bs), "Hand cart must be active by default (always carried)");
            Assert.IsTrue((bool)cartType.GetProperty("IsCartActive").GetValue(cart));
            Assert.IsNull(cart.transform.parent, "Cart must be an independent prefab instance, not parented to Animator bones");

            var animator = bsType.GetProperty("CharacterAnimator").GetValue(bs) as Animator;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftHandBone = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var rightHandBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var leftHandle = cartType.GetProperty("LeftHandHandle").GetValue(cart) as Transform;
            var rightHandle = cartType.GetProperty("RightHandHandle").GetValue(cart) as Transform;
            Assert.IsNotNull(leftHandle);
            Assert.IsNotNull(rightHandle);

            var inv = gmType.GetProperty("Inventory").GetValue(gm);
            var repo = gmType.GetProperty("DataRepo").GetValue(gm);
            var setSim = bsType.GetMethod("SetSimulatedMoveInput");

            // 1. Empty idle cart visual & hand grip verification
            bs.transform.position = new Vector3(0f, 0f, 0f);
            bs.transform.rotation = Quaternion.LookRotation(new Vector3(0.75f, 0f, -0.65f).normalized, Vector3.up);
            cartType.GetMethod("SnapBehindBlacksmith").Invoke(cart, null);
            for (int f = 0; f < 12; f++) yield return null;

            float idleHipsY = hips.position.y;
            float idleLeftDist = Vector3.Distance(leftHandBone.position, leftHandle.position);
            float idleRightDist = Vector3.Distance(rightHandBone.position, rightHandle.position);
            Debug.Log($"[HandCartTest] Idle hand->handle dist: L={idleLeftDist:F3}m, R={idleRightDist:F3}m, handleY={leftHandle.position.y:F3}m, hipsY={idleHipsY:F3}m");
            yield return CaptureShot("01_cart_empty_idle.png");
            Assert.Greater(leftHandle.position.y, 0.20f, "Cart handles must be above ground (cart horizontal)");
            Assert.Less(leftHandle.position.y, 1.25f, "Cart handles must be at waist/hand height, NOT standing vertically");
            Assert.LessOrEqual(idleLeftDist, 0.30f, "Left hand must grip LeftHandHandle in idle");
            Assert.LessOrEqual(idleRightDist, 0.30f, "Right hand must grip RightHandHandle in idle");

            // 2. Pull cart forward + sharp 90° turn -> wheels spin, bounded trailer yaw, hips grounded, hands stay on handles
            setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(1f, 0f) });
            float minHipsY = float.MaxValue;
            float maxTrailAbs = 0f;
            float tRun = 0f;
            while (tRun < 0.70f)
            {
                yield return null;
                tRun += Time.deltaTime;
                minHipsY = Mathf.Min(minHipsY, hips.position.y);
                maxTrailAbs = Mathf.Max(maxTrailAbs, Mathf.Abs((float)cartType.GetProperty("CurrentTrailYawOffsetDegrees").GetValue(cart)));
            }
            yield return CaptureShot("02_cart_pull_run_side.png");

            setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, 1f) });
            float tTurn = 0f;
            while (tTurn < 0.35f)
            {
                yield return null;
                tTurn += Time.deltaTime;
                minHipsY = Mathf.Min(minHipsY, hips.position.y);
                maxTrailAbs = Mathf.Max(maxTrailAbs, Mathf.Abs((float)cartType.GetProperty("CurrentTrailYawOffsetDegrees").GetValue(cart)));
            }

            float runLeftDist = Vector3.Distance(leftHandBone.position, leftHandle.position);
            float runRightDist = Vector3.Distance(rightHandBone.position, rightHandle.position);
            float wheelDegAfterRun = (float)cartType.GetProperty("AccumulatedWheelDegrees").GetValue(cart);
            Debug.Log($"[HandCartTest] Run/Turn wheelDeg={wheelDegAfterRun:F1}, maxTrailYaw={maxTrailAbs:F1}, handDist L={runLeftDist:F3}m R={runRightDist:F3}m");

            Assert.Greater(wheelDegAfterRun, 150f, "Cart wheels must spin based on traveled distance");
            Assert.LessOrEqual(maxTrailAbs, 19.0f, "Cart trailer yaw must stay bounded so handles never detach");
            Assert.GreaterOrEqual(minHipsY, idleHipsY - 0.12f, "Blacksmith hips must stay grounded while pulling cart");
            Assert.LessOrEqual(runLeftDist, 0.35f, "Left hand must remain on LeftHandHandle while running/turning");
            Assert.LessOrEqual(runRightDist, 0.35f, "Right hand must remain on RightHandHandle while running/turning");

            // Stop -> wheels stop spinning cleanly
            setSim.Invoke(bs, new object[] { (Vector2?)null });
            yield return new WaitForSeconds(0.20f);
            float wheelDegAtStop = (float)cartType.GetProperty("AccumulatedWheelDegrees").GetValue(cart);
            yield return new WaitForSeconds(0.20f);
            float wheelDegLater = (float)cartType.GetProperty("AccumulatedWheelDegrees").GetValue(cart);
            Assert.AreEqual(wheelDegAtStop, wheelDegLater, 0.5f, "Cart wheels must stop spinning when idle");

            // 3. Simultaneous non-overlapping Ores (5) + Crates (5) inside CargoSocket
            var tryAddOre = inv.GetType().GetMethod("TryAddOre");
            var tryCraft = inv.GetType().GetMethod("TryConsumeAndCraft");
            var getCraftByOre = repo.GetType().GetMethod("GetCraftByOre");
            var ironRecipe = getCraftByOre.Invoke(repo, new object[] { 101001001 });
            var copperRecipe = getCraftByOre.Invoke(repo, new object[] { 101002001 });

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
            }
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101002001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { copperRecipe }));
            }
            for (int i = 0; i < 5; i++)
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001 + (i % 3) * 1000, 1 }));

            bs.transform.position = new Vector3(0f, 0f, 0f);
            bs.transform.rotation = Quaternion.LookRotation(new Vector3(0.8f, 0f, -0.6f).normalized, Vector3.up);
            cartType.GetMethod("SnapBehindBlacksmith").Invoke(cart, null);
            for (int f = 0; f < 10; f++) yield return null;

            Assert.AreEqual(5, (int)cartType.GetProperty("VisibleOreCount").GetValue(cart), "Cart must show 5 ores");
            Assert.AreEqual(5, (int)cartType.GetProperty("VisibleCrateCount").GetValue(cart), "Cart must show 5 crates");
            var cargoSock = cartType.GetProperty("CargoSocket").GetValue(cart) as Transform;
            var oreZone = cartType.GetProperty("OreZoneTransform").GetValue(cart) as Transform;
            var crateZone = cartType.GetProperty("CrateZoneTransform").GetValue(cart) as Transform;
            Assert.Greater(Vector3.Distance(oreZone.position, crateZone.position), 0.25f, "Ore and Crate cargo zones must not overlap");
            Assert.Less(Vector3.Distance(oreZone.position, cargoSock.position), 0.60f, "OreCargoZone must stay inside cart bed (1:1 scale, no FBX scale explosion)");
            Assert.Less(Vector3.Distance(crateZone.position, cargoSock.position), 0.60f, "CrateCargoZone must stay inside cart bed (1:1 scale, no FBX scale explosion)");
            yield return CaptureShot("03_cart_mixed_ore_and_crates.png");

            // 4. Full 10-crate stack on cart -> visual count == 10, upgradeable visual level swap works cleanly
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
            }
            for (int f = 0; f < 10; f++) yield return null;
            Assert.AreEqual(10, (int)cartType.GetProperty("VisibleCrateCount").GetValue(cart), "Cart must show 10 crates");
            Assert.AreEqual(10, (int)bsType.GetProperty("VisibleCarriedCrateCount").GetValue(bs));
            yield return CaptureShot("04_cart_10_crates_full.png");

            // 5. Verify Lv.1 -> Lv.5 visual swap fallback keeps all anchors intact
            Assert.IsTrue((bool)cartType.GetMethod("SetVisualLevel").Invoke(cart, new object[] { 5 }));
            yield return null;
            Assert.IsNotNull(cartType.GetProperty("WheelLeft").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("WheelRight").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("LeftHandHandle").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("RightHandHandle").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("CargoSocket").GetValue(cart));
            Assert.IsTrue((bool)cartType.GetMethod("SetVisualLevel").Invoke(cart, new object[] { 1 }));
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
