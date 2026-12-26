using UnityEngine;
using UnityEngine.UI;

namespace UI.Tutorial
{
    /// <summary>Draws the backdrop, cutout and illuminated rim in a single non-interactive mesh.</summary>
    internal sealed class TutorialFocus : Graphic
    {
        private static readonly Color32 Edge = new(255, 188, 69, 255);
        private static readonly Color32 Highlight = new(255, 242, 192, 255);
        private static readonly Color32 Outline = new(20, 15, 10, 235);
        private readonly Vector2[] m_points = new Vector2[8];
        private readonly Vector2[] m_normals = new Vector2[8];
        private int m_count;
        private bool m_plot;
        private Color32 m_shade;

        internal void SetTarget(Rect bounds, Vector2[] plot, bool popup, bool waiting)
        {
            var shade = new Color32(16, 14, 11, waiting ? (byte)50 : popup ? (byte)79 : (byte)87);
            bool changed = !m_shade.Equals(shade) || m_plot != (plot != null);
            m_shade = shade;
            m_plot = plot != null;
            m_count = m_plot ? 4 : 8;
            if (m_plot)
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
                Quad(mesh, a, b, farB, farA, m_shade, m_shade);
                if (m_plot)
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
