using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Le choix du soir (maquette « D · éventail sur le comptoir », 24 nov.) : l'écran de jeu flouté et assombri,
    // 3 billets en éventail qui se redressent au survol, un tampon rond doré (rare) ou argenté (commune),
    // le bouton du deck en bas à gauche, « Passer » qui devient « Valider » quand un billet est choisi.
    // Repère 1600 x 900 de la maquette.
    public static class EveningChoiceView
    {
        const float TW = 513, TH = 193;                       // billet affiché
        public static readonly Color Light = EraTheme.Hex("#F3EFE4"), Ink = EraTheme.Hex("#111111"), HeaderBg = EraTheme.Hex("#EFE9DB");

        // centre et inclinaison de chaque billet (A, B, C) ; B passe devant les deux autres
        static readonly Vector2[] Centers = { new Vector2(73 + TW / 2, 380 + TH / 2), new Vector2(543 + TW / 2, 340 + TH / 2), new Vector2(1013 + TW / 2, 380 + TH / 2) };
        static readonly float[] Tilts = { 6, 0, -6 }; // rotate(-6deg) en CSS = +6 dans Unity (sens inverse des aiguilles)

        // Un clic choisit un billet (ou le reprend) sans redessiner l'écran ; « Valider » envoie le billet choisi.
        public static void Build(RectTransform root, Texture backdrop, string date, IList<Card> picks,
            Func<Transform, Card, RectTransform> ticket, int deckCount,
            Action<Card> onConfirm, Action onPass, Action onDeck)
        {
            Card selected = null;
            var halos = new Dictionary<Card, GameObject>();
            var fcs = new Dictionary<Card, FanCard>();
            GameObject validate = null, pass = null;
            void Select(Card c)
            {
                selected = selected == c ? null : c;
                foreach (var kv in halos) kv.Value.SetActive(kv.Key == selected);
                foreach (var kv in fcs) kv.Value.selected = kv.Key == selected;
                validate.SetActive(selected != null);
                pass.SetActive(selected == null);
            }
            // fond : l'écran de jeu flouté (capturé en petit, puis agrandi), assombri
            var bg = UIKit.Place(UIKit.Node("Écran de jeu flouté", root), -20, -20, 1640, 940).gameObject.AddComponent<RawImage>();
            bg.texture = backdrop;
            bg.color = backdrop != null ? Color.white : EraTheme.Hex("#D8D0BD");
            bg.raycastTarget = true; // rien ne passe au travers
            // 55 % dans la maquette (navigateur) ; Unity mélange les couleurs en linéaire : 78 % donne la même teinte
            UIKit.Stretch(UIKit.Rect(root, "Assombri", new Color(22 / 255f, 19 / 255f, 14 / 255f, 0.78f)).rectTransform);

            Header(root, date);

            var fan = UIKit.Stretch(UIKit.Node("Éventail", root));
            var group = fan.gameObject.AddComponent<FanGroup>();
            int[] order = { 0, 2, 1 }; // B devant
            foreach (int i in order)
            {
                if (i >= picks.Count) continue;
                var card = picks[i];
                var slot = UIKit.Node("Billet du soir " + (i + 1), fan);
                slot.anchorMin = slot.anchorMax = new Vector2(0, 1);
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(TW, TH);
                slot.anchoredPosition = new Vector2(Centers[i].x, -Centers[i].y);
                slot.localEulerAngles = new Vector3(0, 0, Tilts[i]);

                // halo clair (choisi), puis l'ombre
                var halo = UIKit.Stretch(UIKit.Node("Halo", slot));
                Halo(halo, 12, 0.35f);
                Halo(halo, 6, 0.75f);
                halo.gameObject.SetActive(false);
                halos[card] = halo.gameObject;
                var sh = UIKit.Rect(slot, "Ombre", new Color(0, 0, 0, 0.35f));
                UIKit.Stretch(sh.rectTransform, 6, 14, 6, -8);

                var t = ticket(slot, card);
                t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
                t.anchoredPosition = Vector2.zero;
                t.localScale = Vector3.one * (TW / t.sizeDelta.x);
                foreach (var g in t.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                Stamp(slot, card.T != null && card.T.rarete == "rare");

                var zone = UIKit.Rect(slot, "Zone", Color.clear, true);
                UIKit.Stretch(zone.rectTransform);
                var fc = slot.gameObject.AddComponent<FanCard>();
                fc.group = group;
                fc.tilt = Tilts[i];
                fc.basePos = slot.anchoredPosition;
                fc.click = () => { Select(card); group.Restack(); Sons.Jouer(selected == card ? Son.TicketPrend : Son.TicketRepose); };
                fcs[card] = fc;
                group.Add(fc);
            }
            group.Restack();

            DeckButton(root, deckCount, onDeck);
            validate = LightButton(root, "Valider", 1370, 790, true, () => { if (selected != null) onConfirm(selected); });
            pass = LightButton(root, "Passer", 1390, 790, false, onPass);
            validate.SetActive(false);
        }

        // « Mardi 3 mars 1840, le soir » / « Choisissez un billet », sur un papier légèrement penché
        public static void Header(RectTransform root, string date, string titleText = "Choisissez un billet")
        {
            const float w = 480, h = 146;
            var box = UIKit.Node("Titre du soir", root);
            box.anchorMin = box.anchorMax = new Vector2(0, 1);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(w, h);
            box.anchoredPosition = new Vector2(560 + w / 2, -(70 + h / 2));
            box.localEulerAngles = new Vector3(0, 0, 2);
            UIKit.Stretch(UIKit.Rect(box, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(box, "Papier", HeaderBg).rectTransform, 3, 3, 3, 3);
            var caveat = FontLib.Get(FontLib.Caveat);
            UIKit.LabelAt(box, date, caveat, 28, Ink, 0, 20, w, 36, TextAnchor.MiddleCenter);
            var title = UIKit.LabelAt(box, titleText, TitleScreen.Font("Caveat-Bold", FontLib.Caveat), 54, Ink, 0, 58, w, 66, TextAnchor.MiddleCenter);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        static void Halo(RectTransform slot, float pad, float alpha)
        {
            var g = UIKit.Rect(slot, "Halo", new Color(Light.r, Light.g, Light.b, alpha));
            UIKit.Stretch(g.rectTransform, -pad, -pad, -pad, -pad);
        }

        // Petit tampon rond en bas à gauche du billet : doré pour une rare, argenté pour une commune.
        // 1960 : les tampons dessinés (objets/tampon_dore, tampon_argente), fournis par l'écran de jeu ; null : tampon dessiné en code.
        public static Func<bool, Art> StampArt;

        public static void Stamp(RectTransform slot, bool rare)
        {
            const float d = 26;
            var art = StampArt?.Invoke(rare);
            if (art != null)
            {
                MelissaArt.Image(slot, art, 14, TH - 16 - d - 4, d + 4, d + 4, rare ? "Tampon doré" : "Tampon argenté");
                return;
            }
            var g = UIKit.Shape(slot, rare ? "Tampon doré" : "Tampon argenté", 16, TH - 14 - d, d, d, new Rect(0, 0, d, d));
            Color mid = EraTheme.Hex(rare ? "#D4A628" : "#C4C6C9"), edge = EraTheme.Hex(rare ? "#6B4E0C" : "#5D6064"),
                  dark = EraTheme.Hex(rare ? "#8A6510" : "#7D8085"), shine = EraTheme.Hex(rare ? "#FBEAA0" : "#FFFFFF");
            var c = new Vector2(d / 2, d / 2);
            g.Circle(c, d / 2 - 1, dark);
            g.Circle(c + new Vector2(-1f, -1f), d / 2 - 2.5f, mid);
            g.Circle(c + new Vector2(-3f, -3.5f), 5.5f, shine);
            g.Ring(c, d / 2 - 1, edge, 2);
        }

        // Bouton du deck : une icône de cartes et le nombre de cartes ; il ouvre la liste du deck.
        public static void DeckButton(RectTransform root, int count, Action onDeck)
        {
            const float w = 122, h = 66;
            var rt = UIKit.Place(UIKit.Node("Bouton deck", root), 60, 790, w, h);
            var g = UIKit.Shape(rt, "Cadre", 0, 0, w, h, new Rect(0, 0, w, h));
            g.Polyline(RoundRect(1.5f, 1.5f, w - 3, h - 3, 14), 3, Light, 0, 0, true);
            var icon = UIKit.Shape(rt, "Icône", 26, 13, 40, 40, new Rect(0, 0, 40, 40));
            var back = new List<Vector2>();
            foreach (var p in new[] { new Vector2(11, 4), new Vector2(31, 4), new Vector2(31, 32), new Vector2(11, 32) })
                back.Add(Rotate(p, new Vector2(21, 18), 10));
            icon.Polyline(back, 2.5f, Light, 0, 0, true);
            var front = new List<Vector2> { new Vector2(9, 7), new Vector2(29, 7), new Vector2(29, 35), new Vector2(9, 35) };
            icon.Polygon(front, EraTheme.Hex("#3A342A"));
            icon.Polyline(front, 2.5f, Light, 0, 0, true);
            icon.Line(new Vector2(14, 15), new Vector2(24, 15), 2, Light);
            icon.Line(new Vector2(14, 21), new Vector2(24, 21), 2, Light);
            icon.Line(new Vector2(14, 27), new Vector2(20, 27), 2, Light);
            UIKit.LabelAt(rt, count.ToString(), TitleScreen.Font("Caveat-Bold", FontLib.Caveat), 30, Light, 78, 0, 40, h, TextAnchor.MiddleLeft);
            Clickable(rt, onDeck);
        }

        // « Passer » (trait pointillé, sans fond) ou « Valider » (fond clair).
        public static GameObject LightButton(RectTransform root, string label, float x, float y, bool filled, Action onClick, float w = 130, int size = 30)
        {
            const float h = 56;
            var rt = UIKit.Place(UIKit.Node("Bouton " + label, root), x, y, w, h);
            var g = UIKit.Shape(rt, "Cadre", 0, 0, w, h, new Rect(0, 0, w, h));
            var pts = RoundRect(1.5f, 1.5f, w - 3, h - 3, 14);
            if (filled) g.Polygon(pts, Light);
            g.Polyline(pts, 3, Light, filled ? 0 : 9, filled ? 0 : 6, true);
            var t = UIKit.LabelAt(rt, label, TitleScreen.Font("Caveat-Bold", FontLib.Caveat), size, filled ? Ink : Light, 6, 0, w - 12, h, TextAnchor.MiddleCenter);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = size;
            Clickable(rt, onClick);
            return rt.gameObject;
        }

        // Clic, et au survol le bouton monte de 2 px (comme la maquette).
        static void Clickable(RectTransform rt, Action onClick)
        {
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var basePos = rt.anchoredPosition;
            var h = rt.gameObject.AddComponent<TitleHover>();
            h.enter = () => rt.anchoredPosition = basePos + new Vector2(0, 2);
            h.exit = () => rt.anchoredPosition = basePos;
            h.click = onClick;
        }

        static Vector2 Rotate(Vector2 p, Vector2 c, float deg)
        {
            float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            var d = p - c;
            return c + new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
        }

        static List<Vector2> RoundRect(float x, float y, float w, float h, float r)
        {
            var pts = new List<Vector2>();
            void Corner(float cx, float cy, float a0)
            {
                for (int k = 0; k <= 6; k++)
                {
                    float a = (a0 + k * 15f) * Mathf.Deg2Rad;
                    pts.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r));
                }
            }
            Corner(x + w - r, y + r, 270);
            Corner(x + w - r, y + h - r, 0);
            Corner(x + r, y + h - r, 90);
            Corner(x + r, y + r, 180);
            return pts;
        }
    }

    // Les billets de l'éventail : leur ordre d'empilement (B devant, puis celui qu'on survole ou qu'on a choisi).
    public class FanGroup : MonoBehaviour
    {
        readonly List<FanCard> cards = new List<FanCard>();
        public void Add(FanCard c) => cards.Add(c);

        public void Restack()
        {
            foreach (var c in cards) c.transform.SetAsLastSibling();          // ordre de base : A, C, B
            foreach (var c in cards) if (c.selected) c.transform.SetAsLastSibling();
            foreach (var c in cards) if (c.Over) c.transform.SetAsLastSibling();
        }
    }

    // Un billet de l'éventail : au survol (ou choisi), il monte de 30 px, se redresse et grossit de 6 % (0,2 s).
    public class FanCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public FanGroup group;
        public bool selected;
        public float tilt;
        public Vector2 basePos;
        public Action click;
        public bool Over { get; private set; }
        float k = -1;

        public void OnPointerEnter(PointerEventData e) { Over = true; group?.Restack(); Sons.Jouer(Son.Survol); }
        public void OnPointerExit(PointerEventData e) { Over = false; group?.Restack(); }
        public void OnPointerClick(PointerEventData e) => click?.Invoke();

        void Update()
        {
            float goal = Over || selected ? 1 : 0;
            if (k < 0) k = 0;
            k =Mathf.MoveTowards(k, goal, Time.unscaledDeltaTime / 0.2f);
            float s = k * k * (3f - 2f * k);
            var rt = (RectTransform)transform;
            rt.anchoredPosition = basePos + new Vector2(0, 30 * s);
            rt.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(tilt, 0, s));
            rt.localScale = Vector3.one * Mathf.Lerp(1, 1.06f, s);
        }
    }
}
