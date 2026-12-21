using UnityEngine;

namespace CockroachCannon
{
    /// <summary>Signed distance in pixels (negative inside).</summary>
    public delegate float Sdf(float x, float y);

    /// <summary>Signed distance field primitives (pixel space, y up).</summary>
    public static class Sd
    {
        public static Sdf Circle(float cx, float cy, float r) =>
            (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        public static Sdf Ellipse(float cx, float cy, float rx, float ry) => (x, y) =>
        {
            float px = x - cx, py = y - cy;
            float k0 = Mathf.Sqrt(px * px / (rx * rx) + py * py / (ry * ry));
            float k1 = Mathf.Sqrt(px * px / (rx * rx * rx * rx) + py * py / (ry * ry * ry * ry));
            if (k1 < 1e-6f) return -Mathf.Min(rx, ry);
            return k0 * (k0 - 1f) / k1;
        };

        /// <summary>Rounded box centred on (cx, cy) with half extents and corner radius.</summary>
        public static Sdf Box(float cx, float cy, float hw, float hh, float r = 0f) => (x, y) =>
        {
            float qx = Mathf.Abs(x - cx) - hw + r;
            float qy = Mathf.Abs(y - cy) - hh + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        };

        /// <summary>Capsule-shaped thick line.</summary>
        public static Sdf Segment(float ax, float ay, float bx, float by, float r) => (x, y) =>
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float len2 = bax * bax + bay * bay;
            float h = len2 > 0f ? Mathf.Clamp01((pax * bax + pay * bay) / len2) : 0f;
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        };

        public static Sdf Polyline(float r, params Vector2[] pts)
        {
            var segs = new Sdf[pts.Length - 1];
            for (int i = 0; i < segs.Length; i++)
                segs[i] = Segment(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, r);
            return Union(segs);
        }

        public static Sdf Polygon(params Vector2[] v) => (x, y) =>
        {
            int n = v.Length;
            float dx0 = x - v[0].x, dy0 = y - v[0].y;
            float d = dx0 * dx0 + dy0 * dy0;
            float s = 1f;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                float ex = v[j].x - v[i].x, ey = v[j].y - v[i].y;
                float wx = x - v[i].x, wy = y - v[i].y;
                float t = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey));
                float bx = wx - ex * t, by = wy - ey * t;
                d = Mathf.Min(d, bx * bx + by * by);
                bool c1 = y >= v[i].y, c2 = y < v[j].y, c3 = ex * wy > ey * wx;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        };

        public static Vector2[] Star(float cx, float cy, int points, float outer, float inner, float rotDeg = 90f)
        {
            var pts = new Vector2[points * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = (rotDeg + i * 180f / points) * Mathf.Deg2Rad;
                float r = (i % 2 == 0) ? outer : inner;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        public static Sdf Union(params Sdf[] s) => (x, y) =>
        {
            float d = float.MaxValue;
            for (int i = 0; i < s.Length; i++) d = Mathf.Min(d, s[i](x, y));
            return d;
        };

        public static Sdf Intersect(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), b(x, y));
        public static Sdf Subtract(Sdf a, Sdf b) => (x, y) => Mathf.Max(a(x, y), -b(x, y));
        public static Sdf Shell(Sdf a, float halfThickness) => (x, y) => Mathf.Abs(a(x, y)) - halfThickness;

        /// <summary>Half plane: inside where y &lt; limit.</summary>
        public static Sdf Below(float limit) => (x, y) => y - limit;
        public static Sdf Above(float limit) => (x, y) => limit - y;
        public static Sdf RightOf(float limit) => (x, y) => limit - x;

        public static Sdf Rotate(Sdf s, float cx, float cy, float deg)
        {
            float c = Mathf.Cos(-deg * Mathf.Deg2Rad), sn = Mathf.Sin(-deg * Mathf.Deg2Rad);
            return (x, y) =>
            {
                float px = x - cx, py = y - cy;
                return s(cx + px * c - py * sn, cy + px * sn + py * c);
            };
        }
    }

    /// <summary>
    /// Tiny CPU rasteriser used to produce clean, anti-aliased, outlined cartoon sprites at runtime.
    /// No imported art is needed for the prototype; everything is painted from SDF shapes.
    /// </summary>
    public sealed class Painter
    {
        public readonly int W;
        public readonly int H;
        readonly Color[] buf;

        public Painter(int w, int h)
        {
            W = w;
            H = h;
            buf = new Color[w * h];
        }

        public Painter Fill(Sdf sdf, Color fill) => Fill(sdf, fill, fill, 0f);

        /// <summary>Paint a shape with an outline band of <paramref name="outlineWidth"/> pixels.</summary>
        public Painter Fill(Sdf sdf, Color fill, Color outline, float outlineWidth)
        {
            for (int y = 0; y < H; y++)
            {
                float fy = y + 0.5f;
                int row = y * W;
                for (int x = 0; x < W; x++)
                {
                    float d = sdf(x + 0.5f, fy);
                    float coverage = Mathf.Clamp01(0.5f - d);
                    if (coverage <= 0f) continue;
                    Color c = fill;
                    if (outlineWidth > 0f)
                    {
                        float inner = Mathf.Clamp01(0.5f - (d + outlineWidth));
                        c = Color.Lerp(outline, fill, inner);
                    }
                    float a = coverage * c.a;
                    if (a <= 0f) continue;
                    Color dst = buf[row + x];
                    float outA = a + dst.a * (1f - a);
                    if (outA <= 0f) continue;
                    float k = dst.a * (1f - a);
                    buf[row + x] = new Color(
                        (c.r * a + dst.r * k) / outA,
                        (c.g * a + dst.g * k) / outA,
                        (c.b * a + dst.b * k) / outA,
                        outA);
                }
            }
            return this;
        }

        public Texture2D ToTexture(string name, bool repeat = false)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp
            };
            tex.SetPixels(buf);
            tex.Apply(false, true);
            return tex;
        }

        public Sprite ToSprite(string name, Vector2 pivot, float pixelsPerUnit, Vector4 border = default, bool repeat = false)
        {
            Texture2D tex = ToTexture(name, repeat);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, W, H), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            s.name = name;
            return s;
        }
    }
}
