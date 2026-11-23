using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Toute l'interface, construite en code sur une scène fixe de 1600 x 900.
    // L'écran de jeu suit « Le bureau carbone — écran de jeu, consignes pour le dev » (20 nov.) ;
    // le menu, l'accueil, le soir et la fin gardent le repère 1280 x 720 des maquettes, agrandi × 1,25.
    // Elle ne fait qu'afficher l'état et appeler les règles (DayFlow, RouteBuilder, WaitingRoom).
    public class GameView
    {
        const float SW = 1600, SH = 900;   // scène
        const float W = 1280, H = 720;     // repère des maquettes (menu, accueil, soir, fin)
        // zones de l'écran de jeu (consignes du 20 nov., coin en haut à gauche)
        const float MapX = 12, MapY = 10, MapW = 1092, MapH = 606;
        const float HandX = 1140, HandY = 46, TicketW = 446, TicketH = 168, TicketStep = 178, HandBottom = 748;
        const float BubbleX = 310, BubbleY = 628, BubbleW = 247, BubbleH = 266;
        const float PanelX = 12, PanelY = 640, PanelW = 222, PanelH = 224;

        static readonly Color Ink = EraTheme.Hex("#111111");

        readonly GameController ctl;
        readonly GameData data;
        readonly RectTransform stage, board, screen, dragLayer, toastLayer, modalLayer;
        readonly Image stageBg;
        EraTheme th;
        GameState s;

        // écran de jeu
        MapView map;
        readonly MapHold hold = new MapHold();
        RectTransform top, room, hand, cash, endTurn, overlay, msgBox, modal, letterLayer;
        Text msgText, hintText;
        Card selCard;
        Traveler selPax;
        string msg;
        bool warn;
        Bilan bilan;          // fin de l'époque : ce qui passe au niveau suivant
        string bilanPath;

        // glisser-déposer
        RectTransform ghost;
        CanvasGroup dragSource;

        // accueil
        string wEra = "1840", wDeck;
        readonly Dictionary<string, string> wVariants = new Dictionary<string, string>();
        readonly System.Random rnd = new System.Random();

        Font Ui => FontLib.Get(FontLib.Inter);
        Font Hand => FontLib.Get(FontLib.Caveat);
        bool Playing => s != null && s.Phase == Phase.Day && hold.Anim < 0 && modal == null && s.Peek.Count == 0;
        Card armed;            // une action qui attend sa cible (Porte-voix : clique la personne)
        Workshop purging;      // le jeudi : la liste du deck est ouverte pour épurer

        public GameView(GameController controller, GameData gameData)
        {
            ctl = controller;
            data = gameData;
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(ctl.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            // La scène entière tient toujours dans la fenêtre (navigateur itch.io compris), quelle que soit sa taille.
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SW, SH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            UIKit.Stretch(UIKit.Rect(canvasGo.transform, "Cadre", EraTheme.Hex("#141417")).rectTransform);
            stage = UIKit.Node("Scène 1600x900", canvasGo.transform);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(SW, SH);
            stage.gameObject.AddComponent<RectMask2D>();
            stageBg = UIKit.Rect(stage, "Fond", Color.white);
            UIKit.Stretch(stageBg.rectTransform);
            board = UIKit.Stretch(UIKit.Node("Écran de jeu", stage));
            var legacy = UIKit.Place(UIKit.Node("Repère 1280x720", stage), 0, 0, W, H);
            legacy.localScale = new Vector3(SW / W, SH / H, 1);
            screen = UIKit.Stretch(UIKit.Node("Écran", legacy));
            toastLayer = UIKit.Stretch(UIKit.Node("Annonces", legacy));
            dragLayer = UIKit.Stretch(UIKit.Node("Glisser", stage));
            modalLayer = UIKit.Stretch(UIKit.Node("Fenêtres", stage));
        }

        void SetTheme(string era)
        {
            th = EraTheme.For(era);
            stageBg.color = th.Paper;
            UIKit.Clear(board);
            UIKit.Clear(screen);
            UIKit.Clear(toastLayer);
            UIKit.Clear(dragLayer);
            CloseModal();
            map = null;
        }

        public void ShowError(string message)
        {
            SetTheme("1840");
            UIKit.LabelAt(screen, "Le bureau carbone", th.TitleFont, 40, th.Ink, 80, 200, 1120, 60);
            UIKit.LabelAt(screen, message, Ui, 18, th.Bad, 80, 280, 1120, 200);
        }

        // ================================================================ accueil de Melissa (23 nov.)

        // « Ouvrir le guichet » lance directement 1840 avec le deck « Le bureau » ; F5 ouvre l'écran de choix (dev).
        public void ShowTitle()
        {
            s = null;
            SetTheme("1840");
            stageBg.color = TitleScreen.Paper;
            TitleScreen.Build(board, SW, () =>
            {
                wEra = "1840";
                var era = data.Epoque(wEra);
                wDeck = era != null && era.decks.Any(dk => dk.nom == "Le bureau") ? "Le bureau" : era?.decks.FirstOrDefault()?.nom;
                if (era != null) foreach (var f in VariantFamilies(era)) if (!wVariants.ContainsKey(wEra + f)) wVariants[wEra + f] = rnd.Next(2) == 0 ? "ok" : "ko";
                StartGame();
            }, ShowCredits);
        }

        // Le panneau des crédits : texte « credits » du fichier de données (à écrire), et un bouton pour fermer.
        void ShowCredits()
        {
            CloseModal();
            const float bw = 760, bh = 520;
            modal = UIKit.Stretch(UIKit.Node("Fenêtre des crédits", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(0.08f, 0.08f, 0.08f, 0.45f), true);
            UIKit.Stretch(veil.rectTransform);
            Hover.On(veil.rectTransform).onClick = CloseModal;
            var box = RoundPanel(modal, "Crédits", (SW - bw) / 2, (SH - bh) / 2, bw, bh, Color.white);
            UIKit.LabelAt(box, "Crédits", Hand, 48, Ink, 32, 20, 500, 56, TextAnchor.MiddleLeft, FontStyle.Bold);
            TextButton(box, "Fermer", bw - 32 - 130, 26, 130, 46, 28, CloseModal);
            UIKit.LabelAt(box, data.credits ?? "", Hand, 26, Ink, 32, 96, bw - 64, bh - 128);
        }

        // ================================================================ menu (ancien, plus affiché au lancement)

        public void ShowMenu()
        {
            s = null;
            SetTheme("1840");
            var drawing = MelissaArt.Get("map");
            if (drawing != null)
            {
                var bg = MelissaArt.Image(board, drawing, 0, 0, SW, SH, "Carte en fond");
                bg.color = new Color(1, 1, 1, 0.35f);
            }
            var box = RoundPanel(board, "Menu", 450, 230, 700, 440, Color.white);
            UIKit.LabelAt(box, "Le bureau carbone", Hand, 84, Ink, 0, 40, 700, 100, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.LabelAt(box, "Agence Vandermeulen · Bruxelles, 1840", Hand, 34, EraTheme.Hex("#555555"), 0, 140, 700, 46, TextAnchor.MiddleCenter);
            var play = TextButton(box, "Jouer", 230, 236, 240, 84, 52, ShowWelcome);
            play.name = "Bouton Jouer";
            UIKit.LabelAt(box, "Tout se joue à la souris.", Hand, 26, EraTheme.Hex("#777777"), 0, 360, 700, 36, TextAnchor.MiddleCenter);
        }

        // ================================================================ accueil

        public void ShowWelcome()
        {
            s = null;
            SetTheme(wEra);
            var era = data.Epoque(wEra);
            if (wDeck == null || !era.decks.Any(dk => dk.nom == wDeck)) wDeck = era.decks.Count > 0 ? era.decks[rnd.Next(era.decks.Count)].nom : null;
            foreach (var f in VariantFamilies(era)) if (!wVariants.ContainsKey(wEra + f)) wVariants[wEra + f] = rnd.Next(2) == 0 ? "ok" : "ko";

            UIKit.LabelAt(screen, "Le bureau carbone", th.TitleFont, 46, th.Ink, 60, 26, 800, 60);
            UIKit.LabelAt(screen, "Version 0 · " + (data.version ?? "") + " · " + era.id + " : " + era.JoursOuverts(data.parametres.journees).Count + " jours ouverts", Ui, 13, th.Muted, 62, 84, 900, 20);

            // les trois époques
            for (int i = 0; i < data.epoques.Count; i++)
            {
                var e = data.epoques[i];
                bool on = e.id == wEra;
                var b = UIKit.MakeBox(screen, "Époque " + e.id, 60 + i * 396, 116, 372, 84, on ? th.ActionBg : th.Panel, on ? th.Hi : th.Ink, on ? 4 : 2.5f, 4, th.Ink);
                UIKit.LabelAt(b.Content, e.id, th.TitleFont, 38, th.Ink, 14, 4, 140, 48);
                UIKit.LabelAt(b.Content, e.style, Ui, 13, th.Muted, 130, 14, 220, 20, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.LabelAt(b.Content, e.titre, Ui, 12, th.Muted, 130, 36, 230, 34);
                var id = e.id;
                Clickable(b, () => { wEra = id; ShowWelcome(); });
            }

            UIKit.LabelAt(screen, era.intro, Ui, 15, th.Ink, 62, 216, 1150, 44);

            float y = 270;
            var fams = VariantFamilies(era);
            if (fams.Count > 0)
            {
                UIKit.LabelAt(screen, "Ce qui s’est passé à l’époque d’avant", th.TitleFont, 20, th.Ink, 62, y, 600, 28);
                UIKit.LabelAt(screen, "Tant que les époques se jouent séparément, c’est tiré au hasard. Clique pour changer.", Ui, 12, th.Muted, 470, y + 6, 700, 20);
                y += 32;
                for (int i = 0; i < fams.Count; i++)
                {
                    var f = era.familles.Find(x => x.cle == fams[i]);
                    float x = 62 + (i % 2) * 580, yy = y + (i / 2) * 44;
                    var dot = UIKit.Shape(screen, "Couleur", x, yy + 8, 18, 18, new Rect(0, 0, 18, 18));
                    dot.Disc(new Vector2(9, 9), 8, EraTheme.Family(fams[i]), th.Ink, 1.5f);
                    UIKit.LabelAt(screen, f != null && !string.IsNullOrEmpty(f.question) ? f.question : "Famille " + fams[i], Ui, 13, th.Ink, x + 26, yy + 8, 390, 36);
                    var key = wEra + fams[i];
                    bool yes = wVariants[key] == "ok";
                    UIKit.MakeButton(screen, "Oui", x + 420, yy + 2, 60, 30, th, () => { wVariants[key] = "ok"; ShowWelcome(); }, !yes, 14, 2);
                    UIKit.MakeButton(screen, "Non", x + 488, yy + 2, 60, 30, th, () => { wVariants[key] = "ko"; ShowWelcome(); }, yes, 14, 2);
                }
                y += ((fams.Count + 1) / 2) * 44 + 12;
            }

            // le deck de départ : un choix parmi les decks de l'époque (liste dans le JSON)
            UIKit.LabelAt(screen, "Choisis ton deck de départ", th.TitleFont, 20, th.Ink, 62, y, 600, 28);
            if (era.decks.Any(dk => dk.provisoire))
                UIKit.LabelAt(screen, "Decks provisoires (les anciens packs), en attendant les decks définitifs de " + data.parametres.tailleDeck + " cartes.", Ui, 12, th.Muted, 360, y + 6, 820, 20);
            y += 36;
            float pw = (1156 - (era.decks.Count - 1) * 16f) / Mathf.Max(1, era.decks.Count);
            for (int i = 0; i < era.decks.Count; i++)
            {
                var dk = era.decks[i];
                bool on = dk.nom == wDeck;
                var b = UIKit.MakeBox(screen, "Deck " + dk.nom, 62 + i * (pw + 16), y, pw, 132, on ? th.ActionBg : th.Panel, on ? th.Hi : th.Ink, on ? 4 : 2.5f, 4, th.Ink);
                UIKit.LabelAt(b.Content, dk.nom, th.TitleFont, 24, th.Ink, 12, 6, pw - 110, 30);
                if (dk.provisoire)
                {
                    var tag = UIKit.MakeBox(b.Content, "Provisoire", pw - 96, 10, 82, 18, th.Muted, th.Muted, 0, 0, th.Ink);
                    UIKit.Stretch(UIKit.Label(tag.Content, "provisoire", Ui, 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                }
                UIKit.LabelAt(b.Content, dk.description, Ui, 13, th.Muted, 12, 40, pw - 24, 34);
                var names = dk.cartes.GroupBy(k => k).Select(g => (g.Count() > 1 ? g.Count() + " × " : "") + DayFlow.DeckEntryName(era, g.Key));
                UIKit.LabelAt(b.Content, dk.cartes.Count + " cartes : " + string.Join(" · ", names), Ui, 13, th.Ink, 12, 78, pw - 24, 48, TextAnchor.UpperLeft, FontStyle.Bold);
                var name = dk.nom;
                Clickable(b, () => { wDeck = name; ShowWelcome(); });
            }

            UIKit.MakeButton(screen, "Ouvrir l’agence", 1000, 640, 220, 54, th, StartGame, false, 22);
            UIKit.MakeButton(screen, "Menu", 860, 640, 120, 54, th, ShowTitle, true, 18);
            UIKit.LabelAt(screen, "F5 : revenir ici · Échap : lâcher la carte ou la personne tenue · F8 : époque suivante (triche), Maj+F8 : précédente", Ui, 12, th.Muted, 62, 668, 780, 36);
        }

        // Familles dont la version dépend de l'époque d'avant (variante « ok » ou « ko »), ou qui conditionnent un cas.
        static List<string> VariantFamilies(EpoqueData era)
        {
            var f = new List<string>();
            foreach (var c in era.cas)
            {
                if (!string.IsNullOrEmpty(c.variante) && !string.IsNullOrEmpty(c.fil) && !f.Contains(c.fil)) f.Add(c.fil);
                if (!string.IsNullOrEmpty(c.requiert)) { var k = c.requiert.Split(':')[0]; if (!f.Contains(k)) f.Add(k); }
            }
            return f;
        }

        public GameState State => s;
        public bool Busy => hold.Anim >= 0;

        // ---- pour les tests à la souris ----
        public void Refresh() => RenderAll();

        public Vector2 MapToScreen(Vector2 svg)
        {
            var r = map.Inner.rect;
            var world = map.Inner.TransformPoint(new Vector3(r.xMin + svg.x, r.yMax - svg.y, 0));
            return RectTransformUtility.WorldToScreenPoint(null, world);
        }

        public RectTransform FindByName(string name)
        {
            foreach (var rt in stage.GetComponentsInChildren<RectTransform>())
                if (rt.name == name) return rt;
            return null;
        }

        public static Vector2 ScreenCenter(RectTransform rt) =>
            RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));

        public void Choose(string era, string deck)
        {
            wEra = era;
            wDeck = deck;
            ShowWelcome();
        }

        public void StartGame()
        {
            var era = data.Epoque(wEra);
            var v = new Dictionary<string, string>();
            foreach (var f in VariantFamilies(era)) v[f] = wVariants[wEra + f];
            s = DayFlow.NewGame(data, wEra, wDeck, v);
            selCard = null; selPax = null;
            bilan = null; bilanPath = null;
            lettersRead.Clear(); lastFront = null; letterOpen = false;
            BuildBoard();
            Say("Glisse un ticket sur un tronçon qui part de Bruxelles, puis glisse des voyageurs dessus.");
            Toast(Cap(era.Date(s.Day)));
        }

        public void Restart() => ShowWelcome();

        // Triche (F8, Maj+F8 pour revenir) : passer à l'époque suivante sans repasser par l'accueil.
        // Le sort des familles dans l'époque jouée décide de leur variante dans la suivante ; le deck garde sa place dans la liste.
        public void CheatEra(int dir)
        {
            if (hold.Anim >= 0 || data.epoques.Count == 0) return;
            if (ghost != null) EndDrag();
            int i = Mathf.Max(0, data.epoques.FindIndex(e => e.id == (s != null ? s.Era.id : wEra)));
            var cur = data.epoques[i];
            int deckIndex = cur.decks.FindIndex(dk => dk.nom == (s != null ? s.DeckName : wDeck));
            var next = data.epoques[((i + dir) % data.epoques.Count + data.epoques.Count) % data.epoques.Count];
            if (s != null) foreach (var f in s.Fates) wVariants[next.id + f.Key] = f.Value.Ok ? "ok" : "ko";
            foreach (var f in VariantFamilies(next)) if (!wVariants.ContainsKey(next.id + f)) wVariants[next.id + f] = rnd.Next(2) == 0 ? "ok" : "ko";
            wEra = next.id;
            wDeck = next.decks.Count > 0 ? next.decks[Mathf.Clamp(deckIndex, 0, next.decks.Count - 1)].nom : null;
            StartGame();
            Toast("Triche : " + next.id + " · " + Cap(next.Date(1)));
        }

        // ================================================================ écran de jeu

        void BuildBoard()
        {
            SetTheme(s.Era.id);
            stageBg.color = th.Screen;
            Background();
            // la carte dessinée par Melissa est celle de 1840, repeinte aux couleurs de l'époque (terre papier, mer grise) ;
            // les autres époques gardent la carte dessinée en code
            var drawing = s.Era.id == "1840"
                ? MelissaArt.Recolored("map", (EraTheme.Hex("#A2D086"), th.Land), (EraTheme.Hex("#86BAD0"), th.Sea))
                : null;
            map = new MapView(board, MapX, MapY, MapW, MapH, drawing, drawing != null ? MelissaArt.Get("legende") : null);
            map.FitCitiesToDrawing(s.Era);
            map.Clicked = OnMapClick;
            map.Cut = (r, i) => { if (Playing) Apply(RouteBuilder.Cut(s, r, i)); };
            map.Unboard = (r, t) => { if (Playing) Apply(RouteBuilder.Unboard(s, r, t)); };
            map.FaceOf = Face;
            map.SeatClick = ClickSeat;

            msgBox = UIKit.MakeBox(board, "Message", MapX + 18, MapY + 14, 540, 30, th.Paper, th.Ink, 2, 2, th.Ink).Root;
            msgText = UIKit.Label(msgBox.Find("Contenu"), "", Ui, 15, th.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(msgText.rectTransform, 8, 0, 8, 0);
            float hintX = MapX + (map.Drawn ? 232 : 18);
            var hintBox = UIKit.MakeBox(board, "Aide", hintX, MapY + MapH - 46, MapX + MapW - 18 - hintX, 28, th.Ink, th.Ink, 0, 0, th.Ink);
            hintText = UIKit.Label(hintBox.Content, "", Ui, 14, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(hintText.rectTransform, 10, 0, 8, 0);

            top = UIKit.Place(UIKit.Node("Compteur", board), 1140, 4, 450, 40);
            cash = UIKit.Place(UIKit.Node("Caisse", board), PanelX, PanelY, PanelW, PanelH);
            room = UIKit.Stretch(UIKit.Node("Salle d’attente", board));
            UIKit.Place(UIKit.Rect(board, "Comptoir", Ink).rectTransform, 0, 894, 1120, 3);
            endTurn = UIKit.Stretch(UIKit.Node("Fin de journée", board));
            hand = UIKit.Stretch(UIKit.Node("Main", board));
            letterLayer = UIKit.Stretch(UIKit.Node("Lettre", board));
            overlay = UIKit.Stretch(UIKit.Node("Soir", screen));
            RenderAll();
        }

        void RenderAll()
        {
            if (s == null || map == null) return;
            RenderTop();
            RenderMap();
            RenderRoom();
            RenderHand();
            RenderCash();
            RenderEndTurn();
            RenderOverlay();
            RenderMsg();
        }

        void RenderMap()
        {
            if (ghost == null) { hold.Card = selCard; hold.Pax = selPax; }
            // la ville du voyageur au guichet, entourée en bleu (23 nov.)
            hold.Focus = s.Phase == Phase.Day ? WaitingRoom.Counter(s)?.Ville : null;
            map.Render(s, th, hold);
        }

        // Fond de l'écran : papier journal froissé (1840), aplat (1960), trame de points (2020).
        // Textures fabriquées par le code, en attendant d'éventuels dessins.
        static Texture2D paperTex, dotsTex;

        void Background()
        {
            Texture2D tex = th.Dots.a > 0 ? Halftone(th.Screen, th.Dots) : s.Era.id == "1840" ? CrumpledPaper(th.Screen) : null;
            if (tex == null) return;
            var img = UIKit.Stretch(UIKit.Node("Fond d’époque", board)).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
        }

        static Texture2D CrumpledPaper(Color paper)
        {
            if (paperTex != null) return paperTex;
            const int w = 800, h = 450;
            var rng = new System.Random(1840);
            // plis : des droites au hasard, une arête claire et un côté un peu plus sombre
            var folds = new List<(Vector2 p, Vector2 n, float s)>();
            for (int i = 0; i < 7; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI;
                folds.Add((new Vector2((float)rng.NextDouble() * w, (float)rng.NextDouble() * h), new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), 0.04f + 0.04f * (float)rng.NextDouble()));
            }
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = 1f + 0.10f * (Mathf.PerlinNoise(x * 0.008f, y * 0.008f) - 0.5f)
                                 + 0.05f * (Mathf.PerlinNoise(x * 0.04f + 31, y * 0.04f + 17) - 0.5f)
                                 + 0.05f * ((float)rng.NextDouble() - 0.5f);
                    foreach (var f in folds)
                    {
                        float d = Vector2.Dot(new Vector2(x, y) - f.p, f.n);
                        v += f.s * Mathf.Exp(-d * d / 3f) - f.s * 0.5f * Mathf.Sign(d) * Mathf.Exp(-Mathf.Abs(d) / 60f);
                    }
                    px[y * w + x] = new Color(paper.r * v, paper.g * v, paper.b * v, 1);
                }
            paperTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            paperTex.SetPixels32(px);
            paperTex.Apply();
            return paperTex;
        }

        // Trame de points orange sur jaune, points un peu plus gros vers le bas à droite.
        static Texture2D Halftone(Color bg, Color dot)
        {
            if (dotsTex != null) return dotsTex;
            const int w = 800, h = 450, cell = 9;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float cx = (Mathf.Floor(x / (float)cell) + 0.5f) * cell, cy = (Mathf.Floor(y / (float)cell) + 0.5f) * cell;
                    float r = 1f + 2.6f * (x / (float)w + (1f - y / (float)h)) / 2f; // y part du bas dans une texture
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    px[y * w + x] = Color.Lerp(bg, dot, Mathf.Clamp01(r - d + 0.5f));
                }
            dotsTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            dotsTex.SetPixels32(px);
            dotsTex.Apply();
            return dotsTex;
        }

        // Une ligne de texte au-dessus des tickets.
        void RenderTop()
        {
            UIKit.Clear(top);
            if (s.Phase == Phase.End) return;
            UIKit.LabelAt(top, "Cartes : " + s.Hand.Count + "        Pioche : " + s.Draw.Count + "        Défausse : " + s.Discard.Count,
                Hand, 30, Ink, 0, 0, 450, 36, TextAnchor.MiddleLeft, FontStyle.Bold);
            var line = UIKit.Rect(top, "Trait", new Color(Ink.r, Ink.g, Ink.b, 0.35f));
            UIKit.Place(line.rectTransform, 0, 36, 450, 2);
        }

        // ---------------------------------------------------------------- le guichet, la file, le banc

        void RenderRoom()
        {
            UIKit.Clear(room);
            TrackCounter();
            RenderLetter();
            if (s.Phase == Phase.End) return;
            var front = WaitingRoom.Counter(s);
            var queue = s.Waiting.Where(t => !t.OnBench).ToList();
            if (front != null) { queue.Remove(front); queue.Insert(0, front); }

            // la file : la première personne est celle de la bulle, les suivantes derrière elle
            float[] cx = { 680, 812, 905 }, sc = { 0.56f, 0.45f, 0.4f };
            int n = Mathf.Min(cx.Length, queue.Count);
            for (int i = n - 1; i >= 0; i--) Person(queue[i], cx[i], sc[i], i == 0);
            if (queue.Count > n)
                UIKit.LabelAt(room, "+" + (queue.Count - n), Hand, 32, Ink, 930, 640, 60, 40, TextAnchor.MiddleCenter, FontStyle.Bold);

            if (front != null) Guichet(front);
            else if (s.Phase == Phase.Day)
                UIKit.LabelAt(room, "Personne au guichet : tout le monde est servi.", Hand, 28, Ink, BubbleX, 700, BubbleW, 120, TextAnchor.MiddleCenter);

            RenderBench();
        }

        void Person(Traveler t, float cx, float scale, bool atCounter)
        {
            var a = Face(t);
            float w = a != null ? a.Src.width * scale : 150 * scale / 0.56f, h = a != null ? a.Src.height * scale : 260 * scale / 0.56f;
            var rt = PlaceC(UIKit.Node(t.Who, room), cx - w / 2, 894 - h, w, h);
            var img = MelissaArt.Image(rt, a, 0, 0, w, h, "Dessin");
            UIKit.Stretch(img.rectTransform);
            img.raycastTarget = true;
            if (selPax == t) UIKit.Place(UIKit.Rect(rt, "Choisi", th.Hi).rectTransform, 0, h - 8, w, 8);

            var hv = Hover.On(rt);
            hv.scale = 1.04f;
            if (!atCounter) hv.tip = Tip(rt, t.Who + " · " + s.Era.NomVille(t.Ville) + " · " + s.Era.Deadline(t.Delai) + (t.NightsOnBench > 0 ? " · depuis hier" : ""),
                w / 2, -8, t.Family ? EraTheme.Family(t.Cas.fil) : Ink).gameObject;
            Draggable(rt, t);
        }

        // Les couleurs de l'information (23 nov.) : bleu = où, rouge = quand. Le reste est à l'encre.
        static readonly Color CityMark = EraTheme.Hex("#A0C3CE"), CityRing = EraTheme.Hex("#3C7FC8"), DueRed = EraTheme.Hex("#A8322D");
        static readonly Color LetterPaper = EraTheme.Hex("#FAF0DC"), SlipPaper = EraTheme.Hex("#FAF7EF"), LetterInk = EraTheme.Hex("#5A3A14");

        Font Serif => FontLib.Get(FontLib.IMFell);

        // ---- la lettre : elle s'ouvre seule la première fois qu'un voyageur arrive au guichet ; un clic n'importe où la replie
        // en enveloppe, posée sur le coin du bordereau ; un clic sur l'enveloppe la rouvre.
        bool letterOpen;
        Traveler lastFront;
        readonly HashSet<Traveler> lettersRead = new HashSet<Traveler>();
        GameObject envelope;

        void TrackCounter()
        {
            var f = s != null && s.Phase == Phase.Day ? WaitingRoom.Counter(s) : null;
            if (f == lastFront) return;
            lastFront = f;
            letterOpen = f != null && lettersRead.Add(f);
        }

        public bool LetterOpen => letterOpen;

        // Appelé à chaque pression de la souris (GameController) : la lettre ouverte se replie, et le clic sert quand même
        // à ce qu'il y a dessous (prendre un ticket, un voyageur…).
        public void PointerPressed()
        {
            if (letterOpen) CloseLetter();
        }

        void CloseLetter()
        {
            if (!letterOpen) return;
            letterOpen = false;
            RectTransform node = letterLayer != null && letterLayer.childCount > 0 ? (RectTransform)letterLayer.GetChild(0) : null;
            if (envelope != null) envelope.SetActive(true);
            if (node == null) return;
            node.SetParent(dragLayer, true);
            node.gameObject.AddComponent<FoldAway>().target = envelope != null ? envelope.transform.position : node.position;
        }

        void OpenLetter()
        {
            if (!Playing || WaitingRoom.Counter(s) == null) return;
            letterOpen = true;
            if (envelope != null) envelope.SetActive(false);
            RenderLetter();
        }

        // Une feuille crème, un peu penchée, par-dessus la carte : le nom (et le métier s'il est écrit), une croix, le texte en grand.
        void RenderLetter()
        {
            if (letterLayer == null) return;
            UIKit.Clear(letterLayer);
            var t = s != null ? WaitingRoom.Counter(s) : null;
            if (!letterOpen || t == null || s.Phase != Phase.Day) return;

            const float w = 720, pad = 30;
            var text = UIKit.Label(letterLayer, t.Cas.replique ?? "", Serif, 30, Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.05f);
            float th2 = 0;
            for (int size = 30; size >= 18; size -= 2)
            {
                text.fontSize = size;
                th2 = UIKit.FitHeight(text, w - 2 * pad);
                if (th2 <= 380) break;
            }
            float h = 22 + 26 + 16 + th2 + 30;

            var root = UIKit.Node("Lettre de " + t.Who, letterLayer);
            root.anchorMin = root.anchorMax = new Vector2(0, 1);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(w, h);
            root.anchoredPosition = new Vector2(MapX + MapW / 2, -(MapY + 40 + h / 2));
            root.localEulerAngles = new Vector3(0, 0, 1.5f);
            var shadow = UIKit.Rect(root, "Ombre", new Color(0, 0, 0, 0.18f));
            UIKit.Stretch(shadow.rectTransform, 6, 8, -6, -8);
            UIKit.Stretch(UIKit.Rect(root, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(root, "Papier", LetterPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            string who = t.Who + (string.IsNullOrEmpty(t.Cas.metier) ? "" : ", " + t.Cas.metier);
            UIKit.LabelAt(root, who, Ui, 18, LetterInk, pad, 22, w - 2 * pad - 40, 26, TextAnchor.MiddleLeft);
            text.transform.SetParent(root, false);
            UIKit.Place(text.rectTransform, pad, 22 + 26 + 16, w - 2 * pad, th2);

            var cross = UIKit.Place(UIKit.Node("Fermer la lettre", root), w - 52, 14, 36, 36);
            UIKit.Stretch(UIKit.Rect(cross, "Zone", Color.clear, true).rectTransform);
            UIKit.Stretch(UIKit.Label(cross, "×", Ui, 30, LetterInk, TextAnchor.MiddleCenter).rectTransform);
            cross.gameObject.AddComponent<TitleHover>().click = CloseLetter;
        }

        // ---- le bordereau (à la place de la bulle, même position) : en-tête, Pour / Avant / Places, le prix au tampon rouge
        void Guichet(Traveler t)
        {
            var box = UIKit.Place(UIKit.Node("Bordereau", room), BubbleX, BubbleY, BubbleW, BubbleH);
            UIKit.Stretch(UIKit.Rect(box, "Bord", Ink, true).rectTransform);
            var paper = s.Era.id == "1840" ? SlipPaper : Color.white;
            if (selPax == t) paper = Color.Lerp(paper, th.Hi, 0.18f);
            UIKit.Stretch(UIKit.Rect(box, "Papier", paper).rectTransform, 3, 3, 3, 3);

            const float x0 = 16, lw = BubbleW - 32;
            var fam = t.Family ? EraTheme.Family(t.Cas.fil) : EraTheme.Hex("#333333");
            var head = UIKit.LabelAt(box, "BORDEREAU N° " + SlipNumber(t) + " · " + t.Who, Ui, 14, fam, x0, 10, lw, 24, TextAnchor.MiddleLeft);
            // sur une ligne : le texte rapetisse pour les noms longs (« Maître Armand Van Damme »)
            head.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (head.fontSize > 9 && UIKit.FitWidth(head) > lw) head.fontSize--;
            UIKit.Place(UIKit.Rect(box, "Trait", Ink).rectTransform, x0, 36, lw, 2);

            var lines = UIKit.Shape(box, "Pointillés", 0, 0, BubbleW, BubbleH, new Rect(0, 0, BubbleW, BubbleH));
            string city = s.Era.NomVille(t.Ville);
            string[] labels = { "Pour", "Avant", "Places" };
            string[] values = { city, DayAndDate(t.Delai), t.Places.ToString() };
            for (int i = 0; i < 3; i++)
            {
                float y = 44 + i * 38;
                UIKit.LabelAt(box, labels[i], Ui, 14, EraTheme.Hex("#333333"), x0, y, 70, 32, TextAnchor.MiddleLeft);
                var v = UIKit.LabelAt(box, values[i], Serif, 23, Ink, x0 + 60, y, lw - 60, 32, TextAnchor.MiddleRight);
                v.resizeTextForBestFit = true; v.resizeTextMinSize = 14; v.resizeTextMaxSize = 23;
                if (i == 0)
                {
                    // la ville surlignée en bleu clair
                    v.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float vw = Mathf.Min(lw - 60, UIKit.FitWidth(v)) + 10;
                    var mark = UIKit.Rect(box, "Surligné", CityMark);
                    UIKit.Place(mark.rectTransform, x0 + lw - vw + 4, y + 3, vw, 27);
                    mark.transform.SetSiblingIndex(v.transform.GetSiblingIndex());
                }
                lines.Polyline(new[] { new Vector2(x0, y + 35), new Vector2(x0 + lw, y + 35) }, 1.2f, EraTheme.Hex("#555555"), 2, 2.5f);
            }

            // le prix : un tampon rond rouge, un peu penché, le billet et le bonus en petit dessous
            var stamp = UIKit.Node("Tampon du prix", box);
            stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(70, 70);
            stamp.anchoredPosition = new Vector2(BubbleW - 54, -(BubbleH - 50));
            stamp.localEulerAngles = new Vector3(0, 0, 8);
            var ring = UIKit.Stretch(UIKit.Node("Cercle", stamp)).gameObject.AddComponent<ShapeGraphic>();
            ring.viewBox = new Rect(0, 0, 70, 70);
            ring.Ring(new Vector2(35, 35), 32, DueRed, 2.5f);
            UIKit.LabelAt(stamp, t.Cas.billet + " F", Serif, 24, DueRed, 0, t.Prime > 0 ? 10 : 18, 70, 30, TextAnchor.MiddleCenter);
            if (t.Prime > 0) UIKit.LabelAt(stamp, "+" + t.Prime, Serif, 16, DueRed, 0, 38, 70, 20, TextAnchor.MiddleCenter);

            if (t.NightsOnBench > 0) DepuisHier(box, x0, BubbleH - 32);
            Draggable(box, t);

            // l'enveloppe, sur le coin en haut à droite (cachée tant que la lettre est ouverte)
            var env = UIKit.Node("Enveloppe", box);
            env.anchorMin = env.anchorMax = new Vector2(0, 1);
            env.pivot = new Vector2(0.5f, 0.5f);
            env.sizeDelta = new Vector2(52, 36);
            env.anchoredPosition = new Vector2(BubbleW - 14, -2);
            env.localEulerAngles = new Vector3(0, 0, 12);
            UIKit.Stretch(UIKit.Rect(env, "Zone", Color.clear, true).rectTransform);
            var eg = UIKit.Stretch(UIKit.Node("Dessin", env)).gameObject.AddComponent<ShapeGraphic>();
            eg.viewBox = new Rect(0, 0, 52, 36);
            eg.Box(2, 2, 48, 32, LetterPaper, Ink, 2.5f);
            eg.Polyline(new[] { new Vector2(3, 4), new Vector2(26, 21), new Vector2(49, 4) }, 2.5f, Ink);
            var ev = env.gameObject.AddComponent<TitleHover>();
            ev.enter = () => env.localScale = Vector3.one * 1.12f;
            ev.exit = () => env.localScale = Vector3.one;
            ev.click = OpenLetter;
            envelope = env.gameObject;
            envelope.SetActive(!letterOpen);

            CounterButtons(t);
        }

        // « 014 » pour le dossier D14 du GDD ; sinon le numéro du voyageur.
        static string SlipNumber(Traveler t)
        {
            var digits = new string((t.Cas.id ?? "").Where(char.IsDigit).ToArray());
            int n = digits.Length > 0 ? int.Parse(digits) : t.Uid;
            return n.ToString("000");
        }

        // « mardi 3 » : le jour et son numéro, à l'encre.
        string DayAndDate(int day)
        {
            var parts = s.Era.Date(day).Split(' ');
            return parts.Length >= 2 ? parts[0] + " " + parts[1] : s.Era.Weekday(day);
        }

        void CounterButtons(Traveler t)
        {
            // Flèche et X, posés sur la première personne de la file. Le X (« Revenez demain ») ne veut pas dire « refuser » :
            // le bouton Refuser a été retiré (23 nov.) ; ceux qui attendent encore le dernier soir sont refusés.
            bool canWait = s.Waiting.Count(o => !o.OnBench) > 1;
            IconButton("Attendez un peu", 636, 826, 0, MelissaArt.Get("attendezupeu"), null, canWait,
                () => { if (Playing) Apply(WaitingRoom.Wait(s, t)); });
            IconButton("Revenez demain", 696, 826, 1, MelissaArt.Get("revenirdemain"),
                s.LastTurn ? "Dernier jour : ce soir, refusé(e)" : "Revenez " + WaitingRoom.ComeBack(s) + " (−" + s.P.pertePrimeBanc + " F par nuit)",
                WaitingRoom.CanBench(s, t, out _), () => { if (Playing) Apply(WaitingRoom.ToBench(s, t)); });
        }

        // icon : 0 = flèche (attendre), 1 = X (revenez demain), 2 = sens interdit (refuser).
        // Étiquette au survol : le dessin de Melissa, sinon le texte donné.
        void IconButton(string label, float x, float y, int icon, Art pill, string tipText, bool enabled, Action onClick)
        {
            var rt = PlaceC(UIKit.Node(label, room), x, y, 50, 50);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Stretch(UIKit.Node("Icône", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, 50, 50);
            if (icon == 2)
            {
                g.Disc(new Vector2(25, 25), 22, EraTheme.Hex("#FD979A"), Ink, 3);
                g.Box(13, 21, 24, 8, Color.white, Ink, 2.5f);
            }
            else g.Disc(new Vector2(25, 25), 22, Color.white, Ink, 3);
            if (icon == 1)
            {
                g.Line(new Vector2(17, 17), new Vector2(33, 33), 3.5f, Ink);
                g.Line(new Vector2(33, 17), new Vector2(17, 33), 3.5f, Ink);
            }
            else if (icon == 0)
            {
                g.Path("M34 31 C34 24 29 20 22 20 L16 20", Color.clear, Ink, 3.5f);
                g.Polyline(new[] { new Vector2(20, 14), new Vector2(14, 20), new Vector2(20, 26) }, 3.5f, Ink);
            }
            var hv = Hover.On(rt);
            hv.scale = 1.12f;
            // l'étiquette au survol est importante pour éviter la confusion
            GameObject tipGo;
            if (tipText != null) tipGo = Tip(rt, tipText, 25, -6, Ink).gameObject;
            else
            {
                float ph = 32, pw = pill != null ? pill.Src.width * ph / pill.Src.height : 180;
                var tip = MelissaArt.Image(rt, pill, (50 - pw) / 2, -ph - 8, pw, ph, "Étiquette");
                Hover.AboveAll(tip.gameObject);
                tip.gameObject.SetActive(false);
                tipGo = tip.gameObject;
            }
            hv.tip = tipGo;
            if (enabled) hv.onClick = onClick;
            else rt.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
        }

        // Le banc des « Revenez demain » n'a pas encore de dessin : place prévue entre les personnages et le café.
        void RenderBench()
        {
            // un peu au-dessus et à gauche du dernier ticket ; on ne le voit que si quelqu'un est assis dessus (on l'y envoie avec le X)
            const float BenchY = 600;
            var benched = s.Bench.ToList();
            if (benched.Count == 0) return;
            var bench = UIKit.Place(UIKit.Node("Banc", room), 976, BenchY, 156, 104);
            UIKit.Stretch(UIKit.Rect(bench, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Shape(bench, "Dessin provisoire", 0, 30, 156, 74, new Rect(0, 0, 156, 74));
            g.Box(2, 46, 152, 8, Color.white, Ink, 2.5f);
            g.Line(new Vector2(14, 54), new Vector2(14, 74), 3, Ink);
            g.Line(new Vector2(142, 54), new Vector2(142, 74), 3, Ink);
            var hv = Hover.On(bench);
            hv.tip = Tip(bench, "Le banc · retour " + WaitingRoom.ComeBack(s) + " · −" + s.P.pertePrimeBanc + " F par nuit · " + benched.Count, 78, -6, Ink).gameObject;

            for (int i = 0; i < benched.Count; i++)
            {
                var t = benched[i];
                var a = Face(t);
                float step = benched.Count <= 4 ? 34 : 136f / benched.Count;
                float h = a != null ? a.Src.height * 0.2f : 90, w = a != null ? a.Src.width * 0.2f : 50;
                var rt = PlaceC(UIKit.Node(t.Who, room), 1000 + i * step - w / 2, BenchY + 76 - h, w, h);
                var img = MelissaArt.Image(rt, a, 0, 0, w, h, "Dessin");
                UIKit.Stretch(img.rectTransform);
                img.raycastTarget = true;
                var ph = Hover.On(rt);
                ph.scale = 1.1f;
                ph.toFront = true;
                ph.tip = Tip(rt, t.Who + " · " + s.Era.NomVille(t.Ville) + " · " + s.Era.Deadline(t.Delai) + " · bonus " + t.Prime + " F · clic : revient dans la file",
                    w / 2, -6, t.Family ? EraTheme.Family(t.Cas.fil) : Ink).gameObject;
                Draggable(rt, t);
                Pointer.On(rt.gameObject).Click = _ => { if (Playing) Apply(WaitingRoom.FromBench(s, t)); };
            }
        }

        // Les dessins des voyageurs (12 visages de Melissa) : choisi à l'arrivée selon le type du cas (femme, homme, fille,
        // garçon), jamais deux fois le même dans la salle et sur les trajets du jour (GameState.AssignFace).
        Art Face(Traveler t) => MelissaArt.Get("perso/" + s.AssignFace(t) + th.Portraits);

        void DepuisHier(Transform parent, float x, float y)
        {
            var tag = UIKit.MakeBox(parent, "Depuis hier", x, y, 78, 18, th.Bad, th.Bad, 0, 0, th.Ink);
            UIKit.Stretch(UIKit.Label(tag.Content, "Depuis hier", Ui, 11, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
        }

        // On glisse n'importe qui sur un trajet, depuis le guichet, la file ou le banc.
        void Draggable(RectTransform rt, Traveler t)
        {
            var p = Pointer.On(rt.gameObject);
            p.Click = _ => ClickPerson(t);
            p.Begin = e =>
            {
                if (!Playing) return;
                selCard = null; selPax = null; hold.Card = null;
                hold.Pax = t;
                dragSource = Dim(rt.gameObject);
                ghost = PaxGhost(t);
                MoveGhost(e);
                RenderMap();
            };
            p.Move = e =>
            {
                if (hold.Pax != t) return;
                MoveGhost(e);
                Route hr = null;
                if (map.ToSvg(e.position, out var q)) hr = MapView.NearestRoute(s, t, q, 40);
                if (hr != hold.HoverRoute) { hold.HoverRoute = hr; RenderMap(); }
            };
            // on ne glisse que vers un trajet : le banc, c'est le bouton « Revenez demain »
            p.End = e =>
            {
                if (hold.Pax != t) return;
                var r = hold.HoverRoute;
                EndDrag();
                if (r != null) Apply(RouteBuilder.Board(s, t, r));
                else RenderAll();
            };
        }

        public void ClickPerson(Traveler t)
        {
            if (!Playing) return;
            selCard = null; hold.Card = null;
            if (armed != null) { var a = armed; armed = null; Apply(DayFlow.PlayAction(s, a, t)); return; }
            WaitingRoom.Call(s, t); // une personne de la file cliquée passe au guichet
            selPax = selPax == t ? null : t;
            if (selPax != null) Say(t.Who + " : " + s.Era.NomVille(t.Ville) + " " + s.Era.Deadline(t.Delai) + ". Clique une place libre (un rond) sur un trajet qui passe par là.");
            else Say(null);
            RenderAll();
        }

        // Clic sur un rond de place : une place libre fait monter la personne choisie (ou celle du guichet) ; une place prise la fait descendre.
        public void ClickSeat(Route r, Traveler seated)
        {
            if (!Playing) return;
            if (seated != null) { Apply(RouteBuilder.Unboard(s, r, seated)); return; }
            // un trajet de correspondance ne prend que ceux qui attendent dans sa ville de départ
            var t = !r.FromBrussels ? RouteBuilder.WaitingAt(s, r.Start).FirstOrDefault() : selPax ?? WaitingRoom.Counter(s);
            if (t == null && !r.FromBrussels) { Say("Personne n’attend de correspondance à " + s.Era.NomVille(r.Start) + ".", true); RenderMsg(); return; }
            if (t == null) { Say("Personne n’attend au guichet.", true); RenderMsg(); return; }
            selPax = null;
            Apply(RouteBuilder.Board(s, t, r));
        }

        public void ClickBench()
        {
            if (!Playing || selPax == null) return;
            var t = selPax;
            selPax = null;
            Apply(WaitingRoom.ToBench(s, t));
        }

        RectTransform PaxGhost(Traveler t)
        {
            var box = UIKit.MakeBox(dragLayer, "Tenu", 0, 0, 10, 36, Color.white, th.Hi, 3, 4, th.Ink);
            var text = t.Who + " → " + s.Era.NomVille(t.Ville);
            var tx = UIKit.Label(box.Content, text, Hand, 24, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            tx.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(tx.rectTransform);
            box.Root.sizeDelta = new Vector2(UIKit.FitWidth(tx) + 28, 36);
            return Float(box.Root);
        }

        // ---------------------------------------------------------------- la main : les tickets

        void RenderHand()
        {
            UIKit.Clear(hand);
            if (s.Phase == Phase.End) return;
            int n = s.Hand.Count;
            // 4 tickets tiennent en entier ; au-delà, ils rétrécissent pour rester empilés sans se chevaucher
            float gap = TicketStep - TicketH;
            float k = n <= 4 ? 1f : Mathf.Min(1f, (HandBottom - HandY - gap * (n - 1)) / (n * TicketH));
            float th2 = TicketH * k, cx = HandX + TicketW / 2;
            for (int i = 0; i < n; i++)
            {
                var c = s.Hand[i];
                bool used = s.CardUsed(c), sel = selCard == c || armed == c;
                bool poor = c.Playable && !used && s.FreeMoney < c.Cost;
                float cy = HandY + i * (th2 + gap) + th2 / 2;
                var rt = Ticket(hand, c, cx - TicketW / 2, cy - TicketH / 2, TicketW, TicketH, used || poor, used ? "sur un trajet" : poor ? "pas assez d’argent" : null);
                rt.localScale = Vector3.one * k;
                if (sel)
                {
                    var o = UIKit.Rect(rt, "Choisie", th.Hi);
                    UIKit.Stretch(o.rectTransform, -6, -6, -6, -6);
                    o.transform.SetAsFirstSibling();
                }
                // survol : le ticket avance de 14 px vers la carte, grossit de 5 %, prend une ombre, passe devant les autres
                var hv = Hover.On(rt);
                hv.offset = new Vector2(-14, 0);
                hv.scale = 1.05f;
                hv.toFront = true;
                hv.shadow = rt.Find("Ombre")?.GetComponent<Graphic>();

                var p = Pointer.On(rt.gameObject);
                var card = c;
                p.Click = _ => ClickCard(card);
                if (c.Kind == CardKind.Transport && !used)
                {
                    p.Begin = e =>
                    {
                        if (!Playing) return;
                        selPax = null; selCard = null;
                        hold.Card = card;
                        hv.hold = true;
                        dragSource = Dim(rt.gameObject);
                        ghost = Float(Ticket(dragLayer, card, 0, 0, TicketW, TicketH, false, null));
                        ghost.localScale = Vector3.one * 0.55f;
                        ghost.localRotation = Quaternion.Euler(0, 0, 4);
                        MoveGhost(e);
                        Say(null);
                        RenderMap();
                    };
                    p.Move = e =>
                    {
                        if (hold.Card != card) return;
                        MoveGhost(e);
                        string he = null;
                        if (map.ToSvg(e.position, out var q)) he = MapView.NearestEdge(s, card, q, float.MaxValue)?.cle;
                        if (he != hold.HoverEdge) { hold.HoverEdge = he; RenderMap(); }
                    };
                    p.End = e =>
                    {
                        if (hold.Card != card) return;
                        var edge = hold.HoverEdge != null ? s.Era.Troncon(hold.HoverEdge) : null;
                        EndDrag();
                        if (edge != null) Apply(RouteBuilder.PlaceAndBoard(s, card, edge));
                        else { Say(MapView.NearestEdge(s, card, Vector2.zero, float.MaxValue) == null ? WhyNowhere(card) : "Lâche le ticket sur la carte, près d’un tronçon en surbrillance.", true); RenderAll(); }
                    };
                }
            }
            if (n == 0) UIKit.LabelAt(hand, "Ta main est vide.", Hand, 30, th.Muted, HandX, HandY + 60, TicketW, 40);
        }

        // Dessins des tickets de Melissa, par nom de transport.
        static readonly Dictionary<string, string> TicketFiles = new Dictionary<string, string>
        {
            ["Diligence"] = "diligence", ["Cavalier"] = "cvalier", ["Messager"] = "messager", ["Malle-poste"] = "malleposte",
            ["Voilier"] = "voilier", ["Bateau à vapeur"] = "bateauvapeur", ["Train à vapeur"] = "trainvapeur"
        };

        Dictionary<string, Art> ticketArt;

        Art TicketArt(Card c)
        {
            if (c.Kind != CardKind.Transport || !TicketFiles.TryGetValue(c.Name, out var file)) return null;
            if (ticketArt == null) ticketArt = MelissaArt.All("ticket_vehicule");
            return ticketArt.TryGetValue(file, out var a) ? a : null;
        }

        // Un ticket (446 x 168) : le dessin de Melissa, ses caractéristiques dans la case de gauche.
        // Sans dessin (actions, Suie, messager), un ticket dessiné en code. Centré, pour grossir sur place.
        RectTransform Ticket(Transform parent, Card c, float x, float y, float w, float h, bool dim, string tag)
        {
            var rt = PlaceC(UIKit.Node("Carte " + c.Name, parent), x, y, w, h);
            var art = TicketArt(c);
            Rect info; // case de gauche, en repère du ticket
            if (art != null)
            {
                var shadow = MelissaArt.Image(rt, art, 0, 0, w, h, "Ombre");
                UIKit.Stretch(shadow.rectTransform, -6, 8, 6, -8);
                shadow.color = Color.clear;
                var img = MelissaArt.Image(rt, art, 0, 0, w, h, c.Name);
                UIKit.Stretch(img.rectTransform);
                img.raycastTarget = true;
                var p0 = MelissaArt.Map(art, new Vector2(256, 302), 0, 0, w, h);
                var p1 = MelissaArt.Map(art, new Vector2(686, 786), 0, 0, w, h);
                info = new Rect(p0.x, p0.y, p1.x - p0.x, p1.y - p0.y);
            }
            else
            {
                Color fill = c.Kind == CardKind.Suie ? EraTheme.Hex("#8A8A8A") : c.Kind == CardKind.Action ? EraTheme.Hex("#F5E09A") : Color.white;
                var shadow = UIKit.Rect(rt, "Ombre", Color.clear);
                UIKit.Stretch(shadow.rectTransform, -6, 8, 6, -8);
                var hit = UIKit.Rect(rt, "Zone", Color.clear, true);
                UIKit.Stretch(hit.rectTransform);
                var g = UIKit.Stretch(UIKit.Node("Ticket dessiné", rt)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, w, h);
                RoundBox(g, 4, 4, w - 8, h - 8, 12, fill, 3);
                RoundBox(g, 16, 16, 128, h - 32, 6, Color.white, 2);
                info = new Rect(16, 16, 128, h - 32);
                var ink = c.Kind == CardKind.Suie ? Color.white : Ink;
                string text = c.Kind == CardKind.Suie ? "Injouable. Elle prend une place dans ta main."
                    : c.Kind == CardKind.Action ? c.A.texte : TypeNames.Nom(c.T.type) + " · le dessin arrive.";
                UIKit.LabelAt(rt, c.Name, Hand, 38, ink, 160, 14, w - 176, 46, TextAnchor.MiddleLeft, FontStyle.Bold);
                var tx = UIKit.LabelAt(rt, text, Hand, 24, ink, 160, 60, w - 176, h - 74);
                tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 14; tx.resizeTextMaxSize = 24;
            }

            // caractéristiques
            string stats = c.Kind == CardKind.Transport
                ? c.Name + (c.Mods.Count > 0 ? " " + new string('*', c.Mods.Count) : "") + "\n" + c.Cost + " F · " + RouteBuilder.Places(c.Seats) + "\nvitesse " + c.Speed + "\n" + (c.Smoke > 0 ? "fume " + c.Smoke : "propre")
                : c.Kind == CardKind.Action ? "Action\n" + c.Cost + " F" : "Suie";
            var st = UIKit.LabelAt(rt, stats, Hand, 22, Ink, info.x + 6, info.y + 4, info.width - 12, info.height - 8, TextAnchor.MiddleCenter, FontStyle.Bold);
            st.lineSpacing = 0.9f;
            st.resizeTextForBestFit = true; st.resizeTextMinSize = 12; st.resizeTextMaxSize = 22;
            st.verticalOverflow = VerticalWrapMode.Truncate;

            if (tag != null)
            {
                var tg = UIKit.MakeBox(rt, "Repère", w - 190, h - 36, 170, 26, th.Hi, th.Ink, 2, 0, th.Ink);
                UIKit.Stretch(UIKit.Label(tg.Content, tag, Ui, 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            }
            if (dim) rt.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
            return rt;
        }

        // Pourquoi la carte ne va nulle part : on donne la raison du premier tronçon de son type.
        string WhyNowhere(Card c)
        {
            var e = s.Era.troncons.FirstOrDefault(x => x.type == c.T.type && x.Touche("bru")) ?? s.Era.troncons.FirstOrDefault(x => x.type == c.T.type);
            if (e == null) return "Aucun tronçon pour " + c.Name + " sur cette carte.";
            var f = RouteBuilder.Check(s, c, e);
            return f.Ok ? "Lâche le ticket près d’un tronçon en surbrillance." : f.Why;
        }

        public void ClickCard(Card c)
        {
            if (!Playing) return;
            selPax = null;
            switch (c.Kind)
            {
                case CardKind.Transport:
                    if (s.CardUsed(c)) { Say("Ce ticket est déjà sur un trajet. Clique son étiquette sur la carte pour le retirer.", true); break; }
                    selCard = selCard == c ? null : c;
                    hold.Card = selCard;
                    if (selCard != null) Say(c.Name + " : clique un tronçon en surbrillance" + (MapView.NearestEdge(s, c, Vector2.zero, float.MaxValue) == null ? ". " + WhyNowhere(c) : "."), MapView.NearestEdge(s, c, Vector2.zero, float.MaxValue) == null);
                    else Say(null);
                    break;
                case CardKind.Action:
                    selCard = null; hold.Card = null;
                    if (DayFlow.NeedsTarget(c))
                    {
                        armed = armed == c ? null : c;
                        if (armed != null && s.FreeMoney < c.Cost) { armed = null; Say("Pas assez d’argent pour " + c.Name + " (" + c.Cost + " F).", true); }
                        else Say(armed != null ? c.Name + " : clique la personne qui peut arriver un jour plus tard (dans la salle ou au guichet)." : null);
                        break;
                    }
                    armed = null;
                    Apply(DayFlow.PlayAction(s, c));
                    return;
                case CardKind.Suie:
                    Say("Une Suie ne se joue pas : elle prend une place dans ta main.", true);
                    break;
                default:
                    Say("La Prime t’a rapporté " + s.P.primePiochee + " F quand tu l’as piochée. Elle ne se joue pas.");
                    break;
            }
            RenderAll();
        }

        void OnMapClick(PointerEventData e)
        {
            if (map.ToSvg(e.position, out var q)) ClickMapAt(q);
        }

        // Clic sur la carte, en coordonnées du plateau (838 x 488).
        public void ClickMapAt(Vector2 q)
        {
            if (!Playing) return;
            if (selCard != null)
            {
                var edge = MapView.NearestEdge(s, selCard, q, 40);
                if (edge == null) { Say("Clique plus près d’un tronçon en surbrillance.", true); RenderMsg(); return; }
                var c = selCard;
                selCard = null; hold.Card = null;
                Apply(RouteBuilder.PlaceAndBoard(s, c, edge));
            }
            else if (selPax != null)
            {
                var r = MapView.NearestRoute(s, null, q, 40);
                if (r == null) { Say("Clique un trajet posé (en couleur) qui passe par " + s.Era.NomVille(selPax.Ville) + ".", true); RenderMsg(); return; }
                var t = selPax;
                selPax = null;
                Apply(RouteBuilder.Board(s, t, r));
            }
        }

        // ---------------------------------------------------------------- panneau, café, défausse

        // Panneau en bas à gauche : époque, date, jour 1 sur 6, caisse.
        void RenderCash()
        {
            UIKit.Clear(cash);
            if (s.Phase == Phase.End) return;
            var a = MelissaArt.Get("panneauG");
            var img = MelissaArt.Image(cash, a, 0, 0, PanelW, PanelH, "Panneau");
            if (a == null) img.color = EraTheme.Hex("#85B9D0");
            PanelText(a, "Le bureau carbone\n" + s.Era.id, 24, Color.white, new Rect(24, 744, 332, 78), 0.85f);
            PanelText(a, "Caisse : " + s.Money + " F", 30, Ink, new Rect(24, 995, 332, 66), 1f);

            // le calendrier (23 nov.), à la place de la date, de « Jour 1 sur 9 » et des ronds
            Rect cr;
            if (a != null)
            {
                var p0 = MelissaArt.Map(a, new Vector2(30, 826), 0, 0, PanelW, PanelH);
                var p1 = MelissaArt.Map(a, new Vector2(350, 990), 0, 0, PanelW, PanelH);
                cr = new Rect(p0.x, p0.y, p1.x - p0.x, p1.y - p0.y);
            }
            else cr = new Rect(12, 58, PanelW - 24, 116);
            Calendar(cr);

            // sous le panneau : ce qui partira ce soir, la Suie
            int planned = s.PlannedCost;
            UIKit.LabelAt(cash, (planned > 0 ? "Ce soir : −" + planned + " F (libre : " + s.FreeMoney + " F)" : "Rien de prévu ce soir") + " · Suie : " + s.SuieCount,
                Hand, 22, planned > 0 ? th.Hi : th.Muted, 0, PanelH + 2, 300, 30, TextAnchor.MiddleLeft, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // Le mois en lignes de semaine (L à D). Jours de guichet en noir, les autres en gris ; aujourd'hui entouré ;
        // l'échéance du voyageur au guichet barrée d'une croix rouge (elle change avec le voyageur).
        void Calendar(Rect r)
        {
            var cal = UIKit.Place(UIKit.Node("Calendrier", cash), r.x, r.y, r.width, r.height);
            UIKit.Stretch(UIKit.Rect(cal, "Fond", s.Era.id == "1840" ? SlipPaper : Color.white).rectTransform);
            var era = s.Era;
            var front = s.Phase == Phase.Day ? WaitingRoom.Counter(s) : null;
            int due = front != null ? front.Delai : -1;
            int last = s.OpenDays.Count > 0 ? s.OpenDays.Max() : s.Day;
            string[] names = { "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche" };
            int offset = Mathf.Max(0, Array.IndexOf(names, era.Weekday(1).ToLowerInvariant()));
            int cells = Mathf.Min(era.dates.Count, Mathf.Max(last, Mathf.Max(due, s.Day))) + offset;
            int rows = Mathf.Max(1, Mathf.CeilToInt(cells / 7f));

            var first = era.Date(1).Split(' ');
            string month = first.Length >= 4 ? Cap(first[2]) + " " + first[3] : "";
            const float titleH = 16, headH = 12, padX = 3;
            float cw = (r.width - 2 * padX) / 7f, rh = Mathf.Max(10, (r.height - 4 - titleH - headH) / rows);
            UIKit.LabelAt(cal, month, Serif, 15, Ink, 0, 1, r.width, titleH, TextAnchor.MiddleCenter);
            string[] letters = { "L", "M", "M", "J", "V", "S", "D" };
            for (int i = 0; i < 7; i++)
                UIKit.LabelAt(cal, letters[i], Serif, 13, EraTheme.Hex("#555555"), padX + i * cw, titleH, cw, headH, TextAnchor.MiddleCenter);

            var marks = UIKit.Shape(cal, "Marques", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            int size = Mathf.Clamp(Mathf.RoundToInt(rh * 0.75f), 10, 19);
            for (int d = 1; d <= era.dates.Count && d + offset - 1 < rows * 7; d++)
            {
                int cell = d + offset - 1;
                float x = padX + (cell % 7) * cw, y = titleH + headH + (cell / 7) * rh;
                var parts = era.Date(d).Split(' ');
                string num = parts.Length >= 2 ? parts[1] : d.ToString();
                bool open = s.IsOpen(d);
                UIKit.LabelAt(cal, num, Serif, size, open ? Ink : EraTheme.Hex("#A0A0A0"), x, y, cw, rh, TextAnchor.MiddleCenter);
                var c = new Vector2(x + cw / 2, y + rh / 2);
                if (d == s.Day)
                {
                    // aujourd'hui : un ovale à l'encre
                    var ring = new List<Vector2>();
                    for (int k = 0; k < 24; k++) { float an = k * Mathf.PI * 2 / 24; ring.Add(c + new Vector2(Mathf.Cos(an) * cw * 0.48f, Mathf.Sin(an) * rh * 0.46f)); }
                    marks.Polyline(ring, 1.5f, Ink, 0, 0, true);
                }
                if (d == due)
                {
                    float hx = Mathf.Min(cw, rh) * 0.36f;
                    marks.Line(c + new Vector2(-hx, -hx), c + new Vector2(hx, hx), 2.2f, DueRed);
                    marks.Line(c + new Vector2(hx, -hx), c + new Vector2(-hx, hx), 2.2f, DueRed);
                }
            }
            // les marques passent devant les chiffres
            marks.transform.SetAsLastSibling();
        }

        void PanelText(Art a, string text, int size, Color color, Rect src, float spacing)
        {
            var t = UIKit.Label(cash, text, Hand, size, color, TextAnchor.MiddleCenter, FontStyle.Bold, spacing);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = size;
            InArt(t.rectTransform, a, 0, 0, PanelW, PanelH, src);
        }

        void RenderEndTurn()
        {
            UIKit.Clear(endTurn);
            if (s.Phase == Phase.End) return;

            // Café + « Finir la journée » : un seul bouton, l'étiquette sous la tasse, entre les tickets et la défausse ;
            // la tasse penche au survol
            const float ZoneW = 240, ZoneH = 144, CupW = 88, CupH = 104;
            var zone = UIKit.Place(UIKit.Node(s.LastTurn ? "Fin de l’époque" : "Fin de la journée", endTurn), 1196, 752, ZoneW, ZoneH);
            UIKit.Stretch(UIKit.Rect(zone, "Zone", Color.clear, true).rectTransform);
            var cup = UIKit.Shape(zone, "Tasse", 0, 0, CupW, CupH, new Rect(0, 0, 110, 130));
            var crt = cup.rectTransform;
            crt.pivot = new Vector2(0.5f, 0);
            crt.anchoredPosition = new Vector2(ZoneW / 2, -CupH);
            foreach (float x in new[] { 34f, 52f, 70f })
                cup.Path("M" + x + " 62 C" + (x - 8) + " 52 " + (x + 8) + " 44 " + x + " 34 C" + (x - 8) + " 24 " + (x + 6) + " 16 " + x + " 8", Color.clear, Ink, 2.5f);
            cup.Ellipse(new Vector2(84, 92), 12, 14, Color.clear, Ink, 3);
            var body = new[] { new Vector2(16, 70), new Vector2(80, 70), new Vector2(75, 120), new Vector2(21, 120) };
            cup.Polygon(body, Color.white);
            cup.Polyline(body, 3, Ink, 0, 0, true);
            cup.Line(new Vector2(4, 124), new Vector2(100, 124), 3.5f, Ink);
            var pill = MelissaArt.Get("finirlajournée");
            float ph = 31, pw = pill != null ? pill.Src.width * ph / pill.Src.height : 181;
            MelissaArt.Image(zone, pill, (ZoneW - pw) / 2, CupH + 6, pw, ph, "Finir la journée");
            // le survol se fait sur toute la zone, mais c'est la tasse qui penche
            var hv = zone.gameObject.AddComponent<Hover>();
            hv.target = crt;
            hv.basePos = crt.anchoredPosition;
            hv.scale = 1.06f;
            hv.angle = 6f;
            int ready = s.Routes.Count(r => r.Pax.Count > 0), empty = s.Routes.Count(r => r.Pax.Count == 0);
            string sum = ready == 0 ? "Aucun trajet ne partira" : ready + (ready > 1 ? " trajets partiront" : " trajet partira") + " ce soir";
            if (empty > 0) sum += " · " + empty + " vide" + (empty > 1 ? "s" : "") + " : annulé" + (empty > 1 ? "s" : "");
            if (s.Trips.Count > 0) sum += " · en route : " + s.Trips.Count;
            if (s.Transfers.Count > 0) sum += " · en correspondance : " + s.Transfers.Count;
            if (s.LastTurn) sum = "Dernier jour : ceux qui attendent seront refusés · " + sum;
            else if (s.NextOpenDay(s.Day) > s.Day + 1) sum = "Fin de la semaine · " + sum;
            hv.tip = Tip(zone, sum, ZoneW / 2, -4, Ink).gameObject;
            hv.onClick = EndDay;

            // Pile « Défausse » : se soulève au survol, ouvre la fenêtre de la défausse
            var pile = PlaceC(UIKit.Node("Défausse", endTurn), 1470, 770, 118, 118);
            UIKit.Stretch(UIKit.Rect(pile, "Zone", Color.clear, true).rectTransform);
            var under = UIKit.Shape(pile, "Carte du dessous", 12, 2, 96, 92, new Rect(0, 0, 96, 92));
            RoundBox(under, 1.5f, 1.5f, 93, 89, 10, EraTheme.Hex("#F1F1EC"), 3);
            under.rectTransform.localEulerAngles = new Vector3(0, 0, -5f);
            var over = UIKit.Shape(pile, "Carte du dessus", 6, 10, 100, 96, new Rect(0, 0, 100, 96));
            RoundBox(over, 1.5f, 1.5f, 97, 93, 10, Color.white, 3);
            UIKit.LabelAt(pile, "Défausse", Hand, 26, Ink, 6, 18, 100, 32, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.LabelAt(pile, s.Discard.Count.ToString(), Hand, 34, Ink, 6, 50, 100, 42, TextAnchor.MiddleCenter, FontStyle.Bold);
            var ph2 = Hover.On(pile);
            ph2.offset = new Vector2(0, 4);
            ph2.onClick = OpenDiscard;
        }

        // Fenêtre au centre de l'écran avec les cartes de la défausse ; on la ferme avec le X ou en cliquant à côté.
        public void OpenDiscard()
        {
            if (s == null || s.Phase != Phase.Day || hold.Anim >= 0) return;
            CardsWindow("Fenêtre de la défausse", "Défausse", s.Discard.ToList(), "Les cartes jouées les jours précédents. Elles reviennent dans la pioche quand elle est vide.");
        }

        void CardsWindow(string windowName, string title, List<Card> cards, string footer)
        {
            CloseModal();
            int n = cards.Count;
            int cols = n <= 2 ? Mathf.Max(1, n) : Mathf.Min(n, 4);
            float cw = n <= 2 ? 370 : (776 - 24 * (cols - 1)) / (float)cols, ch = cw * TicketH / TicketW;
            int rows = n == 0 ? 0 : (n + cols - 1) / cols;
            float gridH = n == 0 ? 40 : rows * ch + (rows - 1) * 16;
            float dh = Mathf.Min(SH - 40, 24 + 48 + 18 + gridH + 18 + 30 + 24);

            modal = UIKit.Stretch(UIKit.Node(windowName, modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(0.08f, 0.08f, 0.08f, 0.45f), true);
            UIKit.Stretch(veil.rectTransform);
            Hover.On(veil.rectTransform).onClick = CloseModal;
            var box = RoundPanel(modal, title, 380, (SH - dh) / 2, 840, dh, Color.white);
            UIKit.LabelAt(box, title + " · " + n + " carte" + (n > 1 ? "s" : ""), Hand, 40, Ink, 32, 24, 700, 48, TextAnchor.MiddleLeft, FontStyle.Bold);
            var close = PlaceC(UIKit.Node("Fermer", box), 840 - 32 - 44, 26, 44, 44);
            UIKit.Stretch(UIKit.Rect(close, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Stretch(UIKit.Node("Icône", close)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, 50, 50);
            g.Disc(new Vector2(25, 25), 22, Color.white, Ink, 3);
            g.Line(new Vector2(17, 17), new Vector2(33, 33), 3.5f, Ink);
            g.Line(new Vector2(33, 17), new Vector2(17, 33), 3.5f, Ink);
            var ch2 = Hover.On(close);
            ch2.scale = 1.12f;
            ch2.onClick = CloseModal;

            if (n == 0) UIKit.LabelAt(box, "Aucune carte.", Hand, 28, Ink, 32, 90, 776, 40, TextAnchor.MiddleLeft);
            for (int i = 0; i < n; i++)
            {
                var t = Ticket(box, cards[i], 32 + (i % cols) * (cw + 24), 90 + (i / cols) * (ch + 16), TicketW, TicketH, false, null);
                t.localScale = Vector3.one * (cw / TicketW);
                t.anchoredPosition = new Vector2(32 + (i % cols) * (cw + 24) + cw / 2, -(90 + (i / cols) * (ch + 16) + ch / 2));
            }
            UIKit.LabelAt(box, footer,
                Hand, 22, EraTheme.Hex("#555555"), 32, dh - 54, 776, 30, TextAnchor.MiddleLeft);
        }

        // ---------------------------------------------------------------- le billet du soir (maquette D, 24 nov.)

        Texture2D eveningShot;

        // Photo de l'écran de jeu (640 x 360), réduite et adoucie (213 x 120) : agrandie, elle donne le fond flouté de la maquette.
        // Rendue opaque : l'interface laisse de la transparence dans la photo, et l'écran net se verrait au travers.
        void CaptureBackdrop()
        {
            const int bw = 640, bh = 360, k = 3, w = bw / k, h = bh / k;
            var canvas = stage.GetComponentInParent<Canvas>().rootCanvas;
            var rt = new RenderTexture(bw, bh, 24);
            var camGo = new GameObject("Photo du soir");
            var cam = camGo.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = th.Screen;
            var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var big = new Texture2D(bw, bh, TextureFormat.RGB24, false);
            big.ReadPixels(new Rect(0, 0, bw, bh), 0, 0);
            RenderTexture.active = prev;
            canvas.renderMode = mode;
            canvas.worldCamera = null;
            UnityEngine.Object.DestroyImmediate(camGo);
            rt.Release();
            UnityEngine.Object.Destroy(rt);

            // réduction par blocs de 3 x 3, puis un flou 3 x 3
            var src = big.GetPixels32();
            UnityEngine.Object.Destroy(big);
            var small = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int dy = 0; dy < k; dy++)
                        for (int dx = 0; dx < k; dx++) { var p = src[(y * k + dy) * bw + x * k + dx]; r += p.r; g += p.g; b += p.b; }
                    small[y * w + x] = new Color32((byte)(r / (k * k)), (byte)(g / (k * k)), (byte)(b / (k * k)), 255);
                }
            var soft = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = Mathf.Clamp(x + dx, 0, w - 1), yy = Mathf.Clamp(y + dy, 0, h - 1);
                            var p = small[yy * w + xx]; r += p.r; g += p.g; b += p.b; n++;
                        }
                    soft[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            if (eveningShot == null) eveningShot = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Écran de jeu flouté" };
            eveningShot.SetPixels32(soft);
            eveningShot.Apply(false);
        }

        void EveningChoicePanel()
        {
            UIKit.Clear(toastLayer); // la date du matin ne doit pas cacher le titre du soir
            var root = UIKit.Place(UIKit.Node("Choix du soir", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            EveningChoiceView.Build(root, eveningShot, Cap(s.Era.Date(s.Day)) + ", le soir", s.EveningPicks,
                (p, c) => Ticket(p, c, 0, 0, TicketW, TicketH, false, null), s.Deck.Count,
                c => Apply(DayFlow.ChooseEvening(s, c)),
                () => Apply(DayFlow.ChooseEvening(s, null)),
                OpenDeck);
        }

        // Le deck entier, dans la même fenêtre que la défausse.
        public void OpenDeck()
        {
            if (s == null || hold.Anim >= 0) return;
            CardsWindow("Fenêtre du deck", "Ton deck", s.Deck.ToList(), "Toutes tes cartes : pioche, main et défausse.");
        }

        void CloseModal()
        {
            if (modal != null) UnityEngine.Object.Destroy(modal.gameObject);
            modal = null;
        }

        public void EndDay()
        {
            if (!Playing) return;
            selCard = null; selPax = null; hold.Card = null; hold.Pax = null;
            // le choix du soir se fait sur l'écran de jeu flouté : on le photographie avant que la journée se termine
            if (DayFlow.HasCalendar(s) && !s.LastTurn) { RenderAll(); CaptureBackdrop(); }
            DayFlow.Evening(s);
            Say(null);
            RenderAll();
        }

        void SaveBilan()
        {
            if (s.Phase != Phase.End || bilan != null) return;
            bilan = Bilan.From(s);
            bilanPath = bilan.Save();
        }

        public void GoToBed() => ctl.StartCoroutine(Night());

        // ---------------------------------------------------------------- le soir et la fin

        void RenderOverlay()
        {
            UIKit.Clear(overlay);
            if ((s.Phase == Phase.Evening || s.Phase == Phase.Deck) && hold.Anim < 0) Evening();
            else if (s.Phase == Phase.End) End();
            else if (s.Phase == Phase.Day && s.Peek.Count > 0) PeekPanel();
        }

        // Télégraphe : les 2 cartes regardées ; on clique celle qu'on garde, l'autre va à la défausse.
        void PeekPanel()
        {
            var veil = UIKit.Rect(overlay, "Voile", new Color(th.Paper.r, th.Paper.g, th.Paper.b, 0.7f), true);
            UIKit.Stretch(veil.rectTransform);
            var box = UIKit.MakeBox(overlay, "Télégraphe", 300, 200, 680, 300, th.Panel, th.Ink, 3, 8, th.Ink);
            var c = box.Content;
            UIKit.LabelAt(c, "Télégraphe : quelle carte gardes-tu ?", th.TitleFont, 26, th.Ink, 24, 16, 630, 36);
            UIKit.LabelAt(c, "Clique la carte qui va dans ta main. L’autre va à la défausse.", Ui, 14, th.Muted, 24, 54, 630, 22);
            const float k = 0.66f;
            float w = TicketW * k, h = TicketH * k;
            for (int i = 0; i < s.Peek.Count; i++)
            {
                var card = s.Peek[i];
                float x = 24 + i * (w + 24), y = 100;
                var t = Ticket(c, card, x + w / 2 - TicketW / 2, y + h / 2 - TicketH / 2, TicketW, TicketH, false, null);
                t.localScale = Vector3.one * k;
                var hv = Hover.On(t);
                hv.scale = 1.05f;
                hv.onClick = () => Apply(DayFlow.ChoosePeek(s, card));
                UIKit.MakeButton(c, "Garder " + card.Name, x, y + h + 12, w, 36, th, () => Apply(DayFlow.ChoosePeek(s, card)), true, 15, 2);
            }
        }

        static string CardLabel(Card c) => c.Name + (c.Mods.Count > 0 ? " (" + string.Join(", ", c.Mods.Select(Mod.Court)) + ")" : "");

        // Le jeudi : 1. épurer OU améliorer, 2. ajouter une carte parmi 3 (gratuite). Les lignes s'achètent toujours ici.
        void WorkshopPanel(Transform c)
        {
            var w = s.Atelier;
            float y = 206;
            UIKit.LabelAt(c, "1. Épurer ou améliorer (une seule des deux)", th.TitleFont, 20, th.Ink, 24, y, 820, 28);
            y += 34;
            if (w.Choice == null && purging != w)
            {
                UIKit.MakeButton(c, "Épurer : je retire une carte", 24, y, 300, 40, th, () => { purging = w; RenderOverlay(); }, true, 15, 2);
                UIKit.MakeButton(c, "Améliorer : une carte au hasard", 340, y, 300, 40, th, () => Apply(DayFlow.StartUpgrade(s)), true, 15, 2);
                UIKit.LabelAt(c, "Épurer : tu choisis la carte. Améliorer : le sort choisit la carte, tu choisis l’effet.", Ui, 13, th.Muted, 24, y + 48, 820, 20);
            }
            else if (w.Choice == null)
            {
                // la liste du deck : un bouton par carte
                var deck = s.Deck.OrderBy(x => x.Kind).ThenBy(x => x.Name).ToList();
                const int cols = 4;
                for (int i = 0; i < deck.Count; i++)
                {
                    var card = deck[i];
                    UIKit.MakeButton(c, CardLabel(card), 24 + (i % cols) * 206, y + (i / cols) * 34, 198, 30, th, () => { purging = null; Apply(DayFlow.Purge(s, card)); }, true, 13, 2);
                }
                int rows = (deck.Count + cols - 1) / cols;
                UIKit.MakeButton(c, "Annuler", 24, y + rows * 34 + 4, 120, 28, th, () => { purging = null; RenderOverlay(); }, true, 13, 2);
            }
            else if (w.Choice == "ameliorer" && w.Upgrade == null && w.ToUpgrade != null)
            {
                const float k = 0.5f;
                var t = Ticket(c, w.ToUpgrade, 24 + TicketW * k / 2 - TicketW / 2, y + TicketH * k / 2 - TicketH / 2, TicketW, TicketH, false, null);
                t.localScale = Vector3.one * k;
                float bx = 24 + TicketW * k + 20;
                UIKit.LabelAt(c, "Le sort désigne " + CardLabel(w.ToUpgrade) + ". Choisis son amélioration :", Ui, 14, th.Ink, bx, y, 560, 20, TextAnchor.UpperLeft, FontStyle.Bold);
                var choices = w.ToUpgrade.ModChoices;
                for (int i = 0; i < choices.Length; i++)
                {
                    var m = choices[i];
                    UIKit.MakeButton(c, Mod.Nom(m), bx + i * 270, y + 28, 256, 40, th, () => Apply(DayFlow.ApplyUpgrade(s, m)), true, 15, 2);
                }
            }
            else
            {
                string done = w.Removed != null ? w.Removed.Name + " a quitté ton deck."
                    : w.Upgrade != null ? w.ToUpgrade.Name + " : " + Mod.Nom(w.Upgrade) + "."
                    : "Rien à améliorer.";
                UIKit.LabelAt(c, done, Ui, 15, th.Good, 24, y, 820, 24, TextAnchor.UpperLeft, FontStyle.Bold);
            }

            // 2. une carte parmi 3, gratuite
            y = 392;
            UIKit.LabelAt(c, "2. Ajoute une carte à ton deck (gratuite)", th.TitleFont, 20, th.Ink, 24, y, 820, 28);
            y += 34;
            const float pk = 0.42f;
            float pw = TicketW * pk, ph = TicketH * pk;
            for (int i = 0; i < w.Picks.Count; i++)
            {
                var card = w.Picks[i];
                float x = 24 + i * (pw + 24);
                bool taken = w.Added == card, other = w.Added != null && !taken;
                var t = Ticket(c, card, x + pw / 2 - TicketW / 2, y + ph / 2 - TicketH / 2, TicketW, TicketH, other, taken ? "dans ton deck" : (card.T != null ? card.T.rarete : null));
                t.localScale = Vector3.one * pk;
                if (w.Added == null)
                {
                    var hv = Hover.On(t);
                    hv.scale = 1.05f;
                    hv.onClick = () => Apply(DayFlow.Pick(s, card));
                    UIKit.MakeButton(c, "Prendre", x, y + ph + 6, pw, 28, th, () => Apply(DayFlow.Pick(s, card)), true, 13, 2);
                }
            }

            // les lignes à ouvrir (Bruxelles–Liège en 1840), comme avant
            float ux = 24 + 3 * (pw + 24) + 10, uy = y;
            foreach (var e in DayFlow.UpgradesForSale(s))
            {
                var edge = e;
                var ub = UIKit.MakeButton(c, "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " : " + e.amelioration + " F", ux, uy, 180, 34, th, () => Apply(DayFlow.BuyUpgrade(s, edge)), true, 12, 2);
                ub.interactable = s.Money >= e.amelioration;
                uy += 40;
            }
            foreach (var k in s.Upgrades) { var e = s.Era.Troncon(k); UIKit.LabelAt(c, "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " ouverte.", Ui, 12, th.Good, ux, uy, 180, 20, TextAnchor.UpperLeft, FontStyle.Bold); uy += 24; }
            UIKit.LabelAt(c, "Caisse : " + s.Money + " F · deck : " + s.Deck.Count + " cartes", Ui, 14, th.Ink, 24, 556, 600, 22, TextAnchor.UpperLeft, FontStyle.Bold);
        }

        // Ce que fera le bouton du soir ou du jeudi.
        string NightButton()
        {
            int target = DayFlow.NightTarget(s);
            if (s.Phase == Phase.Evening && s.IsDeckDay(s.Day + 1)) return "Vers jeudi";
            if (s.IsOpen(target)) return target == s.Day + 1 ? "Au lit" : "Pause · lundi";
            return "Fin de l’époque";
        }

        // Le soir d'un jour ouvert (ce qui s'est passé), ou le jeudi : réaménagement du deck (comptoir, Suie, lignes).
        void Evening()
        {
            // d'abord le billet du soir (1840), puis le récit de la soirée
            if (s.Phase == Phase.Evening && s.EveningPicks.Count > 0) { EveningChoicePanel(); return; }
            bool deck = s.Phase == Phase.Deck, shop = deck || s.Shop.Count > 0;
            var veil = UIKit.Rect(overlay, "Voile", new Color(th.Paper.r, th.Paper.g, th.Paper.b, 0.85f), true);
            UIKit.Stretch(veil.rectTransform);
            var box = UIKit.MakeBox(overlay, "Comptoir", 200, 54, 880, 612, th.Panel, th.Ink, 3, 8, th.Ink);
            var c = box.Content;
            UIKit.Recit(c, (deck ? "Réaménagement du deck · " : "Le soir · ") + s.Era.Date(s.Day), 24, 16, th);
            int arrived = s.Night.Count(l => l.Contains(" : à l’heure") || l.Contains(" : en retard") || l.Contains(" : mauvaise ville"));
            string when = deck ? "cette nuit" : "ce soir";
            UIKit.LabelAt(c, arrived == 0 ? "Personne n’est arrivé " + when : arrived + (arrived > 1 ? " voyageurs arrivés " : " voyageur arrivé ") + when, th.TitleFont, 30, th.Ink, 24, 50, 820, 38);
            var log = UIKit.LabelAt(c, s.Night.Count > 0 ? string.Join("\n", s.Night) : "Rien de neuf.", Ui, 14, th.Ink, 24, 92, 820, shop ? 110 : 430);
            log.resizeTextForBestFit = true; log.resizeTextMinSize = 10; log.resizeTextMaxSize = 14;
            log.verticalOverflow = VerticalWrapMode.Truncate;
            if (!shop)
            {
                string next = s.LastTurn ? "C’était le dernier jour. Les trajets en route vont jusqu’au bout ; leurs bonus arrivent s’ils sont à l’heure."
                    : s.IsDeckDay(s.Day + 1) ? "Demain jeudi, l’agence est fermée : on retravaille le deck. Puis pause jusqu’à lundi : les délais courent, les véhicules avancent."
                    : "Caisse : " + s.Money + " F.";
                UIKit.LabelAt(c, next, Ui, 14, th.Ink, 24, 530, 640, 50, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.MakeButton(c, NightButton(), 680, 540, 170, 50, th, GoToBed, false, 20);
                return;
            }
            if (deck && s.Atelier != null)
            {
                WorkshopPanel(c);
                UIKit.MakeButton(c, NightButton(), 680, 540, 170, 50, th, GoToBed, false, 20);
                return;
            }
            UIKit.LabelAt(c, "Caisse : " + s.Money + " F. Tu peux acheter des cartes pour ton deck ; ce que tu dépenses ici est perdu pour le score."
                + (deck ? " (Prix et récompenses à régler en jouant.)" : ""), Ui, 14, th.Ink, 24, 206, 820, 22, TextAnchor.UpperLeft, FontStyle.Bold);

            // les cartes à vendre : les tickets de Melissa, empilés, avec le bouton d'achat à côté
            const float shopK = 0.62f, shopGap = 12;
            float sw = TicketW * shopK, sh = TicketH * shopK;
            for (int i = 0; i < s.Shop.Count; i++)
            {
                var o = s.Shop[i];
                float x = 24, y = 236 + i * (sh + shopGap);
                if (o.Sold)
                {
                    var sold = UIKit.MakeBox(c, "Achetée", x, y, sw, sh, th.Soft, th.Muted, 2, 0, th.Ink);
                    UIKit.Stretch(UIKit.Label(sold.Content, "Achetée", Hand, 28, th.Muted, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                }
                else
                {
                    var t = Ticket(c, o.Card, x + sw / 2 - TicketW / 2, y + sh / 2 - TicketH / 2, TicketW, TicketH, s.Money < o.Price, null);
                    t.localScale = Vector3.one * shopK;
                }
                var offer = o;
                var b = UIKit.MakeButton(c, o.Sold ? "dans ton deck" : "Acheter : " + o.Price + " F", x + sw + 14, y + (sh - 36) / 2, 170, 36, th, () => Apply(DayFlow.Buy(s, offer)), true, 15, 2);
                b.interactable = !o.Sold && s.Money >= o.Price;
            }

            // à droite : le service anti-Suie et les lignes à acheter
            float sx = 540, sy = 240;
            var svc = s.Era.service;
            int su = s.SuieCount;
            UIKit.LabelAt(c, "Suie dans ton deck : " + su, Ui, 13, th.Muted, sx, sy, 300, 20, TextAnchor.UpperLeft, FontStyle.Bold);
            var sb = UIKit.MakeButton(c, (svc?.nom ?? "Service") + " : retirer une Suie (" + (svc?.prix ?? 5) + " F)", sx, sy + 24, 300, 38, th, () => Apply(DayFlow.Service(s)), true, 15, 2);
            sb.interactable = su > 0 && !s.ServiceUsed && s.Money >= (svc?.prix ?? 5);
            float uy = sy + 80;
            foreach (var e in DayFlow.UpgradesForSale(s))
            {
                var edge = e;
                UIKit.LabelAt(c, "Nouvelle ligne (" + TypeNames.Nom(e.type) + ") : elle n’existe qu’une fois achetée. Prix provisoire.", Ui, 12, th.Muted, sx, uy, 300, 34);
                var ub = UIKit.MakeButton(c, "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " : " + e.amelioration + " F", sx, uy + 34, 300, 38, th, () => Apply(DayFlow.BuyUpgrade(s, edge)), true, 15, 2);
                ub.interactable = s.Money >= e.amelioration;
                uy += 84;
            }
            foreach (var k in s.Upgrades) { var e = s.Era.Troncon(k); UIKit.LabelAt(c, "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " ouverte.", Ui, 13, th.Good, sx, uy, 300, 20, TextAnchor.UpperLeft, FontStyle.Bold); uy += 24; }

            UIKit.MakeButton(c, NightButton(), 680, 540, 170, 50, th, GoToBed, false, 20);
        }

        // La nuit : les véhicules avancent sur la carte, un jour par nuit, plusieurs pendant la pause ou après le dernier jour.
        IEnumerator Night()
        {
            if ((s.Phase != Phase.Evening && s.Phase != Phase.Deck) || hold.Anim >= 0) yield break;
            int days = DayFlow.NightLength(s);
            int money = s.Money;
            hold.Anim = 0;
            RenderOverlay();
            float t0 = Time.time, dur = days <= 1 ? 1.1f : 0.9f + 0.45f * days;
            while (days > 0)
            {
                hold.Anim = Mathf.Clamp01((Time.time - t0) / dur) * days;
                map.Render(s, th, hold);
                if (hold.Anim >= days) break;
                yield return null;
            }
            hold.Anim = -1;
            int from = s.Day;
            DayFlow.Night(s);
            SaveBilan();
            int arrived = s.Night.Count(l => l.Contains(" : à l’heure") || l.Contains(" : en retard") || l.Contains(" : mauvaise ville"));
            if (s.Phase == Phase.Day && s.Day > from + 1)
                Say("Pendant la pause : " + (arrived == 0 ? "personne n’est arrivé." : arrived + " arrivée" + (arrived > 1 ? "s" : "") + ", bonus +" + (s.Money - money - s.P.argentMatin) + " F."));
            else Say(null);
            RenderAll();
            Toast(Cap(s.Era.Date(s.Day)) + (s.Phase == Phase.Deck ? " · réaménagement du deck" : ""));
        }

        // La fin de l'époque, dans la colonne des tickets (vide à ce moment-là).
        void End()
        {
            var box = UIKit.MakeBox(overlay, "Fin", 872, 30, 394, 676, th.Panel, th.Ink, 3, 6, th.Ink);
            var c = box.Content;
            UIKit.Recit(c, "Fin de l’époque · " + s.Era.Date(s.Day), 16, 14, th);
            UIKit.LabelAt(c, s.Money + " F", th.TitleFont, 52, th.Ink, 16, 46, 360, 60);
            UIKit.LabelAt(c, "dans la caisse de l’agence", Ui, 13, th.Muted, 16, 104, 360, 20);
            float y = 136;
            if (s.World != null)
            {
                UIKit.LabelAt(c, "Monde de 1960 : " + WorldName(s.World), th.TitleFont, 22, th.Hi, 16, y, 360, 28);
                y += 34;
            }
            foreach (var fil in DayFlow.FamiliesInPlay(s))
            {
                s.Fates.TryGetValue(fil, out var f);
                bool ok = f != null && f.Ok;
                var dot = UIKit.Shape(c, "Famille", 16, y + 2, 22, 22, new Rect(0, 0, 22, 22));
                dot.Disc(new Vector2(11, 11), 10, EraTheme.Family(fil), ok ? th.Good : th.Bad, 3);
                var fam = s.Era.familles.Find(x => x.cle == fil);
                UIKit.LabelAt(c, (f?.Who ?? "Famille " + (fam?.nom ?? fil)) + (ok ? " · réussi" : " · raté"), Ui, 12, ok ? th.Good : th.Bad, 46, y, 320, 16, TextAnchor.UpperLeft, FontStyle.Bold);
                var tx = UIKit.LabelAt(c, f?.Text ?? "", th.TextFont, 15, th.Ink, 46, y + 16, 320, 44);
                y += 26 + Mathf.Max(20, UIKit.FitHeight(tx, 320));
            }
            UIKit.LabelAt(c, "À l’heure : " + s.Delivered + " · en retard : " + s.Late + " · mauvaise ville : " + s.Astray + " · refusés : " + s.Refused
                + (s.Lost > 0 ? " · repartis : " + s.Lost : "") + "\nSuie dans le deck : " + s.SuieCount + " · arbres restants sur la carte : " + Mathf.Max(0, s.Era.arbres.Count - Mathf.RoundToInt(s.SuieCount * 1.6f)),
                Ui, 12, th.Muted, 16, y + 6, 360, 40);
            UIKit.LabelAt(c, "La carte reste telle que tu l’as laissée.", Ui, 12, th.Muted, 16, 500, 360, 20);
            if (bilan != null) UIKit.MakeButton(c, "Bilan pour 1960 (tests)", 16, 528, 354, 40, th, OpenBilan, true, 15, 2);
            UIKit.MakeButton(c, "Rejouer " + s.Era.id, 16, 590, 170, 50, th, () => StartGame(), false, 18);
            UIKit.MakeButton(c, "Changer d’époque", 200, 590, 170, 50, th, ShowWelcome, true, 15);
        }

        static string WorldName(string w) => w == "pollution" ? "Pollution" : w == "etranger" ? "Étranger" : w == "sinon" ? "Sinon" : w;

        // Pour les tests : tout ce qui passe au niveau suivant, avec le monde obtenu (Sophie règle les seuils à partir de là).
        public void OpenBilan()
        {
            if (bilan == null) return;
            CloseModal();
            const float bw = 1100, bh = 780;
            modal = UIKit.Stretch(UIKit.Node("Fenêtre du bilan", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(0.08f, 0.08f, 0.08f, 0.45f), true);
            UIKit.Stretch(veil.rectTransform);
            Hover.On(veil.rectTransform).onClick = CloseModal;
            var box = RoundPanel(modal, "Bilan", (SW - bw) / 2, (SH - bh) / 2, bw, bh, Color.white);
            UIKit.LabelAt(box, "Bilan de " + bilan.epoque + " pour 1960", Hand, 42, Ink, 32, 20, 800, 50, TextAnchor.MiddleLeft, FontStyle.Bold);
            var close = TextButton(box, "Fermer", bw - 32 - 130, 24, 130, 46, 28, CloseModal);

            string left =
                "Monde de 1960 : " + WorldName(bilan.monde) + "\n\n" +
                "1. Pollution ? Suie dans le deck : " + bilan.suie + " (seuil " + bilan.seuilPollution + ") → " + (bilan.suie >= bilan.seuilPollution ? "oui" : "non") + "\n" +
                "2. Étranger ? Voyageurs partis vers Paris, Lille, Londres : " + bilan.voyageursEtranger + " (seuil " + bilan.seuilEtranger + ")" +
                (bilan.monde == "pollution" ? " → pas regardé" : " → " + (bilan.voyageursEtranger >= bilan.seuilEtranger ? "oui" : "non")) + "\n\n" +
                "Argent : " + bilan.argent + " F\n" +
                "Deck de départ : " + bilan.deckDepart + "\n" +
                "Deck final (" + bilan.deck.Count + " cartes) : " + string.Join(", ", bilan.deck.GroupBy(n => n).Select(g => (g.Count() > 1 ? g.Count() + " × " : "") + g.Key)) +
                (bilanPath != null ? "\n\nEnregistré : " + bilanPath : "");
            var lt = UIKit.LabelAt(box, left, Hand, 24, Ink, 32, 86, 500, bh - 110);
            lt.resizeTextForBestFit = true; lt.resizeTextMinSize = 14; lt.resizeTextMaxSize = 24;

            string right = string.Join("\n", bilan.cas.Select(k => k.qui + " : " + k.resultat));
            var rt = UIKit.LabelAt(box, right, Hand, 22, Ink, 560, 86, bw - 590, bh - 110);
            rt.resizeTextForBestFit = true; rt.resizeTextMinSize = 12; rt.resizeTextMaxSize = 22;
        }

        // ---------------------------------------------------------------- outils

        void Apply(Result r)
        {
            if (r == null) return;
            if (r.Message != null) Say(r.Message, !r.Ok);
            if (r.Ok) { selCard = null; hold.Card = null; }
            RenderAll();
        }

        void Say(string m, bool isWarn = false)
        {
            msg = m;
            warn = isWarn;
        }

        void RenderMsg()
        {
            if (msgText == null) return;
            msgBox.gameObject.SetActive(!string.IsNullOrEmpty(msg));
            msgText.text = msg ?? "";
            msgText.color = warn ? th.Bad : th.Ink;
            float w = Mathf.Min(MapW - 36, UIKit.FitWidth(msgText) + 20);
            msgText.horizontalOverflow = HorizontalWrapMode.Wrap;
            // les messages longs (texte du GDD + règle) passent sur plusieurs lignes
            var gen = msgText.GetGenerationSettings(new Vector2(Mathf.Max(80, w) - 16, 0));
            float h = Mathf.Max(30, msgText.cachedTextGeneratorForLayout.GetPreferredHeight(msgText.text, gen) / msgText.pixelsPerUnit + 10);
            msgBox.sizeDelta = new Vector2(Mathf.Max(80, w), h);
            if (hintText != null) { hintText.text = Hint(); hintText.transform.parent.parent.gameObject.SetActive(hintText.text.Length > 0); }
        }

        string Hint()
        {
            if (s.Phase != Phase.Day) return "";
            if (s.Peek.Count > 0) return "Télégraphe : clique la carte que tu gardes.";
            if (armed != null) return armed.Name + " : clique une personne. Échap pour annuler.";
            if (selCard != null || hold.Card != null) return "Lâche ou clique le ticket sur un tronçon en surbrillance. Échap pour le reposer.";
            if (selPax != null || hold.Pax != null) return "Sur un trajet qui passe par sa ville : glisse-le dessus, ou clique une place libre.";
            if (s.Routes.Count == 0) return "1. Glisse un ticket sur un tronçon qui part de Bruxelles.";
            if (s.Routes.All(r => r.Pax.Count == 0)) return "2. Glisse le voyageur sur ton trajet, ou clique une place libre (un rond) du trajet.";
            return "3. Clique sur le café pour finir la journée : les trajets avec des passagers partent ce soir.";
        }

        public void Escape()
        {
            if (modal != null) { CloseModal(); return; }
            if (letterOpen) { CloseLetter(); return; }
            if (s == null || !Playing) return;
            selCard = null; selPax = null; hold.Card = null; armed = null;
            Say(null);
            RenderAll();
        }

        static string Cap(string t) => string.IsNullOrEmpty(t) ? t : char.ToUpperInvariant(t[0]) + t.Substring(1);

        void Clickable(UIKit.Box b, Action onClick)
        {
            b.Fill.raycastTarget = true;
            Pointer.On(b.Root.gameObject).Click = _ => onClick();
        }

        RectTransform Float(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            return rt;
        }

        static CanvasGroup Dim(GameObject go)
        {
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0.25f;
            return cg;
        }

        void MoveGhost(PointerEventData e)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, e.position, null, out var local);
            ghost.anchoredPosition = local;
        }

        void EndDrag()
        {
            if (ghost != null) UnityEngine.Object.Destroy(ghost.gameObject);
            ghost = null;
            if (dragSource != null) dragSource.alpha = 1;
            dragSource = null;
            hold.Card = null; hold.Pax = null; hold.HoverEdge = null; hold.HoverRoute = null;
        }

        void Toast(string text)
        {
            UIKit.Clear(toastLayer);
            var r = UIKit.Recit(toastLayer, text, 0, 0, th, 26);
            var x = (W - r.sizeDelta.x) / 2;
            r.anchoredPosition = new Vector2(x, -70);
            var cg = r.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            ctl.StartCoroutine(Fade(cg));
        }

        static IEnumerator Fade(CanvasGroup cg)
        {
            yield return new WaitForSeconds(1.1f);
            for (float t = 0; t < 0.4f && cg != null; t += Time.deltaTime) { cg.alpha = 1 - t / 0.4f; yield return null; }
            if (cg != null) UnityEngine.Object.Destroy(cg.gameObject);
        }

        // Étiquette au survol, centrée au-dessus de (x, y) dans le parent ; cachée par défaut.
        RectTransform Tip(RectTransform parent, string text, float x, float y, Color border)
        {
            var probe = UIKit.Label(parent, text, Hand, 22, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            probe.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = UIKit.FitWidth(probe) + 28;
            UnityEngine.Object.Destroy(probe.gameObject);
            var box = UIKit.MakeBox(parent, "Étiquette", x - w / 2, y - 34, w, 32, Color.white, border, 2, 0, Ink);
            var t = UIKit.Label(box.Content, text, Hand, 22, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(t.rectTransform);
            foreach (var g in box.Root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            Hover.AboveAll(box.Root.gameObject);
            box.Root.gameObject.SetActive(false);
            return box.Root;
        }

        RectTransform RoundPanel(Transform parent, string name, float x, float y, float w, float h, Color fill)
        {
            var box = UIKit.Place(UIKit.Node(name, parent), x, y, w, h);
            UIKit.Stretch(UIKit.Rect(box, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Stretch(UIKit.Node("Cadre", box)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h);
            RoundBox(g, 1.5f, 1.5f, w - 3, h - 3, 18, fill, 3);
            return box;
        }

        RectTransform TextButton(Transform parent, string label, float x, float y, float w, float h, int size, Action onClick)
        {
            var rt = PlaceC(UIKit.Node("Bouton " + label, parent), x, y, w, h);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Stretch(UIKit.Node("Fond", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h);
            RoundBox(g, 1.5f, 1.5f, w - 3, h - 3, 16, EraTheme.Hex("#F5E09A"), 3);
            UIKit.LabelAt(rt, label, Hand, size, Ink, 0, 0, w, h, TextAnchor.MiddleCenter, FontStyle.Bold);
            var hv = Hover.On(rt);
            hv.scale = 1.06f;
            hv.onClick = onClick;
            return rt;
        }

        // Rectangle placé par son coin en haut à gauche, mais qui pivote et grossit depuis son centre.
        static RectTransform PlaceC(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2));
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        // Place un texte sur une zone du dessin d'origine (px du fichier 1920 x 1080), dessin affiché dans (x, y, w, h).
        static void InArt(RectTransform rt, Art a, float x, float y, float w, float h, Rect src)
        {
            if (a == null) { UIKit.Place(rt, x + w * 0.1f, y + h * 0.1f, w * 0.8f, h * 0.2f); return; }
            var p0 = MelissaArt.Map(a, src.min, x, y, w, h);
            var p1 = MelissaArt.Map(a, src.max, x, y, w, h);
            UIKit.Place(rt, p0.x, p0.y, p1.x - p0.x, p1.y - p0.y);
        }

        static void RoundBox(ShapeGraphic g, float x, float y, float w, float h, float r, Color fill, float stroke)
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
            g.Polygon(pts, fill);
            g.Polyline(pts, stroke, Ink, 0, 0, true);
        }
    }
}
