using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BlacksmithDream.UI
{
    /// <summary>
    /// Reusable vertical top-to-bottom vertex color gradient for UGUI Images (including 9-sliced rounded cards).
    /// Matches Figma linear-gradient(180deg, topColor, bottomColor) with zero extra draw calls.
    /// </summary>
    [AddComponentMenu("BlacksmithDream/UI/Vertical Gradient")]
    [RequireComponent(typeof(Graphic))]
    public class UiVerticalGradient : BaseMeshEffect
    {
        [SerializeField] private Color topColor = Color.white;
        [SerializeField] private Color bottomColor = new Color(0.8f, 0.8f, 0.8f, 1f);

        private readonly List<UIVertex> _verts = new List<UIVertex>(64);

        public Color TopColor => topColor;
        public Color BottomColor => bottomColor;

        public void SetGradient(Color top, Color bottom)
        {
            if (topColor == top && bottomColor == bottom)
                return;

            topColor = top;
            bottomColor = bottom;
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
                return;

            _verts.Clear();
            vh.GetUIVertexStream(_verts);
            int count = _verts.Count;
            if (count == 0)
                return;

            float minY = _verts[0].position.y;
            float maxY = minY;
            for (int i = 1; i < count; i++)
            {
                float y = _verts[i].position.y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            float span = maxY - minY;
            if (span < 0.0001f)
                return;

            for (int i = 0; i < count; i++)
            {
                UIVertex v = _verts[i];
                float t = Mathf.Clamp01((v.position.y - minY) / span);
                Color grad = Color.Lerp(bottomColor, topColor, t);
                v.color = (Color)v.color * grad;
                _verts[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(_verts);
        }
    }
}
