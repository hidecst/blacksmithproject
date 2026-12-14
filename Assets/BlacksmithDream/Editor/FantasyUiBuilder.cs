using System.IO;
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
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~·→" +
            "대장장이의꿈레벨업경험치최대골드광산포지대장간판매소장비상점용병사무소보통용병단" +
            "원정성공률필요철제상자개후원하기닫기확인중결과대기재정비초획득실패소박중박대박" +
            "광석주머니자동채굴생산판매가능테스트초기화상승했습니다다음까지달성파티목록발판구리은금미스릴";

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

            // 1. TOP-LEFT: Level Badge + EXP Track (Figma 18:219 / 18:227 — 342x105 at left=24, top=-28)
            var hudBoxOuter = CreateSlicedImage("TopLeft_LevelHud", canvasRect, Hex("#071729"), palette.rounded16Sprite);
            SetTopLeftRect(hudBoxOuter.rectTransform, new Vector2(24f, -28f), new Vector2(342f, 105f));
            hudBoxOuter.raycastTarget = false;

            var hudBoxFill = CreateSlicedImage("BgGradient", hudBoxOuter.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(hudBoxFill.rectTransform, 4f, 4f, 4f, 4f);
            hudBoxFill.raycastTarget = false;
            hudBoxFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#244973"), Hex("#102640"));

            // Level Badge (90x94)
            var badgeBorder = CreateSlicedImage("LevelBadge", hudBoxOuter.rectTransform, Hex("#9BDEFF"), palette.rounded12Sprite);
            badgeBorder.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            badgeBorder.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            badgeBorder.rectTransform.pivot = new Vector2(0f, 0.5f);
            badgeBorder.rectTransform.anchoredPosition = new Vector2(6f, 0f);
            badgeBorder.rectTransform.sizeDelta = new Vector2(90f, 93f);
            badgeBorder.raycastTarget = false;

            var badgeFill = CreateSlicedImage("BadgeFill", badgeBorder.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(badgeFill.rectTransform, 4f, 4f, 4f, 4f);
            badgeFill.raycastTarget = false;
            var badgeGrad = badgeFill.gameObject.AddComponent<UiVerticalGradient>();
            badgeGrad.SetGradient(Hex("#4BA7F0"), Hex("#1866BC"));

            var lvTag = CreateTmpText("LvTag", badgeBorder.rectTransform, "Lv.", 19f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineSmallLight);
            lvTag.rectTransform.anchorMin = new Vector2(0f, 0.62f);
            lvTag.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            lvTag.rectTransform.offsetMin = Vector2.zero;
            lvTag.rectTransform.offsetMax = Vector2.zero;

            var levelNumText = CreateTmpText("LevelNumber", badgeBorder.rectTransform, "1", 44f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineMediumLight);
            levelNumText.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            levelNumText.rectTransform.anchorMax = new Vector2(1f, 0.70f);
            levelNumText.rectTransform.offsetMin = Vector2.zero;
            levelNumText.rectTransform.offsetMax = Vector2.zero;

            // Right side: "경험치" / "최대 레벨" title + EXP Track (211x42)
            var expTitleText = CreateTmpText("ExpTitle", hudBoxOuter.rectTransform, "경험치", 22f, TextAlignmentOptions.Left, Hex("#E6F2FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            expTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            expTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            expTitleText.rectTransform.pivot = new Vector2(0f, 1f);
            expTitleText.rectTransform.anchoredPosition = new Vector2(108f, -10f);
            expTitleText.rectTransform.sizeDelta = new Vector2(-120f, 30f);

            var expTrackBorder = CreateSlicedImage("ExpTrackBorder", hudBoxOuter.rectTransform, Hex("#59799D"), palette.rounded12Sprite);
            expTrackBorder.rectTransform.anchorMin = new Vector2(0f, 0f);
            expTrackBorder.rectTransform.anchorMax = new Vector2(0f, 0f);
            expTrackBorder.rectTransform.pivot = new Vector2(0f, 0f);
            expTrackBorder.rectTransform.anchoredPosition = new Vector2(106f, 14f);
            expTrackBorder.rectTransform.sizeDelta = new Vector2(218f, 42f);
            expTrackBorder.raycastTarget = false;

            var expTrackInner = CreateSlicedImage("ExpTrackInner", expTrackBorder.rectTransform, Hex("#081A2C"), palette.rounded8Sprite);
            StretchInset(expTrackInner.rectTransform, 3f, 3f, 3f, 3f);
            expTrackInner.raycastTarget = false;

            var expFillBorder = CreateSlicedImage("ExpFillBorder", expTrackInner.rectTransform, Hex("#A2EDFF"), palette.rounded8Sprite);
            expFillBorder.rectTransform.anchorMin = Vector2.zero;
            expFillBorder.rectTransform.anchorMax = new Vector2(0.05f, 1f);
            expFillBorder.rectTransform.offsetMin = new Vector2(2f, 2f);
            expFillBorder.rectTransform.offsetMax = new Vector2(-2f, -2f);
            expFillBorder.raycastTarget = false;

            var expFillInner = CreateSlicedImage("ExpFillGradient", expFillBorder.rectTransform, Color.white, palette.rounded8Sprite);
            StretchInset(expFillInner.rectTransform, 2f, 2f, 2f, 2f);
            expFillInner.raycastTarget = false;
            var expFillGrad = expFillInner.gameObject.AddComponent<UiVerticalGradient>();
            expFillGrad.SetGradient(Hex("#67E4FF"), Hex("#1895DE"));

            var expLabelText = CreateTmpText("ExpLabel", expTrackBorder.rectTransform, "0 / 30", 22f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineSmallLight);
            StretchInset(expLabelText.rectTransform, 4f, 0f, 4f, 0f);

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

            // 3. COMPACT INVENTORY & GOAL SUB-STRIP (placed cleanly below the 105px Top HUD at y=-146)
            var statusOuter = CreateSlicedImage("TopCenter_StatusStrip", canvasRect, Hex("#071729"), palette.rounded12Sprite);
            statusOuter.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            statusOuter.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            statusOuter.rectTransform.pivot = new Vector2(0.5f, 1f);
            statusOuter.rectTransform.anchoredPosition = new Vector2(0f, -144f);
            statusOuter.rectTransform.sizeDelta = new Vector2(672f, 74f);
            statusOuter.raycastTarget = false;

            var statusBg = CreateSlicedImage("StatusBg", statusOuter.rectTransform, new Color(0.08f, 0.17f, 0.28f, 0.86f), palette.rounded8Sprite);
            StretchInset(statusBg.rectTransform, 3f, 3f, 3f, 3f);
            statusBg.raycastTarget = false;

            var oreText = CreateTmpText("OreCountText", statusBg.rectTransform, "광석 주머니: 0 / 10", 19f, TextAlignmentOptions.MidlineLeft, Color.white, palette.fontBold, palette.tmpOutlineSmallLight);
            oreText.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            oreText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            oreText.rectTransform.offsetMin = new Vector2(16f, 0f);
            oreText.rectTransform.offsetMax = new Vector2(-6f, -3f);

            var crateText = CreateTmpText("CrateCountText", statusBg.rectTransform, "장비 상자: 0 / 10", 19f, TextAlignmentOptions.MidlineRight, Hex("#E6F2FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            crateText.rectTransform.anchorMin = new Vector2(0.5f, 0.48f);
            crateText.rectTransform.anchorMax = new Vector2(1f, 1f);
            crateText.rectTransform.offsetMin = new Vector2(6f, 0f);
            crateText.rectTransform.offsetMax = new Vector2(-16f, -3f);

            var goalText = CreateTmpText("GoalStatusText", statusBg.rectTransform, "광산 Lv.1 · 광산(12시) → 대장간(9시) → 용병소(3시) (0/5)", 16f, TextAlignmentOptions.Center, Hex("#FFE5A6"), palette.fontBold, palette.tmpOutlineSmallLight);
            goalText.rectTransform.anchorMin = new Vector2(0f, 0f);
            goalText.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            goalText.rectTransform.offsetMin = new Vector2(12f, 3f);
            goalText.rectTransform.offsetMax = new Vector2(-12f, 0f);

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

            // 8. FULLSCREEN MERCENARY OFFICE MODAL UI (Figma 12:85 / 12:198 / 12:228..347)
            BuildMercenaryOfficeModalUi(canvasGo, canvasRect, mercenary, palette, whiteRectSprite);

            // 9. FULLSCREEN LEVEL-UP POPUP MODAL (Figma 18:306)
            BuildLevelUpPopupUi(canvasGo, canvasRect, palette, whiteRectSprite);

            // 10. WIRE HUD CONTROLLER
            var hud = canvasGo.AddComponent<GameHudController>();
            SetPrivateField(hud, "levelNumberText", levelNumText);
            SetPrivateField(hud, "expTitleText", expTitleText);
            SetPrivateField(hud, "expFillImage", expFillInner);
            SetPrivateField(hud, "expFillRect", expFillBorder.rectTransform);
            SetPrivateField(hud, "expLabelText", expLabelText);
            SetPrivateField(hud, "levelBadgeBorderImage", badgeBorder);
            SetPrivateField(hud, "levelBadgeGradient", badgeGrad);
            SetPrivateField(hud, "expFillBorderImage", expFillBorder);
            SetPrivateField(hud, "expFillGradient", expFillGrad);
            SetPrivateField(hud, "goldAmountText", goldAmountText);
            SetPrivateField(hud, "oreCountText", oreText);
            SetPrivateField(hud, "crateCountText", crateText);
            SetPrivateField(hud, "goalStatusText", goalText);
            SetPrivateField(hud, "goalBannerBg", statusBg);
            SetPrivateField(hud, "resetTestButton", resetBtnInst.Button);
            SetPrivateField(hud, "mineStation", mine);
            SetPrivateField(hud, "forgeStation", forge);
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

        private static void BuildLevelUpPopupUi(
            GameObject canvasGo,
            RectTransform canvasRect,
            UiStylePalette palette,
            Sprite whiteRectSprite)
        {
            // Fullscreen Dimmed Backdrop (#070E20 66%) — topmost sibling
            var dimOverlay = CreateUiSimpleImage("LevelUpDimOverlay", canvasRect, Hex("#070E20", 0.66f), whiteRectSprite);
            StretchInset(dimOverlay.rectTransform, 0f, 0f, 0f, 0f);
            dimOverlay.raycastTarget = true;

            // Blue Fantasy Modal (Figma 18:306 — 612x588)
            var modalOuter = CreateFantasyBlueModal("LevelUpModal", dimOverlay.rectTransform, new Vector2(612f, 588f), palette, out RectTransform modalContent);

            // Golden Title Ribbon (564x92, #FFF0A1 border, #FFD05A -> #C77C1F gradient)
            var titleBorder = CreateSlicedImage("TitleRibbon", modalContent, Hex("#FFF0A1"), palette.rounded16Sprite);
            SetTopCenterRect(titleBorder.rectTransform, new Vector2(0f, -14f), new Vector2(564f, 92f));
            titleBorder.raycastTarget = false;
            var titleFill = CreateSlicedImage("TitleGradient", titleBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(titleFill.rectTransform, 4f, 4f, 4f, 4f);
            titleFill.raycastTarget = false;
            titleFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#FFD05A"), Hex("#C77C1F"));

            var titleText = CreateTmpText("TitleText", titleBorder.rectTransform, "레벨업!", 50f, TextAlignmentOptions.Center, Hex("#FFFBE6"), palette.fontBold, palette.tmpOutlineLargeLight);
            StretchInset(titleText.rectTransform, 12f, 0f, 12f, 0f);

            // Subtitle
            var subtitleText = CreateTmpText("SubtitleText", modalContent, "대장장이 레벨이 상승했습니다.", 28f, TextAlignmentOptions.Center, Hex("#E5F0FF"), palette.fontBold, palette.tmpOutlineSmallLight);
            SetTopCenterRect(subtitleText.rectTransform, new Vector2(0f, -132f), new Vector2(540f, 46f));

            // Before Level Card (187x122, #91AAC5 border, #7189A5 -> #384E68)
            var beforeBorder = CreateSlicedImage("BeforeLevelCard", modalContent, Hex("#91AAC5"), palette.rounded16Sprite);
            SetTopCenterRect(beforeBorder.rectTransform, new Vector2(-150f, -214f), new Vector2(187f, 122f));
            beforeBorder.raycastTarget = false;
            var beforeFill = CreateSlicedImage("Fill", beforeBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(beforeFill.rectTransform, 3f, 3f, 3f, 3f);
            beforeFill.raycastTarget = false;
            beforeFill.gameObject.AddComponent<UiVerticalGradient>().SetGradient(Hex("#7189A5"), Hex("#384E68"));

            var beforeText = CreateTmpText("BeforeLevelText", beforeBorder.rectTransform, "Lv. 1", 44f, TextAlignmentOptions.Center, Hex("#EEF6FF"), palette.fontBold, palette.tmpOutlineMediumLight);
            StretchInset(beforeText.rectTransform, 6f, 0f, 6f, 0f);

            // Golden Arrow "→"
            var arrowText = CreateTmpText("ArrowText", modalContent, "→", 46f, TextAlignmentOptions.Center, Hex("#FFDB6A"), palette.fontBold, palette.tmpOutlineMediumLight);
            SetTopCenterRect(arrowText.rectTransform, new Vector2(0f, -242f), new Vector2(76f, 64f));

            // New Level Card (187x122, #B9EDFF border, #51B6F7 -> #1B6ACC — switches to Gold at Lv.10 MAX)
            var newBorder = CreateSlicedImage("NewLevelCard", modalContent, Hex("#B9EDFF"), palette.rounded16Sprite);
            SetTopCenterRect(newBorder.rectTransform, new Vector2(150f, -214f), new Vector2(187f, 122f));
            newBorder.raycastTarget = false;
            var newFill = CreateSlicedImage("Fill", newBorder.rectTransform, Color.white, palette.rounded12Sprite);
            StretchInset(newFill.rectTransform, 4f, 4f, 4f, 4f);
            newFill.raycastTarget = false;
            var newGrad = newFill.gameObject.AddComponent<UiVerticalGradient>();
            newGrad.SetGradient(Hex("#51B6F7"), Hex("#1B6ACC"));

            var newText = CreateTmpText("NewLevelText", newBorder.rectTransform, "Lv. 2", 46f, TextAlignmentOptions.Center, Color.white, palette.fontBold, palette.tmpOutlineMediumLight);
            StretchInset(newText.rectTransform, 6f, 0f, 6f, 0f);

            // Remaining EXP text
            var nextExpText = CreateTmpText("NextExpText", modalContent, "다음 레벨까지 70 EXP", 26f, TextAlignmentOptions.Center, Hex("#D6EEFF"), palette.fontBold, palette.tmpOutlineSmallLight);
            SetTopCenterRect(nextExpText.rectTransform, new Vector2(0f, -372f), new Vector2(532f, 44f));

            // Reusable Confirm Gold Button (530x78)
            var confirmBtn = InstantiateFantasyButton(palette.confirmGoldButtonPrefab, modalContent, "ConfirmButton", "확인", 32f);
            var okRt = confirmBtn.GetComponent<RectTransform>();
            okRt.anchorMin = new Vector2(0.5f, 0f);
            okRt.anchorMax = new Vector2(0.5f, 0f);
            okRt.pivot = new Vector2(0.5f, 0f);
            okRt.anchoredPosition = new Vector2(0f, 34f);
            okRt.sizeDelta = new Vector2(530f, 78f);

            dimOverlay.gameObject.SetActive(false);

            var popupCtrl = canvasGo.AddComponent<LevelUpPopupUI>();
            SetPrivateField(popupCtrl, "dimOverlayRoot", dimOverlay.gameObject);
            SetPrivateField(popupCtrl, "modalRect", modalOuter.rectTransform);
            SetPrivateField(popupCtrl, "titleText", titleText);
            SetPrivateField(popupCtrl, "subtitleText", subtitleText);
            SetPrivateField(popupCtrl, "beforeLevelText", beforeText);
            SetPrivateField(popupCtrl, "newLevelText", newText);
            SetPrivateField(popupCtrl, "nextExpText", nextExpText);
            SetPrivateField(popupCtrl, "newLevelBorderImage", newBorder);
            SetPrivateField(popupCtrl, "newLevelGradient", newGrad);
            SetPrivateField(popupCtrl, "confirmButton", confirmBtn);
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
