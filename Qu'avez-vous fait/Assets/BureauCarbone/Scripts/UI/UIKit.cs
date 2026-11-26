using System;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Petites fonctions pour construire l'interface en code (uGUI), en coordonnées
    // « haut-gauche » comme la maquette HTML (x vers la droite, y vers le bas, en pixels de la scène 1280 x 720).
    public static class UIKit
    {
        public class Box
        {
            public RectTransform Root;
            public RectTransform Content;
            public Image Fill;
            public Image Border;
            public Image Shadow;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Rect(Transform parent, string name, Color c, bool raycast = false)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = raycast;
            return img;
        }

        // Cadre « ligne claire » : ombre portée pleine, bordure d'encre, fond.
        public static Box MakeBox(Transform parent, string name, float x, float y, float w, float h,
            Color fill, Color border, float borderWidth, float shadow, Color shadowColor)
        {
            var b = new Box { Root = Place(Node(name, parent), x, y, w, h) };
            if (shadow > 0)
            {
                b.Shadow = Rect(b.Root, "Ombre", shadowColor);
                Stretch(b.Shadow.rectTransform, shadow, shadow, -shadow, -shadow);
            }
            b.Border = Rect(b.Root, "Bord", border);
            Stretch(b.Border.rectTransform);
            b.Fill = Rect(b.Root, "Fond", fill);
            Stretch(b.Fill.rectTransform, borderWidth, borderWidth, borderWidth, borderWidth);
            b.Content = Stretch(Node("Contenu", b.Root), borderWidth, borderWidth, borderWidth, borderWidth);
            return b;
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color color,
            TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal, float lineSpacing = 1f)
        {
            var rt = Node("Texte", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.lineSpacing = lineSpacing;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = text ?? "";
            return t;
        }

        public static Text LabelAt(Transform parent, string text, Font font, int size, Color color,
            float x, float y, float w, float h, TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var t = Label(parent, text, font, size, color, align, style);
            Place(t.rectTransform, x, y, w, h);
            return t;
        }

        // Hauteur nécessaire pour un texte de largeur donnée.
        public static float FitHeight(Text t, float width)
        {
            t.rectTransform.sizeDelta = new Vector2(width, t.rectTransform.sizeDelta.y);
            var settings = t.GetGenerationSettings(new Vector2(width, 0));
            float h = t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, settings) / t.pixelsPerUnit;
            t.rectTransform.sizeDelta = new Vector2(width, h);
            return h;
        }

        public static float FitWidth(Text t)
        {
            var settings = t.GetGenerationSettings(Vector2.zero);
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(t.text, settings) / t.pixelsPerUnit;
        }

        // Largeur d'un texte sur une ligne, sans créer d'objet (playtest du 26 nov. : un texte de mesure créé puis détruit
        // restait affiché une image, au milieu de la carte, et faisait un fantôme derrière les noms des villes).
        static TextGenerator measure;
        public static float TextWidth(string text, Font font, int size, FontStyle style = FontStyle.Normal)
        {
            if (string.IsNullOrEmpty(text) || font == null) return 0;
            if (measure == null) measure = new TextGenerator();
            var st = new TextGenerationSettings
            {
                font = font, fontSize = size, fontStyle = style, lineSpacing = 1, richText = false, scaleFactor = 1,
                textAnchor = TextAnchor.MiddleCenter, horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow, generationExtents = Vector2.zero, pivot = new Vector2(0.5f, 0.5f),
                generateOutOfBounds = true, color = Color.white
            };
            return measure.GetPreferredWidth(text, st);
        }

        public static Button MakeButton(Transform parent, string label, float x, float y, float w, float h,
            EraTheme th, Action onClick, bool ghost = false, int fontSize = 20, float shadow = 4, Font font = null)
        {
            var fill = ghost ? th.Paper : th.Accent;
            var ink = ghost ? th.Ink : th.AccentInk;
            var box = MakeBox(parent, "Bouton " + label, x, y, w, h, fill, th.Ink, 3, shadow, th.Ink);
            box.Fill.raycastTarget = true;
            var btn = box.Root.gameObject.AddComponent<Button>();
            btn.targetGraphic = box.Fill;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1, 1, 1, 0.5f);
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var t = Label(box.Content, label, font ? font : th.UiFont, fontSize, ink, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 8, 4, 8, 4);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = fontSize;
            return btn;
        }

        // Case de récitatif façon BD : fond de couleur, bord d'encre, largeur ajustée au texte.
        public static RectTransform Recit(Transform parent, string text, float x, float y, EraTheme th, int size = 15)
        {
            var box = MakeBox(parent, "Récitatif", x, y, 10, size + 11, th.RecitBg, th.Ink, 2, 0, th.Ink);
            var t = Label(box.Content, text, th.TitleFont, size, th.RecitInk, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(t.rectTransform, 10, 0, 6, 0);
            box.Root.sizeDelta = new Vector2(FitWidth(t) + 24, size + 11);
            return box.Root;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static ShapeGraphic Shape(Transform parent, string name, float x, float y, float w, float h, Rect viewBox,
            ShapeGraphic.FitMode fit = ShapeGraphic.FitMode.Stretch)
        {
            var rt = Place(Node(name, parent), x, y, w, h);
            var g = rt.gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = viewBox;
            g.fit = fit;
            return g;
        }
    }
}
