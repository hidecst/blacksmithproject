using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlacksmithDream.SideGrip.Editor
{
    // Builds only the new visual. Keeps existing scenes, prefab slots and source materials intact.
    public static class CartV2Builder
    {
        public const string Folder = "Assets/BlacksmithDream/Art/Vehicles/Cart/Lv01/CartV2/";
        public const string Output = Folder + "Cart_Lv01_V2.prefab";
        const string Cart = Folder + "Cart_Lv01_SideGrip.fbx";
        const string Smith = Folder + "Smith_CartV2.fbx";

        static Transform Node(Transform root, string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (!t) throw new InvalidOperationException("Missing alignment node: " + name);
            return t;
        }

        static Transform Empty(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        static GameObject CopyModel(string path, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new InvalidOperationException("Missing " + path);
            var obj = Object.Instantiate(asset, parent, false);
            obj.name = asset.name;
            return obj;
        }

        static void Align(Transform wrapper, Transform origin, Transform front, Vector3 up,
                          float measured, float intended, Vector3 target)
        {
            var f = front.position - origin.position;
            if (measured < 0.0001f || f.sqrMagnitude < 0.00001f || Vector3.Cross(f, up).sqrMagnitude < 1e-12f)
                throw new InvalidOperationException("Invalid V2 alignment markers.");
            wrapper.rotation = Quaternion.Inverse(Quaternion.LookRotation(f, up));
            wrapper.localScale = Vector3.one * (intended / measured);
            wrapper.position += target - origin.position;
        }

        static AnimationClip Clip(string suffix)
        {
            var set = AssetDatabase.LoadAllAssetsAtPath(Smith).OfType<AnimationClip>();
            var c = set.FirstOrDefault(a => !a.name.StartsWith("__preview__") &&
                                        a.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            if (!c) throw new InvalidOperationException("Missing animation: " + suffix);
            return c;
        }

        static void Prepare(string path, bool animate)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Import the CartV2 folder at " + Folder);
            importer.preserveHierarchy = true;
            importer.importAnimation = animate;
            importer.animationType = animate ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (animate)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.optimizeGameObjects = false;
                importer.animationCompression = ModelImporterAnimationCompression.Off;
            }
            importer.SaveAndReimport();
        }

        static void Paint(GameObject model, string source, string textureName, string assetName)
        {
            var tex = AssetDatabase.FindAssets(textureName + " t:Texture2D", new[] {"Assets/BlacksmithDream"})
                .Select(id => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(id)))
                .FirstOrDefault(t => t && t.name == textureName);
            if (!tex) tex = AssetDatabase.LoadAllAssetsAtPath(source).OfType<Texture2D>().FirstOrDefault();
            if (!tex) throw new InvalidOperationException("Base map missing: " + textureName);
            string path = Folder + assetName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("URP Lit shader required.");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(mat);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = mat;
        }

        [MenuItem("Tools/Blacksmith/Build Cart V2 Visual")]
        public static void Build()
        {
            Prepare(Cart, false);
            Prepare(Smith, true);
            var root = new GameObject("Cart_Lv01_V2");
            try
            {
                var r = root.transform;
                var riderPosition = Vector3.forward * 1.05f;
                var cw = Empty(r, "Model", Vector3.zero);
                var model = CopyModel(Cart, cw);
                var o = Node(cw, "RiderOrigin");
                var f = Node(cw, "CartForward");
                var a = Node(cw, "LeftHandHandle");
                var b = Node(cw, "RightHandHandle");
                var mid = (a.position + b.position) * 0.5f;
                Align(cw, o, f, mid - o.position, Vector3.Distance(o.position, f.position), 1f, riderPosition);
                Paint(model, Cart, "Blacksmith-Cart-Lv01-BaseColor", "V2_Wood");
                var socket = Node(cw, "CargoSocket");
                var left = a.position.x < b.position.x ? a : b;
                var right = left == a ? b : a;
                a.name += "_Raw"; b.name += "_Raw"; socket.name += "_Raw";
                Empty(r, "LeftHandHandle", left.position);
                Empty(r, "RightHandHandle", right.position);
                Empty(r, "CargoSocket", socket.position);
                if (Mathf.Abs(right.position.x - left.position.x - .744f) > .002f ||
                    Mathf.Abs(left.position.y - .723f) > .002f ||
                    Mathf.Abs(left.position.z - 1.07f) > .002f)
                    throw new InvalidOperationException("Unexpected V2 scale or axis.");
                var w1 = Node(cw, "WheelLeft");
                var w2 = Node(cw, "WheelRight");
                foreach (var w in new[]{w1,w2})
                {
                    string id = w.position.x < 0f ? "WheelLeft" : "WheelRight";
                    w.name = id + "_Mesh";
                    w.SetParent(Empty(r, id, w.position), true);
                }
                var sw = Empty(r, "RiderMount", Vector3.zero);
                var smith = CopyModel(Smith, sw);
                var so = Node(sw, "SmithOrigin");
                var sh = Node(sw, "SmithHeight");
                Align(sw, so, Node(sw, "SmithForward"), sh.position - so.position,
                      Vector3.Distance(so.position, sh.position), 1.90f, riderPosition);
                Paint(smith, Smith, "Blacksmith-BaseColor", "V2_Smith");
                var anim = smith.GetComponent<Animator>();
                if (!anim) anim = smith.AddComponent<Animator>();
                anim.applyRootMotion = false;
                anim.runtimeAnimatorController = null;
                var driver = root.AddComponent<CartV2DistanceDriver>();
                driver.rider = anim;
                driver.riderOrigin = so;
                driver.idle = Clip("CartIdle");
                driver.run = Clip("CartRun");
                if (Mathf.Abs(driver.run.length - .5f) > .02f || Mathf.Abs(driver.idle.length - 2f) > .02f)
                    throw new InvalidOperationException("Unexpected V2 clip duration.");
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Output);
                if (!saved) throw new InvalidOperationException("Could not save " + Output);
                AssetDatabase.SaveAssets();
                Debug.Log("Cart V2 visual is ready for level slot 0: " + Output, saved);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
