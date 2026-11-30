using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace BureauCarbone
{
    // 30 nov. (soir, Sophie : « le casier à droite, la cour en billets », disposition C, Reglages.DispositionC).
    // Bloc 1 : à gauche, la fenêtre revient ; sous elle, sur le comptoir, le carnet : un clic ouvre la feuille de route
    // (GameView.FeuilleDeRoute.cs), et seulement lui (le clic sur le calendrier ne l'ouvre plus).
    public partial class GameView
    {
        // RÉGLAGE : le carnet fermé, posé sur le comptoir entre la montre et l'encrier
        static readonly Rect IlCarnet = new Rect(146, 744, 94, 98);

        bool CarnetVisible => Ill && Reglages.DispositionC && s != null && s.Phase == Phase.Day && !Choosing;

        // Le carnet : un petit registre fermé (couverture de cuir, coins, une étiquette crème « Feuille de route »).
        // Pas d'image de Melissa pour lui : il est dessiné.
        void IlCarnetView(Transform room)
        {
            if (!CarnetVisible) return;
            var r = IlCarnet;
            var node = UIKit.Place(UIKit.Node("Carnet", room), r.x, r.y, r.width, r.height);
            UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(node, "Dessin", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            g.raycastTarget = false;
            float w = r.width, h = r.height;
            // les pages, sous la couverture (un liseré crème à droite et en bas)
            FrPill(g, 6, 8, w - 8, h - 8, 5, EraTheme.Hex("#F3E6C8"), EraTheme.Hex("#8A6A3A"), 1.4f);
            // la couverture
            FrPill(g, 2, 2, w - 10, h - 10, 6, EraTheme.Hex("#3E2A1A"), Ink, 2f);
            // le dos (une bande plus sombre à gauche)
            g.Box(4, 4, 12, h - 14, EraTheme.Hex("#2A1C10"), Color.clear, 0);
            // l'étiquette
            FrPill(g, 22, 14, w - 38, 40, 4, EraTheme.Hex("#F6EBD2"), EraTheme.Hex("#8A6A3A"), 1.2f);
            var lab = UIKit.LabelAt(node, "Feuille\nde route", Title, 19, Ink, 22, 14, w - 38, 40, TextAnchor.MiddleCenter);
            lab.lineSpacing = 0.75f;
            lab.raycastTarget = false;
            node.localEulerAngles = new Vector3(0, 0, 2.5f);
            var hv = Hover.On(node);
            hv.scale = 1.08f;
            hv.offset = new Vector2(0, 4);
            hv.onClick = OpenRoadSheet;
            hv.tip = Tip(node, "La feuille de route", r.width / 2, -4, Ink, true).gameObject;
        }

        // ---- Bloc 2 : le matin, le casier à droite. Une case par type de billet, rangée contre le bord droit : on n'en voit que le
        // talon (et « libres / possédés »). Au survol, le billet sort ; un clic le pose dans la cour (la main). Plus aucun billet
        // libre de ce type : la case pâlit et porte une coche. Le matin, la cour (la colonne de la main) se rétrécit de la lisière.

        const float CasierHaut = 99, CasierBas = 800, CasierEcart = 8;
        // RÉGLAGE : la part du billet qui reste visible quand il est rangé (le talon) ; et sa plus grande taille
        const float CasierTalon = 0.30f, CasierKMax = 0.85f;
        static bool ilMatinC;          // le matin, en disposition C (la cour laisse la place au casier)
        static float ilLisiereC = 120; // la largeur prise au bord droit par les talons rangés (pixels de la scène)

        // la taille des billets du casier, et la lisière qu'ils prennent au bord droit
        float CasierK(int n) => Mathf.Min(CasierKMax, (CasierBas - CasierHaut - CasierEcart * (n - 1)) / (Mathf.Max(1, n) * TicketH));
        void CasierLisiere() { ilLisiereC = TicketW * CasierK(CasierRows().Count) * CasierTalon + 14; }

        // 30 nov. (soir, Sophie : « qu'un hover ouvre tous les transports, comme un tiroir, avec un truc pour les enlever » ; ouvert
        // par-dessus la cour) : le casier est un seul tiroir rangé au bord droit (on voit les talons) ; la souris sur les talons
        // l'ouvre en entier ; un clic sur un billet l'envoie dans la cour ; l'onglet « ranger » le referme, et il se range seul quand
        // la main est complète. Dessiné à la fin du rendu de la main, pour passer devant la cour.
        static Rect ilCasierOuvert, ilCasierTalons;   // (pixels de la scène) le tiroir ouvert, et la bande des talons rangés

        // Le texte sous la cour (le casier lui-même est dessiné avec la main : IlCasierTiroirC).
        void IlCasierDroite()
        {
            int chosen = s.Hand.Count;
            // (30 nov. soir, Sophie : « trop bas ») : juste sous le dernier billet ou la dernière place de la cour
            int slots = Mathf.Max(1, s.HandTarget);
            float kk = Mathf.Min(IlHand.width / TicketW, (HandBottom - HandY - IlTicketGap * (slots - 1)) / (slots * TicketH));
            float under = HandY + slots * TicketH * kk + (slots - 1) * IlTicketGap + 6;
            UIKit.LabelAt(room, "Choisis tes billets dans le casier → " + chosen + " / " + s.HandTarget, Title, 28, Ink,
                IlHand.x, Mathf.Min(under, IlHand.yMax - 34), IlHand.width, 34, TextAnchor.MiddleCenter).raycastTarget = false;
        }

        void IlCasierTiroirC()
        {
            if (!(Ill && Reglages.DispositionC && Choosing)) return;
            var rows = CasierRows();
            int n = Mathf.Max(1, rows.Count);
            float k = CasierK(rows.Count);
            float tw = TicketW * k, th = TicketH * k, talon = tw * CasierTalon;
            float xOut = SW - tw - 12;
            ilLisiereC = talon + 14;
            ilCasierOuvert = new Rect(xOut - 8, CasierHaut - 8, tw + 20, n * (th + CasierEcart) + 60);
            ilCasierTalons = new Rect(SW - talon, CasierHaut, talon, n * (th + CasierEcart));
            bool full = s.Hand.Count >= s.HandTarget;
            var drawer = UIKit.Stretch(UIKit.Node("Casier à billets", hand));
            // le fond du tiroir ouvert (bois), qui glisse avec les billets
            var fond = UIKit.Shape(drawer, "Bois du tiroir", ilCasierOuvert.x, ilCasierOuvert.y, ilCasierOuvert.width, ilCasierOuvert.height,
                new Rect(0, 0, ilCasierOuvert.width, ilCasierOuvert.height));
            FrPill(fond, 0, 0, ilCasierOuvert.width, ilCasierOuvert.height, 12, WoodDark, Ink, 2.5f);
            fond.raycastTarget = true;   // ouvert, il cache la cour (et ses clics)
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var c0 = row.Cards.FirstOrDefault(c => !s.Hand.Contains(c) && !s.IsAway(c)) ?? row.Cards[0];
                float y = CasierHaut + i * (th + CasierEcart);
                var rail = UIKit.Place(UIKit.Node("Case " + c0.Name, drawer), xOut, y, tw, th);
                var tk = Ticket(rail, c0, tw / 2 - TicketW / 2, th / 2 - TicketH / 2, TicketW, TicketH, false, null);
                tk.localScale = Vector3.one * k;
                foreach (var gr in tk.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                UIKit.Stretch(UIKit.Rect(rail, "Zone", Color.clear, true).rectTransform);
                bool can = !full && row.Free > 0;
                if (row.Free == 0) { DimTicket(tk, 0.45f); CasierCoche(rail, talon, th); }
                // « libres / possédés », sur le talon, en haut à gauche
                string nb = row.Free + " / " + row.Own;
                float bw = UIKit.TextWidth(nb, Title, 24) + 16, bh = 28;
                var badge = UIKit.Place(UIKit.Node("Libres sur possédés", rail), 6, 4, bw, bh);
                var bg = UIKit.Shape(badge, "Fond", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
                FrPill(bg, 1, 1, bw - 2, bh - 2, bh / 2 - 1, Cream, Ink, 1.6f);
                bg.raycastTarget = false;
                UIKit.LabelAt(badge, nb, Title, 24, Ink, 0, 0, bw, bh, TextAnchor.MiddleCenter).raycastTarget = false;
                if (!can) continue;
                var hv = Hover.On(rail);
                hv.scale = 1.03f;
                var card = c0;
                hv.onClick = () =>
                {
                    if (!ChoosingNow || !CasierTiroirC.Ouvert) return;
                    pickFrom[card] = LocalOf(rail);
                    Apply(Sons.SiOk(DayFlow.TakeInHand(s, card), Son.TicketPrend));
                    if (s.Hand.Count >= s.HandTarget) CasierTiroirC.Ranger();   // la main complète : il se range
                };
            }
            // l'onglet « ranger », sous les billets
            float ty = CasierHaut + rows.Count * (th + CasierEcart) + 6;
            var tab = UIKit.Place(UIKit.Node("Ranger le casier", drawer), xOut + tw / 2 - 80, ty, 160, 42);
            var tg = UIKit.Shape(tab, "Onglet", 0, 0, 160, 42, new Rect(0, 0, 160, 42));
            FrPill(tg, 1, 1, 158, 40, 20, Cream, Ink, 2f);
            UIKit.LabelAt(tab, "ranger ›", Title, 28, Ink, 0, 0, 160, 42, TextAnchor.MiddleCenter).raycastTarget = false;
            var th2 = Hover.On(tab);
            th2.scale = 1.06f;
            th2.onClick = () => CasierTiroirC.Ranger();
            var ct = drawer.gameObject.AddComponent<CasierTiroirC>();
            ct.Init(tw - talon + 8, ilCasierTalons, () => Instant, SourisScene, tab.gameObject, fond);
        }

        // La coche d'une case vide (plus de billet libre de ce type), sur le talon.
        // 30 nov. (soir, Sophie : « un trajet sur la carte, il faudrait qu'on puisse le reprendre en drag and drop pour le déplacer ») :
        // lâché près d'une ville, le trajet est repris et son premier billet repart vers cette ville (les passagers reviennent au
        // guichet ; les autres billets du trajet reviennent dans la cour). Impossible : il reprend sa place.
        void MoveRoute(Route r, Vector2 svg)
        {
            if (!Playing || !s.Routes.Contains(r) || r.Legs.Count == 0) { RenderAll(); return; }
            var city = s.Era.villes.Where(v => v.cle != "bru").OrderBy(v => (MapView.City(s.Era, v.cle) - svg).sqrMagnitude).FirstOrDefault();
            if (city == null || (MapView.City(s.Era, city.cle) - svg).magnitude > 60) { RenderAll(); return; }
            var legs = r.Legs.Select(l => (l.Card, l.Edge)).ToList();
            var card = legs[0].Card;
            if (!RouteBuilder.Cut(s, r, 0).Ok) { RenderAll(); return; }
            var fit = RouteBuilder.CityFits(s, card).FirstOrDefault(f => f.Target == city.cle);
            if (fit != null && RouteBuilder.PlaceFit(s, card, fit).Ok) { Sons.Jouer(Son.Retirer); RenderAll(); return; }
            // impossible : il reprend sa place, tronçon par tronçon
            foreach (var (c, e) in legs) if (c != null && e != null) RouteBuilder.Place(s, c, e);
            Say(card.Name + " ne peut pas aller jusqu’à " + city.nom + ".", true);
            RenderAll();
        }

        // Le matin, un billet choisi porte une petite coche verte (en bas à droite du dessin).
        void ChoisiCoche(RectTransform ticket)
        {
            const float d = 58;
            var n = UIKit.Place(UIKit.Node("Choisi", ticket), TicketW - d - 18, TicketH - d - 14, d, d);
            var g = UIKit.Shape(n, "Coche", 0, 0, d, d, new Rect(0, 0, d, d));
            g.raycastTarget = false;
            FrCheck(g, new Vector2(d / 2, d / 2), d / 2 - 2);
        }

        // la souris en pixels de la scène (pour les zones fixes du casier)
        Vector2? SourisScene()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null || stage == null) return null;
            return StageXY(m.position.ReadValue());
        }

        void CasierCoche(RectTransform rail, float talon, float th)
        {
            const float d = 40;
            var c = UIKit.Place(UIKit.Node("Coche", rail), talon / 2 - d / 2, th - d - 6, d, d);
            var g = UIKit.Shape(c, "Rond", 0, 0, d, d, new Rect(0, 0, d, d));
            g.raycastTarget = false;
            FrCheck(g, new Vector2(d / 2, d / 2), d / 2 - 2);
        }


        // ---- Bloc 3 : la cour, les billets en grand. Les billets de la main sont dessinés en « billets de cour » (ticketCour) :
        // le talon montre la vitesse en chevrons (sans chiffre) et un « + » en rond pointillé par place (le nombre disparaît) ;
        // la pièce du prix reste en haut à droite ; la fumée, un nuage par point en bas à droite du dessin. Le matin, les « + »
        // sont pâles et ne réagissent pas. Derrière, un sol pavé clair dans un cadre de bois.

        bool ticketCour;   // pendant le rendu de la main en disposition C
        // les « + » dessinés : le billet, le rang de la place, son nœud (le bloc 5 y fait monter les voyageurs)
        readonly List<(Card card, int seat, RectTransform node)> courSeats = new List<(Card, int, RectTransform)>();

        void TicketStatsCour(RectTransform rt, Card c, Rect info, Rect pic)
        {
            var talon = UIKit.Shape(rt, "Talon", info.x, info.y, info.width, info.height, new Rect(0, 0, info.width, info.height));
            talon.raycastTarget = false;
            float h1 = info.height * 0.32f;
            bool speedUp = c.Mods.Contains(Mod.Vitesse) || c.DaySpeed > 0, seatsUp = c.Mods.Contains(Mod.Places) || c.DaySeats > 0;
            SpeedRow(rt, talon, c.Speed, speedUp ? Reglages.Dore : TalonInk, info, new Rect(0, 4, info.width, h1 - 6));
            talon.Line(new Vector2(info.width * 0.1f, h1), new Vector2(info.width * 0.9f, h1), 1.4f, new Color(0, 0, 0, 0.22f));
            // les places : sur 1, 2 ou 3 colonnes
            int n = Mathf.Max(0, c.Seats);
            int cols = n <= 1 ? 1 : n <= 4 ? 2 : 3, rows = Mathf.Max(1, (n + cols - 1) / cols);
            float areaY = h1 + 4, areaH = info.height - areaY - 4, areaW = info.width - 8;
            float d = Mathf.Min(areaW / cols, areaH / rows) * 0.9f;
            float x0 = 4 + (areaW - cols * (areaW / cols)) / 2;
            bool pale = Choosing;
            for (int i = 0; i < n; i++)
            {
                int cx = i % cols, cy = i / cols;
                float px = info.x + x0 + cx * (areaW / cols) + (areaW / cols - d) / 2;
                float py = info.y + areaY + cy * (areaH / rows) + (areaH / rows - d) / 2;
                var node = UIKit.Place(UIKit.Node("Place " + (i + 1) + " de " + c.Name, rt), px, py, d, d);
                var g = UIKit.Shape(node, "Rond", 0, 0, d, d, new Rect(0, 0, d, d));
                g.raycastTarget = false;
                var ink = seatsUp ? Reglages.Dore : TalonInk;
                // un rond en pointillés (des petits arcs) et un « + » au milieu
                const int dashes = 12;
                for (int k = 0; k < dashes; k++)
                {
                    float a0 = k * Mathf.PI * 2 / dashes, a1 = a0 + Mathf.PI / dashes;
                    var p0 = new Vector2(d / 2 + Mathf.Cos(a0) * (d / 2 - 2), d / 2 + Mathf.Sin(a0) * (d / 2 - 2));
                    var p1 = new Vector2(d / 2 + Mathf.Cos(a1) * (d / 2 - 2), d / 2 + Mathf.Sin(a1) * (d / 2 - 2));
                    g.Line(p0, p1, 2.2f, ink);
                }
                g.Line(new Vector2(d / 2, d * 0.28f), new Vector2(d / 2, d * 0.72f), 2.6f, ink);
                g.Line(new Vector2(d * 0.28f, d / 2), new Vector2(d * 0.72f, d / 2), 2.6f, ink);
                if (pale) Group(node.gameObject).alpha = 0.45f;
                courSeats.Add((c, i, node));
            }
            SmokeClouds(rt, c.Smoke, pic);
        }

        // Le fond de la cour : un cadre de bois sombre, un sol pavé clair (des pavés arrondis en quinconce).
        void IlCourFond(Transform room)
        {
            if (!(Ill && Reglages.DispositionC) || s == null || s.Phase == Phase.End) return;
            if (ilMatinC) CasierLisiere();   // (le casier est dessiné après le sol : sa lisière d'abord)
            var r = new Rect(IlHand.x - 10, IlHand.y - 8, IlHand.width + 20, IlHand.height + 16);
            var node = UIKit.Place(UIKit.Node("Sol de la cour", room), r.x, r.y, r.width, r.height);
            var g = UIKit.Shape(node, "Pavés", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            g.raycastTarget = false;
            FrPill(g, 0, 0, r.width, r.height, 14, WoodDark, Ink, 2.5f);
            FrPill(g, 8, 8, r.width - 16, r.height - 16, 10, EraTheme.Hex("#E4DACA"), EraTheme.Hex("#8A6A3A"), 1.5f);
            var pave = EraTheme.Hex("#D3C7B3");
            const float pw = 38, ph = 24, gap = 5;
            int row = 0;
            for (float y = 14; y + ph <= r.height - 12; y += ph + gap, row++)
                for (float x = 12 + (row % 2 == 0 ? 0 : -pw / 2); x < r.width - 12; x += pw + gap)
                {
                    float x0 = Mathf.Max(12, x), x1 = Mathf.Min(r.width - 12, x + pw);
                    if (x1 - x0 < 8) continue;
                    FrPill(g, x0, y, x1 - x0, ph, 6, pave, Color.clear, 0);
                }
        }

        // ---- Bloc 4 : la journée. Un billet posé reste dans la cour et prend un tampon rouge rond « POUR Anvers » (la ville au bout
        // de son tronçon), à la couleur de son trajet, avec un trait de cette couleur au bas du billet (le lien avec son tracé sur la
        // carte). Un clic sur le tampon reprend le billet (et ceux qui le suivent dans le trajet : les passagers qui allaient plus loin
        // reviennent au guichet). Pas encore posé : un tampon en pointillé « pose-moi sur la carte » (un clic prend le billet).

        void CourStamp(RectTransform rt, Card c)
        {
            if (s.Phase != Phase.Day || Choosing) return;
            var route = s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Card == c));
            // 30 nov. (soir, Sophie : « essaie rectangle, que ça ressemble à un vrai tampon ») : un cachet rectangulaire penché
            const float sw = 190, sh = 84;
            float cx = TicketW * 0.66f, cy = TicketH * 0.5f;
            var node = UIKit.Place(UIKit.Node(route != null ? "Tampon de " + c.Name : "Pose-moi " + c.Name, rt), cx - sw / 2, cy - sh / 2, sw, sh);
            node.localEulerAngles = new Vector3(0, 0, 24);   // 30 nov. (soir, Sophie : « plutôt en diagonale »)
            var g = UIKit.Shape(node, "Tampon", 0, 0, sw, sh, new Rect(0, 0, sw, sh));
            g.raycastTarget = false;
            if (route == null)
            {
                var ink = new Color(0.36f, 0.27f, 0.2f, 0.8f);
                g.Box(3, 3, sw - 6, sh - 6, new Color(1, 1, 1, 0.55f), Color.clear, 0);
                // un cadre en tirets
                for (float x = 4; x < sw - 8; x += 14) { g.Line(new Vector2(x, 4), new Vector2(Mathf.Min(x + 8, sw - 4), 4), 3f, ink); g.Line(new Vector2(x, sh - 4), new Vector2(Mathf.Min(x + 8, sw - 4), sh - 4), 3f, ink); }
                for (float y = 4; y < sh - 8; y += 14) { g.Line(new Vector2(4, y), new Vector2(4, Mathf.Min(y + 8, sh - 4)), 3f, ink); g.Line(new Vector2(sw - 4, y), new Vector2(sw - 4, Mathf.Min(y + 8, sh - 4)), 3f, ink); }
                var lab = UIKit.LabelAt(node, "pose-moi\nsur la carte", Title, 28, ink, 8, 0, sw - 16, sh, TextAnchor.MiddleCenter);
                lab.lineSpacing = 0.8f;
                lab.raycastTarget = false;
                return;   // le clic passe au billet (il le prend)
            }
            int li = route.Legs.FindIndex(l => l.Card == c);
            // un billet couvre parfois plusieurs tronçons à la suite : sa ville, c'est le bout du dernier
            int last = li;
            while (last + 1 < route.Legs.Count && route.Legs[last + 1].Card == c) last++;
            string city = s.Era.NomVille(route.Legs[last].To);
            var col = th.Route(route.Color);
            g.Box(2, 2, sw - 4, sh - 4, new Color(1, 1, 1, 0.8f), col, 5f);
            g.Box(10, 10, sw - 20, sh - 20, Color.clear, col, 2f);
            UIKit.LabelAt(node, "POUR", Title, 22, col, 0, 10, sw, 22, TextAnchor.MiddleCenter).raycastTarget = false;
            var cl = UIKit.LabelAt(node, city.ToUpperInvariant(), Title, city.Length > 9 ? 26 : 34, col, 12, 30, sw - 24, 44, TextAnchor.MiddleCenter);
            cl.raycastTarget = false;
            float d = sw;
            // le trait de la couleur du trajet, au bas du billet
            var bar = UIKit.Shape(rt, "Trait du trajet", 24, TicketH - 16, TicketW - 48, 8, new Rect(0, 0, TicketW - 48, 8));
            bar.Box(0, 0, TicketW - 48, 8, col, Color.clear, 0);
            bar.raycastTarget = false;
            // un clic sur le tampon reprend le billet
            UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
            var hv = Hover.On(node);
            hv.scale = 1.08f;
            hv.restAngle = 24;   // (le survol garde la diagonale)
            bool tail = last + 1 < route.Legs.Count;
            hv.tip = Tip(node, tail ? "Reprendre ce billet (et ceux qui le suivent)" : "Reprendre ce billet", sw / 2, -4, Ink, true).gameObject;
            var rr = route; int from = li;
            hv.onClick = () => { if (Playing && s.Routes.Contains(rr)) Apply(Sons.SiOk(RouteBuilder.Cut(s, rr, from), Son.Retirer)); };
        }

        // ---- Bloc 5 : faire monter les voyageurs. Les « + » du talon : une place libre (clic : le voyageur choisi monte ; sans
        // voyageur choisi, la petite liste « Qui monte ? ») ; une place prise : le portrait du voyageur, au contour vert s'il arrive à
        // sa ville, rouge si le véhicule ne va pas jusque-là (clic : il descend). On peut aussi glisser une fiche sur un billet de la
        // cour, ou sur la carte (comme avant). Les règles de places restent celles du moteur (CheckPax, Board, Unboard).

        readonly List<(Card card, RectTransform rt)> courTickets = new List<(Card, RectTransform)>();
        static readonly Color CourVert = EraTheme.Hex("#3F8F3A"), CourRouge = EraTheme.Hex("#B8281F");

        Route RouteOfCard(Card c) => s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Card == c));

        // Appelé à la fin du rendu de la main (journée, disposition C) : chaque « + » devient une place libre ou un portrait.
        void CourSeatsFill()
        {
            if (!(Ill && Reglages.DispositionC) || s.Phase != Phase.Day || Choosing) return;
            // bloc 6 : sous la cour, une consigne courte qui change selon l'étape
            string consigne = s.Routes.Count == 0 ? "Pose d’abord un trajet : clique un billet, puis une ville"
                : "Clique un + pour choisir qui monte, ou glisse une fiche sur un billet ou sur la carte";
            var cl = UIKit.LabelAt(hand, consigne, Hand, 22, Ink, IlHand.x - 6, IlHand.yMax + 6, IlHand.width + 12, 56, TextAnchor.UpperCenter);
            cl.raycastTarget = false;
            cl.horizontalOverflow = HorizontalWrapMode.Wrap;
            foreach (var (card, seat, node) in courSeats)
            {
                if (node == null) continue;
                var r = RouteOfCard(card);
                if (r == null)
                {
                    var hz = Hover.On(node);
                    hz.tip = Tip(node, "Pose d’abord ce billet sur la carte", node.rect.width / 2, -4, Ink, true).gameObject;
                    continue;
                }
                int li = r.Legs.FindIndex(l => l.Card == card);
                // ceux qui roulent sur ce tronçon, autant de fois que leurs places (un groupe prend toutes les siennes)
                var riders = r.Pax.Where(p => RouteBuilder.Stop(r, p) > li).SelectMany(p => Enumerable.Repeat(p, p.Places)).ToList();
                float d = node.rect.width;
                UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
                var hv = Hover.On(node);
                hv.scale = 1.15f;
                var rr = r;
                if (seat < riders.Count)
                {
                    var p = riders[seat];
                    bool ok = RouteBuilder.Serves(r, p);
                    var ring = UIKit.Shape(node, "Portrait", 0, 0, d, d, new Rect(0, 0, d, d));
                    ring.Disc(new Vector2(d / 2, d / 2), d / 2, Color.white, ok ? CourVert : CourRouge, 3.5f);
                    ring.raycastTarget = false;
                    var face = Face(p);
                    if (face != null)
                    {
                        float m = d - 7;
                        var mask = UIKit.Stretch(UIKit.Node("Masque", node), 3.5f, 3.5f, 3.5f, 3.5f);
                        var mg = mask.gameObject.AddComponent<ShapeGraphic>();
                        mg.viewBox = new Rect(0, 0, m, m);
                        mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                        MelissaArt.FaceIn(mask, face, m);
                        foreach (var gr in mask.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                    }
                    string why = ok ? p.Who + " · arrive à " + s.Era.NomVille(p.Ville) : p.Who + " · pas jusqu’à sa ville";
                    hv.tip = Tip(node, why + " · cliquer pour descendre", d / 2, -4, ok ? CourVert : CourRouge, true).gameObject;
                    var pp = p;
                    hv.onClick = () => { if (Playing) Apply(Sons.SiOk(RouteBuilder.Unboard(s, rr, pp), Son.Retirer)); };
                    continue;
                }
                // une place libre
                string tip = "Place libre";
                if (selPax != null)
                {
                    var k = RouteBuilder.CheckPax(s, selPax, r);
                    tip = k.Ok ? selPax.Who + " monte ici" + (k.WrongCity ? " · pas jusqu’à sa ville" : "") : k.Why;
                }
                hv.tip = Tip(node, tip, d / 2, -4, Ink, true).gameObject;
                var at = node;
                hv.onClick = () =>
                {
                    if (!Playing) return;
                    if (selPax != null && (s.Waiting.Contains(selPax) || s.Transfers.Contains(selPax))) { var t = selPax; selPax = null; Apply(BoardFront(t, rr)); }
                    else QuiMonte(rr, at);
                };
            }
        }

        // La petite liste « Qui monte ? », à gauche du billet : les voyageurs du jour (portrait, nom, ville) ; ceux déjà dans un
        // véhicule le disent ; ceux que ce véhicule n'amène pas jusqu'à leur ville sont en rouge. Un clic fait monter.
        void QuiMonte(Route r, RectTransform from)
        {
            var people = CounterRow().Concat(s.Transfers).Concat(s.Routes.Where(x => x != r).SelectMany(x => x.Pax)).Distinct().ToList();
            const float w = 340, rowH = 46, pad = 10;
            float h = 44 + Mathf.Max(1, people.Count) * rowH + pad;
            var c = new Vector3[4];
            from.GetWorldCorners(c);
            var local = (Vector2)hand.InverseTransformPoint(c[1]);
            float top = Mathf.Clamp(hand.rect.yMax - local.y - 10, 100, SH - h - 20);
            var root = UIKit.Stretch(UIKit.Node("Qui monte", hand));
            // un clic ailleurs referme la liste
            Pointer.On(UIKit.Rect(root, "Ailleurs", Color.clear, true).gameObject).Click = _ => RenderHand();
            UIKit.Stretch(root.Find("Ailleurs") as RectTransform);
            var box = UIKit.Place(UIKit.Node("Liste qui monte", root), IlHand.x - w - 12, top, w, h);
            var g = UIKit.Shape(box, "Papier", 0, 0, w, h, new Rect(0, 0, w, h));
            FrPill(g, 0, 0, w, h, 12, FrPaper, FrBrown, 2.2f);
            var zone = UIKit.Rect(box, "Zone", Color.clear, true);
            UIKit.Stretch(zone.rectTransform);
            zone.transform.SetAsFirstSibling();
            UIKit.LabelAt(box, "Qui monte ?", Title, 30, Ink, pad + 4, 4, w - 60, 38, TextAnchor.MiddleLeft).raycastTarget = false;
            var x = UIKit.LabelAt(box, "×", Title, 34, Ink, w - 44, 2, 36, 38, TextAnchor.MiddleCenter);
            Pointer.On(x.gameObject).Click = _ => RenderHand();
            if (people.Count == 0) UIKit.LabelAt(box, "Personne au guichet.", Hand, 24, FrBrown, pad + 4, 44, w - 2 * pad, rowH, TextAnchor.MiddleLeft);
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                float y = 44 + i * rowH;
                var line = UIKit.Place(UIKit.Node("Choix " + p.Who, box), pad, y, w - 2 * pad, rowH - 4);
                var lg = UIKit.Shape(line, "Fond", 0, 0, w - 2 * pad, rowH - 4, new Rect(0, 0, w - 2 * pad, rowH - 4));
                lg.raycastTarget = false;
                var face = Face(p);
                float fd = rowH - 10;
                if (face != null)
                {
                    var fm = UIKit.Place(UIKit.Node("Visage", line), 2, 3, fd, fd);
                    var mg = fm.gameObject.AddComponent<ShapeGraphic>();
                    mg.viewBox = new Rect(0, 0, fd, fd);
                    mg.Circle(new Vector2(fd / 2, fd / 2), fd / 2, Color.white);
                    fm.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                    MelissaArt.FaceIn(fm, face, fd);
                    foreach (var gr in fm.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                }
                var inRoute = s.Routes.FirstOrDefault(x2 => x2.Pax.Contains(p));
                bool reaches = r.Cities().IndexOf(p.Ville) >= 1;
                string note = inRoute != null ? " · déjà dans " + inRoute.Legs[0].Card.Name : "";
                var lab = UIKit.LabelAt(line, p.Who + " → " + s.Era.NomVille(p.Ville) + note, Hand, 22, reaches ? Ink : CourRouge, fd + 10, 0, w - 2 * pad - fd - 12, rowH - 4, TextAnchor.MiddleLeft);
                lab.raycastTarget = false;
                lab.horizontalOverflow = HorizontalWrapMode.Wrap;
                lab.resizeTextForBestFit = true; lab.resizeTextMinSize = 14; lab.resizeTextMaxSize = 22;
                UIKit.Stretch(UIKit.Rect(line, "Zone", Color.clear, true).rectTransform);
                var hv = Hover.On(line);
                hv.scale = 1.02f;
                hv.onEnter = () => lg.Box(0, 0, w - 2 * pad, rowH - 4, EraTheme.Hex("#F1E2C3"), Color.clear, 0);
                hv.onExit = () => lg.Clear();
                var pp = p; var ro = inRoute;
                hv.onClick = () =>
                {
                    if (!Playing) return;
                    if (ro != null) { var off = RouteBuilder.Unboard(s, ro, pp); if (!off.Ok) { Apply(off); return; } }
                    Apply(BoardFront(pp, r));
                };
            }
        }

        // Pendant qu'on glisse une fiche : le billet de la cour sous la souris (posé), et son trajet.
        Route CourTicketRouteUnder(Vector2 screen)
        {
            if (!(Ill && Reglages.DispositionC)) return null;
            foreach (var (card, rt) in courTickets)
            {
                if (rt == null) continue;
                var r = RouteOfCard(card);
                if (r == null) continue;
                var cam = rt.GetComponentInParent<Canvas>()?.worldCamera;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screen, cam)) return r;
            }
            return null;
        }

        // L'étiquette qui suit la fiche glissée : « lâche pour monter dans Diligence » ou « aucun véhicule n'y va ».
        Text dragHint;
        void DragHint(Route r, bool overMap)
        {
            if (!(Ill && Reglages.DispositionC) || ghost == null) return;
            if (dragHint == null || dragHint.transform.parent != ghost)
            {
                dragHint = UIKit.LabelAt(ghost, "", Title, 26, Ink, 30, -10, 340, 34, TextAnchor.MiddleLeft);
                dragHint.raycastTarget = false;
                var o = dragHint.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(1, 0.97f, 0.9f, 0.95f);
                o.effectDistance = new Vector2(2, -2);
            }
            dragHint.text = r != null ? "lâche pour monter dans " + r.Legs[0].Card.Name : overMap ? "aucun véhicule n’y va" : "";
            dragHint.color = r != null ? CourVert : CourRouge;
        }
    }

    // Le tiroir du casier (disposition C) : un seul bloc qui glisse. Rangé, il ne montre que les talons ; la souris sur les talons
    // l'ouvre ; « ranger » (ou la main complète) le referme, et il ne se rouvre qu'après que la souris a quitté les talons.
    // L'état survit aux rendus (le casier est redessiné à chaque billet pris).
    public class CasierTiroirC : MonoBehaviour
    {
        static bool ouvert, attendSortie;
        static float x = float.NaN, v;
        public static bool? Force;              // pour les captures et le tutoriel : ouvert (true) ou rangé (false)
        public static bool Ouvert => Force ?? ouvert;
        public static void Ranger() { ouvert = false; attendSortie = true; }
        public static void Reset() { ouvert = false; attendSortie = false; x = float.NaN; v = 0; }

        RectTransform rt;
        float rangee;
        Rect talons;
        System.Func<bool> instant;
        System.Func<Vector2?> souris;
        GameObject onglet;
        Graphic fond;

        public void Init(float rangee, Rect talons, System.Func<bool> instant, System.Func<Vector2?> souris, GameObject onglet, Graphic fond)
        {
            rt = (RectTransform)transform;
            this.rangee = rangee; this.talons = talons; this.instant = instant; this.souris = souris; this.onglet = onglet; this.fond = fond;
            if (float.IsNaN(x)) { x = Ouvert ? 0 : rangee; v = 0; }
            Pose();
        }

        void Update()
        {
            var m = souris?.Invoke();
            bool surTalons = m.HasValue && talons.Contains(m.Value);
            if (attendSortie && !surTalons) attendSortie = false;
            if (!ouvert && !attendSortie && surTalons)
            {
                ouvert = true;
                if (!(instant?.Invoke() ?? false)) Sons.Jouer(Son.PapierGlisse);
            }
            float goal = Ouvert ? 0 : rangee;
            if (instant?.Invoke() ?? false) { x = goal; v = 0; }
            else
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 30f);
                float a = Reglages.TiroirRaideur * (goal - x) - Reglages.TiroirAmorti * v;
                v += a * dt;
                x += v * dt;
            }
            Pose();
        }

        void Pose()
        {
            if (rt == null) return;
            rt.anchoredPosition = new Vector2(x, 0);
            bool sorti = Ouvert || x < rangee * 0.5f;
            if (onglet != null) onglet.SetActive(Ouvert);
            if (fond != null) fond.raycastTarget = sorti;   // rangé, le bois (hors de l'écran) ne prend aucun clic
        }
    }
}
