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
    public partial class GameView
    {
        const float SW = 1600, SH = 900;   // scène
        const float W = 1280, H = 720;     // repère des maquettes (menu, accueil, soir, fin)
        // zones de l'écran de jeu (consignes du 20 nov., coin en haut à gauche)
        // 28 nov. : en 1840 illustré, d'autres places (GameView.Illustre.cs, d'après montage-1840-fenetre.png)
        float MapX => Ill ? IlMap.x : 12;
        float MapY => Ill ? IlMap.y : 10;
        float MapW => Ill ? IlMap.width : 1092;
        float MapH => Ill ? IlMap.height : 606;
        float HandX => Ill ? IlHand.x : 1140;
        float HandY => Ill ? IlHand.y : 46;
        float HandBottom => Ill ? IlHand.yMax : 748;
        const float TicketW = 446, TicketH = 168, TicketStep = 178;
        const float BubbleX = 352, BubbleY = 628, BubbleW = 247, BubbleH = 266;
        float PanelX => Ill ? IlPanel.x : 12;
        float PanelY => Ill ? IlPanel.y : 640;
        const float PanelW = 222, PanelH = 224;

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
        string wWorld = "pollution";   // le monde de 1960 quand on y commence directement (F5) : pollution, etranger, sinon ; en 2020 : VI…
        string wOrigin;                // 2020 : l'origine (A, B, C) quand on y commence directement ; vide = la première du monde
        readonly Dictionary<string, string> wVariants = new Dictionary<string, string>();
        readonly System.Random rnd = new System.Random();

        Font Ui => FontLib.Get(FontLib.Inter);
        Font Hand => FontLib.Get(FontLib.Caveat);
        // 28 nov. (écran final) : en 1840 illustré, l'écriture à la main reste en Caveat Regular, sans gras ajouté
        FontStyle HandStyle => Ill ? FontStyle.Normal : FontStyle.Bold;
        bool Playing => s != null && s.Phase == Phase.Day && !s.Composing && hold.Anim < 0 && !fading && !nightFlow && !boardFx && modal == null && s.Peek.Count == 0;
        Card armed;            // une action qui attend sa cible (Porte-voix : clique la personne)
        Workshop purging;      // le jeudi : la liste du deck est ouverte pour épurer

        public GameView(GameController controller, GameData gameData)
        {
            ctl = controller;
            data = gameData;
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // le glisser commence après 6 px de mouvement ; en dessous, c'est un clic (24 nov.)
            UnityEngine.Object.FindFirstObjectByType<EventSystem>().pixelDragThreshold = 6;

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
            // un changement d'écran (nouvelle partie, accueil, triche) arrête la nuit ou le fondu en cours de l'ancienne partie
            ctl.StopAllCoroutines();
            fading = false; nightFlow = false; showChoice = false; bedRequested = false; boardFx = false; skipFx = false;
            hold.Anim = -1; hold.Glow = null;
            if (fadeImg != null) fadeImg.gameObject.SetActive(false);
            HideShutter();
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
            Sons.Musique();   // 30 nov. : la valse revient à l'accueil
            SetTheme("1840");
            stageBg.color = TitleScreen.Paper;
            TitleScreen.Build(board, SW, () =>
            {
                wEra = "1840";
                var era = data.Epoque(wEra);
                wDeck = era != null && era.decks.Any(dk => dk.nom == "Le bureau") ? "Le bureau" : era?.decks.FirstOrDefault()?.nom;
                if (era != null) foreach (var f in VariantFamilies(era)) if (!wVariants.ContainsKey(wEra + f)) wVariants[wEra + f] = rnd.Next(2) == 0 ? "ok" : "ko";
                StartFromTitle();   // 29 nov. : le rideau de fer tombe sur l'accueil, puis se lève sur le premier jour
            }, ShowCredits);
        }

        // Le panneau des crédits : texte « credits » du fichier de données (à écrire), et un bouton pour fermer.
        void ShowCredits()
        {
            // 30 nov. (soir, Sophie : « il faut mettre les crédits dans la page crédits ») : la même feuille qu'à la fin du jeu
            if (modalLayer != null) { CloseModal(); OpenCredits(modalLayer); return; }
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
            var baseEra = data.Epoque(wEra);
            // 1960 : l'époque telle que la voit le monde choisi (ses cartes, son deck, son introduction)
            var era = baseEra.mondes.Count > 0 ? DayFlow.ForWorld(baseEra, wWorld, wOrigin) : baseEra;
            if (wDeck == null || !era.decks.Any(dk => dk.nom == wDeck)) wDeck = era.decks.Count > 0 ? era.decks[rnd.Next(era.decks.Count)].nom : null;
            foreach (var f in VariantFamilies(era)) if (!wVariants.ContainsKey(wEra + f)) wVariants[wEra + f] = rnd.Next(2) == 0 ? "ok" : "ko";

            UIKit.LabelAt(screen, "Le bureau carbone", th.TitleFont, 46, th.Ink, 60, 26, 800, 60);
            UIKit.LabelAt(screen, "Version 0 · " + (data.version ?? "") + " · " + era.id + " : " + era.JoursOuverts(data.parametres.journees).Count + " jours ouverts", Ui, 13, th.Muted, 62, 84, 900, 20);

            // les trois époques
            for (int i = 0; i < data.epoques.Count; i++)
            {
                var e = data.epoques[i];
                bool on = e.id == wEra;
                if (on && e.mondes.Count > 0) e = era; // le titre et le style du monde choisi
                var b = UIKit.MakeBox(screen, "Époque " + e.id, 60 + i * 396, 116, 372, 84, on ? th.ActionBg : th.Panel, on ? th.Hi : th.Ink, on ? 4 : 2.5f, 4, th.Ink);
                UIKit.LabelAt(b.Content, e.id, th.TitleFont, 38, th.Ink, 14, 4, 140, 48);
                UIKit.LabelAt(b.Content, e.style, Ui, 13, th.Muted, 130, 14, 220, 20, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.LabelAt(b.Content, e.titre, Ui, 12, th.Muted, 130, 36, 230, 34);
                var id = e.id;
                Clickable(b, () => { wEra = id; ShowWelcome(); });
            }

            UIKit.LabelAt(screen, era.intro, Ui, 15, th.Ink, 62, 216, 1150, 44);

            float y = 270;
            if (baseEra.mondes.Count > 0)
            {
                int ei = data.epoques.IndexOf(baseEra);
                string before = ei > 0 ? data.epoques[ei - 1].id : "";
                UIKit.LabelAt(screen, "Le monde de " + baseEra.id, th.TitleFont, 20, th.Ink, 62, y, 600, 28);
                UIKit.LabelAt(screen, "Choisi par la fin de " + before + " quand on enchaîne les époques ; ici, au choix.", Ui, 12, th.Muted, 300, y + 6, 700, 20);
                y += 34;
                // 2020 : 9 mondes, sur deux rangées
                const int perRow = 5;
                for (int i = 0; i < baseEra.mondes.Count; i++)
                {
                    var m = baseEra.mondes[i];
                    bool on = m.cle == era.monde;
                    var cle = m.cle;
                    UIKit.MakeButton(screen, m.nom, 62 + (i % perRow) * 200, y + (i / perRow) * 48, 184, 40, th, () => { wWorld = cle; ShowWelcome(); }, !on, 18, 2);
                }
                y += 56 + ((baseEra.mondes.Count - 1) / perRow) * 48;
                // 2020 : l'origine (le monde de 1960 d'où l'on vient), quand le monde en a plusieurs
                var mw = era.MondeJoue;
                var origins = string.IsNullOrEmpty(mw?.origines) ? new string[0] : mw.origines.Split('|');
                if (origins.Length > 0)
                {
                    UIKit.LabelAt(screen, "Depuis 1960 :", Ui, 15, th.Ink, 62, y + 10, 140, 24);
                    var prevEra = ei > 0 ? data.epoques[ei - 1] : null;
                    for (int i = 0; i < origins.Length; i++)
                    {
                        var o = origins[i];
                        string name = prevEra?.Monde(o)?.nom ?? o;
                        UIKit.MakeButton(screen, name, 210 + i * 200, y, 184, 40, th, () => { wOrigin = o; ShowWelcome(); }, o != era.origine, 18, 2);
                    }
                    y += 56;
                }
            }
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
        public bool Busy => hold.Anim >= 0 || fading || nightFlow || boardFx;

        // ---- pour les tests à la souris ----
        public void Refresh() => RenderAll();

        // Pour les tests : le style de l'écran de 1840 ("melissa" ou "illustre"), avant StartGame.
        public void UseStyle1840(string style) { var e = data.Epoque("1840"); if (e != null) e.style1840 = style; }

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

        public void Choose(string era, string deck, string world = null, string origin = null)
        {
            wEra = era;
            wDeck = deck;
            if (world != null) wWorld = world;
            if (origin != null) wOrigin = origin;
            ShowWelcome();
        }

        public void StartGame()
        {
            var era = data.Epoque(wEra);
            var v = new Dictionary<string, string>();
            foreach (var f in VariantFamilies(era)) v[f] = wVariants[wEra + f];
            s = DayFlow.NewGame(data, wEra, wDeck, v, 0, wWorld, wOrigin);
            Begin();
        }

        // Le passage à l'époque suivante (fin de 1840 → 1960, fin de 1960 → 2020, 26 nov.) : le monde choisi, le deck transformé,
        // les lignes gardées, les archives (échos de 2020).
        public void ContinueEra()
        {
            if (s == null || !HasNextEra()) return;
            string fromEra = s.Era.id, fromMonde = s.Era.id == "2020" ? s.Era.monde?.ToLowerInvariant() : WorldFolder();   // (les images de l'ancienne époque, pour l'écran du passage)
            s = DayFlow.NextEra(data, s);
            wEra = s.Era.id;
            wWorld = s.Era.monde;
            wOrigin = s.Era.origine;
            Begin();
            ShowPassage(fromEra, s.Era.id, s.Passage, fromMonde);   // 30 nov. (soir) : l'ancien deck devient le nouveau (GameView.Passage.cs)
        }

        // Le monde où mène la fin de cette époque (1840 → Essor… ; 1960 → le monde de 2020 du futur décidé).
        string NextWorldName()
        {
            int i = data.epoques.FindIndex(e => e.id == s.Era.id);
            var next = i >= 0 && i + 1 < data.epoques.Count ? data.epoques[i + 1] : null;
            string key = s.Monde != null ? s.Monde.futurs.Find(f => f.nom == s.World)?.vers ?? s.World : s.World ?? DayFlow.ChooseWorld(s);
            return next?.Monde(key)?.nom ?? key;
        }

        // Une époque à mondes vient après celle-ci (1840 → 1960).
        bool HasNextEra()
        {
            int i = data.epoques.FindIndex(e => e.id == s.Era.id);
            return i >= 0 && i + 1 < data.epoques.Count && data.epoques[i + 1].mondes.Count > 0;
        }

        // Le nom d'un monde de 1960 (Essor…), ou d'un futur de 2020.
        string WorldName(string w)
        {
            var m = data.epoques.SelectMany(e => e.mondes).FirstOrDefault(x => x.cle == w);
            return m != null ? m.nom : w;
        }

        void Begin()
        {
            selCard = null; selPax = null;
            bilan = null; bilanPath = null;
            lettersRead.Clear(); counterOrder.Clear(); lastFront = null; letterOpen = false; reopened = null; hoverPax = null; suieSeen.Clear(); pendingSoot.Clear();
            weekSnap = -1; weekSeen = -1; smokeShown = -1; windowShown = null; crossK = -1;   // écran final de 1840
            carnetShown = false;
            BuildBoard();
            TutoBegin();   // 30 nov. : le tutoriel, en 1840 seulement
            Say(null); // pas de consigne à l'écran (23 nov.) : le tuto sera repensé, sans texte
            // 29 nov. : le rideau de fer se lève sur le premier jour, puis la date s'annonce
            if (Instant) Toast(Cap(s.Era.Date(s.Day)) + LinesNote(), s.NewLines.Count > 0 ? 3f : 1.1f);
            else ctl.StartCoroutine(LiftOnBegin(Cap(s.Era.Date(s.Day)) + LinesNote(), s.NewLines.Count > 0 ? 3f : 1.1f));
        }

        public void Restart() => ShowWelcome();

        // 30 nov. (Sophie) : F8 mène au panneau de fin d'époque (la transition) : la partie se termine tout de suite (les trajets en
        // route arrivent, ceux qui attendent partent). Sur ce panneau, un second F8 : l'époque suivante, comme son bouton.
        public void CheatToEnd()
        {
            if (s == null || hold.Anim >= 0) return;
            if (s.Phase == Phase.End) { CheatEra(1); return; }
            if (ghost != null) EndDrag();
            CloseModal();
            CloseTripCard();
            if (letterOpen) CloseLetter();
            HideShutter();
            fading = false; nightFlow = false; boardFx = false;
            DayFlow.Finish(s);
            SaveBilan();
            RenderAll();
            Toast("Triche : fin de " + s.Era.id);
        }

        // 30 nov. (Sophie) : F9 (Maj+F9 pour revenir) : le monde suivant de l'époque (1960 : Essor, Ouverture, Enracinement ; 2020 : ses 9 mondes).
        public void CheatWorld(int dir)
        {
            if (data.epoques.Count == 0) return;
            var era = data.Epoque(s != null ? s.Era.id : wEra);
            if (era == null || era.mondes.Count < 2) { Toast("Triche : cette époque n’a qu’un monde"); return; }
            if (ghost != null) EndDrag();
            int i = era.mondes.FindIndex(m => m.cle == (s != null ? s.Era.monde : wWorld));
            var next = era.mondes[((Mathf.Max(0, i) + dir) % era.mondes.Count + era.mondes.Count) % era.mondes.Count];
            wEra = era.id;
            wWorld = next.cle;
            if (era.decks.Count > 0 && (wDeck == null || era.decks.All(dk => dk.nom != wDeck))) wDeck = era.decks[0].nom;
            foreach (var f in VariantFamilies(era)) if (!wVariants.ContainsKey(wEra + f)) wVariants[wEra + f] = rnd.Next(2) == 0 ? "ok" : "ko";
            StartGame();
            Toast("Triche : " + era.id + " · " + next.nom);
        }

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
            // vers 1960 : la vraie transition, avec le monde que donnerait la fin de 1840 maintenant et le deck transformé
            if (s != null && dir > 0 && next.mondes.Count > 0 && HasNextEra())
            {
                ContinueEra();
                Toast("Triche : " + next.id + " · " + WorldName(s.Era.monde) + " · " + Cap(s.Era.Date(s.Day)));
                return;
            }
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
            MelissaArt.SetIllustre(s.Era.id, s.Era.id == "2020" ? s.Era.monde?.ToLowerInvariant() : WorldFolder());   // 30 nov. : les images de l'époque (et du monde) illustrée
            Sons.Musique(s.Era.id);   // 30 nov. : la musique de l'époque (1960 : la sienne)
            stageBg.color = th.Screen;
            Background();
            // la carte dessinée par Melissa est celle de 1840, repeinte aux couleurs de l'époque (terre papier, mer grise) ;
            // les autres époques gardent la carte dessinée en code
            // 1960 (26 nov.) : la carte du monde joué, même cadrage que map.png, sans villes ni noms (le code les dessine)
            var worldMap = Decor("carte/carte_{monde}");
            var drawing = worldMap ?? (s.Era.id == "1840" || s.Era.id == "1960" || s.Era.id == "2020"
                ? MelissaArt.Recolored("map", (EraTheme.Hex("#A2D086"), th.Land), (EraTheme.Hex("#86BAD0"), th.Sea))
                : null);
            // 1840 illustré (28 nov.) : carte_1840.png, sans villes ni noms (le jeu pose les jetons) ; en attendant, un aplat
            if (Ill) drawing = MelissaArt.Illustre("carte/carte_1840") ?? FlatArt(PlaceholderColor("carte/"));
            map = new MapView(board, MapX, MapY, MapW, MapH, drawing, drawing != null ? MelissaArt.Get("legende") : null, Ill);
            Glisser(map.Root);   // (disposition C : le matin, la carte glisse à gauche)
            map.CitiesInArt = worldMap == null && !Ill;
            // 1840 illustré (28 nov.) : vehicules/<nom du transport>.png
            // écran final : sans image du véhicule, le véhicule détouré dans l'illustration du ticket
            map.VehicleArtOf = c => c.Kind != CardKind.Transport ? null : Ill ? (IlluArt("vehicules/" + c.T.nom) ?? MelissaArt.Cutout(TicketArt(c)))
                : !string.IsNullOrEmpty(c.T.image) ? Decor("vehicules/" + c.T.image) : null;
            map.Suitcase = Decor("objets/valise");
            if (Ill) IlMapPlaces(); else map.FitCitiesToDrawing(s.Era);
            map.Clicked = OnMapClick;
            map.Cut = (r, i) => { if (Playing) Apply(Sons.SiOk(RouteBuilder.Cut(s, r, i), Son.Retirer)); };
            map.Unboard = (r, t) => { if (Playing) Apply(Sons.SiOk(RouteBuilder.Unboard(s, r, t), Son.Retirer)); };
            map.FaceOf = Face;
            map.SeatClick = ClickSeat;
            map.ArtOf = TicketArt;
            map.HoverTrip = OnHoverTrip;
            map.PaxDrag = OnPaxDrag;
            map.VehicleDrag = OnVehicleDrag;
            map.VehicleClick = ClickVehicle;
            map.ConvoyClick = OpenConvoyCard;
            map.DemandClick = ClickPerson;   // 29 nov. (soir, bloc 2) : le médaillon d'une demande, comme son bordereau
            map.TripTip = TripTip;
            map.RouteGain = RouteProfit;

            msgBox = UIKit.MakeBox(board, "Message", MapX + 18, MapY + 14, 540, 30, th.Paper, th.Ink, 2, 2, th.Ink).Root;
            msgText = UIKit.Label(msgBox.Find("Contenu"), "", Ui, 15, th.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(msgText.rectTransform, 8, 0, 8, 0);
            // plus de bandeau de consignes en bas de la carte (23 nov.) : le tuto sera repensé, sans texte à l'écran
            hintText = null;

            // 1840 illustré : le compteur devient la pioche, en bas à gauche
            top = Ill ? UIKit.Place(UIKit.Node("Pioche", board), IlDraw.x, IlDraw.y, IlDraw.width, IlDraw.height)
                : UIKit.Place(UIKit.Node("Compteur", board), 1140, 4, 450, 40);
            cash = UIKit.Place(UIKit.Node("Caisse", board), PanelX, PanelY, PanelW, PanelH);
            // 1840 illustré : le bandeau du haut (titre, année, semainier, argent, Suie)
            band = Ill ? UIKit.Stretch(UIKit.Node("Bandeau", board)) : null;
            room = UIKit.Stretch(UIKit.Node("Salle d’attente", board));
            if (!Ill) UIKit.Place(UIKit.Rect(board, "Comptoir", Ink).rectTransform, 0, 894, 1120, 3);
            endTurn = UIKit.Stretch(UIKit.Node("Fin de journée", board));
            // 30 nov. (Gabriel) : la cour, à droite de la carte (GameView.Cour.cs) ; sous le tiroir des billets
            cour = Ill && Reglages.Cour ? UIKit.Stretch(UIKit.Node("La cour", board)) : null;
            hand = UIKit.Stretch(UIKit.Node("Main", board));
            Glisser(hand);   // (disposition C : la cour glisse avec la carte)
            letterLayer = UIKit.Stretch(UIKit.Node("Lettre", board));
            overlay = UIKit.Stretch(UIKit.Node("Soir", screen));
            RenderAll();
        }

        void RenderAll()
        {
            if (s == null || map == null) return;
            // choisir sa main (28 nov.) : seul l'écran illustré a le casier ; ailleurs, la main se compose toute seule
            if (s.Composing && !Ill) DayFlow.AutoCompose(s);
            ilMatinC = Ill && Reglages.DispositionC && Choosing;   // 30 nov. (soir) : le matin, la cour laisse le bord droit au casier
            RenderTop();
            RenderMap();
            RenderRoom();
            RenderHand();
            RenderCour();
            RenderCash();
            RenderEndTurn();
            RenderOverlay();
            RenderMsg();
            RenderTripCard();   // 29 nov. (soir, bloc 4) : la fiche du véhicule ouvert, refaite (ou repliée)
        }

        void RenderMap()
        {
            // (29 nov. soir : en 1840 illustré, le voyageur cliqué n'est pas « tenu » : la carte ne pâlit pas pour lui)
            if (ghost == null) { hold.Card = selCard; hold.Pax = Ill && Reglages.ChoixAuClic ? null : selPax; }
            // la ville du voyageur au guichet, entourée en bleu (23 nov.)
            // (une fois la lettre fermée : pendant la lecture, la ville reste dans le noir) ; au survol d'un trajet, sa destination
            // refonte de 1840 : au survol d'un bordereau, la ville du voyageur survolé
            if (hoverPax != null && !s.Waiting.Contains(hoverPax)) hoverPax = null;
            hold.Focus = s.Phase == Phase.Day && !letterOpen ? (hoverPax ?? (Ill && Reglages.ChoixAuClic ? Chosen : WaitingRoom.Counter(s)))?.Ville : null;
            // 1840 illustré : au survol d'un voyageur, sa ville s'allume (étiquette dorée, le reste pâlit)
            hold.Spot = Ill && s.Phase == Phase.Day && !letterOpen && hoverPax != null ? hoverPax.Ville : null;
            hold.Joinable = JoinableRoutes();
            hold.Chosen = Chosen;
            hold.OpenRoute = tripCard;
            map.Render(s, th, hold);
        }

        // Fond de l'écran : papier journal froissé (1840), aplat (1960), trame de points (2020).
        // Textures fabriquées par le code, en attendant d'éventuels dessins.
        static Texture2D paperTex, dotsTex;

        void Background()
        {
            if (Ill) { IlBackground(); return; }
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
            if (Ill) { if (!(Reglages.DispositionC && Choosing)) IlDrawPile(); return; }   // (disposition C : le matin, le casier passe là)
            UIKit.LabelAt(top, "Cartes : " + s.Hand.Count(c => !s.CardUsed(c)) + "        Pioche : " + s.Draw.Count + "        Défausse : " + s.Discard.Count,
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
            // 1840 illustré : les voyageurs debout derrière le comptoir ; plus de banc à l’écran (28 nov.)
            if (Wide && Ill) { IlCounterRow(); return; }
            if (Wide) { RenderCounterRow(); RenderBench(); return; }
            var front = WaitingRoom.Counter(s);
            var queue = s.Waiting.Where(t => !t.OnBench).ToList();
            if (front != null) { queue.Remove(front); queue.Insert(0, front); }

            // 1960 : la vitre de l'agence, derrière le comptoir, entre la carte et le bas de l'écran (seulement la fenêtre : le haut
            // de l'image ; le bas est un aplat)
            var vitre = Decor("vitre/vitre_{monde}");
            if (vitre != null)
            {
                const float vx = 560, vy = 618, vw = 560, shown = 0.64f;
                var img = MelissaArt.Image(room, vitre, vx, vy, vw, vw * vitre.Src.height * shown / vitre.Src.width, "Vitre");
                img.uvRect = new Rect(0, 1 - shown, 1, shown);
            }

            // la file : la première personne est celle de la bulle, les suivantes derrière elle
            float[] cx = { 680, 985, 1065 }, sc = { 0.56f, 0.45f, 0.4f }; // les suivantes laissent la place aux pancartes (23 nov.)
            int n = Mathf.Min(cx.Length, queue.Count);
            // pendant la lecture de la lettre, la première personne, son bordereau et les pancartes restent éclairés, au-dessus du voile
            counter = letterOpen && litLayer != null ? litLayer : room;
            for (int i = n - 1; i >= 0; i--) Person(queue[i], cx[i], sc[i], i == 0, i == 0 && front != null ? counter : room);
            // 1960 : le comptoir, devant les voyageurs ; les pancartes sont posées dessus
            var desk = Desk("comptoir");
            if (desk != null)
            {
                float dh = Mathf.Min(104, 560 * desk.Src.height / desk.Src.width), dw = dh * desk.Src.width / desk.Src.height;
                MelissaArt.Image(counter, desk, 840 - dw / 2, 900 - dh, dw, dh, "Comptoir");
            }
            if (queue.Count > n)
                UIKit.LabelAt(room, "+" + (queue.Count - n), Hand, 32, Ink, 1072, 700, 60, 40, TextAnchor.MiddleCenter, FontStyle.Bold);

            if (front != null) Guichet(front);
            else if (s.Phase == Phase.Day)
                UIKit.LabelAt(room, "Personne au guichet : tout le monde est servi.", Hand, 28, Ink, BubbleX, 700, BubbleW, 120, TextAnchor.MiddleCenter);

            RenderBench();
        }

        Transform counter;   // là où l'on dessine le guichet : la salle, ou au-dessus du voile quand la lettre est ouverte

        void Person(Traveler t, float cx, float scale, bool atCounter, Transform parent)
        {
            var a = Face(t);
            float w = a != null ? a.Src.width * scale : 150 * scale / 0.56f, h = a != null ? a.Src.height * scale : 260 * scale / 0.56f;
            var rt = PlaceC(UIKit.Node(t.Who, parent), cx - w / 2, 894 - h, w, h);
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

        Font Serif => FontLib.Get(s != null && s.Era != null && (s.Era.id == "1960" || s.Era.id == "2020") && Ill ? FontLib.SpecialElite : FontLib.IMFell);   // 30 nov. : machine à écrire en 1960

        // ---- la lettre : elle s'ouvre seule la première fois qu'un voyageur arrive au guichet, sous un voile sépia ;
        // un clic sur la croix ou sur le voile la replie en enveloppe, posée sur le coin du bordereau ; l'enveloppe la rouvre.
        bool letterOpen;
        RectTransform litLayer;   // au-dessus du voile : la première personne, son bordereau, les pancartes, la date limite
        Traveler lastFront;
        readonly HashSet<Traveler> lettersRead = new HashSet<Traveler>();
        GameObject envelope;

        void TrackCounter()
        {
            if (Wide) { letterOpen = Reading != null; return; }
            var f = s != null && s.Phase == Phase.Day ? WaitingRoom.Counter(s) : null;
            if (f == lastFront) return;
            lastFront = f;
            letterOpen = f != null && lettersRead.Add(f);
        }

        public bool LetterOpen => letterOpen;

        // ---- refonte de 1840 (A) : toute la journée au comptoir. Le matin, les voyageurs entrent l'un après l'autre et leur
        // lettre s'ouvre ; refermée, leur bordereau reste sur le comptoir, à côté des autres.
        bool Wide => s != null && s.Era.comptoirEntier;
        Traveler reopened;    // une lettre déjà lue, rouverte par son enveloppe
        Traveler hoverPax;    // le bordereau survolé : sa ville et sa date limite, sans le choisir
        readonly Dictionary<Traveler, Rect> slots = new Dictionary<Traveler, Rect>();             // la place de chaque bordereau
        readonly Dictionary<Traveler, GameObject> envelopes = new Dictionary<Traveler, GameObject>();

        // La lettre ouverte : celle qu'on a rouverte, sinon le premier voyageur pas encore lu, dans l'ordre d'arrivée.
        Traveler Reading
        {
            get
            {
                if (!Wide) return letterOpen ? WaitingRoom.Counter(s) : null;
                if (s.Phase != Phase.Day) return null;
                if (reopened != null && s.Waiting.Contains(reopened)) return reopened;
                // 1840 illustré (écran final) : pas de lettres le matin, elles s'ouvrent d'un clic sur le bordereau
                if (Ill) return null;
                return s.Waiting.Where(t => !lettersRead.Contains(t)).OrderBy(t => t.Uid).FirstOrDefault();
            }
        }

        // La lettre se replie : elle file vers l'enveloppe ; le voile se lève et le guichet reprend sa place dans la salle.
        // Avec le comptoir entier, la lettre du voyageur suivant s'ouvre, jusqu'au dernier.
        void CloseLetter()
        {
            if (!letterOpen) return;
            var reader = Reading;
            if (Wide)
            {
                if (reopened != null) reopened = null;
                else if (reader != null) lettersRead.Add(reader);
                letterOpen = Reading != null;
            }
            else letterOpen = false;
            var holder = letterLayer != null ? letterLayer.Find("Lettre") : null;
            var node = holder != null && holder.childCount > 0 ? holder.GetChild(0) as RectTransform : null;
            if (node != null) node.SetParent(dragLayer, true);
            RenderRoom();
            RenderMap();
            RenderCash();
            if (Ill) { RenderHand(); RenderCour(); }   // le voyageur choisi : ses tickets possibles, ses places dans la cour
            var env = Wide ? (reader != null && envelopes.TryGetValue(reader, out var e) ? e : null) : envelope;
            if (node != null) Sons.Jouer(Son.PapierGlisse);
            if (node != null) node.gameObject.AddComponent<FoldAway>().target = env != null ? env.transform.position : node.position;
        }

        void OpenLetter() => OpenLetterOf(WaitingRoom.Counter(s));

        void OpenLetterOf(Traveler t)
        {
            if (!Playing || t == null) return;
            if (Wide) reopened = t;
            if (Ill) lettersRead.Add(t);
            letterOpen = true;
            Sons.Jouer(Son.Page);
            RenderRoom();
            RenderMap();
        }

        // Une feuille crème, un peu penchée, par-dessus la carte : le nom (et le métier s'il est écrit), une croix, le texte en grand.
        void RenderLetter()
        {
            if (letterLayer == null) return;
            UIKit.Clear(letterLayer);
            litLayer = null;
            var t = s != null ? (Wide ? Reading : WaitingRoom.Counter(s)) : null;
            if (!letterOpen || t == null || s.Phase != Phase.Day) return;

            // le voile sépia foncé sur tout l'écran, carte comprise ; un clic dessus referme la lettre
            var veil = UIKit.Rect(letterLayer, "Voile de lecture", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.78f), true);
            UIKit.Stretch(veil.rectTransform);
            veil.gameObject.AddComponent<TitleHover>().click = CloseLetter;
            litLayer = UIKit.Stretch(UIKit.Node("Éclairé", letterLayer));
            // la date limite reste visible sur le calendrier
            var cr = CalendarRect();   // (1840 illustré : la date limite est entourée sur le semainier)
            if (!Ill) Calendar(litLayer, new Rect(PanelX + cr.x, PanelY + cr.y, cr.width, cr.height), true);

            float w = 720, pad = 30;
            // 2020 : les échos des époques passées, seulement ce qui a réellement été enregistré, en italique sous la demande
            var echoes = Epilogue.Echoes(s, t.Cas);
            var text = UIKit.Label(letterLayer, (t.Cas.replique ?? "") + (string.IsNullOrEmpty(t.Cas.contexte) ? "" : "\n\n" + t.Cas.contexte)
                + (echoes.Count == 0 ? "" : "\n\n<i>" + string.Join(" ", echoes) + "</i>"), Serif, 30, Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.05f);
            text.supportRichText = true;
            // 1960 : la feuille dessinée du monde, à ses proportions ; le texte rapetisse pour y tenir
            var paperArt = Desk("lettre");
            float aspect = paperArt != null ? paperArt.Src.width / paperArt.Src.height : 0;
            if (paperArt != null) w = Mathf.Clamp(470 * aspect, 420, 720);
            // en haut du dessin (trombone, liseré d'avion), une marge en plus avant le nom
            float top = paperArt != null ? 34 : 0;
            float maxText = paperArt != null ? w / aspect - top - 22 - 26 - 16 - 40 : 380;
            float th2 = 0;
            for (int size = 30; size >= (paperArt != null ? 14 : 18); size -= 2)
            {
                text.fontSize = size;
                th2 = UIKit.FitHeight(text, w - 2 * pad);
                if (th2 <= maxText) break;
            }
            float h = paperArt != null ? Mathf.Max(w / aspect, top + 22 + 26 + 16 + th2 + 40) : 22 + 26 + 16 + th2 + 30;
            if (Ill && Reglages.DispositionC && !Choosing && s.Waiting.Contains(t)) h += 84;   // 30 nov. (soir) : la place du rond « Oust », sous le texte

            var holder = UIKit.Stretch(UIKit.Node("Lettre", letterLayer));
            var root = UIKit.Node("Lettre de " + t.Who, holder);
            root.anchorMin = root.anchorMax = new Vector2(0, 1);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(w, h);
            // près du comptoir (23 nov.) : le bas de la feuille au niveau du haut du bordereau, entre le bordereau et le voyageur
            root.anchoredPosition = new Vector2(Ill ? MapX + MapW / 2 : 600, -((Ill ? Mathf.Min(IlCounterTop - 60, MapY + MapH / 2 + 8 + h / 2) : BubbleY) - 8 - h / 2));
            root.localEulerAngles = new Vector3(0, 0, 1.5f);
            if (paperArt != null)
            {
                // le papier dessiné peut être en partie transparent : une feuille blanche dessous, un peu en retrait de ses bords
                UIKit.Stretch(UIKit.Rect(root, "Papier", Color.white).rectTransform, w * 0.05f, h * 0.05f, w * 0.05f, h * 0.05f);
                UIKit.Stretch(MelissaArt.Image(root, paperArt, 0, 0, w, h, "Papier dessiné").rectTransform);
            }
            else
            {
                var shadow = UIKit.Rect(root, "Ombre", new Color(0, 0, 0, 0.18f));
                UIKit.Stretch(shadow.rectTransform, 6, 8, -6, -8);
                UIKit.Stretch(UIKit.Rect(root, "Bord", Ink).rectTransform);
                UIKit.Stretch(UIKit.Rect(root, "Papier", LetterPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
            }
            string who = t.Who + (string.IsNullOrEmpty(t.Cas.metier) ? "" : ", " + t.Cas.metier);
            UIKit.LabelAt(root, who, Ui, 18, LetterInk, pad, top + 22, w - 2 * pad - 40, 26, TextAnchor.MiddleLeft);
            text.transform.SetParent(root, false);
            UIKit.Place(text.rectTransform, pad, top + 22 + 26 + 16, w - 2 * pad, th2);

            OustSurLettre(root, t, w, h);   // 30 nov. (soir, disposition C) : « Oust », le portrait barré, en bas à droite
            var cross = UIKit.Place(UIKit.Node("Fermer la lettre", root), w - 52, top + 14, 36, 36);
            UIKit.Stretch(UIKit.Rect(cross, "Zone", Color.clear, true).rectTransform);
            UIKit.Stretch(UIKit.Label(cross, "×", Ui, 30, LetterInk, TextAnchor.MiddleCenter).rectTransform);
            cross.gameObject.AddComponent<TitleHover>().click = CloseLetter;
        }

        // ---- le bordereau (à la place de la bulle, même position) : en-tête, Pour / Avant / Places, le prix au tampon rouge
        void Guichet(Traveler t)
        {
            // 1960 : le bordereau dessiné du monde, en largeur (même largeur, calé en bas de la place du bordereau) ; le jeu écrit dessus
            var slipArt = Desk("bordereau");
            float bh = slipArt != null ? BubbleW * slipArt.Src.height / slipArt.Src.width : BubbleH;
            var box = UIKit.Place(UIKit.Node("Bordereau", counter ?? room), BubbleX, BubbleY + BubbleH - bh, BubbleW, bh);
            if (slipArt != null)
            {
                var zone = UIKit.Rect(box, "Zone", Color.clear, true);
                UIKit.Stretch(zone.rectTransform);
                UIKit.Stretch(MelissaArt.Image(box, slipArt, 0, 0, BubbleW, bh, "Papier dessiné").rectTransform);
                if (selPax == t) UIKit.Stretch(UIKit.Rect(box, "Choisi", new Color(th.Hi.r, th.Hi.g, th.Hi.b, 0.18f)).rectTransform, 4, 4, 4, 4);
            }
            else
            {
                UIKit.Stretch(UIKit.Rect(box, "Bord", Ink, true).rectTransform);
                var paper = s.Era.id == "1840" ? SlipPaper : Color.white;
                if (selPax == t) paper = Color.Lerp(paper, th.Hi, 0.18f);
                UIKit.Stretch(UIKit.Rect(box, "Papier", paper).rectTransform, 3, 3, 3, 3);
            }

            const float x0 = 16, lw = BubbleW - 32;
            // 1960 : des lignes plus serrées, et la place du tampon (en bas à droite) laissée libre pour « Avant » et « Places »
            float rowY = slipArt != null ? 38 : 44, rowStep = slipArt != null ? Mathf.Min(38, (bh - rowY - 6) / 3) : 38;
            var fam = t.Family ? EraTheme.Family(t.Cas.fil) : EraTheme.Hex("#333333");
            var head = UIKit.LabelAt(box, "BORDEREAU N° " + SlipNumber(t) + " · " + t.Who, Ui, 14, fam, x0, 10, lw, 24, TextAnchor.MiddleLeft);
            // sur une ligne : le texte rapetisse pour les noms longs (« Maître Armand Van Damme »)
            head.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (head.fontSize > 9 && UIKit.FitWidth(head) > lw) head.fontSize--;
            if (slipArt == null) UIKit.Place(UIKit.Rect(box, "Trait", Ink).rectTransform, x0, 36, lw, 2);

            var lines = UIKit.Shape(box, "Pointillés", 0, 0, BubbleW, bh, new Rect(0, 0, BubbleW, bh));
            string city = s.Era.NomVille(t.Ville);
            string[] labels = { "Pour", "Avant", "Places" };
            string[] values = { city, DayAndDate(t.Delai), t.Places.ToString() };
            for (int i = 0; i < 3; i++)
            {
                float y = rowY + i * rowStep;
                // 1960 : « Avant » et « Places » écrits juste après leur mot, à gauche du tampon
                bool beside = slipArt != null && i > 0;
                float vw = beside ? BubbleW * 0.64f - x0 - 60 : lw - 60;
                UIKit.LabelAt(box, labels[i], Ui, 14, EraTheme.Hex("#333333"), x0, y, 70, Mathf.Min(32, rowStep - 2), TextAnchor.MiddleLeft);
                var v = UIKit.LabelAt(box, values[i], Serif, 23, Ink, x0 + 60, y, vw, Mathf.Min(32, rowStep - 2), beside ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                v.resizeTextForBestFit = true; v.resizeTextMinSize = 14; v.resizeTextMaxSize = 23;
                if (beside)
                {
                    // sur une ligne : le texte rapetisse au lieu de passer à la ligne
                    v.resizeTextForBestFit = false;
                    v.horizontalOverflow = HorizontalWrapMode.Overflow;
                    while (v.fontSize > 12 && UIKit.FitWidth(v) > vw) v.fontSize--;
                }
                if (i == 0)
                {
                    // la ville surlignée en bleu clair
                    v.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float mw = Mathf.Min(lw - 60, UIKit.FitWidth(v)) + 10;
                    var mark = UIKit.Rect(box, "Surligné", CityMark);
                    UIKit.Place(mark.rectTransform, x0 + lw - mw + 4, y + 3, mw, Mathf.Min(27, rowStep - 6));
                    mark.transform.SetSiblingIndex(v.transform.GetSiblingIndex());
                }
                if (slipArt == null) lines.Polyline(new[] { new Vector2(x0, y + 35), new Vector2(x0 + lw, y + 35) }, 1.2f, EraTheme.Hex("#555555"), 2, 2.5f);
            }

            // le prix : un tampon rond rouge, un peu penché, le billet et le bonus en petit dessous
            var stamp = UIKit.Node("Tampon du prix", box);
            stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(70, 70);
            // 1960 : sur le rond du bordereau dessiné (en bas à droite)
            stamp.anchoredPosition = slipArt != null ? new Vector2(BubbleW * 0.81f, -(bh * 0.70f)) : new Vector2(BubbleW - 54, -(BubbleH - 50));
            stamp.localEulerAngles = new Vector3(0, 0, 8);
            var stampArt = Decor("objets/tampon_prix");
            if (stampArt != null) UIKit.Stretch(MelissaArt.Image(stamp, stampArt, 0, 0, 70, 70, "Cercle").rectTransform);
            else
            {
                var ring = UIKit.Stretch(UIKit.Node("Cercle", stamp)).gameObject.AddComponent<ShapeGraphic>();
                ring.viewBox = new Rect(0, 0, 70, 70);
                ring.Ring(new Vector2(35, 35), 32, DueRed, 2.5f);
            }
            UIKit.LabelAt(stamp, t.Cas.billet + " F", Serif, 24, DueRed, 0, t.Prime > 0 ? 10 : 18, 70, 30, TextAnchor.MiddleCenter);
            if (t.Prime > 0) UIKit.LabelAt(stamp, "+" + t.Prime, Serif, 16, DueRed, 0, 38, 70, 20, TextAnchor.MiddleCenter);
            // au survol (playtest du 26 nov., proposé) : ce que veut dire le tampon, sur un petit papier crème
            UIKit.Stretch(UIKit.Rect(stamp, "Zone", Color.clear, true).rectTransform);
            var stampTip = Tip(box, StampText(t), stamp.anchoredPosition.x, -stamp.anchoredPosition.y - 38, Ink, true);
            stamp.gameObject.AddComponent<TipHover>().tip = stampTip.gameObject;

            if (t.NightsOnBench > 0) DepuisHier(box, x0, bh - 32);
            Draggable(box, t);

            // l'enveloppe, sur le coin en haut à droite (cachée tant que la lettre est ouverte)
            var env = UIKit.Node("Enveloppe", box);
            env.anchorMin = env.anchorMax = new Vector2(0, 1);
            env.pivot = new Vector2(0.5f, 0.5f);
            env.sizeDelta = new Vector2(52, 36);
            env.anchoredPosition = new Vector2(BubbleW - 14, -2);
            env.localEulerAngles = new Vector3(0, 0, 12);
            UIKit.Stretch(UIKit.Rect(env, "Zone", Color.clear, true).rectTransform);
            var envArt = Desk("enveloppe");
            if (envArt != null) DrawAt(env, envArt, Fit(envArt, -6, -4, 64, 44), "Dessin");
            else
            {
                var eg = UIKit.Stretch(UIKit.Node("Dessin", env)).gameObject.AddComponent<ShapeGraphic>();
                eg.viewBox = new Rect(0, 0, 52, 36);
                eg.Box(2, 2, 48, 32, LetterPaper, Ink, 2.5f);
                eg.Polyline(new[] { new Vector2(3, 4), new Vector2(26, 21), new Vector2(49, 4) }, 2.5f, Ink);
            }
            var ev = env.gameObject.AddComponent<TitleHover>();
            ev.enter = () => env.localScale = Vector3.one * 1.12f;
            ev.exit = () => env.localScale = Vector3.one;
            ev.click = OpenLetter;
            envelope = env.gameObject;
            envelope.SetActive(!letterOpen);

            CounterButtons(t);
        }

        // L'étiquette du tampon du prix (texte proposé, à valider par Sophie).
        public static string StampText(Traveler t) =>
            "billet " + t.Cas.billet + " F" + (t.Prime > 0 ? " · bonus +" + t.Prime + " F s’il arrive à l’heure" : " · pas de bonus");

        // ---- le comptoir entier (refonte de 1840, A) : les bordereaux côte à côte, un peu en éventail, le portrait au-dessus.
        // Un clic choisit le voyageur (il passe au premier plan, sa ville en bleu, sa date en rouge) ; le survol montre sa ville
        // et sa date sans le choisir ; on le glisse sur un véhicule. « Revenez demain » vaut pour le voyageur choisi.
        const float RowX0 = 372, RowX1 = 962, RowSlipW = 150, RowSlipH = 150, RowFaceH = 116, RowBottom = 892;

        void RenderCounterRow()
        {
            slots.Clear();
            envelopes.Clear();
            slipHovers.Clear();
            counter = room;
            var reading = letterOpen ? Reading : null;
            var row = s.Waiting.Where(t => !t.OnBench && (lettersRead.Contains(t) || t == reading)).OrderBy(t => t.Uid).ToList();
            var sel = WaitingRoom.Counter(s);
            if (row.Count == 0)
            {
                if (s.Phase == Phase.Day && !letterOpen)
                    UIKit.LabelAt(room, "Personne au guichet : tout le monde est servi.", Hand, 28, Ink, RowX0, 720, RowX1 - RowX0, 120, TextAnchor.MiddleCenter);
                return;
            }
            int n = row.Count;
            float step = n == 1 ? 0 : Mathf.Min(RowSlipW + 16, (RowX1 - RowX0 - RowSlipW) / (n - 1));
            float x0 = RowX0 + (RowX1 - RowX0 - (RowSlipW + step * (n - 1))) / 2;
            // le voyageur choisi passe devant les autres
            var order = Enumerable.Range(0, n).OrderBy(i => row[i] == sel ? 1 : 0).ToList();
            foreach (int i in order)
            {
                var t = row[i];
                bool lit = t == reading && litLayer != null;
                RowSlip(t, x0 + i * step, t == sel && !letterOpen, lit ? litLayer : room);
            }
            // les deux pancartes du bout du comptoir (26 nov.) : « Oust » renvoie le voyageur choisi (refusé : billet 0, bonus 0),
            // « Revenez demain » l'envoie sur le banc
            if (sel != null && !letterOpen)
                Sign("Oust", 962, 788, -4, true, () => { if (Playing) { StampSlip(WaitingRoom.Counter(s)); Apply(WaitingRoom.Refuse(s, WaitingRoom.Counter(s))); } }, null, OustTip(sel));
            if (sel != null && !letterOpen)
                Sign("Revenez demain", 968, 842, 3, WaitingRoom.CanBench(s, sel, out _), () => { if (Playing) Apply(WaitingRoom.ToBench(s, WaitingRoom.Counter(s))); }, Desk("pancarte_revenez"), BenchTip(sel));
        }

        void RowSlip(Traveler t, float x, bool selected, Transform parent)
        {
            float w = RowSlipW, h = RowSlipH, top = RowBottom - h - RowFaceH;
            var group = UIKit.Place(UIKit.Node("Voyageur " + t.Who, parent), x, top, w, RowFaceH + h);
            slots[t] = new Rect(x, RowBottom - h, w, h);

            // le portrait, posé sur le bordereau
            var a = Face(t);
            var fr = Fit(a, 0, 0, w, RowFaceH + 8, 0.5f, 1f);
            var face = DrawAt(group, a, fr, "Portrait de " + t.Who);
            face.raycastTarget = true;

            // le bordereau, un peu penché (le voyageur choisi : droit, liseré bleu)
            var box = UIKit.Node("Bordereau de " + t.Who, group);
            box.anchorMin = box.anchorMax = new Vector2(0, 1);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(w, h);
            box.anchoredPosition = new Vector2(w / 2, -(RowFaceH + h / 2));
            box.localEulerAngles = new Vector3(0, 0, selected ? 0 : ((t.Uid * 7) % 5 - 2) * 1.3f);
            UIKit.Stretch(UIKit.Rect(box, "Ombre", new Color(0, 0, 0, selected ? 0.28f : 0.15f)).rectTransform, 4, 6, -4, -6);
            UIKit.Stretch(UIKit.Rect(box, "Bord", selected ? CityRing : Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(box, "Papier", selected ? Color.Lerp(SlipPaper, CityMark, 0.25f) : SlipPaper).rectTransform, selected ? 4 : 2.5f, selected ? 4 : 2.5f, selected ? 4 : 2.5f, selected ? 4 : 2.5f);

            const float pad = 9;
            var grey = EraTheme.Hex("#333333");
            UIKit.LabelAt(box, "N° " + SlipNumber(t), Ui, 11, grey, pad, 5, 70, 16, TextAnchor.MiddleLeft);
            var name = UIKit.LabelAt(box, t.Who, Ui, 14, t.Family ? EraTheme.Family(t.Cas.fil) : Ink, pad, 20, w - 2 * pad, 20, TextAnchor.MiddleLeft, FontStyle.Bold);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (name.fontSize > 9 && UIKit.FitWidth(name) > w - 2 * pad) name.fontSize--;
            UIKit.Place(UIKit.Rect(box, "Trait", Ink).rectTransform, pad, 42, w - 2 * pad, 1.5f);

            // Pour : la ville surlignée en bleu ; Avant : la date limite
            UIKit.LabelAt(box, "Pour", Ui, 11, grey, pad, 47, 40, 26, TextAnchor.MiddleLeft);
            var city = UIKit.LabelAt(box, s.Era.NomVille(t.Ville), Serif, 20, Ink, pad + 34, 47, w - 2 * pad - 34, 26, TextAnchor.MiddleRight);
            city.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (city.fontSize > 12 && UIKit.FitWidth(city) > w - 2 * pad - 38) city.fontSize--;
            float mw = UIKit.FitWidth(city) + 8;
            var mark = UIKit.Rect(box, "Surligné", CityMark);
            UIKit.Place(mark.rectTransform, w - pad - mw + 4, 50, mw, 21);
            mark.transform.SetSiblingIndex(city.transform.GetSiblingIndex());
            UIKit.LabelAt(box, "Avant", Ui, 11, grey, pad, 76, 40, 26, TextAnchor.MiddleLeft);
            var due = UIKit.LabelAt(box, DayAndDate(t.Delai), Serif, 18, DueRed, pad + 34, 76, w - 2 * pad - 34, 26, TextAnchor.MiddleRight);
            due.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (due.fontSize > 11 && UIKit.FitWidth(due) > w - 2 * pad - 38) due.fontSize--;

            // en bas : les places (un groupe), « Depuis hier », et le tampon du prix
            float by = 108;
            if (t.Places > 1) UIKit.LabelAt(box, RouteBuilder.Places(t.Places), Ui, 12, Ink, pad, by, 70, 18, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (t.NightsOnBench > 0)
            {
                var tag = UIKit.MakeBox(box, "Depuis hier", pad, by + 20, 70, 16, th.Bad, th.Bad, 0, 0, th.Ink);
                UIKit.Stretch(UIKit.Label(tag.Content, "Depuis hier", Ui, 10, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            }
            var stamp = UIKit.Node("Tampon du prix", box);
            stamp.anchorMin = stamp.anchorMax = new Vector2(0, 1);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(54, 54);
            stamp.anchoredPosition = new Vector2(w - 34, -(h - 29));
            stamp.localEulerAngles = new Vector3(0, 0, 8);
            var ring = UIKit.Stretch(UIKit.Node("Cercle", stamp)).gameObject.AddComponent<ShapeGraphic>();
            ring.viewBox = new Rect(0, 0, 54, 54);
            ring.Ring(new Vector2(27, 27), 25, DueRed, 2.2f);
            UIKit.LabelAt(stamp, t.Cas.billet + " F", Serif, 19, DueRed, 0, t.Prime > 0 ? 7 : 14, 54, 24, TextAnchor.MiddleCenter);
            if (t.Prime > 0) UIKit.LabelAt(stamp, "+" + t.Prime, Serif, 14, DueRed, 0, 29, 54, 17, TextAnchor.MiddleCenter);
            UIKit.Stretch(UIKit.Rect(stamp, "Zone", Color.clear, true).rectTransform);
            var stampTip = Tip(box, StampText(t), stamp.anchoredPosition.x, -stamp.anchoredPosition.y - 30, Ink, true);
            stamp.gameObject.AddComponent<TipHover>().tip = stampTip.gameObject;

            // l'enveloppe, sur le coin : elle rouvre la lettre
            var env = UIKit.Node("Enveloppe", box);
            env.anchorMin = env.anchorMax = new Vector2(0, 1);
            env.pivot = new Vector2(0.5f, 0.5f);
            env.sizeDelta = new Vector2(34, 24);
            env.anchoredPosition = new Vector2(w - 10, 0);
            env.localEulerAngles = new Vector3(0, 0, 12);
            UIKit.Stretch(UIKit.Rect(env, "Zone", Color.clear, true).rectTransform);
            var eg = UIKit.Stretch(UIKit.Node("Dessin", env)).gameObject.AddComponent<ShapeGraphic>();
            eg.viewBox = new Rect(0, 0, 34, 24);
            eg.Box(1.5f, 1.5f, 31, 21, LetterPaper, Ink, 2f);
            eg.Polyline(new[] { new Vector2(2, 3), new Vector2(17, 14), new Vector2(32, 3) }, 2f, Ink);
            var ev = env.gameObject.AddComponent<TitleHover>();
            ev.enter = () => env.localScale = Vector3.one * 1.15f;
            ev.exit = () => env.localScale = Vector3.one;
            ev.click = () => OpenLetterOf(t);
            envelopes[t] = env.gameObject;
            env.gameObject.SetActive(!(letterOpen && Reading == t));

            // au survol : sa ville et sa date limite (sans le choisir) ; le bordereau monte un peu
            var hv = Hover.On(group);
            hv.offset = new Vector2(0, selected ? 6 : 10);
            hv.scale = 1.03f;
            hv.toFront = true;
            if (selected) group.anchoredPosition += new Vector2(0, 8);
            hv.basePos = group.anchoredPosition;
            // 27 nov. : soulevé s'il peut monter dans le trajet survolé sur la carte
            slipHovers[t] = hv;
            if (liftRoute != null && lifted.Contains(t)) hv.lift = Reglages.BordereauSouleve;
            // (pas pendant un glisser : redessiner la carte détruirait ce qu'on tient)
            hv.onEnter = () => { KeepLift(t, true); if (s == null || ghost != null || hold.Card != null || hold.Pax != null || hold.DragFrom != null) return; hoverPax = t; RenderMap(); RenderCash(); };
            hv.onExit = () => { KeepLift(t, false); if (hoverPax != t) return; hoverPax = null; if (s != null && map != null) { RenderMap(); RenderCash(); } };
            Draggable(group, t);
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

        // Les deux pancartes en carton (23 nov.), posées sur le rebord du comptoir juste à droite de la première personne,
        // l'une au-dessus de l'autre, un peu penchées : on clique dessus pour répondre. Elles remplacent la flèche et le X.
        void CounterButtons(Traveler t)
        {
            bool canWait = s.Waiting.Count(o => !o.OnBench) > 1;
            Sign("Attendez un peu", 762, 772, -4, canWait, () => { if (Playing) Apply(WaitingRoom.Wait(s, t)); }, Desk("pancarte_attendez"));
            Sign("Revenez demain", 770, 830, 3, WaitingRoom.CanBench(s, t, out _), () => { if (Playing) Apply(WaitingRoom.ToBench(s, t)); }, Desk("pancarte_revenez"), BenchTip(t));
        }

        static readonly Color Cardboard = EraTheme.Hex("#D9C49C");

        // art : 1960, la pancarte dessinée du monde (son texte est dans le dessin), un peu plus haute que celle en carton
        void Sign(string text, float x, float y, float angle, bool enabled, Action onClick, Art art = null, string tip = null)
        {
            // 1840 illustré (28 nov.) : la pancarte dessinée n'a pas de texte, le jeu l'écrit en Caveat dans sa zone vide (à droite)
            float h = art != null ? (Ill ? 68 : 58) : (Ill ? 58 : 48), w = art != null ? h * art.Src.width / art.Src.height : (Ill ? 214 : 168);
            var rt = PlaceC(UIKit.Node(text, counter ?? room), x, y, w, h);
            var body = UIKit.Stretch(UIKit.Node("Pancarte", rt));
            body.localEulerAngles = new Vector3(0, 0, angle);
            if (art != null)
            {
                UIKit.Stretch(UIKit.Rect(body, "Zone", Color.clear, true).rectTransform);
                UIKit.Stretch(MelissaArt.Image(body, art, 0, 0, w, h, "Dessin").rectTransform);
                if (Ill)
                {
                    var tx = UIKit.LabelAt(body, text, Title, 30, Ink, w * 0.34f, 4, w * 0.62f, h - 8, TextAnchor.MiddleCenter, FontStyle.Bold);
                    tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 16; tx.resizeTextMaxSize = 30;
                }
            }
            else
            {
                UIKit.Stretch(UIKit.Rect(body, "Ombre", new Color(0, 0, 0, 0.2f)).rectTransform, 3, 5, -3, -5);
                UIKit.Stretch(UIKit.Rect(body, "Bord", Ink, true).rectTransform);
                UIKit.Stretch(UIKit.Rect(body, "Carton", s.Era.id == "1840" ? Cardboard : Color.white).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
                UIKit.LabelAt(body, text, Ill ? Title : Hand, Ill ? 32 : 28, Ink, 6, 2, w - 12, h - 4, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            // sur une ligne, écrit en entier : le texte rapetisse s'il le faut
            var hv = Hover.On(rt);
            hv.scale = 1.06f;
            hv.offset = new Vector2(0, 3);
            if (enabled) hv.onClick = onClick;
            else rt.gameObject.AddComponent<CanvasGroup>().alpha = 0.4f;
            // 27 nov. (bloc 2) : au survol, ce que la pancarte va coûter
            if (!string.IsNullOrEmpty(tip)) hv.tip = Tip(rt, tip, w / 2, -4, Ink, true).gameObject;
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
            var benchArt = Desk("banc");
            if (benchArt != null) DrawAt(bench, benchArt, Fit(benchArt, 0, 50, 156, 54, 0.5f, 1f), "Banc dessiné");
            else
            {
                var g = UIKit.Shape(bench, "Dessin provisoire", 0, 30, 156, 74, new Rect(0, 0, 156, 74));
                g.Box(2, 46, 152, 8, Color.white, Ink, 2.5f);
                g.Line(new Vector2(14, 54), new Vector2(14, 74), 3, Ink);
                g.Line(new Vector2(142, 54), new Vector2(142, 74), 3, Ink);
            }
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
        // 1840 illustré (28 nov.) : les portraits en couleur
        // 30 nov. (1960) : un visage tiré parmi ceux de l'époque (Provisoire/1960-illustre/perso) ; un visage fixé reste celui de Melissa
        Art Face(Traveler t)
        {
            int n = s.AssignFace(t);
            // 30 nov. (2020) : un portrait fixé (Lina)
            if (Ill && !string.IsNullOrEmpty(t.Cas.portrait)) { var p = MelissaArt.Illustre(t.Cas.portrait); if (p != null) return p; }
            bool own = Ill && !string.IsNullOrEmpty(s.Era.dossierVisages) && !int.TryParse(t.Cas.visage ?? "", out _);
            return (own ? MelissaArt.Illustre("perso/" + n + "C") : null) ?? MelissaArt.Get("perso/" + n + (Ill ? "C" : th.Portraits));
        }

        // ---- 1960 (26 nov.) : les visuels du monde joué (Essor, Ouverture, Enracinement), Melissa d'abord, sinon le provisoire
        // (Resources/Melissa/1960/<chemin>, puis Resources/Provisoire/1960/<chemin>). Hors de 1960 : null, l'écran garde ses dessins.
        string WorldFolder()
        {
            if (s == null || s.Era.id != "1960") return null;
            switch (s.Monde?.id) { case "A": return "essor"; case "B": return "ouverture"; case "C": return "enracinement"; default: return null; }
        }

        Art Decor(string path)
        {
            var w = WorldFolder();
            return w == null ? null : MelissaArt.Decor("1960", path.Replace("{monde}", w));
        }

        Art Desk(string name) => Decor("bureau/{monde}/" + name);

        // Le cadre d'un dessin dans (x, y, w, h), sans le déformer ; ax, ay : où il se cale (0 = à gauche / en haut).
        static Rect Fit(Art a, float x, float y, float w, float h, float ax = 0.5f, float ay = 0.5f)
        {
            if (a == null) return new Rect(x, y, w, h);
            float k = Mathf.Min(w / a.Src.width, h / a.Src.height), dw = a.Src.width * k, dh = a.Src.height * k;
            return new Rect(x + (w - dw) * ax, y + (h - dh) * ay, dw, dh);
        }

        static RawImage DrawAt(Transform parent, Art a, Rect r, string name) => MelissaArt.Image(parent, a, r.x, r.y, r.width, r.height, name);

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
                ghost = MedallionGhost(t); // 24 nov. : le médaillon, pas d'étiquette de texte
                MoveGhost(e);
                RenderMap();
            };
            p.Move = e =>
            {
                if (hold.Pax != t) return;
                MoveGhost(e);
                // 30 nov. (soir, Gabriel) : lâché sur un véhicule de la cour, il y monte aussi (GameView.Cour.cs)
                Route hr = Ill ? CourRouteUnder(e.position) : null;
                if (hr == null) hr = CourTicketRouteUnder(e.position);   // 30 nov. (soir, bloc 5) : lâché sur un billet de la cour
                bool overMap = map.ToSvg(e.position, out var q);
                if (hr == null && overMap) hr = MapView.NearestRoute(s, t, q, 40);
                DragHint(hr, overMap);
                if (hr != hold.HoverRoute) { hold.HoverRoute = hr; RenderMap(); if (Ill) RenderCour(); if (Ill && Reglages.DispositionC) RenderHand(); }
            };
            // vers un trajet ; 29 nov. (soir, bloc 3) : ou, en 1840 illustré, sur la pancarte « Revenez demain » ou « Oust »
            p.End = e =>
            {
                if (hold.Pax != t) return;
                var r = hold.HoverRoute;
                string sign = Ill ? SignUnder(e) : null;
                EndDrag();
                if (r != null) Apply(BoardFront(t, r));
                else if (sign == "Revenez demain") SignBench(t);
                else if (sign == "Oust") SignOust(t);
                else if (Ill && s.Waiting.Contains(t) && StageXY(e.position).y > IlCounter.y - 80) ReorderCounter(t, StageXY(e.position).x);   // 30 nov. : lâché sur le comptoir
                else RenderAll();
            };
        }

        // 30 nov. (Sophie : « pouvoir réorganiser les personnages de la file, à droite et à gauche ») : l'ordre des voyageurs au
        // comptoir. On glisse un bordereau ou un buste et on le lâche à une autre place du comptoir. Affichage seulement.
        readonly List<int> counterOrder = new List<int>();
        List<Traveler> CounterRow() => s.Waiting.Where(t => !t.OnBench).OrderBy(t => { int i = counterOrder.IndexOf(t.Uid); return i < 0 ? 100000 + t.Uid : i; }).ToList();

        void ReorderCounter(Traveler t, float x)
        {
            var row = CounterRow();
            int n = row.Count;
            if (n < 2 || !row.Contains(t)) { RenderAll(); return; }
            var xs = Enumerable.Range(0, n).Select(i => n <= IlPlaceX.Length ? IlPlaceX[i] : Mathf.Lerp(IlPlaceX[0], IlPlaceX[IlPlaceX.Length - 1], i / (float)(n - 1))).ToList();
            int to = 0;
            for (int i = 1; i < n; i++) if (Mathf.Abs(xs[i] - x) < Mathf.Abs(xs[to] - x)) to = i;
            row.Remove(t);
            row.Insert(Mathf.Clamp(to, 0, row.Count), t);
            counterOrder.Clear();
            counterOrder.AddRange(row.Select(r => r.Uid));
            Sons.Jouer(Son.PapierGlisse);
            RenderAll();
        }

        public void ClickPerson(Traveler t)
        {
            // le matin, guichet fermé (28 nov.) : un clic sur le bordereau ouvre seulement sa lettre
            // 29 nov. (soir, Sophie) : la lettre ne s'ouvre qu'au premier clic ; ensuite, seule l'enveloppe la rouvre
            if (Ill && ChoosingNow && s.Waiting.Contains(t)) { selPax = t; boardable = null; bool first = !lettersRead.Contains(t); if (first) { reopened = t; lettersRead.Add(t); letterOpen = true; } Sons.Jouer(first ? Son.Page : Son.VoyageurChoisi); hoverPax = null; RenderAll(); return; }
            if (!Playing) return;
            selCard = null; hold.Card = null;
            if (armed != null) { var a = armed; armed = null; Apply(DayFlow.PlayAction(s, a, t)); return; }
            // 27 nov. : un bordereau soulevé (il peut monter dans le trajet qu'on vient de survoler) : un clic l'y fait monter
            if (liftRoute != null && lifted.Contains(t) && s.Routes.Contains(liftRoute))
            {
                var r = liftRoute;
                LiftFor(null, false);
                WaitingRoom.Call(s, t);
                selPax = null;
                Apply(BoardFront(t, r));
                return;
            }
            WaitingRoom.Call(s, t); // une personne de la file cliquée passe au guichet
            // comptoir entier (refonte de 1840) : un clic choisit le voyageur, il le reste jusqu'au choix d'un autre
            selPax = Wide ? (s.Waiting.Contains(t) ? t : null) : selPax == t ? null : t;
            // 1840 illustré (écran final) : un clic sur le bordereau choisit le voyageur et ouvre sa lettre
            bool opens = Ill && selPax == t && s.Phase == Phase.Day && !lettersRead.Contains(t);
            if (opens) { reopened = t; lettersRead.Add(t); letterOpen = true; }
            Sons.Jouer(opens ? Son.Page : Son.VoyageurChoisi);
            boardable = null;
            hoverPax = null;
            // pas de consigne à l'écran (23 nov.)
            Say(null);
            RenderAll();
        }

        // Clic sur un rond de place : une place libre fait monter la personne choisie (ou celle du guichet) ; une place prise la fait descendre.
        public void ClickSeat(Route r, Traveler seated)
        {
            if (!Playing) return;
            if (seated != null) { Apply(Sons.SiOk(RouteBuilder.Unboard(s, r, seated), Son.Retirer)); return; }
            // un trajet de correspondance ne prend que ceux qui attendent dans sa ville de départ
            var t = !r.FromBrussels ? RouteBuilder.WaitingAt(s, r.Start).FirstOrDefault() : selPax ?? WaitingRoom.Counter(s);
            if (t == null && !r.FromBrussels) { Say("Personne n’attend de correspondance à " + s.Era.NomVille(r.Start) + ".", true); RenderMsg(); return; }
            if (t == null) { Say("Personne n’attend au guichet.", true); RenderMsg(); return; }
            selPax = null;
            Apply(BoardFront(t, r));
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
            ticketCour = Ill && Reglages.DispositionC;   // 30 nov. (soir) : les billets de la main sont ceux de la cour
            courSeats.Clear(); courTickets.Clear();
            try { RenderHandInner(); } finally { ticketCour = false; }
            CourSeatsFill();   // 30 nov. (soir, bloc 5) : les places du talon (GameView.DispositionC.cs)
        }

        void RenderHandInner()
        {
            if (Choosing && Ill) { IlComposeHand(); IlCasierColonne(); EndHandRender(); return; }   // le matin : la main se compose (28 nov.) ; (disposition C : le tiroir du casier, devant la cour)
            // 24 nov. : un ticket posé quitte la main (il revient si on le retire du trajet)
            var shown = s.Hand.Where(x => !s.CardUsed(x)).ToList();
            // 30 nov. (soir, disposition C, bloc 4) : un billet posé reste dans la cour (avec son tampon), à sa place
            // (30 nov. soir, Sophie : « il ne faut pas changer l'ordre des tickets sous prétexte qu'on en a placé un ») : l'ordre de la main
            if (ticketCour) shown = s.Hand.ToList();
            int n = shown.Count;
            // 4 tickets tiennent en entier ; au-delà, ils rétrécissent pour rester empilés sans se chevaucher
            float gap = TicketStep - TicketH;
            // 1840 illustré (28 nov.) : les 5 tickets empilés en entier dans la colonne de droite, à la largeur de la colonne
            if (Ill) gap = IlTicketGap;
            float kMax = Ill ? IlHand.width / TicketW : 1f;
            float k = n <= 4 && !Ill ? 1f : Mathf.Min(kMax, (HandBottom - HandY - gap * (n - 1)) / (n * TicketH));
            float th2 = TicketH * k, cx = HandX + (Ill ? TicketW * k : TicketW) / 2;
            for (int i = 0; i < n; i++)
            {
                var c = shown[i];
                bool used = ticketCour && s.CardUsed(c), sel = selCard == c || armed == c;
                // 30 nov. (soir, disposition C) : une fiche tenue au-dessus d'un billet de la cour : ce billet s'allume
                if (used && hold.Pax != null && hold.HoverRoute != null && hold.HoverRoute.Legs.Any(l => l.Card == c)) sel = true;
                bool poor = c.Playable && !used && !c.Prepaid && s.FreeMoney < c.Cost;   // 30 nov. (soir) : payé le matin, il n'est jamais « trop cher »
                float cy = HandY + i * (th2 + gap) + th2 / 2;
                // 27 nov. (le voyageur d'abord) : le ticket dit ce qu'il ferait pour le voyageur choisi ; la raison de « pas
                // assez d'argent » passe alors dans son étiquette
                var offer = OfferOf(c);
                var rt = Ticket(hand, c, cx - TicketW / 2, cy - TicketH / 2, TicketW, TicketH, offer == null && ((used && !ticketCour) || poor), offer != null ? null : used ? (ticketCour ? null : "sur un trajet") : poor ? "pas assez d’argent" : null);
                rt.localScale = Vector3.one * k;
                if (Ill) TicketFrame(rt, k, sel);   // 29 nov. (soir) : le ticket tenu a un cadre plus large et plus lumineux
                if (ticketCour && c.Kind == CardKind.Transport) { CourStamp(rt, c); courTickets.Add((c, rt)); }   // 30 nov. (soir, bloc 4) : « POUR Anvers », ou « pose-moi »
                // 29 nov. (bloc 5) : en 1840 illustré, « arrive mercredi » (vert) ou « … · en retard » (rouge), sinon rien
                if (offer != null && Ill) ArrivalOnTicket(rt, c, offer);
                else if (offer != null) TicketNote(rt, offer, selCard == null);
                if (Ill && s.AtRandom.Contains(c)) SuieStamp(rt);   // 29 nov. (bloc 3) : imposé par la Suie
                if (sel)
                {
                    // soulevé (24 nov.) : il sort de 16 px vers la gauche, penche de −2° et prend une ombre douce, sans cadre
                    rt.anchoredPosition += new Vector2(Ill && HandLeft ? 16 : -16, 0);   // (30 nov. : vers la carte, de quel côté qu'elle soit)
                    var sh = rt.Find("Ombre")?.GetComponent<Graphic>();
                    if (sh != null) sh.color = new Color(0, 0, 0, 0.3f);
                }
                else if (selCard != null) DimTicket(rt, 0.55f);   // les autres tickets pâlissent
                // playtest du 26 nov. : une Suie qui vient d'arriver dans la main lâche un nuage de fumée
                if (c.Kind == CardKind.Suie && suieSeen.Add(c) && !Instant) SootPuff(rt, TicketW, TicketH);
                // refonte de 1840 (D) : le trombone, pour garder la carte demain
                if (s.Era.cartesGardees > 0 && c.Playable && s.Phase == Phase.Day) PaperClip(rt, c);
                // survol : le ticket avance de 14 px vers la carte, grossit de 5 %, prend une ombre, passe devant les autres
                var hv = Hover.On(rt);
                hv.offset = new Vector2(Ill && HandLeft ? 14 : -14, 0);
                hv.scale = 1.05f;
                hv.toFront = true;
                hv.shadow = sel ? null : rt.Find("Ombre")?.GetComponent<Graphic>();
                if (sel) hv.restAngle = -2;
                // 30 nov. (soir, Sophie : « le carré lumineux se décale ») : pendant la bulle 14, les billets de la cour ne bougent plus
                if (ticketCour && TutoLive && tutoStep == 14) { hv.scale = 1f; hv.offset = Vector2.zero; }
                if (Ill && Reglages.BulleBillet) hv.tip = TicketTip(rt, c, k, s.AtRandom.Contains(c));   // 29 nov. (bloc 4) : le ticket en mots
                else if (Ill && Reglages.LegendeBillet && c.Kind == CardKind.Transport) hv.tip = LegendTip(rt, true, k);   // 30 nov. : ce que disent les symboles

                var p = Pointer.On(rt.gameObject);
                var card = c;
                // 29 nov. (Sophie : « trop restrictif ») : un clic soulève toujours le ticket, voyageur choisi ou non, et le joueur
                // le pose où il veut ; l’étiquette « arrive … » et l’aperçu au survol disent seulement ce qu’il ferait pour ce voyageur
                p.Click = _ => { if (used) return; if (UseArmedObject(card)) return; ClickCard(card); };   // (posé : c'est son tampon qui répond)
                if (offer != null && offer.Ok)
                {
                    hv.onEnter = () => PreviewOffer(card, offer);
                    hv.onExit = () => PreviewOffer(null, null);
                }
                // 30 nov. (soir, Sophie : « quand on survole un ticket qui a déjà une destination, la route doit faire son effet
                // d'avancée ») : comme au survol de son véhicule
                if (used)
                {
                    var rUsed = RouteOfCard(card);
                    if (rUsed != null)
                    {
                        hv.onEnter = () => { if (s.Routes.Contains(rUsed)) OnHoverTrip(rUsed.Legs, rUsed.End, null); };
                        hv.onExit = () => OnHoverTrip(null, null, null);
                    }
                }
                if (c.Kind == CardKind.Transport && !used)
                {
                    p.Begin = e =>
                    {
                        if (!Playing) return;
                        if (!(Ill && Reglages.ChoixAuClic)) selPax = null;
                        selCard = null;
                        hold.Card = card;
                        hold.LiftTime = Time.unscaledTime;
                        hv.hold = true;
                        dragSource = Dim(rt.gameObject);
                        // 28 nov. : c'est son petit véhicule qui part (son dessin, sinon la vignette du ticket), en haut à droite du
                        // curseur : il ne cache pas la ville visée ; le ticket reste pâle dans la main
                        ghost = VehicleGhost(card);
                        ghostHome = rt;
                        var gs = ghost.sizeDelta * ghost.localScale.x;
                        ghostOffset = new Vector2(gs.x / 2 + 16, gs.y / 2 + 16);
                        MoveGhost(e);
                        Say(null);
                        RenderMap();
                    };
                    p.Move = e =>
                    {
                        if (hold.Card != card) return;
                        MoveGhost(e);
                        if (Hook(card, e.position)) { RenderMap(); if (Ill) RenderCash(); }   // 29 nov. (soir, bloc 5) : la barre d'aperçu du semainier
                    };
                    p.End = e =>
                    {
                        if (hold.Card != card) return;
                        DropVehicle(card, hooked);
                    };
                }
                RegisterTicket(c, rt);   // bloc 4 : un ticket qui vient d'arriver glisse depuis la pioche
            }
            if (n == 0 && !Ill) UIKit.LabelAt(hand, "Ta main est vide.", Hand, 30, th.Muted, HandX, HandY + 60, TicketW, 40);   // (30 nov. soir, Sophie : plus en 1840 illustré)
            EndHandRender();
        }

        // Le trombone (refonte de 1840, D, proposé) : sur le bord haut du ticket, pâle ; un clic l'accroche (la carte reste en
        // main ce soir), un autre le retire. Un seul à la fois : en accrocher un autre déplace le premier.
        void PaperClip(RectTransform ticket, Card c)
        {
            bool kept = s.Kept.Contains(c);
            var rt = UIKit.Node("Trombone de " + c.Name, ticket);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(30, 64);
            rt.anchoredPosition = new Vector2(TicketW - 46, -4);
            rt.localEulerAngles = new Vector3(0, 0, kept ? -8 : 0);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Stretch(UIKit.Node("Dessin", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, 30, 64);
            g.raycastTarget = false;
            var col = kept ? EraTheme.Hex("#4A4F57") : new Color(Ink.r, Ink.g, Ink.b, 0.4f);
            g.Polyline(ClipPath(), kept ? 3f : 2.5f, col);
            var tip = Tip(rt, kept ? "Gardée pour demain" : "Garder pour demain", 15, -2, Ink, true);
            var hv = rt.gameObject.AddComponent<TitleHover>();
            hv.enter = () => { if (tip != null) tip.gameObject.SetActive(true); rt.localScale = Vector3.one * 1.15f; };
            hv.exit = () => { if (tip != null) tip.gameObject.SetActive(false); rt.localScale = Vector3.one; };
            hv.click = () => { if (Playing) Apply(DayFlow.Keep(s, c)); };
        }

        // Un trombone dans un cadre de 30 x 64 : deux boucles l'une dans l'autre.
        static List<Vector2> ClipPath()
        {
            var p = new List<Vector2>();
            void Arc(Vector2 c, float r, float a0, float a1)
            {
                for (int i = 0; i <= 8; i++) { float a = Mathf.Lerp(a0, a1, i / 8f) * Mathf.Deg2Rad; p.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            }
            p.Add(new Vector2(7, 46));
            Arc(new Vector2(15, 12), 8, 180, 360);     // haut de la grande boucle (y vers le bas)
            p.Add(new Vector2(23, 52));
            Arc(new Vector2(17, 52), 6, 0, 180);       // bas
            p.Add(new Vector2(11, 18));
            Arc(new Vector2(15, 18), 4, 180, 360);
            p.Add(new Vector2(19, 44));
            return p;
        }

        // ---- d'où vient la Suie (playtest du 26 nov.)
        readonly HashSet<Card> suieSeen = new HashSet<Card>();
        List<(Vector2 from, int n)> pendingSoot = new List<(Vector2, int)>();

        // Des taches de suie grises, posées sur (w x h), qui gonflent et se dissipent.
        static void SootPuff(Transform parent, float w, float h)
        {
            var rt = UIKit.Stretch(UIKit.Node("Fumée", parent));
            var g = rt.gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, h);
            g.raycastTarget = false;
            var rng = new System.Random(7);
            for (int i = 0; i < 9; i++)
                g.Circle(new Vector2((float)rng.NextDouble() * w, (float)rng.NextDouble() * h), 24 + (float)rng.NextDouble() * 30, new Color(0.17f, 0.17f, 0.17f, 0.55f));
            rt.gameObject.AddComponent<Puff>();
        }

        // Avant le soir : les trajets qui partiront et la Suie qu'ils feront, depuis la place de leur véhicule.
        void NoteSoot()
        {
            pendingSoot.Clear();
            if (Instant) return;
            foreach (var r in s.Routes.Where(x => x.Pax.Count > 0))
            {
                int n = r.Legs.Select(l => l.Card).Distinct().Sum(c => c.Smoke) * s.P.suieParFumee;
                var veh = FindByName("Véhicule du trajet " + r.Id);
                if (n > 0 && veh != null) pendingSoot.Add((dragLayer.InverseTransformPoint(veh.TransformPoint(veh.rect.center)), n));
            }
        }

        // La nuit : la suie de chaque trajet parti vole de son véhicule jusqu'à la tache près de la caisse, qui tressaute.
        IEnumerator SootFx()
        {
            if (pendingSoot.Count == 0) yield break;
            // 27 nov. (bloc 4) : la tache devient une petite carte Suie qui part dans la défausse, dont le compteur monte
            var spot = PileRt;
            if (spot == null) spot = FindByName("Tache de suie");
            if (spot == null) { pendingSoot.Clear(); yield break; }
            Sons.Jouer(Son.Suie);
            Vector2 to = dragLayer.InverseTransformPoint(spot.TransformPoint(spot.rect.center));
            var count = spot.Find("Nombre")?.GetComponent<Text>();
            int shownCount = s.Discard.Count - pendingSoot.Sum(p => p.n);
            if (count != null) count.text = shownCount.ToString();
            var flying = new List<(RectTransform rt, Vector2 from, float delay)>();
            var soots = new List<int>();
            for (int i = 0; i < pendingSoot.Count; i++)
            {
                var blot = Float(UIKit.Node("Suie qui vole", dragLayer));
                blot.sizeDelta = new Vector2(46, 40);
                var suieArt = Ill ? MelissaArt.Illustre(SuieIcon) : null;
                if (suieArt != null)
                {
                    // 29 nov. (bloc 2) : en 1840 illustré, la Suie qui vole est le nuage du compteur, pas une tache noire
                    var tache = UIKit.Stretch(UIKit.Node("Tache", blot));
                    DrawAt(tache, suieArt, Fit(suieArt, 0, 0, 46, 40), "Nuage").raycastTarget = false;
                }
                else
                {
                    var g = UIKit.Stretch(UIKit.Node("Tache", blot)).gameObject.AddComponent<ShapeGraphic>();
                    g.viewBox = new Rect(0, 0, 46, 40);
                    var c = new Vector2(23, 20);
                    g.Circle(c, 12, EraTheme.Hex("#2B2B2B"));
                    foreach (var (dx, dy, rr) in new[] { (-10f, -6f, 6f), (10f, -8f, 5f), (11f, 7f, 6f), (-9f, 9f, 5f) })
                        g.Circle(c + new Vector2(dx, dy), rr, EraTheme.Hex("#2B2B2B"));
                }
                UIKit.Stretch(UIKit.Label(blot, "+" + pendingSoot[i].n, Ui, 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                blot.anchoredPosition = pendingSoot[i].from;
                // la carte Suie qu'elle devient à mi-chemin
                var card = MiniSuie();
                card.SetParent(blot, false);
                card.anchoredPosition = Vector2.zero;
                card.gameObject.SetActive(false);
                flying.Add((blot, pendingSoot[i].from, i * 0.25f));
                soots.Add(pendingSoot[i].n);
            }
            pendingSoot.Clear();
            float t0 = Time.unscaledTime, dur = 0.8f, end = flying[flying.Count - 1].delay + dur;
            skipStep = false;
            while (Time.unscaledTime - t0 < end && !Skipping)
            {
                float now = Time.unscaledTime - t0;
                for (int fi = 0; fi < flying.Count; fi++)
                {
                    var f = flying[fi];
                    if (f.rt == null) continue;
                    float k = Mathf.Clamp01((now - f.delay) / dur), e = k * k * (3 - 2 * k);
                    f.rt.anchoredPosition = Vector2.Lerp(f.from, to, e) + new Vector2(0, Mathf.Sin(e * Mathf.PI) * 70);
                    f.rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.8f, e);
                    // à mi-chemin, la tache devient une carte Suie
                    if (e > 0.5f)
                        foreach (Transform ch in f.rt) ch.gameObject.SetActive(ch.name == "Carte Suie qui vole");
                    if (k >= 1)
                    {
                        UnityEngine.Object.Destroy(f.rt.gameObject);
                        if (spot != null && spot.GetComponent<Jolt>() == null) spot.gameObject.AddComponent<Jolt>();
                        shownCount += soots[fi];
                        if (count != null) count.text = shownCount.ToString();
                    }
                }
                yield return null;
            }
            foreach (var f in flying) if (f.rt != null) UnityEngine.Object.Destroy(f.rt.gameObject);
            if (count != null) count.text = s.Discard.Count.ToString();
        }

        // Dessins des tickets de 1840 de Melissa, par nom de transport (dossier « ticket_vehicule »).
        static readonly Dictionary<string, string> TicketFiles = new Dictionary<string, string>
        {
            ["Diligence"] = "diligence", ["Cavalier"] = "cvalier", ["Messager"] = "messager", ["Malle-poste"] = "malleposte",
            ["Voilier"] = "voilier", ["Bateau à vapeur"] = "bateauvapeur", ["Train à vapeur"] = "trainvapeur"
        };

        Dictionary<string, Art> ticketArt;

        // 1960 et 2020 (26 nov.) : par le nom d'image de la carte, chez Melissa (tickets <année>) d'abord, sinon en provisoire.
        Art TicketArt(Card c)
        {
            if (c.Kind != CardKind.Transport) return null;
            if (!string.IsNullOrEmpty(c.T.image) && s != null) return MelissaArt.Ticket(passageEra ?? s.Era.id, c.T.image);   // (passageEra : l'écran du passage dessine l'ancien deck)
            if (!TicketFiles.TryGetValue(c.Name, out var file)) return null;
            if (ticketArt == null) ticketArt = MelissaArt.All("ticket_vehicule");
            return ticketArt.TryGetValue(file, out var a) ? a : null;
        }

        // Le cadre où poser un dessin de ticket dans w x h : tout le cadre si les proportions sont proches (tickets de Melissa),
        // sinon centré sans le déformer (tickets provisoires, plus hauts).
        static Rect TicketFit(Art art, float w, float h)
        {
            float a = art.Src.width / Mathf.Max(1, art.Src.height), r = w / h;
            if (Mathf.Abs(a - r) / r < 0.08f) return new Rect(0, 0, w, h);
            if (a < r) { float dw = h * a; return new Rect((w - dw) / 2, 0, dw, h); }
            float dh = w / a;
            return new Rect(0, (h - dh) / 2, w, dh);
        }

        // Un ticket (446 x 168) : le dessin de Melissa, ses caractéristiques dans la case de gauche.
        // Sans dessin (actions, Suie, messager), un ticket dessiné en code. Centré, pour grossir sur place.
        RectTransform Ticket(Transform parent, Card c, float x, float y, float w, float h, bool dim, string tag)
        {
            var rt = PlaceC(UIKit.Node("Carte " + c.Name, parent), x, y, w, h);
            var art = TicketArt(c) ?? SpecialArt(c);
            Rect info; // case de gauche, en repère du ticket
            Rect drawn = new Rect(4, 4, w - 8, h - 8);   // le ticket dessiné (pour placer l'illustration à droite du talon)
            if (art != null)
            {
                var fit = TicketFit(art, w, h);
                var shadow = MelissaArt.Image(rt, art, 0, 0, w, h, "Ombre");
                UIKit.Stretch(shadow.rectTransform, fit.x - 6, fit.y + 8, w - fit.xMax + 6, h - fit.yMax - 8);
                shadow.color = Color.clear;
                var img = MelissaArt.Image(rt, art, 0, 0, w, h, c.Name);
                UIKit.Stretch(img.rectTransform, fit.x, fit.y, w - fit.xMax, h - fit.yMax);
                img.raycastTarget = true;
                var p0 = MelissaArt.Map(art, new Vector2(art.Info.xMin, art.Info.yMin), fit.x, fit.y, fit.width, fit.height);
                var p1 = MelissaArt.Map(art, new Vector2(art.Info.xMax, art.Info.yMax), fit.x, fit.y, fit.width, fit.height);
                info = new Rect(p0.x, p0.y, p1.x - p0.x, p1.y - p0.y);
                drawn = fit;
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
                UIKit.LabelAt(rt, c.Name, Hand, 38, ink, 160, 14, w - 176, 46, TextAnchor.MiddleLeft, HandStyle);
                var tx = UIKit.LabelAt(rt, text, Hand, 24, ink, 160, 60, w - 176, h - 74);
                tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 14; tx.resizeTextMaxSize = 24;
            }

            // l'illustration : à droite du talon, jusqu'au bord du ticket dessiné
            var pic = new Rect(info.xMax + 6, info.y, drawn.xMax - 8 - (info.xMax + 6), info.height);
            // caractéristiques : 29 nov., chacune à sa place (frais, places, vitesse, fumée : TicketStats)
            if (c.Kind == CardKind.Transport) TicketStats(rt, c, info, pic, w);
            else
            {
                string stats = c.Kind == CardKind.Action ? "Spéciale" : "Suie";   // 29 nov. (soir) : « Spéciale », sans frais (avant : « Action · 0 F »)
                var st = UIKit.LabelAt(rt, stats, Hand, 22, Ink, info.x + 6, info.y + 4, info.width - 12, info.height - 8, TextAnchor.MiddleCenter, HandStyle);
                st.lineSpacing = 0.9f;
                st.resizeTextForBestFit = true; st.resizeTextMinSize = 12; st.resizeTextMaxSize = 22;
                st.verticalOverflow = VerticalWrapMode.Truncate;
            }

            Macaron(rt, c, pic);   // 28 nov. (soir) : un ticket amélioré porte son macaron (29 nov. : en haut à gauche de l'illustration)
            if (tag != null)
            {
                var tg = UIKit.MakeBox(rt, "Repère", w - 190, h - 36, 170, 26, th.Hi, th.Ink, 2, 0, th.Ink);
                UIKit.Stretch(UIKit.Label(tg.Content, tag, Ui, 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            }
            if (dim) DimTicket(rt, 0.55f);
            return rt;
        }

        // ---------------------------------------------------------------- les trajets sur la carte (24 nov.)

        string litDest;        // destination du trajet survolé (cercle bleu)
        Traveler calFocus;     // voyageur survolé : sa date limite (et sa descente, pour une correspondance) sur le calendrier

        // Survol d'un véhicule ou d'un médaillon : son trajet s'éclaire, sa destination prend le cercle bleu, le reste pâlit.
        void OnHoverTrip(List<Leg> legs, string dest, Traveler p)
        {
            if (ghost != null || s == null) return;
            LiftFor(legs != null ? s.Routes.FirstOrDefault(r => r.Legs == legs) : null, legs == null);
            hold.LitLegs = legs;
            litDest = dest;
            calFocus = p;
            map.Highlight(s, th, legs, dest);
            RenderCash();
        }

        // Le jour (soir) où un passager d'un trajet descend : à sa ville, ou au terminus.
        int StopDay(Traveler p)
        {
            var r = s.Routes.FirstOrDefault(x => x.Pax.Contains(p));
            if (r != null) return RouteBuilder.Arrival(s, r, RouteBuilder.StopCity(r, p));
            var tr = s.Trips.FirstOrDefault(x => x.P == p);
            return tr != null ? tr.ArrivalDay : -1;
        }

        // Un point de l'écran, en coordonnées de la scène 1600 x 900 (coin en haut à gauche).
        Vector2 StageXY(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, screen, null, out var local);
            return new Vector2(local.x + SW / 2, SH / 2 - local.y);
        }

        static readonly Rect BenchZone = new Rect(970, 590, 170, 120), CounterZone = new Rect(0, 620, 1125, 280);

        // On attrape le médaillon d'un passager et on le glisse jusqu'au comptoir (il retourne dans la file) ou au banc.
        // Pendant le glisser, son trajet pâlit ; lâché ailleurs, il revient à sa place. Un simple clic ne fait rien.
        void OnPaxDrag(Route r, Traveler t, PointerEventData e, int phase)
        {
            if (phase == 0)
            {
                if (!Playing || ghost != null) return;
                hold.DragFrom = r;
                hold.LitLegs = null; litDest = null; calFocus = null;
                ghost = MedallionGhost(t);
                MoveGhost(e);
                // pas de RenderMap ici : il détruirait le médaillon qu'on tient, et le glisser s'arrêterait
                map.Pale(s, th, r.Legs);
                return;
            }
            if (hold.DragFrom != r || ghost == null) return;
            if (phase == 1) { MoveGhost(e); return; }
            var at = StageXY(e.position);
            EndDrag();
            hold.DragFrom = null;
            if (BenchZone.Contains(at))
            {
                var back = Sons.SiOk(RouteBuilder.Unboard(s, r, t), Son.Retirer);
                if (back.Ok) WaitingRoom.ToBench(s, t);
                Apply(back);
            }
            else if (CounterZone.Contains(at)) Apply(Sons.SiOk(RouteBuilder.Unboard(s, r, t), Son.Retirer));
            else RenderAll();
        }

        RectTransform MedallionGhost(Traveler t)
        {
            const float d = 34;
            var rt = Float(UIKit.Node("Médaillon tenu", dragLayer));
            rt.sizeDelta = new Vector2(d, d);
            var g = UIKit.Stretch(UIKit.Node("Rond", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            g.Circle(new Vector2(d / 2, d / 2), d / 2 - 1, Color.white);
            g.Ring(new Vector2(d / 2, d / 2), d / 2 - 2, Ink, 3);
            var face = Face(t);
            if (face != null)
            {
                float m = d - 7;
                var mask = UIKit.Stretch(UIKit.Node("Masque", rt), 3.5f, 3.5f, 3.5f, 3.5f);
                var mg = mask.gameObject.AddComponent<ShapeGraphic>();
                mg.viewBox = new Rect(0, 0, m, m);
                mg.Circle(new Vector2(m / 2, m / 2), m / 2, Color.white);
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                MelissaArt.FaceIn(mask, face, m);
            }
            ghostOffset = Vector2.zero;
            return rt;
        }

        // Le véhicule d'un trajet du jour, glissé jusqu'à la main : son dernier ticket revient dans la main (à la place du « × »).
        Route vehicleFrom;
        void OnVehicleDrag(Route r, PointerEventData e, int phase)
        {
            if (phase == 0)
            {
                if (!Playing || ghost != null || r.Legs.Count == 0) return;
                vehicleFrom = r;
                ghost = Vignette(r.Legs[r.Legs.Count - 1].Card);
                ghostOffset = Vector2.zero;
                hold.DragFrom = r;
                MoveGhost(e);
                map.Pale(s, th, r.Legs);
                return;
            }
            if (vehicleFrom != r || ghost == null) return;
            if (phase == 1) { MoveGhost(e); return; }
            var at = StageXY(e.position);
            EndDrag();
            hold.DragFrom = null;
            vehicleFrom = null;
            if (at.x >= HandX - 20 && at.y < HandBottom + 20) Apply(Sons.SiOk(RouteBuilder.Cut(s, r, r.Legs.Count - 1), Son.Retirer));
            else if (Ill && Reglages.DispositionC && map.ToSvg(e.position, out var q)) MoveRoute(r, q);   // 30 nov. (soir) : le déplacer
            else RenderAll();
        }

        // ---------------------------------------------------------------- le retour visuel quand un voyageur monte (24 nov.)

        bool boardFx, skipFx;
        public bool BoardFxRunning => boardFx;
        public bool Instant;   // pour le robot des tests : pas de séquence quand un voyageur monte

        // Après une pose : le « tac » d'encre sur le tronçon, qui s'épaissit un instant.
        void InkTap(TronconData e)
        {
            if (map == null || e == null) return;
            ctl.StartCoroutine(InkTapFx(e));
        }

        IEnumerator InkTapFx(TronconData e)
        {
            var mid = MapView.Along(MapView.EdgePts(s.Era, e), 0.5f);
            Vector2 at = dragLayer.InverseTransformPoint(map.Inner.TransformPoint(new Vector3(map.Inner.rect.xMin + mid.x, map.Inner.rect.yMax - mid.y, 0)));
            var blot = Float(UIKit.Node("Tac d'encre", dragLayer));
            blot.sizeDelta = new Vector2(40, 40);
            blot.anchoredPosition = at;
            var g = UIKit.Stretch(UIKit.Node("Encre", blot)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, 40, 40);
            g.Ring(new Vector2(20, 20), 14, Ink, 3);
            for (int k = 0; k < 6; k++) { float a = k * 1.05f + 0.3f; g.Circle(new Vector2(20, 20) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18, 2, Ink); }
            hold.Flash = e.cle;
            RenderMap();
            var cg = Group(blot.gameObject);
            cg.blocksRaycasts = false;
            for (float t = 0; t < 1; )
            {
                t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.35f);
                blot.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.3f, t);
                cg.alpha = 1 - t * t;
                yield return null;
            }
            UnityEngine.Object.Destroy(blot.gameObject);
            if (hold.Flash == e.cle) { hold.Flash = null; if (map != null) RenderMap(); }
        }

        // Le voyageur du guichet vient de monter : un trait de plume coche « Pour » sur son bordereau, qui se plie et glisse sous
        // le comptoir ; son médaillon vole du comptoir jusqu'au véhicule. Puis le suivant entre. Environ 1 s ; un clic passe.
        void BoardFx(Traveler t, Route r)
        {
            // 29 nov. (soir, Sophie) : plus de séquence en 1840 illustré (« l'animation chelou qui fait descendre la tête ») :
            // le voyageur monte tout de suite ; le véhicule garde son petit signe (le gain qui monte, « Complet ! »)
            if (t == null || r == null || boardFx || Instant || Ill) return;
            ctl.StartCoroutine(BoardFxRun(t, r));
        }

        public void SkipFx() { if (boardFx) skipFx = true; if (rolling) skipRoll = true; SkipNightStep(); }
        const float DepartPause = 1f;

        IEnumerator BoardFxRun(Traveler t, Route r)
        {
            boardFx = true; skipFx = false;
            // comptoir entier (refonte de 1840) : le bordereau part de sa place, les autres restent visibles
            bool wide = Wide && slots.ContainsKey(t);
            var sr = wide ? slots[t] : new Rect(BubbleX, BubbleY, BubbleW, BubbleH);
            var roomCg = Group(room.gameObject);
            if (!wide) roomCg.alpha = 0;   // le suivant n'entre qu'à la fin
            // une copie du bordereau, à sa place
            // (pivot en bas : il se plie vers le comptoir)
            var slip = UIKit.Node("Bordereau qui part", board);
            slip.anchorMin = slip.anchorMax = new Vector2(0, 1);
            slip.pivot = new Vector2(0.5f, 0f);
            slip.sizeDelta = new Vector2(sr.width, sr.height);
            slip.anchoredPosition = new Vector2(sr.x + sr.width / 2, -sr.yMax);
            UIKit.Stretch(UIKit.Rect(slip, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(slip, "Papier", s.Era.id == "1840" ? SlipPaper : Color.white).rectTransform, 3, 3, 3, 3);
            Vector2[] check;
            if (wide)
            {
                UIKit.LabelAt(slip, t.Who, Ui, 12, EraTheme.Hex("#333333"), 9, 14, sr.width - 18, 20, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Place(UIKit.Rect(slip, "Trait", Ink).rectTransform, 9, 42, sr.width - 18, 1.5f);
                UIKit.LabelAt(slip, s.Era.NomVille(t.Ville), Serif, 20, Ink, 9, 47, sr.width - 18, 26, TextAnchor.MiddleRight);
                UIKit.LabelAt(slip, DayAndDate(t.Delai), Serif, 18, DueRed, 9, 76, sr.width - 18, 26, TextAnchor.MiddleRight);
                check = new[] { new Vector2(14, 58), new Vector2(24, 68), new Vector2(44, 46) };
            }
            else
            {
                UIKit.LabelAt(slip, "BORDEREAU N° " + SlipNumber(t) + " · " + t.Who, Ui, 11, EraTheme.Hex("#333333"), 16, 10, BubbleW - 32, 24, TextAnchor.MiddleLeft);
                UIKit.Place(UIKit.Rect(slip, "Trait", Ink).rectTransform, 16, 36, BubbleW - 32, 2);
                string[] labels = { "Pour", "Avant", "Places" };
                string[] values = { s.Era.NomVille(t.Ville), DayAndDate(t.Delai), t.Places.ToString() };
                for (int i = 0; i < 3; i++)
                {
                    UIKit.LabelAt(slip, labels[i], Ui, 14, EraTheme.Hex("#333333"), 16, 44 + i * 38, 70, 32, TextAnchor.MiddleLeft);
                    UIKit.LabelAt(slip, values[i], Serif, 23, Ink, 76, 44 + i * 38, BubbleW - 92, 32, TextAnchor.MiddleRight);
                }
                check = new[] { new Vector2(60, 62), new Vector2(70, 72), new Vector2(92, 48) };
            }
            var pen = UIKit.Shape(slip, "Coche", 0, 0, sr.width, sr.height, new Rect(0, 0, sr.width, sr.height));

            // le médaillon, du comptoir jusqu'au véhicule
            var med = MedallionGhost(t);
            med.SetParent(dragLayer, false);
            var fromXY = wide ? new Vector2(sr.center.x, sr.y - 50) : new Vector2(680, 760);
            Vector2 from = dragLayer.InverseTransformPoint(board.TransformPoint(new Vector3(fromXY.x - SW / 2, SH / 2 - fromXY.y, 0)));
            var veh = FindByName("Véhicule du trajet " + r.Id);
            Vector2 to = veh != null ? (Vector2)dragLayer.InverseTransformPoint(veh.TransformPoint(veh.rect.center)) : from;
            med.anchoredPosition = from;
            med.gameObject.SetActive(false);

            float total = 1.05f, t0 = Time.unscaledTime;
            while (true)
            {
                float k = skipFx ? 1 : Mathf.Clamp01((Time.unscaledTime - t0) / total);
                float time = k * total;
                // 0 à 0,3 s : le trait de plume
                float pk = Mathf.Clamp01(time / 0.3f);
                pen.Clear();
                if (pk > 0) pen.Polyline(PartOf(check, pk), 3, Ink);
                // 0,3 à 0,65 s : il se plie et glisse sous le comptoir
                float fk = Mathf.Clamp01((time - 0.3f) / 0.35f);
                slip.localScale = new Vector3(1, Mathf.Lerp(1, 0.08f, fk), 1);
                slip.anchoredPosition = new Vector2(sr.x + sr.width / 2, -sr.yMax - 40 * fk);
                // 0,4 à 1 s : le médaillon vole jusqu'au véhicule
                float mk = Mathf.Clamp01((time - 0.4f) / 0.6f);
                med.gameObject.SetActive(mk > 0 && mk < 1);
                float e = mk * mk * (3 - 2 * mk);
                med.anchoredPosition = Vector2.Lerp(from, to, e) + new Vector2(0, Mathf.Sin(e * Mathf.PI) * 80);
                if (k >= 1) break;
                yield return null;
            }
            UnityEngine.Object.Destroy(slip.gameObject);
            UnityEngine.Object.Destroy(med.gameObject);
            // playtest du 26 nov. : le temps de voir le départ (environ 1 s, à régler) avant que le suivant entre ; un clic passe
            for (float wait = 0; wait < DepartPause && !skipFx; wait += Time.unscaledDeltaTime) yield return null;
            // le voyageur suivant entre
            for (float a = 0; a < 1; )
            {
                a = skipFx ? 1 : Mathf.Min(1, a + Time.unscaledDeltaTime / 0.2f);
                roomCg.alpha = a;
                yield return null;
            }
            roomCg.alpha = 1;
            boardFx = false; skipFx = false;
        }

        // Le CanvasGroup d'un objet, ajouté s'il manque (pas de « ?? » : Unity renvoie un faux nul que « ?? » ne voit pas).
        static CanvasGroup Group(GameObject go)
        {
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            return cg;
        }

        // Le début d'un tracé (0..1 de sa longueur).
        static List<Vector2> PartOf(Vector2[] p, float k)
        {
            float tot = 0;
            for (int i = 1; i < p.Length; i++) tot += Vector2.Distance(p[i - 1], p[i]);
            float left = tot * k;
            var o = new List<Vector2> { p[0] };
            for (int i = 1; i < p.Length && left > 0; i++)
            {
                float l = Vector2.Distance(p[i - 1], p[i]);
                o.Add(l <= left ? p[i] : Vector2.Lerp(p[i - 1], p[i], left / l));
                left -= l;
            }
            return o;
        }

        // Après une montée : si c'était la personne du guichet, la petite séquence ; sinon rien.
        void AfterBoard(Traveler wasFront)
        {
            if (wasFront == null || s == null) return;
            var r = s.Routes.FirstOrDefault(x => x.Pax.Contains(wasFront));
            if (r != null) BoardFx(wasFront, r);
        }

        // ---------------------------------------------------------------- poser un ticket sur une ville (23 nov.)

        CityTarget hooked;      // la ville accrochée par l'aimant, avec son tronçon
        Vector2 ghostOffset;    // décalage de ce qu'on glisse par rapport au curseur

        // L'aimant : la ville possible la plus proche du pointeur (réglage aimantVille, en px de la scène). Vrai si ça a changé.
        bool Hook(Card card, Vector2 screen)
        {
            CityTarget t = null;
            if (map.ToSvg(screen, out var q)) t = NearestTarget(card, q);
            bool changed = (t?.City != hooked?.City) || (t?.Edge != hooked?.Edge) || (t?.IsEdge != hooked?.IsEdge);
            hooked = t;
            hold.Hooked = t;
            hold.HoverCity = t?.City;
            hold.HoverEdge = t?.Edge?.cle;
            return changed;
        }

        // L'aimant (24 nov.) : une ville à moins de aimantVille px (au-delà de son rond), un tronçon à moins de 25 px.
        CityTarget NearestTarget(Card card, Vector2 q)
        {
            float k = Mathf.Max(0.01f, map.PixelsPerUnit);
            return MapView.NearestTarget(s, card, q, s.P.aimantVille / k, 25f / k, hold.Card == card ? hold.Targets : null);
        }

        Result PlaceOn(Card card, CityTarget t)
        {
            if (t.Locked) return Result.No("La ligne " + s.Era.NomVille(t.Edge.a) + "–" + s.Era.NomVille(t.Edge.b) + " n’existe pas encore : elle s’achète le vendredi (" + t.Edge.amelioration + " F).");
            // 28 nov. : la pose seule ; le joueur fait monter le voyageur ensuite (bordereau glissé, ou clic sur le véhicule)
            // 29 nov. (soir, Sophie) : sauf le voyageur choisi, qui monte tout seul si le trajet passe par sa ville et a la place.
            // Personne d'autre ne monte automatiquement.
            var chosen = Chosen;
            var r = RouteBuilder.PlaceFit(s, card, t.Fit);
            if (r.Ok) foreach (var e in t.Fit.Path) InkTap(e);
            if (r.Ok) MoneyFloat(-card.Cost);   // 29 nov. (soir) : on voit l'argent baisser
            if (r.Ok) Sons.Jouer(Son.TicketPose);
            if (r.Ok && chosen != null && s.Waiting.Contains(chosen))
            {
                var last = t.Fit.Path.Count > 0 ? t.Fit.Path[t.Fit.Path.Count - 1] : null;
                var route = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == card && l.Edge == last));
                if (route != null)
                {
                    var k = RouteBuilder.CheckPax(s, chosen, route);
                    if (k.Ok && !k.WrongCity) BoardFront(chosen, route);
                }
            }
            return r;
        }

        Traveler pendingBoard;   // la personne du guichet vient de monter : la séquence démarre une fois l'écran redessiné

        Result BoardFront(Traveler t, Route r)
        {
            var front = WaitingRoom.Counter(s);
            int? gain0 = GainBefore(r);
            var res = RouteBuilder.Board(s, t, r);
            if (res.Ok) Sons.Jouer(Son.Monter, 0.08f);   // après le bruit du ticket posé, quand le voyageur choisi monte tout seul
            if (res.Ok) NoteBoarded(r, gain0);
            if (res.Ok) pendingWarn = t;
            if (res.Ok && t == front) pendingBoard = t;
            return res;
        }

        // Deux clics : tant qu'un ticket est soulevé, l'aimant suit la souris sur la carte (appelé à chaque image).
        public void Tick()
        {
            TickGlisse();   // 30 nov. (soir, disposition C) : la glissière du matin
            TutoTick();   // 30 nov. : le tutoriel de 1840 (Tutoriel.cs)
            // tant qu'un ticket est tenu, les ronds à la plume se dessinent et les pointillés avancent
            if (hold.Card != null && map != null && s != null) map.DrawTargets(s, th, hold, Time.unscaledTime);
            // 29 nov. (soir, bloc 3) : le fil rouge vers la ville du voyageur choisi (ou survolé), tant qu'on ne tient rien
            if (map != null && s != null)
                // (29 nov. soir, Sophie : au survol d'un perso, n'importe quand, son chemin s'anime ; sinon le voyageur cliqué)
                map.DrawThread(s, s.Phase != Phase.Day || nightFlow || ghost != null ? null
                    : hoverPax ?? (!Choosing && hold.Card == null ? (letterOpen ? Reading : Chosen) : null), Time.unscaledTime);
            TickTripCard();
            TickVoidClick();
            TickLift();
            TickTiroir();   // 30 nov. : le tiroir des billets (GameView.Tiroir.cs)
            if (!Playing || selCard == null || ghost != null || map == null) return;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) return;
            if (Hook(selCard, m.position.ReadValue())) { RenderMap(); if (Ill) RenderCash(); }
        }

        // La vignette du glisser : le dessin du ticket (cheval, voilier…), sans sa case de chiffres.
        RectTransform Vignette(Card c)
        {
            var art = TicketArt(c);
            if (art == null)
            {
                // sans dessin : le ticket entier, en tout petit
                var t = Float(Ticket(dragLayer, c, 0, 0, TicketW, TicketH, false, null));
                t.localScale = Vector3.one * 0.3f;
                return t;
            }
            // le dessin occupe la partie droite du ticket (dans le fichier de Melissa : de x = 740 au bord, à 6 % des bords)
            float u0 = Mathf.Clamp01((740 - art.Src.x) / art.Src.width), u1 = 0.97f, v0 = 0.1f, v1 = 0.9f;
            float aspect = (u1 - u0) * art.Src.width / ((v1 - v0) * art.Src.height);
            const float h = 30;   // une petite vignette, à peu près 40 x 30 (24 nov.)
            float w = h * aspect;
            var rt = Float(UIKit.Node("Vignette " + c.Name, dragLayer));
            rt.sizeDelta = new Vector2(w + 6, h + 6);
            UIKit.Stretch(UIKit.Rect(rt, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 4, 6, -4, -6);
            UIKit.Stretch(UIKit.Rect(rt, "Bord", Ink).rectTransform);
            var img = UIKit.Stretch(UIKit.Node("Dessin", rt), 3, 3, 3, 3).gameObject.AddComponent<RawImage>();
            img.texture = art.Tex;
            img.uvRect = new Rect(u0, v0, u1 - u0, v1 - v0);
            img.raycastTarget = false;
            rt.localRotation = Quaternion.Euler(0, 0, 4);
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
            if (!(Ill && Reglages.ChoixAuClic)) selPax = null;   // 29 nov. (soir) : un billet s'ajoute au voyageur choisi
            nopeCard = c;
            switch (c.Kind)
            {
                case CardKind.Transport:
                    if (s.CardUsed(c)) { Say("Ce ticket est déjà sur un trajet. Clique son étiquette sur la carte pour le retirer.", true); break; }
                    // un clic soulève le ticket ; un nouveau clic le repose
                    selCard = selCard == c ? null : c;
                    Sons.Jouer(selCard != null ? Son.TicketPrend : Son.TicketRepose);
                    hold.Card = selCard;
                    hold.LiftTime = Time.unscaledTime;
                    hooked = null; hold.Hooked = null; hold.HoverCity = null; hold.HoverEdge = null;
                    // pas de consigne à l'écran (23 nov.) : seulement la raison si le ticket ne va nulle part
                    if (selCard != null && MapView.Targets(s, c).Count == 0) Say(WhyNowhere(c), true);
                    else Say(null);
                    break;
                case CardKind.Action:
                    selCard = null; hold.Card = null;
                    if (Boutique.OnRoute(c))
                    {
                        armed = armed == c ? null : c;
                        Say(armed != null ? c.Name + " : clique le véhicule d’un trajet posé aujourd’hui." : null);
                        break;
                    }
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
            // 29 nov. (soir) : un clic sur la carte sans rien en main ni voyageur choisi : le véhicule cliqué est oublié
            if (Ill && Reglages.ChoixAuClic && selCard == null && selPax == null && (boardable != null || tripCard != null)) { boardable = null; CloseTripCard(); RenderAll(); return; }
            if (selCard != null)
            {
                // un clic sur une ville possible pose le ticket ; un clic dans le vide le repose dans la main
                var t = NearestTarget(selCard, q);
                var c = selCard;
                nopeCard = c;
                selCard = null; hold.Card = null; hooked = null; hold.Hooked = null; hold.HoverCity = null; hold.HoverEdge = null;
                if (t == null) { Say(null); RenderAll(); return; }
                var r = PlaceOn(c, t);
                if (!r.Ok) { selCard = c; hold.Card = c; }
                Apply(r);
            }
            else if (selPax != null)
            {
                var r = MapView.NearestRoute(s, null, q, 40);
                if (r == null && Ill && Reglages.ChoixAuClic) { selPax = null; Say(null); RenderAll(); return; }
                if (r == null) { Say("Clique un trajet posé (en couleur) qui passe par " + s.Era.NomVille(selPax.Ville) + ".", true); RenderMsg(); return; }
                var t = selPax;
                selPax = null;
                Apply(BoardFront(t, r));
            }
        }

        // ---------------------------------------------------------------- panneau, café, défausse

        // Panneau en bas à gauche : époque, date, jour 1 sur 6, caisse.
        void RenderCash()
        {
            UIKit.Clear(cash);
            if (Ill) { IlBand(); return; }   // 28 nov. (écran final) : plus de calendrier du mois ni de caisse sous la fenêtre
            if (s.Phase == Phase.End) return;
            if (Desk("calendrier") != null) { RenderCash1960(); return; }
            var a = MelissaArt.Get("panneauG");
            var img = MelissaArt.Image(cash, a, 0, 0, PanelW, PanelH, "Panneau");
            if (a == null) img.color = EraTheme.Hex("#85B9D0");
            PanelText(a, "Le bureau carbone\n" + s.Era.id, 24, Color.white, new Rect(24, 744, 332, 78), 0.85f);
            cashFigure = PanelText(a, "Caisse : " + s.Money + " F", 30, Ink, new Rect(24, 995, 332, 66), 1f);
            cashFormat = n => "Caisse : " + n + " F";

            // le calendrier (23 nov.), à la place de la date, de « Jour 1 sur 9 » et des ronds
            Calendar(cash, CalendarRect(), false);

            // à côté de la caisse (24 nov.) : les frais du soir écrits au crayon gris, comme une note de comptable,
            // et la Suie en petite tache avec son nombre
            // 27 nov. (bloc 3) : à la place du « −2 », l'argent attendu au crayon : trajets préparés, voyages en route, et le
            // « reste » qui sert au contrôle d'achat
            PencilMoney(PanelW + 6, PanelH - 76, 110, 24, 20, TextAnchor.MiddleLeft);
            // 1840 illustré : la Suie a sa pastille en haut à droite
            int su = Ill ? 0 : s.SuieCount;
            if (su > 0)
            {
                var blot = UIKit.Shape(cash, "Tache de suie", PanelW + 8, PanelH - 126, 44, 40, new Rect(0, 0, 44, 40));
                var c = new Vector2(20, 20);
                blot.Circle(c, 13, EraTheme.Hex("#2B2B2B"));
                foreach (var (dx, dy, rr) in new[] { (-11f, -6f, 6f), (10f, -9f, 5f), (12f, 7f, 6f), (-9f, 10f, 5f), (2f, -14f, 4f) })
                    blot.Circle(c + new Vector2(dx, dy), rr, EraTheme.Hex("#2B2B2B"));
                UIKit.LabelAt(cash, su.ToString(), Ui, 15, Color.white, PanelW + 8, PanelH - 126, 40, 40, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
        }

        // 1960 : le calendrier dessiné du monde (les dates écrites par le jeu dans sa grille) et, à sa droite, de haut en bas :
        // le plateau de monnaie (Ouverture), la tache de suie et son nombre, la pièce et l'argent, la caisse, les frais du soir.
        const float Cal60W = 176, Col60X = 182, Col60W = 112;

        void RenderCash1960()
        {
            var cal = Desk("calendrier");
            DrawAt(cash, cal, Fit(cal, 0, 0, Cal60W, PanelH, 0, 0.5f), "Calendrier dessiné");
            Calendar(cash, CalendarRect(), false);

            if (s.Monde?.id == "B")
            {
                var tray = Desk("caisse_monnaie");
                if (tray != null) DrawAt(cash, tray, Fit(tray, Col60X, 2, Col60W, 44), "Plateau de monnaie");
            }
            int su = s.SuieCount;
            if (su > 0)
            {
                var blot = Decor("objets/tache_suie");
                var br = Fit(blot, Col60X + 34, 50, 46, 38);
                DrawAt(cash, blot, br, "Tache de suie");
                UIKit.LabelAt(cash, su.ToString(), Ui, 15, Color.white, br.x, br.y, br.width, br.height, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            var coin = Decor("objets/piece");
            DrawAt(cash, coin, Fit(coin, Col60X, 94, 30, 30), "Pièce");
            var money = UIKit.LabelAt(cash, s.Money + " F", Hand, 32, Ink, Col60X + 34, 90, Col60W - 34, 38, TextAnchor.MiddleLeft, FontStyle.Bold);
            money.name = "Caisse";
            cashFigure = money; cashFormat = n => n + " F";
            var box = Desk("caisse");
            DrawAt(cash, box, Fit(box, Col60X, 130, Col60W, 76, 0.5f, 1f), "Caisse dessinée");
            // 27 nov. (bloc 3) : l'argent attendu au crayon (trajets préparés, voyages en route) et le « reste »
            PencilMoney(Col60X - 10, 200, Col60W + 20, 19, 19, TextAnchor.MiddleCenter);
        }

        // Sous les frais au crayon : « reste 2 F », la caisse moins les frais du soir. C'est ce chiffre qui décide
        // « pas assez d'argent » sur les tickets (la caisse elle-même ne change que le soir).
        void PencilRest(float x, float y, float w, TextAnchor align)
        {
            var rest = UIKit.LabelAt(cash, "reste " + s.FreeMoney + " F", Hand, 22, EraTheme.Hex("#6E6E6E"), x, y, w, 26, align, FontStyle.Bold);
            rest.name = "Reste au crayon";
            rest.resizeTextForBestFit = true; rest.resizeTextMinSize = 14; rest.resizeTextMaxSize = 22;
        }

        // Le mois en lignes de semaine (L à D). Jours de guichet en noir, les autres en gris ; aujourd'hui entouré ;
        // l'échéance du voyageur au guichet barrée d'une croix rouge (elle change avec le voyageur).
        // Un ovale ; wobble > 0 : tracé à la main, un peu irrégulier, qui dépasse son point de départ (comme au stylo).
        static List<Vector2> Oval(Vector2 c, float rx, float ry, float wobble)
        {
            var pts = new List<Vector2>();
            int n = wobble > 0 ? 30 : 24;
            float turns = wobble > 0 ? 1.12f : 1f;
            for (int k = 0; k < n; k++)
            {
                float u = k / (float)(wobble > 0 ? n - 1 : n), an = -0.6f + u * turns * Mathf.PI * 2;
                float f = 1 + wobble * (Mathf.Sin(an * 2.3f + 0.7f) * 0.6f + (u - 0.5f) * 0.5f);
                pts.Add(c + new Vector2(Mathf.Cos(an) * rx * f, Mathf.Sin(an) * ry * f));
            }
            return pts;
        }

        // La place du calendrier dans le panneau (repère du panneau).
        Rect CalendarRect()
        {
            // 1960 : la grille vierge du calendrier dessiné (sa partie basse)
            var cal = Desk("calendrier");
            if (cal != null)
            {
                var r = Fit(cal, 0, 0, Cal60W, PanelH, 0, 0.5f);
                return new Rect(r.x + r.width * 0.07f, r.y + r.height * 0.56f, r.width * 0.86f, r.height * 0.40f);
            }
            var a = MelissaArt.Get("panneauG");
            if (a == null) return new Rect(12, 58, PanelW - 24, 116);
            var p0 = MelissaArt.Map(a, new Vector2(30, 826), 0, 0, PanelW, PanelH);
            var p1 = MelissaArt.Map(a, new Vector2(350, 990), 0, 0, PanelW, PanelH);
            return new Rect(p0.x, p0.y, p1.x - p0.x, p1.y - p0.y);
        }

        // onlyDue : seulement la date limite (son chiffre et son rond rouge), qui reste éclairée sous le voile de la lettre.
        void Calendar(Transform parent, Rect r, bool onlyDue)
        {
            var cal = UIKit.Place(UIKit.Node(onlyDue ? "Date limite" : "Calendrier", parent), r.x, r.y, r.width, r.height);
            bool drawn = Desk("calendrier") != null; // 1960 : le papier est celui du dessin
            if (!onlyDue && !drawn) UIKit.Stretch(UIKit.Rect(cal, "Fond", s.Era.id == "1840" ? SlipPaper : Color.white).rectTransform);
            var era = s.Era;
            // la date limite : celle du voyageur survolé sur la carte (24 nov.), sinon celle du voyageur au guichet
            // refonte de 1840 : la date de la lettre ouverte, sinon celle du bordereau survolé
            var front = calFocus ?? (s.Phase != Phase.Day ? null : Wide && letterOpen ? Reading : hoverPax ?? WaitingRoom.Counter(s));
            int due = front != null ? front.Delai : -1;
            // pour une correspondance survolée : le jour où il descend, marqué au crayon
            int stop = calFocus != null && calFocus.At != null ? calFocus.Ready : calFocus != null ? StopDay(calFocus) : -1;
            int last = s.OpenDays.Count > 0 ? s.OpenDays.Max() : s.Day;
            string[] names = { "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche" };
            int offset = Mathf.Max(0, Array.IndexOf(names, era.Weekday(1).ToLowerInvariant()));
            int cells = Mathf.Min(era.dates.Count, Mathf.Max(Mathf.Max(last, calEstimate), Mathf.Max(due, s.Day))) + offset;
            int rows = Mathf.Max(1, Mathf.CeilToInt(cells / 7f));

            var first = era.Date(1).Split(' ');
            string month = first.Length >= 4 ? Cap(first[2]) + " " + first[3] : "";
            // 1960 : le calendrier dessiné a sa grille, sans place pour le mois ni les jours de la semaine : seulement les dates
            float titleH = drawn ? 0 : 16, headH = drawn ? 0 : 12;
            const float padX = 3;
            float cw = (r.width - 2 * padX) / 7f, rh = Mathf.Max(10, (r.height - 4 - titleH - headH) / rows);
            if (!onlyDue && !drawn)
            {
                UIKit.LabelAt(cal, month, Serif, 15, Ink, 0, 1, r.width, titleH, TextAnchor.MiddleCenter);
                string[] letters = { "L", "M", "M", "J", "V", "S", "D" };
                for (int i = 0; i < 7; i++)
                    UIKit.LabelAt(cal, letters[i], Serif, 13, EraTheme.Hex("#555555"), padX + i * cw, titleH, cw, headH, TextAnchor.MiddleCenter);
            }

            var marks = UIKit.Shape(cal, "Marques", 0, 0, r.width, r.height, new Rect(0, 0, r.width, r.height));
            int size = Mathf.Clamp(Mathf.RoundToInt(rh * 0.75f), 10, 19);
            for (int d = 1; d <= era.dates.Count && d + offset - 1 < rows * 7; d++)
            {
                int cell = d + offset - 1;
                float x = padX + (cell % 7) * cw, y = titleH + headH + (cell / 7) * rh;
                if (onlyDue && d != due) continue;
                var parts = era.Date(d).Split(' ');
                string num = parts.Length >= 2 ? parts[1] : d.ToString();
                bool open = s.IsOpen(d);
                var c = new Vector2(x + cw / 2, y + rh / 2);
                if (onlyDue) UIKit.Place(UIKit.Rect(cal, "Fond", s.Era.id == "1840" ? SlipPaper : Color.white).rectTransform, x, y, cw, rh);
                UIKit.LabelAt(cal, num, Serif, size, open ? Ink : EraTheme.Hex("#A0A0A0"), x, y, cw, rh, TextAnchor.MiddleCenter);
                // les marques (23 nov.) : jours passés barrés au crayon gris, aujourd'hui entouré en noir,
                // la date limite entourée à l'encre rouge, d'un trait un peu irrégulier
                if (d < s.Day && !onlyDue)
                {
                    float hx = Mathf.Min(cw, rh) * 0.34f;
                    var pencil = EraTheme.Hex("#8C8C8C");
                    marks.Line(c + new Vector2(-hx, -hx), c + new Vector2(hx, hx), 1.2f, pencil);
                    marks.Line(c + new Vector2(hx, -hx), c + new Vector2(-hx, hx), 1.2f, pencil);
                }
                if (d == s.Day && !onlyDue) marks.Polyline(Oval(c, cw * 0.48f, rh * 0.46f, 0), 1.5f, Ink, 0, 0, true);
                // 27 nov. (bloc 5) : la nuit, la croix au crayon se trace sur le jour qui se termine (un trait, puis l'autre)
                if (d == s.Day && crossK > 0 && !onlyDue)
                {
                    float hx = Mathf.Min(cw, rh) * 0.34f;
                    var pencil = EraTheme.Hex("#8C8C8C");
                    float k1 = Mathf.Clamp01(crossK * 2), k2 = Mathf.Clamp01(crossK * 2 - 1);
                    marks.Line(c + new Vector2(-hx, -hx), c + Vector2.Lerp(new Vector2(-hx, -hx), new Vector2(hx, hx), k1), 1.6f, pencil);
                    if (k2 > 0) marks.Line(c + new Vector2(hx, -hx), c + Vector2.Lerp(new Vector2(hx, -hx), new Vector2(-hx, hx), k2), 1.6f, pencil);
                }
                if (d == due) marks.Polyline(Oval(c, cw * 0.54f, rh * 0.52f, 0.12f), 2f, DueRed, 0, 0, false);
                if (d == stop && d != due && !onlyDue) marks.Polyline(Oval(c, cw * 0.5f, rh * 0.48f, 0.1f), 1.4f, EraTheme.Hex("#7A7A7A"), 0, 0, false);
                // 27 nov. : le jour d'arrivée du ticket survolé, au crayon (à l'intérieur du rond rouge si c'est le même jour)
                if (d == calEstimate && !onlyDue)
                {
                    float kk = d == due ? 0.36f : 0.5f;
                    marks.Polyline(Oval(c, cw * kk, rh * kk, 0.14f), 2f, Pencil, 0, 0, false);
                    marks.Line(c + new Vector2(-cw * 0.3f, rh * 0.42f), c + new Vector2(cw * 0.3f, rh * 0.36f), 1.6f, Pencil);
                }
            }
            // les marques passent devant les chiffres
            marks.transform.SetAsLastSibling();
        }

        Text PanelText(Art a, string text, int size, Color color, Rect src, float spacing)
        {
            var t = UIKit.Label(cash, text, Hand, size, color, TextAnchor.MiddleCenter, FontStyle.Bold, spacing);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = size;
            InArt(t.rectTransform, a, 0, 0, PanelW, PanelH, src);
            return t;
        }

        // Ce qui se passera ce soir (au survol de la tasse et du bouton « Finir la journée »).
        string EndTurnSummary()
        {
            int ready = s.Routes.Count(r => r.Pax.Count > 0), empty = s.Routes.Count(r => r.Pax.Count == 0);
            string sum = ready == 0 ? "Aucun trajet ne partira" : ready + (ready > 1 ? " trajets partiront" : " trajet partira") + " ce soir";
            // refonte de 1840 (D) : un trajet vide reste sur la carte et attend des voyageurs
            if (empty > 0) sum += " · " + empty + " vide" + (empty > 1 ? "s" : "") + (s.Era.trajetsRestent && !s.LastTurn ? " : reste" + (empty > 1 ? "nt" : "") + " sur la carte" : " : annulé" + (empty > 1 ? "s" : ""));
            if (s.Trips.Count > 0) sum += " · en route : " + s.Trips.Count;
            if (s.Transfers.Count > 0) sum += " · en correspondance : " + s.Transfers.Count;
            if (s.LastTurn) sum = "Dernier jour : ceux qui attendent seront refusés · " + sum;
            else if (s.NextOpenDay(s.Day) > s.Day + 1) sum = "Fin de la semaine · " + sum;
            return sum;
        }

        void RenderEndTurn()
        {
            UIKit.Clear(endTurn);
            if (s.Phase == Phase.End) return;
            // 1840 illustré (28 nov., écran final) : la tasse et le bouton « Finir la journée » au bout du comptoir, l'encrier = le registre
            if (Ill) { IlEndTurn(); CarnetWidget(); return; }

            // Café + « Finir la journée » : un seul bouton, l'étiquette sous la tasse, entre les tickets et la défausse ;
            // la tasse penche au survol
            const float ZoneW = 240, ZoneH = 144, CupW = 88, CupH = 104;
            var zone = PlaceC(UIKit.Node(s.LastTurn ? "Fin de l’époque" : "Fin de la journée", endTurn), Ill ? 1356 : 1196, Ill ? 726 : 752, ZoneW, ZoneH);
            // playtest du 26 nov. : plus aucun ticket à poser, la tasse appelle doucement (sans texte)
            if (s.Phase == Phase.Day && !s.Hand.Any(c => c.Playable && !s.CardUsed(c))) zone.gameObject.AddComponent<Beckon>();
            UIKit.Stretch(UIKit.Rect(zone, "Zone", Color.clear, true).rectTransform);
            RectTransform crt;
            var cupArt = Desk("tasse"); // 1960 : la tasse dessinée du monde
            if (cupArt != null)
            {
                crt = UIKit.Place(UIKit.Node("Tasse", zone), 0, 0, CupW, CupH);
                DrawAt(crt, cupArt, Fit(cupArt, 0, 0, CupW, CupH, 0.5f, 1f), "Dessin");
            }
            else
            {
                var cup = UIKit.Shape(zone, "Tasse", 0, 0, CupW, CupH, new Rect(0, 0, 110, 130));
                crt = cup.rectTransform;
                foreach (float x in new[] { 34f, 52f, 70f })
                    cup.Path("M" + x + " 62 C" + (x - 8) + " 52 " + (x + 8) + " 44 " + x + " 34 C" + (x - 8) + " 24 " + (x + 6) + " 16 " + x + " 8", Color.clear, Ink, 2.5f);
                cup.Ellipse(new Vector2(84, 92), 12, 14, Color.clear, Ink, 3);
                var body = new[] { new Vector2(16, 70), new Vector2(80, 70), new Vector2(75, 120), new Vector2(21, 120) };
                cup.Polygon(body, Color.white);
                cup.Polyline(body, 3, Ink, 0, 0, true);
                cup.Line(new Vector2(4, 124), new Vector2(100, 124), 3.5f, Ink);
            }
            crt.pivot = new Vector2(0.5f, 0);
            crt.anchoredPosition = new Vector2(ZoneW / 2, -CupH);
            var pill = MelissaArt.Get("finirlajournée");
            float ph = 31, pw = pill != null ? pill.Src.width * ph / pill.Src.height : 181;
            MelissaArt.Image(zone, pill, (ZoneW - pw) / 2, CupH + 6, pw, ph, "Finir la journée");
            // le survol se fait sur toute la zone, mais c'est la tasse qui penche
            var hv = zone.gameObject.AddComponent<Hover>();
            hv.target = crt;
            hv.basePos = crt.anchoredPosition;
            hv.scale = 1.06f;
            hv.angle = 6f;
            hv.tip = Tip(zone, EndTurnSummary(), ZoneW / 2, -4, Ink).gameObject;
            hv.onClick = EndDay;
            CarnetWidget();

            // Pile « Défausse » : se soulève au survol, ouvre la fenêtre de la défausse
            // 1840 illustré : la défausse, petite pile à côté de la pioche (en bas à gauche)
            if (Ill) return;   // 28 nov. (écran final) : la défausse n’est plus affichée (son nombre, au survol de la pioche)
            var pile = PlaceC(UIKit.Node("Défausse", endTurn), 1470, 770, 118, 118);
            UIKit.Stretch(UIKit.Rect(pile, "Zone", Color.clear, true).rectTransform);
            var under = UIKit.Shape(pile, "Carte du dessous", 12, 2, 96, 92, new Rect(0, 0, 96, 92));
            RoundBox(under, 1.5f, 1.5f, 93, 89, 10, EraTheme.Hex("#F1F1EC"), 3);
            under.rectTransform.localEulerAngles = new Vector3(0, 0, -5f);
            var over = UIKit.Shape(pile, "Carte du dessus", 6, 10, 100, 96, new Rect(0, 0, 100, 96));
            RoundBox(over, 1.5f, 1.5f, 97, 93, 10, Color.white, 3);
            UIKit.LabelAt(pile, "Défausse", Hand, 26, Ink, 6, 18, 100, 32, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.LabelAt(pile, s.Discard.Count.ToString(), Hand, 34, Ink, 6, 50, 100, 42, TextAnchor.MiddleCenter, FontStyle.Bold).name = "Nombre";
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
            if (Ill && Reglages.DeckParSorte) { DeckWindowIll(windowName, title, cards, footer); return; }   // 30 nov. (GameView.Legende.cs)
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

        bool eveningPeek;   // 30 nov. : le choix du soir mis de côté pour regarder le plateau
        void EveningChoicePanel()
        {
            UIKit.Clear(toastLayer); // la date du matin ne doit pas cacher le titre du soir
            var root = UIKit.Place(UIKit.Node("Choix du soir", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            EveningChoiceView.StampArt = WorldFolder() != null ? rare => Decor(rare ? "objets/tampon_dore" : "objets/tampon_argente") : (Func<bool, Art>)null;
            EveningChoiceView.Build(root, eveningShot, Cap(s.Era.Date(s.Day)) + ", le soir", s.EveningPicks,
                (p, c) => Ticket(p, c, 0, 0, TicketW, TicketH, false, null), s.Deck.Count,
                c => { Apply(DayFlow.ChooseEvening(s, c)); FlyPickToDiscard(c); },
                () => Apply(DayFlow.ChooseEvening(s, null)),
                OpenDeck);
            EveningChoiceView.LightButton(root, "Voir le plateau", (SW - 260) / 2, 790, false, () => { eveningPeek = true; RenderOverlay(); }, 260, 30);
            // 28 nov. (soir) : le courrier de la veille, les fiches des voyageurs du lendemain
            if (s.Tomorrow != null && s.Tomorrow.Count > 0)
            {
                int day = s.NextOpenDay(s.Day);
                var lines = s.Tomorrow.Select(c => c.qui + " · " + s.Era.NomVille(c.ville) + " · " + c.places + (c.places > 1 ? " places" : " place")
                    + " · " + s.Era.Deadline(c.Echeance(day))).ToList();
                float h = 64 + 34 * lines.Count;
                var box = UIKit.Place(UIKit.Node("Courrier de la veille", root), 30, 250, 470, h);
                box.localEulerAngles = new Vector3(0, 0, 1.5f);
                UIKit.Stretch(UIKit.Rect(box, "Bord", Ink).rectTransform);
                UIKit.Stretch(UIKit.Rect(box, "Papier", LetterPaper).rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
                UIKit.LabelAt(box, "Courrier de la veille · demain", Title, 32, Ink, 14, 8, 440, 44, TextAnchor.MiddleLeft);
                for (int i = 0; i < lines.Count; i++)
                {
                    var t = UIKit.LabelAt(box, lines[i], Hand, 22, Ink, 16, 56 + 34 * i, 440, 32, TextAnchor.MiddleLeft, HandStyle);
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = 12; t.resizeTextMaxSize = 22;
                }
            }
        }

        // Le deck entier, dans la même fenêtre que la défausse.
        public void OpenDeck()
        {
            if (s == null || hold.Anim >= 0) return;
            CardsWindow("Fenêtre du deck", "Ton deck", s.Deck.ToList(), s.ChosenHand ? "Tous tes billets : disponibles, dans la main et en route." : "Toutes tes cartes : pioche, main et défausse.");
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
            NoteSoot();
            var handBefore = CaptureHand();
            TakeNightSnap();
            DayFlow.Evening(s);
            FlyToDiscard(handBefore);   // bloc 4 : la main glisse jusqu'à la défausse
            if (handBefore.Count > 0) Sons.Jouer(Son.CartesDefausse);
            Say(null);
            // la règle est appliquée tout de suite ; puis la nuit sur la carte, sans fenêtre (23 nov.)
            ctl.StartCoroutine(NightFlow());
        }

        // ---------------------------------------------------------------- le fondu entre la journée et le soir, la nuit et le matin

        bool fading;
        Image fadeImg;
        static readonly Color FadeColor = EraTheme.Hex("#16130E");

        // L'écran s'assombrit (0,2 s), change, puis revient (0,3 s). Les clics sont bloqués pendant ce temps.
        IEnumerator Fade(Action change, string caption = null)
        {
            fading = true;
            if (fadeImg == null)
            {
                fadeImg = UIKit.Rect(stage, "Fondu", Color.clear, true);
                UIKit.Stretch(fadeImg.rectTransform);
            }
            fadeImg.transform.SetAsLastSibling();
            fadeImg.gameObject.SetActive(true);
            yield return FadeTo(0.85f, 0.2f);
            // playtest du 26 nov. : vers l'atelier, la date s'écrit au milieu de l'écran assombri avant qu'il apparaisse
            Text cap = null;
            if (caption != null)
            {
                cap = UIKit.Label(fadeImg.transform, caption, TitleScreen.Font("Caveat-Bold", FontLib.Caveat), 64, EveningChoiceView.Light, TextAnchor.MiddleCenter);
                UIKit.Stretch(cap.rectTransform);
                if (!Instant) for (float t = 0; t < 1f; t += Time.unscaledDeltaTime) yield return null;
            }
            change?.Invoke();
            yield return null;
            if (cap != null) UnityEngine.Object.Destroy(cap.gameObject);
            yield return FadeTo(0f, 0.3f);
            fadeImg.gameObject.SetActive(false);
            fading = false;
        }

        IEnumerator FadeTo(float alpha, float dur)
        {
            float a0 = fadeImg.color.a, t = 0;
            while (t < 1)
            {
                t = Mathf.Min(1, t + Time.unscaledDeltaTime / dur);
                float k = t * t * (3f - 2f * t);
                fadeImg.color = new Color(FadeColor.r, FadeColor.g, FadeColor.b, Mathf.Lerp(a0, alpha, k));
                yield return null;
            }
        }

        void SaveBilan()
        {
            if (s.Phase != Phase.End || bilan != null) return;
            bilan = Bilan.From(s);
            bilanPath = bilan.Save();
        }

        // Le bouton « Au lit » du comptoir du soir (1960, 2020) ou du jeudi : la nuit reprend ou commence.
        public void GoToBed()
        {
            if (s == null) return;
            if (nightFlow && s.Phase == Phase.Evening) { bedRequested = true; return; }
            if (!nightFlow && !fading && s.Phase == Phase.Deck) ctl.StartCoroutine(NightFlow());
        }

        // ---------------------------------------------------------------- le soir et la fin

        void RenderOverlay()
        {
            UIKit.Clear(overlay);
            if (s.Phase != Phase.Evening) eveningPeek = false;
            // 30 nov. (Sophie) : pendant le choix du soir, on peut revenir voir le plateau, puis revenir au choix
            if (s.Phase == Phase.Evening && showChoice && s.EveningPicks.Count > 0 && eveningPeek)
            {
                var back = UIKit.Place(UIKit.Node("Retour au choix du soir", overlay), 0, 0, SW, SH);
                back.localScale = Vector3.one * (W / SW);
                // (30 nov. soir, Sophie : « au même endroit que « voir le plateau », avec la même présentation »)
                EveningChoiceView.LightButton(back, "Revenir au choix du billet", (SW - 420) / 2, 790, false, () => { eveningPeek = false; RenderOverlay(); }, 420, 30);
            }
            else if (s.Phase == Phase.Evening && showChoice && s.EveningPicks.Count > 0) EveningChoicePanel();
            else if (s.Phase == Phase.Evening && s.ShopOpen && hold.Anim < 0) Evening();   // le comptoir du soir (1960, 2020)
            else if (s.Phase == Phase.Monday && !nightFlow && !weekOpening) ShopScreen();   // 28 nov. (soir) : le lundi des achats
            else if (s.Phase == Phase.Deck && hold.Anim < 0 && !nightFlow) { if (WeekScreenDue) WeekScreen(); else if (ShopDue) ShopScreen(); else if (s.Atelier != null) WorkshopScreen(); else Evening(); }
            else if (s.Phase == Phase.Day && swapFrom != null) SwapPicker();   // l'indicateur des horaires   // la fin de semaine (1840 illustré), puis l'atelier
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

        // L'atelier du vendredi (playtest du 26 nov.) : au style du billet du soir, en attendant les événements du vendredi.
        // L'écran de jeu flouté et assombri, le papier daté, 1. épurer OU améliorer, 2. un billet parmi 3 en éventail (gratuit),
        // les lignes à acheter à droite, le deck en bas à gauche, le bouton pour rouvrir le guichet en bas à droite.
        // Repère 1600 x 900, comme le billet du soir.
        void WorkshopScreen()
        {
            UIKit.Clear(toastLayer);
            var w = s.Atelier;
            var light = EveningChoiceView.Light;
            var big = TitleScreen.Font("Caveat-Bold", FontLib.Caveat);
            var root = UIKit.Place(UIKit.Node("Atelier", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            var bg = UIKit.Place(UIKit.Node("Écran de jeu flouté", root), -20, -20, 1640, 940).gameObject.AddComponent<RawImage>();
            bg.texture = eveningShot;
            bg.color = eveningShot != null ? Color.white : th.Screen;
            bg.raycastTarget = true;
            UIKit.Stretch(UIKit.Rect(root, "Assombri", new Color(22 / 255f, 19 / 255f, 14 / 255f, 0.78f)).rectTransform);
            EveningChoiceView.Header(root, Cap(s.Era.Date(s.Day)), "L’atelier du deck");

            // 1. épurer ou améliorer
            const float x0 = 60, y1 = 236;
            UIKit.LabelAt(root, "1 · Épurer ou améliorer (une seule des deux)", big, 36, light, x0, y1, 900, 44, TextAnchor.MiddleLeft);
            float y = y1 + 54;
            if (w.Choice == null && purging != w)
            {
                EveningChoiceView.LightButton(root, "Épurer : je retire une carte", x0, y, false, () => { purging = w; RenderOverlay(); }, 380, 30);
                EveningChoiceView.LightButton(root, "Améliorer : une carte au hasard", x0 + 400, y, false, () => Apply(DayFlow.StartUpgrade(s)), 400, 30);
                UIKit.LabelAt(root, "Épurer : tu choisis la carte. Améliorer : le sort choisit la carte, tu choisis l’effet.", Hand, 26, light, x0, y + 66, 1100, 34, TextAnchor.MiddleLeft);
            }
            else if (w.Choice == null)
            {
                // le deck en petits tickets : un clic retire la carte ; au survol, elle grossit pour qu'on la lise
                var deck = s.Deck.OrderBy(x => x.Kind).ThenBy(x => x.Name).ToList();
                const float k = 0.34f, step = 162, rowStep = 64;
                const int cols = 9;
                for (int i = 0; i < deck.Count; i++)
                {
                    var card = deck[i];
                    float cx = x0 + (i % cols) * step + TicketW * k / 2, cy = y + (i / cols) * rowStep + TicketH * k / 2;
                    var t = Ticket(root, card, cx - TicketW / 2, cy - TicketH / 2, TicketW, TicketH, false, null);
                    var hv = Hover.On(t);
                    hv.baseScale = k;
                    t.localScale = Vector3.one * k;
                    hv.scale = 2.2f;
                    hv.toFront = true;
                    hv.onClick = () => { purging = null; Apply(DayFlow.Purge(s, card)); };
                }
                EveningChoiceView.LightButton(root, "Annuler", 1400, y1 - 6, false, () => { purging = null; RenderOverlay(); }, 140, 30);
            }
            else if (w.Choice == "ameliorer" && w.Upgrade == null && w.ToUpgrade != null)
            {
                const float k = 0.6f;
                var t = Ticket(root, w.ToUpgrade, x0 + TicketW * k / 2 - TicketW / 2, y + TicketH * k / 2 - TicketH / 2, TicketW, TicketH, false, null);
                t.localScale = Vector3.one * k;
                float bx = x0 + TicketW * k + 30;
                UIKit.LabelAt(root, "Le sort désigne " + CardLabel(w.ToUpgrade) + ". Choisis son amélioration :", Hand, 28, light, bx, y, 900, 36, TextAnchor.MiddleLeft, FontStyle.Bold);
                var choices = w.ToUpgrade.ModChoices;
                for (int i = 0; i < choices.Length; i++)
                {
                    var m = choices[i];
                    EveningChoiceView.LightButton(root, Mod.Nom(m), bx + i * 330, y + 46, false, () => Apply(DayFlow.ApplyUpgrade(s, m)), 310, 28);
                    // 27 nov. (bloc 6) : avant / après, l'ancien chiffre barré
                    BeforeAfter(root, w.ToUpgrade, m, 0, 1, bx + i * 330 + 10, y + 92, light, false);
                }
            }
            else if (w.Upgrade != null && w.ToUpgrade != null && w.ToUpgrade.Kind == CardKind.Transport)
                UpgradeDone(root, w, x0, y, light);   // bloc 6 : le ticket amélioré tressaute, son nouveau chiffre est entouré
            else
            {
                string done = w.Removed != null ? w.Removed.Name + " a quitté ton deck."
                    : w.Upgrade != null ? w.ToUpgrade.Name + " : " + Mod.Nom(w.Upgrade) + "."
                    : "Rien à améliorer.";
                UIKit.LabelAt(root, done, Hand, 30, light, x0, y, 1100, 40, TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            // 2. un billet parmi 3, gratuit, en éventail comme le soir
            const float y2 = 476;
            UIKit.LabelAt(root, "2 · Ajoute un billet à ton deck (gratuit)", big, 36, light, x0, y2, 900, 44, TextAnchor.MiddleLeft);
            const float pk = 0.78f;
            float[] centers = { 280, 680, 1080 }, tilts = { 4, 0, -4 };
            var fan = UIKit.Stretch(UIKit.Node("Éventail", root));
            var group = fan.gameObject.AddComponent<FanGroup>();
            foreach (int i in new[] { 0, 2, 1 })
            {
                if (i >= w.Picks.Count) continue;
                var card = w.Picks[i];
                bool taken = w.Added == card, other = w.Added != null && !taken;
                var slot = UIKit.Node("Billet de l’atelier " + (i + 1), fan);
                slot.anchorMin = slot.anchorMax = new Vector2(0, 1);
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(TicketW * pk, TicketH * pk);
                slot.anchoredPosition = new Vector2(centers[i], -(y2 + 64 + TicketH * pk / 2 + 20));
                slot.localEulerAngles = new Vector3(0, 0, tilts[i]);
                if (taken)
                {
                    var halo = UIKit.Rect(slot, "Halo", new Color(light.r, light.g, light.b, 0.75f));
                    UIKit.Stretch(halo.rectTransform, -6, -6, -6, -6);
                }
                var sh = UIKit.Rect(slot, "Ombre", new Color(0, 0, 0, 0.35f));
                UIKit.Stretch(sh.rectTransform, 6, 14, 6, -8);
                var t = Ticket(slot, card, 0, 0, TicketW, TicketH, other, taken ? "dans ton deck" : null);
                t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
                t.anchoredPosition = Vector2.zero;
                t.localScale = Vector3.one * pk;
                foreach (var g in t.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                if (w.Added != null) continue;
                var zone = UIKit.Rect(slot, "Zone", Color.clear, true);
                UIKit.Stretch(zone.rectTransform);
                var fc = slot.gameObject.AddComponent<FanCard>();
                fc.group = group;
                fc.tilt = tilts[i];
                fc.basePos = slot.anchoredPosition;
                fc.click = () => Apply(DayFlow.Pick(s, card));
                group.Add(fc);
            }
            group.Restack();

            // à droite : les lignes à ouvrir (Bruxelles–Liège en 1840)
            float ux = 1300, uy = y2 + 64;
            foreach (var e in DayFlow.UpgradesForSale(s))
            {
                var edge = e;
                var go = EveningChoiceView.LightButton(root, "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " : " + e.amelioration + " F", ux, uy, false,
                    () => { if (s.Money >= edge.amelioration) Apply(DayFlow.BuyUpgrade(s, edge)); }, 260, 26);
                if (s.Money < e.amelioration) go.AddComponent<CanvasGroup>().alpha = 0.4f;
                uy += 66;
            }
            foreach (var key in s.Upgrades)
            {
                var e = s.Era.Troncon(key);
                UIKit.LabelAt(root, "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " ouverte", Hand, 26, light, ux, uy, 260, 32, TextAnchor.MiddleLeft, FontStyle.Bold);
                uy += 36;
            }

            // en bas : le deck, la caisse, rouvrir le guichet
            EveningChoiceView.DeckButton(root, s.Deck.Count, OpenDeck);
            UIKit.LabelAt(root, "Caisse : " + s.Money + " F", Hand, 32, light, 210, 790, 400, 66, TextAnchor.MiddleLeft, FontStyle.Bold);
            var bed = EveningChoiceView.LightButton(root, NightButton(), 1300, 790, true, GoToBed, 240, 30);
            bed.name = "Bouton " + NightButton();
        }

        // 28 nov. (soir) : la famille a été refusée par choix (« Oust »), pas ratée faute de solution
        bool FamilyDeclined(string fil) => s.Era.cas.Any(c => c.fil == fil && s.Declined.Contains(c.cle));

        // Ce que fera le bouton du soir ou de l'atelier. Playtest du 26 nov. : plus de « Pause · mardi », qu'on ne comprenait pas :
        // depuis l'atelier, on rouvre le guichet le mardi suivant.
        string NightButton()
        {
            int target = DayFlow.NightTarget(s);
            if (s.Phase == Phase.Evening && s.IsDeckDay(s.Day + 1)) return "Vers l’atelier";
            if (s.Phase == Phase.Deck && Boutique.On(s) && s.NextOpenDay(s.Day) > 0) return "Fermer l’atelier";   // 28 nov. (soir) : vers le lundi des achats
            if (s.IsOpen(target)) return target == s.Day + 1 ? "Au lit" : "Rouvrir " + DayAndDate(target);
            return "Fin de l’époque";
        }

        // Le soir d'un jour ouvert (ce qui s'est passé), ou le jeudi : réaménagement du deck (comptoir, Suie, lignes).
        void Evening()
        {
            bool deck = s.Phase == Phase.Deck;
            var veil = UIKit.Rect(overlay, "Voile", new Color(th.Paper.r, th.Paper.g, th.Paper.b, 0.85f), true);
            UIKit.Stretch(veil.rectTransform);
            var box = UIKit.MakeBox(overlay, "Comptoir", 200, 54, 880, 612, th.Panel, th.Ink, 3, 8, th.Ink);
            var c = box.Content;
            UIKit.Recit(c, (deck ? "Réaménagement du deck · " : "Le soir · ") + s.Era.Date(s.Day), 24, 16, th);
            int arrived = s.Night.Count(l => l.Contains(" : à l’heure") || l.Contains(" : en retard") || l.Contains(" : mauvaise ville"));
            string when = deck ? "cette nuit" : "ce soir";
            UIKit.LabelAt(c, arrived == 0 ? "Personne n’est arrivé " + when : arrived + (arrived > 1 ? " voyageurs arrivés " : " voyageur arrivé ") + when, th.TitleFont, 30, th.Ink, 24, 50, 820, 38);
            var log = UIKit.LabelAt(c, s.Night.Count > 0 ? string.Join("\n", s.Night) : "Rien de neuf.", Ui, 14, th.Ink, 24, 92, 820, 110);
            log.resizeTextForBestFit = true; log.resizeTextMinSize = 10; log.resizeTextMaxSize = 14;
            log.verticalOverflow = VerticalWrapMode.Truncate;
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

        // ---------------------------------------------------------------- la nuit et le carnet (23 nov.)

        bool nightFlow;     // la nuit est en cours : arrivées, véhicules qui avancent, choix du billet, matin
        bool showChoice;    // la page du choix du soir est affichée (après la nuit)
        bool bedRequested;  // « Au lit » cliqué au comptoir du soir (1960, 2020)
        bool carnetShown;   // le carnet s'est déjà ouvert tout seul une fois dans la partie
        RectTransform carnetRt;

        // pour les tests
        public bool ChoiceShown => showChoice && s != null && s.EveningPicks.Count > 0;
        public bool ModalOpen => modal != null || bilanOpen;
        public bool NightBilanOpen => bilanOpen;
        public bool Fading => fading;
        public bool WaitingForBed => nightFlow && s != null && s.Phase == Phase.Evening && s.ShopOpen && !bedRequested;
        public void PassEvening() => Apply(DayFlow.ChooseEvening(s, null));

        // Après « Finir la journée » (ou depuis le jeudi) : pas de fenêtre. Les villes où un trajet s'est terminé brillent et un
        // petit papier vole jusqu'au carnet ; les véhicules avancent sur la carte ; puis la page du choix du soir ; puis le matin.
        IEnumerator NightFlow()
        {
            nightFlow = true; showChoice = false; bedRequested = false;
            skipNight = false; skipStep = false;
            int money = s.Money, from = s.Day;
            bool evening = s.Phase == Phase.Evening;
            if (!evening) snap = null;   // depuis le jeudi (atelier) : pas de journée à compter
            RenderAll();
            ShowSkipButton();
            // 27 nov. (bloc 5), dans l'ordre : les départs (avec la Suie), les véhicules qui avancent, les arrivées (tampons),
            // les pièces vers la caisse, la croix au crayon sur le jour qui se termine, le bilan de la nuit
            yield return SootFx();
            var fresh = evening ? s.Carnet.Where(e => !e.Shown).ToList() : new List<LogEntry>();
            // les véhicules avancent, un jour par nuit, plusieurs pendant la pause ou après le dernier jour
            yield return AdvanceFx();
            if (evening)
            {
                yield return ArrivalsFx();
                yield return CoinsFx(fresh);
                yield return CrossFx();
                yield return NightBilanFx(fresh);
                HideSkipButton();
                // 1960, 2020 : le comptoir du soir reste ouvert jusqu'au bouton « Au lit »
                if (s.ShopOpen)
                {
                    RenderOverlay();
                    while (!bedRequested) yield return null;
                    UIKit.Clear(overlay);
                }
            }
            HideSkipButton();

            // le billet du soir, sur la carte de la nuit floutée
            if (s.Phase == Phase.Evening && s.EveningPicks.Count > 0)
            {
                CaptureBackdrop();
                yield return Fade(() => { showChoice = true; RenderOverlay(); });
                while (s.EveningPicks.Count > 0) yield return null;   // Valider ou Passer
                showChoice = false;
            }

            // le matin (ou le jeudi, ou la fin) arrive après un léger fondu ;
            // 29 nov. : après l'atelier (sans lundi des achats), la semaine s'ouvre au rideau de fer qui se lève
            bool weekStart = !evening && !Instant && !Boutique.On(s);
            Action morning = () =>
            {
                hold.Anim = -1;
                crossK = -1; snap = null;
                DayFlow.Night(s);
                SaveBilan();
                int arrived = s.Night.Count(l => l.Contains(" : à l’heure") || l.Contains(" : en retard") || l.Contains(" : mauvaise ville"));
                if (s.Phase == Phase.Day && s.Day > from + 1)
                    Say("Pendant la pause : " + (arrived == 0 ? "personne n’est arrivé." : arrived + " arrivée" + (arrived > 1 ? "s." : ".")));   // 29 nov. : plus de bonus
                else Say(null);
                RenderAll();
                if (s.Phase != Phase.Deck) Toast(Cap(s.Era.Date(s.Day)) + LinesNote(), s.NewLines.Count > 0 ? 3f : 1.1f);
            };
            if (weekStart)
            {
                fading = true;
                yield return ShutterFade(0f, 1f, 0.35f);
                morning();
                shutter.SetAsLastSibling();
                yield return ShutterUp();
            }
            else yield return Fade(morning);
            // les trajets arrivés pendant la pause (ou après le dernier jour)
            yield return ArrivalsFx();
            // vers l'atelier (playtest du 26 nov.) : la carte de la nuit floutée en fond, et un fondu avec la date
            if (s.Phase == Phase.Deck)
            {
                CaptureBackdrop();
                if (Instant) yield return Fade(() => { nightFlow = false; RenderAll(); }, Cap(s.Era.Date(s.Day)) + " · l’atelier");
                else
                {
                    // 29 nov. (Sophie) : la semaine finie, le rideau de fer descend sur le bureau, puis s'efface sur la fin de semaine
                    yield return ShutterDown(Cap(s.Era.Date(s.Day)) + " · fin de la semaine");
                    nightFlow = false;
                    RenderAll();
                    yield return ShutterFade(1f, 0f, 0.5f);
                    fading = false;
                }
            }
            nightFlow = false;
            RenderAll();
        }

        // Les arrivées pas encore montrées : la ville brille (anneaux dorés), un papier vole jusqu'au carnet, qui sautille.
        // La première fois de la partie, le carnet s'ouvre tout seul pour montrer qu'il existe.
        IEnumerator ArrivalsFx()
        {
            var fresh = s.Carnet.Where(e => !e.Shown).ToList();
            if (fresh.Count == 0 || map == null) yield break;
            hold.Glow = new HashSet<string>(fresh.Select(e => e.City));
            StampArrivals(fresh);   // bloc 5 : un tampon sur chaque dossier
            skipStep = false;
            for (int i = 0; i < fresh.Count; i++) ctl.StartCoroutine(FlyPaper(fresh[i], 0.45f + i * 0.2f));
            float t0 = Time.unscaledTime, dur = 0.45f + fresh.Count * 0.2f + 0.75f;
            while (Time.unscaledTime - t0 < dur && !Skipping)
            {
                hold.GlowPhase = (Time.unscaledTime - t0) / 0.8f;
                map.Render(s, th, hold);
                yield return null;
            }
            foreach (var e in fresh) e.Shown = true;
            hold.Glow = null;
            map.Render(s, th, hold);
            RenderEndTurn();
            // 30 nov. (Sophie) : chaque soir où quelqu'un arrive, le registre s'ouvre sur les arrivées du soir ; la nuit reprend à sa fermeture
            if (Ill && Reglages.LivreArrivees && !Instant)
            {
                carnetShown = true;
                foreach (var e in fresh) e.Read = true;
                OpenArrivalBook(fresh, true);
                while (modal != null) yield return null;
            }
            else if (!carnetShown)
            {
                carnetShown = true;
                OpenCarnet();
                while (modal != null) yield return null;
            }
        }

        // Un petit papier, de la ville d'arrivée jusqu'au carnet, en arc (0,6 s).
        IEnumerator FlyPaper(LogEntry e, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (map == null || carnetRt == null) { e.Shown = true; yield break; }
            var c = MapView.City(s.Era, e.City);
            var r = map.Inner.rect;
            Vector3 fromW = map.Inner.TransformPoint(new Vector3(r.xMin + c.x, r.yMax - c.y, 0));
            Vector2 a = dragLayer.InverseTransformPoint(fromW), b = dragLayer.InverseTransformPoint(carnetRt.TransformPoint(carnetRt.rect.center));
            var paper = Float(UIKit.Node("Papier pour le carnet", dragLayer));
            paper.sizeDelta = new Vector2(30, 22);
            UIKit.Stretch(UIKit.Rect(paper, "Bord", Ink).rectTransform);
            UIKit.Stretch(UIKit.Rect(paper, "Papier", LetterPaper).rectTransform, 2, 2, 2, 2);
            UIKit.Place(UIKit.Rect(paper, "Ligne", Ink).rectTransform, 6, 7, 18, 1.5f);
            UIKit.Place(UIKit.Rect(paper, "Ligne", Ink).rectTransform, 6, 12, 14, 1.5f);
            for (float t = 0; t < 1; )
            {
                t = Mathf.Min(1, t + Time.unscaledDeltaTime / 0.6f);
                float k = t * t * (3f - 2f * t);
                paper.anchoredPosition = Vector2.Lerp(a, b, k) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 90);
                paper.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(-12, 10, k));
                yield return null;
            }
            UnityEngine.Object.Destroy(paper.gameObject);
            e.Shown = true;
            RenderEndTurn();
            var corps = carnetRt != null ? carnetRt.Find("Corps") : null;
            if (corps != null) corps.gameObject.AddComponent<Hop>();
        }

        // Le carnet fermé (24 nov.) : un registre relié de toile noire, avec son étiquette de papier « Registre ».
        // Il sautille quand une ligne arrive, et une pastille compte les lignes pas encore lues.
        void CarnetWidget()
        {
            float w = Ill ? IlInkwell.width : 60, h = Ill ? IlInkwell.height : 80;
            carnetRt = PlaceC(UIKit.Node("Carnet", endTurn), Ill ? IlInkwell.x : 1132, Ill ? IlInkwell.y : 790, w, h);
            UIKit.Stretch(UIKit.Rect(carnetRt, "Zone", Color.clear, true).rectTransform);
            var body = UIKit.Stretch(UIKit.Node("Corps", carnetRt)); // c'est lui qui sautille
            // 1840 illustré (écran final) : l'encrier est le registre
            var inkwell = Ill ? MelissaArt.Illustre("interface/deco/encrier") : null;
            var bookArt = Desk("registre_ferme");
            if (inkwell != null) DrawAt(body, inkwell, Fit(inkwell, 0, 0, w, h, 0.5f, 1f), "Encrier");
            else
            if (bookArt != null)
            {
                // 1960 : le registre dessiné du monde ; « Registre » écrit sur son étiquette
                var r = Fit(bookArt, 0, 0, w, h);
                DrawAt(body, bookArt, r, "Dessin");
                UIKit.LabelAt(body, "Registre", Hand, 13, Ink, r.x + r.width * 0.22f, r.y + r.height * 0.2f, r.width * 0.56f, r.height * 0.16f, TextAnchor.MiddleCenter, FontStyle.Bold).resizeTextForBestFit = true;
            }
            else
            {
                var g = UIKit.Stretch(UIKit.Node("Dessin", body)).gameObject.AddComponent<ShapeGraphic>();
                g.viewBox = new Rect(0, 0, w, h);
                // la tranche des pages, puis la couverture de toile noire et son dos
                g.Box(9, 6, 47, 70, EraTheme.Hex("#EFE6D2"), Ink, 1.5f);
                g.Box(4, 3, 48, 72, EraTheme.Hex("#1E1E1E"), Ink, 2f);
                g.Box(4, 3, 8, 72, EraTheme.Hex("#0E0E0E"), Color.clear, 0);
                g.Box(17, 22, 30, 16, EraTheme.Hex("#F3EBD8"), Ink, 1.2f);
                UIKit.LabelAt(body, "Registre", Hand, 13, Ink, 17, 22, 30, 16, TextAnchor.MiddleCenter, FontStyle.Bold).resizeTextForBestFit = true;
            }
            int unread = s.Carnet.Count(e => e.Shown && !e.Read);
            if (unread > 0)
            {
                var badge = UIKit.Place(UIKit.Node("Pastille", body), w - 18, -8, 24, 24);
                var bg = UIKit.Stretch(UIKit.Node("Rond", badge)).gameObject.AddComponent<ShapeGraphic>();
                bg.viewBox = new Rect(0, 0, 24, 24);
                bg.Circle(new Vector2(12, 12), 11, DueRed);
                UIKit.Stretch(UIKit.Label(badge, unread.ToString(), Ui, 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            }
            var hv = Hover.On(carnetRt);
            hv.scale = 1.08f;
            hv.onClick = OpenCarnet;
        }

        // ---- le registre ouvert : deux pages, les lignes à la suite, les comptes reportés de page en page

        int registreSpread = -1;   // la double page ouverte (-1 : la dernière écrite)
        static readonly Color BrownInk = EraTheme.Hex("#7A5A3A"), PaperLine = EraTheme.Hex("#DDD2BA"), RegPaper = EraTheme.Hex("#F6EFDF");

        class RegItem { public LogEntry E; public int Date = -1; public float H; }

        public void OpenCarnet()
        {
            if (s == null) return;
            foreach (var e in s.Carnet) if (e.Shown) e.Read = true;
            Sons.Jouer(Son.Registre);
            registreSpread = -1;
            RenderRegistre();
            if (endTurn != null && s.Phase != Phase.End) RenderEndTurn();
        }

        void RenderRegistre()
        {
            CloseModal();
            if (Ill && Reglages.LivreArrivees)   // 30 nov. : le livre, toutes les arrivées
            {
                // (30 nov. soir, Sophie : « sur la page de transition, on ne peut pas ouvrir le registre ») : à la fin de l'époque,
                // toutes les arrivées ; vide (aucune arrivée, ou F8 en début d'époque) : un mot au lieu de rien
                var all = s.Carnet.Where(e => e.Shown || s.Phase == Phase.End).OrderBy(e => e.Day).ToList();
                if (all.Count == 0) { Toast("Le registre est vide : personne n’est encore arrivé.", 2f); return; }
                OpenArrivalBook(all, false);
                return;
            }
            if (Ill && Reglages.RegistrePortraits) { RenderRegistrePortraits(); return; }   // 29 nov. (soir) : la galerie des voyageurs arrivés
            // 1960 : le registre ouvert dessiné du monde ; ses pages ont des marges (pad plus grand), le jeu écrit dessus
            var regArt = Desk("registre_ouvert");
            const float bw = 1240, bh = 700;
            float pad = regArt != null ? 52 : 14, pw = (bw - 2 * pad) / 2, ph = bh - 2 * pad;
            // playtest du 26 nov. : lignes plus hautes, pour une écriture plus grosse et plus espacée
            const float top = 118, bottom = 44, rowH = 112, dateH = 36;
            float avail = ph - top - bottom;

            // les lignes, à la suite ; la date écrite au centre quand le jour change ; puis les pages
            var entries = s.Carnet.Where(e => e.Shown).OrderBy(e => e.Day).ToList();
            var pages = new List<List<RegItem>> { new List<RegItem>() };
            float used = 0; int lastDay = -1;
            foreach (var e in entries)
            {
                var items = new List<RegItem>();
                if (e.Day != lastDay) items.Add(new RegItem { Date = e.Day, H = dateH });
                items.Add(new RegItem { E = e, H = rowH });
                float need = items.Sum(i => i.H);
                if (used + need > avail - (pages.Count > 1 ? dateH : 0) && pages[pages.Count - 1].Count > 0) { pages.Add(new List<RegItem>()); used = 0; }
                pages[pages.Count - 1].AddRange(items);
                used += need;
                lastDay = e.Day;
            }
            // sous le total des arrivées, le compte de la caisse : il lui faut sa place en bas de la dernière page
            if (used + CashSummaryHeight() > avail && pages[pages.Count - 1].Count > 0) pages.Add(new List<RegItem>());
            int spreads = (pages.Count + 1) / 2;
            if (registreSpread < 0 || registreSpread >= spreads) registreSpread = spreads - 1;

            // le registre posé ouvert sur le voile sépia ; un clic à côté le referme
            modal = UIKit.Stretch(UIKit.Node("Fenêtre du carnet", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.78f), true);
            UIKit.Stretch(veil.rectTransform);
            veil.gameObject.AddComponent<TitleHover>().click = CloseModal;
            var book = UIKit.Place(UIKit.Node("Registre ouvert", modal), (SW - bw) / 2, (SH - bh) / 2, bw, bh);
            if (regArt == null) UIKit.Stretch(UIKit.Rect(book, "Ombre", new Color(0, 0, 0, 0.35f)).rectTransform, 10, 14, -10, -14);
            var cover = UIKit.Rect(book, "Reliure", regArt != null ? Color.clear : EraTheme.Hex("#161616"), true);
            UIKit.Stretch(cover.rectTransform);
            if (regArt != null) UIKit.Stretch(MelissaArt.Image(book, regArt, 0, 0, bw, bh, "Registre dessiné").rectTransform);

            int carried = 0;
            for (int p = 0; p < registreSpread * 2; p++) carried += pages[p].Where(i => i.E != null).Sum(i => i.E.Total);
            for (int side = 0; side < 2; side++)
            {
                int pi = registreSpread * 2 + side;
                var page = UIKit.Place(UIKit.Node(side == 0 ? "Page de gauche" : "Page de droite", book), pad + side * pw, pad, pw, ph);
                if (regArt == null)
                {
                    UIKit.Stretch(UIKit.Rect(page, "Papier", RegPaper).rectTransform);
                    // le papier finement ligné
                    var lines = UIKit.Shape(page, "Lignes", 0, 0, pw, ph, new Rect(0, 0, pw, ph));
                    for (float y = top + 28; y < ph - bottom; y += 28) lines.Line(new Vector2(30, y), new Vector2(pw - 30, y), 1, PaperLine);
                    // l'ombre au pli
                    var fold = UIKit.Rect(page, "Pli", new Color(0, 0, 0, 0.16f));
                    UIKit.Place(fold.rectTransform, side == 0 ? pw - 26 : 0, 0, 26, ph);
                }
                if (pi >= pages.Count) continue;
                RegistrePage(page, pw, ph, pages[pi], pi, ref carried, top, bottom, pi == pages.Count - 1, pi > 0);
            }

            // le signet noir, qui dépasse en bas
            if (regArt == null) UIKit.Place(UIKit.Rect(book, "Signet", EraTheme.Hex("#0B0B0B")).rectTransform, bw / 2 - 7, -6, 14, bh + 40); // dans le pli
            // l'onglet « Refermer », en haut à droite
            var tab = PlaceC(UIKit.Node("Bouton Refermer", book), bw - 160, -30, 130, 40);
            UIKit.Stretch(UIKit.Rect(tab, "Bord", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(tab, "Papier", EraTheme.Hex("#F3EBD8")).rectTransform, 2, 2, 2, 0);
            UIKit.Stretch(UIKit.Label(tab, "Refermer", Hand, 24, Ink, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            var th3 = Hover.On(tab);
            th3.offset = new Vector2(0, 3);
            th3.onClick = CloseModal;
            // tourner les pages par le coin
            if (registreSpread > 0) PageCorner(book, pad, pad + ph, false, () => { registreSpread--; RenderRegistre(); });
            if (registreSpread < spreads - 1) PageCorner(book, bw - pad, pad + ph, true, () => { registreSpread++; RenderRegistre(); });
        }

        // Une page : en-têtes imprimés à l'ancienne, colonnes Demande · Réponse · Argent, filets à l'encre brune ;
        // en haut « Report » (sauf la première page), en bas « À reporter », sous la dernière ligne « Total au … ».
        void RegistrePage(RectTransform page, float pw, float ph, List<RegItem> items, int index, ref int carried, float top, float bottom, bool last, bool report)
        {
            const float mx = 34;
            float cw = pw - 2 * mx;
            float[] colX = { mx, mx + cw * 0.32f, mx + cw * 0.82f };
            float[] colW = { cw * 0.32f - 8, cw * 0.5f - 8, cw * 0.18f };
            var month = s.Era.Date(1).Split(' ');
            UIKit.LabelAt(page, "Registre des arrivées", Serif, 26, Ink, mx, 22, cw * 0.65f, 34, TextAnchor.MiddleLeft);
            UIKit.LabelAt(page, (month.Length >= 4 ? Cap(month[2]) + " " + month[3] : "") + " · folio " + (index + 1), Serif, 16, BrownInk, mx, 26, cw, 30, TextAnchor.MiddleRight);
            var rules = UIKit.Shape(page, "Filets", 0, 0, pw, ph, new Rect(0, 0, pw, ph));
            rules.Line(new Vector2(mx, 64), new Vector2(pw - mx, 64), 1.6f, BrownInk);
            string[] heads = { "Demande", "Réponse", "Argent" };
            for (int i = 0; i < 3; i++) UIKit.LabelAt(page, heads[i], Serif, 16, BrownInk, colX[i], 70, colW[i], 26, TextAnchor.MiddleLeft, FontStyle.Italic);
            rules.Line(new Vector2(mx, top - 18), new Vector2(pw - mx, top - 18), 1.2f, BrownInk);
            rules.Line(new Vector2(colX[1] - 6, 66), new Vector2(colX[1] - 6, ph - bottom), 1f, BrownInk);
            rules.Line(new Vector2(colX[2] - 6, 66), new Vector2(colX[2] - 6, ph - bottom), 1f, BrownInk);

            float y = top - 12;
            if (report)
            {
                UIKit.LabelAt(page, "Report", Hand, 20, Ink, colX[1], y, colW[1], 26, TextAnchor.MiddleRight);
                UIKit.LabelAt(page, Signed(carried) + " F", Hand, 20, Ink, colX[2], y, colW[2], 26, TextAnchor.MiddleLeft, FontStyle.Bold);
                y += 30;
            }
            foreach (var it in items)
            {
                if (it.E == null)
                {
                    UIKit.LabelAt(page, Cap(s.Era.Date(it.Date).Replace(" " + s.Era.id, "")), Hand, 25, Ink, mx, y, cw, it.H, TextAnchor.MiddleCenter, FontStyle.Bold);
                    y += it.H;
                    continue;
                }
                // playtest du 26 nov. : écriture plus grosse, en gras (plus foncée), lignes plus espacées ; le résultat et le total
                // de chaque ligne se repèrent d'un coup d'œil
                var e = it.E; var p = e.P;
                string ask = p.Who + "\n→ " + s.Era.NomVille(p.Ville) + "\navant " + DayAndDate(p.Delai) + " · " + RouteBuilder.Places(p.Places);
                var a = UIKit.LabelAt(page, ask, Hand, 22, Ink, colX[0], y + 4, colW[0], it.H - 12, TextAnchor.UpperLeft, FontStyle.Bold);
                a.lineSpacing = 0.95f; a.resizeTextForBestFit = true; a.resizeTextMinSize = 14; a.resizeTextMaxSize = 22; a.verticalOverflow = VerticalWrapMode.Truncate;
                // seule couleur : la première ligne de la réponse (vert à l'heure, rouge en retard)
                string head = e.Issue == Issue.ATemps ? "À l’heure, " + DayAndDate(e.Day)
                    : e.Issue == Issue.EnRetard ? "En retard, " + DayAndDate(e.Day) : "Mauvaise ville : " + s.Era.NomVille(e.City);
                var hc = e.Issue == Issue.ATemps ? th.Good : e.Issue == Issue.EnRetard ? DueRed : Ink;
                var hd = UIKit.LabelAt(page, head, Hand, 26, hc, colX[1], y + 2, colW[1], 30, TextAnchor.MiddleLeft, FontStyle.Bold);
                hd.resizeTextForBestFit = true; hd.resizeTextMinSize = 18; hd.resizeTextMaxSize = 26; hd.verticalOverflow = VerticalWrapMode.Truncate;
                var tx = UIKit.LabelAt(page, e.Text ?? "", Hand, 20, Ink, colX[1], y + 34, colW[1], it.H - 40, TextAnchor.UpperLeft, FontStyle.Bold);
                tx.lineSpacing = 0.95f; tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 14; tx.resizeTextMaxSize = 20;
                tx.verticalOverflow = VerticalWrapMode.Truncate;
                string money = "billet " + e.Billet + "\nfrais −" + e.Fee + "\nbonus +" + e.Bonus;
                var m = UIKit.LabelAt(page, money, Hand, 18, Ink, colX[2], y + 2, colW[2], 72, TextAnchor.UpperLeft, FontStyle.Bold);
                m.lineSpacing = 1f;
                UIKit.LabelAt(page, "= " + Signed(e.Total) + " F", Hand, 26, Ink, colX[2], y + 72, colW[2], 32, TextAnchor.MiddleLeft, FontStyle.Bold);
                rules.Line(new Vector2(mx, y + it.H - 3), new Vector2(pw - mx, y + it.H - 3), 0.8f, PaperLine);
                carried += e.Total;
                y += it.H;
            }
            if (last)
            {
                var lastE = items.LastOrDefault(i => i.E != null)?.E;
                string day = lastE != null ? DayAndDate(lastE.Day) : DayAndDate(s.Day);
                // registre vide : le message d'abord, le total en dessous
                if (s.Carnet.All(x => !x.Shown)) { UIKit.LabelAt(page, "Aucune arrivée pour l’instant.", Hand, 24, Ink, mx, y + 4, cw, 30, TextAnchor.MiddleCenter, FontStyle.Bold); y += 44; }
                rules.Line(new Vector2(colX[2] - 6, y + 4), new Vector2(pw - mx, y + 4), 1.2f, BrownInk);
                UIKit.LabelAt(page, "Arrivées au " + day, Hand, 23, Ink, colX[0], y + 6, colX[2] - colX[0] - 12, 30, TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.LabelAt(page, Signed(carried) + " F", Hand, 23, Ink, colX[2], y + 6, colW[2], 30, TextAnchor.MiddleLeft, FontStyle.Bold);
                CashSummary(page, rules, colX, colW, pw - mx, y + 40);
            }
            else
            {
                UIKit.LabelAt(page, "À reporter", Hand, 20, Ink, colX[1], ph - bottom + 6, colW[1], 26, TextAnchor.MiddleRight);
                UIKit.LabelAt(page, Signed(carried) + " F", Hand, 20, Ink, colX[2], ph - bottom + 6, colW[2], 26, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }

        static string Signed(int n) => (n >= 0 ? "+" : "−") + Mathf.Abs(n);

        // Le compte de la caisse (playtest du 26 nov.) : tout ce qui est entré ou sorti, en plus des arrivées, jusqu'à la caisse.
        // Les arrivées comptent billet − frais + bonus ; le billet et les frais entrent pourtant dans la caisse dès le départ :
        // pour ceux qui ne sont pas encore arrivés, ils sont sur leur propre ligne.
        public static List<(string label, int amount)> CashLines(GameState s)
        {
            int arrivals = s.Carnet.Where(e => e.Shown).Sum(e => e.Total);
            int travel = s.Ledgered(Caisse.Billets) + s.Ledgered(Caisse.Frais) + s.Ledgered(Caisse.Bonus);
            var l = new List<(string, int)>();
            if (s.StartMoney != 0) l.Add(("Caisse au départ", s.StartMoney));
            l.Add(("Argent du matin", s.Ledgered(Caisse.Matin)));
            if (travel != arrivals) l.Add(("Partis, pas encore arrivés (billet − frais)", travel - arrivals));
            if (s.Ledgered(Caisse.Prime) != 0) l.Add(("Cartes Prime", s.Ledgered(Caisse.Prime)));
            if (s.Ledgered(Caisse.Actions) != 0) l.Add(("Actions jouées", s.Ledgered(Caisse.Actions)));
            // 28 nov. (soir) : chaque achat du lundi et du vendredi a sa ligne (« Caisse en fer : −10 F »)
            foreach (var (name, price) in s.Purchases) l.Add((name, -price));
            int other = s.Ledgered(Caisse.Achats) + s.Purchases.Sum(x => x.price);
            if (other != 0) l.Add(("Achats (cartes, lignes, service)", other));
            return l;
        }

        float CashSummaryHeight() => s == null ? 0 : 40 + 30 * CashLines(s).Count + 44;

        void CashSummary(RectTransform page, ShapeGraphic rules, float[] colX, float[] colW, float right, float y)
        {
            foreach (var (label, amount) in CashLines(s))
            {
                UIKit.LabelAt(page, label, Hand, 21, Ink, colX[0], y, colX[2] - colX[0] - 12, 28, TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.LabelAt(page, Signed(amount) + " F", Hand, 21, Ink, colX[2], y, colW[2], 28, TextAnchor.MiddleLeft, FontStyle.Bold);
                y += 30;
            }
            rules.Line(new Vector2(colX[2] - 6, y + 2), new Vector2(right, y + 2), 1.2f, BrownInk);
            rules.Line(new Vector2(colX[2] - 6, y + 6), new Vector2(right, y + 6), 1.2f, BrownInk);
            UIKit.LabelAt(page, "Caisse", Hand, 26, Ink, colX[0], y + 8, colX[2] - colX[0] - 12, 32, TextAnchor.MiddleRight, FontStyle.Bold);
            var total = UIKit.LabelAt(page, s.Money + " F", Hand, 26, Ink, colX[2], y + 8, colW[2], 32, TextAnchor.MiddleLeft, FontStyle.Bold);
            total.name = "Caisse du registre";
        }

        // Un coin de page à tourner : un petit triangle replié.
        void PageCorner(RectTransform book, float x, float y, bool right, Action onClick)
        {
            const float d = 46;
            var rt = PlaceC(UIKit.Node(right ? "Page suivante" : "Page précédente", book), right ? x - d : x, y - d, d, d);
            UIKit.Stretch(UIKit.Rect(rt, "Zone", Color.clear, true).rectTransform);
            var g = UIKit.Stretch(UIKit.Node("Coin", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, d, d);
            var tri = right ? new[] { new Vector2(d, 0), new Vector2(d, d), new Vector2(0, d) } : new[] { new Vector2(0, 0), new Vector2(d, d), new Vector2(0, d) };
            g.Polygon(tri, EraTheme.Hex("#E4D8BE"));
            g.Polyline(tri, 1.5f, BrownInk, 0, 0, true);
            var hv = Hover.On(rt);
            hv.scale = 1.12f;
            hv.onClick = onClick;
        }

        // La fin de l'époque, dans la colonne des tickets (vide à ce moment-là).
        GameState endJingle;   // 30 nov. : le jingle de la fin, une fois par partie

        void End()
        {
            if (endJingle != s) { endJingle = s; Sons.Jouer(Son.FinEpoque); }
            if (Ill && Reglages.FinIllustree) { IlEnd(); return; }   // 30 nov. : l'écran de fin illustré (GameView.Fin.cs)
            var box = UIKit.MakeBox(overlay, "Fin", 872, 30, 394, 676, th.Panel, th.Ink, 3, 6, th.Ink);
            var c = box.Content;
            UIKit.Recit(c, "Fin de l’époque · " + s.Era.Date(s.Day), 16, 14, th);
            bool final = !string.IsNullOrEmpty(s.Era.epilogue);
            if (final)
            {
                // 2020 : le score final, argent moins la pénalité de Suie (acceptée, à tester)
                UIKit.LabelAt(c, Epilogue.Score(s) + " F", th.TitleFont, 52, th.Ink, 16, 46, 360, 60);
                UIKit.LabelAt(c, "score final : " + s.Money + " F dans la caisse − " + Epilogue.Penalty(s) + " F pour " + s.SuieCount + " Suie restante" + (s.SuieCount > 1 ? "s" : ""), Ui, 13, th.Muted, 16, 104, 360, 20);
            }
            else
            {
                UIKit.LabelAt(c, s.Money + " F", th.TitleFont, 52, th.Ink, 16, 46, 360, 60);
                UIKit.LabelAt(c, "dans la caisse de l’agence", Ui, 13, th.Muted, 16, 104, 360, 20);
            }
            float y = 136;
            if (final)
            {
                // 2020 : l'agence (Lina), le corridor, deux ou trois conséquences de dossiers rencontrés
                UIKit.LabelAt(c, WorldName(s.Era.monde), th.TitleFont, 22, th.Hi, 16, y, 360, 28);
                y += 32;
                foreach (var l in Epilogue.Lines(s))
                {
                    UIKit.LabelAt(c, l.Titre, Ui, 12, th.Ink, 16, y, 360, 16, TextAnchor.UpperLeft, FontStyle.Bold);
                    var tx = UIKit.LabelAt(c, l.Texte, th.TextFont, 14, th.Ink, 16, y + 16, 360, 60);
                    y += 22 + Mathf.Max(18, UIKit.FitHeight(tx, 360));
                }
            }
            else if (s.Future != null)
            {
                // 1960 → 2020 : le futur et sa cause, en une phrase factuelle (les compteurs restent internes)
                UIKit.LabelAt(c, "Vers 2020 : " + NextWorldName(), th.TitleFont, 22, th.Hi, 16, y, 360, 28);
                var why = UIKit.LabelAt(c, "« " + s.Future.Nom + " ». " + s.Future.Raison, th.TextFont, 15, th.Ink, 16, y + 30, 360, 60);
                y += 40 + Mathf.Max(20, UIKit.FitHeight(why, 360));
                foreach (var a in s.Era.arcs)
                {
                    var st = Futures.ArcState(s, a);
                    if (st == null) continue;
                    var tx = UIKit.LabelAt(c, a.nom + " · " + st.nom.ToLowerInvariant() + ". " + st.texte, th.TextFont, 14, th.Muted, 16, y, 360, 60);
                    y += 8 + Mathf.Max(20, UIKit.FitHeight(tx, 360));
                }
            }
            else if (s.World != null)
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
                UIKit.LabelAt(c, (f?.Who ?? "Famille " + (fam?.nom ?? fil)) + (ok ? " · réussi" : FamilyDeclined(fil) ? " · refusé (ton choix)" : " · raté"), Ui, 12, ok ? th.Good : FamilyDeclined(fil) ? th.Muted : th.Bad, 46, y, 320, 16, TextAnchor.UpperLeft, FontStyle.Bold);
                var tx = UIKit.LabelAt(c, f?.Text ?? "", th.TextFont, 15, th.Ink, 46, y + 16, 320, 44);
                y += 26 + Mathf.Max(20, UIKit.FitHeight(tx, 320));
            }
            UIKit.LabelAt(c, "À l’heure : " + s.Delivered + " · en retard : " + s.Late + " · mauvaise ville : " + s.Astray + " · refusés (ton choix) : " + s.Declined.Count + " · non réalisés : " + (s.Refused - s.Declined.Count)
                + (s.Lost > 0 ? " · repartis : " + s.Lost : "") + "\nSuie dans le deck : " + s.SuieCount + " · arbres restants sur la carte : " + Mathf.Max(0, s.Era.arbres.Count - Mathf.RoundToInt(s.SuieCount * 1.6f)),
                Ui, 12, th.Muted, 16, y + 6, 360, 40);
            if (!final) UIKit.LabelAt(c, "La carte reste telle que tu l’as laissée.", Ui, 12, th.Muted, 16, 500, 360, 20);
            if (bilan != null) UIKit.MakeButton(c, "Bilan " + (final ? "final" : s.Future != null ? "pour 2020" : "pour 1960") + " (tests)", 16, 528, 354, 40, th, OpenBilan, true, 15, 2);
            if (HasNextEra())
            {
                string nextId = data.epoques[data.epoques.FindIndex(e => e.id == s.Era.id) + 1].id;
                var go = UIKit.MakeButton(c, "Passer à " + nextId + " · " + NextWorldName(), 16, 590, 354, 50, th, ContinueEra, false, 18);
                go.name = "Bouton Passer à " + nextId;
                UIKit.MakeButton(c, "Rejouer " + s.Era.id, 16, 616 + 30, 170, 24, th, () => StartGame(), true, 13, 2);
                UIKit.MakeButton(c, "Changer d’époque", 200, 616 + 30, 170, 24, th, ShowWelcome, true, 13, 2);
                return;
            }
            UIKit.MakeButton(c, "Rejouer " + s.Era.id, 16, 590, 170, 50, th, () => StartGame(), false, 18);
            UIKit.MakeButton(c, "Changer d’époque", 200, 590, 170, 50, th, ShowWelcome, true, 15);
        }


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
            bool final = !string.IsNullOrEmpty(bilan.origine) || bilan.epilogues.Count > 0;
            UIKit.LabelAt(box, "Bilan de " + bilan.epoque + (final ? "" : bilan.futurs.Count > 0 ? " pour 2020" : " pour 1960"), Hand, 42, Ink, 32, 20, 800, 50, TextAnchor.MiddleLeft, FontStyle.Bold);
            var close = TextButton(box, "Fermer", bw - 32 - 130, 24, 130, 46, 28, CloseModal);

            string left = final
                ? "Monde : " + bilan.mondeJoue + " · depuis " + bilan.origine + "\n" +
                  "Score : " + bilan.score + " F (argent " + bilan.argent + " F − " + bilan.penaliteSuie + " F de pénalité, " + bilan.suie + " Suie)\n\n" +
                  string.Join("\n", bilan.epilogues) + "\n\n" +
                  "Lignes ouvertes : " + string.Join(", ", bilan.lignes) + "\n" +
                  "Deck final (" + bilan.deck.Count + " cartes) : " + string.Join(", ", bilan.deck.GroupBy(n => n).Select(g => (g.Count() > 1 ? g.Count() + " × " : "") + g.Key)) +
                  (bilanPath != null ? "\n\nEnregistré : " + bilanPath : "")
                : bilan.futurs.Count > 0
                ? "Monde joué : " + bilan.mondeJoue + "\nVers 2020 : " + bilan.monde + (string.IsNullOrEmpty(bilan.departage) ? "" : " (" + bilan.departage + ")") + "\n" + bilan.raison + "\n\n" +
                  "Scores (2 × dossiers-signature à temps + semaines de pratique, 2 au plus) :\n" +
                  string.Join("\n", bilan.futurs.Select(f => "· " + f.nom + " : " + f.total + " (" + f.signatures + " dossier" + (f.signatures > 1 ? "s" : "") + ", " + f.semaines + " semaine" + (f.semaines > 1 ? "s" : "") + ")")) + "\n\n" +
                  string.Join("\n", bilan.arcs) + "\n\n" +
                  "Lignes ouvertes : " + string.Join(", ", bilan.lignes) + "\n" +
                  "Argent : " + bilan.argent + " F · Suie : " + bilan.suie + "\n" +
                  "Deck final (" + bilan.deck.Count + " cartes) : " + string.Join(", ", bilan.deck.GroupBy(n => n).Select(g => (g.Count() > 1 ? g.Count() + " × " : "") + g.Key)) +
                  (bilanPath != null ? "\n\nEnregistré : " + bilanPath : "")
                : "Monde de 1960 : " + WorldName(bilan.monde) + "\n\n" +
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
            if (pendingBoard != null) { var p = pendingBoard; pendingBoard = null; AfterBoard(p); }
            if (pendingWarn != null) { var w = pendingWarn; pendingWarn = null; WarnBoarding(w); }
            AfterApplyFx();
        }

        void Say(string m, bool isWarn = false)
        {
            msg = m;
            nopePending = isWarn ? m : null;   // bloc 4 : la raison d'un refus s'écrit sur un petit papier
            warn = isWarn;
        }

        void RenderMsg()
        {
            if (msgText == null) return;
            // plus aucun bandeau de texte sur la carte (24 nov.) : les messages restent pour les tests, sans être affichés
            msgBox.gameObject.SetActive(false);
            msgText.text = msg ?? "";
            msgText.color = warn ? th.Bad : th.Ink;
            float w = Mathf.Min(MapW - 36, UIKit.FitWidth(msgText) + 20);
            msgText.horizontalOverflow = HorizontalWrapMode.Wrap;
            // les messages longs (texte du GDD + règle) passent sur plusieurs lignes
            var gen = msgText.GetGenerationSettings(new Vector2(Mathf.Max(80, w) - 16, 0));
            float h = Mathf.Max(30, msgText.cachedTextGeneratorForLayout.GetPreferredHeight(msgText.text, gen) / msgText.pixelsPerUnit + 10);
            msgBox.sizeDelta = new Vector2(Mathf.Max(80, w), h);
            // le bandeau des consignes du bas est retiré (23 nov.) : le tuto sera repensé, sans texte à l'écran
            ShowNope();
        }

        public void Escape()
        {
            if (tripCard != null) { CloseTripCard(); return; }
            if (bilanOpen) { CloseNightBilan(); return; }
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
            var off = ghostOffset;
            // en haut de l'écran (Anvers, Londres…), la vignette passe en bas à droite du curseur pour rester visible
            if (local.y + off.y + ghostOffset.y > dragLayer.rect.yMax) off.y = -off.y;
            ghost.anchoredPosition = local + off;
        }

        void EndDrag()
        {
            if (ghost != null) UnityEngine.Object.Destroy(ghost.gameObject);
            ghost = null;
            ghostOffset = Vector2.zero;
            if (dragSource != null) dragSource.alpha = 1;
            dragSource = null;
            hooked = null;
            hold.Card = null; hold.Pax = null; hold.HoverEdge = null; hold.HoverRoute = null; hold.HoverCity = null; hold.Hooked = null;
        }

        // Le lundi (26 nov.) : la ligne qui vient de s'ouvrir, annoncée avec la date du matin.
        string LinesNote() => s == null || s.NewLines.Count == 0 ? "" : " · nouvelle ligne " + DayFlow.LinesName(s, s.NewLines.Select(k => s.Era.Troncon(k)).Where(e => e != null).ToList());

        void Toast(string text, float hold = 1.1f)
        {
            UIKit.Clear(toastLayer);
            var r = UIKit.Recit(toastLayer, text, 0, 0, th, 26);
            var x = (W - r.sizeDelta.x) / 2;
            r.anchoredPosition = new Vector2(x, -70);
            var cg = r.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            ctl.StartCoroutine(Fade(cg, hold));
        }

        static IEnumerator Fade(CanvasGroup cg, float hold = 1.1f)
        {
            yield return new WaitForSeconds(hold);
            for (float t = 0; t < 0.4f && cg != null; t += Time.deltaTime) { cg.alpha = 1 - t / 0.4f; yield return null; }
            if (cg != null) UnityEngine.Object.Destroy(cg.gameObject);
        }

        // Étiquette au survol, centrée au-dessus de (x, y) dans le parent ; cachée par défaut.
        // paper : petit papier crème à bord brun, comme l'étiquette « arrive … » de la carte (tampon du prix, 26 nov.)
        RectTransform Tip(RectTransform parent, string text, float x, float y, Color border, bool paper = false)
        {
            float w = UIKit.TextWidth(text, Hand, 22, HandStyle) + 28;
            var box = UIKit.MakeBox(parent, "Étiquette", x - w / 2, y - 34, w, 32, paper ? EraTheme.Hex("#F6EFDF") : Color.white,
                paper ? EraTheme.Hex("#7A5A3A") : border, paper ? 1.5f : 2, 0, Ink);
            var t = UIKit.Label(box.Content, text, Hand, 22, Ink, TextAnchor.MiddleCenter, HandStyle);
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
