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
        public string Spot;     // 1840 illustré : la ville du voyageur survolé (étiquette plus grande, liseré doré, carte pâlie)
        public string HoverCity; // la ville accrochée par l'aimant quand on tient un ticket (son tronçon : HoverEdge)
        public CityTarget Hooked;            // la cible accrochée (ville ou tronçon)
        public List<CityTarget> Targets;     // ce qu'on peut viser avec le ticket tenu (calculé au rendu)
        public float LiftTime;               // quand le ticket a été soulevé : les ronds à la plume se dessinent à partir de là
        public HashSet<string> Glow; // la nuit (23 nov.) : les villes où un trajet vient de se terminer brillent (anneaux dorés)
        public float GlowPhase;      // 0..1, l'anneau qui s'élargit
        // 24 nov. : au survol d'un véhicule ou d'un médaillon, son trajet s'éclaire et le reste de la carte pâlit
        public List<Leg> LitLegs;
        public Route DragFrom;       // on glisse un passager hors de ce trajet : il pâlit
        public string Flash;         // tronçon qui vient de recevoir un ticket (« tac » d'encre) : il s'épaissit un instant
        public float Anim = -1; // 0..1 pendant la nuit
        public HashSet<Route> Joinable;  // 27 nov. : les trajets posés où le voyageur choisi peut monter (véhicule encadré de vert)
        public Traveler Chosen;          // 27 nov. : le voyageur choisi (mise en garde sur l'étiquette de la cible)
        public Route OpenRoute;          // 29 nov. (soir) : le véhicule cliqué (sa fiche est ouverte) : ses sièges se montrent
    }

    // Ce qu'on peut viser avec le ticket tenu (24 nov.) : une ville (le plus court chemin jusqu'à elle) ou un tronçon
    // (le chemin jusqu'à son bout le plus proche, plus lui). City : la ville d'arrivée ; Edge : le dernier tronçon du chemin.
    public class CityTarget
    {
        public string City;
        public TronconData Edge;
        public CardFit Fit;
        public bool IsEdge;
        public bool Locked => Fit.Locked;   // ligne à acheter : on la montre, on ne pose pas
    }

    // Le plateau : la carte de l'époque (repère 838 x 488 des maquettes), les tronçons, les trajets et les véhicules en route.
    public class MapView
    {
        public const float W = 838, H = 488;

        public readonly RectTransform Root, Inner;
        readonly ShapeGraphic baseG, edgeG, routeG, litG, targetG, cityG, tripG;
        readonly RectTransform labels;
        // les noms des villes (playtest du 26 nov.) : le fond sous les trajets et les véhicules, le texte au-dessus de tout ;
        // reconstruits seulement quand ils changent, pour qu'ils ne clignotent pas
        readonly RectTransform nameBg, nameText, tips, fx;
        string namesKey;
        readonly Image border, fog;

        public Action<PointerEventData> Clicked;
        public Action<Route, int> Cut;
        public Action<Route, Traveler> Unboard;
        public Action<Route, Traveler> SeatClick;  // rond d'une place libre : faire monter la personne du guichet
        public Func<Traveler, Art> FaceOf;         // visage du voyageur dans son médaillon
        public Func<Card, Art> ArtOf;              // dessin du ticket, pour le petit véhicule
        public Func<Card, Art> VehicleArtOf;       // 1960 : le petit véhicule dessiné (prioritaire sur le ticket)
        public Art Suitcase;                       // 1960 : la valise des voyageurs qui attendent leur correspondance
        public bool CitiesInArt = true;            // le fond dessiné porte-t-il les villes ? (non pour les cartes de 1960)
        // survol d'un véhicule ou d'un médaillon (null en sortant) : ses tronçons, sa destination, le voyageur (correspondance)
        public Action<List<Leg>, string, Traveler> HoverTrip;
        // glisser un médaillon hors de son trajet, ou le véhicule d'un trajet vers la main (retirer son dernier ticket)
        public Action<Route, Traveler, PointerEventData, int> PaxDrag;   // 0 début, 1 déplacement, 2 fin
        public Action<Route, PointerEventData, int> VehicleDrag;
        public Action<List<Trip>> ConvoyClick;   // 30 nov. (Sophie) : clic sur un véhicule déjà en route : qui est dedans
        public Action<Route> VehicleClick;   // 27 nov. : clic sur le véhicule d'un trajet posé (faire monter le voyageur choisi)
        public Action<Traveler> DemandClick;   // 29 nov. (soir, bloc 2) : clic sur le médaillon d'une demande (comme sur son bordereau)

        GameState s;
        EraTheme th;
        MapHold hh;   // ce que montre le dernier rendu (pour les véhicules)

        // Dessin de la carte par Melissa (map.png) : il remplace les terres, les villes et leurs noms dessinés en code.
        readonly Art art;
        readonly float frameW, frameH, k, offX, offY;
        public bool Drawn => art != null;

        // Centre des villes dans map.png (fichier 1920 x 1080 de Melissa).
        static readonly Dictionary<string, Vector2> ArtCities = new Dictionary<string, Vector2>
        {
            ["lon"] = new Vector2(192, 77), ["anv"] = new Vector2(821, 81), ["ost"] = new Vector2(545, 192),
            ["lie"] = new Vector2(1041, 208), ["gan"] = new Vector2(695, 284), ["bru"] = new Vector2(884, 375),
            ["lil"] = new Vector2(565, 415), ["nam"] = new Vector2(1003, 531), ["par"] = new Vector2(515, 635),
            // 2020, carte de test PROVISOIRE : pas dans le dessin, placées à la main (en attendant la carte de 2020)
            ["lun"] = new Vector2(1150, 70), ["sor"] = new Vector2(965, 295)
        };
        static readonly HashSet<string> NotDrawn = new HashSet<string> { "lun", "sor" };
        bool InDrawing(string city) => CitiesInArt && !NotDrawn.Contains(city);

        public MapView(Transform parent, float x, float y) : this(parent, x, y, W + 6, H + 6, null) { }

        // Le plateau garde son repère 838 x 488 ; il est agrandi pour remplir le cadre (w x h).
        public MapView(Transform parent, float x, float y, float w, float h, Art drawing, Art legend = null, bool illustre = false)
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
            // 1840 illustré (28 nov.) : sa propre légende, en bas à droite (Paris est en bas à gauche)
            Illustre = illustre;
            if (art != null && !illustre) Legend(Root, 16, h - 122 - 16);
            // 28 nov. (écran final) : plus de légende sur la carte illustrée
            var hit = UIKit.Rect(Inner, "Zone de clic", new Color(0, 0, 0, 0), true);
            UIKit.Stretch(hit.rectTransform);
            Pointer.On(hit.gameObject).Click = e => Clicked?.Invoke(e);
            var vb = new Rect(0, 0, W, H);
            baseG = UIKit.Shape(Inner, "Fond de carte", 0, 0, W, H, vb);
            if (illustre)
            {
                // écran final (28 nov.) : ce qui passe derrière un monument, puis les calques des monuments
                backG = UIKit.Shape(Inner, "Tronçons derrière", 0, 0, W, H, vb);
                backStrips = UIKit.Stretch(UIKit.Node("Tronçons illustrés derrière", Inner));
                routeBackG = UIKit.Shape(Inner, "Trajets derrière", 0, 0, W, H, vb);
                monuments = UIKit.Stretch(UIKit.Node("Monuments", Inner));
            }
            edgeG = UIKit.Shape(Inner, "Tronçons", 0, 0, W, H, vb);
            if (illustre) edgeStrips = UIKit.Stretch(UIKit.Node("Tronçons illustrés", Inner));
            nameBg = UIKit.Stretch(UIKit.Node("Fond des noms", Inner));
            routeG = UIKit.Shape(Inner, "Trajets", 0, 0, W, H, vb);
            litG = UIKit.Shape(Inner, "Trajet survolé", 0, 0, W, H, vb);
            targetG = UIKit.Shape(Inner, "Ce qu'on peut viser", 0, 0, W, H, vb);
            cityG = UIKit.Shape(Inner, "Villes", 0, 0, W, H, vb);
            tripG = UIKit.Shape(Inner, "Véhicules", 0, 0, W, H, vb);
            labels = UIKit.Stretch(UIKit.Node("Étiquettes", Inner));
            nameText = UIKit.Stretch(UIKit.Node("Noms des villes", Inner));
            tips = UIKit.Stretch(UIKit.Node("Étiquettes de survol", Inner));
            fx = UIKit.Stretch(UIKit.Node("Effets", Inner));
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

        // 1840 illustré : les villes au pied de leur monument sur carte_1840.png (VilleData.xIllustre, yIllustre : fraction de
        // l'image, qui remplit le cadre), où se pose leur étiquette. Écran final (28 nov.) : les calques des monuments par-dessus
        // la carte, et les tronçons dessinés sur la carte (TronconData.bezierIllustre) ; les autres vont en courbe automatique.
        public void FitCitiesToFractions(EpoqueData era)
        {
            foreach (var v in era.villes)
            {
                if (v.xIllustre <= 0 && v.yIllustre <= 0) continue;
                var p = FromImage(v.xIllustre, v.yIllustre);
                v.x = p.x; v.y = p.y;
                // la zone visée par l'aimant : l'étiquette, et le monument au-dessus
                v.zoneX0 = v.x - 40; v.zoneX1 = v.x + 40; v.zoneY0 = v.y - 16; v.zoneY1 = v.y + 16;
            }
            foreach (var e in era.troncons)
            {
                e.points = new List<PointData>();
                if (e.bezierIllustre == null || e.bezierIllustre.Count < 6) continue;
                var b = e.bezierIllustre;
                Vector2 p0 = FromImage(b[0] / 100f, b[1] / 100f), p1 = FromImage(b[2] / 100f, b[3] / 100f), p2 = FromImage(b[4] / 100f, b[5] / 100f);
                if (e.decalageIllustre != 0)
                {
                    // deux tronçons qui partagent leur point de contrôle (rail et canal Anvers–Bruxelles) : côte à côte
                    var d = (p2 - p0).normalized;
                    p1 += new Vector2(-d.y, d.x) * e.decalageIllustre * ImageToPlateau;
                }
                int n = Reglages.CourbePoints;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, u = 1 - t;
                    var q = u * u * p0 + 2 * u * t * p1 + t * t * p2;
                    e.points.Add(new PointData { x = q.x, y = q.y });
                }
            }
            DrawMonuments(era);
        }

        // Un point de carte_1840.png (en fraction de l'image) dans le repère du plateau.
        Vector2 FromImage(float fx, float fy) => new Vector2((fx * frameW - offX) / k, (fy * frameH - offY) / k);

        // Taille de l'image de la carte (celle des calques des monuments, et des coordonnées de carte_coords.json).
        Vector2 MapImageSize => art != null && art.Src.width > 100 ? new Vector2(art.Src.width, art.Src.height) : new Vector2(1663, 945);
        float ImageToPlateau => frameW / MapImageSize.x / k;

        // Les calques des monuments (carte/monuments/<ville>.png), à leur place sur la carte : les tronçons qui passent derrière
        // sont dessinés avant eux. La zone visée par l'aimant s'étend à tout le monument.
        void DrawMonuments(EpoqueData era)
        {
            if (monuments == null) return;
            UIKit.Clear(monuments);
            var size = MapImageSize;
            foreach (var v in era.villes)
            {
                if (string.IsNullOrEmpty(v.monument)) continue;
                var a = MelissaArt.Illustre("carte/monuments/" + v.monument);
                if (a == null) continue;
                // le calque est rogné à son dessin (Art.Src) : on garde sa place dans le fichier d'origine
                var tl = FromImage(v.xMonument + a.Src.x / size.x, v.yMonument + a.Src.y / size.y);
                var br = FromImage(v.xMonument + a.Src.xMax / size.x, v.yMonument + a.Src.yMax / size.y);
                var img = MelissaArt.Image(monuments, a, tl.x, tl.y, br.x - tl.x, br.y - tl.y, "Monument de " + v.nom);
                img.raycastTarget = false;
                v.zoneX0 = Mathf.Min(v.zoneX0, tl.x); v.zoneX1 = Mathf.Max(v.zoneX1, br.x);
                v.zoneY0 = Mathf.Min(v.zoneY0, tl.y); v.zoneY1 = Mathf.Max(v.zoneY1, br.y);
            }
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
            if (Reglages.EstIllustre(era)) return Offset(Curve(e, a, b), e.decalage);
            var n = new Vector2(-d.y / len, d.x / len) * e.decalage;
            return new List<Vector2> { a + n, b + n };
        }

        // 1840 illustré (28 nov.) : le tronçon en courbe douce, une courbe de Bézier quadratique dont le point de contrôle est
        // décalé du milieu de « creux × longueur ». Le côté alterne d'une paire de villes à l'autre (pour éviter les croisements) ;
        // les tronçons de types différents entre les deux mêmes villes ont la même courbe, côte à côte (decalage).
        // TronconData.courbe, s'il n'est pas nul, donne le creux et son côté pour ce tronçon.
        static List<Vector2> Curve(TronconData e, Vector2 a, Vector2 b)
        {
            // dans le sens a → b de la paire triée, pour que deux tronçons des mêmes villes aient la même courbe
            bool flip = string.CompareOrdinal(e.a, e.b) > 0;
            Vector2 p0 = flip ? b : a, p2 = flip ? a : b, d = p2 - p0;
            float len = Mathf.Max(0.001f, d.magnitude);
            string pair = flip ? e.b + e.a : e.a + e.b;
            int sum = 0;
            foreach (char ch in pair) sum += ch;
            float bend = e.courbe != 0 ? e.courbe : (sum % 2 == 0 ? 1 : -1) * Reglages.CourbeCreux;
            var p1 = (p0 + p2) / 2 + new Vector2(-d.y / len, d.x / len) * bend * len;
            var pts = new List<Vector2>(Reglages.CourbePoints + 1);
            for (int i = 0; i <= Reglages.CourbePoints; i++)
            {
                float t = i / (float)Reglages.CourbePoints, u = 1 - t;
                pts.Add(u * u * p0 + 2 * u * t * p1 + t * t * p2);
            }
            // toujours dans le sens a → b du tronçon (LegPts le retourne pour le sens du voyage)
            if (flip) pts.Reverse();
            return pts;
        }

        // Tracé d'un tronçon dans le sens du voyage.
        public static List<Vector2> LegPts(EpoqueData era, Leg l)
        {
            var p = EdgePts(era, l.Edge);
            if (l.From != l.Edge.a) p.Reverse();
            return p;
        }

        // Les relais d'un tronçon de longueur n : n − 1 points à intervalles égaux en longueur d'arc.
        public static List<Vector2> Relais(List<Vector2> pts, int n)
        {
            var l = new List<Vector2>();
            for (int k = 1; k < n; k++) l.Add(Along(pts, k / (float)n));
            return l;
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

        // Ce qu'on peut viser avec ce ticket : les villes atteignables (au plus « vitesse » tronçons de son type) et les tronçons
        // de son type (pose libre : un tronçon loin de tout se pose à part ; une ligne à acheter se vise pour voir son prix).
        public static List<CityTarget> Targets(GameState s, Card c)
        {
            var list = new List<CityTarget>();
            if (c == null || c.Kind != CardKind.Transport) return list;
            foreach (var f in RouteBuilder.CityFits(s, c))
                list.Add(new CityTarget { City = f.Target, Edge = f.LastEdge, Fit = f });
            foreach (var e in s.Era.troncons)
            {
                if (e.type != c.T.type) continue;
                var f = RouteBuilder.EdgeFit(s, c, e, ignoreLock: true);
                if (f.Ok) list.Add(new CityTarget { City = f.Target, Edge = e, Fit = f, IsEdge = true });
            }
            return list;
        }

        // L'aimant : la cible la plus proche du pointeur, ville (à moins de cityR au-delà de son rond) ou tronçon (à moins de edgeR).
        public static CityTarget NearestTarget(GameState s, Card c, Vector2 q, float cityR, float edgeR, List<CityTarget> targets = null)
        {
            CityTarget best = null;
            float bd = float.MaxValue;
            foreach (var t in targets ?? Targets(s, c))
            {
                // un tronçon se vise par son milieu : près d'une ville, c'est la ville qu'on vise (ses tronçons passent tous par elle)
                float d = t.IsEdge ? EdgeDistance(s, t.Edge, q, 24) : CityDistance(s.Era, t.City, q);
                if (d > (t.IsEdge ? edgeR : cityR) || d >= bd) continue;
                best = t; bd = d;
            }
            return best;
        }

        // Distance à une ville : à son rond (8 unités autour) ; sur la carte illustrée, au monument et à son étiquette.
        static float CityDistance(EpoqueData era, string city, Vector2 q)
        {
            var v = era.Ville(city);
            float d = Mathf.Max(0, Vector2.Distance(City(era, city), q) - 8);
            if (v == null || !era.Illustre || v.zoneX1 <= v.zoneX0) return d;
            float dx = Mathf.Max(0, Mathf.Max(v.zoneX0 - q.x, q.x - v.zoneX1)), dy = Mathf.Max(0, Mathf.Max(v.zoneY0 - q.y, q.y - v.zoneY1));
            return Mathf.Min(d, Mathf.Sqrt(dx * dx + dy * dy));
        }

        // Distance au tronçon, sans ses bouts (à moins de « dead » unités de l'une de ses villes).
        static float EdgeDistance(GameState s, TronconData e, Vector2 q, float dead)
        {
            var p = EdgePts(s.Era, e);
            Vector2 a = City(s.Era, e.a), b = City(s.Era, e.b);
            float best = float.MaxValue;
            for (int i = 1; i < p.Count; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p[i - 1], p[i]) / 3f));
                for (int k = 0; k <= n; k++)
                {
                    var m = Vector2.Lerp(p[i - 1], p[i], k / (float)n);
                    if (Vector2.Distance(m, a) < dead || Vector2.Distance(m, b) < dead) continue;
                    best = Mathf.Min(best, Vector2.Distance(m, q));
                }
            }
            return best;
        }

        public static CityTarget NearestTarget(GameState s, Card c, Vector2 q, float radius) => NearestTarget(s, c, q, radius, radius * 0.6f);

        // La couleur du type de ticket, comme dans la légende : vert la route, rouge le rail, bleu l'eau.
        public static Color TypeColor(string type) => type == "rail" ? LegendRail : type == "sea" ? LegendSea : type == "tram" ? LegendTram : type == "air" ? LegendAir
            : type == "space" ? LegendSpace : type == "gallery" ? LegendGallery : LegendRoad;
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
            s = state; th = theme; hh = h;
            HideTip();   // le véhicule survolé va être refait : son étiquette part avec lui
            vehPos.Clear();
            vehSpots.Clear();
            var era = s.Era;
            foreach (var g in new[] { baseG, edgeG, routeG, litG, targetG, cityG, tripG }) g.Clear();
            foreach (var st in strips.Values) st?.Clear();
            foreach (var st in stripsBack.Values) st?.Clear();
            backG?.Clear(); routeBackG?.Clear();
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

            // tronçons (24 nov.) : quand on tient un ticket, ceux qu'il peut prendre gardent leur couleur, un peu plus épais ;
            // ceux des autres types s'estompent ; ceux de son type loin de tout (pose à part) restent à demi visibles.
            bool holdingCard = h.Card != null && s.Phase == Phase.Day;
            var targets = holdingCard ? Targets(s, h.Card) : new List<CityTarget>();
            h.Targets = targets;
            var possibleCities = new HashSet<string>(targets.Where(x => !x.IsEdge).Select(x => x.City));
            var possibleEdges = new HashSet<string>(targets.Where(x => !x.IsEdge || possibleCities.Contains(x.City)).SelectMany(x => x.Fit.Path).Select(e => e.cle));
            var onRoute = new HashSet<string>(s.Routes.SelectMany(r => r.Legs).Select(l => l.Edge.cle));
            foreach (var e in era.troncons)
            {
                if (!s.EdgeExists(e)) continue; // ligne du lundi pas encore ouverte : rien sur la carte
                float alpha = s.EdgeOpen(e) ? 1f : 0.4f, width = 1f;
                if (holdingCard)
                {
                    if (possibleEdges.Contains(e.cle)) width = 1.45f;
                    else if (e.type != h.Card.T.type) alpha *= 0.25f;
                    else if (!onRoute.Contains(e.cle)) alpha *= 0.6f;
                }
                else if (h.Pax != null && !onRoute.Contains(e.cle)) alpha = 0.3f;
                // pas d'étiquette de prix au repos (24 nov.) : seulement sur la cible accrochée
                DrawEdge(e, alpha, !s.EdgeOpen(e), false, width);
            }

            // trajets posés (24 nov.) : un trait fin de la couleur du trajet, sur le tronçon du bon type ; deux trajets sur le même
            // tronçon passent côte à côte (voies parallèles) ; au survol d'un trajet, il s'éclaire et le reste pâlit. Aucune étiquette.
            var lanes = new Dictionary<Leg, float>();
            foreach (var g in s.Routes.SelectMany(r => r.Legs).GroupBy(l => l.Edge.cle))
            {
                var list = g.ToList();
                for (int i = 0; i < list.Count; i++) lanes[list[i]] = (i - (list.Count - 1) / 2f) * 6f;
            }
            Demands();   // 29 nov. (soir, bloc 2) : les demandes du jour, près de leur ville (sous les véhicules et leurs passagers)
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
                    // posé (24 nov.) : un tracé en pointillés à l'encre par-dessus le tronçon, jusqu'à la nuit
                    (Behind(l.Edge) ? routeBackG : routeG).Polyline(pts, 2.6f, dim ? Fade(th.Ink, 0.3f) : th.Ink, 6, 4);
                }
                LegVehicles(r, lanes, col, dim);
                Convoy(r.Legs, r.Pax, FreeVehicleSpot(Offset(LegPts(era, r.Legs[0]), lanes.TryGetValue(r.Legs[0], out var l0) ? l0 : 0), Illustre ? Reglages.VehiculePlace : 0.3f),
                    r.Legs[0], col, dim, r, RouteBuilder.Seats(r, 0), r.Legs[0].Seats);   // 29 nov. (soir) : Leg.Seats compte le Billet de groupe
            }


            // le ticket tenu (24 nov.) : les ronds à la plume se dessinent à part (DrawTargets, à chaque image) ;
            // ici, la seule étiquette, celle de la cible accrochée, sur un petit papier à côté de la ville
            if (holdingCard && h.Hooked != null)
            {
                var c = City(era, h.Hooked.City);
                // 29 nov. (soir, bloc 3) : l'aperçu avant de lâcher : le véhicule du ticket posé sur le chemin, et une seule étiquette
                // « Malle-poste · 2 places · 3 F — arrive jeu. 5 » (+ « à l'heure » / « en retard » pour le voyageur choisi)
                string text = h.Hooked.Locked ? "à acheter · " + h.Hooked.Fit.Path.Where(e => !s.EdgeOpen(e)).Sum(e => e.amelioration) + " F"
                    : h.Card.Name + " · " + h.Card.Seats + (h.Card.Seats > 1 ? " places" : " place") + " · " + h.Card.Cost + " F — arrive "
                        + ShortDay(h.Hooked.Fit.Dep + h.Hooked.Fit.Days - 1)
                        + (h.Card.Smoke > 0 ? " · +" + h.Card.Smoke * s.P.suieParFumee + " Suie" : "")   // playtest du 26 nov. : la Suie se voit à la pose
                        + ChosenNote(h.Hooked.Fit, h.Chosen);
                if (Reglages.EtiquetteCible || h.Hooked.Locked) PaperLabel(text, c, c.x < City(era, "bru").x);   // 29 nov. (soir) : éteinte, sauf « à acheter »
                if (!h.Hooked.Locked && h.Hooked.Fit.Path.Count > 0)
                {
                    var pp = PathPts(h.Hooked.Fit);
                    var vp = Along(pp, 0.5f);
                    var pv = VehicleNode("Aperçu du véhicule", h.Card, vp, StateColor(h.Card.T.type));
                    var cg = Group(pv);
                    cg.alpha = 0.8f;
                    cg.blocksRaycasts = false;
                    if (Illustre) Heading(pv, pp, vp);
                }
            }
            DrawTargets(s, th, h, Time.unscaledTime);
            // correspondances (24 nov.) : à la ville où il descend, le médaillon du voyageur, une petite valise, un anneau bleu qui pulse
            foreach (var g in s.Transfers.Where(t => t.Ready <= s.Day).GroupBy(t => t.At))
            {
                int j = 0;
                foreach (var p in g) Waiting(p, City(era, g.Key), j++);
            }
            // villes
            var names = new List<(string name, float x, float y, Color bg, float alpha, bool drawn)>();
            foreach (var v in era.villes)
            {
                var c = new Vector2(v.x, v.y);
                bool big = v.cle == "bru", isEnd = h.Pax != null && h.Pax.Ville == v.cle;
                if (isEnd) cityG.Ring(c, 20, th.Hi, 4);
                bool focus = h.Focus == v.cle && !isEnd;
                if (focus && !(Illustre && art != null))   // (écran final : l'étiquette passe en bleu)
                {
                    // la destination du voyageur au guichet : un cercle bleu (pas de date sur la carte)
                    // quand un ticket est tenu, il passe à l'extérieur : le rond du ticket se trace à l'intérieur
                    // (playtest du 26 nov.) il ne touche pas le nom, écrit plus bas
                    float fr = holdingCard ? 21 : 19;
                    cityG.Circle(c, fr, new Color(FocusBlue.r, FocusBlue.g, FocusBlue.b, holdingCard ? 0.1f : 0.18f));
                    cityG.Ring(c, fr, FocusBlue, holdingCard ? 3 : 4);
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
                    // une ville qu'on ne peut pas viser avec le ticket tenu : rond et nom en gris pâle
                    bool unreachable = holdingCard && !possibleCities.Contains(v.cle) && !targets.Any(x => x.Fit.From == v.cle)
                        && !s.Routes.Any(r => r.Cities().Contains(v.cle));
                    // une ville que le dessin n'a pas (2020, carte de test : colonie lunaire, sortie extérieure) : son rond, dessiné ici
                    // les cartes de 1960 n'ont ni villes ni noms : tous les ronds (Bruxelles en carré, comme sur la carte de Melissa)
                    if (!InDrawing(v.cle))
                    {
                        // 1840 illustré (28 nov.) : un jeton crème sur chaque place, Bruxelles plus grand et rouge
                        if (Illustre) { }   // écran final (28 nov.) : plus de jetons, le monument et son étiquette
                        else if (big) cityG.Box(c.x - 8, c.y - 8, 16, 16, Color.white, th.Ink, 3.5f);
                        else cityG.Disc(c, 7, Color.white, th.Ink, 2.5f);
                    }
                    if (unreachable && !Illustre) cityG.Circle(c, 10, new Color(th.Land.r, th.Land.g, th.Land.b, 0.7f));
                    names.Add((v.nom, v.x, v.y, focus ? FocusMark : new Color(th.Land.r, th.Land.g, th.Land.b, 1f), unreachable ? 0.3f : 1f, InDrawing(v.cle)));
                    // le dessin a déjà les villes et leurs noms
                    continue;
                }
                cityG.Disc(c, big ? 10 : 7, big ? th.Bru : th.Paper, th.Ink, 2.5f);
                float lx = v.etiquetteAGauche ? v.x - 12 - 220 : v.x + 12;
                var t = UIKit.LabelAt(labels, v.nom, th.TitleFont, big ? 21 : 17, th.Ink, lx, v.y - 10 + v.decalageEtiquette - 22, 220, 26,
                    v.etiquetteAGauche ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = th.Paper; o.effectDistance = new Vector2(1.5f, -1.5f);
                if (focus && !(Illustre && art != null))   // (écran final : l'étiquette passe en bleu)
                {
                    // le nom surligné en bleu clair, derrière le texte
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float tw = UIKit.FitWidth(t) + 8;
                    var mark = UIKit.Rect(labels, "Surligné", FocusMark);
                    UIKit.Place(mark.rectTransform, v.etiquetteAGauche ? lx + 220 - tw + 4 : lx - 4, v.y - 10 + v.decalageEtiquette - 20, tw, 24);
                    mark.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
                }
            }
            spotName = Illustre && h.Spot != null ? era.NomVille(h.Spot) : null;
            // la ville du voyageur survolé s'allume (29 nov. : seulement elle, un anneau doré ; le reste de la carte ne pâlit plus)
            if (spotName != null) { var sc = City(era, h.Spot); litG.Ring(sc, 22, Gold, 4); litG.Ring(sc, 30, Fade(Gold, 0.45f), 3); }
            if (Illustre) IlNames(names); else DrawNames(names);

            // voyageurs en route : un convoi par trajet parti (ceux qui sont partis ensemble), qui avance chaque nuit
            foreach (var g in s.Trips.GroupBy(tr => tr.Color + "|" + tr.T0 + "|" + tr.Legs[0].Edge.cle))
            {
                var trips = g.ToList();
                var main = trips.OrderByDescending(tr => tr.Legs.Count).First();
                float el = s.Day - main.T0 + (h.Anim >= 0 ? h.Anim : 0);
                int li = main.LegAt(el, out float prog);
                var pos = Along(LegPts(era, main.Legs[li]), Mathf.Max(0.12f, prog));
                bool lit = anyLit && main.Legs.Any(l => h.LitLegs.Contains(l));
                Convoy(main.Legs, trips.Select(tr => tr.P), pos, main.Legs[li], th.Route(main.Color), anyLit && !lit, null, 0, 0, trips);
            }
        }
        // Le survol d'un trajet (24 nov.) : le reste de la carte pâlit, ses tronçons s'éclairent, sa destination prend le cercle bleu.
        // Sur un calque à part : les véhicules et les médaillons ne sont pas redessinés sous la souris.
        public void Highlight(GameState state, EraTheme theme, List<Leg> legs, string dest)
        {
            s = state; th = theme;
            litG.Clear();
            if (dest == null && (legs == null || legs.Count == 0)) return;
            // 29 nov. (Sophie) : sur la carte illustrée, plus de voile sur toute la carte ; seul le trajet s’éclaire
            if (!Illustre) litG.Box(0, 0, W, H, new Color(th.Land.r, th.Land.g, th.Land.b, 0.55f), Color.clear, 0);
            ClearMoons();
            if (legs != null)
            {
                foreach (var l in legs)
                {
                    var pts = EdgePts(s.Era, l.Edge);
                    litG.Polyline(pts, 14, Fade(th.Hi, 0.45f));
                    litG.Polyline(pts, 5, th.Ink);
                    litG.Polyline(pts, 3, th.Hi);
                }
                if (Reglages.Lunes) NightsOfLegs(legs);
            }
            if (dest != null)
            {
                var c = City(s.Era, dest);
                litG.Circle(c, 19, new Color(FocusBlue.r, FocusBlue.g, FocusBlue.b, 0.25f));
                litG.Ring(c, 19, FocusBlue, 4);
            }
        }

        // 27 nov. (le voyageur d'abord) : au survol d'un ticket possible, le trajet qu'il poserait, en aperçu : le reste pâlit,
        // le chemin prend la couleur de son terrain avec des pointillés à l'encre, la ville du voyageur garde son cercle bleu.
        public void Preview(GameState state, EraTheme theme, CardFit f, Card card, string dest)
        {
            s = state; th = theme;
            litG.Clear();
            if (f == null || f.Path == null || f.Path.Count == 0) return;
            if (!Illustre) litG.Box(0, 0, W, H, new Color(th.Land.r, th.Land.g, th.Land.b, 0.45f), Color.clear, 0);   // (29 nov. : pas sur la carte illustrée)
            var col = TypeColor(card.T.type);
            var pts = PathPts(f);
            ClearMoons();
            litG.Polyline(pts, 12, Fade(col, 0.5f));
            litG.Polyline(pts, 3, col);
            litG.Polyline(pts, 2.2f, th.Ink, 6, 4);
            // 30 nov. (les étapes) : le trajet découpé par jour, et une lune là où le voyageur dort
            if (Reglages.Lunes && f.Path != null && f.Days > 0)
            {
                int len = f.Path.Sum(e => Mathf.Max(1, e.longueur));
                NightsAlong(pts, len, f.Days, f.Dep, col);
            }
            if (dest != null)
            {
                var c = City(s.Era, dest);
                litG.Circle(c, 19, new Color(FocusBlue.r, FocusBlue.g, FocusBlue.b, 0.25f));
                litG.Ring(c, 19, FocusBlue, 4);
            }
        }

        // ---------------------------------------------------------------- 30 nov. : les nuits (« étapes par jour »)

        RectTransform moons;
        void ClearMoons()
        {
            if (moons == null) moons = UIKit.Stretch(UIKit.Node("Lunes", Inner));
            moons.SetAsLastSibling();
            UIKit.Clear(moons);
        }

        // Un bout de chemin, entre deux fractions de sa longueur.
        static List<Vector2> SubPath(List<Vector2> p, float f0, float f1)
        {
            var l = new List<Vector2> { Along(p, f0) };
            float tot = 0; for (int i = 1; i < p.Count; i++) tot += Vector2.Distance(p[i - 1], p[i]);
            float acc = 0;
            for (int i = 1; i < p.Count; i++)
            {
                acc += Vector2.Distance(p[i - 1], p[i]);
                float fr = tot > 0 ? acc / tot : 1;
                if (fr > f0 && fr < f1) l.Add(p[i]);
            }
            l.Add(Along(p, f1));
            return l;
        }

        // Un chemin de « len » étapes fait en « days » jours à partir du soir « dep » : chaque jour sa teinte (foncée, claire), et une
        // lune au bout de chaque journée sauf la dernière (le voyageur arrive le soir). Les étapes d'un jour : len ÷ days, arrondi au-dessus.
        void NightsAlong(List<Vector2> pts, int len, int days, int dep, Color col)
        {
            int perDay = Mathf.CeilToInt(len / (float)Mathf.Max(1, days));
            float prev = 0;
            for (int d = 0; d < days; d++)
            {
                float f1 = d == days - 1 ? 1f : Mathf.Min(1f, (d + 1) * perDay / (float)len);
                var tint = d % 2 == 0 ? Color.Lerp(col, Color.black, 0.25f) : Color.Lerp(col, Color.white, 0.35f);
                if (f1 > prev) litG.Polyline(SubPath(pts, prev, f1), 5f, tint);
                if (d < days - 1) Moon(Along(pts, f1), dep + d);
                prev = f1;
            }
        }

        // Les nuits d'un trajet posé, tronçon par tronçon (jours de chaque tronçon et jour de départ comme le jeu les calcule) ; entre
        // deux tronçons, une lune à la ville pour chaque nuit qu'on y passe.
        void NightsOfLegs(List<Leg> legs)
        {
            for (int i = 0; i < legs.Count; i++)
            {
                var l = legs[i];
                var pts = EdgePts(s.Era, l.Edge);
                if (l.From != l.Edge.a) pts.Reverse();
                NightsAlong(pts, Mathf.Max(1, l.Edge.longueur), Mathf.Max(1, l.Days), l.Dep, TypeColor(l.Edge.type));
                int arrive = l.Dep + Mathf.Max(1, l.Days) - 1;
                if (i + 1 < legs.Count)
                    for (int n = arrive, k = 0; n < legs[i + 1].Dep; n++, k++) Moon(pts[pts.Count - 1] + new Vector2(k * 16, 0), n);
            }
        }

        // Une lune (picto_lune) et, au-dessus, le jour de la nuit en manuscrit (« mer. »).
        void Moon(Vector2 p, int night)
        {
            const float r = Reglages.LuneTaille;
            var art = MelissaArt.Illustre("interface/icones/picto_lune");
            if (art != null) MelissaArt.Image(moons, art, p.x - r, p.y - r, 2 * r, 2 * r, "Lune");
            else { var g = UIKit.Shape(moons, "Lune", p.x - r, p.y - r, 2 * r, 2 * r, new Rect(0, 0, 2 * r, 2 * r)); g.Disc(new Vector2(r, r), r - 1, new Color(0.98f, 0.94f, 0.86f), th.Ink, 1.4f); g.raycastTarget = false; }
            string day = s.Era.Weekday(night);
            if (!string.IsNullOrEmpty(day) && day.Length > 3) day = day.Substring(0, 3) + ".";
            var t = UIKit.LabelAt(moons, day, FontLib.Get(FontLib.Caveat), 19, th.Ink, p.x - 34, p.y - r - 21, 68, 22, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
        }

        // Pendant qu'on glisse un passager ou un véhicule hors d'un trajet : ses tronçons pâlissent (sur le calque à part).
        public void Pale(GameState state, EraTheme theme, List<Leg> legs)
        {
            s = state; th = theme;
            litG.Clear();
            if (legs == null) return;
            foreach (var l in legs) litG.Polyline(EdgePts(s.Era, l.Edge), 12, new Color(th.Land.r, th.Land.g, th.Land.b, 0.75f));
        }

        void DrawEdge(TronconData e, float alpha, bool locked, bool priceBadge, float width = 1f)
        {
            var pts = EdgePts(s.Era, e);
            // les tronçons sont en couleur à toutes les époques (consignes du 20 nov.)
            // 1840 illustré : la bande de son terrain répétée le long de la courbe
            if (Illustre && Behind(e)) StyledEdge(backG, BackStrip, pts, EdgeKind(e), alpha * (locked ? 0.6f : 1f), width);
            else if (Illustre) StyledEdge(edgeG, MapStrip, pts, EdgeKind(e), alpha * (locked ? 0.6f : 1f), width);
            else DrawEdgeAsLegend(pts, e.type, alpha, locked, width);
            // 30 nov. (Sophie : la vitesse en « étapes par jour ») : un relais à chaque frontière entre deux étapes (longueur − 1 relais),
            // à intervalles égaux le long de la courbe ; pas de relais sur les villes
            if (Reglages.Relais && e.longueur > 1)
            {
                var g = cityG;   // au-dessus de la bande illustrée du chemin, sous les villes
                var ring = Color.Lerp(TypeColor(e.type), Color.black, 0.35f);
                ring.a = alpha;
                var paper = new Color(0.98f, 0.95f, 0.87f, alpha);
                foreach (var p in Relais(pts, e.longueur)) g.Disc(p, Reglages.RelaisRayon, paper, ring, Reglages.RelaisTrait);
            }
            if (locked && priceBadge)
            {
                var mid = Along(pts, 0.5f);
                Badge(mid.x, mid.y - 16, "à acheter · " + e.amelioration + " F", Color.white, th.Muted, null);
            }
        }

        // Une couleur par terrain, la même que le cadre des tickets (proto 1840 v2) : route verte, rail rouge, eau bleue.
        // Le rouge et le vert ont la même clarté : le rail a des tirets blancs et l'eau des points, pour les daltoniens.
        public static readonly Color LegendRoad = EraTheme.Hex("#648F3C"), LegendRail = EraTheme.Hex("#FD2731"), LegendSea = EraTheme.Hex("#3C7C8F");
        // 1960 (26 nov.) : le tram vicinal en ocre, l'avion en violet (en attendant la légende de Melissa)
        public static readonly Color LegendTram = EraTheme.Hex("#F28C28"), LegendAir = EraTheme.Hex("#8E6BBF");
        // 2020 (26 nov., transports-2020.json) : l'espace en bleu nuit, les galeries en brun ; tram et air aux couleurs de 2020, aussi en 1960
        public static readonly Color LegendSpace = EraTheme.Hex("#2B2D5C"), LegendGallery = EraTheme.Hex("#8B5A3C");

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

        void DrawEdgeAsLegend(List<Vector2> pts, string type, float alpha, bool locked, float w = 1f)
        {
            switch (type)
            {
                case "road":
                    edgeG.Polyline(pts, 4.5f * w, Fade(LegendRoad, alpha), locked ? 6 : 0, locked ? 6 : 0);
                    break;
                case "rail":
                    edgeG.Polyline(pts, 5.5f * w, Fade(LegendRail, alpha), locked ? 4 : 0, locked ? 7 : 0);
                    edgeG.Polyline(pts, 2f * w, Fade(Color.white, alpha), 5, 4);
                    break;
                case "sea":
                    for (int i = 1; i < pts.Count; i++)
                    {
                        float len = Vector2.Distance(pts[i - 1], pts[i]);
                        for (float d = 0; d <= len; d += 10) edgeG.Circle(Vector2.Lerp(pts[i - 1], pts[i], d / len), 3f * w, Fade(LegendSea, alpha));
                    }
                    break;
                case "tram":
                    edgeG.Polyline(pts, 4.5f * w, Fade(LegendTram, alpha), locked ? 6 : 0, locked ? 6 : 0);
                    edgeG.Polyline(pts, 1.2f * w, Fade(Color.white, alpha));
                    break;
                case "air":
                    edgeG.Polyline(pts, 2.5f * w, Fade(LegendAir, alpha), 8, 5);
                    break;
                case "space":
                    // l'espace : tirets épais bleu nuit, une étoile blanche au milieu de chaque tiret
                    edgeG.Polyline(pts, 4f * w, Fade(LegendSpace, alpha), 10, 6);
                    edgeG.Polyline(pts, 1.5f * w, Fade(Color.white, alpha), 2, 14);
                    break;
                case "gallery":
                    // les galeries : un trait brun épais bordé de noir (un tunnel)
                    edgeG.Polyline(pts, 7f * w, Fade(EraTheme.Hex("#141414"), alpha), locked ? 6 : 0, locked ? 6 : 0);
                    edgeG.Polyline(pts, 4f * w, Fade(LegendGallery, alpha), locked ? 6 : 0, locked ? 6 : 0);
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
        void Convoy(List<Leg> legs, IEnumerable<Traveler> pax, Vector2 pos, Leg cur, Color col, bool dim, Route planned, int used, int seats, List<Trip> convoy = null)
        {
            string dest = legs[legs.Count - 1].To;
            var veh = VehicleNode(planned != null ? "Véhicule du trajet " + planned.Id : "Véhicule en route", cur.Card, pos, col);
            var hv = veh.gameObject.AddComponent<TitleHover>();
            // 29 nov. (soir, bloc 1) : le voyageur du guichet ne peut pas y monter : le survol dit pourquoi (le véhicule ne pâlit
            // pas : il y a toujours quelqu'un au guichet, il resterait pâli toute la journée)
            string why = null;
            bool joinable = planned != null && hh != null && hh.Joinable != null && hh.Joinable.Contains(planned);
            if (planned != null && hh != null && hh.Chosen != null && !joinable)
            {
                var k = RouteBuilder.CheckPax(s, hh.Chosen, planned);
                why = hh.Chosen.Who + " : " + (!k.Ok ? k.Why : "ce trajet ne va pas à " + s.Era.NomVille(hh.Chosen.Ville));
            }
            hv.enter = () =>
            {
                HoverTrip?.Invoke(legs, dest, null);
                var tip = TripTip?.Invoke(legs, null);
                ShowTip(why != null ? why + (string.IsNullOrEmpty(tip) ? "" : "\n" + tip) : tip, pos);
            };
            hv.exit = () => { HoverTrip?.Invoke(null, null, null); HideTip(); };
            if (planned != null)
            {
                // 27 nov. : le voyageur choisi peut y monter → un cadre (doré depuis le 29 nov. soir) autour du véhicule ; un clic l'y fait monter
                if (joinable)
                {
                    float b = Reglages.CadreVehiculeEpaisseur;
                    var frame = UIKit.Stretch(UIKit.Node("Cadre vert", veh), -b - 2, -b - 2, -b - 2, -b - 2).gameObject.AddComponent<ShapeGraphic>();
                    frame.viewBox = new Rect(0, 0, 42 + 2 * b + 4, 28 + 2 * b + 4);
                    frame.Box(b / 2, b / 2, 42 + b + 4, 28 + b + 4, Color.clear, Reglages.CadreVehicule, b);
                    frame.raycastTarget = false;
                }
                // 27 nov. (bloc 3) : le bénéfice prévu, écrit petit sous le véhicule (refait à chaque montée ou descente)
                if (RouteGain != null && planned.Pax.Count > 0) GainLabel(RouteGain(planned), pos + new Vector2(0, (Illustre ? 14 * Reglages.VehiculeCarte + 11 : 25) + Reglages.SiegeTaille + 10));   // sous la rangée des sièges
                vehPos[planned] = pos;
                var p = Pointer.On(veh.gameObject);
                p.Click = _ => VehicleClick?.Invoke(planned);
                p.Begin = e => VehicleDrag?.Invoke(planned, e, 0);
                p.Move = e => VehicleDrag?.Invoke(planned, e, 1);
                p.End = e => VehicleDrag?.Invoke(planned, e, 2);
            }
            if (planned == null && convoy != null)
            {
                UIKit.Stretch(UIKit.Rect(veh, "Zone du convoi", Color.clear, true).rectTransform);
                Pointer.On(veh.gameObject).Click = _ => ConvoyClick?.Invoke(convoy);
            }
            if (dim) veh.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
            // 28 nov. : pendant qu'il roule jusqu'à sa place (GameView.RollFx), le véhicule posé reste caché
            if (planned != null && planned == HiddenVehicle) Group(veh).alpha = 0;
            // 1840 illustré : le véhicule tourné dans le sens de la marche (de profil, il regarde vers la droite : retourné
            // s'il va vers la gauche, penché comme la courbe, sans trop)
            if (Illustre) Heading(veh, LegPts(s.Era, cur), pos);

            // les médaillons, au-dessus à droite du véhicule (28 nov. : plus grands, avec l'état : à l'heure ou pas)
            float D = Reglages.MedaillonCarte;
            float vk = Illustre ? Reglages.VehiculeCarte : 1f;
            float x = pos.x + 21 * vk + 5 + D / 2, y = pos.y - 14 * vk - D / 2 + 6;
            foreach (var t in pax)
            {
                var traveler = t;
                int stop = legs.FindIndex(l => l.To == t.Ville);
                bool onTime = stop >= 0 && legs[stop].Dep + legs[stop].Days - 1 <= t.Delai;
                var m = Medallion(t, x, y, D, col, onTime);
                var mh = m.gameObject.AddComponent<TitleHover>();
                var mpos = new Vector2(x, y);
                mh.enter = () => { HoverTrip?.Invoke(legs, traveler.Ville, traveler); ShowTip(TripTip?.Invoke(legs, traveler), mpos); };
                mh.exit = () => { HoverTrip?.Invoke(null, null, null); HideTip(); };
                if (planned != null)
                {
                    // on le glisse jusqu'au comptoir ou au banc pour le faire descendre ; un clic ne fait rien
                    var p = Pointer.On(m.gameObject);
                    p.Begin = e => PaxDrag?.Invoke(planned, traveler, e, 0);
                    p.Move = e => PaxDrag?.Invoke(planned, traveler, e, 1);
                    p.End = e => PaxDrag?.Invoke(planned, traveler, e, 2);
                }
                if (dim) m.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                x += D + 4;
            }
            if (planned == null) return;
            // 29 nov. (soir, bloc 4) : sous le véhicule, la rangée des sièges de son tronçon (pris : pleins ; libres : pointillés,
            // dorés si le voyageur choisi peut y monter) et « 1/2 » ; un clic sur la rangée fait monter (comme avant les ronds)
            if (Reglages.SiegesToujours || (hh != null && hh.OpenRoute == planned)) SeatRow(planned, 0, pos, joinable, dim);   // 29 nov. (soir) : seulement le véhicule cliqué
        }

        // La rangée des sièges d'un véhicule posé (tronçon legIndex du trajet r), centrée sous le véhicule. Un passager occupe
        // une place sur chaque tronçon jusqu'à sa ville (RouteBuilder.Seats) ; les places du ticket comptent le Billet de groupe.
        void SeatRow(Route r, int legIndex, Vector2 pos, bool joinable, bool dim)
        {
            int cap = r.Legs[legIndex].Seats, used = Mathf.Min(cap, RouteBuilder.Seats(r, legIndex));
            if (cap <= 0) return;
            float vk = Illustre ? Reglages.VehiculeCarte : 1f, d = Reglages.SiegeTaille, gap = 4;
            var font = FontLib.Get(FontLib.Inter);
            var ink = EraTheme.Hex("#111111");
            string count = used + "/" + cap;
            float cw = UIKit.TextWidth(count, font, Reglages.SiegeChiffre, FontStyle.Bold) + 6;
            float w = 6 + cap * d + (cap - 1) * gap + 4 + cw, h = d + 6;
            var row = Node("Sièges du trajet " + r.Id + " (" + (legIndex + 1) + ")", pos.x, pos.y + 14 * vk + 4 + h / 2, w, h);
            var g = UIKit.Stretch(UIKit.Node("Rangée", row)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h);
            g.Box(0.5f, 0.5f, w - 1, h - 1, new Color(TokenCream.r, TokenCream.g, TokenCream.b, 0.95f), ink, 1.2f);
            for (int k = 0; k < cap; k++)
            {
                var c = new Vector2(6 + d / 2 + k * (d + gap), h / 2);
                if (k < used) { g.Circle(c, d / 2, ink); continue; }
                var ring = new List<Vector2>();
                for (int i = 0; i < 20; i++) { float a = i / 20f * Mathf.PI * 2; ring.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (d / 2 - 1)); }
                g.Polyline(ring, joinable ? 2.4f : 1.6f, joinable ? Reglages.Dore : ink, 2.6f, 2f, true);
            }
            g.raycastTarget = true;
            var tx = UIKit.LabelAt(row, count, font, Reglages.SiegeChiffre, ink, w - cw - 2, 0, cw, h, TextAnchor.MiddleCenter, FontStyle.Bold);
            tx.raycastTarget = false;
            var route = r;
            if (used < cap) Pointer.On(row.gameObject).Click = _ => SeatClick?.Invoke(route, null);
            if (dim) Group(row).alpha = 0.45f;
        }

        // Le petit véhicule d'un ticket, centré sur pos, avec une bande de la couleur du trajet dessous. 28 nov. (soir) : sur la
        // carte illustrée, plus grand (RÉGLAGE : Reglages.VehiculeCarte).
        RectTransform VehicleNode(string name, Card card, Vector2 pos, Color col)
        {
            var veh = Node(name, pos.x, pos.y, 42, 28);
            var cur = new Leg { Card = card };
            var side = VehicleArtOf?.Invoke(cur.Card);
            var a = side == null ? ArtOf?.Invoke(cur.Card) : null;
            if (side != null)
            {
                // 1960 : le petit véhicule dessiné, de profil, sans cadre (la zone reste cliquable)
                UIKit.Stretch(UIKit.Rect(veh, "Zone", Color.clear, true).rectTransform);
                // 29 nov. : un dessin plus haut que large (le Messager, un piéton) se règle par sa hauteur : il dépasse un peu de la case
                // vers le haut au lieu de devenir minuscule (RÉGLAGE : Reglages.VehiculeHautMax)
                bool tall = side.Src.height > side.Src.width;
                float k2 = Mathf.Min((tall ? 60f : 46f) / side.Src.width, (tall ? Reglages.VehiculeHautMax : 26f) / side.Src.height);
                float dw = side.Src.width * k2, dh = side.Src.height * k2;
                MelissaArt.Image(veh, side, (42 - dw) / 2, 25 - dh, dw, dh, "Dessin");
            }
            else if (a != null)
            {
                UIKit.Stretch(UIKit.Rect(veh, "Bord", th.Ink, true).rectTransform);
                var img = UIKit.Stretch(UIKit.Node("Dessin", veh), 2, 2, 2, 2).gameObject.AddComponent<RawImage>();
                img.texture = a.Tex;
                float u0 = Mathf.Clamp01((a.PictureX - a.Src.x) / a.Src.width);
                img.uvRect = new Rect(u0, 0.12f, 0.97f - u0, 0.76f);
                img.raycastTarget = false;
            }
            else
            {
                UIKit.Stretch(UIKit.Rect(veh, "Bord", th.Ink, true).rectTransform);
                UIKit.Stretch(UIKit.Rect(veh, "Fond", Color.white).rectTransform, 2, 2, 2, 2);
                var g = UIKit.Stretch(UIKit.Node("Dessin", veh)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, 42, 28);
                Vehicle(g, new Vector2(21, 14), cur.Card.T.type, col);
            }
            // une bande de la couleur du trajet, sous le véhicule
            UIKit.Place(UIKit.Rect(veh, "Couleur", col).rectTransform, 0, 25, 42, 3);
            if (Illustre) veh.localScale = Vector3.one * Reglages.VehiculeCarte;
            return veh;
        }

        // 28 nov. (soir, un ticket par tronçon) : les tickets suivants d'un trajet du jour ont leur propre véhicule, sur leur
        // tronçon (au milieu). Survol : le trajet s'éclaire ; clic : le voyageur choisi monte dans le trajet.
        void LegVehicles(Route r, Dictionary<Leg, float> lanes, Color col, bool dim)
        {
            for (int i = 1; i < r.Legs.Count; i++)
            {
                var l = r.Legs[i];
                if (l.Card == r.Legs[i - 1].Card) continue;   // le même ticket sur plusieurs tronçons (hors 1840) : un seul véhicule
                var pts = Offset(LegPts(s.Era, l), lanes.TryGetValue(l, out var lane) ? lane : 0);
                var pos = FreeVehicleSpot(pts, 0.5f);   // 29 nov. (soir) : jamais sous un autre véhicule
                var veh = VehicleNode("Véhicule " + (i + 1) + " du trajet " + r.Id, l.Card, pos, col);
                var legs = r.Legs;
                string dest = legs[legs.Count - 1].To;
                var hv = veh.gameObject.AddComponent<TitleHover>();
                hv.enter = () => { HoverTrip?.Invoke(legs, dest, null); ShowTip(TripTip?.Invoke(legs, null), pos); };
                hv.exit = () => { HoverTrip?.Invoke(null, null, null); HideTip(); };
                var route = r;
                Pointer.On(veh.gameObject).Click = _ => VehicleClick?.Invoke(route);
                if (dim) veh.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                if (Illustre) Heading(veh, pts, pos);
                if (Reglages.SiegesToujours || (hh != null && hh.OpenRoute == r)) SeatRow(r, i, pos, hh != null && hh.Joinable != null && hh.Joinable.Contains(r), dim);   // 29 nov. (soir, bloc 4)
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

        // Le médaillon d'un voyageur : son portrait dans un rond, cerné de la couleur de son trajet. 28 nov. (soir) : plus
        // grand, cadré sur le visage ; un liseré d'état autour (vert : à l'heure ; rouge : en retard ou pas jusqu'à sa ville) ;
        // un groupe porte son nombre de places (« ×4 ») sur une pastille.
        RectTransform Medallion(Traveler t, float x, float y, float d, Color ring, bool? onTime = null)
        {
            var rt = Node("Médaillon de " + t.Who, x, y, d, d);
            var g = UIKit.Stretch(UIKit.Node("Rond", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            if (onTime != null) g.Circle(new Vector2(d / 2, d / 2), d / 2, onTime.Value ? Reglages.MedaillonALHeure : Reglages.MedaillonEnRetard);
            float r0 = onTime != null ? d / 2 - 2.5f : d / 2 - 1;
            g.Circle(new Vector2(d / 2, d / 2), r0, Color.white);
            g.Ring(new Vector2(d / 2, d / 2), r0 - 1.5f, ring, 3f);
            g.raycastTarget = true;
            var face = FaceOf?.Invoke(t);
            if (face != null)
            {
                float inset = d / 2 - r0 + 3f, m = d - 2 * inset;
                var mask = UIKit.Stretch(UIKit.Node("Masque", rt), inset, inset, inset, inset);
                var mg = mask.gameObject.AddComponent<ShapeGraphic>();
                mg.viewBox = new Rect(0, 0, m, m);
                mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                MelissaArt.FaceIn(mask, face, m).raycastTarget = false;
            }
            if (t.Places > 1)
            {
                // la pastille du groupe, en bas à droite : « ×4 »
                float bw = 22, bh = 15;
                var b = UIKit.Place(UIKit.Node("Places", rt), d - bw + 6, d - bh + 3, bw, bh);
                var bg = UIKit.Stretch(UIKit.Node("Fond", b)).gameObject.AddComponent<ShapeGraphic>();
                bg.viewBox = new Rect(0, 0, bw, bh);
                bg.Box(0.5f, 0.5f, bw - 1, bh - 1, th.Ink, th.Ink, 0);
                bg.raycastTarget = false;
                var tx = UIKit.Label(b, "×" + t.Places, FontLib.Get(FontLib.Inter), 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(tx.rectTransform);
                tx.raycastTarget = false;
            }
            return rt;
        }

        // 29 nov. (soir, bloc 2) : les demandes du jour sur la carte. Chaque voyageur du comptoir (et chaque voyageur déjà réservé
        // sur un trajet du jour) a un petit médaillon près de sa ville de destination, sa date limite dessous (« avant mer. 4 »,
        // « sans date ») ; un groupe porte « ×3 ». Plusieurs demandes pour la même ville : côte à côte. Réservé : le médaillon
        // pâlit, une coche et son jour d'arrivée (vert à l'heure, rouge en retard). Refusé ou renvoyé à demain : il n'y est plus.
        // Les personnages restent au guichet : un clic sur le médaillon le choisit, comme un clic sur son bordereau.
        // La place de la rangée est calculée depuis la carte (ville, son étiquette, les tronçons) : rien d'écrit en dur pour 1840.
        void Demands()
        {
            if (s.Phase != Phase.Day || !Reglages.MedaillonsDemandes) return;   // 29 nov. (soir, « alléger ») : éteint
            var list = new List<(Traveler t, Route r)>();
            foreach (var t in s.Waiting.Where(t => !t.OnBench && t.At == null)) list.Add((t, null));
            foreach (var r in s.Routes) foreach (var t in r.Pax.Where(p => p.At == null)) list.Add((t, r));
            if (list.Count == 0) return;
            var edges = s.Era.troncons.Where(e => s.EdgeExists(e)).Select(e => EdgePts(s.Era, e)).ToList();
            var font = FontLib.Get(FontLib.IMFell);
            float D = Reglages.MedaillonDemande, gap = 6, lh = Reglages.DemandeDateTaille + 12;
            var threads = Node("Fils des demandes", W / 2, H / 2, W, H).gameObject.AddComponent<ShapeGraphic>();
            threads.viewBox = new Rect(0, 0, W, H);
            threads.raycastTarget = false;
            foreach (var g in list.GroupBy(x => x.t.Ville))
            {
                var c = City(s.Era, g.Key);
                var items = g.OrderBy(x => x.r != null ? 1 : 0).ThenBy(x => x.t.Uid)
                    .Select(x => (x.t, x.r, text: DemandText(x.t, x.r, out var ink, out bool ok), ink, ok)).ToList();
                // une demande : la date sous le médaillon ; plusieurs pour la même ville : une colonne, chaque date à droite
                // de son médaillon (une rangée serait trop large et partirait loin de la ville)
                bool column = items.Count > 1;
                var tags = items.Select(x => DateTagWidth(x.text, x.r != null)).ToList();
                float w = column ? D + 6 + tags.Max() : Mathf.Max(D, tags[0]);
                float h = column ? items.Count * D + (items.Count - 1) * 4 : D + 6 + lh;
                float halfW = (UIKit.TextWidth(s.Era.NomVille(g.Key), font, 24) + 16) / 2, halfH = 16;
                var at = DemandSpot(g.Key, c, w, h, halfW, halfH, edges);
                // un fil pointillé de la ville à sa rangée : on voit à quelle ville elle appartient, même poussée un peu loin
                var rowEdge = new Vector2(Mathf.Clamp(c.x, at.x - w / 2, at.x + w / 2), Mathf.Clamp(c.y, at.y - h / 2, at.y + h / 2));
                if (Vector2.Distance(rowEdge, c) > halfH + 8)
                    threads.Polyline(new List<Vector2> { c, rowEdge }, 2.4f, Fade(EraTheme.Hex("#111111"), 0.6f), 5, 4);
                for (int i = 0; i < items.Count; i++)
                {
                    if (!column) { DemandMedallion(items[i].t, items[i].r, items[i].text, items[i].ink, at.x, at.y - h / 2 + D / 2, D, null); continue; }
                    float mx = at.x - w / 2 + D / 2, my = at.y - h / 2 + D / 2 + i * (D + 4);
                    DemandMedallion(items[i].t, items[i].r, items[i].text, items[i].ink, mx, my, D, new Vector2(mx + D / 2 + 6 + tags[i] / 2, my));
                }
            }
        }

        // La date sous le médaillon : « avant mer. 4 », « sans date » ; réservé : le jour d'arrivée (vert, ou rouge en retard).
        string DemandText(Traveler t, Route r, out Color ink, out bool onTime)
        {
            ink = EraTheme.Hex("#111111");
            onTime = true;
            if (r == null) return t.Cas != null && t.Cas.fenetre >= 18 ? "sans date" : "avant " + ShortDay(t.Delai);
            int stop = r.Legs.FindIndex(l => l.To == t.Ville);
            int arr = stop >= 0 ? r.Legs[stop].Dep + r.Legs[stop].Days - 1 : -1;
            onTime = stop >= 0 && arr <= t.Delai;
            ink = onTime ? Reglages.MedaillonALHeure : Reglages.MedaillonEnRetard;
            return stop >= 0 ? ShortDay(arr) : "ailleurs";
        }

        static float DateTagWidth(string text, bool tick) =>
            UIKit.TextWidth(text, FontLib.Get(FontLib.Inter), Reglages.DemandeDateTaille, FontStyle.Bold) + (tick ? 22 : 0) + 12;

        // Sous l'étiquette, à droite, à gauche, puis au-dessus : la place la plus loin des tronçons et des autres villes, dans le cadre.
        Vector2 DemandSpot(string city, Vector2 c, float w, float h, float halfW, float halfH, List<List<Vector2>> edges)
        {
            var spots = new[] { new Vector2(0, halfH + h / 2 + 4), new Vector2(halfW + w / 2 + 6, 0), new Vector2(-halfW - w / 2 - 6, 0),
                new Vector2(halfW + w / 2 + 6, halfH + h / 2), new Vector2(-halfW - w / 2 - 6, halfH + h / 2), new Vector2(0, -halfH - h / 2 - 4),
                new Vector2(halfW + w / 2 + 6, -halfH - h / 2 + 10), new Vector2(-halfW - w / 2 - 6, -halfH - h / 2 + 10) };
            var others = s.Era.villes.Where(v => v.cle != city).Select(v => City(s.Era, v.cle)).ToList();
            Vector2 best = c + spots[0];
            float bestScore = float.MinValue;
            foreach (var o in spots)
            {
                var p = c + o;
                float score = 14;
                for (int i = 0; i <= 4; i++)
                    for (int j = 0; j <= 2; j++)
                    {
                        var q = p + new Vector2((i / 4f - 0.5f) * w, (j / 2f - 0.5f) * h);
                        foreach (var e in edges) score = Mathf.Min(score, Distance(e, q, Vector2.zero, 0));
                        foreach (var oc in others) if (Mathf.Abs(q.x - oc.x) < 70 && Mathf.Abs(q.y - oc.y) < 26) score -= 200;   // jamais sur le nom d'une autre ville
                    }
                // hors du cadre visible (le bas de la carte est rogné par le cadre de l'écran illustré) : à éviter
                if (p.x - w / 2 < 12 || p.x + w / 2 > W - 12 || p.y - h / 2 < 10 || p.y + h / 2 > H - (Illustre ? 44 : 6)) score -= 1000;
                score -= o.magnitude / 25f;   // plus près de sa ville, mieux c'est
                if (score > bestScore + 0.5f) { bestScore = score; best = p; }
            }
            return best;
        }

        void DemandMedallion(Traveler t, Route r, string under, Color ink, float x, float y, float D, Vector2? tagAt)
        {
            bool reserved = r != null;
            var m = Medallion(t, x, y, D, reserved ? th.Route(r.Color) : th.Ink);
            m.name = "Demande de " + t.Who;
            var font = FontLib.Get(FontLib.Inter);
            int fs = Reglages.DemandeDateTaille;
            float tw = DateTagWidth(under, reserved), th2 = fs + 8;
            var tp = tagAt ?? new Vector2(x, y + D / 2 + 4 + th2 / 2);
            var tag = Node("Date de " + t.Who, tp.x, tp.y, tw, th2);
            var bg = UIKit.Stretch(UIKit.Node("Fond", tag)).gameObject.AddComponent<ShapeGraphic>();
            bg.viewBox = new Rect(0, 0, tw, th2);
            bg.Box(0.75f, 0.75f, tw - 1.5f, th2 - 1.5f, TokenCream, ink, 1.5f);
            if (reserved) bg.Polyline(new[] { new Vector2(7, th2 * 0.5f), new Vector2(12, th2 * 0.75f), new Vector2(21, th2 * 0.22f) }, 3f, ink);   // la coche
            bg.raycastTarget = false;
            var tx = UIKit.LabelAt(tag, under, font, fs, ink, reserved ? 26 : 6, 0, tw - (reserved ? 26 : 6), th2, TextAnchor.MiddleLeft, FontStyle.Bold);
            tx.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (reserved)
            {
                // un voile crème sur le portrait (un fondu du médaillon effacerait le visage, masqué)
                var veil = UIKit.Stretch(UIKit.Node("Voile", m)).gameObject.AddComponent<ShapeGraphic>();
                veil.viewBox = new Rect(0, 0, D, D);
                veil.Circle(new Vector2(D / 2, D / 2), D / 2 - 1, new Color(TokenCream.r, TokenCream.g, TokenCream.b, 1 - Reglages.MedaillonReserve));
                veil.raycastTarget = false;
            }
            if (reserved) Group(m).blocksRaycasts = false;   // déjà à bord : il ne retient pas la souris
            var traveler = t;
            var hv = m.gameObject.AddComponent<TitleHover>();
            var tip = t.Who + " · pour " + s.Era.NomVille(t.Ville) + (t.Places > 1 ? " · " + t.Places + " places" : "")
                + (reserved ? " · réservé" : "");
            hv.enter = () => ShowTip(tip, new Vector2(x, y - D / 2));
            hv.exit = HideTip;
            if (!reserved) Pointer.On(m.gameObject).Click = _ => DemandClick?.Invoke(traveler);
        }

        // « mer. 4 » : le jour en trois lettres et son numéro.
        string ShortDay(int day)
        {
            var parts = s.Era.Date(day).Split(' ');
            if (parts.Length < 2) return s.Era.Weekday(day);
            return (parts[0].Length > 3 ? parts[0].Substring(0, 3) + "." : parts[0]) + " " + parts[1];
        }

        // Il attend sa correspondance (24 nov.) : son médaillon posé à la ville, avec une petite valise, et un anneau bleu qui pulse.
        void Waiting(Traveler t, Vector2 c, int j)
        {
            float D = Reglages.MedaillonCarte, P = D + 12;
            float x = c.x + 18 + D / 2 + j * (D + 6), y = c.y - 12 - D / 2;
            var pulse = Node("Attente de " + t.Who, x, y, P, P);
            var pg = UIKit.Stretch(UIKit.Node("Anneau", pulse)).gameObject.AddComponent<ShapeGraphic>();
            pg.viewBox = new Rect(0, 0, P, P);
            pg.Ring(new Vector2(P / 2, P / 2), P / 2 - 2, FocusBlue, 2.5f);
            pg.raycastTarget = false;
            pulse.gameObject.AddComponent<Pulse>();
            var m = Medallion(t, x, y, Reglages.MedaillonCarte, FocusBlue);
            if (Suitcase != null)
            {
                var suit = Node("Valise", x + D / 2 - 3, y + D / 2 - 4, 18, 15);
                MelissaArt.Image(suit, Suitcase, 0, 0, 18, 15, "Dessin");
            }
            else
            {
                var suit = Node("Valise", x + D / 2 - 1, y + D / 2 - 1, 13, 10);
                var sg = UIKit.Stretch(UIKit.Node("Dessin", suit)).gameObject.AddComponent<ShapeGraphic>();
                sg.viewBox = new Rect(0, 0, 13, 10);
                sg.Box(1, 3, 11, 6.5f, EraTheme.Hex("#8A6A44"), th.Ink, 1.3f);
                sg.Polyline(new[] { new Vector2(4.5f, 3), new Vector2(4.5f, 1), new Vector2(8.5f, 1), new Vector2(8.5f, 3) }, 1.2f, th.Ink);
                sg.raycastTarget = false;
            }
            var hv = m.gameObject.AddComponent<TitleHover>();
            hv.enter = () => HoverTrip?.Invoke(new List<Leg>(), t.Ville, t);
            hv.exit = () => HoverTrip?.Invoke(null, null, null);
        }

        // ---------------------------------------------------------------- le ticket tenu (24 nov.)

        // Les ronds tracés à la plume autour des villes possibles (ils se dessinent l'un après l'autre, d'abord les plus proches
        // du départ), et la cible accrochée : lavis pâle dans la ville, chemin épaissi avec des pointillés à l'encre qui avancent.
        // Appelé à chaque image tant qu'un ticket est tenu : seul ce calque est redessiné.
        public void DrawTargets(GameState state, EraTheme theme, MapHold h, float now)
        {
            s = state; th = theme;
            targetG.Clear();
            if (h.Card == null || s.Phase != Phase.Day || h.Targets == null) return;
            var col = StateColor(h.Card.T.type);
            var paper = new Color(th.Land.r, th.Land.g, th.Land.b, 1f);
            var hk = h.Hooked;
            // 29 nov. (soir, bloc 1) : les tronçons possibles pulsent dans la couleur de leur terrain, avec un halo large et lent
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * Mathf.PI * 2 / Reglages.PulsePeriode);
            // 30 nov. (Sophie : « le halo, en plus discret, en obscurcissant le reste du plateau ») : style 2, la carte assombrie dessous
            if (Reglages.CiblesStyle == 2) targetG.Box(-4, -4, W + 8, H + 8, new Color(0.10f, 0.07f, 0.04f, Reglages.CiblesVoile), Color.clear, 0);
            foreach (var e in h.Targets.SelectMany(x => x.Fit.Path).Where(e => s.EdgeOpen(e)).Distinct())
            {
                var pts = EdgePts(s.Era, e);
                float bw = Reglages.BandeEpaisseur;
                // 30 nov. (Sophie : « un gros flou vert moche, il faut le rendre plus subtil ») : un trait fin et des pointillés qui avancent,
                // comme le fil rouge du voyageur choisi (Reglages.CiblesSubtiles ; false : le halo large d'avant)
                if (Reglages.CiblesStyle == 1) { targetG.Polyline(pts, 5f, Fade(col, 0.22f + 0.12f * pulse)); MovingDashes(pts, now / 0.9f, Fade(col, 0.95f), targetG, 2.6f, 10, 7); }
                else if (Reglages.CiblesStyle == 2) { targetG.Polyline(pts, bw * (1.1f + 0.35f * pulse), Fade(col, 0.16f + 0.10f * pulse)); targetG.Polyline(pts, 3.2f, Fade(col, 0.85f)); }   // halo étroit et pâle, le tronçon net dessus
                else targetG.Polyline(pts, bw * (1.3f + (Reglages.HaloLarge - 1.3f) * pulse), Fade(col, Reglages.HaloOpacite * (0.35f + 0.65f * pulse)));
            }
            if (hk != null)
            {
                var hc = hk.Locked ? th.Muted : col;
                var pts = PathPts(hk.Fit);
                targetG.Polyline(pts, 9, Fade(hc, 0.55f));
                MovingDashes(pts, now / 0.6f, th.Ink);
            }
            var cities = h.Targets.Where(x => !x.IsEdge).OrderBy(x => x.Fit.Path.Count).Select(x => x.City).Distinct().ToList();
            for (int i = 0; i < cities.Count; i++)
            {
                var c = City(s.Era, cities[i]);
                bool over = hk != null && hk.City == cities[i];
                float k = Mathf.Clamp01((now - h.LiftTime - i * 0.1f) / 0.35f);
                if (k <= 0 && !over) continue;
                float rot = (cities[i].GetHashCode() & 0xff) / 255f * 180f;
                // 29 nov. (soir, bloc 1) : les villes où l'on peut poser, en doré (avant : la couleur du terrain) ; sur la carte
                // illustrée, un ovale à la plume autour de l'étiquette du nom (un rond serait caché dessous)
                if (Illustre && art != null)
                {
                    var o = NameOval(cities[i]);
                    var pts = PenRound(Vector2.zero, 1, rot, over ? 1f : k).Select(p => c + new Vector2(p.x * o.x, p.y * o.y)).ToList();
                    targetG.Polyline(pts, over ? 4f : 3f, Reglages.Dore);
                    continue;
                }
                targetG.Circle(c, over ? 14 : 11, paper);
                if (over) targetG.Circle(c, 14, Fade(Reglages.Dore, 0.25f));
                targetG.Polyline(PenRound(c, over ? 15 : 12, rot, over ? 1f : k), over ? 3.4f : 2.6f, Reglages.Dore);
            }
            if (hk != null && hk.IsEdge && !cities.Contains(hk.City))
            {
                var c = City(s.Era, hk.City);
                targetG.Circle(c, 14, paper);
                targetG.Circle(c, 14, Fade(hk.Locked ? th.Muted : col, 0.2f));
                targetG.Polyline(PenRound(c, 15, 40, 1f), 3.2f, hk.Locked ? th.Muted : Reglages.Dore);
            }
            // 29 nov. (soir, bloc 3) : au bout d'un trajet posé que ce ticket peut prolonger, un petit « + » doré
            foreach (var end in h.Targets.Where(x => x.Fit.Route != null).Select(x => x.Fit.Route.End).Distinct())
            {
                var c = City(s.Era, end);
                var o = Illustre && art != null ? NameOval(end) : new Vector2(12, 12);
                var p = c + new Vector2(o.x - 2, -o.y + 2);
                targetG.Circle(p, 10, th.Ink);
                targetG.Circle(p, 8.5f, Reglages.Dore);
                targetG.Line(p + new Vector2(-4.5f, 0), p + new Vector2(4.5f, 0), 2.6f, Color.white);
                targetG.Line(p + new Vector2(0, -4.5f), p + new Vector2(0, 4.5f), 2.6f, Color.white);
            }
        }

        // 29 nov. (soir, bloc 3) : le fil rouge du voyageur choisi. Des pointillés rouges qui avancent, de Bruxelles (ou de sa
        // ville de correspondance) jusqu'à sa ville, par le plus court chemin, tous terrains confondus. Il montre « où », il ne
        // pose rien. Redessiné à chaque image (calque à part) ; le chemin est calculé depuis les tronçons de la carte.
        ShapeGraphic threadG;
        string threadKey;
        List<Vector2> threadPts;
        static readonly Color ThreadRed = EraTheme.Hex("#B3261E");

        public void DrawThread(GameState state, Traveler t, float now)
        {
            if (state == null) return;
            s = state;
            if (threadG == null)
            {
                threadG = UIKit.Shape(Inner, "Fil du voyageur", 0, 0, W, H, new Rect(0, 0, W, H));
                threadG.transform.SetSiblingIndex(targetG.transform.GetSiblingIndex() + 1);
                threadG.raycastTarget = false;
            }
            threadG.Clear();
            if (t == null || s.Phase != Phase.Day) { threadKey = null; return; }
            string from = t.At ?? "bru", key = s.Era.id + ":" + from + ">" + t.Ville;
            if (key != threadKey) { threadKey = key; threadPts = ShortestPts(from, t.Ville); }
            if (threadPts == null || threadPts.Count < 2) return;
            MovingDashes(threadPts, now / 0.9f, ThreadRed, threadG, Reglages.FilEpaisseur, 12, 7);
        }

        // Le plus court chemin (longueur des tronçons) entre deux villes, en points de la carte.
        List<Vector2> ShortestPts(string from, string to)
        {
            if (from == to) return null;
            var edges = s.Era.troncons.Where(e => s.EdgeExists(e)).ToList();
            var dist = new Dictionary<string, float> { [from] = 0 };
            var prev = new Dictionary<string, TronconData>();
            var todo = new HashSet<string>(s.Era.villes.Select(v => v.cle));
            while (todo.Count > 0)
            {
                string u = null;
                foreach (var c in todo) if (dist.ContainsKey(c) && (u == null || dist[c] < dist[u])) u = c;
                if (u == null || u == to) break;
                todo.Remove(u);
                foreach (var e in edges.Where(e => e.a == u || e.b == u))
                {
                    string v = e.a == u ? e.b : e.a;
                    float d = dist[u] + Mathf.Max(1, e.longueur);
                    if (!dist.ContainsKey(v) || d < dist[v]) { dist[v] = d; prev[v] = e; }
                }
            }
            if (!prev.ContainsKey(to)) return null;
            var chain = new List<(TronconData e, string end)>();
            for (string c = to; c != from; ) { var e = prev[c]; chain.Add((e, c)); c = e.a == c ? e.b : e.a; }
            chain.Reverse();
            var pts = new List<Vector2>();
            foreach (var (e, end) in chain)
            {
                var p = EdgePts(s.Era, e);
                if (e.a == end) p.Reverse();   // de l'autre bout vers « end »
                if (pts.Count > 0) p.RemoveAt(0);
                pts.AddRange(p);
            }
            return pts;
        }

        // Les demi-axes d'un ovale autour de l'étiquette du nom d'une ville (carte illustrée), calculés depuis le nom.
        Vector2 NameOval(string city)
        {
            bool big = city == "bru";
            float tw = UIKit.TextWidth(s.Era.NomVille(city), FontLib.Get(FontLib.IMFell), big ? 28 : 24) + 16;
            return new Vector2(tw / 2 + 12, (big ? 34 : 30) / 2f + 9);
        }

        // La couleur d'un terrain dans le langage des états : celle des bandes de la carte illustrée (rail prune), sinon la légende.
        Color StateColor(string type) => Illustre && type == "rail" ? EraTheme.Hex("#5A2A3A") : TypeColor(type);

        // Le chemin d'une pose, de son départ à sa ville d'arrivée.
        List<Vector2> PathPts(CardFit f)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < f.Path.Count; i++)
            {
                var p = EdgePts(s.Era, f.Path[i]);
                if (f.Path[i].a != f.Stops[i]) p.Reverse();
                if (pts.Count > 0) p.RemoveAt(0);
                pts.AddRange(p);
            }
            return pts;
        }

        // Un rond tracé à la plume (playtest du 26 nov. : des ronds, plus des ovales) : légèrement irrégulier, il dépasse un peu
        // son point de départ ; le départ change d'une ville à l'autre ; k : la part déjà tracée.
        static List<Vector2> PenRound(Vector2 c, float r, float rotDeg, float k)
        {
            var pts = new List<Vector2>();
            int n = 34;
            float turns = 1.1f * Mathf.Clamp01(k), rot = rotDeg * Mathf.Deg2Rad;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, an = rot + u * turns * Mathf.PI * 2;
                float f = 1 + 0.04f * Mathf.Sin(an * 3f + rot) + 0.04f * (u - 0.5f);
                pts.Add(c + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r * f);
            }
            return pts;
        }

        // Des pointillés fins à l'encre qui avancent le long du chemin (phase : 1 = un motif entier).
        void MovingDashes(List<Vector2> pts, float phase, Color ink, ShapeGraphic g = null, float width = 1.6f, float dash = 6, float gap = 5)
        {
            if (g == null) g = targetG;
            float period = dash + gap, off = Mathf.Repeat(phase, 1f) * period, along = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                float len = Vector2.Distance(a, b);
                for (float d = -((along - off) % period + period) % period; d < len; d += period)
                {
                    float s0 = Mathf.Max(0, d), s1 = Mathf.Min(len, d + dash);
                    if (s1 > s0) g.Line(Vector2.Lerp(a, b, s0 / len), Vector2.Lerp(a, b, s1 / len), width, ink);
                }
                along += len;
            }
        }

        // L'étiquette de la cible accrochée : un petit papier crème, bordure brune fine, un peu penché, écrit à la main.
        // À droite des villes de l'ouest, à gauche de celles de l'est : jamais sur le nom (écrit sous la ville).
        RectTransform PaperLabel(string text, Vector2 c, bool west, RectTransform layer = null)
        {
            var font = FontLib.Get(FontLib.Caveat);
            string plain = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", "");
            var lines = plain.Split('\n');
            float w = lines.Max(l => UIKit.TextWidth(l, font, 19, FontStyle.Bold)) + 18, h = 4 + 22 * lines.Length;
            float x = west ? c.x + 26 + w / 2 : c.x - 26 - w / 2;
            // pas hors du plateau
            x = Mathf.Clamp(x, w / 2 + 4, W - w / 2 - 4);
            var rt = Node("Étiquette de la cible", x, Mathf.Clamp(c.y - 6, h, H - h), w, h);
            if (layer != null) rt.SetParent(layer, false);
            rt.localEulerAngles = new Vector3(0, 0, 3);
            UIKit.Stretch(UIKit.Rect(rt, "Ombre", new Color(0, 0, 0, 0.18f)).rectTransform, 2, 3, -2, -3);
            UIKit.Stretch(UIKit.Rect(rt, "Bord", EraTheme.Hex("#7A5A3A")).rectTransform);
            UIKit.Stretch(UIKit.Rect(rt, "Papier", EraTheme.Hex("#F6EFDF")).rectTransform, 1.2f, 1.2f, 1.2f, 1.2f);
            var t = UIKit.Label(rt, text, font, 19, th.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(t.rectTransform);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            return rt;
        }

        // ---- 27 nov., bloc 2 : les petites étiquettes de prévision, sur un calque au-dessus de tout (une seule à la fois)

        // Le texte de l'étiquette au survol d'un véhicule (voyageur null) ou d'un médaillon : « arrive mardi soir · à l'heure ».
        public Func<List<Leg>, Traveler, string> TripTip;

        public void ShowTip(string text, Vector2 at)
        {
            UIKit.Clear(tips);
            if (string.IsNullOrEmpty(text) || s == null) return;
            PaperLabel(text, at + new Vector2(0, -24), at.x < W * 0.6f, tips).name = "Étiquette de survol";
        }

        // Bloc 2 : la mise en garde, sans interdire, pour le voyageur choisi : il arrivera en retard, ou le trajet ne va pas
        // jusqu'à sa ville. Rien si le trajet ne part pas d'où il attend (il ne pourra pas y monter de toute façon).
        public static string ChosenNote(GameState s, CardFit f, Traveler t)
        {
            if (f == null || !f.Ok || t == null || f.Prepend || f.Stops == null) return "";
            string start = f.Route != null ? f.Route.Start : f.From;
            if (start != (t.At ?? "bru")) return "";
            int idx = f.Stops.IndexOf(t.Ville);
            if (idx < 1) return " · <color=#" + ColorUtility.ToHtmlStringRGB(EraTheme.Hex("#A8322D")) + ">" + "ne va pas à " + s.Era.NomVille(t.Ville) + "</color>";
            int arrival = f.Dep + f.LegDays.Take(idx).Sum() - 1;
            return arrival > t.Delai ? " · <color=#" + ColorUtility.ToHtmlStringRGB(EraTheme.Hex("#A8322D")) + ">en retard</color>" : " · à l’heure";
        }

        string ChosenNote(CardFit f, Traveler t) => ChosenNote(s, f, t);

        // ---- 27 nov., bloc 4 : les retours immédiats sur la carte, sur un calque qui n'est jamais redessiné

        readonly Dictionary<Route, Vector2> vehPos = new Dictionary<Route, Vector2>();
        public bool VehiclePos(Route r, out Vector2 p) => vehPos.TryGetValue(r, out p);   // 29 nov. (soir) : pour la fiche du trajet

        // 29 nov. (soir, Sophie : « un transport était coincé sous un autre ») : chaque véhicule posé prend une place libre le long de
        // son tronçon (au milieu, puis un peu avant, un peu après…), jamais sur un autre ; faute de place, juste au-dessus.
        readonly List<Vector2> vehSpots = new List<Vector2>();
        Vector2 FreeVehicleSpot(List<Vector2> pts, float pref)
        {
            float min = 42 * (Illustre ? Reglages.VehiculeCarte : 1f) * 0.8f;
            foreach (var f in new[] { pref, pref - 0.2f, pref + 0.2f, pref - 0.34f, pref + 0.34f })
            {
                var p = Along(pts, Mathf.Clamp(f, 0.12f, 0.88f));
                if (vehSpots.All(q => Vector2.Distance(p, q) >= min)) { vehSpots.Add(p); return p; }
            }
            var up = Along(pts, pref) + new Vector2(0, -min * (1 + vehSpots.Count(q => Vector2.Distance(q, Along(pts, pref)) < min * 2)));
            vehSpots.Add(up);
            return up;
        }

        // Véhicule plein : un anneau doré s'allume sur chaque médaillon, l'un après l'autre, puis « Complet ! » à la main.
        public void FullFx(Route r)
        {
            if (r == null || !vehPos.TryGetValue(r, out var pos) || s == null) return;
            var root = UIKit.Stretch(UIKit.Node("Complet", fx));
            var steps = new List<GameObject>();
            for (int i = 0; i < r.Pax.Count; i++)
            {
                var ring = Node("Place allumée", pos.x + 32 + 25 * i, pos.y - 26, 30, 30);
                ring.SetParent(root, false);
                var g = UIKit.Stretch(UIKit.Node("Anneau", ring)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, 30, 30);
                g.Ring(new Vector2(15, 15), 13, Gold, 3.5f);
                g.raycastTarget = false;
                steps.Add(ring.gameObject);
            }
            var font = FontLib.Get(FontLib.Caveat);
            var word = Node("Complet !", pos.x, pos.y - 52, 110, 30);
            word.SetParent(root, false);
            word.localEulerAngles = new Vector3(0, 0, -4);
            var t = UIKit.Label(word, "Complet !", font, 26, th.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            UIKit.Stretch(t.rectTransform);
            steps.Add(word.gameObject);
            var seq = root.gameObject.AddComponent<Sequence>();
            seq.steps = steps.ToArray();
            seq.every = Reglages.CompletIntervalle;
            seq.hold = Reglages.CompletTenue;
        }

        // Bloc 5 : un tampon sur le dossier du voyageur, à côté de la ville où il arrive (« À l'heure », « En retard »…).
        public void Stamp(string city, string text, Color ink, float delay)
        {
            if (s == null) return;
            var c = City(s.Era, city);
            var font = FontLib.Get(FontLib.Caveat);
            float w = UIKit.TextWidth(text, font, 22, FontStyle.Bold) + 22;
            var rt = Node("Tampon " + text, Mathf.Clamp(c.x, w / 2 + 4, W - w / 2 - 4), Mathf.Max(22, c.y - 36), w, 32);
            rt.SetParent(fx, false);
            rt.localEulerAngles = new Vector3(0, 0, -7);
            UIKit.Stretch(UIKit.Rect(rt, "Papier", new Color(0.97f, 0.94f, 0.87f, 0.92f)).rectTransform, 2, 2, 2, 2);
            var g = UIKit.Stretch(UIKit.Node("Cadre", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, 32);
            g.Box(2, 2, w - 4, 28, Color.clear, ink, 2.6f);
            g.raycastTarget = false;
            var t = UIKit.Label(rt, text, font, 22, ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            UIKit.Stretch(t.rectTransform);
            var p = rt.gameObject.AddComponent<StampPop>();
            p.delay = delay;
            p.hold = Reglages.TamponTenue;
        }

        // « +4 F » qui monte au-dessus du bénéfice prévu du trajet.
        public void FloatGain(Route r, int delta)
        {
            if (r == null || delta == 0 || !vehPos.TryGetValue(r, out var pos) || s == null) return;
            var font = FontLib.Get(FontLib.Caveat);
            string text = (delta > 0 ? "+" : "−") + Mathf.Abs(delta) + " F";
            var rt = Node("Gain qui monte", pos.x + 30, pos.y + 18, 70, 28);
            rt.SetParent(fx, false);
            var t = UIKit.Label(rt, text, font, 26, delta > 0 ? EraTheme.Hex("#3E7A2E") : EraTheme.Hex("#A8322D"), TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            UIKit.Stretch(t.rectTransform);
            var f = rt.gameObject.AddComponent<FloatUp>();
            f.rise = Reglages.GainHauteur;
            f.dur = Reglages.GainDuree;
        }

        // Bloc 3 : le bénéfice prévu d'un trajet posé.
        public Func<Route, int> RouteGain;

        void GainLabel(int gain, Vector2 at)
        {
            var font = FontLib.Get(FontLib.Caveat);
            string text = (gain >= 0 ? "+" : "−") + Mathf.Abs(gain) + " F";
            float w = UIKit.TextWidth(text, font, 17, FontStyle.Bold) + 10;
            var rt = Node("Bénéfice prévu", at.x, at.y, w, 18);
            UIKit.Stretch(UIKit.Rect(rt, "Papier", new Color(0.97f, 0.94f, 0.87f, 0.9f)).rectTransform);
            var t = UIKit.Label(rt, text, font, 17, th.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(t.rectTransform);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        public void HideTip()
        {
            for (int i = tips.childCount - 1; i >= 0; i--)
                if (tips.GetChild(i).name == "Étiquette de survol") UnityEngine.Object.Destroy(tips.GetChild(i).gameObject);
        }

        // Une mise en garde, à côté d'une ville : elle reste un moment, puis s'efface (sans rien interdire).
        public void Warn(string text, string city)
        {
            UIKit.Clear(tips);
            if (string.IsNullOrEmpty(text) || s == null) return;
            var c = City(s.Era, city);
            var rt = PaperLabel(text, c, c.x < W * 0.6f, tips);
            rt.name = "Mise en garde";
            rt.gameObject.AddComponent<FadeAway>().hold = Reglages.MiseEnGardeDuree;
        }
        // ================================================================ 1840 illustré (28 nov.)

        public bool Illustre;
        public Route HiddenVehicle;   // 28 nov. : le véhicule qui roule jusqu'à sa place n'est pas encore dessiné
        RectTransform edgeStrips;
        // écran final (28 nov.) : ce qui passe derrière les monuments, et les calques des monuments
        ShapeGraphic backG, routeBackG;
        RectTransform backStrips, monuments;
        readonly Dictionary<string, StripGraphic> stripsBack = new Dictionary<string, StripGraphic>();
        StripGraphic BackStrip(string kind) => StripIn(backStrips, stripsBack, kind, new Rect(0, 0, W, H));
        // Un tronçon qui passe derrière un monument (il part vers le haut, derrière la ville)
        bool Behind(TronconData e) => Illustre && !string.IsNullOrEmpty(e.derriere);

        static CanvasGroup Group(RectTransform rt)
        {
            var cg = rt.GetComponent<CanvasGroup>();
            return cg != null ? cg : rt.gameObject.AddComponent<CanvasGroup>();
        }

        // La direction du tracé au plus près de « at » (repère du plateau, y vers le bas).
        public static Vector2 TangentAt(List<Vector2> pts, Vector2 at)
        {
            int best = 1;
            float bd = float.MaxValue;
            for (int i = 1; i < pts.Count; i++)
            {
                float d = Vector2.Distance((pts[i - 1] + pts[i]) / 2, at);
                if (d < bd) { bd = d; best = i; }
            }
            var dir = pts[best] - pts[best - 1];
            return dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
        }

        // L'angle (en degrés, pour l'interface : y vers le haut) d'un véhicule de profil qui suit « dir », et s'il est retourné.
        public static float HeadingAngle(Vector2 dir, out bool mirrored)
        {
            mirrored = dir.x < 0;
            var d = mirrored ? -dir : dir;
            return Mathf.Clamp(Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, -Reglages.VehiculePenteMax, Reglages.VehiculePenteMax);
        }

        static void Heading(RectTransform veh, List<Vector2> pts, Vector2 pos)
        {
            float a = HeadingAngle(TangentAt(pts, pos), out bool mirrored);
            veh.localEulerAngles = new Vector3(0, 0, a);
            // retourné : tout le véhicule (son pivot est au centre), puis penché
            if (mirrored) veh.localScale = new Vector3(-veh.localScale.x, veh.localScale.y, 1);
        }

        // Le trajet du jour dont le véhicule est sous le pointeur (clic droit : son ticket revient dans la main), sinon null.
        public Route VehicleAt(Vector2 screen)
        {
            if (!ToSvg(screen, out var q)) return null;
            Route best = null;
            float bd = 26;
            foreach (var kv in vehPos)
            {
                float d = Vector2.Distance(kv.Value, q);
                if (d < bd) { bd = d; best = kv.Key; }
            }
            return best;
        }

        // Un point du plateau, dans le repère local de « layer » (pour une animation posée au-dessus de la carte).
        public Vector2 PlateauTo(RectTransform layer, Vector2 p) =>
            layer.InverseTransformPoint(Inner.TransformPoint(new Vector3(Inner.rect.xMin + p.x, Inner.rect.yMax - p.y, 0)));
        readonly Dictionary<string, StripGraphic> strips = new Dictionary<string, StripGraphic>();
        string spotName;   // le nom de la ville du voyageur survolé (étiquette allumée)
        Dictionary<string, Vector2> ilNamePos;   // où s'écrit le nom de chaque ville (calculé une fois : la carte ne bouge pas)
        static readonly Color BruRed = EraTheme.Hex("#B23A2E"), TokenCream = EraTheme.Hex("#F6EBD0");

        // Le terrain d'un tronçon, et le nom de sa bande (carte/trajets/<nom>.png) : l'eau vers Londres est la mer, l'autre le canal.
        static string EdgeKind(TronconData e) => MelissaArt.Moderne
            ? (e.type == "rail" ? "rail" : e.type == "sea" ? "mer" : e.type == "air" ? "air" : e.type == "tram" ? "tram" : e.type == "space" ? "espace" : e.type == "gallery" ? "galerie" : "route")   // 2020 : espace et galerie (sans bande : leur couleur)   // 30 nov. : les bandes de 1960
            : e.type == "rail" ? "rail" : e.type == "sea" ? "eau_canal" : "route";   // écran final : la mer prend la bande du canal

        // La bande de ce terrain, sur la carte (une par image, sous les trajets posés). Null tant que l'image n'existe pas.
        StripGraphic MapStrip(string kind) => StripIn(edgeStrips, strips, kind, new Rect(0, 0, W, H));

        static StripGraphic StripIn(RectTransform parent, Dictionary<string, StripGraphic> cache, string kind, Rect vb)
        {
            if (parent == null) return null;
            if (cache.TryGetValue(kind, out var st)) return st;
            var art = MelissaArt.Illustre("carte/trajets/" + kind);
            if (art == null) { cache[kind] = null; return null; }
            art.Tex.wrapMode = TextureWrapMode.Repeat;
            var rt = UIKit.Stretch(UIKit.Node("Bande " + kind, parent));
            st = rt.gameObject.AddComponent<StripGraphic>();
            st.viewBox = vb;
            st.tex = art.Tex;
            cache[kind] = st;
            return st;
        }

        // Un tronçon de ce terrain : la bande de l'image répétée le long du tracé, ou en attendant les images, un dessin simple :
        // rail prune à traverses, route double trait vert, mer en tirets blancs, canal en bande bleue. w : plus épais (possible).
        static void StyledEdge(ShapeGraphic g, Func<string, StripGraphic> strip, List<Vector2> pts, string kind, float alpha, float w)
        {
            var st = strip?.Invoke(kind);
            if (st != null) { st.Add(pts, Reglages.BandeEpaisseur * w, new Color(1, 1, 1, alpha)); return; }
            switch (kind)
            {
                case "rail":
                    for (float d = 0, len = Length(pts); d <= len; d += 7)
                    {
                        var (p, n) = PointAndNormal(pts, d / len);
                        g.Line(p + n * 4.5f * w, p - n * 4.5f * w, 1.8f * w, Fade(EraTheme.Hex("#7A5030"), alpha));
                    }
                    g.Polyline(Offset(pts, 2.6f * w), 1.7f * w, Fade(EraTheme.Hex("#5A2A3A"), alpha));
                    g.Polyline(Offset(pts, -2.6f * w), 1.7f * w, Fade(EraTheme.Hex("#5A2A3A"), alpha));
                    break;
                case "route":
                    g.Polyline(pts, 6.4f * w, Fade(EraTheme.Hex("#A9CF7A"), alpha));
                    g.Polyline(Offset(pts, 3.2f * w), 1.5f * w, Fade(EraTheme.Hex("#3F7A34"), alpha));
                    g.Polyline(Offset(pts, -3.2f * w), 1.5f * w, Fade(EraTheme.Hex("#3F7A34"), alpha));
                    g.Polyline(pts, 1f * w, Fade(TokenCream, alpha), 2.5f, 4);
                    break;
                case "eau_mer":
                    g.Polyline(pts, 4.6f * w, Fade(EraTheme.Hex("#1F4E79"), alpha), 9, 6);
                    g.Polyline(pts, 2.8f * w, Fade(Color.white, alpha), 9, 6);
                    break;
                default:   // eau_canal
                    g.Polyline(pts, 6.4f * w, Fade(EraTheme.Hex("#1F4E79"), alpha));
                    g.Polyline(pts, 4f * w, Fade(EraTheme.Hex("#8FC3E0"), alpha));
                    g.Polyline(pts, 1f * w, Fade(Color.white, alpha), 2, 6);
                    break;
            }
        }

        static float Length(List<Vector2> p)
        {
            float tot = 0;
            for (int i = 1; i < p.Count; i++) tot += Vector2.Distance(p[i - 1], p[i]);
            return Mathf.Max(0.001f, tot);
        }

        // Le point à la fraction f du tracé, et la normale du tracé à cet endroit.
        static (Vector2 p, Vector2 n) PointAndNormal(List<Vector2> pts, float f)
        {
            var p = Along(pts, f);
            var q = Along(pts, Mathf.Min(1, f + 0.01f));
            var r = Along(pts, Mathf.Max(0, f - 0.01f));
            var dir = (q - r).sqrMagnitude > 1e-6f ? (q - r).normalized : Vector2.right;
            return (p, new Vector2(-dir.y, dir.x));
        }

        // La légende de la carte illustrée, en bas à droite : Rail, Route, Eau, dessinés comme sur la carte.
        void IlLegend(Transform parent, float x, float y)
        {
            const float w = 176, h = 112;
            var root = UIKit.Place(UIKit.Node("Légende", parent), x, y, w, h);
            var g = UIKit.Shape(root, "Papier", 0, 0, w, h, new Rect(0, 0, w, h));
            g.Box(1.5f, 1.5f, w - 3, h - 3, TokenCream, EraTheme.Hex("#111111"), 2.5f);
            var lines = UIKit.Shape(root, "Exemples", 0, 0, w, h, new Rect(0, 0, w, h));
            var legendStrips = new Dictionary<string, StripGraphic>();
            var stripsNode = UIKit.Stretch(UIKit.Node("Bandes", root));
            var font = FontLib.Get(FontLib.IMFell);
            string[] kinds = { "rail", "route", "eau_canal" }, names = { "Rail", "Route", "Eau" };
            for (int i = 0; i < 3; i++)
            {
                float ly = 22 + i * 32;
                var pts = new List<Vector2> { new Vector2(14, ly), new Vector2(76, ly) };
                StyledEdge(lines, k => StripIn(stripsNode, legendStrips, k, new Rect(0, 0, w, h)), pts, kinds[i], 1f, 1.3f);
                UIKit.LabelAt(root, names[i], font, 22, EraTheme.Hex("#111111"), 88, ly - 15, 84, 30, TextAnchor.MiddleLeft);
            }
        }

        // Les noms des villes sur une petite étiquette crème, en IM Fell English, du côté où elle ne cache aucun tronçon.
        void IlNames(List<(string name, float x, float y, Color bg, float alpha, bool drawn)> names)
        {
            string key = spotName + "|" + string.Join("|", names.Select(n => n.name + "@" + n.x + "," + n.y + ":" + ColorUtility.ToHtmlStringRGBA(n.bg) + n.alpha));
            if (key == namesKey) return;
            namesKey = key;
            UIKit.Clear(nameBg);
            UIKit.Clear(nameText);
            var font = FontLib.Get(FontLib.IMFell);
            if (ilNamePos == null) ilNamePos = new Dictionary<string, Vector2>();
            var edges = s.Era.troncons.Select(e => EdgePts(s.Era, e)).ToList();
            foreach (var n in names)
            {
                bool big = n.name == s.Era.NomVille("bru");
                int size = big ? 28 : 24;
                float tw = UIKit.TextWidth(n.name, font, size) + 16, th2 = big ? 34 : 30;
                if (!ilNamePos.TryGetValue(n.name, out var at))
                {
                    // écran final (28 nov.) : l'étiquette est posée au pied du monument, centrée
                    at = new Vector2(n.x, n.y);
                    ilNamePos[n.name] = at;
                }
                bool focus = n.bg == FocusMark, spot = n.name == spotName;
                if (spot) { size = Mathf.RoundToInt(size * Reglages.NomVilleSurvol); tw = UIKit.TextWidth(n.name, font, size) + 20; th2 *= Reglages.NomVilleSurvol; }   // 29 nov. (soir) : bien plus grand
                // 29 nov. (soir) : l'étiquette (agrandie au survol) reste dans le cadre de la carte
                at = new Vector2(Mathf.Clamp(at.x, tw / 2 + 6, W - tw / 2 - 6), Mathf.Clamp(at.y, th2 / 2 + 6, H - th2 / 2 - 6));
                var g = UIKit.Shape(nameText, "Étiquette de " + n.name, at.x - tw / 2, at.y - th2 / 2, tw, th2, new Rect(0, 0, tw, th2));
                var pts = new List<Vector2>();
                RoundRect(pts, 1.5f, 1.5f, tw - 3, th2 - 3, 6);
                g.Polygon(pts, Fade(focus ? FocusMark : big ? BruRed : TokenCream, n.alpha));
                g.Polyline(pts, spot ? 3.5f : 2f, spot ? Gold : Fade(EraTheme.Hex("#111111"), n.alpha), 0, 0, true);
                var t = UIKit.LabelAt(nameText, n.name, font, size, Fade(big && !focus ? TokenCream : EraTheme.Hex("#111111"), n.alpha), at.x - tw / 2, at.y - th2 / 2, tw, th2, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
        }

        // Dessous, dessus, à droite, à gauche, puis en biais : la place la plus loin de tous les tronçons, dans le cadre.
        static Vector2 BestNameSpot(Vector2 c, float w, float h, float r, List<List<Vector2>> edges)
        {
            float dx = r + w / 2 + 2, dy = r + h / 2 + 2;
            var spots = new[] { new Vector2(0, dy), new Vector2(0, -dy), new Vector2(dx, 0), new Vector2(-dx, 0),
                new Vector2(dx * 0.8f, dy), new Vector2(-dx * 0.8f, dy), new Vector2(dx * 0.8f, -dy), new Vector2(-dx * 0.8f, -dy) };
            Vector2 best = c + spots[0];
            float bestScore = float.MinValue;
            foreach (var o in spots)
            {
                var p = c + o;
                float score = float.MaxValue;
                for (int i = 0; i <= 4; i++)
                    for (int j = 0; j <= 2; j++)
                    {
                        var q = p + new Vector2((i / 4f - 0.5f) * w, (j / 2f - 0.5f) * h);
                        foreach (var e in edges) score = Mathf.Min(score, Distance(e, q, Vector2.zero, 0));
                    }
                // hors du cadre : à éviter
                if (p.x - w / 2 < 2 || p.x + w / 2 > W - 2 || p.y - h / 2 < 2 || p.y + h / 2 > H - 2) score -= 1000;
                // assez loin de tout tronçon, toutes les places se valent : on préfère la première (dessous)
                score = Mathf.Min(score, 14);
                if (score > bestScore + 0.5f) { bestScore = score; best = p; }
            }
            return best;
        }

        static void RoundRect(List<Vector2> pts, float x, float y, float w, float h, float r)
        {
            foreach (var (cx, cy, a0) in new[] { (x + w - r, y + r, 270f), (x + w - r, y + h - r, 0f), (x + r, y + h - r, 90f), (x + r, y + r, 180f) })
                for (int k = 0; k <= 6; k++) { float a = (a0 + k * 15f) * Mathf.Deg2Rad; pts.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
        }

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        // Bleu = où (23 nov.) : le cercle et le surlignage de la ville du voyageur au guichet.
        static readonly Color FocusBlue = EraTheme.Hex("#3C7FC8"), FocusMark = EraTheme.Hex("#A0C3CE");
        // Le nom est écrit sous le rond de la ville (playtest du 26 nov.) : assez bas pour que les ronds à la plume et le cercle
        // bleu ne le touchent pas. Sur la carte de 1840, son fond cache aussi le nom dessiné par Melissa, un peu plus haut.
        const float NameDy = 34, NameH = 26, DrawnNameTop = 10;

        static readonly Color Gold = EraTheme.Hex("#D4A628");

        // Les noms ne sont refaits que s'ils changent (couleur, gris) : sinon ils restent tels quels, sans clignoter.
        void DrawNames(List<(string name, float x, float y, Color bg, float alpha, bool drawn)> names)
        {
            string key = string.Join("|", names.Select(n => n.name + "@" + n.x + "," + n.y + ":" + ColorUtility.ToHtmlStringRGBA(n.bg) + n.alpha + n.drawn));
            if (key == namesKey) return;
            namesKey = key;
            UIKit.Clear(nameBg);
            UIKit.Clear(nameText);
            var font = FontLib.Get(FontLib.Inter);
            const int size = 20;
            foreach (var n in names)
            {
                float w = UIKit.TextWidth(n.name, font, size) + 16, y = n.y + NameDy - NameH / 2;
                float top = n.drawn ? n.y + DrawnNameTop : y;
                var mark = UIKit.Rect(nameBg, "Nom de " + n.name, n.bg);
                UIKit.Place(mark.rectTransform, n.x - w / 2, top, w, y + NameH - top);
                var t = UIKit.LabelAt(nameText, n.name, font, size, Fade(EraTheme.Hex("#111111"), n.alpha), n.x - w / 2, y, w, NameH, TextAnchor.MiddleCenter);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
        }

        // Petite étiquette centrée sur (x, y) ; cliquable si onClick n'est pas nul.
        void Badge(float x, float y, string text, Color fill, Color ink, Action onClick)
        {
            var font = FontLib.Get(FontLib.Inter);
            float w = UIKit.TextWidth(text, font, 11, FontStyle.Bold) + 14;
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
                case "tram":
                    g.Box(c.x - 5, c.y - 2, 10, 6, Color.clear, ink, 1.5f);
                    g.Line(c + new Vector2(0, -2), c + new Vector2(-3, -6), 1.2f, ink);
                    g.Line(c + new Vector2(-5, -6), c + new Vector2(-1, -6), 1.2f, ink);
                    break;
                case "space":
                    g.Polyline(new[] { c + new Vector2(0, -7), c + new Vector2(3, 3), c + new Vector2(-3, 3) }, 1.5f, ink, 0, 0, true);
                    g.Line(c + new Vector2(-2, 3), c + new Vector2(-3, 6), 1.2f, ink);
                    g.Line(c + new Vector2(2, 3), c + new Vector2(3, 6), 1.2f, ink);
                    break;
                case "gallery":
                    g.Polyline(new[] { c + new Vector2(-6, 5), c + new Vector2(-6, -1), c + new Vector2(-3, -5), c + new Vector2(3, -5), c + new Vector2(6, -1), c + new Vector2(6, 5) }, 1.5f, ink);
                    g.Box(c.x - 3, c.y - 1, 6, 5, Color.clear, ink, 1.2f);
                    break;
                default:
                    g.Box(c.x - 6, c.y - 4, 10, 6, Color.clear, ink, 1.5f);
                    g.Circle(c + new Vector2(-3, 4), 1.8f, ink); g.Circle(c + new Vector2(3, 4), 1.8f, ink);
                    break;
            }
        }
    }
}
