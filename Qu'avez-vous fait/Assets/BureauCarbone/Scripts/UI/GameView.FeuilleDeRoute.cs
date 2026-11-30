using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (maquette validée par Sophie : Docs/1796030600177_image.png, « on la fait comme ça ») : la Feuille de route refaite.
    // Un panneau crème au cadre de bois : « Feuille de route » dans un cartouche, le ruban de l'année, la date ; quatre compteurs ;
    // un tableau (une ligne par demande, dans l'ordre d'arrivée, une colonne par jour) ; la légende et le bilan prévisionnel.
    // Affichage seulement : les chiffres viennent de ce que le jeu calcule déjà. (Reglages.FeuilleIllustree ; false : l'ancienne)
    public partial class GameView
    {
        static readonly Color FrPaper = EraTheme.Hex("#F7EBD3"), FrLine = EraTheme.Hex("#D9C7A5"), FrToday = EraTheme.Hex("#F6DC93");   // RÉGLAGE
        static readonly Color FrBeige = EraTheme.Hex("#EFDDBB"), FrGreen = EraTheme.Hex("#DCE6C3"), FrPink = EraTheme.Hex("#F6D3C4");
        static readonly Color FrGreenInk = EraTheme.Hex("#4E7A2E"), FrRed = EraTheme.Hex("#B2402F"), FrBrown = EraTheme.Hex("#5A3A14");
        static readonly Color FrRoute = EraTheme.Hex("#6E8F3C"), FrRail = EraTheme.Hex("#8A4A5A"), FrEau = EraTheme.Hex("#4F86A8");

        static Color FrTypeColor(string type) => type == "rail" ? FrRail : type == "sea" ? FrEau : type == "road" ? FrRoute : MapView.TypeColor(type);

        // Un rectangle arrondi, rempli, avec un contour de la couleur voulue.
        static void FrPill(ShapeGraphic g, float x, float y, float w, float h, float r, Color fill, Color stroke, float sw)
        {
            r = Mathf.Min(r, h / 2, w / 2);
            var pts = new List<Vector2>();
            void Corner(float cx, float cy, float a0) { for (int k = 0; k <= 6; k++) { float a = (a0 + k * 15f) * Mathf.Deg2Rad; pts.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); } }
            Corner(x + w - r, y + r, 270); Corner(x + w - r, y + h - r, 0); Corner(x + r, y + h - r, 90); Corner(x + r, y + r, 180);
            g.Polygon(pts, fill);
            if (sw > 0) g.Polyline(pts, sw, stroke, 0, 0, true);
        }

        static void FrCheck(ShapeGraphic g, Vector2 c, float r)
        {
            g.Disc(c, r, FrGreenInk, Color.clear, 0);
            g.Polyline(new List<Vector2> { c + new Vector2(-r * 0.45f, 0), c + new Vector2(-r * 0.1f, r * 0.38f), c + new Vector2(r * 0.5f, -r * 0.38f) }, r * 0.28f, Color.white);
        }

        static void FrFlag(ShapeGraphic g, Vector2 top, float w, Color fill)
        {
            g.Line(top, top + new Vector2(0, w * 1.3f), 2f, FrBrown);
            g.Polygon(new List<Vector2> { top, top + new Vector2(w, w * 0.32f), top + new Vector2(0, w * 0.64f) }, fill);
        }

        static void FrClock(ShapeGraphic g, Vector2 c, float r, Color ink)
        {
            g.Disc(c, r, Color.white, ink, 1.8f);
            g.Line(c, c + new Vector2(0, -r * 0.6f), 1.8f, ink);
            g.Line(c, c + new Vector2(r * 0.45f, 0), 1.8f, ink);
        }

        public void OpenRoadSheet()
        {
            if (!Reglages.FeuilleIllustree) { OpenRoadSheetAncienne(); return; }
            if (s == null || map == null) return;
            CloseTripCard();
            CloseModal();
            var fell = FontLib.Get(FontLib.IMFell);
            modal = UIKit.Stretch(UIKit.Node("Feuille de route", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.78f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => CloseModal();

            // les lignes : chaque demande du jour (dans un trajet posé ou au comptoir), dans l'ordre d'arrivée (l'ordre ne bouge jamais)
            var rows = new List<(Traveler t, Route r)>();
            foreach (var r in s.Routes) foreach (var p in r.Pax) rows.Add((p, r));
            foreach (var t in s.Waiting) rows.Add((t, null));
            rows = rows.OrderBy(x => x.t.Uid).ToList();

            const float bw = 1500, bh = 870, pad = 34;   // RÉGLAGE
            // 30 nov. (Sophie : « beaucoup plus petite ») : la feuille réduite (Reglages.FeuilleEchelle), centrée
            float fk = Reglages.FeuilleEchelle;
            var panel = UIKit.Place(UIKit.Node("Feuille", modal), (SW - bw * fk) / 2, (SH - bh * fk) / 2, bw, bh);
            panel.localScale = Vector3.one * fk;
            UIKit.Stretch(UIKit.Rect(panel, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(panel, "Dessin", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
            g.raycastTarget = false;
            // le cadre de bois sombre et le papier
            FrPill(g, 0, 0, bw, bh, 22, WoodDark, Ink, 2.5f);
            FrPill(g, 12, 12, bw - 24, bh - 24, 16, FrPaper, EraTheme.Hex("#8A6A3A"), 2f);

            // ---- l'en-tête : le cartouche, le ruban, la date, la croix
            FrPill(g, pad, 22, 460, 78, 30, EraTheme.Hex("#FBF2DE"), FrBrown, 2.5f);
            UIKit.LabelAt(panel, "Feuille de route", Title, 56, Ink, pad, 20, 460, 80, TextAnchor.MiddleCenter).raycastTarget = false;
            float rx = bw / 2 - 110;
            var rib = new List<Vector2> { new Vector2(rx, 30), new Vector2(rx + 220, 30), new Vector2(rx + 200, 62), new Vector2(rx + 220, 94), new Vector2(rx, 94), new Vector2(rx + 20, 62) };
            g.Polygon(rib, EraTheme.Hex("#F2B9A8"));
            g.Polyline(rib, 2f, FrBrown, 0, 0, true);
            UIKit.LabelAt(panel, s.Era.id, fell, 48, Ink, rx, 30, 220, 64, TextAnchor.MiddleCenter).raycastTarget = false;
            string date = Cap(s.Era.Date(s.Day));
            var dparts = date.Split(' ');
            if (dparts.Length >= 3) date = dparts[0] + " " + dparts[1] + " " + dparts[2];
            UIKit.LabelAt(panel, date, Title, 46, Ink, bw - 470, 22, 360, 64, TextAnchor.MiddleCenter).raycastTarget = false;
            g.Path("M" + (bw - 450) + " 92 C" + (bw - 350) + " 82 " + (bw - 220) + " 100 " + (bw - 120) + " 88", Color.clear, FrBrown, 2f);
            var close = UIKit.Place(UIKit.Node("Fermer", panel), bw - 92, 24, 60, 60);
            var cg = UIKit.Shape(close, "Croix", 0, 0, 60, 60, new Rect(0, 0, 60, 60));
            FrPill(cg, 2, 2, 56, 56, 8, EraTheme.Hex("#FBF2DE"), Ink, 3f);
            cg.Line(new Vector2(18, 18), new Vector2(42, 42), 5, Ink);
            cg.Line(new Vector2(42, 18), new Vector2(18, 42), 5, Ink);
            Pointer.On(UIKit.Rect(close, "Zone", Color.clear, true).gameObject).Click = _ => CloseModal();

            // ---- les chiffres
            int ArrivalFor(Traveler t, Route r) { if (r == null) return -1; int stop = r.Legs.FindIndex(l => l.To == t.Ville); return stop >= 0 ? r.Legs[stop].Dep + r.Legs[stop].Days - 1 : -1; }
            int toOrganise = s.Waiting.Count(t => !t.OnBench);
            int onTime = rows.Count(x => x.r != null && ArrivalFor(x.t, x.r) >= 0 && ArrivalFor(x.t, x.r) <= x.t.Delai);
            int dueToday = rows.Count(x => x.t.Delai == s.Day);
            // ce soir : les recettes de ceux qui arrivent ce soir (billet, et bonus à l'heure), les frais des trajets qui partent
            int recettes = 0, frais = 0;
            foreach (var r in s.Routes.Where(r => r.Pax.Count > 0))
            {
                frais += r.Legs.Select(l => l.Card).Where(c => c != null).Distinct().Sum(c => c.Cost);
                foreach (var p in r.Pax)
                {
                    int a = ArrivalFor(p, r);
                    if (a == s.Day) recettes += (p.TicketPaid ? 0 : p.Cas.billet) + (a <= p.Delai ? p.Prime : s.P.primeRetard);
                }
            }
            foreach (var tr in s.Trips.Where(tr => tr.ArrivalDay == s.Day && !tr.Transfer))
                recettes += (tr.P.TicketPaid ? 0 : tr.P.Cas.billet) + (!tr.WrongCity && tr.ArrivalDay <= tr.P.Delai ? tr.P.Prime : 0);
            int benef = recettes - frais;

            // ---- les quatre compteurs
            float cy = 116, ch = 78;
            void Counter(float x, float w, Color fill, Color ink, string num, string text, System.Action<ShapeGraphic, Vector2> icon)
            {
                FrPill(g, x, cy, w, ch, 16, fill, EraTheme.Hex("#B89A6A"), 2f);
                icon(g, new Vector2(x + 44, cy + ch / 2));
                UIKit.LabelAt(panel, num, fell, 46, ink, x + 76, cy + 4, 60, ch - 8, TextAnchor.MiddleCenter).raycastTarget = false;
                var tl = UIKit.LabelAt(panel, text, Hand, 30, ink, x + 134, cy + 4, w - 144, ch - 8, TextAnchor.MiddleLeft);
                tl.raycastTarget = false;
                tl.resizeTextForBestFit = true; tl.resizeTextMinSize = 18; tl.resizeTextMaxSize = 30;
            }
            Counter(pad, 320, FrBeige, FrBrown, toOrganise.ToString(), "à organiser", (gg, c) =>
            {
                FrPill(gg, c.x - 16, c.y - 20, 32, 40, 3, Color.white, FrBrown, 1.6f);
                for (int i = 0; i < 4; i++) gg.Line(c + new Vector2(-9, -11 + i * 7), c + new Vector2(9, -11 + i * 7), 1.4f, FrBrown);
            });
            Counter(pad + 336, 320, FrGreen, FrGreenInk, onTime.ToString(), "dans les délais", (gg, c) => FrCheck(gg, c, 20));
            Counter(pad + 672, 380, FrPink, FrRed, dueToday.ToString(), dueToday > 1 ? "échéances aujourd’hui" : "échéance aujourd’hui", (gg, c) => FrFlag(gg, c + new Vector2(-12, -20), 30, FrRed));
            g.Line(new Vector2(pad + 1070, cy + 6), new Vector2(pad + 1070, cy + ch - 6), 2f, FrBrown);
            float bx = pad + 1086, bwid = bw - pad - bx;
            FrPill(g, bx, cy - 6, bwid, ch + 12, 18, benef < 0 ? FrPink : FrGreen, EraTheme.Hex("#B89A6A"), 2f);
            var coins = MelissaArt.Illustre("interface/icones/pieces");
            if (coins != null) DrawAt(panel, coins, Fit(coins, bx + 14, cy + 6, 66, ch - 12), "Pièces");
            UIKit.LabelAt(panel, "Bénéfice prévu ce soir", Hand, 26, FrBrown, bx + 80, cy - 4, bwid - 90, 34, TextAnchor.MiddleCenter).raycastTarget = false;
            UIKit.LabelAt(panel, (benef > 0 ? "+" : benef < 0 ? "-" : "") + Mathf.Abs(benef) + " F", fell, 46, benef < 0 ? FrRed : FrGreenInk, bx + 80, cy + 26, bwid - 90, 50, TextAnchor.MiddleCenter).raycastTarget = false;

            // ---- le tableau
            int first = s.Day, nDays = 10;   // RÉGLAGE : dix jours, d'aujourd'hui à jeudi en huit
            float tx = pad, ty = 222, tw = bw - 2 * pad, left = 470, headH = 44, foot = 156;
            float tableBottom = bh - pad - foot;
            float colW = (tw - left) / nDays;
            int maxRows = Mathf.Max(1, Mathf.FloorToInt((tableBottom - ty - headH) / 78f));
            int shown = Mathf.Min(rows.Count, maxRows);
            float rowH = shown > 0 ? Mathf.Min(108f, (tableBottom - ty - headH) / Mathf.Max(shown, 4)) : 100;   // RÉGLAGE
            float tableH = headH + Mathf.Max(shown, 1) * rowH;
            FrPill(g, tx, ty, tw, tableH, 10, EraTheme.Hex("#FBF3E2"), EraTheme.Hex("#B89A6A"), 2f);
            float gx0 = tx + left;
            // aujourd'hui surligné sur toute la hauteur
            g.Box(gx0, ty + 1, colW, tableH - 2, FrToday, Color.clear, 0);
            UIKit.LabelAt(panel, "Voyageurs et destinations", Hand, 30, FrBrown, tx + 20, ty, left - 30, headH, TextAnchor.MiddleLeft).raycastTarget = false;
            for (int i = 0; i < nDays; i++)
            {
                float cx = gx0 + i * colW;
                g.Line(new Vector2(cx, ty), new Vector2(cx, ty + tableH), 1.2f, FrLine);
                if (first + i <= s.Era.dates.Count)
                    UIKit.LabelAt(panel, ShortDayG(first + i), fell, 22, Ink, cx, ty, colW, headH, TextAnchor.MiddleCenter, i == 0 ? FontStyle.Bold : FontStyle.Normal).raycastTarget = false;
            }
            g.Line(new Vector2(tx, ty + headH), new Vector2(tx + tw, ty + headH), 1.6f, FrLine);
            float DayX(int d) => gx0 + Mathf.Clamp(d - first, 0, nDays) * colW;

            var chosen = Chosen;
            for (int k = 0; k < shown; k++)
            {
                var (t, r) = rows[k];
                float ry = ty + headH + k * rowH;
                if (k > 0) g.Line(new Vector2(tx, ry), new Vector2(tx + tw, ry), 1.2f, FrLine);
                if (t == chosen) FrPill(g, tx + 3, ry + 3, tw - 6, rowH - 6, 8, Color.clear, Reglages.Dore, 3f);   // proposé : le voyageur choisi encadré de doré
                // le portrait dans un médaillon
                float md = Mathf.Min(rowH - 14, 88), mx = tx + 16, my = ry + (rowH - md) / 2;
                g.Disc(new Vector2(mx + md / 2, my + md / 2), md / 2, EraTheme.Hex("#E9C46A"), FrBrown, 3f);
                var face = Face(t);
                if (face != null)
                {
                    float a = face.Tex.width / (float)face.Tex.height;
                    var uv = a > 1 ? new Rect(0.5f - 0.5f / a, 0, 1 / a, 1) : new Rect(0, 1 - a, 1, a);
                    var disc = MelissaArt.Disc(face, uv, 128);
                    if (disc != null) MelissaArt.Image(panel, disc, mx + 4, my + 4, md - 8, md - 8, "Portrait");
                }
                float nx = mx + md + 14, nw = left - (nx - tx) - 10;
                var nm = UIKit.LabelAt(panel, t.Who, fell, 26, Ink, nx, ry + 4, nw, 32, TextAnchor.MiddleLeft);
                nm.raycastTarget = false; nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 24;
                UIKit.LabelAt(panel, "→ " + s.Era.NomVille(t.Ville) + (t.Places > 1 ? " · " + t.Places + " places" : ""), fell, 22, Ink, nx, ry + 34, nw, 28, TextAnchor.MiddleLeft).raycastTarget = false;
                // la pastille d'état
                int arr = ArrivalFor(t, r);
                bool organised = r != null && arr >= 0;
                bool late = organised && arr > t.Delai;
                bool due = t.Delai == s.Day;
                string ps; Color pf, pi;
                if (organised && late) { ps = "En retard"; pf = FrPink; pi = FrRed; }
                else if (organised) { ps = "Trajet organisé"; pf = FrGreen; pi = FrGreenInk; }
                else if (due) { ps = "Échéance aujourd’hui"; pf = FrPink; pi = FrRed; }
                else { ps = "À organiser"; pf = FrBeige; pi = FrBrown; }
                float pw = UIKit.TextWidth(ps, fell, 20) + 52, py = ry + 64;
                if (py + 28 <= ry + rowH)
                {
                    FrPill(g, nx, py, pw, 28, 14, pf, pi, 1.4f);
                    if (organised && late) { g.Line(new Vector2(nx + 12, py + 8), new Vector2(nx + 24, py + 20), 2.4f, pi); g.Line(new Vector2(nx + 24, py + 8), new Vector2(nx + 12, py + 20), 2.4f, pi); }
                    else if (organised) FrCheck(g, new Vector2(nx + 18, py + 14), 10);
                    else if (due) FrFlag(g, new Vector2(nx + 10, py + 4), 16, FrRed);
                    else FrClock(g, new Vector2(nx + 18, py + 14), 9, pi);
                    UIKit.LabelAt(panel, ps, fell, 20, pi, nx + 34, py, pw - 38, 28, TextAnchor.MiddleLeft).raycastTarget = false;
                }
                // le fanion de la date limite (rouge aujourd'hui, bleu nuit sinon), vers la fin du jour limite ; plus de fanion une fois
                // le trajet organisé à l'heure (la coche marque l'arrivée)
                if (!(organised && !late) && t.Delai >= first && t.Delai < first + nDays)
                {
                    float fx = DayX(t.Delai) + colW * 0.78f;
                    var fc = due ? FrRed : Navy;
                    g.Polyline(new List<Vector2> { new Vector2(fx, ry + 14), new Vector2(fx, ry + rowH - 10) }, 2f, fc, 5, 4);
                    g.Polygon(new List<Vector2> { new Vector2(fx, ry + 12), new Vector2(fx + 24, ry + 21), new Vector2(fx, ry + 30) }, fc);
                }
                // les blocs du trajet, un par tronçon, dans la couleur de son terrain, avec le dessin de son véhicule
                if (r != null)
                {
                    int stop = r.Legs.FindIndex(l => l.To == t.Ville);
                    int last = stop >= 0 ? stop : r.Legs.Count - 1;
                    float by = ry + 12, bh2 = Mathf.Min(42, rowH * 0.42f), endX = 0;
                    for (int i = 0; i <= last; i++)
                    {
                        var l = r.Legs[i];
                        float a = DayX(l.Dep), b = DayX(l.Dep + l.Days);
                        if (b <= a) continue;
                        FrPill(g, a + 3, by, b - a - 6, bh2, 9, FrTypeColor(l.Edge.type), Ink, 1.4f);
                        var art = map.VehicleArtOf?.Invoke(l.Card) ?? map.ArtOf?.Invoke(l.Card);
                        if (art != null) DrawAt(panel, art, Fit(art, a + 8, by + 3, b - a - 16, bh2 - 6), "Véhicule");
                        endX = b;
                    }
                    if (late) for (int d = t.Delai + 1; d <= arr && d < first + nDays; d++)   // les jours après la date limite, hachurés de rouge
                    {
                        float hx = DayX(d);
                        for (float o = 0; o < colW; o += 10) g.Line(new Vector2(hx + o, ry + rowH - 6), new Vector2(hx + Mathf.Min(colW, o + 10), ry + rowH - 16), 1.2f, new Color(FrRed.r, FrRed.g, FrRed.b, 0.5f));
                    }
                    if (stop >= 0 && endX > 0) FrCheck(g, new Vector2(endX + 4, by + bh2 / 2), 15);
                    string under = stop < 0 ? "descend à " + s.Era.NomVille(r.End) + " · pas jusqu’à sa ville"
                        : "Arrive " + ShortDayG(arr) + " · " + (late ? "en retard " + (arr - t.Delai == 1 ? "d’un jour" : "de " + (arr - t.Delai) + " jours") : "à l’heure");
                    int gain = RouteBuilder.Profit(s, r, out var bil, out var bon, out var fr);
                    if (r.Pax.Count > 0 && gain < 0 && r.Pax[0] == t) under += "   ·   coûte " + (-gain) + " F : " + bil + " F de billets, " + fr + " F de frais";
                    var u = UIKit.LabelAt(panel, under, Hand, 24, late || stop < 0 ? FrRed : FrGreenInk, DayX(r.Legs[0].Dep) + 4, by + bh2 + 2, tw, 30, TextAnchor.MiddleLeft);
                    u.horizontalOverflow = HorizontalWrapMode.Overflow;
                    u.raycastTarget = false;
                }
                // un clic sur la ligne : la feuille se referme, le trajet est montré sur la carte
                var zone = UIKit.Place(UIKit.Rect(panel, "Ligne de " + t.Who, Color.clear, true).rectTransform, tx, ry, tw, rowH);
                var route = r;
                Pointer.On(zone.gameObject).Click = _ => { CloseModal(); if (route != null && s.Routes.Contains(route)) OpenTripCard(route); };
            }
            if (rows.Count == 0)
                UIKit.LabelAt(panel, "Personne au guichet aujourd’hui.", Hand, 30, FrBrown, gx0 + 20, ty + headH, tw - left - 40, rowH, TextAnchor.MiddleLeft).raycastTarget = false;
            if (rows.Count > shown)
                UIKit.LabelAt(panel, "et " + (rows.Count - shown) + " autres", Hand, 24, FrBrown, tx + 20, ty + tableH + 2, 300, 26, TextAnchor.MiddleLeft).raycastTarget = false;

            // ---- le bas : la légende, le bilan prévisionnel
            float fy = bh - pad - foot + 26, fh = foot - 26;
            FrPill(g, pad, fy + 14, 760, fh - 28, 10, Color.clear, EraTheme.Hex("#B89A6A"), 1.6f);
            float lx = pad + 26, ly = fy + fh / 2;
            // 30 nov. : les sortes de lignes de l'époque (1960 : l'air ; 2020 : l'espace, les galeries…), pas seulement route, rail, eau
            var sortes = new[] { "road", "rail", "sea", "air", "tram", "space", "gallery" }.Where(t => s.Era.troncons.Any(e => e.type == t)).ToList();
            float pas = sortes.Count <= 3 ? 130 : Mathf.Max(92, 390f / sortes.Count);
            foreach (var t in sortes)
            {
                string name = t == "sea" ? "Eau" : Cap(TypeNames.Nom(t));
                FrPill(g, lx, ly - 10, sortes.Count <= 3 ? 40 : 26, 20, 5, FrTypeColor(t), Ink, 1.2f);
                UIKit.LabelAt(panel, name, fell, sortes.Count <= 3 ? 22 : 18, Ink, lx + (sortes.Count <= 3 ? 48 : 32), ly - 16, pas - 30, 32, TextAnchor.MiddleLeft).raycastTarget = false;
                lx += pas;
            }
            g.Polyline(new List<Vector2> { new Vector2(lx, ly - 16), new Vector2(lx, ly + 18) }, 2f, Navy, 4, 3);
            g.Polygon(new List<Vector2> { new Vector2(lx, ly - 18), new Vector2(lx + 18, ly - 11), new Vector2(lx, ly - 4) }, Navy);
            UIKit.LabelAt(panel, "Date limite", fell, 22, Ink, lx + 26, ly - 16, 130, 32, TextAnchor.MiddleLeft).raycastTarget = false;
            lx += 170;
            FrCheck(g, new Vector2(lx + 14, ly), 14);
            UIKit.LabelAt(panel, "Arrivée prévue", fell, 22, Ink, lx + 36, ly - 16, 170, 32, TextAnchor.MiddleLeft).raycastTarget = false;

            g.Line(new Vector2(pad + 790, fy + 10), new Vector2(pad + 790, fy + fh - 10), 2f, FrBrown);
            float sx = pad + 820, sw = bw - pad - sx;
            FrPill(g, sx, fy, sw, fh, 14, EraTheme.Hex("#FBF2DE"), FrBrown, 2f);
            var scale = UIKit.Shape(panel, "Balance", sx + 18, fy + 4, 40, 34, new Rect(0, 0, 40, 34));
            scale.Line(new Vector2(20, 2), new Vector2(20, 30), 2.4f, Reglages.Dore);
            scale.Line(new Vector2(4, 8), new Vector2(36, 8), 2.4f, Reglages.Dore);
            scale.Polygon(new List<Vector2> { new Vector2(0, 18), new Vector2(10, 18), new Vector2(5, 8) }, Reglages.Dore);
            scale.Polygon(new List<Vector2> { new Vector2(30, 18), new Vector2(40, 18), new Vector2(35, 8) }, Reglages.Dore);
            scale.Line(new Vector2(12, 32), new Vector2(28, 32), 3f, Reglages.Dore);
            UIKit.LabelAt(panel, "Bilan prévisionnel de ce soir", Hand, 30, FrBrown, sx + 60, fy, sw - 70, 40, TextAnchor.MiddleCenter).raycastTarget = false;
            float bxw = (sw - 40 - 2 * 34) / 3, bxy = fy + 44, bxh = fh - 54;
            void Cell(float x, string label, int amount, Color fill, Color ink)
            {
                FrPill(g, x, bxy, bxw, bxh, 10, fill, EraTheme.Hex("#B89A6A"), 1.6f);
                UIKit.LabelAt(panel, label, fell, 18, Ink, x, bxy + 2, bxw, 24, TextAnchor.MiddleCenter).raycastTarget = false;
                UIKit.LabelAt(panel, (amount < 0 ? "-" : "") + Mathf.Abs(amount) + " F", fell, 36, ink, x, bxy + 22, bxw, bxh - 24, TextAnchor.MiddleCenter).raycastTarget = false;
            }
            float c1 = sx + 20, c2 = c1 + bxw + 34, c3 = c2 + bxw + 34;
            Cell(c1, "Recettes", recettes, FrGreen, FrGreenInk);
            UIKit.LabelAt(panel, "-", fell, 36, FrBrown, c1 + bxw, bxy, 34, bxh, TextAnchor.MiddleCenter).raycastTarget = false;
            Cell(c2, "Frais de transport", frais, FrPink, FrRed);
            UIKit.LabelAt(panel, "=", fell, 36, FrBrown, c2 + bxw, bxy, 34, bxh, TextAnchor.MiddleCenter).raycastTarget = false;
            Cell(c3, "Bénéfice", benef, benef < 0 ? FrPink : FrGreen, benef < 0 ? FrRed : FrGreenInk);
        }
    }
}
