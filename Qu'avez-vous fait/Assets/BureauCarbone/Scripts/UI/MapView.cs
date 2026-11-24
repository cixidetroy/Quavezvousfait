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
        public string HoverCity; // la ville accrochée par l'aimant quand on tient un ticket (son tronçon : HoverEdge)
        public HashSet<string> Glow; // la nuit (23 nov.) : les villes où un trajet vient de se terminer brillent (anneaux dorés)
        public float GlowPhase;      // 0..1, l'anneau qui s'élargit
        // 24 nov. : au survol d'un véhicule ou d'un médaillon, son trajet s'éclaire et le reste de la carte pâlit
        public List<Leg> LitLegs;
        public Route DragFrom;       // on glisse un passager hors de ce trajet : il pâlit
        public string Flash;         // tronçon qui vient de recevoir un ticket (« tac » d'encre) : il s'épaissit un instant
        public float Anim = -1; // 0..1 pendant la nuit
    }

    // Une ville où le ticket tenu peut aller (23 nov. : on vise la ville d'arrivée, pas le trait), par un tronçon donné.
    public class CityTarget
    {
        public string City;
        public TronconData Edge;
        public CardFit Fit;
        public bool Locked => Fit.Locked;   // ligne à acheter : on la montre, on ne pose pas
    }

    // Le plateau : la carte de l'époque (repère 838 x 488 des maquettes), les tronçons, les trajets et les véhicules en route.
    public class MapView
    {
        public const float W = 838, H = 488;

        public readonly RectTransform Root, Inner;
        readonly ShapeGraphic baseG, edgeG, routeG, litG, cityG, tripG;
        readonly RectTransform labels;
        readonly Image border, fog;

        public Action<PointerEventData> Clicked;
        public Action<Route, int> Cut;
        public Action<Route, Traveler> Unboard;
        public Action<Route, Traveler> SeatClick;  // rond d'une place libre : faire monter la personne du guichet
        public Func<Traveler, Art> FaceOf;         // visage du voyageur dans son médaillon
        public Func<Card, Art> ArtOf;              // dessin du ticket, pour le petit véhicule
        // survol d'un véhicule ou d'un médaillon (null en sortant) : ses tronçons, sa destination, le voyageur (correspondance)
        public Action<List<Leg>, string, Traveler> HoverTrip;
        // glisser un médaillon hors de son trajet, ou le véhicule d'un trajet vers la main (retirer son dernier ticket)
        public Action<Route, Traveler, PointerEventData, int> PaxDrag;   // 0 début, 1 déplacement, 2 fin
        public Action<Route, PointerEventData, int> VehicleDrag;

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
            litG = UIKit.Shape(Inner, "Trajet survolé", 0, 0, W, H, vb);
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

        // Pixels de la scène (1600 x 900) par unité du plateau : pour régler l'aimant en pixels d'écran.
        public float PixelsPerUnit => k;

        // Les villes possibles pour le ticket : au bout d'un tronçon qui part du point où en est le trajet.
        public static List<CityTarget> Targets(GameState s, Card c)
        {
            var list = new List<CityTarget>();
            if (c == null) return list;
            foreach (var e in s.Era.troncons)
            {
                var f = RouteBuilder.Check(s, c, e, ignoreLock: true);
                if (f.Ok) list.Add(new CityTarget { City = f.Target, Edge = e, Fit = f });
            }
            return list;
        }

        // L'aimant : la ville possible la plus proche du pointeur, à moins de « radius » (unités du plateau).
        // Plusieurs tronçons vers la même ville : celui qui passe le plus près du pointeur (en attendant la décision).
        public static CityTarget NearestTarget(GameState s, Card c, Vector2 q, float radius)
        {
            CityTarget best = null;
            float bd = radius, be = float.MaxValue;
            foreach (var t in Targets(s, c))
            {
                float d = Vector2.Distance(City(s.Era, t.City), q);
                float de = Distance(EdgePts(s.Era, t.Edge), q, Vector2.zero, 0);
                bool sameCity = best != null && best.City == t.City;
                if (sameCity ? de < be : d < bd) { best = t; bd = d; be = de; }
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
            foreach (var g in new[] { baseG, edgeG, routeG, litG, cityG, tripG }) g.Clear();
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

            // tronçons : quand on tient un ticket, seuls ceux qui mènent à une ville possible restent nets
            bool holdingCard = h.Card != null && s.Phase == Phase.Day;
            var targets = holdingCard ? Targets(s, h.Card) : new List<CityTarget>();
            var aimed = new HashSet<string>(targets.Select(x => x.Edge.cle));
            var onRoute = new HashSet<string>(s.Routes.SelectMany(r => r.Legs).Select(l => l.Edge.cle));
            foreach (var e in era.troncons)
            {
                bool faded = (holdingCard && !aimed.Contains(e.cle) && !onRoute.Contains(e.cle)) || (h.Pax != null && !onRoute.Contains(e.cle));
                // une seule étiquette quand on tient un ticket : celle de la ville accrochée (le prix d'une ligne compris)
                DrawEdge(e, faded ? 0.3f : (s.EdgeOpen(e) ? 1f : 0.4f), !s.EdgeOpen(e), !holdingCard);
            }

            // trajets posés (24 nov.) : un trait fin de la couleur du trajet, sur le tronçon du bon type ; deux trajets sur le même
            // tronçon passent côte à côte (voies parallèles) ; au survol d'un trajet, il s'éclaire et le reste pâlit. Aucune étiquette.
            var lanes = new Dictionary<Leg, float>();
            foreach (var g in s.Routes.SelectMany(r => r.Legs).GroupBy(l => l.Edge.cle))
            {
                var list = g.ToList();
                for (int i = 0; i < list.Count; i++) lanes[list[i]] = (i - (list.Count - 1) / 2f) * 6f;
            }
            bool anyLit = false; // le survol est dessiné à part (Highlight), sans redessiner les médaillons sous la souris
            for (int ri = 0; ri < s.Routes.Count; ri++)
            {
                var r = s.Routes[ri];
                var col = th.Route(r.Color);
                var fit = h.Pax != null ? RouteBuilder.CheckPax(s, h.Pax, r) : null;
                bool lit = anyLit && r.Legs.Any(l => h.LitLegs.Contains(l));
                bool dim = (h.Pax != null && !(fit != null && fit.Ok)) || (anyLit && !lit) || h.DragFrom == r;
                foreach (var l in r.Legs)
                {
                    var pts = Offset(EdgePts(era, l.Edge), lanes.TryGetValue(l, out var lane) ? lane : 0);
                    if (fit != null && fit.Ok) routeG.Polyline(pts, h.HoverRoute == r ? 16 : 12, Fade(fit.WrongCity ? th.Bad : col, h.HoverRoute == r ? 0.45f : 0.25f));
                    if (h.Flash == l.Edge.cle) routeG.Polyline(pts, 12, Fade(th.Ink, 0.6f));
                    routeG.Polyline(pts, 5, dim ? Fade(th.Ink, 0.3f) : th.Ink);
                    routeG.Polyline(pts, 3, dim ? Fade(col, 0.35f) : col);
                }
                Convoy(r.Legs, r.Pax, Along(Offset(LegPts(era, r.Legs[0]), lanes.TryGetValue(r.Legs[0], out var l0) ? l0 : 0), 0.3f),
                    r.Legs[0], col, dim, r, RouteBuilder.Seats(r, 0), r.Legs[0].Card.Seats);
            }


            // où peut aller le ticket tenu (23 nov.) : les villes possibles s'allument (rond épaissi, léger halo) avec leurs tronçons ;
            // la ville accrochée par l'aimant grossit, son tronçon s'épaissit, et elle seule a une étiquette
            CityTarget hooked = null;
            foreach (var tg in targets)
            {
                var pts = EdgePts(era, tg.Edge);
                bool over = h.HoverCity == tg.City && h.HoverEdge == tg.Edge.cle;
                if (over) hooked = tg;
                else routeG.Polyline(pts, 7, Fade(tg.Locked ? th.Muted : th.Hi, 0.5f));
            }
            foreach (var city in targets.Select(x => x.City).Distinct())
            {
                if (hooked != null && hooked.City == city) continue;
                var c = City(era, city);
                bool locked = targets.Where(x => x.City == city).All(x => x.Locked);
                var col = locked ? th.Muted : th.Hi;
                cityG.Circle(c, 17, Fade(col, 0.22f));
                cityG.Ring(c, 14, col, 4);
            }
            if (hooked != null)
            {
                var pts = EdgePts(era, hooked.Edge);
                var col = hooked.Locked ? th.Muted : th.Hi;
                // tout le chemin s'allume : le trajet qu'on prolonge et le nouveau tronçon, jusqu'à la ville d'arrivée
                if (hooked.Fit.Route != null)
                    foreach (var l in hooked.Fit.Route.Legs) edgeG.Polyline(EdgePts(era, l.Edge), 26, Fade(col, 0.55f));
                edgeG.Polyline(pts, 26, Fade(col, 0.55f));
                routeG.Polyline(pts, 12, col);
                var c = City(era, hooked.City);
                cityG.Circle(c, 26, Fade(col, 0.3f));
                cityG.Ring(c, 22, col, 6);
                if (hooked.Locked)
                {
                    // la ligne à acheter (24 nov.) : une petite pièce avec son prix, sur le tronçon accroché
                    var mid = Along(pts, 0.5f);
                    cityG.Circle(mid, 15, Gold);
                    cityG.Ring(mid, 15, th.Ink, 2);
                    UIKit.LabelAt(labels, hooked.Edge.amelioration + " F", FontLib.Get(FontLib.Inter), 12, th.Ink, mid.x - 15, mid.y - 9, 30, 18, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                // au-dessus du rond : le nom de la ville, dessous, reste lisible
                else Badge(c.x, c.y - 40, "arrive " + era.Weekday(hooked.Fit.Dep + hooked.Fit.Days - 1), col, Color.white, null);
            }

            // correspondances (24 nov.) : à la ville où il descend, le médaillon du voyageur, une petite valise, un anneau bleu qui pulse
            foreach (var g in s.Transfers.Where(t => t.Ready <= s.Day).GroupBy(t => t.At))
            {
                int j = 0;
                foreach (var p in g) Waiting(p, City(era, g.Key), j++);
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
                if (h.Glow != null && h.Glow.Contains(v.cle))
                {
                    // une arrivée : deux anneaux dorés, l'un fixe, l'autre qui s'élargit en s'effaçant
                    cityG.Ring(c, 15, Gold, 4);
                    float ph = Mathf.Repeat(h.GlowPhase, 1f);
                    cityG.Ring(c, 18 + 16 * ph, Fade(Gold, 1 - ph), 3);
                }
                if (art != null)
                {
                    // les noms du dessin sont barrés par les tronçons : on les récrit par-dessus, sur un petit fond papier
                    if (focus) FocusName(v.nom, v.x, v.y + FocusNameDy, 20, FocusMark);
                    else FocusName(v.nom, v.x, v.y + FocusNameDy, 20, new Color(th.Land.r, th.Land.g, th.Land.b, 0.9f));
                    // le dessin a déjà les villes et leurs noms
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
            }

            // voyageurs en route : un convoi par trajet parti (ceux qui sont partis ensemble), qui avance chaque nuit
            foreach (var g in s.Trips.GroupBy(tr => tr.Color + "|" + tr.T0 + "|" + tr.Legs[0].Edge.cle))
            {
                var trips = g.ToList();
                var main = trips.OrderByDescending(tr => tr.Legs.Count).First();
                float el = s.Day - main.T0 + (h.Anim >= 0 ? h.Anim : 0);
                int li = main.LegAt(el, out float prog);
                var pos = Along(LegPts(era, main.Legs[li]), Mathf.Max(0.12f, prog));
                bool lit = anyLit && main.Legs.Any(l => h.LitLegs.Contains(l));
                Convoy(main.Legs, trips.Select(tr => tr.P), pos, main.Legs[li], th.Route(main.Color), anyLit && !lit, null, 0, 0);
            }
        }
        // Le survol d'un trajet (24 nov.) : le reste de la carte pâlit, ses tronçons s'éclairent, sa destination prend le cercle bleu.
        // Sur un calque à part : les véhicules et les médaillons ne sont pas redessinés sous la souris.
        public void Highlight(GameState state, EraTheme theme, List<Leg> legs, string dest)
        {
            s = state; th = theme;
            litG.Clear();
            if (dest == null && (legs == null || legs.Count == 0)) return;
            litG.Box(0, 0, W, H, new Color(th.Land.r, th.Land.g, th.Land.b, 0.55f), Color.clear, 0);
            if (legs != null)
                foreach (var l in legs)
                {
                    var pts = EdgePts(s.Era, l.Edge);
                    litG.Polyline(pts, 14, Fade(th.Hi, 0.45f));
                    litG.Polyline(pts, 5, th.Ink);
                    litG.Polyline(pts, 3, th.Hi);
                }
            if (dest != null)
            {
                var c = City(s.Era, dest);
                litG.Circle(c, 19, new Color(FocusBlue.r, FocusBlue.g, FocusBlue.b, 0.25f));
                litG.Ring(c, 19, FocusBlue, 4);
            }
        }

        // Pendant qu'on glisse un passager ou un véhicule hors d'un trajet : ses tronçons pâlissent (sur le calque à part).
        public void Pale(GameState state, EraTheme theme, List<Leg> legs)
        {
            s = state; th = theme;
            litG.Clear();
            if (legs == null) return;
            foreach (var l in legs) litG.Polyline(EdgePts(s.Era, l.Edge), 12, new Color(th.Land.r, th.Land.g, th.Land.b, 0.75f));
        }

        void DrawEdge(TronconData e, float alpha, bool locked, bool priceBadge)
        {
            var pts = EdgePts(s.Era, e);
            // les tronçons sont en couleur à toutes les époques (consignes du 20 nov.)
            DrawEdgeAsLegend(pts, e.type, alpha, locked);
            if (locked && priceBadge)
            {
                var mid = Along(pts, 0.5f);
                Badge(mid.x, mid.y - 16, "à acheter · " + e.amelioration + " F", Color.white, th.Muted, null);
            }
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

        // Le tracé décalé de « d » sur le côté (voies parallèles).
        static List<Vector2> Offset(List<Vector2> p, float d)
        {
            if (Mathf.Abs(d) < 0.01f || p.Count < 2) return p;
            var o = new List<Vector2>(p.Count);
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[Mathf.Max(0, i - 1)], b = p[Mathf.Min(p.Count - 1, i + 1)], dir = (b - a).normalized;
                o.Add(p[i] + new Vector2(-dir.y, dir.x) * d);
            }
            return o;
        }

        // Le convoi d'un trajet (24 nov.) : un petit véhicule du type du ticket, posé sur le tronçon où il en est, et les
        // médaillons de ses passagers accrochés à côté, en petit groupe, sans toucher le tracé. Pour un trajet du jour
        // (planned), les places libres sont de petits ronds vides (clic : faire monter la personne du guichet).
        void Convoy(List<Leg> legs, IEnumerable<Traveler> pax, Vector2 pos, Leg cur, Color col, bool dim, Route planned, int used, int seats)
        {
            string dest = legs[legs.Count - 1].To;
            var veh = Node(planned != null ? "Véhicule du trajet " + planned.Id : "Véhicule en route", pos.x, pos.y, 42, 28);
            UIKit.Stretch(UIKit.Rect(veh, "Bord", th.Ink, true).rectTransform);
            var a = ArtOf?.Invoke(cur.Card);
            if (a != null)
            {
                var img = UIKit.Stretch(UIKit.Node("Dessin", veh), 2, 2, 2, 2).gameObject.AddComponent<RawImage>();
                img.texture = a.Tex;
                float u0 = Mathf.Clamp01((740 - a.Src.x) / a.Src.width);
                img.uvRect = new Rect(u0, 0.12f, 0.97f - u0, 0.76f);
                img.raycastTarget = false;
            }
            else
            {
                UIKit.Stretch(UIKit.Rect(veh, "Fond", Color.white).rectTransform, 2, 2, 2, 2);
                var g = UIKit.Stretch(UIKit.Node("Dessin", veh)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, 42, 28);
                Vehicle(g, new Vector2(21, 14), cur.Card.T.type, col);
            }
            // une bande de la couleur du trajet, sous le véhicule
            UIKit.Place(UIKit.Rect(veh, "Couleur", col).rectTransform, 0, 25, 42, 3);
            var hv = veh.gameObject.AddComponent<TitleHover>();
            hv.enter = () => HoverTrip?.Invoke(legs, dest, null);
            hv.exit = () => HoverTrip?.Invoke(null, null, null);
            if (planned != null)
            {
                var p = Pointer.On(veh.gameObject);
                p.Begin = e => VehicleDrag?.Invoke(planned, e, 0);
                p.Move = e => VehicleDrag?.Invoke(planned, e, 1);
                p.End = e => VehicleDrag?.Invoke(planned, e, 2);
            }
            if (dim) veh.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;

            // les médaillons, au-dessus à droite du véhicule
            float x = pos.x + 32, y = pos.y - 26;
            foreach (var t in pax)
            {
                var traveler = t;
                var m = Medallion(t, x, y, 22, col);
                var mh = m.gameObject.AddComponent<TitleHover>();
                mh.enter = () => HoverTrip?.Invoke(legs, traveler.Ville, traveler);
                mh.exit = () => HoverTrip?.Invoke(null, null, null);
                if (planned != null)
                {
                    // on le glisse jusqu'au comptoir ou au banc pour le faire descendre ; un clic ne fait rien
                    var p = Pointer.On(m.gameObject);
                    p.Begin = e => PaxDrag?.Invoke(planned, traveler, e, 0);
                    p.Move = e => PaxDrag?.Invoke(planned, traveler, e, 1);
                    p.End = e => PaxDrag?.Invoke(planned, traveler, e, 2);
                }
                if (dim) m.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                x += 25;
            }
            if (planned == null) return;
            for (int k = used; k < seats; k++)
            {
                var free = Node("Place libre", x - 4, y + 2, 14, 14);
                var g = UIKit.Stretch(UIKit.Node("Rond", free)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, 14, 14);
                g.Circle(new Vector2(7, 7), 6, new Color(1, 1, 1, 0.85f));
                g.Ring(new Vector2(7, 7), 6, col, 2);
                g.raycastTarget = true;
                var route = planned;
                Pointer.On(free.gameObject).Click = _ => SeatClick?.Invoke(route, null);
                if (dim) free.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                x += 16;
            }
        }

        // Un nœud centré sur (x, y), en coordonnées du plateau.
        RectTransform Node(string name, float x, float y, float w, float h)
        {
            var rt = UIKit.Node(name, labels);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        // Le médaillon d'un voyageur : son portrait dans un rond, cerné de la couleur de son trajet.
        RectTransform Medallion(Traveler t, float x, float y, float d, Color ring)
        {
            var rt = Node("Médaillon de " + t.Who, x, y, d, d);
            var g = UIKit.Stretch(UIKit.Node("Rond", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            g.Circle(new Vector2(d / 2, d / 2), d / 2 - 1, Color.white);
            g.Ring(new Vector2(d / 2, d / 2), d / 2 - 1.5f, ring, 2.5f);
            g.raycastTarget = true;
            var face = FaceOf?.Invoke(t);
            if (face != null)
            {
                float m = d - 5;
                var mask = UIKit.Stretch(UIKit.Node("Masque", rt), 2.5f, 2.5f, 2.5f, 2.5f);
                var mg = mask.gameObject.AddComponent<ShapeGraphic>();
                mg.viewBox = new Rect(0, 0, m, m);
                mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                float iw = m * 1.5f, ih = iw * face.Src.height / face.Src.width;
                var img = MelissaArt.Image(mask, face, (m - iw) / 2, -m * 0.12f, iw, ih, "Visage");
                img.raycastTarget = false;
            }
            return rt;
        }

        // Il attend sa correspondance (24 nov.) : son médaillon posé à la ville, avec une petite valise, et un anneau bleu qui pulse.
        void Waiting(Traveler t, Vector2 c, int j)
        {
            float x = c.x + 24 + j * 26, y = c.y - 22;
            var pulse = Node("Attente de " + t.Who, x, y, 34, 34);
            var pg = UIKit.Stretch(UIKit.Node("Anneau", pulse)).gameObject.AddComponent<ShapeGraphic>();
            pg.viewBox = new Rect(0, 0, 34, 34);
            pg.Ring(new Vector2(17, 17), 15, FocusBlue, 2.5f);
            pg.raycastTarget = false;
            pulse.gameObject.AddComponent<Pulse>();
            var m = Medallion(t, x, y, 22, FocusBlue);
            var suit = Node("Valise", x + 9, y + 9, 13, 10);
            var sg = UIKit.Stretch(UIKit.Node("Dessin", suit)).gameObject.AddComponent<ShapeGraphic>();
            sg.viewBox = new Rect(0, 0, 13, 10);
            sg.Box(1, 3, 11, 6.5f, EraTheme.Hex("#8A6A44"), th.Ink, 1.3f);
            sg.Polyline(new[] { new Vector2(4.5f, 3), new Vector2(4.5f, 1), new Vector2(8.5f, 1), new Vector2(8.5f, 3) }, 1.2f, th.Ink);
            sg.raycastTarget = false;
            var hv = m.gameObject.AddComponent<TitleHover>();
            hv.enter = () => HoverTrip?.Invoke(new List<Leg>(), t.Ville, t);
            hv.exit = () => HoverTrip?.Invoke(null, null, null);
        }

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        // Bleu = où (23 nov.) : le cercle et le surlignage de la ville du voyageur au guichet.
        static readonly Color FocusBlue = EraTheme.Hex("#3C7FC8"), FocusMark = EraTheme.Hex("#A0C3CE");
        // Sur le dessin de Melissa, le nom est sous le rond de la ville : on le récrit, surligné, au même endroit.
        const float FocusNameDy = 23;

        static readonly Color Gold = EraTheme.Hex("#D4A628");

        void FocusName(string name, float x, float y, int size, Color bg)
        {
            var font = FontLib.Get(FontLib.Inter);
            var probe = UIKit.Label(labels, name, font, size, th.Ink, TextAnchor.MiddleCenter);
            probe.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = UIKit.FitWidth(probe) + 16;
            UnityEngine.Object.Destroy(probe.gameObject);
            var mark = UIKit.Rect(labels, "Nom de " + name, bg);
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
