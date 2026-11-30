using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace BureauCarbone.Tests
{
    // 30 nov. (soir, Sophie, « le choix du futur de 2020 ») : les 5 signaux comptés dans la semaine, et la méthode mixte
    // (jusqu'à 3 critères par futur ; la plus grande part de critères atteints gagne ; égalité : le total d'avant ÷ sa moyenne).
    public class FuturesMixteTests
    {
        static GameData Data()
        {
            var d = GameDataLoader.Parse(Resources.Load<TextAsset>("bureau-carbone-v0").text, out var warnings);
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            return d;
        }

        static GameState New(GameData d, string world) =>
            DayFlow.NewGame(d, "1960", "Le bureau", new Dictionary<string, string>(), 5, world);

        static Traveler T(GameState s, string city) =>
            new Traveler { Cas = s.Era.cas[0], Prime = 0, Delai = 99 };

        // un trajet d'un tronçon partant de Bruxelles, avec un transport de la vitesse voulue et un passager
        static Route Trip(GameState s, int speed, string type = null)
        {
            var e = s.Era.troncons.First(x => x.Touche("bru") && (type == null || x.type == type));
            var tr = s.Era.transports.Where(t => type == null || t.type == e.type).OrderBy(t => System.Math.Abs(t.vitesse - speed)).First();
            var r = new Route { StartDay = s.Day };
            var card = s.MakeTransport(tr);
            r.Legs.Add(new Leg { Edge = e, From = "bru", To = e.a == "bru" ? e.b : e.a, Card = card, Days = 1 });
            r.Pax.Add(new Traveler { Cas = s.Era.cas[0], Delai = 99 });
            return r;
        }

        static string Foreign(GameState s) => s.Era.villes.First(v => v.etranger).cle;

        // ---- les 5 signaux

        [Test]
        public void ConquerirNeedsFourArrivalsAbroadInAWeek()
        {
            var a = New(Data(), "pollution");
            string city = Foreign(a);
            for (int i = 0; i < 3; i++) Futures.Arrived(a, T(a, city), Issue.ATemps, city);
            Assert.IsFalse(a.SignalWeeks.ContainsKey("Conquérir"), "3 arrivées à l'étranger : pas encore");
            Futures.Arrived(a, T(a, city), Issue.ATemps, city);
            CollectionAssert.Contains(a.SignalWeeks.Keys, "Conquérir", "la 4e arrivée de la semaine");
        }

        [Test]
        public void DemantelerWantsAtMostOneSmokyDepartureInAWeek()
        {
            var a = New(Data(), "pollution");
            // semaine 1 : deux départs qui fument ; les autres semaines : aucun (0 compte)
            Futures.Departed(a, Trip(a, 2), 1, 4);
            Futures.Departed(a, Trip(a, 2), 1, 4);
            Futures.Decide(a);
            var weeks = a.SignalWeeks["Démanteler"];
            Assert.IsFalse(weeks.Contains(1), "2 départs qui fument : la semaine ne compte pas");
            Assert.IsTrue(weeks.Contains(2) && weeks.Contains(3), "aucun départ qui fume : la semaine compte");
        }

        [Test]
        public void CommercerNeedsThreeProfitableInternationalTrips()
        {
            var b = New(Data(), "etranger");
            Route Intl()
            {
                var e = b.Era.troncons.First(x => x.Touche("bru") && b.Era.Ville(x.a == "bru" ? x.b : x.a)?.etranger == true);
                var tr = b.Era.transports.First(t => t.type == e.type);
                var r = new Route { StartDay = b.Day };
                r.Legs.Add(new Leg { Edge = e, From = "bru", To = e.a == "bru" ? e.b : e.a, Card = b.MakeTransport(tr), Days = 1 });
                r.Pax.Add(new Traveler { Cas = b.Era.cas[0], Delai = 99 });
                return r;
            }
            Futures.Departed(b, Intl(), 0, 50);
            Futures.Departed(b, Intl(), 0, 50);
            Assert.IsFalse(b.SignalWeeks.ContainsKey("Commercer"), "2 voyages rentables : pas encore");
            Futures.Departed(b, Intl(), 0, 50);
            CollectionAssert.Contains(b.SignalWeeks.Keys, "Commercer", "le 3e de la semaine");
        }

        [Test]
        public void SabriterLightsWhenSomeoneIsSentAway()
        {
            var c = New(Data(), "sinon");
            Assert.IsFalse(c.SignalWeeks.ContainsKey("S’abriter"), "personne renvoyé");
            Assert.IsTrue(WaitingRoom.Refuse(c, c.Waiting[0]).Ok);
            CollectionAssert.Contains(c.SignalWeeks.Keys, "S’abriter", "un voyageur renvoyé par choix (« Oust »)");
        }

        // 30 nov. (soir, Sophie : « changer d'avis sur les oust du jour ») : un renvoi annulé le jour même efface tout ; le soir, plus.
        [Test]
        public void OustCanBeUndoneTheSameDayOnly()
        {
            var c = New(Data(), "sinon");
            var t = c.Waiting[0];
            int refused = c.Refused;
            Assert.IsTrue(WaitingRoom.Refuse(c, t).Ok);
            CollectionAssert.Contains(c.SignalWeeks.Keys, "S’abriter");
            Assert.IsTrue(WaitingRoom.Unrefuse(c, t).Ok);
            Assert.IsTrue(c.Waiting.Contains(t), "il revient au guichet");
            Assert.IsFalse(c.Declined.Contains(t.Cas.cle));
            Assert.IsFalse(c.Outcomes.ContainsKey(t.Cas.cle), "son refus est effacé");
            Assert.AreEqual(refused, c.Refused);
            Assert.IsFalse(c.SignalWeeks.TryGetValue("S’abriter", out var w) && w.Contains(c.Week), "plus de renvoi cette semaine : S'abriter ne compte plus");
            // renvoyé de nouveau, puis le soir passe : on ne peut plus changer d'avis
            Assert.IsTrue(WaitingRoom.Refuse(c, t).Ok);
            DayFlow.Evening(c);
            Assert.IsFalse(WaitingRoom.Unrefuse(c, t).Ok);
        }

        [Test]
        public void PreserverNeedsFiveSlowCleanTrips()
        {
            var c = New(Data(), "sinon");
            for (int i = 0; i < 4; i++) Futures.Departed(c, Trip(c, 2, "tram"), 0, 2);
            // un trajet rapide et propre, ou lent qui fume, ne compte pas
            Futures.Departed(c, Trip(c, 3, "rail"), 0, 2);
            Futures.Departed(c, Trip(c, 2, "tram"), 1, 2);
            Assert.IsFalse(c.SignalWeeks.ContainsKey("Préserver"), "4 trajets lents et propres : pas encore");
            Futures.Departed(c, Trip(c, 2, "tram"), 0, 2);
            CollectionAssert.Contains(c.SignalWeeks.Keys, "Préserver", "le 5e trajet lent et propre de la semaine");
        }

        // ---- la méthode mixte : un cas par futur et par monde

        // Une partie de 1960 réglée à la main : signatures, semaines de signal, et les mesures.
        static string Winner(GameState s, string futur = null, int sigs = 0, int[] weeks = null, int suie = 0, double onTime = -1,
            int foreign = 0, int billets = 0, int frais = 0, int declined = 0, bool smokyEveryWeek = false)
        {
            if (futur != null)
            {
                foreach (var k in s.Era.cas.Where(c => c.signature == futur).Take(sigs)) s.SignatureOrder.Add(k);
                Assert.AreEqual(sigs, s.SignatureOrder.Count(c => c.signature == futur), futur + " : assez de dossiers-signature");
                if (weeks != null) s.SignalWeeks[futur] = new HashSet<int>(weeks);
            }
            for (int i = 0; i < suie; i++) s.Deck.Add(s.MakeSuie());
            if (onTime >= 0) { s.Presented.Clear(); for (int i = 0; i < 100; i++) s.Presented["p" + i] = 1; s.Delivered = (int)System.Math.Round(onTime * 100); }
            s.ForeignServed = foreign;
            if (billets != 0) s.Cash(Caisse.Billets, billets);
            if (frais != 0) s.Cash(Caisse.Frais, -frais);
            for (int i = 0; i < declined; i++) s.Declined.Add("d" + i);
            if (smokyEveryWeek) for (int w = 1; w <= 3; w++) { s.WeekCounts.TryGetValue("fume", out var d); if (d == null) s.WeekCounts["fume"] = d = new Dictionary<int, int>(); d[w] = 2; }
            return Futures.Decide(s).Nom;
        }

        [Test]
        public void EachFutureOfEssorCanWin()
        {
            var d = Data();
            Assert.AreEqual("Accélérer", Winner(New(d, "pollution"), suie: 7));
            Assert.AreEqual("Démanteler", Winner(New(d, "pollution")), "aucun départ qui fume et pas de Suie");
            Assert.AreEqual("Réparer", Winner(New(d, "pollution"), "Réparer", 5, new[] { 1 }, onTime: 0.7, smokyEveryWeek: true));
            Assert.AreEqual("Conquérir", Winner(New(d, "pollution"), "Conquérir", 2, new[] { 1, 2 }, foreign: 11, smokyEveryWeek: true));
        }

        [Test]
        public void EachFutureOfOuvertureCanWin()
        {
            var d = Data();
            Assert.AreEqual("Commercer", Winner(New(d, "etranger"), "Commercer", 3, new[] { 1, 2 }, billets: 90));
            Assert.AreEqual("Cohabiter", Winner(New(d, "etranger"), "Cohabiter", 5, new[] { 1, 2, 3 }));
            Assert.AreEqual("Explorer", Winner(New(d, "etranger"), "Explorer", 3, new[] { 1, 2, 3 }, suie: 12));
            Assert.AreEqual("Exposer", Winner(New(d, "etranger"), "Exposer", 4, onTime: 0.6, declined: 1));
        }

        [Test]
        public void EachFutureOfEnracinementCanWin()
        {
            var d = Data();
            Assert.AreEqual("Se suffire", Winner(New(d, "sinon"), billets: 100), "peu de frais");
            Assert.AreEqual("S’abriter", Winner(New(d, "sinon"), "S’abriter", 0, new[] { 1, 2, 3 }, frais: 50));
            Assert.AreEqual("Replanter", Winner(New(d, "sinon"), "Replanter", 0, new[] { 1 }, frais: 50, billets: 100));
            Assert.AreEqual("Préserver", Winner(New(d, "sinon"), "Préserver", 0, new[] { 1, 2, 3 }, onTime: 0.9, frais: 50, billets: 100));
        }

        [Test]
        public void TieGoesToTheFutureMostAboveItsAverage()
        {
            var d = Data();
            // Enracinement : Se suffire (peu de frais) et Replanter (1 semaine de signal) atteignent tous deux tous leurs critères ;
            // Se suffire : total 0 ÷ 11,8 ; Replanter : total 1 ÷ 6,2 → Replanter
            var s = New(d, "sinon");
            Assert.AreEqual("Replanter", Winner(s, "Replanter", 0, new[] { 1 }, billets: 100));
            var f = Futures.Decide(s);
            Assert.AreEqual(1.0, f.Scores.First(x => x.Nom == "Se suffire").Part, 1e-9);
            Assert.AreEqual(1.0, f.Scores.First(x => x.Nom == "Replanter").Part, 1e-9);
            StringAssert.Contains("moyenne", f.Departage);
        }
    }
}
