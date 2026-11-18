using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BureauCarbone
{
    // Glisser-déposer et clic sur un élément d'interface. Tout marche aussi au clic : carte, puis tronçon.
    public class Pointer : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<PointerEventData> Click, Begin, Move, End;
        bool dragging;

        public void OnPointerClick(PointerEventData e)
        {
            if (dragging || e.dragging) return;
            Click?.Invoke(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Begin == null) return;
            dragging = true;
            Begin(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragging) Move?.Invoke(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            End?.Invoke(e);
        }

        public static Pointer On(GameObject go)
        {
            var p = go.GetComponent<Pointer>();
            return p != null ? p : go.AddComponent<Pointer>();
        }
    }
}
