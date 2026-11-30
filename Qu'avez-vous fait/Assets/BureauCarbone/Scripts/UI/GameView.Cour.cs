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

        bool CourVisible => Ill && Reglages.Cour && cour != null && s != null && s.Phase == Phase.Day && !Choosing;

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
            RoundBox(bg, 2, 2, r0.width - 4, r0.height - 4, 8, CourFond, 3);
            bg.raycastTarget = false;
            const float pad = 14;
            var t = UIKit.LabelAt(root, "La cour", Title, 34, LetterInk, pad, 4, 200, 42, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var chosen = Chosen;
            var joinable = chosen != null ? JoinableRoutes() : null;
            string hint = s.Routes.Count == 0 ? "" : chosen == null ? "Clique un véhicule pour voir sa fiche."
                : joinable != null && joinable.Count > 0 ? "Clique une place dorée pour faire monter " + chosen.Who + "."
                : "Aucun véhicule de la cour ne peut emmener " + chosen.Who + ".";
            if (hint != "")
            {
                var h = UIKit.LabelAt(root, hint, Hand, 20, LetterInk, 140, 10, r0.width - 140 - pad, 32, TextAnchor.MiddleRight, HandStyle);
                h.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            float top = 52;
            var routes = s.Routes.Where(x => x.Legs.Count > 0).ToList();
            if (routes.Count == 0)
            {
                var e = UIKit.LabelAt(root, "Personne dans la cour.\nGlisse un ticket sur la carte pour sortir un véhicule.", Hand, 24,
                    new Color(LetterInk.r, LetterInk.g, LetterInk.b, 0.7f), pad, top + 20, r0.width - 2 * pad, 80, TextAnchor.UpperCenter, HandStyle);
                e.horizontalOverflow = HorizontalWrapMode.Wrap;
                return;
            }
            const float gap = 12;
            int rows = (routes.Count + 1) / 2;
            float cw = (r0.width - 2 * pad - gap) / 2;
            float ch = Mathf.Min(180, (r0.height - top - pad - gap * (rows - 1)) / rows);
            for (int i = 0; i < routes.Count; i++)
            {
                float x = pad + (i % 2) * (cw + gap), y = top + (i / 2) * (ch + gap);
                CourVehicle(root, routes[i], x, y, cw, ch, joinable != null && joinable.Contains(routes[i]));
            }
        }

        // Un véhicule de la cour : son emplacement en pointillés, la carte du véhicule dedans.
        void CourVehicle(RectTransform parent, Route r, float x, float y, float w, float h, bool joinable)
        {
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
            // un trait de la couleur du trajet en haut, pour le retrouver sur la carte
            var col = th != null && th.RouteColors != null && th.RouteColors.Length > 0 ? th.Route(r.Color) : CourBord;
            UIKit.Place(UIKit.Rect(box, "Couleur du trajet", col).rectTransform, 2, 2, w - 4, 6);
            const float pad = 10;
            var font = FontLib.Get(FontLib.Inter);
            var cards = r.Legs.Select(l => l.Card).Where(c => c != null).Distinct().ToList();
            // le petit dessin du premier véhicule, en haut à droite
            var art = map != null && cards.Count > 0 ? map.VehicleArtOf?.Invoke(cards[0]) : null;
            float artW = 0;
            if (art != null)
            {
                const float ah = 36;
                artW = Mathf.Min(70, ah * art.Src.width / art.Src.height);
                var img = MelissaArt.Image(box, art, w - pad - artW, 12, artW, ah, "Dessin");
                img.raycastTarget = false;
            }
            var name = UIKit.LabelAt(box, string.Join(" + ", cards.Select(c => c.Name)), Title, 26, LetterInk, pad, 8, w - 2 * pad - artW - 4, 32, TextAnchor.MiddleLeft);
            Shrink(name, 16);
            string path = string.Join(" → ", r.Cities().Select(c => s.Era.NomVille(c)));
            var pl = UIKit.LabelAt(box, path, Hand, 20, EraTheme.Hex("#1F5FA8"), pad, 38, w - 2 * pad, 24, TextAnchor.MiddleLeft, HandStyle);
            Shrink(pl, 13);

            // les places du premier tronçon
            const float seat = 30;
            float sy = 66;
            int cap = r.Legs[0].Seats;
            // une place par siège occupé (une famille en prend plusieurs)
            var seated = r.Pax.SelectMany(p => Enumerable.Repeat(p, Mathf.Max(1, p.Places))).ToList();
            int maxSeats = Mathf.Max(1, Mathf.FloorToInt((w - 2 * pad - 34 + 6) / (seat + 6)));   // la place du « +n » à la fin
            for (int k = 0; k < cap && k < maxSeats; k++)
            {
                var one = UIKit.Place(UIKit.Node("Place " + (k + 1), box), pad + k * (seat + 6), sy, seat, seat);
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
            if (cap > maxSeats) UIKit.LabelAt(box, "+" + (cap - maxSeats), font, 14, Ink, pad + maxSeats * (seat + 6), sy, 34, seat, TextAnchor.MiddleLeft, FontStyle.Bold);

            // une ligne par passager (autant qu'il en tient)
            float ly = sy + seat + 6;
            int fit = Mathf.Max(0, Mathf.FloorToInt((h - ly - 6) / 20));
            var pax = r.Pax.ToList();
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
                var l = UIKit.LabelAt(box, text, font, 14, ink, pad, ly, w - 2 * pad, 20, TextAnchor.MiddleLeft, FontStyle.Bold);
                Shrink(l, 10);   // 30 nov. (soir, Gabriel) : un nom trop long rétrécit, sans déborder de la carte
                ly += 20;
            }
            if (pax.Count == 0 && fit > 0)
                UIKit.LabelAt(box, "personne à bord", Hand, 18, new Color(Ink.r, Ink.g, Ink.b, 0.55f), pad, ly, w - 2 * pad, 20, TextAnchor.MiddleLeft, HandStyle);

            // survol : il se soulève un peu ; clic : sa fiche s'ouvre sur la carte
            var hv = Hover.On(box);
            hv.offset = new Vector2(0, 4);
            hv.scale = 1.02f;
            var rr = r;
            hv.onClick = () => { if (Playing && s.Routes.Contains(rr)) OpenTripCard(rr); };
        }
    }
}
