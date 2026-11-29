using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Dessin vectoriel simple dans l'UI (polygones remplis, traits pointillés, disques),
    // dans un repère type SVG (y vers le bas) défini par viewBox. Sert de placeholder
    // pour la carte, le ciel, le patron et l'horloge en attendant les dessins.
    [RequireComponent(typeof(CanvasRenderer))]
    public class ShapeGraphic : MaskableGraphic
    {
        public enum FitMode { Stretch, Slice }

        public Rect viewBox = new Rect(0, 0, 100, 100);
        public FitMode fit = FitMode.Stretch;

        enum Kind { Polygon, Polyline, Circle }

        class Shape
        {
            public Kind kind;
            public List<Vector2> pts;
            public Color color;
            public float width, dash, gap, radius;
            public Vector2 center;
            public bool closed;
        }

        readonly List<Shape> shapes = new List<Shape>();

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Clear()
        {
            shapes.Clear();
            SetVerticesDirty();
        }

        public void Polygon(IList<Vector2> pts, Color c)
        {
            shapes.Add(new Shape { kind = Kind.Polygon, pts = new List<Vector2>(pts), color = c });
            SetVerticesDirty();
        }

        public void Polyline(IList<Vector2> pts, float width, Color c, float dash = 0, float gap = 0, bool closed = false)
        {
            shapes.Add(new Shape { kind = Kind.Polyline, pts = new List<Vector2>(pts), width = width, color = c, dash = dash, gap = gap, closed = closed });
            SetVerticesDirty();
        }

        public void Circle(Vector2 center, float r, Color c)
        {
            shapes.Add(new Shape { kind = Kind.Circle, center = center, radius = r, color = c });
            SetVerticesDirty();
        }

        // Remplit et/ou contoure un chemin SVG (commandes M L H V C Q Z). Comme en SVG,
        // le remplissage ferme toujours la forme, le contour seulement si le chemin finit par Z.
        public void Path(string d, Color fill, Color stroke, float strokeWidth, float dash = 0, float gap = 0)
        {
            foreach (var sub in SvgPath.Parse(d))
            {
                if (fill.a > 0 && sub.Count >= 3) Polygon(sub, fill);
                if (strokeWidth > 0 && stroke.a > 0 && sub.Count >= 2) Polyline(sub, strokeWidth, stroke, dash, gap, sub.Closed);
            }
        }

        public void Box(float x, float y, float w, float h, Color fill, Color stroke, float strokeWidth)
        {
            var pts = new[] { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h) };
            if (fill.a > 0) Polygon(pts, fill);
            if (strokeWidth > 0 && stroke.a > 0) Polyline(pts, strokeWidth, stroke, 0, 0, true);
        }

        // Un cercle vide : seulement le trait (Disc avec un fond transparent donnerait un disque plein de la couleur du trait).
        public void Ring(Vector2 c, float r, Color stroke, float strokeWidth)
        {
            var pts = new List<Vector2>(48);
            for (int k = 0; k < 48; k++) { float a = k * Mathf.PI * 2f / 48; pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            Polyline(pts, strokeWidth, stroke, 0, 0, true);
        }

        public void Disc(Vector2 c, float r, Color fill, Color stroke, float strokeWidth)
        {
            if (strokeWidth > 0 && stroke.a > 0) Circle(c, r + strokeWidth / 2f, stroke);
            if (fill.a > 0) Circle(c, Mathf.Max(0, r - strokeWidth / 2f), fill);
        }

        public void Ellipse(Vector2 c, float rx, float ry, Color fill, Color stroke, float strokeWidth)
        {
            var pts = new List<Vector2>(32);
            for (int k = 0; k < 32; k++)
            {
                float a = k / 32f * Mathf.PI * 2f;
                pts.Add(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
            }
            if (fill.a > 0) Polygon(pts, fill);
            if (strokeWidth > 0 && stroke.a > 0) Polyline(pts, strokeWidth, stroke, 0, 0, true);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color c) => Polyline(new[] { a, b }, width, c);

        public float Scale
        {
            get
            {
                var r = rectTransform.rect;
                float sx = r.width / Mathf.Max(0.0001f, viewBox.width), sy = r.height / Mathf.Max(0.0001f, viewBox.height);
                return fit == FitMode.Slice ? Mathf.Max(sx, sy) : Mathf.Min(sx, sy);
            }
        }

        // Point du repère SVG -> point local du RectTransform.
        public Vector2 ToLocal(Vector2 p)
        {
            var r = rectTransform.rect;
            if (fit == FitMode.Stretch)
            {
                return new Vector2(
                    r.xMin + (p.x - viewBox.x) / viewBox.width * r.width,
                    r.yMax - (p.y - viewBox.y) / viewBox.height * r.height);
            }
            float s = Scale;
            return new Vector2(
                r.center.x + (p.x - (viewBox.x + viewBox.width / 2f)) * s,
                r.center.y - (p.y - (viewBox.y + viewBox.height / 2f)) * s);
        }

        float WidthScale => fit == FitMode.Stretch
            ? Mathf.Min(rectTransform.rect.width / viewBox.width, rectTransform.rect.height / viewBox.height)
            : Scale;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float ws = WidthScale;
            foreach (var s in shapes)
            {
                var c = s.color * color;
                switch (s.kind)
                {
                    case Kind.Polygon: EmitPolygon(vh, s.pts, c); break;
                    case Kind.Polyline: EmitPolyline(vh, s, c, ws); break;
                    case Kind.Circle: EmitCircle(vh, ToLocal(s.center), s.radius * ws, c); break;
                }
            }
        }

        void EmitPolygon(VertexHelper vh, List<Vector2> svgPts, Color c)
        {
            var pts = new List<Vector2>(svgPts.Count);
            foreach (var p in svgPts)
            {
                var q = ToLocal(p);
                if (pts.Count == 0 || (pts[pts.Count - 1] - q).sqrMagnitude > 0.0001f) pts.Add(q);
            }
            if (pts.Count > 2 && (pts[0] - pts[pts.Count - 1]).sqrMagnitude < 0.0001f) pts.RemoveAt(pts.Count - 1);
            if (pts.Count < 3) return;
            var tris = Triangulate(pts);
            int start = vh.currentVertCount;
            foreach (var p in pts) vh.AddVert(p, c, Vector2.zero);
            for (int i = 0; i + 2 < tris.Count; i += 3) vh.AddTriangle(start + tris[i], start + tris[i + 1], start + tris[i + 2]);
        }

        void EmitPolyline(VertexHelper vh, Shape s, Color c, float ws)
        {
            var pts = new List<Vector2>();
            foreach (var p in s.pts) pts.Add(ToLocal(p));
            if (s.closed && pts.Count > 2) pts.Add(pts[0]);
            float w = s.width * ws, dash = s.dash * ws, gap = s.gap * ws;
            bool dashed = dash > 0 && gap > 0;
            float phase = 0; // distance parcourue dans le motif
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.0001f) continue;
                if (!dashed) { EmitSegment(vh, a, b, w, c); continue; }
                float t = 0;
                while (t < len)
                {
                    // 29 nov. (soir) : la phase reste dans [0, période) et le pas jamais nul (avant : sur un long pointillé, l'arrondi
                    // donnait un pas de 0 et la boucle ne finissait plus)
                    float period = dash + gap, inPeriod = phase % period;
                    bool on = inPeriod < dash - 1e-4f;
                    float step = Mathf.Min(len - t, on ? dash - inPeriod : period - inPeriod);
                    if (step < 1e-4f) step = Mathf.Min(len - t, 1e-3f);
                    if (on) EmitSegment(vh, Vector2.Lerp(a, b, t / len), Vector2.Lerp(a, b, (t + step) / len), w, c);
                    t += step;
                    phase = (phase + step) % period;
                }
            }
            // petites rondelles aux jointures pour éviter les trous
            if (!dashed && pts.Count > 2)
                for (int i = 1; i < pts.Count - 1; i++) EmitCircle(vh, pts[i], w / 2f, c, 8);
        }

        static void EmitSegment(VertexHelper vh, Vector2 a, Vector2 b, float w, Color c)
        {
            var n = new Vector2(-(b.y - a.y), b.x - a.x).normalized * (w / 2f);
            int i = vh.currentVertCount;
            vh.AddVert(a + n, c, Vector2.zero);
            vh.AddVert(b + n, c, Vector2.zero);
            vh.AddVert(b - n, c, Vector2.zero);
            vh.AddVert(a - n, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        static void EmitCircle(VertexHelper vh, Vector2 center, float r, Color c, int seg = 24)
        {
            int i0 = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int k = 0; k <= seg; k++)
            {
                float a = k / (float)seg * Mathf.PI * 2f;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, c, Vector2.zero);
            }
            for (int k = 1; k <= seg; k++) vh.AddTriangle(i0, i0 + k, i0 + k + 1);
        }

        // Triangulation par oreilles (polygones simples, concaves acceptés).
        static List<int> Triangulate(List<Vector2> p)
        {
            var res = new List<int>();
            int n = p.Count;
            float area = 0;
            for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            var idx = new List<int>();
            for (int i = 0; i < n; i++) idx.Add(area > 0 ? i : n - 1 - i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = p[ia], b = p[ib], c = p[ic];
                    if (Cross(a, b, c) <= 0) continue;
                    bool inside = false;
                    foreach (int j in idx)
                    {
                        if (j == ia || j == ib || j == ic) continue;
                        if (InTri(p[j], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    res.Add(ia); res.Add(ib); res.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(a, b, p), d2 = Cross(b, c, p), d3 = Cross(c, a, p);
            return d1 >= 0 && d2 >= 0 && d3 >= 0;
        }
    }

    public class SubPath : List<Vector2>
    {
        public bool Closed;
    }

    // Lecteur minimal de chemins SVG : M L H V C Q Z (absolus et relatifs).
    public static class SvgPath
    {
        static readonly Regex Token = new Regex(@"[MmLlHhVvCcQqZz]|-?\d*\.?\d+(?:[eE]-?\d+)?");

        public static List<SubPath> Parse(string d)
        {
            var result = new List<SubPath>();
            var tokens = new List<string>();
            foreach (Match m in Token.Matches(d)) tokens.Add(m.Value);
            SubPath cur = null;
            Vector2 pos = Vector2.zero, start = Vector2.zero;
            char cmd = 'M';
            int i = 0;
            float Num() => float.Parse(tokens[i++], CultureInfo.InvariantCulture);
            bool NextIsNum() => i < tokens.Count && !char.IsLetter(tokens[i][0]);

            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i][0])) cmd = tokens[i++][0];
                else if (char.ToUpperInvariant(cmd) == 'Z') { i++; continue; } // nombre orphelin après Z
                bool rel = char.IsLower(cmd);
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M':
                    {
                        var p = new Vector2(Num(), Num());
                        pos = rel ? pos + p : p;
                        start = pos;
                        cur = new SubPath { pos };
                        result.Add(cur);
                        cmd = rel ? 'l' : 'L'; // paires suivantes = lignes
                        break;
                    }
                    case 'L':
                    {
                        var p = new Vector2(Num(), Num());
                        pos = rel ? pos + p : p;
                        cur?.Add(pos);
                        break;
                    }
                    case 'H':
                    {
                        float x = Num();
                        pos = new Vector2(rel ? pos.x + x : x, pos.y);
                        cur?.Add(pos);
                        break;
                    }
                    case 'V':
                    {
                        float y = Num();
                        pos = new Vector2(pos.x, rel ? pos.y + y : y);
                        cur?.Add(pos);
                        break;
                    }
                    case 'C':
                    {
                        var c1 = new Vector2(Num(), Num());
                        var c2 = new Vector2(Num(), Num());
                        var e = new Vector2(Num(), Num());
                        if (rel) { c1 += pos; c2 += pos; e += pos; }
                        for (int k = 1; k <= 10; k++)
                        {
                            float t = k / 10f, u = 1 - t;
                            cur?.Add(u * u * u * pos + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * e);
                        }
                        pos = e;
                        break;
                    }
                    case 'Q':
                    {
                        var c1 = new Vector2(Num(), Num());
                        var e = new Vector2(Num(), Num());
                        if (rel) { c1 += pos; e += pos; }
                        for (int k = 1; k <= 8; k++) cur?.Add(QuadPoint(pos, c1, e, k / 8f));
                        pos = e;
                        break;
                    }
                    case 'Z':
                        if (cur != null) cur.Closed = true;
                        pos = start;
                        break;
                    default:
                        if (NextIsNum()) i++; // commande non gérée : on saute ses nombres
                        break;
                }
            }
            return result;
        }

        // Courbe de Bézier quadratique échantillonnée (tracés des voyages).
        public static List<Vector2> Quad(Vector2 a, Vector2 c, Vector2 b, int steps = 24)
        {
            var pts = new List<Vector2>(steps + 1);
            for (int k = 0; k <= steps; k++) pts.Add(QuadPoint(a, c, b, k / (float)steps));
            return pts;
        }

        public static Vector2 QuadPoint(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            float u = 1 - t;
            return u * u * a + 2 * u * t * c + t * t * b;
        }
    }
}
