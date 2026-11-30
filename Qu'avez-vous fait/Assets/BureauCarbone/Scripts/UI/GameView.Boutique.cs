using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 28 nov. (soir), « 1840 : le lundi, le vendredi et l'argent » : les écrans (les règles sont dans Core/Boutique.cs).
    //  - Le lundi : le bureau vu de près (interface/lundi/fond_lundi.png) ; les 2 objets et la ligne de la semaine, chacun sur une
    //    fiche avec son prix et son effet ; « Ouvrir la semaine ».
    //  - Le vendredi : l'établi de l'atelier (interface/vendredi/etabli.png) ; la carte spéciale, l'amélioration, le ramoneur ;
    //    après l'achat d'une amélioration, les tickets à améliorer ; « Fermer l'atelier ».
    //  - Les objets achetés sont posés sur une étagère, sous la fenêtre (IlShelf) ; ceux « une fois par jour » se cliquent.
    // Une image qui manque : une étiquette avec le nom (rien ne plante).
    public partial class GameView
    {
        static readonly Rect IlShelf = new Rect(20, 458, 296, 74);   // l'étagère des objets, entre la fenêtre et « Revenez demain »
        string armedObject;      // un objet « une fois par jour » cliqué : il attend un ticket de la main
        Card swapFrom;           // Indicateur des horaires : le ticket de la main à échanger (le casier s'ouvre en petit)
        bool weekOpening;

        bool ShopDue => s != null && Boutique.On(s) && (s.Phase == Phase.Monday || s.Phase == Phase.Deck);

        // ---------------------------------------------------------------- l'écran du lundi et du vendredi

        void ShopScreen()
        {
            UIKit.Clear(toastLayer);
            bool monday = s.Phase == Phase.Monday;
            var root = UIKit.Place(UIKit.Node(monday ? "Le lundi" : "Le vendredi", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            // le fond : le bureau vu de près, ou l'établi ; sinon un drap de feutre vert, ou du bois
            UIKit.Place(UIKit.Rect(root, "Fond", monday ? EraTheme.Hex("#35523D") : EraTheme.Hex("#5B3B22"), true).rectTransform, -20, -20, SW + 40, SH + 40);
            var bg = MelissaArt.Illustre(monday ? "interface/lundi/fond_lundi" : "interface/vendredi/etabli");
            if (bg != null) DrawAt(root, bg, new Rect(0, 0, SW, SH), "Dessin du fond");
            else UIKit.LabelAt(root, monday ? "interface/lundi/fond_lundi.png" : "interface/vendredi/etabli.png", Ui, 11, new Color(1, 1, 1, 0.45f), 8, SH - 18, 400, 16);
            // 29 nov. (soir, Sophie : « lundi : trop de texte ») : plus de date en petit au-dessus du titre
            EveningChoiceView.Header(root, "", monday ? "Lundi · le monde change" : "Vendredi · l’agence change");

            // la caisse, en haut à droite
            var cash = UIKit.Place(UIKit.Node("Caisse", root), SW - 330, 96, 280, 70);
            UIKit.Stretch(UIKit.Rect(cash, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(cash, "Papier", Cream).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            var coins = MelissaArt.Illustre("interface/icones/pieces");
            if (coins != null) DrawAt(cash, coins, Fit(coins, 12, 8, 54, 54), "Pièces");
            UIKit.LabelAt(cash, "Caisse : " + s.Money + " F", Title, 40, Ink, 70, 0, 200, 70, TextAnchor.MiddleLeft);

            // ce que la fougère et la balance ont fait ce vendredi
            var news = s.Night.Where(l => l.StartsWith("La fougère") || l.StartsWith("La balance")).ToList();
            if (news.Count > 0) UIKit.LabelAt(root, string.Join("   ", news), Hand, 28, Cream, 60, 228, SW - 120, 34, TextAnchor.MiddleCenter, FontStyle.Bold);

            // les propositions, côte à côte
            var props = s.Proposals.ToList();
            const float cw = 400, ch = 470, gap = 44, cy = 268;
            float x0 = (SW - (props.Count * cw + (props.Count - 1) * gap)) / 2;
            for (int i = 0; i < props.Count; i++) ShopCard(root, props[i], x0 + i * (cw + gap), cy, cw, ch);

            // après l'achat d'une amélioration : choisir le ticket
            if (s.PendingUpgrade != null) UpgradePicker(root);

            // en bas : le deck, la sortie
            UIKit.Place(UIKit.Rect(root, "Bande", new Color(0, 0, 0, 0.55f)).rectTransform, -20, 772, SW + 40, 160);
            EveningChoiceView.DeckButton(root, s.Deck.Count, OpenDeck);
            if (s.Purchases.Count > 0 && !Ill)   // 29 nov. (soir) : plus de ligne « Au registre » en 1840 illustré
                UIKit.LabelAt(root, "Au registre : " + string.Join(" · ", s.Purchases.Skip(System.Math.Max(0, s.Purchases.Count - 4)).Select(p => p.name + " −" + p.price + " F")),
                    Hand, 24, Cream, 210, 790, 1060, 66, TextAnchor.MiddleLeft, FontStyle.Bold);
            string exit = monday ? "Ouvrir la semaine" : s.NextOpenDay(s.Day) > 0 ? "Fermer l’atelier" : "Fin de l’époque";
            var go = EveningChoiceView.LightButton(root, exit, 1290, 790, true, () =>
            {
                if (s.PendingUpgrade != null) { Say("Choisis d’abord le ticket à améliorer.", true); RenderMsg(); return; }
                if (monday) OpenWeek(); else GoToBed();
            }, 260, 30);
            go.name = "Bouton " + exit;
        }

        // Une fiche : le dessin, le nom, le prix, l'effet, « Acheter ».
        void ShopCard(RectTransform root, Proposal p, float x, float y, float w, float h)
        {
            var card = UIKit.Place(UIKit.Node("Proposition " + p.Name, root), x, y, w, h);
            UIKit.Stretch(UIKit.Rect(card, "Ombre", new Color(0, 0, 0, 0.35f)).rectTransform, 6, 10, -6, -10);
            UIKit.Stretch(UIKit.Rect(card, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(card, "Papier", Cream).rectTransform, 3, 3, 3, 3);
            var pic = new Rect(24, 22, w - 48, 200);
            switch (p.Kind)
            {
                case Proposal.Objet: ArtOrLabel(card, "objets/" + p.Obj.fichier, pic, p.Name); break;
                case Proposal.Ligne: MiniMap(card, p.Edge, pic); break;
                case Proposal.Speciale:
                {
                    float k = Mathf.Min(pic.width / TicketW, pic.height / TicketH);
                    var t = Ticket(card, p.Card, pic.center.x - TicketW / 2, pic.center.y - TicketH / 2, TicketW, TicketH, false, null);
                    t.localScale = Vector3.one * k;
                    foreach (var g in t.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    break;
                }
                case Proposal.Amelioration: ArtOrLabel(card, "interface/macarons/" + p.Up.macaron, pic, p.Name); break;
                default: ArtOrLabel(card, MelissaArt.Illustre("interface/vendredi/ramoneur") != null ? "interface/vendredi/ramoneur" : "interface/icones/suie", pic, "Le ramoneur"); break;   // 29 nov. (soir) : le dessin du ramoneur
            }
            UIKit.LabelAt(card, p.Name, Title, 38, Ink, 16, 228, w - 32, 46, TextAnchor.MiddleCenter);
            // 29 nov. (soir, Sophie : « lundi : trop de texte ») : une ligne dit seulement son terrain et sa longueur
            string say = p.Kind == Proposal.Ligne ? Cap(p.Text.Replace(" Elle s’ouvre tout de suite.", "")) : p.Text;
            var tx = UIKit.LabelAt(card, say, Hand, 27, Ink, 22, 276, w - 44, 104, TextAnchor.UpperCenter, HandStyle);
            tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 16; tx.resizeTextMaxSize = 27;
            // le prix, sur une étiquette penchée
            var tag = UIKit.Place(UIKit.Node("Prix", card), w - 104, -12, 96, 48);
            tag.localEulerAngles = new Vector3(0, 0, -6);
            UIKit.Stretch(UIKit.Rect(tag, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(tag, "Étiquette", EraTheme.Hex("#F2D98C")).rectTransform, 2, 2, 2, 2);
            UIKit.LabelAt(tag, p.Price + " F", Title, 34, DueRed, 0, 0, 96, 48, TextAnchor.MiddleCenter);

            // le bouton
            var b = UIKit.Place(UIKit.Node(p.Sold ? "Acheté" : "Acheter " + p.Name, card), 40, h - 78, w - 80, 56);
            bool canPay = s.Money >= p.Price, can = !p.Sold && canPay && s.PendingUpgrade == null
                && !(p.Kind == Proposal.Ramoneur && s.SuieCount == 0);
            UIKit.Stretch(UIKit.Rect(b, "Bord", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(b, "Fond", p.Sold ? EraTheme.Hex("#3E6B45") : EraTheme.Hex("#2F2A24")).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            string label = p.Sold ? "Acheté" : p.Kind == Proposal.Ramoneur && s.SuieCount == 0 ? "Pas de Suie" : "Acheter";
            UIKit.LabelAt(b, label, Title, 34, Cream, 0, 0, w - 80, 56, TextAnchor.MiddleCenter);
            var hv = Hover.On(b);
            hv.scale = can ? 1.04f : 1f;
            if (can) hv.onClick = () => Apply(Sons.SiOk(Boutique.Buy(s, p), Son.Piece));
            else if (!p.Sold)
            {
                b.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                if (!canPay) hv.tip = Tip(b, "il manque " + (p.Price - s.Money) + " F", (w - 80) / 2, -4, Ink, true).gameObject;
            }
            if (p.Sold) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.8f;
        }

        // Le dessin, ou (tant qu'il manque) une étiquette avec le nom.
        void ArtOrLabel(RectTransform parent, string path, Rect r, string name)
        {
            var a = MelissaArt.Illustre(path);
            if (a != null) { DrawAt(parent, a, Fit(a, r.x, r.y, r.width, r.height), name); return; }
            var box = UIKit.Place(UIKit.Node(name + " (dessin à venir)", parent), r.x + 20, r.y + 30, r.width - 40, r.height - 60);
            UIKit.Stretch(UIKit.Rect(box, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(box, "Étiquette", EraTheme.Hex("#EDE1C4")).rectTransform, 2, 2, 2, 2);
            var t = UIKit.LabelAt(box, name, Title, 36, Ink, 8, 0, r.width - 56, r.height - 60, TextAnchor.MiddleCenter);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 36;
            UIKit.LabelAt(box, path + ".png", Ui, 10, new Color(0, 0, 0, 0.4f), 6, r.height - 78, r.width - 52, 14, TextAnchor.MiddleLeft);
        }

        // La carte en petit : les villes, les lignes ouvertes, et la nouvelle ligne en pointillé rouge.
        void MiniMap(RectTransform parent, TronconData edge, Rect r)
        {
            var era = s.Era;
            var pts = era.villes.Select(v => new Vector2(v.x, v.y)).ToList();
            float minX = pts.Min(p => p.x), maxX = pts.Max(p => p.x), minY = pts.Min(p => p.y), maxY = pts.Max(p => p.y);
            float k = Mathf.Min((r.width - 40) / Mathf.Max(1, maxX - minX), (r.height - 30) / Mathf.Max(1, maxY - minY));
            Vector2 P(string city) { var c = MapView.City(era, city); return new Vector2(20 + (c.x - minX) * k, 15 + (c.y - minY) * k); }
            var g = UIKit.Shape(parent, "Carte en petit", r.x, r.y, r.width, r.height, new Rect(0, 0, r.width, r.height));
            g.Box(0, 0, r.width, r.height, EraTheme.Hex("#E6DDBF"), Ink, 2);
            foreach (var e in era.troncons.Where(e => s.EdgeOpen(e) && e != edge))
                g.Line(P(e.a), P(e.b), 2, e.type == "sea" ? EraTheme.Hex("#5B8DB8") : e.type == "rail" ? EraTheme.Hex("#9A4A3A") : EraTheme.Hex("#6E8F4E"));
            g.Polyline(new[] { P(edge.a), P(edge.b) }, 5, DueRed, 10, 6);
            foreach (var v in era.villes)
            {
                var c = P(v.cle);
                bool on = edge.Touche(v.cle);
                g.Circle(c, on ? 7 : 4.5f, on ? DueRed : Ink);
                if (on) UIKit.LabelAt(parent, v.nom, Hand, 22, Ink, r.x + c.x - 70, r.y + c.y + 6, 140, 26, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        // L'amélioration achetée : un clic sur le ticket qui la reçoit (un seul exemplaire ; un ticket déjà amélioré n'est pas proposé).
        void UpgradePicker(RectTransform root)
        {
            var u = s.PendingUpgrade;
            var cards = Boutique.Upgradable(s, u).GroupBy(c => c.T.cle).Select(g => g.First()).ToList();
            var panel = UIKit.Place(UIKit.Node("Choisir le ticket", root), 60, 254, SW - 120, 500);
            UIKit.Stretch(UIKit.Rect(panel, "Voile", new Color(0.08f, 0.06f, 0.04f, 0.92f), true).rectTransform);
            UIKit.LabelAt(panel, u.nom + " : clique le ticket qui la reçoit (un seul exemplaire)", Title, 40, Cream, 0, 16, SW - 120, 50, TextAnchor.MiddleCenter);
            const float k = 0.62f;
            float tw = TicketW * k, th = TicketH * k, gapX = 26;
            int cols = Mathf.Max(1, Mathf.Min(cards.Count, 4));
            float x0 = (SW - 120 - (cols * tw + (cols - 1) * gapX)) / 2;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                float cx = x0 + (i % cols) * (tw + gapX) + tw / 2, cy = 96 + (i / cols) * (th + 30) + th / 2;
                var t = Ticket(panel, c, cx - TicketW / 2, cy - TicketH / 2, TicketW, TicketH, false, null);
                var hv = Hover.On(t);
                hv.baseScale = k;
                t.localScale = Vector3.one * k;
                hv.scale = 1.08f;
                hv.onClick = () => Apply(Sons.SiOk(Boutique.Improve(s, c), Son.Amelioration));
            }
        }

        // « Ouvrir la semaine » : un fondu, puis le premier matin.
        void OpenWeek()
        {
            if (weekOpening || s.Phase != Phase.Monday) return;
            if (Instant) { Boutique.OpenWeek(s); RenderAll(); return; }
            weekOpening = true;
            ctl.StartCoroutine(OpenWeekFlow());
        }

        // 29 nov. (Sophie) : le rideau de fer baissé revient sur l'écran du lundi, puis se lève sur le premier matin.
        IEnumerator OpenWeekFlow()
        {
            fading = true;
            yield return ShutterFade(0f, 1f, 0.35f);
            Boutique.OpenWeek(s);
            Say(null);
            weekOpening = false;
            RenderAll();
            shutter.SetAsLastSibling();
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) yield return null;
            yield return ShutterUp();
            Toast(Cap(s.Era.Date(s.Day)) + LinesNote(), 1.4f);
        }

        // Pour les tests et les captures.
        public bool MondayScreen => s != null && s.Phase == Phase.Monday;
        public void OpenWeekButton() { if (s != null && s.Phase == Phase.Monday) { Boutique.OpenWeek(s); RenderAll(); } }
        public void SkipWeekScreen() { if (s != null) { weekSeen = s.Day; RenderOverlay(); } }

        // ---------------------------------------------------------------- l'étagère des objets (écran de jeu)

        void IlShelfView()
        {
            if (s.Objects.Count == 0) return;
            var shelf = UIKit.Place(UIKit.Node("Étagère des objets", room), IlShelf.x, IlShelf.y, IlShelf.width, IlShelf.height);
            var g = UIKit.Shape(shelf, "Planche", 0, IlShelf.height - 12, IlShelf.width, 12, new Rect(0, 0, IlShelf.width, 12));
            g.Box(0, 0, IlShelf.width, 12, EraTheme.Hex("#7A4E2A"), WoodDark, 2);
            float d = 44, step = (IlShelf.width - 8) / 6f;
            for (int i = 0; i < s.Objects.Count && i < 6; i++)
            {
                var key = s.Objects[i];
                var o = Boutique.Info(s, key);
                if (o == null) continue;
                var rt = UIKit.Place(UIKit.Node("Objet " + o.nom, shelf), 4 + i * step + (step - d) / 2, IlShelf.height - 12 - d - 2, d, d);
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
        }

        void ArmObject(string key)
        {
            if (!Playing) return;
            armedObject = armedObject == key ? null : key;
            selCard = null; hold.Card = null; armed = null;
            var o = Boutique.Info(s, key);
            Say(armedObject == null ? null : key == Objet.Indicateur ? o.nom + " : clique le ticket de ta main à échanger."
                : o.nom + " : clique un ticket de ta main" + (key == Objet.Chronometre ? " qui ne fume pas." : "."));
            RenderAll();
        }

        // Un clic sur un ticket de la main pendant qu'un objet attend : l'objet sert. Vrai si le clic est pris.
        bool UseArmedObject(Card c)
        {
            if (armedObject == null) return false;
            var key = armedObject;
            armedObject = null;
            if (key == Objet.Indicateur)
            {
                if (s.CardUsed(c)) { Say(c.Name + " est déjà posé : choisis un ticket de la main.", true); RenderAll(); return true; }
                swapFrom = c;
                Say(null);
                RenderAll();
                return true;
            }
            Apply(Boutique.UseOnTicket(s, key, c));
            return true;
        }

        // Indicateur des horaires : le casier en petit, un clic sur le ticket qui entre dans la main.
        void SwapPicker()
        {
            var veil = UIKit.Rect(overlay, "Voile", new Color(0, 0, 0, 0.55f), true);
            UIKit.Stretch(veil.rectTransform);
            var root = UIKit.Place(UIKit.Node("Indicateur des horaires", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            var avail = s.Available.Where(c => c.Kind == CardKind.Transport || c.Kind == CardKind.Action).GroupBy(CasierKey).Select(g => g.First()).ToList();
            UIKit.LabelAt(root, swapFrom.Name + " retourne au casier : quel ticket prend sa place ?", Title, 40, Cream, 0, 120, SW, 50, TextAnchor.MiddleCenter);
            const float k = 0.5f;
            float tw = TicketW * k, th = TicketH * k, gap = 20;
            int cols = Mathf.Max(1, Mathf.Min(avail.Count, 5));
            float x0 = (SW - (cols * tw + (cols - 1) * gap)) / 2;
            for (int i = 0; i < avail.Count; i++)
            {
                var c = avail[i];
                float cx = x0 + (i % cols) * (tw + gap) + tw / 2, cy = 200 + (i / cols) * (th + 24) + th / 2;
                var t = Ticket(root, c, cx - TicketW / 2, cy - TicketH / 2, TicketW, TicketH, false, null);
                var hv = Hover.On(t);
                hv.baseScale = k;
                t.localScale = Vector3.one * k;
                hv.scale = 1.1f;
                var from = swapFrom;
                hv.onClick = () => { swapFrom = null; Apply(Boutique.Swap(s, from, c)); };
            }
            if (avail.Count == 0) UIKit.LabelAt(root, "Le casier est vide.", Hand, 32, Cream, 0, 260, SW, 40, TextAnchor.MiddleCenter);
            EveningChoiceView.LightButton(root, "Annuler", SW / 2 - 90, 760, false, () => { swapFrom = null; RenderAll(); }, 180, 30);
        }

        // ---------------------------------------------------------------- « Embarquer les passagers » (29 nov.)

        // Un clic fait monter chaque voyageur qui n'a qu'un seul trajet possible jusqu'à sa ville, à l'heure
        // (RouteBuilder.BoardObvious). 29 nov. (Sophie) : c'est la montre à gousset du comptoir, sans texte ; elle bat doucement
        // quand quelqu'un peut monter ; au survol, ce qu'elle fait et combien monteront.
        bool BoardWatch => s != null && s.Phase == Phase.Day && s.Routes.Count > 0;

        void IlBoardAllButton()
        {
            if (!BoardWatch) return;
            int n = RouteBuilder.ObviousBoardings(s).Count;
            float bw = IlWatch.width, bh = IlWatch.height;
            var btn = UIKit.Node("Embarquer les passagers", room);
            btn.anchorMin = btn.anchorMax = new Vector2(0, 1);
            btn.pivot = new Vector2(0.5f, 0.5f);   // elle bat autour de son centre
            btn.sizeDelta = new Vector2(bw, bh);
            btn.anchoredPosition = new Vector2(IlWatch.x + bw / 2, -(IlWatch.y + bh / 2));
            Illu(btn, "interface/deco/montre", 0, 0, bw, bh, "Montre", false, 0.5f, 1f);
            UIKit.Stretch(UIKit.Rect(btn, "Zone", Color.clear, true).rectTransform);
            var hv = Hover.On(btn);
            if (n > 0)
            {
                hv.scale = 1.1f;
                btn.gameObject.AddComponent<Beckon>();
                hv.tip = Tip(btn, "Embarquer les passagers : " + n + (n > 1 ? " voyageurs n’ont" : " voyageur n’a") + " qu’un trajet possible", bw / 2, -4, Ink, true).gameObject;
                hv.onClick = () =>
                {
                    if (!Playing) return;
                    int k = RouteBuilder.BoardObvious(s);
                    Apply(Result.Yes(k > 0 ? k + (k > 1 ? " passagers embarqués." : " passager embarqué.") : null));
                };
            }
            else
            {
                hv.tip = Tip(btn, "Embarquer les passagers : personne n’a un seul trajet évident", bw / 2, -4, Ink, true).gameObject;
            }
        }

        // Pour les tests et les captures.
        public void BoardAllButton() { if (Playing) Apply(Result.Yes(RouteBuilder.BoardObvious(s) + " embarqués.")); }

        // ---------------------------------------------------------------- le macaron d'un ticket amélioré

        // Dans le coin du dessin du ticket : interface/macarons/<macaron>.png, sinon une pastille dorée avec le signe.
        void Macaron(RectTransform ticket, Card c, Rect pic)
        {
            if (c.Kind != CardKind.Transport || c.Mods.Count == 0 || s == null) return;
            var up = s.Era.ameliorations.Find(u => u.mod == c.Mods[0]);
            const float d = 58;
            var rt = UIKit.Place(UIKit.Node("Macaron " + (up?.nom ?? c.Mods[0]), ticket), pic.x + 4, pic.y + 4, d, d);
            var a = up != null ? MelissaArt.Illustre("interface/macarons/" + up.macaron) : null;
            if (a != null) { DrawAt(rt, a, Fit(a, 0, 0, d, d), "Dessin"); return; }
            var g = UIKit.Shape(rt, "Pastille", 0, 0, d, d, new Rect(0, 0, d, d));
            g.Circle(new Vector2(d / 2, d / 2), d / 2 - 1, EraTheme.Hex("#D4A628"));
            g.Ring(new Vector2(d / 2, d / 2), d / 2 - 2, EraTheme.Hex("#6B4E0C"), 3);
            g.raycastTarget = false;
            if (c.Mods[0] == Mod.Fumee)
            {
                // 29 nov. : moins de fumée = le nuage de Suie, barré (plus de « −1 S »)
                var cloud = UIKit.Place(UIKit.Node("Nuage barré", rt), d * 0.16f, d * 0.18f, d * 0.68f, d * 0.64f);
                SuieCloud(cloud, d * 0.68f, d * 0.64f);
                var bar = UIKit.Shape(rt, "Barre", 0, 0, d, d, new Rect(0, 0, d, d));
                bar.Line(new Vector2(d * 0.2f, d * 0.8f), new Vector2(d * 0.8f, d * 0.2f), 4, EraTheme.Hex("#B3261E"));
                bar.raycastTarget = false;
                return;
            }
            string sign = c.Mods[0] == Mod.Vitesse ? "+1 »" : c.Mods[0] == Mod.Places ? "+1 ☺" : "−1 F";
            var t = UIKit.LabelAt(rt, sign, Title, 22, Ink, 0, 0, d, d, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
        }

        // Le dessin d'une carte spéciale (cartes/speciales/<clé>.png ; Télégraphe et Express : cartes/tickets/<clé>.png), s'il existe.
        Art SpecialArt(Card c) => c.Kind != CardKind.Action || !Ill ? null
            : MelissaArt.Illustre("cartes/speciales/" + c.A.cle) ?? MelissaArt.Illustre("cartes/tickets/" + c.A.cle);
    }
}
