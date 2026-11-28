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
        bool Ill => s != null && s.Era != null && s.Era.id == "1840" && s.Era.Illustre;

        // ---- les places de l'écran illustré (scène 1600 x 900), mesurées en % sur montage-1840-final-v2.png (28 nov. (écran final))
        static readonly Rect IlMap = new Rect(328, 104, 947, 523);      // la carte : 20,5–79,7 % ; 11,5–69,7 %
        static readonly Rect IlHand = new Rect(1291, 99, 293, 575);     // les tickets : 80,7–99 %, à partir de y 11 %
        static readonly Rect IlPanel = new Rect(14, 404, 222, 224);     // (l'ancien panneau sous la fenêtre : plus affiché)
        static readonly Rect IlWindow = new Rect(29, 92, 286, 363);     // la fenêtre : 1,8–19,7 % ; 10,2–50,6 %
        static readonly Rect IlWall = new Rect(325, 635, 957, 175);     // le mur du hall : 20,3–80,1 % ; 70,6–90 %
        const float IlCounterTop = 783;                                 // le haut du comptoir, toute la largeur : y 87 %
        const float IlDeskLine = 842;                                   // la ligne où les objets sont posés : y 93,5 %
        static readonly Rect IlCounter = new Rect(325, 612, 957, 288);  // la zone des voyageurs (du haut des bustes au bas)
        static readonly Rect IlTitle = new Rect(11, 4, 288, 95), IlYear = new Rect(179, 82, 132, 62);
        static readonly Rect IlWeeks = new Rect(363, 21, 863, 82);      // le semainier : 22,7–76,6 % ; 2,3–11,4 %
        static readonly Rect IlMoney = new Rect(1277, 21, 144, 41), IlSoot = new Rect(1435, 21, 144, 41);   // x 79,8 % et 89,7 %, l 9 %
        static readonly Rect IlBenchSign = new Rect(24, 535, 277, 0), IlOustSign = new Rect(43, 651, 239, 0); // h : selon l'image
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
        void IlBackground()
        {
            var fond = MelissaArt.Illustre("fond_bureau");
            if (fond != null) DrawAt(board, fond, new Rect(0, 0, SW, SH), "Fond du bureau");
            else
            {
                // en attendant le fond : un mur de bois
                UIKit.Stretch(UIKit.Rect(board, "Mur (à venir)", Wood).rectTransform);
                UIKit.LabelAt(board, "fond_bureau.png", Ui, 10, new Color(1, 1, 1, 0.5f), 6, SH - 16, 300, 14);
            }
            // la fenêtre : la vue derrière les vitres, puis le cadre
            windowView = UIKit.Place(UIKit.Node("Vitres", board), IlWindow.x, IlWindow.y, IlWindow.width, IlWindow.height);
            IlWindowView();
            // le cadre de bois foncé de la carte (la carte se pose dedans)
            var fr = UIKit.Shape(board, "Cadre de la carte", IlMap.x - 8, IlMap.y - 8, IlMap.width + 16, IlMap.height + 16, new Rect(0, 0, IlMap.width + 16, IlMap.height + 16));
            fr.Box(0, 0, IlMap.width + 16, IlMap.height + 16, WoodDark, Ink, 2.5f);
            fr.Box(5, 5, IlMap.width + 6, IlMap.height + 6, EraTheme.Hex("#5A3820"), Color.clear, 0);
            // le mur du hall, derrière les voyageurs
            Illu(board, "interface/comptoir/mur_hall", IlWall.x, IlWall.y, IlWall.width, IlWall.height, "Mur du hall", true);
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
            var through = MelissaArt.Through(cadre, MelissaArt.Illustre("interface/vue/" + vue));
            if (cadre != null)
            {
                var r = Fit(cadre, 0, 0, w, h, 0.5f, 1f);
                if (through != null) DrawAt(windowView, through, r, "Vue");
                DrawAt(windowView, cadre, r, "Cadre de la fenêtre");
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
            // le titre (son texte est dans l'image), et le ruban « 1840 » posé sur son coin bas-droit, au-dessus de la fenêtre
            var titre = MelissaArt.Illustre("interface/titre");
            Illu(band, "interface/titre", IlTitle.x, IlTitle.y, IlTitle.width, IlTitle.height, "Titre");
            if (titre == null)
            {
                var title = UIKit.LabelAt(band, "Le Bureau\nCarbone", Title, 34, TitleInk, IlTitle.x + 10, IlTitle.y + 4, IlTitle.width - 20, IlTitle.height - 8, TextAnchor.MiddleCenter, FontStyle.Bold);
                title.lineSpacing = 0.78f;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 16; title.resizeTextMaxSize = 34;
            }
            var ruban = MelissaArt.Illustre("interface/ruban_1840");
            if (ruban != null) DrawAt(band, ruban, Fit(ruban, IlYear.x, IlYear.y, IlYear.width, IlYear.height), "Ruban de l’année");
            else
            {
                var rib = UIKit.Shape(band, "Ruban de l’année", IlYear.x, IlYear.y, IlYear.width, IlYear.height, new Rect(0, 0, IlYear.width, IlYear.height));
                float w = IlYear.width, h = IlYear.height;
                var pts = new[] { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w - 16, h / 2), new Vector2(w, h), new Vector2(0, h), new Vector2(16, h / 2) };
                rib.Polygon(pts, Brick);
                rib.Polyline(pts, 2.5f, Ink, 0, 0, true);
                UIKit.LabelAt(band, s.Era.id, Title, 40, Cream, IlYear.x, IlYear.y, IlYear.width, IlYear.height, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            Semainier(IlWeeks);

            // l'argent (et ce que rapportent les trajets préparés) et la Suie
            int planned = PlannedGain();
            cashFigure = Pastille(IlMoney, "interface/icones/pieces", s.Money + " F", s.Routes.Any(r => r.Pax.Count > 0) ? "trajets : " + (planned >= 0 ? "+" : "") + planned + " F" : null);
            cashFormat = n => n + " F";
            Pastille(IlSoot, "interface/icones/suie", "Suie : " + s.SuieCount, null);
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
            var main = UIKit.LabelAt(root, text, Title, 30, Cream, isz + ix + 4, 0, r.width - (isz + ix + 4) - 10, r.height, TextAnchor.MiddleCenter, FontStyle.Bold);
            main.resizeTextForBestFit = true; main.resizeTextMinSize = 14; main.resizeTextMaxSize = 30;
            if (sub != null)
            {
                // ce que rapportent les trajets préparés, au crayon sous la pastille
                var t = UIKit.LabelAt(root, sub, Hand, 20, Cream, 0, r.height + 1, r.width, 22, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.name = "Trajets au crayon";
                t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.6f);
            }
            return main;
        }

        // Le semainier : 3 semaines × Lun Mar Mer Jeu Ven. Les rails sur le lundi (les lignes du lundi), la clé sur le vendredi
        // (le deck) ; aujourd'hui surligné ; la date limite du voyageur choisi (ou survolé) entourée en rouge ; le jour d'arrivée
        // du ticket survolé au crayon ; les jours passés barrés au crayon. Mêmes marques que le calendrier du mois.
        void Semainier(Rect r)
        {
            var root = UIKit.Place(UIKit.Node("Semainier", band), r.x, r.y, r.width, r.height);
            var art = MelissaArt.Illustre("interface/semainier");
            if (art != null) DrawAt(root, art, new Rect(0, 0, r.width, r.height), "Semainier dessiné");
            var era = s.Era;
            var front = calFocus ?? (s.Phase != Phase.Day ? null : Wide && letterOpen ? Reading : hoverPax ?? WaitingRoom.Counter(s));
            int due = front != null ? front.Delai : -1;
            int stop = calFocus != null && calFocus.At != null ? calFocus.Ready : calFocus != null ? StopDay(calFocus) : -1;
            string[] days = { "Lun", "Mar", "Mer", "Jeu", "Ven" };
            var marks = UIKit.Shape(root, "Marques", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            for (int w = 0; w < 3; w++)
            {
                // le dessin a déjà « Semaine n » et « Lun · Mar · Mer · Jeu · Ven » : on ne marque que les jours
                float bx, bw, cy, ch;
                if (art != null)
                {
                    bx = r.width * SemaineX[w]; bw = r.width * SemaineW; cy = r.height * 0.48f; ch = r.height * 0.38f;
                }
                else
                {
                    const float gapB = 8;
                    bw = (r.width - 2 * gapB) / 3f; bx = w * (bw + gapB); cy = 32; ch = r.height - cy - 6;
                    var paper = UIKit.Shape(root, "Semaine " + (w + 1), bx, 0, bw, r.height, new Rect(0, 0, bw, r.height));
                    paper.Box(1.5f, 1.5f, bw - 3, r.height - 3, Cream, Ink, 2.5f);
                    paper.transform.SetSiblingIndex(marks.transform.GetSiblingIndex());
                    UIKit.LabelAt(root, "Semaine " + (w + 1), Title, 24, Brick, bx, 2, bw, 28, TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                for (int j = 0; j < 5; j++)
                {
                    int d = 1 + 7 * w + j;
                    if (d > era.dates.Count) continue;
                    float cw = art != null ? bw * 0.15f : (bw - 12) / 5f;
                    float x = art != null ? bx + bw * JourX[j] - cw / 2 : bx + 6 + j * cw;
                    var c = new Vector2(x + cw / 2, cy + ch / 2);
                    bool open = s.IsOpen(d);
                    if (d == s.Day && s.Phase != Phase.End)
                    {
                        var hi = UIKit.Rect(root, "Aujourd’hui", art != null ? new Color(Today.r, Today.g, Today.b, 0.5f) : Today);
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
                    float hx = Mathf.Min(cw, ch) * 0.3f;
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
                    if (d == due) marks.Polyline(Oval(c, cw * 0.56f, ch * 0.62f, 0.12f), 2.4f, DueRed, 0, 0, false);
                    if (d == stop && d != due) marks.Polyline(Oval(c, cw * 0.5f, ch * 0.55f, 0.1f), 1.4f, EraTheme.Hex("#7A7A7A"), 0, 0, false);
                    if (d == calEstimate)
                    {
                        float kk = d == due ? 0.42f : 0.5f;
                        marks.Polyline(Oval(c, cw * kk, ch * kk, 0.14f), 2f, Pencil, 0, 0, false);
                    }
                }
            }
            marks.transform.SetAsLastSibling();
        }

        // Dans semainier.png (790 x 75) : le début et la largeur de chaque semaine, et le centre de chaque jour dans sa semaine.
        static readonly float[] SemaineX = { 0f, 268f / 790, 531f / 790 };
        const float SemaineW = 259f / 790;
        static readonly float[] JourX = { 0.214f, 0.374f, 0.534f, 0.687f, 0.844f };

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

        // Le cadre jaune derrière chaque ticket (interface/cadre_ticket.png), 12 px plus large de chaque côté ; il bouge avec lui.
        void TicketFrame(RectTransform ticket, float k)
        {
            var a = MelissaArt.Illustre("interface/cadre_ticket");
            if (a == null) return;
            float m = IlTicketFrame / Mathf.Max(0.01f, k), w = TicketW + 2 * m, h = w * a.Src.height / a.Src.width;
            var img = MelissaArt.Image(ticket, a, -m, (TicketH - h) / 2, w, h, "Cadre du ticket");
            img.raycastTarget = false;
            img.transform.SetAsFirstSibling();
        }

        // La pioche, sous les tickets : les tickets en arrivent.
        void IlDrawPile()
        {
            float w = IlDraw.width, h = IlDraw.height;
            Illu(top, "cartes/dos_ticket", 0, 0, w, h, "Pile de la pioche");
            var t = UIKit.LabelAt(top, s.Draw.Count.ToString(), Title, 28, Ink, 0, 0, w, h, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.name = "Nombre";
        }

        // ---- le comptoir : les voyageurs du jour debout derrière, côte à côte, chacun avec son bordereau posé devant lui.
        const float IlFaceW = 156, IlFaceH = 150, IlSlipW = 168, IlSlipH = 126;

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
            bool on = sel != null && !letterOpen && s.Phase == Phase.Day;
            IlSign("Revenez demain", "interface/panneaux/pancarte_demain", IlBenchSign, on && WaitingRoom.CanBench(s, sel, out _),
                () => { if (Playing) Apply(WaitingRoom.ToBench(s, WaitingRoom.Counter(s))); }, on ? BenchTip(sel) : null);
            IlSign("Oust", "interface/panneaux/pancarte_oust", IlOustSign, on,
                () => { if (Playing) { StampSlip(WaitingRoom.Counter(s)); Apply(WaitingRoom.Refuse(s, WaitingRoom.Counter(s))); } }, on ? OustTip(sel) : null);
        }

        void IlSign(string text, string path, Rect r, bool enabled, System.Action onClick, string tip)
        {
            var art = MelissaArt.Illustre(path);
            float w = r.width, h = art != null ? w * art.Src.height / art.Src.width : w * 0.32f;
            var rt = UIKit.Place(UIKit.Node(text, room), r.x, r.y, w, h);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            if (art != null) UIKit.Stretch(MelissaArt.Image(rt, art, 0, 0, w, h, "Dessin").rectTransform);
            else
            {
                UIKit.Stretch(UIKit.Rect(rt, "Bord", Ink).rectTransform);
                UIKit.Stretch(UIKit.Rect(rt, "Carton", Cardboard).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
                UIKit.LabelAt(rt, text, Title, 34, Ink, 6, 2, w - 12, h - 4, TextAnchor.MiddleCenter, FontStyle.Bold);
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
            var C = IlCounter;
            IlDesk(room);

            var reading = letterOpen ? Reading : null;
            var row = s.Waiting.Where(t => !t.OnBench && (lettersRead.Contains(t) || t == reading)).OrderBy(t => t.Uid).ToList();
            var sel = WaitingRoom.Counter(s);
            IlSigns(row.Contains(sel) ? sel : null);
            if (row.Count == 0)
            {
                if (s.Phase == Phase.Day && !letterOpen)
                    UIKit.LabelAt(room, "Personne au guichet : tout le monde est servi.", Hand, 28, Ink, C.x, IlWall.y + 40, C.width, 60, TextAnchor.MiddleCenter);
                return;
            }
            int n = row.Count;
            float x0Area = C.x + 14, area = C.width - 28;
            float step = n == 1 ? 0 : n <= 4 ? IlSlipW + 8 : (area - IlSlipW) / (n - 1);
            float x0 = x0Area + (area - (IlSlipW + step * (n - 1))) / 2;
            var order = Enumerable.Range(0, n).OrderBy(i => row[i] == sel ? 1 : 0).ToList();
            foreach (int i in order)
            {
                var t = row[i];
                bool lit = t == reading && litLayer != null;
                IlSlip(t, x0 + i * step, t == sel && !letterOpen, lit ? litLayer : room);
            }
        }

        void IlSlip(Traveler t, float x, bool selected, Transform parent)
        {
            float faceTop = IlCounter.y + 46, slipTop = SH - IlSlipH - 6, gh = slipTop + IlSlipH - faceTop, w = IlSlipW, h = IlSlipH;
            var group = UIKit.Place(UIKit.Node("Voyageur " + t.Who, parent), x, faceTop, w, gh);
            slots[t] = new Rect(x, slipTop, w, h);

            // debout derrière le comptoir : le portrait en buste
            var a = Face(t);
            var face = DrawAt(group, a, Fit(a, (w - IlFaceW) / 2, 0, IlFaceW, IlFaceH + 10, 0.5f, 1f), "Portrait de " + t.Who);
            face.raycastTarget = true;

            // le bordereau devant lui, un peu penché (le voyageur choisi : droit, liseré bleu) ; il grossit au survol, vers le haut
            var box = UIKit.Node("Bordereau de " + t.Who, group);
            box.anchorMin = box.anchorMax = new Vector2(0, 1);
            box.pivot = new Vector2(0.5f, 0);
            box.sizeDelta = new Vector2(w, h);
            box.anchoredPosition = new Vector2(w / 2, -gh);
            box.localEulerAngles = new Vector3(0, 0, selected ? 0 : ((t.Uid * 7) % 5 - 2) * 1.3f);
            UIKit.Stretch(UIKit.Rect(box, "Ombre", new Color(0, 0, 0, selected ? 0.3f : 0.18f)).rectTransform, 4, 6, -4, -6);
            var slipArt = MelissaArt.Illustre("interface/comptoir/bordereau");
            if (selected) UIKit.Stretch(UIKit.Rect(box, "Liseré", CityRing, true).rectTransform, -3, -3, -3, -3);
            if (slipArt != null)
            {
                UIKit.Stretch(UIKit.Rect(box, "Zone", Color.clear, true).rectTransform);
                UIKit.Stretch(MelissaArt.Image(box, slipArt, 0, 0, w, h, "Bordereau dessiné").rectTransform);
            }
            else
            {
                UIKit.Stretch(UIKit.Rect(box, "Bord", Ink, true).rectTransform);
                UIKit.Stretch(UIKit.Rect(box, "Papier", SlipPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            }

            const float pad = 10;
            var grey = EraTheme.Hex("#333333");
            var head = UIKit.LabelAt(box, "N° " + SlipNumber(t) + " · " + t.Who, Ui, 11, t.Family ? EraTheme.Family(t.Cas.fil) : Ink, pad, 5, w - 2 * pad - 14, 18, TextAnchor.MiddleLeft, FontStyle.Bold);
            head.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (head.fontSize > 8 && UIKit.FitWidth(head) > w - 2 * pad - 14) head.fontSize--;
            if (slipArt == null) UIKit.Place(UIKit.Rect(box, "Trait", Ink).rectTransform, pad, 25, w - 2 * pad, 1.5f);

            UIKit.LabelAt(box, "Pour", Ui, 11, grey, pad, 28, 40, 26, TextAnchor.MiddleLeft);
            var city = UIKit.LabelAt(box, s.Era.NomVille(t.Ville), Serif, 20, Ink, pad + 34, 28, w - 2 * pad - 34, 26, TextAnchor.MiddleRight);
            city.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (city.fontSize > 12 && UIKit.FitWidth(city) > w - 2 * pad - 38) city.fontSize--;
            float mw = UIKit.FitWidth(city) + 8;
            var mark = UIKit.Rect(box, "Surligné", CityMark);
            UIKit.Place(mark.rectTransform, w - pad - mw + 4, 31, mw, 21);
            mark.transform.SetSiblingIndex(city.transform.GetSiblingIndex());
            UIKit.LabelAt(box, "Avant", Ui, 11, grey, pad, 55, 40, 26, TextAnchor.MiddleLeft);
            var due = UIKit.LabelAt(box, DayAndDate(t.Delai), Serif, 18, DueRed, pad + 34, 55, w - 2 * pad - 34, 26, TextAnchor.MiddleRight);
            due.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (due.fontSize > 11 && UIKit.FitWidth(due) > w - 2 * pad - 38) due.fontSize--;
            UIKit.LabelAt(box, "Places", Ui, 11, grey, pad, 84, 44, 26, TextAnchor.MiddleLeft);
            UIKit.LabelAt(box, t.Places.ToString(), Serif, 18, Ink, pad + 44, 84, 30, 26, TextAnchor.MiddleLeft);
            if (t.NightsOnBench > 0) DepuisHier(box, pad, h - 18);

            // le tampon du prix
            var stamp = UIKit.Node("Tampon du prix", box);
            stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(48, 48);
            stamp.anchoredPosition = new Vector2(w - 32, -(h - 30));
            stamp.localEulerAngles = new Vector3(0, 0, 8);
            var stampArt = MelissaArt.Illustre("interface/comptoir/tampon_prix");
            if (stampArt != null) UIKit.Stretch(MelissaArt.Image(stamp, stampArt, 0, 0, 48, 48, "Cercle").rectTransform);
            else
            {
                var ring = UIKit.Stretch(UIKit.Node("Cercle", stamp)).gameObject.AddComponent<ShapeGraphic>();
                ring.viewBox = new Rect(0, 0, 48, 48);
                ring.Ring(new Vector2(24, 24), 22, DueRed, 2.2f);
            }
            UIKit.LabelAt(stamp, t.Cas.billet + " F", Serif, 17, DueRed, 0, t.Prime > 0 ? 6 : 12, 48, 22, TextAnchor.MiddleCenter);
            if (t.Prime > 0) UIKit.LabelAt(stamp, "+" + t.Prime, Serif, 13, DueRed, 0, 26, 48, 16, TextAnchor.MiddleCenter);
            UIKit.Stretch(UIKit.Rect(stamp, "Zone", Color.clear, true).rectTransform);
            var stampTip = Tip(box, StampText(t), stamp.anchoredPosition.x, -stamp.anchoredPosition.y - 28, Ink, true);
            stamp.gameObject.AddComponent<TipHover>().tip = stampTip.gameObject;

            // l'enveloppe, sur le coin : elle rouvre la lettre
            var env = UIKit.Node("Enveloppe", box);
            env.anchorMin = env.anchorMax = new Vector2(0, 1);
            env.pivot = new Vector2(0.5f, 0.5f);
            env.sizeDelta = new Vector2(34, 26);
            env.anchoredPosition = new Vector2(w - 12, -2);
            env.localEulerAngles = new Vector3(0, 0, 12);
            UIKit.Stretch(UIKit.Rect(env, "Zone", Color.clear, true).rectTransform);
            var envArt = MelissaArt.Illustre("interface/comptoir/enveloppe");
            if (envArt != null) DrawAt(env, envArt, Fit(envArt, -4, -4, 42, 34), "Dessin");
            else
            {
                var eg = UIKit.Stretch(UIKit.Node("Dessin", env)).gameObject.AddComponent<ShapeGraphic>();
                eg.viewBox = new Rect(0, 0, 34, 26);
                eg.Box(1.5f, 1.5f, 31, 23, LetterPaper, Ink, 2f);
                eg.Polyline(new[] { new Vector2(2, 3), new Vector2(17, 15), new Vector2(32, 3) }, 2f, Ink);
            }
            var ev = env.gameObject.AddComponent<TitleHover>();
            ev.enter = () => env.localScale = Vector3.one * 1.15f;
            ev.exit = () => env.localScale = Vector3.one;
            ev.click = () => OpenLetterOf(t);
            envelopes[t] = env.gameObject;
            env.gameObject.SetActive(!(letterOpen && Reading == t));

            // au survol du bordereau : il grossit pour être lisible
            var bh = Hover.On(box);
            bh.scale = Reglages.BordereauSurvolTaille;
            bh.offset = new Vector2(0, 8);

            // au survol du voyageur : sa ville et sa date limite (sans le choisir) ; soulevé s'il peut monter dans le trajet survolé
            var hv = Hover.On(group);
            hv.offset = new Vector2(0, selected ? 4 : 6);
            hv.toFront = true;
            if (selected) group.anchoredPosition += new Vector2(0, 10);
            hv.basePos = group.anchoredPosition;
            slipHovers[t] = hv;
            if (liftRoute != null && lifted.Contains(t)) hv.lift = Reglages.BordereauSouleve;
            hv.onEnter = () => { KeepLift(t, true); if (s == null || ghost != null || hold.Card != null || hold.Pax != null || hold.DragFrom != null) return; hoverPax = t; RenderMap(); RenderCash(); };
            hv.onExit = () => { KeepLift(t, false); if (hoverPax != t) return; hoverPax = null; if (s != null && map != null) { RenderMap(); RenderCash(); } };
            Draggable(group, t);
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
