using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BureauCarbone
{
    // L'écran d'accueil (« idée 1 · le bureau vu d'en haut », consigne du 23 nov. dans Resources/Melissa/accueil/CONSIGNE-ACCUEIL.md).
    // Construit dans le repère 1920 x 1080 de la consigne, réduit pour remplir la scène : les positions sont celles du tableau.
    public static class TitleScreen
    {
        public const float RW = 1920, RH = 1080;
        public static readonly Color Paper = EraTheme.Hex("#D8D0BD");
        static readonly Color InkT = EraTheme.Hex("#1A1714"), SubInk = EraTheme.Hex("#3A342A"), ButtonFill = EraTheme.Hex("#F3DF9A");
        const string Dir = "accueil/sprites/";

        // parent : la scène ; sceneW : sa largeur (la hauteur suit, même proportion 16:9).
        public static RectTransform Build(RectTransform parent, float sceneW, Action onStart, Action onCredits)
        {
            var root = UIKit.Place(UIKit.Node("Accueil 1920x1080", parent), 0, 0, RW, RH);
            root.localScale = Vector3.one * (sceneW / RW);
            UIKit.Stretch(UIKit.Rect(root, "Fond", Paper).rectTransform);

            // du fond vers le dessus (ordre du tableau)
            Paper_(root, "ticket-cavalier-tampon", "Ticket cavalier", 456, 172, 1608, 129, -7, 3.6f, 6f, 0.20f);
            Paper_(root, "carte-encre", "Carte", 1080, 635, 624, 425, 2, 4.8f, 7.2f, 0.18f);
            Paper_(root, "ticket-diligence-tampon", "Ticket diligence", 504, 190, 300, 863, -5, 3.6f, 6f, 0.20f);
            Paper_(root, "ticket-train-tampon", "Ticket train", 480, 181, 804, 918, 7, 3.6f, 6f, 0.20f);
            // la tasse est du décor ici : dans la partie, elle finit la journée, pas à l'accueil
            Sprite(root, "tasse", "Tasse", 204, 233, 1734, 884, 0);
            Stamp(root, onCredits);

            var title = Text(root, "Titre", "Le bureau\ncarbone", Font("Caveat-Bold", FontLib.Caveat), 125, InkT, 624, 237, 1524, 419);
            // interligne 0,95 de la maquette : Unity compte la hauteur de ligne de Caveat (~1,33 em), d'où 0,95 / 1,33
            title.lineSpacing = 0.72f;
            var sub = Text(root, "Sous-titre", "Agence Vandermeulen · Bruxelles, 1840", Font("IMFellEnglish-Italic", FontLib.IMFell), 31, SubInk, 436, 40, 1524, 574);
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            StartButton(root, onStart);
            return root;
        }

        // ---------------------------------------------------------------- éléments

        // Élément centré sur (cx, cy) depuis le haut à gauche, tourné de rot degrés (positif = sens inverse des aiguilles).
        static RectTransform Centered(RectTransform parent, string name, float w, float h, float cx, float cy, float rot)
        {
            var rt = UIKit.Node(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.localEulerAngles = new Vector3(0, 0, rot);
            return rt;
        }

        static RawImage Sprite(RectTransform parent, string file, string name, float w, float h, float cx, float cy, float rot)
        {
            var rt = Centered(parent, name, w, h, cx, cy, rot);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            var a = MelissaArt.Get(Dir + file);
            if (a != null) img.texture = a.Tex;
            else img.color = new Color(1, 0, 1, 0.3f); // dessin manquant
            return img;
        }

        // Un papier posé : ombre nette (sans flou) décalée vers la droite et le bas, puis le dessin.
        static void Paper_(RectTransform parent, string file, string name, float w, float h, float cx, float cy, float rot, float dx, float dy, float alpha)
        {
            var shadow = Sprite(parent, file, "Ombre " + name, w, h, cx + dx, cy + dy, rot);
            shadow.color = new Color(0, 0, 0, alpha);
            Sprite(parent, file, name, w, h, cx, cy, rot);
        }

        // Le tampon « CRÉDITS », posé sur la tasse. Au survol, il fonce : une seconde copie par-dessus (l'image est déjà à 85 %).
        static void Stamp(RectTransform parent, Action onCredits)
        {
            var img = Sprite(parent, "tampon-credits", "Tampon Crédits", 146, 49, 1699, 925, 38);
            img.raycastTarget = true;
            var darker = UIKit.Stretch(UIKit.Node("Plus foncé", img.rectTransform)).gameObject.AddComponent<RawImage>();
            darker.texture = img.texture;
            darker.raycastTarget = false;
            darker.gameObject.SetActive(false);
            var h = img.gameObject.AddComponent<TitleHover>();
            h.enter = () => darker.gameObject.SetActive(true);
            h.exit = () => darker.gameObject.SetActive(false);
            h.click = onCredits;
        }

        // « Ouvrir le guichet » : fond jaune, bord 3,6 px, coins de 19 px, ombre pleine décalée (3,6 ; 4,8).
        // Au survol, il s'enfonce : il descend de 3 px et son ombre disparaît.
        static void StartButton(RectTransform parent, Action onStart)
        {
            const float w = 430, h = 91, sx = 3.6f, sy = 4.8f, stroke = 3.6f, r = 19;
            var rt = Centered(parent, "Bouton Ouvrir le guichet", w + sx, h + sy, 1524 + sx / 2, 690 + sy / 2, 0);
            var zone = UIKit.Rect(rt, "Zone", Color.clear, true);
            UIKit.Stretch(zone.rectTransform);

            var shadow = UIKit.Shape(rt, "Ombre", sx, sy, w, h, new Rect(0, 0, w, h));
            shadow.Polygon(RoundRect(0, 0, w, h, r), InkT);
            var face = UIKit.Place(UIKit.Node("Bouton", rt), 0, 0, w, h);
            var g = UIKit.Shape(face, "Fond", 0, 0, w, h, new Rect(0, 0, w, h));
            var pts = RoundRect(stroke / 2, stroke / 2, w - stroke, h - stroke, r - stroke / 2);
            g.Polygon(pts, ButtonFill);
            g.Polyline(pts, stroke, InkT, 0, 0, true);
            var label = UIKit.LabelAt(face, "Ouvrir le guichet", Font("Caveat-Bold", FontLib.Caveat), 55, InkT, 58, 7, w - 116, h - 14, TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;

            var basePos = face.anchoredPosition;
            var hv = rt.gameObject.AddComponent<TitleHover>();
            hv.enter = () => { face.anchoredPosition = basePos + new Vector2(0, -3); shadow.gameObject.SetActive(false); };
            hv.exit = () => { face.anchoredPosition = basePos; shadow.gameObject.SetActive(true); };
            hv.click = onStart;
        }

        static Text Text(RectTransform parent, string name, string text, Font font, int size, Color color, float w, float h, float cx, float cy)
        {
            var rt = Centered(parent, name, w, h, cx, cy, 0);
            var t = UIKit.Label(rt, text, font, size, color, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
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

        // Les polices du dossier de l'accueil (Caveat Bold, IM FELL English Italic) ; à défaut, celles du jeu.
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        internal static Font Font(string file, string fallback)
        {
            if (fonts.TryGetValue(file, out var f) && f != null) return f;
            f = Resources.Load<Font>("Melissa/accueil/polices/" + file);
            if (f == null) { Debug.LogWarning("[Bureau carbone] Police introuvable : Resources/Melissa/accueil/polices/" + file); f = FontLib.Get(fallback); }
            fonts[file] = f;
            return f;
        }
    }

    // Survol et clic de l'accueil : seulement ce que la consigne demande (pas d'agrandissement ni de rotation).
    public class TitleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Action enter, exit, click;
        public void OnPointerEnter(PointerEventData e) => enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => exit?.Invoke();
        public void OnPointerClick(PointerEventData e) => click?.Invoke();
    }
}
