using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Ensures Korean glyphs render reliably on both Windows Editor and Android devices
    /// without requiring a bundled large CJK font asset during Stage 1 prototyping.
    /// </summary>
    public class UiFontInitializer : MonoBehaviour
    {
        private static Font _cachedFont;

        private void Awake()
        {
            ApplyFontToChildren();
        }

        private void ApplyFontToChildren()
        {
            if (_cachedFont == null)
            {
                string[] candidates =
                {
                    "Malgun Gothic",
                    "NanumGothic",
                    "Noto Sans CJK KR",
                    "Noto Sans KR",
                    "Droid Sans Fallback",
                    "Arial"
                };

                _cachedFont = Font.CreateDynamicFontFromOSFont(candidates, 32);
                if (_cachedFont == null)
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (_cachedFont == null) return;

            var texts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                    texts[i].font = _cachedFont;
            }
        }
    }
}
