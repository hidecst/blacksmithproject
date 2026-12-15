using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class HandCartPlayModeTests
    {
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

            bool isV2 = (bool)cartType.GetProperty("IsV2VisualActive").GetValue(cart);
            Assert.IsTrue(isV2, "Cart V2 visual with CartV2DistanceDriver must be active in Lv.1 slot 0");

            var v2Driver = cartType.GetProperty("ActiveV2Driver").GetValue(cart) as MonoBehaviour;
            Assert.IsNotNull(v2Driver);
            Assert.IsTrue((bool)v2Driver.GetType().GetProperty("Ready").GetValue(v2Driver), "CartV2DistanceDriver must be Ready");

            var origBody = bsType.GetProperty("OriginalBodyRenderer").GetValue(bs) as Renderer;
            Assert.IsNotNull(origBody, "Original Blacksmith SkinnedMeshRenderer must exist");
            Assert.IsTrue(origBody.forceRenderingOff, "Original Blacksmith renderer must be hidden while Cart V2 is bound");

            var legacyAnimator = bsType.GetProperty("CharacterAnimator").GetValue(bs) as Animator;
            int upperLayerIdx = legacyAnimator.GetLayerIndex("CartGripUpperBody");
            if (upperLayerIdx > 0)
                Assert.LessOrEqual(legacyAnimator.GetLayerWeight(upperLayerIdx), 0.001f, "Legacy CartGripUpperBody layer weight must be 0 during V2");

            var leftHandle = cartType.GetProperty("LeftHandHandle").GetValue(cart) as Transform;
            var rightHandle = cartType.GetProperty("RightHandHandle").GetValue(cart) as Transform;
            Assert.IsNotNull(leftHandle);
            Assert.IsNotNull(rightHandle);

            var riderAnim = v2Driver.GetType().GetField("rider").GetValue(v2Driver) as Animator;
            var riderOrigin = v2Driver.GetType().GetField("riderOrigin").GetValue(v2Driver) as Transform;
            Assert.IsNotNull(riderAnim);
            Assert.IsNotNull(riderOrigin);

            var inv = gmType.GetProperty("Inventory").GetValue(gm);
            var repo = gmType.GetProperty("DataRepo").GetValue(gm);
            var setSim = bsType.GetMethod("SetSimulatedMoveInput");

            // 1. Empty idle cart visual, handle geometry & RiderOrigin alignment verification
            bs.transform.position = new Vector3(0f, 0f, 0f);
            bs.transform.rotation = Quaternion.LookRotation(new Vector3(0.75f, 0f, -0.65f).normalized, Vector3.up);
            cartType.GetMethod("SnapBehindBlacksmith").Invoke(cart, null);
            for (int f = 0; f < 10; f++) yield return null;

            float handleSpan = Vector3.Distance(leftHandle.position, rightHandle.position);
            float riderOriginErr = Vector3.Distance(
                new Vector3(riderOrigin.position.x, 0f, riderOrigin.position.z),
                new Vector3(bs.transform.position.x, 0f, bs.transform.position.z));
            Debug.Log($"[HandCartTest] V2 Idle: handleSpan={handleSpan:F3}m, handleY={leftHandle.position.y:F3}m, riderOriginErr={riderOriginErr:F4}m");
            Assert.AreEqual(0.744f, handleSpan, 0.02f, "V2 handle span must be ~0.744m");
            Assert.AreEqual(0.723f, leftHandle.position.y, 0.03f, "V2 handle height must be ~0.723m");
            Assert.LessOrEqual(riderOriginErr, 0.02f, "V2 RiderOrigin must match player root position");

            // 2. Pull cart forward + sharp 90° turn -> wheels spin, zero trailer yaw lag in V2, RiderOrigin stays aligned
            setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(1f, 0f) });
            float maxTrailAbs = 0f;
            float maxRiderErr = 0f;
            float tRun = 0f;
            while (tRun < 0.70f)
            {
                yield return null;
                tRun += Time.deltaTime;
                maxTrailAbs = Mathf.Max(maxTrailAbs, Mathf.Abs((float)cartType.GetProperty("CurrentTrailYawOffsetDegrees").GetValue(cart)));
                float err = Vector3.Distance(
                    new Vector3(riderOrigin.position.x, 0f, riderOrigin.position.z),
                    new Vector3(bs.transform.position.x, 0f, bs.transform.position.z));
                maxRiderErr = Mathf.Max(maxRiderErr, err);
            }

            setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(0f, 1f) });
            float tTurn = 0f;
            while (tTurn < 0.35f)
            {
                yield return null;
                tTurn += Time.deltaTime;
                maxTrailAbs = Mathf.Max(maxTrailAbs, Mathf.Abs((float)cartType.GetProperty("CurrentTrailYawOffsetDegrees").GetValue(cart)));
            }

            float wheelDegAfterRun = (float)cartType.GetProperty("AccumulatedWheelDegrees").GetValue(cart);
            Debug.Log($"[HandCartTest] V2 Run/Turn: wheelDeg={wheelDegAfterRun:F1}, maxTrailYaw={maxTrailAbs:F2}, maxRiderErr={maxRiderErr:F4}m");

            Assert.Greater(wheelDegAfterRun, 150f, "Cart wheels must spin based on traveled distance");
            Assert.LessOrEqual(maxTrailAbs, 0.05f, "V2 cart yaw must match player horizontal yaw with zero residual trailer offset");
            Assert.LessOrEqual(maxRiderErr, 0.05f, "V2 RiderOrigin must stay aligned with player during movement");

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
            Assert.Less(Vector3.Distance(oreZone.position, cargoSock.position), 0.60f, "OreCargoZone must stay inside cart bed");
            Assert.Less(Vector3.Distance(crateZone.position, cargoSock.position), 0.60f, "CrateCargoZone must stay inside cart bed");

            // 4. Full 10-crate stack on cart
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue((bool)tryAddOre.Invoke(inv, new object[] { 101001001, 1 }));
                Assert.IsTrue((bool)tryCraft.Invoke(inv, new object[] { ironRecipe }));
            }
            for (int f = 0; f < 10; f++) yield return null;
            Assert.AreEqual(10, (int)cartType.GetProperty("VisibleCrateCount").GetValue(cart), "Cart must show 10 crates");
            Assert.AreEqual(10, (int)bsType.GetProperty("VisibleCarriedCrateCount").GetValue(bs));

            // 5. Verify Lv.1 -> Lv.5 -> Lv.1 visual swap preserves V2 driver, anchors & body binding
            Assert.IsTrue((bool)cartType.GetMethod("SetVisualLevel").Invoke(cart, new object[] { 5 }));
            yield return null;
            Assert.IsNotNull(cartType.GetProperty("WheelLeft").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("WheelRight").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("LeftHandHandle").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("RightHandHandle").GetValue(cart));
            Assert.IsNotNull(cartType.GetProperty("CargoSocket").GetValue(cart));
            Assert.IsTrue((bool)cartType.GetProperty("IsV2VisualActive").GetValue(cart));
            Assert.IsTrue(origBody.forceRenderingOff, "Original body must stay hidden after V2 visual swap");
            Assert.IsTrue((bool)cartType.GetMethod("SetVisualLevel").Invoke(cart, new object[] { 1 }));
            yield return null;

            // 6. Verify disabling Hand Cart mode cleanly unbinds V2 and restores original Blacksmith body, then re-binds
            var cfg = gmType.GetProperty("Config").GetValue(gm);
            var useCartField = cfg.GetType().GetField("useHandCartMode");
            try
            {
                useCartField.SetValue(cfg, false);
                yield return null;
                yield return null;
                Assert.IsFalse(origBody.forceRenderingOff, "Unbinding V2 must restore original Blacksmith SkinnedMeshRenderer visibility");

                useCartField.SetValue(cfg, true);
                yield return null;
                yield return null;
                Assert.IsTrue(origBody.forceRenderingOff, "Re-enabling cart mode must re-bind V2 and hide original body");
            }
            finally
            {
                useCartField.SetValue(cfg, true);
            }
        }
    }
}
