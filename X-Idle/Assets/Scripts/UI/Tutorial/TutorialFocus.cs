using UnityEngine;
using UnityEngine.UI;

namespace UI.Tutorial
{
    /// <summary>Non-interactive tutorial geometry, on the overlay or on the district floor.</summary>
    internal sealed class TutorialFocus : Graphic
    {
        private static readonly Color32 Edge = new(255, 188, 69, 255);
        private static readonly Color32 Highlight = new(255, 242, 192, 255);
        private static readonly Color32 Outline = new(20, 15, 10, 235);
        private readonly Vector2[] m_points = new Vector2[8];
        private readonly Vector2[] m_normals = new Vector2[8];
        private int m_count;
        private enum Style { Control, Vacant, Backdrop }
        private Style m_style;
        private Color32 m_shade;

        internal static SpriteRenderer CreateGround(Transform anchor, float width, bool cornersOnly)
        {
            // Match the district's painted plots. Draw in world space so opaque geometry hides the rear rim.
            const int size = 256;
            const int half = 116;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + .5f - size / 2);
                float dy = Mathf.Abs(y + .5f - size / 2);
                if (cornersOnly && Mathf.Min(dx, dy) < half * .58f)
                    continue;

                float d = Mathf.Abs(Mathf.Max(dx, dy) - half);
                if (d > 11)
                    continue;
                pixels[y * size + x] = d < 1 ? Highlight : d < 3 ? Edge : d < 4 ? Outline :
                    new Color32(255, 180, 40, (byte)((11f - d) * 16f));
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var marker = new GameObject("Tutorial Ground").AddComponent<SpriteRenderer>();
            marker.sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
                2 * half / (width * (cornersOnly ? 1.035f : 1f)), 0, SpriteMeshType.FullRect);
            marker.transform.SetParent(anchor, false);
            marker.transform.SetPositionAndRotation(anchor.position + Vector3.up * .08f, Quaternion.Euler(90, 0, 0));
            return marker;
        }

        internal void SetRaisedPlot(Vector2[] plot, float rise, float top)
        {
            // Extrude the diamond vertically, clipping the cutout at the actual roofline.
            int back = 0;
            for (int i = 1; i < 4; i++)
                if (plot[i].y > plot[back].y)
                    back = i;
            var left = plot[(back + 3) % 4];
            var right = plot[(back + 1) % 4];
            rise = Mathf.Max(1f, Mathf.Max(top - plot[back].y, rise));
            var peak = plot[back] + Vector2.up * rise;
            var highLeft = new Vector2(left.x, Mathf.Min(left.y + rise, top));
            var highRight = new Vector2(right.x, Mathf.Min(right.y + rise, top));
            bool changed = m_style != Style.Backdrop;
            int previousCount = m_count;
            m_style = Style.Backdrop;
            m_shade = new Color32(16, 14, 11, 87);
            m_count = 0;
            changed |= SetPoint(m_count++, plot[(back + 2) % 4]);
            changed |= SetPoint(m_count++, left);
            changed |= SetPoint(m_count++, highLeft);
            if (highLeft.y < top)
                changed |= SetPoint(m_count++, Vector2.Lerp(highLeft, peak, Mathf.InverseLerp(highLeft.y, peak.y, top)));
            if (highRight.y < top && top < peak.y)
                changed |= SetPoint(m_count++, Vector2.Lerp(highRight, peak, Mathf.InverseLerp(highRight.y, peak.y, top)));
            changed |= SetPoint(m_count++, highRight);
            changed |= SetPoint(m_count++, right);
            if (changed || previousCount != m_count)
                SetVerticesDirty();
        }

        internal void SetTarget(Rect bounds, Vector2[] plot, bool popup, bool waiting)
        {
            var shade = new Color32(16, 14, 11, waiting ? (byte)50 : popup ? (byte)79 : (byte)87);
            var style = plot != null ? Style.Vacant : Style.Control;
            bool changed = m_style != style || !m_shade.Equals(shade);
            m_style = style;
            m_shade = shade;
            m_count = plot != null ? 4 : 8;
            if (plot != null)
            {
                for (int i = 0; i < m_count; i++)
                {
                    changed |= SetPoint(i, plot[i]);
                }
            }
            else
            {
                float left = bounds.xMin - 3f;
                float right = bounds.xMax + 3f;
                float bottom = bounds.yMin - 3f;
                float top = bounds.yMax + 3f;
                float cut = Mathf.Min(9f, Mathf.Min(bounds.width, bounds.height) * .22f);
                changed |= SetPoint(0, new Vector2(left, bottom + cut));
                changed |= SetPoint(1, new Vector2(left, top - cut));
                changed |= SetPoint(2, new Vector2(left + cut, top));
                changed |= SetPoint(3, new Vector2(right - cut, top));
                changed |= SetPoint(4, new Vector2(right, top - cut));
                changed |= SetPoint(5, new Vector2(right, bottom + cut));
                changed |= SetPoint(6, new Vector2(right - cut, bottom));
                changed |= SetPoint(7, new Vector2(left + cut, bottom));
            }

            if (changed)
            {
                SetVerticesDirty();
            }
        }

        private bool SetPoint(int index, Vector2 point)
        {
            if (m_points[index] == point)
            {
                return false;
            }

            m_points[index] = point;
            return true;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (m_count == 0)
            {
                return;
            }

            var center = Vector2.zero;
            for (int i = 0; i < m_count; i++)
            {
                center += m_points[i];
                var previous = m_points[(i + m_count - 1) % m_count];
                var next = m_points[(i + 1) % m_count];
                var a = Vector2.Perpendicular((m_points[i] - previous).normalized);
                var b = Vector2.Perpendicular((next - m_points[i]).normalized);
                // A miter keeps the band equally wide on the camera's oblique plot edges.
                m_normals[i] = (a + b) / Mathf.Max(.25f, 1f + Vector2.Dot(a, b));
            }

            center /= m_count;
            float reach = rectTransform.rect.size.magnitude * 2f;
            for (int i = 0; i < m_count; i++)
            {
                int next = (i + 1) % m_count;
                var a = m_points[i];
                var b = m_points[next];
                // Extend the cutout's edges beyond the viewport, leaving the target at full brightness.
                var farA = a + (a - center).normalized * reach;
                var farB = b + (b - center).normalized * reach;
                if (m_style == Style.Backdrop)
                {
                    var clearShade = new Color32(16, 14, 11, 0);
                    var outerA = a + m_normals[i] * 10f;
                    var outerB = b + m_normals[next] * 10f;
                    Quad(mesh, a, b, outerB, outerA, clearShade, m_shade);
                    a = outerA;
                    b = outerB;
                }
                Quad(mesh, a, b, farB, farA, m_shade, m_shade);
                if (m_style == Style.Backdrop)
                    continue;
                if (m_style == Style.Vacant)
                {
                    var tint = new Color32(255, 180, 52, 35);
                    Quad(mesh, center, center, b, a, tint, tint);
                }

                var glow = new Color32(255, 180, 40, 61);
                var clear = new Color32(255, 180, 40, 0);
                Band(mesh, i, next, 3f, 10f, glow, clear);
                Band(mesh, i, next, -8f, -2f, clear, glow);
                Band(mesh, i, next, -3.2f, 3.2f, Outline, Outline);
                Band(mesh, i, next, -1.9f, 1.9f, Edge, Edge);
                Band(mesh, i, next, -.65f, .65f, Highlight, Highlight);
            }
        }

        private void Band(VertexHelper mesh, int i, int next, float inner, float outer, Color32 start, Color32 end)
        {
            var a = m_points[i];
            var b = m_points[next];
            var na = m_normals[i];
            var nb = m_normals[next];
            Quad(mesh, a + na * inner, b + nb * inner, b + nb * outer, a + na * outer, start, end);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color32 start, Color32 end)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(a, start, Vector2.zero);
            mesh.AddVert(b, start, Vector2.zero);
            mesh.AddVert(c, end, Vector2.zero);
            mesh.AddVert(d, end, Vector2.zero);
            mesh.AddTriangle(index, index + 2, index + 1);
            mesh.AddTriangle(index, index + 3, index + 2);
        }
    }
}
