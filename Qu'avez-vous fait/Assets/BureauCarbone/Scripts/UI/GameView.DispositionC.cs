using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (soir, Sophie : « le casier à droite, la cour en billets », disposition C, Reglages.DispositionC).
    // Bloc 1 : à gauche, la fenêtre revient ; sous elle, sur le comptoir, le carnet : un clic ouvre la feuille de route
    // (GameView.FeuilleDeRoute.cs), et seulement lui (le clic sur le calendrier ne l'ouvre plus).
    public partial class GameView
    {
        // RÉGLAGE : le carnet fermé, posé sur le comptoir entre la montre et l'encrier
        static readonly Rect IlCarnet = new Rect(146, 744, 94, 98);

        bool CarnetVisible => Ill && Reglages.DispositionC && s != null && s.Phase == Phase.Day && !Choosing;

        // Le carnet : un petit registre fermé (couverture de cuir, coins, une étiquette crème « Feuille de route »).
        // Pas d'image de Melissa pour lui : il est dessiné.
        void IlCarnetView(Transform room)
        {
            if (!CarnetVisible) return;
            var r = IlCarnet;
            var node = UIKit.Place(UIKit.Node("Carnet", room), r.x, r.y, r.width, r.height);
            UIKit.Stretch(UIKit.Rect(node, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(node, "Dessin", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            g.raycastTarget = false;
            float w = r.width, h = r.height;
            // les pages, sous la couverture (un liseré crème à droite et en bas)
            FrPill(g, 6, 8, w - 8, h - 8, 5, EraTheme.Hex("#F3E6C8"), EraTheme.Hex("#8A6A3A"), 1.4f);
            // la couverture
            FrPill(g, 2, 2, w - 10, h - 10, 6, EraTheme.Hex("#3E2A1A"), Ink, 2f);
            // le dos (une bande plus sombre à gauche)
            g.Box(4, 4, 12, h - 14, EraTheme.Hex("#2A1C10"), Color.clear, 0);
            // l'étiquette
            FrPill(g, 22, 14, w - 38, 40, 4, EraTheme.Hex("#F6EBD2"), EraTheme.Hex("#8A6A3A"), 1.2f);
            var lab = UIKit.LabelAt(node, "Feuille\nde route", Title, 19, Ink, 22, 14, w - 38, 40, TextAnchor.MiddleCenter);
            lab.lineSpacing = 0.75f;
            lab.raycastTarget = false;
            node.localEulerAngles = new Vector3(0, 0, 2.5f);
            var hv = Hover.On(node);
            hv.scale = 1.08f;
            hv.offset = new Vector2(0, 4);
            hv.onClick = OpenRoadSheet;
            hv.tip = Tip(node, "La feuille de route", r.width / 2, -4, Ink, true).gameObject;
        }
    }
}
