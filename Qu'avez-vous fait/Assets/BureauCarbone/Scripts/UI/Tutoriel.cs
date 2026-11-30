using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // ================================================================ LES TEXTES DU TUTORIEL (Sophie peut les changer ici)
    public static class TutoTextes
    {
        // les 8 bulles du premier jour de 1840
        public const string B1 = "Vous tenez l’agence de voyages Vandermeulen. Bientôt, les voyageurs vont se presser au guichet.";
        public const string B2 = "Ici, vous voyez qui va venir aujourd’hui. Cliquez sur une fiche pour lire sa lettre.";
        public const string B3 = "Choisissez les billets que vous mettrez en vente aujourd’hui : cliquez dessus.";
        public const string B4 = "Quand votre choix est fait, ouvrez le guichet ici.";
        // (le geste réel du jeu : on choisit le voyageur, on soulève un billet, on clique sa ville ; il monte tout seul)
        public const string B5 = "Cliquez sur la fiche d’un voyageur, puis sur un billet, puis sur sa ville sur la carte : le trajet est posé et il y monte.";
        public const string B6 = "Cliquez sur le calendrier pour voir toute la semaine d’un coup d’œil.";
        public const string B7 = "Vous pouvez aussi faire patienter un voyageur jusqu’à demain, ou le renvoyer : cliquez sur sa fiche, puis sur une pancarte.";
        public const string B8 = "Quand tout vous convient, fermez l’agence ici.";
        // les bulles de première fois
        public const string B9 = "Ce billet fume : il salit votre agence. Chaque Suie vous imposera, le matin, un billet tiré au hasard.";
        public const string B10 = "Voici la Suie d’hier : ces billets vous sont imposés aujourd’hui.";
        public const string B11 = "Chaque soir, gardez un de ces billets pour votre agence, ou passez.";
        public const string B12 = "Le lundi, vous pouvez acheter un objet pour le bureau, ou ouvrir une nouvelle ligne.";
        public const string B13 = "Le vendredi, la boutique : une carte spéciale, une amélioration de billet, ou le ramoneur pour effacer de la Suie.";
        // les mots des bulles et du menu
        public const string Suivant = "Suivant";
        public const string Passer = "Passer le tutoriel";   // (pour cette partie ; « Tutoriel : désactivé » dans le menu pause le coupe pour de bon)
        public const string Compris = "Compris";
        // le menu pause (Échap)
        public const string Pause = "Pause";
        public const string Reprendre = "Reprendre";
        public const string TutoOn = "Tutoriel : activé", TutoOff = "Tutoriel : désactivé";
        public const string Revoir = "Revoir le tutoriel";
        public const string RevoirFait = "Le tutoriel reviendra à la prochaine partie de 1840.";
        public const string CommentJouer = "Comment jouer";
        public const string Resume =
            "<b>Le matin</b> : regardez qui va venir, puis choisissez les billets que vous mettrez en vente. Ouvrez le guichet quand votre choix est fait.\n\n" +
            "<b>La journée</b> : cliquez sur la fiche d’un voyageur, puis sur un billet, puis sur sa ville sur la carte : le trajet est posé et il y monte. Le calendrier montre toute la semaine.\n\n" +
            "<b>« Revenez demain »</b> fait patienter un voyageur, <b>« Oust »</b> le renvoie.\n\n" +
            "<b>« Finir la journée »</b> ferme l’agence : la nuit, les voyageurs avancent et ceux qui arrivent vous paient.\n\n" +
            "<b>La Suie</b> : les billets qui fument salissent l’agence. Chaque Suie vous impose, le matin, un billet tiré au hasard.\n\n" +
            "<b>Le soir</b>, gardez un billet parmi trois, ou passez. <b>Le lundi</b>, achetez un objet ou une nouvelle ligne. <b>Le vendredi</b>, la boutique.";
    }

    // 30 nov. : le petit tutoriel de 1840 (8 bulles au premier jour, puis 5 bulles de première fois) et le menu pause.
    // Affichage seulement : il regarde l'état du jeu et ne change aucune règle. Coupé en mode Instant (tests, robots).
    public partial class GameView
    {
        const string TutoPref = "BureauCarbone.Tutoriel";   // 1 : activé (par défaut)
        public static bool TutoEnabled
        {
            get => PlayerPrefs.GetInt(TutoPref, 1) == 1;
            set { if (Application.isBatchMode) return; PlayerPrefs.SetInt(TutoPref, value ? 1 : 0); PlayerPrefs.Save(); }   // les tests ne touchent pas au réglage de Sophie
        }

        const float TutoVeil = 0.55f;        // RÉGLAGE : le voile sépia (0,5 à 0,6)
        const float TutoPulse = 1f;          // RÉGLAGE : une pulsation du halo par seconde
        const float TutoLetterW = 360;       // RÉGLAGE : la largeur de la petite lettre (repère 1600 × 900)

        GameState tutoGame;                  // la partie où le tutoriel tourne
        int tutoStep = -1;                   // 1 à 8 ; 9 : fini ; -1 : coupé
        readonly HashSet<int> tutoSeen = new HashSet<int>();   // les bulles de première fois déjà montrées (9 à 13)
        int tutoShown = -1;                  // la bulle dessinée
        RectTransform tutoLayer, tutoHalo;
        bool tutoClicked;                    // un clic (sur le voile) depuis que la bulle est montrée
        int tutoWaiting = -1, tutoBench = -1, tutoLetters;
        // le premier jour de 1840 commence guichet ouvert : les bulles du matin (2 à 4) attendent le lendemain matin
        bool tutoMorningLater, tutoAfterMorning;

        // Appelé au début de chaque partie (Begin).
        void TutoBegin()
        {
            TutoClear();
            tutoSeen.Clear();
            // jamais pendant les tests en batch (sauf la sonde des captures, TutoInTests)
            bool on = (!Application.isBatchMode || TutoInTests) && !Instant && Ill && s != null && s.Era.id == "1840" && TutoEnabled;
            tutoGame = on ? s : null;
            tutoMorningLater = false; tutoAfterMorning = false;
            tutoStep = on ? 1 : -1;
        }

        // pour les captures (tests) : la bulle montrée, et « passer à la suivante » ; Forcer : le tutoriel même en mode Instant
        public int TutoBubble => tutoShown;
        public void TutoForceNext() { if (tutoShown <= 0) return; if (tutoShown <= 8) tutoStep = tutoShown == 4 && tutoAfterMorning ? 9 : tutoShown + 1; else tutoSeen.Add(tutoShown); TutoClear(); }
        public static bool TutoInTests;
        public void TutoRestartForTest() { TutoEnabled = true; TutoBegin(); }

        bool TutoLive => tutoGame != null && tutoGame == s && !Instant;

        void TutoStop(bool forever)
        {
            if (forever) TutoEnabled = false;
            tutoStep = -1; tutoGame = null;   // plus aucune bulle dans cette partie
            TutoClear();
        }

        void TutoClear()
        {
            if (tutoLayer != null) Object.Destroy(tutoLayer.gameObject);
            tutoLayer = null; tutoHalo = null; tutoShown = -1;
        }

        // L'écran est calme : pas de lettre, de fenêtre, de fondu, de nuit, de rideau.
        bool TutoCalm => s != null && (shutter == null || !shutter.gameObject.activeSelf) && !letterOpen && modal == null && !fading && !nightFlow && !boardFx && hold.Anim < 0 && tripCard == null && !bilanOpen;

        // Chaque image : quelle bulle montrer, et a-t-on fait le geste ?
        void TutoTick()
        {
            if (!TutoLive) { if (tutoLayer != null) TutoClear(); return; }
            if (tutoHalo != null)
            {
                float a = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / TutoPulse));
                var cg = tutoHalo.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = a;
            }
            if (tutoLayer != null) tutoLayer.SetAsLastSibling();

            // une bulle montrée : le geste est-il fait ?
            if (tutoShown > 0)
            {
                if (TutoDone(tutoShown)) { if (tutoShown <= 8) tutoStep = tutoShown == 4 && tutoAfterMorning ? 9 : tutoShown + 1; else tutoSeen.Add(tutoShown); TutoClear(); /* 30 nov. (Sophie) : le tutoriel revient à chaque partie ; seul le menu pause le coupe */ }
                else if (!TutoStillThere(tutoShown)) TutoClear();   // l'écran a changé : la bulle reviendra
                return;
            }
            if (shutter != null && shutter.gameObject.activeSelf) return;   // jamais sous le rideau de fer
            if (!TutoCalm && !(s.Phase == Phase.Monday || s.Phase == Phase.Evening || s.Phase == Phase.Deck)) return;

            if (tutoStep >= 2 && tutoStep <= 4 && s.Phase == Phase.Day && !Choosing && TutoCalm) { tutoMorningLater = true; tutoStep = 5; }
            if (tutoStep == 9 && tutoMorningLater && Choosing && TutoCalm) { tutoMorningLater = false; tutoAfterMorning = true; tutoStep = 2; }
            if (tutoStep == 7 && s.Phase == Phase.Day && !Choosing && TutoCalm && s.Waiting.Count(t => !t.OnBench) == 0) tutoStep = 8;   // personne à faire patienter
            int next = -1;
            if (tutoStep >= 1 && tutoStep <= 8 && TutoReady(tutoStep)) next = tutoStep;
            else foreach (int k in new[] { 12, 10, 9, 11, 13 }) if (!tutoSeen.Contains(k) && (tutoStep == 1 ? false : true) && TutoReady(k)) { next = k; break; }
            if (next > 0) TutoShow(next);
        }

        // La situation de la bulle est là.
        bool TutoReady(int k)
        {
            switch (k)
            {
                case 1: return TutoCalm || s.Phase == Phase.Monday;
                case 2: case 3: return Choosing && TutoCalm;
                case 4: return Choosing && TutoCalm && s.Hand.Count > 0;
                case 5: case 6: case 7: case 8: return s.Phase == Phase.Day && !Choosing && TutoCalm;
                case 9: return s.Phase == Phase.Day && TutoCalm && s.Routes.Any(r => r.Legs.Any(l => l.Card != null && l.Card.Smoke > 0));
                case 10: return Choosing && TutoCalm && s.AtRandom.Count > 0 && tutoStep > 4;
                case 11: return s.Phase == Phase.Evening && TutoFind("Éventail").HasValue;
                case 12: return s.Phase == Phase.Monday && TutoFind("Proposition ", "Objet ").HasValue && tutoStep != 1;
                case 13: return s.Phase == Phase.Deck && TutoTarget(13).HasValue;   // les propositions du vendredi : sur la page de fin de semaine (« Fiche »), ou l'écran du vendredi
            }
            return false;
        }

        bool TutoStillThere(int k)
        {
            if (k == 1 || k == 2 || k == 6 || k == 7 || k >= 9) return true;   // (7 : la lettre ouverte, ses pancartes restent dans le trou du voile)
            return TutoReady(k) || TutoDone(k);
        }

        bool TutoDone(int k)
        {
            switch (k)
            {
                case 2: return letterOpen || lettersRead.Count > tutoLetters;   // une fiche cliquée : sa lettre s'ouvre
                case 6: return modal != null;                                    // le calendrier cliqué : la feuille de route s'ouvre
                case 3: return s.Hand.Count >= s.HandTarget || !Choosing;
                case 4: return !Choosing;
                case 5: return s.Routes.Any(r => r.Pax.Count > 0);
                case 7: return s.Waiting.Count != tutoWaiting || s.Bench.Count() != tutoBench;
                case 8: return s.Phase != Phase.Day;
                case 11: return tutoClicked || s.Phase != Phase.Evening;
                case 12: return tutoClicked || s.Phase != Phase.Monday;
                case 13: return tutoClicked || s.Phase != Phase.Deck;
                default: return tutoClicked;
            }
        }

        // Le cadre (repère 1600 × 900) de ce que montre la bulle ; null : rien (au centre).
        Rect? TutoTarget(int k)
        {
            switch (k)
            {
                case 1: return null;
                case 2: return TutoFind("Bordereau de ") ?? new Rect(IlCounter.x, SH - 200, IlCounter.width, 190);
                case 3: return TutoFind("Casier à billets");
                case 4: return TutoFind("Ouvrir le guichet") ?? IlEndButton;
                case 5: return Union(IlMap, IlHand, new Rect(IlCounter.x, IlCounter.y, IlCounter.width, SH - IlCounter.y));
                case 6: return IlWeeks;
                case 7: { var sg = TutoFind("Revenez demain", "Oust"); var sl = TutoFind("Bordereau de "); return sg.HasValue && sl.HasValue ? Union(sg.Value, sl.Value) : sg; }   // les fiches aussi : on choisit d'abord le voyageur
                case 8: return Union(IlCup, IlEndButton);
                case 9: return IlSoot;
                case 10: return IlHand;
                case 11: return TutoFind("Éventail");
                case 12: return TutoFind("Proposition ", "Objet ");
                case 13: return (TutoFind("Fin de la semaine").HasValue ? TutoFind("Fiche ") : null) ?? (TutoFind("Le vendredi").HasValue ? TutoFind("Proposition ") : null);
            }
            return null;
        }

        string TutoText(int k) => k switch
        {
            1 => TutoTextes.B1, 2 => TutoTextes.B2, 3 => TutoTextes.B3, 4 => TutoTextes.B4, 5 => TutoTextes.B5, 6 => TutoTextes.B6,
            7 => TutoTextes.B7, 8 => TutoTextes.B8, 9 => TutoTextes.B9, 10 => TutoTextes.B10, 11 => TutoTextes.B11, 12 => TutoTextes.B12, _ => TutoTextes.B13,
        };

        // Bulle qui explique : un clic n'importe où passe (et le voile bloque tout) ; bulle qui demande un geste : le trou du voile
        // laisse agir sur l'élément montré, le reste est bloqué.
        // 30 nov. (Sophie : « l'action doit être obligatoire ») : toutes les bulles du premier jour sauf la 1 demandent leur geste
        static bool TutoGesture(int k) => k >= 2 && k <= 8;

        static Rect Union(params Rect[] rs)
        {
            float x0 = rs.Min(r => r.xMin), y0 = rs.Min(r => r.yMin), x1 = rs.Max(r => r.xMax), y1 = rs.Max(r => r.yMax);
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        // Les objets actifs de l'écran dont le nom commence par l'un de ces préfixes : leur cadre commun, dans le repère 1600 × 900.
        Rect? TutoFind(params string[] prefixes)
        {
            Rect? u = null;
            var corners = new Vector3[4];
            foreach (var rt in stage.GetComponentsInChildren<RectTransform>(false))
            {
                if (tutoLayer != null && rt.IsChildOf(tutoLayer)) continue;
                if (!prefixes.Any(p => rt.name.StartsWith(p))) continue;
                rt.GetWorldCorners(corners);
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var c in corners)
                {
                    var lp = stage.InverseTransformPoint(c);
                    float x = lp.x - stage.rect.xMin, y = stage.rect.yMax - lp.y;
                    x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
                }
                if (x1 - x0 < 2 || y1 - y0 < 2) continue;
                var r = new Rect(x0, y0, x1 - x0, y1 - y0);
                u = u.HasValue ? Union(u.Value, r) : r;
            }
            return u;
        }

        void TutoShow(int k)
        {
            TutoClear();
            var target = TutoTarget(k);
            if (k != 1 && !target.HasValue) { if (k <= 8) tutoStep = k + 1; else tutoSeen.Add(k); return; }   // introuvable : on saute
            tutoShown = k; tutoClicked = false;
            tutoWaiting = s.Waiting.Count; tutoBench = s.Bench.Count(); tutoLetters = lettersRead.Count;
            tutoLayer = UIKit.Stretch(UIKit.Node("Tutoriel", stage));
            bool gesture = TutoGesture(k);
            var veilColor = new Color(42 / 255f, 29 / 255f, 16 / 255f, TutoVeil);

            // le voile autour de l'élément montré (4 bandes), et pour une bulle qui explique, un capteur de clic sur l'élément
            Rect hole = target.HasValue ? Pad(target.Value, 8) : new Rect(SW / 2, SH / 2, 0, 0);
            void Band(float x, float y, float w, float h)
            {
                if (w <= 0 || h <= 0) return;
                var b = UIKit.Shape(tutoLayer, "Voile", x, y, w, h, new Rect(0, 0, w, h));
                b.Box(0, 0, w, h, veilColor, Color.clear, 0);
                b.raycastTarget = true;
                Pointer.On(b.gameObject).Click = _ => tutoClicked = true;
            }
            hole = Rect.MinMaxRect(Mathf.Clamp(hole.xMin, 0, SW), Mathf.Clamp(hole.yMin, 0, SH), Mathf.Clamp(hole.xMax, 0, SW), Mathf.Clamp(hole.yMax, 0, SH));
            Band(0, 0, SW, hole.yMin);
            Band(0, hole.yMax, SW, SH - hole.yMax);
            Band(0, hole.yMin, hole.xMin, hole.height);
            Band(hole.xMax, hole.yMin, SW - hole.xMax, hole.height);
            if (!gesture && target.HasValue)
            {
                var catcher = UIKit.Rect(tutoLayer, "Capteur", Color.clear, true);
                UIKit.Place(catcher.rectTransform, hole.x, hole.y, hole.width, hole.height);
                Pointer.On(catcher.gameObject).Click = _ => tutoClicked = true;
            }
            // le halo doré qui pulse
            if (target.HasValue)
            {
                var h = UIKit.Shape(tutoLayer, "Halo", hole.x - 6, hole.y - 6, hole.width + 12, hole.height + 12, new Rect(0, 0, hole.width + 12, hole.height + 12));
                h.Box(3, 3, hole.width + 6, hole.height + 6, Color.clear, EraTheme.Hex("#F2C14E"), 5);
                h.raycastTarget = false;
                h.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                tutoHalo = h.rectTransform;
            }
            // la flèche animée vers chaque pancarte (bulle 7)
            if (k == 7)
                foreach (var nm in new[] { "Revenez demain", "Oust" })
                {
                    var r = TutoFind(nm); if (!r.HasValue) continue;
                    var ar = UIKit.Shape(tutoLayer, "Flèche", r.Value.xMax + 18, r.Value.center.y - 18, 60, 36, new Rect(0, 0, 60, 36));
                    ar.Polygon(new[] { new Vector2(0, 18), new Vector2(22, 0), new Vector2(22, 10), new Vector2(60, 10), new Vector2(60, 26), new Vector2(22, 26), new Vector2(22, 36) }, EraTheme.Hex("#A84432"));
                    ar.raycastTarget = false;
                    ar.gameObject.AddComponent<TutoSway>();
                }

            // la petite lettre, près de l'élément, sans le couvrir ni sortir de l'écran
            float lw = TutoLetterW;
            var body = UIKit.LabelAt(tutoLayer, TutoText(k), Hand, 27, LetterInk, 0, 0, lw - 40, 400, TextAnchor.UpperLeft);
            float th = UIKit.FitHeight(body, lw - 40), lh = th + 84;
            Object.Destroy(body.gameObject);
            Rect lr = TutoPlace(target, lw, lh);
            var letter = UIKit.Place(UIKit.Node("Lettre du tutoriel", tutoLayer), lr.x, lr.y, lw, lh);
            letter.localEulerAngles = new Vector3(0, 0, k % 2 == 0 ? 1.2f : -1.2f);
            UIKit.Stretch(UIKit.Rect(letter, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 4, 6, -4, -6);
            UIKit.Stretch(UIKit.Rect(letter, "Papier", LetterPaper, true).rectTransform);
            Pointer.On(letter.Find("Papier").gameObject).Click = _ => { if (!gesture) tutoClicked = true; };
            UIKit.LabelAt(letter, TutoText(k), Hand, 27, LetterInk, 20, 16, lw - 40, th + 4, TextAnchor.UpperLeft).raycastTarget = false;
            // en bas : « Passer le tutoriel » (souligné, discret) et, pour une bulle qui explique, « Suivant » avec sa flèche dessinée
            var skip = UIKit.LabelAt(letter, TutoTextes.Passer, Hand, 21, new Color(LetterInk.r, LetterInk.g, LetterInk.b, 0.7f), 20, lh - 40, 200, 28, TextAnchor.MiddleLeft);
            skip.raycastTarget = true;
            float sw = UIKit.TextWidth(TutoTextes.Passer, Hand, 21);
            UIKit.Place(UIKit.Rect(letter, "Souligné", new Color(LetterInk.r, LetterInk.g, LetterInk.b, 0.6f)).rectTransform, 20, lh - 15, sw, 1.2f);
            Pointer.On(skip.gameObject).Click = _ => TutoStop(false);   // cette partie seulement ; le menu pause le coupe pour de bon
            if (!gesture)
            {
                string nx = k >= 9 ? TutoTextes.Compris : TutoTextes.Suivant;
                float nw = UIKit.TextWidth(nx, Hand, 24);
                var next = UIKit.LabelAt(letter, nx, Hand, 24, LetterInk, lw - 46 - nw, lh - 42, nw + 4, 30, TextAnchor.MiddleRight);
                next.raycastTarget = true;
                Pointer.On(next.gameObject).Click = _ => tutoClicked = true;
                var ar = UIKit.Shape(letter, "Flèche", lw - 38, lh - 34, 18, 14, new Rect(0, 0, 18, 14));
                ar.Polygon(new[] { new Vector2(0, 5), new Vector2(10, 5), new Vector2(10, 0), new Vector2(18, 7), new Vector2(10, 14), new Vector2(10, 9), new Vector2(0, 9) }, LetterInk);
                ar.raycastTarget = false;
            }
        }

        static Rect Pad(Rect r, float p) => new Rect(r.x - p, r.y - p, r.width + 2 * p, r.height + 2 * p);

        // La place de la lettre : à côté de l'élément (dessous, dessus, à droite, à gauche, selon la place), dans l'écran.
        static Rect TutoPlace(Rect? target, float w, float h)
        {
            const float m = 18, g = 26;
            if (!target.HasValue) return new Rect((SW - w) / 2, SH * 0.55f - h / 2, w, h);
            var t = Pad(target.Value, 8);
            var tries = new List<Rect>
            {
                new Rect(t.center.x - w / 2, t.yMax + g, w, h),
                new Rect(t.center.x - w / 2, t.yMin - g - h, w, h),
                new Rect(t.xMax + g, t.center.y - h / 2, w, h),
                new Rect(t.xMin - g - w, t.center.y - h / 2, w, h),
            };
            Rect Clamp(Rect r) => new Rect(Mathf.Clamp(r.x, m, SW - m - w), Mathf.Clamp(r.y, m, SH - m - h), w, h);
            foreach (var r in tries)
            {
                var c = Clamp(r);
                if (!c.Overlaps(t)) return c;
            }
            // pas de place autour (l'élément occupe presque tout) : dans un coin, le moins couvrant
            return new Rect(SW - m - w, m + 90, w, h);
        }

        // ---------------------------------------------------------------- le menu pause (Échap, quand rien n'est à refermer)

        public void EscapeKey()
        {
            bool busy = tripCard != null || bilanOpen || modal != null || letterOpen || selCard != null || selPax != null || hold.Card != null || armed != null;
            if (busy || s == null) { Escape(); return; }
            OpenPause();
        }

        public void OpenPause(bool howTo = false)
        {
            CloseModal();
            modal = UIKit.Stretch(UIKit.Node("Menu pause", modalLayer));
            var veil = UIKit.Rect(modal, "Voile", new Color(42 / 255f, 29 / 255f, 16 / 255f, 0.6f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => CloseModal();
            var fell = FontLib.Get(FontLib.IMFell);
            float w = howTo ? 820 : 460, h = howTo ? 700 : 380;
            var p = UIKit.Place(UIKit.Node("Feuille", modal), (SW - w) / 2, (SH - h) / 2, w, h);
            p.localEulerAngles = new Vector3(0, 0, -0.6f);
            UIKit.Stretch(UIKit.Rect(p, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 4, 6, -4, -6);
            UIKit.Stretch(UIKit.Rect(p, "Papier", LetterPaper, true).rectTransform);
            if (howTo)
            {
                UIKit.LabelAt(p, TutoTextes.CommentJouer, fell, 38, EraTheme.Hex("#A84432"), 0, 16, w, 48, TextAnchor.MiddleCenter);
                var t = UIKit.LabelAt(p, TutoTextes.Resume, Hand, 25, LetterInk, 36, 74, w - 72, h - 130, TextAnchor.UpperLeft);
                t.supportRichText = true;
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 25;
                TutoLink(p, "← " + TutoTextes.Pause, 36, h - 48, () => OpenPause());
                return;
            }
            UIKit.LabelAt(p, TutoTextes.Pause, fell, 40, EraTheme.Hex("#A84432"), 0, 18, w, 50, TextAnchor.MiddleCenter);
            float y = 92;
            TutoLink(p, TutoTextes.Reprendre, 0, y, CloseModal, w); y += 52;
            TutoLink(p, TutoEnabled ? TutoTextes.TutoOn : TutoTextes.TutoOff, 0, y, () => { TutoEnabled = !TutoEnabled; if (!TutoEnabled) TutoStop(false); OpenPause(); }, w); y += 52;
            TutoLink(p, TutoTextes.Revoir, 0, y, () => { TutoEnabled = true; OpenPause(); Toast(TutoTextes.RevoirFait); }, w); y += 52;
            TutoLink(p, TutoTextes.CommentJouer, 0, y, () => OpenPause(true), w);
        }

        void TutoLink(Transform parent, string text, float x, float y, System.Action onClick, float w = 0)
        {
            var t = UIKit.LabelAt(parent, text, Hand, 30, LetterInk, x, y, w > 0 ? w : 300, 40, w > 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            t.raycastTarget = true;
            var hv = Hover.On(t.rectTransform);
            hv.scale = 1.05f;
            hv.onClick = () => onClick();
        }
    }

    // La flèche de la bulle 7 : elle avance et recule doucement.
    public class TutoSway : MonoBehaviour
    {
        Vector2 basePos; bool set;
        void Update()
        {
            var rt = (RectTransform)transform;
            if (!set) { basePos = rt.anchoredPosition; set = true; }
            rt.anchoredPosition = basePos + new Vector2(8 * Mathf.Sin(Time.unscaledTime * 4), 0);
        }
    }
}
