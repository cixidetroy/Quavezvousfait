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

        // Une partie au lundi de la semaine 2 (29 nov. : pas d'achats le premier lundi).
        static GameState Monday()
        {
            var s = DayFlow.NewGame(Data(), "1840", "Le bureau", new Dictionary<string, string>(), 11);
            for (int guard = 0; s.Phase != Phase.Monday && guard < 30; guard++) { if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s); }
            Assert.AreEqual(Phase.Monday, s.Phase);
            return s;
        }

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
        public void NoShopOnTheFirstMondayThenTheLineOfWeekTwo()
        {
            // 29 nov. (Sophie) : la partie commence au premier matin, avec 0 F ; 3 F chaque matin ; la main de 4
            var s = DayFlow.NewGame(Data(), "1840", "Le bureau", new Dictionary<string, string>(), 11);
            Assert.AreEqual(Phase.Day, s.Phase, "pas d'achats le premier lundi");
            Assert.AreEqual(2, s.Day, "le premier matin, mardi");
            Assert.AreEqual(13, s.Money, "30 nov. (Sophie) : 10 F au départ, 3 F le matin");
            Assert.AreEqual(4, s.HandSize);
            Assert.AreEqual(6, s.Deck.Count, "6 tickets au départ");
            Assert.IsTrue(s.Waiting.All(t => t.Prime == 0), "plus de primes en 1840 (Sophie, 28 nov.)");
            for (int guard = 0; s.Phase != Phase.Monday && guard < 30; guard++) { if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s); }
            Assert.AreEqual(8, s.Day, "le lundi de la semaine 2");
            Assert.AreEqual(2, s.Proposals.Count(p => p.Kind == Proposal.Objet), "2 objets");
            var line = Offer(s, Proposal.Ligne);
            Assert.AreEqual("bru-lie-t", line.Edge.cle, "semaine 2 : Bruxelles–Liège en train");
            Assert.AreEqual(18, line.Price);
            Assert.IsFalse(s.EdgeExists(line.Edge), "pas achetée, elle n'existe pas");
            s.Money = 20;
            Assert.IsTrue(Boutique.Buy(s, line).Ok);
            Assert.AreEqual(2, s.Money);
            Assert.IsTrue(s.EdgeOpen(line.Edge), "achetée, elle s'ouvre tout de suite");
            Assert.IsFalse(Boutique.Buy(s, line).Ok, "une seule fois");
            Assert.AreEqual(("Ligne Bruxelles–Liège", 18), s.Purchases.Last(), "au registre");
            var dear = s.Proposals.First(p => !p.Sold && p.Price > s.Money);
            StringAssert.StartsWith("Il manque", Boutique.Buy(s, dear).Message);
            Boutique.OpenWeek(s);
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.AreEqual(9, s.Day);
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

        // 30 nov. (soir, Sophie : « il a choisi 4 tickets, il les a payés, il avait zéro, et il ne pouvait plus les placer »)
        [Test]
        public void TicketsPaidAtTheCounterCanBePlacedWithAnEmptyCash()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            s.Money = 100;
            DayFlow.FillHand(s);
            s.Money = s.HandCost;   // juste de quoi payer la main
            Assert.IsTrue(DayFlow.OpenCounter(s).Ok);
            Assert.AreEqual(0, s.Money, "la main payée, la caisse est vide");
            var tickets = s.Hand.Where(c => c.Kind == CardKind.Transport).ToList();
            Assert.That(tickets.Count, Is.GreaterThan(0));
            foreach (var c in tickets) Assert.IsTrue(c.Prepaid, c.Name + " est payé");
            int placed = 0;
            foreach (var c in tickets)
            {
                var fit = RouteBuilder.CityFits(s, c).FirstOrDefault();
                if (fit == null) continue;
                Assert.IsTrue(RouteBuilder.PlaceFit(s, c, fit).Ok, c.Name + " se pose sans argent : il est payé");
                placed++;
            }
            Assert.That(placed, Is.GreaterThan(0), "au moins un ticket posé");
            Assert.That(s.FreeMoney, Is.GreaterThanOrEqualTo(0), "rien de plus à payer");
        }

        // Un ticket imposé par la Suie, la caisse vide : payé 0 F, il compte quand même comme payé.
        [Test]
        public void TicketPaidZeroBecauseCashWasEmptyStillCountsAsPaid()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            s.Money = 100;
            DayFlow.FillHand(s);
            var c = s.Hand.First(x => x.Kind == CardKind.Transport);
            s.AtRandom.Add(c);   // imposé
            foreach (var x in s.Hand.Where(x => x != c).ToList()) s.Hand.Remove(x);
            s.Money = 0;
            Assert.IsTrue(DayFlow.OpenCounter(s).Ok, "un ticket imposé s'ouvre même trop cher");
            Assert.AreEqual(0, c.Paid);
            Assert.IsTrue(c.Prepaid, "payé (0 F) à l'ouverture : il se pose");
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
        public void RamoneurRemovesOneSuieForFifteenFrancs()
        {
            var s = Monday();
            Boutique.OpenWeek(s);
            ToFriday(s);
            s.Gain(s.MakeSuie()); s.Gain(s.MakeSuie());
            s.Money = 25;
            var ram = Offer(s, Proposal.Ramoneur);
            Assert.AreEqual(15, ram.Price, "29 nov. : 15 F");
            Assert.IsTrue(Boutique.Buy(s, ram).Ok);
            Assert.AreEqual(1, s.SuieCount);
            Assert.AreEqual(10, s.Money);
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
            Assert.AreEqual(4, s.HandSize);
            Boutique.Buy(s, ForceObject(s, Objet.GrandTiroir));
            Assert.AreEqual(5, s.HandSize, "le grand tiroir : un ticket de plus");
        }

        // 29 nov. : le véhicule regarde toujours vers sa destination. Le tracé d'un tronçon suit le sens du voyage (LegPts),
        // pas l'ordre des villes du tronçon ; Bruxelles → Lille va vers la gauche (retourné), Bruxelles → Liège vers la droite.
        [Test]
        public void VehiclesFaceTheirDestination()
        {
            var era = Data().Epoque("1840");
            foreach (var e in era.troncons)
                foreach (var from in new[] { e.a, e.b })
                {
                    var leg = new Leg { Edge = e, From = from, To = e.Autre(from) };
                    var pts = MapView.LegPts(era, leg);
                    Vector2 a = MapView.City(era, from), b = MapView.City(era, leg.To);
                    Assert.Less(Vector2.Distance(pts[0], a), Vector2.Distance(pts[0], b), e.cle + " depuis " + from + " : le tracé part de la ville de départ");
                    Assert.Less(Vector2.Distance(pts[pts.Count - 1], b), Vector2.Distance(pts[pts.Count - 1], a), e.cle + " depuis " + from + " : il finit à l'arrivée");
                }
            bool Mirrored(string key, string from)
            {
                var e = era.Troncon(key);
                var pts = MapView.LegPts(era, new Leg { Edge = e, From = from, To = e.Autre(from) });
                float angle = MapView.HeadingAngle(MapView.TangentAt(pts, MapView.Along(pts, 0.5f)), out bool m);
                Assert.LessOrEqual(Mathf.Abs(angle), Reglages.VehiculePenteMax + 0.01f, "pente au plus " + Reglages.VehiculePenteMax + "°");
                return m;
            }
            Assert.IsTrue(Mirrored("bru-lil-r", "bru"), "Bruxelles → Lille : vers la gauche, retourné");
            Assert.IsFalse(Mirrored("bru-lil-r", "lil"), "Lille → Bruxelles : vers la droite");
            Assert.IsFalse(Mirrored("bru-lie-r", "bru"), "Bruxelles → Liège : vers la droite");
            Assert.IsTrue(Mirrored("bru-lie-r", "lie"), "Liège → Bruxelles : vers la gauche, retourné");
            Assert.AreEqual(20f, Reglages.VehiculePenteMax, "29 nov. : 20°");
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
            // 29 nov. (Sophie) : la caisse passe d'une époque à l'autre
            s.Money = 0;
            int empty = DayFlow.NextEra(d, s, 3).Money;
            s.Money = 17;
            Assert.AreEqual(empty + 17, DayFlow.NextEra(d, s, 3).Money, "les 17 F de la fin de 1840 sont dans la caisse de 1960");
        }
    }
}
