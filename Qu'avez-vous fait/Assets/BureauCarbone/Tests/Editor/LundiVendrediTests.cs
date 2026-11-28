using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace BureauCarbone.Tests
{
    // 28 nov. (soir), « 1840 : le lundi, le vendredi et l'argent » et le deck modeste : un test par famille d'achats.
    public class LundiVendrediTests
    {
        static GameData Data()
        {
            var asset = Resources.Load<TextAsset>("bureau-carbone-v0");
            Assert.IsNotNull(asset);
            var d = GameDataLoader.Parse(asset.text, out var warnings);
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            d.Epoque("1840").tirage = null;   // les cas du GDD, jour par jour (pas de hasard)
            return d;
        }

        // Une partie au lundi de la semaine 1 (avant le premier matin).
        static GameState Monday() => DayFlow.NewGame(Data(), "1840", "Le bureau", new Dictionary<string, string>(), 11);

        static Proposal Offer(GameState s, string kind, string key = null) =>
            s.Proposals.FirstOrDefault(p => p.Kind == kind && (key == null || p.Obj?.cle == key || p.Card?.A.cle == key || p.Up?.mod == key));

        // Met un objet dans les propositions du lundi (le tirage est au hasard).
        static Proposal ForceObject(GameState s, string key)
        {
            var o = s.Era.objets.First(x => x.cle == key);
            var p = new Proposal { Kind = Proposal.Objet, Name = o.nom, Text = o.texte, Price = o.prix, Obj = o };
            s.Proposals.Add(p);
            return p;
        }

        // Jusqu'au vendredi suivant (en passant les jours sans rien poser).
        static void ToFriday(GameState s)
        {
            for (int guard = 0; guard < 30 && !(s.Phase == Phase.Deck); guard++)
            {
                if (s.Phase == Phase.Day) DayFlow.Evening(s);
                else DayFlow.Night(s);
            }
        }

        [Test]
        public void TheGameStartsOnMondayWithFifteenFrancs()
        {
            var s = Monday();
            Assert.AreEqual(Phase.Monday, s.Phase, "la partie commence par le lundi des achats");
            Assert.AreEqual(1, s.Day);
            Assert.AreEqual(15, s.Money);
            Assert.AreEqual(2, s.Proposals.Count(p => p.Kind == Proposal.Objet), "2 objets");
            var line = Offer(s, Proposal.Ligne);
            Assert.IsNotNull(line, "la ligne de la semaine");
            Assert.AreEqual("gan-ost-s", line.Edge.cle);
            Assert.IsFalse(s.EdgeExists(line.Edge), "pas achetée, elle n'existe pas");
            Assert.IsTrue(Boutique.Buy(s, line).Ok);
            Assert.AreEqual(5, s.Money);
            Assert.IsTrue(s.EdgeOpen(line.Edge), "achetée, elle s'ouvre tout de suite");
            Assert.IsFalse(Boutique.Buy(s, line).Ok, "une seule fois");
            Assert.AreEqual(("Ligne Gand–Ostende", 10), s.Purchases.Last(), "au registre");
            var dear = s.Proposals.First(p => !p.Sold && p.Price > s.Money);
            StringAssert.StartsWith("Il manque", Boutique.Buy(s, dear).Message);
            Boutique.OpenWeek(s);
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.AreEqual(2, s.Day, "le premier matin, mardi");
            Assert.IsTrue(s.Waiting.All(t => t.Prime == 0), "plus de primes en 1840 (Sophie, 28 nov.)");
        }

        [Test]
        public void HarnaisAddsOneSeatToEveryRoadTicket()
        {
            var s = Monday();
            s.Money = 100;
            var dil = s.Deck.First(c => c.T?.cle == "diligence");
            var voi = s.Deck.First(c => c.T?.cle == "voilier");
            Assert.AreEqual(3, dil.Seats);
            Assert.IsTrue(Boutique.Buy(s, ForceObject(s, Objet.Harnais)).Ok);
            Assert.IsTrue(s.HasObject(Objet.Harnais), "posé sur le bureau");
            Assert.AreEqual(4, dil.Seats, "route : +1 place");
            Assert.AreEqual(4, voi.Seats, "pas l'eau");
            Assert.AreEqual(2, s.Deck.First(c => c.T?.cle == "cavalier").Seats, "tous les transports de route");
            Boutique.OpenWeek(s);
            ToFriday(s);
            DayFlow.Night(s);
            Assert.AreEqual(4, dil.Seats, "pour toute la partie");
        }

        [Test]
        public void CarnetAddsOneSeatOncePerDay()
        {
            var s = Monday();
            s.Money = 100;
            Assert.IsTrue(Boutique.Buy(s, ForceObject(s, Objet.Carnet)).Ok);
            Boutique.OpenWeek(s);
            DayFlow.FillHand(s); DayFlow.OpenCounter(s);
            var t = s.Hand.First(c => c.Kind == CardKind.Transport);
            int seats = t.Seats;
            Assert.IsTrue(Boutique.UseOnTicket(s, Objet.Carnet, t).Ok);
            Assert.AreEqual(seats + 1, t.Seats, "+1 place pour la journée");
            Assert.IsFalse(s.ObjectReady(Objet.Carnet), "grisé jusqu'au lendemain");
            Assert.IsFalse(Boutique.UseOnTicket(s, Objet.Carnet, s.Hand.Last(c => c.Kind == CardKind.Transport)).Ok, "une fois par jour");
            DayFlow.Evening(s);
            Assert.AreEqual(seats, t.Seats, "le soir, le bonus s'efface");
            DayFlow.Night(s);
            Assert.IsTrue(s.ObjectReady(Objet.Carnet), "le lendemain, il resservira");
        }

        [Test]
        public void ExpressIsPlayedOnceThenLeavesTheDeck()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            var ex = s.MakeAction(s.Era.actions.First(a => a.cle == "express"));
            s.Gain(ex);
            DayFlow.TakeInHand(s, ex);
            DayFlow.FillHand(s); DayFlow.OpenCounter(s);
            Assert.IsTrue(s.Hand.Contains(ex));
            var cav = s.Hand.FirstOrDefault(c => c.T?.cle == "cavalier") ?? s.Deck.First(c => c.T?.cle == "cavalier");
            if (!s.Hand.Contains(cav)) s.AddToHand(cav);
            var edge = s.Era.Troncon("bru-lil-r");   // 3 étapes : 2 jours à vitesse 2, 1 jour à vitesse 3
            Assert.IsTrue(RouteBuilder.Place(s, cav, edge).Ok);
            var r = s.Routes[0];
            Assert.AreEqual(2, r.Legs[0].Days);
            Assert.IsFalse(DayFlow.PlayAction(s, ex).Ok, "elle se joue sur un trajet : clic sur la carte, puis sur le véhicule");
            Assert.IsTrue(Boutique.PlayOnRoute(s, ex, r).Ok);
            Assert.AreEqual(1, r.Legs[0].Days, "+1 vitesse : un jour de moins");
            Assert.IsFalse(s.Deck.Contains(ex), "usage unique : elle quitte le deck");
            Assert.IsFalse(s.Hand.Contains(ex));
        }

        [Test]
        public void FridayUpgradeKeepsItsMacaronAfterANight()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            ToFriday(s);
            Assert.AreEqual(Phase.Deck, s.Phase);
            Assert.AreEqual(3, s.Proposals.Count);
            Assert.IsNotNull(Offer(s, Proposal.Speciale), "une carte spéciale");
            Assert.IsNotNull(Offer(s, Proposal.Ramoneur), "le ramoneur, toujours");
            var up = Offer(s, Proposal.Amelioration);
            Assert.IsNotNull(up, "une amélioration");
            Assert.AreNotEqual(Mod.Fumee, up.Up.mod, "deck modeste : rien qui fume, donc pas de combustion");
            s.Money = 100;
            Assert.IsTrue(Boutique.Buy(s, up).Ok);
            Assert.IsNotNull(s.PendingUpgrade, "le joueur choisit le ticket");
            var cav = s.Deck.First(c => c.T?.cle == "cavalier");
            Assert.IsTrue(Boutique.Improve(s, cav).Ok);
            CollectionAssert.AreEqual(new[] { up.Up.mod }, cav.Mods);
            Assert.IsFalse(Boutique.Upgradable(s, up.Up).Contains(cav), "une seule amélioration par ticket");
            DayFlow.Night(s);   // → lundi
            DayFlow.Night(s);   // → mardi
            CollectionAssert.AreEqual(new[] { up.Up.mod }, cav.Mods, "le macaron reste");
        }

        [Test]
        public void RamoneurRemovesOneSuieForTenFrancs()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            ToFriday(s);
            s.Gain(s.MakeSuie()); s.Gain(s.MakeSuie());
            s.Money = 25;
            var ram = Offer(s, Proposal.Ramoneur);
            Assert.AreEqual(10, ram.Price);
            Assert.IsTrue(Boutique.Buy(s, ram).Ok);
            Assert.AreEqual(1, s.SuieCount);
            Assert.AreEqual(15, s.Money);
        }

        [Test]
        public void BrosseAndGrandTiroirChangeTheMorning()
        {
            var s = Monday();
            s.Money = 100;
            for (int i = 0; i < 3; i++) s.Gain(s.MakeSuie());
            Assert.AreEqual(3, s.RandomCount, "1 Suie = 1 ticket au hasard");
            Boutique.Buy(s, ForceObject(s, Objet.Brosse));
            Assert.AreEqual(1, s.RandomCount, "la brosse : 2 Suie pour un ticket");
            Assert.AreEqual(5, s.HandSize);
            Boutique.Buy(s, ForceObject(s, Objet.GrandTiroir));
            Assert.AreEqual(6, s.HandSize, "le grand tiroir : 6 tickets");
        }

        // 28 nov. (soir) : « Oust » est un choix (compté à part), un refus faute de solution n'en est pas un
        [Test]
        public void OustIsAChoiceNotAFailure()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            var t = s.Waiting[0];
            Assert.IsTrue(WaitingRoom.Refuse(s, t).Ok);
            Assert.AreEqual(Issue.Refuse, s.Outcomes[t.Cas.cle], "dans les archives, c'est toujours un refus (les échos de 1960)");
            CollectionAssert.Contains(s.Declined, t.Cas.cle, "un refus choisi");
            while (s.Phase != Phase.End) { if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s); }
            Assert.Greater(s.Refused, 1, "les autres, jamais servis, sont refusés faute de solution");
            Assert.AreEqual(1, s.Declined.Count, "seul le refus choisi compte comme un choix");
        }

        [Test]
        public void ModestDeckAndPassageTo1960KeepsTheUpgrade()
        {
            var d = Data();
            var s = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), 5);
            var cav = s.Deck.First(c => c.T?.cle == "cavalier");
            cav.Mods.Add(Mod.Vitesse);
            var spe = s.MakeAction(s.Era.actions.First(a => a.cle == "raccourci"));
            s.Gain(spe);
            Assert.AreEqual(3, cav.Speed, "cavalier +1 vitesse : la vitesse de P6");
            while (s.Phase != Phase.End) { if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s); }
            var s60 = DayFlow.NextEra(d, s, 3);
            Assert.IsTrue(s60.Deck.Any(c => c.Kind == CardKind.Transport && c.Mods.Contains(Mod.Vitesse)), "l'amélioration suit son ticket en 1960");
            Assert.IsTrue(s60.Deck.Any(c => c.Kind == CardKind.Action && c.A.cle == "raccourci"), "la carte spéciale non jouée passe en 1960");
        }
    }
}
