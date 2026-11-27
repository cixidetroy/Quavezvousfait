using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Survol animé (avance, grossit, penche, étiquette, ombre) et clic, pour l'écran de jeu de novembre.
    public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public RectTransform target;     // ce qui bouge (par défaut, l'élément lui-même)
        public Vector2 basePos, offset;  // offset en unités Unity : y vers le haut
        public float scale = 1f, angle;
        public float restAngle;          // inclinaison au repos (ticket soulevé : −2°)
        public float baseScale = 1f;     // taille au repos (tickets rétrécis quand la main est pleine)
        public bool toFront;
        public GameObject tip;           // étiquette montrée au survol
        public Graphic shadow;           // ombre qui apparaît au survol
        public Action onClick;
        public Action onEnter, onExit;   // au survol (bordereaux du comptoir : la ville et la date limite du voyageur survolé)
        public bool hold;                // pendant un glisser, le survol ne touche plus à la position
        public float lift;               // 27 nov. : soulevé de tant de pixels (bordereau qui peut monter dans le trajet survolé)
        bool over;
        float k, lk;

        // Une étiquette de survol passe devant tout le reste de l'écran (tickets, autres personnages).
        public static void AboveAll(GameObject tip)
        {
            var c = tip.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 100;
        }

        public static Hover On(RectTransform rt)
        {
            var h = rt.gameObject.AddComponent<Hover>();
            h.target = rt;
            h.basePos = rt.anchoredPosition;
            h.baseScale = rt.localScale.x;
            return h;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            over = true;
            if (toFront) transform.SetAsLastSibling();
            onEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData e) { over = false; onExit?.Invoke(); }

        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging) onClick?.Invoke();
        }

        void Update()
        {
            if (target == null) return;
            k = Mathf.MoveTowards(k, over && !hold ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
            float s = k * k * (3f - 2f * k);
            lk = Mathf.MoveTowards(lk, lift, Time.unscaledDeltaTime * 120f);
            if (!hold) target.anchoredPosition = basePos + offset * s + new Vector2(0, lk);
            target.localScale = Vector3.one * baseScale * Mathf.Lerp(1f, scale, s);
            target.localEulerAngles = new Vector3(0, 0, restAngle + angle * s);
            if (tip != null) tip.SetActive(over && !hold);
            if (shadow != null) shadow.color = new Color(0, 0, 0, 0.25f * s);
        }
    }

    // Une étiquette au survol, sans rien prendre d'autre : le clic et le glisser passent au parent (tampon du bordereau).
    public class TipHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject tip;
        public void OnPointerEnter(PointerEventData e) { if (tip != null) tip.SetActive(true); }
        public void OnPointerExit(PointerEventData e) { if (tip != null) tip.SetActive(false); }
    }

    // Quelque chose qui appelle doucement (playtest du 26 nov.) : la tasse « Finir la journée » quand la main est vide.
    public class Beckon : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float s = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2 / 1.4f);
            transform.localScale = Vector3.one * (1 + 0.07f * s);
        }
    }

    // Une Suie qui arrive dans la main (playtest du 26 nov.) : la carte tressaute et grossit un instant.
    public class Jolt : MonoBehaviour
    {
        float t;
        Vector3 s0;
        void Start() => s0 = transform.localScale;
        void Update()
        {
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.7f);
            float k = 1 - t;
            transform.localScale = s0 * (1 + 0.12f * k);
            transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * Mathf.PI * 6) * 5 * k);
            if (t >= 1) { transform.localScale = s0; transform.localEulerAngles = Vector3.zero; Destroy(this); }
        }
    }

    // Un nuage de fumée qui gonfle et se dissipe (0,9 s), puis disparaît.
    public class Puff : MonoBehaviour
    {
        float t;
        CanvasGroup cg;
        void Start() { cg = gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; }
        void Update()
        {
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.9f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.25f, t);
            cg.alpha = 0.9f * (1 - t * t);
            if (t >= 1) Destroy(gameObject);
        }
    }

    // Un anneau qui pulse doucement (un voyageur attend sa correspondance) : il s'élargit en s'effaçant, en boucle.
    public class Pulse : MonoBehaviour
    {
        float t;
        CanvasGroup cg;

        void Start()
        {
            cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
        }

        void Update()
        {
            t = Mathf.Repeat(t + Time.unscaledDeltaTime / 1.6f, 1f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.5f, t);
            cg.alpha = 1 - t;
        }
    }

    // Le carnet sautille quand une ligne arrive (0,35 s).
    public class Hop : MonoBehaviour
    {
        Vector2 basePos;
        float t;

        void Start() => basePos = ((RectTransform)transform).anchoredPosition;

        void Update()
        {
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.35f);
            ((RectTransform)transform).anchoredPosition = basePos + new Vector2(0, Mathf.Sin(t * Mathf.PI) * 12);
            if (t >= 1) Destroy(this);
        }
    }

    // La lettre qui se replie : elle file vers l'enveloppe en rapetissant (0,25 s), puis disparaît.
    public class FoldAway : MonoBehaviour
    {
        public Vector3 target;
        Vector3 from, scale0;
        float t;
        CanvasGroup cg;

        void Start()
        {
            from = transform.position;
            scale0 = transform.localScale;
            cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
        }

        void Update()
        {
            t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.25f);
            float s = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(from, target, s);
            transform.localScale = scale0 * Mathf.Lerp(1f, 0.07f, s);
            cg.alpha = Mathf.Lerp(1f, 0.4f, s);
            if (t >= 1) Destroy(gameObject);
        }
    }
}

namespace BureauCarbone
{
    // Une mise en garde (27 nov.) : elle reste « hold » secondes, puis s'efface en 0,3 s et disparaît. Un clic ne la retient pas.
    public class FadeAway : MonoBehaviour
    {
        public float hold = 2.5f;
        float t;
        CanvasGroup cg;

        void Start() { cg = gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t > hold) cg.alpha = Mathf.Clamp01(1 - (t - hold) / 0.3f);
            if (t > hold + 0.3f) Destroy(gameObject);
        }
    }
}
