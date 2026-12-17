using UnityEngine;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    // The eight rendering-stage marks on the home screen.
    [AddComponentMenu("LUO/Stage Glyph")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LuoStageGlyph : MaskableGraphic
    {
        [SerializeField, Range(0, 7)] private int stage;
        [SerializeField] private Texture2D artwork;
        public int Stage { get => stage; set { stage = value; SetVerticesDirty(); } }
        public Texture2D Artwork { get => artwork; set { artwork = value; SetVerticesDirty(); SetMaterialDirty(); } }
        public override Texture mainTexture => artwork != null ? artwork : base.mainTexture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (artwork != null)
            {
                Color32 tint = color;
                mesh.AddVert(new Vector3(r.xMin, r.yMin), tint, new Vector2(0, 0));
                mesh.AddVert(new Vector3(r.xMin, r.yMax), tint, new Vector2(0, 1));
                mesh.AddVert(new Vector3(r.xMax, r.yMax), tint, new Vector2(1, 1));
                mesh.AddVert(new Vector3(r.xMax, r.yMin), tint, new Vector2(1, 0));
                mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(2, 3, 0);
                return;
            }
            Vector2 P(float x, float y) => new Vector2(r.xMin + x / 56 * r.width, r.yMin + y / 62 * r.height);
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(a, ca, Vector2.zero); mesh.AddVert(b, cb, Vector2.zero);
                mesh.AddVert(c, cc, Vector2.zero); mesh.AddVert(d, cd, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i + 2, i + 3, i);
            }
            void Dot(Vector2 p, float size, Color c)
            {
                Vector2 d = new Vector2(size * r.width / 112, size * r.height / 124);
                Quad(p - d, new Vector2(p.x + d.x, p.y - d.y), p + d, new Vector2(p.x - d.x, p.y + d.y), c, c, c, c);
            }
            void Line(Vector2 a, Vector2 b, float width, Color c)
            {
                Vector2 v = b - a;
                if (v.sqrMagnitude < .001f) return;
                Vector2 n = new Vector2(-v.y, v.x).normalized * width * r.height / 124;
                Quad(a - n, b - n, b + n, a + n, c, c, c, c);
            }
            Vector2 top = P(28, 59), l = P(4, 45), right = P(52, 45), mid = P(28, 31);
            Vector2 bl = P(4, 18), br = P(52, 18), bottom = P(28, 4);
            Vector2[] edge = { top, l, bl, bottom, br, right };
            Color white = new Color(.95f, .95f, .94f), orange = LuoApprovedMenuView.Orange;
            void Face(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color x, Color y)
            {
                Quad(a, b, c, d, x, x, y, y);
            }
            void Grid(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                for (int y = 0; y <= 6; y++) for (int x = 0; x <= 6; x++)
                    Dot(Vector2.Lerp(Vector2.Lerp(a, b, x / 6f), Vector2.Lerp(d, c, x / 6f), y / 6f), 2.8f, orange);
            }
            if (stage == 0)
            {
                foreach (var p in edge) Dot(p, 3.5f, white);
                Dot(mid, 3.5f, white); return;
            }
            if (stage == 2)
            {
                Grid(top, right, mid, l); Grid(l, mid, bottom, bl); Grid(mid, right, br, bottom); return;
            }
            if (stage >= 3)
            {
                Color a, b, c, d, e, f;
                if (stage == 3)
                {
                    a = new Color(.08f,.8f,1); b = new Color(.75f,.14f,1); c = new Color(.4f,.13f,.96f);
                    d = new Color(.08f,.58f,1); e = new Color(.94f,.1f,.8f); f = new Color(.2f,.28f,.9f);
                }
                else if (stage == 4)
                {
                    a = new Color(.65f,.65f,.65f); b = new Color(.36f,.36f,.36f); c = new Color(.42f,.42f,.42f);
                    d = new Color(.22f,.22f,.22f); e = new Color(.36f,.36f,.36f); f = new Color(.16f,.16f,.16f);
                }
                else if (stage == 5)
                {
                    a = new Color(1,.89f,.7f); b = new Color(1,.7f,.43f); c = new Color(.95f,.63f,.4f);
                    d = new Color(.62f,.35f,.2f); e = new Color(.85f,.54f,.33f); f = new Color(.47f,.28f,.18f);
                }
                else
                {
                    a = new Color(1,.78f,.53f,.36f); b = new Color(.7f,.35f,.85f,.14f); c = new Color(.8f,.48f,.65f,.2f);
                    d = new Color(.5f,.42f,.72f,.12f); e = new Color(1,.62f,.3f,.28f); f = new Color(.4f,.7f,.8f,.12f);
                }
                Face(top, right, mid, l, a, b); Face(l, mid, bottom, bl, c, d); Face(mid, right, br, bottom, e, f);
                if (stage < 6) return;
            }
            Color stroke = stage == 1 ? white : stage == 6 ? new Color(1,.76f,.58f,.85f) : new Color(1,.8f,.61f);
            float thickness = stage == 1 ? 1.2f : 2;
            for (int i = 0; i < 6; i++)
            {
                if (stage == 7) Line(edge[i], edge[(i + 1) % 6], 5, new Color(1,.45f,.12f,.25f));
                Line(edge[i], edge[(i + 1) % 6], thickness, stroke);
            }
            Line(l, mid, thickness, stroke); Line(right, mid, thickness, stroke); Line(mid, bottom, thickness, stroke);
            if (stage == 6) { Line(l, br, .8f, stroke); Line(right, bl, .8f, stroke); }
        }
    }
}
