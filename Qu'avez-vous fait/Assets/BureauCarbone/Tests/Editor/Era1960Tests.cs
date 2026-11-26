using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace BureauCarbone.Tests
{
    // 1960 (récap du 26 nov.) : 3 mondes, 8 transports, tram et air, le deck de 1840 transformé, les lignes du lundi,
    // les règles d'apparition, le passage vers 2020 et le corridor de Liège.
    public class Era1960Tests
    {
        static GameData Data()
        {
            var asset = Resources.Load<TextAsset>("bureau-carbone-v0");
            var d = GameDataLoader.Parse(asset.text, out var warnings);
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            return d;
        }

        static GameState New(GameData d, string world, int seed = 5) =>
            DayFlow.NewGame(d, "1960", "Le bureau", new Dictionary<string, string>(), seed, world);

        static void Step(GameState s)
        {
            if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s);
        }

        static Card Give(GameState s, string key)
        {
            var c = DayFlow.MakeCard(s, key);
            s.Deck.Add(c); s.Hand.Add(c);
            return c;
        }

        [Test]
        public void ThreeWorldsWithTheirCardsAndMap()
        {
            var d = Data();
            var a = New(d, "pollution"); var b = New(d, "etranger"); var c = New(d, "sinon");
            Assert.AreEqual("Essor", a.Monde.nom); Assert.AreEqual("Ouverture", b.Monde.nom); Assert.AreEqual("Enracinement", c.Monde.nom);
            CollectionAssert.AreEquivalent(new[] { "autocar", "voiture", "velo", "carferry", "trainelec" }, a.Era.transports.Select(t => t.cle).ToArray());
            CollectionAssert.AreEquivalent(new[] { "voiture", "carferry", "avion", "trainnuit", "trainelec" }, b.Era.transports.Select(t => t.cle).ToArray());
            CollectionAssert.AreEquivalent(new[] { "autocar", "velo", "trainelec", "trainnuit", "tram" }, c.Era.transports.Select(t => t.cle).ToArray());
            // un tronçon qu'aucune carte du monde ne peut prendre n'existe pas
            Assert.IsFalse(a.Era.troncons.Any(e => e.type == "air" || e.type == "tram"), "Essor : ni air ni tram");
            Assert.IsFalse(b.Era.troncons.Any(e => e.type == "tram"), "Ouverture : pas de tram");
            Assert.IsFalse(c.Era.troncons.Any(e => e.type == "sea" || e.type == "air"), "Enracinement : ni mer ni air");
            Assert.AreEqual(4, c.Era.troncons.Count(e => e.type == "tram" && e.lundi == 0), "4 tronçons de tram dès le départ");
            Assert.IsTrue(c.Era.troncons.Where(e => e.type == "tram").All(e => e.longueur == 2));
            Assert.AreEqual(3, a.Era.Troncon("bru-lie-t").longueur, "la ligne de Liège de 1840 est ouverte en 1960");
            Assert.IsTrue(a.EdgeOpen(a.Era.Troncon("bru-lie-t")));
            // tous les dossiers ont leurs textes, leur ville et leur visage
            foreach (var s in new[] { a, b, c })
            {
                Assert.AreEqual(29, s.Era.cas.Count);
                foreach (var k in s.Era.cas)
                    Assert.IsTrue(!string.IsNullOrEmpty(k.replique) && !string.IsNullOrEmpty(k.texteOk) && !string.IsNullOrEmpty(k.texteRetard)
                        && !string.IsNullOrEmpty(k.texteMauvaiseVille) && !string.IsNullOrEmpty(k.texteRefus) && !string.IsNullOrEmpty(k.texteBanc)
                        && !string.IsNullOrEmpty(k.visage), s.Monde.nom + " " + k.id);
            }
            // les variantes de jeu : 05 Verbruggen à deux en Enracinement, à quatre ailleurs
            var v = c.Era.cas.First(k => k.id == "M05");
            Assert.AreEqual(2, v.places); Assert.AreEqual("Gisèle Verbruggen et Mariette", v.qui); StringAssert.Contains("Nous sommes deux", v.replique);
            Assert.AreEqual(4, b.Era.cas.First(k => k.id == "M05").places); Assert.AreEqual("lil", b.Era.cas.First(k => k.id == "M05").ville);
            Assert.AreEqual("lon", b.Era.cas.First(k => k.id == "M06").ville);
            StringAssert.Contains("Londres", b.Era.cas.First(k => k.id == "M06").replique);
        }

        [Test]
        public void MondayLinesOpenOneWeekAtATime()
        {
            var d = Data();
            var s = New(d, "sinon");
            Assert.AreEqual(2, s.Day, "mardi 8 mars 1960");
            Assert.AreEqual("mardi 8 mars 1960", s.Era.Date(s.Day));
            var namur = s.Era.Troncon("bru-nam-t"); var gandLille = s.Era.Troncon("gan-lil-m"); var lille = s.Era.Troncon("bru-lil-t");
            Assert.IsTrue(s.EdgeOpen(namur), "semaine 1 : rail Bruxelles–Namur");
            CollectionAssert.Contains(s.NewLines, "bru-nam-t");
            Assert.IsFalse(s.EdgeExists(gandLille), "le tram Gand–Lille n'existe pas encore");
            Assert.IsFalse(RouteBuilder.Check(s, Give(s, "tram"), gandLille).Ok, "on ne pose rien sur une ligne pas encore ouverte");
            while (s.Turn < 4) Step(s);
            Assert.AreEqual(9, s.Day);
            Assert.IsTrue(s.EdgeOpen(gandLille), "semaine 2 : tram Gand–Lille");
            Assert.IsFalse(s.EdgeExists(lille));
            CollectionAssert.AreEqual(new[] { "gan-lil-m" }, s.NewLines);
            while (s.Turn < 7) Step(s);
            Assert.IsTrue(s.EdgeOpen(lille) && s.EdgeOpen(s.Era.Troncon("lil-par-t")), "semaine 3 : rail Bruxelles–Lille–Paris");
            Assert.AreEqual("Bruxelles–Lille et Lille–Paris (rail)", DayFlow.LinesName(s, s.NewLines.Select(k => s.Era.Troncon(k)).ToList()));

            var b = New(d, "etranger");
            Assert.IsTrue(b.EdgeOpen(b.Era.Troncon("bru-lon-a")) && b.EdgeOpen(b.Era.Troncon("bru-par-a")), "Ouverture, semaine 1 : deux lignes d'avion");
            Assert.AreEqual(5, b.Era.Troncon("bru-lon-a").longueur);
        }

        [Test]
        public void FirstDayCaseAndAppearanceRules()
        {
            var d = Data();
            for (int seed = 1; seed <= 120; seed++)
            {
                foreach (var w in new[] { "pollution", "etranger", "sinon" })
                {
                    var s = New(d, w, seed);
                    string first = w == "pollution" ? "A1" : w == "etranger" ? "B1" : "C1";
                    Assert.IsTrue(s.Waiting.Any(t => t.Cas.id == first), seed + " " + w + " : " + first + " le premier jour");
                    Assert.That(s.Waiting.Count, Is.InRange(2, 3), seed + " " + w + " : 2 ou 3 dossiers par jour");
                    while (s.Phase != Phase.End) Step(s);
                    if (w == "etranger" && s.Presented.TryGetValue("M05", out var t5)) Assert.GreaterOrEqual(s.WeekOf(t5), 2, seed + " : Verbruggen pas avant la semaine 2");
                    if (w == "sinon" && s.Presented.TryGetValue("M11", out var t11)) Assert.GreaterOrEqual(s.WeekOf(t11), 3, seed + " : Wouters pas avant la semaine 3");
                }
            }
        }

        // C1 (Namur, 3 places, fenêtre 2) part en train sur la ligne du lundi et arrive le jour même.
        [Test]
        public void FirstDayCaseCanArriveOnTheMondayLine()
        {
            var d = Data();
            var s = New(d, "sinon");
            var c1 = s.Waiting.First(t => t.Cas.id == "C1");
            Assert.AreEqual(3, c1.Delai, "fenêtre 2 : au plus tard mercredi");
            s.Money = 100;
            Assert.IsTrue(RouteBuilder.Place(s, Give(s, "trainnuit"), s.Era.Troncon("bru-nam-t")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, c1, s.Routes[0]).Ok);
            DayFlow.Evening(s);
            Assert.AreEqual(Issue.ATemps, s.Outcomes["C1"]);
            CollectionAssert.Contains(s.SignatureOrder, c1.Cas, "C1 pousse Préserver");
        }

        // Le deck de fin de 1840 devient celui de 1960, carte par carte (Ouverture) ; améliorations, Suie et actions passent.
        [Test]
        public void DeckOf1840BecomesTheDeckOf1960()
        {
            var d = Data();
            var p = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), 3);
            foreach (var c in p.Deck.ToList()) p.Remove(c);
            foreach (var k in new[] { "diligence", "cavalier", "messager", "malle", "voilier", "vapeur", "train", "telegraphe" }) p.Deck.Add(DayFlow.MakeCard(p, k));
            p.Deck.First(c => c.Kind == CardKind.Transport && c.T.cle == "cavalier").Mods.Add(Mod.Vitesse);
            p.Deck.Add(p.MakeSuie());
            p.Upgrades.Add("bru-lie-t");
            p.World = "etranger";
            var s = DayFlow.NextEra(d, p, 4);
            Assert.AreEqual("1960", s.Era.id);
            Assert.AreEqual("Ouverture", s.Monde.nom);
            var names = s.Deck.Select(c => c.Name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { "Avion à réaction", "Car-ferry", "Car-ferry", "Suie", "Train de nuit", "Train électrique", "Train électrique", "Télégraphe", "Voiture" }.OrderBy(n => n).ToArray(), names);
            Assert.AreEqual(4, s.Deck.First(c => c.Name == "Voiture").Speed, "le cavalier amélioré (+1 vitesse) devient une voiture améliorée");
            Assert.AreEqual(s.P.argentDepart + s.P.argentMatin, s.Money, "l'argent ne passe pas");
            Assert.AreEqual(s.Deck.Count, s.Hand.Count + s.Draw.Count + s.Discard.Count);
        }

        [Test]
        public void FutureOf2020FromSignaturesThenPracticeThenInertia()
        {
            var d = Data();
            // sans rien : l'inertie du monde
            var c = New(d, "sinon");
            while (c.Waiting.Count > 0) WaitingRoom.Refuse(c, c.Waiting[0]);
            while (c.Phase != Phase.End) { while (c.Waiting.Count > 0) WaitingRoom.Refuse(c, c.Waiting[0]); Step(c); }
            Assert.AreEqual("Se suffire", c.World);
            StringAssert.StartsWith("Aucun voyage", c.Future.Raison);

            // Essor : Delcourt (Accélérer) et Lambotte (Réparer) à temps → 2 contre 2 ; le dernier arrivé départage
            var a = New(d, "pollution");
            Traveler T(GameState s, string id) => new Traveler { Cas = s.Era.cas.First(k => k.id == id), Prime = 1, Delai = 99 };
            Futures.Arrived(a, T(a, "M04"), Issue.ATemps, "lie");
            Futures.Arrived(a, T(a, "A1"), Issue.ATemps, "nam");
            var f = Futures.Decide(a);
            Assert.AreEqual("Réparer", f.Nom, "égalité : dernier dossier-signature arrivé à temps");
            // un trajet rapide qui fume, une semaine : Accélérer passe devant
            var route = new Route { StartDay = a.Day };
            route.Legs.Add(new Leg { Edge = a.Era.Troncon("bru-lie-t"), From = "bru", To = "lie", Card = a.MakeTransport(a.Era.transports.First(t => t.cle == "voiture")), Days = 1 });
            route.Pax.Add(T(a, "M02"));
            Futures.Departed(a, route, 1, 4);
            f = Futures.Decide(a);
            Assert.AreEqual("Accélérer", f.Nom);
            Assert.AreEqual(3, f.Scores.First(x => x.Nom == "Accélérer").Total);
            StringAssert.Contains("André Delcourt", f.Raison);
            StringAssert.Contains("trajets rapides qui fument (1 semaine)", f.Raison);
            // la pratique ne compte que 2 points au plus
            a.SignalWeeks["Conquérir"] = new HashSet<int> { 1, 2, 3 };
            Assert.AreEqual(2, Futures.Decide(a).Scores.First(x => x.Nom == "Conquérir").Total);
            // un dossier neutre ne compte pour rien
            Futures.Arrived(a, T(a, "M15"), Issue.ATemps, "gan");
            Assert.AreEqual(2, a.SignatureOrder.Count);
        }

        [Test]
        public void PracticeSignals()
        {
            var d = Data();
            var c = New(d, "sinon");
            c.Money = 100;
            // un tram avec deux dossiers, sans quitter la Belgique : Préserver et Se suffire
            var x = c.Waiting.First(t => t.Cas.id == "C1");
            Assert.IsTrue(RouteBuilder.Place(c, Give(c, "tram"), c.Era.Troncon("bru-gan-m")).Ok);
            var r = c.Routes[0];
            var other = new Traveler { Uid = c.NextUid(), Cas = c.Era.cas.First(k => k.id == "M29"), Delai = 99, Arrived = c.Day };
            r.Pax.Add(other);
            DayFlow.Evening(c);
            CollectionAssert.Contains(c.SignalWeeks.Keys, "Préserver");
            Assert.IsFalse(c.SignalWeeks.ContainsKey("Se suffire"), "un seul dossier dans le tram");
            Assert.IsTrue(c.CleanTripWeeks.Contains(1), "le tram ne fume pas");
            // une Suie retirée la même semaine : Replanter
            c.Gain(c.MakeSuie());
            c.Remove(c.Deck.First(k => k.Kind == CardKind.Suie));
            CollectionAssert.Contains(c.SignalWeeks.Keys, "Replanter");
            Assert.IsNotNull(x);
        }

        [Test]
        public void LiegeCorridorHasOneSharedResolution()
        {
            var d = Data();
            string Run(params string[] onTime)
            {
                var s = New(d, "pollution");
                foreach (var id in onTime) s.Outcomes[s.Era.cas.First(k => k.id == id).cle] = Issue.ATemps;
                Futures.ResolveArcs(s);
                return s.ArcStates["corridor"];
            }
            Assert.AreEqual("Accord aménagé", Run("M22", "M23", "M24"));
            Assert.AreEqual("Accord aménagé", Run("M22", "M23"));
            Assert.AreEqual("Tracé imposé", Run("M24", "M22"));
            Assert.AreEqual("Sursis", Run("M23"));
        }

        // Une partie entière, de 1840 à 2020 : le robot joue 1840, la fin choisit le monde, le robot joue 1960, la fin choisit le futur.
        [Test]
        public void RobotPlaysFrom1840To2020()
        {
            var d = Data();
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var p = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), seed);
                Robot.Play(p);
                Assert.AreEqual(Phase.End, p.Phase);
                var s = DayFlow.NextEra(d, p, seed);
                Assert.AreEqual(p.World, s.Era.monde);
                Robot.Play(s);
                Assert.AreEqual(Phase.End, s.Phase, "1960 " + s.Monde.nom);
                Assert.AreEqual(0, s.Waiting.Count);
                Assert.IsNotNull(s.Future);
                CollectionAssert.Contains(s.Monde.futurs.Select(f => f.nom).ToList(), s.World);
                Assert.IsTrue(s.ArcStates.ContainsKey("corridor"));
                var b = Bilan.From(s);
                Assert.AreEqual(4, b.futurs.Count);
                seen.Add(s.Monde.nom + " → " + s.World);
                TestContext.WriteLine(seed + " : " + p.World + " → " + s.Monde.nom + " → " + s.World + " · " + s.Delivered + " à l'heure · " + s.Future.Raison);
            }
            foreach (var w in new[] { "pollution", "etranger", "sinon" })
            {
                var s = New(d, w, 9);
                Robot.Play(s);
                Assert.AreEqual(Phase.End, s.Phase, w);
                TestContext.WriteLine(s.Monde.nom + " (seul) : " + s.World + " · " + s.Delivered + " à l'heure, " + s.Late + " en retard, " + s.Refused + " refusés · " + s.Future.Raison);
            }
        }
    }
}
