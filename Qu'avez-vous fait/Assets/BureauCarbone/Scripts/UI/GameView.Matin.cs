using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // « Choisir sa main » (28 nov., 1840, maquette piste 5 « le casier cliquable ») : le matin, guichet fermé, le joueur compose
    // sa main. À gauche, le casier à billets (une case par transport) remplace la fenêtre et les pancartes ; à droite, la main
    // se remplit d'un clic sur une case. Les portraits n'arrivent qu'à l'ouverture du guichet ; les bordereaux sont déjà là,
    // et un clic ouvre leur lettre. Les règles : DayFlow.TakeInHand, PutBack, OpenCounter ; les réglages : ReglageMain (Core)
    // et Reglages.MainRegroupee, Reglages.TicketHasardOpacite.
    public partial class GameView
    {
        // le matin, avant l'ouverture du guichet (écran illustré seulement : l'ancien écran compose la main tout seul)
        bool Choosing => s != null && s.Phase == Phase.Day && s.Composing;
        bool ChoosingNow => Choosing && hold.Anim < 0 && !fading && !nightFlow && !boardFx && modal == null;

        // pour les tests : le matin de composition, un clic sur une case du casier, le bouton « Ouvrir le guichet »
        public bool ComposingHand => Choosing;
        public void PickTicket(Card c) { if (ChoosingNow) Apply(Sons.SiOk(DayFlow.TakeInHand(s, c), Son.TicketPrend)); }
        public void PutTicketBack(Card c) { if (ChoosingNow) Apply(Sons.SiOk(DayFlow.PutBack(s, c), Son.TicketRepose)); }
        public void OpenCounterButton() => OpenTheCounter();
        public void CloseTheLetter() { if (letterOpen) CloseLetter(); }

        // d'où vole une carte qu'on vient de prendre (la case du casier), pour RegisterTicket
        readonly Dictionary<Card, Vector2> pickFrom = new Dictionary<Card, Vector2>();

        static readonly Rect IlCasier = new Rect(12, 150, 306, 630);   // devant la fenêtre et les pancartes, sous le ruban « 1840 »
        // 30 nov. (Sophie, 1960 : « le casier un peu trop grand et un peu trop bas ») : sous le ruban, au-dessus de la bande orange
        static readonly Rect IlCasier60 = new Rect(18, 124, 292, 508);
        static readonly Color CasierWood40 = EraTheme.Hex("#7A5532"), CasierCell40 = EraTheme.Hex("#4E3520"), CasierGold = EraTheme.Hex("#F2C14E");
        // 30 nov. (Sophie : « change la couleur du casier ») : en 1960, vert canard (celui du cadre du titre et du carrelage)
        static Color CasierWood => MelissaArt.IlluEpoque == "2020" ? WorldPanel : MelissaArt.Moderne ? EraTheme.Hex("#2E6B5E") : CasierWood40;
        static Color CasierCell => MelissaArt.IlluEpoque == "2020" ? Color.Lerp(WorldPanel, Color.black, 0.28f) : MelissaArt.Moderne ? EraTheme.Hex("#21524A") : CasierCell40;   // 2020 : la couleur du monde

        // Une case du casier : les cartes d'un même transport (ou d'une même action), avec les mêmes améliorations.
        class CasierRow
        {
            public string Key;
            public List<Card> Cards = new List<Card>();
            public int Own, Random, InHand, Away, Free;
        }

        static string CasierKey(Card c) =>
            (c.Kind == CardKind.Transport ? "t:" + c.T.cle : "a:" + c.A.cle) + (c.Mods.Count > 0 ? "+" + string.Join(",", c.Mods.OrderBy(m => m)) : "");

        List<CasierRow> CasierRows()
        {
            var order = s.Era.transports.Select(t => t.cle).ToList();
            return s.Deck.Where(c => c.Playable).GroupBy(CasierKey)
                .Select(g => new CasierRow
                {
                    Key = g.Key, Cards = g.ToList(), Own = g.Count(),
                    Random = g.Count(c => s.AtRandom.Contains(c)),
                    InHand = g.Count(c => s.Hand.Contains(c) && !s.AtRandom.Contains(c)),
                    Away = g.Count(c => s.IsAway(c)),
                    Free = g.Count(c => !s.Hand.Contains(c) && !s.IsAway(c)),
                })
                .OrderBy(r => r.Cards[0].Kind == CardKind.Transport ? 0 : 1)
                .ThenBy(r => r.Cards[0].Kind == CardKind.Transport ? order.IndexOf(r.Cards[0].T.cle) : 0)
                .ThenBy(r => r.Key).ToList();
        }

        // ---- le casier à billets, à gauche

        void IlCasierView()
        {
            if (Reglages.DispositionC) { IlCasierDroite(); return; }   // 30 nov. (soir) : le casier à droite (GameView.DispositionC.cs)
            var r = MelissaArt.Moderne ? IlCasier60 : IlCasier;
            // (30 nov. soir, Gabriel : le casier reste à gauche, même dans la disposition « la cour » ; il passe sur la carte)
            var root = UIKit.Place(UIKit.Node("Casier à billets", room), r.x, r.y, r.width, r.height);
            UIKit.Stretch(UIKit.Rect(root, "Zone", Color.clear, true).rectTransform);
            CasierTiroir(root, r);   // 30 nov. (soir, Gabriel) : il se range contre le bord gauche, comme les tickets (GameView.Tiroir.cs)
            var bg = UIKit.Shape(root, "Bois du casier", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            RoundBox(bg, 2, 2, r.width - 4, r.height - 4, 8, CasierWood, 4);
            bg.raycastTarget = false;

            bool full = s.Hand.Count >= s.HandTarget;
            // 29 nov. (Sophie) : plus de ligne « au hasard · choisis » : les places libres de la main et le nuage de Suie
            // sur les billets imposés le disent déjà
            UIKit.LabelAt(root, "Le casier à billets", Title, 30, Cream, 0, 6, r.width, 34, TextAnchor.MiddleCenter, FontStyle.Normal);

            // les cases : la hauteur s'adapte au nombre de transports
            var rows = CasierRows();
            const float top = 46, bottomBtn = 64, pad = 8, gap = 5;
            float avail = r.height - top - bottomBtn - pad;
            float rh = rows.Count == 0 ? 0 : Mathf.Min(74, (avail - gap * (rows.Count - 1)) / rows.Count);
            for (int i = 0; i < rows.Count; i++)
                CasierCellView(root, rows[i], pad, top + i * (rh + gap), r.width - 2 * pad, rh, !full);

            // en bas : « Ouvrir le guichet », actif seulement quand la main est complète
            float bw = r.width - 2 * pad - 20, bh = 50, by = r.height - bh - 10;
            if (Ill) return;   // 29 nov. (soir, Sophie) : « Ouvrir le guichet » est le bouton du bout du comptoir (IlEndTurn)
            var btn = UIKit.Place(UIKit.Node("Ouvrir le guichet", root), (r.width - bw) / 2, by, bw, bh);
            UIKit.Stretch(UIKit.Rect(btn, "Zone", Color.clear, true).rectTransform);
            var pill = MelissaArt.Illustre("interface/boutons/pastille");
            if (pill != null) UIKit.Stretch(MelissaArt.Image(btn, pill, 0, 0, bw, bh, "Pastille").rectTransform);
            else
            {
                var pg = UIKit.Shape(btn, "Pastille dessinée", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
                RoundBox(pg, 1.5f, 1.5f, bw - 3, bh - 3, bh / 2 - 2, Navy, 3);
            }
            UIKit.LabelAt(btn, "Ouvrir le guichet", Title, 30, Cream, 6, 0, bw - 12, bh, TextAnchor.MiddleCenter, FontStyle.Normal);
            var hb = Hover.On(btn);
            // 29 nov. (soir, Sophie) : on peut ouvrir le guichet avec moins de tickets que la main pleine (au moins un) ; le bouton
            // n'appelle (Beckon) que quand la main est pleine
            if (s.Hand.Count > 0)
            {
                hb.scale = 1.05f;
                hb.offset = new Vector2(0, 3);
                hb.onClick = OpenTheCounter;
                if (full) btn.gameObject.AddComponent<Beckon>();
                else hb.tip = Tip(btn, "Ouvrir avec " + s.Hand.Count + (s.Hand.Count > 1 ? " tickets" : " ticket") + " (la main peut en prendre " + s.HandTarget + ")", bw / 2, -4, Ink, true).gameObject;
            }
            else
            {
                Group(btn.gameObject).alpha = 0.45f;
                hb.tip = Tip(btn, "Choisis au moins un ticket", bw / 2, -4, Ink, true).gameObject;
            }
        }

        void CasierCellView(RectTransform root, CasierRow row, float x, float y, float w, float h, bool canTake)
        {
            var cell = UIKit.Place(UIKit.Node("Case " + row.Cards[0].Name, root), x, y, w, h);
            var g = UIKit.Shape(cell, "Case", 0, 0, w, h, new Rect(0, 0, w, h));
            g.Box(1, 1, w - 2, h - 2, CasierCell, Ink, 2);
            UIKit.Stretch(UIKit.Rect(cell, "Zone", Color.clear, true).rectTransform);

            // l'image du ticket (une seule par transport), réduite
            var c0 = row.Cards.FirstOrDefault(c => !s.Hand.Contains(c) && !s.IsAway(c)) ?? row.Cards[0];
            // 30 nov. (Sophie : « enlève les mots, ne laisse que les billets ; un /2 en bas à droite pour dire combien il y en a »)
            bool mots = Reglages.CasierMots;
            float k = Mathf.Min((h - 8) / TicketH, (mots ? 150f : w - 12) / TicketW), tw = TicketW * k, th = TicketH * k;
            float tx0 = mots ? 5 : (w - tw) / 2;
            var tk = Ticket(cell, c0, tx0 + tw / 2 - TicketW / 2, h / 2 - TicketH / 2, TicketW, TicketH, false, null);
            tk.localScale = Vector3.one * k;   // le ticket se réduit autour de son centre
            foreach (var gr in tk.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;

            // « ×2 libre » en gros ; en petit : possédés, au hasard, en route, en main
            if (!mots)
            {
                // le nombre de billets de ce type encore libres, en bas à droite du billet
                string nb = "/" + row.Free;
                float bw = UIKit.TextWidth(nb, Title, 24) + 14, bh = 28;
                var badge = UIKit.Place(UIKit.Node("Combien " + row.Cards[0].Name, cell), tx0 + tw - bw + 6, h / 2 + th / 2 - bh + 6, bw, bh);
                var bg2 = UIKit.Shape(badge, "Fond", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
                RoundBox(bg2, 1, 1, bw - 2, bh - 2, bh / 2 - 1, Cream, 2);
                bg2.raycastTarget = false;
                UIKit.LabelAt(badge, nb, Title, 24, Ink, 0, 0, bw, bh, TextAnchor.MiddleCenter, FontStyle.Normal).raycastTarget = false;
            }
            float tx = 5 + tw + 8, tww = w - tx - 4;
            if (mots) UIKit.LabelAt(cell, "×" + row.Free + " libre", Title, h >= 60 ? 26 : 22, Cream, tx, 2, tww, h * 0.48f, TextAnchor.LowerLeft, FontStyle.Normal);
            var parts = new List<string>();
            if (row.Random > 0) parts.Add(row.Random + " hasard");
            if (row.Away > 0) parts.Add(row.Away + " en route");
            if (row.InHand > 0) parts.Add(row.InHand + " en main");
            var info = UIKit.LabelAt(cell, "sur " + row.Own + " possédé" + (row.Own > 1 ? "s" : "") + (parts.Count > 0 ? "\n" + string.Join(" · ", parts) : ""),
                Hand, h >= 60 ? 16 : 14, CasierGold, tx, h * 0.48f, tww, h * 0.52f, TextAnchor.UpperLeft, FontStyle.Normal);
            info.lineSpacing = 0.85f;
            if (!mots) info.gameObject.SetActive(false);
            info.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 29 nov. (bloc 5) : une demande choisie : l'étiquette d'arrivée du ticket libre, à la place du détail au crayon
            var pax = LabelPax;
            if (mots && pax != null && row.Free > 0)
            {
                int before = cell.childCount;
                ArrivalNote(cell, tk, c0, pax, null, tx, h * 0.5f, tww - 4, Mathf.Min(32, h * 0.44f), 22);
                if (cell.childCount > before) info.gameObject.SetActive(false);
            }

            // un ticket rentre le matin qui suit l'arrivée de son véhicule : on le dit au survol
            var back = row.Cards.Where(s.IsAway).Select(s.BackDay).OrderBy(d => d).ToList();
            string tip = back.Count > 0 ? "En route : revient " + string.Join(", ", back.Distinct().Select(d => s.Era.Weekday(d) + " matin")) : null;

            bool can = canTake && row.Free > 0;
            var hv = Hover.On(cell);
            // 30 nov. (Sophie : « enlever le hover sur les tickets ») : plus de bulle au survol (Reglages.BulleCasier)
            if (Reglages.BulleCasier) { if (tip != null) hv.tip = Tip(cell, tip, w / 2, -4, Ink, true).gameObject; else if (Ill) hv.tip = CasierTip(cell, c0, w); }
            else if (Ill && Reglages.LegendeBillet && c0.Kind == CardKind.Transport) hv.tip = LegendTip(cell, false, 1f);   // 30 nov. : ce que disent les symboles   // 29 nov. (bloc 4) : le ticket en mots
            if (!can) { Group(cell.gameObject).alpha = 0.45f; return; }
            hv.scale = 1.03f;
            hv.offset = new Vector2(4, 0);
            var card = c0;
            hv.onClick = () =>
            {
                if (!ChoosingNow) return;
                pickFrom[card] = LocalOf(cell) + new Vector2(-w / 2 + 5 + tw / 2, 0);
                Apply(Sons.SiOk(DayFlow.TakeInHand(s, card), Son.TicketPrend));
            };
        }

        void OpenTheCounter()
        {
            if (!ChoosingNow) return;
            selPax = null; hoverPax = null;
            if (letterOpen) CloseLetter();
            Apply(Sons.SiOk(DayFlow.OpenCounter(s), Son.GuichetOuvre));
            CasierTiroirC.Reset();   // (disposition C) le lendemain matin, le casier repart rangé
        }

        // Le guichet fermé : un écriteau sur le mur du hall, à la place des voyageurs.
        void IlClosedSign()
        {
            // 30 nov. (1960 : « un peu trop bas ») : juste sous la bande orange, au-dessus des bordereaux
            float w = 430, h = 54, x = IlWall.center.x - w / 2, y = MelissaArt.Moderne ? 684 : IlWall.y + 70;
            var sign = PlaceC(UIKit.Node("Guichet fermé", room), x, y, w, h);
            sign.localEulerAngles = new Vector3(0, 0, 2);
            var g = UIKit.Stretch(UIKit.Node("Écriteau", sign)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h);
            g.Box(1.5f, 1.5f, w - 3, h - 3, Cream, WoodDark, 3);
            g.raycastTarget = false;
            UIKit.LabelAt(sign, "Guichet fermé · on prépare la journée", Title, 30, Ink, 8, 0, w - 16, h, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        // ---- la main en composition, dans la colonne des tickets

        void IlComposeHand()
        {
            int target = s.HandTarget;
            bool grouped = Reglages.MainRegroupee;
            // ce qui s'affiche, de haut en bas : les cartes au hasard, puis les cartes choisies, puis les places libres
            var cards = s.Hand.Where(c => s.AtRandom.Contains(c)).Concat(s.Hand.Where(c => !s.AtRandom.Contains(c))).ToList();
            var entries = grouped
                ? cards.GroupBy(CasierKey).Select(gr => gr.ToList()).ToList()
                : cards.Select(c => new List<Card> { c }).ToList();
            int empties = Mathf.Max(0, target - cards.Count);
            int n = Mathf.Max(1, entries.Count + empties);
            float gap = IlTicketGap, kMax = IlHand.width / TicketW;
            float k = Mathf.Min(kMax, (HandBottom - HandY - gap * (n - 1)) / (n * TicketH));
            float th2 = TicketH * k, tw2 = TicketW * k, cx = HandX + tw2 / 2;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var c = e[0];
                int rnd = e.Count(x => s.AtRandom.Contains(x)), chosen = e.Count - rnd;
                float cy = HandY + i * (th2 + gap) + th2 / 2;
                var rt = Ticket(hand, c, cx - TicketW / 2, cy - TicketH / 2, TicketW, TicketH, false, null);
                rt.localScale = Vector3.one * k;
                TicketFrame(rt, k);
                if (chosen == 0) DimTicket(rt, Reglages.TicketHasardOpacite);   // tiré au hasard : un peu grisé
                ArrivalOnTicket(rt, c);   // 29 nov. (bloc 5) : une fiche cliquée : « arrive mercredi »
                // 29 nov. (bloc 3) : un ticket imposé par la Suie porte le grand nuage (plus d'étiquette « au hasard »)
                if (rnd > 0) SuieStamp(rt);
                if (chosen > 0) HandTag(rt, "− reposer", true);
                if (chosen > 0 && Reglages.DispositionC) ChoisiCoche(rt);   // 30 nov. (soir, Sophie) : une petite coche « choisi »
                if (e.Count > 1) CountBadge(rt, e.Count);
                foreach (var x in e) RegisterTicket(x, rt);
                var tipText = Reglages.BulleBillet ? TicketTip(rt, c, k, rnd > 0) : null;   // 29 nov. (soir) : plus de bulle
                if (chosen == 0)
                {
                    var rh = Hover.On(rt);
                    rh.toFront = true;   // 30 nov. : le billet survolé passe devant
                    rh.tip = tipText;
                    // 28 nov. (soir) : la pièce porte-bonheur, une fois par matin : ce ticket repart, un autre est tiré
                    if (s.ObjectReady(Objet.Piece))
                    {
                        HandTag(rt, "pièce : relancer", true);
                        rh.offset = new Vector2(-10, 0);
                        rh.scale = 1.04f;
                        rh.onClick = () => { if (ChoosingNow) Apply(Boutique.Reroll(s, c)); };
                    }
                    continue;
                }
                var hv = Hover.On(rt);
                hv.tip = tipText;
                hv.toFront = true;
                hv.offset = new Vector2(-10, 0);
                hv.scale = 1.04f;
                var back = e.Last(x => !s.AtRandom.Contains(x));
                hv.onClick = () => { if (ChoosingNow) Apply(Sons.SiOk(DayFlow.PutBack(s, back), Son.TicketRepose)); };
            }
            // 30 nov. (soir, Gabriel) : plus de cases « place libre » en pointillés (Reglages.PlacesLibres)
            for (int j = 0; j < empties && (Reglages.PlacesLibres || Reglages.DispositionC); j++)   // (disposition C : les places vides, en pointillé)
            {
                int i = entries.Count + j;
                float y = HandY + i * (th2 + gap);
                var place = UIKit.Place(UIKit.Node("Place libre", hand), HandX, y, tw2, th2);
                var g = UIKit.Stretch(UIKit.Node("Pointillés", place)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, tw2, th2);
                var pts = new[] { new Vector2(3, 3), new Vector2(tw2 - 3, 3), new Vector2(tw2 - 3, th2 - 3), new Vector2(3, th2 - 3) };
                // 30 nov. (1960) : sur le mur crème, les pointillés et le mot à l'encre brune (en crème, ils ne se voyaient pas)
                var slotInk = MelissaArt.Moderne ? EraTheme.Hex("#8A6A4A") : Cream;
                g.Polyline(pts, 3, slotInk, 10, 7, true);
                g.raycastTarget = false;
                UIKit.LabelAt(place, "place libre", Hand, 28, slotInk, 0, 0, tw2, th2, TextAnchor.MiddleCenter, FontStyle.Normal);
            }
        }

        // Une étiquette sur un ticket de la main : « au hasard » (en bas à droite, sombre) ou « − reposer » (en haut à gauche, papier).
        void HandTag(RectTransform ticket, string text, bool putBack)
        {
            const int size = 30;
            float w = 18 * text.Length + 20, h = 42;
            var tag = UIKit.Node("Étiquette " + text, ticket);
            tag.anchorMin = tag.anchorMax = new Vector2(0, 1);
            tag.pivot = new Vector2(0, 1);
            tag.sizeDelta = new Vector2(w, h);
            // 29 nov. : « − reposer » à cheval sur le bord du haut, pour ne pas cacher les silhouettes des places
            tag.anchoredPosition = !putBack ? new Vector2(TicketW - w - 14, -(TicketH - h - 10)) : text.StartsWith("−") ? new Vector2(14, h * 0.5f) : new Vector2(14, -10);
            var g = UIKit.Stretch(UIKit.Node("Fond", tag)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h);
            g.Box(1, 1, w - 2, h - 2, putBack ? Cream : EraTheme.Hex("#3A3532"), putBack ? WoodDark : Color.clear, putBack ? 3 : 0);
            g.raycastTarget = false;
            UIKit.LabelAt(tag, text, Hand, size, putBack ? Ink : Cream, 0, 0, w, h, TextAnchor.MiddleCenter, FontStyle.Normal).raycastTarget = false;
        }

        // Le badge « ×2 » d'un ticket regroupé (réglage MainRegroupee).
        void CountBadge(RectTransform ticket, int n)
        {
            const float d = 64;
            var b = UIKit.Node("Badge ×" + n, ticket);
            b.anchorMin = b.anchorMax = new Vector2(0, 1);
            b.pivot = new Vector2(0.5f, 0.5f);
            b.sizeDelta = new Vector2(d, d);
            b.anchoredPosition = new Vector2(TicketW - d / 2 - 12, -d / 2 - 8);
            var g = UIKit.Stretch(UIKit.Node("Rond", b)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            g.Disc(new Vector2(d / 2, d / 2), d / 2 - 2, EraTheme.Hex("#E8C547"), WoodDark, 4);
            g.raycastTarget = false;
            UIKit.LabelAt(b, "×" + n, Title, 40, Ink, 0, 0, d, d, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        // Le petit signe « il y a plus à lire » sur l'enveloppe d'une lettre pas encore lue : un « + » dans un rond.
        static void EnvelopePlus(RectTransform env)
        {
            const float d = 18;
            var p = UIKit.Node("Plus à lire", env);
            p.anchorMin = p.anchorMax = new Vector2(1, 1);
            p.pivot = new Vector2(0.5f, 0.5f);
            p.sizeDelta = new Vector2(d, d);
            p.anchoredPosition = new Vector2(-2, -2);
            var g = UIKit.Stretch(UIKit.Node("Rond", p)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            g.Disc(new Vector2(d / 2, d / 2), d / 2 - 1, DueRed, Color.clear, 0);
            g.Line(new Vector2(5, d / 2), new Vector2(d - 5, d / 2), 2.2f, Color.white);
            g.Line(new Vector2(d / 2, 5), new Vector2(d / 2, d - 5), 2.2f, Color.white);
            g.raycastTarget = false;
        }
    }
}
