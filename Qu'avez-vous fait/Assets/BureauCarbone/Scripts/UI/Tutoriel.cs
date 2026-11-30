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
        public const string B3Ouvrir = "Passez la souris sur le casier, au bord droit, pour l’ouvrir.";   // 30 nov. (soir, disposition C : le tiroir du casier)
        public const string B4 = "Quand votre choix est fait, ouvrez le guichet ici.";
        // (le geste réel du jeu : on choisit le voyageur, on soulève un billet, on clique sa ville ; il monte tout seul)
        // 30 nov. (Sophie : « le mode d'emploi est encore bizarre ») : les gestes de l'écran de Gabriel (tiroir des billets, cour)
        // 30 nov. (soir, Sophie : « on a juste besoin de « cliquez sur un ticket » ») ; la suite s'affiche une fois le ticket pris
        public const string B5 = "Glissez un véhicule sur la carte.";   // 30 nov. (soir, Sophie)
        public const string B5Suite = "Cliquez maintenant sur une ville de la carte.";
        // 30 nov. (soir, Sophie : « fais plutôt cliquer sur un + du trajet, avec une flèche »)
        public const string B14 = "Cliquez sur un + du véhicule pour choisir qui monte.";   // (30 nov. : la suite de la bulle 5, une fois le trajet posé)
        public const string B6 = "Cliquez sur le calendrier pour voir toute la semaine d’un coup d’œil.";
        // 30 nov. (Sophie) : plus de « Revenez demain » ; un client qu'on ne veut pas aider, et « Oust » obligatoire
        public const string B7 = "Cet homme vient de voler chez le bijoutier : vous ne voulez pas l’aider. Cliquez sur sa fiche, puis sur « Oust ».";
        public const string B7C = "Cet homme vient de voler chez le bijoutier : vous ne voulez pas l’aider. Cliquez sur sa fiche.";   // (disposition C)
        public const string B7COust = "Cliquez sur son portrait barré : « Oust », on ne veut pas le servir.";
        public const string B7Oust = "« Oust » : vous le renvoyez, il ne reviendra pas.";
        public const string B8 = "Quand tout vous convient, fermez l’agence ici.";
        public const string B8Reste = "Eux n’ont pas pu partir aujourd’hui : ils reviendront demain.";
        // le voleur du tutoriel (il n'existe que dans le tutoriel, le premier jour de 1840)
        public const string VoleurNom = "Anatole Ferrand";
        public const string VoleurVille = "lon";   // il veut fuir à Londres
        public const string VoleurLettre = "Un billet pour Londres, tout de suite. Ne posez pas de questions : la vitrine du bijoutier de la place s’est ouverte toute seule, et j’ai les poches pleines. Je paierai bien.";
        public const string VoleurRefus = "Il repart en vous maudissant. Une heure plus tard, les gendarmes passent demander s’il est venu.";
        public const string VoleurParti = "Il a filé à Londres avec les bijoux. Le bijoutier ne vous le pardonnera pas.";
        // les bulles de première fois
        public const string B9 = "Ce billet fume : il salit votre agence. Chaque Suie vous imposera, le matin, un billet tiré au hasard.";
        public const string B10 = "Voici la Suie d’hier : ces billets vous sont imposés aujourd’hui.";
        public const string B11 = "Chaque soir, gardez un de ces billets pour votre agence, ou passez.";
        public const string B12 = "Le lundi, vous pouvez acheter un objet pour le bureau, ou ouvrir une nouvelle ligne.";
        public const string B15 = "Les tickets que vous n’avez pas utilisés aujourd’hui vous sont remboursés et retournent au casier.";   // 30 nov. (soir, Sophie)
        public const string B13 = "Le vendredi, la boutique : une carte spéciale, une amélioration de billet, ou le ramoneur pour effacer de la Suie.";
        // les mots des bulles et du menu
        public const string Suivant = "Suivant";
        public const float AnimDuree = 0.28f;   // RÉGLAGE : la durée du fondu des bulles (la lettre se déroule un peu plus lentement)
        public const string Passer = "Passer le tutoriel";   // (pour cette partie ; « Tutoriel : désactivé » dans le menu pause le coupe pour de bon)
        public const string Compris = "Compris";
        // le menu pause (Échap)
        public const string Pause = "Pause";
        public const string Reprendre = "Reprendre";
        public const string TutoOn = "Tutoriel : activé", TutoOff = "Tutoriel : désactivé";
        public const string Revoir = "Revoir le tutoriel";
        public const string RevoirFait = "Le tutoriel reviendra à la prochaine partie de 1840.";
        public const string CommentJouer = "Comment jouer";
        public const string Quitter = "Quitter le jeu";
        public const string Resume =
            "<b>Le matin</b> : regardez qui va venir, puis choisissez les billets que vous mettrez en vente. Ouvrez le guichet quand votre choix est fait.\n\n" +
            "<b>La journée</b> : cliquez sur la fiche d’un voyageur, puis sur un billet, puis sur sa ville sur la carte : le trajet est posé et il y monte. Le calendrier montre toute la semaine.\n\n" +
            "Un voyageur qui n’est pas parti le soir revient le lendemain. <b>« Oust »</b> renvoie quelqu’un pour de bon.\n\n" +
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
        int tutoWaiting = -1, tutoBench = -1, tutoLetters, tutoHand;
        Traveler tutoSel;
        bool tutoForcedCasier, tutoForcedMain;
        bool tuto5Sel, tuto14Liste, tuto7Lettre;   // bulle 5 : un ticket est pris (la lettre dit alors de cliquer une ville)
        // le casier et les tickets sont bien sortis (les tiroirs de Gabriel), pour que la bulle les entoure à leur place
        bool CasierSorti => !(Ill && Reglages.CasierTiroir) || (casierEtat.ouvert && Mathf.Abs(casierEtat.x) < 4);
        bool MainSortie => !TiroirActif || (tiroirOuvert && rails.All(r => Mathf.Abs(r.x) < 4));   // le tutoriel a sorti le casier ou les tickets (il les rend à la souris ensuite)   // le voyageur choisi quand la bulle a été dessinée (bulles 7 et 14 : le voile suit le voyageur cliqué)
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
            tutoMorningLater = false; tutoAfterMorning = false; tutoThief = null;
            tutoStep = on ? 1 : -1;
        }

        // pour les captures (tests) : la bulle montrée, et « passer à la suivante » ; Forcer : le tutoriel même en mode Instant
        public int TutoBubble => tutoShown;
        public void TutoForceNext() { if (tutoShown <= 0) return; if (TutoMain(tutoShown)) tutoStep = TutoNext(tutoShown); else tutoSeen.Add(tutoShown); TutoClear(); }
        public static bool TutoInTests;
        public void TutoJumpForTest(int step) { tutoStep = step; TutoClear(); }
        public void TutoRestartForTest() { TutoEnabled = true; TutoBegin(); }

        // l'ordre des bulles du premier jour : … 5 (poser un trajet), 14 (faire monter le voyageur), 6 …
        static bool TutoMain(int k) => (k >= 1 && k <= 8) || k == 14;
        // 30 nov. (soir, Sophie : « le « cliquer sur le calendrier » ne marche pas, enlève-le ») : après la 14, la 7 (plus de 6)
        int TutoNext(int k) => k == 4 && tutoAfterMorning ? 9 : k == 5 ? 14 : k == 14 ? 7 : k + 1;

        bool TutoLive => tutoGame != null && tutoGame == s && !Instant;

        void TutoStop(bool forever)
        {
            if (forever) TutoEnabled = false;
            tutoStep = -1; tutoGame = null;   // plus aucune bulle dans cette partie
            TutoClear();
        }

        // 30 nov. (soir, Sophie : « quand ça zoome, il faut que le cadre jaune suive ») : les cadres du halo, redessinés quand
        // l'élément visé bouge (survol, soulèvement)
        List<Rect> tutoHaloRects = new List<Rect>();
        void TutoHaloDraw(List<Rect> holes)
        {
            if (tutoHalo == null) return;
            foreach (Transform c in tutoHalo) Object.Destroy(c.gameObject);
            tutoHaloRects = new List<Rect>(holes);
            foreach (var r in holes)
            {
                var h = UIKit.Shape(tutoHalo, "Halo", r.x - 6, r.y - 6, r.width + 12, r.height + 12, new Rect(0, 0, r.width + 12, r.height + 12));
                h.Box(3, 3, r.width + 6, r.height + 6, Color.clear, EraTheme.Hex("#F2C14E"), 5);
                h.raycastTarget = false;
            }
        }

        void TutoHaloFollow()
        {
            if (tutoHalo == null || tutoShown <= 0 || Time.frameCount % 3 != 0) return;
            var now = TutoHoles(tutoShown, TutoTarget(tutoShown));
            if (now.Count != tutoHaloRects.Count) return;   // (la bulle va changer : elle se redessinera)
            for (int i = 0; i < now.Count; i++)
                if (Mathf.Abs(now[i].x - tutoHaloRects[i].x) > 1 || Mathf.Abs(now[i].y - tutoHaloRects[i].y) > 1
                    || Mathf.Abs(now[i].width - tutoHaloRects[i].width) > 1 || Mathf.Abs(now[i].height - tutoHaloRects[i].height) > 1)
                { TutoHaloDraw(now); return; }
        }

        void TutoClear()
        {
            if (tutoLayer != null) Object.Destroy(tutoLayer.gameObject);
            tutoLayer = null; tutoHalo = null; tutoShown = -1;
        }

        // L'écran est calme : pas de lettre, de fenêtre, de fondu, de nuit, de rideau.
        bool TutoCalm => s != null && (shutter == null || !shutter.gameObject.activeSelf) && !letterOpen && modal == null && !fading && !nightFlow && !boardFx && hold.Anim < 0 && tripCard == null && !bilanOpen;

        // Pareil, mais une lettre ouverte est permise (bulle 7, disposition C).
        bool TutoCalmLettre => s != null && (shutter == null || !shutter.gameObject.activeSelf) && modal == null && !fading && !nightFlow && !boardFx && hold.Anim < 0 && tripCard == null && !bilanOpen;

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
            TutoHaloFollow();
            // 30 nov. (soir) : bulle 5, un ticket pris ou reposé : la lettre change (« cliquez sur une ville »)
            // bulle 14 : la liste « Qui monte ? » s'ouvre ou se ferme : le voile s'ouvre aussi sur elle
            bool liste = tutoShown == 14 && hand != null && hand.Find("Qui monte") != null;
            if (tutoShown == 14 && liste != tuto14Liste) { tuto14Liste = liste; TutoClear(); }
            // (disposition C) bulle 7 : la lettre du voleur s'ouvre ou se ferme : la bulle change
            if (tutoShown == 7 && Reglages.DispositionC && letterOpen != tuto7Lettre) { tuto7Lettre = letterOpen; TutoClear(); }
            bool sel5 = selCard != null || armed != null;
            if (sel5 != tuto5Sel) { tuto5Sel = sel5; if (tutoShown == 5) TutoClear(); }
            // 30 nov. (les tiroirs de Gabriel) : le tutoriel sort lui-même le casier et les tickets qu'il montre
            int k0 = tutoShown > 0 ? tutoShown : tutoStep;   // la bulle montrée, ou celle qui va venir
            bool wantCasier = (k0 == 3 || tutoShown == 10) && Choosing, wantMain = (k0 == 5 || k0 == 14 || tutoShown == 10) && s.Phase == Phase.Day;
            if (wantCasier) { casierForce = true; tutoForcedCasier = true; } else if (tutoForcedCasier) { casierForce = null; tutoForcedCasier = false; }
            if (wantMain) { tiroirForce = true; tutoForcedMain = true; } else if (tutoForcedMain) { tiroirForce = null; tutoForcedMain = false; }

            // une bulle montrée : le geste est-il fait ?
            if (tutoShown > 0)
            {
                if (TutoDone(tutoShown)) { if (TutoMain(tutoShown)) tutoStep = TutoNext(tutoShown); else tutoSeen.Add(tutoShown); TutoClear(); /* 30 nov. (Sophie) : le tutoriel revient à chaque partie ; seul le menu pause le coupe */ }
                else if (!TutoStillThere(tutoShown)) TutoClear();   // l'écran a changé : la bulle reviendra
                else if ((tutoShown == 7 || tutoShown == 14) && selPax != tutoSel) TutoShow(tutoShown);   // un voyageur cliqué : le voile le suit
                return;
            }
            if (shutter != null && shutter.gameObject.activeSelf) return;   // jamais sous le rideau de fer
            bool lettreVoleur = tutoStep == 7 && Ill && Reglages.DispositionC && TutoCalmLettre;   // (disposition C : « Oust » est sur la lettre)
            if (!TutoCalm && !lettreVoleur && !(s.Phase == Phase.Monday || s.Phase == Phase.Evening || s.Phase == Phase.Deck)) return;

            if (tutoStep >= 2 && tutoStep <= 4 && s.Phase == Phase.Day && !Choosing && TutoCalm) { tutoMorningLater = true; tutoStep = 5; }
            if (tutoStep == 9 && tutoMorningLater && Choosing && TutoCalm) { tutoMorningLater = false; tutoAfterMorning = true; tutoStep = 2; }
            int next = -1;
            if (tutoStep == 7 && tutoThief == null && TutoReady(7)) { TutoAddThief(); RenderAll(); return; }   // sa fiche arrive, la bulle à l'image suivante
            if (TutoMain(tutoStep) && TutoReady(tutoStep)) next = tutoStep;
            else foreach (int k in new[] { 12, 10, 9, 16, 15, 11, 13 }) if (!tutoSeen.Contains(k) && (tutoStep == 1 ? false : true) && TutoReady(k)) { next = k; break; }
            if (next > 0) TutoShow(next);
        }

        // La situation de la bulle est là.
        bool TutoReady(int k)
        {
            switch (k)
            {
                case 1: return TutoCalm || s.Phase == Phase.Monday;
                case 2: return Choosing && TutoCalm;
                case 3: return Choosing && TutoCalm && CasierSorti;
                case 4: return Choosing && TutoCalm && s.Hand.Count >= s.HandTarget;   // 30 nov. (Sophie) : quand la main est pleine
                case 14: return s.Phase == Phase.Day && !Choosing && TutoCalm && s.Routes.Count > 0 && MainSortie;
                case 5: return s.Phase == Phase.Day && !Choosing && TutoCalm && MainSortie;
                // (disposition C) la bulle 7 se montre aussi lettre ouverte : « Oust » est sur la lettre du voyageur
                case 7: return s.Phase == Phase.Day && !Choosing && (Ill && Reglages.DispositionC ? TutoCalmLettre : TutoCalm);
                case 6: case 8: return s.Phase == Phase.Day && !Choosing && TutoCalm;
                case 9: return s.Phase == Phase.Day && TutoCalm && s.Routes.Any(r => r.Legs.Any(l => l.Card != null && l.Card.Smoke > 0));
                case 10: return Choosing && TutoCalm && s.AtRandom.Count > 0 && tutoStep > 4;
                case 11: return s.Phase == Phase.Evening && TutoFind("Éventail").HasValue;
                case 15: return s.Phase == Phase.Evening && s.UnusedTonight > 0 && TutoCalmLettre;
                case 16: return Ill && Reglages.DispositionC && s.Phase == Phase.Evening && s.Waiting.Count > 0;   // la journée finie, des voyageurs restent   // (le premier soir où un ticket n'a pas servi)
                case 12: return s.Phase == Phase.Monday && TutoFind("Proposition ", "Objet ").HasValue && tutoStep != 1;
                case 13: return s.Phase == Phase.Deck && TutoTarget(13).HasValue;   // les propositions du vendredi : sur la page de fin de semaine (« Fiche »), ou l'écran du vendredi
            }
            return false;
        }

        bool TutoStillThere(int k)
        {
            if (k == 1 || k == 2 || k == 6 || k == 7 || k >= 9) return true;   // (14 aussi : k >= 9)   // (7 : la lettre ouverte, ses pancartes restent dans le trou du voile)
            return TutoReady(k) || TutoDone(k);
        }

        bool TutoDone(int k)
        {
            switch (k)
            {
                case 2: return letterOpen || lettersRead.Count > tutoLetters;   // une fiche cliquée : sa lettre s'ouvre
                case 6: return modal != null;                                    // le calendrier cliqué : la feuille de route s'ouvre
                case 3: return s.Hand.Count > tutoHand || !Choosing;   // 30 nov. (Sophie) : dès le premier billet choisi
                case 4: return !Choosing;
                case 5: return s.Routes.Count > 0;                       // un trajet posé
                case 14: return s.Routes.Any(r => r.Pax.Count > 0);      // un voyageur monté
                case 7: return tutoThief != null && !s.Waiting.Contains(tutoThief);   // le voleur renvoyé (ou parti)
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
                case 3: return Ill && Reglages.DispositionC ? ilCasierOuvert : TutoFind("Casier à billets");
                case 4: return TutoFind("Ouvrir le guichet") ?? IlEndButton;
                case 5: return Union(IlMap, IlHand, new Rect(IlCounter.x, IlCounter.y, IlCounter.width, SH - IlCounter.y));
                case 6: return IlWeeks;
                case 7: return Reglages.DispositionC && tutoThief != null ? (letterOpen ? TutoFind("Oust de " + tutoThief.Who) : TutoFind("Bordereau de " + tutoThief.Who)) : TutoFind("Oust");
                case 8: return Union(IlCup, IlEndButton);
                case 14: return (Ill && Reglages.DispositionC ? TutoFreeSeat() : null) ?? Union(IlMap, new Rect(IlCounter.x, IlCounter.y, IlCounter.width, SH - IlCounter.y));
                case 15: return IlMoney;   // la caisse : le remboursement
                case 16: return TutoFind("Bordereau de ") ?? new Rect(IlCounter.x, IlCounter.y, IlCounter.width, SH - IlCounter.y);   // ceux qui restent au guichet
                case 9: { var sm = s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Card != null && l.Card.Smoke > 0)); return (sm != null ? TutoFind("Véhicule du trajet " + sm.Id) : null) ?? IlSoot; }   // le véhicule qui fume (la Suie en haut n'apparaît qu'avec la première Suie)
                case 10: return IlHand;
                case 11: return TutoFind("Éventail");
                case 12: return TutoFind("Proposition ", "Objet ");
                case 13: return (TutoFind("Fin de la semaine").HasValue ? TutoFind("Fiche ") : null) ?? (TutoFind("Le vendredi").HasValue ? TutoFind("Proposition ") : null);
            }
            return null;
        }

        string TutoText(int k) => k switch
        {
            1 => TutoTextes.B1, 2 => TutoTextes.B2, 3 => TutoTextes.B3, 4 => TutoTextes.B4, 5 => tuto5Sel ? TutoTextes.B5Suite : TutoTextes.B5, 6 => TutoTextes.B6,
            7 => Reglages.DispositionC ? (letterOpen ? TutoTextes.B7COust : TutoTextes.B7C) : TutoTextes.B7, 8 => TutoTextes.B8, 14 => TutoTextes.B14, 9 => TutoTextes.B9, 10 => TutoTextes.B10, 11 => TutoTextes.B11, 12 => TutoTextes.B12, 15 => TutoTextes.B15, 16 => TutoTextes.B8Reste, _ => TutoTextes.B13,
        };

        // Bulle qui explique : un clic n'importe où passe (et le voile bloque tout) ; bulle qui demande un geste : le trou du voile
        // laisse agir sur l'élément montré, le reste est bloqué.
        // 30 nov. (Sophie : « l'action doit être obligatoire ») : toutes les bulles du premier jour sauf la 1 demandent leur geste
        static bool TutoGesture(int k) => (k >= 2 && k <= 8) || k == 14;

        // Les ouvertures du voile. Bulles 7 et 14 : un voyageur cliqué, seulement les pancartes (7) et les véhicules où il peut monter ;
        // sinon les fiches, et les pancartes (7) ou les véhicules posés (14). Les autres : l'élément montré.
        List<Rect> TutoHoles(int k, Rect? target)
        {
            var l = new List<Rect>();
            // disposition C : la bulle 14 ouvre le « + » visé et, une fois ouverte, la liste « Qui monte ? »
            if (k == 14 && Ill && Reglages.DispositionC && target.HasValue)
            {
                l.Add(target.Value);
                var qm = TutoFind("Liste qui monte"); if (qm.HasValue) l.Add(qm.Value);
                return l;
            }
            if (k == 7 || k == 14)
            {
                if (k == 7)
                {
                    // seulement « Oust » et la fiche du voleur (sa fiche, tant qu'il n'est pas choisi)
                    if (Reglages.DispositionC && tutoThief != null) { if (target.HasValue) l.Add(target.Value); return l; }   // (disposition C : sa fiche, puis « Oust » sur sa lettre)
                    var o = TutoFind("Oust"); if (o.HasValue) l.Add(o.Value);
                    if (tutoThief != null && selPax != tutoThief) { var f = TutoFind("Bordereau de " + tutoThief.Who); if (f.HasValue) l.Add(f.Value); }
                    return l.Count > 0 ? l : (target.HasValue ? new List<Rect> { target.Value } : l);
                }
                foreach (var r in s.Routes)
                {
                    if (selPax != null) { var fit = RouteBuilder.CheckPax(s, selPax, r); if (fit == null || !fit.Ok || fit.WrongCity) continue; }
                    else if (k == 7) continue;
                    var v = TutoFind("Véhicule du trajet " + r.Id); if (v.HasValue) l.Add(v.Value);
                }
                if (selPax == null) { var sl = TutoFind("Bordereau de "); if (sl.HasValue) l.Add(sl.Value); }
                if (k == 14) { var cr = TutoFind("Panneau de la cour"); if (cr.HasValue) l.Add(cr.Value); }   // la cour : ses places dorées
                if (l.Count > 0) return l;
            }
            if (target.HasValue) l.Add(target.Value);
            return l;
        }

        // Le voleur du tutoriel : un client qu'on ne veut pas aider (bulle 7). Il n'existe que dans le tutoriel.
        Traveler tutoThief;
        void TutoAddThief()
        {
            var ville = s.Era.Ville(TutoTextes.VoleurVille) != null ? TutoTextes.VoleurVille : s.Era.villes.First(v => v.cle != "bru").cle;
            var c = new CasData
            {
                cle = "tuto_voleur", id = "T0", qui = TutoTextes.VoleurNom, ville = ville, places = 1, fenetre = 2, prime = 0, billet = 0,
                replique = TutoTextes.VoleurLettre, texteRefus = TutoTextes.VoleurRefus, texteOk = TutoTextes.VoleurParti, texteKo = TutoTextes.VoleurParti, visage = "m",
            };
            tutoThief = new Traveler { Uid = s.NextUid(), Cas = c, Prime = 0, Arrived = s.Day, Delai = c.Echeance(s.Day) };
            s.Waiting.Add(tutoThief);
            s.AssignFace(tutoThief);
        }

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
            // (les billets de la cour, figés pour la bulle ; pas quand la liste « Qui monte ? » est ouverte : le redessin l'effacerait)
            if (k == 14 && Ill && Reglages.DispositionC && hand != null && hand.Find("Qui monte") == null) RenderHand();
            var target = TutoTarget(k);
            if (k != 1 && !target.HasValue) { if (TutoMain(k)) tutoStep = TutoNext(k); else tutoSeen.Add(k); return; }   // introuvable : on saute
            tutoShown = k; tutoClicked = false;
            tutoWaiting = s.Waiting.Count; tutoBench = s.Bench.Count(); tutoLetters = lettersRead.Count; tutoHand = s.Hand.Count;
            tutoLayer = UIKit.Stretch(UIKit.Node("Tutoriel", stage));
            // 30 nov. (Sophie : « une légère animation, déroulé, fondu ») : le voile et la bulle apparaissent en fondu
            if (!Instant) tutoLayer.gameObject.AddComponent<TutoAppear>().Init(TutoTextes.AnimDuree, false);
            bool gesture = TutoGesture(k);
            var veilColor = new Color(42 / 255f, 29 / 255f, 16 / 255f, TutoVeil);

            // le voile autour des éléments montrés (une ou plusieurs ouvertures), et pour une bulle qui explique, un capteur de clic
            // 30 nov. (Sophie) : un voyageur cliqué (bulles 7 et 14) : seules restent éclairées les pancartes et les véhicules où il peut monter
            tutoSel = selPax;
            var holes = TutoHoles(k, target).Select(r => Pad(r, 8)).Select(r => Rect.MinMaxRect(Mathf.Clamp(r.xMin, 0, SW), Mathf.Clamp(r.yMin, 0, SH), Mathf.Clamp(r.xMax, 0, SW), Mathf.Clamp(r.yMax, 0, SH))).Where(r => r.width > 1 && r.height > 1).ToList();
            void Band(float x, float y, float w, float h)
            {
                if (w <= 0.5f || h <= 0.5f) return;
                var b = UIKit.Shape(tutoLayer, "Voile", x, y, w, h, new Rect(0, 0, w, h));
                b.Box(0, 0, w, h, veilColor, Color.clear, 0);
                b.raycastTarget = true;
                Pointer.On(b.gameObject).Click = _ => tutoClicked = true;
            }
            // par bandes horizontales : entre deux bords d'ouvertures, on couvre tout sauf les ouvertures qui traversent la bande
            var ys = new List<float> { 0, SH };
            foreach (var r in holes) { ys.Add(r.yMin); ys.Add(r.yMax); }
            ys = ys.Distinct().OrderBy(y => y).ToList();
            for (int i = 0; i + 1 < ys.Count; i++)
            {
                float y0 = ys[i], y1 = ys[i + 1];
                float x = 0;
                foreach (var r in holes.Where(r => r.yMin <= y0 && r.yMax >= y1).OrderBy(r => r.xMin))
                {
                    if (r.xMin > x) Band(x, y0, r.xMin - x, y1 - y0);
                    x = Mathf.Max(x, r.xMax);
                }
                Band(x, y0, SW - x, y1 - y0);
            }
            if (!gesture)
                foreach (var r in holes)
                {
                    var catcher = UIKit.Rect(tutoLayer, "Capteur", Color.clear, true);
                    UIKit.Place(catcher.rectTransform, r.x, r.y, r.width, r.height);
                    Pointer.On(catcher.gameObject).Click = _ => tutoClicked = true;
                }
            // le halo doré qui pulse, autour de chaque ouverture
            if (holes.Count > 0)
            {
                var hl = UIKit.Stretch(UIKit.Node("Halo", tutoLayer));
                hl.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                tutoHalo = hl;
                TutoHaloDraw(holes);
            }
            Rect hole = holes.Count > 0 ? Union(holes.ToArray()) : new Rect(SW / 2, SH / 2, 0, 0);
            // bulle 7 : une flèche animée et un petit mot à côté de chaque pancarte
            // bulle 8 : un petit mot au-dessus des voyageurs restés au guichet (ils reviendront demain)
            // (30 nov. soir, Sophie : « ceux-ci n'ont pas pu embarquer » : après « Finir la journée », seulement s'il en reste : bulle 16)
            if (k == 8 && !(Ill && Reglages.DispositionC))
            {
                Rect? rest = null;
                foreach (var t in s.Waiting.Where(t => !t.OnBench && t.Delai >= s.NextOpenDay(s.Day)))
                {
                    var f = TutoFind("Bordereau de " + t.Who);
                    if (f.HasValue) rest = rest.HasValue ? Union(rest.Value, f.Value) : f.Value;
                }
                if (rest.HasValue)
                {
                    float nw = 330;
                    var probe = UIKit.LabelAt(tutoLayer, TutoTextes.B8Reste, Hand, 25, LetterInk, 0, 0, nw - 28, 300, TextAnchor.UpperLeft);
                    float nh = UIKit.FitHeight(probe, nw - 28) + 20;
                    Object.Destroy(probe.gameObject);
                    var note = UIKit.Place(UIKit.Node("Mot des voyageurs restés", tutoLayer), Mathf.Clamp(rest.Value.center.x - nw / 2, 10, SW - nw - 10), Mathf.Max(10, rest.Value.yMin - nh - 120), nw, nh);
                    note.localEulerAngles = new Vector3(0, 0, -1.5f);
                    UIKit.Stretch(UIKit.Rect(note, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 3, 5, -3, -5);
                    UIKit.Stretch(UIKit.Rect(note, "Papier", LetterPaper).rectTransform);
                    UIKit.LabelAt(note, TutoTextes.B8Reste, Hand, 25, LetterInk, 14, 10, nw - 28, nh - 20, TextAnchor.MiddleLeft).raycastTarget = false;
                    var ar0 = UIKit.Shape(tutoLayer, "Flèche", rest.Value.center.x - 18, Mathf.Max(10, rest.Value.yMin - 110), 36, 60, new Rect(0, 0, 36, 60));
                    ar0.Polygon(new[] { new Vector2(18, 60), new Vector2(0, 38), new Vector2(10, 38), new Vector2(10, 0), new Vector2(26, 0), new Vector2(26, 38), new Vector2(36, 38) }, EraTheme.Hex("#A84432"));
                    ar0.raycastTarget = false;
                }
            }
            if (k == 7 && !(Ill && Reglages.DispositionC))   // (30 nov. soir, Sophie : un seul texte pour « Oust »)
                foreach (var (nm, mot) in new[] { (Reglages.DispositionC && tutoThief != null ? "Oust de " + tutoThief.Who : "Oust", TutoTextes.B7Oust) })
                {
                    var r = TutoFind(nm); if (!r.HasValue) continue;
                    var ar = UIKit.Shape(tutoLayer, "Flèche", r.Value.xMax + 18, r.Value.center.y - 18, 60, 36, new Rect(0, 0, 60, 36));
                    ar.Polygon(new[] { new Vector2(0, 18), new Vector2(22, 0), new Vector2(22, 10), new Vector2(60, 10), new Vector2(60, 26), new Vector2(22, 26), new Vector2(22, 36) }, EraTheme.Hex("#A84432"));
                    ar.raycastTarget = false;
                    ar.gameObject.AddComponent<TutoSway>();
                    float nw = 300;
                    var probe = UIKit.LabelAt(tutoLayer, mot, Hand, 24, LetterInk, 0, 0, nw - 28, 300, TextAnchor.UpperLeft);
                    float nh = UIKit.FitHeight(probe, nw - 28) + 20;
                    Object.Destroy(probe.gameObject);
                    var note = UIKit.Place(UIKit.Node("Mot " + nm, tutoLayer), r.Value.xMax + 88, Mathf.Clamp(r.Value.center.y - nh / 2, 10, SH - nh - 10), nw, nh);
                    note.localEulerAngles = new Vector3(0, 0, nm == "Oust" ? 1f : -1f);
                    UIKit.Stretch(UIKit.Rect(note, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 3, 5, -3, -5);
                    UIKit.Stretch(UIKit.Rect(note, "Papier", LetterPaper).rectTransform);
                    UIKit.LabelAt(note, mot, Hand, 24, LetterInk, 14, 10, nw - 28, nh - 20, TextAnchor.MiddleLeft).raycastTarget = false;
                }

            // la petite lettre, près de l'élément, sans le couvrir ni sortir de l'écran
            float lw = TutoLetterW;
            var body = UIKit.LabelAt(tutoLayer, TutoText(k), Hand, 27, LetterInk, 0, 0, lw - 40, 400, TextAnchor.UpperLeft);
            float th = UIKit.FitHeight(body, lw - 40), lh = th + 84;
            Object.Destroy(body.gameObject);
            Rect lr = TutoPlace(holes.Count > 0 ? hole : (Rect?)null, lw, lh);
            var lc = TutoLetterC(k, target, lw, lh); if (lc.HasValue) lr = lc.Value;   // 30 nov. (soir) : à l'écart des billets
            if (k == 14 && Ill && Reglages.DispositionC && target.HasValue)
            {
                // une flèche qui montre le « + » (elle avance et recule)
                var t = target.Value;
                var ar = UIKit.Shape(tutoLayer, "Flèche", t.xMin - 78, t.center.y - 18, 60, 36, new Rect(0, 0, 60, 36));
                ar.Polygon(new[] { new Vector2(60, 18), new Vector2(38, 0), new Vector2(38, 10), new Vector2(0, 10), new Vector2(0, 26), new Vector2(38, 26), new Vector2(38, 36) }, EraTheme.Hex("#A84432"));
                ar.raycastTarget = false;
                ar.gameObject.AddComponent<TutoSway>();
            }
            var letter = UIKit.Place(UIKit.Node("Lettre du tutoriel", tutoLayer), lr.x, lr.y, lw, lh);
            letter.localEulerAngles = new Vector3(0, 0, k % 2 == 0 ? 1.2f : -1.2f);
            if (!Instant) letter.gameObject.AddComponent<TutoAppear>().Init(TutoTextes.AnimDuree * 1.3f, true);   // la lettre se déroule (de haut en bas)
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
        // 30 nov. (soir, disposition C) : où poser la lettre pour ne couvrir ni les billets ni ce qu'on doit cliquer
        Rect? TutoLetterC(int k, Rect? target, float w, float h)
        {
            if (!(Ill && Reglages.DispositionC)) return null;
            switch (k)
            {
                case 3: return new Rect(IlMap.xMax + ilGlisse - w - 24, IlMap.y + 24, w, h);   // sur la carte (voilée, glissée le matin), loin du casier
                case 5: return new Rect(SW - w - 24, SH - h - 110, w, h);           // en bas à droite, un peu plus haut (30 nov. soir, Sophie)
                case 14: return new Rect(SW - w - 24, SH - h - 110, w, h);   // (30 nov. soir, Sophie : au même endroit que la bulle 5)
            }
            return null;
        }

        // Le premier « + » libre du premier trajet posé (bulle 14).
        Rect? TutoFreeSeat()
        {
            var r = s.Routes.FirstOrDefault(x => x.Legs.Count > 0);
            if (r == null) return null;
            var card = r.Legs[0].Card;
            var seats = courSeats.Where(x => x.card == card && x.node != null).ToList();
            foreach (var (c, i, node) in seats)
                if (node.Find("Portrait") == null) return TutoFind(SeatName(card, i));
            return seats.Count > 0 ? TutoFind(SeatName(card, 0)) : null;
        }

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
            // 30 nov. (Gabriel) : « Quitter le jeu » en bas du menu (pas en WebGL : une page ne se quitte pas)
            bool quit = Application.platform != RuntimePlatform.WebGLPlayer;
            float w = howTo ? 820 : 460, h = howTo ? 700 : quit ? 432 : 380;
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
            TutoLink(p, TutoTextes.CommentJouer, 0, y, () => OpenPause(true), w); y += 52;
            if (quit) TutoLink(p, TutoTextes.Quitter, 0, y, QuitGame, w);
        }

        // Quitter : le jeu se ferme ; dans l'éditeur, le mode Play s'arrête.
        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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

    // 30 nov. : l'apparition d'une bulle du tutoriel : un fondu ; pour la lettre, elle se déroule aussi (hauteur de 0 à 1, depuis le haut).
    public class TutoAppear : MonoBehaviour
    {
        float dur, t; bool unroll; CanvasGroup cg; RectTransform rt; Vector2 pivot0, pos0;
        public void Init(float d, bool unrollIt)
        {
            dur = Mathf.Max(0.01f, d); unroll = unrollIt;
            cg = gameObject.GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();   // (pas « ?? » : Unity renvoie un faux null)
            cg.alpha = 0;
            rt = (RectTransform)transform;
            if (unroll) rt.localScale = new Vector3(1, 0.05f, 1);
        }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur), e = 1 - (1 - k) * (1 - k);
            if (cg != null) cg.alpha = e;
            if (unroll) rt.localScale = new Vector3(1, Mathf.Lerp(0.05f, 1f, e), 1);
            if (k >= 1) Destroy(this);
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
