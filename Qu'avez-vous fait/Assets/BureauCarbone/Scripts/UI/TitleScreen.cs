using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BureauCarbone
{
    // L'écran d'accueil illustré (29 nov., maquette C1 validée par Sophie ; consigne : Docs/consigne-accueil-illustre-29-nov.md).
    // Le bureau vu d'en haut : le sous-main en cuir, la carte illustrée, le titre et le ruban 1840 du jeu, une pancarte en bois
    // « Ouvrir le guichet », les tampons « CRÉDITS » et « QUITTER ». Construit dans le repère 1920 x 1080, réduit pour remplir la
    // scène : positions = centre de l'élément depuis le haut à gauche, rotation Z (positive = sens inverse des aiguilles).
    // (L'accueil du 23 nov. — carte-encre, titre en Caveat, bouton jaune, tampon sur la tasse — n'est plus affiché ; ses fichiers restent.)
    public static class TitleScreen
    {
        public const float RW = 1920, RH = 1080;
        public static readonly Color Paper = EraTheme.Hex("#D8D0BD");
        static readonly Color Cream = EraTheme.Hex("#F4E6C4"), Brown = EraTheme.Hex("#2A1E14"), Brown2 = EraTheme.Hex("#5A4A3A"),
            StampRed = EraTheme.Hex("#B3261E"), Board = EraTheme.Hex("#EEDCB0"), BoardEdge = EraTheme.Hex("#4A2E18"),
            BoardLine = EraTheme.Hex("#DCC38E"), Rivet = EraTheme.Hex("#B8862E"), RivetEdge = EraTheme.Hex("#5A3A14"),
            BoardShadow = EraTheme.Hex("#2A1608");
        const string Melissa = "accueil/sprites/";

        // parent : la scène ; sceneW : sa largeur (la hauteur suit, même proportion 16:9).
        public static RectTransform Build(RectTransform parent, float sceneW, Action onStart, Action onCredits)
        {
            var root = UIKit.Place(UIKit.Node("Accueil 1920x1080", parent), 0, 0, RW, RH);
            root.localScale = Vector3.one * (sceneW / RW);
            UIKit.Stretch(UIKit.Rect(root, "Fond", Brown).rectTransform);   // sous le sous-main, si l'image manque

            // du fond vers le dessus (ordre du tableau de la consigne)
            Picture(root, Illu("accueil/sous_main"), "Sous-main", 1920, 1080, 960, 540, 0, null);                            // 1
            Picture(root, Mel("ticket-cavalier-tampon"), "Ticket cavalier", 440, 166, 1100, 135, 8, ShadowA);               // 2
            MapCard(root);                                                                                                   // 3
            Picture(root, Mel("ticket-diligence-tampon"), "Ticket diligence", 480, 181, 310, 890, 5, ShadowA);              // 4
            Picture(root, Mel("ticket-train-tampon"), "Ticket train", 460, 173, 810, 937, -6, ShadowA);                     // 5
            Picture(root, Illu("interface/deco/encrier"), "Encrier", 200, 127, 1220, 883, 0, null);                         // 6
            Picture(root, Illu("interface/deco/montre"), "Montre", 200, 128, 1760, 134, -12, null);                         // 7
            Picture(root, Mel("tasse"), "Tasse", 150, 171, 1775, 936, 0, null);                                             // 8 (décor)
            Picture(root, Illu("accueil/titre_hd"), "Titre", 560, 194, 1540, 307, 0, ShadowC);                              // 9
            Picture(root, Illu("interface/ruban_1840"), "Ruban 1840", 190, 90, 1765, 405, 4, null);                         // 10
            var sub = Text(root, "Sous-titre", "Agence Vandermeulen · Bruxelles, 1840", Font("IMFellEnglish-Italic", FontLib.IMFell), 30, Cream, 760, 44, 1540, 468); // 11
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            Signboard(root, onStart);                                                                                        // 12
            // 13, 14 : les tampons ; en WebGL, on ne peut pas quitter une page : « QUITTER » est caché et « CRÉDITS » recentré
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            StampText(root, "Tampon Crédits", "CRÉDITS", StampRed, 203, 66, web ? 1540 : 1411, 755, web ? 0 : 8, onCredits);
            if (!web) StampText(root, "Tampon Quitter", "QUITTER", Cream, 198, 66, 1671, 755, -5, Application.Quit);
            return root;
        }

        // ---------------------------------------------------------------- les images

        static Art Illu(string path) => MelissaArt.Illustre(path);
        static Art Mel(string file) => MelissaArt.Get(Melissa + file);

        // Les ombres nettes (sans flou), comme un papier posé : (dx, dy, couleur).
        static readonly (float dx, float dy, Color c) ShadowA = (4, 7, new Color(0, 0, 0, 0.25f)), ShadowB = (6, 9, new Color(0, 0, 0, 0.25f)),
            ShadowC = (0, 6, new Color(0, 0, 0, 0.30f));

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

        // Un dessin, avec son ombre (la même silhouette en noir, décalée). Dessin manquant : une étiquette avec son nom.
        static RawImage Picture(RectTransform parent, Art a, string name, float w, float h, float cx, float cy, float rot, (float dx, float dy, Color c)? shadow)
        {
            if (a == null)
            {
                var box = Centered(parent, name + " (à venir)", w, h, cx, cy, rot);
                UIKit.Stretch(UIKit.Rect(box, "Aplat", new Color(1, 1, 1, 0.25f)).rectTransform);
                var t = UIKit.Label(box, name, FontLib.Get(FontLib.Inter), 20, Brown, TextAnchor.MiddleCenter);
                UIKit.Stretch(t.rectTransform);
                t.raycastTarget = false;
                return null;
            }
            if (shadow != null)
            {
                var s = Centered(parent, "Ombre " + name, w, h, cx + shadow.Value.dx, cy + shadow.Value.dy, rot).gameObject.AddComponent<RawImage>();
                s.texture = a.Tex; s.color = shadow.Value.c; s.raycastTarget = false;
            }
            var img = Centered(parent, name, w, h, cx, cy, rot).gameObject.AddComponent<RawImage>();
            img.texture = a.Tex;
            img.raycastTarget = false;
            return img;
        }

        // 3. La carte illustrée (1060 x 602), dans un bord crème de 8 px et un trait de 3 px, l'ombre b.
        static void MapCard(RectTransform parent)
        {
            const float w = 1076, h = 618, cx = 628, cy = 429, rot = -2;
            var sh = Centered(parent, "Ombre Carte", w, h, cx + ShadowB.dx, cy + ShadowB.dy, rot);
            UIKit.Stretch(UIKit.Rect(sh, "Ombre", ShadowB.c).rectTransform);
            var card = Centered(parent, "Carte", w, h, cx, cy, rot);
            UIKit.Stretch(UIKit.Rect(card, "Trait", Brown).rectTransform);
            UIKit.Stretch(UIKit.Rect(card, "Bord crème", Cream).rectTransform, 3, 3, 3, 3);
            var map = Illu("carte/carte_1840");
            if (map != null)
            {
                var img = UIKit.Stretch(UIKit.Node("Carte 1840", card), 8, 8, 8, 8).gameObject.AddComponent<RawImage>();
                img.texture = map.Tex;
                img.raycastTarget = false;
            }
        }

        // ---------------------------------------------------------------- la pancarte « Ouvrir le guichet » (12)

        // Dessinée par le jeu : fond crème, bord de 4 px, coins de 8 px, filet intérieur de 5 px, 4 rivets ; deux lignes de texte.
        // Ombre pleine décalée de 7 px vers le bas. Au survol : elle monte de 10 px et se redresse (0,2 s) ; au clic : la partie.
        static void Signboard(RectTransform parent, Action onStart)
        {
            const float w = 524, h = 158, cx = 1540, cy = 609, rot = 2;
            var rt = Centered(parent, "Pancarte Ouvrir le guichet", w, h, cx, cy, rot);
            var shadow = UIKit.Shape(rt, "Ombre", 0, 7, w, h, new Rect(0, 0, w, h));
            shadow.Polygon(RoundRect(0, 0, w, h, 8), BoardShadow);
            var face = UIKit.Place(UIKit.Node("Pancarte", rt), 0, 0, w, h);
            UIKit.Stretch(UIKit.Rect(face, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(face, "Bois", 0, 0, w, h, new Rect(0, 0, w, h));
            var outer = RoundRect(2, 2, w - 4, h - 4, 8);
            g.Polygon(outer, Board);
            g.Polyline(RoundRect(4 + 2.5f + 4, 4 + 2.5f + 4, w - 2 * (4 + 2.5f + 4), h - 2 * (4 + 2.5f + 4), 4), 5, BoardLine, 0, 0, true);   // le filet intérieur
            g.Polyline(outer, 4, BoardEdge, 0, 0, true);
            foreach (var p in new[] { new Vector2(12 + 6, 12 + 6), new Vector2(w - 18, 18), new Vector2(18, h - 18), new Vector2(w - 18, h - 18) })
            {
                g.Circle(p, 6, Rivet);
                g.Ring(p, 5, RivetEdge, 2);
            }
            // les textes : marges 22 / 24 en haut et en bas, 74 sur les côtés, 8 px entre les lignes
            var l1 = UIKit.LabelAt(face, "Ouvrir le guichet", Font("Caveat-Bold", FontLib.Caveat), 66, Brown, 74, 22 - 8, w - 148, 76, TextAnchor.MiddleCenter);
            l1.horizontalOverflow = HorizontalWrapMode.Overflow; l1.verticalOverflow = VerticalWrapMode.Overflow; l1.raycastTarget = false;
            var l2 = UIKit.LabelAt(face, "lundi 2 mars 1840", Font("Caveat-Regular", FontLib.Caveat), 30, Brown2, 74, 22 + 66 + 8 - 4, w - 148, 36, TextAnchor.MiddleCenter);
            l2.horizontalOverflow = HorizontalWrapMode.Overflow; l2.raycastTarget = false;

            var lift = rt.gameObject.AddComponent<TitleLift>();
            lift.target = rt;
            lift.restPos = rt.anchoredPosition;
            lift.restRot = rot;
            var hv = face.gameObject.AddComponent<TitleHover>();
            hv.enter = () => lift.hover = true;
            hv.exit = () => lift.hover = false;
            hv.click = onStart;
        }

        // ---------------------------------------------------------------- les tampons (13, 14)

        // Le mot encadré d'un double trait de la couleur du texte (4 px en tout), coins de 4 px, à 80 % ; 100 % au survol.
        static void StampText(RectTransform parent, string name, string word, Color ink, float w, float h, float cx, float cy, float rot, Action onClick)
        {
            var rt = Centered(parent, name, w, h, cx, cy, rot);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0.8f;
            var g = UIKit.Shape(rt, "Cadre", 0, 0, w, h, new Rect(0, 0, w, h));
            g.Polyline(RoundRect(1, 1, w - 2, h - 2, 4), 1.6f, ink, 0, 0, true);
            g.Polyline(RoundRect(4, 4, w - 8, h - 8, 3), 1.6f, ink, 0, 0, true);
            g.raycastTarget = false;
            // l'espacement de 3 px entre les lettres : une espace fine entre chaque lettre (Unity n'a pas d'interlettrage)
            var spaced = string.Join(" ", word.ToCharArray());
            var t = UIKit.LabelAt(rt, spaced, Font("Caveat-Bold", FontLib.Caveat), 40, ink, 18, 4, w - 36, h - 8, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
            var hv = rt.gameObject.AddComponent<TitleHover>();
            hv.enter = () => group.alpha = 1f;
            hv.exit = () => group.alpha = 0.8f;
            hv.click = onClick;
        }

        // ---------------------------------------------------------------- outils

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

        // Les polices du dossier de l'accueil (Caveat Bold et Regular, IM FELL English Italic) ; à défaut, celles du jeu.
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

    // Survol et clic de l'accueil : seulement ce que la consigne demande.
    public class TitleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Action enter, exit, click;
        public void OnPointerEnter(PointerEventData e) { if (enter != null) Sons.Jouer(Son.Survol); enter?.Invoke(); }   // 30 nov. : les sons
        public void OnPointerExit(PointerEventData e) => exit?.Invoke();
        public void OnPointerClick(PointerEventData e) { if (click != null) Sons.Clic(); click?.Invoke(); }
    }

    // La pancarte de l'accueil : au survol, elle monte de 10 px et se redresse en 0,2 s ; elle revient de même.
    public class TitleLift : MonoBehaviour
    {
        public RectTransform target;
        public Vector2 restPos;
        public float restRot;
        public bool hover;
        float k;   // 0 : au repos ; 1 : levée et droite
        void Update()
        {
            if (target == null) return;
            k = Mathf.MoveTowards(k, hover ? 1 : 0, Time.unscaledDeltaTime / 0.2f);
            float e = k * k * (3 - 2 * k);
            target.anchoredPosition = restPos + new Vector2(0, 10 * e);
            target.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(restRot, 0, e));
        }
    }
}
