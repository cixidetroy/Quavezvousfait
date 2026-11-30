using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (Sophie : « on ne veut pas du tout ça comme image ») : l'écran de fin d'époque illustré, à la place du panneau blanc.
    // En haut la vue par la fenêtre (claire, ou enfumée selon la Suie) ; dessous une feuille crème un peu penchée : la date et
    // « fin de l'époque », la caisse ; à gauche le registre fermé (un clic l'ouvre, comme pendant la partie) ; à droite, le monde
    // où mène l'agence, pourquoi, « Passer à 1960 → » et « Rejouer 1840 ». Les lignes apparaissent l'une après l'autre ; un clic :
    // tout. Les chiffres de test vont dans la console ; le bilan des tests s'ouvre avec F7. (Reglages.FinIllustree)
    public partial class GameView
    {
        bool endShown;   // l'apparition a déjà été jouée pour cette fin
        GameState endFor;

        // Le pourquoi du monde de 1960 (provisoire : Sophie l'écrira). Pour 1960 → 2020 : la raison du futur, déjà dans le jeu.
        string EndReason()
        {
            if (s.Future != null) return "« " + s.Future.Nom + " ». " + s.Future.Raison;
            switch (s.World)
            {
                case "pollution": return "Vos trains et vos vapeurs ont beaucoup fumé : la ville a grandi vite, et ses cheminées avec.";
                case "etranger": return "Vos voyageurs sont souvent partis au loin : l’agence s’est ouverte au monde.";
                case "sinon": return "Vous avez surtout servi le pays proche : l’agence est restée enracinée dans sa région.";
                default: return "";
            }
        }

        void IlEnd()
        {
            if (endFor != s)
            {
                endFor = s; endShown = false;
                Debug.Log("[Fin " + s.Era.id + "] À l’heure : " + s.Delivered + " · en retard : " + s.Late + " · mauvaise ville : " + s.Astray
                    + " · refusés (ton choix) : " + s.Declined.Count + " · non réalisés : " + (s.Refused - s.Declined.Count) + (s.Lost > 0 ? " · repartis : " + s.Lost : "")
                    + " · Suie dans le deck : " + s.SuieCount + " · arbres restants : " + Mathf.Max(0, s.Era.arbres.Count - Mathf.RoundToInt(s.SuieCount * 1.6f)));
            }
            // 30 nov. : à la fin de 2020 (plus d'époque après), l'écran de fin du jeu (GameView.FinDuJeu.cs)
            if (!HasNextEra() && !string.IsNullOrEmpty(s.Era.epilogue)) { EndOfGame(); return; }
            var root = UIKit.Place(UIKit.Node("Fin de l’époque", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            var wall = UIKit.Rect(root, "Mur", EraTheme.Hex("#F3E6CC"), true);
            UIKit.Place(wall.rectTransform, -20, -20, SW + 40, SH + 40);
            var items = new List<RectTransform>();

            // la vue, comme à la fin de la semaine
            var band = MelissaArt.ViewBand;   // 30 nov. (2020) : la bande de la vitrine du monde
            float part = band.y - band.x;
            float vw = 960, vh = vw / 1.5f * part, vx = (SW - vw) / 2, vy = 8;   // (assez petite pour que la feuille tienne en entier)
            var view = MelissaArt.Illustre("interface/vue/" + VueName());
            if (view != null)
            {
                var img = MelissaArt.Image(root, view, vx, vy, vw, vh, "Vue");
                img.uvRect = new Rect(0, 1 - band.y, 1, part);
            }

            // la feuille crème, un peu penchée, sans bordure noire
            float top = vy + vh + 14, sx = 70, sw = SW - 140, sh = SH - top - 14;
            var sheet = UIKit.Place(UIKit.Node("Feuille", root), sx, top, sw, sh);
            sheet.localEulerAngles = new Vector3(0, 0, -0.5f);
            UIKit.Stretch(UIKit.Rect(sheet, "Ombre", new Color(0, 0, 0, 0.18f)).rectTransform, 5, 7, -5, -7);
            UIKit.Stretch(UIKit.Rect(sheet, "Papier", LetterPaper).rectTransform);
            var fell = FontLib.Get(FontLib.IMFell);
            var brick = EraTheme.Hex("#A84432");

            // la ligne du haut : la date, la caisse ; un trait dessous
            var head = UIKit.Place(UIKit.Node("En-tête", sheet), 0, 0, sw, 70);
            UIKit.LabelAt(head, Cap(s.Era.Date(s.Day)) + " · fin de l’époque", fell, 32, LetterInk, 40, 14, sw * 0.6f, 50, TextAnchor.MiddleLeft);
            var cash = UIKit.LabelAt(head, "Caisse : ", fell, 32, LetterInk, sw - 360, 8, 200, 52, TextAnchor.LowerRight);
            cash.raycastTarget = false;
            UIKit.LabelAt(head, s.Money + " F", fell, 46, LetterInk, sw - 160, 8, 130, 56, TextAnchor.LowerLeft);
            UIKit.Place(UIKit.Rect(head, "Trait", LetterInk).rectTransform, 40, 66, sw - 80, 2);
            items.Add(head);

            // à gauche : le registre fermé (dessiné en attendant une image), un clic l'ouvre
            float bh = Mathf.Min(sh - 140, 300), bw = bh * 0.76f, bx = 90, by = 88;
            var book = UIKit.Place(UIKit.Node("Registre fermé", sheet), bx, by, bw, bh + 44);
            var cover = UIKit.Place(UIKit.Node("Couverture", book), 0, 0, bw, bh);
            cover.localEulerAngles = new Vector3(0, 0, 4);
            var closed = MelissaArt.Illustre("interface/deco/registre_ferme");
            if (closed != null) DrawAt(cover, closed, Fit(closed, 0, 0, bw, bh), "Dessin");
            else
            {
                UIKit.Stretch(UIKit.Rect(cover, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 5, 6, -5, -6);
                UIKit.Place(UIKit.Rect(cover, "Pages", EraTheme.Hex("#EFE3C6")).rectTransform, bw - 14, 8, 12, bh - 16);
                for (int i = 0; i < 5; i++) UIKit.Place(UIKit.Rect(cover, "Tranche", EraTheme.Hex("#C9B48A")).rectTransform, bw - 14, 16 + i * (bh - 32) / 4f, 12, 1.5f);
                UIKit.Place(UIKit.Rect(cover, "Reliure", EraTheme.Hex("#2A1A10")).rectTransform, 0, 0, bw - 12, bh);
                UIKit.Place(UIKit.Rect(cover, "Dos", EraTheme.Hex("#1A0F08")).rectTransform, 0, 0, 16, bh);
                var frame = UIKit.Shape(cover, "Cadre", 30, 30, bw - 70, bh - 60, new Rect(0, 0, bw - 70, bh - 60));
                frame.Box(1, 1, bw - 72, bh - 62, Color.clear, EraTheme.Hex("#C9B48A"), 2.5f);
                UIKit.LabelAt(cover, "Registre", fell, 22, EraTheme.Hex("#C9B48A"), 30, bh / 2 - 22, bw - 70, 44, TextAnchor.MiddleCenter);
            }
            UIKit.Stretch(UIKit.Rect(cover, "Zone", Color.clear, true).rectTransform);
            UIKit.LabelAt(book, "Le registre de " + s.Era.id, Hand, 30, LetterInk, -20, bh + 4, bw + 40, 40, TextAnchor.MiddleCenter);
            var bhv = Hover.On(cover);
            bhv.offset = new Vector2(0, 8);
            bhv.scale = 1.03f;
            bhv.onClick = () => { endShown = true; OpenCarnet(); };
            items.Add(book);

            // à droite : le monde, le pourquoi, passer, rejouer
            float rx = bx + bw + 100, rw = sw - rx - 60, ry = 84;
            var col = UIKit.Place(UIKit.Node("Vers", sheet), rx, ry, rw, sh - ry - 20);
            bool next = HasNextEra();
            string nextId = next ? data.epoques[data.epoques.FindIndex(e => e.id == s.Era.id) + 1].id : null;
            float y = 0;
            if (next)
            {
                var lead = UIKit.LabelAt(col, "Votre agence mène vers :", Hand, 36, LetterInk, 0, y, rw, 44, TextAnchor.MiddleCenter);
                items.Add(lead.rectTransform);
                y += 48;
                var where = UIKit.LabelAt(col, nextId + " · " + NextWorldName(), fell, 52, brick, 0, y, rw, 64, TextAnchor.MiddleCenter);
                where.horizontalOverflow = HorizontalWrapMode.Overflow;
                items.Add(where.rectTransform);
                y += 70;
                var why = UIKit.LabelAt(col, EndReason(), fell, 24, LetterInk, 20, y, rw - 40, 90, TextAnchor.UpperCenter);
                items.Add(why.rectTransform);
                y += Mathf.Max(40, UIKit.FitHeight(why, rw - 40)) + 8;
                // 30 nov. : la Suie repart à 0 à l'époque suivante (« la Suie qui s'efface »)
                if (s.SuieCount > 0)
                {
                    var gone = UIKit.LabelAt(col, "Les " + s.SuieCount + " Suie de " + s.Era.id + " s’effacent : " + nextId + " repart à zéro.", Hand, 26, LetterInk, 20, y, rw - 40, 34, TextAnchor.MiddleCenter);
                    items.Add(gone.rectTransform);
                    y += 34;
                }
                y += 10;
                // « Passer à 1960 → » : une étiquette rouge brique au contour noir, un peu penchée
                float gw = 300, gh = 62;
                var go = UIKit.Place(UIKit.Node("Bouton Passer à " + nextId, col), (rw - gw) / 2, y, gw, gh);
                go.localEulerAngles = new Vector3(0, 0, -2);
                UIKit.Stretch(UIKit.Rect(go, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 3, 4, -3, -4);
                UIKit.Stretch(UIKit.Rect(go, "Contour", Ink, true).rectTransform);
                UIKit.Stretch(UIKit.Rect(go, "Étiquette", brick).rectTransform, 3, 3, 3, 3);
                UIKit.Stretch(UIKit.Label(go, "Passer à " + nextId + " →", fell, 32, Cream, TextAnchor.MiddleCenter).rectTransform);
                var gh2 = Hover.On(go);
                gh2.scale = 1.06f;
                gh2.onClick = ContinueEra;
                items.Add(go);
                y += gh + 18;
            }
            else
            {
                var lead = UIKit.LabelAt(col, "Fin du jeu", fell, 52, brick, 0, y, rw, 64, TextAnchor.MiddleCenter);
                items.Add(lead.rectTransform);
                y += 80;
            }
            // « Rejouer 1840 » : en Caveat, souligné, discret
            var again = UIKit.LabelAt(col, "Rejouer " + s.Era.id, Hand, 30, LetterInk, (rw - 200) / 2, y, 200, 40, TextAnchor.MiddleCenter);
            again.raycastTarget = true;
            float uw = UIKit.TextWidth("Rejouer " + s.Era.id, Hand, 30);
            UIKit.Place(UIKit.Rect(col, "Souligné", LetterInk).rectTransform, (rw - uw) / 2, y + 34, uw, 1.5f);
            var ah = Hover.On(again.rectTransform);
            ah.scale = 1.05f;
            ah.onClick = () => StartGame();
            items.Add(again.rectTransform);

            // les lignes, l'une après l'autre ; un clic sur le mur : tout
            Pointer.On(wall.gameObject).Click = _ => endShown = true;
            if (!endShown && !Instant) ctl.StartCoroutine(RevealEnd(items));
        }

        IEnumerator RevealEnd(List<RectTransform> items)
        {
            var groups = new List<CanvasGroup>();
            foreach (var it in items) { var g = Group(it.gameObject); g.alpha = 0; groups.Add(g); }
            foreach (var g in groups)
            {
                for (float t = 0; t < 0.3f && !endShown; t += Time.unscaledDeltaTime)
                {
                    if (g == null) yield break;
                    g.alpha = t / 0.3f;
                    yield return null;
                }
                if (g != null) g.alpha = 1;
            }
            endShown = true;
            foreach (var g in groups) if (g != null) g.alpha = 1;
        }
    }
}
