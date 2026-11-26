using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Une carte du deck (104 x 138), comme dans les maquettes. Placeholder en attendant les dessins de la graphiste.
    public static class CardView
    {
        public const float W = 104, H = 138;

        public static UIKit.Box Make(Transform parent, Card c, EraTheme th, float x, float y, bool dim = false, string tag = null)
        {
            Color fill = Color.white, ink = th.Ink, sub = th.Muted;
            if (c.Kind == CardKind.Action) fill = th.ActionBg;
            if (c.Kind == CardKind.Suie) { fill = EraTheme.Hex("#8A8A8A"); ink = Color.white; sub = Color.white; }
            if (c.Kind == CardKind.Prime) { fill = th.Gold; ink = Color.white; sub = Color.white; }

            var box = UIKit.MakeBox(parent, "Carte " + c.Name, x, y, W, H, fill, th.Ink, 3, 3, th.Ink);
            box.Fill.raycastTarget = true;
            var ui = FontLib.Get(FontLib.Inter);
            var root = box.Content;

            if (c.Kind == CardKind.Suie)
            {
                root.gameObject.AddComponent<RectMask2D>();
                for (int i = -4; i < 10; i++)
                {
                    var stripe = UIKit.Rect(root, "Rayure", new Color(1, 1, 1, 0.12f));
                    UIKit.Place(stripe.rectTransform, i * 14, -10, 6, 170).localRotation = Quaternion.Euler(0, 0, -35);
                }
                UIKit.LabelAt(root, "Suie", th.TitleFont, 17, ink, 6, 6, 88, 24);
                UIKit.LabelAt(root, "Injouable. Elle prend une place dans ta main.", ui, 11, sub, 6, 40, 88, 80, TextAnchor.UpperLeft, FontStyle.Bold);
            }
            else if (c.Kind == CardKind.Prime)
            {
                UIKit.LabelAt(root, "Prime", th.TitleFont, 17, ink, 6, 6, 88, 24);
                UIKit.LabelAt(root, (c.From ?? "") + " · +2 F quand tu la pioches. Ensuite, elle encombre ta main.", ui, 11, sub, 6, 40, 88, 80, TextAnchor.UpperLeft, FontStyle.Bold);
            }
            else
            {
                if (c.Kind == CardKind.Action) UIKit.Place(UIKit.Rect(root, "Bande", th.Hi).rectTransform, 0, 0, W - 6, 5);
                var cost = UIKit.MakeBox(root, "Coût", 2, 2, 28, 20, th.Hi, th.Ink, 2, 0, th.Ink);
                var ct = UIKit.Label(cost.Content, c.Cost + " F", ui, 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(ct.rectTransform);
                var name = UIKit.LabelAt(root, c.Name, th.TitleFont, 15, ink, 34, 3, 62, 34, TextAnchor.UpperLeft);
                name.lineSpacing = 0.85f;
                name.resizeTextForBestFit = true; name.resizeTextMinSize = 10; name.resizeTextMaxSize = 15;
                name.verticalOverflow = VerticalWrapMode.Truncate;
                if (c.Kind == CardKind.Transport)
                {
                    var icon = UIKit.Shape(root, "Dessin", 18, 40, 62, 34, new Rect(0, 0, 74, 44));
                    Icon(icon, c.T.type, th.Ink);
                    UIKit.LabelAt(root, TypeNames.Nom(c.T.type), ui, 11, ink, 5, 78, 50, 16, TextAnchor.UpperLeft, FontStyle.Bold);
                    UIKit.LabelAt(root, "vitesse " + c.Speed, ui, 11, ink, 40, 78, 53, 16, TextAnchor.UpperRight, FontStyle.Bold);
                    UIKit.LabelAt(root, RouteBuilder.Places(c.Seats), ui, 11, ink, 5, 96, 50, 16, TextAnchor.UpperLeft, FontStyle.Bold);
                    UIKit.LabelAt(root, c.Smoke > 0 ? "fume " + c.Smoke : "propre", ui, 11, c.Smoke > 0 ? sub : th.Good, 40, 96, 53, 16, TextAnchor.UpperRight, FontStyle.Bold);
                }
                else
                {
                    UIKit.LabelAt(root, c.A.texte, ui, 11, sub, 5, 42, 88, 86, TextAnchor.UpperLeft, FontStyle.Bold);
                }
            }

            if (tag != null)
            {
                var tg = UIKit.MakeBox(root, "Repère", W - 6 - 72, 112, 70, 16, th.Hi, th.Hi, 0, 0, th.Hi);
                var tt = UIKit.Label(tg.Content, tag, ui, 9, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(tt.rectTransform);
            }
            if (dim)
            {
                var cg = box.Root.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.5f;
            }
            return box;
        }

        // Silhouettes simples des transports (repère 74 x 44, comme les maquettes).
        public static void Icon(ShapeGraphic g, string type, Color ink)
        {
            const float w = 2.2f;
            switch (type)
            {
                case "sea":
                    g.Polyline(new[] { new Vector2(8, 28), new Vector2(66, 28), new Vector2(58, 38), new Vector2(16, 38) }, w, ink, 0, 0, true);
                    g.Polyline(new[] { new Vector2(36, 28), new Vector2(36, 4), new Vector2(52, 22), new Vector2(36, 22) }, w, ink);
                    break;
                case "rail":
                    g.Box(8, 12, 44, 20, Color.clear, ink, w);
                    g.Polyline(new[] { new Vector2(52, 18), new Vector2(62, 18), new Vector2(62, 32), new Vector2(52, 32) }, w, ink);
                    g.Polyline(new[] { new Vector2(20, 12), new Vector2(20, 4), new Vector2(28, 4), new Vector2(28, 12) }, w, ink);
                    foreach (var x in new[] { 18f, 34f, 50f }) g.Disc(new Vector2(x, 36), 4, Color.clear, ink, w);
                    break;
                case "tram":
                    g.Box(10, 14, 50, 18, Color.clear, ink, w);
                    g.Polyline(new[] { new Vector2(35, 14), new Vector2(28, 4), new Vector2(20, 4) }, w, ink);
                    foreach (var x in new[] { 20f, 50f }) g.Disc(new Vector2(x, 36), 4, Color.clear, ink, w);
                    break;
                case "space":
                    g.Polyline(new[] { new Vector2(37, 4), new Vector2(48, 30), new Vector2(26, 30) }, w, ink, 0, 0, true);
                    g.Polyline(new[] { new Vector2(30, 30), new Vector2(26, 40) }, w, ink);
                    g.Polyline(new[] { new Vector2(44, 30), new Vector2(48, 40) }, w, ink);
                    g.Disc(new Vector2(37, 20), 3, Color.clear, ink, w);
                    break;
                case "gallery":
                    g.Polyline(new[] { new Vector2(8, 40), new Vector2(8, 18), new Vector2(20, 6), new Vector2(54, 6), new Vector2(66, 18), new Vector2(66, 40) }, w, ink);
                    g.Box(22, 20, 30, 16, Color.clear, ink, w);
                    break;
                case "air":
                    g.Polyline(new[] { new Vector2(8, 22), new Vector2(66, 22) }, w + 1, ink);
                    g.Polyline(new[] { new Vector2(30, 22), new Vector2(42, 6), new Vector2(48, 6), new Vector2(42, 22) }, w, ink);
                    g.Polyline(new[] { new Vector2(30, 22), new Vector2(42, 38), new Vector2(48, 38), new Vector2(42, 22) }, w, ink);
                    g.Polyline(new[] { new Vector2(10, 22), new Vector2(8, 14), new Vector2(14, 14), new Vector2(18, 22) }, w, ink);
                    break;
                default:
                    g.Box(10, 10, 40, 20, Color.clear, ink, w);
                    g.Polyline(new[] { new Vector2(50, 22), new Vector2(62, 22), new Vector2(62, 30), new Vector2(50, 30) }, w, ink);
                    g.Disc(new Vector2(20, 34), 6, Color.white, ink, w);
                    g.Disc(new Vector2(46, 34), 6, Color.white, ink, w);
                    break;
            }
        }
    }
}
