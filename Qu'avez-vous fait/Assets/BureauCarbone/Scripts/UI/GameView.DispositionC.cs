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
        void CasierLisiere()
        {
            float tw = TicketW * CasierK(CasierRows().Count);
            ilLisiereC = tw * CasierTalon + 14;
            // la cour du matin : de la carte glissée jusqu'au casier
            ilCourMatinW = (SW - 12 - tw - 14) - (1208 - GlisseMatin);
        }


        // Le texte sous la cour (le casier lui-même est dessiné avec la main : IlCasierTiroirC).
        void IlCasierDroite()
        {
            return;   // 30 nov. (soir, Sophie : « choisis tes billets dans le casier : enlève »)
            int chosen = s.Hand.Count;
            // (30 nov. soir, Sophie : « trop bas ») : juste sous le dernier billet ou la dernière place de la cour
            int slots = Mathf.Max(1, s.HandTarget);
            float kk = Mathf.Min(IlHand.width / TicketW, (HandBottom - HandY - IlTicketGap * (slots - 1)) / (slots * TicketH));
            float under = HandY + slots * TicketH * kk + (slots - 1) * IlTicketGap + 6;
            var lab = UIKit.LabelAt(room, "Choisis tes billets dans le casier → " + chosen + " / " + s.HandTarget, Title, 28, Ink,
                IlHand.x, Mathf.Min(under, IlHand.yMax - 34), IlHand.width, 34, TextAnchor.MiddleCenter);
            lab.raycastTarget = false;
            Glisser(lab.rectTransform);
        }

        // ---- 30 nov. (soir, Sophie : « avant la journée, on pourrait tout décaler vers la gauche pour enlever la fenêtre, puis
        // redécaler à droite quand c'est la journée, avec un glissé horizontal tranquille ») : la glissière. Le matin, la carte, la
        // fenêtre, le mur du hall et la cour glissent de GlisseMatin pixels vers la gauche (la fenêtre sort de l'écran) ; le casier,
        // en entier, prend la place libérée au bord droit. Le guichet ouvert, tout revient.
        const float GlisseMatin = 228;              // RÉGLAGE : de combien tout glisse (la fenêtre et sa marge)
        const float GlisseVitesse = 7f;            // RÉGLAGE : la douceur du glissé (plus grand : plus vif)
        static float ilGlisse;                      // le décalage du moment (0 la journée, −GlisseMatin le matin)
        readonly List<(RectTransform rt, Vector2 basePos)> glisseurs = new List<(RectTransform, Vector2)>();
        float GlisseCible => Ill && Reglages.DispositionC && s != null && s.Phase != Phase.End && Choosing ? -GlisseMatin : 0;

        // Un élément qui suit la glissière (sa place « de la journée » est celle où il a été posé).
        void Glisser(RectTransform rt)
        {
            if (rt == null || !(Ill && Reglages.DispositionC)) return;
            glisseurs.Add((rt, rt.anchoredPosition));
            rt.anchoredPosition += new Vector2(ilGlisse, 0);
        }

        void TickGlisse()
        {
            float goal = GlisseCible;
            if (Mathf.Abs(ilGlisse - goal) < 0.01f) { if (ilGlisse != goal) { ilGlisse = goal; PoseGlisse(); } return; }
            if (Instant) ilGlisse = goal;
            else
            {
                ilGlisse = Mathf.Lerp(ilGlisse, goal, 1 - Mathf.Exp(-GlisseVitesse * Mathf.Min(Time.unscaledDeltaTime, 1 / 30f)));
                if (Mathf.Abs(ilGlisse - goal) < 0.5f) ilGlisse = goal;
            }
            PoseGlisse();
        }

        void PoseGlisse()
        {
            glisseurs.RemoveAll(g => g.rt == null);
            foreach (var (rt, p) in glisseurs) rt.anchoredPosition = p + new Vector2(ilGlisse, 0);
        }

        // Le matin : le casier en entier au bord droit, une case par type de billet ; un clic envoie le billet dans la cour.
        // (Il est dessiné dans la main, qui glisse : sa place compense la glissière, pour rester au bord droit de l'écran.)
        static Rect ilCasierOuvert;   // (pixels de la scène) la colonne du casier
        static float ilCourMatinW = 300;

        void IlCasierColonne()
        {
            if (!(Ill && Reglages.DispositionC && Choosing)) return;
            // (30 nov. soir, Sophie : « quand un trajet n'est plus dispo, il n'apparaît plus, plutôt qu'avec une coche »)
            var rows = CasierRows().Where(r => r.Free > 0).ToList();
            int n = Mathf.Max(1, rows.Count);
            float k = CasierK(rows.Count);
            float tw = TicketW * k, th = TicketH * k, talon = tw * CasierTalon;
            float xScreen = SW - tw - 12, comp = -GlisseCible;   // dans la main glissée, la place à l'écran
            ilCasierOuvert = new Rect(xScreen - 8, CasierHaut - 8, tw + 16, n * (th + CasierEcart) + 8);
            bool full = s.Hand.Count >= s.HandTarget;
            var col = UIKit.Stretch(UIKit.Node("Casier à billets", hand));
            var fond = UIKit.Shape(col, "Bois du casier", ilCasierOuvert.x + comp, ilCasierOuvert.y, ilCasierOuvert.width, ilCasierOuvert.height,
                new Rect(0, 0, ilCasierOuvert.width, ilCasierOuvert.height));
            FrPill(fond, 0, 0, ilCasierOuvert.width, ilCasierOuvert.height, 12, WoodDark, Ink, 2.5f);
            fond.raycastTarget = false;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var c0 = row.Cards.FirstOrDefault(c => !s.Hand.Contains(c) && !s.IsAway(c)) ?? row.Cards[0];
                float y = CasierHaut + i * (th + CasierEcart);
                var rail = UIKit.Place(UIKit.Node("Case " + c0.Name, col), xScreen + comp, y, tw, th);
                var tk = Ticket(rail, c0, tw / 2 - TicketW / 2, th / 2 - TicketH / 2, TicketW, TicketH, false, null);
                tk.localScale = Vector3.one * k;
                foreach (var gr in tk.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                UIKit.Stretch(UIKit.Rect(rail, "Zone", Color.clear, true).rectTransform);
                bool can = !full && row.Free > 0;
                if (row.Free == 0) { DimTicket(tk, 0.45f); CasierCoche(rail, talon, th); }
                string nb = row.Free + " / " + row.Own;
                float bw = UIKit.TextWidth(nb, Title, 24) + 16, bh = 28;
                var badge = UIKit.Place(UIKit.Node("Libres sur possédés", rail), 6, 4, bw, bh);
                var bg = UIKit.Shape(badge, "Fond", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
                FrPill(bg, 1, 1, bw - 2, bh - 2, bh / 2 - 1, Cream, Ink, 1.6f);
                bg.raycastTarget = false;
                UIKit.LabelAt(badge, nb, Title, 24, Ink, 0, 0, bw, bh, TextAnchor.MiddleCenter).raycastTarget = false;
                if (!can) continue;
                var hv = Hover.On(rail);
                hv.scale = 1.04f;
                hv.offset = new Vector2(-8, 0);
                var card = c0;
                hv.onClick = () =>
                {
                    if (!ChoosingNow) return;
                    pickFrom[card] = LocalOf(rail);
                    Apply(Sons.SiOk(DayFlow.TakeInHand(s, card), Son.TicketPrend));
                };
                // (30 nov. soir, Sophie : « en laissant cliqué, on devrait voir s'animer les transports de ce type ») : tenu, ses trajets
                // possibles s'animent sur la carte (comme un ticket tenu dans la journée)
                var appui = rail.gameObject.AddComponent<Appui>();
                appui.down = () => { if (!ChoosingNow) return; selCard = card; hold.LiftTime = Time.unscaledTime; RenderMap(); };   // (la carte suit selCard)
                appui.up = () => { if (selCard == card && ghost == null) { selCard = null; RenderMap(); } };
                // 1. (30 nov. soir, Sophie : « on peut cliquer dessus ou les glisser ») : glissé jusqu'à la cour, il y entre
                var p = Pointer.On(rail.gameObject);
                var railRt = rail;
                p.Begin = e =>
                {
                    if (!ChoosingNow || ghost != null) return;
                    hv.hold = true;
                    dragSource = Dim(railRt.gameObject);
                    ghost = Vignette(card);
                    ghostOffset = Vector2.zero;
                    MoveGhost(e);
                };
                p.Move = e => { if (ghost != null) MoveGhost(e); };
                p.End = e =>
                {
                    if (ghost == null) return;
                    hv.hold = false;
                    var at = StageXY(e.position);
                    EndDrag();
                    if (selCard == card) { selCard = null; RenderMap(); }
                    var cour = new Rect(IlHand.x + ilGlisse - 20, IlHand.y - 20, IlHand.width + 40, IlHand.height + 80);
                    if (ChoosingNow && cour.Contains(at)) { pickFrom[card] = LocalOf(railRt); Apply(Sons.SiOk(DayFlow.TakeInHand(s, card), Son.TicketPrend)); }
                    else RenderAll();
                };
            }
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

        // 30 nov. (soir) : le bouton « Oust » sur la fiche d'un voyageur, en haut à droite (à cheval sur le bord). Posé à la fin de
        // l'image, pour passer devant tout ce que la fiche dessine ensuite.
        System.Collections.IEnumerator OustLater(RectTransform slip, Traveler t, float w)
        {
            yield return null;
            if (slip == null) yield break;
            const float bw = 74, bh = 32;
            var b = UIKit.Place(UIKit.Node("Oust de " + t.Who, slip), w - bw + 6, -bh / 2, bw, bh);
            b.localEulerAngles = new Vector3(0, 0, 4);
            var g = UIKit.Shape(b, "Fond", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
            FrPill(g, 1, 1, bw - 2, bh - 2, 8, EraTheme.Hex("#B8281F"), Ink, 2f);
            g.raycastTarget = true;
            UIKit.LabelAt(b, "Oust", Title, 26, Cream, 0, 0, bw, bh, TextAnchor.MiddleCenter).raycastTarget = false;
            var hv = Hover.On(b);
            hv.scale = 1.1f;
            hv.restAngle = 4;
            hv.tip = Tip(b, OustTip(t) ?? "Renvoyer ce voyageur", bw / 2, -4, Ink, true).gameObject;
            var tt = t;
            hv.onClick = () => SignOust(tt);
        }

        // ---- 30 nov. (soir, Sophie : « la feuille de route prend trop de place. mets 2 étagères à gauche (le comptoir en plus
        // petit), sur lesquelles tu mets les objets : le carnet et les objets gagnés en début de journée ») : sous la fenêtre, deux
        // planches ; sur la première, le carnet ; puis les objets achetés (4 par planche). Elles glissent avec la fenêtre.
        static readonly float[] IlEtagereY = { 560, 704 };   // RÉGLAGE : le haut des deux planches
        const float IlEtagereX = 12, IlEtagereW = 222, IlEtagereH = 26, IlEtagereObjet = 46;

        void IlEtageres(Transform room)
        {
            if (!(Ill && Reglages.DispositionC) || s == null || s.Phase != Phase.Day || Choosing) return;
            foreach (float y in IlEtagereY)
                Glisser(Illu(room, "interface/comptoir/comptoir", IlEtagereX, y, IlEtagereW, IlEtagereH, "Étagère", true));
            // ce qui se pose dessus : le carnet, puis les objets
            var items = new List<string> { null };   // null : le carnet
            items.AddRange(s.Objects);
            const int parPlanche = 4;
            float step = IlEtagereW / parPlanche;
            for (int i = 0; i < items.Count && i < parPlanche * IlEtagereY.Length; i++)
            {
                float y = IlEtagereY[i / parPlanche], x = IlEtagereX + (i % parPlanche) * step;
                if (items[i] == null) { IlCarnetSur(room, x + 4, y); continue; }
                IlObjetSur(room, items[i], x + (step - IlEtagereObjet) / 2, y - IlEtagereObjet + 4);
            }
        }

        // Le carnet, debout sur la planche (un petit registre fermé).
        void IlCarnetSur(Transform room, float x, float yPlanche)
        {
            const float w = 48, h = 60;
            var node = UIKit.Place(UIKit.Node("Carnet", room), x, yPlanche - h + 4, w, h);
            Glisser(node);
            UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(node, "Dessin", 0, 0, w, h, new Rect(0, 0, w, h));
            g.raycastTarget = false;
            FrPill(g, 4, 2, w - 6, h - 4, 4, EraTheme.Hex("#F3E6C8"), EraTheme.Hex("#8A6A3A"), 1.2f);
            FrPill(g, 1, 1, w - 8, h - 4, 4, EraTheme.Hex("#3E2A1A"), Ink, 1.6f);
            g.Box(2, 2, 7, h - 6, EraTheme.Hex("#2A1C10"), Color.clear, 0);
            FrPill(g, 12, 10, w - 24, 22, 3, EraTheme.Hex("#F6EBD2"), EraTheme.Hex("#8A6A3A"), 1f);
            var lab = UIKit.LabelAt(node, "Route", Title, 15, Ink, 12, 10, w - 24, 22, TextAnchor.MiddleCenter);
            lab.raycastTarget = false;
            var hv = Hover.On(node);
            hv.scale = 1.1f;
            hv.offset = new Vector2(0, 4);
            hv.onClick = OpenRoadSheet;
            hv.tip = Tip(node, "La feuille de route", w / 2, -4, Ink, true).gameObject;
        }

        // Un objet acheté, posé sur la planche (comme sur l'ancienne étagère : un clic l'arme, ou dit ce qu'il fait).
        void IlObjetSur(Transform room, string key, float x, float y)
        {
            var o = Boutique.Info(s, key);
            if (o == null) return;
            float d = IlEtagereObjet;
            var rt = UIKit.Place(UIKit.Node("Objet " + o.nom, room), x, y, d, d);
            Glisser(rt);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var a = MelissaArt.Illustre("objets/" + o.fichier);
            if (a != null) DrawAt(rt, a, Fit(a, 0, 0, d, d, 0.5f, 1f), "Dessin");
            else
            {
                UIKit.Stretch(UIKit.Rect(rt, "Bord", Ink).rectTransform);
                UIKit.Stretch(UIKit.Rect(rt, "Étiquette", EraTheme.Hex("#EDE1C4")).rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
                var t = UIKit.LabelAt(rt, o.nom, Hand, 14, Ink, 2, 0, d - 4, d, TextAnchor.MiddleCenter, HandStyle);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 8; t.resizeTextMaxSize = 14;
            }
            bool used = o.parJour && !s.ObjectReady(key);
            if (armedObject == key)
            {
                var ring = UIKit.Shape(rt, "Choisi", -4, -4, d + 8, d + 8, new Rect(0, 0, d + 8, d + 8));
                ring.Box(1.5f, 1.5f, d + 5, d + 5, Color.clear, Reglages.CadreVehicule, 3);
                ring.raycastTarget = false;
            }
            var hv = Hover.On(rt);
            hv.scale = 1.12f;
            hv.offset = new Vector2(0, 4);
            hv.toFront = true;
            hv.tip = Tip(rt, o.nom + (used ? " (déjà servi aujourd’hui)" : ""), d / 2, -6, Ink, true).gameObject;
            if (used) rt.gameObject.AddComponent<CanvasGroup>().alpha = 0.4f;
            else if (o.parJour && key != Objet.Piece) hv.onClick = () => ArmObject(key);
            else hv.onClick = () => { Say(o.nom + " : " + o.texte); RenderMsg(); };
        }

        // ---- 30 nov. (soir, Sophie : « sur la carte d'explication du perso, en bas à droite, l'image dans le rond du perso, barrée
        // comme un sens interdit, avec un hover : Oust, on ne peut pas vous servir ») : sur la lettre du voyageur
        void OustSurLettre(RectTransform letter, Traveler t, float w, float h)
        {
            if (!(Ill && Reglages.DispositionC) || t == null || Choosing || !s.Waiting.Contains(t)) return;   // (le matin, guichet fermé : pas de renvoi)
            const float d = 84;
            var b = UIKit.Place(UIKit.Node("Oust de " + t.Who, letter), w - d - 26, h - d - 22, d, d);
            var g = UIKit.Shape(b, "Rond", 0, 0, d, d, new Rect(0, 0, d, d));
            g.Disc(new Vector2(d / 2, d / 2), d / 2, Color.white, Color.clear, 0);
            g.raycastTarget = true;
            var face = Face(t);
            if (face != null)
            {
                float m = d - 10;
                var fm = UIKit.Place(UIKit.Node("Visage", b), 5, 5, m, m);
                var mg = fm.gameObject.AddComponent<ShapeGraphic>();
                mg.viewBox = new Rect(0, 0, m, m);
                mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                fm.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                MelissaArt.FaceIn(fm, face, m);
                foreach (var gr in fm.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
            }
            // le sens interdit : un anneau rouge et une barre en travers
            var bar = UIKit.Shape(b, "Interdit", 0, 0, d, d, new Rect(0, 0, d, d));
            bar.Ring(new Vector2(d / 2, d / 2), d / 2 - 4, EraTheme.Hex("#C0281F"), 7);
            float r = d / 2 - 8, c = Mathf.Cos(Mathf.PI / 4) * r;
            bar.Line(new Vector2(d / 2 - c, d / 2 - c), new Vector2(d / 2 + c, d / 2 + c), 7, EraTheme.Hex("#C0281F"));
            bar.raycastTarget = false;
            var hv = Hover.On(b);
            hv.scale = 1.1f;
            hv.tip = Tip(b, "Oust, on ne veut pas vous servir.", d / 2, -6, Ink, true).gameObject;
            var tt = t;
            hv.onClick = () => SignOust(tt);
        }

        // ---- 30 nov. (soir, Sophie : « en cliquant sur la montre, on voit les oust du jour pour changer d'avis ; si on clique dessus,
        // ça les remet dans la barre ») : disposition C, la montre ouvre les renvoyés du jour (leurs portraits) ; un clic sur l'un le
        // remet au guichet (WaitingRoom.Unrefuse). Seulement ceux du jour.
        bool montreOuverte;

        void IlMontreOust(Transform room)
        {
            float bw = IlWatch.width, bh = IlWatch.height;
            var btn = UIKit.Node("Montre des renvoyés", room);
            btn.anchorMin = btn.anchorMax = new Vector2(0, 1);
            btn.pivot = new Vector2(0.5f, 0.5f);
            btn.sizeDelta = new Vector2(bw, bh);
            btn.anchoredPosition = new Vector2(IlWatch.x + bw / 2, -(IlWatch.y + bh / 2));
            Illu(btn, "interface/deco/montre", 0, 0, bw, bh, "Montre", false, 0.5f, 1f);
            UIKit.Stretch(UIKit.Rect(btn, "Zone", Color.clear, true).rectTransform);
            int n = s.OustToday.Count;
            var hv = Hover.On(btn);
            hv.scale = 1.08f;
            if (n == 0)
            {
                montreOuverte = false;
                hv.tip = Tip(btn, "Personne n’a été renvoyé aujourd’hui", bw / 2, -4, Ink, true).gameObject;
                return;
            }
            // le nombre de renvoyés du jour, dans une pastille
            const float pd = 26;
            var pas = UIKit.Place(UIKit.Node("Renvoyés du jour", btn), bw - pd, 0, pd, pd);
            var pg = UIKit.Shape(pas, "Rond", 0, 0, pd, pd, new Rect(0, 0, pd, pd));
            pg.Disc(new Vector2(pd / 2, pd / 2), pd / 2 - 1, EraTheme.Hex("#C0281F"), Ink, 1.5f);
            pg.raycastTarget = false;
            UIKit.LabelAt(pas, n.ToString(), Title, 20, Cream, 0, 0, pd, pd, TextAnchor.MiddleCenter).raycastTarget = false;
            hv.tip = Tip(btn, "Revoir les personnes renvoyées", bw / 2, -4, Ink, true).gameObject;
            hv.onClick = () => { montreOuverte = !montreOuverte; RenderAll(); };
            if (!montreOuverte) return;
            // la rangée des portraits, au-dessus de la montre
            const float d = 58, gap = 10, pad = 10;
            float w = pad * 2 + n * d + (n - 1) * gap, h = d + 2 * pad;
            var box = UIKit.Place(UIKit.Node("Liste des renvoyés", room), IlWatch.x, IlWatch.y - h - 10, w, h);
            var g = UIKit.Shape(box, "Papier", 0, 0, w, h, new Rect(0, 0, w, h));
            FrPill(g, 0, 0, w, h, 14, FrPaper, FrBrown, 2.2f);
            g.raycastTarget = true;
            for (int i = 0; i < n; i++)
            {
                var p = s.OustToday[i];
                var dot = UIKit.Place(UIKit.Node("Renvoyé " + p.Who, box), pad + i * (d + gap), pad, d, d);
                var ring = UIKit.Shape(dot, "Rond", 0, 0, d, d, new Rect(0, 0, d, d));
                ring.Disc(new Vector2(d / 2, d / 2), d / 2, Color.white, EraTheme.Hex("#C0281F"), 3f);
                ring.raycastTarget = true;
                var face = Face(p);
                if (face != null)
                {
                    float m = d - 8;
                    var fm = UIKit.Place(UIKit.Node("Visage", dot), 4, 4, m, m);
                    var mg = fm.gameObject.AddComponent<ShapeGraphic>();
                    mg.viewBox = new Rect(0, 0, m, m);
                    mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                    fm.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                    MelissaArt.FaceIn(fm, face, m);
                    foreach (var gr in fm.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                }
                var h2 = Hover.On(dot);
                h2.scale = 1.12f;
                h2.tip = Tip(dot, p.Who + " : le faire revenir", d / 2, -4, Ink, true).gameObject;
                var pp = p;
                h2.onClick = () => { if (Playing) Apply(WaitingRoom.Unrefuse(s, pp)); };
            }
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

        // le nom d'une place : unique (deux Cavaliers dans la main ont chacun les leurs)
        public static string SeatName(Card c, int i) => "Place " + (i + 1) + " de " + c.Name + " #" + c.Uid;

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
                var node = PlaceC(UIKit.Node(SeatName(c, i), rt), px, py, d, d);   // (il grossit depuis son centre)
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
            Glisser(node);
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
            float sw = route == null ? 150 : 190, sh = route == null ? 64 : 84;   // (« pose-moi » : plus petit, il tient dans le billet)
            float cx = TicketW * 0.66f, cy = TicketH * 0.56f;
            // 30 nov. (soir, Sophie : « hors du ticket, il faut le descendre ») : il tourne autour de son centre
            var node = PlaceC(UIKit.Node(route != null ? "Tampon de " + c.Name : "Pose-moi " + c.Name, rt), cx - sw / 2, cy - sh / 2, sw, sh);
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

        const float AideDelai = 1f;   // RÉGLAGE : l'aide des « + » apparaît après tant de secondes de survol
        Route RouteOfCard(Card c) => s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Card == c));

        // Appelé à la fin du rendu de la main (journée, disposition C) : chaque « + » devient une place libre ou un portrait.
        void CourSeatsFill()
        {
            if (!(Ill && Reglages.DispositionC) || s.Phase != Phase.Day || Choosing) return;
            // (30 nov. soir, Sophie : « l'aide ne doit pas être fixe ; sur un survol de +, après une seconde ») : plus de consigne
            // sous la cour ; l'aide est la bulle des « + » (Reglages : AideDelai)
            foreach (var (card, seat, node) in courSeats)
            {
                if (node == null) continue;
                var r = RouteOfCard(card);
                if (r == null)
                {
                    var hz = Hover.On(node);
                    hz.tip = Tip(node, "Glisse d’abord ce billet sur la carte", node.rect.width / 2, -4, Ink, true).gameObject;
                    hz.tipDelay = AideDelai;
                    continue;
                }
                int li = r.Legs.FindIndex(l => l.Card == card);
                // ceux qui roulent sur ce tronçon, autant de fois que leurs places (un groupe prend toutes les siennes)
                var riders = r.Pax.Where(p => RouteBuilder.Stop(r, p) > li).SelectMany(p => Enumerable.Repeat(p, p.Places)).ToList();
                float d = node.rect.width;
                UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
                var hv = Hover.On(node);
                hv.scale = tutoShown == 14 ? 1f : 1.15f;   // (30 nov. soir : pendant la bulle du tutoriel, il ne bouge pas : le cadre jaune reste juste)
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
                string tip = "Clique pour choisir qui monte, ou glisse une fiche ici";
                if (selPax != null)
                {
                    var k = RouteBuilder.CheckPax(s, selPax, r);
                    tip = k.Ok ? selPax.Who + " monte ici" + (k.WrongCity ? " · pas jusqu’à sa ville" : "") : k.Why;
                }
                hv.tip = Tip(node, tip, d / 2, -4, Ink, true).gameObject;
                hv.tipDelay = selPax != null ? 0 : AideDelai;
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
            // 30 nov. (soir, Sophie : « juste les ronds avec les persos, pas leur vie ») : une rangée de portraits
            const float d = 58, gap = 10, pad = 12;
            int n = Mathf.Max(1, people.Count), cols = Mathf.Min(n, 5), rows = (n + cols - 1) / cols;
            float w = pad * 2 + cols * d + (cols - 1) * gap, h = pad * 2 + rows * d + (rows - 1) * gap;
            var c = new Vector3[4];
            from.GetWorldCorners(c);
            var local = (Vector2)hand.InverseTransformPoint(c[1]);
            float top = Mathf.Clamp(hand.rect.yMax - local.y - 10, 100, SH - h - 20);
            var root = UIKit.Stretch(UIKit.Node("Qui monte", hand));
            Pointer.On(UIKit.Rect(root, "Ailleurs", Color.clear, true).gameObject).Click = _ => RenderHand();
            UIKit.Stretch(root.Find("Ailleurs") as RectTransform);
            var box = UIKit.Place(UIKit.Node("Liste qui monte", root), IlHand.x - w - 12, top, w, h);
            var g = UIKit.Shape(box, "Papier", 0, 0, w, h, new Rect(0, 0, w, h));
            FrPill(g, 0, 0, w, h, 14, FrPaper, FrBrown, 2.2f);
            var zone = UIKit.Rect(box, "Zone", Color.clear, true);
            UIKit.Stretch(zone.rectTransform);
            zone.transform.SetAsFirstSibling();
            if (people.Count == 0) UIKit.LabelAt(box, "Personne", Hand, 22, FrBrown, 0, 0, w, h, TextAnchor.MiddleCenter);
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                float x = pad + (i % cols) * (d + gap), y = pad + (i / cols) * (d + gap);
                var dot = UIKit.Place(UIKit.Node("Choix " + p.Who, box), x, y, d, d);
                bool reaches = r.Cities().IndexOf(p.Ville) >= 1;
                var ring = UIKit.Shape(dot, "Rond", 0, 0, d, d, new Rect(0, 0, d, d));
                ring.Disc(new Vector2(d / 2, d / 2), d / 2, Color.white, reaches ? CourVert : CourRouge, 3.5f);
                ring.raycastTarget = true;
                var face = Face(p);
                if (face != null)
                {
                    float m = d - 8;
                    var fm = UIKit.Place(UIKit.Node("Visage", dot), 4, 4, m, m);
                    var mg = fm.gameObject.AddComponent<ShapeGraphic>();
                    mg.viewBox = new Rect(0, 0, m, m);
                    mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                    fm.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                    MelissaArt.FaceIn(fm, face, m);
                    foreach (var gr in fm.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                }
                var inRoute = s.Routes.FirstOrDefault(x2 => x2.Pax.Contains(p));
                var hv = Hover.On(dot);
                hv.scale = 1.12f;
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

    // Un appui maintenu (souris enfoncée, puis relâchée) sur un élément.
    public class Appui : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action down, up;
        public void OnPointerDown(PointerEventData e) { down?.Invoke(); }
        public void OnPointerUp(PointerEventData e) { up?.Invoke(); }
    }
}
