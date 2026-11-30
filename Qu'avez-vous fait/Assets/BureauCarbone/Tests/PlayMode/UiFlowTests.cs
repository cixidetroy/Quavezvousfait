using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BureauCarbone.Tests
{
    // Joue chaque époque par l'interface (clics simulés) : vérifie qu'aucune erreur n'apparaît,
    // et enregistre des captures d'écran si la variable d'environnement BC_SHOTS donne un dossier.
    public class UiFlowTests
    {
        public static string ShotDir => Environment.GetEnvironmentVariable("BC_SHOTS");

        [UnityTest]
        public IEnumerator PlaysEveryEraThroughTheInterface()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            Assert.IsNotNull(v, "l'interface est créée");
            v.Instant = true; // le robot enchaîne les voyageurs dans la même image

            foreach (var era in new[] { "1840", "1960", "2020" })
            {
                v.Choose(era, null);
                yield return null;
                Shot(era + "-0-accueil");
                v.StartGame();
                yield return null;
                if (v.MondayScreen) { SkipMonday(v); yield return null; }   // (29 nov. : plus de lundi au départ)
                var s = v.State;
                Assert.AreEqual(s.OpenDays[0], s.Day, "on ouvre le premier jour ouvert (le mardi)");

                // jours ouverts, soirs, jeudis (1840) et pauses, jusqu'à la fin de l'époque
                int turns = 0, guard = 0;
                bool deckShot = false;
                while (s.Phase != Phase.End && guard++ < 60)
                {
                    if (s.Phase == Phase.Monday) { SkipMonday(v); yield return null; continue; }
                    if (s.Phase == Phase.Day)
                    {
                        Assert.IsTrue(s.IsOpen(s.Day), "le guichet n'ouvre qu'un jour ouvert");
                        PlayDay(v, s);
                        yield return null;
                        turns++;
                        if (turns <= 2) Shot(era + "-" + turns + "-journee");
                        Assert.IsNotNull(v.FindByName("Carnet"), "le carnet est à côté de la tasse");
                        v.EndDay();
                        yield return null;
                        Assert.AreEqual(Phase.Evening, s.Phase, "la règle du soir est appliquée tout de suite");
                        Assert.IsTrue(v.Busy, "puis la nuit sur la carte");
                        yield return ThroughTheNight(v, turns == 1 ? era + "-1-soir" : null);
                        continue;
                    }
                    if (s.Phase == Phase.Deck && !deckShot)
                    {
                        deckShot = true;
                        Shot(era + "-jeudi");
                        // 27 nov. (bloc 6) : l'avant / après d'une amélioration, puis le ticket amélioré
                        if (s.Atelier != null && s.Atelier.Choice == null && DayFlow.StartUpgrade(s).Ok && s.Atelier.ToUpgrade != null
                            && s.Atelier.ToUpgrade.ModChoices.Length > 0)
                        {
                            v.Refresh();
                            yield return null;
                            Shot(era + "-jeudi-ameliorer");
                            DayFlow.ApplyUpgrade(s, s.Atelier.ToUpgrade.ModChoices[0]);
                            v.Refresh();
                            yield return null;
                            Shot(era + "-jeudi-ameliore");
                        }
                    }
                    v.GoToBed();
                    yield return ThroughTheNight(v, null);
                    yield return null;
                }
                Assert.AreEqual(Phase.End, s.Phase);
                Assert.AreEqual(s.Turns, turns, "tous les jours ouverts joués");
                Assert.AreEqual(0, s.Waiting.Count, "fin : plus personne n'attend");
                Assert.AreEqual(0, s.Trips.Count, "fin : tous les trajets sont arrivés");
                yield return null;
                Shot(era + "-9-fin");
                // le carnet : une ligne par arrivée (Demande · Réponse · Argent)
                Assert.Greater(s.Carnet.Count, 0, "des arrivées dans le carnet");
                Assert.IsTrue(s.Carnet.All(e => e.Shown), "chaque arrivée a envoyé son papier au carnet");
                v.OpenCarnet();
                yield return null;
                Shot(era + "-carnet");
                v.Escape();
                yield return null;
            }
        }

        // 1960 (26 nov.) : les visuels du monde joué (carte, vitre, comptoir, objets du guichet), dans chacun des 3 mondes.
        [UnityTest]
        public IEnumerator Visuals1960InEachWorld()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            foreach (var (world, name) in new[] { ("pollution", "essor"), ("etranger", "ouverture"), ("sinon", "enracinement") })
            {
                v.Choose("1960", null, world);
                v.StartGame();
                SkipMonday(v);   // 28 nov. (soir) : le lundi des achats
                yield return null;
                var s = v.State;
                Assert.AreEqual(name, s.Monde.nom.ToLowerInvariant());
                // 30 nov. : 1960 a l'écran illustré de 1840 (règles et interface de 1840 à toutes les époques)
                Assert.IsFalse(v.LetterOpen, "comme en 1840 : pas de lettre qui s'ouvre seule le matin");
                Shot("1960-" + name + "-1-matin");
                if (s.Composing) { DayFlow.AutoCompose(s); v.Refresh(); }
                for (int f = 0; f < 5; f++) yield return null;
                Assert.IsNotNull(v.FindByName("Semainier"), name + " : le semainier");
                // 30 nov. (Gabriel, « la cour ») : la vitrine n'est plus à l'écran (Sophie : sa place est « à voir »)
                if (!Reglages.Cour)
                {
                    Assert.IsNotNull(v.FindByName("Vue"), name + " : la vue, dans la vitrine");
                    Assert.IsNotNull(v.FindByName("Cadre de la fenêtre"), name + " : la vitrine");
                }
                Assert.IsTrue(s.Waiting.Count == 0 || v.FindByName("Bordereau de " + s.Waiting[0].Who) != null, name + " : les bordereaux");
                Shot("1960-" + name + "-2-guichet");
                PlayDay(v, s);
                yield return null;
                Shot("1960-" + name + "-3-trajets");
                v.EndDay();
                yield return ThroughTheNight(v, null);
                yield return null;
                Shot("1960-" + name + "-4-lendemain");
                v.OpenCarnet();
                yield return null;
                Shot("1960-" + name + "-5-registre");
                v.Escape();
                yield return null;
            }
        }

        // 28 nov. : l'écran illustré de 1840 tourne même quand des images manquent (une forme de remplacement à leur place) ;
        // de la journée à la nuit ; captures « illustre-* » avec les images disponibles.
        // écran final : le survol et le clic d'un bordereau, un trajet derrière Bruxelles, la fin de la semaine.
        [UnityTest]
        public IEnumerator IllustratedScreenPlaysWithMissingImages()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            SkipMonday(v);   // 28 nov. (soir) : le lundi des achats
            yield return null;
            var s = v.State;
            Assume.That(s.Era.Illustre, "1840 est en style « illustre » (réglage style1840)");
            Assert.IsNull(MelissaArt.Illustre("cartes/une_image_qui_n_existe_pas"), "une image absente : rien, sans erreur");
            // chaque image a son dessin à l'écran, ou sa forme de remplacement si elle manque
            foreach (var (path, node) in new[] { ("interface/comptoir/comptoir", "Comptoir"), ("interface/titre", "Titre"),
                ("interface/comptoir/mur_hall", "Mur du hall"), ("interface/deco/montre", "Montre") })
                if (node == "Titre" && Reglages.Cour) Assert.IsNull(v.FindByName("Titre"), "30 nov. (soir, la cour) : plus de nom du jeu en haut à gauche");
                else Assert.IsNotNull(v.FindByName(MelissaArt.Illustre(path) == null ? node + " (à venir)" : node), node + " : dessin ou remplacement");
            // écran final (28 nov.) : plus de lettres le matin ; la pioche, le semainier, la fenêtre ; plus de défausse ni de caisse
            Assert.IsFalse(v.LetterOpen, "pas de lettre qui s'ouvre seule le matin");
            Assert.IsNotNull(v.FindByName("Semainier"), "le semainier");
            // (30 nov. soir, disposition C : le matin, le casier passe à la place de la pioche)
            if (!(Reglages.DispositionC && v.ComposingHand)) Assert.IsNotNull(v.FindByName("Pastille du nombre"), "la pioche et son nombre");
            if (!Reglages.Cour) Assert.IsNotNull(v.FindByName("Vitres"), "la vue, dans la fenêtre");   // (la cour : la carte couvre la fenêtre)
            Assert.IsTrue(v.FindByName("Fin de la journée") != null || v.FindByName("Ouvrir le guichet") != null, "le bouton du bout du comptoir (« Ouvrir le guichet » le matin, 30 nov.)");
            Assert.IsNull(v.FindByName("Défausse"), "la défausse n'est plus affichée");
            Shot("illustre-1-journee");

            // un clic sur le bordereau : le voyageur est choisi et sa lettre s'ouvre ; refermée, l'enveloppe pâlit
            var t0 = s.Waiting.First();
            Assert.IsNotNull(v.FindByName("Bordereau de " + t0.Who)?.Find("Enveloppe"), "l'enveloppe est sur le bordereau");
            v.ClickPerson(t0);
            yield return null;
            Assert.IsTrue(v.LetterOpen, "un clic sur le bordereau ouvre la lettre");
            Assert.IsNotNull(v.FindByName("Lettre de " + t0.Who));
            Shot("illustre-3-lettre");
            v.Escape();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsFalse(v.LetterOpen, "un clic ailleurs la referme");
            var env = v.FindByName("Bordereau de " + t0.Who)?.Find("Enveloppe");
            Assert.IsNotNull(env);
            Assert.Less(env.GetComponent<CanvasGroup>().alpha, 1f, "la lettre lue : l'enveloppe pâlit");

            // un trajet posé qui passe derrière Bruxelles : le rail Anvers–Bruxelles
            var rail = s.Era.Troncon("bru-anv-t");
            Assert.AreEqual("bru", rail.derriere, "le rail d'Anvers passe derrière le monument de Bruxelles");
            var train = DayFlow.MakeCard(s, "train");
            if (train != null)
            {
                s.Deck.Add(train); s.Hand.Add(train);
                s.Money += 20;
                RouteBuilder.Place(s, train, rail);
                v.Refresh();
                for (int i = 0; i < 5; i++) yield return null;
                Shot("illustre-4-derriere-bruxelles");
            }

            PlayDay(v, s);
            yield return null;
            v.EndDay();
            yield return ThroughTheNight(v, null);
            yield return null;
            Shot("illustre-5-lendemain");
            Assert.AreEqual(Phase.Day, s.Phase, "le lendemain matin");

            // jusqu'au jeudi soir : l'écran de fin de semaine, avant l'atelier
            for (int guard = 0; s.Phase == Phase.Day && guard < 10; guard++)
            {
                PlayDay(v, s);
                v.EndDay();
                yield return ThroughTheNight(v, null);
                yield return null;
            }
            Assert.AreEqual(Phase.Deck, s.Phase, "la fin de la semaine");
            v.Refresh();
            yield return null;
            Assert.IsNotNull(v.FindByName("Fin de la semaine"), "l'écran de fin de semaine s'ouvre avant l'atelier");
            Assert.IsNotNull(v.FindByName("Fiche 1"), "29 nov. : les propositions du vendredi sur la page de fin de semaine");
            Shot("illustre-6-fin-de-semaine");
        }

        // 28 nov. (« choisir sa main ») : le matin, guichet fermé, le casier à billets et la main à composer ; 3 Suie = 3 cartes au
        // hasard ; une lettre se lit pendant le choix ; « Ouvrir le guichet » fait venir les voyageurs.
        // Captures : main-1-casier, main-2-lettre, main-3-guichet-ouvert.
        [UnityTest]
        public IEnumerator ChoosingTheHandInTheMorning()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            SkipMonday(v);   // 28 nov. (soir) : le lundi des achats
            yield return null;
            var s = v.State;
            Assume.That(s.Era.Illustre && s.ChosenHand, "1840 illustré, main choisie");
            Assert.IsTrue(v.ComposingHand, "le premier matin : on compose sa main");
            Assert.IsNotNull(v.FindByName("Casier à billets"));
            Assert.IsNotNull(v.FindByName("Guichet fermé"));

            // 3 Suie : le lendemain, 3 cartes tirées au hasard
            DayFlow.FillHand(s);   // (rien n'est posé : pas de fumée en plus)
            v.OpenCounterButton();
            Assert.IsFalse(s.Composing);
            for (int i = 0; i < 2; i++) s.Gain(s.MakeSuie());   // 29 nov. : 2 (la main est de 4)
            v.EndDay();
            yield return ThroughTheNight(v, null);
            for (int i = 0; i < 5 && s.Phase != Phase.Day; i++) { v.GoToBed(); yield return ThroughTheNight(v, null); }
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.IsTrue(v.ComposingHand);
            Assert.AreEqual(2, s.AtRandom.Count, "1 Suie = 1 carte au hasard");
            Assert.IsTrue(s.Hand.All(c => c.Playable), "pas de carte Suie dans la main");
            foreach (var t in s.Waiting)
                Assert.IsNull(v.FindByName("Portrait de " + t.Who), "guichet fermé : pas de portraits");
            Assert.IsNotNull(v.FindByName("Bordereau de " + s.Waiting[0].Who), "les bordereaux sont sur le comptoir");
            if (Reglages.PlacesLibres || Reglages.DispositionC) Assert.IsNotNull(v.FindByName("Place libre"), "les places à choisir, en pointillé");
            else Assert.IsNull(v.FindByName("Place libre"), "30 nov. (soir) : plus de cases « place libre »");

            s.Money = 50;   // 30 nov. : les tickets se paient à l'ouverture du guichet ; la caisse doit pouvoir les payer
            // un clic sur une case : le ticket rejoint la main ; un clic sur lui le repose
            var pick = s.Available.First(c => c.Kind == CardKind.Transport);
            v.PickTicket(pick);
            Assert.IsTrue(s.Hand.Contains(pick));
            v.PutTicketBack(pick);
            Assert.IsFalse(s.Hand.Contains(pick));
            v.PutTicketBack(s.AtRandom.First());
            Assert.AreEqual(2, s.AtRandom.Count(c => s.Hand.Contains(c)), "une carte au hasard ne se repose pas");
            v.PickTicket(pick);
            // 29 nov. (soir, Sophie) : avec une main incomplète, on pourrait déjà ouvrir le guichet (pas fait ici)
            for (int i = 0; i < 20; i++) yield return null;
            Shot("main-1-casier");

            // la lettre se lit pendant le choix
            var t0 = s.Waiting.First();
            v.ClickPerson(t0);
            yield return null;
            Assert.IsTrue(v.LetterOpen, "un clic sur le bordereau ouvre la lettre");
            for (int i = 0; i < 10; i++) yield return null;
            Shot("main-2-lettre");
            v.Escape();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsFalse(v.LetterOpen);
            Assert.IsTrue(v.ComposingHand, "on choisit toujours");

            // la main complète : « Ouvrir le guichet »
            v.PickTicket(s.Available.First());
            Assert.AreEqual(s.HandTarget, s.Hand.Count);
            v.OpenCounterButton();
            Assert.IsFalse(v.ComposingHand, "le guichet est ouvert");
            Assert.IsFalse(s.Composing);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.IsNull(v.FindByName("Casier à billets"), "le casier laisse la place à la fenêtre et aux pancartes");
            Assert.IsNotNull(v.FindByName("Portrait de " + t0.Who), "les voyageurs sont arrivés");
            Shot("main-3-guichet-ouvert");
        }

        // Triche F8 / Maj+F8 : passer d'une époque à l'autre ; le sort des familles décide de leur variante.
        [UnityTest]
        public IEnumerator CheatCodeChangesEra()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Choose("1840", "Le bureau");
            v.StartGame();
            SkipMonday(v);   // 28 nov. (soir) : le lundi des achats
            yield return null;
            v.State.Fates["vdb"] = new Fate { Ok = true };
            v.State.Fates["mar"] = new Fate { Ok = false };
            v.CheatEra(1);
            yield return null;
            Assert.AreEqual("1960", v.State.Era.id);
            Assert.AreEqual(2, v.State.Day, "mardi 8 mars 1960");
            Assert.AreEqual("ok", v.State.Variants["vdb"], "Marie à l'heure en 1840 : Mary « ok » en 1960");
            Assert.AreEqual("ko", v.State.Variants["mar"]);
            StringAssert.Contains("1840", v.State.DeckName, "26 nov. : F8 fait le vrai passage, le deck de 1840 transformé");
            Assert.IsNotNull(v.State.Monde, "un des 3 mondes");
            Shot("triche-1960");
            v.CheatEra(1);
            yield return null;
            Assert.AreEqual("2020", v.State.Era.id);
            Shot("triche-2020");
            v.CheatEra(1);
            yield return null;
            Assert.AreEqual("1840", v.State.Era.id, "après 2020, retour à 1840");
            v.CheatEra(-1);
            yield return null;
            Assert.AreEqual("2020", v.State.Era.id, "Maj+F8 : époque précédente");
        }

        // Comme un joueur : pour chaque voyageur, une carte posée au clic sur un tronçon depuis Bruxelles, puis le voyageur au clic sur le trajet.
        static void PlayDay(GameView v, GameState s)
        {
            // main choisie (28 nov.) : le matin, guichet fermé, on compose sa main puis on ouvre le guichet
            if (v.ComposingHand) { DayFlow.FillHand(s); v.OpenCounterButton(); }
            if (s.Composing) { DayFlow.AutoCompose(s); v.Refresh(); }
            // refonte de 1840 (comptoir entier) : on lit les lettres de tous les voyageurs du jour, l'une après l'autre
            for (int i = 0; v.LetterOpen && i < 30; i++) v.Escape();
            Assert.IsFalse(v.LetterOpen, "toutes les lettres sont lues");
            foreach (var t in s.Waiting.ToList())
            {
                var route = s.Routes.FirstOrDefault(r => RouteBuilder.Serves(r, t) && RouteBuilder.CheckPax(s, t, r).Ok);
                if (route == null)
                {
                    foreach (var e in s.Era.troncons.Where(x => x.Touche("bru") && x.Autre("bru") == t.Ville))
                    {
                        var card = s.Hand.FirstOrDefault(c => RouteBuilder.Check(s, c, e).Ok);
                        if (card == null) continue;
                        v.ClickCard(card);
                        // 23 nov. : on pose le ticket sur la ville d'arrivée
                        v.ClickMapAt(MapView.City(s.Era, t.Ville));
                        route = s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Edge == e));
                        break;
                    }
                }
                if (route == null)
                {
                    v.ClickPerson(t);
                    for (int i = 0; v.LetterOpen && i < 5; i++) v.Escape();
                    v.ClickBench();
                    continue;
                }
                var leg = route.Legs[0];
                v.ClickPerson(t);
                for (int i = 0; v.LetterOpen && i < 5; i++) v.Escape();   // 1840 illustré : le clic a ouvert sa lettre
                v.ClickMapAt(MapView.Along(MapView.EdgePts(s.Era, leg.Edge), 0.6f));
            }
        }

        // 28 nov. (soir) : la partie (et chaque semaine) commence par le lundi des achats : on ouvre la semaine sans rien acheter.
        public static void SkipMonday(GameView v) { if (v.MondayScreen) v.OpenWeekButton(); }

        // Une capture en 1920 x 1080 et en 1280 x 720.
        static void Shots(string name) { Shot(name + "-1920", 1920, 1080); Shot(name + "-1280", 1280, 720); }

        // 29 nov. (lisibilité de l'écran de 1840) : le casier sans la ligne « au hasard · choisis » ; une fiche cliquée le
        // 30 nov. (Gabriel) : le tiroir des billets. Rangé, il ne reste qu'une lisière de chaque ticket au bord droit ; forcé
        // ouvert, les tickets sortent l'un après l'autre sur leur ressort. Captures : tiroir-1-range, tiroir-2-sort, tiroir-3-ouvert.
        [UnityTest]
        public IEnumerator TicketDrawerSlides()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            SkipMonday(v);
            yield return null;
            var s = v.State;
            Assume.That(s.Era.Illustre && Reglages.Tiroir, "1840 illustré, tiroir des billets");
            if (v.ComposingHand)
            {
                // le matin : le casier à gauche, la main (ouverte) à droite
                foreach (var c in s.Available.Where(c => c.Kind == CardKind.Transport).Take(2).ToList()) v.PickTicket(c);
                yield return null;
                // 30 nov. (soir) : le casier rangé contre le bord gauche (on voit la carte), puis sorti
                v.ForceCasier(false);
                yield return null; yield return null;
                Assert.IsFalse(v.CasierOuvert);
                Shot("cour-0-matin");
                v.ForceCasier(true);
                yield return null; yield return null;
                Assert.IsTrue(v.CasierOuvert);
                Shot("cour-0-matin-casier");
                v.ForceCasier(null);
                DayFlow.FillHand(s); v.OpenCounterButton();
            }
            for (int i = 0; v.LetterOpen && i < 30; i++) v.Escape();
            v.Refresh();
            v.Instant = false;   // le ressort joue pour de vrai
            v.ForceTiroir(false);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsNotNull(v.FindByName("Rail 1"), "chaque ticket est dans son rail");
            Assert.IsFalse(v.TiroirOuvert);
            Shot("tiroir-1-range");
            v.ForceTiroir(true);
            yield return new WaitForSecondsRealtime(0.14f);
            Shot("tiroir-2-sort");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue(v.TiroirOuvert);
            Shot("tiroir-3-ouvert");
            v.ForceTiroir(false);
            // 30 nov. (disposition « la cour ») : un ticket posé vers la ville d'un voyageur ; son véhicule est dans la cour
            if (Reglages.Cour)
            {
                v.Instant = true;
                foreach (var t in s.Waiting.ToList())
                {
                    var e = s.Era.troncons.FirstOrDefault(x => x.Touche("bru") && x.Autre("bru") == t.Ville && s.Hand.Any(c => RouteBuilder.Check(s, c, x).Ok));
                    if (e == null) continue;
                    v.ClickCard(s.Hand.First(c => RouteBuilder.Check(s, c, e).Ok));
                    v.ClickMapAt(MapView.City(s.Era, t.Ville));
                    var route = s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Edge == e));
                    if (route != null)
                    {
                        v.ClickPerson(t);
                        for (int i = 0; v.LetterOpen && i < 5; i++) v.Escape();
                        v.ClickSeat(route, null);   // 30 nov. (soir) : il monte : son visage dans sa place de la cour
                    }
                    break;
                }
                v.Refresh();
                v.Instant = false;
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.IsNotNull(v.FindByName("Panneau de la cour"), "la cour, à droite de la carte");
                Shot("cour-1-vehicule");
            }
            v.ForceTiroir(null);
        }

        // matin : l'étiquette « arrive … » sur les tickets, un fanion par demande (rouge pour la fiche choisie) ; un ticket
        // imposé par la Suie (grand nuage) à côté d'un ticket qui fume (petits nuages) ; un ticket amélioré (macaron et frais).
        // Captures : lisible-1-matin, lisible-2-fiche, lisible-3-suie-et-fumee, lisible-4-ameliore, lisible-5-mots (survol).
        [UnityTest]
        public IEnumerator ReadableTicketsAndFlags()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            SkipMonday(v);
            yield return null;
            var s = v.State;
            Assume.That(s.Era.Illustre && s.ChosenHand, "1840 illustré, main choisie");
            Assert.IsTrue(v.ComposingHand);
            var casier = v.FindByName("Casier à billets");
            Assert.IsNotNull(casier);
            Assert.IsNull(casier.Find("Compte"), "plus de ligne « au hasard · choisis »");
            // la main : deux tickets choisis
            foreach (var c in s.Available.Where(c => c.Kind == CardKind.Transport).Take(2).ToList()) v.PickTicket(c);
            yield return null;
            int flags = s.Waiting.GroupBy(t => t.Delai).Sum(g => Math.Min(3, g.Count()));
            // (une date limite hors des jours affichés du semainier n'a pas de fanion : les cas sont tirés au hasard)
            Assert.That(CountNamed(v, Reglages.VisagesSemainier ? "Visages du jour " : "Fanion "), Is.InRange(1, flags), "un fanion par demande (si son jour est affiché), dès le matin");
            Assert.AreEqual(0, CountNamed(v, "Arrivée pour le voyageur"), "pas d'étiquette sans fiche choisie");
            Shots("lisible-1-matin");

            // une fiche cliquée (la plus proche de Bruxelles, pour qu'un ticket y arrive seul)
            var near = s.Waiting.OrderBy(t => s.Era.troncons.Any(e => (e.a == "bru" && e.b == t.Ville) || (e.b == "bru" && e.a == t.Ville)) ? 0 : 1).First();
            v.ClickPerson(near);
            v.CloseTheLetter();
            v.Refresh();
            yield return null;
            // 29 nov. (soir) : un fanion par jour ; celui du jour de la fiche choisie est rouge (s'il est dans le semainier)
            if (v.FindByName((Reglages.VisagesSemainier ? "Visages du jour " : "Fanion du jour ") + near.Delai) != null || v.FindByName((Reglages.VisagesSemainier ? "Visages du jour " : "Fanion du jour ") + near.Delai + " (choisi)") != null)
                Assert.IsNotNull(v.FindByName((Reglages.VisagesSemainier ? "Visages du jour " : "Fanion du jour ") + near.Delai + " (choisi)"), "le fanion de la fiche choisie est rouge");
            Shots("lisible-2-fiche");

            // un ticket imposé par la Suie et un ticket qui fume, côte à côte ; un ticket amélioré
            var imposed = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(imposed); s.Hand.Add(imposed); s.AtRandom.Add(imposed);
            var smoky = DayFlow.MakeCard(s, "train");
            if (smoky != null) { s.Deck.Add(smoky); s.Hand.Add(smoky); }
            v.Refresh();
            yield return null;
            Assert.IsNotNull(v.FindByName("Imposé par la Suie"), "le grand nuage sur le ticket imposé");
            if (smoky != null) Assert.IsNotNull(v.FindByName("Picto fumée") ?? v.FindByName("Fumée"), "la case fumée du talon (30 nov.)");
            Shots("lisible-3-suie-et-fumee");

            var better = DayFlow.MakeCard(s, "diligence");
            better.Mods.Add(Mod.Cout);
            s.Deck.Add(better); s.Hand.Remove(imposed); s.AtRandom.Remove(imposed); s.Hand.Add(better);
            v.Refresh();
            yield return null;
            Assert.IsNotNull(v.FindByName("Frais " + better.Cost + " F"), "la pastille des frais, au prix amélioré");
            Shots("lisible-4-ameliore");

            // le ticket en mots, au survol (montré à la main pour la capture)
            var words = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(r => r.name == "Mots du ticket" && r.parent != null && r.parent.name == "Carte " + better.Name
                    && r.GetComponentInChildren<UnityEngine.UI.Text>(true).text.StartsWith(better.Name));
            // 29 nov. (soir, « alléger ») : plus de bulle au survol d'un billet (Reglages.BulleBillet)
            if (!Reglages.BulleBillet) { Assert.IsNull(words, "plus de bulle au survol d'un billet"); yield break; }
            Assert.IsNotNull(words, "l'étiquette en mots");
            StringAssert.Contains("F de frais", words.GetComponentInChildren<UnityEngine.UI.Text>(true).text);
            words.gameObject.SetActive(true);
            Shots("lisible-5-mots");
        }

        static int CountNamed(GameView v, string prefix) =>
            UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Count(r => r.name.StartsWith(prefix) && r.gameObject.activeInHierarchy);

        // 28 nov. (soir) : l'écran du lundi, l'écran du vendredi, le bureau avec 3 objets posés, un ticket amélioré dans le casier.
        [UnityTest]
        public IEnumerator MondayAndFridayShops()
        {
            yield return null;
            var ctl = UnityEngine.Object.FindFirstObjectByType<GameController>();
            if (ctl == null) ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            yield return null;
            var s = v.State;
            // 29 nov. : pas d'achats le premier lundi ; 0 F au départ, la main de 4
            Assert.IsFalse(v.MondayScreen, "la partie commence au premier matin");
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.AreEqual(4, s.HandSize);

            // 29 nov. : trois véhicules sur la carte, dont un qui va vers la gauche (Bruxelles → Lille), et des passagers embarqués
            if (v.ComposingHand) { DayFlow.FillHand(s); v.OpenCounterButton(); }
            for (int i = 0; v.LetterOpen && i < 30; i++) v.Escape();
            s.Money = 60;
            foreach (var (key, edge) in new[] { ("cavalier", "bru-lil-r"), ("diligence", "bru-lie-r"), ("messager", "bru-anv-r") })
            {
                var c = s.Deck.FirstOrDefault(x => x.T?.cle == key && !s.CardUsed(x)) ?? DayFlow.MakeCard(s, key);
                if (!s.Deck.Contains(c)) s.Deck.Add(c);
                if (!s.Hand.Contains(c)) s.AddToHand(c);
                Assert.IsTrue(RouteBuilder.Place(s, c, s.Era.Troncon(edge)).Ok, key + " sur " + edge);
            }
            v.Refresh();
            for (int i = 0; i < 30; i++) yield return null;
            Shot("vehicules-1-poses");
            v.BoardAllButton();
            foreach (var r in s.Routes.Where(r => r.Pax.Count == 0).ToList())
            {
                var t = s.Waiting.FirstOrDefault(x => RouteBuilder.CheckPax(s, x, r).Ok);
                if (t != null) RouteBuilder.Board(s, t, r);
            }
            v.Refresh();
            for (int i = 0; i < 30; i++) yield return null;
            Shot("vehicules-2-passagers");
            v.EndDay();
            yield return ThroughTheNight(v, null);
            for (int i = 0; i < 30; i++) yield return null;
            Shot("vehicules-3-en-route");

            // jusqu'au vendredi : les propositions sur la page de fin de semaine
            for (int guard = 0; s.Phase != Phase.Deck && guard < 10; guard++)
            {
                if (s.Phase == Phase.Day) { if (v.ComposingHand) { DayFlow.FillHand(s); v.OpenCounterButton(); } v.EndDay(); yield return ThroughTheNight(v, null); }
                else { v.GoToBed(); yield return ThroughTheNight(v, null); }
                yield return null;
            }
            Assert.AreEqual(Phase.Deck, s.Phase);
            s.Money = 40;
            v.Refresh();
            yield return null;
            Assert.IsNotNull(v.FindByName("Fin de la semaine"), "l'atelier est sur la page de fin de semaine");
            Assert.IsNotNull(v.FindByName("Fiche 1"));
            Shot("vendredi-1-page");
            var up = s.Proposals.First(p => p.Kind == Proposal.Amelioration);
            Assert.AreEqual(12, up.Price);
            Assert.IsTrue(Boutique.Buy(s, up).Ok);
            v.Refresh();
            yield return null;
            Assert.IsNotNull(v.FindByName("Choisir le ticket"), "le joueur choisit le ticket à améliorer");
            Shot("vendredi-2-choisir-le-ticket");
            var cav = s.Deck.First(c => c.T?.cle == "cavalier" && c.Mods.Count == 0);
            Assert.IsTrue(Boutique.Improve(s, cav).Ok);
            v.Refresh();
            yield return null;
            Shot("vendredi-3-ameliore");

            // le lundi de la semaine 2 : son écran
            v.GoToBed();
            yield return ThroughTheNight(v, null);
            yield return null;
            Assert.IsTrue(v.MondayScreen, "le lundi de la semaine 2");
            Assert.IsNotNull(v.FindByName("Le lundi"));
            s.Money = 60;
            v.Refresh();
            yield return null;
            Shot("lundi-1-ecran");
            var line = s.Proposals.First(p => p.Kind == Proposal.Ligne);
            Assert.AreEqual("bru-lie-t", line.Edge.cle, "semaine 2 : Bruxelles–Liège en train");
            Assert.IsTrue(Boutique.Buy(s, line).Ok);
            foreach (var k in new[] { Objet.Harnais, Objet.Carnet, Objet.Fougere }) if (!s.HasObject(k)) s.Objects.Add(k);
            v.Refresh();
            yield return null;
            Shot("lundi-2-achats");
            v.OpenWeekButton();
            for (int i = 0; i < 30; i++) yield return null;
            // le casier : le ticket amélioré dans sa propre case, avec son macaron
            Assert.IsTrue(v.ComposingHand, "le matin, le casier");
            Assert.IsNotNull(v.FindByName("Macaron " + up.Up.nom), "le macaron sur le ticket du casier");
            Shot("vendredi-4-casier-ticket-ameliore");
            DayFlow.FillHand(s); v.OpenCounterButton();
            for (int i = 0; v.LetterOpen && i < 30; i++) v.Escape();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsNotNull(v.FindByName("Étagère des objets") ?? v.FindByName("Étagère"), "les objets sont posés sur le bureau (disposition C : sur les étagères de gauche)");
            Shot("lundi-3-bureau-trois-objets");
        }

        // La nuit (23 nov.) : on referme le carnet qui s'ouvre la première fois, on passe le billet du soir,
        // et en 1960 et 2020 on va au lit depuis le comptoir. La capture « shot » est prise au premier de ces écrans.
        static IEnumerator ThroughTheNight(GameView v, string shot)
        {
            for (int guard = 0; v.Busy && guard < 20000; guard++)
            {
                if (v.ModalOpen) { if (shot != null) { Shot(shot + "-carnet"); } v.Escape(); }
                if (v.ChoiceShown) { if (shot != null) { Shot(shot); shot = null; } v.PassEvening(); }
                if (v.WaitingForBed) { if (shot != null) { Shot(shot); shot = null; } v.GoToBed(); }
                yield return null;
            }
            Assert.IsFalse(v.Busy, "la nuit se termine");
        }

        // Rend le canevas dans une texture (en mode batch, il n'y a pas d'écran).
        public static void Shot(string name, int w = 1280, int h = 720)
        {
            var dir = ShotDir;
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            var canvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c => c.isRootCanvas);
            var rt = new RenderTexture(w, h, 24);
            var camGo = new GameObject("Capture");
            var cam = camGo.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            UnityEngine.Object.DestroyImmediate(camGo);
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
        }
    }
}
