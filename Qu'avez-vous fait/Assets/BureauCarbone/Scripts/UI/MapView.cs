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
        public string Focus;    // la ville du voyageur au guichet : cercle bleu, nom surligné en bleu
        public float Anim = -1; // 0..1 pendant la nuit
    }

    // Le plateau : la carte de l'époque (repère 838 x 488 des maquettes), les tronçons, les trajets et les véhicules en route.
    public class MapView
    {
        public const float W = 838, H = 488;

        public readonly RectTransform Root, Inner;
        readonly ShapeGraphic baseG, edgeG, routeG, cityG, tripG;
        readonly RectTransform labels;
        readonly Image border, fog;

        public Action<PointerEventData> Clicked;
        public Action<Route, int> Cut;
        public Action<Route, Traveler> Unboard;
        public Action<Route, Traveler> SeatClick;  // rond d'une place : voyageur assis, ou null si la place est libre
        public Func<Traveler, Art> FaceOf;         // visage du voyageur dans son rond

        GameState s;
        EraTheme th;

        // Dessin de la carte par Melissa (map.png) : il remplace les terres, les villes et leurs noms dessinés en code.
        readonly Art art;
        readonly float frameW, frameH, k, offX, offY;
        public bool Drawn => art != null;

        // Centre des villes dans map.png (fichier 1920 x 1080 de Melissa).
        static readonly Dictionary<string, Vector2> ArtCities = new Dictionary<string, Vector2>
        {
            ["lon"] = new Vector2(192, 77), ["anv"] = new Vector2(821, 81), ["ost"] = new Vector2(545, 192),
            ["lie"] = new Vector2(1041, 208), ["gan"] = new Vector2(695, 284), ["bru"] = new Vector2(884, 375),
            ["lil"] = new Vector2(565, 415), ["nam"] = new Vector2(1003, 531), ["par"] = new Vector2(515, 635)
        };

        public MapView(Transform parent, float x, float y) : this(parent, x, y, W + 6, H + 6, null) { }

        // Le plateau garde son repère 838 x 488 ; il est agrandi pour remplir le cadre (w x h).
        public MapView(Transform parent, float x, float y, float w, float h, Art drawing, Art legend = null)
        {
            art = drawing;
            frameW = w; frameH = h;
            Root = UIKit.Place(UIKit.Node("Carte", parent), x, y, w, h);
            border = UIKit.Rect(Root, "Bord", Color.black);
            UIKit.Stretch(border.rectTransform);
            if (art != null)
            {
                border.color = Color.clear;
                UIKit.Stretch(MelissaArt.Image(Root, art, 0, 0, w, h, "Dessin de Melissa").rectTransform);
            }
            fog = UIKit.Rect(Root, "Fumée", Color.clear);
            UIKit.Stretch(fog.rectTransform, 6, 6, 6, 6);
            float pad = art != null ? 0 : 3;
            k = Mathf.Min((w - 2 * pad) / W, (h - 2 * pad) / H);
            offX = (w - W * k) / 2;
            offY = (h - H * k) / 2;
            Inner = UIKit.Place(UIKit.Node("Plateau", Root), offX, offY, W, H);
            Inner.localScale = new Vector3(k, k, 1);
            Inner.gameObject.AddComponent<RectMask2D>();
            if (art != null) Legend(Root, 16, h - 122 - 16);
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

        // Avec le dessin de Melissa, les villes prennent sa place sur le dessin, et les tronçons y vont tout droit.
        public void FitCitiesToDrawing(EpoqueData era)
        {
            if (art == null) return;
            foreach (var v in era.villes)
            {
                if (!ArtCities.TryGetValue(v.cle, out var src)) continue;
                var f = MelissaArt.Map(art, src, 0, 0, frameW, frameH);
                v.x = (f.x - offX) / k;
                v.y = (f.y - offY) / k;
            }
            foreach (var e in era.troncons) e.points = new List<PointData>();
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
            border.color = art != null ? Color.clear : th.Ink;
            int su = s.SuieCount;
            if (art == null)
            {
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
                int keep = Mathf.Max(0, era.arbres.Count - Mathf.RoundToInt(su * 1.6f));
                foreach (var a in era.arbres.Take(keep))
                {
                    var tri = new[] { new Vector2(a.x, a.y - 8), new Vector2(a.x + 6, a.y + 3), new Vector2(a.x - 6, a.y + 3) };
                    baseG.Polygon(tri, th.Tree);
                    baseG.Polyline(tri, 1.3f, th.Ink, 0, 0, true);
                    baseG.Line(new Vector2(a.x, a.y + 3), new Vector2(a.x, a.y + 7), 1.3f, th.Ink);
                }
            }
            // sur le dessin, la fumée assombrit tout le cadre
            fog.color = new Color(0.08f, 0.08f, 0.08f, su > 0 ? Mathf.Min(0.35f, su * 0.025f) : 0);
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
                    if (fit != null && fit.Ok) routeG.Polyline(pts, h.HoverRoute == r ? 20 : 16, Fade(fit.WrongCity ? th.Bad : col, h.HoverRoute == r ? 0.45f : 0.25f));
                    // posé : un trait épais cerné d'encre, et le véhicule au départ du tronçon (23 nov. : qu'on voie que c'est fait)
                    routeG.Polyline(pts, 12, dim ? Fade(th.Ink, 0.35f) : th.Ink);
                    routeG.Polyline(pts, 8, dim ? Fade(col, 0.35f) : col);
                    Vehicle(routeG, Along(LegPts(era, l), 0.22f), l.Card.T.type, dim ? Fade(col, 0.5f) : col);
                    var mid = Along(pts, 0.5f);
                    int idx = i;
                    // le jour d'arrivée au bout du tronçon, à comparer au délai de la bulle (deck de 1840, 23 nov.)
                    Badge(mid.x, mid.y - 4, l.Card.Name + " · arrive " + era.Weekday(l.Dep + l.Days - 1) + " · " + RouteBuilder.Seats(r, i) + "/" + l.Card.Seats + "  ×",
                        dim ? Fade(col, 0.5f) : col, Color.white, () => Cut?.Invoke(r, idx));
                }
                // chaque passager là où il descend : sa ville, ou le terminus (mauvaise ville)
                var byCity = r.Pax.GroupBy(p => RouteBuilder.StopCity(r, p));
                foreach (var g in byCity)
                {
                    var c = City(era, g.Key);
                    int j = 0;
                    foreach (var p in g)
                    {
                        var pax = p;
                        bool wrong = !RouteBuilder.Serves(r, p);
                        Badge(c.x + 64, c.y + 14 + (ri * 2 + j) * 20, Short(p) + (wrong ? " · correspondance" : " · " + era.Weekday(p.Delai)) + "  ×",
                            Color.white, wrong ? th.Bad : col, () => Unboard?.Invoke(r, pax));
                        j++;
                    }
                }
                Seats(r, col, dim);
                if (fit != null && fit.Ok)
                {
                    var m0 = Along(EdgePts(era, r.Legs[0].Edge), 0.5f);
                    string line = fit.WrongCity
                        ? "Correspondance : descend à " + era.NomVille(fit.Dest) + ", " + era.Weekday(fit.Arrival) + " soir, puis attend un autre trajet"
                        : "Ici : " + era.NomVille(h.Pax.Ville) + ", " + era.Weekday(fit.Arrival) + " soir" + (fit.OnTime ? " · à l’heure" : " · en retard");
                    Badge(m0.x, m0.y + 50, line, Color.white, fit.OnTime ? col : th.Bad, null);
                }
            }

            // où peut aller la carte tenue
            foreach (var kv in ok)
            {
                var e = era.Troncon(kv.Key);
                var pts = EdgePts(era, e);
                bool over = h.HoverEdge == kv.Key;
                if (over)
                {
                    // tout le chemin s'allume : le trajet qu'on prolonge et le nouveau tronçon, jusqu'à la ville d'arrivée
                    if (kv.Value.Route != null)
                        foreach (var l in kv.Value.Route.Legs) edgeG.Polyline(EdgePts(era, l.Edge), 26, Fade(th.Hi, 0.55f));
                    edgeG.Polyline(pts, 26, Fade(th.Hi, 0.55f));
                    routeG.Polyline(pts, 12, th.Hi);
                    cityG.Ring(City(era, kv.Value.To), 16, th.Hi, 5);
                }
                else routeG.Polyline(pts, 8, Fade(th.Hi, 0.45f));
                var mid = Along(pts, 0.55f);
                Badge(mid.x, mid.y + 18, (kv.Value.Route != null ? "suite du trajet" : kv.Value.Transfer ? "correspondance" : "nouveau trajet") + " · arrive " + era.Weekday(kv.Value.Dep + kv.Value.Days - 1),
                    over ? th.Hi : Color.white, over ? Color.white : th.Ink, null);
            }

            // correspondances : qui attend (ou va arriver) dans quelle ville, en attendant un nouveau trajet qui en part
            foreach (var g in s.Transfers.GroupBy(t => t.At))
            {
                var c = City(era, g.Key);
                int j = 0;
                foreach (var p in g)
                {
                    string when = p.Ready > s.Day ? "arrive " + era.Weekday(p.Ready) : "attend";
                    Badge(c.x, c.y - 30 - j * 20, Short(p) + " " + when + " · → " + era.NomVille(p.Ville), th.Hi, Color.white, null);
                    j++;
                }
                if (h.Card != null) Badge(c.x, c.y + 24, "DÉPART", th.Ink, Color.white, null);
            }

            // villes
            foreach (var v in era.villes)
            {
                var c = new Vector2(v.x, v.y);
                bool big = v.cle == "bru", isEnd = h.Pax != null && h.Pax.Ville == v.cle;
                if (isEnd) cityG.Ring(c, 20, th.Hi, 4);
                bool focus = h.Focus == v.cle && !isEnd;
                if (focus)
                {
                    // la destination du voyageur au guichet : un cercle bleu (pas de date sur la carte)
                    cityG.Circle(c, 19, new Color(FocusBlue.r, FocusBlue.g, FocusBlue.b, 0.18f));
                    cityG.Ring(c, 19, FocusBlue, 4);
                }
                if (art != null)
                {
                    if (focus) FocusName(v.nom, v.x, v.y + FocusNameDy, 20);
                    // le dessin a déjà les villes et leurs noms
                    if (big && (h.Card != null || h.Pax != null)) Badge(v.x, v.y - 26, "DÉPART", th.Ink, Color.white, null);
                    if (isEnd) Badge(v.x, v.y - 34, "ARRIVÉE", th.Hi, Color.white, null);
                    continue;
                }
                cityG.Disc(c, big ? 10 : 7, big ? th.Bru : th.Paper, th.Ink, 2.5f);
                float lx = v.etiquetteAGauche ? v.x - 12 - 220 : v.x + 12;
                var t = UIKit.LabelAt(labels, v.nom, th.TitleFont, big ? 21 : 17, th.Ink, lx, v.y - 10 + v.decalageEtiquette - 22, 220, 26,
                    v.etiquetteAGauche ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = th.Paper; o.effectDistance = new Vector2(1.5f, -1.5f);
                if (focus)
                {
                    // le nom surligné en bleu clair, derrière le texte
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float tw = UIKit.FitWidth(t) + 8;
                    var mark = UIKit.Rect(labels, "Surligné", FocusMark);
                    UIKit.Place(mark.rectTransform, v.etiquetteAGauche ? lx + 220 - tw + 4 : lx - 4, v.y - 10 + v.decalageEtiquette - 20, tw, 24);
                    mark.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
                }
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
            // les tronçons sont en couleur à toutes les époques (consignes du 20 nov.)
            DrawEdgeAsLegend(pts, e.type, alpha, locked);
            if (locked)
            {
                var mid = Along(pts, 0.5f);
                Badge(mid.x, mid.y - 16, "à acheter · " + e.amelioration + " F", Color.white, th.Muted, null);
            }
        }

        // Les places du trajet : un rond par place, sous le premier tronçon (tout le monde monte à Bruxelles).
        // Rond libre : clic = faire monter la personne. Rond pris : son visage, sa phrase au survol, clic = descendre.
        void Seats(Route r, Color col, bool dim)
        {
            var mid = Along(EdgePts(s.Era, r.Legs[0].Edge), 0.5f);
            var owners = new List<Traveler>();
            foreach (var p in r.Pax) for (int k = 0; k < p.Places; k++) owners.Add(p);
            int n = Mathf.Max(r.Legs[0].Card.Seats, owners.Count);
            const float D = 24, gap = 4;
            float x0 = mid.x - (n * D + (n - 1) * gap) / 2;
            for (int i = 0; i < n; i++) Seat(r, i < owners.Count ? owners[i] : null, x0 + i * (D + gap), mid.y + 12, D, col, dim);
        }

        void Seat(Route r, Traveler t, float x, float y, float d, Color col, bool dim)
        {
            var rt = UIKit.Node(t != null ? "Place de " + t.Who : "Place libre", labels);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + d / 2, -(y + d / 2));
            rt.sizeDelta = new Vector2(d, d);
            var ring = UIKit.Stretch(UIKit.Node("Rond", rt)).gameObject.AddComponent<ShapeGraphic>();
            ring.viewBox = new Rect(0, 0, d, d);
            ring.Disc(new Vector2(d / 2, d / 2), d / 2 - 1.5f, t != null ? Color.white : new Color(1, 1, 1, 0.8f), col, 2.5f);
            ring.raycastTarget = true;

            var face = t != null ? FaceOf?.Invoke(t) : null;
            if (face != null)
            {
                float m = d - 5;
                var mask = UIKit.Stretch(UIKit.Node("Masque", rt), 2.5f, 2.5f, 2.5f, 2.5f);
                var mg = mask.gameObject.AddComponent<ShapeGraphic>();
                mg.viewBox = new Rect(0, 0, m, m);
                mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                float iw = m * 1.5f, ih = iw * face.Src.height / face.Src.width;
                MelissaArt.Image(mask, face, (m - iw) / 2, -m * 0.12f, iw, ih, "Visage");
            }

            var hv = Hover.On(rt);
            hv.scale = 1.3f;
            hv.toFront = true;
            hv.tip = SeatTip(rt, t != null ? t.Who + " : « " + t.Cas.replique + " »\nclic : descendre du trajet" : "Place libre · clic : faire monter la personne du guichet", d);
            Pointer.On(rt.gameObject).Click = _ => SeatClick?.Invoke(r, t);
            if (dim) rt.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
        }

        GameObject SeatTip(RectTransform parent, string text, float d)
        {
            var font = FontLib.Get(FontLib.Caveat);
            var t = UIKit.Label(parent, text, font, 18, th.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = Mathf.Min(320, UIKit.FitWidth(t) + 4);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            float h = UIKit.FitHeight(t, w);
            var box = UIKit.MakeBox(parent, "Phrase", d / 2 - (w + 20) / 2, -h - 18, w + 20, h + 12, Color.white, th.Ink, 1.5f, 0, th.Ink);
            t.transform.SetParent(box.Content, false);
            UIKit.Stretch(t.rectTransform, 9, 4, 9, 4);
            foreach (var g in box.Root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            Hover.AboveAll(box.Root.gameObject);
            box.Root.gameObject.SetActive(false);
            return box.Root.gameObject;
        }

        // Une couleur par terrain, la même que le cadre des tickets (proto 1840 v2) : route verte, rail rouge, eau bleue.
        // Le rouge et le vert ont la même clarté : le rail a des tirets blancs et l'eau des points, pour les daltoniens.
        public static readonly Color LegendRoad = EraTheme.Hex("#648F3C"), LegendRail = EraTheme.Hex("#FD2731"), LegendSea = EraTheme.Hex("#3C7C8F");

        // Légende dans le coin en bas à gauche, au format de celle de Melissa, aux couleurs des terrains.
        static void Legend(Transform parent, float x, float y)
        {
            var ink = EraTheme.Hex("#111111");
            var g = UIKit.Shape(parent, "Légende", x, y, 192, 122, new Rect(0, 0, 192, 122));
            var box = new List<Vector2>();
            foreach (var (cx, cy, a0) in new[] { (174f, 18f, 270f), (174f, 104f, 0f), (18f, 104f, 90f), (18f, 18f, 180f) })
                for (int k = 0; k <= 6; k++) { float a = (a0 + k * 15f) * Mathf.Deg2Rad; box.Add(new Vector2(cx + Mathf.Cos(a) * 16, cy + Mathf.Sin(a) * 16)); }
            g.Polygon(box, Color.white);
            g.Polyline(box, 3.5f, ink, 0, 0, true);
            g.Line(new Vector2(22, 28), new Vector2(84, 28), 7, LegendRoad);
            g.Line(new Vector2(22, 62), new Vector2(84, 62), 7, LegendRail);
            g.Polyline(new[] { new Vector2(22, 62), new Vector2(84, 62) }, 2.5f, Color.white, 5, 4);
            for (float d = 0; d <= 62; d += 12) g.Circle(new Vector2(24 + d, 96), 4, LegendSea);
            var font = FontLib.Get(FontLib.Inter);
            UIKit.LabelAt(parent, "Route", font, 20, ink, x + 98, y + 14, 90, 28, TextAnchor.MiddleLeft);
            UIKit.LabelAt(parent, "Rail", font, 20, ink, x + 98, y + 48, 90, 28, TextAnchor.MiddleLeft);
            UIKit.LabelAt(parent, "Eau", font, 20, ink, x + 98, y + 82, 90, 28, TextAnchor.MiddleLeft);
        }

        void DrawEdgeAsLegend(List<Vector2> pts, string type, float alpha, bool locked)
        {
            switch (type)
            {
                case "road":
                    edgeG.Polyline(pts, 4.5f, Fade(LegendRoad, alpha), locked ? 6 : 0, locked ? 6 : 0);
                    break;
                case "rail":
                    edgeG.Polyline(pts, 5.5f, Fade(LegendRail, alpha), locked ? 4 : 0, locked ? 7 : 0);
                    edgeG.Polyline(pts, 2f, Fade(Color.white, alpha), 5, 4);
                    break;
                case "sea":
                    for (int i = 1; i < pts.Count; i++)
                    {
                        float len = Vector2.Distance(pts[i - 1], pts[i]);
                        for (float d = 0; d <= len; d += 10) edgeG.Circle(Vector2.Lerp(pts[i - 1], pts[i], d / len), 3f, Fade(LegendSea, alpha));
                    }
                    break;
                default:
                    edgeG.Polyline(pts, 2, Fade(th.Air, alpha), 7, 5);
                    break;
            }
        }

        static string Short(Traveler p)
        {
            var w = p.Who.Split(' ', ',');
            return w.Length > 0 && (w[0] == "M." || w[0] == "Mme" || w[0] == "Dr" || w[0] == "Pr") && w.Length > 1 ? w[0] + " " + w[1] : w[0];
        }

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        // Bleu = où (23 nov.) : le cercle et le surlignage de la ville du voyageur au guichet.
        static readonly Color FocusBlue = EraTheme.Hex("#3C7FC8"), FocusMark = EraTheme.Hex("#A0C3CE");
        // Sur le dessin de Melissa, le nom est sous le rond de la ville : on le récrit, surligné, au même endroit.
        const float FocusNameDy = 23;

        void FocusName(string name, float x, float y, int size)
        {
            var font = FontLib.Get(FontLib.Inter);
            var probe = UIKit.Label(labels, name, font, size, th.Ink, TextAnchor.MiddleCenter);
            probe.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = UIKit.FitWidth(probe) + 16;
            UnityEngine.Object.Destroy(probe.gameObject);
            var mark = UIKit.Rect(labels, "Ville surlignée", FocusMark);
            UIKit.Place(mark.rectTransform, x - w / 2, y - 13, w, 26);
            var t = UIKit.LabelAt(labels, name, font, size, EraTheme.Hex("#111111"), x - w / 2, y - 13, w, 26, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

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
