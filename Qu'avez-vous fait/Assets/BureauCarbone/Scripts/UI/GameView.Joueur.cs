using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Finitions de la jam (27 nov.), bloc 1 : jouer plus simplement, en partant du voyageur choisi.
    // Les tickets de la main disent ce qu'ils feraient pour lui ; un clic sur un ticket possible le pose et le fait monter ;
    // au survol, le trajet se dessine en aperçu et son jour d'arrivée se marque au crayon sur le calendrier. Un trajet posé
    // où il peut monter s'encadre de vert ; au survol d'un trajet, les bordereaux qui peuvent y monter se soulèvent.
    public partial class GameView
    {
        static readonly Color Pencil = EraTheme.Hex("#6E6E6E");

        int calEstimate = -1;                      // le jour d'arrivée du ticket survolé (au crayon sur le calendrier)
        readonly Dictionary<Traveler, Hover> slipHovers = new Dictionary<Traveler, Hover>();
        Route liftRoute;                           // le trajet survolé : les bordereaux qui peuvent y monter sont soulevés
        readonly HashSet<Traveler> lifted = new HashSet<Traveler>();
        float liftUntil;

        // Le voyageur choisi au comptoir (celui dont la ville est en bleu), une fois sa lettre lue.
        Traveler Chosen
        {
            get
            {
                if (s == null || s.Phase != Phase.Day || letterOpen) return null;
                // 29 nov. (soir, « alléger ») : en 1840 illustré, le voyageur n'est choisi que par un clic sur son bordereau
                if (Ill && Reglages.ChoixAuClic) return selPax != null && s.Waiting.Contains(selPax) && !selPax.OnBench ? selPax : null;
                var t = WaitingRoom.Counter(s);
                if (t == null || (Wide && !Ill && !lettersRead.Contains(t))) return null;
                return t;
            }
        }

        // Ce que ce ticket ferait pour le voyageur choisi (null : pas un ticket de transport, ou personne de choisi).
        TicketOffer OfferOf(Card c)
        {
            if (c == null || c.Kind != CardKind.Transport || s.CardUsed(c)) return null;
            var t = Chosen;
            return t == null ? null : RouteBuilder.OfferFor(s, c, t);
        }

        // 29 nov. (bloc 5) : la demande dont les tickets disent le jour d'arrivée : le matin, la fiche cliquée ; pendant la
        // journée, le voyageur au guichet.
        Traveler LabelPax
        {
            get
            {
                if (s == null || s.Phase != Phase.Day) return null;
                if (Choosing) return selPax != null && s.Waiting.Contains(selPax) ? selPax : null;
                return Chosen;
            }
        }

        // 29 nov. (bloc 5, 1840 illustré) : le joueur veut savoir si le voyageur arrive à temps, pas une vitesse.
        //   « arrive mercredi » en vert si ce ticket seul l'amène avant sa date limite ; « arrive vendredi · en retard » en rouge ;
        //   ticket pâli s'il n'a pas assez de places ; « pas assez d'argent » en gris s'il l'amènerait mais que la caisse ne
        //   suffit pas ; rien s'il ne peut pas atteindre la ville à lui seul (le joueur peut encore l'enchaîner).
        // Le calcul est celui de la pose (RouteBuilder.OfferFor : plus court chemin depuis Bruxelles ou la correspondance,
        // lignes achetées et objets compris). x, y, w, h : où poser l'étiquette, en repère du parent.
        void ArrivalNote(RectTransform parent, RectTransform ticket, Card c, Traveler t, TicketOffer o, float x, float y, float w, float h, int size)
        {
            if (c == null || c.Kind != CardKind.Transport || t == null) return;
            if (o == null) o = RouteBuilder.OfferFor(s, c, t);
            if (o == null) return;
            string text; Color ink;
            if (o.Ok && !o.Partial)
            {
                text = "arrive " + s.Era.Weekday(o.Arrival) + (o.OnTime ? "" : " · en retard");
                ink = o.OnTime ? StatAmeliore : DueRed;
            }
            else if (!o.Ok && c.Seats < t.Places)
            {
                // 29 nov. (soir, bloc 1) : pâli, et la raison en mots
                DimTicket(ticket, Reglages.TicketImpossibleOpacite);
                text = c.Seats + (c.Seats > 1 ? " places" : " place") + " : il en faut " + t.Places;
                ink = Reglages.TicketImpossibleRaison;
            }
            else if (!o.Ok && o.Why != null && o.Why.ToLowerInvariant().Contains("assez d’argent"))
            {
                text = "pas assez d’argent";
                ink = EraTheme.Hex("#6E6E6E");
            }
            else return;
            var note = UIKit.Node("Arrivée pour le voyageur", parent);
            note.anchorMin = note.anchorMax = new Vector2(0, 1);
            note.pivot = new Vector2(0.5f, 0.5f);
            note.sizeDelta = new Vector2(w, h);
            note.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2));
            note.localEulerAngles = new Vector3(0, 0, -1.5f);
            UIKit.Stretch(UIKit.Rect(note, "Ombre", new Color(0, 0, 0, 0.2f)).rectTransform, 2, 3, -2, -3);
            UIKit.Stretch(UIKit.Rect(note, "Bord", ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(note, "Papier", LetterPaper).rectTransform, 2, 2, 2, 2);
            // une seule ligne : l'écriture rapetisse jusqu'à tenir dans la largeur
            float textW = UIKit.TextWidth(text, Hand, size, FontStyle.Bold);
            int fs = textW > w - 10 ? Mathf.Max(11, Mathf.FloorToInt(size * (w - 10) / textW)) : size;
            var tx = UIKit.LabelAt(note, text, Hand, fs, ink, 4, 0, w - 8, h, TextAnchor.MiddleCenter, FontStyle.Bold);
            tx.horizontalOverflow = HorizontalWrapMode.Overflow;
            tx.raycastTarget = false;
            foreach (var g in note.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        // L'étiquette d'arrivée sur un ticket de la main (en bas, sur l'illustration, à gauche des nuages de fumée).
        void ArrivalOnTicket(RectTransform ticket, Card c, TicketOffer o = null)
        {
            var t = LabelPax;
            if (t == null) return;
            ArrivalNote(ticket, ticket, c, t, o, TicketW * 0.33f, TicketH - 50, TicketW * 0.42f, 42, 32);
        }

        // Sur la partie droite du ticket, un petit papier écrit à la main : « arrive mardi soir · à l'heure · +1 place »,
        // ou la raison s'il ne peut pas l'emmener (le ticket pâlit alors).
        void TicketNote(RectTransform ticket, TicketOffer o, bool dimIfImpossible)
        {
            string text;
            if (o.Ok)
            {
                // 28 nov. (soir) : la gare d'arrivée et le jour ; une étape (un ticket par tronçon) : « puis un autre ticket »
                string when = o.Partial ? "puis un autre ticket"
                    : o.OnTime ? "à l’heure" : "<color=#" + ColorUtility.ToHtmlStringRGB(DueRed) + ">en retard</color>";
                text = s.Era.NomVille(o.Station) + " · " + s.Era.Weekday(o.Arrival) + " soir\n" + when
                    + (!o.Partial && o.Spare > 0 ? " · +" + RouteBuilder.Places(o.Spare) : "");
            }
            else text = o.Why;
            float w = ticket.sizeDelta.x, h = ticket.sizeDelta.y;
            float nx = w * 0.40f, nw = w * 0.56f, nh = o.Ok ? 52 : 34, ny = h - nh - 8;
            var note = UIKit.Node("Note pour le voyageur", ticket);
            note.anchorMin = note.anchorMax = new Vector2(0, 1);
            note.pivot = new Vector2(0.5f, 0.5f);
            note.sizeDelta = new Vector2(nw, nh);
            note.anchoredPosition = new Vector2(nx + nw / 2, -(ny + nh / 2));
            note.localEulerAngles = new Vector3(0, 0, -1.2f);
            UIKit.Stretch(UIKit.Rect(note, "Ombre", new Color(0, 0, 0, 0.18f)).rectTransform, 2, 3, -2, -3);
            UIKit.Stretch(UIKit.Rect(note, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(note, "Papier", LetterPaper).rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
            // la raison d'un ticket impossible : en rouge foncé (1840 illustré)
            var noteInk = !o.Ok && Ill ? Reglages.TicketImpossibleRaison : Ink;
            var tx = UIKit.LabelAt(note, text, Hand, Reglages.NoteTicketTaille, noteInk, 8, 0, nw - 16, nh, TextAnchor.MiddleCenter, HandStyle);
            tx.supportRichText = true;
            tx.lineSpacing = 0.85f;
            tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 14; tx.resizeTextMaxSize = Reglages.NoteTicketTaille;
            tx.raycastTarget = false;
            if (!o.Ok && dimIfImpossible) DimTicket(ticket, Reglages.TicketImpossibleOpacite);
        }

        // Un clic sur un ticket possible : il se pose sur le chemin vers la ville du voyageur choisi (jusqu'à sa ville, ou
        // une étape). 28 nov. : le voyageur ne monte plus tout seul ; le joueur le fait monter (glisser son bordereau sur le
        // trajet, ou cliquer sur le véhicule).
        void PlaceForChosen(Card c)
        {
            if (!Playing) return;
            var t = Chosen;
            var o = OfferOf(c);
            if (t == null || o == null || !o.Ok) { ClickCard(c); return; }
            PreviewOffer(null, null);
            var path = o.Fit.Path.ToList();
            nopeCard = c;
            var res = RouteBuilder.PlaceOffer(s, c, t);
            if (res.Ok) foreach (var e in path) InkTap(e);
            Apply(res);
        }

        // Au survol d'un ticket possible : son trajet en aperçu sur la carte, son jour d'arrivée au crayon sur le calendrier.
        void PreviewOffer(Card c, TicketOffer o)
        {
            if (s == null || map == null || ghost != null || hold.Card != null) return;
            if (o == null || !o.Ok || Chosen == null)
            {
                if (calEstimate < 0) return;
                calEstimate = -1;
                map.Highlight(s, th, null, null);
                RenderCash();
                return;
            }
            calEstimate = o.Arrival;
            map.Preview(s, th, o.Fit, c, Chosen.Ville);
            RenderCash();
        }

        // Les trajets posés où le voyageur choisi peut monter et arriver à sa ville.
        HashSet<Route> JoinableRoutes()
        {
            var t = Chosen;
            if (t == null) return null;
            var set = new HashSet<Route>();
            foreach (var r in s.Routes)
            {
                var k = RouteBuilder.CheckPax(s, t, r);
                if (k.Ok && !k.WrongCity) set.Add(r);
            }
            return set;
        }

        // Clic sur le véhicule d'un trajet posé : le voyageur choisi y monte, s'il le peut.
        void ClickVehicle(Route r)
        {
            if (!Playing || r == null) return;
            // 28 nov. (soir) : une carte spéciale attend son trajet (Express, Billet de groupe, Raccourci, Réquisition, Charbon rationné)
            if (armed != null && Boutique.OnRoute(armed)) { var a = armed; armed = null; Apply(Boutique.PlayOnRoute(s, a, r)); return; }
            var t = Chosen;
            // 30 nov. (soir, Sophie : « un trajet sur la carte : cliquer pour l'enlever ») : sans voyageur choisi, le clic enlève le
            // trajet (ses billets reviennent dans la cour, ses passagers au guichet)
            if (Ill && Reglages.DispositionC && t == null) { Apply(Sons.SiOk(RouteBuilder.Cut(s, r, 0), Son.Retirer)); return; }
            // 29 nov. (soir, bloc 4) : le voyageur choisi monte s'il peut, puis la fiche du véhicule s'ouvre (1840 illustré)
            if (Ill) { tripCard = r; tripCardFrame = Time.frameCount; MarkBoardable(r); }   // 29 nov. (soir) : qui peut y monter (bordereaux en doré)
            if (t == null) { if (Ill) RenderTripCard(); return; }
            var k = RouteBuilder.CheckPax(s, t, r);
            if (!k.Ok || k.WrongCity) { if (Ill) RenderTripCard(); return; }
            selPax = null;
            Apply(BoardFront(t, r));
        }

        // Survol d'un trajet posé (r) : les bordereaux qui peuvent y monter se soulèvent. En le quittant (exiting), ils restent
        // soulevés un court moment, le temps d'aller cliquer l'un d'eux.
        void LiftFor(Route r, bool exiting)
        {
            if (exiting)
            {
                if (liftRoute != null) liftUntil = Time.unscaledTime + Reglages.BordereauSouleveDelai;
                return;
            }
            liftRoute = r;
            lifted.Clear();
            if (r != null && s != null && s.Phase == Phase.Day && Wide)
                foreach (var t in s.Waiting)
                {
                    if (t.OnBench || !slipHovers.ContainsKey(t)) continue;
                    var k = RouteBuilder.CheckPax(s, t, r);
                    if (k.Ok && !k.WrongCity) lifted.Add(t);
                }
            if (lifted.Count == 0) liftRoute = null;
            liftUntil = float.MaxValue;
            foreach (var kv in slipHovers)
                if (kv.Value != null) kv.Value.lift = lifted.Contains(kv.Key) ? Reglages.BordereauSouleve : 0;
        }

        // La souris sur un bordereau soulevé : il reste soulevé ; elle le quitte : le délai repart.
        void KeepLift(Traveler t, bool over)
        {
            if (liftRoute == null || !lifted.Contains(t)) return;
            liftUntil = over ? float.MaxValue : Time.unscaledTime + Reglages.BordereauSouleveDelai;
        }

        void TickLift()
        {
            if (liftRoute != null && Time.unscaledTime > liftUntil) LiftFor(null, false);
        }
    }
}
