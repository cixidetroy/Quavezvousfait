using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Ce que la carte doit montrer en plus de l'état : la carte ou la personne tenue, ce qu'on survole, l'animation de la nuit.
    public class MapHold
    {
        public Card Card;
        public Traveler Pax;
        public string HoverEdge;
        public Route HoverRoute;
        public float Anim = -1; // 0..1 pendant la nuit
    }

    // Le plateau : la carte de l'époque (repère 838 x 488 des maquettes), les tronçons, les trajets et les véhicules en route.
    public class MapView
    {
        public const float W = 838, H = 488;

        public readonly RectTransform Root, Inner;
        readonly ShapeGraphic baseG, edgeG, routeG, cityG, tripG;
        readonly RectTransform labels;
        readonly Image border;

        public Action<PointerEventData> Clicked;
        public Action<Route, int> Cut;
        public Action<Route, Traveler> Unboard;

        GameState s;
        EraTheme th;

        public MapView(Transform parent, float x, float y)
        {
            Root = UIKit.Place(UIKit.Node("Carte", parent), x, y, W + 6, H + 6);
            border = UIKit.Rect(Root, "Bord", Color.black);
            UIKit.Stretch(border.rectTransform);
            Inner = UIKit.Place(UIKit.Node("Plateau", Root), 3, 3, W, H);
            Inner.gameObject.AddComponent<RectMask2D>();
            var hit = UIKit.Rect(Inner, "Zone de clic", new Color(0, 0, 0, 0), true);
            UIKit.Stretch(hit.rectTransform);
            Pointer.On(hit.gameObject).Click = e => Clicked?.Invoke(e);
            var vb = new Rect(0, 0, W, H);
            baseG = UIKit.Shape(Inner, "Fond de carte", 0, 0, W, H, vb);
            edgeG = UIKit.Shape(Inner, "Tronçons", 0, 0, W, H, vb);
            routeG = UIKit.Shape(Inner, "Trajets", 0, 0, W, H, vb);
            cityG = UIKit.Shape(Inner, "Villes", 0, 0, W, H, vb);
            tripG = UIKit.Shape(Inner, "Véhicules", 0, 0, W, H, vb);
            labels = UIKit.Stretch(UIKit.Node("Étiquettes", Inner));
        }

        // ---------------------------------------------------------------- géométrie

        public static Vector2 City(EpoqueData era, string key)
        {
            var v = era.Ville(key);
            return v != null ? new Vector2(v.x, v.y) : Vector2.zero;
        }

        public static List<Vector2> EdgePts(EpoqueData era, TronconData e)
        {
            if (e.points != null && e.points.Count >= 2) return e.points.Select(p => new Vector2(p.x, p.y)).ToList();
            Vector2 a = City(era, e.a), b = City(era, e.b), d = b - a;
            float len = Mathf.Max(0.001f, d.magnitude);
            var n = new Vector2(-d.y / len, d.x / len) * e.decalage;
            return new List<Vector2> { a + n, b + n };
        }

        // Tracé d'un tronçon dans le sens du voyage.
        public static List<Vector2> LegPts(EpoqueData era, Leg l)
        {
            var p = EdgePts(era, l.Edge);
            if (l.From != l.Edge.a) p.Reverse();
            return p;
        }

        public static Vector2 Along(List<Vector2> p, float f)
        {
            float tot = 0;
            for (int i = 1; i < p.Count; i++) tot += Vector2.Distance(p[i - 1], p[i]);
            float d = Mathf.Clamp01(f) * tot;
            for (int i = 1; i < p.Count; i++)
            {
                float l = Vector2.Distance(p[i - 1], p[i]);
                if (d <= l) return Vector2.Lerp(p[i - 1], p[i], l > 0 ? d / l : 0);
                d -= l;
            }
            return p[p.Count - 1];
        }

        // Distance du point au tracé, en ignorant ce qui est à moins de « dead » pixels de « ignore » (la ville de départ).
        public static float Distance(List<Vector2> p, Vector2 q, Vector2 ignore, float dead)
        {
            float best = float.MaxValue;
            for (int i = 1; i < p.Count; i++)
            {
                Vector2 a = p[i - 1], b = p[i];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 4f));
                for (int k = 0; k <= n; k++)
                {
                    var m = Vector2.Lerp(a, b, k / (float)n);
                    if (dead > 0 && Vector2.Distance(m, ignore) < dead) continue;
                    best = Mathf.Min(best, Vector2.Distance(m, q));
                }
            }
            return best;
        }

        public bool ToSvg(Vector2 screen, out Vector2 p)
        {
            p = Vector2.zero;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Inner, screen, null, out var local)) return false;
            var r = Inner.rect;
            p = new Vector2(local.x - r.xMin, r.yMax - local.y);
            return p.x >= 0 && p.y >= 0 && p.x <= W && p.y <= H;
        }

        // La carte se colle au tronçon compatible le plus proche du pointeur.
        public static TronconData NearestEdge(GameState s, Card c, Vector2 q, float max)
        {
            TronconData best = null;
            float bd = max;
            foreach (var e in s.Era.troncons)
            {
                var f = RouteBuilder.Check(s, c, e);
                if (!f.Ok) continue;
                float d = Distance(EdgePts(s.Era, e), q, City(s.Era, f.From), s.P.zoneMorteDepart);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        public static Route NearestRoute(GameState s, Traveler t, Vector2 q, float max)
        {
            Route best = null;
            float bd = max;
            foreach (var r in s.Routes)
            {
                if (t != null && !RouteBuilder.CheckPax(s, t, r).Ok) continue;
                foreach (var l in r.Legs)
                {
                    float d = Distance(EdgePts(s.Era, l.Edge), q, Vector2.zero, 0);
                    if (d < bd) { bd = d; best = r; }
                }
            }
            return best;
        }

        // ---------------------------------------------------------------- dessin

        public void Render(GameState state, EraTheme theme, MapHold h)
        {
            s = state; th = theme;
            var era = s.Era;
            foreach (var g in new[] { baseG, edgeG, routeG, cityG, tripG }) g.Clear();
            UIKit.Clear(labels);
            border.color = th.Ink;

            // fond : mer, terres, frontières, noms des pays
            baseG.Box(0, 0, W, H, th.Sea, Color.clear, 0);
            foreach (var d in era.terres) baseG.Path(d, th.Land, th.Ink, 2);
            foreach (var d in era.frontieres) baseG.Path(d, Color.clear, new Color(th.Ink.r, th.Ink.g, th.Ink.b, 0.5f), 1.3f, 6, 5);
            foreach (var l in era.etiquettes)
            {
                var t = UIKit.LabelAt(labels, l.texte, th.TitleFont, Mathf.RoundToInt(l.taille), th.Label, l.x, l.y - l.taille, 400, l.taille + 8,
                    TextAnchor.UpperLeft, l.italique ? FontStyle.Italic : FontStyle.Normal);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // la pollution se voit : arbres qui disparaissent, fumées, carte qui s'assombrit
            int su = s.SuieCount;
            int keep = Mathf.Max(0, era.arbres.Count - Mathf.RoundToInt(su * 1.6f));
            foreach (var a in era.arbres.Take(keep))
            {
                var tri = new[] { new Vector2(a.x, a.y - 8), new Vector2(a.x + 6, a.y + 3), new Vector2(a.x - 6, a.y + 3) };
                baseG.Polygon(tri, th.Tree);
                baseG.Polyline(tri, 1.3f, th.Ink, 0, 0, true);
                baseG.Line(new Vector2(a.x, a.y + 3), new Vector2(a.x, a.y + 7), 1.3f, th.Ink);
            }
            if (su > 0) baseG.Box(0, 0, W, H, new Color(0.08f, 0.08f, 0.08f, Mathf.Min(0.35f, su * 0.025f)), Color.clear, 0);
            foreach (var kv in s.Smoke)
            {
                var c = City(era, kv.Key);
                int n = Mathf.Min(5, kv.Value);
                for (int i = 0; i < n; i++)
                    baseG.Circle(new Vector2(c.x + 10 + i * 9, c.y - 16 - i * 9), 7 + i * 2, new Color(0.54f, 0.54f, 0.54f, 0.55f - i * 0.07f));
            }

            // tronçons : quand on tient une carte, seuls ceux où elle peut aller restent nets
            var ok = new Dictionary<string, CardFit>();
            if (h.Card != null && s.Phase == Phase.Day)
                foreach (var e in era.troncons) { var f = RouteBuilder.Check(s, h.Card, e); if (f.Ok) ok[e.cle] = f; }
            var onRoute = new HashSet<string>(s.Routes.SelectMany(r => r.Legs).Select(l => l.Edge.cle));
            foreach (var e in era.troncons)
            {
                bool faded = (h.Card != null && !ok.ContainsKey(e.cle) && !onRoute.Contains(e.cle)) || (h.Pax != null && !onRoute.Contains(e.cle));
                DrawEdge(e, faded ? 0.3f : (s.EdgeOpen(e) ? 1f : 0.4f), !s.EdgeOpen(e));
            }

            // trajets posés : couleur du trajet, étiquette par tronçon (cliquer = retirer), passagers à leur ville
            for (int ri = 0; ri < s.Routes.Count; ri++)
            {
                var r = s.Routes[ri];
                var col = th.Route(r.Color);
                var fit = h.Pax != null ? RouteBuilder.CheckPax(s, h.Pax, r) : null;
                bool dim = h.Pax != null && !(fit != null && fit.Ok);
                for (int i = 0; i < r.Legs.Count; i++)
                {
                    var l = r.Legs[i];
                    var pts = EdgePts(era, l.Edge);
                    if (fit != null && fit.Ok) routeG.Polyline(pts, h.HoverRoute == r ? 20 : 16, Fade(col, h.HoverRoute == r ? 0.45f : 0.25f));
                    routeG.Polyline(pts, 6, dim ? Fade(col, 0.35f) : col);
                    var mid = Along(pts, 0.5f);
                    int idx = i;
                    Badge(mid.x, mid.y - 4, l.Card.Name + " · " + l.Days + " j · " + RouteBuilder.Seats(r, i) + "/" + l.Card.T.places + "  ×",
                        dim ? Fade(col, 0.5f) : col, Color.white, () => Cut?.Invoke(r, idx));
                }
                var byCity = r.Pax.GroupBy(p => p.Ville);
                foreach (var g in byCity)
                {
                    var c = City(era, g.Key);
                    int j = 0;
                    foreach (var p in g)
                    {
                        var pax = p;
                        Badge(c.x + 64, c.y + 14 + (ri * 2 + j) * 20, Short(p) + " · " + era.Weekday(p.Delai) + "  ×", Color.white, col, () => Unboard?.Invoke(r, pax));
                        j++;
                    }
                }
                if (fit != null && fit.Ok)
                {
                    var m0 = Along(EdgePts(era, r.Legs[0].Edge), 0.5f);
                    Badge(m0.x, m0.y + 20, "Ici : " + era.NomVille(h.Pax.Ville) + ", " + era.Weekday(fit.Arrival) + " soir" + (fit.OnTime ? " · à l’heure" : " · en retard"),
                        Color.white, fit.OnTime ? col : th.Bad, null);
                }
            }

            // où peut aller la carte tenue
            foreach (var kv in ok)
            {
                var e = era.Troncon(kv.Key);
                var pts = EdgePts(era, e);
                bool over = h.HoverEdge == kv.Key;
                routeG.Polyline(pts, over ? 12 : 8, Fade(th.Hi, over ? 0.85f : 0.45f));
                var mid = Along(pts, 0.55f);
                Badge(mid.x, mid.y + 18, (kv.Value.Route != null ? "suite du trajet" : "nouveau trajet") + " · " + kv.Value.Days + " j",
                    over ? th.Hi : Color.white, over ? Color.white : th.Ink, null);
            }

            // villes
            foreach (var v in era.villes)
            {
                var c = new Vector2(v.x, v.y);
                bool big = v.cle == "bru", isEnd = h.Pax != null && h.Pax.Ville == v.cle;
                if (isEnd) cityG.Disc(c, 20, Color.clear, th.Hi, 4);
                cityG.Disc(c, big ? 10 : 7, big ? th.Bru : th.Paper, th.Ink, 2.5f);
                float lx = v.etiquetteAGauche ? v.x - 12 - 220 : v.x + 12;
                var t = UIKit.LabelAt(labels, v.nom, th.TitleFont, big ? 21 : 17, th.Ink, lx, v.y - 10 + v.decalageEtiquette - 22, 220, 26,
                    v.etiquetteAGauche ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = th.Paper; o.effectDistance = new Vector2(1.5f, -1.5f);
                if (big && (h.Card != null || h.Pax != null)) Badge(v.x, v.y + 24, "DÉPART", th.Ink, Color.white, null);
                if (isEnd) Badge(v.x, v.y - 34, "ARRIVÉE", th.Hi, Color.white, null);
            }

            // voyageurs en route : un véhicule par voyageur, qui avance chaque nuit
            for (int i = 0; i < s.Trips.Count; i++)
            {
                var tr = s.Trips[i];
                float el = s.Day - tr.T0 + (h.Anim >= 0 ? h.Anim : 0);
                int li = tr.LegAt(el, out float prog);
                var pos = Along(LegPts(era, tr.Legs[li]), Mathf.Max(0.12f, prog));
                pos += new Vector2((i % 3) * 6 - 6, (i / 3 % 3) * 6 - 6);
                Vehicle(tripG, pos, tr.Legs[li].Card.T.type, th.Route(tr.Color));
            }
        }

        void DrawEdge(TronconData e, float alpha, bool locked)
        {
            var pts = EdgePts(s.Era, e);
            switch (e.type)
            {
                case "road":
                    edgeG.Polyline(pts, 3, Fade(th.Road, alpha), locked ? 6 : 0, locked ? 6 : 0);
                    break;
                case "rail":
                    edgeG.Polyline(pts, 5, Fade(th.Rail, alpha), locked ? 4 : 0, locked ? 7 : 0);
                    edgeG.Polyline(pts, 2, Fade(th.RailInner, alpha), 5, 5);
                    break;
                case "sea":
                    edgeG.Polyline(pts, 2.5f, Fade(th.SeaLine, alpha), 2, 6);
                    break;
                default:
                    edgeG.Polyline(pts, 2, Fade(th.Air, alpha), 7, 5);
                    break;
            }
            if (locked)
            {
                var mid = Along(pts, 0.5f);
                Badge(mid.x, mid.y - 16, "à acheter · " + e.amelioration + " F", Color.white, th.Muted, null);
            }
        }

        static string Short(Traveler p)
        {
            var w = p.Who.Split(' ', ',');
            return w.Length > 0 && (w[0] == "M." || w[0] == "Mme" || w[0] == "Dr" || w[0] == "Pr") && w.Length > 1 ? w[0] + " " + w[1] : w[0];
        }

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        // Petite étiquette centrée sur (x, y) ; cliquable si onClick n'est pas nul.
        void Badge(float x, float y, string text, Color fill, Color ink, Action onClick)
        {
            var font = FontLib.Get(FontLib.Inter);
            var probe = UIKit.Label(labels, text, font, 11, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            probe.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = UIKit.FitWidth(probe) + 14;
            UnityEngine.Object.Destroy(probe.gameObject);
            var box = UIKit.MakeBox(labels, "Étiquette", x - w / 2, y - 10, w, 20, fill, th.Ink, 1.5f, 0, th.Ink);
            var t = UIKit.Label(box.Content, text, font, 11, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(t.rectTransform);
            if (onClick != null)
            {
                box.Fill.raycastTarget = true;
                var b = box.Root.gameObject.AddComponent<Button>();
                b.targetGraphic = box.Fill;
                b.onClick.AddListener(() => onClick());
            }
        }

        // Petit véhicule (placeholder en attendant les dessins) : disque à la couleur du trajet et silhouette du transport.
        public static void Vehicle(ShapeGraphic g, Vector2 c, string type, Color col)
        {
            g.Disc(c, 9, Color.white, col, 3);
            var ink = new Color(0.08f, 0.08f, 0.08f);
            switch (type)
            {
                case "sea":
                    g.Polyline(new[] { c + new Vector2(-6, 1), c + new Vector2(6, 1), c + new Vector2(3, 5), c + new Vector2(-3, 5) }, 1.5f, ink, 0, 0, true);
                    g.Line(c + new Vector2(0, 1), c + new Vector2(0, -6), 1.5f, ink);
                    break;
                case "rail":
                    g.Box(c.x - 6, c.y - 4, 12, 7, Color.clear, ink, 1.5f);
                    g.Circle(c + new Vector2(-3, 5), 1.5f, ink); g.Circle(c + new Vector2(3, 5), 1.5f, ink);
                    break;
                case "air":
                    g.Line(c + new Vector2(-6, 0), c + new Vector2(6, 0), 1.8f, ink);
                    g.Line(c + new Vector2(1, -5), c + new Vector2(-1, 5), 1.8f, ink);
                    break;
                default:
                    g.Box(c.x - 6, c.y - 4, 10, 6, Color.clear, ink, 1.5f);
                    g.Circle(c + new Vector2(-3, 4), 1.8f, ink); g.Circle(c + new Vector2(3, 4), 1.8f, ink);
                    break;
            }
        }
    }
}
