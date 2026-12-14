using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlacksmithDream.Tests
{
    public class CarryRunPlayModeTests
    {
        [UnityTest]
        public IEnumerator VerifyCarryRunGroundAndPalmUpIK()
        {
            SceneManager.LoadScene("Assets/BlacksmithDream/Scenes/MainGame.unity", LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            var gmType = System.Type.GetType("BlacksmithDream.Core.GameManager, Assembly-CSharp");
            var bsType = System.Type.GetType("BlacksmithDream.Player.BlacksmithController, Assembly-CSharp");
            var ikType = System.Type.GetType("BlacksmithDream.Player.BlacksmithCarryHandIK, Assembly-CSharp");

            var gm = Object.FindAnyObjectByType(gmType);
            var bs = Object.FindAnyObjectByType(bsType) as MonoBehaviour;
            Assert.IsNotNull(gm, "GameManager missing");
            Assert.IsNotNull(bs, "BlacksmithController missing");

            var animator = bsType.GetProperty("CharacterAnimator").GetValue(bs) as Animator;
            var ikComp = animator.GetComponent(ikType);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var lHandle = ikType.GetProperty("LeftHandHandle").GetValue(ikComp) as Transform;
            var rHandle = ikType.GetProperty("RightHandHandle").GetValue(ikComp) as Transform;
            Assert.IsNotNull(lHandle);
            Assert.IsNotNull(rHandle);

            bs.transform.position = new Vector3(-2.5f, 0f, 2.2f);
            bs.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

            for (int f = 0; f < 10; f++) yield return null;

            var inv = gmType.GetProperty("Inventory").GetValue(gm);
            var repo = gmType.GetProperty("DataRepo").GetValue(gm);
            var ironRecipe = repo.GetType().GetMethod("GetCraftByOre").Invoke(repo, new object[] { 101001001 });
            for (int i = 0; i < 5; i++)
            {
                inv.GetType().GetMethod("TryAddOre").Invoke(inv, new object[] { 101001001, 1 });
                inv.GetType().GetMethod("TryConsumeAndCraft").Invoke(inv, new object[] { ironRecipe });
            }

            for (int f = 0; f < 12; f++) yield return null;
            float idleHipsY = hips.position.y;

            var setSim = bsType.GetMethod("SetSimulatedMoveInput");
            setSim.Invoke(bs, new object[] { (Vector2?)new Vector2(1f, 0f) });

            float elapsed = 0f;
            float minRunHipsY = float.MaxValue;
            while (elapsed < 1.5f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                minRunHipsY = Mathf.Min(minRunHipsY, hips.position.y);
            }

            setSim.Invoke(bs, new object[] { (Vector2?)null });
            for (int f = 0; f < 12; f++) yield return null;

            Assert.GreaterOrEqual(minRunHipsY, idleHipsY - 0.12f,
                $"Hips sank too much during CarryRun! min={minRunHipsY:F3}, idle={idleHipsY:F3}");
            Assert.GreaterOrEqual(hips.position.y, idleHipsY - 0.05f,
                $"Hips did not return cleanly after stopping! after={hips.position.y:F3}, idle={idleHipsY:F3}");
        }
    }
}
