using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 29 nov. (soir, Sophie : « ce qui est moche, c'est la quantité d'écriture, qui ne donne aucune envie de lire ») : en 1840
    // illustré, le registre devient la galerie des voyageurs arrivés. Pour chacun : son portrait, son nom, « à l'heure » ou
    // « en retard », et une bulle vide avec un « ? ». Un clic sur la bulle l'ouvre : la suite de son histoire (le texte de son
    // dossier). Plus de colonnes de comptes. RÉGLAGE : Reglages.RegistrePortraits (false : l'ancien registre de comptes).
    public partial class GameView
    {
        LogEntry regOpen;   // la bulle ouverte
        int regPage;

        void RenderRegistrePortraits()
        {
            CloseModal();
            modal = UIKit.Stretch(UIKit.Node("Registre des arrivées", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.78f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => { regOpen = null; CloseModal(); };

            const float bw = 1360, bh = 760, cols = 5, rows = 2, perPage = cols * rows;
            var page = UIKit.Place(UIKit.Node("Page", modal), (SW - bw) / 2, (SH - bh) / 2, bw, bh);
            UIKit.Stretch(UIKit.Rect(page, "Ombre", new Color(0, 0, 0, 0.3f)).rectTransform, 6, 8, -6, -8);
            UIKit.Stretch(UIKit.Rect(page, "Reliure", EraTheme.Hex("#3A2618"), true).rectTransform);
            UIKit.Stretch(UIKit.Rect(page, "Papier", LetterPaper).rectTransform, 10, 10, 10, 10);
            Pointer.On(page.gameObject).Click = _ => { if (regOpen != null) { regOpen = null; RenderRegistrePortraits(); } };
            UIKit.LabelAt(page, "Registre des arrivées", Title, 48, LetterInk, 40, 18, bw - 160, 60, TextAnchor.MiddleLeft);
            var close = UIKit.LabelAt(page, "×", Title, 52, LetterInk, bw - 80, 14, 60, 60, TextAnchor.MiddleCenter);
            close.raycastTarget = true;
            Pointer.On(close.gameObject).Click = _ => { regOpen = null; CloseModal(); };

            var entries = s.Carnet.Where(e => e.Shown).OrderBy(e => e.Day).ToList();
            if (entries.Count == 0)
            {
                UIKit.LabelAt(page, "Personne n’est encore arrivé.", Hand, 40, LetterInk, 0, bh / 2 - 30, bw, 60, TextAnchor.MiddleCenter);
                return;
            }
            int pages = Mathf.CeilToInt(entries.Count / perPage);
            regPage = Mathf.Clamp(regPage, 0, pages - 1);
            var shown = entries.Skip(regPage * (int)perPage).Take((int)perPage).ToList();
            float gx = 40, gy = 96, cw = (bw - 2 * gx) / cols, ch = (bh - gy - 70) / rows;
            RectTransform openBubble = null;
            for (int i = 0; i < shown.Count; i++)
            {
                var e = shown[i];
                float x = gx + (i % (int)cols) * cw, y = gy + (i / (int)cols) * ch;
                var cell = UIKit.Place(UIKit.Node("Arrivée de " + e.P.Who, page), x, y, cw, ch);
                // le portrait, en bas de la case
                var a = Face(e.P);
                float pw = cw * 0.62f, ph = ch * 0.62f;
                if (a != null) DrawAt(cell, a, Fit(a, (cw - pw) / 2 - 20, ch - ph - 58, pw, ph, 0.5f, 1f), "Portrait");
                // le nom, et ce qui lui est arrivé (en un mot)
                UIKit.LabelAt(cell, e.P.Who, FontLib.Get(FontLib.Inter), 17, LetterInk, 4, ch - 56, cw - 8, 26, TextAnchor.MiddleCenter, FontStyle.Bold)
                    .horizontalOverflow = HorizontalWrapMode.Wrap;
                bool ok = e.Issue == Issue.ATemps, late = e.Issue == Issue.EnRetard;
                UIKit.LabelAt(cell, ok ? "à l’heure" : late ? "en retard" : "ailleurs", Hand, 26, ok ? StatAmeliore : DueRed, 4, ch - 32, cw - 8, 30, TextAnchor.MiddleCenter);
                // la bulle vide avec un « ? »
                var bub = Bubble(cell, cw - 96, 8, 80, 62, "?", 44, e == regOpen);
                var entry = e;
                Pointer.On(bub.gameObject).Click = _ => { regOpen = regOpen == entry ? null : entry; RenderRegistrePortraits(); };
                if (e == regOpen) openBubble = cell;
            }
            // la bulle ouverte : la suite de l'histoire, par-dessus les autres cases
            if (regOpen != null && openBubble != null && !string.IsNullOrEmpty(regOpen.Text))
            {
                float tw = 460;
                var font = Hand;
                var probe = UIKit.Label(page, regOpen.Text, font, 28, LetterInk);
                float th2 = Mathf.Max(70, UIKit.FitHeight(probe, tw - 40) + 36);
                Object.Destroy(probe.gameObject);
                var c = openBubble.anchoredPosition;
                float bx = Mathf.Clamp(c.x + cw - 140, 20, bw - tw - 20), by = Mathf.Clamp(-c.y + 10, 80, bh - th2 - 20);
                var big = Bubble(page, bx, by, tw, th2, null, 0, true);
                var txt = UIKit.LabelAt(big, regOpen.Text, font, 28, LetterInk, 20, 14, tw - 40, th2 - 28, TextAnchor.UpperLeft);
                txt.raycastTarget = false;
                Pointer.On(big.gameObject).Click = _ => { regOpen = null; RenderRegistrePortraits(); };
            }
            // les pages
            if (pages > 1)
            {
                var label = UIKit.LabelAt(page, (regPage + 1) + " / " + pages, Title, 30, LetterInk, 0, bh - 58, bw, 40, TextAnchor.MiddleCenter);
                label.raycastTarget = false;
                if (regPage > 0) PageArrow(page, "‹", bw / 2 - 120, bh - 60, -1);
                if (regPage < pages - 1) PageArrow(page, "›", bw / 2 + 70, bh - 60, +1);
            }
        }

        void PageArrow(RectTransform page, string glyph, float x, float y, int dir)
        {
            var t = UIKit.LabelAt(page, glyph, Title, 52, LetterInk, x, y, 50, 46, TextAnchor.MiddleCenter);
            t.raycastTarget = true;
            Pointer.On(t.gameObject).Click = _ => { Sons.Jouer(Son.Page); regPage += dir; regOpen = null; RenderRegistrePortraits(); };
        }

        // Une bulle de bande dessinée (fond crème, contour à l'encre, petite queue en bas à gauche), avec un texte au milieu.
        RectTransform Bubble(Transform parent, float x, float y, float w, float h, string text, int size, bool open)
        {
            var rt = UIKit.Place(UIKit.Node(open ? "Bulle ouverte" : "Bulle", parent), x, y, w, h + 16);
            var g = UIKit.Stretch(UIKit.Node("Dessin", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h + 16);
            var pts = new List<Vector2>();
            int n = 40;
            for (int i = 0; i < n; i++)
            {
                // une super-ellipse : les coins restent ronds mais le texte y tient
                float a = i / (float)n * Mathf.PI * 2, co = Mathf.Cos(a), si = Mathf.Sin(a);
                float px = Mathf.Sign(co) * Mathf.Pow(Mathf.Abs(co), 0.5f), py = Mathf.Sign(si) * Mathf.Pow(Mathf.Abs(si), 0.5f);
                pts.Add(new Vector2(w / 2 + px * (w / 2 - 2), h / 2 + py * (h / 2 - 2)));
            }
            var tail = new[] { new Vector2(w * 0.22f, h - 8), new Vector2(w * 0.12f, h + 14), new Vector2(w * 0.36f, h - 4) };
            g.Polygon(tail, open ? Color.white : EraTheme.Hex("#FFFDF6"));
            g.Polygon(pts, open ? Color.white : EraTheme.Hex("#FFFDF6"));
            g.Polyline(pts, 2.6f, LetterInk, 0, 0, true);
            g.Polyline(new List<Vector2> { tail[0], tail[1], tail[2] }, 2.6f, LetterInk);
            g.raycastTarget = true;
            if (text != null)
            {
                var t = UIKit.LabelAt(rt, text, Title, size, LetterInk, 0, 0, w, h, TextAnchor.MiddleCenter);
                t.raycastTarget = false;
            }
            return rt;
        }
    }
}
