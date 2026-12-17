using UnityEngine;
using UnityEngine.UI;

namespace LUO.GameFramework
{
    // Small, resolution-independent marks used by the approved menu.
    [AddComponentMenu("LUO/Menu Mark")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LuoMenuMark : MaskableGraphic
    {
        public enum Mark { Brand, Left, Right, Return, KeyFrame, Dot, Check }
        [SerializeField] private Mark mark;
        public Mark Shape { get => mark; set { mark = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            float w = mark == Mark.Brand ? 160 : 40;
            float h = mark == Mark.Brand ? 54 : 32;
            Vector2 P(float x, float y) => new Vector2(r.xMin + x / w * r.width, r.yMin + y / h * r.height);
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero);
                mesh.AddVert(c, color, Vector2.zero); mesh.AddVert(d, color, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i + 2, i + 3, i);
            }
            void Box(float x, float y, float X, float Y) => Quad(P(x, y), P(X, y), P(X, Y), P(x, Y));
            void Line(float x, float y, float X, float Y, float thickness)
            {
                Vector2 a = P(x, y), b = P(X, Y), delta = b - a;
                if (delta.sqrMagnitude < .001f) return;
                Vector2 n = new Vector2(-delta.y, delta.x).normalized * (thickness * r.height / h * .5f);
                Quad(a - n, b - n, b + n, a + n);
            }
            void Arc(float x, float y, float outer, float inner, float start, float end, int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    float a = Mathf.Lerp(start, end, i / (float)steps) * Mathf.Deg2Rad;
                    float b = Mathf.Lerp(start, end, (i + 1f) / steps) * Mathf.Deg2Rad;
                    Quad(P(x + outer * Mathf.Cos(a), y + outer * Mathf.Sin(a)), P(x + outer * Mathf.Cos(b), y + outer * Mathf.Sin(b)),
                        P(x + inner * Mathf.Cos(b), y + inner * Mathf.Sin(b)), P(x + inner * Mathf.Cos(a), y + inner * Mathf.Sin(a)));
                }
            }
            switch (mark)
            {
                case Mark.Brand:
                    Box(2, 0, 13, 54); Box(2, 0, 43, 11);
                    Box(48, 25, 59, 54); Box(88, 25, 99, 54); Arc(73.5f, 25, 25.5f, 14.5f, 180, 360, 32);
                    Arc(132, 27, 28, 17, 0, 360, 64);
                    break;
                case Mark.Dot:
                    for (int i = 0; i < 48; i++)
                    {
                        float a = i * Mathf.PI * 2 / 48, b = (i + 1) * Mathf.PI * 2 / 48;
                        int v = mesh.currentVertCount;
                        mesh.AddVert(P(20, 16), color, Vector2.zero);
                        mesh.AddVert(P(20 + 20 * Mathf.Cos(a), 16 + 16 * Mathf.Sin(a)), color, Vector2.zero);
                        mesh.AddVert(P(20 + 20 * Mathf.Cos(b), 16 + 16 * Mathf.Sin(b)), color, Vector2.zero);
                        mesh.AddTriangle(v, v + 1, v + 2);
                    }
                    break;
                case Mark.Left: Line(25, 29, 12, 16, 2.7f); Line(12, 16, 25, 3, 2.7f); break;
                case Mark.Right: Line(15, 29, 28, 16, 2.7f); Line(28, 16, 15, 3, 2.7f); break;
                case Mark.Check: Line(7, 16, 16, 7, 3.5f); Line(16, 7, 34, 26, 3.5f); break;
                case Mark.Return:
                    Line(32, 27, 32, 13, 2.4f); Line(32, 13, 7, 13, 2.4f);
                    Line(7, 13, 14, 20, 2.4f); Line(7, 13, 14, 6, 2.4f); break;
                case Mark.KeyFrame:
                    Line(4, 1, 36, 1, 1.6f); Line(4, 31, 36, 31, 1.6f);
                    Line(1, 4, 1, 28, 1.6f); Line(39, 4, 39, 28, 1.6f);
                    Line(1, 4, 4, 1, 1.6f); Line(36, 1, 39, 4, 1.6f);
                    Line(1, 28, 4, 31, 1.6f); Line(36, 31, 39, 28, 1.6f); break;
            }
        }
    }
}
