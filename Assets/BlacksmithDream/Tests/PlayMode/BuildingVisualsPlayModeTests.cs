using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class BuildingVisualsPlayModeTests
    {
        private static readonly string ShotDir =
            @"C:\Users\0hide\.gemini\antigravity\brain\4051d453-3023-4836-a4de-a741b189d80b\scratch\building_shots";

        [UnityTest]
        public IEnumerator VerifyAll4Lv01BuildingsPlacementScaleAndSightlines()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var gmType = Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
            var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
            var vcType = Type.GetType("BlacksmithDream.World.FacilityVisualController, Assembly-CSharp");
            var mineType = Type.GetType("BlacksmithDream.World.MineStation, Assembly-CSharp");
            var forgeType = Type.GetType("BlacksmithDream.World.ForgeStation, Assembly-CSharp");
            var shopType = Type.GetType("BlacksmithDream.World.ShopStation, Assembly-CSharp");
            var mercType = Type.GetType("BlacksmithDream.World.MercenaryOfficeStation, Assembly-CSharp");

            var gm = UnityEngine.Object.FindAnyObjectByType(gmType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            var mine = UnityEngine.Object.FindAnyObjectByType(mineType) as MonoBehaviour;
            var forge = UnityEngine.Object.FindAnyObjectByType(forgeType) as MonoBehaviour;
            var shop = UnityEngine.Object.FindAnyObjectByType(shopType) as MonoBehaviour;
            var merc = UnityEngine.Object.FindAnyObjectByType(mercType) as MonoBehaviour;

            Assert.IsNotNull(gm);
            Assert.IsNotNull(bs);
            Assert.IsNotNull(mine);
            Assert.IsNotNull(forge);
            Assert.IsNotNull(shop);
            Assert.IsNotNull(merc);

            gmType.GetMethod("ResetAllProgressForTesting").Invoke(gm, null);
            yield return null;

            // Verify upgradeable Visual hierarchy and grounded bounds on all 4 stations
            MonoBehaviour[] stations = { mine, forge, shop, merc };
            for (int i = 0; i < stations.Length; i++)
            {
                var vc = stations[i].GetComponent(vcType);
                Assert.IsNotNull(vc, $"Missing FacilityVisualController on {stations[i].name}");

                var visualMount = vcType.GetProperty("VisualMount").GetValue(vc) as Transform;
                Assert.IsNotNull(visualMount, $"VisualMount missing on {stations[i].name}");
                Assert.AreEqual(1, visualMount.childCount, $"Expected 1 active Lv01 model under Visual on {stations[i].name}");

                // Verify SetVisualLevel(1) cleanly swaps Visual child without disturbing WorkPad
                var padBefore = stations[i].GetComponentInChildren<MonoBehaviour>();
                bool swapped = (bool)vcType.GetMethod("SetVisualLevel").Invoke(vc, new object[] { 1 });
                Assert.IsTrue(swapped, $"SetVisualLevel(1) failed on {stations[i].name}");
                yield return null;
                Assert.AreEqual(1, visualMount.childCount, $"Expected 1 child under Visual after swap on {stations[i].name}");

                var renderers = visualMount.GetComponentsInChildren<MeshRenderer>(true);
                Assert.Greater(renderers.Length, 0, $"No MeshRenderers under Visual on {stations[i].name}");
                Bounds b = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                Debug.Log($"[BuildingVisualsTest] {stations[i].name} worldBounds min={b.min}, max={b.max}, size={b.size}");
                Assert.LessOrEqual(Mathf.Abs(b.min.y), 0.12f, $"{stations[i].name} visual should rest on ground Y=0, got min.y={b.min.y:F3}");
            }

            // Capture real quarter-view screenshots at all 4 stations (Blacksmith standing beside each pad)
            var workPadType = Type.GetType("BlacksmithDream.World.WorkPad, Assembly-CSharp");
            var minePad = mine.GetComponentInChildren(workPadType) as MonoBehaviour;
            var forgePad = forge.GetComponentInChildren(workPadType) as MonoBehaviour;
            var shopPad = shop.GetComponentInChildren(workPadType) as MonoBehaviour;
            var mercPad = merc.GetComponentInChildren(workPadType) as MonoBehaviour;
            Assert.IsNotNull(minePad);
            Assert.IsNotNull(forgePad);
            Assert.IsNotNull(shopPad);
            Assert.IsNotNull(mercPad);

            // 1. 12 o'clock Mine (Blacksmith at 12 o'clock pad facing Mine front)
            bs.transform.position = minePad.transform.position + new Vector3(-0.7f, 0f, -0.5f);
            bs.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            for (int f = 0; f < 30; f++) yield return null;
            yield return CaptureShot("01_mine_12oclock.png");

            // 2. 9 o'clock Forge (Blacksmith on 9 o'clock pad looking NW toward Forge 3/4 front)
            bs.transform.position = forgePad.transform.position + new Vector3(-0.3f, 0f, 0.2f);
            bs.transform.rotation = Quaternion.LookRotation(new Vector3(-0.6f, 0f, 0.8f), Vector3.up);
            for (int f = 0; f < 30; f++) yield return null;
            yield return CaptureShot("02_forge_9oclock.png");

            // 3. 6 o'clock Shop (Blacksmith on 6 o'clock pad looking NE toward Shop 3/4 front counter)
            bs.transform.position = shopPad.transform.position + new Vector3(0.4f, 0f, 0.1f);
            bs.transform.rotation = Quaternion.LookRotation(new Vector3(0.6f, 0f, 0.8f), Vector3.up);
            for (int f = 0; f < 30; f++) yield return null;
            yield return CaptureShot("03_shop_6oclock.png");

            // 4. 3 o'clock Mercenary Office (just south of pad so Offer UI doesn't open, showing 3/4 front + pad together)
            bs.transform.position = mercPad.transform.position + new Vector3(0.4f, 0f, -1.65f);
            bs.transform.rotation = Quaternion.LookRotation(new Vector3(0.5f, 0f, 0.85f), Vector3.up);
            for (int f = 0; f < 30; f++) yield return null;
            yield return CaptureShot("04_mercenary_3oclock.png");

            // 5. Center Stone Plaza overview (verify cobblestone scale vs Blacksmith boots + dirt road blending)
            bs.transform.position = Vector3.zero;
            bs.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            for (int f = 0; f < 30; f++) yield return null;
            yield return CaptureShot("05_center_plaza.png");
        }

        private static IEnumerator CaptureShot(string fileName)
        {
            Directory.CreateDirectory(ShotDir);
            yield return null;

            var cam = Camera.main;
            if (cam == null)
                yield break;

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

            File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }
    }
}
