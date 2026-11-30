using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (Gabriel, d'après la piste 3 de Sophie, « la remise des véhicules ») : la cour, à droite de la carte
    // (disposition Reglages.Cour). Un véhicule par trajet posé, sur deux colonnes, comme dans la maquette :
    // - son nom (« Diligence », « Voilier + Cavalier ») et son petit dessin ;
    // - son chemin (« Bruxelles → Gand ») ;
    // - ses places : pris (l'initiale du passager), libres (dorées si le voyageur choisi peut y monter ; un clic l'y fait monter) ;
    // - une ligne par passager : « Le baron · arrive jeu. 5 », en vert à l'heure, en rouge en retard.
    // Un clic sur le véhicule ouvre sa fiche sur la carte (GameView.Fiche.cs). Le matin, le casier prend sa place.
    public partial class GameView
    {
        RectTransform cour;
        // 30 nov. (soir, Gabriel) : les cartes des véhicules, pour y lâcher un voyageur glissé (Draggable, GameView.cs)
        readonly Dictionary<Route, RectTransform> courCartes = new Dictionary<Route, RectTransform>();

        // Un texte d'une ligne qui rétrécit (jusqu'à min) pour tenir dans sa case, au lieu d'en déborder.
        static void Shrink(Text t, int min)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(min, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
        }

        // Le véhicule de la cour sous ce point de l'écran, ou null.
        Route CourRouteUnder(Vector2 screen)
        {
            if (!CourVisible) return null;
            foreach (var kv in courCartes)
            {
                if (kv.Value == null || !s.Routes.Contains(kv.Key)) continue;
                var cam = kv.Value.GetComponentInParent<Canvas>()?.worldCamera;
                if (RectTransformUtility.RectangleContainsScreenPoint(kv.Value, screen, cam)) return kv.Key;
            }
            return null;
        }

        static readonly Color CourFond = EraTheme.Hex("#D9CBAE"), CourBord = EraTheme.Hex("#8C5E2E"), CourPointille = EraTheme.Hex("#A98458");

        // 30 nov. (Sophie : « le fond à droite n'est pas joli ») : la cour est aussi là le matin (vide), le panneau encadré de bois
        bool CourVisible => Ill && Reglages.Cour && cour != null && s != null && s.Phase == Phase.Day;

        void RenderCour()
        {
            if (cour == null) return;
            UIKit.Clear(cour);
            courCartes.Clear();
            if (!CourVisible) return;
            var r0 = IlCour;
            var root = UIKit.Place(UIKit.Node("Panneau de la cour", cour), r0.x, r0.y, r0.width, r0.height);
            // le panneau : un papier beige, bord brun, un peu arrondi
            var bg = UIKit.Shape(root, "Fond", 0, 0, r0.width, r0.height, new Rect(0, 0, r0.width, r0.height));
            if (Reglages.CourCadre)
            {
                FrPill(bg, 0, 0, r0.width, r0.height, 14, WoodDark, Ink, 2.5f);
                FrPill(bg, 9, 9, r0.width - 18, r0.height - 18, 10, FrPaper, EraTheme.Hex("#8A6A3A"), 1.6f);
            }
            else RoundBox(bg, 2, 2, r0.width - 4, r0.height - 4, 8, CourFond, 3);
            bg.raycastTarget = false;
            const float pad = 14;
            var t = UIKit.LabelAt(root, "La cour", Title, 34, LetterInk, pad + (Reglages.CourCadre ? 6 : 0), Reglages.CourCadre ? 10 : 4, 200, 42, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var chosen = Chosen;
            var joinable = chosen != null ? JoinableRoutes() : null;
            string hint = s.Routes.Count == 0 ? "" : chosen == null ? "Clique un véhicule pour voir sa fiche."
                : joinable != null && joinable.Count > 0 ? "Clique une place dorée pour faire monter " + chosen.Who + "."
                : "Aucun véhicule de la cour ne peut emmener " + chosen.Who + ".";
            if (hint != "")
            {
                // (30 nov. soir, cour plus mince : sur deux lignes, et plus petit s'il le faut)
                var h = UIKit.LabelAt(root, hint, Hand, 18, LetterInk, 120, 4, r0.width - 120 - pad, 44, TextAnchor.MiddleRight, HandStyle);
                h.horizontalOverflow = HorizontalWrapMode.Wrap;
                h.resizeTextForBestFit = true; h.resizeTextMinSize = 12; h.resizeTextMaxSize = 18;
            }
            float top = 52;
            var routes = s.Routes.Where(x => x.Legs.Count > 0).ToList();
            if (routes.Count == 0)
            {
                var e = UIKit.LabelAt(root, Choosing ? "Les véhicules du jour viendront ici." : "Personne dans la cour.\nGlisse un ticket sur la carte pour sortir un véhicule.", Hand, 24,
                    new Color(LetterInk.r, LetterInk.g, LetterInk.b, 0.7f), pad, top + 20, r0.width - 2 * pad, 80, TextAnchor.UpperCenter, HandStyle);
                e.horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }
            // 30 nov. (soir, Gabriel : « moins de place, une seule colonne ») : les véhicules l'un sous l'autre, en cartes basses
            const float gap = 8;
            float cw = r0.width - 2 * pad, y = top;
            foreach (var r in routes)
            {
                if (y > r0.height - pad - 40) break;   // plus de place : les suivants restent sur la carte
                y += CourVehicle(root, r, pad, y, cw, joinable != null && joinable.Contains(r)) + gap;
            }
        }

        // Un véhicule de la cour, en carte basse (30 nov. soir) : en haut, son nom et son chemin sur une ligne, son petit dessin à
        // droite ; dessous, ses places à gauche et une ligne par passager à côté. Rend sa hauteur.
        float CourVehicle(RectTransform parent, Route r, float x, float y, float w, bool joinable)
        {
            const float pad = 10, top = 36, lineH = 18, seat = 30;
            var pax = r.Pax.ToList();
            int lines = Mathf.Clamp(pax.Count, 1, 3);
            // les passagers à côté des places s'il reste assez de largeur, sinon dessous (beaucoup de places, cour étroite)
            int shownSeats = Mathf.Min(6, Mathf.Max(1, r.Legs[0].Seats)) + (r.Legs[0].Seats > 6 ? 1 : 0);
            bool below = w - (pad + 6 + shownSeats * (seat + 6)) - pad < 170;
            float h = below ? top + seat + 4 + lines * lineH + 6 : top + Mathf.Max(seat, lines * lineH) + 8;
            var box = UIKit.Place(UIKit.Node("Véhicule de la cour " + r.Id, parent), x, y, w, h);
            courCartes[r] = box;
            // un voyageur glissé au-dessus : un cadre doré (il montera si on le lâche)
            bool vise = hold.Pax != null && hold.HoverRoute == r;
            if (vise)
            {
                var halo = UIKit.Shape(box, "Cadre doré", -6, -6, w + 12, h + 12, new Rect(0, 0, w + 12, h + 12));
                RoundBox(halo, 1, 1, w + 10, h + 10, 9, Reglages.Dore, 0);
                halo.raycastTarget = false;
            }
            var g = UIKit.Shape(box, "Emplacement", 0, 0, w, h, new Rect(0, 0, w, h));
            RoundBox(g, 1, 1, w - 2, h - 2, 6, LetterPaper, 2);
            g.raycastTarget = true;
            // un trait de la couleur du trajet à gauche, pour le retrouver sur la carte
            var col = th != null && th.RouteColors != null && th.RouteColors.Length > 0 ? th.Route(r.Color) : CourBord;
            UIKit.Place(UIKit.Rect(box, "Couleur du trajet", col).rectTransform, 2, 2, 6, h - 4);
            float left = pad + 6;
            var font = FontLib.Get(FontLib.Inter);
            var cards = r.Legs.Select(l => l.Card).Where(c => c != null).Distinct().ToList();
            // le petit dessin du premier véhicule, en haut à droite
            var art = map != null && cards.Count > 0 ? map.VehicleArtOf?.Invoke(cards[0]) : null;
            float artW = 0;
            if (art != null)
            {
                const float ah = 28;
                artW = Mathf.Min(56, ah * art.Src.width / art.Src.height);
                var img = MelissaArt.Image(box, art, w - pad - artW, 5, artW, ah, "Dessin");
                img.raycastTarget = false;
            }
            // le nom et le chemin, sur la même ligne
            string title = string.Join(" + ", cards.Select(c => c.Name));
            float nameW = Mathf.Min(UIKit.TextWidth(title, Title, 24, FontStyle.Normal) + 6, (w - left - pad - artW) * 0.5f);
            var name = UIKit.LabelAt(box, title, Title, 24, LetterInk, left, 3, nameW, 30, TextAnchor.MiddleLeft);
            Shrink(name, 14);
            string path = string.Join(" → ", r.Cities().Select(c => s.Era.NomVille(c)));
            var pl = UIKit.LabelAt(box, path, Hand, 20, EraTheme.Hex("#1F5FA8"), left + nameW + 8, 5, w - left - nameW - 8 - pad - artW - 4, 28, TextAnchor.MiddleLeft, HandStyle);
            Shrink(pl, 13);

            // les places du premier tronçon
            float sy = top;
            int cap = r.Legs[0].Seats;
            // une place par siège occupé (une famille en prend plusieurs)
            var seated = r.Pax.SelectMany(p => Enumerable.Repeat(p, Mathf.Max(1, p.Places))).ToList();
            int maxSeats = Mathf.Min(6, Mathf.Max(1, cap));   // au-delà de 6 : « +n »
            for (int k = 0; k < cap && k < maxSeats; k++)
            {
                var one = UIKit.Place(UIKit.Node("Place " + (k + 1), box), left + k * (seat + 6), sy, seat, seat);
                var sg = UIKit.Stretch(UIKit.Node("Rond", one)).gameObject.AddComponent<ShapeGraphic>();
                sg.viewBox = new Rect(0, 0, seat, seat);
                var c = new Vector2(seat / 2, seat / 2);
                if (k < seated.Count)
                {
                    // 30 nov. (soir, Gabriel) : le visage du passager dans sa place (comme le médaillon tenu), sinon son initiale
                    var who = seated[k];
                    sg.Circle(c, seat / 2 - 1, Color.white);
                    sg.Ring(c, seat / 2 - 1.5f, Ink, 2.5f);
                    sg.raycastTarget = false;
                    var face = Face(who);
                    if (face != null)
                    {
                        float m = seat - 5;
                        var mask = UIKit.Stretch(UIKit.Node("Masque", one), 2.5f, 2.5f, 2.5f, 2.5f);
                        var mg = mask.gameObject.AddComponent<ShapeGraphic>();
                        mg.viewBox = new Rect(0, 0, m, m);
                        mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                        mg.raycastTarget = false;
                        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                        MelissaArt.FaceIn(mask, face, m);
                    }
                    else
                    {
                        sg.Circle(c, seat / 2 - 1, Ink);
                        UIKit.Stretch(UIKit.Label(one, who.Who.Substring(0, 1).ToUpperInvariant(), font, 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                    }
                    continue;
                }
                var ring = new List<Vector2>();
                for (int i = 0; i < 24; i++) { float a = i / 24f * Mathf.PI * 2; ring.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (seat / 2 - 2)); }
                var rc = joinable ? Reglages.Dore : Ink;
                if (joinable) sg.Circle(c, seat / 2 - 2, new Color(Reglages.Dore.r, Reglages.Dore.g, Reglages.Dore.b, 0.35f));
                sg.Polyline(ring, joinable ? 2.6f : 1.8f, rc, 4, 3, true);
                sg.Line(c + new Vector2(-5, 0), c + new Vector2(5, 0), 2f, rc);
                sg.Line(c + new Vector2(0, -5), c + new Vector2(0, 5), 2f, rc);
                sg.raycastTarget = true;
                var route = r;
                Pointer.On(one.gameObject).Click = _ => { ClickSeat(route, null); };
            }
            float seatsEnd = left + maxSeats * (seat + 6);
            if (cap > maxSeats) { UIKit.LabelAt(box, "+" + (cap - maxSeats), font, 14, Ink, seatsEnd, sy, 30, seat, TextAnchor.MiddleLeft, FontStyle.Bold); seatsEnd += 30; }

            // une ligne par passager, à droite des places (trois au plus)
            float lx = below ? left : seatsEnd + 6, lw = w - lx - pad;
            float ly = below ? sy + seat + 4 : sy + (Mathf.Max(seat, lines * lineH) - lines * lineH) / 2;
            int fit = lines;
            for (int i = 0; i < pax.Count && i < fit; i++)
            {
                var p = pax[i];
                string text;
                Color ink;
                if (i == fit - 1 && pax.Count > fit) { text = "… et " + (pax.Count - i) + " autres"; ink = Ink; }
                else
                {
                    int stop = r.Legs.FindIndex(l => l.To == p.Ville);
                    if (stop < 0) { text = p.Who + " · pas jusqu’à sa ville"; ink = DueRed; }
                    else
                    {
                        int arr = r.Legs[stop].Dep + r.Legs[stop].Days - 1;
                        bool ok = arr <= p.Delai;
                        text = p.Who + " · arrive " + DayAndDate(arr) + (ok ? "" : " · en retard");
                        ink = ok ? StatAmeliore : DueRed;
                    }
                }
                var l = UIKit.LabelAt(box, text, font, 14, ink, lx, ly, lw, lineH, TextAnchor.MiddleLeft, FontStyle.Bold);
                Shrink(l, 10);   // 30 nov. (soir, Gabriel) : un nom trop long rétrécit, sans déborder de la carte
                ly += lineH;
            }
            if (pax.Count == 0)
                UIKit.LabelAt(box, "personne à bord", Hand, 18, new Color(Ink.r, Ink.g, Ink.b, 0.55f), lx, below ? sy + seat + 4 : sy, lw, below ? lineH : seat, TextAnchor.MiddleLeft, HandStyle);

            // survol : il se soulève un peu ; clic : sa fiche s'ouvre sur la carte
            var hv = Hover.On(box);
            hv.offset = new Vector2(0, 4);
            hv.scale = 1.02f;
            var rr = r;
            hv.onClick = () => { if (Playing && s.Routes.Contains(rr)) OpenTripCard(rr); };
            return h;
        }
    }
}
