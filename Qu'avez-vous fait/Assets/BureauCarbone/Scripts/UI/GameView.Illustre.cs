using System.Collections.Generic;
using System.Linq;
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
        bool Ill => s != null && Reglages.EstIllustre(s.Era);   // 30 nov. : 1840, et 1960 (Reglages.Ecran1960Illustre)

        // ---- les places de l'écran illustré (scène 1600 x 900), mesurées en % sur montage-1840-final-v2.png (28 nov. (écran final))
        static readonly Rect IlMapAvant = new Rect(328, 104, 947, 523);     // la carte : 20,5–79,7 % ; 11,5–69,7 %
        static readonly Rect IlHandAvant = new Rect(1291, 99, 293, 575);    // les tickets : 80,7–99 %, à partir de y 11 %
        // 30 nov. (soir, disposition C, Reglages.DispositionC) : fenêtre 21–235, carte 249–1196 (même taille), cour 1208–1590
        const float IlDecalageC = 79;   // de combien la carte (et le comptoir sous elle) glisse vers la gauche
        static Rect IlMap0 => Reglages.DispositionC ? new Rect(IlMapAvant.x - IlDecalageC, IlMapAvant.y, IlMapAvant.width, IlMapAvant.height) : IlMapAvant;
        static Rect IlHand0 => Reglages.DispositionC ? new Rect(1208, 99, ilMatinC ? ilCourMatinW : 382, 575) : IlHandAvant;
        // 30 nov. (Gabriel, disposition « la cour », Reglages.Cour) : la carte poussée à gauche (le casier du matin, à gauche,
        // passe dessus) ; les tickets choisis vont dans le tiroir du bord droit, qui s'ouvre par-dessus la cour ; entre la carte
        // et la lisière des tickets rangés, la cour : les véhicules, pendant qu'on fait monter les voyageurs
        static readonly Rect IlMapCour = new Rect(64, 104, 947, 523);
        static readonly Rect IlCour = new Rect(1030, 99, Mathf.Min(Reglages.CourLargeur, 1600 - Reglages.TiroirLisiere - 12 - 1030), 572);
        static Rect IlMap => Reglages.Cour ? IlMapCour : IlMap0;
        static Rect IlHand => IlHand0;
        // le tiroir des billets est-il au bord gauche ?
        static bool HandLeft => IlHand.center.x < SW / 2;
        static readonly Rect IlPanel = new Rect(14, 404, 222, 224);     // (l'ancien panneau sous la fenêtre : plus affiché)
        static readonly Rect IlWindowAvant40 = new Rect(29, 92, 286, 363);     // la fenêtre : 1,8–19,7 % ; 10,2–50,6 %
        // disposition C : 214 px de large (la largeur de la maquette), à ses proportions
        // (30 nov. soir, Sophie : « la fenêtre à gauche est trop petite ») : à sa taille d'origine, centrée sur la colonne de gauche ;
        // les bords de son cadre passent sous le bord de l'écran et derrière le cadre de la carte
        static Rect IlWindow40 => Reglages.DispositionC ? new Rect(128 - 143, 92, 286, 363) : IlWindowAvant40;
        // 30 nov. (Sophie, 1960 : « la fenêtre est trop basse, et les panneaux aussi ») : la vitrine juste sous le ruban (y 150 en
        // 1920 × 1080), x 25–370, à ses proportions ; les pancartes dessous, 15 px d'écart, même largeur, au-dessus de la bande orange
        static Rect IlWindow60 => Reglages.DispositionC ? new Rect(128 - 144, 125, 288, 213) : new Rect(21, 125, 288, 213);
        static Rect IlWindow => MelissaArt.Moderne ? IlWindow60 : IlWindow40;
        static Rect IlWall0 => new Rect(325 - (Reglages.DispositionC ? IlDecalageC : 0), 635, 957, 175);    // le mur du hall : 20,3–80,1 % ; 70,6–90 %
        // 30 nov. (soir, Gabriel : « le fond bugue depuis que la carte est à gauche ») : le mur du hall suit la carte (le haut crème
        // du mur reste caché derrière elle au lieu de dépasser à sa droite)
        static Rect IlWall => Reglages.Cour ? new Rect(IlMap.x - 3, IlWall0.y, IlMap.width + 6, IlWall0.height) : IlWall0;
        const float IlCounterTop = 783;                                 // le haut du comptoir, toute la largeur : y 87 %
        const float IlDeskLine = 842;                                   // la ligne où les objets sont posés : y 93,5 %
        static Rect IlCounter => new Rect(325 - (Reglages.DispositionC ? IlDecalageC : 0), 612, 957, 288);  // la zone des voyageurs (du haut des bustes au bas)
        static readonly Rect IlTitle = new Rect(11, 4, 288, 95), IlYear0 = new Rect(179, 82, 132, 62);
        // 30 nov. (soir, disposition « la cour ») : sans le titre, le ruban de l'année monte dans le coin en haut à gauche
        static Rect IlYear => Reglages.Cour ? new Rect(20, 24, 150, 66) : IlYear0;
        static readonly Rect IlWeeks = new Rect(363, 21, 863, 82);      // le semainier : 22,7–76,6 % ; 2,3–11,4 %
        static readonly Rect IlMoney = new Rect(1277, 21, 144, 41), IlSoot = new Rect(1435, 21, 144, 41);   // x 79,8 % et 89,7 %, l 9 %
        static readonly Rect IlBenchSign40 = new Rect(24, 535, 277, 0), IlOustSignAvant40 = new Rect(43, 651, 239, 0); // h : selon l'image
        // disposition C : la pancarte tient sous la fenêtre plus étroite (elle ne mord pas sur la carte)
        static Rect IlOustSign40 => Reglages.DispositionC ? new Rect(21, 651, 214, 0) : IlOustSignAvant40;
        static Rect IlBenchSign => MelissaArt.Moderne ? new Rect(21, 351, 288, 0) : IlBenchSign40;
        // 30 nov. : avec la cour, la carte va jusqu'au bord gauche ; en 1960 et 2020 la pancarte se posait dessus : elle descend comme en 1840
        static Rect IlOustSign => MelissaArt.Moderne && !Reglages.Cour && !Reglages.DispositionC ? new Rect(21, 464, 288, 0) : IlOustSign40;
        static readonly Rect IlDraw = new Rect(1357, 681, 192, 110);    // la pioche : x 84,8 %, y 75,7 %, l 12 %
        const float IlTicketGap = 5;                                    // 0,6 % entre deux tickets
        const float IlTicketFrame = 12;                                 // le cadre jaune dépasse de 12 px de chaque côté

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

        // Un aplat d'une couleur, comme dessin (la carte, tant que carte_1840.png n'existe pas).
        static Art FlatArt(Color c)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "Aplat" };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            tex.SetPixels32(px);
            tex.Apply();
            return new Art { Tex = tex, Src = new Rect(0, 0, 4, 4), Provisoire = true };
        }

        static readonly Color Cream = EraTheme.Hex("#F6EBD0"), Wood = EraTheme.Hex("#6B4426"), WoodDark = EraTheme.Hex("#3E2614");
        static readonly Color Navy = EraTheme.Hex("#22324F"), Brick = EraTheme.Hex("#A84432"), TitleInk = EraTheme.Hex("#1F4E4A");
        static readonly Color Today = new Color(0.95f, 0.80f, 0.30f, 0.85f);

        RectTransform band;          // le bandeau du haut : titre, année, semainier, argent, Suie
        RectTransform windowView;    // les vitres de la fenêtre : la place de la vue de l'extérieur (pas encore choisie)

        // ================================================================ bloc 2 : la disposition

        // Le fond (interface/fond_bureau.png) et sa fenêtre en haut à gauche. Les vitres : un emplacement masqué où l'on glissera
        // la vue de l'extérieur, qui changera avec la Suie ; pour l'instant elles restent blanches.
        // 30 nov. (2020) : la couleur du panneau de chaque monde (casier, places, trait autour de la carte)
        static Color WorldPanel
        {
            get
            {
                switch (MelissaArt.IlluMonde)
                {
                    case "vi": return EraTheme.Hex("#1E2A5A"); case "ve": return EraTheme.Hex("#5B4A3A"); case "pj": return EraTheme.Hex("#3E6B3A");
                    case "es": return EraTheme.Hex("#22305E"); case "mm": return EraTheme.Hex("#8A1F5C"); case "em": return EraTheme.Hex("#2B4A9B");
                    case "mv": return EraTheme.Hex("#2F5D50"); case "ah": return EraTheme.Hex("#8A5A2B"); case "st": return EraTheme.Hex("#4A3A2E");
                    default: return EraTheme.Hex("#2E6B5E");
                }
            }
        }

        void IlBackground()
        {
            glisseurs.Clear(); ilGlisse = GlisseCible;   // (disposition C : la glissière du matin repart de sa place)
            var fond = MelissaArt.Illustre("fond_bureau");
            // 30 nov. (Sophie : « enlever les tableaux derrière les gens ») : en 1960, les trois affiches du carrelage sont recouvertes de
            // carreaux pris dans la même rangée (motif de 68 px, mesuré sur fond_bureau.png en 1920 × 1080)
            if (fond != null && MelissaArt.IlluEpoque == "1960" && Reglages.SansAffiches1960) fond = MelissaArt.TilesOver(fond, 550, 1450, 815, 1016, 68, 136);
            if (fond != null) DrawAt(board, fond, new Rect(0, 0, SW, SH), "Fond du bureau");
            else
            {
                // en attendant le fond : un mur de bois
                UIKit.Stretch(UIKit.Rect(board, "Mur (à venir)", Wood).rectTransform);
                UIKit.LabelAt(board, "fond_bureau.png", Ui, 10, new Color(1, 1, 1, 0.5f), 6, SH - 16, 300, 14);
            }
            // la fenêtre : la vue derrière les vitres, puis le cadre
            // 30 nov. (soir, Gabriel, disposition « la cour ») : la carte, poussée à gauche, couvre la fenêtre ; on ne la dessine
            // plus (son bord dépassait au bord gauche de l'écran)
            windowView = Reglages.Cour ? null : UIKit.Place(UIKit.Node("Vitres", board), IlWindow.x, IlWindow.y, IlWindow.width, IlWindow.height);
            Glisser(windowView);
            IlWindowView();
            // le mur du hall, derrière les voyageurs : à ses proportions (pas étiré), calé en bas de sa place et sous la carte, pour
            // qu'on voie ses boiseries et pas seulement le haut crème
            var wall = MelissaArt.Illustre("interface/comptoir/mur_hall");
            float wallH = wall != null ? IlWall.width * wall.Src.height / wall.Src.width : IlWall.height;
            Glisser(Illu(board, "interface/comptoir/mur_hall", IlWall.x, IlWall.yMax - wallH, IlWall.width, wallH, "Mur du hall", true));
            // le cadre de bois foncé de la carte (la carte se pose dedans)
            var fr = UIKit.Shape(board, "Cadre de la carte", IlMap.x - 8, IlMap.y - 8, IlMap.width + 16, IlMap.height + 16, new Rect(0, 0, IlMap.width + 16, IlMap.height + 16));
            Glisser(fr.rectTransform);
            if (MelissaArt.IlluEpoque == "2020")
            {
                // 30 nov. (2020) : les cartes ont leur propre bord dessiné : un trait fin de la couleur du panneau du monde
                fr.Box(5, 5, IlMap.width + 6, IlMap.height + 6, Color.clear, WorldPanel, 3f);
            }
            else if (MelissaArt.Moderne)
            {
                // 30 nov. : en 1960, un cadre chromé (gris clair, trait noir, liseré blanc à l'intérieur) au lieu du bois de 1840
                fr.Box(0, 0, IlMap.width + 16, IlMap.height + 16, EraTheme.Hex("#BEC6C8"), Ink, 2.5f);
                fr.Box(6, 6, IlMap.width + 4, IlMap.height + 4, Color.white, Color.clear, 0);
            }
            else
            {
                fr.Box(0, 0, IlMap.width + 16, IlMap.height + 16, WoodDark, Ink, 2.5f);
                fr.Box(5, 5, IlMap.width + 6, IlMap.height + 6, EraTheme.Hex("#5A3820"), Color.clear, 0);
            }
        }

        // La vue (claire, ou enfumée à partir de Reglages.VueFumeeSeuil de Suie) derrière les vitres du cadre de la fenêtre.
        string windowShown;
        void IlWindowView()
        {
            if (windowView == null) return;
            string vue = VueName();
            if (vue == windowShown && windowView.childCount > 0) return;
            windowShown = vue;
            UIKit.Clear(windowView);
            float w = IlWindow.width, h = IlWindow.height;
            var cadre = MelissaArt.Illustre("interface/fenetre/cadre");
            bool white = MelissaArt.Moderne;   // 30 nov. : la vitrine de 1960 a des vitres blanches opaques
            var through = MelissaArt.Through(cadre, MelissaArt.Illustre("interface/vue/" + vue), white);
            if (white) cadre = MelissaArt.WithoutWhiteGlass(cadre);
            if (cadre != null)
            {
                var r = Fit(cadre, 0, 0, w, h, 0.5f, 1f);
                if (through != null) DrawAt(windowView, through, r, "Vue");
                DrawAt(windowView, cadre, r, "Cadre de la fenêtre");
                // 30 nov. (1960) : le nom de l'agence collé sur la bande verte de la vitrine, vu de l'intérieur (à l'envers)
                if (white && Reglages.NomAgenceVitrine)   // 30 nov. (Sophie : « très moche ») : éteint
                {
                    var name = UIKit.LabelAt(windowView, "AGENCE VANDERMEULEN", Title, 26, Color.white, r.x, r.y + r.height * 0.025f, r.width, r.height * 0.1f, TextAnchor.MiddleCenter, FontStyle.Normal);
                    name.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    name.rectTransform.anchoredPosition += new Vector2(r.width / 2, -r.height * 0.05f);
                    name.rectTransform.localScale = new Vector3(-1, 1, 1);
                    name.raycastTarget = false;
                }
            }
            else DrawnWindow(windowView, w, h);
        }

        string VueName() => s != null && s.SuieCount >= Reglages.VueFumeeSeuil ? "vue_1840_fumee" : "vue_1840_claire";

        // La fenêtre de remplacement : cadre de bois au haut arrondi, croisillons, rebord ; vitres blanches.
        void DrawnWindow(Transform parent, float rw, float rh)
        {
            var r = new Rect(0, 0, rw, rh);
            var g = UIKit.Shape(parent, "Fenêtre dessinée", r.x, r.y, r.width, r.height, new Rect(0, 0, r.width, r.height));
            List<Vector2> Arched(float inset)
            {
                float w = r.width - 2 * inset, ry = 64 - inset * 0.5f, top = inset;
                var pts = new List<Vector2>();
                for (int i = 0; i <= 24; i++)
                {
                    float a = Mathf.PI * (1 - i / 24f);
                    pts.Add(new Vector2(inset + w / 2 + Mathf.Cos(a) * w / 2, top + ry - Mathf.Sin(a) * ry));
                }
                pts.Add(new Vector2(r.width - inset, r.height - 14 - inset));
                pts.Add(new Vector2(inset, r.height - 14 - inset));
                return pts;
            }
            g.Polygon(Arched(0), WoodDark);
            g.Polygon(Arched(16), Color.white);
            g.Line(new Vector2(r.width / 2, 12), new Vector2(r.width / 2, r.height - 26), 9, WoodDark);
            g.Line(new Vector2(14, r.height * 0.52f), new Vector2(r.width - 14, r.height * 0.52f), 9, WoodDark);
            g.Box(-8, r.height - 20, r.width + 16, 18, EraTheme.Hex("#8A5A33"), WoodDark, 2.5f);
            g.raycastTarget = false;
        }

        // Le bandeau du haut, redessiné avec la caisse (le semainier suit le voyageur survolé, comme le calendrier).
        void IlBand()
        {
            if (band == null) return;
            UIKit.Clear(band);
            IlWindowView();
            WeekSnapshot();
            // le titre (son texte est dans l'image), et le ruban « 1840 » posé sur son coin bas-droit, au-dessus de la fenêtre
            // 30 nov. (soir, Gabriel, disposition « la cour ») : plus de nom du jeu en haut à gauche ; le ruban de l'année prend sa place
            var titre = MelissaArt.Illustre("interface/titre");
            if (!Reglages.Cour) Illu(band, "interface/titre", IlTitle.x, IlTitle.y, IlTitle.width, IlTitle.height, "Titre");
            // 30 nov. : le cartouche de 1960 est vide : le titre s'y écrit
            if (!Reglages.Cour && (titre == null || MelissaArt.Moderne))
            {
                var title = UIKit.LabelAt(band, "Le Bureau\nCarbone", Title, 34, TitleInk, IlTitle.x + 10, IlTitle.y + 4, IlTitle.width - 20, IlTitle.height - 8, TextAnchor.MiddleCenter, FontStyle.Normal);
                title.lineSpacing = 0.78f;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 16; title.resizeTextMaxSize = 34;
            }
            var ruban = MelissaArt.Illustre("interface/ruban_1840");
            if (ruban != null)
            {
                DrawAt(band, ruban, Fit(ruban, IlYear.x, IlYear.y, IlYear.width, IlYear.height), "Ruban de l’année");
                // 30 nov. : le ruban de 1960 est vide : l'année s'y écrit
                if (MelissaArt.Moderne) UIKit.LabelAt(band, s.Era.id, Title, 40, MelissaArt.IlluEpoque == "2020" ? Ink : Cream,   // 2020 : rubans clairs, l'année à l'encre
                    IlYear.x, IlYear.y, IlYear.width, IlYear.height, TextAnchor.MiddleCenter, FontStyle.Normal).raycastTarget = false;
            }
            else
            {
                var rib = UIKit.Shape(band, "Ruban de l’année", IlYear.x, IlYear.y, IlYear.width, IlYear.height, new Rect(0, 0, IlYear.width, IlYear.height));
                float w = IlYear.width, h = IlYear.height;
                var pts = new[] { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w - 16, h / 2), new Vector2(w, h), new Vector2(0, h), new Vector2(16, h / 2) };
                rib.Polygon(pts, Brick);
                rib.Polyline(pts, 2.5f, Ink, 0, 0, true);
                UIKit.LabelAt(band, s.Era.id, Title, 40, Cream, IlYear.x, IlYear.y, IlYear.width, IlYear.height, TextAnchor.MiddleCenter, FontStyle.Normal);
            }

            Semainier(IlWeeks);

            // l'argent (et ce que rapportent les trajets préparés) et la Suie
            int planned = PlannedGain();
            // 29 nov. (soir, Sophie : « il faut qu'on voie l'argent diminuer ») : le jour, la caisse moins les frais des trajets posés ;
            // dessous, les billets qu'ils rapporteront ce soir
            int shown = s.Phase == Phase.Day ? s.FreeMoney : s.Money;
            int tickets = s.Phase == Phase.Day ? s.Routes.Where(r => r.Pax.Count > 0).Sum(r => { RouteBuilder.Profit(s, r, out var b, out var bo, out var f); return b + bo; }) : 0;
            cashFigure = Pastille(IlMoney, "interface/icones/pieces", shown + " F", tickets > 0 ? "billets ce soir : +" + tickets + " F" : null);
            cashFormat = n => n + " F";
            // 30 nov. (Sophie) : la Suie en haut seulement quand on en a
            if (s.SuieCount > 0) Pastille(IlSoot, "interface/icones/suie", "Suie : " + s.SuieCount, null);
        }

        Text Pastille(Rect r, string icon, string text, string sub)
        {
            var root = UIKit.Place(UIKit.Node("Pastille " + text, band), r.x, r.y, r.width, r.height);
            var art = MelissaArt.Illustre("interface/boutons/pastille");
            if (art != null) DrawAt(root, art, new Rect(0, 0, r.width, r.height), "Pastille");
            else
            {
                var g = UIKit.Shape(root, "Pastille dessinée", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
                RoundBox(g, 1.5f, 1.5f, r.width - 3, r.height - 3, r.height / 2 - 2, Navy, 3);
            }
            // l'icône à gauche : le dessin, sinon des pièces ou un nuage dessinés
            float isz = r.height + 6, ix = -6, iy = -3;
            var ia = MelissaArt.Illustre(icon);
            if (ia != null) DrawAt(root, ia, Fit(ia, ix, iy, isz, isz), "Icône");
            else
            {
                var g = UIKit.Shape(root, "Icône dessinée", ix, iy, isz, isz, new Rect(0, 0, 46, 46));
                if (icon.EndsWith("pieces"))
                    for (int i = 0; i < 3; i++) g.Ellipse(new Vector2(23, 34 - i * 8), 16, 7, EraTheme.Hex("#E9B93A"), Ink, 2);
                else
                    foreach (var (dx, dy, rr) in new[] { (0f, 0f, 12f), (-11f, 4f, 9f), (11f, 5f, 9f), (-4f, -9f, 8f), (7f, -8f, 7f) })
                        g.Disc(new Vector2(23 + dx, 26 + dy), rr, EraTheme.Hex("#8A8A8A"), Color.clear, 0);
            }
            // le texte en Caveat crème, dans la pastille
            var main = UIKit.LabelAt(root, text, Title, 30, Cream, isz + ix + 4, 0, r.width - (isz + ix + 4) - 10, r.height, TextAnchor.MiddleCenter, FontStyle.Normal);
            main.horizontalOverflow = HorizontalWrapMode.Overflow; main.verticalOverflow = VerticalWrapMode.Overflow;
            if (sub != null)
            {
                // ce que rapportent les trajets préparés, au crayon sous la pastille
                var t = UIKit.LabelAt(root, sub, Hand, 20, Cream, 0, r.height + 1, r.width, 22, TextAnchor.MiddleCenter, FontStyle.Normal);
                t.name = "Trajets au crayon";
                t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f);
            }
            return main;
        }

        // Le semainier : 3 semaines × Lun Mar Mer Jeu Ven. Les rails sur le lundi (les lignes du lundi), la clé sur le vendredi
        // (le deck). Sur le dessin (retouches du 28 nov.) : aujourd'hui entouré à l'encre foncée ; la date limite du voyageur choisi
        // (ou survolé) : un fanion rouge au-dessus du jour ; le jour d'arrivée du ticket survolé : une coche au crayon dessous ;
        // les jours passés barrés au crayon.
        // 30 nov. (Gabriel) : 7 jours. Le dessin n'a que « Lun … Ven » : on recouvre sa rangée des jours et on la réécrit en
        // 7 cases. Samedi et dimanche ont leur couleur (Reglages.SemaineWeekend…) et une croix dessous : on ne travaille pas.
        // Les rails (les lignes du lundi) et la clé (le vendredi), découpés dans le dessin de 1840, passent sous leur jour.
        void Semainier(Rect r)
        {
            var root = UIKit.Place(UIKit.Node("Semainier", band), r.x, r.y, r.width, r.height);
            var art = MelissaArt.Illustre("interface/semainier");
            if (art != null) DrawAt(root, art, new Rect(0, 0, r.width, r.height), "Semainier dessiné");
            var era = s.Era;
            var front = calFocus ?? (s.Phase != Phase.Day ? null : Wide && letterOpen ? Reading : hoverPax ?? WaitingRoom.Counter(s));
            int due = front != null ? front.Delai : -1;
            int stop = calFocus != null && calFocus.At != null ? calFocus.Ready : calFocus != null ? StopDay(calFocus) : -1;
            string[] days = { "Lun", "Mar", "Mer", "Jeu", "Ven", "Sam", "Dim" };
            var marks = UIKit.Shape(root, "Marques", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            var dayFoot = new Dictionary<int, Vector2>();
            var dayC = new Dictionary<int, Vector2>();   // 29 nov. (soir, bloc 5) : le centre de chaque jour (barres d'arrivée)
            float rowY = 0, dayW = 0;
            for (int w = 0; w < 3; w++)
            {
                // le dessin a déjà « Semaine n » et « Lun · Mar · Mer · Jeu · Ven » : on ne marque que les jours
                float bx, bw, cy, ch;
                if (art != null)
                {
                    // la rangée des jours de ce panneau, recouverte de la couleur du papier (1960 : et redivisée en 7 cases)
                    var row = Rangee(w);
                    bx = r.width * row.x; bw = r.width * (row.y - row.x); cy = r.height * row.z; ch = r.height * (row.w - row.z);
                    var paperRow = UIKit.Rect(root, "Rangée des jours " + (w + 1), Sem60 ? Papier60 : Papier40);
                    UIKit.Place(paperRow.rectTransform, bx, cy, bw, ch);
                    if (Sem60)
                    {
                        var grid = UIKit.Shape(root, "Cases " + (w + 1), bx, cy, bw, ch, new Rect(0, 0, bw, ch));
                        for (int k = 1; k < 7; k++) grid.Line(new Vector2(k * bw / 7, 0), new Vector2(k * bw / 7, ch), r.width * 5f / 1920, Vert60);
                    }
                    // 30 nov. : la grille de 1960 est vide : « Semaine n » s'écrit dans la rangée du titre de chaque panneau
                    if (Sem60)
                    {
                        float px0 = r.width * (w == 0 ? 24f : w == 1 ? 665f : 1292f) / 1920, px1 = r.width * (w == 0 ? 627f : w == 1 ? 1256f : 1895f) / 1920;
                        UIKit.LabelAt(root, "Semaine " + (w + 1), Title, 20, Brick, px0, r.height * TitreY060, px1 - px0, r.height * (TitreY160 - TitreY060), TextAnchor.MiddleCenter, FontStyle.Normal).raycastTarget = false;
                    }
                }
                else
                {
                    const float gapB = 8;
                    bw = (r.width - 2 * gapB) / 3f; bx = w * (bw + gapB); cy = 32; ch = r.height - cy - 6;
                    var paper = UIKit.Shape(root, "Semaine " + (w + 1), bx, 0, bw, r.height, new Rect(0, 0, bw, r.height));
                    paper.Box(1.5f, 1.5f, bw - 3, r.height - 3, Cream, Ink, 2.5f);
                    paper.transform.SetSiblingIndex(marks.transform.GetSiblingIndex());
                    UIKit.LabelAt(root, "Semaine " + (w + 1), Title, 24, Brick, bx, 2, bw, 28, TextAnchor.MiddleCenter, FontStyle.Normal);
                }
                for (int j = 0; j < 7; j++)
                {
                    int d = 1 + 7 * w + j;
                    if (d > era.dates.Count) continue;
                    bool weekend = j >= 5;
                    float cw = art != null ? bw / 7f : (bw - 12) / 7f;
                    float x = art != null ? bx + j * cw : bx + 6 + j * cw;
                    // illustré : le nom du jour en haut de la case (lh), son symbole dessous
                    float lh = art != null ? ch * 0.52f : ch;
                    var c = new Vector2(x + cw / 2, cy + lh / 2);
                    if (art != null)
                    {
                        if (weekend)
                        {
                            var tint = UIKit.Rect(root, "Repos " + days[j] + " " + (w + 1), Reglages.SemaineWeekendFond);
                            UIKit.Place(tint.rectTransform, x + 1, cy + 1, cw - 2, ch - 2);
                        }
                        // 1840 : « Lun » ; 1960 et 2020 : « Mar 8 »
                        var dp = era.Date(d).Split(' ');
                        string name = Sem60 ? days[j] + " " + (dp.Length >= 2 ? dp[1] : d.ToString()) : days[j];
                        var ink = weekend ? Reglages.SemaineWeekendTexte : !Sem60 || s.IsOpen(d) ? Ink : EraTheme.Hex("#8C8070");
                        // aussi gros que la case le permet
                        int size = Sem60 ? 15 : 18;
                        while (size > 10 && UIKit.TextWidth(name, Serif, size) > cw - 3) size--;
                        var lab = UIKit.LabelAt(root, name, Serif, size, ink, x, cy, cw, lh, TextAnchor.MiddleCenter);
                        lab.raycastTarget = false;
                        lab.horizontalOverflow = HorizontalWrapMode.Overflow;
                        // dessous : les rails du lundi, la clé du vendredi, une croix le samedi et le dimanche
                        var foot = new Rect(x, cy + lh, cw, ch - lh);
                        if (j == 0) Symbole(root, RailsDessin, foot, "Rails du lundi");
                        if (j == 4) Symbole(root, CleDessin, foot, "Clé du vendredi");
                        if (weekend)
                        {
                            float k = Mathf.Min(cw, foot.height) * 0.26f;
                            var fc = foot.center;
                            marks.Line(fc + new Vector2(-k, -k), fc + new Vector2(k, k), 2f, Reglages.SemaineWeekendTexte);
                            marks.Line(fc + new Vector2(k, -k), fc + new Vector2(-k, k), 2f, Reglages.SemaineWeekendTexte);
                        }
                    }
                    bool open = s.IsOpen(d);
                    // retouches du 28 nov. : sur le dessin, aujourd'hui est un rond à l'encre foncée (plus de surlignage jaune)
                    if (d == s.Day && s.Phase != Phase.End && art != null)
                        marks.Polyline(Oval(c, cw * 0.52f, lh * 0.62f, 0.08f), 2.2f, Ink, 0, 0, false);
                    else if (d == s.Day && s.Phase != Phase.End)
                    {
                        var hi = UIKit.Rect(root, "Aujourd’hui", art != null ? new Color(Today.r, Today.g, Today.b, 0.62f) : Today);
                        UIKit.Place(hi.rectTransform, x + 1, cy, cw - 2, ch);
                        if (art == null) hi.transform.SetSiblingIndex(marks.transform.GetSiblingIndex());
                    }
                    if (art == null)
                    {
                        var parts = era.Date(d).Split(' ');
                        string num = parts.Length >= 2 ? parts[1] : d.ToString();
                        var ink = open ? Ink : EraTheme.Hex("#8C8070");
                        UIKit.LabelAt(root, days[j], Serif, 15, ink, x, cy, cw, ch * 0.5f, TextAnchor.LowerCenter);
                        UIKit.LabelAt(root, num, Serif, 15, ink, x, cy + ch * 0.5f, cw, ch * 0.5f, TextAnchor.UpperCenter);
                        // les rails du lundi et la clé du vendredi
                        if (j == 0) Rails(marks, new Vector2(x + 5, cy + 4));
                        if (j == 4) Key(marks, new Vector2(x + cw - 7, cy + 6));
                    }
                    float hx = Mathf.Min(cw, lh) * 0.3f;
                    if (d < s.Day)
                    {
                        marks.Line(c + new Vector2(-hx, -hx), c + new Vector2(hx, hx), 1.4f, Pencil);
                        marks.Line(c + new Vector2(hx, -hx), c + new Vector2(-hx, hx), 1.4f, Pencil);
                    }
                    if (d == s.Day && crossK > 0)
                    {
                        float k1 = Mathf.Clamp01(crossK * 2), k2 = Mathf.Clamp01(crossK * 2 - 1);
                        marks.Line(c + new Vector2(-hx, -hx), c + Vector2.Lerp(new Vector2(-hx, -hx), new Vector2(hx, hx), k1), 1.8f, Pencil);
                        if (k2 > 0) marks.Line(c + new Vector2(hx, -hx), c + Vector2.Lerp(new Vector2(hx, -hx), new Vector2(-hx, hx), k2), 1.8f, Pencil);
                    }
                    if (art != null)
                    {
                        // la date limite : un petit fanion rouge planté au-dessus du jour ; le jour d'arrivée du ticket survolé :
                        // une coche au crayon sous le jour (juste à côté si c'est aussi le jour du fanion)
                        dayFoot[d] = new Vector2(c.x, cy + 1);   // 29 nov. : les fanions se plantent après la boucle
                        dayC[d] = c; rowY = cy + ch; dayW = cw;
                        if (d == stop && d != due) marks.Polyline(Oval(c, cw * 0.42f, lh * 0.5f, 0.1f), 1.4f, EraTheme.Hex("#7A7A7A"), 0, 0, false);
                        if (d == calEstimate && Reglages.CocheSemainier) Coche(marks, new Vector2(c.x + (d == due ? cw * 0.55f : 0), cy + ch + 5));
                        continue;
                    }
                    if (d == due) marks.Polyline(Oval(c, cw * 0.62f, ch * 0.78f, 0.1f), 2.4f, DueRed, 0, 0, false);
                    if (d == stop && d != due) marks.Polyline(Oval(c, cw * 0.5f, ch * 0.55f, 0.1f), 1.4f, EraTheme.Hex("#7A7A7A"), 0, 0, false);
                    if (d == calEstimate)
                    {
                        float kk = d == due ? 0.42f : 0.5f;
                        marks.Polyline(Oval(c, cw * kk, ch * kk, 0.14f), 2f, Pencil, 0, 0, false);
                    }
                }
            }
            if (art != null && Reglages.BarresSemainier) SemainierBars(marks, root, dayC, rowY, dayW);
            marks.transform.SetAsLastSibling();
            if (art != null) { if (Reglages.FanionsParJour) FanionsJour(root, dayC, rowY); else Fanions(root, dayFoot); }
            if (art != null) SemainierClick(root);
        }

        // 29 nov. (Sophie, bloc 6) : un fanion par demande du jour, planté au-dessus de son jour limite, dès que les fiches
        // sont visibles (matin compris). Rouge : la demande choisie ou survolée ; bleu nuit (le dos des tickets) : les autres.
        // Côte à côte jusqu'à 3 par jour, puis « +n » ; le rouge passe toujours devant. Survoler un fanion éclaire sa fiche.
        void Fanions(RectTransform root, Dictionary<int, Vector2> dayFoot)
        {
            if (s.Phase != Phase.Day) return;
            var red = calFocus ?? hoverPax ?? (letterOpen ? Reading : null) ?? LabelPax;
            var list = s.Waiting.ToList();
            if (red != null && !list.Contains(red)) list.Add(red);
            foreach (var g in list.GroupBy(t => t.Delai))
            {
                if (!dayFoot.TryGetValue(g.Key, out var foot)) continue;
                // le rouge en dernier (dessiné devant), et toujours parmi les 3 montrés
                var all = g.OrderBy(t => t == red ? 1 : 0).ThenBy(t => t.Uid).ToList();
                var shown = all.Count <= 3 ? all : all.Where(t => t != red).Take(2).Concat(all.Where(t => t == red).DefaultIfEmpty(all[2]).Take(1)).ToList();
                int n = shown.Count;
                for (int i = 0; i < n; i++)
                {
                    var t = shown[i];
                    var p = foot + new Vector2((i - (n - 1) / 2f) * Reglages.FanionEcart, 0);
                    Fanion(root, t, p, t == red);
                }
                if (all.Count > 3)
                {
                    var more = UIKit.LabelAt(root, "+" + (all.Count - 3), Title, 20, Ink,
                        foot.x + Reglages.FanionEcart * 1.5f + 2, foot.y - Reglages.FanionHaut, 30, 20, TextAnchor.MiddleLeft);
                    more.name = "Fanions de plus"; more.raycastTarget = false;
                }
            }
        }

        // 30 nov. (Gabriel) : la rangée des jours de chaque panneau, mesurée sur les dessins, dans le cadre (x0, x1, y0, y1 en
        // fractions de l'image). Le jeu la recouvre de la couleur du papier et y écrit les 7 jours.
        // semainier.png de 1840 (790 × 75) : « Lun · … · Ven » entre les rails et la clé, sous le trait du titre.
        static readonly Vector4[] Rangee40 = {
            new Vector4(6f / 790, 258f / 790, 33f / 75, 68f / 75),
            new Vector4(271f / 790, 520f / 790, 33f / 75, 68f / 75),
            new Vector4(535f / 790, 782f / 790, 33f / 75, 68f / 75) };
        // semainier.png de 1960 (1920 × 214), une grille vide : trois panneaux, une rangée de titre, une rangée de 5 cases
        static readonly Vector4[] Rangee60 = {
            new Vector4(26f / 1920, 626f / 1920, 85f / 214, 188f / 214),
            new Vector4(667f / 1920, 1254f / 1920, 85f / 214, 188f / 214),
            new Vector4(1295f / 1920, 1893f / 1920, 85f / 214, 188f / 214) };
        const float TitreY060 = 24f / 214, TitreY160 = 80f / 214;
        // les couleurs des dessins, prises sur l'image : le papier de 1840, le papier et le vert des traits de 1960
        static readonly Color Papier40 = EraTheme.Hex("#FBE5B5"), Papier60 = EraTheme.Hex("#FEEDD3"), Vert60 = EraTheme.Hex("#3B7967");
        static bool Sem60 => MelissaArt.Moderne;
        static Vector4 Rangee(int w) => Sem60 ? Rangee60[w] : Rangee40[w];
        // les rails et la clé dessinés sur semainier.png de 1840 (px, origine en haut à gauche), pour toutes les époques
        static Art RailsDessin => MelissaArt.Piece("Provisoire/1840-illustre/interface/semainier", new RectInt(9, 33, 34, 30));
        static Art CleDessin => MelissaArt.Piece("Provisoire/1840-illustre/interface/semainier", new RectInt(231, 34, 26, 29));

        // Un symbole centré dans la zone, aussi grand qu'il y tient
        void Symbole(RectTransform root, Art a, Rect zone, string name)
        {
            if (a == null) return;
            float ratio = (float)a.Tex.width / a.Tex.height;
            float h = zone.height * 1.1f, w = h * ratio;   // un peu plus haut que sa zone : il déborde à peine sur le cadre
            if (w > zone.width * 0.8f) { w = zone.width * 0.8f; h = w / ratio; }
            DrawAt(root, a, new Rect(zone.center.x - w / 2, zone.center.y - h / 2, w, h), name);
        }

        // Un fanion, comme une épingle : la hampe part du haut du mot (foot) et monte, le drapeau en haut. Son propre nœud,
        // pour le survol (la fiche de ce voyageur se soulève et la carte montre sa ville).
        void Fanion(RectTransform root, Traveler t, Vector2 foot, bool red)
        {
            float hh = Reglages.FanionHaut, fw = Reglages.FanionLarge, fh = fw * 0.62f;
            var node = UIKit.Place(UIKit.Node("Fanion " + t.Who + (red ? " (choisi)" : ""), root), foot.x - 3, foot.y - hh - 2, fw + 6, hh + 5);
            var g = UIKit.Shape(node, "Dessin", 0, 0, fw + 6, hh + 5, new Rect(0, 0, fw + 6, hh + 5));
            var f = new Vector2(3, hh + 2);
            var top = f + new Vector2(0, -hh);
            Color fill = red ? DueRed : Navy, edge = red ? new Color(0.35f, 0.08f, 0.06f) : EraTheme.Hex("#0E1626");
            g.Line(f, top, 2.2f, Ink);
            var flag = new[] { top, top + new Vector2(fw, fh / 2), top + new Vector2(0, fh) };
            g.Polygon(flag, fill);
            g.Polyline(flag, 1.4f, edge, 0, 0, true);
            g.Disc(f, 2.4f, Ink, Color.clear, 0);
            // le survol se prend sur le drapeau seul (la hampe traverse le titre et ne doit rien cacher)
            var zone = UIKit.Rect(node, "Zone", Color.clear, true);
            UIKit.Place(zone.rectTransform, 0, 0, fw + 6, fh + 4);
            var h = zone.gameObject.AddComponent<TitleHover>();
            h.enter = () =>
            {
                if (s == null || hoverPax == t || ghost != null || hold.Card != null || hold.Pax != null) return;
                hoverPax = t;
                if (slipHovers.TryGetValue(t, out var sh) && sh != null) sh.lift = Reglages.BordereauSouleve;
                RenderMap(); RenderCash();
            };
            h.exit = () =>
            {
                if (slipHovers.TryGetValue(t, out var sh) && sh != null) sh.lift = liftRoute != null && lifted.Contains(t) ? Reglages.BordereauSouleve : 0;
                if (hoverPax != t) return;
                hoverPax = null; if (s != null && map != null) { RenderMap(); RenderCash(); }
            };
        }

        // La coche au crayon du jour d'arrivée (p : le creux de la coche).
        static void Coche(ShapeGraphic g, Vector2 p) =>
            g.Polyline(new[] { p + new Vector2(-4.5f, -3.5f), p, p + new Vector2(7, -9) }, 1.8f, Pencil, 0, 0, false);

        static void Rails(ShapeGraphic g, Vector2 p)
        {
            g.Line(p + new Vector2(0, 2), p + new Vector2(12, 2), 1.4f, EraTheme.Hex("#5A2A3A"));
            g.Line(p + new Vector2(0, 7), p + new Vector2(12, 7), 1.4f, EraTheme.Hex("#5A2A3A"));
            for (int i = 0; i < 4; i++) g.Line(p + new Vector2(1 + i * 3.4f, 0), p + new Vector2(1 + i * 3.4f, 9), 1.2f, EraTheme.Hex("#7A5030"));
        }

        static void Key(ShapeGraphic g, Vector2 p)
        {
            g.Line(p + new Vector2(-5, 7), p + new Vector2(3, -1), 2.2f, Ink);
            g.Ring(p + new Vector2(4, -2), 3.2f, Ink, 1.8f);
        }

        // Un ticket qu'on ne peut pas jouer : il pâlit. En illustré, le cadre jaune derrière le ferait paraître délavé : le
        // ticket est légèrement grisé par un voile (sa note reste lisible, par-dessus). Retouches du 28 nov. : gris, pas brun.
        void DimTicket(RectTransform ticket, float alpha)
        {
            if (!Ill) { Group(ticket.gameObject).alpha = alpha; return; }
            if (ticket.Find("Voile") != null) return;
            var g = Reglages.TicketImpossibleGris;
            var veil = UIKit.Rect(ticket, "Voile", new Color(g.r, g.g, g.b, 1 - alpha));
            UIKit.Stretch(veil.rectTransform);
            veil.raycastTarget = false;
            var note = ticket.Find("Note pour le voyageur");
            if (note != null) veil.transform.SetSiblingIndex(note.GetSiblingIndex());
        }

        // Le cadre jaune derrière chaque ticket (interface/cadre_ticket.png), 12 px plus large de chaque côté ; il bouge avec lui.
        // 29 nov. (soir, Sophie) : le cadre reste derrière chaque ticket ; celui du ticket tenu s'élargit et s'éclaircit
        // (RÉGLAGES : Reglages.TicketTenuCadre, TicketTenuLumiere), pour le distinguer d'un ticket au repos.
        void TicketFrame(RectTransform ticket, float k, bool held = false)
        {
            var a = MelissaArt.Illustre("interface/cadre_ticket");
            if (a == null) return;
            float m = IlTicketFrame * (held ? Reglages.TicketTenuCadre : 1f) / Mathf.Max(0.01f, k), w = TicketW + 2 * m, h = w * a.Src.height / a.Src.width;
            var img = MelissaArt.Image(ticket, a, -m, (TicketH - h) / 2, w, h, "Cadre du ticket");
            img.raycastTarget = false;
            img.transform.SetAsFirstSibling();
            if (held && Reglages.TicketTenuLumiere > 0)
            {
                // une lueur dorée : le même cadre, un peu plus grand, derrière lui
                float g = 7f / Mathf.Max(0.01f, k), gw = w + 2 * g, gh = gw * a.Src.height / a.Src.width;
                var glow = MelissaArt.Image(ticket, a, -m - g, (TicketH - gh) / 2, gw, gh, "Lueur du ticket tenu");
                var d = Reglages.Dore;
                glow.color = new Color(Mathf.Min(1, d.r * 1.25f), Mathf.Min(1, d.g * 1.25f), Mathf.Min(1, d.b * 1.6f), Reglages.TicketTenuLumiere);
                glow.raycastTarget = false;
                glow.transform.SetAsFirstSibling();
            }
        }

        // La pioche, sous les tickets (bloc 4 de l'écran final) : une pile de 6 dos de ticket en diagonale, chacun décalé de
        // 5 px à droite et 6 px vers le haut, penché d'environ 10°, avec une petite ombre. Pas de mot : le nombre de tickets
        // restants dans une pastille ronde crème posée sur la pile. Au survol : la défausse (qui n'est plus affichée).
        const int IlPileCards = 6;
        const float IlPileDx = 5, IlPileDy = 6, IlPileAngle = -10;

        void IlDrawPile()
        {
            float w = IlDraw.width, h = IlDraw.height;
            var back = MelissaArt.Illustre("cartes/dos_ticket");
            float cw = w - IlPileDx * (IlPileCards - 1), ch = back != null ? cw * back.Src.height / back.Src.width : cw * 0.38f;
            // le centre de la carte du dessous ; les autres montent vers la droite
            var c0 = new Vector2(cw / 2, h - ch / 2 - 4);
            // main choisie (28 nov.) : la pile ne sert plus qu'à tirer au hasard ; son nombre = les cartes disponibles
            int pile = s.ChosenHand ? s.Available.Count() : s.Draw.Count;
            int shown = Mathf.Clamp(pile, 1, IlPileCards);
            UIKit.Stretch(UIKit.Rect(top, "Zone", Color.clear, true).rectTransform);
            for (int i = 0; i < shown; i++)
            {
                var c = c0 + new Vector2(i * IlPileDx, -i * IlPileDy);
                var card = PlaceC(UIKit.Node("Dos de ticket " + (i + 1), top), c.x - cw / 2, c.y - ch / 2, cw, ch);
                card.localEulerAngles = new Vector3(0, 0, IlPileAngle);
                if (i == 0) UIKit.Stretch(UIKit.Rect(card, "Ombre", new Color(0, 0, 0, 0.28f)).rectTransform, 3, 6, -5, -6);
                if (back != null) UIKit.Stretch(MelissaArt.Image(card, back, 0, 0, cw, ch, "Dessin").rectTransform);
                else
                {
                    UIKit.Stretch(UIKit.Rect(card, "Bord", Ink).rectTransform);
                    UIKit.Stretch(UIKit.Rect(card, "Dos", PlaceholderColor("cartes/")).rectTransform, 2, 2, 2, 2);
                }
                if (pile == 0) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.3f;   // pioche vide : la place reste
            }
            // la pastille ronde crème, sur la carte du dessus
            var topC = c0 + new Vector2((shown - 1) * IlPileDx, -(shown - 1) * IlPileDy);
            const float d = 40;
            var badge = PlaceC(UIKit.Node("Pastille du nombre", top), topC.x - d / 2, topC.y - d / 2, d, d);
            var g = UIKit.Stretch(UIKit.Node("Rond", badge)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            g.Disc(new Vector2(d / 2, d / 2), d / 2 - 1.5f, Cream, Ink, 2.2f);
            g.raycastTarget = false;
            var t = UIKit.LabelAt(badge, pile.ToString(), Title, 26, Ink, 0, 0, d, d, TextAnchor.MiddleCenter, FontStyle.Normal);
            t.name = "Nombre";
            var hv = top.GetComponent<Hover>();   // la pioche reste d'un rendu à l'autre : un seul survol
            if (hv == null) hv = Hover.On(top);
            hv.tip = Tip(top, s.ChosenHand ? "Disponibles : " + pile + " · en route : " + s.Deck.Count(s.IsAway) : "Pioche : " + s.Draw.Count + " · défausse : " + s.Discard.Count, w / 2, -4, Ink, true).gameObject;
            hv.onClick = OpenDeck;   // 30 nov. (Sophie) : un clic sur la pile montre le deck en entier
            hv.scale = 1.04f;
        }

        // ---- le comptoir (bloc 2 de l'écran final) : les voyageurs en buste devant le mur du hall, le bas caché par le comptoir ;
        // leurs bordereaux posés sur le comptoir, dessous. De gauche à droite sur le comptoir : la montre, l'encrier (le registre),
        // les bordereaux, la tasse et le bouton « Finir la journée ».
        static readonly float[] IlPlaceXAvant = { 482, 696, 912, 1126 };     // les 4 places : 30,1 / 43,5 / 57 / 70,4 %
        static float[] IlPlaceX => Reglages.DispositionC ? IlPlaceXAvant.Select(x => x - IlDecalageC).ToArray() : IlPlaceXAvant;
        const float IlBustH = 198, IlBustW = 200;                       // bustes de 22 % de haut
        const float IlSlipW = 192;                                      // bordereaux de 12 % de large
        static readonly Rect IlWatch = new Rect(43, 747, 100, 95);      // la montre (décor), posée sur la ligne du comptoir
        // l'encrier = le registre (30 nov. soir, disposition C : décalé comme les fiches ; en 1960 et 2020 il était trop à droite)
        static Rect IlInkwell => new Rect(239 - (Reglages.DispositionC ? IlDecalageC : 0), 752, 134, 90);
        static readonly Rect IlCup = new Rect(1273, 738, 100, 104);     // la tasse
        static readonly Rect IlEndButton = new Rect(1392, 808, 197, 56); // « Finir la journée »

        // Le comptoir, sur toute la largeur, le haut à y 87 %.
        void IlDesk(Transform parent)
        {
            var a = MelissaArt.Illustre("interface/comptoir/comptoir");
            float h = a != null ? SW * a.Src.height / a.Src.width : SH - IlCounterTop;
            Illu(parent, "interface/comptoir/comptoir", 0, IlCounterTop, SW, h, "Comptoir", true);
        }

        // « Revenez demain » et « Oust », sous la fenêtre (le texte est dans l'image). Pâlies tant que personne n'est choisi.
        void IlSigns(Traveler sel)
        {
            // 29 nov. : la lettre ouverte, les pancartes restent éclairées au-dessus du voile et servent tout de suite (avant : le
            // premier clic ne faisait que refermer la lettre) ; elles visent le voyageur dont on lit la lettre
            bool reading = letterOpen && litLayer != null;
            var target = reading ? (Reading ?? sel) : sel;
            bool on = target != null && s.Phase == Phase.Day;
            var parent = reading ? litLayer : room;
            // 30 nov. (Sophie : « on enlève le bouton revenez demain ») : qui n'est pas parti revient le lendemain (Reglages.PancarteDemain)
            if (Reglages.PancarteDemain)
            IlSign("Revenez demain", "interface/panneaux/pancarte_demain", IlBenchSign, on && WaitingRoom.CanBench(s, target, out _),
                () => SignBench(target), on ? BenchTip(target) : null, parent);
            // 30 nov. (soir, Sophie : « le bouton oust, tu l'enlèves et tu le mets sur le ticket de la personne ») : disposition C
            if (!Reglages.DispositionC)
            IlSign("Oust", "interface/panneaux/pancarte_oust", IlOustSign, on,
                () => SignOust(target), on ? OustTip(target) : null, parent);
        }

        // Les deux pancartes (au clic, ou un voyageur glissé dessus, 29 nov. soir).
        void SignBench(Traveler t)
        {
            if (letterOpen) CloseLetter();
            if (!Playing || t == null || !s.Waiting.Contains(t)) { RenderAll(); return; }
            if (!WaitingRoom.CanBench(s, t, out _)) { RenderAll(); return; }
            WaitingRoom.Call(s, t);
            Apply(WaitingRoom.ToBench(s, t));
        }

        void SignOust(Traveler t)
        {
            if (letterOpen) CloseLetter();
            if (!Playing || t == null || !s.Waiting.Contains(t)) { RenderAll(); return; }
            WaitingRoom.Call(s, t);
            if (Instant) { Apply(WaitingRoom.Refuse(s, t)); return; }
            StampSlip(t);
            ctl.StartCoroutine(RefuseAfterStamp(t));   // 29 nov. (soir) : le tampon reste sur ce bordereau, qui part avec lui
        }

        // La pancarte sous le pointeur, à la fin d'un glisser (son nom), ou null.
        string SignUnder(UnityEngine.EventSystems.PointerEventData e)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return null;
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(e, hits);
            foreach (var h in hits)
                for (var tr = h.gameObject.transform; tr != null; tr = tr.parent)
                    if (tr.name == "Revenez demain" || tr.name == "Oust") return tr.name;
            return null;
        }

        void IlSign(string text, string path, Rect r, bool enabled, System.Action onClick, string tip, Transform parent = null)
        {
            var art = MelissaArt.Illustre(path);
            float w = r.width, h = art != null ? w * art.Src.height / art.Src.width : w * 0.32f;
            var rt = UIKit.Place(UIKit.Node(text, parent ?? room), r.x, r.y, w, h);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            if (art != null) UIKit.Stretch(MelissaArt.Image(rt, art, 0, 0, w, h, "Dessin").rectTransform);
            // 30 nov. : les pancartes de 1960 sont vides : le mot s'écrit à droite du dessin (la montre, la main)
            if (art != null && MelissaArt.Moderne)
            {
                // sur une seule ligne, centré dans la zone vide (à droite de la montre ou de la main), la police réduite s'il le faut
                float zx = w * (text == "Oust" ? 0.26f : 0.18f), zw = w * 0.92f - zx;
                int fs = Mathf.Max(14, Mathf.Min(40, Mathf.FloorToInt(40 * zw / Mathf.Max(1, UIKit.TextWidth(text, Title, 40)))));
                var word = UIKit.LabelAt(rt, text, Title, fs, Ink, zx, h * 0.38f, zw, h * 0.5f, TextAnchor.MiddleCenter, FontStyle.Normal);
                word.horizontalOverflow = HorizontalWrapMode.Overflow;
                word.raycastTarget = false;
            }
            else if (art == null)   // 30 nov. : la pancarte en carton seulement sans dessin (elle doublait le mot des pancartes de 1840)
            {
                UIKit.Stretch(UIKit.Rect(rt, "Bord", Ink).rectTransform);
                UIKit.Stretch(UIKit.Rect(rt, "Carton", Cardboard).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
                UIKit.LabelAt(rt, text, Title, 34, Ink, 6, 2, w - 12, h - 4, TextAnchor.MiddleCenter, FontStyle.Normal);
            }
            var hv = Hover.On(rt);
            hv.scale = 1.04f;
            hv.offset = new Vector2(0, 3);
            if (enabled) hv.onClick = onClick;
            else rt.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
            if (!string.IsNullOrEmpty(tip)) hv.tip = Tip(rt, tip, w / 2, -4, Ink, true).gameObject;
        }

        void IlCounterRow()
        {
            slots.Clear();
            envelopes.Clear();
            slipHovers.Clear();
            counter = room;
            var reading = letterOpen ? Reading : null;
            // tous les voyageurs du jour sont au comptoir : leur lettre s'ouvre d'un clic sur leur bordereau
            var row = CounterRow();
            // 29 nov. (soir) : le bordereau mis en valeur est celui du voyageur cliqué (plus celui du guichet, en permanence)
            var sel = Reglages.ChoixAuClic ? Chosen : WaitingRoom.Counter(s);
            int n = row.Count;
            var xs = Enumerable.Range(0, n).Select(i => n <= IlPlaceX.Length ? IlPlaceX[i]
                : Mathf.Lerp(IlPlaceX[0], IlPlaceX[IlPlaceX.Length - 1], i / (float)(n - 1))).ToList();

            // derrière le comptoir : les bustes (le voyageur lu reste éclairé au-dessus du voile)
            var faces = UIKit.Stretch(UIKit.Node("Voyageurs", room));
            // le matin, guichet fermé (28 nov.) : pas de portraits ; le casier remplace la fenêtre et les pancartes
            bool closed = Choosing;
            if (!closed)
                for (int i = 0; i < n; i++) IlBust(row[i], xs[i], row[i] == reading && litLayer != null ? litLayer : faces, row[i] == sel && !letterOpen);
            IlDesk(room);
            // 29 nov. (Sophie) : quand des trajets sont posés, la montre est le bouton « Embarquer les passagers » (IlBoardAllButton)
            if (closed || (!BoardWatch && !Reglages.DispositionC)) Illu(room, "interface/deco/montre", IlWatch.x, IlWatch.y, IlWatch.width, IlWatch.height, "Montre", false, 0.5f, 1f);
            IlCourFond(room);   // 30 nov. (soir, disposition C) : le sol pavé de la cour, sous les billets (et sous le casier qui sort)
            if (closed) { IlCasierView(); IlClosedSign(); }
            else { IlSigns(sel); if (Reglages.DispositionC) { IlEtageres(room); IlMontreOust(room); } else { IlShelfView(); IlBoardAllButton(); } }   // (disposition C : la montre ouvre les renvoyés du jour)   // (disposition C : les étagères à gauche)   // 28 nov. (soir) : les objets achetés le lundi, sur l'étagère

            if (n == 0)
            {
                if (s.Phase == Phase.Day && !letterOpen && !closed)
                    UIKit.LabelAt(room, "Personne au guichet : tout le monde est servi.", Hand, 30, Ink, IlWall.x, IlWall.y + 50, IlWall.width, 60, TextAnchor.MiddleCenter, FontStyle.Normal);
                return;
            }
            // les bordereaux, le choisi par-dessus les autres
            foreach (int i in Enumerable.Range(0, n).OrderBy(i => row[i] == sel ? 1 : 0))
            {
                var t = row[i];
                IlSlip(t, xs[i], t == sel && !letterOpen, t == reading && litLayer != null ? litLayer : room);
            }
        }

        // Le voyageur en buste, centré sur sa place ; un clic le choisit (comme son bordereau).
        void IlBust(Traveler t, float cx, Transform parent, bool selected = false)
        {
            var a = Face(t);
            float bottom = IlWall.yMax;
            var r = Fit(a, cx - IlBustW / 2, bottom - IlBustH, IlBustW, IlBustH, 0.5f, 1f);
            var face = DrawAt(parent, a, r, "Portrait de " + t.Who);
            face.raycastTarget = true;
            var fh = face.gameObject.AddComponent<TitleHover>();
            fh.enter = () => { if (s == null || ghost != null || hold.Card != null || hold.Pax != null) return; hoverPax = t; RenderMap(); RenderCash(); };
            fh.exit = () => { if (hoverPax != t) return; hoverPax = null; if (s != null && map != null) { RenderMap(); RenderCash(); } };
            Draggable(face.rectTransform, t);
        }

        // Le bordereau posé sur le comptoir, un peu penché : le nom, Pour, Avant, Places ; le tampon du prix en haut à droite ;
        // l'enveloppe dans le coin bas-droit (fermée tant que la lettre n'a pas été lue, pâlie ensuite).
        // Survol : il se soulève de 20 px avec une ombre douce ; clic : le voyageur est choisi et sa lettre s'ouvre.
        void IlSlip(Traveler t, float cx, bool selected, Transform parent)
        {
            var slipArt = MelissaArt.Illustre("interface/comptoir/bordereau");
            float w = IlSlipW, h = slipArt != null ? w * slipArt.Src.height / slipArt.Src.width : w * 0.63f;
            float y = SH - (MelissaArt.Moderne ? 12 : 4) - h;   // 30 nov. (1960) : le bordereau entier, à 14 px du bas (1920 × 1080)
            slots[t] = new Rect(cx - w / 2, y, w, h);
            var box = PlaceC(UIKit.Node("Bordereau de " + t.Who, parent), cx - w / 2, y, w, h);
            box.localEulerAngles = new Vector3(0, 0, selected ? 0 : ((t.Uid * 7) % 5 - 2) * 1.2f);
            if (selected) box.anchoredPosition += new Vector2(0, 10);

            var shadow = UIKit.Rect(box, "Ombre", new Color(0, 0, 0, 0));
            UIKit.Stretch(shadow.rectTransform, 2, 10, -6, -14);
            // 29 nov. (soir, bloc 1) : le voyageur choisi, en doré (avant : bleu)
            if (selected || (boardable != null && boardable.Contains(t))) UIKit.Stretch(UIKit.Rect(box, "Liseré", Reglages.Dore).rectTransform, -4, -4, -4, -4);   // (ou : peut monter dans le véhicule cliqué)
            UIKit.Stretch(UIKit.Rect(box, "Zone", Color.clear, true).rectTransform);
            if (slipArt != null) UIKit.Stretch(MelissaArt.Image(box, slipArt, 0, 0, w, h, "Bordereau dessiné").rectTransform);

            else
            {
                UIKit.Stretch(UIKit.Rect(box, "Bord", Ink).rectTransform);
                UIKit.Stretch(UIKit.Rect(box, "Papier", SlipPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            }

            // les lignes du bordereau dessiné : le nom au-dessus du trait (0–24 %), puis trois lignes pointillées (45, 65, 85 %)
            float pad = w * 0.06f, row1 = h * 0.45f, row2 = h * 0.65f, row3 = h * 0.85f, rh = h * 0.2f;
            var grey = EraTheme.Hex("#555555");
            // le texte déborde de sa ligne plutôt que d'être coupé ; il rapetisse seulement s'il est trop long
            Text Line(string text, Font font, int size, Color col, float x, float y, float lw, FontStyle st = FontStyle.Normal, int min = 0)
            {
                var l = UIKit.LabelAt(box, text, font, size, col, x, y, lw, rh, TextAnchor.LowerLeft, st);
                l.horizontalOverflow = HorizontalWrapMode.Overflow;
                l.verticalOverflow = VerticalWrapMode.Overflow;
                int chars = Mathf.Max(1, text.Length);
                if (min > 0) l.fontSize = Mathf.Clamp(Mathf.FloorToInt(lw / (chars * 0.42f)), min, size);
                return l;
            }
            // 30 nov. : le nom tient dans son cadre, à gauche du tampon du prix : la police réduite, puis coupé avec « … »
            float nameW = w - 2 * pad - (MelissaArt.Moderne ? 50 : 0);
            string who = t.Who;
            while (who.Length > 4 && UIKit.TextWidth(who, Serif, 11) > nameW) who = who.Substring(0, who.Length - 2).TrimEnd() + "…";
            Line(who, Serif, 18, t.Family ? EraTheme.Family(t.Cas.fil) : Ink, pad, h * 0.22f - rh, nameW, FontStyle.Normal, 11);
            Line("Pour", Serif, 13, grey, pad, row1 - rh, 40);
            Line(s.Era.NomVille(t.Ville), Hand, 30, CityRing, pad + 38, row1 - rh + 2, w - 2 * pad - 38 - 46, FontStyle.Normal, 16);
            Line("Avant", Serif, 13, grey, pad, row2 - rh, 40);
            Line(DayAndDate(t.Delai), Hand, 25, DueRed, pad + 42, row2 - rh + 2, w - 2 * pad - 42 - 20, FontStyle.Normal, 14);
            Line("Places", Serif, 13, grey, pad, row3 - rh, 48);
            Line(t.Places.ToString(), Hand, 25, Ink, pad + 50, row3 - rh + 2, 30, FontStyle.Normal);
            if (t.NightsOnBench > 0) DepuisHier(box, w * 0.42f, row3 - 16);

            // le tampon du prix, en haut à droite
            const float sz = 44;
            var stamp = PlaceC(UIKit.Node("Tampon du prix", box), w - sz - 4, h * 0.2f, sz, sz);
            stamp.localEulerAngles = new Vector3(0, 0, 8);
            var stampArt = MelissaArt.Illustre("interface/comptoir/tampon_prix");
            if (stampArt != null) DrawAt(stamp, stampArt, Fit(stampArt, 0, 0, sz, sz), "Cercle");
            else
            {
                var ring = UIKit.Stretch(UIKit.Node("Cercle", stamp)).gameObject.AddComponent<ShapeGraphic>();
                ring.viewBox = new Rect(0, 0, sz, sz);
                ring.Ring(new Vector2(sz / 2, sz / 2), sz / 2 - 2, DueRed, 2.2f);
            }
            UIKit.LabelAt(stamp, t.Cas.billet + " F", Hand, 22, DueRed, 0, t.Prime > 0 ? 4 : 9, sz, 24, TextAnchor.MiddleCenter, FontStyle.Normal);
            if (t.Prime > 0) UIKit.LabelAt(stamp, "+" + t.Prime, Hand, 16, DueRed, 0, 24, sz, 16, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Stretch(UIKit.Rect(stamp, "Zone", Color.clear, true).rectTransform);
            // 30 nov. (Sophie) : plus de bulle « billet 3 F · pas de bonus » au survol du tampon (Reglages.BulleTampon)
            if (Reglages.BulleTampon)
            {
                var stampTip = Tip(box, StampText(t), stamp.anchoredPosition.x, -stamp.anchoredPosition.y - 28, Ink, true);
                stamp.gameObject.AddComponent<TipHover>().tip = stampTip.gameObject;
            }

            // l'enveloppe, bien visible dans le coin bas-droit : fermée tant que la lettre n'a jamais été lue, pâlie ensuite
            const float ew = 46, eh = 36;
            var env = PlaceC(UIKit.Node("Enveloppe", box), w - ew + 10, h - eh + 8, ew, eh);
            env.localEulerAngles = new Vector3(0, 0, 10);
            UIKit.Stretch(UIKit.Rect(env, "Zone", Color.clear, true).rectTransform);
            var envArt = MelissaArt.Illustre("interface/comptoir/enveloppe");
            if (envArt != null) DrawAt(env, envArt, Fit(envArt, 0, 0, ew, eh), "Dessin");
            else
            {
                var eg = UIKit.Stretch(UIKit.Node("Dessin", env)).gameObject.AddComponent<ShapeGraphic>();
                eg.viewBox = new Rect(0, 0, 34, 26);
                eg.Box(1.5f, 1.5f, 31, 23, LetterPaper, Ink, 2f);
                eg.Polyline(new[] { new Vector2(2, 3), new Vector2(17, 15), new Vector2(32, 3) }, 2f, Ink);
            }
            env.gameObject.AddComponent<CanvasGroup>().alpha = lettersRead.Contains(t) ? 0.45f : 1f;
            if (!lettersRead.Contains(t)) EnvelopePlus(env);   // 28 nov. : il y a plus à lire
            var envBase = env.anchoredPosition;
            var ev = env.gameObject.AddComponent<TitleHover>();
            ev.enter = () => env.localScale = Vector3.one * 1.15f;
            ev.exit = () => env.localScale = Vector3.one;
            ev.click = () => EnvelopeLetter(t);   // 29 nov. (soir) : seule l'enveloppe rouvre la lettre
            envelopes[t] = env.gameObject;
            env.gameObject.SetActive(!(letterOpen && Reading == t));

            // au survol : le bordereau se soulève de 20 px avec une ombre douce, et l'enveloppe se soulève un peu ;
            // la ville et la date limite du voyageur s'affichent (sans le choisir)
            var hv = Hover.On(box);
            hv.offset = new Vector2(0, 20);
            hv.basePos = box.anchoredPosition;
            hv.toFront = true;
            hv.shadow = shadow;
            slipHovers[t] = hv;
            if (liftRoute != null && lifted.Contains(t)) hv.lift = Reglages.BordereauSouleve;
            hv.onEnter = () =>
            {
                if (env != null) env.anchoredPosition = envBase + new Vector2(0, 6);
                KeepLift(t, true);
                if (s == null || ghost != null || hold.Card != null || hold.Pax != null || hold.DragFrom != null) return;
                hoverPax = t; RenderMap(); RenderCash();
            };
            hv.onExit = () =>
            {
                if (env != null) env.anchoredPosition = envBase;
                KeepLift(t, false);
                if (hoverPax != t) return;
                hoverPax = null; if (s != null && map != null) { RenderMap(); RenderCash(); }
            };
            Draggable(box, t);
        }

        // Au bout du comptoir : la tasse, puis le bouton « Finir la journée » (pastille, en Caveat crème). Les deux finissent la journée.
        void IlEndTurn()
        {
            string label = s.LastTurn ? "Finir l’époque" : "Finir la journée";
            bool nothingLeft = s.Phase == Phase.Day && !s.Hand.Any(c => c.Playable && !s.CardUsed(c));
            string sum = EndTurnSummary();

            var cup = UIKit.Place(UIKit.Node("Tasse", endTurn), IlCup.x, IlCup.y, IlCup.width, IlCup.height);
            UIKit.Stretch(UIKit.Rect(cup, "Zone", Color.clear, true).rectTransform);
            var cupBody = UIKit.Node("Dessin de la tasse", cup);
            cupBody.anchorMin = cupBody.anchorMax = new Vector2(0.5f, 0);
            cupBody.pivot = new Vector2(0.5f, 0);
            cupBody.sizeDelta = new Vector2(IlCup.width, IlCup.height);
            cupBody.anchoredPosition = Vector2.zero;
            // la tasse de Melissa (Melissa/tasse.png) ; sans elle, une tasse dessinée
            var cupArt = (MelissaArt.Moderne ? MelissaArt.Illustre("interface/deco/tasse") : null) ?? MelissaArt.Get("tasse");   // 30 nov. : la tasse Pyrex en 1960
            if (cupArt != null)
            {
                var ci = MelissaArt.Image(cupBody, cupArt, 0, 0, IlCup.width, IlCup.height, "Dessin");
                var fit = Fit(cupArt, 0, 0, IlCup.width, IlCup.height, 0.5f, 1f);
                UIKit.Place(ci.rectTransform, fit.x, fit.y, fit.width, fit.height);
                ci.raycastTarget = false;
            }
            else
            {
                var g = cupBody.gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, 110, 130);
                foreach (float x in new[] { 34f, 52f, 70f })
                    g.Path("M" + x + " 62 C" + (x - 8) + " 52 " + (x + 8) + " 44 " + x + " 34 C" + (x - 8) + " 24 " + (x + 6) + " 16 " + x + " 8", Color.clear, Ink, 2.5f);
                g.Ellipse(new Vector2(84, 92), 12, 14, Color.clear, Ink, 3);
                var body = new[] { new Vector2(16, 70), new Vector2(80, 70), new Vector2(75, 126), new Vector2(21, 126) };
                g.Polygon(body, Color.white);
                g.Polyline(body, 3, Ink, 0, 0, true);
                g.raycastTarget = false;
            }
            var hc = cup.gameObject.AddComponent<Hover>();
            hc.target = cupBody;
            hc.basePos = cupBody.anchoredPosition;
            hc.scale = 1.06f;
            hc.angle = 6f;
            hc.tip = Tip(cup, sum, IlCup.width / 2, -4, Ink).gameObject;
            hc.onClick = EndDay;
            // le matin, pendant le choix de la main (28 nov.) : la journée n'a pas commencé, la tasse et le bouton sont pâlis
            bool composing = Choosing;
            if (composing) { Group(cup.gameObject).alpha = 0.45f; hc.onClick = null; hc.tip = null; }

            var zone = UIKit.Place(UIKit.Node(s.LastTurn ? "Fin de l’époque" : "Fin de la journée", endTurn), IlEndButton.x, IlEndButton.y, IlEndButton.width, IlEndButton.height);
            if (nothingLeft && !composing) zone.gameObject.AddComponent<Beckon>();
            UIKit.Stretch(UIKit.Rect(zone, "Zone", Color.clear, true).rectTransform);
            var pill = MelissaArt.Illustre("interface/boutons/pastille");
            if (pill != null) UIKit.Stretch(MelissaArt.Image(zone, pill, 0, 0, IlEndButton.width, IlEndButton.height, "Pastille").rectTransform);
            else
            {
                var pg = UIKit.Shape(zone, "Pastille dessinée", 0, 0, IlEndButton.width, IlEndButton.height, new Rect(0, 0, IlEndButton.width, IlEndButton.height));
                RoundBox(pg, 1.5f, 1.5f, IlEndButton.width - 3, IlEndButton.height - 3, IlEndButton.height / 2 - 2, Navy, 3);
            }
            // 29 nov. (soir, Sophie) : le matin, ce bouton est « Ouvrir le guichet » (il remplace celui du casier)
            var tx = UIKit.LabelAt(zone, composing ? "Ouvrir le guichet" : label, Title, 30, Cream, 10, 0, IlEndButton.width - 20, IlEndButton.height, TextAnchor.MiddleCenter, FontStyle.Normal);
            tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 16; tx.resizeTextMaxSize = 30;
            var hb = Hover.On(zone);
            hb.scale = 1.05f;
            hb.offset = new Vector2(0, 3);
            hb.tip = Tip(zone, sum, IlEndButton.width / 2, -4, Ink).gameObject;
            hb.onClick = EndDay;
            if (composing)
            {
                zone.name = "Ouvrir le guichet";
                hb.onClick = OpenTheCounter;
                if (s.Hand.Count >= s.HandTarget) zone.gameObject.AddComponent<Beckon>();
                if (s.Hand.Count == 0) { Group(zone.gameObject).alpha = 0.45f; hb.onClick = null; }
                hb.tip = Tip(zone, s.Hand.Count == 0 ? "Choisis au moins un ticket" : "Ouvrir avec " + s.Hand.Count + (s.Hand.Count > 1 ? " tickets" : " ticket"), IlEndButton.width / 2, -4, Ink, true).gameObject;
            }
            // 30 nov. (Sophie) : la tasse et le bouton s'allument ensemble ; une seule bulle (celle du bouton)
            hc.partner = hb; hb.partner = hc; hc.tip = null;
        }

        // La carte illustrée : les villes sur leurs places rondes ; tant que carte_1840.png manque, son nom sur l'aplat.
        void IlMapPlaces()
        {
            map.FitCitiesToFractions(s.Era);
            if (MelissaArt.Illustre("carte/carte_1840") == null)
                UIKit.LabelAt(map.Root, "carte/carte_1840.png", Ui, 11, new Color(0, 0, 0, 0.45f), 8, 4, 300, 16);
        }
    }
}
