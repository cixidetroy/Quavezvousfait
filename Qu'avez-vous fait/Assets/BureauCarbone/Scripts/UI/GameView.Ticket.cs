using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 28 nov. (soir) : la case de gauche d'un ticket de transport, sans le nom ni les mots. Quatre icônes et leurs chiffres,
    // en deux rangées : le prix (pièces) et les places (silhouette) ; la vitesse (flèches) et la fumée (nuage de Suie).
    // Un chiffre amélioré à l'atelier est écrit en vert.
    public partial class GameView
    {
        void TicketStats(RectTransform rt, Card c, Rect info)
        {
            float pad = Mathf.Min(info.width, info.height) * 0.08f;
            float cw = (info.width - 2 * pad) / 2, ch = (info.height - 2 * pad) / 2;
            StatCell(rt, Stat.Prix, c.Cost, c.Mods.Contains(Mod.Cout), info.x + pad, info.y + pad, cw, ch);
            StatCell(rt, Stat.Places, c.Seats, c.Mods.Contains(Mod.Places), info.x + pad + cw, info.y + pad, cw, ch);
            StatCell(rt, Stat.Vitesse, c.Speed, c.Mods.Contains(Mod.Vitesse), info.x + pad, info.y + pad + ch, cw, ch);
            StatCell(rt, Stat.Fumee, c.Smoke, c.Mods.Contains(Mod.Fumee), info.x + pad + cw, info.y + pad + ch, cw, ch);
        }

        enum Stat { Prix, Places, Vitesse, Fumee }

        static readonly Color StatAmeliore = EraTheme.Hex("#2E7D32");

        // Une case : l'icône à gauche, le chiffre à droite.
        void StatCell(RectTransform parent, Stat kind, int value, bool improved, float x, float y, float w, float h)
        {
            var cell = UIKit.Place(UIKit.Node("Case " + kind, parent), x, y, w, h);
            float icon = Mathf.Min(h * 0.82f, w * 0.52f);
            var box = UIKit.Place(UIKit.Node("Icône", cell), w * 0.04f, (h - icon) / 2, icon, icon);
            var art = IconArt(kind == Stat.Prix ? "interface/icones/pieces" : kind == Stat.Places ? "interface/icones/places"
                : kind == Stat.Vitesse ? "interface/icones/vitesse" : "interface/icones/suie");
            if (art != null)
            {
                var r = Fit(art, 0, 0, icon, icon);
                DrawAt(box, art, r, "Dessin");
            }
            else
            {
                var g = UIKit.Stretch(UIKit.Node("Dessin", box)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, 24, 24);
                g.raycastTarget = false;
                StatIcon(g, kind);
            }
            var tx = UIKit.LabelAt(cell, value.ToString(), Hand, Mathf.RoundToInt(h * 0.95f), improved ? StatAmeliore : Ink,
                w * 0.04f + icon, 0, w - icon - w * 0.04f, h, TextAnchor.MiddleCenter, FontStyle.Bold);
            tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 10; tx.resizeTextMaxSize = Mathf.Max(10, Mathf.RoundToInt(h * 0.95f));
            tx.raycastTarget = false;
        }

        // Les icônes illustrées de 1840 (pièces et Suie existent ; places et vitesse à venir, voir Docs/dessins-a-fournir-1840-carte-et-tickets.md) ;
        // sans dessin, elles sont dessinées en code.
        Art IconArt(string path) => MelissaArt.Illustre(path);

        // Les icônes dessinées en code (repère 24 x 24, y vers le bas).
        void StatIcon(ShapeGraphic g, Stat kind)
        {
            switch (kind)
            {
                case Stat.Prix:
                    g.Circle(new Vector2(12, 12), 10, EraTheme.Hex("#E0B040"));
                    g.Ring(new Vector2(12, 12), 10, Ink, 2);
                    g.Ring(new Vector2(12, 12), 6, Ink, 1.2f);
                    break;
                case Stat.Places:
                    // une silhouette : la tête et les épaules
                    g.Circle(new Vector2(12, 7), 4.6f, Ink);
                    g.Path("M 3 23 C 3 15 7 12.5 12 12.5 C 17 12.5 21 15 21 23 Z", Ink, Ink, 0);
                    break;
                case Stat.Vitesse:
                    // deux chevrons vers la droite
                    g.Polyline(new[] { new Vector2(3, 4), new Vector2(11, 12), new Vector2(3, 20) }, 3.2f, Ink);
                    g.Polyline(new[] { new Vector2(12, 4), new Vector2(20, 12), new Vector2(12, 20) }, 3.2f, Ink);
                    break;
                case Stat.Fumee:
                    g.Circle(new Vector2(8, 14), 5.5f, EraTheme.Hex("#5E5E5E"));
                    g.Circle(new Vector2(14, 10), 6.5f, EraTheme.Hex("#5E5E5E"));
                    g.Circle(new Vector2(18, 15), 4.5f, EraTheme.Hex("#5E5E5E"));
                    g.Box(6, 14, 14, 5.5f, EraTheme.Hex("#5E5E5E"), Color.clear, 0);
                    break;
            }
        }
    }
}
