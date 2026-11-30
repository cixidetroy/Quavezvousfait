using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace BureauCarbone.Tests
{
    // Glisser-déposer avec une vraie souris (simulée par Input System) : les événements passent
    // par l'EventSystem et le module d'entrée, comme quand on joue.
    public class MouseDragTests : InputTestFixture
    {
        Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        IEnumerator Drag(Vector2 from, Vector2 to, string shotName = null)
        {
            currentTime += 1;
            Move(mouse.position, from);
            yield return null;
            // 30 nov. (soir) : comme Click, la souris simulée perd parfois un déplacement : on s'assure qu'elle est au départ
            for (int i = 0; i < 10 && (mouse.position.ReadValue() - from).sqrMagnitude >= 1; i++) { Move(mouse.position, from); yield return null; }
            Press(mouse.leftButton);
            yield return null;
            for (int i = 1; i <= 12; i++)
            {
                Move(mouse.position, Vector2.Lerp(from, to, i / 12f));
                yield return null;
            }
            yield return null;
            // ... et à l'arrivée, avant de lâcher
            for (int i = 0; i < 10 && (mouse.position.ReadValue() - to).sqrMagnitude >= 1; i++) { Move(mouse.position, to); yield return null; }
            if (shotName != null) UiFlowTests.Shot(shotName);
            Release(mouse.leftButton);
            yield return null;
            yield return null;
        }

        IEnumerator Click(Vector2 at)
        {
            // la souris simulée perd parfois un déplacement : on recommence jusqu'à ce qu'elle soit au bon endroit
            for (int i = 0; i < 10 && (mouse.position.ReadValue() - at).sqrMagnitude >= 1; i++) { currentTime += 1; Move(mouse.position, at); yield return null; yield return null; }
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
            yield return null;
        }

        // 30 nov. (soir, disposition C, Sophie : « il faudrait pouvoir drag and drop dans les + ») : on glisse la fiche d'un
        // voyageur sur le billet posé dans la cour (sur ses « + ») : il monte dans ce véhicule.
        // 30 nov. (soir, disposition C, Sophie : « on peut cliquer dessus ou les glisser ») : un billet du casier glissé jusqu'à la
        // cour entre dans la main.
        [UnityTest]
        public IEnumerator DraggingACasierTicketIntoTheCourTakesIt()
        {
            Assume.That(Reglages.DispositionC, "la disposition C");
            foreach (var c0 in Object.FindObjectsByType<GameController>(FindObjectsSortMode.None)) Object.Destroy(c0.gameObject);
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) Object.Destroy(es.gameObject);
            yield return null;
            var ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            UiFlowTests.SkipMonday(v);
            var s = v.State;
            Assume.That(v.ComposingHand, "le matin : on compose sa main");
            for (int i = 0; i < 6; i++) yield return null;
            var card = s.Available.First(c => c.Kind == CardKind.Transport);
            var cell = v.FindByName("Case " + card.Name);
            Assert.IsNotNull(cell, "la case du casier");
            int before = s.Hand.Count;
            var cour = v.FindByName("Sol de la cour");
            Assert.IsNotNull(cour, "la cour");
            yield return Drag(GameView.ScreenCenter(cell), GameView.ScreenCenter(cour), "glisser-billet-casier");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.AreEqual(before + 1, s.Hand.Count, "glissé dans la cour : le billet entre dans la main");
        }

        [UnityTest]
        public IEnumerator DraggingASlipOntoACourTicketBoards()
        {
            Assume.That(Reglages.DispositionC, "la disposition C");
            foreach (var c0 in Object.FindObjectsByType<GameController>(FindObjectsSortMode.None)) Object.Destroy(c0.gameObject);
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) Object.Destroy(es.gameObject);
            yield return null;
            var ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Instant = true;
            v.Choose("1840", null);
            v.StartGame();
            UiFlowTests.SkipMonday(v);
            var s = v.State;
            s.Money = 100;
            DayFlow.FillHand(s); v.OpenCounterButton();
            for (int i = 0; v.LetterOpen && i < 30; i++) v.Escape();
            // un voyageur au guichet et un billet de la main qui va jusqu'à sa ville, avec assez de places
            Traveler t = null; Card card = null; CardFit fit = null;
            foreach (var p in s.Waiting)
            {
                foreach (var c in s.Hand.Where(c => c.Kind == CardKind.Transport && c.Seats >= p.Places))
                {
                    fit = RouteBuilder.CityFits(s, c).FirstOrDefault(f => f.Target == p.Ville);
                    if (fit != null) { card = c; break; }
                }
                if (card != null) { t = p; break; }
            }
            Assume.That(card != null, "un billet qui va jusqu'à la ville d'un voyageur");
            Assert.IsTrue(RouteBuilder.PlaceFit(s, card, fit).Ok);
            v.Refresh();
            for (int i = 0; i < 10; i++) yield return null;
            var stamp = v.FindByName("Tampon de " + card.Name);
            Assert.IsNotNull(stamp, "le billet posé, dans la cour, avec son tampon");
            var ticket = (RectTransform)stamp.parent;
            var seat = v.FindByName(GameView.SeatName(card, 0));
            var slip = v.FindByName("Bordereau de " + t.Who);
            Assert.IsNotNull(slip, "la fiche du voyageur");
            yield return Drag(GameView.ScreenCenter(slip), GameView.ScreenCenter(seat ?? ticket), "glisser-fiche-sur-place");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(s.Routes.Any(r => r.Pax.Contains(t)), "lâchée sur une place du billet : le voyageur monte");
        }

        [UnityTest]
        public IEnumerator DragCardTravelerAndBenchWithTheMouse()
        {
            // repart d'un jeu neuf, créé après la mise en place de la souris de test
            foreach (var c in Object.FindObjectsByType<GameController>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) Object.Destroy(es.gameObject);
            yield return null;
            var ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Choose("1840", null);
            v.UseStyle1840("melissa");   // 28 nov. : ce test porte sur l'écran d'avant (lettres du matin, banc, caisse)
            v.StartGame();
            UiFlowTests.SkipMonday(v);   // 28 nov. (soir) : le lundi des achats
            yield return null;
            var s = v.State;

            // une diligence en main, pour que le test ne dépende pas de la pioche
            var dil = DayFlow.MakeCard(s, "diligence");
            s.Deck.Add(dil);
            s.Hand.Add(dil);
            s.Money = System.Math.Max(s.Money, 30);   // 29 nov. : la diligence coûte 4 F, on commence à 0 F
            v.Refresh();
            yield return null;

            // Marie (Anvers) : les cas du lundi sont tirés au hasard, on la fait venir si elle n'est pas là
            var marie = s.Waiting.FirstOrDefault(t => t.Cas.id == "D12");
            if (marie == null)
            {
                var c = s.Era.cas.First(x => x.id == "D12");
                marie = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = c.Echeance(s.Day) };
                s.Waiting.Add(marie);
                v.Refresh();
                yield return null;
            }
            // au guichet, quelqu'un qui ne va pas à Anvers : sinon il monterait tout seul à la pose du ticket
            var other = s.Waiting.Where(t => t != marie && t.Ville != "anv")
                .OrderBy(t => { int i = System.Array.IndexOf(new[] { "par", "lie", "lil", "nam" }, t.Ville); return i < 0 ? 9 : i; }).First();   // de préférence une ville sans eau (étape 4 ter)
            // Marie juste derrière lui : la file n'affiche que 3 personnes
            WaitingRoom.Call(s, marie);
            WaitingRoom.Call(s, other);
            v.Refresh();
            yield return null;
            // la lettre du premier voyageur s'ouvre toute seule ; refonte de 1840 (comptoir entier) : refermée, celle du
            // suivant s'ouvre, jusqu'au dernier voyageur du jour
            Assert.IsTrue(v.LetterOpen, "la lettre s'ouvre quand un nouveau voyageur arrive au guichet");
            UiFlowTests.Shot("souris-0-lettre");
            for (int i = 0; i < 3; i++) yield return null;
            // un clic sur le voile (ici sur Londres, loin de la lettre) la replie en enveloppe
            int letters = 0;
            for (; v.LetterOpen && letters < 20; letters++) yield return Click(v.MapToScreen(MapView.City(s.Era, "lon")));
            Assert.IsFalse(v.LetterOpen, "un clic sur le voile replie la lettre");
            Assert.AreEqual(s.Waiting.Count, letters, "une lettre par voyageur du jour");
            for (int i = 0; i < 20; i++) yield return null;
            UiFlowTests.Shot("souris-0b-comptoir");
            for (int i = 0; i < 3; i++) yield return null; // la capture change le canevas pendant une image
            var edge = s.Era.Troncon("bru-anv-r");
            var mid = MapView.Along(MapView.EdgePts(s.Era, edge), 0.6f);

            // 1. la carte, de la main vers le tronçon Bruxelles–Anvers
            var cardUi = v.FindByName("Carte Diligence");
            Assert.IsNotNull(cardUi);
            // 23 nov. : on vise la ville d'arrivée, pas le trait (l'aimant l'accroche à moins de 60 px)
            var anvers = MapView.City(s.Era, "anv") + new Vector2(14, 10);
            yield return Drag(GameView.ScreenCenter(cardUi), v.MapToScreen(anvers), "souris-1-carte");
            Assert.AreEqual(1, s.Routes.Count, "la carte est posée");
            Assert.AreEqual(edge, s.Routes[0].Legs[0].Edge, "sur le tronçon visé");
            Assert.AreEqual(dil.T.type, "road");
            Assert.IsFalse(s.Routes[0].Pax.Contains(other), "le trajet ne passe pas par sa ville : il reste au guichet");

            // 2. Marie, de la salle d'attente vers le trajet
            yield return Drag(GameView.ScreenCenter(v.FindByName("Bordereau de " + marie.Who)), v.MapToScreen(mid), "souris-2-voyageur");
            Assert.IsTrue(s.Routes[0].Pax.Contains(marie), "Marie est montée");
            Assert.IsFalse(s.Waiting.Contains(marie));

            // 2 bis. (24 nov.) un clic sur son médaillon ne la fait pas descendre ; on le glisse jusqu'au comptoir
            for (int i = 0; i < 3; i++) yield return null;
            var med = v.FindByName("Médaillon de " + marie.Who);
            Assert.IsNotNull(med, "son médaillon est accroché au véhicule du trajet");
            yield return Click(GameView.ScreenCenter(med));
            Assert.IsTrue(s.Routes[0].Pax.Contains(marie), "un simple clic ne la fait pas descendre");
            yield return Drag(GameView.ScreenCenter(v.FindByName("Médaillon de " + marie.Who)), GameView.ScreenCenter(v.FindByName("Bordereau de " + other.Who)), "souris-2b-medaillon");
            Assert.IsFalse(s.Routes[0].Pax.Contains(marie), "glissée jusqu'au comptoir, elle descend");
            Assert.IsTrue(s.Waiting.Contains(marie));

            // 3. l'autre voyageur, au guichet, va sur le banc avec le bouton « Revenez demain » (le X)
            v.Refresh();
            yield return null;
            yield return Click(GameView.ScreenCenter(v.FindByName("Revenez demain")));
            UiFlowTests.Shot("souris-3-banc");
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsTrue(other.OnBench, other.Who + " est sur le banc");

            // 4. une carte lâchée hors de la carte ne fait rien
            var tele = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(tele); s.Hand.Add(tele);
            v.Refresh();
            yield return null;
            yield return Drag(GameView.ScreenCenter(v.FindByName("Carte Cavalier")), GameView.ScreenCenter(v.FindByName("Caisse")));
            Assert.AreEqual(1, s.Routes.Count);
            Assert.AreEqual(1, s.Routes[0].Legs.Count);
            UiFlowTests.Shot("souris-4-fin");
            for (int i = 0; i < 3; i++) yield return null; // la capture change le canevas pendant une image

            // 4 bis. (27 nov., le voyageur d'abord) Marie est la voyageuse choisie : le cavalier peut l'emmener, son ticket
            // le dit, et un seul clic le pose jusqu'à sa ville et la fait monter
            WaitingRoom.Call(s, marie);
            v.Refresh();
            yield return null;
            Assume.That(RouteBuilder.OfferFor(s, tele, marie).Ok);
            // 29 nov. : en 1840 illustré, l'étiquette dit seulement le jour d'arrivée (« arrive mardi ») ; ailleurs, la note
            var card = v.FindByName("Carte Cavalier");
            var note = card?.Find("Arrivée pour le voyageur") ?? card?.Find("Note pour le voyageur");
            Assert.IsNotNull(note, "le ticket dit ce qu'il ferait pour Marie");
            var said = note.GetComponentInChildren<UnityEngine.UI.Text>().text;
            Assert.IsTrue(said.StartsWith("arrive ") || said.Contains(" soir"), said);   // « arrive mardi », ou « Anvers · mardi soir »
            UiFlowTests.Shot("souris-4a-tickets-pour-marie");
            for (int i = 0; i < 3; i++) yield return null;
            // 29 nov. (Sophie : « trop restrictif ») : le clic soulève le ticket même pour la voyageuse choisie ; un clic sur sa
            // ville le pose (il aurait pu aller ailleurs)
            yield return Click(GameView.ScreenCenter(v.FindByName("Carte Cavalier")));
            Assert.AreEqual(1, s.Routes.Count, "le clic soulève le ticket, il ne se pose pas tout seul");
            for (int i = 0; i < 3; i++) yield return null;
            yield return Click(v.MapToScreen(MapView.City(s.Era, marie.Ville)));
            Assert.AreEqual(2, s.Routes.Count, "le cavalier est posé sur la ville de Marie");
            Assert.AreEqual(marie.Ville, s.Routes[1].End, "jusqu'à la ville de Marie");
            // 29 nov. (soir, Sophie) : la voyageuse choisie monte toute seule quand le trajet va jusqu'à sa ville
            Assert.IsTrue(s.Routes[1].Pax.Contains(marie), "Marie, choisie, monte toute seule");
            yield return null;
            var veh = v.FindByName("Véhicule du trajet " + s.Routes[1].Id);
            Assert.IsNotNull(veh, "le véhicule du cavalier est sur la carte");
            yield return Click(GameView.ScreenCenter(veh));
            Assert.IsTrue(s.Routes[1].Pax.Contains(marie), "Marie reste à bord");
            UiFlowTests.Shot("souris-4b-un-clic");
            while (v.Busy) yield return null; // la petite séquence quand la voyageuse monte

            // 4 ter. deux clics (pose libre) : un ticket qui ne peut pas emmener le voyageur choisi se soulève d'un clic,
            // un clic sur une ville (près d'Anvers) le pose
            var voi = DayFlow.MakeCard(s, "voilier");
            s.Deck.Add(voi); s.Hand.Add(voi);
            s.Money += 20;   // les deux cavaliers ont vidé la caisse du test
            // 28 nov. (soir, un ticket par tronçon) : le voilier propose une étape vers toute ville où mène l'eau ; un voyageur
            // pour Paris (pas d'eau) le rend impossible
            var cp = s.Era.cas.First(c => c.ville == "par");
            var dry = new Traveler { Uid = s.NextUid(), Cas = cp, Prime = cp.prime, Arrived = s.Day, Delai = cp.Echeance(s.Day) };
            s.Waiting.Add(dry);
            WaitingRoom.Call(s, dry);
            v.Refresh();
            yield return null;
            for (int i = 0; v.LetterOpen && i < 10; i++) { v.Escape(); yield return null; }   // sa lettre s'est ouverte
            Assert.IsFalse(RouteBuilder.OfferFor(s, voi, dry).Ok, "le voilier ne va pas à Paris");
            yield return Click(GameView.ScreenCenter(v.FindByName("Carte Voilier")));
            Assert.AreEqual(2, s.Routes.Count, "un ticket impossible ne se pose pas tout seul");
            for (int i = 0; i < 3; i++) yield return null;
            Move(mouse.position, v.MapToScreen(MapView.City(s.Era, "anv") + new Vector2(12, -8)));
            for (int i = 0; i < 3; i++) yield return null;
            UiFlowTests.Shot("souris-4c-deux-clics");
            yield return null;
            yield return Click(v.MapToScreen(MapView.City(s.Era, "anv") + new Vector2(12, -8)));
            Assert.AreEqual(3, s.Routes.Count, "le voilier est posé vers Anvers");
            Assert.AreEqual("anv", s.Routes[2].End);
            while (v.Busy) yield return null;

            // 5. la lettre (23 nov.) : déjà lue, elle attend en enveloppe sur le bordereau ; un clic la rouvre, un autre la replie
            other.OnBench = false;
            WaitingRoom.Call(s, other);
            v.Refresh();
            yield return null;
            Assert.IsFalse(v.LetterOpen, "une lettre déjà lue ne se rouvre pas toute seule");
            var env = v.FindByName("Bordereau de " + other.Who)?.Find("Enveloppe") as RectTransform;
            Assert.IsNotNull(env, "l'enveloppe est sur le bordereau");
            yield return Click(GameView.ScreenCenter(env));
            Assert.IsTrue(v.LetterOpen, "un clic sur l'enveloppe rouvre la lettre");
            Assert.IsNotNull(v.FindByName("Lettre de " + other.Who));
            Assert.IsNotNull(v.FindByName("Voile de lecture"), "le voile sépia couvre l'écran pendant la lecture");
            UiFlowTests.Shot("souris-5-lettre");
            yield return null;
            yield return Click(GameView.ScreenCenter(v.FindByName("Caisse")));
            Assert.IsFalse(v.LetterOpen, "un clic sur le voile la replie");

            // 6. la pancarte « Oust » (26 nov.) : le voyageur choisi s'en va, refusé
            for (int i = 0; i < 20; i++) yield return null;
            var chosen = WaitingRoom.Counter(s);
            Assert.IsNotNull(chosen);
            int refused = s.Refused;
            yield return Click(GameView.ScreenCenter(v.FindByName("Oust")));
            Assert.IsFalse(s.Waiting.Contains(chosen), chosen.Who + " est parti");
            Assert.AreEqual(refused + 1, s.Refused);
            Assert.AreEqual(Issue.Refuse, s.Outcomes[chosen.Cas.cle]);
            UiFlowTests.Shot("souris-6-oust");
        }

        // 28 nov. (bloc 4, glisser le véhicule) : le véhicule d'un ticket glissé sur la ville du voyageur choisi donne le même
        // trajet (mêmes tronçons, le voyageur monte) qu'un clic sur ce ticket.
        [UnityTest]
        public IEnumerator DraggingTheVehicleToACityGivesTheSameRouteAsAClick()
        {
            foreach (var c in Object.FindObjectsByType<GameController>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) Object.Destroy(es.gameObject);
            yield return null;
            var ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Choose("1840", null);
            v.StartGame();
            v.ForceTiroir(true);   // 30 nov. : le tiroir de Gabriel ouvert (la souris simulée ne s'approche pas peu à peu)
            UiFlowTests.SkipMonday(v);   // 28 nov. (soir) : le lundi des achats
            yield return null;
            var s = v.State;
            for (int i = 0; v.LetterOpen && i < 30; i++) v.Escape();
            if (s.Composing) { DayFlow.AutoCompose(s); v.Refresh(); }   // main choisie (28 nov.) : composée, guichet ouvert
            var cav = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(cav); s.Hand.Add(cav);
            s.Money += 20;
            // un voyageur que le cavalier peut emmener (les cas du jour sont tirés au hasard : sinon, on en fait venir un)
            var t = s.Waiting.FirstOrDefault(x => x.Ville != "bru" && Full(RouteBuilder.OfferFor(s, cav, x)));
            foreach (var c in s.Era.cas.Where(x => x.ville != "bru"))
            {
                if (t != null) break;
                var nx = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = c.Echeance(s.Day) };
                s.Waiting.Add(nx);
                if (Full(RouteBuilder.OfferFor(s, cav, nx))) t = nx; else s.Waiting.Remove(nx);
            }
            Assert.IsNotNull(t, "un voyageur que le cavalier peut emmener");
            WaitingRoom.Call(s, t);
            v.ClickPerson(t); v.CloseTheLetter();   // 29 nov. (soir) : un voyageur n'est choisi qu'au clic
            v.Refresh();
            for (int i = 0; i < 20; i++) yield return null;
            // 28 nov. (écran final) : la souris sur un bordereau, il se soulève (capture « illustre-2-survol-bordereau »)
            var slipUi = v.FindByName("Bordereau de " + t.Who);
            Assert.IsNotNull(slipUi, "le bordereau du voyageur choisi");
            Move(mouse.position, GameView.ScreenCenter(slipUi));
            for (int i = 0; i < 30; i++) yield return null;
            UiFlowTests.Shot("illustre-2-survol-bordereau");
            for (int i = 0; i < 3; i++) yield return null;   // la capture change le canevas pendant une image
            // retouches du 28 nov. : la souris sur le ticket, son trajet en aperçu et la coche d'arrivée sur le semainier
            Move(mouse.position, GameView.ScreenCenter(v.FindByName("Carte Cavalier")));
            for (int i = 0; i < 30; i++) yield return null;
            UiFlowTests.Shot("illustre-2b-survol-ticket");
            for (int i = 0; i < 3; i++) yield return null;

            // 1. glisser le ticket : son véhicule part, lâché sur la ville du voyageur
            for (float tw = Time.unscaledTime; Time.unscaledTime - tw < 1.5f;) yield return null;   // 30 nov. : les tickets sortent du tiroir
            yield return Drag(GameView.ScreenCenter(v.FindByName("Carte Cavalier")), v.MapToScreen(MapView.City(s.Era, t.Ville) + new Vector2(6, 4)), "glisser-vehicule");
            Assert.AreEqual(1, s.Routes.Count, "le trajet est posé");
            var dragged = s.Routes[0].Legs.Select(l => l.Edge.cle).ToList();
            Assert.AreEqual(t.Ville, s.Routes[0].End, "jusqu'à la ville du voyageur");
            Assert.IsTrue(s.Routes[0].Pax.Contains(t), "29 nov. (soir) : le voyageur choisi monte tout seul");
            // (la main peut avoir deux Cavaliers : on suit celui que le trajet a pris)
            var usedCard = s.Routes[0].Legs[0].Card;
            Assert.AreEqual("cavalier", usedCard.T.cle, "c'est un cavalier qui est posé");
            Assert.IsTrue(s.CardUsed(usedCard), "le ticket a quitté la main");
            // le véhicule roule jusqu'à sa place, le voyageur monte (animations en temps réel)
            for (float t1 = Time.unscaledTime; Time.unscaledTime - t1 < 2f || v.Busy;) yield return null;
            Assert.IsNotNull(v.FindByName("Véhicule du trajet " + s.Routes[0].Id), "le véhicule est sur son trajet");
            yield return Click(GameView.ScreenCenter(v.FindByName("Véhicule du trajet " + s.Routes[0].Id)));
            if (Reglages.DispositionC)
            {
                // 30 nov. (soir, Sophie : « un trajet sur la carte : cliquer pour l'enlever ») : sans voyageur choisi, le clic enlève
                Assert.AreEqual(0, s.Routes.Count, "un clic sur le véhicule : le trajet est retiré");
            }
            else
            {
            // un clic sur le véhicule : il est déjà à bord, rien ne change
            Assert.IsTrue(s.Routes[0].Pax.Contains(t), "un clic sur le véhicule : le voyageur reste à bord");
            while (v.Busy) yield return null;
            Move(mouse.position, new Vector2(20, 20));   // la souris loin du véhicule (pas d'étiquette)
            for (int i = 0; i < 20; i++) yield return null;
            UiFlowTests.Shot("illustre-2c-monte");   // 28 nov. (soir) : le médaillon cadré sur le visage, le véhicule agrandi
            for (int i = 0; i < 3; i++) yield return null;

            // 2. on retire le trajet (clic droit sur son véhicule : le ticket revient dans la main), puis un clic sur le ticket
            yield return RightClick(v.MapToScreen(VehicleSpot(s, s.Routes[0])));
            Assert.AreEqual(0, s.Routes.Count, "clic droit sur le véhicule : le trajet est retiré");
            }
            Assert.IsTrue(s.Waiting.Contains(t), "le voyageur revient au comptoir");
            WaitingRoom.Call(s, t);
            v.ClickPerson(t); v.CloseTheLetter();   // 29 nov. (soir) : un voyageur n'est choisi qu'au clic
            v.Refresh();
            for (int i = 0; i < 3; i++) yield return null;
            // 29 nov. : un clic soulève le ticket, un clic sur la ville le pose
            yield return Click(GameView.ScreenCenter(v.FindByName("Carte Cavalier")));
            Assert.AreEqual(0, s.Routes.Count, "le clic soulève seulement le ticket");
            for (int i = 0; i < 3; i++) yield return null;
            yield return Click(v.MapToScreen(MapView.City(s.Era, t.Ville) + new Vector2(6, 4)));
            Assert.AreEqual(1, s.Routes.Count, "deux clics posent le même ticket");
            CollectionAssert.AreEqual(dragged, s.Routes[0].Legs.Select(l => l.Edge.cle).ToList(), "même trajet par le glisser et par le clic");
            Assert.IsTrue(s.Routes[0].Pax.Contains(t), "posé, et le voyageur choisi monté");
            yield return null;
            yield return Click(GameView.ScreenCenter(v.FindByName("Véhicule du trajet " + s.Routes[0].Id)));
            if (Reglages.DispositionC) Assert.AreEqual(0, s.Routes.Count, "30 nov. (soir) : le clic enlève le trajet");
            else Assert.IsTrue(s.Routes[0].Pax.Contains(t));
            while (v.Busy) yield return null;
        }

        // une offre qui va jusqu'à sa ville (pas une étape : un ticket par tronçon, 28 nov.)
        static bool Full(TicketOffer o) => o != null && o.Ok && !o.Partial;

        IEnumerator RightClick(Vector2 at)
        {
            for (int i = 0; i < 10 && (mouse.position.ReadValue() - at).sqrMagnitude >= 1; i++) { currentTime += 1; Move(mouse.position, at); yield return null; yield return null; }
            Press(mouse.rightButton);
            yield return null;
            Release(mouse.rightButton);
            yield return null;
            yield return null;
        }

        // Là où MapView.Convoy dessine le véhicule d'un trajet du jour : à 30 % de son premier tronçon.
        static Vector2 VehicleSpot(GameState s, Route r) => MapView.Along(MapView.LegPts(s.Era, r.Legs[0]), Reglages.VehiculePlace);   // écran illustré
    }
}
