using TMPro;
using UnityEngine;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Shared reusable UI design tokens, TMP Korean font assets, TMP outline material presets,
    /// 9-slice rounded sprites, and common Fantasy button prefabs (per UI-Art-Guide.md & Figma).
    /// Reusable across all current and future UI screens.
    /// </summary>
    [CreateAssetMenu(fileName = "UiStylePalette", menuName = "BlacksmithDream/UI Style Palette")]
    public class UiStylePalette : ScriptableObject
    {
        [Header("TextMeshPro Korean Fonts (Noto Sans KR)")]
        public TMP_FontAsset fontBold;
        public TMP_FontAsset fontBlack;

        [Header("Reusable TextMeshPro Outline Materials")]
        [Tooltip("55px+ titles & big reward numbers — bright text with #101C32 outside stroke")]
        public Material tmpOutlineLargeLight;

        [Tooltip("28~44px headers, level numbers, gold HUD, white button labels — bright text with #101C32 outside stroke")]
        public Material tmpOutlineMediumLight;

        [Tooltip("18~27px small HUD/body labels — bright text with thinner #101C32 outside stroke (keeps Korean inner counters open)")]
        public Material tmpOutlineSmallLight;

        [Tooltip("Dark text on cream info rows (#223A51 / #217740 / #94541D) — #FFF4D9 light cream outside stroke")]
        public Material tmpOutlineMediumDark;

        [Tooltip("Confirm button dark brown text (#402509) — #FFEDB4 warm golden outside stroke")]
        public Material tmpOutlineConfirmDark;

        [Header("Reusable 9-Slice Sprites")]
        public Sprite rounded24Sprite;
        public Sprite rounded16Sprite;
        public Sprite rounded12Sprite;
        public Sprite rounded8Sprite;

        [Header("Reusable Common Button Prefabs")]
        public GameObject primaryGreenButtonPrefab;
        public GameObject secondaryBlueButtonPrefab;
        public GameObject confirmGoldButtonPrefab;
    }
}
