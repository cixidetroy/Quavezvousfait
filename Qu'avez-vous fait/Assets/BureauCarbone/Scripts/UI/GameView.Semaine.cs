using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 28 nov. (écran final de 1840, bloc 5) : la fin de la semaine. Après la nuit du jeudi, avant l'atelier, un écran plein :
    // en haut, la vue par la fenêtre (claire, ou enfumée à partir de Reglages.VueFumeeSeuil de Suie : le jour où l'on passe le
    // seuil, la vue claire s'enfume en fondu) ; en bas, sur le mur crème, un bilan court de la semaine et deux panneaux :
    // « Vendredi · l'atelier » (le bouton pour y aller) et « Lundi · ce qui change » (la ligne qui s'ouvre lundi).
    // La fin de journée garde le bilan de la nuit. Après la dernière semaine, on passe directement à la fin de l'époque.
    public partial class GameView
    {
        // ce que la semaine a déjà au matin de son premier jour (pour ne compter que la semaine)
        int weekSnap = -1, snapMoney, snapSuie, snapOnTime, snapLate, snapFailed;
        int weekSeen = -1;   // le jour (vendredi) dont l'écran de fin de semaine a été fermé
        int weekJingle = -1;   // 30 nov. : le jour dont le jingle de fin de semaine a sonné
        int smokeShown = -1; // le jour où le fondu vers la vue enfumée a déjà été joué

        int CountIssue(string issue) => s.Carnet.Count(e => e.Issue == issue);
        // 28 nov. (soir) : un refus choisi (« Oust ») n'est pas un échec : il est compté à part
        int CountFailed() => s.Outcomes.Count(kv => (kv.Value == Issue.Refuse && !s.Declined.Contains(kv.Key)) || kv.Value == Issue.Parti || kv.Value == Issue.MauvaiseVille);
        int CountDeclined() => s.Declined.Count;
        int snapDeclined;

        // Au premier rendu d'une nouvelle semaine : ce qu'il y a déjà.
        void WeekSnapshot()
        {
            if (s == null || s.Phase != Phase.Day || s.Week == weekSnap) return;
            weekSnap = s.Week;
            // 29 nov. (soir, Sophie) : l'argent du premier matin de la semaine compte aussi (avant : il était déjà dans la photo, et
            // « Argent de la semaine » ne tombait pas sur la caisse)
            snapMoney = s.Money - s.MorningMoney - (s.HasObject(Objet.CaisseFer) ? 2 : 0); snapSuie = s.SuieCount;
            snapOnTime = CountIssue(Issue.ATemps); snapLate = CountIssue(Issue.EnRetard); snapFailed = CountFailed(); snapDeclined = CountDeclined();
        }

        bool WeekScreenDue => Ill && s.Phase == Phase.Deck && weekSeen != s.Day;

        void WeekScreen()
        {
            if (weekJingle != s.Day) { weekJingle = s.Day; Sons.Jouer(Son.FinSemaine); }   // 30 nov. : une fois par semaine
            // la scène de 1600 x 900, à l'échelle de l'écran (comme l'atelier)
            var root = UIKit.Place(UIKit.Node("Fin de la semaine", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            var wall = EraTheme.Hex("#F3E6CC");
            UIKit.Place(UIKit.Rect(root, "Mur", wall, true).rectTransform, -20, -20, SW + 40, SH + 40);

            // la vue : seulement sa fenêtre (le haut de l'image), en haut de l'écran ; le mur crème dessous
            var band = MelissaArt.ViewBand;   // 30 nov. (2020) : la bande de la vitrine du monde
            float part = band.y - band.x;
            float vw = 1240, vh = vw / 1.5f * part, vx = (SW - vw) / 2, vy = 8;
            bool smoky = s.SuieCount >= Reglages.VueFumeeSeuil;
            var clear = MelissaArt.Illustre("interface/vue/vue_1840_claire");
            var fumee = MelissaArt.Illustre("interface/vue/vue_1840_fumee");
            bool crossing = smoky && snapSuie < Reglages.VueFumeeSeuil && weekSnap == s.Week && smokeShown != s.Day;
            RawImage View(Art a, string name)
            {
                var img = MelissaArt.Image(root, a, vx, vy, vw, vh, name);
                img.uvRect = new Rect(0, 1 - band.y, 1, part);
                return img;
            }
            if (clear != null && (!smoky || crossing)) View(clear, "Vue claire");
            if (fumee != null && smoky)
            {
                var img = View(fumee, "Vue enfumée");
                // le seuil passé cette semaine : la vue s'enfume sous les yeux du joueur
                if (crossing && !Instant) ctl.StartCoroutine(FadeIn(img.gameObject.AddComponent<CanvasGroup>(), 2.5f));
                if (crossing) smokeShown = s.Day;
            }
            if (clear == null && fumee == null) Illu(root, "interface/vue/" + VueName(), vx, vy, vw, vh, "Vue");

            float top = vy + vh + 14, bh = SH - top - 16;
            // 29 nov. (Sophie) : l'atelier dans la page, sous la vue de la ville : le bilan à gauche, les propositions du vendredi à
            // côté, la caisse et « Fermer l'atelier » à droite (plus d'écran à part)
            if (Boutique.On(s)) { FridayOnWeekPage(root, top, bh); return; }
            WeekSheet(root, new Rect(SW / 2 - 320, top, 640, bh));
            bool shop = Boutique.On(s);   // 28 nov. (soir) : le vendredi et le lundi des achats
            WeekPanel(root, new Rect(SW / 2 - 320 - 24 - 330, top + 14, 330, bh - 28), shop ? "Vendredi · l’agence change" : "Vendredi · l’atelier",
                shop ? "Une carte spéciale, une amélioration de ticket, le ramoneur." : "Améliorer, épurer ou ajouter un ticket à ton paquet.",
                "Aller à l’atelier", () => { weekSeen = s.Day; RenderOverlay(); });
            WeekPanel(root, new Rect(SW / 2 + 320 + 24, top + 14, 330, bh - 28), shop ? "Lundi · le monde change" : "Lundi · ce qui change",
                shop ? (s.NextOpenDay(s.Day) > 0 ? "Deux objets pour le bureau et la ligne de la semaine, à acheter." : "La dernière semaine est finie : 1960 approche.") : MondayNews(), null, null);
        }

        // Le vendredi des achats, sur la page de fin de semaine (29 nov.).
        void FridayOnWeekPage(RectTransform root, float top, float bh)
        {
            WeekSheet(root, new Rect(16, top, 400, bh));
            var props = s.Proposals.ToList();
            float k = Mathf.Min(0.6f, (bh - 4) / 470f), cw = 400 * k, gap = 22;
            for (int i = 0; i < props.Count; i++)
            {
                var holder = UIKit.Place(UIKit.Node("Fiche " + (i + 1), root), 440 + i * (cw + gap), top, 400, 470);
                holder.localScale = Vector3.one * k;
                ShopCard(holder, props[i], 0, 0, 400, 470);
            }
            // la caisse et la sortie, à droite
            float rx = 440 + props.Count * (cw + gap) + 6, rw = SW - rx - 16;
            var cash = UIKit.Place(UIKit.Node("Caisse", root), rx, top + 10, rw, 60);
            UIKit.Stretch(UIKit.Rect(cash, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(cash, "Papier", SlipPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            UIKit.LabelAt(cash, "Caisse : " + s.Money + " F", Title, 36, Ink, 0, 0, rw, 60, TextAnchor.MiddleCenter);
            string exit = s.NextOpenDay(s.Day) > 0 ? "Fermer l’atelier" : "Fin de l’époque";
            var btn = UIKit.Place(UIKit.Node("Bouton " + exit, root), rx, top + bh - 70, rw, 56);
            UIKit.Stretch(UIKit.Rect(btn, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(btn, "Pastille", 0, 0, rw, 56, new Rect(0, 0, rw, 56));
            RoundBox(g, 1.5f, 1.5f, rw - 3, 53, 26, EraTheme.Hex("#1F3B57"), 3);
            UIKit.LabelAt(btn, exit, Title, 32, Cream, 4, 0, rw - 8, 56, TextAnchor.MiddleCenter);
            var hv = Hover.On(btn);
            hv.scale = 1.05f;
            hv.onClick = () =>
            {
                if (s.PendingUpgrade != null) { Say("Choisis d’abord le ticket à améliorer.", true); RenderMsg(); return; }
                GoToBed();
            };
            if (s.PendingUpgrade != null) UpgradePicker(root);
        }

        // Le bilan court de la semaine, sur une feuille posée sur le mur.
        void WeekSheet(Transform parent, Rect r)
        {
            var sheet = UIKit.Place(UIKit.Node("Bilan de la semaine", parent), r.x, r.y, r.width, r.height);
            UIKit.Stretch(UIKit.Rect(sheet, "Ombre", new Color(0, 0, 0, 0.2f)).rectTransform, 5, 6, -5, -6);
            UIKit.Stretch(UIKit.Rect(sheet, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(sheet, "Papier", SlipPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            float pad = 28, w = r.width;
            UIKit.LabelAt(sheet, "Semaine " + s.Week + " · " + Cap(s.Era.Date(s.Day)), Serif, 24, Ink, pad, 8, w - 2 * pad, 34, TextAnchor.MiddleCenter);
            UIKit.Place(UIKit.Rect(sheet, "Trait", Ink).rectTransform, pad, 44, w - 2 * pad, 1.5f);

            int onTime = CountIssue(Issue.ATemps) - snapOnTime, late = CountIssue(Issue.EnRetard) - snapLate, failed = CountFailed() - snapFailed;
            int declined = CountDeclined() - snapDeclined;
            int money = s.Money - snapMoney, suie = s.SuieCount - snapSuie;
            if (weekSnap != s.Week) { onTime = CountIssue(Issue.ATemps); late = CountIssue(Issue.EnRetard); failed = CountFailed(); declined = CountDeclined(); money = 0; suie = 0; }
            var green = EraTheme.Hex("#3F7A34");
            var rows = new (string label, string value, Color ink)[]
            {
                ("Voyageurs à l’heure", onTime.ToString(), green),
                ("En retard", late.ToString(), DueRed),
                ("Non réalisés", failed.ToString(), EraTheme.Hex("#555555")),
                ("Refusés (ton choix)", declined.ToString(), Ink),
                ("Argent de la semaine", (money >= 0 ? "+" : "") + money + " F", Ink),
                ("Suie de la semaine", (suie > 0 ? "+" : "") + suie, Ink),
            };
            float rh = Mathf.Min(36, (r.height - 56) / rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 52 + i * rh;
                UIKit.LabelAt(sheet, rows[i].label, Hand, 26, Ink, pad + 8, y, w * 0.6f, rh, TextAnchor.MiddleLeft, FontStyle.Normal);
                UIKit.LabelAt(sheet, rows[i].value, Hand, 28, rows[i].ink, w - pad - 160, y, 152, rh, TextAnchor.MiddleRight, FontStyle.Normal).name = rows[i].label;
            }
        }

        // Un panneau de papier crème : un titre en Caveat, un texte, et éventuellement un bouton (sur la pastille).
        void WeekPanel(Transform parent, Rect r, string title, string text, string button, System.Action onClick)
        {
            var p = UIKit.Place(UIKit.Node(title, parent), r.x, r.y, r.width, r.height);
            UIKit.Stretch(UIKit.Rect(p, "Ombre", new Color(0, 0, 0, 0.18f)).rectTransform, 4, 5, -4, -5);
            UIKit.Stretch(UIKit.Rect(p, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(p, "Carton", Cardboard).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            UIKit.LabelAt(p, title, Title, 32, Brick, 12, 6, r.width - 24, 42, TextAnchor.MiddleCenter, FontStyle.Normal);
            float bh = button != null ? 56 : 0;
            var t = UIKit.LabelAt(p, text, Hand, 24, Ink, 18, 50, r.width - 36, r.height - 60 - bh, TextAnchor.UpperCenter, FontStyle.Normal);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 24;
            if (button == null) return;
            float bw = r.width - 60;
            var b = UIKit.Place(UIKit.Node(button, p), 30, r.height - bh - 10, bw, bh);
            UIKit.Stretch(UIKit.Rect(b, "Zone", Color.clear, true).rectTransform);
            var pill = MelissaArt.Illustre("interface/boutons/pastille");
            if (pill != null) UIKit.Stretch(MelissaArt.Image(b, pill, 0, 0, bw, bh, "Pastille").rectTransform);
            else
            {
                var g = UIKit.Shape(b, "Pastille dessinée", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
                RoundBox(g, 1.5f, 1.5f, bw - 3, bh - 3, bh / 2 - 2, Navy, 3);
            }
            var bt = UIKit.LabelAt(b, button, Title, 28, Cream, 8, 0, bw - 16, bh, TextAnchor.MiddleCenter, FontStyle.Normal);
            bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 14; bt.resizeTextMaxSize = 28;
            var hv = Hover.On(b);
            hv.scale = 1.05f;
            hv.onClick = onClick;
        }

        // La ligne qui s'ouvrira lundi (lignes du lundi de la semaine suivante), ou « Rien de nouveau ».
        string MondayNews()
        {
            int next = s.Week + 1;
            var lines = s.Era.troncons.Where(e => e.lundi == next && !s.Upgrades.Contains(e.cle)).ToList();
            return lines.Count == 0 ? "Rien de nouveau." : "Nouvelle ligne : " + DayFlow.LinesName(s, lines) + ".";
        }

        static IEnumerator FadeIn(CanvasGroup cg, float duration)
        {
            cg.alpha = 0;
            for (float t = 0; t < 1 && cg != null; t += Time.unscaledDeltaTime / duration)
            {
                cg.alpha = t * t * (3 - 2 * t);
                yield return null;
            }
            if (cg != null) cg.alpha = 1;
        }
    }
}
