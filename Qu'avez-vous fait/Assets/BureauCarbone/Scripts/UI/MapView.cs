using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // La carte des voyages : côtes (placeholder vectoriel), tracés, marqueurs, taches, brume.
    // À terme, la carte dessinée par Sophie remplacera les côtes (une image sous le dessin).
    public class MapView
    {
        // Côtes de la maquette (repère SVG 520 x 620).
        static readonly string[] Coasts =
        {
            "M0 110 L58 104 L92 150 L84 200 L82 228 L50 262 L0 276 Z",
            "M318 230 L328 205 L345 120 L520 95 L520 430 L478 412 L468 438 L446 425 L456 400 L432 368 L414 338 L398 332 L388 348 L372 352 L352 350 L334 372 L304 384 L272 404 L246 386 L252 334 L288 322 L300 292 L284 262 L304 244 Z",
            "M286 135 L312 138 L320 172 L312 198 L292 204 L298 182 L284 160 Z",
            "M258 158 L278 155 L281 180 L262 186 Z",
            "M232 478 L330 466 L408 484 L440 540 L420 620 L232 620 Z"
        };

        static readonly Rect CloseView = new Rect(150, 60, 340, 380);
        static readonly Rect WideView = new Rect(0, 40, 520, 460);

        readonly EraTheme th;
        readonly ShapeGraphic g;
        readonly Image fog;
        readonly UIKit.Box noteBox, flashBox;
        readonly Text noteTxt, flashTitle, flashTxt;
        readonly Dictionary<string, Text> labels = new Dictionary<string, Text>();

        public MapView(Transform parent, float x, float y, float w, float h, EraTheme theme)
        {
            th = theme;
            var box = UIKit.MakeBox(parent, "Carte", x, y, w, h, th.Sea, th.Ink, 3, 6, th.Ink);
            box.Content.gameObject.AddComponent<RectMask2D>();
            g = UIKit.Stretch(UIKit.Node("Dessin", box.Content)).gameObject.AddComponent<ShapeGraphic>();
            g.fit = ShapeGraphic.FitMode.Slice;
            g.viewBox = CloseView;

            fog = UIKit.Rect(box.Content, "Brume", new Color(0.24f, 0.24f, 0.24f, 0f));
            UIKit.Stretch(fog.rectTransform);

            float iw = w - 6, ih = h - 6;
            noteBox = UIKit.MakeBox(box.Content, "Note", 12, ih - 12 - 34, iw - 24, 34, th.Paper, th.Ink, 2, 0, th.Ink);
            noteTxt = UIKit.Label(noteBox.Content, "", th.UiFont, 16, th.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(noteTxt.rectTransform, 8, 0, 8, 0);
            noteBox.Root.gameObject.SetActive(false);

            flashBox = UIKit.MakeBox(box.Content, "Flash info", 12, 12, iw - 24, 64, EraTheme.Hex("#E6007E"), th.Ink, 3, 0, th.Ink);
            flashBox.Root.localEulerAngles = new Vector3(0, 0, 1f);
            flashTitle = UIKit.LabelAt(flashBox.Content, "", FontLib.Get(FontLib.Bangers), 22, EraTheme.Hex("#FFE600"), 10, 2, iw - 50, 28);
            flashTxt = UIKit.LabelAt(flashBox.Content, "", th.UiFont, 16, Color.white, 10, 30, iw - 50, 26);
            flashBox.Root.gameObject.SetActive(false);
        }

        static Vector2 V(P2 p) => new Vector2(p.x, p.y);

        public void Refresh(GameSession s, bool live, bool final, string note, FlashInfo flash)
        {
            g.viewBox = final || s.WideMap ? WideView : CloseView;
            g.Clear();
            foreach (var d in Coasts) g.Path(d, th.Land, th.Ink, th.Stroke);

            // Taches laissées par les voyages très polluants, de toutes les époques.
            foreach (var st in s.Stains)
            {
                Color c = final ? EraTheme.Hex("#B08A5C") : st.Era == "1840" ? EraTheme.Hex("#141414") : EraTheme.Hex("#4A4A4A");
                c.a = final ? 0.7f : st.Era == "1840" ? 0.28f : 0.35f;
                g.Circle(new Vector2(st.X, st.Y), final ? st.R * 1.3f : st.R, c);
            }

            var used = new HashSet<string> { "bru" };
            if (live)
            {
                s.UpdateTrips();
                foreach (var t in s.Trips)
                {
                    if (!Eras.Cities.TryGetValue(t.From, out var pa) || !Eras.Cities.TryGetValue(t.To, out var pb)) continue;
                    Vector2 a = V(pa), b = V(pb);
                    var c = Control(a, b, t.Type);
                    var col = t.Type == TransportType.Air && s.Era != "1840" ? th.Accent : th.Ink;
                    if (t.Arrived) col.a = 0.45f;
                    float dash = 0, gap = 0;
                    switch (t.Type)
                    {
                        case TransportType.Air: dash = 4; gap = 5; break;
                        case TransportType.Sea: dash = 8; gap = 5; break;
                        case TransportType.Bike: dash = 2; gap = 4; break;
                    }
                    g.Polyline(SvgPath.Quad(a, c, b), t.Type == TransportType.Rail ? 2.6f : 2f, col, dash, gap);
                    var p = SvgPath.QuadPoint(a, c, b, t.Progress(s.MapT));
                    g.Circle(p, 6.5f, th.Ink);
                    g.Circle(p, 4.5f, t.Arrived ? th.Ink : th.Paper);
                    used.Add(t.From);
                    used.Add(t.To);
                }
            }

            foreach (var kv in labels) kv.Value.gameObject.SetActive(false);
            foreach (var key in used)
            {
                if (!Eras.Cities.TryGetValue(key, out var p)) continue;
                g.Circle(V(p), key == "bru" ? 4.5f : 3f, th.Ink);
                PlaceLabel(key, p);
            }

            int palier = s.Palier;
            fog.color = new Color(0.24f, 0.24f, 0.24f, new[] { 0f, 0.18f, 0.36f, 0.55f }[Mathf.Clamp(palier, 0, 3)]);

            noteBox.Root.gameObject.SetActive(!string.IsNullOrEmpty(note));
            noteTxt.text = note ?? "";
            flashBox.Root.gameObject.SetActive(flash != null);
            if (flash != null) { flashTitle.text = flash.Title; flashTxt.text = flash.Text; }
        }

        // Point de contrôle de la courbe : les vols bombent fort, la mer un peu, le reste presque droit.
        static Vector2 Control(Vector2 a, Vector2 b, TransportType type)
        {
            float dx = b.x - a.x, dy = b.y - a.y, len = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy));
            float k = type == TransportType.Air ? 0.28f : type == TransportType.Sea ? 0.14f : 0.05f;
            return new Vector2((a.x + b.x) / 2 - dy * k, (a.y + b.y) / 2 + dx * k - (type == TransportType.Air ? len * 0.1f : 0));
        }

        void PlaceLabel(string key, P2 p)
        {
            if (!labels.TryGetValue(key, out var t))
            {
                t = UIKit.Label(g.transform, Eras.CityNames[key], th.UiFont, 14, th.Ink, TextAnchor.LowerLeft, FontStyle.Bold);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = th.Paper;
                o.effectDistance = new Vector2(1.5f, -1.5f);
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = Vector2.zero;
                rt.sizeDelta = new Vector2(200, 30);
                labels[key] = t;
            }
            t.gameObject.SetActive(true);
            t.fontSize = Mathf.Max(10, Mathf.RoundToInt((key == "bru" ? 12f : 10.5f) * g.Scale));
            var local = g.ToLocal(new Vector2(p.x + 5, p.y - 3));
            t.rectTransform.anchoredPosition = local - g.rectTransform.rect.center;
        }
    }
}
