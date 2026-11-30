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
