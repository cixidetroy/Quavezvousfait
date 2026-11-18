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
    // Toute l'interface, construite en code sur une scène fixe de 1280 x 720 (comme les maquettes).
    // Elle ne fait qu'afficher l'état et appeler les règles (DayFlow, RouteBuilder, WaitingRoom).
    public class GameView
    {
        const float W = 1280, H = 720;
        // zones de l'écran de jeu (repère des maquettes)
        const float RoomX = 872, RoomY = 62, RoomW = 394, RoomH = 494, BenchH = 128;
        const float HandX = 214, HandY = 568, HandW = 802;

        readonly GameController ctl;
        readonly GameData data;
        readonly RectTransform stage, screen, dragLayer, toastLayer;
        readonly Image stageBg;
        EraTheme th;
        GameState s;

        // écran de jeu
        MapView map;
        readonly MapHold hold = new MapHold();
        RectTransform top, room, hand, cash, endTurn, overlay, msgBox;
        Text msgText, hintText;
        Card selCard;
        Traveler selPax;
        string msg;
        bool warn;

        // glisser-déposer
        RectTransform ghost;
        CanvasGroup dragSource;
        bool overBench;

        // accueil
        string wEra = "1840", wDeck;
        readonly Dictionary<string, string> wVariants = new Dictionary<string, string>();
        readonly System.Random rnd = new System.Random();

        Font Ui => FontLib.Get(FontLib.Inter);
        bool Playing => s != null && s.Phase == Phase.Day && hold.Anim < 0;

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
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            UIKit.Stretch(UIKit.Rect(canvasGo.transform, "Cadre", EraTheme.Hex("#141417")).rectTransform);
            stage = UIKit.Node("Scène 1280x720", canvasGo.transform);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(W, H);
            stage.gameObject.AddComponent<RectMask2D>();
            stageBg = UIKit.Rect(stage, "Fond", Color.white);
            UIKit.Stretch(stageBg.rectTransform);
            screen = UIKit.Stretch(UIKit.Node("Écran", stage));
            toastLayer = UIKit.Stretch(UIKit.Node("Annonces", stage));
            dragLayer = UIKit.Stretch(UIKit.Node("Glisser", stage));
        }

        void SetTheme(string era)
        {
            th = EraTheme.For(era);
            stageBg.color = th.Paper;
            UIKit.Clear(screen);
            UIKit.Clear(toastLayer);
            UIKit.Clear(dragLayer);
            map = null;
        }

        public void ShowError(string message)
        {
            SetTheme("1840");
            UIKit.LabelAt(screen, "Le bureau carbone", th.TitleFont, 40, th.Ink, 80, 200, 1120, 60);
            UIKit.LabelAt(screen, message, Ui, 18, th.Bad, 80, 280, 1120, 200);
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
            UIKit.LabelAt(screen, "Version 0 · " + (data.version ?? "") + " · une époque = " + data.parametres.journees + " journées", Ui, 13, th.Muted, 62, 84, 900, 20);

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
                var names = dk.cartes.GroupBy(k => k).Select(g => (g.Count() > 1 ? g.Count() + " × " : "") + DayFlow.CardName(era, g.Key));
                UIKit.LabelAt(b.Content, dk.cartes.Count + " cartes : " + string.Join(" · ", names), Ui, 13, th.Ink, 12, 78, pw - 24, 48, TextAnchor.UpperLeft, FontStyle.Bold);
                var name = dk.nom;
                Clickable(b, () => { wDeck = name; ShowWelcome(); });
            }

            UIKit.MakeButton(screen, "Ouvrir l’agence", 1000, 640, 220, 54, th, StartGame, false, 22);
            UIKit.LabelAt(screen, "F5 : revenir ici · Échap : lâcher la carte ou la personne tenue · F8 : époque suivante (triche), Maj+F8 : précédente", Ui, 12, th.Muted, 62, 668, 900, 20);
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
            foreach (var rt in screen.GetComponentsInChildren<RectTransform>())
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
            BuildBoard();
            Say("Glisse une carte de transport sur un tronçon qui part de Bruxelles, puis glisse des voyageurs dessus.");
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
            top = UIKit.Place(UIKit.Node("Bandeau", screen), 0, 0, W, 50);
            map = new MapView(screen, 14, 62);
            map.Clicked = OnMapClick;
            map.Cut = (r, i) => { if (Playing) Apply(RouteBuilder.Cut(s, r, i)); };
            map.Unboard = (r, t) => { if (Playing) Apply(RouteBuilder.Unboard(s, r, t)); };
            msgBox = UIKit.MakeBox(map.Inner, "Message", 8, 8, 540, 26, th.Paper, th.Ink, 2, 2, th.Ink).Root;
            msgText = UIKit.Label(msgBox.Find("Contenu"), "", Ui, 13, th.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(msgText.rectTransform, 8, 0, 8, 0);
            var hintBox = UIKit.MakeBox(map.Inner, "Aide", 8, MapView.H - 32, 620, 24, th.Ink, th.Ink, 0, 0, th.Ink);
            hintText = UIKit.Label(hintBox.Content, "", Ui, 12, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(hintText.rectTransform, 10, 0, 8, 0);
            room = UIKit.Place(UIKit.Node("Salle d’attente", screen), RoomX, RoomY, RoomW, RoomH);
            cash = UIKit.Place(UIKit.Node("Caisse", screen), 14, 568, 186, 140);
            hand = UIKit.Place(UIKit.Node("Main", screen), HandX, HandY, HandW, 146);
            endTurn = UIKit.Place(UIKit.Node("Fin de journée", screen), 1030, 568, 236, 140);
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
            map.Render(s, th, hold);
            msgBox.SetAsLastSibling();
            hintText.transform.parent.parent.SetAsLastSibling();
        }

        void RenderTop()
        {
            UIKit.Clear(top);
            UIKit.Stretch(UIKit.Rect(top, "Fond", th.TopBg).rectTransform);
            UIKit.Place(UIKit.Rect(top, "Trait", th.Ink).rectTransform, 0, 47, W, 3);
            UIKit.LabelAt(top, "AGENCE VANDERMEULEN", th.TitleFont, 24, th.TopInk, 18, 10, 360, 32, TextAnchor.MiddleLeft);
            UIKit.LabelAt(top, Cap(s.Era.Date(s.Day)) + " · jour " + s.Day + " sur " + s.Days, Ui, 14, th.TopInk, 360, 14, 340, 22, TextAnchor.MiddleLeft);
            for (int d = 1; d <= s.Days; d++)
            {
                var c = d < s.Day ? th.TopInk : d == s.Day ? th.Hi : th.TopBg;
                var pip = UIKit.MakeBox(top, "Jour " + d, 700 + (d - 1) * 26, 21, 22, 9, c, th.TopInk, 1.5f, 0, th.Ink);
            }
            UIKit.LabelAt(top, "Caisse", Ui, 13, th.TopInk, 1040, 16, 80, 20, TextAnchor.MiddleRight);
            UIKit.LabelAt(top, s.Money + " F", th.TitleFont, 30, th.TopInk, 1124, 6, 140, 38, TextAnchor.MiddleLeft);
        }

        // Salle d'attente v2 (maquette de Sophie, 18 nov.) : un guichet, la file, le banc.
        void RenderRoom()
        {
            UIKit.Clear(room);
            if (s.Phase == Phase.End) return;
            UIKit.MakeBox(room, "Cadre", 0, 0, RoomW, RoomH, th.Panel, th.Ink, 2.5f, 0, th.Ink);
            UIKit.LabelAt(room, "Salle d’attente", th.TitleFont, 20, th.Ink, 12, 6, 220, 26);
            var waiting = s.Waiting.Where(t => !t.OnBench).ToList();
            UIKit.LabelAt(room, waiting.Count == 0 ? "personne" : waiting.Count + (waiting.Count > 1 ? " personnes" : " personne"), Ui, 12, th.Muted, 200, 12, 182, 20, TextAnchor.UpperRight);

            // le banc n'a pas de limite : il grandit avec le nombre de personnes posées dessus
            var benched = s.Bench.ToList();
            float benchH = Mathf.Clamp(36 + benched.Count * 34, 92, RoomH - 300);
            float by = RoomH - benchH;

            // au guichet : une personne à la fois
            var front = WaitingRoom.Counter(s);
            const float gy = 36, gh = 148;
            if (front != null) Guichet(front, 8, gy, RoomW - 16, gh);
            else
            {
                var empty = UIKit.MakeBox(room, "Guichet", 8, gy, RoomW - 16, gh, th.Soft, th.Ink, 2, 0, th.Ink);
                UIKit.Stretch(UIKit.Label(empty.Content, s.Phase == Phase.Day ? "Personne au guichet : tout le monde est servi." : "", Ui, 14, th.Muted, TextAnchor.MiddleCenter).rectTransform, 12, 0, 12, 0);
            }

            // la file : les autres voyageurs du jour, en petites bulles
            var file = waiting.Where(t => t != front).ToList();
            float fy = gy + gh + 8;
            UIKit.LabelAt(room, "La file" + (file.Count > 0 ? " · " + file.Count : ""), th.TitleFont, 16, th.Ink, 12, fy, 200, 22);
            fy += 24;
            float fh = by - fy - 6;
            int rows = (file.Count + 1) / 2;
            float bh = rows == 0 ? 0 : Mathf.Min(42, (fh - 6 * (rows - 1)) / rows);
            float bw = (RoomW - 16 - 8) / 2f;
            for (int i = 0; i < file.Count; i++) Bubble(file[i], 8 + (i % 2) * (bw + 8), fy + (i / 2) * (bh + 6), bw, bh);
            if (file.Count == 0) UIKit.LabelAt(room, "Personne d’autre n’attend.", Ui, 12, th.Muted, 12, fy, 300, 18);

            // le banc : « Revenez demain »
            var bench = UIKit.MakeBox(room, "Banc", 6, by, RoomW - 12, benchH - 6, overBench ? th.ActionBg : th.Soft, overBench ? th.Hi : th.Ink, overBench ? 3 : 2, 0, th.Ink);
            bench.Fill.raycastTarget = true;
            UIKit.LabelAt(bench.Content, "Le banc · revient demain" + (benched.Count > 0 ? " · " + benched.Count : ""), th.TitleFont, 16, th.Ink, 8, 4, 250, 22);
            UIKit.LabelAt(bench.Content, "−" + s.P.pertePrimeBanc + " F par nuit", Ui, 11, th.Muted, 230, 8, 146, 18, TextAnchor.UpperRight);
            Pointer.On(bench.Root.gameObject).Click = _ => ClickBench();
            float step = benched.Count == 0 ? 34 : Mathf.Min(34, (benchH - 40) / benched.Count);
            for (int i = 0; i < benched.Count; i++) BenchRow(benched[i], 14, by + 28 + i * step, RoomW - 28, step - 4);
        }

        void Guichet(Traveler t, float x, float y, float w, float h)
        {
            var fam = t.Family ? EraTheme.Family(t.Cas.fil) : th.Ink;
            bool sel = selPax == t;
            var box = UIKit.MakeBox(room, t.Who, x, y, w, h, Color.white, sel ? th.Hi : (t.Family ? fam : th.Ink), sel ? 3.5f : t.Family ? 3 : 2.5f, 3, th.Ink);
            box.Fill.raycastTarget = true;
            var c = box.Content;
            UIKit.LabelAt(c, "AU GUICHET", Ui, 10, th.Muted, 10, 6, 120, 14, TextAnchor.UpperLeft, FontStyle.Bold);
            var face = UIKit.Shape(c, "Portrait", 10, 24, 56, 56, new Rect(0, 0, 40, 40));
            Portrait(face, t);
            float tx = 76, tw = w - tx - 10;
            UIKit.LabelAt(c, t.Who.ToUpperInvariant(), Ui, 11, t.Family ? fam : th.Gold, tx, 22, tw, 16, TextAnchor.UpperLeft, FontStyle.Bold);
            var line = UIKit.LabelAt(c, t.Cas.replique, th.TextFont, 16, th.Ink, tx, 38, tw, 40);
            line.verticalOverflow = VerticalWrapMode.Truncate;
            line.lineSpacing = 0.9f;
            UIKit.LabelAt(c, "→ " + s.Era.NomVille(t.Ville) + " · " + s.Era.Deadline(t.Delai) + " · " + t.Prime + " F" + (t.Places > 1 ? " · " + RouteBuilder.Places(t.Places) : ""),
                Ui, 12, th.Ink, 10, 84, w - 20, 18, TextAnchor.UpperLeft, FontStyle.Bold);
            if (t.NightsOnBench > 0) DepuisHier(c, w - 92, 4);
            var wait = UIKit.MakeButton(c, "Attendez un peu", 10, h - 40, (w - 30) / 2, 30, th, () => { if (Playing) Apply(WaitingRoom.Wait(s, t)); }, true, 14, 2);
            wait.interactable = s.Waiting.Count(o => !o.OnBench) > 1;
            var tomorrow = UIKit.MakeButton(c, "Revenez demain", 20 + (w - 30) / 2, h - 40, (w - 30) / 2, 30, th, () => { if (Playing) Apply(WaitingRoom.ToBench(s, t)); }, false, 14, 2);
            tomorrow.interactable = WaitingRoom.CanBench(s, t, out _);
            Draggable(box, t);
        }

        void Bubble(Traveler t, float x, float y, float w, float h)
        {
            var fam = t.Family ? EraTheme.Family(t.Cas.fil) : th.Ink;
            bool sel = selPax == t;
            var box = UIKit.MakeBox(room, t.Who, x, y, w, h, Color.white, sel ? th.Hi : fam, sel ? 3 : t.Family ? 2.5f : 1.5f, 2, th.Ink);
            box.Fill.raycastTarget = true;
            var c = box.Content;
            UIKit.LabelAt(c, t.Who, Ui, 11, t.Family ? fam : th.Ink, 8, 3, w - 16, 15, TextAnchor.UpperLeft, FontStyle.Bold);
            if (h >= 32) UIKit.LabelAt(c, s.Era.NomVille(t.Ville) + " · " + s.Era.Deadline(t.Delai), Ui, 10, th.Muted, 8, 18, w - 16, 14);
            if (t.NightsOnBench > 0) DepuisHier(c, w - 80, h - 18);
            Draggable(box, t);
        }

        void BenchRow(Traveler t, float x, float y, float w, float h)
        {
            var fam = t.Family ? EraTheme.Family(t.Cas.fil) : th.Ink;
            var box = UIKit.MakeBox(room, t.Who, x, y, w, h, Color.white, selPax == t ? th.Hi : fam, selPax == t ? 3 : 1.5f, 0, th.Ink);
            box.Fill.raycastTarget = true;
            var c = box.Content;
            UIKit.LabelAt(c, t.Who + " · " + s.Era.NomVille(t.Ville) + " · " + s.Era.Deadline(t.Delai) + " · " + t.Prime + " F", Ui, 11, th.Ink, 8, (h - 16) / 2 - 1, w - 84, 16, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.MakeButton(c, "retirer", w - 70, (h - 6 - 20) / 2, 62, 20, th, () => { if (Playing) Apply(WaitingRoom.FromBench(s, t)); }, true, 11, 0);
            Draggable(box, t);
        }

        void DepuisHier(Transform parent, float x, float y)
        {
            var tag = UIKit.MakeBox(parent, "Depuis hier", x, y, 74, 15, th.Bad, th.Bad, 0, 0, th.Ink);
            UIKit.Stretch(UIKit.Label(tag.Content, "Depuis hier", Ui, 10, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
        }

        // On glisse n'importe qui sur un trajet, depuis le guichet, la file ou le banc.
        void Draggable(UIKit.Box box, Traveler t)
        {
            var p = Pointer.On(box.Root.gameObject);
            p.Click = _ => ClickPerson(t);
            p.Begin = e =>
            {
                if (!Playing) return;
                selCard = null; selPax = null; hold.Card = null;
                hold.Pax = t;
                dragSource = Dim(box.Root.gameObject);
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
                bool ob = OverBench(e.position);
                if (hr != hold.HoverRoute) { hold.HoverRoute = hr; RenderMap(); }
                if (ob != overBench) { overBench = ob; SetBenchHighlight(ob); }
            };
            p.End = e =>
            {
                if (hold.Pax != t) return;
                var r = hold.HoverRoute;
                bool ob = OverBench(e.position);
                EndDrag();
                if (r != null) Apply(RouteBuilder.Board(s, t, r));
                else if (ob) Apply(WaitingRoom.ToBench(s, t));
                else RenderAll();
            };
        }

        public void ClickPerson(Traveler t)
        {
            if (!Playing) return;
            selCard = null; hold.Card = null;
            WaitingRoom.Call(s, t); // une bulle de la file cliquée passe au guichet
            selPax = selPax == t ? null : t;
            if (selPax != null) Say(t.Who + " : " + s.Era.NomVille(t.Ville) + " " + s.Era.Deadline(t.Delai) + ". Clique un trajet qui passe par là, ou le banc.");
            else Say(null);
            RenderAll();
        }

        public void ClickBench()
        {
            if (!Playing || selPax == null) return;
            var t = selPax;
            selPax = null;
            Apply(WaitingRoom.ToBench(s, t));
        }

        bool OverBench(Vector2 screenPos)
        {
            var bench = room.Find("Banc") as RectTransform;
            return bench != null && RectTransformUtility.RectangleContainsScreenPoint(bench, screenPos, null);
        }

        void SetBenchHighlight(bool on)
        {
            var bench = room.Find("Banc");
            if (bench == null) return;
            var border = bench.Find("Bord")?.GetComponent<Image>();
            var fill = bench.Find("Fond")?.GetComponent<Image>();
            if (border != null) border.color = on ? th.Hi : th.Ink;
            if (fill != null) fill.color = on ? th.ActionBg : th.Soft;
        }

        // Personnage placeholder : buste et tête ; la couleur de la famille autour.
        void Portrait(ShapeGraphic g, Traveler t)
        {
            var ring = t.Family ? EraTheme.Family(t.Cas.fil) : th.Muted;
            var body = th.Bodies[Mathf.Abs(t.Cas.cle.GetHashCode()) % th.Bodies.Length];
            g.Disc(new Vector2(20, 20), 18, th.Soft, ring, 2.5f);
            g.Path("M7 36 Q8 26 20 26 Q32 26 33 36 Z", body, th.Ink, 1.3f);
            g.Disc(new Vector2(20, 17), 7, Color.white, th.Ink, 1.3f);
            g.Circle(new Vector2(17.5f, 16.5f), 1, th.Ink);
            g.Circle(new Vector2(22.5f, 16.5f), 1, th.Ink);
        }

        RectTransform PaxGhost(Traveler t)
        {
            var box = UIKit.MakeBox(dragLayer, "Tenu", 0, 0, 10, 30, Color.white, th.Hi, 3, 4, th.Ink);
            var text = t.Who + " → " + s.Era.NomVille(t.Ville);
            var tx = UIKit.Label(box.Content, text, Ui, 13, th.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            tx.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(tx.rectTransform);
            box.Root.sizeDelta = new Vector2(UIKit.FitWidth(tx) + 28, 30);
            return Float(box.Root);
        }

        // ---------------------------------------------------------------- la main

        void RenderHand()
        {
            UIKit.Clear(hand);
            if (s.Phase == Phase.End) return;
            int n = s.Hand.Count;
            float step = n <= 1 ? 0 : Mathf.Min(CardView.W + 8, (HandW - CardView.W) / (n - 1));
            for (int i = 0; i < n; i++)
            {
                var c = s.Hand[i];
                bool used = s.CardUsed(c), sel = selCard == c;
                bool poor = c.Playable && !used && s.FreeMoney < c.Cost;
                var box = CardView.Make(hand, c, th, i * step, sel ? 0 : 8, used || poor, used ? "sur un trajet" : null);
                if (sel)
                {
                    var o = UIKit.Rect(box.Root, "Choisie", th.Hi);
                    UIKit.Stretch(o.rectTransform, -4, -4, -4, -4);
                    o.transform.SetAsFirstSibling();
                }
                var p = Pointer.On(box.Root.gameObject);
                var card = c;
                p.Click = _ => ClickCard(card);
                if (c.Kind == CardKind.Transport && !used)
                {
                    p.Begin = e =>
                    {
                        if (!Playing) return;
                        selPax = null; selCard = null;
                        hold.Card = card;
                        dragSource = Dim(box.Root.gameObject);
                        ghost = Float(CardView.Make(dragLayer, card, th, 0, 0).Root);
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
                        if (edge != null) Apply(RouteBuilder.Place(s, card, edge));
                        else { Say(MapView.NearestEdge(s, card, Vector2.zero, float.MaxValue) == null ? WhyNowhere(card) : "Lâche la carte sur la carte, près d’un tronçon en surbrillance.", true); RenderAll(); }
                    };
                }
            }
            if (n == 0) UIKit.LabelAt(hand, "Ta main est vide.", Ui, 14, th.Muted, 0, 60, 400, 20);
        }

        // Pourquoi la carte ne va nulle part : on donne la raison du premier tronçon de son type.
        string WhyNowhere(Card c)
        {
            var e = s.Era.troncons.FirstOrDefault(x => x.type == c.T.type && x.Touche("bru")) ?? s.Era.troncons.FirstOrDefault(x => x.type == c.T.type);
            if (e == null) return "Aucun tronçon pour " + c.Name + " sur cette carte.";
            var f = RouteBuilder.Check(s, c, e);
            return f.Ok ? "Lâche la carte près d’un tronçon en surbrillance." : f.Why;
        }

        public void ClickCard(Card c)
        {
            if (!Playing) return;
            selPax = null;
            switch (c.Kind)
            {
                case CardKind.Transport:
                    if (s.CardUsed(c)) { Say("Cette carte est déjà sur un trajet. Clique son étiquette sur la carte pour la retirer.", true); break; }
                    selCard = selCard == c ? null : c;
                    hold.Card = selCard;
                    if (selCard != null) Say(c.Name + " : clique un tronçon en surbrillance" + (MapView.NearestEdge(s, c, Vector2.zero, float.MaxValue) == null ? ". " + WhyNowhere(c) : "."), MapView.NearestEdge(s, c, Vector2.zero, float.MaxValue) == null);
                    else Say(null);
                    break;
                case CardKind.Action:
                    selCard = null; hold.Card = null;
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
                Apply(RouteBuilder.Place(s, c, edge));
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

        // ---------------------------------------------------------------- caisse, fin de journée

        void RenderCash()
        {
            UIKit.Clear(cash);
            if (s.Phase == Phase.End) return;
            UIKit.MakeBox(cash, "Cadre", 0, 0, 186, 140, th.Panel, th.Ink, 2.5f, 0, th.Ink);
            UIKit.LabelAt(cash, "Caisse", th.TitleFont, 18, th.Ink, 12, 6, 160, 24);
            UIKit.LabelAt(cash, s.Money + " F", th.TitleFont, 34, th.Ink, 12, 28, 160, 40);
            int planned = s.PlannedCost;
            UIKit.LabelAt(cash, planned > 0 ? "ce soir : −" + planned + " F (libre : " + s.FreeMoney + " F)" : "rien de prévu ce soir", Ui, 11, planned > 0 ? th.Hi : th.Muted, 12, 72, 168, 16, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.LabelAt(cash, "Deck : " + s.Deck.Count + " cartes · Suie : " + s.SuieCount, Ui, 11, th.Muted, 12, 94, 168, 16);
            UIKit.LabelAt(cash, "Pioche " + s.Draw.Count + " · Défausse " + s.Discard.Count, Ui, 11, th.Muted, 12, 112, 168, 16);
        }

        void RenderEndTurn()
        {
            UIKit.Clear(endTurn);
            if (s.Phase == Phase.End) return;
            int ready = s.Routes.Count(r => r.Pax.Count > 0), empty = s.Routes.Count(r => r.Pax.Count == 0);
            string sum = ready == 0 ? "Aucun trajet ne partira." : ready + (ready > 1 ? " trajets partiront" : " trajet partira") + " ce soir.";
            if (empty > 0) sum += " " + empty + " vide" + (empty > 1 ? "s" : "") + " : annulé" + (empty > 1 ? "s" : "") + ".";
            UIKit.LabelAt(endTurn, sum, Ui, 12, th.Muted, 0, 0, 236, 36);
            UIKit.LabelAt(endTurn, "En route : " + s.Trips.Count, Ui, 12, th.Muted, 0, 38, 236, 18);
            UIKit.MakeButton(endTurn, s.Day >= s.Days ? "Fin de l’époque" : "Fin de la journée", 0, 60, 230, 74, th, EndDay, false, 22);
        }

        public void EndDay()
        {
            if (!Playing) return;
            selCard = null; selPax = null; hold.Card = null; hold.Pax = null;
            DayFlow.Evening(s);
            Say(null);
            RenderAll();
        }

        public void GoToBed() => ctl.StartCoroutine(Night());

        // ---------------------------------------------------------------- le soir et la fin

        void RenderOverlay()
        {
            UIKit.Clear(overlay);
            if (s.Phase == Phase.Evening && hold.Anim < 0) Evening();
            else if (s.Phase == Phase.End) End();
        }

        void Evening()
        {
            var veil = UIKit.Rect(overlay, "Voile", new Color(th.Paper.r, th.Paper.g, th.Paper.b, 0.85f), true);
            UIKit.Stretch(veil.rectTransform);
            var box = UIKit.MakeBox(overlay, "Comptoir", 200, 54, 880, 612, th.Panel, th.Ink, 3, 8, th.Ink);
            var c = box.Content;
            var rc = UIKit.Recit(c, "Le soir, au comptoir · " + s.Era.Date(s.Day), 24, 16, th);
            int arrived = s.Night.Count(l => l.Contains(" : à l’heure") || l.Contains(" : en retard"));
            UIKit.LabelAt(c, arrived == 0 ? "Personne n’est arrivé ce soir" : arrived + (arrived > 1 ? " voyageurs arrivés ce soir" : " voyageur arrivé ce soir"), th.TitleFont, 30, th.Ink, 24, 50, 820, 38);
            var log = UIKit.LabelAt(c, s.Night.Count > 0 ? string.Join("\n", s.Night) : "Rien de neuf.", Ui, 14, th.Ink, 24, 92, 820, 110);
            log.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.LabelAt(c, "Caisse : " + s.Money + " F. Tu peux acheter des cartes pour ton deck ; ce que tu dépenses ici est perdu pour le score.", Ui, 14, th.Ink, 24, 206, 820, 22, TextAnchor.UpperLeft, FontStyle.Bold);

            for (int i = 0; i < s.Shop.Count; i++)
            {
                var o = s.Shop[i];
                float x = 60 + i * 150;
                if (o.Sold)
                {
                    var sold = UIKit.MakeBox(c, "Achetée", x, 240, CardView.W, CardView.H, th.Soft, th.Muted, 2, 0, th.Ink);
                    UIKit.Stretch(UIKit.Label(sold.Content, "Achetée", Ui, 13, th.Muted, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
                }
                else CardView.Make(c, o.Card, th, x, 240, s.Money < o.Price);
                var offer = o;
                var b = UIKit.MakeButton(c, o.Sold ? "dans ton deck" : "Acheter : " + o.Price + " F", x - 8, 392, CardView.W + 16, 32, th, () => Apply(DayFlow.Buy(s, offer)), true, 14, 2);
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

            UIKit.MakeButton(c, "Au lit", 680, 540, 170, 50, th, GoToBed, false, 22);
        }

        IEnumerator Night()
        {
            if (s.Phase != Phase.Evening || hold.Anim >= 0) yield break;
            hold.Anim = 0;
            RenderOverlay();
            float t0 = Time.time, dur = 1.1f;
            while (true)
            {
                hold.Anim = Mathf.Clamp01((Time.time - t0) / dur);
                map.Render(s, th, hold);
                if (hold.Anim >= 1) break;
                yield return null;
            }
            hold.Anim = -1;
            DayFlow.Night(s);
            Say(null);
            RenderAll();
            Toast(Cap(s.Era.Date(s.Day)));
        }

        void End()
        {
            var box = UIKit.MakeBox(overlay, "Fin", RoomX, RoomY, RoomW, 646, th.Panel, th.Ink, 3, 6, th.Ink);
            var c = box.Content;
            UIKit.Recit(c, "Fin de l’époque · " + s.Era.Date(s.Days), 16, 14, th);
            UIKit.LabelAt(c, s.Money + " F", th.TitleFont, 52, th.Ink, 16, 46, 360, 60);
            UIKit.LabelAt(c, "dans la caisse de l’agence", Ui, 13, th.Muted, 16, 104, 360, 20);
            float y = 136;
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
            UIKit.LabelAt(c, "À l’heure : " + s.Delivered + " · en retard : " + s.Late + " · repartis : " + s.Lost + "\nSuie dans le deck : " + s.SuieCount + " · arbres restants sur la carte : " + Mathf.Max(0, s.Era.arbres.Count - Mathf.RoundToInt(s.SuieCount * 1.6f)),
                Ui, 12, th.Muted, 16, y + 6, 360, 40);
            UIKit.LabelAt(c, "La carte reste telle que tu l’as laissée.", Ui, 12, th.Muted, 16, 520, 360, 20);
            UIKit.MakeButton(c, "Rejouer " + s.Era.id, 16, 560, 170, 50, th, () => StartGame(), false, 18);
            UIKit.MakeButton(c, "Changer d’époque", 200, 560, 170, 50, th, ShowWelcome, true, 15);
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
            float w = Mathf.Min(MapView.W - 16, UIKit.FitWidth(msgText) + 20);
            msgBox.sizeDelta = new Vector2(Mathf.Max(80, w), 26);
            msgText.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (hintText != null) { hintText.text = Hint(); hintText.transform.parent.parent.gameObject.SetActive(hintText.text.Length > 0); }
        }

        string Hint()
        {
            if (s.Phase != Phase.Day) return "";
            if (selCard != null || hold.Card != null) return "Lâche ou clique la carte sur un tronçon en surbrillance. Échap pour la reposer.";
            if (selPax != null || hold.Pax != null) return "Sur un trajet qui passe par sa ville, ou sur le banc « Depuis hier ».";
            if (s.Routes.Count == 0) return "1. Glisse une carte sur un tronçon qui part de Bruxelles.";
            if (s.Routes.All(r => r.Pax.Count == 0)) return "2. Glisse des voyageurs de la salle d’attente sur ton trajet.";
            return "3. Fin de la journée : les trajets avec des passagers partent ce soir.";
        }

        public void Escape()
        {
            if (s == null || !Playing) return;
            selCard = null; selPax = null; hold.Card = null;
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
            overBench = false;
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
    }
}
