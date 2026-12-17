using UnityEngine;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    // Extends the edge of the artwork into the space outside the fixed design area.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LuoMenuArtworkBleed : MaskableGraphic
    {
        [SerializeField] private Texture artwork;
        [SerializeField] private RectTransform stage;
        private readonly Vector3[] corners = new Vector3[4];

        public override Texture mainTexture => artwork != null ? artwork : Texture2D.whiteTexture;

        public void Configure(Texture texture, RectTransform designArea)
        {
            artwork = texture;
            stage = designArea;
            raycastTarget = false;
            SetMaterialDirty();
            SetVerticesDirty();
        }

        public void RefreshGeometry() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (artwork == null || stage == null) return;

            Rect outer = rectTransform.rect;
            stage.GetWorldCorners(corners);
            Vector3 a = rectTransform.InverseTransformPoint(corners[0]);
            Vector3 b = rectTransform.InverseTransformPoint(corners[2]);
            if (b.x <= a.x || b.y <= a.y) return;

            float[] xs = { outer.xMin, Mathf.Clamp(a.x, outer.xMin, outer.xMax),
                Mathf.Clamp(b.x, outer.xMin, outer.xMax), outer.xMax };
            float[] ys = { outer.yMin, Mathf.Clamp(a.y, outer.yMin, outer.yMax),
                Mathf.Clamp(b.y, outer.yMin, outer.yMax), outer.yMax };
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                bool fadeX = (x == 0 && xs[1] > xs[0] + .01f) || (x == 3 && xs[3] > xs[2] + .01f);
                bool fadeY = (y == 0 && ys[1] > ys[0] + .01f) || (y == 3 && ys[3] > ys[2] + .01f);
                Vector2 uv = new Vector2(Mathf.InverseLerp(a.x, b.x, xs[x]), Mathf.InverseLerp(a.y, b.y, ys[y]));
                Color32 tint = color;
                if (fadeX || fadeY) tint.a = 0;
                mesh.AddVert(new Vector3(xs[x], ys[y], 0), tint, uv);
            }
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                int i = y * 4 + x;
                mesh.AddTriangle(i, i + 4, i + 5);
                mesh.AddTriangle(i + 5, i + 1, i);
            }
        }
    }
}
