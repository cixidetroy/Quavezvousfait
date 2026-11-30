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
            // 30 nov. : un réseau par monde (Docs/1960/reseaux-1960.json) : Enracinement, 2 trams dès le départ, 1 à acheter en semaine 2
            Assert.AreEqual(2, c.Era.troncons.Count(e => e.type == "tram" && e.lundi == 0 && e.lundiAchat == 0), "2 tronçons de tram dès le départ");
            Assert.IsTrue(c.Era.troncons.Where(e => e.type == "tram").All(e => e.longueur == 2));
            Assert.AreEqual(2, a.Era.Troncon("bru-lie-t").longueur, "Essor : Bruxelles–Charleroi par le rail (le rôle de Liège)");
            Assert.AreEqual("Charleroi", a.Era.NomVille("lie"));
            Assert.AreEqual(16, a.Era.troncons.Count, "Essor : 16 tronçons");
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
            Assert.AreEqual("New York", b.Era.NomVille("lon"));
            Assert.AreEqual(5, b.Era.cas.First(k => k.id == "M06").fenetre, "Ouverture : 5 jours pour New York");
            Assert.AreEqual("Train omnibus", c.Era.transports.First(t => t.cle == "trainnuit").nom, "Enracinement : le train omnibus");
        }

        // 30 nov. (bloc 5) : dans chaque monde, chaque dossier peut arriver à temps avec la bonne carte. Règles du jeu : un ticket =
        // un tronçon ; jours = longueur ÷ vitesse, arrondi au-dessus ; assez de places pour le groupe ; sans les lignes payantes
        // (la ligne offerte de la semaine 1 comprise). Le plus court chemin en jours doit tenir dans la fenêtre du dossier.
        static List<string> Impossible(EpoqueData e, bool noAir = false)
        {
            var bad = new List<string>();
            foreach (var c in e.cas)
            {
                var edges = e.troncons.Where(t => t.lundiAchat == 0 && !(noAir && t.type == "air")).ToList();
                int Days(TronconData t)
                {
                    var fit = e.transports.Where(x => x.type == t.type && x.places >= System.Math.Max(1, c.places)).ToList();
                    if (fit.Count == 0) return 999;
                    return (int)System.Math.Ceiling(System.Math.Max(1, t.longueur) / (double)fit.Max(x => x.vitesse));
                }
                var dist = new Dictionary<string, int> { ["bru"] = 0 };
                var todo = new HashSet<string>(e.villes.Select(v => v.cle));
                while (todo.Count > 0)
                {
                    string u = todo.Where(dist.ContainsKey).OrderBy(k => dist[k]).FirstOrDefault();
                    if (u == null) break;
                    todo.Remove(u);
                    foreach (var t in edges.Where(t => t.Touche(u)))
                    {
                        string v = t.Autre(u); int nd = dist[u] + Days(t);
                        if (!dist.ContainsKey(v) || nd < dist[v]) dist[v] = nd;
                    }
                }
                if (!dist.TryGetValue(c.ville, out var dd) || dd > c.fenetre) bad.Add(c.id);
            }
            return bad;
        }

        [Test]
        public void EveryDossierCanArriveInTimeInEachWorld()
        {
            var d = Data();
            foreach (var w in new[] { "pollution", "etranger", "sinon" })
            {
                var s = New(d, w);
                Assert.AreEqual(29, s.Era.cas.Count, s.Monde.nom);
                CollectionAssert.IsEmpty(Impossible(s.Era), s.Monde.nom + " : 29/29 à temps, sans les lignes payantes");
            }
            var b = New(d, "etranger");
            CollectionAssert.AreEquivalent(new[] { "M01", "M14", "M20" }, Impossible(b.Era, noAir: true), "Ouverture sans avion : seuls Genève le jour même et Londres");
        }

        [Test]
        public void MondayLinesOpenOneWeekAtATime()
        {
            // 30 nov. (réseau par monde, Docs/1960/reseaux-1960.json) : la ligne de la semaine 1 est offerte et ouverte dès le premier
            // jour ; celles des semaines 2 et 3 sont à acheter le lundi (12 F, 18 F) : pas achetées, elles n'existent pas.
            var d = Data();
            var s = New(d, "sinon");
            Assert.AreEqual(2, s.Day, "mardi 8 mars 1960");
            Assert.AreEqual("mardi 8 mars 1960", s.Era.Date(s.Day));
            var wavre = s.Era.Troncon("bru-nam-t");
            Assert.AreEqual("Wavre", s.Era.NomVille("nam"));
            Assert.IsTrue(s.EdgeOpen(wavre), "semaine 1 : rail Bruxelles–Wavre, offert");
            CollectionAssert.Contains(s.NewLines, "bru-nam-t");
            var tram = s.Era.troncons.First(e => e.type == "tram" && e.lundiAchat == 2);
            Assert.AreEqual(12, tram.amelioration, "semaine 2 : le tram Hal–Ninove, 12 F");
            Assert.IsFalse(s.EdgeExists(tram), "pas encore acheté : il n'existe pas");
            Assert.IsFalse(RouteBuilder.Check(s, Give(s, "tram"), tram).Ok, "on ne pose rien sur une ligne pas encore achetée");
            Assert.IsTrue(s.Era.troncons.Where(e => e.lundiAchat == 3).All(e => e.amelioration == 18), "semaine 3 : 18 F");

            var b = New(d, "etranger");
            Assert.IsTrue(b.EdgeOpen(b.Era.Troncon("par-rio-a")) && b.EdgeOpen(b.Era.Troncon("lil-nam-a")), "Ouverture, semaine 1 : les avions de Rio et de Tokyo");
            Assert.AreEqual(9, b.Era.Troncon("par-rio-a").longueur);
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
                    Assert.That(s.Waiting.Count, Is.InRange(s.Era.tirage.min, s.Era.tirage.max + 1), seed + " " + w + " : le tirage de 1840 (30 nov.)");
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
            foreach (var k in new[] { "diligence", "cavalier", "malle", "voilier", "vapeur", "train", "telegraphe" }) p.Deck.Add(DayFlow.MakeCard(p, k));
            p.Deck.First(c => c.Kind == CardKind.Transport && c.T.cle == "cavalier").Mods.Add(Mod.Vitesse);
            p.Deck.Add(p.MakeSuie());
            p.Upgrades.Add("bru-lie-t");
            p.World = "etranger";
            var s = DayFlow.NextEra(d, p, 4);
            Assert.AreEqual("1960", s.Era.id);
            Assert.AreEqual("Ouverture", s.Monde.nom);
            var names = s.Deck.Select(c => c.Name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { "Car-ferry", "Car-ferry", "Train de nuit", "Train électrique", "Train électrique", "Télégraphe", "Voiture" }.OrderBy(n => n).ToArray(), names);
            Assert.AreEqual(0, s.SuieCount, "30 nov. (Sophie) : la Suie repart à 0 en 1960"); Assert.AreEqual(1, s.SuieFin["1840"], "la Suie de fin de 1840 est gardée pour l'écran de fin");
            Assert.AreEqual(4, s.Deck.First(c => c.Name == "Voiture").Speed, "le cavalier amélioré (+1 vitesse) devient une voiture améliorée");
            Assert.AreEqual(s.Era.argentDepart + s.MorningMoney + p.Money, s.Money, "29 nov. : la caisse de 1840 passe en 1960 (règles de 1840 depuis le 30 nov.)");
            var placed = new HashSet<Card>(s.Hand.Concat(s.Available).Concat(s.Away.Keys).Concat(s.Draw).Concat(s.Discard));
            Assert.IsTrue(s.Deck.Where(c => c.Kind != CardKind.Suie).All(placed.Contains), "chaque carte (sauf la Suie, tirée au hasard le matin : règles de 1840) est dans la main, le casier, la pioche ou la défausse : " + string.Join(", ", s.Deck.Where(c => !placed.Contains(c)).Select(c => c.Name)));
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
            var tramEdge = c.Era.troncons.First(e => e.type == "tram" && e.Touche("bru") && e.lundi == 0 && e.lundiAchat == 0);   // 30 nov. : Bruxelles–Vilvorde
            Assert.IsTrue(RouteBuilder.Place(c, Give(c, "tram"), tramEdge).Ok);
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

        // 30 nov. (soir) : avec le paiement le matin, le billet s'encaisse à l'arrivée ; le signal « international rentable »
        // (Commercer) regardait les billets encaissés au départ (0) et ne s'allumait plus jamais.
        [Test]
        public void ProfitableInternationalTripSignalsCommercer()
        {
            var d = Data();
            var c = New(d, "etranger");
            c.Money = 100;
            var edge = c.Era.troncons.First(e => e.Touche("bru") && e.lundi == 0 && e.lundiAchat == 0 && e.type != "air"
                && c.Era.Ville(e.a == "bru" ? e.b : e.a)?.etranger == true && c.Era.transports.Any(t => t.type == e.type));
            string city = edge.a == "bru" ? edge.b : edge.a;
            var card = Give(c, c.Era.transports.Where(t => t.type == edge.type).OrderBy(t => t.cout).First().cle);
            Assert.IsTrue(RouteBuilder.Place(c, card, edge).Ok);
            // un billet qui rapporte plus que le trajet ne coûte (une copie du dossier, pour ne pas dépendre des prix du moment)
            var cas = UnityEngine.JsonUtility.FromJson<CasData>(UnityEngine.JsonUtility.ToJson(c.Era.cas.First(k => k.ville == city)));
            cas.billet = card.Cost + 5;
            c.Routes[0].Pax.Add(new Traveler { Uid = c.NextUid(), Cas = cas, Delai = 99, Arrived = c.Day });
            DayFlow.Evening(c);
            CollectionAssert.Contains(c.SignalWeeks.Keys, "Commercer");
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
