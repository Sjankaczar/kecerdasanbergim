using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>Multi-stop colour ramp sampled along the local Y axis of a HUD shape.</summary>
    public struct HudGradient
    {
        private readonly Color[] colors;
        private readonly float[] stops;

        private HudGradient(Color[] colors, float[] stops)
        {
            this.colors = colors;
            this.stops = stops;
        }

        public static HudGradient Solid(Color color)
        {
            return new HudGradient(new[] { color }, new[] { 0f });
        }

        public static HudGradient Vertical(Color[] colors, float[] stops)
        {
            return new HudGradient(colors, stops);
        }

        public Color Sample(float t)
        {
            if (colors == null || colors.Length == 0) return Color.white;
            if (colors.Length == 1) return colors[0];

            t = Mathf.Clamp01(t);
            for (int i = 1; i < colors.Length; i++)
            {
                float previous = stops[i - 1];
                float next = stops[i];
                if (t > next) continue;
                float span = next - previous;
                float local = span <= Mathf.Epsilon ? 1f : (t - previous) / span;
                return Color.Lerp(colors[i - 1], colors[i], local);
            }
            return colors[colors.Length - 1];
        }
    }

    /// <summary>Design-space helpers. Shapes are authored against a 960 x 300 board with Y pointing down.</summary>
    public static class HudDesign
    {
        public const float Width = 960f;
        public const float Height = 300f;

        /// <summary>Maps a design-space point (Y down from the top edge) to a top-left pivoted UI rect with Y up.</summary>
        public static Vector2 Point(float x, float y)
        {
            return new Vector2(x, -y);
        }

        public static Vector2[] Polygon(params float[] values)
        {
            Vector2[] points = new Vector2[values.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = Point(values[i * 2], values[i * 2 + 1]);
            return points;
        }
    }

    /// <summary>Filled convex polygon with an optional miter outline and a horizontal reveal for bar fills.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudPolygon : MaskableGraphic
    {
        public Vector2[] points = new Vector2[0];
        public HudGradient fill = HudGradient.Solid(Color.white);
        public Color outlineColor = Color.black;
        public float outlineWidth;
        public float revealMinX;
        public float revealMaxX;

        private float ratio = 1f;

        public float Ratio
        {
            get { return ratio; }
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Abs(clamped - ratio) < 0.0005f) return;
                ratio = clamped;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (points == null || points.Length < 3) return;

            Vector2[] shape = points;
            if (ratio < 1f)
            {
                bool explicitAxis = revealMaxX > revealMinX;
                float min = explicitAxis ? revealMinX : FindExtreme(shape, false);
                float max = explicitAxis ? revealMaxX : FindExtreme(shape, true);
                shape = ClipLeft(shape, Mathf.Lerp(min, max, ratio));
            }
            if (shape.Length < 3) return;

            if (outlineWidth > 0f)
                Emit(vertices, Expand(shape, outlineWidth), HudGradient.Solid(outlineColor));
            Emit(vertices, shape, fill);
        }

        private static void Emit(VertexHelper vertices, Vector2[] shape, HudGradient gradient)
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < shape.Length; i++)
            {
                minY = Mathf.Min(minY, shape[i].y);
                maxY = Mathf.Max(maxY, shape[i].y);
            }
            float span = Mathf.Max(Mathf.Epsilon, maxY - minY);

            int first = vertices.currentVertCount;
            for (int i = 0; i < shape.Length; i++)
                vertices.AddVert(shape[i], gradient.Sample((maxY - shape[i].y) / span), Vector2.zero);

            for (int i = 1; i < shape.Length - 1; i++)
                vertices.AddTriangle(first, first + i, first + i + 1);
        }

        private static float FindExtreme(Vector2[] shape, bool maximum)
        {
            float value = maximum ? float.MinValue : float.MaxValue;
            for (int i = 0; i < shape.Length; i++)
                value = maximum ? Mathf.Max(value, shape[i].x) : Mathf.Min(value, shape[i].x);
            return value;
        }

        private static Vector2[] ClipLeft(Vector2[] shape, float limit)
        {
            var result = new System.Collections.Generic.List<Vector2>(shape.Length + 2);
            for (int i = 0; i < shape.Length; i++)
            {
                Vector2 current = shape[i];
                Vector2 next = shape[(i + 1) % shape.Length];
                bool currentInside = current.x <= limit;
                bool nextInside = next.x <= limit;

                if (currentInside) result.Add(current);
                if (currentInside == nextInside) continue;

                float delta = next.x - current.x;
                float t = Mathf.Abs(delta) < Mathf.Epsilon ? 0f : (limit - current.x) / delta;
                result.Add(Vector2.Lerp(current, next, t));
            }
            return result.ToArray();
        }

        private static Vector2[] Expand(Vector2[] shape, float width)
        {
            int count = shape.Length;
            var result = new Vector2[count];

            float area = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = shape[i];
                Vector2 b = shape[(i + 1) % count];
                area += a.x * b.y - b.x * a.y;
            }

            float sign = area < 0f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                Vector2 previous = shape[(i + count - 1) % count];
                Vector2 current = shape[i];
                Vector2 next = shape[(i + 1) % count];

                Vector2 before = Outward((current - previous).normalized, sign);
                Vector2 after = Outward((next - current).normalized, sign);
                Vector2 bisector = before + after;
                if (bisector.sqrMagnitude < 0.000001f) bisector = after;
                bisector.Normalize();

                float projection = Vector2.Dot(bisector, after);
                float scale = projection < 0.25f ? 4f : Mathf.Min(1f / projection, 4f);
                result[i] = current + bisector * (width * scale);
            }
            return result;
        }

        private static Vector2 Outward(Vector2 direction, float sign)
        {
            return new Vector2(-direction.y * sign, direction.x * sign);
        }
    }

    /// <summary>Filled circle with an optional outline, used for the level medallion rings.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudDisc : MaskableGraphic
    {
        public Vector2 center;
        public float radius = 10f;
        public HudGradient fill = HudGradient.Solid(Color.white);
        public bool radial;
        public Color outlineColor = Color.black;
        public float outlineWidth;
        public int segments = 64;

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (radius <= 0f) return;

            if (outlineWidth > 0f)
                Emit(vertices, center, radius + outlineWidth, HudGradient.Solid(outlineColor), radius + outlineWidth);
            Emit(vertices, center, radius, fill, radius);
        }

        private void Emit(VertexHelper vertices, Vector2 discCenter, float discRadius, HudGradient gradient, float halfSpan)
        {
            int count = Mathf.Max(8, segments);
            float minY = discCenter.y - halfSpan;
            float span = Mathf.Max(Mathf.Epsilon, halfSpan * 2f);

            int centerIndex = vertices.currentVertCount;
            vertices.AddVert(discCenter, Sample(gradient, discCenter, discCenter, discRadius, minY, span), Vector2.zero);
            for (int i = 0; i <= count; i++)
            {
                float angle = Mathf.PI * 2f * i / count;
                Vector2 point = discCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * discRadius;
                vertices.AddVert(point, Sample(gradient, discCenter, point, discRadius, minY, span), Vector2.zero);
            }

            for (int i = 0; i < count; i++)
                vertices.AddTriangle(centerIndex, centerIndex + i + 1, centerIndex + i + 2);
        }

        private Color Sample(HudGradient gradient, Vector2 discCenter, Vector2 point, float discRadius, float minY, float span)
        {
            if (!radial)
                return gradient.Sample((minY + span - point.y) / span);
            float distance = Vector2.Distance(point, discCenter) / Mathf.Max(Mathf.Epsilon, discRadius);
            return gradient.Sample(distance);
        }
    }

    /// <summary>Thick arc used for the EXP progress ring inside the level medallion.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HudArc : MaskableGraphic
    {
        public Vector2 center;
        public float radius = 84f;
        public float thickness = 14f;
        public float startAngle = 135f;
        public HudGradient fill = HudGradient.Solid(Color.white);
        public int segments = 64;

        private float sweep = 135f;

        public float Sweep
        {
            get { return sweep; }
            set
            {
                if (Mathf.Abs(sweep - value) < 0.05f) return;
                sweep = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (radius <= 0f || thickness <= 0f || Mathf.Abs(sweep) < 0.01f) return;

            float inner = Mathf.Max(0f, radius - thickness * 0.5f);
            float outer = radius + thickness * 0.5f;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep) / 4f), 2, Mathf.Max(2, segments));

            int first = vertices.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = (startAngle + sweep * t) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                Color color = fill.Sample(t);
                vertices.AddVert(center + direction * inner, color, Vector2.zero);
                vertices.AddVert(center + direction * outer, color, Vector2.zero);
            }

            for (int i = 0; i < steps; i++)
            {
                int index = first + i * 2;
                vertices.AddTriangle(index, index + 1, index + 2);
                vertices.AddTriangle(index + 1, index + 3, index + 2);
            }
        }
    }
}
