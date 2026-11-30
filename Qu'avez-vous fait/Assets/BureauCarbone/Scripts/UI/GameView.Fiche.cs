using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 29 nov. (soir, poser les trajets, bloc 4) : la fiche d'un véhicule posé. Un clic sur le véhicule l'ouvre à côté de lui
    // (le voyageur choisi y monte d'abord, s'il peut) ; elle se replie dès qu'on clique ailleurs (ou Échap) :
    // - les tickets du trajet (« Voilier + Cavalier ») et son chemin (« Bruxelles → Anvers → Gand ») ;
    // - les sièges du premier tronçon en grand : pris (l'initiale du passager), libres (« + », dorés si le voyageur choisi
    //   peut s'y asseoir ; un clic l'y fait monter) ; les places libres de chaque tronçon s'il y en a plusieurs ;
    // - une ligne par passager : « Le baron : arrive jeu. 5 · à l'heure » ;
    // - « rendre le dernier ticket » (comme le clic droit : le ticket revient en main, ceux qui allaient plus loin reviennent).
    public partial class GameView
    {
        Route tripCard;
        RectTransform tripLayer, tripCardRoot, tripCardRect;
        int tripCardFrame;
        bool tripPrevDown;

        // À chaque image : un appui hors de la fiche la replie (le clic passe quand même à ce qu'il y a dessous). Pas l'image
        // où elle s'ouvre (le clic qui l'a ouverte).
        void TickTripCard()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            bool down = m != null && m.leftButton.isPressed, pressed = down && !tripPrevDown;   // (comme GameController : wasPressedThisFrame peut manquer)
            tripPrevDown = down;
            if (!pressed || tripCardRect == null || tripCard == null || Time.frameCount == tripCardFrame) return;
            var cam = tripCardRect.GetComponentInParent<Canvas>()?.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint(tripCardRect, m.position.ReadValue(), cam)) CloseTripCard();
        }

        void OpenTripCard(Route r)
        {
            tripCard = r;
            tripCardFrame = Time.frameCount;
            RenderTripCard();
        }

        void CloseTripCard()
        {
            tripCard = null;
            if (tripCardRoot != null) Object.Destroy(tripCardRoot.gameObject);
            tripCardRoot = null;
            tripCardRect = null;
        }

        void RenderTripCard()
        {
            if (tripCardRoot != null) { Object.Destroy(tripCardRoot.gameObject); tripCardRoot = null; tripCardRect = null; }
            if (tripCard == null) return;
            if (s == null || map == null || s.Phase != Phase.Day || !s.Routes.Contains(tripCard) || tripCard.Legs.Count == 0 || !map.VehiclePos(tripCard, out var vp))
            {
                tripCard = null;
                return;
            }
            var r = tripCard;
            if (tripLayer == null)
            {
                tripLayer = UIKit.Stretch(UIKit.Node("Fiches des trajets", stage));
                tripLayer.SetSiblingIndex(dragLayer.GetSiblingIndex());
            }
            tripCardRoot = UIKit.Stretch(UIKit.Node("Fiche du trajet " + r.Id, tripLayer));
            // un clic ailleurs : la fiche se replie (TickTripCard), sans retenir ce clic

            var chosen = Chosen;
            bool joinable = chosen != null && JoinableRoutes()?.Contains(r) == true;
            var font = FontLib.Get(FontLib.Inter);
            string title = string.Join(" + ", r.Legs.Select(l => l.Card).Distinct().Select(c => c.Name));
            string path = string.Join(" → ", r.Cities().Select(c => s.Era.NomVille(c)));
            int cap0 = r.Legs[0].Seats;
            // une ligne par passager
            var lines = new List<(string text, Color ink)>();
            foreach (var p in r.Pax)
            {
                int stop = r.Legs.FindIndex(l => l.To == p.Ville);
                if (stop < 0) { lines.Add((p.Who + " : descend à " + s.Era.NomVille(r.End) + " · pas jusqu’à sa ville", DueRed)); continue; }
                int arr = r.Legs[stop].Dep + r.Legs[stop].Days - 1;
                bool ok = arr <= p.Delai;
                lines.Add((p.Who + " : arrive " + DayAndDate(arr) + " · " + (ok ? "à l’heure" : "en retard"), ok ? StatAmeliore : DueRed));
            }
            if (r.Pax.Count == 0) lines.Add(("Personne à bord pour l’instant.", EraTheme.Hex("#6E6E6E")));
            string perLeg = r.Legs.Count > 1
                ? "Places libres : " + string.Join(" · ", Enumerable.Range(0, r.Legs.Count).Select(i =>
                    s.Era.NomVille(r.Legs[i].From) + "→" + s.Era.NomVille(r.Legs[i].To) + " " + Mathf.Max(0, r.Legs[i].Seats - RouteBuilder.Seats(r, i))))
                : null;

            const float w = 420, pad = 16, seat = 34;
            var lineFont = FontLib.Get(FontLib.Inter);
            var lineH = lines.Select(l => 24f * Mathf.Max(1, Mathf.CeilToInt(UIKit.TextWidth(l.text, lineFont, 18, FontStyle.Bold) / (w - 2 * pad - 4)))).ToList();
            float h = pad + 34 + 28 + 10 + seat + 12 + (perLeg != null ? 24 : 0) + lineH.Sum() + lines.Count * 4 + 12 + 40 + pad;
            var lp = map.PlateauTo(tripLayer, vp);
            float x = Mathf.Clamp(lp.x + 70, -SW / 2 + 10, SW / 2 - w - 10), y = Mathf.Clamp(lp.y + h / 2, -SH / 2 + h + 10, SH / 2 - 10);
            var card = UIKit.Node("Fiche", tripCardRoot);
            tripCardRect = card;
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0, 1);
            card.anchoredPosition = new Vector2(x, y);
            card.sizeDelta = new Vector2(w, h);
            // 29 nov. (soir, Sophie : « pas très beau ») : un papier crème comme les lettres, bord brun fin, un peu penché
            card.localEulerAngles = new Vector3(0, 0, -1.2f);
            UIKit.Stretch(UIKit.Rect(card, "Ombre", new Color(0, 0, 0, 0.16f)).rectTransform, 6, 8, -6, -8);
            UIKit.Stretch(UIKit.Rect(card, "Bord", LetterInk, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(card, "Papier", LetterPaper).rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
            UIKit.Place(UIKit.Rect(card, "Filet", new Color(LetterInk.r, LetterInk.g, LetterInk.b, 0.35f)).rectTransform, pad, 50, w - 2 * pad, 1.2f);

            float cy = pad;
            var t1 = UIKit.LabelAt(card, title, Title, 32, LetterInk, pad, cy - 4, w - 2 * pad, 36, TextAnchor.MiddleLeft);
            t1.horizontalOverflow = HorizontalWrapMode.Overflow;
            cy += 34;
            UIKit.LabelAt(card, path, Hand, 26, LetterInk, pad, cy - 2, w - 2 * pad, 30, TextAnchor.MiddleLeft);
            cy += 28 + 10;

            // les sièges du premier tronçon, en grand
            var seatsNode = UIKit.Place(UIKit.Node("Sièges", card), pad, cy, w - 2 * pad, seat);
            var initials = r.Pax.SelectMany(p => Enumerable.Repeat(p.Who.Substring(0, 1).ToUpperInvariant(), Mathf.Max(1, p.Places))).ToList();
            for (int k = 0; k < cap0; k++)
            {
                float sx = k * (seat + 8);
                var one = UIKit.Place(UIKit.Node("Siège " + (k + 1), seatsNode), sx, 0, seat, seat);
                var g = UIKit.Stretch(UIKit.Node("Rond", one)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, seat, seat);
                var c = new Vector2(seat / 2, seat / 2);
                if (k < initials.Count)
                {
                    g.Circle(c, seat / 2 - 1, Ink);
                    UIKit.Stretch(UIKit.Label(one, initials[k], font, 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                    continue;
                }
                var ring = new List<Vector2>();
                for (int i = 0; i < 28; i++) { float a = i / 28f * Mathf.PI * 2; ring.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (seat / 2 - 2)); }
                var col = joinable ? Reglages.Dore : Ink;
                g.Polyline(ring, joinable ? 3f : 2f, col, 4, 3, true);
                g.Line(c + new Vector2(-7, 0), c + new Vector2(7, 0), 2.6f, col);
                g.Line(c + new Vector2(0, -7), c + new Vector2(0, 7), 2.6f, col);
                g.raycastTarget = true;
                var route = r;
                Pointer.On(one.gameObject).Click = _ => { ClickSeat(route, null); };
            }
            cy += seat + 12;
            if (perLeg != null)
            {
                var pl = UIKit.LabelAt(card, perLeg, font, 17, EraTheme.Hex("#555555"), pad, cy, w - 2 * pad, 22, TextAnchor.MiddleLeft);
                pl.horizontalOverflow = HorizontalWrapMode.Overflow;
                cy += 24;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var l = UIKit.LabelAt(card, lines[i].text, lineFont, 18, lines[i].ink, pad, cy, w - 2 * pad, lineH[i], TextAnchor.UpperLeft, FontStyle.Bold);
                l.horizontalOverflow = HorizontalWrapMode.Wrap;
                cy += lineH[i] + 4;
            }
            cy += 12;
            var rr = r;
            // le bouton : une petite pastille bleu nuit, comme « Finir la journée »
            var bt = UIKit.Place(UIKit.Node("Rendre le dernier ticket", card), pad, cy, 260, 38);
            var pg = UIKit.Shape(bt, "Pastille", 0, 0, 260, 38, new Rect(0, 0, 260, 38));
            RoundBox(pg, 1, 1, 258, 36, 17, Navy, 2);
            pg.raycastTarget = true;
            UIKit.Stretch(UIKit.Label(bt, "rendre le dernier ticket", Title, 24, Cream, TextAnchor.MiddleCenter).rectTransform);
            var bh2 = Hover.On(bt);
            bh2.scale = 1.05f;
            bh2.onClick = () =>
            {
                if (!Playing || !s.Routes.Contains(rr)) return;
                CloseTripCard();
                Apply(Sons.SiOk(RouteBuilder.Cut(s, rr, rr.Legs.Count - 1), Son.Retirer));
            };
        }

        // 30 nov. (Sophie : « si on clique sur un transport sur la carte, voir les personnes dedans ») : un véhicule déjà en route
        // (parti un soir d'avant) : une petite fiche avec ses passagers, leur ville et leur arrivée. Un clic ailleurs la referme.
        void OpenConvoyCard(List<Trip> trips)
        {
            if (s == null || trips == null || trips.Count == 0) return;
            CloseTripCard();
            CloseModal();
            modal = UIKit.Stretch(UIKit.Node("Fiche du véhicule en route", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(0, 0, 0, 0.15f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => CloseModal();
            var fell = FontLib.Get(FontLib.IMFell);
            var cards = trips.SelectMany(tr => tr.Legs.Select(l => l.Card)).Where(c => c != null).Distinct().Select(c => c.Name).ToList();
            float w = 620, lineH = 36, h = 96 + trips.Count * lineH;
            var p = UIKit.Place(UIKit.Node("Fiche", modal), (SW - w) / 2, (SH - h) / 2 - 60, w, h);
            UIKit.Stretch(UIKit.Rect(p, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 4, 6, -4, -6);
            UIKit.Stretch(UIKit.Rect(p, "Bord", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(p, "Papier", LetterPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            UIKit.LabelAt(p, "En route · " + string.Join(" + ", cards), Hand, 34, Ink, 20, 10, w - 40, 44, TextAnchor.MiddleLeft).raycastTarget = false;
            float y = 60;
            foreach (var tr in trips.OrderBy(x => x.ArrivalDay))
            {
                var t = tr.P;
                string state = tr.Transfer ? "attendra sa correspondance à " + s.Era.NomVille(tr.Dest)
                    : tr.WrongCity ? "descend à " + s.Era.NomVille(tr.Dest) + " (pas sa ville)"
                    : tr.ArrivalDay <= t.Delai ? "à l’heure" : "en retard";
                var line = UIKit.LabelAt(p, t.Who + " → " + s.Era.NomVille(t.Ville) + " · arrive " + ShortDayG(tr.ArrivalDay) + " soir · " + state,
                    fell, 22, tr.WrongCity || (!tr.Transfer && tr.ArrivalDay > t.Delai) ? DueRed : Ink, 24, y, w - 48, lineH, TextAnchor.MiddleLeft);
                line.raycastTarget = false;
                line.resizeTextForBestFit = true; line.resizeTextMinSize = 14; line.resizeTextMaxSize = 22;
                y += lineH;
            }
        }
    }
}
