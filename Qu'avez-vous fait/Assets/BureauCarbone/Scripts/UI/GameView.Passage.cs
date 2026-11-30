using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (soir, Sophie : « un écran entre les périodes qui montre le deck ancien à gauche, qui se transforme en deck nouveau à
    // droite, avec une animation ») : juste après « Passer à 1960 → » (et F8 sur l'écran de fin). À gauche, l'ancien deck, une case
    // par sorte de billet avec sa quantité ; chaque case glisse vers la droite et devient, en fondu, son billet de la nouvelle
    // époque ; les Suie s'effacent sur place. À droite, le nouveau deck se remplit. Un clic passe l'animation ; « Commencer » ferme.
    // Affichage seulement : le passage est calculé par DayFlow.NextEra (GameState.Passage).
    public partial class GameView
    {
        RectTransform passageRoot;
        string passageEra;   // pendant le dessin de l'ancien deck : son époque (pour les dessins des billets)
        const float PassageEtape = 0.55f;   // RÉGLAGE : le temps entre deux billets qui passent
        const float PassageVol = 0.9f;      // RÉGLAGE : la durée du glissé d'un billet

        static string PassageKey(Card c) => c == null ? "" : c.Kind + "|" + c.Name + "|" + string.Join(",", c.Mods);

        void ShowPassage(string fromEra, string toEra, List<(Card from, Card to)> passage, string fromMonde = null)
        {
            if (passage == null || passage.Count == 0 || !Ill) return;
            if (passageRoot != null) Object.Destroy(passageRoot.gameObject);
            passageRoot = UIKit.Stretch(UIKit.Node("Passage du deck", screen));
            passageRoot.SetAsLastSibling();
            if (toastLayer != null) toastLayer.gameObject.SetActive(false);   // le bandeau du jour attend la fermeture
            var fond = UIKit.Rect(passageRoot, "Fond", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.86f), true);
            UIKit.Stretch(fond.rectTransform);
            var stageN = UIKit.Place(UIKit.Node("Scène", passageRoot), 0, 0, SW, SH);
            stageN.localScale = Vector3.one * (W / SW);
            const float m = 40;
            var g = UIKit.Shape(stageN, "Feuille", m, m, SW - 2 * m, SH - 2 * m, new Rect(0, 0, SW - 2 * m, SH - 2 * m));
            FrPill(g, 0, 0, SW - 2 * m, SH - 2 * m, 20, WoodDark, Ink, 2.5f);
            FrPill(g, 12, 12, SW - 2 * m - 24, SH - 2 * m - 24, 14, FrPaper, EraTheme.Hex("#8A6A3A"), 2f);
            g.raycastTarget = false;
            UIKit.LabelAt(stageN, "Votre deck passe de " + fromEra + " à " + toEra, Title, 48, Ink, 0, m + 20, SW, 60, TextAnchor.MiddleCenter).raycastTarget = false;
            UIKit.LabelAt(stageN, fromEra, Title, 40, FrBrown, 120, m + 84, 520, 46, TextAnchor.MiddleCenter).raycastTarget = false;
            UIKit.LabelAt(stageN, toEra, Title, 40, FrBrown, SW - 120 - 520, m + 84, 520, 46, TextAnchor.MiddleCenter).raycastTarget = false;
            // la flèche du milieu
            var ar = UIKit.Shape(stageN, "Flèche", SW / 2 - 50, SH / 2 - 30, 100, 60, new Rect(0, 0, 100, 60));
            ar.Polygon(new[] { new Vector2(100, 30), new Vector2(62, 0), new Vector2(62, 18), new Vector2(0, 18), new Vector2(0, 42), new Vector2(62, 42), new Vector2(62, 60) }, EraTheme.Hex("#A84432"));
            ar.raycastTarget = false;

            // les cases : à gauche par sorte d'ancien billet, à droite par sorte de nouveau billet
            var oldGroups = passage.GroupBy(p => PassageKey(p.from)).Select(gr => gr.ToList())
                .OrderBy(gr => gr[0].from.Kind == CardKind.Suie ? 2 : gr[0].from.Kind == CardKind.Transport ? 0 : 1).ToList();
            var newKeys = new List<string>();
            foreach (var gr in oldGroups) foreach (var p in gr) if (p.to != null && !newKeys.Contains(PassageKey(p.to))) newKeys.Add(PassageKey(p.to));
            float top = m + 140, bottom = SH - m - 110;
            int rows = Mathf.Max(oldGroups.Count, newKeys.Count, 1);
            float rowH = Mathf.Min(96, (bottom - top) / rows), k = Mathf.Min(0.5f, (rowH - 8) / TicketH);
            float tw = TicketW * k, th = TicketH * k;
            float leftX = 120 + (520 - tw) / 2, rightX = SW - 120 - 520 + (520 - tw) / 2;
            Vector2 Slot(float x, int i) => new Vector2(x, top + i * rowH + (rowH - th) / 2);

            // à droite : les nouveaux billets, cachés, avec leur compte
            var right = new Dictionary<string, (RectTransform rt, Text count, int n)>();
            for (int i = 0; i < newKeys.Count; i++)
            {
                var key = newKeys[i];
                var card = passage.First(p => p.to != null && PassageKey(p.to) == key).to;
                var pos = Slot(rightX, i);
                var cell = UIKit.Place(UIKit.Node("Nouveau " + card.Name, stageN), pos.x, pos.y, tw, th);
                var tk = Ticket(cell, card, tw / 2 - TicketW / 2, th / 2 - TicketH / 2, TicketW, TicketH, false, null);
                tk.localScale = Vector3.one * k;
                foreach (var gr in tk.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                var cnt = UIKit.LabelAt(cell, "", Title, 34, Ink, tw + 10, 0, 80, th, TextAnchor.MiddleLeft);
                cnt.raycastTarget = false;
                Group(cell.gameObject).alpha = 0;
                right[key] = (cell, cnt, 0);
            }
            // à gauche : les anciens billets, avec leur quantité, dessinés avec les images de l'ancienne époque
            var left = new List<(RectTransform rt, List<(Card from, Card to)> group, int row)>();
            string curEra = MelissaArt.IlluEpoque, curMonde = MelissaArt.IlluMonde;
            MelissaArt.SetIllustre(fromEra, fromMonde);
            passageEra = fromEra;
            for (int i = 0; i < oldGroups.Count; i++)
            {
                var gr = oldGroups[i];
                var pos = Slot(leftX, i);
                var cell = UIKit.Place(UIKit.Node("Ancien " + gr[0].from.Name, stageN), pos.x, pos.y, tw, th);
                var tk = Ticket(cell, gr[0].from, tw / 2 - TicketW / 2, th / 2 - TicketH / 2, TicketW, TicketH, false, null);
                tk.localScale = Vector3.one * k;
                foreach (var gx in tk.GetComponentsInChildren<Graphic>()) gx.raycastTarget = false;
                UIKit.LabelAt(cell, "×" + gr.Count, Title, 34, Ink, -90, 0, 80, th, TextAnchor.MiddleRight).raycastTarget = false;
                left.Add((cell, gr, i));
            }
            MelissaArt.SetIllustre(curEra, curMonde);
            passageEra = null;

            // « Commencer 1960 → »
            float bw = 320, bh = 62;
            var go = UIKit.Place(UIKit.Node("Bouton Commencer " + toEra, stageN), (SW - bw) / 2, SH - m - 90, bw, bh);
            var bg = UIKit.Shape(go, "Fond", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
            FrPill(bg, 1, 1, bw - 2, bh - 2, 14, EraTheme.Hex("#A84432"), Ink, 2.5f);
            bg.raycastTarget = true;
            UIKit.LabelAt(go, "Commencer " + toEra + " →", Title, 34, Cream, 0, 0, bw, bh, TextAnchor.MiddleCenter).raycastTarget = false;
            var hv = Hover.On(go);
            hv.scale = 1.06f;
            hv.onClick = ClosePassage;

            var anim = new PassageAnim();
            Pointer.On(fond.gameObject).Click = _ => anim.skip = true;   // un clic à côté : tout passe d'un coup
            if (Instant) { anim.skip = true; }
            ctl.StartCoroutine(PassageRun(stageN, left, right, rightX, Slot, tw, th, anim));
        }

        class PassageAnim { public bool skip; }

        IEnumerator PassageRun(RectTransform stageN, List<(RectTransform rt, List<(Card from, Card to)> group, int row)> left,
            Dictionary<string, (RectTransform rt, Text count, int n)> right, float rightX, System.Func<float, int, Vector2> slot,
            float tw, float th, PassageAnim anim)
        {
            if (!anim.skip) for (float t = 0; t < 0.6f && !anim.skip; t += Time.unscaledDeltaTime) yield return null;
            foreach (var (rt, group, row) in left)
            {
                if (rt == null) yield break;
                bool suie = group[0].from.Kind == CardKind.Suie;
                var targets = group.Where(p => p.to != null).GroupBy(p => PassageKey(p.to)).ToList();
                Sons.Jouer(Son.PapierGlisse);
                if (suie || targets.Count == 0)
                {
                    // la Suie (ou un billet sans correspondance) s'efface sur place
                    var cg = Group(rt.gameObject);
                    for (float t = 0; t < 1 && !anim.skip; t += Time.unscaledDeltaTime / 0.6f) { cg.alpha = 1 - t; yield return null; }
                    cg.alpha = 0.12f;
                }
                else
                {
                    // un fantôme du billet glisse jusqu'à sa nouvelle case, et s'y fond
                    var tgt = targets[0].Key;
                    var dest = right[tgt].rt;
                    var ghostT = Object.Instantiate(rt.gameObject, stageN).GetComponent<RectTransform>();
                    var from = rt.anchoredPosition; var to = dest.anchoredPosition;
                    var gcg = Group(ghostT.gameObject);
                    var dcg = Group(dest.gameObject);
                    Group(rt.gameObject).alpha = 0.35f;
                    for (float t = 0; t < 1 && !anim.skip; t += Time.unscaledDeltaTime / PassageVol)
                    {
                        float e = t * t * (3 - 2 * t);
                        ghostT.anchoredPosition = Vector2.Lerp(from, to, e);
                        gcg.alpha = 1 - Mathf.Clamp01((e - 0.55f) / 0.45f);
                        dcg.alpha = Mathf.Max(dcg.alpha, Mathf.Clamp01((e - 0.55f) / 0.45f));
                        yield return null;
                    }
                    if (ghostT != null) Object.Destroy(ghostT.gameObject);
                    dcg.alpha = 1;
                    foreach (var tg in targets)
                    {
                        var r = right[tg.Key];
                        Group(r.rt.gameObject).alpha = 1;
                        r.n += tg.Count();
                        r.count.text = "×" + r.n;
                        right[tg.Key] = r;
                    }
                }
                if (!anim.skip) for (float t = 0; t < PassageEtape - 0.3f && !anim.skip; t += Time.unscaledDeltaTime) yield return null;
            }
        }

        void ClosePassage()
        {
            if (passageRoot != null) Object.Destroy(passageRoot.gameObject);
            passageRoot = null;
            if (toastLayer != null && !toastLayer.gameObject.activeSelf)
            {
                toastLayer.gameObject.SetActive(true);
                if (s != null) Toast(Cap(s.Era.Date(s.Day)) + LinesNote(), s.NewLines.Count > 0 ? 3f : 1.1f);
            }
        }
    }
}
