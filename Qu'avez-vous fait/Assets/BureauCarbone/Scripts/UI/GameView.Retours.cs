using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Finitions de la jam (27 nov.), bloc 4 : les retours immédiats. Une action impossible fait trembler le ticket, avec une
    // étiquette qui dit pourquoi (à la place des messages, qui ne s'affichent plus) ; « Complet ! » quand un véhicule se
    // remplit ; « +4 F » quand un passager monte dans un trajet déjà posé ; les cartes glissent de la pioche à la main, de la
    // main à la défausse, du billet du soir à la défausse.
    public partial class GameView
    {
        readonly Dictionary<Card, RectTransform> handTickets = new Dictionary<Card, RectTransform>();
        readonly HashSet<Card> lastHand = new HashSet<Card>();
        GameState lastHandOf;
        int arriving;            // cartes qui arrivent dans la main pendant ce rendu (pour les décaler)
        Card nopeCard;           // le ticket de l'action en cours : il tremble si elle est impossible
        string nopePending;      // la raison à montrer une fois l'écran redessiné
        Route gainRoute; int gainDelta;   // « +4 F » à faire monter
        Route fullRoute;                  // « Complet ! » à annoncer

        // ---------------------------------------------------------------- action impossible

        // Appelé à la fin de chaque rendu : la raison d'un refus, sur un petit papier près de la souris ; le ticket tremble.
        void ShowNope()
        {
            var why = nopePending;
            nopePending = null;
            if (string.IsNullOrEmpty(why) || Instant || dragLayer == null) return;
            Sons.Jouer(Son.Erreur);
            var m = UnityEngine.InputSystem.Mouse.current;
            Vector2 screen = m != null ? m.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, screen, null, out var local);
            foreach (Transform old in dragLayer) if (old.name == "Pourquoi") UnityEngine.Object.Destroy(old.gameObject);
            var note = Float(UIKit.Node("Pourquoi", dragLayer));
            float w = Mathf.Min(380, UIKit.TextWidth(why, Hand, 22, FontStyle.Bold) + 28);
            var t = UIKit.Label(note, why, Hand, 22, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var gen = t.GetGenerationSettings(new Vector2(w - 20, 0));
            float h = Mathf.Max(32, t.cachedTextGeneratorForLayout.GetPreferredHeight(why, gen) / t.pixelsPerUnit + 12);
            note.sizeDelta = new Vector2(w, h);
            UIKit.Stretch(t.rectTransform, 10, 4, 10, 4);
            var paper = UIKit.Rect(note, "Papier", EraTheme.Hex("#F6EFDF"));
            UIKit.Stretch(paper.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
            paper.transform.SetAsFirstSibling();
            var edge = UIKit.Rect(note, "Bord", EraTheme.Hex("#7A5A3A"));
            UIKit.Stretch(edge.rectTransform);
            edge.transform.SetAsFirstSibling();
            var shadow = UIKit.Rect(note, "Ombre", new Color(0, 0, 0, 0.18f));
            UIKit.Stretch(shadow.rectTransform, 2, 3, -2, -3);
            shadow.transform.SetAsFirstSibling();
            // au-dessus du pointeur, sans sortir de l'écran
            var r = dragLayer.rect;
            local += new Vector2(0, h / 2 + 22);
            local.x = Mathf.Clamp(local.x, r.xMin + w / 2 + 6, r.xMax - w / 2 - 6);
            local.y = Mathf.Clamp(local.y, r.yMin + h / 2 + 6, r.yMax - h / 2 - 6);
            note.anchoredPosition = local;
            note.localEulerAngles = new Vector3(0, 0, 2);
            note.gameObject.AddComponent<FadeAway>().hold = Reglages.MiseEnGardeDuree;
            if (nopeCard != null && handTickets.TryGetValue(nopeCard, out var rt) && rt != null && rt.GetComponent<Shake>() == null)
                rt.gameObject.AddComponent<Shake>();
            nopeCard = null;
        }

        // ---------------------------------------------------------------- « +4 F » et « Complet ! »

        // Avant une montée dans un trajet : son bénéfice, pour annoncer ce qu'elle rapporte en plus.
        int? GainBefore(Route r) => r != null && r.Pax.Count > 0 ? RouteProfit(r) : (int?)null;

        // Après une montée réussie : ce qu'il faut annoncer une fois l'écran redessiné (et la séquence du départ finie).
        void NoteBoarded(Route r, int? before)
        {
            if (r == null || !s.Routes.Contains(r)) return;
            if (before.HasValue) { gainRoute = r; gainDelta = RouteProfit(r) - before.Value; }
            int cap = r.Legs[0].Card.Seats;
            if (cap >= Reglages.CompletPlacesMin && RouteBuilder.Seats(r, 0) >= cap) { fullRoute = r; Sons.Jouer(Son.Complet, 0.15f); }
        }

        void AfterApplyFx()
        {
            if (Instant) { gainRoute = null; fullRoute = null; return; }
            if (gainRoute == null && fullRoute == null) return;
            var g = gainRoute; int d = gainDelta; var f = fullRoute;
            gainRoute = null; fullRoute = null;
            ctl.StartCoroutine(BoardedFx(g, d, f));
        }

        IEnumerator BoardedFx(Route g, int d, Route f)
        {
            while (boardFx) yield return null;   // après le médaillon qui vole jusqu'au véhicule
            if (map == null) yield break;
            if (g != null) map.FloatGain(g, d);
            if (f != null) map.FullFx(f);
        }

        // ---------------------------------------------------------------- les cartes qui glissent

        Vector2 LocalOf(RectTransform rt) => dragLayer.InverseTransformPoint(rt.TransformPoint(rt.rect.center));

        RectTransform PileRt => Ill ? top : endTurn != null ? endTurn.Find("Défausse") as RectTransform : null;   // 1840 illustré : la pioche

        // Un ticket vient d'être dessiné dans la main : s'il n'y était pas au rendu d'avant, il arrive de la pioche.
        void RegisterTicket(Card c, RectTransform rt)
        {
            handTickets[c] = rt;
            if (lastHandOf != s) return;   // premier rendu de la partie : rien ne glisse (lastHand se remplit d'abord)
            if (lastHand.Contains(c) || Instant || top == null) return;
            var cg = rt.gameObject.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();   // (pas de ?? : Unity a ses propres « null »)
            float alpha = cg.alpha;
            cg.alpha = 0;
            // la pile (le hasard), ou la case du casier d'où l'on vient de la prendre (main choisie, 28 nov.)
            var from = pickFrom.TryGetValue(c, out var pf) ? pf : LocalOf(top) + new Vector2(40, 0);
            pickFrom.Remove(c);
            ctl.StartCoroutine(FlyCard(c, from, () => rt != null ? LocalOf(rt) : (Vector2?)null, arriving++ * Reglages.CarteVolEcart + 0.15f,
                () => { if (cg != null) cg.alpha = alpha; }));
        }

        void EndHandRender()
        {
            arriving = 0;
            if (lastHandOf != s) { lastHandOf = s; lastHand.Clear(); }
            lastHand.Clear();
            foreach (var c in s.Hand) lastHand.Add(c);
            foreach (var k in handTickets.Keys.ToList()) if (handTickets[k] == null) handTickets.Remove(k);
            TiroirRails();   // 30 nov. : chaque ticket dans son rail, le tiroir des billets (GameView.Tiroir.cs)
        }

        // Une petite carte (la vignette du ticket) qui vole de « from » à « to » en arc ; à l'arrivée : landed.
        IEnumerator FlyCard(Card c, Vector2 from, System.Func<Vector2?> to, float delay, System.Action landed)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            var ghost = c != null ? Vignette(c) : MiniSuie();
            ghost.anchoredPosition = from;
            for (float t = 0; t < 1; )
            {
                t = Mathf.Min(1, t + Time.unscaledDeltaTime / Reglages.CarteVolDuree);
                var target = to();
                if (ghost == null) yield break;
                if (target == null) break;
                float k = t * t * (3f - 2f * t);
                // 30 nov. (soir, Sophie : « plutôt que sauter, un effet glisser ») : disposition C, en ligne droite
                ghost.anchoredPosition = Vector2.Lerp(from, target.Value, k) + new Vector2(0, Reglages.DispositionC ? 0 : Mathf.Sin(k * Mathf.PI) * 40);
                yield return null;
            }
            if (ghost != null) UnityEngine.Object.Destroy(ghost.gameObject);
            landed?.Invoke();
        }

        // La main part à la défausse le soir : chaque ticket encore dans la main glisse jusqu'à la pile.
        List<(Card c, Vector2 from)> CaptureHand()
        {
            var list = new List<(Card, Vector2)>();
            if (Instant || dragLayer == null) return list;
            foreach (var kv in handTickets)
                if (kv.Value != null && kv.Value.gameObject.activeInHierarchy) list.Add((kv.Key, LocalOf(kv.Value)));
            return list;
        }

        void FlyToDiscard(List<(Card c, Vector2 from)> before)
        {
            var pile = PileRt;
            if (pile == null) return;
            var to = LocalOf(pile);
            int i = 0;
            foreach (var (c, from) in before)
            {
                if (!s.Discard.Contains(c)) continue;
                ctl.StartCoroutine(FlyCard(c, from, () => to, i++ * Reglages.CarteVolEcart, () => { var p = PileRt; if (p != null && p.GetComponent<Hop>() == null) p.gameObject.AddComponent<Hop>(); }));
            }
        }

        // Le billet du soir choisi : il glisse du milieu de l'écran jusqu'à la défausse (la pioche de demain).
        void FlyPickToDiscard(Card c)
        {
            if (c == null || Instant || dragLayer == null) return;
            ctl.StartCoroutine(FlyPickLater(c));
        }

        IEnumerator FlyPickLater(Card c)
        {
            yield return null;   // le temps que la défausse soit redessinée
            var pile = PileRt;
            if (pile == null) yield break;
            var to = LocalOf(pile);
            yield return FlyCard(c, Vector2.zero, () => to, 0, () => { var p = PileRt; if (p != null) p.gameObject.AddComponent<Hop>(); });
        }

        // Une petite carte Suie grise (la suie d'un trajet, qui part dans la défausse).
        RectTransform MiniSuie()
        {
            var rt = Float(UIKit.Node("Carte Suie qui vole", dragLayer));
            rt.sizeDelta = new Vector2(34, 46);
            UIKit.Stretch(UIKit.Rect(rt, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 3, 4, -3, -4);
            UIKit.Stretch(UIKit.Rect(rt, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(rt, "Carte", EraTheme.Hex("#8A8A8A")).rectTransform, 2, 2, 2, 2);
            var t = UIKit.Label(rt, "Suie", Hand, 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(t.rectTransform);
            return rt;
        }
    }
}
