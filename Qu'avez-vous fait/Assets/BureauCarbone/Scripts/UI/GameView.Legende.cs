using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (Sophie : « savoir ce que les symboles font : au survol des tickets, symbole : explication en 1-2 mots ») : la petite
    // légende d'un ticket, à côté de lui ; et la fenêtre du deck refaite (les quantités, papier crème au cadre de bois).
    public partial class GameView
    {
        // La légende : un pictogramme par ligne, et son mot. Rangée dans le ticket (ou la case), cachée ; Hover l'allume au survol.
        // left : à gauche du ticket (la main, au bord droit) ; sinon à droite. k : l'échelle du ticket (la légende garde sa taille).
        GameObject LegendTip(RectTransform ticket, bool left, float k)
        {
            var lines = new List<(string picto, string mot)>
            {
                ("picto_places", "places"),
                (Reglages.TalonEtapes ? "picto_etapes" : "picto_vitesse", Reglages.TalonEtapes ? "étapes par jour" : "vitesse"),
                ("picto_fumee", "fumée : Suie"),
                ("pieces", "prix"),
            };
            const float w = 230, row = 34, pad = 10;   // RÉGLAGE
            float h = lines.Count * row + 2 * pad;
            var pr = ticket.rect;
            float inv = 1f / Mathf.Max(0.01f, k);
            var box = UIKit.Place(UIKit.Node("Légende du ticket", ticket), left ? -(w + 14) * inv : pr.width + 14 * inv, (pr.height - h * inv) / 2, w, h);
            box.localScale = Vector3.one * inv;
            var g = UIKit.Shape(box, "Papier", 0, 0, w, h, new Rect(0, 0, w, h));
            FrPill(g, 1, 1, w - 2, h - 2, 10, FrPaper, FrBrown, 2f);
            g.raycastTarget = false;
            for (int i = 0; i < lines.Count; i++)
            {
                float y = pad + i * row;
                var art = MelissaArt.Illustre("interface/icones/" + lines[i].picto);
                if (art != null) DrawAt(box, art, Fit(art, pad, y + 2, row - 4, row - 4), "Picto").raycastTarget = false;
                UIKit.LabelAt(box, lines[i].mot, Hand, 24, Ink, pad + row + 4, y, w - pad - row - 10, row, TextAnchor.MiddleLeft).raycastTarget = false;
            }
            foreach (var gr in box.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
            Hover.AboveAll(box.gameObject);
            box.gameObject.SetActive(false);
            return box.gameObject;
        }

        // La fenêtre du deck (1840 illustré) : une case par sorte de ticket, avec sa quantité (« ×2 »), sur papier crème au cadre de bois.
        void DeckWindowIll(string windowName, string title, List<Card> cards, string footer)
        {
            CloseModal();
            var groups = cards.GroupBy(c => c.Kind + "|" + c.Name + "|" + string.Join(",", c.Mods)).Select(g => g.ToList())
                .OrderBy(g => g[0].Kind == CardKind.Transport ? 0 : g[0].Kind == CardKind.Action ? 1 : 2).ThenBy(g => g[0].Name).ToList();
            int n = groups.Count, cols = Mathf.Clamp(n, 1, 4);
            const float bw = 1180, pad = 34;   // RÉGLAGE
            float cw = (bw - 2 * pad - 30 * (cols - 1)) / cols, ch = cw * TicketH / TicketW;
            int rows = Mathf.Max(1, (n + cols - 1) / cols);
            float bh = Mathf.Min(SH - 40, 120 + rows * (ch + 26) + 50);
            modal = UIKit.Stretch(UIKit.Node(windowName, modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.78f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => CloseModal();
            var box = UIKit.Place(UIKit.Node("Fenêtre", modal), (SW - bw) / 2, (SH - bh) / 2, bw, bh);
            UIKit.Stretch(UIKit.Rect(box, "Zone", Color.clear, true).rectTransform);
            var g0 = UIKit.Shape(box, "Cadre", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
            FrPill(g0, 0, 0, bw, bh, 20, WoodDark, Ink, 2.5f);
            FrPill(g0, 12, 12, bw - 24, bh - 24, 14, FrPaper, EraTheme.Hex("#8A6A3A"), 2f);
            g0.raycastTarget = false;
            UIKit.LabelAt(box, title + " · " + cards.Count + (cards.Count > 1 ? " billets" : " billet"), Title, 46, Ink, pad, 22, bw - 2 * pad - 80, 60, TextAnchor.MiddleLeft).raycastTarget = false;
            var close = UIKit.Place(UIKit.Node("Fermer", box), bw - 90, 24, 56, 56);
            var cg = UIKit.Shape(close, "Croix", 0, 0, 56, 56, new Rect(0, 0, 56, 56));
            FrPill(cg, 2, 2, 52, 52, 8, EraTheme.Hex("#FBF2DE"), Ink, 3f);
            cg.Line(new Vector2(17, 17), new Vector2(39, 39), 5, Ink);
            cg.Line(new Vector2(39, 17), new Vector2(17, 39), 5, Ink);
            Pointer.On(UIKit.Rect(close, "Zone", Color.clear, true).gameObject).Click = _ => CloseModal();
            if (n == 0) UIKit.LabelAt(box, "Aucun billet.", Hand, 30, Ink, pad, 100, bw - 2 * pad, 40, TextAnchor.MiddleLeft);
            for (int i = 0; i < n; i++)
            {
                var grp = groups[i];
                float x = pad + (i % cols) * (cw + 30), y = 100 + (i / cols) * (ch + 26);
                var t = Ticket(box, grp[0], x + cw / 2 - TicketW / 2, y + ch / 2 - TicketH / 2, TicketW, TicketH, false, null);
                float k = cw / TicketW;
                t.localScale = Vector3.one * k;
                foreach (var gr in t.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
                if (grp[0].Kind == CardKind.Transport && Reglages.LegendeBillet)
                {
                    UIKit.Stretch(UIKit.Rect(t, "Zone", Color.clear, true).rectTransform);
                    var hv = Hover.On(t);
                    hv.scale = 1.03f;
                    hv.tip = LegendTip(t, i % cols >= cols / 2 && cols > 1, k);
                }
                // la quantité, en bas à droite
                string nb = "×" + grp.Count;
                float qw = UIKit.TextWidth(nb, Title, 30) + 18, qh = 36;
                var q = UIKit.Place(UIKit.Node("Quantité", box), x + cw - qw + 8, y + ch - qh + 10, qw, qh);
                var qg = UIKit.Shape(q, "Fond", 0, 0, qw, qh, new Rect(0, 0, qw, qh));
                FrPill(qg, 1, 1, qw - 2, qh - 2, qh / 2 - 1, Cream, Ink, 2f);
                qg.raycastTarget = false;
                UIKit.LabelAt(q, nb, Title, 30, Ink, 0, 0, qw, qh, TextAnchor.MiddleCenter).raycastTarget = false;
            }
            if (!string.IsNullOrEmpty(footer))
                UIKit.LabelAt(box, footer, Hand, 24, FrBrown, pad, bh - 56, bw - 2 * pad, 32, TextAnchor.MiddleLeft).raycastTarget = false;
        }
    }
}
