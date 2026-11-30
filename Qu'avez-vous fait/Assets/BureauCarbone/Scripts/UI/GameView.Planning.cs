using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 29 nov. (soir, poser les trajets et les voyageurs) :
    // bloc 5 — le semainier dynamique : sous les jours, une barre au crayon d'aujourd'hui jusqu'au jour d'arrivée, verte si
    //   elle arrive avant le fanion, rouge sinon, le jour écrit au bout. Pour le passager survolé sur la carte et ceux du
    //   véhicule dont la fiche est ouverte ; en pâle (aperçu) pour le voyageur choisi quand on survole ou tient un ticket qui
    //   l'amène. Un clic sur le semainier ouvre la feuille de route.
    // bloc 6 — la feuille de route : par-dessus l'écran, sur le voile sépia. Une colonne par jour (aujourd'hui surligné,
    //   week-end grisé), une ligne par demande du jour : à gauche nom, ville, places, véhicules et compagnons ; une barre
    //   d'aujourd'hui à l'arrivée coupée par tronçon dans la couleur de son terrain ; le fanion de la date limite et un trait
    //   pointillé (rouge pour le voyageur choisi) ; dessous « arrive jeu. 5 · en retard d'un jour » ; si le trajet perd de
    //   l'argent, ce qu'il rapporte. Les demandes non servies : sans barre, « pas encore organisé » ou « revient demain ».
    //   En bas : la légende et « Ce soir : billets X F · frais Y F · total ». Un clic sur une ligne de trajet referme la
    //   feuille et ouvre la fiche de son véhicule. Jamais nécessaire pour jouer.
    public partial class GameView
    {
        // ---------------------------------------------------------------- bloc 5 : les barres du semainier

        void SemainierBars(ShapeGraphic marks, RectTransform root, Dictionary<int, Vector2> dayC, float rowY, float dayW)
        {
            if (s == null || s.Phase != Phase.Day || dayC.Count == 0) return;
            var bars = new List<(int to, bool onTime, bool pale)>();
            // à bord : le passager survolé sur la carte, et ceux du véhicule dont la fiche est ouverte
            var aboard = new List<Traveler>();
            if (calFocus != null && calFocus.At == null && !s.Waiting.Contains(calFocus)) aboard.Add(calFocus);
            if (tripCard != null && s.Routes.Contains(tripCard)) aboard.AddRange(tripCard.Pax.Where(p => !aboard.Contains(p)));
            foreach (var p in aboard)
            {
                var r = s.Routes.FirstOrDefault(x => x.Pax.Contains(p));
                int arr = r != null ? ArrivalOf(r, p) : -1;
                if (arr > 0) bars.Add((arr, arr <= p.Delai, false));
            }
            // en aperçu : le voyageur choisi, avec le ticket survolé (calEstimate) ou tenu et accroché à sa ville
            var ch = Chosen;
            int preview = calEstimate;
            if (preview < 0 && ch != null && hold.Card != null && hold.Hooked != null && !hold.Hooked.Locked && hold.Hooked.City == ch.Ville)
                preview = hold.Hooked.Fit.Dep + hold.Hooked.Fit.Days - 1;
            if (preview > 0 && ch != null) bars.Add((preview, preview <= ch.Delai, true));
            if (bars.Count == 0) return;

            float X(int d)
            {
                if (dayC.TryGetValue(d, out var c)) return c.x;
                var before = dayC.Keys.Where(k => k < d).DefaultIfEmpty(-1).Max();
                if (before < 0) return dayC.Values.Min(v => v.x);
                return dayC[before].x + Mathf.Min(d - before, 3) * dayW * 0.3f;   // un jour fermé (week-end) : un peu après le vendredi
            }
            float x0 = X(s.Day), y = rowY + 3;
            foreach (var (to, onTime, pale) in bars.Distinct().Take(4))
            {
                var col = onTime ? StatAmeliore : DueRed;
                if (pale) col = new Color(col.r, col.g, col.b, 0.45f);
                float x1 = Mathf.Max(x0 + 6, X(to));
                marks.Line(new Vector2(x0, y), new Vector2(x1, y), 3f, col);
                marks.Line(new Vector2(x1, y - 5), new Vector2(x1, y + 5), 2.4f, col);
                var t = UIKit.LabelAt(root, ShortDayG(to), Hand, 18, col, x1 + 4, y - 11, 90, 22, TextAnchor.MiddleLeft, FontStyle.Bold);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.raycastTarget = false;
                y += 8;
            }
        }

        // Un clic sur le semainier (hors des fanions) ouvre la feuille de route.
        void SemainierClick(RectTransform root)
        {
            if (s == null || (s.Phase != Phase.Day && s.Phase != Phase.Monday)) return;
            var zone = UIKit.Rect(root, "Zone de la feuille de route", Color.clear, true);
            UIKit.Stretch(zone.rectTransform);
            zone.transform.SetAsFirstSibling();
            // 30 nov. (soir, disposition C) : la feuille de route s'ouvre par le carnet, et seulement par lui
            if (Ill && Reglages.DispositionC) return;
            Pointer.On(zone.gameObject).Click = _ => OpenRoadSheet();
        }

        // Le jour d'arrivée d'un passager sur un trajet posé (ou -1 s'il ne va pas jusqu'à sa ville).
        int ArrivalOf(Route r, Traveler p)
        {
            int stop = r.Legs.FindIndex(l => l.To == p.Ville);
            return stop >= 0 ? r.Legs[stop].Dep + r.Legs[stop].Days - 1 : -1;
        }

        // « jeu. 5 »
        string ShortDayG(int day)
        {
            var parts = s.Era.Date(day).Split(' ');
            if (parts.Length < 2) return s.Era.Weekday(day);
            return (parts[0].Length > 3 ? parts[0].Substring(0, 3) + "." : parts[0]) + " " + parts[1];
        }

        // 29 nov. (soir, Sophie : « les fanions, en mieux ») : un seul petit fanion par jour d'échéance, planté sous le nom du jour
        // (jamais sur « Semaine n » ni sur le mot), le nombre de voyageurs dans le tissu ; bleu nuit, discret. Le jour du voyageur
        // choisi ou survolé : rouge et plus grand.
        void FanionsJour(RectTransform root, Dictionary<int, Vector2> dayC, float rowY)
        {
            if (s == null || s.Phase != Phase.Day || dayC.Count == 0) return;
            if (Reglages.VisagesSemainier) { VisagesJour(root, dayC, rowY); return; }
            var red = calFocus ?? hoverPax ?? (letterOpen ? Reading : null) ?? Chosen;
            var inter = FontLib.Get(FontLib.Inter);
            foreach (var g in s.Waiting.Concat(red != null && !s.Waiting.Contains(red) ? new[] { red } : new Traveler[0]).GroupBy(t => t.Delai))
            {
                // 29 nov. (soir, Sophie : « ceux qui doivent arriver dimanche n'ont pas de fanion ») : un samedi ou un dimanche, juste après le vendredi
                if (!dayC.TryGetValue(g.Key, out var c))
                {
                    int prev = dayC.Keys.Where(k => k < g.Key && k >= g.Key - 2).DefaultIfEmpty(-1).Max();
                    if (prev < 0) continue;
                    c = dayC[prev] + new Vector2(18 + (g.Key - prev) * 14, 0);
                }
                bool hot = red != null && red.Delai == g.Key;
                float fw = hot ? Reglages.FanionJourChoisi : Reglages.FanionJourLarge, fh = fw * 0.66f, mast = fh + 6;
                var node = UIKit.Place(UIKit.Node("Fanion du jour " + g.Key + (hot ? " (choisi)" : ""), root), c.x - 2, rowY, fw + 6, mast + 3);
                var gr = UIKit.Shape(node, "Dessin", 0, 0, fw + 6, mast + 3, new Rect(0, 0, fw + 6, mast + 3));
                var top = new Vector2(2, 1);
                Color fill = hot ? DueRed : Navy;
                gr.Line(top, top + new Vector2(0, mast), 2f, Ink);
                var cloth = new[] { top, top + new Vector2(fw, fh / 2), top + new Vector2(0, fh) };
                gr.Polygon(cloth, fill);
                gr.Polyline(cloth, 1.2f, Ink, 0, 0, true);
                var n = UIKit.LabelAt(node, g.Count().ToString(), inter, hot ? 15 : 12, Cream, 3, 1, fw * 0.62f, fh, TextAnchor.MiddleCenter, FontStyle.Bold);
                n.raycastTarget = false;
            }
        }

        // 30 nov. (soir, Gabriel) : à la place des fanions, sous chaque jour d'échéance, le visage du voyageur qui doit arriver ce
        // jour-là ; s'ils sont plusieurs, un rond avec leur nombre. Au survol, une étiquette les montre (visage et nom).
        // Le jour du voyageur choisi ou survolé : cerclé de rouge et plus grand. (Reglages.VisagesSemainier : false, les fanions.)
        void VisagesJour(RectTransform root, Dictionary<int, Vector2> dayC, float rowY)
        {
            var red = calFocus ?? hoverPax ?? (letterOpen ? Reading : null) ?? Chosen;
            var inter = FontLib.Get(FontLib.Inter);
            foreach (var g in s.Waiting.Concat(red != null && !s.Waiting.Contains(red) ? new[] { red } : new Traveler[0]).GroupBy(t => t.Delai))
            {
                // un samedi ou un dimanche, juste après le vendredi (comme les fanions)
                if (!dayC.TryGetValue(g.Key, out var c))
                {
                    int prev = dayC.Keys.Where(k => k < g.Key && k >= g.Key - 2).DefaultIfEmpty(-1).Max();
                    if (prev < 0) continue;
                    c = dayC[prev] + new Vector2(18 + (g.Key - prev) * 14, 0);
                }
                var who = g.ToList();
                bool hot = red != null && red.Delai == g.Key;
                float d = hot ? Reglages.VisageJourChoisi : Reglages.VisageJour;
                var node = UIKit.Place(UIKit.Node("Visages du jour " + g.Key + (hot ? " (choisi)" : ""), root), c.x - d / 2, rowY + 1, d, d);
                Color ring = hot ? DueRed : Ink;
                if (who.Count == 1) FaceDisc(node, who[0], d, ring, hot ? 3f : 2f);
                else
                {
                    var gr = UIKit.Stretch(UIKit.Node("Rond", node)).gameObject.AddComponent<ShapeGraphic>();
                    gr.viewBox = new Rect(0, 0, d, d);
                    gr.Circle(new Vector2(d / 2, d / 2), d / 2 - 1, hot ? DueRed : Navy);
                    gr.Ring(new Vector2(d / 2, d / 2), d / 2 - 1.5f, Ink, 2f);
                    gr.raycastTarget = false;
                    var n = UIKit.Stretch(UIKit.Label(node, who.Count.ToString(), inter, hot ? 17 : 14, Cream, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                    n.GetComponent<Text>().raycastTarget = false;
                }
                // la zone du survol, et l'étiquette des voyageurs de ce jour
                UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
                var tip = VisagesTip(node, who, d);
                node.gameObject.AddComponent<TipHover>().tip = tip;
            }
        }

        // Un visage dans un rond (comme le médaillon tenu) ; sans dessin, l'initiale sur un rond d'encre.
        void FaceDisc(RectTransform parent, Traveler t, float d, Color ring, float ringW)
        {
            var g = UIKit.Stretch(UIKit.Node("Rond", parent)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            var c = new Vector2(d / 2, d / 2);
            g.raycastTarget = false;
            var face = Face(t);
            if (face == null)
            {
                g.Circle(c, d / 2 - 1, Ink);
                g.Ring(c, d / 2 - ringW / 2, ring, ringW);
                var l = UIKit.Stretch(UIKit.Label(parent, t.Who.Substring(0, 1).ToUpperInvariant(), FontLib.Get(FontLib.Inter), Mathf.RoundToInt(d * 0.5f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                l.GetComponent<Text>().raycastTarget = false;
                return;
            }
            g.Circle(c, d / 2 - 1, Color.white);
            float m = d - 2 * ringW - 1;
            var mask = UIKit.Stretch(UIKit.Node("Masque", parent), ringW + 0.5f, ringW + 0.5f, ringW + 0.5f, ringW + 0.5f);
            var mg = mask.gameObject.AddComponent<ShapeGraphic>();
            mg.viewBox = new Rect(0, 0, m, m);
            mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
            mg.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            MelissaArt.FaceIn(mask, face, m);
            // l'anneau par-dessus le visage
            var rg = UIKit.Stretch(UIKit.Node("Anneau", parent)).gameObject.AddComponent<ShapeGraphic>();
            rg.viewBox = new Rect(0, 0, d, d);
            rg.Ring(c, d / 2 - ringW / 2, ring, ringW);
            rg.raycastTarget = false;
        }

        // L'étiquette du survol : une ligne par voyageur, son visage et son nom, sous le rond.
        GameObject VisagesTip(RectTransform node, List<Traveler> who, float d)
        {
            const float row = 30, fd = 24, size = 20;
            float tw = who.Max(t => UIKit.TextWidth(t.Who, Hand, (int)size, HandStyle));
            float w = tw + fd + 30, h = who.Count * row + 10;
            var box = UIKit.MakeBox(node, "Voyageurs du jour", d / 2 - w / 2, d + 6, w, h, EraTheme.Hex("#F6EFDF"), EraTheme.Hex("#7A5A3A"), 1.5f, 0, Ink);
            for (int i = 0; i < who.Count; i++)
            {
                var face = UIKit.Place(UIKit.Node("Visage", box.Content), 8, 5 + i * row + (row - fd) / 2, fd, fd);
                FaceDisc(face, who[i], fd, Ink, 1.5f);
                var l = UIKit.LabelAt(box.Content, who[i].Who, Hand, (int)size, Ink, 8 + fd + 8, 5 + i * row, tw + 10, row, TextAnchor.MiddleLeft, HandStyle);
                l.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            foreach (var gr in box.Root.GetComponentsInChildren<Graphic>()) gr.raycastTarget = false;
            Hover.AboveAll(box.Root.gameObject);
            box.Root.gameObject.SetActive(false);
            return box.Root.gameObject;
        }

        // ---------------------------------------------------------------- bloc 6 : la feuille de route

        // (30 nov. : la nouvelle feuille est dans GameView.FeuilleDeRoute.cs ; celle-ci reste derrière Reglages.FeuilleIllustree = false)
        void OpenRoadSheetAncienne()
        {
            if (s == null || map == null) return;
            CloseTripCard();
            CloseModal();
            var chosen = Chosen;
            modal = UIKit.Stretch(UIKit.Node("Feuille de route", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.78f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => CloseModal();

            // les lignes : trajets du jour (leurs passagers), puis le comptoir, puis ceux qui reviennent demain
            var rows = new List<(Traveler t, Route r)>();
            foreach (var r in s.Routes) foreach (var p in r.Pax) rows.Add((p, r));
            foreach (var t in s.Waiting.Where(t => !t.OnBench)) rows.Add((t, null));
            foreach (var t in s.Waiting.Where(t => t.OnBench)) rows.Add((t, null));

            int first = s.Day, nDays = Mathf.Min(10, Mathf.Max(1, s.Era.dates.Count - first + 1));
            const float bw = 1500, pad = 28, left = 430, top = 100, rowH = 78, foot = 92;
            float colW = (bw - 2 * pad - left) / nDays;
            int shown = Mathf.Min(rows.Count, 8);
            float bh = top + Mathf.Max(1, shown) * rowH + foot + 10;
            var panel = UIKit.Place(UIKit.Node("Feuille", modal), (SW - bw) / 2, Mathf.Max(10, (SH - bh) / 2), bw, bh);
            UIKit.Stretch(UIKit.Rect(panel, "Ombre", new Color(0, 0, 0, 0.3f)).rectTransform, 6, 8, -6, -8);
            UIKit.Stretch(UIKit.Rect(panel, "Bord", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(panel, "Papier", LetterPaper).rectTransform, 3, 3, 3, 3);
            UIKit.LabelAt(panel, "Feuille de route", Title, 44, Ink, pad, 8, 600, 54, TextAnchor.MiddleLeft);
            var close = UIKit.LabelAt(panel, "×", Title, 44, Ink, bw - 60, 4, 50, 50, TextAnchor.MiddleCenter);
            close.raycastTarget = true;
            Pointer.On(close.gameObject).Click = _ => CloseModal();

            var g = UIKit.Shape(panel, "Grille", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
            float gx0 = pad + left;
            var inter = FontLib.Get(FontLib.Inter);
            // les colonnes des jours
            for (int i = 0; i < nDays; i++)
            {
                int d = first + i;
                float cx = gx0 + i * colW;
                bool open = s.IsOpen(d);
                if (d == s.Day) g.Box(cx, top - 34, colW, bh - top + 34 - foot, new Color(Reglages.Dore.r, Reglages.Dore.g, Reglages.Dore.b, 0.18f), Color.clear, 0);
                else if (!open) g.Box(cx, top - 34, colW, bh - top + 34 - foot, new Color(0, 0, 0, 0.07f), Color.clear, 0);
                g.Line(new Vector2(cx, top - 34), new Vector2(cx, bh - foot), 1f, new Color(0, 0, 0, 0.18f));
                var lbl = UIKit.LabelAt(panel, ShortDayG(d), inter, 20, open ? Ink : EraTheme.Hex("#8C8070"), cx, top - 34, colW, 28, TextAnchor.MiddleCenter, d == s.Day ? FontStyle.Bold : FontStyle.Normal);
                lbl.raycastTarget = false;
            }
            float DayX(int d) => gx0 + Mathf.Clamp(d - first, 0, nDays) * colW;

            for (int k = 0; k < shown; k++)
            {
                var (t, r) = rows[k];
                float ry = top + k * rowH;
                bool isChosen = t == chosen;
                if (k > 0) g.Line(new Vector2(pad, ry), new Vector2(bw - pad, ry), 1f, new Color(0, 0, 0, 0.12f));
                // à gauche : nom, ville, places, véhicules et compagnons
                string who = t.Who + " → " + s.Era.NomVille(t.Ville) + (t.Places > 1 ? " · " + t.Places + " places" : "");
                string with = r == null ? "" : string.Join(" + ", r.Legs.Select(l => l.Card).Distinct().Select(c => c.Name))
                    + (r.Pax.Count > 1 ? " · avec " + string.Join(", ", r.Pax.Where(p => p != t).Select(p => p.Who)) : "");
                var n1 = UIKit.LabelAt(panel, who, inter, 19, isChosen ? DueRed : Ink, pad, ry + 4, left - 12, 46, TextAnchor.UpperLeft, FontStyle.Bold);
                n1.horizontalOverflow = HorizontalWrapMode.Wrap;
                n1.lineSpacing = 0.9f;
                if (with != "") { var w2 = UIKit.LabelAt(panel, with, inter, 16, EraTheme.Hex("#444444"), pad, ry + 52, left - 12, 22, TextAnchor.MiddleLeft); w2.horizontalOverflow = HorizontalWrapMode.Overflow; }
                // la date limite : un trait pointillé vertical et un petit fanion
                if (t.Delai >= first && t.Delai < first + nDays)
                {
                    float fx = DayX(t.Delai) + colW * 0.85f;
                    var fc = isChosen ? DueRed : Navy;
                    g.Polyline(new List<Vector2> { new Vector2(fx, ry + 4), new Vector2(fx, ry + rowH - 4) }, 1.6f, fc, 4, 3);
                    g.Polygon(new List<Vector2> { new Vector2(fx, ry + 4), new Vector2(fx + 14, ry + 9), new Vector2(fx, ry + 14) }, fc);
                }
                float by = ry + 22;
                if (r == null)
                {
                    var why = UIKit.LabelAt(panel, t.OnBench ? "revient demain" : "pas encore organisé", inter, 18, t.OnBench ? DueRed : EraTheme.Hex("#6E6E6E"),
                        gx0 + 8, ry + 10, colW * 6, 40, TextAnchor.MiddleLeft, FontStyle.Italic);
                    why.raycastTarget = false;
                    continue;
                }
                // la barre, coupée par tronçon jusqu'à sa ville, dans la couleur du terrain
                int stop = r.Legs.FindIndex(l => l.To == t.Ville);
                int last = stop >= 0 ? stop : r.Legs.Count - 1;
                for (int i = 0; i <= last; i++)
                {
                    var l = r.Legs[i];
                    float a = DayX(l.Dep), b = DayX(l.Dep + l.Days);
                    if (b <= a) continue;
                    var col = l.Edge.type == "rail" ? EraTheme.Hex("#5A2A3A") : MapView.TypeColor(l.Edge.type);
                    g.Box(a + 2, by - 8, b - a - 4, 16, col, Ink, 1f);
                }
                int arr = r.Legs[last].Dep + r.Legs[last].Days - 1;
                int diff = t.Delai - arr;
                bool ok = stop >= 0 && diff >= 0;
                string under = stop < 0 ? "descend à " + s.Era.NomVille(r.End) + " · pas jusqu’à sa ville"
                    : "arrive " + ShortDayG(arr) + " · " + (diff < 0 ? "en retard " + (diff == -1 ? "d’un jour" : "de " + -diff + " jours")
                        : diff == 0 ? "à l’heure, juste" : "à l’heure, " + (diff == 1 ? "un jour" : diff + " jours") + " d’avance");
                int billets = 0, bonus = 0, frais = 0;
                int gain = RouteBuilder.Profit(s, r, out billets, out bonus, out frais);
                if (gain < 0) under += "   ·   le trajet rapporte " + gain + " F : " + billets + " F de billets, " + frais + " F de frais";
                var u = UIKit.LabelAt(panel, under, inter, 17, ok ? StatAmeliore : DueRed, DayX(r.Legs[0].Dep) + 2, by + 12, bw - pad - DayX(r.Legs[0].Dep), 22, TextAnchor.MiddleLeft, FontStyle.Bold);
                u.horizontalOverflow = HorizontalWrapMode.Overflow;
                u.raycastTarget = false;
                // un clic sur la ligne : la feuille se referme, la fiche du véhicule s'ouvre sur la carte
                var zone = UIKit.Place(UIKit.Rect(panel, "Ligne de " + t.Who, Color.clear, true).rectTransform, pad, ry, bw - 2 * pad, rowH);
                var route = r;
                Pointer.On(zone.gameObject).Click = _ => { CloseModal(); if (s.Routes.Contains(route)) OpenTripCard(route); };
            }
            if (rows.Count > shown)
                UIKit.LabelAt(panel, "et " + (rows.Count - shown) + " autres", inter, 15, EraTheme.Hex("#555555"), pad, top + shown * rowH - 2, left, 20, TextAnchor.MiddleLeft);

            // en bas : la légende et ce soir
            float fy = bh - foot + 14;
            g.Line(new Vector2(pad, bh - foot), new Vector2(bw - pad, bh - foot), 1.4f, Ink);
            float lx = pad;
            foreach (var (name, type) in new[] { ("route", "road"), ("rail", "rail"), ("eau", "sea") })
            {
                var col = type == "rail" ? EraTheme.Hex("#5A2A3A") : MapView.TypeColor(type);
                g.Box(lx, fy + 6, 30, 14, col, Ink, 1f);
                UIKit.LabelAt(panel, name, inter, 18, Ink, lx + 36, fy, 70, 26, TextAnchor.MiddleLeft);
                lx += 120;
            }
            g.Polygon(new List<Vector2> { new Vector2(lx, fy + 4), new Vector2(lx + 14, fy + 9), new Vector2(lx, fy + 14) }, Navy);
            UIKit.LabelAt(panel, "date limite (rouge : le voyageur choisi)", inter, 18, Ink, lx + 20, fy, 420, 26, TextAnchor.MiddleLeft);
            int tb = 0, tf = 0, tg = 0;
            foreach (var r in s.Routes) { tg += RouteBuilder.Profit(s, r, out var b1, out var bo, out var f1); tb += b1 + bo; tf += f1; }
            var tonight = UIKit.LabelAt(panel, "Ce soir : billets " + tb + " F · frais " + tf + " F · total " + (tg >= 0 ? "+" : "") + tg + " F",
                Title, 30, Ink, bw - pad - 620, fy - 6, 620, 40, TextAnchor.MiddleRight);
            tonight.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
    }
}
