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

        void IlCasierDroite()
        {
            var rows = CasierRows();
            int n = Mathf.Max(1, rows.Count);
            float k = Mathf.Min(CasierKMax, (CasierBas - CasierHaut - CasierEcart * (n - 1)) / (n * TicketH));
            float tw = TicketW * k, th = TicketH * k, talon = tw * CasierTalon;
            ilLisiereC = talon + 14;
            bool full = s.Hand.Count >= s.HandTarget;
            var col = UIKit.Stretch(UIKit.Node("Casier à billets", room));
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var c0 = row.Cards.FirstOrDefault(c => !s.Hand.Contains(c) && !s.IsAway(c)) ?? row.Cards[0];
                float y = CasierHaut + i * (th + CasierEcart), xOut = SW - tw - 12;
                var rail = UIKit.Place(UIKit.Node("Case " + c0.Name, col), xOut, y, tw, th);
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
                var gl = rail.gameObject.AddComponent<CasierGlisse>();
                gl.Init(tw - talon, () => Instant, i);
                if (!can) continue;
                var card = c0;
                Pointer.On(rail.gameObject).Click = _ =>
                {
                    if (!ChoosingNow) return;
                    pickFrom[card] = LocalOf(rail);
                    Apply(Sons.SiOk(DayFlow.TakeInHand(s, card), Son.TicketPrend));
                };
            }
            // sous la cour : combien de billets choisis
            int chosen = s.Hand.Count;
            UIKit.LabelAt(room, "Choisis tes billets dans le casier → " + chosen + " / " + s.HandTarget, Hand, 24, Ink,
                IlHand.x, IlHand.yMax + 4, IlHand.width, 30, TextAnchor.MiddleCenter).raycastTarget = false;
        }

        // La coche d'une case vide (plus de billet libre de ce type), sur le talon.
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
    }

    // Une case du casier à droite : rangée (décalée de « rangee » pixels vers la droite), elle sort quand la souris est dessus, sur
    // le ressort du tiroir des billets. L'état survit aux rendus (par rang), pour qu'un billet choisi ne fasse pas tout rejouer.
    public class CasierGlisse : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        static readonly Dictionary<int, Vector2> etats = new Dictionary<int, Vector2>();   // rang → (x, v)
        RectTransform rt;
        Vector2 basePos;
        float rangee, x, v;
        bool dessus;
        int rang;
        System.Func<bool> instant;

        public void Init(float rangee, System.Func<bool> instant, int rang)
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            this.rangee = rangee; this.instant = instant; this.rang = rang;
            if (etats.TryGetValue(rang, out var e)) { x = e.x; v = e.y; } else { x = rangee; v = 0; }
            Pose();
        }

        public static int ForceSortie = -1;   // pour les captures des tests : ce rang est sorti, comme survolé

        public void OnPointerEnter(PointerEventData e) { dessus = true; if (!(instant?.Invoke() ?? false)) Sons.Jouer(Son.PapierGlisse); }
        public void OnPointerExit(PointerEventData e) { dessus = false; }

        void Update()
        {
            float goal = dessus || rang == ForceSortie ? 0 : rangee;
            if (instant?.Invoke() ?? false) { x = goal; v = 0; }
            else
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 30f);
                float a = Reglages.TiroirRaideur * (goal - x) - Reglages.TiroirAmorti * v;
                v += a * dt;
                x += v * dt;
            }
            etats[rang] = new Vector2(x, v);
            Pose();
        }

        void Pose()
        {
            if (rt == null) return;
            rt.anchoredPosition = basePos + new Vector2(x, 0);
            rt.localEulerAngles = new Vector3(0, 0, Mathf.Clamp(-v * 0.02f, -3f, 3f));
            if (dessus) rt.SetAsLastSibling();
        }
    }
}
