using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (Sophie, « l'écran des arrivées du soir », maquette Docs/1840/ref_arrivees_soir.png) : le registre ouvert sur une
    // double page. Il s'ouvre tout seul chaque soir où quelqu'un arrive (après l'envol des papiers, avant le billet du soir),
    // avec les arrivées du soir ; l'encrier rouvre le même livre avec toutes les arrivées de la partie.
    // Une fiche par page (deux par double page) : portrait, bulle avec le monument de la ville d'arrivée, nom, tampon (vert à
    // l'heure ; rouge avec une horloge en retard). En bas, le cartouche (toutes les arrivées montrées) et la flèche (page
    // suivante, puis fermer). La croix ferme à tout moment. Aucun argent ici.
    // Images : interface/arrivees/*.png (Melissa d'abord, Provisoire sinon). Positions mesurées sur la maquette (1536 × 1024).
    // RÉGLAGE : Reglages.LivreArrivees (false : la galerie des portraits).
    public partial class GameView
    {
        List<LogEntry> bookEntries;
        int bookSpread;
        bool bookEvening, bookSkip;
        LogEntry bookStory;   // 30 nov. (Sophie) : la bulle cliquée : la fin de l'histoire de ce voyageur
        const float RefW = 1536, RefH = 1024;
        static readonly Color BookGreen = EraTheme.Hex("#2F5233"), BookBrown = EraTheme.Hex("#5A3A1C");

        void OpenArrivalBook(List<LogEntry> entries, bool evening)
        {
            bookStory = null;
            bookEntries = entries;
            bookSpread = 0;
            bookEvening = evening;
            bookSkip = !evening || Instant;
            Sons.Jouer(Son.Registre);
            RenderArrivalBook();
        }

        void CloseArrivalBook()
        {
            bookEntries = null;
            CloseModal();
        }

        void RenderArrivalBook()
        {
            CloseModal();
            if (bookEntries == null || bookEntries.Count == 0) return;
            modal = UIKit.Stretch(UIKit.Node("Registre des arrivées", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(0.08f, 0.06f, 0.04f, 0.62f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => bookSkip = true;

            // le livre : environ 85 % de l'écran, centré ; k : l'échelle maquette → scène
            float bh = SH * 0.94f, bw = bh * RefW / RefH;
            if (bw > SW * 0.9f) { bw = SW * 0.9f; bh = bw * RefH / RefW; }
            float k = bw / RefW;
            var book = UIKit.Place(UIKit.Node("Livre", modal), (SW - bw) / 2, (SH - bh) / 2, bw, bh);
            Rect R(float x0, float y0, float x1, float y1) => new Rect(x0 * k, y0 * k, (x1 - x0) * k, (y1 - y0) * k);
            var bg = Arr("livre_ouvert");
            if (bg != null) DrawAt(book, bg, new Rect(0, 0, bw, bh), "Livre ouvert").raycastTarget = true;
            else
            {
                UIKit.Stretch(UIKit.Rect(book, "Reliure", EraTheme.Hex("#8A3A22"), true).rectTransform);
                UIKit.Stretch(UIKit.Rect(book, "Pages", LetterPaper).rectTransform, 30 * k, 30 * k, 30 * k, 30 * k);
            }
            Pointer.On(book.gameObject).Click = _ => bookSkip = true;

            // en haut à gauche : la diligence, le titre, la fioriture
            Img(book, "vignette_diligence", R(108, 88, 268, 200));
            var title = UIKit.LabelAt(book, "Registre des arrivées", Title, Mathf.RoundToInt(64 * k), BookGreen, 275 * k, 80 * k, 480 * k, 80 * k, TextAnchor.MiddleCenter);
            title.raycastTarget = false;
            Img(book, "fioriture", R(365, 152, 645, 192));
            // en haut à droite : la date sur un filet, la ville
            int day = bookEvening ? s.Day : bookEntries.Skip(bookSpread * 2).First().Day;
            var date = UIKit.LabelAt(book, s.Era.Date(day), Title, Mathf.RoundToInt(40 * k), BookBrown, 850 * k, 105 * k, 340 * k, 56 * k, TextAnchor.MiddleCenter, FontStyle.Italic);
            date.raycastTarget = false;
            UIKit.Place(UIKit.Rect(book, "Filet", BookBrown).rectTransform, 858 * k, 164 * k, 322 * k, Mathf.Max(1.2f, 2 * k));
            Img(book, "vignette_ville", R(1195, 82, 1440, 200));

            // les deux fiches de cette double page
            var page = bookEntries.Skip(bookSpread * 2).Take(2).ToList();
            var fiches = new List<(RectTransform fiche, RectTransform stamp)>();
            for (int i = 0; i < page.Count; i++)
                fiches.Add(Fiche(book, page[i], i == 0 ? 0 : 685, k));

            // en bas : le cartouche (toutes les arrivées), la flèche
            Img(book, "fioriture_petite", R(350, 850, 445, 884));
            var right = Img(book, "fioriture_petite", R(962, 850, 1057, 884));
            if (right != null) right.rectTransform.localScale = new Vector3(-1, 1, 1);
            var cart = R(465, 820, 945, 912);
            Img(book, "cartouche", cart);
            Cartouche(book, cart, k);
            int spreads = Mathf.CeilToInt(bookEntries.Count / 2f);
            bool more = bookSpread < spreads - 1;
            var arrow = R(1180, 825, 1445, 920);
            var arrowNode = UIKit.Place(UIKit.Node(more ? "Page suivante" : "Refermer le registre", book), arrow.x, arrow.y, arrow.width, arrow.height);
            if (!Img(arrowNode, "bouton_fleche", new Rect(0, 0, arrow.width, arrow.height)))
            {
                var g = UIKit.Shape(arrowNode, "Flèche", 0, 0, arrow.width, arrow.height, new Rect(0, 0, arrow.width, arrow.height));
                RoundBox(g, 2, 2, arrow.width - 4, arrow.height - 4, arrow.height / 2 - 2, BookGreen, 3);
                UIKit.Stretch(UIKit.Label(arrowNode, "→", Title, Mathf.RoundToInt(60 * k), Color.white, TextAnchor.MiddleCenter).rectTransform);
            }
            UIKit.Stretch(UIKit.Rect(arrowNode, "Zone", Color.clear, true).rectTransform);
            var ah = Hover.On(arrowNode);
            ah.scale = 1.06f;
            ah.onClick = () => { if (more) { Sons.Jouer(Son.Page); bookSpread++; bookSkip = !bookEvening; RenderArrivalBook(); } else CloseArrivalBook(); };
            // la croix
            var cross = R(1431, 31, 1506, 106);
            var crossNode = UIKit.Place(UIKit.Node("Fermer le registre", book), cross.x, cross.y, cross.width, cross.height);
            if (!Img(crossNode, "bouton_fermer", new Rect(0, 0, cross.width, cross.height)))
                UIKit.Stretch(UIKit.Label(crossNode, "×", Title, Mathf.RoundToInt(64 * k), BookBrown, TextAnchor.MiddleCenter).rectTransform);
            UIKit.Stretch(UIKit.Rect(crossNode, "Zone", Color.clear, true).rectTransform);
            var ch = Hover.On(crossNode);
            ch.scale = 1.08f;
            ch.onClick = CloseArrivalBook;

            // la fin de l'histoire, dans une grande bulle au-dessus de la fiche du voyageur
            int si = bookStory != null ? page.IndexOf(bookStory) : -1;
            if (si >= 0 && !string.IsNullOrEmpty(bookStory.Text))
            {
                float dx = si == 0 ? 0 : 685, bx = (150 + dx) * k, bw2 = 560 * k;
                var probe = UIKit.Label(book, bookStory.Text, Hand, Mathf.RoundToInt(34 * k), LetterInk);
                float bh2 = Mathf.Max(120 * k, UIKit.FitHeight(probe, bw2 - 70 * k) + 70 * k);
                Object.Destroy(probe.gameObject);
                var big = Bubble(book, bx, 230 * k, bw2, bh2, null, 0, true);
                var txt = UIKit.LabelAt(big, bookStory.Text, Hand, Mathf.RoundToInt(34 * k), LetterInk, 35 * k, 25 * k, bw2 - 70 * k, bh2 - 40 * k, TextAnchor.MiddleCenter);
                txt.raycastTarget = false;
                Pointer.On(big.gameObject).Click = _ => { bookStory = null; bookSkip = true; RenderArrivalBook(); };
            }
            ctl.StartCoroutine(RevealFiches(fiches));
        }

        // Une fiche : le cadre, le portrait, la bulle (le monument de la ville d'arrivée), le nom, la fioriture, le tampon.
        (RectTransform, RectTransform) Fiche(RectTransform book, LogEntry e, float dx, float k)
        {
            Rect R(float x0, float y0, float x1, float y1) => new Rect((x0 + dx) * k, y0 * k, (x1 - x0) * k, (y1 - y0) * k);
            var f = R(120, 215, 760, 800);
            var fiche = UIKit.Place(UIKit.Node("Fiche de " + e.P.Who, book), 0, 0, book.rect.width, book.rect.height);
            UIKit.Stretch(fiche);
            Img(fiche, "fiche_cadre", f);
            var face = Face(e.P);
            if (face != null) DrawAt(fiche, face, Fit(face, (230 + dx) * k, 250 * k, 220 * k, 285 * k, 0.5f, 1f), "Portrait").raycastTarget = false;
            // la bulle, avec le monument de la ville où il est arrivé
            var bub = R(440, 235, 705, 430);
            if (!Img(fiche, "bulle", bub))
            {
                var g = UIKit.Shape(fiche, "Bulle dessinée", bub.x, bub.y, bub.width, bub.height, new Rect(0, 0, bub.width, bub.height));
                g.Disc(new Vector2(bub.width / 2, bub.height * 0.45f), bub.height * 0.42f, Color.white, BookBrown, 2.5f);
            }
            var ville = s.Era.villes.FirstOrDefault(v => v.cle == e.City);
            var mon = ville != null && !string.IsNullOrEmpty(ville.monument) ? MelissaArt.Illustre("carte/monuments/" + ville.monument) : null;
            if (mon != null) DrawAt(fiche, mon, Fit(mon, bub.x + bub.width * 0.17f, bub.y + bub.height * 0.13f, bub.width * 0.7f, bub.height * 0.62f), "Lieu d'arrivée").raycastTarget = false;
            // un clic sur la bulle : la fin de son histoire (un autre clic la referme)
            var bubZone = UIKit.Place(UIKit.Rect(fiche, "Bulle (clic)", Color.clear, true).rectTransform, bub.x, bub.y, bub.width, bub.height);
            var entry = e;
            Pointer.On(bubZone.gameObject).Click = _ => { bookStory = bookStory == entry ? null : entry; bookSkip = true; RenderArrivalBook(); };
            var bh = bubZone.gameObject.AddComponent<TitleHover>();
            bh.enter = () => bubZone.localScale = Vector3.one * 1.04f;
            bh.exit = () => bubZone.localScale = Vector3.one;
            // le nom et sa fioriture
            var name = UIKit.LabelAt(fiche, e.P.Who, Title, Mathf.RoundToInt(e.P.Who.Length > 22 ? 44 * k : 58 * k), BookBrown, f.x + 10 * k, 540 * k, f.width - 20 * k, 70 * k, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.raycastTarget = false;
            Img(fiche, "fioriture", R(262, 600, 620, 625));
            // le tampon (il s'abat ensuite)
            var st = R(285, 630, 600, 775);
            var stamp = UIKit.Place(UIKit.Node(e.Issue == Issue.ATemps ? "Tampon à l’heure" : "Tampon en retard", fiche), st.x, st.y, st.width, st.height);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.anchoredPosition += new Vector2(st.width / 2, -st.height / 2);
            stamp.localEulerAngles = new Vector3(0, 0, -4);
            if (e.Issue == Issue.ATemps && Img(stamp, "tampon_heure", new Rect(0, 0, st.width, st.height))) { }
            else LateStamp(stamp, st.width, st.height, e.Issue == Issue.ATemps);
            // 30 nov. (Sophie : « indiquer en symbole ce que rapporte d'arriver à l'heure ou en retard ») : les pièces et ce qu'il a rapporté
            int gain = e.Billet + e.Bonus;
            var gr = R(610, 655, 750, 755);
            var coins = MelissaArt.Illustre("interface/icones/pieces");
            if (coins != null) DrawAt(fiche, coins, Fit(coins, gr.x, gr.y, gr.width * 0.45f, gr.height), "Pièces").raycastTarget = false;
            var gl = UIKit.LabelAt(fiche, (gain > 0 ? "+" : "") + gain + " F", Title, Mathf.RoundToInt(44 * k), gain > 0 ? EraTheme.Hex("#2E7D32") : BookBrown, gr.x + gr.width * 0.45f, gr.y, gr.width * 0.6f, gr.height, TextAnchor.MiddleLeft);
            gl.horizontalOverflow = HorizontalWrapMode.Overflow;
            gl.raycastTarget = false;
            return (fiche, stamp);
        }

        // Le tampon dessiné : un cadre arrondi, une coche (vert) ou une horloge (rouge).
        void LateStamp(RectTransform stamp, float w, float h, bool onTime)
        {
            var col = onTime ? EraTheme.Hex("#3F7A34") : EraTheme.Hex("#B3261E");
            var g = UIKit.Shape(stamp, "Tampon dessiné", 0, 0, w, h, new Rect(0, 0, w, h));
            g.raycastTarget = false;
            var pts = new List<Vector2>();
            RoundRectPts(pts, 4, 4, w - 8, h - 8, h * 0.16f);
            g.Polyline(pts, Mathf.Max(3, h * 0.05f), col, 0, 0, true);
            var c = new Vector2(w / 2, h / 2);
            float r = h * 0.3f;
            if (onTime) g.Polyline(new[] { c + new Vector2(-r * 0.8f, 0), c + new Vector2(-r * 0.2f, r * 0.6f), c + new Vector2(r, -r * 0.7f) }, h * 0.08f, col);
            else
            {
                g.Ring(c, r, col, h * 0.06f);
                g.Line(c, c + new Vector2(0, -r * 0.7f), h * 0.05f, col);
                g.Line(c, c + new Vector2(r * 0.5f, 0), h * 0.05f, col);
                // deux petites branches, comme les lauriers
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++)
                        g.Disc(c + new Vector2(side * (r * 1.7f + i * 4), -r * 0.6f + i * r * 0.55f), h * 0.05f, col, Color.clear, 0);
            }
        }

        static void RoundRectPts(List<Vector2> pts, float x, float y, float w, float h, float r)
        {
            for (int q = 0; q < 4; q++)
            {
                var cc = q == 0 ? new Vector2(x + w - r, y + r) : q == 1 ? new Vector2(x + w - r, y + h - r) : q == 2 ? new Vector2(x + r, y + h - r) : new Vector2(x + r, y + r);
                for (int i = 0; i <= 6; i++)
                {
                    float a = (-90 + q * 90 + i * 15) * Mathf.Deg2Rad;
                    pts.Add(cc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }
        }

        // Le cartouche : deux personnes, un trait, puis une pastille par arrivée (coche verte, horloge rouge).
        void Cartouche(RectTransform book, Rect cart, float k)
        {
            var g = UIKit.Shape(book, "Cartouche (icônes)", cart.x, cart.y, cart.width, cart.height, new Rect(0, 0, cart.width, cart.height));
            g.raycastTarget = false;
            float h = cart.height, cy = h / 2, s0 = h * 0.5f;
            Silhouette(g, cart.width * 0.17f, cy - s0 / 2, s0 * 0.62f, s0, BookBrown);
            Silhouette(g, cart.width * 0.17f + s0 * 0.42f, cy - s0 / 2 + 2, s0 * 0.62f, s0, BookBrown);
            g.Line(new Vector2(cart.width * 0.32f, cy - s0 * 0.55f), new Vector2(cart.width * 0.32f, cy + s0 * 0.55f), 1.5f, new Color(BookBrown.r, BookBrown.g, BookBrown.b, 0.4f));
            var all = bookEvening ? bookEntries : bookEntries.Skip(bookSpread * 2).Take(2).ToList();
            int n = all.Count;
            float room = cart.width * 0.62f, d = Mathf.Min(h * 0.5f, room / Mathf.Max(1, n) - 6), x = cart.width * 0.36f + d / 2;
            foreach (var e in all)
            {
                var c = new Vector2(x, cy);
                bool ok = e.Issue == Issue.ATemps;
                var col = ok ? EraTheme.Hex("#3F7A34") : EraTheme.Hex("#B3261E");
                g.Ring(c, d / 2 - 1, col, Mathf.Max(1.6f, d * 0.08f));
                if (ok) g.Polyline(new[] { c + new Vector2(-d * 0.22f, 0), c + new Vector2(-d * 0.05f, d * 0.18f), c + new Vector2(d * 0.25f, -d * 0.2f) }, Mathf.Max(1.6f, d * 0.1f), col);
                else { g.Line(c, c + new Vector2(0, -d * 0.24f), Mathf.Max(1.4f, d * 0.08f), col); g.Line(c, c + new Vector2(d * 0.18f, 0), Mathf.Max(1.4f, d * 0.08f), col); }
                x += d + 6;
            }
        }

        // Les fiches apparaissent l'une après l'autre ; le tampon s'abat 0,3 s après, avec un petit rebond. Un clic : tout de suite.
        IEnumerator RevealFiches(List<(RectTransform fiche, RectTransform stamp)> fiches)
        {
            foreach (var (fiche, stamp) in fiches) { Group(fiche.gameObject).alpha = bookSkip ? 1 : 0; stamp.localScale = bookSkip ? Vector3.one : Vector3.zero; }
            foreach (var (fiche, stamp) in fiches)
            {
                if (fiche == null) yield break;
                var cg = Group(fiche.gameObject);
                for (float t = 0; t < 1f && !bookSkip; t += Time.unscaledDeltaTime / 0.3f) { if (cg == null) yield break; cg.alpha = t; yield return null; }
                if (cg == null) yield break;
                cg.alpha = 1;
                for (float t = 0; t < 0.3f && !bookSkip; t += Time.unscaledDeltaTime) yield return null;
                if (!bookSkip) Sons.Jouer(Son.Tampon);
                for (float t = 0; t < 1f && !bookSkip; t += Time.unscaledDeltaTime / 0.28f)
                {
                    if (stamp == null) yield break;
                    float sc = t < 0.6f ? Mathf.Lerp(1.8f, 0.92f, t / 0.6f) : Mathf.Lerp(0.92f, 1f, (t - 0.6f) / 0.4f);
                    stamp.localScale = Vector3.one * sc;
                    yield return null;
                }
                if (stamp != null) stamp.localScale = Vector3.one;
            }
        }

        Art Arr(string name) => MelissaArt.Illustre("interface/arrivees/" + name);

        // Une image du dossier des arrivées, dans r (sans la déformer) ; null si elle manque.
        RawImage Img(RectTransform parent, string name, Rect r)
        {
            var a = Arr(name);
            if (a == null) return null;
            var img = DrawAt(parent, a, Fit(a, r.x, r.y, r.width, r.height), name);
            img.raycastTarget = false;
            return img;
        }
    }
}
