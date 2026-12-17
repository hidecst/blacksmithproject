using System.IO;
using BlacksmithDream.MiningV2;
using BlacksmithDream.Player;
using BlacksmithDream.UI;
using BlacksmithDream.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BlacksmithDream.EditorTools
{
    /// <summary>
    /// Builds the reusable Casual Fantasy UI system per UI-Art-Guide.md, LevelUp-UI.md, and Figma designs:
    /// - Dynamic Noto Sans KR TextMeshPro SDF FontAsset + 5 reusable TMP outline material presets
    /// - Crisp 9-slice rounded-rect sprites (R8/R12/R16/R24)
    /// - 3 reusable 3D-lipped FantasyButton prefabs (Primary Green / Secondary Blue / Confirm Gold)
    /// - HUD (Level/EXP/MAX + Gold), Level-Up Popup, Mercenary Sponsor/Reveal/Result Modals, Expedition Widget
    /// </summary>
    public static class FantasyUiBuilder
    {
        private const string RootDir = "Assets/BlacksmithDream";
        private const string FontsDir = RootDir + "/Fonts";
        private const string UiSpritesDir = RootDir + "/Sprites/UI";
        private const string MiningHitFxSpritesDir = UiSpritesDir + "/MiningHitFX";
        private const string UiMaterialsDir = RootDir + "/Materials/UI/Text";
        private const string UiPrefabsDir = RootDir + "/Prefabs/UI";
        private const string ResourcesDir = RootDir + "/Resources";

        private const string NotoBoldTtfPath = FontsDir + "/NotoSansKR-Bold.ttf";
        private const string NotoBlackTtfPath = FontsDir + "/NotoSansKR-Black.ttf";
        public const string NotoBoldSdfPath = FontsDir + "/NotoSansKR_Bold_SDF.asset";
        public const string PaletteAssetPath = ResourcesDir + "/UiStylePalette.asset";

        public const string MatLargeLightPath = UiMaterialsDir + "/TMP_Outline_Large_Light.mat";
        public const string MatMediumLightPath = UiMaterialsDir + "/TMP_Outline_Medium_Light.mat";
        public const string MatSmallLightPath = UiMaterialsDir + "/TMP_Outline_Small_Light.mat";
        public const string MatMediumDarkPath = UiMaterialsDir + "/TMP_Outline_Medium_Dark.mat";
        public const string MatConfirmDarkPath = UiMaterialsDir + "/TMP_Outline_Confirm_Dark.mat";

        public const string BtnPrimaryGreenPath = UiPrefabsDir + "/Btn_Primary_Green.prefab";
        public const string BtnSecondaryBluePath = UiPrefabsDir + "/Btn_Secondary_Blue.prefab";
        public const string BtnConfirmGoldPath = UiPrefabsDir + "/Btn_Confirm_Gold.prefab";

        // Pre-populated glyph set so every UI string renders immediately without waiting for first-frame atlas generation
        private const string PreloadCharacters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~·→★" +
            "대장장이의꿈레벨업최대골드광산포지대장간판매소장비상점용병사무소보통용병단" +
            "원정성공률필요철제상자개후원하기닫기확인중결과대기재정비초획득실패소박중박대박" +
            "광석주머니자동채굴채광생산판매가능테스트초기화달성파티목록발판구리은금미스릴" +
            "업그레이드간격보유량광물확률비용부족도달해금현재다음수용량기본고정";

        public static UiStylePalette CreateOrUpdateUiStylePalette()
        {
            Directory.CreateDirectory(FontsDir);
            Directory.CreateDirectory(UiSpritesDir);
            Directory.CreateDirectory(UiMaterialsDir);
            Directory.CreateDirectory(UiPrefabsDir);
            Directory.CreateDirectory(ResourcesDir);

            // 1. Create/Load Noto Sans KR Dynamic SDF TMP_FontAsset
            TMP_FontAsset fontBold = CreateOrLoadTmpFontAsset(NotoBoldTtfPath, NotoBoldSdfPath);

            // 2. Create 5 Reusable TMP Outline Material Presets (all sharing fontBold's SDF atlas!)
            Material baseMat = fontBold != null ? fontBold.material : null;
            Material matLargeLight = CreateOrUpdateTmpOutlineMaterial(
                MatLargeLightPath, baseMat,
                outlineColor: Hex("#101C32"), outlineWidth: 0.25f, faceDilate: 0.13f,
                useUnderlay: true, underlayColor: Hex("#0A1829", 0.65f), underlayOffsetY: -0.60f, underlayDilate: 0.15f, underlaySoftness: 0.20f);

            Material matMediumLight = CreateOrUpdateTmpOutlineMaterial(
                MatMediumLightPath, baseMat,
                outlineColor: Hex("#101C32"), outlineWidth: 0.20f, faceDilate: 0.10f,
                useUnderlay: true, underlayColor: Hex("#0A1829", 0.55f), underlayOffsetY: -0.45f, underlayDilate: 0.10f, underlaySoftness: 0.18f);

            Material matSmallLight = CreateOrUpdateTmpOutlineMaterial(
                MatSmallLightPath, baseMat,
                outlineColor: Hex("#101C32"), outlineWidth: 0.14f, faceDilate: 0.05f,
                useUnderlay: true, underlayColor: Hex("#0A1829", 0.42f), underlayOffsetY: -0.35f, underlayDilate: 0.06f, underlaySoftness: 0.15f);

            Material matMediumDark = CreateOrUpdateTmpOutlineMaterial(
                MatMediumDarkPath, baseMat,
                outlineColor: Hex("#FFF4D9"), outlineWidth: 0.13f, faceDilate: 0.11f,
                useUnderlay: false, underlayColor: Color.clear, underlayOffsetY: 0f, underlayDilate: 0f, underlaySoftness: 0f);

            Material matConfirmDark = CreateOrUpdateTmpOutlineMaterial(
                MatConfirmDarkPath, baseMat,
                outlineColor: Hex("#FFEDB4"), outlineWidth: 0.14f, faceDilate: 0.15f,
                useUnderlay: true, underlayColor: Hex("#805019", 0.55f), underlayOffsetY: -0.45f, underlayDilate: 0.08f, underlaySoftness: 0.18f);

            // 3. Create 4 crisp 9-slice rounded sprites
            Sprite r24 = CreateOrLoadRoundedSprite("UI_Rounded_R24.png", 128, 24, 30);
            Sprite r16 = CreateOrLoadRoundedSprite("UI_Rounded_R16.png", 96, 16, 22);
            Sprite r12 = CreateOrLoadRoundedSprite("UI_Rounded_R12.png", 96, 12, 16);
            Sprite r8 = CreateOrLoadRoundedSprite("UI_Rounded_R8.png", 64, 8, 12);

            // 4. Create 3 Reusable 3D-Lipped Common Button Prefabs
            GameObject btnGreen = CreateOrUpdateButtonPrefab(
                BtnPrimaryGreenPath, "Btn_Primary_Green", new Vector2(258f, 78f),
                outerBorderColor: Hex("#09192C"), lipColor: Hex("#23542D"),
                faceBorderColor: Hex("#BDF28A"), faceTopColor: Hex("#6DDD54"), faceBottomColor: Hex("#329E36"),
                labelDefault: "후원하기", textColor: Color.white, fontSize: 32f,
                fontBold, matMediumLight, r16, r12);

            GameObject btnBlue = CreateOrUpdateButtonPrefab(
                BtnSecondaryBluePath, "Btn_Secondary_Blue", new Vector2(258f, 78f),
                outerBorderColor: Hex("#09192C"), lipColor: Hex("#1E365A"),
                faceBorderColor: Hex("#C2DBF4"), faceTopColor: Hex("#83A8CE"), faceBottomColor: Hex("#40648D"),
                labelDefault: "닫기", textColor: Color.white, fontSize: 32f,
                fontBold, matMediumLight, r16, r12);

            GameObject btnGold = CreateOrUpdateButtonPrefab(
                BtnConfirmGoldPath, "Btn_Confirm_Gold", new Vector2(530f, 78f),
                outerBorderColor: Hex("#09192C"), lipColor: Hex("#805019"),
                faceBorderColor: Hex("#FFF1AD"), faceTopColor: Hex("#FFD968"), faceBottomColor: Hex("#E9A335"),
                labelDefault: "확인", textColor: Hex("#402509"), fontSize: 32f,
                fontBold, matConfirmDark, r16, r12);

            // 5. Save UiStylePalette ScriptableObject
            var palette = AssetDatabase.LoadAssetAtPath<UiStylePalette>(PaletteAssetPath);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<UiStylePalette>();
                AssetDatabase.CreateAsset(palette, PaletteAssetPath);
            }

            palette.fontBold = fontBold;
            palette.fontBlack = fontBold;
            palette.tmpOutlineLargeLight = matLargeLight;
            palette.tmpOutlineMediumLight = matMediumLight;
            palette.tmpOutlineSmallLight = matSmallLight;
            palette.tmpOutlineMediumDark = matMediumDark;
            palette.tmpOutlineConfirmDark = matConfirmDark;
            palette.rounded24Sprite = r24;
            palette.rounded16Sprite = r16;
            palette.rounded12Sprite = r12;
            palette.rounded8Sprite = r8;
            palette.primaryGreenButtonPrefab = btnGreen;
            palette.secondaryBlueButtonPrefab = btnBlue;
            palette.confirmGoldButtonPrefab = btnGold;

            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
            return palette;
        }

        private static TMP_FontAsset CreateOrLoadTmpFontAsset(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null)
            {
                existing.TryAddCharacters(PreloadCharacters);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning($"[FantasyUiBuilder] Font not found at {ttfPath}; falling back to TMP default.");
                return TMP_Settings.defaultFontAsset;
            }

            var tmpFont = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 64,
                atlasPadding: 9,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 2048,
                atlasHeight: 2048,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            tmpFont.name = Path.GetFileNameWithoutExtension(assetPath);
            tmpFont.TryAddCharacters(PreloadCharacters);

            if (File.Exists(assetPath))
                AssetDatabase.DeleteAsset(assetPath);

            AssetDatabase.CreateAsset(tmpFont, assetPath);

            if (tmpFont.material != null)
            {
                tmpFont.material.name = tmpFont.name + " Material";
                AssetDatabase.AddObjectToAsset(tmpFont.material, tmpFont);
            }

            if (tmpFont.atlasTextures != null)
            {
                for (int i = 0; i < tmpFont.atlasTextures.Length; i++)
                {
                    var atlas = tmpFont.atlasTextures[i];
                    if (atlas != null)
                    {
                        atlas.name = $"{tmpFont.name} Atlas {i}";
                        AssetDatabase.AddObjectToAsset(atlas, tmpFont);
                    }
                }
            }

            EditorUtility.SetDirty(tmpFont);
            AssetDatabase.SaveAssets();
            return tmpFont;
        }

        private static Material CreateOrUpdateTmpOutlineMaterial(
            string matPath,
            Material baseFontMaterial,
            Color outlineColor,
            float outlineWidth,
            float faceDilate,
            bool useUnderlay,
            Color underlayColor,
            float underlayOffsetY,
            float underlayDilate,
            float underlaySoftness)
        {
            if (baseFontMaterial == null)
                return null;

            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Material mat = existing != null ? existing : new Material(baseFontMaterial);
            mat.shader = baseFontMaterial.shader;
            mat.CopyPropertiesFromMaterial(baseFontMaterial);

            mat.EnableKeyword("OUTLINE_ON");
            mat.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
            mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.04f);

            if (useUnderlay)
            {
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, underlayColor);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, underlayOffsetY);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, underlayDilate);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, underlaySoftness);
            }
            else
            {
                mat.DisableKeyword("UNDERLAY_ON");
            }

            if (existing == null)
                AssetDatabase.CreateAsset(mat, matPath);
            else
                EditorUtility.SetDirty(mat);

            return mat;
        }

        private static Sprite CreateOrLoadRoundedSprite(string fileName, int size, int cornerRadius, int sliceBorder)
        {
            string assetPath = $"{UiSpritesDir}/{fileName}";
            if (!File.Exists(assetPath))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float half = (size - 1) * 0.5f;
                float r = cornerRadius;
                float bx = half - r;
                float by = half - r;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = Mathf.Abs(x - half) - bx;
                        float py = Mathf.Abs(y - half) - by;
                        float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                        float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                        float sdf = outDist + inDist - r;
                        float alpha = Mathf.Clamp01(0.5f - sdf);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f)) { importer.spritePixelsPerUnit = 100f; dirty = true; }
                Vector4 desiredBorder = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
                if (importer.spriteBorder != desiredBorder) { importer.spriteBorder = desiredBorder; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        /// <summary>
        /// Imports or reconfigures a transparent PNG as a Sprite (2D and UI), Single, Full Rect, Alpha Is Transparency.
        /// </summary>
        public static Sprite LoadOrConfigureFullRectSprite(string assetPath, float pixelsPerUnit = 100f)
        {
            if (string.IsNullOrEmpty(assetPath))
                return null;

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)) { importer.spritePixelsPerUnit = pixelsPerUnit; dirty = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    dirty = true;
                }

                if (dirty)
                    importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static GameObject CreateOrUpdateButtonPrefab(
            string prefabPath,
            string name,
            Vector2 defaultSize,
            Color outerBorderColor,
            Color lipColor,
            Color faceBorderColor,
            Color faceTopColor,
            Color faceBottomColor,
            string labelDefault,
            Color textColor,
            float fontSize,
            TMP_FontAsset font,
            Material outlineMat,
            Sprite outerSprite,
            Sprite innerSprite)
        {
            var root = new GameObject(name);
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.sizeDelta = defaultSize;

            // Outer dark border (#09192C)
            var outerImg = root.AddComponent<Image>();
            outerImg.sprite = outerSprite;
            outerImg.type = Image.Type.Sliced;
            outerImg.color = outerBorderColor;
            outerImg.raycastTarget = true;

            var canvasGroup = root.AddComponent<CanvasGroup>();
            var btn = root.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = outerImg;

            // 3D Bottom Lip fill
            var lipImg = CreateSlicedImage("LipBase", rootRt, lipColor, innerSprite);
            StretchInset(lipImg.rectTransform, 4f, 4f, 4f, 4f);
            lipImg.raycastTarget = false;

            // Raised Top Face (inset 4px left/right/top, 11px bottom to reveal chunky 3D lip!)
            var faceBorder = CreateSlicedImage("FaceSurface", rootRt, faceBorderColor, innerSprite);
            StretchInset(faceBorder.rectTransform, 4f, 11f, 4f, 4f);
            faceBorder.raycastTarget = false;

            var faceFill = CreateSlicedImage("FaceGradient", faceBorder.rectTransform, Color.white, innerSprite);
            StretchInset(faceFill.rectTransform, 3f, 3f, 3f, 3f);
            faceFill.raycastTarget = false;
            var grad = faceFill.gameObject.AddComponent<UiVerticalGradient>();
            grad.SetGradient(faceTopColor, faceBottomColor);

            var label = CreateTmpText("Label", faceBorder.rectTransform, labelDefault, fontSize, TextAlignmentOptions.Center, textColor, font, outlineMat);
            StretchInset(label.rectTransform, 8f, 2f, 8f, 0f);

            var fantasyBtn = root.AddComponent<FantasyButton>();
            SetPrivateField(fantasyBtn, "button", btn);
            SetPrivateField(fantasyBtn, "faceRect", faceBorder.rectTransform);
            SetPrivateField(fantasyBtn, "labelText", label);
            SetPrivateField(fantasyBtn, "canvasGroup", canvasGroup);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        /// <summary>
        /// Builds the entire GameHUDCanvas (720x1280 portrait) matching Figma 12:42 & 18:214.
        /// </summary>
        public static void BuildFullFantasyUiCanvas(
            UiStylePalette palette,
            BlacksmithController blacksmith,
            MineStation mine,
            ForgeStation forge,
            ShopStation shop,
            MercenaryOfficeStation mercenary,
            Sprite whiteRectSprite,
            Sprite circleSprite)
        {
            var canvasGo = new GameObject("GameHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720f, 1280f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRect = canvasGo.GetComponent<RectTransform>();

            // 1. TOP-LEFT: Mine Level Badge + Bag & Crate Inventory Panel (444x93 at left=24, top=-31)
            // Blacksmith character Level & EXP HUD removed per 2026-12-14 GEMINI_HANDOFF.md
            var hudBoxOuter = CreateSlicedImage("TopLeft_MineHud", canvasRect, Hex("#071729"), palette.rounded16Sprite);
            SetTopLeftRect(hudBoxOuter.rectTransform, new Vector2(24f, -31f), new Vector2(444f, 93f));
            hudBoxOuter.raycastTarget = false;

            var hudBoxFill = CreateSlicedImage("BgGradient", hudBoxOuter.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(hudBoxFill.rectTransform, 4f, 4f, 4f, 4f);
            hudBoxFill.raycastTarget = false;
            hudBoxFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#244973"), Hex("#102640"));

            // Mine Level Badge (90x81)
            var badgeBorder = CreateSlicedImage("MineLevelBadge", hudBoxOuter.rectTransform, Hex("#9BDEFF"), palette.rounded12Sprite);
            badgeBorder.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            badgeBorder.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            badgeBorder.rectTransform.pivot = new Vector2(0f, 0.5f);
            badgeBorder.rectTransform.anchoredPosition = new Vector2(6f, 0f);
            badgeBorder.rectTransform.sizeDelta = new Vector2(90f, 81f);
            badgeBorder.raycastTarget = false;

            var badgeFill = CreateSlicedImage("BadgeFill", badgeBorder.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(badgeFill.rectTransform, 3f, 3f, 3f, 3f);
            badgeFill.raycastTarget = false;
            var badgeGrad = badgeFill.gameObject.AddComponent<UiVerticalGradient>();
            badgeGrad.SetGradient(Hex("#4BA7F0"), Hex("#1866BC"));

            var mineTag = CreateTmpText("MineTag", badgeBorder.rectTransform, "광산", 18f, TextAlignmentOptions.Center, Hex("#E6F4FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            mineTag.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            mineTag.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            mineTag.rectTransform.offsetMin = Vector2.zero;
            mineTag.rectTransform.offsetMax = Vector2.zero;

            var mineLevelNumText = CreateTmpText("MineLevelNumber", badgeBorder.rectTransform, "Lv.1", 26f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineMediumLight);
            mineLevelNumText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            mineLevelNumText.rectTransform.anchorMax = new Vector2(1f, 0.60f);
            mineLevelNumText.rectTransform.offsetMin = Vector2.zero;
            mineLevelNumText.rectTransform.offsetMax = Vector2.zero;

            // Right side of Top-Left panel: Ore Bag & Equipment Crate counters
            var oreText = CreateTmpText("OreCountText", hudBoxOuter.rectTransform, "광석 주머니: 0 / 10", 22f, TextAlignmentOptions.MidlineLeft, Color.white, palette.fontBold, palette.tmpOutlineSmallLight);
            oreText.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            oreText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            oreText.rectTransform.offsetMin = new Vector2(108f, 0f);
            oreText.rectTransform.offsetMax = new Vector2(-12f, -2f);

            var crateText = CreateTmpText("CrateCountText", hudBoxOuter.rectTransform, "장비 상자: 0 / 10", 22f, TextAlignmentOptions.MidlineLeft, Hex("#E6F2FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            crateText.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            crateText.rectTransform.anchorMax = new Vector2(1f, 0.50f);
            crateText.rectTransform.offsetMin = new Vector2(108f, 2f);
            crateText.rectTransform.offsetMax = new Vector2(-12f, 0f);

            // 2. TOP-RIGHT: Gold Panel (Figma 18:266 — 208x93 at right=-24, top=-31)
            var goldOuter = CreateSlicedImage("TopRight_GoldPanel", canvasRect, Hex("#071729"), palette.rounded16Sprite);
            goldOuter.rectTransform.anchorMin = new Vector2(1f, 1f);
            goldOuter.rectTransform.anchorMax = new Vector2(1f, 1f);
            goldOuter.rectTransform.pivot = new Vector2(1f, 1f);
            goldOuter.rectTransform.anchoredPosition = new Vector2(-24f, -31f);
            goldOuter.rectTransform.sizeDelta = new Vector2(208f, 93f);
            goldOuter.raycastTarget = false;

            var goldFill = CreateSlicedImage("GoldGradient", goldOuter.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(goldFill.rectTransform, 4f, 4f, 4f, 4f);
            goldFill.raycastTarget = false;
            goldFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#24456B"), Hex("#102640"));

            var goldTitle = CreateTmpText("GoldTitle", goldOuter.rectTransform, "골드", 20f, TextAlignmentOptions.Center, Hex("#E7F0FB"), palette.fontBold, palette.tmpOutlineSmallLight);
            goldTitle.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            goldTitle.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            goldTitle.rectTransform.offsetMin = Vector2.zero;
            goldTitle.rectTransform.offsetMax = Vector2.zero;

            var goldAmountText = CreateTmpText("GoldAmountText", goldOuter.rectTransform, "0 G", 32f, TextAlignmentOptions.Center, Hex("#FFD76C"), palette.fontBold, palette.tmpOutlineMediumLight);
            goldAmountText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            goldAmountText.rectTransform.anchorMax = new Vector2(1f, 0.62f);
            goldAmountText.rectTransform.offsetMin = new Vector2(6f, 0f);
            goldAmountText.rectTransform.offsetMax = new Vector2(-6f, 0f);

            // 3. COMPACT LIVE HINT STRIP (single sleek 42px strip below Top HUD at y=-134)
            var statusOuter = CreateSlicedImage("TopCenter_StatusStrip", canvasRect, Hex("#071729"), palette.rounded12Sprite);
            statusOuter.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            statusOuter.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            statusOuter.rectTransform.pivot = new Vector2(0.5f, 1f);
            statusOuter.rectTransform.anchoredPosition = new Vector2(0f, -134f);
            statusOuter.rectTransform.sizeDelta = new Vector2(672f, 42f);
            statusOuter.raycastTarget = false;

            var statusBg = CreateSlicedImage("StatusBg", statusOuter.rectTransform, new Color(0.08f, 0.17f, 0.28f, 0.86f), palette.rounded8Sprite);
            StretchInset(statusBg.rectTransform, 3f, 3f, 3f, 3f);
            statusBg.raycastTarget = false;

            var goalText = CreateTmpText("GoalStatusText", statusBg.rectTransform, "광산 Lv.1 (1.00초) · 채광(12시) → 대장간(9시) → 판매/후원", 17f, TextAlignmentOptions.Center, Hex("#FFE5A6"), palette.fontBold, palette.tmpOutlineSmallLight);
            StretchInset(goalText.rectTransform, 12f, 0f, 12f, 0f);

            // 4. FORGE & SHOP WORLD-TRACKED PROGRESS BARS
            var forgeBarBg = CreateSlicedImage("ForgeProgressBar", canvasRect, Hex("#071729"), palette.rounded8Sprite);
            SetCenterRect(forgeBarBg.rectTransform, Vector2.zero, new Vector2(150f, 24f));
            var forgeBarFill = CreateUiSimpleImage("Fill", forgeBarBg.rectTransform, Hex("#FF9E2C"), whiteRectSprite);
            StretchInset(forgeBarFill.rectTransform, 3f, 3f, 3f, 3f);
            forgeBarFill.type = Image.Type.Filled;
            forgeBarFill.fillMethod = Image.FillMethod.Horizontal;
            forgeBarFill.fillAmount = 0f;

            var forgeBarCtrl = canvasGo.AddComponent<ForgeProgressBarUI>();
            SetPrivateField(forgeBarCtrl, "forgeStation", forge);
            SetPrivateField(forgeBarCtrl, "canvasRect", canvasRect);
            SetPrivateField(forgeBarCtrl, "barRoot", forgeBarBg.rectTransform);
            SetPrivateField(forgeBarCtrl, "fillImage", forgeBarFill);

            var shopBarBg = CreateSlicedImage("ShopProgressBar", canvasRect, Hex("#071729"), palette.rounded8Sprite);
            SetCenterRect(shopBarBg.rectTransform, Vector2.zero, new Vector2(140f, 22f));
            var shopBarFill = CreateUiSimpleImage("Fill", shopBarBg.rectTransform, Hex("#FFD76C"), whiteRectSprite);
            StretchInset(shopBarFill.rectTransform, 3f, 3f, 3f, 3f);
            shopBarFill.type = Image.Type.Filled;
            shopBarFill.fillMethod = Image.FillMethod.Horizontal;
            shopBarFill.fillAmount = 0f;

            var shopBarCtrl = canvasGo.AddComponent<ShopProgressBarUI>();
            SetPrivateField(shopBarCtrl, "shopStation", shop);
            SetPrivateField(shopBarCtrl, "canvasRect", canvasRect);
            SetPrivateField(shopBarCtrl, "barRoot", shopBarBg.rectTransform);
            SetPrivateField(shopBarCtrl, "fillImage", shopBarFill);

            // 5. FLOATING DRAG JOYSTICK
            var joyRoot = CreateEmptyRect("DragJoystick", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, 124f));
            var joyGroup = joyRoot.gameObject.AddComponent<CanvasGroup>();
            joyGroup.blocksRaycasts = false;
            joyGroup.interactable = false;

            var joyRing = CreateUiSimpleImage("Ring", joyRoot, new Color(1f, 1f, 1f, 0.24f), circleSprite);
            SetCenterRect(joyRing.rectTransform, Vector2.zero, new Vector2(124f, 124f));
            joyRing.raycastTarget = false;
            var joyKnob = CreateUiSimpleImage("Knob", joyRing.rectTransform, new Color(1f, 0.94f, 0.72f, 0.78f), circleSprite);
            SetCenterRect(joyKnob.rectTransform, Vector2.zero, new Vector2(52f, 52f));
            joyKnob.raycastTarget = false;

            var joyCtrl = canvasGo.AddComponent<DragJoystickUI>();
            SetPrivateField(joyCtrl, "blacksmith", blacksmith);
            SetPrivateField(joyCtrl, "canvasRect", canvasRect);
            SetPrivateField(joyCtrl, "ringTransform", joyRing.rectTransform);
            SetPrivateField(joyCtrl, "knobTransform", joyKnob.rectTransform);
            SetPrivateField(joyCtrl, "canvasGroup", joyGroup);

            // 6. BOTTOM-LEFT QA RESET BUTTON (matching Fantasy Secondary Blue style, compact)
            var resetBtnInst = InstantiateFantasyButton(palette.secondaryBlueButtonPrefab, canvasRect, "ResetTestButton", "테스트 초기화", 18f);
            var resetRt = resetBtnInst.GetComponent<RectTransform>();
            resetRt.anchorMin = Vector2.zero;
            resetRt.anchorMax = Vector2.zero;
            resetRt.pivot = Vector2.zero;
            resetRt.anchoredPosition = new Vector2(24f, 35f);
            resetRt.sizeDelta = new Vector2(150f, 52f);

            // 7. BOTTOM-RIGHT EXPEDITION HUD WIDGET (Figma 12:133 — 207x86 navy pill)
            BuildExpeditionHudWidget(canvasGo, canvasRect, mercenary, palette);

            // 7b. BOTTOM-RIGHT CAMERA ZOOM SCROLL/SLIDER WIDGET (100% max = 1.0x down to 20% = 5.0x zoom-out)
            BuildCameraZoomWidget(canvasRect, palette, circleSprite);

            // 7c. MINING HIT FX LAYER (non-raycasting Screen Space FX layer below modals: Mine bubble + Cart +1~+4 badge)
            var hitFxLayer = CreateEmptyRect("MiningHitFxLayer", canvasRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var hitFxLabelGo = new GameObject("MiningHitLabel");
            hitFxLabelGo.transform.SetParent(hitFxLayer, false);
            var hitFxLabelRt = hitFxLabelGo.AddComponent<RectTransform>();
            hitFxLabelRt.anchorMin = new Vector2(0.5f, 0.5f);
            hitFxLabelRt.anchorMax = new Vector2(0.5f, 0.5f);
            hitFxLabelRt.pivot = new Vector2(0.5f, 0.5f);
            hitFxLabelRt.sizeDelta = new Vector2(80f, 46f);
            var hitFxLabelImg = hitFxLabelGo.AddComponent<Image>();
            hitFxLabelImg.raycastTarget = false;
            hitFxLabelImg.enabled = false;

            var cartGainLabelGo = new GameObject("MiningCartGainLabel");
            cartGainLabelGo.transform.SetParent(hitFxLayer, false);
            var cartGainLabelRt = cartGainLabelGo.AddComponent<RectTransform>();
            cartGainLabelRt.anchorMin = new Vector2(0.5f, 0.5f);
            cartGainLabelRt.anchorMax = new Vector2(0.5f, 0.5f);
            cartGainLabelRt.pivot = new Vector2(0.5f, 0.5f);
            cartGainLabelRt.sizeDelta = new Vector2(64f, 44f);
            var cartGainLabelImg = cartGainLabelGo.AddComponent<Image>();
            cartGainLabelImg.raycastTarget = false;
            cartGainLabelImg.enabled = false;

            var hitSprite = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Hit_Bubble.png");
            var goodSprite = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Good_Bubble.png");
            var greatSprite = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Great_Bubble.png");
            var perfectSprite = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Perfect_Bubble.png");

            var cartPlus1 = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Cart_Plus1.png");
            var cartPlus2 = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Cart_Plus2.png");
            var cartPlus3 = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Cart_Plus3.png");
            var cartPlus4 = LoadOrConfigureFullRectSprite(MiningHitFxSpritesDir + "/Mining_Cart_Plus4.png");

            var miningHitFx = hitFxLayer.gameObject.AddComponent<MiningHitFeedback>();
            SetPrivateField(miningHitFx, "label", hitFxLabelImg);
            SetPrivateField(miningHitFx, "canvas", canvas);
            SetPrivateField(miningHitFx, "worldCamera", Camera.main);
            SetPrivateField(miningHitFx, "hit", hitSprite);
            SetPrivateField(miningHitFx, "good", goodSprite);
            SetPrivateField(miningHitFx, "great", greatSprite);
            SetPrivateField(miningHitFx, "perfect", perfectSprite);
            SetPrivateField(miningHitFx, "cartLabel", cartGainLabelImg);
            SetPrivateField(miningHitFx, "cartPlusOne", cartPlus1);
            SetPrivateField(miningHitFx, "cartPlusTwo", cartPlus2);
            SetPrivateField(miningHitFx, "cartPlusThree", cartPlus3);
            SetPrivateField(miningHitFx, "cartPlusFour", cartPlus4);
            SetPrivateField(miningHitFx, "cartHeight", 44f);
            SetPrivateField(miningHitFx, "baseHeight", 46f);
            SetPrivateField(miningHitFx, "duration", 0.46f);
            SetPrivateField(miningHitFx, "rise", 34f);

            if (mine != null)
                SetPrivateField(mine, "miningHitFeedback", miningHitFx);

            // 8. FULLSCREEN MERCENARY OFFICE MODAL UI (Figma 12:85 / 12:198 / 12:228..347)
            BuildMercenaryOfficeModalUi(canvasGo, canvasRect, mercenary, palette, whiteRectSprite);

            // 9. FULLSCREEN MINE UPGRADE POPUP MODAL (2026-12-14 MineLevel system)
            BuildMineUpgradePopupUi(canvasGo, canvasRect, palette, whiteRectSprite);

            // 10. WIRE HUD CONTROLLER
            var hud = canvasGo.AddComponent<GameHudController>();
            SetPrivateField(hud, "mineLevelNumberText", mineLevelNumText);
            SetPrivateField(hud, "mineBadgeBorderImage", badgeBorder);
            SetPrivateField(hud, "mineBadgeGradient", badgeGrad);
            SetPrivateField(hud, "oreCountText", oreText);
            SetPrivateField(hud, "crateCountText", crateText);
            SetPrivateField(hud, "goldPanelRect", goldOuter.rectTransform);
            SetPrivateField(hud, "goldAmountText", goldAmountText);
            SetPrivateField(hud, "goalStatusText", goalText);
            SetPrivateField(hud, "goalBannerBg", statusBg);
            SetPrivateField(hud, "resetTestButton", resetBtnInst.Button);
            SetPrivateField(hud, "mineStation", mine);
            SetPrivateField(hud, "forgeStation", forge);

            // 11. P3 CONTINUOUS SALE FEEDBACK CONTROLLER (pooled crate throws, HUD coin absorption & visit total popup)
            var saleFx = canvasGo.AddComponent<SaleFeedbackController>();
            SetPrivateField(saleFx, "shopStation", shop);
            SetPrivateField(saleFx, "hudController", hud);
            SetPrivateField(saleFx, "hudCanvas", canvas);
            SetPrivateField(saleFx, "hudCanvasRect", canvasRect);
            SetPrivateField(saleFx, "coinCircleSprite", circleSprite);
        }

        private static void BuildExpeditionHudWidget(
            GameObject canvasGo,
            RectTransform canvasRect,
            MercenaryOfficeStation mercenary,
            UiStylePalette palette)
        {
            var widgetOuter = CreateSlicedImage("BottomRight_ExpeditionWidget", canvasRect, Hex("#071729"), palette.rounded12Sprite);
            widgetOuter.rectTransform.anchorMin = new Vector2(1f, 0f);
            widgetOuter.rectTransform.anchorMax = new Vector2(1f, 0f);
            widgetOuter.rectTransform.pivot = new Vector2(1f, 0f);
            widgetOuter.rectTransform.anchoredPosition = new Vector2(-24f, 35f);
            widgetOuter.rectTransform.sizeDelta = new Vector2(207f, 86f);
            widgetOuter.raycastTarget = false;

            var widgetBg = CreateSlicedImage("BgGradient", widgetOuter.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(widgetBg.rectTransform, 4f, 4f, 4f, 4f);
            widgetBg.raycastTarget = false;
            widgetBg.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#254C7A"), Hex("#142D49"));

            var statusLabel = CreateTmpText("StatusLabel", widgetOuter.rectTransform, "0.0 / 5초", 23f, TextAlignmentOptions.Center, Hex("#FFE5A6"), palette.fontBold, palette.tmpOutlineSmallLight);
            statusLabel.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            statusLabel.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            statusLabel.rectTransform.offsetMin = new Vector2(10f, 0f);
            statusLabel.rectTransform.offsetMax = new Vector2(-10f, 0f);

            var trackBg = CreateSlicedImage("Track", widgetOuter.rectTransform, Hex("#0B1B32"), palette.rounded8Sprite);
            trackBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            trackBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            trackBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            trackBg.rectTransform.offsetMin = new Vector2(16f, 18f);
            trackBg.rectTransform.offsetMax = new Vector2(-16f, 32f);
            trackBg.raycastTarget = false;

            var fillImg = CreateSlicedImage("Progress", trackBg.rectTransform, Color.white, palette.rounded8Sprite);
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            fillImg.rectTransform.offsetMin = Vector2.zero;
            fillImg.rectTransform.offsetMax = Vector2.zero;
            fillImg.raycastTarget = false;
            var fillGrad = fillImg.gameObject.AddComponent<UiVerticalGradient>();
            fillGrad.SetGradient(Hex("#FFE577"), Hex("#E5A129"));

            widgetOuter.gameObject.SetActive(false);

            var ctrl = canvasGo.AddComponent<ExpeditionHudWidget>();
            SetPrivateField(ctrl, "station", mercenary);
            SetPrivateField(ctrl, "widgetRoot", widgetOuter.gameObject);
            SetPrivateField(ctrl, "progressFillImage", fillImg);
            SetPrivateField(ctrl, "progressFillRect", fillImg.rectTransform);
            SetPrivateField(ctrl, "progressFillGradient", fillGrad);
            SetPrivateField(ctrl, "statusLabelText", statusLabel);
        }

        private static void BuildCameraZoomWidget(
            RectTransform canvasRect,
            UiStylePalette palette,
            Sprite circleSprite)
        {
            // Positioned cleanly above BottomRight_ExpeditionWidget (-24, 35, h=86) with zero overlap
            var panelOuter = CreateSlicedImage("BottomRight_CameraZoomWidget", canvasRect, Hex("#071729"), palette.rounded12Sprite);
            panelOuter.rectTransform.anchorMin = new Vector2(1f, 0f);
            panelOuter.rectTransform.anchorMax = new Vector2(1f, 0f);
            panelOuter.rectTransform.pivot = new Vector2(1f, 0f);
            panelOuter.rectTransform.anchoredPosition = new Vector2(-24f, 140f);
            panelOuter.rectTransform.sizeDelta = new Vector2(74f, 252f);
            panelOuter.raycastTarget = true;

            var panelBg = CreateSlicedImage("BgGradient", panelOuter.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(panelBg.rectTransform, 4f, 4f, 4f, 4f);
            panelBg.raycastTarget = false;
            panelBg.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#254C7A"), Hex("#142D49"));

            var percentText = CreateTmpText("ZoomPercentText", panelOuter.rectTransform, "100%", 18f, TextAlignmentOptions.Center, Hex("#FFE5A6"), palette.fontBold, palette.tmpOutlineSmallLight);
            percentText.rectTransform.anchorMin = new Vector2(0f, 1f);
            percentText.rectTransform.anchorMax = new Vector2(1f, 1f);
            percentText.rectTransform.pivot = new Vector2(0.5f, 1f);
            percentText.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            percentText.rectTransform.sizeDelta = new Vector2(-8f, 30f);

            var plusText = CreateTmpText("ZoomInLabel", panelOuter.rectTransform, "+", 20f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineSmallLight);
            plusText.rectTransform.anchorMin = new Vector2(0f, 1f);
            plusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            plusText.rectTransform.pivot = new Vector2(0.5f, 1f);
            plusText.rectTransform.anchoredPosition = new Vector2(0f, -38f);
            plusText.rectTransform.sizeDelta = new Vector2(-8f, 24f);

            var minusText = CreateTmpText("ZoomOutLabel", panelOuter.rectTransform, "-", 22f, TextAlignmentOptions.Center, Hex("#DCE8F8"), palette.fontBold, palette.tmpOutlineSmallLight);
            minusText.rectTransform.anchorMin = new Vector2(0f, 0f);
            minusText.rectTransform.anchorMax = new Vector2(1f, 0f);
            minusText.rectTransform.pivot = new Vector2(0.5f, 0f);
            minusText.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            minusText.rectTransform.sizeDelta = new Vector2(-8f, 24f);

            // Vertical Slider (BottomToTop: 20% = 5x zoom-out at bottom, 100% = 1x max magnification at top)
            var sliderGo = new GameObject("ZoomSlider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(panelOuter.transform, false);
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.anchorMin = Vector2.zero;
            sliderRt.anchorMax = Vector2.one;
            sliderRt.offsetMin = new Vector2(12f, 36f);
            sliderRt.offsetMax = new Vector2(-12f, -66f);

            var trackBg = CreateSlicedImage("Background", sliderRt, Hex("#0B1B32"), palette.rounded8Sprite);
            trackBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            trackBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            trackBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            trackBg.rectTransform.anchoredPosition = Vector2.zero;
            trackBg.rectTransform.sizeDelta = new Vector2(12f, 0f);
            trackBg.raycastTarget = true;

            var fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGo.transform.SetParent(sliderRt, false);
            var fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0.5f, 0f);
            fillAreaRt.anchorMax = new Vector2(0.5f, 1f);
            fillAreaRt.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRt.anchoredPosition = Vector2.zero;
            fillAreaRt.sizeDelta = new Vector2(8f, -4f);

            var fillImg = CreateSlicedImage("Fill", fillAreaRt, Color.white, palette.rounded8Sprite);
            fillImg.rectTransform.anchorMin = Vector2.zero;
            fillImg.rectTransform.anchorMax = Vector2.one;
            fillImg.rectTransform.offsetMin = Vector2.zero;
            fillImg.rectTransform.offsetMax = Vector2.zero;
            fillImg.raycastTarget = false;
            fillImg.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#FFE577"), Hex("#E5A129"));

            var handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGo.transform.SetParent(sliderRt, false);
            var handleAreaRt = handleAreaGo.GetComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(0f, 12f);
            handleAreaRt.offsetMax = new Vector2(0f, -12f);

            var handleBorder = CreateUiSimpleImage("Handle", handleAreaRt, Hex("#071729"), circleSprite);
            handleBorder.rectTransform.sizeDelta = new Vector2(30f, 30f);
            handleBorder.raycastTarget = true;

            var handleFill = CreateUiSimpleImage("HandleInner", handleBorder.rectTransform, Hex("#FFE577"), circleSprite);
            StretchInset(handleFill.rectTransform, 3f, 3f, 3f, 3f);
            handleFill.raycastTarget = false;

            var slider = sliderGo.GetComponent<Slider>();
            slider.direction = Slider.Direction.BottomToTop;
            slider.minValue = QuarterViewCameraFollow.MinZoomPercent;
            slider.maxValue = QuarterViewCameraFollow.MaxZoomPercent;
            slider.wholeNumbers = true;
            slider.value = QuarterViewCameraFollow.MaxZoomPercent;
            slider.fillRect = fillImg.rectTransform;
            slider.handleRect = handleBorder.rectTransform;
            slider.targetGraphic = handleBorder;

            var zoomWidget = panelOuter.gameObject.AddComponent<CameraZoomUiWidget>();
            var camFollow = Object.FindAnyObjectByType<QuarterViewCameraFollow>();
            SetPrivateField(zoomWidget, "cameraFollow", camFollow);
            SetPrivateField(zoomWidget, "zoomSlider", slider);
            SetPrivateField(zoomWidget, "percentText", percentText);
        }

        private static void BuildMercenaryOfficeModalUi(
            GameObject canvasGo,
            RectTransform canvasRect,
            MercenaryOfficeStation mercenary,
            UiStylePalette palette,
            Sprite whiteRectSprite)
        {
            // Fullscreen Dimmed Backdrop (#070E20, 66% opacity per UI-Art-Guide.md)
            var dimOverlay = CreateUiSimpleImage("MercenaryDimOverlay", canvasRect, Hex("#070E20", 0.66f), whiteRectSprite);
            StretchInset(dimOverlay.rectTransform, 0f, 0f, 0f, 0f);
            dimOverlay.raycastTarget = true;

            // --- 01. SPONSOR OFFER MODAL (Figma 12:85 — 612x558) ---
            var offerOuter = CreateFantasyBlueModal("OfferPanel", dimOverlay.rectTransform, new Vector2(612f, 558f), palette, out RectTransform offerContent);

            // Title Ribbon (564x88, #91D5FF border, #2E9AF1 -> #1F5EB1 gradient)
            var titleRibbonBorder = CreateSlicedImage("TitleRibbon", offerContent, Hex("#91D5FF"), palette.rounded16Sprite);
            SetTopCenterRect(titleRibbonBorder.rectTransform, new Vector2(0f, -14f), new Vector2(564f, 88f));
            titleRibbonBorder.raycastTarget = false;
            var titleRibbonFill = CreateSlicedImage("RibbonGradient", titleRibbonBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(titleRibbonFill.rectTransform, 4f, 4f, 4f, 4f);
            titleRibbonFill.raycastTarget = false;
            titleRibbonFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#2E9AF1"), Hex("#1F5EB1"));

            var partyTitle = CreateTmpText("PartyTitleText", titleRibbonBorder.rectTransform, "보통 용병단", 42f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineMediumLight);
            StretchInset(partyTitle.rectTransform, 12f, 0f, 12f, 0f);

            // Cream Info Row 1: 원정 성공률 | 90%
            var rateValue = CreateCreamInfoRow(offerContent, "Row_SuccessRate", "원정 성공률", "90%", Hex("#217740"), -136f, palette);

            // Cream Info Row 2: 필요 장비 상자 | 10 / 5
            var crateValue = CreateCreamInfoRow(offerContent, "Row_RequiredCrates", "필요 장비 상자", "0 / 5", Hex("#94541D"), -234f, palette);

            // Helper Note (Figma 12:95 + reward range)
            var helperNote = CreateTmpText("HelperNoteText", offerContent, "철제 장비 상자 5개 필요 · 성공 시 100~1,000 G", 22f, TextAlignmentOptions.Center, Hex("#E6F3FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            SetTopCenterRect(helperNote.rectTransform, new Vector2(0f, -334f), new Vector2(540f, 44f));

            // Reusable Buttons: [후원하기] (Primary Green) & [닫기] (Secondary Blue)
            var sponsorBtn = InstantiateFantasyButton(palette.primaryGreenButtonPrefab, offerContent, "SponsorButton", "후원하기", 32f);
            var sRt = sponsorBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(-137f, 34f);
            sRt.sizeDelta = new Vector2(258f, 78f);

            var closeBtn = InstantiateFantasyButton(palette.secondaryBlueButtonPrefab, offerContent, "CloseButton", "닫기", 32f);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(137f, 34f);
            cRt.sizeDelta = new Vector2(258f, 78f);

            // --- 04. 3s SHAKE REVEAL BLACK BOX (Figma 12:198 — 544x360, #090B10 fill, 5px #E5B04C gold border) ---
            var revealOuter = CreateSlicedImage("RevealBlackBox", dimOverlay.rectTransform, Hex("#E5B04C"), palette.rounded24Sprite);
            SetCenterRect(revealOuter.rectTransform, Vector2.zero, new Vector2(544f, 360f));
            revealOuter.raycastTarget = false;

            var revealInner = CreateSlicedImage("BlackFill", revealOuter.rectTransform, Hex("#090B10"), palette.rounded24Sprite);
            StretchInset(revealInner.rectTransform, 5f, 5f, 5f, 5f);
            revealInner.raycastTarget = false;

            // --- 05~08. CONFIRMED RESULT MODAL (Figma 12:228..12:347 — 612x500) ---
            var resultOuter = CreateSlicedImage("ResultModal", dimOverlay.rectTransform, Hex("#071020"), palette.rounded24Sprite);
            SetCenterRect(resultOuter.rectTransform, Vector2.zero, new Vector2(612f, 500f));
            resultOuter.raycastTarget = false;

            var resultOuterGrad = CreateSlicedImage("OuterGrad", resultOuter.rectTransform, Color.white, palette.rounded24Sprite);
            StretchInset(resultOuterGrad.rectTransform, 6f, 6f, 6f, 6f);
            resultOuterGrad.raycastTarget = false;
            resultOuterGrad.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#15233C"), Hex("#07101C"));

            var resultInnerBorder = CreateSlicedImage("TierInnerBorder", resultOuterGrad.rectTransform, Hex("#FFE06D"), palette.rounded16Sprite);
            StretchInset(resultInnerBorder.rectTransform, 4f, 4f, 4f, 4f);
            resultInnerBorder.raycastTarget = false;

            var resultDarkBody = CreateSlicedImage("DarkBody", resultInnerBorder.rectTransform, Color.white, palette.rounded16Sprite);
            StretchInset(resultDarkBody.rectTransform, 4f, 4f, 4f, 4f);
            resultDarkBody.raycastTarget = false;
            resultDarkBody.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#111B2B"), Hex("#08090C"));

            // Tier-colored Title Ribbon (564x112)
            var ribbonOuter = CreateSlicedImage("ResultTitleRibbon", resultDarkBody.rectTransform, Hex("#101B31"), palette.rounded16Sprite);
            SetTopCenterRect(ribbonOuter.rectTransform, new Vector2(0f, -18f), new Vector2(556f, 112f));
            ribbonOuter.raycastTarget = false;

            var ribbonFill = CreateSlicedImage("RibbonGradient", ribbonOuter.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(ribbonFill.rectTransform, 4f, 4f, 4f, 4f);
            ribbonFill.raycastTarget = false;
            var ribbonGrad = ribbonFill.gameObject.AddComponent<UiVerticalGradient>();
            ribbonGrad.SetGradient(Hex("#FFE06D"), Hex("#C38621"));

            var resultTitle = CreateTmpText("ResultTitleText", ribbonOuter.rectTransform, "대박", 60f, TextAlignmentOptions.Center, Hex("#FFF1B1"), palette.fontBold, palette.tmpOutlineLargeLight);
            StretchInset(resultTitle.rectTransform, 12f, 0f, 12f, 0f);

            // Tier-tinted Divider Line (472x3)
            var divider = CreateUiSimpleImage("ResultDivider", resultDarkBody.rectTransform, Hex("#FFE06D", 0.72f), whiteRectSprite);
            SetTopCenterRect(divider.rectTransform, new Vector2(0f, -148f), new Vector2(472f, 3f));
            divider.raycastTarget = false;

            // "획득 골드"
            var rewardCaption = CreateTmpText("RewardCaptionText", resultDarkBody.rectTransform, "획득 골드", 27f, TextAlignmentOptions.Center, Hex("#D9E7FA"), palette.fontBold, palette.tmpOutlineSmallLight);
            SetTopCenterRect(rewardCaption.rectTransform, new Vector2(0f, -172f), new Vector2(520f, 40f));

            // "1,000 G"
            var resultGoldText = CreateTmpText("ResultGoldText", resultDarkBody.rectTransform, "1,000 G", 58f, TextAlignmentOptions.Center, Hex("#FFDC75"), palette.fontBold, palette.tmpOutlineLargeLight);
            SetTopCenterRect(resultGoldText.rectTransform, new Vector2(0f, -218f), new Vector2(520f, 84f));

            // Reusable Confirm Gold Button (530x78)
            var confirmBtn = InstantiateFantasyButton(palette.confirmGoldButtonPrefab, resultDarkBody.rectTransform, "ConfirmButton", "확인", 32f);
            var okRt = confirmBtn.GetComponent<RectTransform>();
            okRt.anchorMin = new Vector2(0.5f, 0f);
            okRt.anchorMax = new Vector2(0.5f, 0f);
            okRt.pivot = new Vector2(0.5f, 0f);
            okRt.anchoredPosition = new Vector2(0f, 28f);
            okRt.sizeDelta = new Vector2(522f, 78f);

            offerOuter.gameObject.SetActive(false);
            revealOuter.gameObject.SetActive(false);
            resultOuter.gameObject.SetActive(false);
            dimOverlay.gameObject.SetActive(false);

            var mercUi = canvasGo.AddComponent<MercenaryOfficeUI>();
            SetPrivateField(mercUi, "station", mercenary);
            SetPrivateField(mercUi, "dimOverlayRoot", dimOverlay.gameObject);
            SetPrivateField(mercUi, "offerPanelRoot", offerOuter.gameObject);
            SetPrivateField(mercUi, "partyTitleText", partyTitle);
            SetPrivateField(mercUi, "successRateValueText", rateValue);
            SetPrivateField(mercUi, "requiredCrateValueText", crateValue);
            SetPrivateField(mercUi, "helperNoteText", helperNote);
            SetPrivateField(mercUi, "sponsorButton", sponsorBtn);
            SetPrivateField(mercUi, "closeButton", closeBtn);
            SetPrivateField(mercUi, "revealBoxRoot", revealOuter.gameObject);
            SetPrivateField(mercUi, "revealBoxRect", revealOuter.rectTransform);
            SetPrivateField(mercUi, "resultPanelRoot", resultOuter.gameObject);
            SetPrivateField(mercUi, "resultInnerBorderImage", resultInnerBorder);
            SetPrivateField(mercUi, "resultRibbonGradient", ribbonGrad);
            SetPrivateField(mercUi, "resultDividerImage", divider);
            SetPrivateField(mercUi, "resultTitleText", resultTitle);
            SetPrivateField(mercUi, "resultGoldText", resultGoldText);
            SetPrivateField(mercUi, "confirmButton", confirmBtn);
        }

        private static void BuildMineUpgradePopupUi(
            GameObject canvasGo,
            RectTransform canvasRect,
            UiStylePalette palette,
            Sprite whiteRectSprite)
        {
            // Fullscreen Dimmed Backdrop (#070E20 66%) — topmost modal sibling
            var dimOverlay = CreateUiSimpleImage("MineUpgradeDimOverlay", canvasRect, Hex("#070E20", 0.66f), whiteRectSprite);
            StretchInset(dimOverlay.rectTransform, 0f, 0f, 0f, 0f);
            dimOverlay.raycastTarget = true;

            // Blue Fantasy Modal (612x784, matching Mercenary OfferPanel Casual Fantasy frame)
            var modalOuter = CreateFantasyBlueModal("MineUpgradeModal", dimOverlay.rectTransform, new Vector2(612f, 784f), palette, out RectTransform modalContent);

            // Blue Title Ribbon (564x82)
            var titleBorder = CreateSlicedImage("TitleRibbon", modalContent, Hex("#91D5FF"), palette.rounded16Sprite);
            SetTopCenterRect(titleBorder.rectTransform, new Vector2(0f, -14f), new Vector2(564f, 82f));
            titleBorder.raycastTarget = false;
            var titleFill = CreateSlicedImage("TitleGradient", titleBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(titleFill.rectTransform, 4f, 4f, 4f, 4f);
            titleFill.raycastTarget = false;
            titleFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#2E9AF1"), Hex("#1F5EB1"));

            var titleText = CreateTmpText("TitleText", titleBorder.rectTransform, "광산 업그레이드", 38f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineMediumLight);
            StretchInset(titleText.rectTransform, 12f, 0f, 12f, 0f);

            // Level Transition Cards: [Lv. 1] -> [Lv. 2]
            var curBorder = CreateSlicedImage("CurrentLevelCard", modalContent, Hex("#91AAC5"), palette.rounded16Sprite);
            SetTopCenterRect(curBorder.rectTransform, new Vector2(-148f, -112f), new Vector2(194f, 88f));
            curBorder.raycastTarget = false;
            var curFill = CreateSlicedImage("Fill", curBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(curFill.rectTransform, 3f, 3f, 3f, 3f);
            curFill.raycastTarget = false;
            curFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#7189A5"), Hex("#384E68"));

            var curLevelText = CreateTmpText("CurrentLevelText", curBorder.rectTransform, "Lv. 1", 38f, TextAlignmentOptions.Center, Hex("#EEF6FF"), palette.fontBold, palette.tmpOutlineMediumLight);
            StretchInset(curLevelText.rectTransform, 6f, 0f, 6f, 0f);

            var arrowText = CreateTmpText("ArrowText", modalContent, "→", 42f, TextAlignmentOptions.Center, Hex("#FFDB6A"), palette.fontBold, palette.tmpOutlineMediumLight);
            SetTopCenterRect(arrowText.rectTransform, new Vector2(0f, -124f), new Vector2(76f, 62f));

            var nextBorder = CreateSlicedImage("NextLevelCard", modalContent, Hex("#B9EDFF"), palette.rounded16Sprite);
            SetTopCenterRect(nextBorder.rectTransform, new Vector2(148f, -112f), new Vector2(194f, 88f));
            nextBorder.raycastTarget = false;
            var nextFill = CreateSlicedImage("Fill", nextBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(nextFill.rectTransform, 4f, 4f, 4f, 4f);
            nextFill.raycastTarget = false;
            var nextGrad = nextFill.gameObject.AddComponent<UiVerticalGradient>();
            nextGrad.SetGradient(Hex("#51B6F7"), Hex("#1B6ACC"));

            var nextLevelText = CreateTmpText("NextLevelText", nextBorder.rectTransform, "Lv. 2", 40f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineMediumLight);
            StretchInset(nextLevelText.rectTransform, 6f, 0f, 6f, 0f);

            // Core Stat Comparison Rows (Cream Cards matching Figma OfferPanel — Mining V2 Capacity + Yield Probabilities)
            var capacityVal = CreateCompactCreamInfoRow(modalContent, "Row_OreCapacity", "광물 용량", "10개 → 12개 (+2)", Hex("#1D528C"), -218f, palette);
            var speedVal = CreateCompactCreamInfoRow(modalContent, "Row_YieldChance", "수량 확률(1~4)", "78/16/5/1% → 75/18/6/1%", Hex("#1F6B3B"), -296f, palette);
            if (speedVal != null)
            {
                speedVal.enableAutoSizing = true;
                speedVal.fontSizeMin = 15f;
                speedVal.fontSizeMax = 21f;
            }

            // 5-Ore Drop Probability Panel (Dark Navy Inset Card)
            var probOuter = CreateSlicedImage("OreProbabilityPanel", modalContent, Hex("#5285B5"), palette.rounded12Sprite);
            SetTopCenterRect(probOuter.rectTransform, new Vector2(0f, -376f), new Vector2(532f, 224f));
            probOuter.raycastTarget = false;

            var probBg = CreateSlicedImage("ProbBg", probOuter.rectTransform, Hex("#0C2038"), palette.rounded8Sprite);
            StretchInset(probBg.rectTransform, 3f, 3f, 3f, 3f);
            probBg.raycastTarget = false;

            var probHeader = CreateTmpText("ProbHeader", probBg.rectTransform, "광물 획득 확률", 21f, TextAlignmentOptions.Center, Hex("#9ED6FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            SetTopCenterRect(probHeader.rectTransform, new Vector2(0f, -8f), new Vector2(500f, 30f));

            var probDivider = CreateUiSimpleImage("ProbDivider", probBg.rectTransform, Hex("#3C658C", 0.7f), whiteRectSprite);
            SetTopCenterRect(probDivider.rectTransform, new Vector2(0f, -40f), new Vector2(492f, 2f));
            probDivider.raycastTarget = false;

            string[] defaultOreNames = { "철광석", "구리 광석", "은광석", "금광석", "미스릴 광석" };
            var oreNameTexts = new TMP_Text[5];
            var oreChanceTexts = new TMP_Text[5];
            for (int i = 0; i < 5; i++)
            {
                float rowY = -48f - i * 33f;
                var rowRect = CreateEmptyRect($"OreRow_{i}", probBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, rowY), new Vector2(-28f, 32f));

                var nameTxt = CreateTmpText("OreName", rowRect, defaultOreNames[i], 21f, TextAlignmentOptions.MidlineLeft, Hex("#E8F3FF"), palette.fontBold, palette.tmpOutlineSmallLight);
                nameTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.45f, 1f);
                nameTxt.rectTransform.offsetMin = new Vector2(6f, 0f);
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var chanceTxt = CreateTmpText("OreChance", rowRect, i == 0 ? "100% → 80%" : "0%", 21f, TextAlignmentOptions.MidlineRight, Color.white, palette.fontBold, palette.tmpOutlineSmallLight);
                chanceTxt.rectTransform.anchorMin = new Vector2(0.45f, 0f);
                chanceTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
                chanceTxt.rectTransform.offsetMin = Vector2.zero;
                chanceTxt.rectTransform.offsetMax = new Vector2(-6f, 0f);

                oreNameTexts[i] = nameTxt;
                oreChanceTexts[i] = chanceTxt;
            }

            // Gold Cost Status Strip
            var costStatusText = CreateTmpText("CostStatusText", modalContent, "비용: 300 G  ·  보유: 0 G", 24f, TextAlignmentOptions.Center, Hex("#FFE67A"), palette.fontBold, palette.tmpOutlineSmallLight);
            SetTopCenterRect(costStatusText.rectTransform, new Vector2(0f, -612f), new Vector2(540f, 40f));

            // Reusable Buttons: [업그레이드] (Primary Green) & [닫기] (Secondary Blue)
            var upgradeBtn = InstantiateFantasyButton(palette.primaryGreenButtonPrefab, modalContent, "UpgradeButton", "업그레이드", 30f);
            var uRt = upgradeBtn.GetComponent<RectTransform>();
            uRt.anchorMin = new Vector2(0.5f, 0f);
            uRt.anchorMax = new Vector2(0.5f, 0f);
            uRt.pivot = new Vector2(0.5f, 0f);
            uRt.anchoredPosition = new Vector2(-137f, 28f);
            uRt.sizeDelta = new Vector2(258f, 78f);

            var closeBtn = InstantiateFantasyButton(palette.secondaryBlueButtonPrefab, modalContent, "CloseButton", "닫기", 32f);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(137f, 28f);
            cRt.sizeDelta = new Vector2(258f, 78f);

            dimOverlay.gameObject.SetActive(false);

            var popupCtrl = canvasGo.AddComponent<MineUpgradePopupUI>();
            SetPrivateField(popupCtrl, "dimOverlayRoot", dimOverlay.gameObject);
            SetPrivateField(popupCtrl, "modalRect", modalOuter.rectTransform);
            SetPrivateField(popupCtrl, "currentLevelText", curLevelText);
            SetPrivateField(popupCtrl, "arrowText", arrowText);
            SetPrivateField(popupCtrl, "nextLevelText", nextLevelText);
            SetPrivateField(popupCtrl, "nextLevelBorderImage", nextBorder);
            SetPrivateField(popupCtrl, "nextLevelGradient", nextGrad);
            SetPrivateField(popupCtrl, "speedValueText", speedVal);
            SetPrivateField(popupCtrl, "capacityValueText", capacityVal);
            SetPrivateField(popupCtrl, "oreNameTexts", oreNameTexts);
            SetPrivateField(popupCtrl, "oreChanceTexts", oreChanceTexts);
            SetPrivateField(popupCtrl, "costStatusText", costStatusText);
            SetPrivateField(popupCtrl, "upgradeButton", upgradeBtn);
            SetPrivateField(popupCtrl, "closeButton", closeBtn);
        }

        private static TMP_Text CreateCompactCreamInfoRow(RectTransform parent, string name, string label, string value, Color valueColor, float topY, UiStylePalette palette)
        {
            var border = CreateSlicedImage(name, parent, Hex("#113457"), palette.rounded12Sprite);
            SetTopCenterRect(border.rectTransform, new Vector2(0f, topY), new Vector2(532f, 68f));
            border.raycastTarget = false;

            var fill = CreateSlicedImage("CreamFill", border.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(fill.rectTransform, 4f, 4f, 4f, 4f);
            fill.raycastTarget = false;
            fill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#F7EBCF"), Hex("#DDC89C"));

            var lbl = CreateTmpText("Label", fill.rectTransform, label, 24f, TextAlignmentOptions.MidlineLeft, Hex("#223A51"), palette.fontBold, palette.tmpOutlineMediumDark);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.38f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(16f, 0f);
            lbl.rectTransform.offsetMax = Vector2.zero;

            var val = CreateTmpText("Value", fill.rectTransform, value, 24f, TextAlignmentOptions.MidlineRight, valueColor, palette.fontBold, palette.tmpOutlineMediumDark);
            val.rectTransform.anchorMin = new Vector2(0.36f, 0f);
            val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = Vector2.zero;
            val.rectTransform.offsetMax = new Vector2(-16f, 0f);

            return val;
        }

        private static Image CreateFantasyBlueModal(string name, RectTransform parent, Vector2 size, UiStylePalette palette, out RectTransform innerContent)
        {
            // Outer #071B31 border -> #326DA9..#123968 -> #76B9E9 sky border -> #25578B..#14365A inner fill
            var outer = CreateSlicedImage(name, parent, Hex("#071B31"), palette.rounded24Sprite);
            SetCenterRect(outer.rectTransform, Vector2.zero, size);
            outer.raycastTarget = false;

            var outerGrad = CreateSlicedImage("OuterBlueGrad", outer.rectTransform, Color.white, palette.rounded24Sprite);
            StretchInset(outerGrad.rectTransform, 6f, 6f, 6f, 6f);
            outerGrad.raycastTarget = false;
            outerGrad.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#326DA9"), Hex("#123968"));

            var innerSkyBorder = CreateSlicedImage("InnerSkyBorder", outerGrad.rectTransform, Hex("#76B9E9"), palette.rounded16Sprite);
            StretchInset(innerSkyBorder.rectTransform, 4f, 4f, 4f, 4f);
            innerSkyBorder.raycastTarget = false;

            var innerFill = CreateSlicedImage("InnerBlueFill", innerSkyBorder.rectTransform, Color.white, palette.rounded16Sprite);
            StretchInset(innerFill.rectTransform, 3f, 3f, 3f, 3f);
            innerFill.raycastTarget = false;
            innerFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#25578B"), Hex("#14365A"));

            innerContent = innerFill.rectTransform;
            return outer;
        }

        private static TMP_Text CreateCreamInfoRow(RectTransform parent, string name, string label, string value, Color valueColor, float topY, UiStylePalette palette)
        {
            var border = CreateSlicedImage(name, parent, Hex("#113457"), palette.rounded12Sprite);
            SetTopCenterRect(border.rectTransform, new Vector2(0f, topY), new Vector2(532f, 83f));
            border.raycastTarget = false;

            var fill = CreateSlicedImage("CreamFill", border.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(fill.rectTransform, 4f, 4f, 4f, 4f);
            fill.raycastTarget = false;
            fill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#F7EBCF"), Hex("#DDC89C"));

            var lbl = CreateTmpText("Label", fill.rectTransform, label, 28f, TextAlignmentOptions.MidlineLeft, Hex("#223A51"), palette.fontBold, palette.tmpOutlineMediumDark);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(18f, 0f);
            lbl.rectTransform.offsetMax = Vector2.zero;

            var val = CreateTmpText("Value", fill.rectTransform, value, 35f, TextAlignmentOptions.MidlineRight, valueColor, palette.fontBold, palette.tmpOutlineMediumDark);
            val.rectTransform.anchorMin = new Vector2(0.55f, 0f);
            val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = Vector2.zero;
            val.rectTransform.offsetMax = new Vector2(-18f, 0f);

            return val;
        }

        private static FantasyButton InstantiateFantasyButton(GameObject prefab, RectTransform parent, string name, string label, float fontSizeOverride)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            var fb = go.GetComponent<FantasyButton>();
            fb.SetLabel(label);
            if (fb.Label != null && fontSizeOverride > 0f)
                fb.Label.fontSize = fontSizeOverride;
            return fb;
        }

        public static TextMeshProUGUI CreateTmpText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color,
            TMP_FontAsset font,
            Material sharedOutlineMaterial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (sharedOutlineMaterial != null) tmp.fontSharedMaterial = sharedOutlineMaterial;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Image CreateSlicedImage(string name, Transform parent, Color color, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        private static Image CreateUiSimpleImage(string name, Transform parent, Color color, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static RectTransform CreateEmptyRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static void SetTopLeftRect(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetTopCenterRect(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetCenterRect(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void StretchInset(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Color Hex(string hex, float alphaOverride = -1f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color c))
                c = Color.white;
            if (alphaOverride >= 0f)
                c.a = alphaOverride;
            return c;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
                field.SetValue(target, value);
            else
                Debug.LogWarning($"[FantasyUiBuilder] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
