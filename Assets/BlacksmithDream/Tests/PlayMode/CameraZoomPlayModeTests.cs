using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlacksmithDream.Tests
{
    public class CameraZoomPlayModeTests
    {
        [UnityTest]
        public IEnumerator VerifyCameraZoomSliderRangePercentAnd5xZoomOut()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var camFollowType = Type.GetType("BlacksmithDream.Player.QuarterViewCameraFollow, Assembly-CSharp");
            var zoomUiType = Type.GetType("BlacksmithDream.UI.CameraZoomUiWidget, Assembly-CSharp");
            var bsType = Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");

            var camFollow = UnityEngine.Object.FindAnyObjectByType(camFollowType) as MonoBehaviour;
            var zoomUi = UnityEngine.Object.FindAnyObjectByType(zoomUiType) as MonoBehaviour;
            var bs = UnityEngine.Object.FindAnyObjectByType(bsType) as MonoBehaviour;

            Assert.IsNotNull(camFollow, "QuarterViewCameraFollow missing");
            Assert.IsNotNull(zoomUi, "CameraZoomUiWidget missing");
            Assert.IsNotNull(bs, "BlacksmithController missing");

            var slider = zoomUiType.GetProperty("ZoomSlider").GetValue(zoomUi) as Slider;
            Assert.IsNotNull(slider, "ZoomSlider missing");

            // 1. Default state: 100% = maximum magnification (1.0x base distance)
            Assert.AreEqual(100f, slider.value, 0.01f);
            Assert.AreEqual("100%", (string)zoomUiType.GetProperty("PercentLabelText").GetValue(zoomUi));
            Assert.AreEqual(1.0f, (float)camFollowType.GetProperty("TargetDistanceMultiplier").GetValue(camFollow), 0.001f);

            float baseDist = Vector3.Distance(camFollow.transform.position, bs.transform.position);
            Assert.Greater(baseDist, 10f, "Base camera distance should be > 10m");

            // 2. Slider at 50% -> 2.0x zoom-out
            slider.value = 50f;
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual("50%", (string)zoomUiType.GetProperty("PercentLabelText").GetValue(zoomUi));
            Assert.AreEqual(2.0f, (float)camFollowType.GetProperty("TargetDistanceMultiplier").GetValue(camFollow), 0.001f);
            float distAt50 = Vector3.Distance(camFollow.transform.position, bs.transform.position);
            Assert.AreEqual(baseDist * 2.0f, distAt50, 0.9f, "50% zoom should move camera to ~2.0x distance");

            // 3. Slider at 20% -> 5.0x max zoom-out (and fog/farClipPlane scale cleanly)
            slider.value = 20f;
            yield return new WaitForSeconds(0.65f);
            Assert.AreEqual("20%", (string)zoomUiType.GetProperty("PercentLabelText").GetValue(zoomUi));
            Assert.AreEqual(5.0f, (float)camFollowType.GetProperty("TargetDistanceMultiplier").GetValue(camFollow), 0.001f);
            float distAt20 = Vector3.Distance(camFollow.transform.position, bs.transform.position);
            Assert.AreEqual(baseDist * 5.0f, distAt20, 2.0f, "20% zoom should move camera to ~5.0x distance");
            Assert.Greater(Camera.main.farClipPlane, distAt20 + 80f, "farClipPlane must keep village visible at 5x zoom-out");
            if (RenderSettings.fog)
                Assert.Greater(RenderSettings.fogEndDistance, distAt20 + 30f, "Fog end distance must extend past village at 5x zoom-out");

            // 4. Clamping guard: cannot zoom past 100% or below 20%
            var setZoom = camFollowType.GetMethod("SetZoomPercent");
            setZoom.Invoke(camFollow, new object[] { 150f, true });
            yield return null;
            Assert.AreEqual(100f, slider.value, 0.01f);
            Assert.AreEqual("100%", (string)zoomUiType.GetProperty("PercentLabelText").GetValue(zoomUi));

            setZoom.Invoke(camFollow, new object[] { 5f, true });
            yield return null;
            Assert.AreEqual(20f, slider.value, 0.01f);
            Assert.AreEqual("20%", (string)zoomUiType.GetProperty("PercentLabelText").GetValue(zoomUi));

            // Restore default 100%
            setZoom.Invoke(camFollow, new object[] { 100f, true });
            yield return null;
        }
    }
}
