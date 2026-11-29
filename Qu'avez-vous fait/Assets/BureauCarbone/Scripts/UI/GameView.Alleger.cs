using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 29 nov. (soir, « alléger l'écran ») : un clic = une intention.
    // - Clic sur un bordereau : ce voyageur est choisi (sa ville, son fil, son fanion) ; sa lettre ne s'ouvre qu'au premier clic,
    //   ensuite seule l'enveloppe la rouvre.
    // - Clic sur un véhicule posé : sa fiche s'ouvre, ses sièges se montrent, et les bordereaux des voyageurs qui peuvent y
    //   monter s'encadrent de doré.
    // - Clic dans le vide (rien de cliquable dessous) : tout redevient normal. Un glisser ne compte jamais.
    // Aussi : « Refusé » reste un instant sur le bordereau, qui part avec lui ; poser un trajet montre l'argent qui baisse.
    public partial class GameView
    {
        HashSet<Traveler> boardable;   // les voyageurs qui peuvent monter dans le véhicule cliqué (bordereaux en doré)
        bool voidPrevDown;

        // L'enveloppe : (re)lire la lettre de ce voyageur.
        void EnvelopeLetter(Traveler t)
        {
            if (s == null || !s.Waiting.Contains(t)) return;
            if (!ChoosingNow && !Playing) return;
            if (Playing) WaitingRoom.Call(s, t);
            selPax = t; boardable = null;
            reopened = t; lettersRead.Add(t); letterOpen = true; hoverPax = null;
            RenderAll();
        }

        // Le clic sur un véhicule posé : qui peut y monter.
        void MarkBoardable(Route r)
        {
            boardable = new HashSet<Traveler>(s.Waiting.Where(t => !t.OnBench).Where(t =>
            {
                var k = RouteBuilder.CheckPax(s, t, r);
                return k.Ok && !k.WrongCity;
            }));
        }

        // À chaque image : un appui sur rien de cliquable efface les intentions (voyageur choisi, véhicule cliqué, ticket soulevé).
        void TickVoidClick()
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            bool down = m != null && m.leftButton.isPressed, pressed = down && !voidPrevDown;
            voidPrevDown = down;
            if (!pressed || s == null || !Ill || !Reglages.ChoixAuClic || !Playing || ghost != null) return;
            if (selPax == null && boardable == null && tripCard == null && selCard == null) return;
            var es = EventSystem.current;
            if (es == null) return;
            var e = new PointerEventData(es) { position = m.position.ReadValue() };
            var hits = new List<RaycastResult>();
            es.RaycastAll(e, hits);
            if (hits.Count > 0)
            {
                var go = hits[0].gameObject;
                if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(go) != null || ExecuteEvents.GetEventHandler<IBeginDragHandler>(go) != null
                    || ExecuteEvents.GetEventHandler<IPointerEnterHandler>(go) != null) return;   // quelque chose de cliquable (la carte comprise)
            }
            selPax = null; boardable = null; selCard = null; hold.Card = null; hooked = null; hold.Hooked = null;
            CloseTripCard();
            Say(null);
            RenderAll();
        }

        // « Oust » : le tampon « Refusé » se pose sur le bordereau, reste un instant, puis le bordereau part avec lui.
        IEnumerator RefuseAfterStamp(Traveler t)
        {
            fading = true;   // pas d'autre clic pendant ce temps
            for (float k = 0; k < Reglages.RefusTenue; k += Time.unscaledDeltaTime) yield return null;
            fading = false;
            for (int i = dragLayer.childCount - 1; i >= 0; i--)
                if (dragLayer.GetChild(i).name.StartsWith("Tampon")) Object.Destroy(dragLayer.GetChild(i).gameObject);
            if (s != null && s.Waiting.Contains(t)) { if (selPax == t) selPax = null; Apply(WaitingRoom.Refuse(s, t)); }
        }

        // Un trajet posé : « −4 F » s'envole de la caisse (la caisse affiche déjà l'argent moins les frais des trajets posés).
        void MoneyFloat(int delta)
        {
            if (Instant || delta == 0 || cashFigure == null || dragLayer == null) return;
            ctl.StartCoroutine(MoneyFloatFx(delta));
        }

        IEnumerator MoneyFloatFx(int delta)
        {
            var at = dragLayer.InverseTransformPoint(cashFigure.transform.TransformPoint(cashFigure.rectTransform.rect.center));
            var col = delta < 0 ? DueRed : StatAmeliore;
            var t = UIKit.Label(dragLayer, (delta < 0 ? "−" : "+") + Mathf.Abs(delta) + " F", Title, 40, col, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(160, 50);
            var cg = t.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 1.1f)
            {
                if (rt == null) yield break;
                rt.anchoredPosition = (Vector2)at + new Vector2(0, -20 - 40 * k);
                cg.alpha = k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f;
                yield return null;
            }
            if (t != null) Object.Destroy(t.gameObject);
        }
    }
}
