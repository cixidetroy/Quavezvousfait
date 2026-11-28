using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 28 nov. : l'écran illustré de 1840 (réglage « style1840 » : "illustre"). Les images viennent de
    // Resources/Provisoire/1840-illustre/<chemin> (Docs/1840/prompts-assets-1840-illustre.md) ; tant qu'une image manque, une forme
    // de remplacement (un aplat de couleur et le nom du fichier) tient sa place pour que le jeu tourne.
    // Restent ceux de Melissa : les tickets de transport, les portraits en couleur (perso/*C.png), la tasse.
    public partial class GameView
    {
        // le style illustré n'existe qu'en 1840
        bool Ill => s != null && s.Era != null && s.Era.id == "1840" && s.Era.Illustre;

        // ---- les places de l'écran illustré (scène 1600 x 900, d'après montage-1840-fenetre.png, 1920 x 1080 réduit à 83 %)
        static readonly Rect IlMap = new Rect(350, 92, 924, 522);       // la carte, ≈ 58 % de la largeur
        static readonly Rect IlHand = new Rect(1290, 96, 300, 612);     // la colonne des tickets, empilés
        static readonly Rect IlPanel = new Rect(14, 404, 222, 224);     // sous la fenêtre : le calendrier du mois et la caisse
        static readonly Rect IlWindow = new Rect(22, 98, 296, 290);     // la fenêtre (dans le fond) et ses vitres
        static readonly Rect IlCounter = new Rect(338, 622, 700, 278);  // le comptoir, en bas
        static readonly Rect IlTitle = new Rect(18, 4, 252, 84), IlYear = new Rect(276, 14, 168, 62);
        static readonly Rect IlWeeks = new Rect(466, 8, 788, 76);       // le semainier
        static readonly Rect IlMoney = new Rect(1270, 10, 156, 68), IlSoot = new Rect(1434, 10, 156, 68);
        static readonly Rect IlDraw = new Rect(14, 654, 196, 210), IlDiscard = new Rect(216, 716, 112, 148);

        Font Title => TitleScreen.Font("Caveat-Bold", FontLib.Caveat);

        Art IlluArt(string path) => Ill ? MelissaArt.Illustre(path) : null;

        // Couleur des formes de remplacement, par famille d'images.
        static Color PlaceholderColor(string path)
        {
            if (path.StartsWith("carte/")) return EraTheme.Hex("#C9D8A4");
            if (path.StartsWith("cartes/")) return EraTheme.Hex("#3E5A7E");
            if (path.StartsWith("vehicules/")) return EraTheme.Hex("#D9C49C");
            if (path.Contains("pastille")) return EraTheme.Hex("#2C3E5C");
            if (path.Contains("ruban")) return EraTheme.Hex("#A84432");
            if (path.Contains("fond_bureau") || path.EndsWith("/comptoir")) return EraTheme.Hex("#6B4426");
            return EraTheme.Hex("#F1E6CC");   // papier crème : panneaux, bordereau, pancartes
        }

        // L'image illustrée dans (x, y, w, h), à ses proportions (ax, ay : où elle se cale), ou étirée (stretch).
        // Sans image : la forme de remplacement, avec le nom du fichier écrit petit dans un coin.
        RectTransform Illu(Transform parent, string path, float x, float y, float w, float h, string name, bool stretch = false, float ax = 0.5f, float ay = 0.5f)
        {
            var a = MelissaArt.Illustre(path);
            if (a != null)
            {
                var r = stretch ? new Rect(x, y, w, h) : Fit(a, x, y, w, h, ax, ay);
                return DrawAt(parent, a, r, name).rectTransform;
            }
            var box = UIKit.Place(UIKit.Node(name + " (à venir)", parent), x, y, w, h);
            var col = PlaceholderColor(path);
            UIKit.Stretch(UIKit.Rect(box, "Bord", new Color(0.1f, 0.08f, 0.06f, 0.85f)).rectTransform);
            UIKit.Stretch(UIKit.Rect(box, "Aplat", col).rectTransform, 2, 2, 2, 2);
            bool dark = col.r + col.g + col.b < 1.5f;
            var label = UIKit.LabelAt(box, path + ".png", Ui, 10, dark ? new Color(1, 1, 1, 0.55f) : new Color(0, 0, 0, 0.4f), 5, 2, w - 10, 14, TextAnchor.UpperLeft);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return box;
        }
    }
}
