using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 1840 illustré (28 nov.) : une bande d'image (rail, route, eau) répétée le long de tracés courbes, dans le même repère que
    // ShapeGraphic (type SVG, y vers le bas, viewBox étiré sur le rectangle). La bande garde ses proportions : un motif fait
    // « épaisseur × (largeur / hauteur de l'image) » de long, et se répète sans être étiré.
    [RequireComponent(typeof(CanvasRenderer))]
    public class StripGraphic : MaskableGraphic
    {
        public Rect viewBox = new Rect(0, 0, 100, 100);
        public Texture tex;

        readonly List<(List<Vector2> pts, float width, Color color)> strips = new List<(List<Vector2>, float, Color)>();

        public override Texture mainTexture => tex != null ? tex : s_WhiteTexture;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Clear()
        {
            strips.Clear();
            SetVerticesDirty();
        }

        public void Add(List<Vector2> pts, float width, Color c)
        {
            if (pts == null || pts.Count < 2) return;
            strips.Add((pts, width, c));
            SetVerticesDirty();
        }

        Vector2 ToLocal(Vector2 p)
        {
            var r = rectTransform.rect;
            return new Vector2(r.xMin + (p.x - viewBox.x) / viewBox.width * r.width, r.yMax - (p.y - viewBox.y) / viewBox.height * r.height);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float ws = Mathf.Min(r.width / viewBox.width, r.height / viewBox.height);
            float aspect = tex != null && tex.height > 0 ? tex.width / (float)tex.height : 8f;
            foreach (var (svg, width, col) in strips)
            {
                var pts = new List<Vector2>(svg.Count);
                foreach (var p in svg)
                {
                    var q = ToLocal(p);
                    if (pts.Count == 0 || (pts[pts.Count - 1] - q).sqrMagnitude > 0.01f) pts.Add(q);
                }
                if (pts.Count < 2) continue;
                float half = width * ws / 2, tile = Mathf.Max(1f, width * ws * aspect), dist = 0;
                var c = col * color;
                int start = vh.currentVertCount;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 a = pts[Mathf.Max(0, i - 1)], b = pts[Mathf.Min(pts.Count - 1, i + 1)], dir = (b - a).normalized;
                    var n = new Vector2(-dir.y, dir.x) * half;
                    if (i > 0) dist += Vector2.Distance(pts[i - 1], pts[i]);
                    float u = dist / tile;
                    vh.AddVert(pts[i] + n, c, new Vector2(u, 1));
                    vh.AddVert(pts[i] - n, c, new Vector2(u, 0));
                    if (i > 0)
                    {
                        int k = start + 2 * i;
                        vh.AddTriangle(k - 2, k - 1, k);
                        vh.AddTriangle(k - 1, k + 1, k);
                    }
                }
            }
        }
    }
}
