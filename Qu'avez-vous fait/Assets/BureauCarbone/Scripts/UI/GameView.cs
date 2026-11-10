using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Ce que le bureau affiche à un instant donné (rempli par GameController).
    public class DeskModel
    {
        public DossierData Cur;
        public bool Busy;
        public bool Closing;
        public string Bubble = "";
        public string StampLabel;   // null : pas encore tamponné
        public bool StampGhost;     // le tampon colle (palier 2 et plus)
        public bool StampAuto;      // le client a choisi à ta place
        public FlashInfo Flash;

        public void ClearStamp() { StampLabel = null; StampGhost = false; StampAuto = false; }
    }

    public class FlashInfo
    {
        public string Title, Text;
    }

    // Toute l'interface, construite en code. Elle ne fait qu'afficher l'état.
    public class GameView
    {
        const float W = 1280, H = 720;

        readonly GameController ctl;
        readonly RectTransform stage;
        readonly RectTransform screen;
        readonly Image stageBg;
        readonly Image gaugesBg;
        readonly Text gauges;
        readonly ShapeGraphic fakeCursor;
        Vector2 cursorPos;
        bool cursorHidden;

        EraTheme th;

        // Références du bureau
        Text moneyVal, moneyDelta, clockTxt, mapTime, timerTxt, bubbleTxt;
        ShapeGraphic clockFace, windowScene;
        UIKit.Box bubbleBox, letterBox;
        RectTransform pile, letter, stamps;
        MapView map;

        public GameView(GameController controller)
        {
            ctl = controller;
            EnsureEventSystem();

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(ctl.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var frame = UIKit.Rect(canvasGo.transform, "Cadre", EraTheme.Hex("#141417"));
            UIKit.Stretch(frame.rectTransform);

            stage = UIKit.Node("Scène 1280x720", canvasGo.transform);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(W, H);
            stage.gameObject.AddComponent<RectMask2D>();
            stageBg = UIKit.Rect(stage, "Fond", Color.white);
            UIKit.Stretch(stageBg.rectTransform);
            screen = UIKit.Stretch(UIKit.Node("Écran", stage));

            // Calques au-dessus de l'écran
            gaugesBg = UIKit.Rect(stage, "Jauges cachées (F1)", new Color(0, 0, 0, 0.78f));
            UIKit.Place(gaugesBg.rectTransform, 0, H - 26, W, 26);
            gauges = UIKit.Label(gaugesBg.transform, "", FontLib.Get(FontLib.Inter), 13, Color.white, TextAnchor.MiddleLeft);
            UIKit.Stretch(gauges.rectTransform, 10, 0, 10, 0);
            gaugesBg.gameObject.SetActive(false);

            fakeCursor = UIKit.Shape(stage, "Curseur qui traîne", 0, 0, 18, 18, new Rect(0, 0, 18, 18));
            var crt = fakeCursor.rectTransform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            fakeCursor.gameObject.SetActive(false);
        }

        static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        void SetTheme(string era)
        {
            ForgetDesk(); // chaque écran repart de zéro
            th = EraTheme.For(era);
            stageBg.color = th.Paper;
            fakeCursor.Clear();
            fakeCursor.Circle(new Vector2(9, 9), 9, th.Ink);
            var fill = Color.Lerp(th.Paper, th.Accent, 0.4f);
            fakeCursor.Circle(new Vector2(9, 9), 7, fill);
        }

        // ---------------------------------------------------------------- écrans simples

        public void ShowIntro()
        {
            SetTheme("2100");
            UIKit.Clear(screen);
            Card("AGENCE VANDERMEULEN · BRUXELLES · 2100", false, "Une dernière chance", null,
                "L’eau arrive jusqu’aux marches de l’agence. La directrice pose un dossier jaune sur ton bureau.\n« On peut encore corriger ça. Retourne en 1840. »",
                true, "Ouvrir le dossier", ctl.Begin, null);
        }

        // À partir de 1960, la carte de l'époque précédente accompagne la carte d'époque.
        public void ShowEraCard(GameSession s)
        {
            SetTheme(s.Era);
            UIKit.Clear(screen);
            Card("Agence Vandermeulen · Bruxelles", true, s.Era, s.Info.Date, s.Info.Intro, false, "Ouvrir le bureau", ctl.OpenDesk, s.LastSnapshot);
        }

        public void ShowError(string message)
        {
            SetTheme("2100");
            UIKit.Clear(screen);
            Card("ERREUR DE CHARGEMENT", false, "Le bureau est vide", null, message, false, null, null, null);
        }

        void Card(string kicker, bool kickerAsRecit, string big, string sub, string body, bool letterFont, string button, Action onClick, EraSnapshot previous)
        {
            const float side = 330, gap = 26;
            float bw = previous != null ? 700 : 760, pad = 48;
            float iw = bw - 6 - pad * 2;
            float total = previous != null ? bw + gap + side : bw, x0 = (W - total) / 2;
            var box = UIKit.MakeBox(screen, "Carte", x0, 0, bw, 100, th.Paper, th.Ink, 3, 6, th.Ink);
            var c = box.Content;
            float y = 36;
            if (kickerAsRecit) y += UIKit.Recit(c, kicker, pad, y, th).sizeDelta.y + 14;
            else y += Stack(UIKit.Label(c, kicker, th.UiFont, 18, th.Muted), pad, y, iw) + 14;
            y += Stack(UIKit.Label(c, big, th.TitleFont, 64, th.Ink), pad, y, iw) + 10;
            if (!string.IsNullOrEmpty(sub)) y += Stack(UIKit.Label(c, sub, th.UiFont, 18, th.Muted), pad, y, iw) + 14;
            var bodyTxt = UIKit.Label(c, body, letterFont ? th.LetterFont : th.UiFont, letterFont ? th.LetterSize : 21, th.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.1f);
            y += Stack(bodyTxt, pad, y, iw) + 22;
            if (button != null)
            {
                UIKit.MakeButton(c, button, pad, y, 280, 52, th, onClick);
                y += 52;
            }
            y += 40;
            float top = (H - y) / 2;
            UIKit.Place(box.Root, x0, top, bw, y);

            if (previous != null)
            {
                const float capH = 44;
                float mapTop = (H - side - 8 - capH) / 2;
                var pth = EraTheme.For(previous.Era);
                var mini = new MapView(screen, x0 + bw + gap, mapTop, side, side, pth);
                mini.Refresh(SnapshotSpec(previous));
                UIKit.LabelAt(screen, "Le monde que tu laisses derrière toi, en " + previous.Era + ".", th.UiFont, 16, th.Muted,
                    x0 + bw + gap, mapTop + side + 8, side, capH);
            }
        }

        static MapSpec SnapshotSpec(EraSnapshot sn, string caption = null) => new MapSpec
        {
            Era = sn.Era, Monde = sn.Monde, Palier = sn.Palier, Stains = sn.Stains, Wide = false, Caption = caption
        };

        static float Stack(Text t, float x, float y, float w)
        {
            float h = UIKit.FitHeight(t, w);
            UIKit.Place(t.rectTransform, x, y, w, h);
            return h;
        }

        // ---------------------------------------------------------------- bureau

        public void BuildDesk(GameSession s, DeskModel desk)
        {
            SetTheme(s.Era);
            UIKit.Clear(screen);
            var e = s.Info;
            var topInkSoft = th.TopInk; topInkSoft.a = 0.85f;

            // Bandeau du haut
            UIKit.Place(UIKit.Rect(screen, "Bandeau", th.TopBg).rectTransform, 0, 0, W, 58);
            UIKit.Place(UIKit.Rect(screen, "Trait", th.Ink).rectTransform, 0, 58, W, 3);
            UIKit.LabelAt(screen, "AGENCE VANDERMEULEN", th.TitleFont, 28, th.TopInk, 22, 4, 440, 34);
            UIKit.LabelAt(screen, e.Date + " · Bruxelles", th.UiFont, 15, topInkSoft, 22, 36, 440, 20);
            UIKit.LabelAt(screen, "Argent de la famille", th.TitleFont, 15, topInkSoft, 430, 26, 190, 24, TextAnchor.LowerRight);
            moneyVal = UIKit.LabelAt(screen, "", th.TitleFont, 34, th.TopInk, 630, 6, 100, 46, TextAnchor.LowerLeft);
            moneyDelta = UIKit.LabelAt(screen, "", th.TitleFont, 18, th.Delta, 720, 24, 80, 26, TextAnchor.LowerLeft);
            clockFace = UIKit.Shape(screen, "Horloge", 1098, 11, 36, 36, new Rect(0, 0, 34, 34));
            clockTxt = UIKit.LabelAt(screen, "08:00", th.TitleFont, 30, th.TopInk, 1142, 8, 120, 42, TextAnchor.MiddleLeft);

            // Fenêtre, patron, bulle
            var sky = UIKit.MakeBox(screen, "Fenêtre", 22, 74, 300, 108, th.Paper, th.Ink, 3, 0, th.Ink);
            sky.Content.gameObject.AddComponent<RectMask2D>();
            windowScene = UIKit.Stretch(UIKit.Node("Rue", sky.Content)).gameObject.AddComponent<ShapeGraphic>();
            windowScene.viewBox = new Rect(0, 0, 300, 108);
            windowScene.fit = ShapeGraphic.FitMode.Slice;
            UIKit.Recit(screen, Recits.TryGetValue(s.Era, out var r) ? r : "Bruxelles", 30, 80, th);

            var patron = UIKit.Shape(screen, "Patron", 336, 78, 76, 100, new Rect(0, 0, 76, 100));
            Illustrations.Patron(patron, th, s.Era);

            bubbleBox = UIKit.MakeBox(screen, "Bulle du patron", 424, 84, 358, 88, th.Paper, th.Ink, 3, 0, th.Ink);
            bubbleTxt = UIKit.Label(bubbleBox.Content, "", th.UiFont, 17, th.Ink, TextAnchor.MiddleLeft);
            UIKit.Stretch(bubbleTxt.rectTransform, 14, 6, 14, 6);
            // Pointe de la bulle, vers le patron
            var tail = UIKit.Shape(bubbleBox.Root, "Pointe", -20, 0, 30, 88, new Rect(-20, 0, 30, 88));
            tail.Polygon(new[] { new Vector2(3, 19), new Vector2(3, 39), new Vector2(-14, 29) }, th.Ink);
            tail.Polygon(new[] { new Vector2(4, 23), new Vector2(4, 35), new Vector2(-8, 29) }, th.Paper);

            // Pile, lettre, tampons
            pile = UIKit.Place(UIKit.Node("Pile", screen), 22, 194, 760, 54);
            letterBox = UIKit.MakeBox(screen, "Lettre", 22, 260, 760, 338, th.Paper, th.Ink, 3, 6, th.Ink);
            letter = letterBox.Content;
            stamps = UIKit.Place(UIKit.Node("Tampons", screen), 22, 610, 760, 92);

            // Carte
            UIKit.LabelAt(screen, "Carte des voyages", th.TitleFont, 22, th.Ink, 806, 72, 260, 30);
            mapTime = UIKit.LabelAt(screen, "", th.UiFont, 17, th.Ink, 1046, 78, 212, 24, TextAnchor.UpperRight);
            map = new MapView(screen, 806, 106, 452, 596, th);

            RefreshDesk(s, desk);
            RefreshMap(s, desk);
            UpdateClock(0);
        }

        static readonly System.Collections.Generic.Dictionary<string, string> Recits = new System.Collections.Generic.Dictionary<string, string>
        {
            ["1840"] = "Bruxelles, mars 1840", ["1960"] = "Bruxelles, mars 1960", ["2020"] = "Bruxelles, 10 février 2020"
        };

        public void RefreshDesk(GameSession s, DeskModel desk)
        {
            if (letter == null) return;
            int palier = s.Palier;
            var era = s.Info;

            moneyVal.text = s.State.argent.ToString();
            moneyDelta.text = s.LastDelta == 0 ? "" : s.LastDelta > 0 ? "+" + s.LastDelta : "−" + Mathf.Abs(s.LastDelta);
            Illustrations.Window(windowScene, th, s.Era, palier, s.State.monde, s.State.flags.Contains("ligne_charbon"));
            SetBubble(desk.Bubble);

            // Pile : dossiers traités, dossier ouvert, dossiers à venir
            UIKit.Clear(pile);
            int max = s.Data.Max, shown = s.EraLog.Count + (desk.Cur != null ? 1 : 0);
            int slots = Mathf.Max(max, shown);
            float tabW = (760 - 10 * (slots - 1)) / (float)slots;
            int i = 0;
            foreach (var l in s.EraLog)
                Tab(i++, tabW, l.Title, l.Lost ? "Reporté" : l.Auto ? "Le client a choisi" : "Expédié · " + l.Label, th.Soft, th.Ink, th.Muted);
            if (desk.Cur != null) Tab(i++, tabW, desk.Cur.title, desk.Cur.from, th.Ink, th.Paper, th.Paper);
            for (; i < slots; i++) Tab(i, tabW, "…", "Dossier à venir", th.Paper, th.Muted, th.Muted);

            // Lettre
            letterBox.Fill.color = th.LetterPaper(palier, s.Era);
            UIKit.Clear(letter);
            timerTxt = null;
            const float iw = 754, ih = 332;
            if (desk.Closing || desk.Cur == null)
            {
                string msg = desk.Closing ? "Le bureau est fermé." : s.EraLog.Count > 0 ? "Un dossier arrive…" : "Le facteur arrive…";
                var t = UIKit.Label(letter, msg, th.TitleFont, 30, th.Muted, TextAnchor.MiddleCenter);
                UIKit.Stretch(t.rectTransform);
            }
            else
            {
                var d = desk.Cur;
                UIKit.LabelAt(letter, era.Kind, th.UiFont, 15, th.Muted, 22, 14, 400, 22);
                timerTxt = UIKit.LabelAt(letter, "", th.UiFont, 15, th.Muted, iw - 22 - 340, 14, 340, 22, TextAnchor.UpperRight);
                UIKit.Place(UIKit.Rect(letter, "Filet", th.Ink).rectTransform, 22, 40, iw - 44, 1.5f);
                UIKit.LabelAt(letter, d.title, th.TitleFont, 27, th.Ink, 22, 48, iw - 44, 34);
                UIKit.LabelAt(letter, "De : " + d.from, th.UiFont, 15, th.Muted, 22, 84, iw - 44, 22);
                var body = UIKit.LabelAt(letter, (d.text ?? "").Replace("\\n", "\n"), th.LetterFont, th.LetterSize, th.Ink, 22, 112, iw - 44, ih - 112 - 14);
                body.lineSpacing = 1.05f;
                InkBleed(body, palier);
                Blots(palier);

                if (era.CanDefer && desk.StampLabel == null && !desk.Busy)
                    UIKit.MakeButton(letter, "Garder pour plus tard", iw - 22 - 200, 8, 200, 28, th, ctl.Defer, true, 14, 2);

                if (desk.StampLabel != null) StampMark(desk, s.Era);
            }

            // Tampons (une option = un tampon)
            UIKit.Clear(stamps);
            if (desk.Cur != null && !desk.Closing)
            {
                int n = desk.Cur.options.Count;
                float w = (760 - 12 * (n - 1)) / (float)n;
                for (int k = 0; k < n; k++)
                {
                    int index = k;
                    var b = UIKit.MakeButton(stamps, desk.Cur.options[k].label, k * (w + 12), 0, w, 86, th, () => ctl.Choose(index), true, 19, 4);
                    b.interactable = desk.StampLabel == null && !desk.Busy;
                }
            }
        }

        void Tab(int index, float w, string title, string sub, Color bg, Color ink, Color subInk)
        {
            var box = UIKit.MakeBox(pile, "Onglet", index * (w + 10), 0, w, 54, bg, th.Ink, 2.5f, 0, th.Ink);
            var t = UIKit.LabelAt(box.Content, title, th.UiFont, 15, ink, 9, 5, w - 23, 22, TextAnchor.UpperLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var st = UIKit.LabelAt(box.Content, sub, th.UiFont, 12, subInk, 9, 27, w - 23, 20);
            st.horizontalOverflow = HorizontalWrapMode.Overflow;
            box.Content.gameObject.AddComponent<RectMask2D>();
        }

        // L'encre bave avec le palier (placeholder du futur shader).
        static void InkBleed(Text body, int palier)
        {
            if (palier < 2) return;
            var sh = body.gameObject.AddComponent<Shadow>();
            var c = body.color; c.a = palier >= 3 ? 0.55f : 0.35f;
            sh.effectColor = c;
            sh.effectDistance = palier >= 3 ? new Vector2(2f, -1.5f) : new Vector2(1f, -1f);
            if (palier >= 3)
            {
                var o = body.gameObject.AddComponent<Outline>();
                var oc = body.color; oc.a = 0.25f;
                o.effectColor = oc;
                o.effectDistance = new Vector2(1.2f, 1.2f);
            }
        }

        void Blots(int palier)
        {
            float alpha = palier >= 3 ? 0.9f : palier >= 2 ? 0.55f : 0f;
            if (alpha <= 0) return;
            var g = UIKit.Shape(letter, "Taches", 0, 0, 754, 332, new Rect(0, 0, 760, 330));
            var c = EraTheme.Hex("#3A2A1A");
            c.a = 0.5f * alpha;
            g.Circle(new Vector2(610, 250), 38, c);
            g.Circle(new Vector2(660, 270), 15, c);
            g.Circle(new Vector2(140, 300), 24, c);
            g.Circle(new Vector2(420, 140), 18, c);
            g.Circle(new Vector2(455, 160), 7, c);
        }

        void StampMark(DeskModel desk, string era)
        {
            string label = desk.StampAuto ? "SANS RÉPONSE · " + desk.StampLabel.ToUpperInvariant() : desk.StampLabel.ToUpperInvariant();
            bool tchak = era == "2020" && !desk.StampGhost;
            var paper = th.Paper; paper.a = 0.85f;
            var measure = UIKit.Label(letter, label, th.TitleFont, 34, th.Accent);
            float w = Mathf.Min(560, UIKit.FitWidth(measure) + 44), h = tchak ? 112 : 62;
            UnityEngine.Object.DestroyImmediate(measure.gameObject);

            var box = UIKit.MakeBox(letter, "Tampon", 754 - 40 - w, 64, w, h, paper, th.Accent, 5, 0, th.Ink);
            box.Root.localEulerAngles = new Vector3(0, 0, 12f);
            if (tchak)
                UIKit.LabelAt(box.Content, "TCHAK !", FontLib.Get(FontLib.Bangers), 52, EraTheme.Hex("#E6007E"), 0, 0, w - 10, 56, TextAnchor.MiddleCenter);
            var t = UIKit.Label(box.Content, label, th.TitleFont, 34, th.Accent, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform, 8, tchak ? 54 : 0, 8, 0);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = 34;
            if (desk.StampGhost) box.Root.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
        }

        public void SetBubble(string text)
        {
            if (bubbleBox == null || bubbleBox.Root == null) return;
            bubbleTxt.text = text ?? "";
            bubbleBox.Root.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void UpdateClock(float clockMinutes)
        {
            if (clockTxt == null) return;
            int tot = 480 + Mathf.FloorToInt(clockMinutes), h = tot / 60, m = tot % 60;
            clockTxt.text = h.ToString("00") + ":" + m.ToString("00");
            float aH = ((h % 12) + m / 60f) / 12f * Mathf.PI * 2f, aM = m / 60f * Mathf.PI * 2f;
            clockFace.Clear();
            clockFace.Circle(new Vector2(17, 17), 15, th.Ink);
            clockFace.Circle(new Vector2(17, 17), 13, th.Paper);
            clockFace.Polyline(new[] { new Vector2(17, 17), new Vector2(17 + 8 * Mathf.Sin(aH), 17 - 8 * Mathf.Cos(aH)) }, 3f, th.Ink);
            clockFace.Polyline(new[] { new Vector2(17, 17), new Vector2(17 + 12 * Mathf.Sin(aM), 17 - 12 * Mathf.Cos(aM)) }, 1.8f, th.Accent);
        }

        public void UpdateTimer(string text, bool hot)
        {
            if (timerTxt == null) return;
            timerTxt.text = text ?? "";
            timerTxt.color = hot ? th.Accent : th.Muted;
            timerTxt.fontStyle = hot ? FontStyle.Bold : FontStyle.Normal;
        }

        public void RefreshMap(GameSession s, DeskModel desk)
        {
            if (map == null) return;
            string note = null;
            if (desk.Closing) note = s.Info.Live ? "La nuit passe…" : "Le mois passe…";
            else if (s.Era == "1840") note = "Les voyages partiront à la fermeture du bureau.";
            s.UpdateTrips();
            map.Refresh(new MapSpec
            {
                Era = s.Era, Monde = s.State.monde, Palier = s.Palier, Stains = s.Stains, Trips = s.Trips, MapT = s.MapT,
                Wide = s.WideMap, Note = note, Flash = desk.Closing ? null : desk.Flash
            });

            if (s.Info.Live)
            {
                int tot = 480 + Mathf.FloorToInt(s.MapT * 60), day = tot / 1440, w = tot % 1440;
                mapTime.text = (day > 0 ? "Le " + (10 + day) + " février" : "10 février") + " · " + (w / 60).ToString("00") + ":" + (w % 60).ToString("00");
            }
            else
            {
                mapTime.text = s.Info.Month + " · jour " + Mathf.Min(31, Mathf.FloorToInt(s.Info.StartDay + s.MapT));
            }
        }

        // ---------------------------------------------------------------- rapport et fin

        public void ShowReport(GameSession s)
        {
            SetTheme(s.Era);
            UIKit.Clear(screen);
            var e = s.Info;
            var box = UIKit.MakeBox(screen, "Rapport", 120, 30, 1040, 660, th.Paper, th.Ink, 3, 6, th.Ink);
            var c = box.Content;
            const float pad = 34;
            float w = 1034 - pad * 2, y = 24;
            y += Stack(UIKit.Label(c, e.ReportTitle, th.TitleFont, 40, th.Ink), pad, y, w) + 14;

            if (s.EraLog.Count == 0)
                y += Stack(UIKit.Label(c, "Aucun dossier traité.", th.LetterFont, Mathf.RoundToInt(th.LetterSize * 0.85f), th.Ink), pad, y, w) + 12;
            foreach (var l in s.EraLog)
            {
                string how = l.Auto ? "sans réponse, le client a choisi : " + l.Label : l.Label;
                y += Stack(UIKit.Label(c, l.Title + "  ·  " + how, th.UiFont, 18, th.Ink, TextAnchor.UpperLeft, FontStyle.Bold), pad, y, w) + 2;
                y += Stack(UIKit.Label(c, l.Result, th.LetterFont, Mathf.RoundToInt(th.LetterSize * 0.85f), th.Ink), pad, y, w) + 8;
                UIKit.Place(UIKit.Rect(c, "Pointillés", th.Muted).rectTransform, pad, y, w, 1.5f);
                y += 10;
            }

            // Un mot des enfants
            var kidsBox = UIKit.MakeBox(c, "Enfants", pad, y + 4, w, 100, th.Soft, th.Ink, 2.5f, 0, th.Ink);
            UIKit.LabelAt(kidsBox.Content, "Un mot de tes enfants", th.UiFont, 14, th.Muted, 14, 8, w - 33, 20);
            var kidsTxt = UIKit.Label(kidsBox.Content, s.KidsLine(), th.LetterFont, th.LetterSize, th.Ink);
            float kh = UIKit.FitHeight(kidsTxt, w - 33);
            UIKit.Place(kidsTxt.rectTransform, 14, 30, w - 33, kh);
            UIKit.Place(kidsBox.Root, pad, y + 4, w, kh + 44);

            // Pied de page
            int g = s.EraGain;
            string period = e.Live ? "aujourd'hui" : "ce mois-ci";
            UIKit.LabelAt(c, "Argent de la famille : " + s.State.argent + "  (" + (g >= 0 ? "+" : "−") + Mathf.Abs(g) + " " + period + ")",
                th.UiFont, 20, th.Ink, pad, 654 - 26 - 46, 560, 40, TextAnchor.MiddleLeft);
            UIKit.MakeButton(c, e.NextLabel, 1034 - pad - 260, 654 - 26 - 52, 260, 52, th, ctl.NextEra);
        }

        public void ShowFinal(GameSession s, FinData fin)
        {
            SetTheme("2100");
            UIKit.Clear(screen);

            // À gauche : la carte de 2100 (le monde a encore empiré), puis les trois époques.
            const float left = 40, top = 24, mapW = 540, bigH = 500, gap = 10, miniH = 150;
            var big = new MapView(screen, left, top, mapW, bigH, th);
            big.Refresh(new MapSpec
            {
                Era = "2100", Monde = Mathf.RoundToInt(s.State.monde * 1.35f), Palier = Mathf.Min(3, s.Palier + 1),
                Stains = s.Stains, Wide = true, Labels = new System.Collections.Generic.HashSet<string> { "bru", "par", "lon" }
            });
            float miniW = (mapW - 2 * gap) / 3f;
            for (int i = 0; i < s.Snapshots.Count && i < 3; i++)
            {
                var sn = s.Snapshots[i];
                var mini = new MapView(screen, left + i * (miniW + gap), top + bigH + gap, miniW, miniH, EraTheme.For(sn.Era));
                mini.Refresh(SnapshotSpec(sn, sn.Era));
            }

            // À droite : le dernier dossier, la fin, l'épilogue.
            const float x = left + mapW + 30, w = W - x - 40;
            var col = UIKit.Place(UIKit.Node("Texte de fin", screen), x, 0, w, H);
            float y = 0;
            y += UIKit.Recit(col, "10 février 2100 · un dernier dossier", 0, y, th).sizeDelta.y + 12;
            y += Stack(UIKit.Label(col, "À l’intérieur, une carte du monde. Celle que tu as dessinée.", th.LetterFont, 24, th.Ink), 0, y, w) + 12;
            y += Stack(UIKit.Label(col, fin.title, th.TitleFont, 48, th.Ink), 0, y, w) + 12;
            if (!string.IsNullOrEmpty(fin.text))
                y += Stack(UIKit.Label(col, fin.text, th.UiFont, 20, th.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 1.15f), 0, y, w) + 12;
            foreach (var line in Epilogue.For(s.State))
                y += Stack(UIKit.Label(col, "•  " + line, th.UiFont, 17, th.Ink), 20, y, w - 20) + 5;
            y += 7;
            y += Stack(UIKit.Label(col, "Fortune de la famille : " + s.State.argent, th.UiFont, 16, th.Muted), 0, y, w) + 12;
            UIKit.MakeButton(col, "Rejouer", 0, y, 200, 52, th, ctl.Boot);
            y += 52 + 6;
            col.anchoredPosition = new Vector2(x, -Mathf.Max(16, (H - y) / 2));
        }

        void ForgetDesk()
        {
            letter = null;
            map = null;
            timerTxt = null;
            clockTxt = null;
            bubbleBox = null;
        }

        // ---------------------------------------------------------------- calques

        public void SetGauges(bool show, GameSession s)
        {
            gaugesBg.gameObject.SetActive(show);
            if (!show || s == null) return;
            gauges.text = "enfants " + s.State.enfants + " · monde " + s.State.monde + " · palier " + s.Palier +
                          " · flags : " + (s.State.flags.Count > 0 ? string.Join(", ", s.State.flags) : "aucun") +
                          "     [F1 jauges · F2 fermer le bureau · F5 recommencer]";
        }

        // Palier 3 : le curseur dessiné traîne derrière la souris.
        public void UpdateCursor(bool on)
        {
            if (on != cursorHidden)
            {
                cursorHidden = on;
                Cursor.visible = !on;
                fakeCursor.gameObject.SetActive(on);
            }
            if (!on || Mouse.current == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, Mouse.current.position.ReadValue(), null, out var target);
            float k = 1f - Mathf.Pow(0.92f, Time.unscaledDeltaTime * 60f);
            cursorPos = Vector2.Lerp(cursorPos, target, k);
            fakeCursor.rectTransform.anchoredPosition = cursorPos;
            fakeCursor.transform.SetAsLastSibling();
        }
    }
}
