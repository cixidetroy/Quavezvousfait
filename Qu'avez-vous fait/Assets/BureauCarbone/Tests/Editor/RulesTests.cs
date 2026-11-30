using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace BureauCarbone.Tests
{
    // Tests prioritaires du GDD : durée d'un trajet sur plusieurs tronçons, places sur chaque tronçon,
    // ordre du soir, remélange de la défausse. Plus une partie automatique sur les vraies données.
    public class RulesTests
    {
        // Petite époque de test : Bruxelles – Gand – Ostende par la route, Bruxelles – Anvers par le rail.
        static GameData TestData()
        {
            var e = new EpoqueData
            {
                id = "test", dates = new List<string> { "j1", "j2", "j3", "j4", "j5", "j6" },
                villes = new List<VilleData>
                {
                    new VilleData { cle = "bru", nom = "Bruxelles" }, new VilleData { cle = "gan", nom = "Gand", x = 100 },
                    new VilleData { cle = "ost", nom = "Ostende", x = 200 }, new VilleData { cle = "anv", nom = "Anvers", y = 100 }
                },
                troncons = new List<TronconData>
                {
                    new TronconData { cle = "bru-gan-r", a = "bru", b = "gan", type = "road", longueur = 2 },
                    new TronconData { cle = "gan-ost-r", a = "gan", b = "ost", type = "road", longueur = 3 },
                    new TronconData { cle = "bru-anv-t", a = "bru", b = "anv", type = "rail", longueur = 2 },
                    new TronconData { cle = "bru-ost-t", a = "bru", b = "ost", type = "rail", longueur = 3, amelioration = 8 }
                },
                transports = new List<TransportData>
                {
                    new TransportData { cle = "diligence", nom = "Diligence", type = "road", vitesse = 1, places = 3, cout = 2, comptoir = 4 },
                    new TransportData { cle = "train", nom = "Train", type = "rail", vitesse = 3, places = 6, cout = 2, fumee = 2, comptoir = 5 }
                },
                actions = new List<ActionData>
                {
                    new ActionData { cle = "tele", nom = "Télégraphe", effet = "draw", cout = 0, comptoir = 3 },
                    new ActionData { cle = "voix", nom = "Porte-voix", effet = "calm", cout = 2, comptoir = 4 }
                },
                decks = new List<DeckData>
                {
                    new DeckData { nom = "Vapeur", cartes = new List<string> { "diligence", "diligence", "train", "tele" } },
                    new DeckData { nom = "Huit", cartes = new List<string> { "diligence", "diligence", "diligence", "train", "train", "tele", "tele", "voix" } }
                },
                service = new ServiceData { nom = "Ramonage", prix = 5 },
                cas = new List<CasData>
                {
                    new CasData { cle = "marie", qui = "Marie", fil = "vdb", ville = "gan", jour = 1, places = 1, delai = 2, prime = 10, texteOk = "ok", texteKo = "ko" },
                    new CasData { cle = "del", qui = "Delcourt", fil = "del", ville = "ost", jour = 1, places = 2, delai = 5, prime = 20 },
                    new CasData { cle = "paul", qui = "Paul", ville = "anv", jour = 1, places = 1, delai = 1, prime = 5 },
                    new CasData { cle = "mary-ok", qui = "Mary", fil = "mar", variante = "ok", ville = "gan", jour = 2, places = 1, delai = 3, prime = 12 },
                    new CasData { cle = "mary-ko", qui = "Mme Mary", fil = "mar", variante = "ko", ville = "gan", jour = 2, places = 1, delai = 3, prime = 5 }
                }
            };
            // règle du proto v2 pour ces petits tests : ceux qui restent dans la file le soir s'en vont (GDD v6 : réglage fileLeSoir)
            return new GameData { parametres = new Parametres { fileLeSoir = "part" }, epoques = new List<EpoqueData> { e } };
        }

        static GameState NewTest(string deck = "Vapeur", string marVariant = "ok", GameData data = null) =>
            DayFlow.NewGame(data ?? TestData(), "test", deck, new Dictionary<string, string> { ["mar"] = marVariant }, 42);

        static Card InHandOrGive(GameState s, string key)
        {
            var c = s.Hand.FirstOrDefault(x => x.Kind == CardKind.Transport && x.T.cle == key && !s.CardUsed(x));
            if (c != null) return c;
            c = DayFlow.MakeCard(s, key);
            s.Deck.Add(c); s.Hand.Add(c);
            return c;
        }

        static Traveler Waiting(GameState s, string cle) => s.Waiting.First(t => t.Cas.cle == cle);

        [Test]
        public void LegDaysRoundsUp()
        {
            Assert.AreEqual(3, RouteBuilder.LegDays(5, 2));
            Assert.AreEqual(1, RouteBuilder.LegDays(2, 3));
            Assert.AreEqual(4, RouteBuilder.LegDays(4, 0), "vitesse 1 au minimum");
        }

        [Test]
        public void DeckComesFromTheChosenDeck()
        {
            var s = NewTest();
            Assert.AreEqual(4, s.Deck.Count, "2 diligences + train + télégraphe");
            Assert.AreEqual(4, s.Hand.Count);
            Assert.AreEqual(6, s.Money);
            var h = NewTest("Huit");
            Assert.AreEqual(8, h.Deck.Count);
            Assert.AreEqual(3, h.Deck.Count(c => c.Kind == CardKind.Transport && c.T.cle == "diligence"));
            Assert.AreEqual("Vapeur", NewTest("inconnu").DeckName, "deck inconnu : le premier de la liste");
        }

        [Test]
        public void DeckSizeIsCheckedExceptForProvisionalDecks()
        {
            var d = TestData();
            var w = GameDataLoader.Validate(d);
            Assert.IsTrue(w.Any(x => x.Contains("« Vapeur »") && x.Contains("4 cartes au lieu de 8")), string.Join("\n", w));
            Assert.IsFalse(w.Any(x => x.Contains("« Huit »")));
            d.epoques[0].Deck("Vapeur").provisoire = true;
            Assert.IsFalse(GameDataLoader.Validate(d).Any(x => x.Contains("cartes au lieu de")));
        }

        [Test]
        public void DeadlineKeepsRunningOnTheBench()
        {
            var s = NewTest();
            var marie = Waiting(s, "marie"); // Gand, avant le soir du jour 2
            Assert.IsTrue(WaitingRoom.ToBench(s, marie).Ok);
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(2, marie.Delai, "le délai ne bouge pas");
            Assert.AreEqual(9, marie.Prime);
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            var fit = RouteBuilder.CheckPax(s, marie, s.Routes[0]);
            Assert.AreEqual(3, fit.Arrival, "partie le jour 2, 2 jours de route");
            Assert.IsFalse(fit.OnTime, "la nuit sur le banc l'a mise en retard");
        }

        // 23 nov. : chaque arrivée laisse une ligne dans le carnet (demande, réponse, argent : billet, frais, bonus)
        [Test]
        public void ArrivalsGoToTheCarnetWithTheirMoney()
        {
            var s = NewTest();
            var marie = Waiting(s, "marie");     // Gand, 1 place, bonus 10, avant le soir du jour 2
            var del = Waiting(s, "del");         // Ostende, 2 places
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("gan-ost-r"));
            var r = s.Routes[0];
            Assert.IsTrue(RouteBuilder.Board(s, marie, r).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, del, r).Ok);
            int cost = r.Cost;
            DayFlow.Evening(s);
            Assert.AreEqual(cost, marie.Fee + del.Fee, "les frais du trajet sont partagés entre les passagers");
            Assert.Greater(del.Fee, marie.Fee, "au prorata des places : Delcourt (2 places) paie plus que Marie (1 place)");
            for (int i = 0; i < 10 && s.Carnet.Count < 2 && s.Phase != Phase.End; i++)
            {
                DayFlow.Night(s);
                if (s.Phase == Phase.Day) DayFlow.Evening(s);
            }
            var line = s.Carnet.First(e => e.P == marie);
            Assert.AreEqual(Issue.ATemps, line.Issue);
            Assert.AreEqual("gan", line.City);
            Assert.AreEqual(10, line.Bonus);
            Assert.AreEqual(line.Billet - line.Fee + line.Bonus, line.Total);
            Assert.IsFalse(line.Shown, "le petit papier n'a pas encore volé jusqu'au carnet");
            Assert.AreEqual(2, s.Carnet.Count, "Delcourt aussi, à Ostende");
        }

        // 23 nov. : on pose un ticket sur la ville d'arrivée ; l'aimant accroche la ville possible la plus proche
        [Test]
        public void TicketsAimAtCitiesWithAMagnet()
        {
            var s = NewTest();
            var dil = InHandOrGive(s, "diligence");
            var cities = MapView.Targets(s, dil).Select(x => x.City).Distinct().ToList();
            // 24 nov. : n'importe quel tronçon de route : Bruxelles–Gand (vers Gand) et Gand–Ostende (vers Ostende, le bout le plus loin)
            CollectionAssert.AreEquivalent(new[] { "gan", "ost" }, cities, "la diligence (route) va partout où il y a une route");
            Assert.AreEqual("gan", MapView.NearestTarget(s, dil, new Vector2(80, 10), 40).City);
            var mid = MapView.NearestTarget(s, dil, new Vector2(50, 0), 40);
            Assert.IsTrue(mid != null && mid.IsEdge && mid.Edge.cle == "bru-gan-r", "au milieu du tronçon : c'est le tronçon qui est accroché");
            Assert.IsNull(MapView.NearestTarget(s, dil, new Vector2(50, 70), 40), "loin de tout : rien n'est accroché");

            var train = InHandOrGive(s, "train");
            var rail = MapView.Targets(s, train);
            CollectionAssert.AreEquivalent(new[] { "anv", "ost" }, rail.Select(x => x.City).Distinct().ToList());
            var ost = rail.First(x => x.City == "ost");
            Assert.IsTrue(ost.Locked, "Bruxelles–Ostende est à acheter : on la voit, on ne la pose pas");
            Assert.IsFalse(RouteBuilder.Place(s, train, ost.Edge).Ok);

            // la suite du trajet : depuis Gand, la ville possible est Ostende
            Assert.IsTrue(RouteBuilder.Place(s, dil, s.Era.Troncon("bru-gan-r")).Ok);
            var dil2 = InHandOrGive(s, "diligence");
            Assert.AreEqual("ost", MapView.NearestTarget(s, dil2, new Vector2(190, 5), 40).City);
        }

        // 23 nov. : la personne au guichet monte d'elle-même quand le trajet passe par sa ville, pas sinon
        [Test]
        public void CounterPersonBoardsByHerselfWhenTheRouteServesHerCity()
        {
            var s = NewTest();
            var paul = Waiting(s, "paul");   // Anvers
            var marie = Waiting(s, "marie"); // Gand
            WaitingRoom.Call(s, paul);
            Assert.AreEqual(paul, WaitingRoom.Counter(s));
            var r1 = RouteBuilder.PlaceAndBoard(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            Assert.IsTrue(r1.Ok, r1.Message);
            Assert.AreEqual(0, s.Routes[0].Pax.Count, "Gand : Paul ne monte pas, il irait à la mauvaise ville");
            WaitingRoom.Call(s, marie);
            RouteBuilder.Cut(s, s.Routes[0], 0);
            var c2 = InHandOrGive(s, "diligence");
            var r2 = RouteBuilder.PlaceAndBoard(s, c2, s.Era.Troncon("bru-gan-r"));
            Assert.IsTrue(s.Routes[0].Pax.Contains(marie), "Marie, au guichet, monte pour Gand");
            StringAssert.Contains("Marie monte", r2.Message);
            Assert.IsFalse(s.Waiting.Contains(marie));
        }

        [Test]
        public void DepartedTripCannotBeCancelled()
        {
            var s = NewTest();
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("gan-ost-r"));
            var r = s.Routes[0];
            var marie = Waiting(s, "marie");
            RouteBuilder.Board(s, marie, r);
            DayFlow.Evening(s);
            Assert.AreEqual(0, s.Routes.Count);
            Assert.AreEqual(1, s.Trips.Count);
            Assert.IsFalse(RouteBuilder.Cut(s, r, 0).Ok);
            Assert.IsFalse(RouteBuilder.Unboard(s, r, marie).Ok);
            Assert.AreEqual(2, r.Legs.Count, "le trajet parti est intact");
            Assert.AreEqual(1, s.Trips.Count);
            Assert.IsFalse(s.Waiting.Contains(marie));
            DayFlow.Night(s);
            Assert.IsFalse(RouteBuilder.Board(s, Waiting(s, "mary-ok"), r).Ok, "on ne monte pas dans un trajet parti");
        }

        [Test]
        public void CounterAndQueue()
        {
            var s = NewTest();
            // file du lundi, dans l'ordre des données : Marie, Delcourt, Paul
            Assert.AreEqual("marie", WaitingRoom.Counter(s).Cas.cle, "au guichet : la première de la file");
            Assert.IsTrue(WaitingRoom.Wait(s, Waiting(s, "marie")).Ok, "« Attendez un peu »");
            Assert.AreEqual("del", WaitingRoom.Counter(s).Cas.cle);
            Assert.AreEqual("marie", s.Waiting.Last().Cas.cle, "Marie retourne au bout de la file");
            WaitingRoom.Call(s, Waiting(s, "paul"));
            Assert.AreEqual("paul", WaitingRoom.Counter(s).Cas.cle, "une bulle cliquée passe au guichet");
            Assert.IsTrue(WaitingRoom.ToBench(s, Waiting(s, "del")).Ok, "« Revenez demain »");
            Assert.AreEqual("paul", WaitingRoom.Counter(s).Cas.cle, "le banc ne passe pas au guichet");
            RouteBuilder.Place(s, InHandOrGive(s, "train"), s.Era.Troncon("bru-anv-t"));
            RouteBuilder.Board(s, Waiting(s, "paul"), s.Routes[0]);
            Assert.AreEqual("marie", WaitingRoom.Counter(s).Cas.cle);
            Assert.IsFalse(WaitingRoom.Wait(s, Waiting(s, "marie")).Ok, "seule dans la file : elle ne peut pas attendre son tour");
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual("del", WaitingRoom.Counter(s).Cas.cle, "le lendemain, Delcourt (depuis hier) passe avant les nouveaux");
            Assert.AreEqual(1, Waiting(s, "del").NightsOnBench);
        }

        [Test]
        public void PorteVoixEffectIsASetting()
        {
            // réglage par défaut « prime » (proposition du 18 nov.) : cette nuit, le banc ne perd rien
            var s = NewTest("Huit");
            var del = Waiting(s, "del");
            WaitingRoom.ToBench(s, del);
            Assert.IsTrue(DayFlow.PlayAction(s, InHandOrGiveAction(s, "voix")).Ok);
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(20, del.Prime, "réglage « prime » : pas de perte cette nuit");
            WaitingRoom.ToBench(s, del);
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(19, del.Prime, "la nuit suivante, sans Porte-voix, −1 F");

            var d = TestData();
            d.parametres.effetPorteVoix = "salle";
            s = NewTest("Huit", data: d);
            Assert.IsTrue(DayFlow.PlayAction(s, InHandOrGiveAction(s, "voix")).Ok);
            DayFlow.Evening(s);
            Assert.AreEqual(3, s.Waiting.Count, "réglage « salle » : personne ne part ce soir");

            d = TestData();
            d.parametres.effetPorteVoix = "banc";
            d.parametres.placesBanc = 2;
            d.epoques[0].cas.Add(new CasData { cle = "x0", qui = "X0", ville = "ost", jour = 1, places = 1, delai = 6, prime = 3 });
            d.epoques[0].cas.Add(new CasData { cle = "x1", qui = "X1", ville = "ost", jour = 1, places = 1, delai = 6, prime = 3 });
            s = NewTest("Huit", data: d);
            Assert.AreEqual(2, s.BenchSize);
            DayFlow.PlayAction(s, InHandOrGiveAction(s, "voix"));
            Assert.AreEqual(3, s.BenchSize, "réglage « banc » : une place de plus ce soir");
            var cands = s.Waiting.Where(t => t.Delai > s.Day).ToList();
            Assert.AreEqual(4, cands.Count);
            for (int i = 0; i < 3; i++) Assert.IsTrue(WaitingRoom.ToBench(s, cands[i]).Ok);
            Assert.IsFalse(WaitingRoom.ToBench(s, cands[3]).Ok, "banc plein à 3");
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(2, s.BenchSize, "le lendemain, le banc revient à 2 places");
        }

        static Card InHandOrGiveAction(GameState s, string key)
        {
            var c = s.Hand.FirstOrDefault(x => x.Kind == CardKind.Action && x.A.cle == key);
            if (c != null) return c;
            c = DayFlow.MakeCard(s, key);
            s.Deck.Add(c); s.Hand.Add(c);
            return c;
        }

        [Test]
        public void MultiLegDurationAndArrivalDay()
        {
            var s = NewTest();
            var a = InHandOrGive(s, "diligence");
            Assert.IsTrue(RouteBuilder.Place(s, a, s.Era.Troncon("bru-gan-r")).Ok);
            var b = InHandOrGive(s, "diligence");
            Assert.IsTrue(RouteBuilder.Place(s, b, s.Era.Troncon("gan-ost-r")).Ok, "prolonge le trajet depuis Gand");
            var r = s.Routes.Single();
            Assert.AreEqual(2, r.Legs[0].Days);
            Assert.AreEqual(3, r.Legs[1].Days);
            Assert.AreEqual(3, r.Legs[1].Dep, "le 2e tronçon part quand le 1er arrive");
            Assert.AreEqual(2, RouteBuilder.Arrival(s, r, "gan"), "parti le jour 1, 2 jours : soir du jour 2");
            Assert.AreEqual(5, RouteBuilder.Arrival(s, r, "ost"));
        }

        // 24 nov. : un ticket va jusqu'à « vitesse » tronçons de son type ; un ticket de route de vitesse 3 (le cavalier depuis P6,
        // 28 nov. ; avant : le messager) atteint depuis Bruxelles toutes les villes sauf Londres (exemple du document « poser un ticket »)
        [Test]
        public void MessengerReachesEveryCityButLondon()
        {
            var s = New1840(plusieursTroncons: true);
            var m = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(m); s.Hand.Add(m);
            var reach = RouteBuilder.CityFits(s, m).Where(f => f.From == "bru").Select(f => f.Target).ToList();
            var all = s.Era.villes.Select(v => v.cle).Where(c => c != "bru" && c != "lon").ToList();
            CollectionAssert.IsSubsetOf(all, reach, "toutes les villes sauf Londres");
            Assert.IsFalse(reach.Contains("lon"), "pas Londres : il faut traverser l'eau");
            var voilier = DayFlow.MakeCard(s, "voilier");
            s.Deck.Add(voilier); s.Hand.Add(voilier);
            // refonte de 1840 (26 nov.) : le canal de Willebroek ; depuis Bruxelles, le voilier (vitesse 1) ne va qu'à Anvers
            CollectionAssert.AreEquivalent(new[] { "anv" }, RouteBuilder.CityFits(s, voilier).Where(f => f.From == "bru").Select(f => f.Target).ToList(),
                "voilier depuis Bruxelles : le canal jusqu'à Anvers");
        }

        // Un ticket posé sur plusieurs tronçons : un tronçon de trajet par tronçon de carte, payé une fois ; les jours :
        // longueur totale ÷ vitesse, arrondie au-dessus ; retiré, il part en entier.
        [Test]
        public void OneTicketCoversSeveralLegs()
        {
            var s = New1840(plusieursTroncons: true);
            var m = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(m); s.Hand.Add(m);
            var far = RouteBuilder.CityFits(s, m).Where(f => f.From == "bru" && f.Path.Count >= 2).OrderByDescending(f => f.Path.Count).First();
            int len = far.Path.Sum(e => System.Math.Max(1, e.longueur));
            Assert.AreEqual((int)System.Math.Ceiling(len / (double)m.Speed), far.Days, "longueur totale ÷ vitesse");
            Assert.AreEqual(far.Days, far.LegDays.Sum());
            Assert.IsTrue(RouteBuilder.PlaceFit(s, m, far).Ok);
            var r = s.Routes[0];
            Assert.AreEqual(far.Path.Count, r.Legs.Count);
            Assert.IsTrue(r.Legs.All(l => l.Card == m), "tous du même ticket");
            Assert.AreEqual(m.Cost, r.Cost, "payé une fois");
            Assert.AreEqual(far.Target, r.End);
            Assert.AreEqual(far.Days, RouteBuilder.Arrival(s, r, r.End) - r.StartDay + 1);
            Assert.IsTrue(RouteBuilder.Cut(s, r, r.Legs.Count - 1).Ok);
            Assert.AreEqual(0, s.Routes.Count, "retiré, le ticket part en entier");
            Assert.IsFalse(s.CardUsed(m));
        }

        // 28 nov. (soir) : en 1840, un ticket ne fait qu'un tronçon. Le cavalier depuis Bruxelles ne va qu'aux villes voisines ;
        // pour un voyageur plus loin, le ticket propose l'étape (« Anvers, puis un autre ticket ») ; deux voiliers emmènent
        // les Janssens à Londres en 3 jours ; poser un ticket ne fait plus monter personne.
        [Test]
        public void OneTicketPerLegIn1840()
        {
            var s = New1840();
            Assert.IsTrue(s.OneLegPerTicket);
            var cav = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(cav); s.Hand.Add(cav);
            var reach = RouteBuilder.CityFits(s, cav).Where(f => f.From == "bru").ToList();
            Assert.IsTrue(reach.All(f => f.Path.Count == 1), "un seul tronçon par ticket");
            CollectionAssert.AreEquivalent(s.Era.troncons.Where(e => e.type == "road" && e.Touche("bru")).Select(e => e.Autre("bru")).Distinct().ToList(),
                reach.Select(f => f.Target).Distinct().ToList(), "les villes voisines par la route");

            // les Janssens : Londres, 4 places, par l'eau (canal jusqu'à Anvers, puis la mer)
            var cas = s.Era.cas.First(c => c.cle == "D15");
            var jan = new Traveler { Uid = s.NextUid(), Cas = cas, Prime = cas.prime, Arrived = s.Day, Delai = cas.Echeance(s.Day) };
            s.Waiting.Add(jan);
            var v1 = DayFlow.MakeCard(s, "voilier"); var v2 = DayFlow.MakeCard(s, "voilier");
            s.Deck.Add(v1); s.Hand.Add(v1); s.Deck.Add(v2); s.Hand.Add(v2);
            var o1 = RouteBuilder.OfferFor(s, v1, jan);
            Assert.IsTrue(o1.Ok && o1.Partial, "le voilier ne va que jusqu'à une étape");
            Assert.AreEqual("anv", o1.Station);
            Assert.IsFalse(o1.OnTime);
            Assert.IsTrue(RouteBuilder.PlaceOffer(s, v1, jan).Ok);
            Assert.IsFalse(s.Routes[0].Pax.Contains(jan), "poser ne fait pas monter");
            var o2 = RouteBuilder.OfferFor(s, v2, jan);
            Assert.IsTrue(o2.Ok && !o2.Partial, "le second voilier prolonge le trajet jusqu'à Londres");
            Assert.AreEqual("lon", o2.Station);
            Assert.IsTrue(o2.OnTime, "à l'heure : 1 + 2 jours, dans sa fenêtre de 4");
            Assert.AreEqual(s.Day + 2, o2.Arrival);
            Assert.IsTrue(RouteBuilder.PlaceOffer(s, v2, jan).Ok);
            Assert.AreEqual(1, s.Routes.Count, "un seul trajet, deux tickets");
            Assert.AreEqual(2, s.Routes[0].Legs.Count);
            Assert.IsFalse(s.Routes[0].Pax.Contains(jan));
            Assert.IsTrue(RouteBuilder.Board(s, jan, s.Routes[0]).Ok, "le joueur le fait monter");
            Assert.AreEqual("lon", RouteBuilder.StopCity(s.Routes[0], jan));
        }

        // 24 nov. : on pose les tronçons dans l'ordre qu'on veut ; les morceaux qui se touchent se raccordent
        [Test]
        public void TicketsCanBePlacedAnywhereAndJoinUp()
        {
            var s = NewTest();
            var marie = Waiting(s, "marie");   // Gand
            var del = Waiting(s, "del");       // Ostende
            // d'abord Gand–Ostende, loin de Bruxelles : un morceau qui part de Gand, sans passager possible
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("gan-ost-r")).Ok);
            Assert.AreEqual("gan", s.Routes[0].Start);
            Assert.IsFalse(RouteBuilder.CheckPax(s, del, s.Routes[0]).Ok, "personne ne monte à Gand depuis Bruxelles");
            // puis Bruxelles–Gand : il s'ajoute devant, le trajet part maintenant de Bruxelles
            var f = RouteBuilder.Check(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            Assert.IsTrue(f.Prepend, "au début du morceau");
            Assert.AreEqual("bru", f.Target, "on vise Bruxelles, la ville que le tronçon ajoute");
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r")).Ok);
            Assert.AreEqual(1, s.Routes.Count);
            var r = s.Routes[0];
            Assert.AreEqual("bru", r.Start);
            CollectionAssert.AreEqual(new[] { "bru", "gan", "ost" }, r.Cities());
            Assert.AreEqual(1, r.Legs[0].Dep);
            Assert.AreEqual(r.Legs[0].Dep + r.Legs[0].Days, r.Legs[1].Dep, "Gand–Ostende part quand Bruxelles–Gand arrive");
            Assert.IsTrue(RouteBuilder.Board(s, del, r).Ok, "Delcourt monte à Bruxelles pour Ostende");
            Assert.IsTrue(RouteBuilder.Board(s, marie, r).Ok);
        }

        [Test]
        public void SeparatePiecesJoinWhenTheGapIsFilled()
        {
            var s = NewTest();
            // Gand–Ostende posé à part, puis Bruxelles–Gand par un trajet qui part de Bruxelles : un seul trajet
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("gan-ost-r")).Ok);
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r")).Ok);
            Assert.AreEqual(1, s.Routes.Count);
            // un morceau qui ne rejoint rien est annulé le soir, sans rien payer
            var s2 = NewTest();
            int money = s2.Money;
            Assert.IsTrue(RouteBuilder.Place(s2, InHandOrGive(s2, "diligence"), s2.Era.Troncon("gan-ost-r")).Ok);
            DayFlow.Evening(s2);
            Assert.AreEqual(0, s2.Routes.Count);
            Assert.AreEqual(money, s2.Money - 0, "rien n'est payé pour un trajet vide");
        }

        [Test]
        public void CardRules()
        {
            var s = NewTest();
            var d = InHandOrGive(s, "diligence");
            Assert.IsFalse(RouteBuilder.Check(s, d, s.Era.Troncon("bru-anv-t")).Ok, "mauvais type");
            Assert.IsTrue(RouteBuilder.Check(s, d, s.Era.Troncon("gan-ost-r")).Ok, "24 nov. : on peut poser loin de Bruxelles");
            var t = InHandOrGive(s, "train");
            Assert.IsFalse(RouteBuilder.Check(s, t, s.Era.Troncon("bru-ost-t")).Ok, "ligne à acheter");
            s.Upgrades.Add("bru-ost-t");
            Assert.IsTrue(RouteBuilder.Check(s, t, s.Era.Troncon("bru-ost-t")).Ok);
            s.Money = 1;
            Assert.IsFalse(RouteBuilder.Check(s, t, s.Era.Troncon("bru-anv-t")).Ok, "pas assez d'argent");
        }

        [Test]
        public void SeatsOnEachLeg()
        {
            var s = NewTest();
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("gan-ost-r"));
            var r = s.Routes.Single();
            Assert.IsTrue(RouteBuilder.Board(s, Waiting(s, "del"), r).Ok, "Delcourt : 2 places jusqu'à Ostende");
            Assert.IsTrue(RouteBuilder.Board(s, Waiting(s, "marie"), r).Ok, "Marie : 1 place jusqu'à Gand");
            Assert.AreEqual(3, RouteBuilder.Seats(r, 0));
            Assert.AreEqual(2, RouteBuilder.Seats(r, 1));
            var extra = new Traveler { Uid = 99, Cas = new CasData { cle = "x", qui = "X", ville = "gan", jour = 1, places = 1, delai = 6, prime = 1 } };
            s.Waiting.Add(extra);
            Assert.IsFalse(RouteBuilder.Board(s, extra, r).Ok, "la diligence est pleine jusqu'à Gand");
            Assert.IsFalse(RouteBuilder.Board(s, Waiting(s, "paul"), r).Ok, "mauvaise ville (terminus Ostende), mais la diligence est pleine");

            // retirer le 2e tronçon renvoie Delcourt dans la salle d'attente
            RouteBuilder.Cut(s, r, 1);
            Assert.AreEqual(1, r.Legs.Count);
            Assert.IsTrue(s.Waiting.Any(t => t.Cas.cle == "del"));
        }

        [Test]
        public void EveningOrder()
        {
            var s = NewTest();
            int suieBefore = s.SuieCount;
            // trajet 1 : train vers Anvers avec Paul (2 j de rail ÷ vitesse 3 = 1 jour : arrive ce soir)
            var train = InHandOrGive(s, "train");
            RouteBuilder.Place(s, train, s.Era.Troncon("bru-anv-t"));
            RouteBuilder.Board(s, Waiting(s, "paul"), s.Routes[0]);
            // trajet 2 : diligence vers Gand, sans personne : annulé sans payer
            RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
            // Delcourt passe la nuit sur le banc, Marie (famille) n'est pas servie
            Assert.IsTrue(WaitingRoom.ToBench(s, Waiting(s, "del")).Ok);
            int money = s.Money;

            DayFlow.Evening(s);

            Assert.AreEqual(Phase.Evening, s.Phase);
            Assert.AreEqual(money - 2 + 5, s.Money, "on paie le train (2 F), Paul arrive à l'heure (+5 F), le trajet vide ne coûte rien");
            Assert.AreEqual(suieBefore + 1, s.SuieCount, "30 nov. (Sophie) : un trajet qui fume donne toujours 1 Suie");
            Assert.AreEqual(0, s.Trips.Count, "arrivé le soir même");
            Assert.AreEqual(0, s.Hand.Count, "la main part à la défausse");
            Assert.IsTrue(s.Discard.Contains(train));
            Assert.AreEqual(1, s.Waiting.Count, "seul le banc reste");
            Assert.IsFalse(s.Fates["vdb"].Ok, "une famille qui s'en va compte comme échouée");
            Assert.AreEqual(3, s.Shop.Count, "le comptoir propose 3 cartes (époque sans calendrier)");

            DayFlow.Night(s);
            Assert.AreEqual(19, Waiting(s, "del").Prime, "1 F de moins par nuit sur le banc");
            Assert.AreEqual(2, s.Day);
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.IsTrue(s.Waiting.Any(t => t.Cas.cle == "del"), "Delcourt est toujours là");
            Assert.IsTrue(s.Waiting.Any(t => t.Cas.cle == "mary-ok") && !s.Waiting.Any(t => t.Cas.cle == "mary-ko"), "variante ok seulement");
            Assert.IsTrue(WaitingRoom.CanBench(s, Waiting(s, "del"), out _), "plusieurs nuits sur le banc, tant que le délai le permet");
        }

        [Test]
        public void FamilyOnTimePaysOnlyMoneyUnlessPrimeCardIsOn()
        {
            foreach (var withCard in new[] { false, true })
            {
                var d = TestData();
                d.parametres.cartePrime = withCard;
                var s = NewTest(data: d);
                RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r"));
                RouteBuilder.Board(s, Waiting(s, "marie"), s.Routes[0]);
                DayFlow.Evening(s);
                Assert.AreEqual(1, s.Trips.Count);
                Assert.AreEqual(2, s.Trips[0].ArrivalDay);
                DayFlow.Night(s);
                int money = s.Money;
                DayFlow.Evening(s);
                Assert.IsTrue(s.Fates["vdb"].Ok);
                Assert.AreEqual(money + 10, s.Money, "la famille rapporte sa prime en argent");
                Assert.AreEqual(withCard ? 1 : 0, s.Deck.Count(c => c.Kind == CardKind.Prime), "carte Prime : réglage cartePrime");
            }
        }

        [Test]
        public void BenchHasNoLimitEvenPastTheDeadline()
        {
            var d = TestData();
            for (int i = 0; i < 5; i++)
                d.epoques[0].cas.Add(new CasData { cle = "x" + i, qui = "X" + i, ville = "ost", jour = 1, places = 1, delai = 6, prime = 3 });
            var s = NewTest(data: d);
            foreach (var t in s.Waiting.ToList())
                Assert.IsTrue(WaitingRoom.ToBench(s, t).Ok, t.Who + " : pas de limite de places");
            Assert.IsTrue(Waiting(s, "paul").OnBench, "GDD v6 : Paul peut attendre demain, il arrivera en retard (le billet reste dû)");

            // plusieurs nuits : X0 reste sur le banc, sa prime ne descend pas sous 0 F
            var x0 = Waiting(s, "x0");
            for (int day = 1; day < 6; day++)
            {
                WaitingRoom.ToBench(s, x0);
                DayFlow.Evening(s);
                DayFlow.Night(s);
            }
            Assert.AreEqual(6, s.Day);
            Assert.AreEqual(5, x0.NightsOnBench);
            Assert.AreEqual(0, x0.Prime, "3 F − 5 nuits, plancher 0 F");
            Assert.IsTrue(WaitingRoom.CanBench(s, x0, out _), "le dernier jour aussi (ce soir, il sera refusé)");
        }

        [Test]
        public void SootPerSmokeIsASetting()
        {
            var d = TestData();
            d.parametres.suieParFumee = 2;
            var s = NewTest(data: d);
            RouteBuilder.Place(s, InHandOrGive(s, "train"), s.Era.Troncon("bru-anv-t"));
            RouteBuilder.Board(s, Waiting(s, "paul"), s.Routes[0]);
            bool avant = ReglageMain.SuieUneParTrajet;
            try
            {
                ReglageMain.SuieUneParTrajet = false;   // 30 nov. : le réglage « toujours 1 » coupé, la fumée compte
                DayFlow.Evening(s);
                Assert.AreEqual(4, s.SuieCount, "fumée 2 × 2 Suie par point");
            }
            finally { ReglageMain.SuieUneParTrajet = avant; }
        }

        [Test]
        public void ShopDrawsDifferentCardsByRarity()
        {
            var d = TestData();
            d.epoques[0].transports[0].rarete = "commune";  // diligence
            d.epoques[0].transports[1].rarete = "rare";     // train
            d.epoques[0].actions[0].rarete = "commune";     // télégraphe
            d.epoques[0].actions[1].rarete = "peu commune"; // porte-voix
            d.parametres.cartesComptoir = 1;
            var counts = new Dictionary<string, int>();
            for (int seed = 1; seed <= 2000; seed++)
            {
                var s = DayFlow.NewGame(d, "test", "Vapeur", null, seed);
                DayFlow.Evening(s);
                var k = s.Shop.Single().Card.Kind == CardKind.Transport ? s.Shop[0].Card.T.cle : s.Shop[0].Card.A.cle;
                counts[k] = (counts.TryGetValue(k, out var n) ? n : 0) + 1;
            }
            // poids 6 / 1 / 6 / 3 sur 16
            Assert.That(counts["diligence"], Is.InRange(600, 900));
            Assert.That(counts["train"], Is.InRange(60, 200));
            Assert.That(counts["voix"], Is.InRange(260, 500));

            d.parametres.cartesComptoir = 3;
            var s3 = DayFlow.NewGame(d, "test", "Vapeur", null, 3);
            DayFlow.Evening(s3);
            Assert.AreEqual(3, s3.Shop.Select(o => o.Card.Name).Distinct().Count(), "3 cartes différentes");
        }

        [Test]
        public void DeadlineIsShownAsAWeekday()
        {
            var d = RealData();
            var e = d.Epoque("1840");
            Assert.AreEqual("au plus tard mardi", e.Deadline(2));
            Assert.AreEqual("samedi", e.Weekday(6));
        }

        [Test]
        public void DiscardIsReshuffledWhenDrawIsEmpty()
        {
            var s = NewTest();
            Assert.AreEqual(0, s.Draw.Count, "4 cartes, toutes piochées");
            DayFlow.Evening(s);
            Assert.AreEqual(4, s.Discard.Count);
            DayFlow.Night(s);
            Assert.AreEqual(4, s.Hand.Count, "la défausse est remélangée pour piocher");
            Assert.AreEqual(0, s.Discard.Count);
        }

        [Test]
        public void ShopAndService()
        {
            var s = NewTest();
            s.Gain(s.MakeSuie());
            DayFlow.Evening(s);
            s.Money = 20;
            Assert.IsTrue(DayFlow.Service(s).Ok);
            Assert.AreEqual(0, s.SuieCount);
            Assert.IsFalse(DayFlow.Service(s).Ok, "une fois par soir");
            var up = s.Era.Troncon("bru-ost-t");
            Assert.IsTrue(DayFlow.BuyUpgrade(s, up).Ok);
            Assert.IsTrue(s.EdgeOpen(up));
            Assert.AreEqual(20 - 5 - 8, s.Money);
        }

        [Test]
        public void GameEndsAfterLastEvening()
        {
            var s = NewTest();
            for (int d = 1; d < s.Days; d++) { DayFlow.Evening(s); DayFlow.Night(s); }
            DayFlow.Evening(s);
            Assert.AreEqual(Phase.Evening, s.Phase, "le dernier soir : on voit ce qui s'est passé");
            Assert.AreEqual(0, s.Shop.Count, "pas de comptoir le dernier soir");
            DayFlow.Night(s);
            Assert.AreEqual(Phase.End, s.Phase);
            Assert.IsTrue(s.Fates.Values.All(f => !f.Ok), "personne n'a été servi");
        }

        // ---------------------------------------------------------------- vraies données

        static GameData RealData()
        {
            var asset = Resources.Load<TextAsset>("bureau-carbone-v0");
            Assert.IsNotNull(asset, "Resources/bureau-carbone-v0.json");
            var d = GameDataLoader.Parse(asset.text, out var warnings);
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            return d;
        }

        [Test]
        public void RealDataMatchesTheGdd()
        {
            var d = RealData();
            Assert.AreEqual(3, d.epoques.Count);
            Assert.AreEqual(21, d.Epoque("1840").troncons.Count, "18 + le canal Bruxelles–Anvers (refonte du 26 nov.) + 2 lignes du lundi à acheter (Gand–Ostende et Anvers–Ostende par l'eau, 28 nov. soir)");
            Assert.AreEqual(d.Epoque("1840").troncons.Count, d.Epoque("1960").troncons.Count, "1960 : la carte de repli est celle de 1840 (chaque monde a son réseau, 30 nov.)");
            Assert.AreEqual(3, d.Epoque("1960").mondes.Count);
            Assert.AreEqual(16, d.Epoque("2020").troncons.Count, "2020 : la carte de repli est celle de VE (chaque monde a son réseau, 30 nov.)");
            Assert.AreEqual(9, d.Epoque("2020").mondes.Count);
            Assert.AreEqual(9, d.Epoque("1840").villes.Count);
            Assert.AreEqual(21, d.Epoque("2020").transports.Count);
            Assert.IsTrue(d.Epoque("1840").Date(1).Contains("2 mars 1840"));
            Assert.Greater(d.Epoque("1840").Troncon("bru-lie-t").amelioration, 0, "la ligne de Liège s'achète");
        }

        // Les 14 cas par époque du tableau « Les personnages » de la version 0 (20 en 1840 depuis le proto v2) ; plus aucun cas général.
        [Test]
        public void FourteenCasesPerEra()
        {
            var d = RealData();
            var all = new Dictionary<string, string> { ["vdb"] = "ok", ["mar"] = "ok", ["del"] = "ko", ["lam"] = "ok" };
            // 1960 et 2020 se vérifient monde par monde (26 nov.)
            foreach (var e in d.epoques.SelectMany(x => x.mondes.Count > 0 ? x.mondes.Select(m => DayFlow.ForWorld(x, m.cle)) : new[] { x }))
            {
                int expected = e.id == "2020" ? (e.MondeJoue.origines.Contains("|") ? 24 : 23) : 29; // 2020 : 23 ou 24 disponibles (V4.1)
                Assert.AreEqual(expected, e.cas.Count(c => c.Present(all)), e.id + " : " + expected + " cas (avec les conditions vraies)");
                Assert.IsTrue(e.cas.All(c => !string.IsNullOrEmpty(c.qui) && c.prime >= 0), e.id + " : chaque cas a son nom et sa prime");
                if (e.id == "1840") // 1960, 2020 : tirage au hasard, pas de jour donné
                    for (int day = 1; day <= e.JoursOuverts(d.parametres.journees).Count; day++)
                        Assert.GreaterOrEqual(e.cas.Count(c => c.jour == day && c.Present(all)), 2, e.id + " jour " + day + " : 2 ou 3 cas");
                int decks = 1; // 1840 : un seul deck de départ (23 nov.) ; 1960, 2020 : celui de 1840, transformé
                Assert.IsTrue(e.decks.Count == decks && e.decks.All(x => !x.provisoire && x.cartes.Count == (e.tailleDeck > 0 ? e.tailleDeck : 8)), e.id + " : " + decks + " deck(s) de départ (1840 : 6 cartes depuis le 29 nov.)");
                Assert.IsFalse(e.actions.Any(a => a.effet == "plant"), e.id + " : Plantation retirée");
                Assert.IsTrue(e.transports.All(c => !string.IsNullOrEmpty(c.rarete)) && e.actions.All(c => !string.IsNullOrEmpty(c.rarete)), e.id + " : rareté sur chaque carte");
                Assert.IsTrue(e.actions.Where(a => a.effet == "calm").All(a => a.texte.Contains("ne perdent pas de prime")), e.id + " : nouveau Porte-voix");
                Assert.IsTrue(e.decks.All(dk => dk.cartes.All(k => DayFlow.Candidates(e, k).Count > 0 && DayFlow.Candidates(e, k).All(x => DayFlow.CardName(e, x) != null))), e.id + " : decks sans carte retirée");
            }
            Assert.AreEqual(0, d.epoques.Sum(e => e.cas.Count(c => c.texteOk == "à écrire" || c.texteKo == "à écrire")), "tous les cas ont leurs textes");
            Assert.IsTrue(d.Epoque("2020").mondes.All(m => m.cas.Where(c => c.id == "N10" || c.id == "N21").All(c => c.prime == 0 && c.billet == 0)), "Lina et Nina : billet 0 F, bonus 0 F");
            Assert.AreEqual(4, d.Epoque("1840").cas.First(c => c.qui.StartsWith("Émile")).fenetre, "fenêtre de Lambert : J+4 (GDD v6)");
            Assert.AreEqual(8, d.parametres.tailleDeck);
            Assert.AreEqual("prime", d.parametres.effetPorteVoix);
        }

        // Proto jouable 1840 (18 nov.) : decks, textes, paramètres.
        [Test]
        public void Proto1840()
        {
            var d = RealData();
            var e = d.Epoque("1840");
            // le deck de 1840 (23 nov.) : un seul deck de départ ; deck modeste (28 nov. soir) : 8 tickets, rien qui fume, ni rare ni action
            CollectionAssert.AreEqual(new[] { "Le bureau" }, e.decks.Select(x => x.nom).ToArray());
            CollectionAssert.AreEqual(new[] { "cavalier", "cavalier", "messager", "malle", "diligence", "voilier" }, e.decks[0].cartes);
            Assert.IsTrue(e.transports.All(c => !string.IsNullOrEmpty(c.rarete)) && e.actions.All(c => !string.IsNullOrEmpty(c.rarete)), "rareté sur chaque carte");
            CollectionAssert.AreEquivalent(new[] { "cavalier", "messager", "voilier" }, e.transports.Where(c => c.rarete == "commune").Select(c => c.cle).ToArray());
            CollectionAssert.AreEquivalent(new[] { "malle", "diligence", "vapeur", "train" }, e.transports.Where(c => c.rarete == "rare").Select(c => c.cle).ToArray());
            var stats = e.transports.ToDictionary(c => c.cle, c => c.type + " " + c.vitesse + " " + c.places + " " + c.cout + " " + c.fumee);
            // deck modeste (28 nov. soir) : les valeurs d'avant P6, le messager revient
            Assert.AreEqual("road 2 1 2 0", stats["cavalier"]);
            Assert.AreEqual("road 1 1 1 0", stats["messager"], "29 nov. (option b) : le piéton");
            Assert.AreEqual("sea 1 4 3 0", stats["voilier"]);
            Assert.AreEqual("road 3 3 4 0", stats["diligence"], "29 nov. (option b) : la calèche rouge");
            Assert.AreEqual("road 2 2 4 0", stats["malle"]);
            Assert.AreEqual("sea 2 4 2 1", stats["vapeur"], "30 nov. (Sophie) : une seule Suie");
            Assert.AreEqual("rail 3 6 2 1", stats["train"], "30 nov. (Sophie) : une seule Suie");
            var mods = e.transports.ToDictionary(c => c.cle, c => c.ameliorationA + "/" + c.ameliorationB);
            Assert.AreEqual("vitesse/cout", mods["cavalier"]);
            Assert.AreEqual("vitesse/cout", mods["voilier"]);
            Assert.AreEqual("vitesse/places", mods["diligence"]);
            Assert.AreEqual("vitesse/cout", mods["malle"]);
            Assert.AreEqual("fumee/vitesse", mods["vapeur"]);
            Assert.AreEqual("fumee/cout", mods["train"]);
            Assert.AreEqual("rappel", e.actions.First(a => a.cle == "telegraphe").effet, "28 nov. (soir) : le Télégraphe ramène un véhicule en route");
            Assert.AreEqual("delay", e.actions.First(a => a.cle == "portevoix").effet);
            Assert.IsFalse(e.actions.Any(a => a.effet == "plant"), "pas de Plantation en 1840");
            Assert.AreEqual(29, e.cas.Count, "GDD v6 : 29 cas");
            Assert.IsFalse(e.cas.Any(c => c.texteOk == "à écrire" || c.texteKo == "à écrire"), "les 29 cas ont leurs textes");
            Assert.AreEqual(0, e.cas.First(c => c.cle == "D11").prime, "Paul rapporte 0 F");
            Assert.AreEqual("Agathe aide les résidentes du béguinage, puis apporte des repas aux Martens.", e.cas.First(c => c.cle == "D02").texteOk);
            var p = d.parametres;
            Assert.AreEqual(0, p.argentDepart);
            Assert.AreEqual(6, p.argentMatin);
            Assert.AreEqual(4, p.pioche);
            Assert.AreEqual(0, p.placesBanc, "banc sans limite");
            Assert.AreEqual(0, p.nuitsMaxBanc, "nuits sans limite");
            Assert.AreEqual(1, p.pertePrimeBanc);
            Assert.AreEqual(1, p.suieParFumee);
            Assert.IsFalse(p.cartePrime, "carte Prime retirée");
            Assert.AreEqual(6, p.poidsRarete.commune);
            Assert.AreEqual(3, p.poidsRarete.peuCommune);
            Assert.AreEqual(1, p.poidsRarete.rare);
            Assert.AreEqual(18, e.Troncon("bru-lie-t").amelioration, "ligne du lundi de la semaine 2 ; 29 nov. : 18 F");
            Assert.AreEqual(2, e.Troncon("bru-lie-t").lundiAchat);
            Assert.AreEqual(5, e.service.prix);
        }

        // Proto 1840 v2 (20 nov.) : billet et bonus du tableau « les 20 cas de 1840 », étranger, seuils de la fin.
        [Test]
        public void Proto1840Version2Data()
        {
            var d = RealData();
            var e = d.Epoque("1840");
            var janssens = e.cas.First(c => c.cle == "D15");
            Assert.AreEqual(20, janssens.billet, "Janssens : 4 places × 5 étapes");
            Assert.AreEqual(12, janssens.prime, "bonus à l'heure");
            Assert.IsTrue(janssens.etranger);
            Assert.AreEqual(0, e.cas.First(c => c.cle == "D11").billet, "Paul ne paie pas");
            Assert.AreEqual(15, e.cas.First(c => c.cle == "D04").billet);
            Assert.IsFalse(e.cas.First(c => c.cle == "D17").etranger, "Liège n'est pas à l'étranger");
            CollectionAssert.AreEquivalent(new[] { "par", "lil", "lon" }, e.cas.Where(c => c.etranger).Select(c => c.ville).Distinct().ToArray());
            for (int day = 1; day <= 9; day++)
                Assert.That(e.cas.Count(c => c.jour == day), Is.InRange(2, 4), "2 à 4 cas le jour ouvert " + day);
            Assert.AreEqual(0, d.parametres.primeRetard, "en retard : pas de bonus, le billet reste acquis");
            Assert.AreEqual(6, d.parametres.seuilPollution);   // 30 nov. : 4 → 6 (robots : Enracinement presque jamais atteint)
            Assert.AreEqual(5, d.parametres.seuilEtranger);    // 30 nov. : 3 → 5
        }

        // Le billet est encaissé le soir au départ ; le bonus à l'arrivée si la personne est à l'heure.
        [Test]
        public void TicketPaidAtDepartureBonusOnArrival()
        {
            var d = TestData();
            d.parametres.primeRetard = 0;
            d.epoques[0].cas.First(c => c.cle == "paul").billet = 4;
            var s = NewTest(data: d);
            var train = InHandOrGive(s, "train");
            Assert.IsTrue(RouteBuilder.Place(s, train, s.Era.Troncon("bru-anv-t")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, Waiting(s, "paul"), s.Routes[0]).Ok);
            int money = s.Money;
            DayFlow.Evening(s);
            Assert.AreEqual(money + 4 - 2 + 5, s.Money, "billet +4, train −2, Paul à l'heure ce soir : bonus +5");
            Assert.AreEqual("à l’heure", s.Outcomes["paul"]);
            Assert.AreEqual("parti", s.Outcomes["marie"], "pas servie, repartie le soir");
        }

        // Fin de 1840 : Pollution d'abord, puis Étranger, sinon « sinon ».
        [Test]
        public void WorldOf1960Cascade()
        {
            var d = TestData();
            d.parametres.seuilPollution = 2;
            d.parametres.seuilEtranger = 1;
            var s = NewTest(data: d);
            Assert.AreEqual("sinon", DayFlow.ChooseWorld(s));
            s.ForeignServed = 1;
            Assert.AreEqual("etranger", DayFlow.ChooseWorld(s));
            s.Gain(s.MakeSuie()); s.Gain(s.MakeSuie());
            Assert.AreEqual("pollution", DayFlow.ChooseWorld(s), "la Pollution est regardée en premier");
        }

        // ---------------------------------------------------------------- GDD 1840 v6

        // Sans tirage : chaque cas vient le jour de son champ « jour » (les tests de règles ont besoin de savoir qui est là).
        // trombone et trajet laissé (piste D) coupés le 27 nov. : les tests de ces règles les rallument avec pisteD
        static GameState New1840(bool pisteD = false, bool pioche = false, bool plusieursTroncons = false, bool primes = false, bool atelier = false)
        {
            var d = RealData();
            d.Epoque("1840").tirage = null;
            // 28 nov. (soir) : plus de primes en 1840 ; les tests du bonus à l'heure le remettent. L'ancien atelier (sans le lundi et le vendredi des achats).
            if (primes) d.Epoque("1840").sansPrimes = false;
            if (atelier) d.Epoque("1840").lundiVendredi = false;
            // 28 nov. (soir) : un ticket par tronçon ; les tests de l'ancienne règle (un ticket sur plusieurs tronçons) la remettent
            if (plusieursTroncons) d.Epoque("1840").unTronconParTicket = false;
            // 28 nov. : la main se choisit (mainChoisie) ; les tests de l'ancienne pioche (trombone, trajet laissé, Télégraphe) la remettent
            if (pisteD || pioche) d.Epoque("1840").mainChoisie = false;
            if (pisteD) { d.Epoque("1840").cartesGardees = 1; d.Epoque("1840").trajetsRestent = true; }
            var s = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), 11);
            if (s.Phase == Phase.Monday) Boutique.OpenWeek(s);   // 28 nov. (soir) : la partie commence par le lundi des achats
            s.Money = 200; // les tests ne dépendent pas de la caisse
            return s;
        }

        // 24 nov. : chaque soir de jour ouvert, un billet parmi 3 (2 rares, 1 commune, tous différents), ou passer
        [Test]
        public void EveningOffersOneTicketAmongThreeOrPass()
        {
            var s = New1840();
            DayFlow.Evening(s);
            Assert.AreEqual(3, s.EveningPicks.Count);
            Assert.IsTrue(s.EveningPicks.All(c => c.Kind == CardKind.Transport), "pas d'action pour l'instant");
            Assert.AreEqual(2, s.EveningPicks.Count(c => c.T.rarete == "rare"));
            Assert.AreEqual(1, s.EveningPicks.Count(c => c.T.rarete != "rare"));
            Assert.AreEqual(3, s.EveningPicks.Select(c => c.T.cle).Distinct().Count());

            int deck = s.Deck.Count;
            var pick = s.EveningPicks[0];
            Assert.IsFalse(DayFlow.ChooseEvening(s, DayFlow.MakeCard(s, "cavalier")).Ok, "seulement un des 3 billets");
            Assert.IsTrue(DayFlow.ChooseEvening(s, pick).Ok);
            Assert.AreEqual(deck + 1, s.Deck.Count);
            Assert.IsTrue(s.Deck.Contains(pick) && !s.Hand.Contains(pick), "le billet rejoint le deck (main choisie : disponible dès demain matin)");
            Assert.AreEqual(0, s.EveningPicks.Count);
            Assert.IsFalse(DayFlow.ChooseEvening(s, null).Ok, "un seul choix par soir");

            // le lendemain soir : passer ne change rien au deck
            DayFlow.Night(s);
            DayFlow.Evening(s);
            Assert.AreEqual(3, s.EveningPicks.Count);
            deck = s.Deck.Count;
            Assert.IsTrue(DayFlow.ChooseEvening(s, null).Ok);
            Assert.AreEqual(deck, s.Deck.Count);

            // aller au lit sans choisir, c'est passer
            DayFlow.Night(s);
            DayFlow.Evening(s);
            deck = s.Deck.Count;
            DayFlow.Night(s);
            Assert.AreEqual(0, s.EveningPicks.Count);
            Assert.AreEqual(deck, s.Deck.Count);
        }

        [Test]
        public void NoEveningTicketOnTheLastDayNorWithoutCalendar()
        {
            var s = New1840();
            while (!s.LastTurn)
            {
                DayFlow.Evening(s);
                DayFlow.Night(s);
                if (s.Phase == Phase.Deck) DayFlow.Night(s);
            }
            DayFlow.Evening(s);
            Assert.AreEqual(0, s.EveningPicks.Count, "le soir du dernier jour n'est pas encore décidé");

            var d = RealData();
            // 26 nov. : 1960 suit le même calendrier, avec le billet du soir, parmi les cartes du monde
            var s60 = DayFlow.NewGame(d, "1960", "Le bureau", new Dictionary<string, string>(), 3, "sinon");
            DayFlow.Evening(s60);
            Assert.AreEqual(3, s60.EveningPicks.Count, "1960 : un billet parmi 3 le soir");
            Assert.IsTrue(s60.EveningPicks.All(c => s60.Monde.cartes.Contains(c.T.cle)), "seulement des cartes d'Enracinement");
            var s20 = DayFlow.NewGame(d, "2020", "Le bureau", new Dictionary<string, string>(), 3, "MM");
            DayFlow.Evening(s20);
            Assert.AreEqual(3, s20.EveningPicks.Count, "2020 aussi : un billet parmi 3 le soir");
            Assert.IsTrue(s20.EveningPicks.All(c => s20.Monde.cartes.Contains(c.T.cle)), "seulement des cartes du Monde-Marché");
        }

        // Visages : jamais deux fois le même dessin dans la salle (tant qu'il y a moins de 12 personnes), et du bon type.
        [Test]
        public void FacesAreDistinctAndMatchTheCase()
        {
            var d = RealData();
            var v = d.parametres.visages;
            Assert.IsTrue(d.Epoque("1840").cas.All(c => c.visage == "" || v.Liste(c.visage) != null || int.TryParse(c.visage, out _)), "type de visage connu (ou un visage précis)");
            Assert.AreEqual("garcon", d.Epoque("1840").cas.First(c => c.id == "D11").visage, "Paul est un garçon");
            for (int seed = 1; seed <= 200; seed++)
            {
                var s = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), seed);
                foreach (var t in s.Waiting)
                {
                    var type = t.Cas.visage;
                    // 29 nov. (soir) : son type, ou le type proche quand tous ses visages sont pris (homme : mûr puis jeune ; femme : âgée)
                    if (type == "f" || type == "m") CollectionAssert.Contains(v.Liste(type).Concat(v.Proche(type) ?? new List<int>()).ToList(), t.Visage, "graine " + seed + " : " + t.Who);
                    if (type == "garcon") Assert.IsTrue(v.garcon.Contains(t.Visage) || v.jeune_h.Contains(t.Visage), "graine " + seed + " : " + t.Who);
                }
                while (s.Phase != Phase.End)
                {
                    if (s.Phase == Phase.Day && s.Waiting.Count <= v.nombre)
                        Assert.AreEqual(s.Waiting.Count, s.Waiting.Select(t => t.Visage).Distinct().Count(), "graine " + seed + ", jour " + s.Day + " : deux fois le même visage");
                    if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s);
                }
            }
        }

        // Tirage (GDD 1840 v5, section 03 ; 3 à 4 depuis la refonte du 26 nov.) : 3 à 4 nouveaux par jour ouvert, au hasard, avec les conditions des cas.
        [Test]
        public void DrawTwoToFourCasesPerDayWithConditions()
        {
            var d = RealData();
            var e = d.Epoque("1840");
            Assert.AreEqual(3, e.tirage.min, "refonte du 26 nov. : 3 ou 4 par jour");
            Assert.AreEqual(4, e.tirage.max);
            var firstDays = new HashSet<string>();
            int short_ = 0, tiny = 0;
            var shortDays = new HashSet<int>();
            for (int seed = 1; seed <= 300; seed++)
            {
                var s = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), seed);
                if (s.Phase == Phase.Monday) Boutique.OpenWeek(s);   // 28 nov. (soir) : le premier matin vient après le lundi des achats
                firstDays.Add(string.Join(",", s.Waiting.Select(t => t.Cas.id).OrderBy(x => x)));
                while (s.Phase != Phase.End)
                {
                    if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s);
                }
                var byTurn = s.Presented.GroupBy(kv => kv.Value).ToDictionary(g => g.Key, g => g.Select(kv => e.cas.First(c => c.cle == kv.Key)).ToList());
                for (int turn = 1; turn <= 9; turn++)
                {
                    var today = byTurn.TryGetValue(turn, out var l) ? l : new List<CasData>();
                    // 29 dossiers pour 9 jours : il arrive qu'il n'en reste plus assez qui puissent venir (conditionnels dont le
                    // prérequis n'est pas venu) ; on compte ces jours-là
                    if (today.Count < 3) { short_++; shortDays.Add(turn); if (today.Count < 2) tiny++; }
                    Assert.That(today.Count, Is.InRange(turn >= 8 ? 1 : 3, 4), "graine " + seed + ", jour " + turn);   // 28 nov. : les 2 derniers jours peuvent manquer de dossiers
                    if (today.Any(c => c.avecUrgence))
                        Assert.IsTrue(today.Any(c => c.fenetre == 1 && !c.avecUrgence), "graine " + seed + " : le baron vient avec une autre urgence");
                }
                Assert.IsTrue(s.Presented.TryGetValue("D11", out var paul) && paul >= 4 && paul <= 6, "graine " + seed + " : Paul vient en semaine 2");
                foreach (var c in e.cas.Where(c => c.Apres.Length > 0 && s.Presented.ContainsKey(c.cle)))
                    Assert.IsTrue(c.Apres.Any(id => s.Presented.TryGetValue(e.cas.First(o => o.id == id).cle, out var t) && t < s.Presented[c.cle]),
                        "graine " + seed + " : " + c.qui + " vient après " + c.apres);
            }
            Assert.Greater(firstDays.Count, 20, "le premier jour change d'une partie à l'autre");
            TestContext.WriteLine("TIRAGE 1840 : " + short_ + " jours à moins de 3 dossiers (dont " + tiny + " à 1) sur " + 300 * 9 + " (jours " + string.Join(", ", shortDays.OrderBy(x => x)) + ")");
        }

        // Joue les jours sans rien faire jusqu'au jour ouvert « turn ».
        static void SkipTo(GameState s, int turn)
        {
            while (!(s.Phase == Phase.Day && s.Turn == turn))
            {
                if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s);
                Assert.AreNotEqual(Phase.End, s.Phase);
            }
            s.Money = 200;
        }

        static Traveler Case(GameState s, string id) => s.Waiting.First(t => t.Cas.id == id);

        [Test]
        public void CalendarThreeWeeksWithThursdayAndPause()
        {
            // 26 nov. : lundi, une ligne s'ouvre ; mardi, mercredi, jeudi, guichet ; vendredi, événement de deck ; week-end fermé
            var s = New1840();
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 9, 10, 11, 16, 17, 18 }, s.OpenDays);
            Assert.AreEqual(9, s.Turns);
            Assert.AreEqual(2, s.Day, "on ouvre le mardi");
            Assert.AreEqual("lundi 2 mars 1840", s.Era.Date(1));
            Assert.AreEqual("mardi 3 mars 1840", s.Era.Date(2));
            Assert.AreEqual("vendredi 6 mars 1840", s.Era.Date(5));
            Assert.AreEqual("mardi 10 mars 1840", s.Era.Date(9));
            Assert.AreEqual("jeudi 19 mars 1840", s.Era.Date(18));
            Assert.IsTrue(s.IsLineDay(1) && s.IsLineDay(8) && s.IsLineDay(15) && !s.IsLineDay(5), "les lundis");
            Assert.IsTrue(s.IsDeckDay(5) && s.IsDeckDay(12) && s.IsDeckDay(19), "les vendredis");
            CollectionAssert.AreEquivalent(new[] { "D01", "D02", "D12", "D13" }, s.Waiting.Select(t => t.Cas.id).ToArray(), "mardi : 4 nouveaux");

            DayFlow.Evening(s); DayFlow.Night(s);
            DayFlow.Evening(s); DayFlow.Night(s);
            Assert.AreEqual(4, s.Day);
            DayFlow.Evening(s);
            Assert.AreEqual(0, s.Shop.Count, "pas de comptoir le jeudi soir");
            Assert.AreEqual(1, DayFlow.NightLength(s), "une nuit jusqu'au vendredi");
            DayFlow.Night(s);
            Assert.AreEqual(Phase.Deck, s.Phase, "le vendredi : réaménagement du deck");
            Assert.AreEqual(5, s.Day);
            Assert.AreEqual(0, s.Shop.Count, "plus de comptoir le vendredi");
            // 28 nov. (soir) : le vendredi des achats (à la place de l'atelier) : 3 propositions
            Assert.IsNull(s.Atelier);
            Assert.AreEqual(3, s.Proposals.Count, "une carte spéciale, une amélioration, le ramoneur");
            Assert.AreEqual(3, DayFlow.NightLength(s), "vendredi soir → lundi : 3 jours passent");
            DayFlow.Night(s);
            Assert.AreEqual(Phase.Monday, s.Phase, "le lundi des achats");
            Assert.AreEqual(8, s.Day);
            DayFlow.Night(s);   // depuis le lundi : la semaine s'ouvre
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.AreEqual(9, s.Day, "on rouvre le mardi 10 mars");
            Assert.AreEqual(4, s.Turn, "4e jour ouvert");
            Assert.IsTrue(s.Waiting.Any(t => t.Cas.id == "D11"), "Paul arrive en semaine 2");
        }

        // « fenêtre : N jours du calendrier, apparition comprise » : dernier jour = apparition + N − 1. J+1 = le jour même.
        [Test]
        public void WindowCountsCalendarDaysIncludingSpawnDay()
        {
            var s = New1840(primes: true);
            var peeters = Case(s, "D01");
            Assert.AreEqual(2, peeters.Delai, "Peeters (J+1) présenté mardi : mardi");
            Assert.AreEqual(3, Case(s, "D02").Delai, "Agathe (J+2) : mercredi");
            Assert.AreEqual(7, Case(s, "D13").Delai, "Verhaegen (J+6) : dimanche");

            // Peeters : cavalier Bruxelles–Gand, 2 étapes à vitesse 2 = 1 jour : parti mardi soir, arrivé mardi → à l'heure
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("bru-gan-r")).Ok);
            var fit = RouteBuilder.CheckPax(s, peeters, s.Routes[0]);
            Assert.AreEqual(2, fit.Arrival);
            Assert.IsTrue(fit.OnTime);
            Assert.IsTrue(RouteBuilder.Board(s, peeters, s.Routes[0]).Ok);
            int money = s.Money;
            DayFlow.Evening(s);
            Assert.AreEqual(money + 2 - 2 + 10, s.Money, "billet 2 F au départ, cavalier −2 F, bonus 10 F le soir même");
            Assert.AreEqual(Issue.ATemps, s.Outcomes["D01"]);
            Assert.IsTrue(s.Fates["mar"].Ok, "écho 1960 : Peeters arrivé à temps");

            var c = new CasData { fenetre = 4 };
            Assert.AreEqual(6, c.Echeance(3), "mercredi (jour 3) + 4 − 1 = samedi (jour 6)");
        }

        // Exemple d'Émile (GDD v6) : présenté mercredi, fenêtre 4 → samedi. Parti mercredi soir, il arrive pendant la pause
        // et touche son bonus. Mis sur le banc, il revient lundi, en retard.
        [Test]
        public void EmileLeavesWednesdayAndArrivesDuringThePause()
        {
            var s = New1840(primes: true);
            SkipTo(s, 3);
            var emile = Case(s, "D08");
            Assert.AreEqual(4, emile.Arrived);
            Assert.AreEqual(7, emile.Delai, "au plus tard dimanche");
            Assert.AreEqual("au plus tard dimanche", s.Era.Deadline(emile.Delai));
            // cavalier (vitesse 2) Bruxelles–Lille (3 étapes, 2 jours) puis Lille–Paris (4 étapes, 2 jours) : parti jeudi, arrivée dimanche
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("bru-lil-r")).Ok);
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("lil-par-r")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, emile, s.Routes[0]).Ok);
            int money = s.Money; int fees = s.Routes.SelectMany(r => r.Legs).Select(l => l.Card).Distinct().Where(c => !c.Prepaid).Sum(c => c.Cost);   // 30 nov. : frais pas encore payés le matin
            DayFlow.Evening(s);
            Assert.AreEqual(money - fees, s.Money, "30 nov. : le billet est payé à l'arrivée ; les deux cavaliers (si pas payés le matin)");
            Assert.AreEqual(7, s.Trips.Single().ArrivalDay, "dimanche : à l'heure tout juste (cavalier vitesse 2)");
            DayFlow.Night(s); // → vendredi
            Assert.AreEqual(1, s.Trips.Count, "encore en route le vendredi");
            money = s.Money;
            DayFlow.Night(s); // → lundi (les achats, 28 nov. soir)
            DayFlow.Night(s); // → mardi
            Assert.AreEqual(Issue.ATemps, s.Outcomes["D08"]);
            Assert.AreEqual(money + 14 + 8 + s.MorningMoney, s.Money, "bonus 14 F et billet 8 F gagnés à l'arrivée, pendant la pause");
            Assert.IsTrue(s.Night.Any(l => l.StartsWith(emile.Who + " : à l’heure")));
        }

        [Test]
        public void BenchOverThePauseLosesOneFrancPerNightAndRunsLate()
        {
            var s = New1840(primes: true);
            SkipTo(s, 3);
            var emile = Case(s, "D08");
            Assert.IsTrue(WaitingRoom.ToBench(s, emile).Ok);
            Assert.AreEqual("mardi", WaitingRoom.ComeBack(s));
            DayFlow.Evening(s);
            DayFlow.Night(s);
            DayFlow.Night(s);
            DayFlow.Night(s);   // le lundi des achats (28 nov. soir)
            Assert.AreEqual(9, s.Day);
            Assert.IsTrue(s.Waiting.Contains(emile), "Émile revient mardi");
            Assert.AreEqual(14 - 5, emile.Prime, "5 nuits (jeudi → mardi), −1 F chacune");
            Assert.AreEqual(7, emile.Delai, "le délai ne bouge pas");
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("bru-lil-r")).Ok);
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("lil-par-r")).Ok);
            Assert.IsFalse(RouteBuilder.CheckPax(s, emile, s.Routes[0]).OnTime, "dimanche est passé : en retard");
        }

        [Test]
        public void QueueStaysUntilNextOpenDayByDefault()
        {
            var s = New1840(primes: true);
            Assert.AreEqual("reste", s.P.fileLeSoir);
            var agathe = Case(s, "D02");
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.IsTrue(s.Waiting.Contains(agathe), "pas servie, pas refusée : elle revient le lendemain");
            Assert.AreEqual(5, agathe.Prime, "dans la file, pas de perte de bonus");
            Assert.IsFalse(s.Outcomes.ContainsKey("D02"));
        }

        [Test]
        public void RefuseClosesTheCaseAtOnce()
        {
            var s = New1840();
            var marie = Case(s, "D12");
            int money = s.Money;
            var r = WaitingRoom.Refuse(s, marie);
            Assert.IsTrue(r.Ok);
            StringAssert.Contains("Marie", r.Message, "le texte « refus » du GDD");
            Assert.IsFalse(s.Waiting.Contains(marie));
            Assert.AreEqual(Issue.Refuse, s.Outcomes["D12"]);
            Assert.IsFalse(s.Fates["vdb"].Ok);
            Assert.AreEqual(1, s.Refused);
            DayFlow.Evening(s);
            Assert.AreEqual(money, s.Money, "refus : billet 0, bonus 0");
            Assert.IsFalse(WaitingRoom.ToBench(s, marie).Ok, "pas de banc après un refus");
        }

        // Un trajet qui ne passe pas par sa ville : la personne descend au terminus et y attend une correspondance.
        // Billet encaissé au premier départ ; si personne ne vient la chercher, « mauvaise ville » à la fin (billet gardé, pas de bonus).
        [Test]
        public void WrongCityBecomesATransferThenMauvaiseVilleAtTheEnd()
        {
            var s = New1840();
            var agathe = Case(s, "D02");  // Gand
            var marie = Case(s, "D12");   // Anvers
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("bru-anv-r")).Ok);
            var r = s.Routes[0];
            var fit = RouteBuilder.CheckPax(s, agathe, r);
            Assert.IsTrue(fit.Ok && fit.WrongCity && !fit.OnTime);
            Assert.AreEqual("anv", fit.Dest);
            var b = RouteBuilder.Board(s, agathe, r);
            Assert.IsTrue(b.Ok);
            StringAssert.Contains("CORRESPONDANCE", b.Message);
            Assert.IsFalse(RouteBuilder.Board(s, marie, r).Ok, "le cavalier n'a qu'une place");
            int money = s.Money; int fees = s.Routes.SelectMany(r => r.Legs).Select(l => l.Card).Distinct().Where(c => !c.Prepaid).Sum(c => c.Cost);   // 30 nov. : frais pas encore payés le matin
            DayFlow.Evening(s);
            Assert.AreEqual(money - fees, s.Money, "30 nov. : le billet est payé à l'arrivée ; le cavalier (s'il n'est pas payé le matin)");
            Assert.IsFalse(s.Outcomes.ContainsKey("D02"), "pas encore d'issue : elle attend à Anvers");
            CollectionAssert.Contains(s.Transfers, agathe);
            Assert.AreEqual("anv", agathe.At);
            Assert.IsTrue(s.Night.Any(l => l.Contains("attend sa correspondance pour Gand")));
            while (s.Phase != Phase.End) { if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s); }
            Assert.AreEqual(Issue.MauvaiseVille, s.Outcomes["D02"], "jamais repartie : mauvaise ville");
            Assert.AreEqual(1, s.Astray);
        }

        // La correspondance : le lendemain, un ticket posé depuis la ville où elle attend l'emmène ; le billet n'est pas payé deux fois.
        [Test]
        public void TransferNextDayReachesTheCityOnTime()
        {
            var s = New1840(primes: true);
            var agathe = Case(s, "D02");  // Gand, fenêtre 2 : au plus tard mercredi (jour 3)
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("bru-anv-r")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, agathe, s.Routes[0]).Ok);
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(3, s.Day);
            s.Money = 200;

            var marie = s.Waiting.FirstOrDefault(t => t.Cas.id == "D12");
            var card = InHandOrGive(s, "cavalier");
            var f = RouteBuilder.Check(s, card, s.Era.Troncon("anv-gan-r"));
            Assert.IsTrue(f.Ok && f.Transfer, f.Why);
            Assert.AreEqual("anv", f.From);
            var p = RouteBuilder.Place(s, card, s.Era.Troncon("anv-gan-r"));
            Assert.IsTrue(p.Ok, p.Message);
            var r = s.Routes[0];
            Assert.AreEqual("anv", r.Start);
            CollectionAssert.Contains(r.Pax, agathe, "elle monte d'elle-même dans sa correspondance");
            CollectionAssert.DoesNotContain(s.Transfers, agathe);
            if (marie != null) Assert.IsFalse(RouteBuilder.CheckPax(s, marie, r).Ok, "on ne monte pas à Anvers depuis la salle de Bruxelles");

            int money = s.Money; int fees = s.Routes.SelectMany(r => r.Legs).Select(l => l.Card).Distinct().Where(c => !c.Prepaid).Sum(c => c.Cost);   // 30 nov. : frais pas encore payés le matin
            DayFlow.Evening(s);
            Assert.AreEqual(money - fees + 5 + agathe.Cas.billet, s.Money, "30 nov. : le billet (une seule fois) et le bonus à l'arrivée ; le cavalier");
            Assert.AreEqual(Issue.ATemps, s.Outcomes["D02"]);
        }

        // On peut préparer la correspondance avant que le premier trajet arrive : elle part le soir qui suit l'arrivée.
        [Test]
        public void TransferPlannedBeforeArrivalLeavesAfterIt()
        {
            var s = New1840();
            var agathe = Case(s, "D02");
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "messager"), s.Era.Troncon("bru-anv-r")).Ok); // 2 jours : arrive mercredi
            Assert.IsTrue(RouteBuilder.Board(s, agathe, s.Routes[0]).Ok);
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(3, agathe.Ready, "arrive à Anvers mercredi soir");
            var f = RouteBuilder.Check(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("anv-gan-r"));
            Assert.IsTrue(f.Ok, f.Why);
            Assert.AreEqual(4, f.Dep, "la correspondance part jeudi soir");
            var np = RouteBuilder.Check(s, InHandOrGive(s, "cavalier"), s.Era.Troncon("nam-par-r"));
            Assert.IsTrue(np.Ok && !np.Transfer, "24 nov. : un morceau à part, posé loin de Bruxelles (personne n'y monte)");
        }

        [Test]
        public void RouteThroughTheCityDropsThePassengerThere()
        {
            var s = New1840();
            var agathe = Case(s, "D02");  // Gand
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "messager"), s.Era.Troncon("bru-gan-r")).Ok);
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "messager"), s.Era.Troncon("gan-ost-r")).Ok);
            var r = s.Routes[0];
            Assert.IsTrue(RouteBuilder.Board(s, agathe, r).Ok);
            Assert.AreEqual("gan", RouteBuilder.StopCity(r, agathe));
            Assert.AreEqual(1, RouteBuilder.Seats(r, 0));
            Assert.AreEqual(0, RouteBuilder.Seats(r, 1), "elle descend à Gand");
        }

        // Les groupes partent toujours entiers : 6 fileuses, 6 places sur tout le trajet, sinon personne.
        [Test]
        public void GroupsAlwaysTravelWhole()
        {
            var s = New1840();
            SkipTo(s, 4);
            var fileuses = Case(s, "D06");
            Assert.AreEqual(6, fileuses.Places);
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "diligence"), s.Era.Troncon("bru-gan-r")).Ok);
            var b = RouteBuilder.Board(s, fileuses, s.Routes[0]);
            Assert.IsFalse(b.Ok, "3 places : personne ne part");
            StringAssert.Contains("Il faut 6 places", b.Message);   // 30 nov. (soir) : « Il faut 6 places, Diligence n'en a que 3. »
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "train"), s.Era.Troncon("bru-gan-t")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, fileuses, s.Routes[1]).Ok, "le train a 6 places");
        }

        // Fin du dernier jour : ceux qui attendent sont « refusés » ; les trajets en route vont jusqu'au bout, bonus compris.
        [Test]
        public void LastDayRefusesWaitingButTripsArrive()
        {
            var s = New1840();
            SkipTo(s, 9);
            Assert.AreEqual(18, s.Day, "jeudi 19 mars");
            Assert.IsTrue(s.LastTurn);
            var lucie = Case(s, "D27");   // Anvers, fenêtre 2
            var oscar = Case(s, "D28");   // Ostende
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "messager"), s.Era.Troncon("bru-anv-r")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, lucie, s.Routes[0]).Ok);
            Assert.IsTrue(WaitingRoom.ToBench(s, oscar).Ok);
            int waiting = s.Waiting.Count, refusedBefore = s.Refused;
            DayFlow.Evening(s);
            Assert.AreEqual(0, s.Waiting.Count, "plus personne n'attend");
            Assert.AreEqual(Issue.Refuse, s.Outcomes["D28"], "Oscar, sur le banc : refusé");
            Assert.AreEqual(waiting, s.Refused - refusedBefore, "tous ceux qui attendaient, banc et file compris");
            Assert.AreEqual(1, s.Trips.Count, "Lucie est en route (messager : 2 jours)");
            DayFlow.Night(s);
            Assert.AreEqual(Phase.Deck, s.Phase, "vendredi : dernier réaménagement du deck avant 1960");
            Assert.AreEqual(Issue.ATemps, s.Outcomes["D27"], "arrivée vendredi, à l'heure (fenêtre 2 : jeudi ou vendredi)");
            DayFlow.Night(s);
            Assert.AreEqual(Phase.End, s.Phase);
            Assert.IsNotNull(s.World);
        }

        [Test]
        public void TripStillOnTheRoadAfterTheLastDayEndsTheEpoch()
        {
            var s = New1840();
            SkipTo(s, 9);
            var oscar = Case(s, "D28");   // Ostende, fenêtre 2 : vendredi
            // messagers (vitesse 1, 29 nov.) Bruxelles–Gand (2 j) puis Gand–Ostende (2 j depuis P6) : arrivée le jour 21, en retard
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "messager"), s.Era.Troncon("bru-gan-r")).Ok);
            Assert.IsTrue(RouteBuilder.Place(s, InHandOrGive(s, "messager"), s.Era.Troncon("gan-ost-r")).Ok, "pas de limite de date pour prolonger");
            Assert.IsTrue(RouteBuilder.Board(s, oscar, s.Routes[0]).Ok);
            DayFlow.Evening(s);
            DayFlow.Night(s);
            Assert.AreEqual(Phase.Deck, s.Phase);
            Assert.AreEqual(2, DayFlow.NightLength(s), "du vendredi 20 au dimanche 22 : jusqu'à l'arrivée d'Oscar");
            DayFlow.Night(s);
            Assert.AreEqual(Phase.End, s.Phase);
            Assert.AreEqual(21, s.Day);
            Assert.AreEqual(Issue.EnRetard, s.Outcomes["D28"]);
        }

        // ---------------------------------------------------------------- le deck de 1840 (23 nov.)

        static string Key(Card c) => c.Kind == CardKind.Transport ? c.T.cle : c.Kind == CardKind.Action ? c.A.cle : c.Name;

        static GameState ToThursday(GameState s = null)
        {
            s = s ?? New1840(atelier: true);   // l'ancien atelier (28 nov. soir : remplacé en 1840 par le vendredi des achats)
            do { if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s); } while (s.Phase != Phase.Deck);
            return s;
        }

        [Test]
        public void StartingDeck1840TwoOfEachCommonPlusRareAndAction()
        {
            // deck modeste (28 nov. soir) : 2 messagers, 2 cavaliers, 2 malles-postes, 1 diligence, 1 voilier ; rien qui fume, ni rare au hasard ni action
            var d = RealData();
            for (int seed = 1; seed <= 20; seed++)
            {
                var s = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), seed);
                var keys = s.Deck.Select(Key).OrderBy(k => k).ToList();
                CollectionAssert.AreEqual(new[] { "cavalier", "cavalier", "diligence", "malle", "messager", "voilier" }, keys, "29 nov. : 6 tickets");
                Assert.IsTrue(s.Deck.All(c => c.Smoke == 0), "rien qui fume");
                Assert.AreEqual(0, s.Deck.Count(c => c.Kind == CardKind.Action), "pas de carte action");
            }
            Assert.AreEqual(0, GameDataLoader.Validate(d).Count(w => w.Contains("deck")), string.Join("\n", GameDataLoader.Validate(d)));
        }

        [Test]
        public void ThursdayPurgeOrUpgradeThenAddOneOfThree()
        {
            var s = ToThursday();
            var w = s.Atelier;
            Assert.AreEqual(3, w.Picks.Select(Key).Distinct().Count(), "3 cartes différentes");
            Assert.AreEqual(2, w.Picks.Count(c => c.T.rarete == "rare"), "2 rares");
            Assert.AreEqual(1, w.Picks.Count(c => c.T.rarete == "commune"), "1 commune");
            int n = s.Deck.Count;
            var cav = s.Deck.First(c => Key(c) == "cavalier");
            Assert.IsTrue(DayFlow.Purge(s, cav).Ok, "épurer : le joueur choisit la carte");
            Assert.AreEqual(n - 1, s.Deck.Count);
            Assert.IsFalse(s.Deck.Contains(cav) || s.Draw.Contains(cav) || s.Discard.Contains(cav));
            Assert.IsFalse(DayFlow.StartUpgrade(s).Ok, "épurer OU améliorer");
            Assert.IsFalse(DayFlow.Purge(s, s.Deck[0]).Ok, "une seule carte épurée");
            var pick = w.Picks[1];
            Assert.IsTrue(DayFlow.Pick(s, pick).Ok);
            Assert.IsFalse(DayFlow.Pick(s, w.Picks[0]).Ok, "une seule carte ajoutée");
            Assert.AreEqual(n, s.Deck.Count);
            Assert.IsTrue(s.Available.Contains(pick), "la carte ajoutée est disponible (main choisie : pas de défausse)");
            int money = s.Money;
            DayFlow.Night(s);
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.IsNull(s.Atelier);
            Assert.AreEqual(money + s.MorningMoney, s.Money, "l'atelier ne coûte rien");

            // la semaine suivante : améliorer
            ToThursday(s);
            Assert.IsTrue(DayFlow.StartUpgrade(s).Ok);
            var up = s.Atelier.ToUpgrade;
            Assert.IsTrue(s.Deck.Contains(up) && up.Kind == CardKind.Transport, "une carte de transport du deck, au hasard");
            var wrong = Mod.All.First(m => !up.ModChoices.Contains(m));
            Assert.IsFalse(DayFlow.ApplyUpgrade(s, wrong).Ok, "seulement l'un de ses 2 effets");
            Assert.IsTrue(DayFlow.ApplyUpgrade(s, up.ModChoices[1]).Ok);
            CollectionAssert.AreEqual(new[] { up.ModChoices[1] }, up.Mods);
            Assert.IsFalse(DayFlow.ApplyUpgrade(s, up.ModChoices[0]).Ok, "une amélioration par jeudi");
            Assert.IsFalse(DayFlow.Purge(s, s.Deck[0]).Ok, "améliorer OU épurer");
        }

        [Test]
        public void UpgradesChangeTheNumbers()
        {
            var s = New1840();
            var cav = InHandOrGive(s, "cavalier");
            var edge = s.Era.troncons.First(e => e.type == "road" && s.EdgeOpen(e) && RouteBuilder.LegDays(e.longueur, 2) > RouteBuilder.LegDays(e.longueur, 3));   // cavalier vitesse 2 (deck modeste)
            int before = RouteBuilder.Check(s, cav, edge).Days;
            cav.Mods.Add(Mod.Vitesse);
            Assert.AreEqual(3, cav.Speed, "cavalier +1 vitesse = vitesse 3 (la valeur de P6)");
            Assert.AreEqual(RouteBuilder.LegDays(edge.longueur, 3), RouteBuilder.Check(s, cav, edge).Days);
            Assert.Less(RouteBuilder.Check(s, cav, edge).Days, before, "−1 jour");
            cav.Mods.Add(Mod.Cout);
            Assert.AreEqual(1, cav.Cost, "2 F − 1");
            Assert.IsFalse(DayFlow.Upgradable(s).Contains(cav), "2 emplacements : la carte est pleine");

            var c2 = DayFlow.MakeCard(s, "cavalier");
            c2.Mods.Add(Mod.Cout);
            Assert.AreEqual(1, c2.Cost, "2 F − 1");
            c2.Mods.Add(Mod.Cout); c2.Mods.Add(Mod.Cout);
            Assert.AreEqual(0, c2.Cost, "jamais moins de 0 F");

            var train = DayFlow.MakeCard(s, "train");
            train.Mods.Add(Mod.Fumee); train.Mods.Add(Mod.Fumee);
            Assert.AreEqual(0, train.Smoke, "un train amélioré 2 fois en −1 polluant ne fume plus");
            var mes = DayFlow.MakeCard(s, "cavalier");
            mes.Mods.Add(Mod.Places);
            Assert.AreEqual(2, mes.Seats);
        }

        [Test]
        public void TelegraphePeeksTwoAndKeepsOne()
        {
            var s = New1840(pioche: true);
            // 28 nov. (soir) : le Télégraphe de 1840 ramène un véhicule ; l'effet « regarder 2 cartes » reste dans le code (1960, 2020)
            var tg = s.MakeAction(new ActionData { cle = "telegraphe", nom = "Télégraphe", effet = "peek", rarete = "commune" });
            s.Deck.Add(tg); s.AddToHand(tg);
            for (int i = 0; i < 4; i++) { var c = DayFlow.MakeCard(s, "cavalier"); s.Deck.Add(c); s.Draw.Add(c); }   // 29 nov. : le deck de départ est plus petit
            int pile = s.Draw.Count;
            Assert.IsTrue(DayFlow.PlayAction(s, tg).Ok);
            Assert.AreEqual(2, s.Peek.Count, "on regarde 2 cartes");
            Assert.AreEqual(pile - 2, s.Draw.Count);
            Assert.IsFalse(DayFlow.PlayAction(s, InHandOrGiveAction(s, "express")).Ok, "il faut d'abord choisir");
            var keep = s.Peek[1];
            var other = s.Peek[0];
            int hand = s.Hand.Count;
            Assert.IsTrue(DayFlow.ChoosePeek(s, keep).Ok);
            Assert.AreEqual(0, s.Peek.Count);
            Assert.IsTrue(s.Hand.Contains(keep));
            Assert.IsTrue(s.Discard.Contains(other) && s.Discard.Contains(tg));
            Assert.AreEqual(hand + 1, s.Hand.Count, "la carte gardée va en main");
        }

        [Test]
        public void PorteVoixGivesOnePersonOneMoreDay()
        {
            var s = New1840();
            var pv = InHandOrGiveAction(s, "portevoix");
            var t = s.Waiting[0];
            int delai = t.Delai, money = s.Money;
            Assert.IsTrue(DayFlow.NeedsTarget(pv));
            Assert.IsFalse(DayFlow.PlayAction(s, pv).Ok, "il faut une personne");
            Assert.IsTrue(s.Hand.Contains(pv));
            Assert.IsTrue(DayFlow.PlayAction(s, pv, t).Ok);
            Assert.AreEqual(delai + 1, t.Delai);
            Assert.AreEqual(money - pv.Cost, s.Money);
            Assert.IsFalse(s.Hand.Contains(pv), "jouée, elle quitte la main");
        }

        // Partie automatique : un robot simple joue chaque époque, avec chaque deck et chaque variante.
        // Il sert à vérifier qu'aucune partie ne plante ; il servira ensuite à l'équilibrage.
        [Test]
        public void RobotPlaysEveryEra()
        {
            var d = RealData();
            foreach (var era in d.epoques)
                foreach (var deck in era.decks)
                    foreach (var v in new[] { "ok", "ko" })
                    {
                        var variants = era.familles.ToDictionary(f => f.cle, f => v);
                        var s = DayFlow.NewGame(d, era.id, deck.nom, variants, 7);
                        Robot.Play(s);
                        Assert.AreEqual(Phase.End, s.Phase, era.id + " " + deck.nom);
                        Assert.AreEqual(0, s.Trips.Count, era.id + " : tous les trajets sont arrivés");
                        Assert.AreEqual(0, s.Waiting.Count, era.id + " : plus personne n'attend");
                        TestContext.WriteLine(era.id + " · " + deck.nom + " · " + v + " : " + s.Money + " F, " + s.Delivered + " à l'heure, " + s.Late + " en retard, "
                            + s.Refused + " refusés, " + s.Lost + " repartis, " + s.SuieCount + " Suie");
                    }
        }

        // Playtest du 26 nov. (caisse 27 F, registre +11 F) : le registre explique la caisse au franc près, à tout moment.
        // Arrivées (billet − frais + bonus) + argent du matin + partis pas encore arrivés + primes, actions, achats = caisse.
        [Test]
        public void RegisterExplainsTheCash()
        {
            var d = RealData();
            foreach (var era in d.epoques)
                foreach (int stopDay in new[] { 4, 9, 99 })
                {
                    var s = DayFlow.NewGame(d, era.id, era.decks.Count > 0 ? era.decks[0].nom : "Le bureau", era.familles.ToDictionary(f => f.cle, f => "ok"), 7);
                    Robot.Play(s, x => x.Phase == Phase.Day && x.Day >= stopDay);
                    foreach (var e in s.Carnet) e.Shown = true;
                    int arrivals = s.Carnet.Sum(e => e.Total);
                    int explained = arrivals + GameView.CashLines(s).Sum(l => l.amount);
                    Assert.AreEqual(s.Money, explained, era.id + ", jour " + s.Day + " : " + string.Join(" ; ", GameView.CashLines(s).Select(l => l.label + " " + l.amount)) + " ; arrivées " + arrivals);
                    // à la fin, tout le monde est arrivé : les billets, les frais et les bonus de la caisse sont ceux du registre
                    // (les frais ne sont ni comptés deux fois ni oubliés)
                    if (s.Phase == Phase.End)
                        Assert.AreEqual(arrivals, s.Ledgered(Caisse.Billets) + s.Ledgered(Caisse.Frais) + s.Ledgered(Caisse.Bonus), era.id + " : fin de partie");
                }
        }

        static Card Give(GameState s, string key)
        {
            var c = DayFlow.MakeCard(s, key);
            s.Deck.Add(c);
            s.Hand.Add(c);
            return c;
        }

        // D (refonte de 1840) : 5 cartes en main ; le trombone garde une carte pour le lendemain, les autres partent à la défausse.
        [Test]
        public void HandOfFiveAndOneKeptCard()
        {
            var s = New1840(pisteD: true);
            Assert.AreEqual(5, s.Hand.Count, "la main de 1840 a 5 cartes");
            var kept = s.Hand.First(c => c.Playable);
            var other = s.Hand.First(c => c != kept);
            Assert.IsTrue(DayFlow.Keep(s, kept).Ok);
            Assert.IsTrue(DayFlow.Keep(s, s.Hand.First(c => c != kept && c.Playable)).Ok, "un deuxième trombone…");
            Assert.AreEqual(1, s.Kept.Count, "… remplace le premier (1 carte gardée)");
            DayFlow.Keep(s, kept);
            Assert.IsTrue(s.Kept.Contains(kept));
            DayFlow.Evening(s);
            Assert.AreEqual(new[] { kept }, s.Hand.ToArray(), "le soir, seule la carte gardée reste en main");
            Assert.IsTrue(s.Discard.Contains(other));
            DayFlow.Night(s);
            Assert.AreEqual(Phase.Day, s.Phase);
            Assert.IsTrue(s.Hand.Contains(kept), "elle est encore là le lendemain");
            Assert.AreEqual(5, s.Hand.Count, "on pioche jusqu'à 5");
            Assert.AreEqual(0, s.Kept.Count, "le trombone est à remettre chaque jour");
        }

        // ---------------------------------------------------------------- choisir sa main (28 nov.)

        static void NextMorning(GameState s)
        {
            DayFlow.Evening(s);
            DayFlow.Night(s);
            if (s.Phase == Phase.Deck) DayFlow.Night(s);
        }

        // Le matin, la main se compose dans tout le deck : 1 Suie = 1 carte au hasard ; la Suie ne prend pas de place dans la main.
        [Test]
        public void MorningHandIsChosenAndSuieDealsAtRandom()
        {
            var s = New1840();
            Assert.IsTrue(s.ChosenHand);
            Assert.AreEqual(0, s.Draw.Count + s.Discard.Count, "plus de pioche ni de défausse");
            Assert.AreEqual(0, s.SuieCount);
            Assert.AreEqual(0, s.Hand.Count, "sans Suie, rien n'est tiré au hasard");
            Assert.IsTrue(s.Composing, "guichet fermé : on compose sa main");
            Assert.AreEqual(s.HandSize, s.HandTarget);
            Assert.AreEqual(4, s.HandSize, "29 nov. : une main de 4");
            Assert.IsFalse(DayFlow.OpenCounter(s).Ok, "main vide : on ne peut pas ouvrir");
            var picks = s.Available.Take(s.HandSize).ToList();
            foreach (var c in picks) Assert.IsTrue(DayFlow.TakeInHand(s, c).Ok);
            Assert.IsFalse(DayFlow.TakeInHand(s, s.Available.FirstOrDefault()).Ok, "4 cartes au plus");
            Assert.IsTrue(DayFlow.PutBack(s, picks[0]).Ok, "une carte choisie se repose");
            Assert.IsTrue(s.Available.Contains(picks[0]));
            // 29 nov. (soir, Sophie) : avec 3 tickets sur 4, on pourrait déjà ouvrir le guichet (pas fait ici : on complète la main)
            Assert.IsTrue(DayFlow.TakeInHand(s, picks[0]).Ok);
            Assert.IsTrue(DayFlow.OpenCounter(s).Ok);
            Assert.IsFalse(s.Composing);
            Assert.IsFalse(DayFlow.TakeInHand(s, s.Available.FirstOrDefault()).Ok, "on ne change pas sa main pendant la journée");

            // 3 Suie : 3 cartes au hasard le lendemain, qui ne se reposent pas ; le soir, tout revient dans le deck
            for (int i = 0; i < 3; i++) s.Gain(s.MakeSuie());
            int deck = s.Deck.Count;
            NextMorning(s);
            Assert.AreEqual(deck, s.Deck.Count);
            Assert.AreEqual(3, s.Hand.Count);
            Assert.AreEqual(3, s.AtRandom.Count);
            Assert.IsTrue(s.Hand.All(c => c.Playable), "pas de carte Suie dans la main");
            Assert.IsFalse(DayFlow.PutBack(s, s.Hand[0]).Ok, "une carte tirée au hasard reste");
            Assert.IsTrue(s.Composing);

            // autant de Suie que de places (ou plus) : toute la main est tirée au hasard, il n'y a rien à choisir
            for (int i = 0; i < 4; i++) s.Gain(s.MakeSuie());
            NextMorning(s);
            Assert.AreEqual(s.HandTarget, s.Hand.Count);
            Assert.AreEqual(s.Hand.Count, s.AtRandom.Count);
            Assert.IsFalse(s.Composing);
        }

        // Un ticket parti avec son véhicule revient le matin qui suit l'arrivée, et (30 nov., Sophie) pas avant le premier matin de la
        // semaine suivante ; moins de cartes disponibles : main plus petite.
        [Test]
        public void TicketComesBackTheMorningAfterItsVehicleArrives()
        {
            var s = New1840();
            s.Waiting.Clear();
            var dil = s.Deck.FirstOrDefault(c => c.Kind == CardKind.Transport && c.T.cle == "diligence") ?? DayFlow.MakeCard(s, "diligence");
            if (!s.Deck.Contains(dil)) s.Deck.Add(dil);
            Assert.IsTrue(DayFlow.TakeInHand(s, dil).Ok);
            // la ville la plus lointaine qu'elle peut servir
            Traveler far = null; TicketOffer best = null;
            foreach (var c in s.Era.cas.Where(x => x.places <= dil.Seats).GroupBy(x => x.ville).Select(g => g.First()))
            {
                var t = new Traveler { Uid = s.NextUid(), Cas = c, Prime = 0, Arrived = s.Day, Delai = s.Day + 20 };
                var o = RouteBuilder.OfferFor(s, dil, t);
                if (o != null && o.Ok && (best == null || o.Arrival > best.Arrival)) { far = t; best = o; }
            }
            Assume.That(best != null && best.Arrival > s.Day, "une ville à plus d'un jour en diligence");
            s.Waiting.Add(far);
            Assert.IsTrue(RouteBuilder.PlaceFor(s, dil, far).Ok);
            int start = s.Day, wk = s.WeekOf(s.OpenDays.IndexOf(start) + 1);
            int nextWeek = s.OpenDays.Where((d, i) => s.WeekOf(i + 1) > wk).DefaultIfEmpty(-1).First();
            int back = nextWeek < 0 ? best.Arrival + 1 : System.Math.Max(best.Arrival + 1, nextWeek);
            DayFlow.Evening(s);
            Assert.AreEqual(back, s.BackDay(dil), "revient au premier matin de la semaine suivante (ou le lendemain de son arrivée, si c'est plus tard)");
            Assert.IsFalse(s.Hand.Contains(dil));
            Assert.AreEqual(0, s.Discard.Count);
            DayFlow.Night(s);
            if (s.Phase == Phase.Deck) DayFlow.Night(s);
            Assert.AreEqual(s.Day < back, !s.Available.Contains(dil), "en route : pas disponible");
            while (s.Day < back && s.Phase != Phase.End) NextMorning(s);
            if (s.Phase != Phase.End) Assert.IsTrue(s.Available.Contains(dil) || s.Hand.Contains(dil), "revenu");

            // moins de 5 cartes disponibles : la main est plus petite
            var small = New1840();
            foreach (var c in small.Deck.Where(c => c.Playable).Skip(3).ToList()) small.Remove(c);
            Assert.AreEqual(3, small.HandTarget);
            foreach (var c in small.Available.ToList()) DayFlow.TakeInHand(small, c);
            Assert.IsTrue(DayFlow.OpenCounter(small).Ok, "3 cartes suffisent");
        }

        // D : un trajet posé sans passager reste sur la carte, sans rien payer ; il part (et se paie) le soir où quelqu'un y monte.
        [Test]
        public void EmptyRouteStaysUntilSomeoneBoards()
        {
            var s = New1840(pisteD: true);
            s.Waiting.Clear();
            var cav = Give(s, "cavalier");
            Assert.IsTrue(RouteBuilder.Place(s, cav, s.Era.Troncon("bru-gan-r")).Ok);
            int money = s.Money;
            DayFlow.Evening(s);
            Assert.AreEqual(1, s.Routes.Count, "le trajet vide reste sur la carte");
            Assert.AreEqual(money, s.Money, "il ne coûte rien");
            Assert.IsTrue(s.Hand.Contains(cav) && !s.Discard.Contains(cav), "son ticket reste sur la carte, hors de la défausse");
            DayFlow.Night(s);
            Assert.AreEqual(1, s.Routes.Count);
            Assert.AreEqual(s.Day, s.Routes[0].StartDay, "il partira ce soir");
            Assert.AreEqual(5, s.FreeHand.Count(), "le ticket posé ne compte pas dans la main");
            var c = s.Era.cas.First(x => x.ville == "gan");
            var t = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = s.Day + 3 };
            s.Waiting.Add(t);
            Assert.IsTrue(RouteBuilder.Board(s, t, s.Routes[0]).Ok);
            money = s.Money;
            DayFlow.Evening(s);
            Assert.AreEqual(0, s.Routes.Count, "il est parti");
            Assert.AreEqual(money + c.billet - cav.Cost + t.Prime, s.Money, "billet encaissé, ticket payé (arrivé le soir même, à l'heure)");
            Assert.IsTrue(s.Discard.Contains(cav));
            // on peut toujours retirer un trajet qui attend : son ticket revient dans la main
            var cav2 = Give(s, "cavalier");
            Assert.IsTrue(RouteBuilder.Place(s, cav2, s.Era.Troncon("bru-gan-r")).Ok);
            Assert.IsTrue(RouteBuilder.Cut(s, s.Routes[0], 0).Ok);
            Assert.IsTrue(s.FreeHand.Contains(cav2));
        }

        // Finitions du 27 nov., bloc 1 (le voyageur d'abord) : avec un voyageur choisi, un clic sur un ticket possible pose le
        // plus court chemin jusqu'à sa ville et le fait monter ; un ticket impossible ne pose rien et dit pourquoi.
        [Test]
        public void ClickTicketForChosenTraveler()
        {
            var s = New1840();
            s.Waiting.Clear();
            Traveler Visitor(string city, int minPlaces = 1)
            {
                var c = s.Era.cas.First(x => x.ville == city && System.Math.Max(1, x.places) >= minPlaces);
                var t = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = s.Day + 3 };
                s.Waiting.Add(t);
                return t;
            }
            var gand = Visitor("gan");
            var cav = Give(s, "cavalier");
            var o = RouteBuilder.OfferFor(s, cav, gand);
            Assert.IsTrue(o.Ok, o.Why);
            Assert.AreEqual("bru", o.Fit.From);
            Assert.AreEqual("gan", o.Fit.To);
            Assert.AreEqual(1, o.Fit.Path.Count, "le plus court chemin : Bruxelles – Gand");
            Assert.IsTrue(o.OnTime);
            Assert.IsTrue(RouteBuilder.PlaceFor(s, cav, gand).Ok);
            Assert.AreEqual(1, s.Routes.Count);
            Assert.IsTrue(s.Routes[0].Pax.Contains(gand), "le voyageur est monté");
            Assert.IsFalse(s.Waiting.Contains(gand));
            Assert.AreEqual(o.Arrival, RouteBuilder.Arrival(s, s.Routes[0], "gan"), "il arrive le jour écrit sur le ticket");

            // impossible : pas d'eau vers Paris ; rien n'est posé
            var paris = Visitor("par");
            var voi = Give(s, "voilier");
            var no = RouteBuilder.OfferFor(s, voi, paris);
            Assert.IsFalse(no.Ok);
            StringAssert.StartsWith("pas d’eau vers", no.Why);
            Assert.IsFalse(RouteBuilder.PlaceFor(s, voi, paris).Ok);
            Assert.AreEqual(1, s.Routes.Count, "un ticket impossible ne pose rien");
            Assert.IsTrue(s.Waiting.Contains(paris));
            Assert.IsTrue(s.FreeHand.Contains(voi));

            // impossible : un groupe trop grand pour le ticket
            var group = s.Era.cas.Any(x => x.places >= 2) ? Visitor(s.Era.cas.First(x => x.places >= 2).ville, 2) : null;
            if (group != null)
            {
                var one = Give(s, "cavalier");
                Assume.That(one.Seats < group.Places);
                var g = RouteBuilder.OfferFor(s, one, group);
                Assert.IsFalse(g.Ok);
                Assert.AreEqual(RouteBuilder.Places(one.Seats) + " : il en faut " + group.Places, g.Why);
            }
        }

        // Finitions du 27 nov., bloc 3 : le bénéfice écrit sous le véhicule est bien ce que la caisse encaisse, une fois le
        // voyageur arrivé (billet et frais au départ, bonus à l'arrivée).
        [Test]
        public void ProfitShownIsWhatTheCashGets()
        {
            var s = New1840();
            s.Waiting.Clear();
            var c = s.Era.cas.First(x => x.ville == "gan" && x.prime > 0);
            var t = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = s.Day + 3 };
            s.Waiting.Add(t);
            var cav = Give(s, "cavalier");
            Assert.IsTrue(RouteBuilder.PlaceFor(s, cav, t).Ok);
            int shown = RouteBuilder.Profit(s, s.Routes[0], out int billets, out int bonus, out int frais);
            Assert.AreEqual(c.billet, billets);
            Assert.AreEqual(t.Prime, bonus, "à l'heure : le bonus compte");
            Assert.AreEqual(cav.Cost, frais);
            int Flows() => s.Ledgered(Caisse.Billets) + s.Ledgered(Caisse.Frais) + s.Ledgered(Caisse.Bonus);
            int before = Flows();
            Assert.AreEqual(s.Day, RouteBuilder.Arrival(s, s.Routes[0], "gan"), "Bruxelles – Gand à cheval : arrivé le soir même");
            DayFlow.Evening(s);
            if (s.Trips.Count > 0) DayFlow.Night(s);
            Assert.AreEqual(0, s.Trips.Count, "le voyageur est arrivé");
            Assert.AreEqual(shown, Flows() - before, "billets + bonus − frais : la caisse a reçu le bénéfice prévu");
        }

        // A (refonte de 1840) : « Attendez un peu » est retiré ; le soir, qui ne peut plus arriver à l'heure part (refusé),
        // les autres restent pour le lendemain, et le banc garde ceux qu'on y a mis.
        [Test]
        public void WholeDayAtTheCounter()
        {
            var s = New1840();
            s.Waiting.Clear();
            Traveler Make(string id, int delai)
            {
                var c = s.Era.cas.First(x => x.id == id);
                var t = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = delai };
                s.Waiting.Add(t);
                return t;
            }
            var late = Make("D01", s.Day);         // ne peut plus être à l'heure demain
            var fine = Make("D02", s.Day + 3);
            var benched = Make("D03", s.Day);
            Assert.IsFalse(WaitingRoom.Wait(s, late).Ok, "plus de « Attendez un peu »");
            Assert.IsTrue(WaitingRoom.ToBench(s, benched).Ok);
            DayFlow.Evening(s);
            Assert.IsFalse(s.Waiting.Contains(late), "date passée : il part");
            Assert.AreEqual(Issue.Refuse, s.Outcomes[late.Cas.cle]);
            Assert.IsTrue(s.Waiting.Contains(fine), "les autres restent pour demain");
            Assert.IsTrue(s.Waiting.Contains(benched), "le banc garde ceux qu'on y a mis");
        }

        // B (refonte de 1840) : le canal de Willebroek, de Bruxelles à Anvers : le voilier peut partir de Bruxelles.
        [Test]
        public void CanalFromBrusselsToAntwerp()
        {
            var s = New1840();
            var e = s.Era.Troncon("bru-anv-s");
            Assert.IsNotNull(e);
            Assert.AreEqual("sea", e.type);
            var v = Give(s, "voilier");
            Assert.IsTrue(RouteBuilder.CityFits(s, v).Any(f => f.From == "bru" && f.To == "anv"), "le voilier va de Bruxelles à Anvers");
            Assert.IsTrue(RouteBuilder.Place(s, v, e).Ok);
            Assert.AreEqual("anv", s.Routes[0].End);
            // Bruxelles → Anvers → Londres, rien que par l'eau
            var v2 = Give(s, "voilier");
            Assert.IsTrue(RouteBuilder.Place(s, v2, s.Era.Troncon("anv-lon-s")).Ok);
            Assert.AreEqual("lon", s.Routes[0].End);
        }

        // Refonte de 1840, essai 1 (26 nov.) : le robot joue 1840 avec les règles d'avant, puis avec chaque piste, puis avec
        // A + B + D. Rien n'est vérifié : le test écrit la part de voyageurs arrivés à l'heure, l'argent et la Suie de fin.
        [Test]
        public void RobotCompares1840BeforeAndAfter()
        {
            var configs = new (string name, bool a, bool b, bool d)[]
            {
                ("avant", false, false, false), ("A seul", true, false, false), ("B seul", false, true, false),
                ("D seul", false, false, true), ("A + B + D", true, true, true)
            };
            const int games = 60;
            foreach (var cf in configs)
            {
                double onTime = 0, served = 0, money = 0, suie = 0, presented = 0;
                for (int seed = 1; seed <= games; seed++)
                {
                    var d = RealData();
                    var era = d.Epoque("1840");
                    era.comptoirEntier = cf.a;
                    if (!cf.b) era.troncons.RemoveAll(e => e.cle == "bru-anv-s");
                    era.main = cf.d ? 5 : 0;
                    era.cartesGardees = cf.d ? 1 : 0;
                    era.trajetsRestent = cf.d;
                    var s = DayFlow.NewGame(d, "1840", "Le bureau", era.familles.ToDictionary(f => f.cle, f => "ok"), seed);
                    Robot.Play(s);
                    Assert.AreEqual(Phase.End, s.Phase, cf.name + ", partie " + seed);
                    presented += s.Presented.Count;
                    onTime += s.Delivered;
                    served += s.Delivered + s.Late;
                    money += s.Money;
                    suie += s.SuieCount;
                }
                TestContext.WriteLine("ROBOT 1840 · " + cf.name + " : " + (100 * onTime / presented).ToString("0") + " % à l’heure, "
                    + (100 * served / presented).ToString("0") + " % servis (à l’heure ou en retard), " + (money / games).ToString("0.0") + " F à la fin, "
                    + (suie / games).ToString("0.0") + " Suie, " + (presented / games).ToString("0.0") + " voyageurs par partie");
            }
        }
    }

    // Robot glouton : pour chaque voyageur, essaie un trajet direct depuis Bruxelles avec la carte la plus rapide de la main.
    public static class Robot
    {
        public static void Play(GameState s, System.Func<GameState, bool> stop = null)
        {
            int guard = 0;
            while (s.Phase != Phase.End && guard++ < 100)
            {
                if (stop != null && stop(s)) return;
                if (s.Phase == Phase.Day)
                {
                    DayFlow.AutoCompose(s);   // main choisie (28 nov.) : composer sa main après avoir lu les bordereaux
                    foreach (var a in s.Hand.Where(c => c.Kind == CardKind.Action && c.A.effet == "draw").ToList()) DayFlow.PlayAction(s, a);
                    foreach (var t in s.Waiting.OrderByDescending(x => x.Prime).ToList())
                    {
                        var r = s.Routes.FirstOrDefault(x => RouteBuilder.Serves(x, t) && RouteBuilder.CheckPax(s, t, x).Ok);
                        if (r == null)
                        {
                            var edge = s.Era.troncons.FirstOrDefault(e => e.Touche("bru") && e.Autre("bru") == t.Ville &&
                                s.Hand.Any(c => RouteBuilder.Check(s, c, e).Ok));
                            if (edge != null)
                            {
                                var card = s.Hand.Where(c => RouteBuilder.Check(s, c, edge).Ok).OrderByDescending(c => c.T.vitesse).First();
                                RouteBuilder.Place(s, card, edge);
                                r = s.Routes.Last();
                            }
                            else
                            {
                                // sinon, un ticket qui va de Bruxelles à sa ville en plusieurs tronçons, le plus tôt arrivé
                                var best = s.FreeHand.Where(c => c.Kind == CardKind.Transport).SelectMany(c => RouteBuilder.CityFits(s, c)
                                        .Where(f => f.Route == null && f.From == "bru" && f.To == t.Ville && !f.Locked).Select(f => (c, f)))
                                    .OrderBy(x => x.f.Dep + x.f.Days).FirstOrDefault();
                                if (best.c != null && RouteBuilder.PlaceFit(s, best.c, best.f).Ok)
                                    r = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == best.c));
                            }
                            // personne pour elle aujourd'hui : sur le banc (comptoir entier : seulement si elle ne peut plus être à l'heure)
                            if (r == null)
                            {
                                if (!s.Era.comptoirEntier || t.Delai < s.NextOpenDay(s.Day)) WaitingRoom.ToBench(s, t);
                                continue;
                            }
                        }
                        RouteBuilder.Board(s, t, r);
                    }
                    // le trombone : garder le ticket le plus rapide qui n'a pas servi
                    var keep = s.FreeHand.Where(c => c.Kind == CardKind.Transport).OrderByDescending(c => c.Speed).FirstOrDefault();
                    if (keep != null) DayFlow.Keep(s, keep);
                    DayFlow.Evening(s);
                }
                else if (s.Phase == Phase.Monday) { Boutique.AutoShop(s, true); Boutique.OpenWeek(s); }   // 28 nov. (soir) : le lundi des achats
                else if (s.Phase == Phase.Evening || s.Phase == Phase.Deck)
                {
                    Boutique.AutoShop(s, true);   // le vendredi des achats (1840)
                    var o = s.Shop.Where(x => x.Price <= s.Money - 4).OrderBy(x => x.Price).FirstOrDefault();
                    if (o != null) DayFlow.Buy(s, o);
                    // le jeudi : améliorer, puis prendre la première carte proposée
                    if (s.Atelier != null)
                    {
                        if (DayFlow.StartUpgrade(s).Ok) DayFlow.ApplyUpgrade(s, s.Atelier.ToUpgrade.ModChoices[0]);
                        if (s.Atelier.Picks.Count > 0) DayFlow.Pick(s, s.Atelier.Picks[0]);
                    }
                    DayFlow.Night(s);
                }
            }
        }
    }
}
