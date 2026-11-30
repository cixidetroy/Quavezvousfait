using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace BureauCarbone.Tests
{
    // 2020 (V4.1 et décisions du 26 nov.) : 9 mondes, le passage du deck selon l'origine, la programmation des dossiers,
    // le corridor N16–N18, la clôture du jour 9, les échos des époques passées, la pénalité de Suie.
    public class Era2020Tests
    {
        static GameData Data()
        {
            var asset = Resources.Load<TextAsset>("bureau-carbone-v0");
            var d = GameDataLoader.Parse(asset.text, out var warnings);
            Assert.IsEmpty(warnings, string.Join("\n", warnings));
            return d;
        }

        static GameState New(GameData d, string world, string origin = null, int seed = 5) =>
            DayFlow.NewGame(d, "2020", "Le bureau", new Dictionary<string, string>(), seed, world, origin);

        static void Step(GameState s)
        {
            if (s.Phase == Phase.Day) DayFlow.Evening(s); else DayFlow.Night(s);
        }

        // On refuse tout le monde : la partie avance sans trajets.
        static void RefuseAllUntil(GameState s, System.Func<GameState, bool> stop)
        {
            int guard = 0;
            while (s.Phase != Phase.End && !stop(s) && guard++ < 200)
            {
                if (s.Phase == Phase.Day) while (s.Waiting.Count > 0) WaitingRoom.Refuse(s, s.Waiting[0]);
                Step(s);
            }
        }

        static readonly Dictionary<string, string> World1960 = new Dictionary<string, string> { ["A"] = "pollution", ["B"] = "etranger", ["C"] = "sinon" };
        static readonly Dictionary<string, string[]> Cards1960 = new Dictionary<string, string[]>
        {
            ["A"] = new[] { "autocar", "voiture", "velo", "carferry", "trainelec" },
            ["B"] = new[] { "voiture", "carferry", "avion", "trainnuit", "trainelec" },
            ["C"] = new[] { "autocar", "velo", "trainelec", "tram", "trainnuit" },
        };
        // Docs/2020/transports-2020.json (passage_deck_1960_2020, 30 nov.) : chaque carte de 1960 (dans l'ordre de Cards1960) et ce qu'elle devient.
        static readonly Dictionary<string, string[]> Passage = new Dictionary<string, string[]>
        {
            ["A VI"] = new[] { "autocar", "capsule_express", "trottinette", "autocar", "capsule_express" },
            ["A VE"] = new[] { "autocar", "vieille_voiture", "velo", "train", "draisine" },
            ["A PJ"] = new[] { "autocar", "train_hydrogene", "velo", "voilier_cargo", "train_hydrogene" },
            ["A ES"] = new[] { "autocar", "monorail", "velo", "train", "train" },
            ["B MM"] = new[] { "jet_prive", "autocar", "avion_low_cost", "autocar", "train" },
            ["B EM"] = new[] { "tram_transfrontalier", "autocar", "train_de_nuit_europeen", "train_de_nuit_europeen", "train" },
            ["B ES"] = new[] { "monorail", "train", "monorail", "train", "train" },
            ["B MV"] = new[] { "autocar", "bateau_a_vapeur", "train_a_vapeur", "train_a_vapeur", "train" },
            ["C AH"] = new[] { "autocar", "velo_cargo", "train", "carriole", "carriole" },
            ["C ST"] = new[] { "autocar", "velo", "metro", "ascenseur", "ascenseur" },
            ["C PJ"] = new[] { "autocar", "velo", "train_hydrogene", "train", "train" },
            ["C MV"] = new[] { "autocar", "velo", "train", "train_a_vapeur", "train_a_vapeur" },
        };

        // Les 12 cas origine × monde : chaque carte de fin 1960 devient sa carte de 2020 ; améliorations, Suie, Primes, actions passent.
        [Test]
        public void DeckOf1960BecomesTheDeckOf2020_TwelveCases()
        {
            var d = Data();
            foreach (var kv in Passage)
            {
                string origin = kv.Key.Split(' ')[0], world = kv.Key.Split(' ')[1];
                var p = DayFlow.NewGame(d, "1960", "Le bureau", new Dictionary<string, string>(), 3, World1960[origin]);
                foreach (var c in p.Deck.ToList()) p.Remove(c);
                foreach (var k in Cards1960[origin]) p.Deck.Add(DayFlow.MakeCard(p, k));
                p.Deck[0].Mods.Add(Mod.Places);
                p.Deck.Add(p.MakeSuie());
                p.Deck.Add(p.MakePrime("test"));
                p.Deck.Add(DayFlow.MakeCard(p, "telegraphe"));
                // le futur de 1960 qui mène à ce monde
                p.World = p.Monde.futurs.First(f => f.vers == world).nom;
                var s = DayFlow.NextEra(d, p, 4);
                Assert.AreEqual("2020", s.Era.id);
                Assert.AreEqual(world, s.Era.monde, kv.Key);
                Assert.AreEqual(origin, s.Origin, kv.Key + " : l'origine est mémorisée");
                var expected = kv.Value.ToList();
                expected.Add(s.Era.MondeJoue.carteDessus); // 30 nov. : le véhicule de la ligne de la semaine 1, en haut de la pioche
                CollectionAssert.AreEquivalent(expected, s.Deck.Where(c => c.Kind == CardKind.Transport).Select(c => c.T.cle).ToList(), kv.Key);
                var first = s.Deck.First(c => c.Kind == CardKind.Transport && c.T.cle == kv.Value[0] && c.Mods.Count > 0);
                CollectionAssert.AreEqual(new[] { Mod.Places }, first.Mods, kv.Key + " : l'amélioration passe");
                Assert.AreEqual(0, s.SuieCount, kv.Key + " : 30 nov. : la Suie repart à 0");
                Assert.AreEqual(1, s.SuieFin["1960"], kv.Key + " : la Suie de fin de 1960 est gardée pour l'écran de fin");
                Assert.AreEqual(1, s.Deck.Count(c => c.Kind == CardKind.Prime), kv.Key + " : la Prime passe");
                Assert.IsTrue(s.Deck.Any(c => c.Kind == CardKind.Action && c.A.cle == "telegraphe"), kv.Key + " : l'action passe");
                if (!s.ChosenHand) Assert.AreEqual(s.Deck.Count, s.Hand.Count + s.Draw.Count + s.Discard.Count);   // main choisie : pas de pioche
            }
        }

        // ES : le lundi de la semaine 1, la ligne lunaire s'ouvre et une navette est posée en haut de la pioche (donc dans la main du mardi).
        [Test]
        public void SpaceAgeOpensTheMoonLineAndPutsAShuttleOnTop()
        {
            var d = Data();
            foreach (var o in new[] { "A", "B" })
            {
                var s = New(d, "ES", o);
                var moon = s.Era.troncons.First(e => e.type == "space");
                Assert.IsTrue(s.EdgeOpen(moon), "la ligne lunaire est ouverte dès le premier jour");
                CollectionAssert.Contains(s.NewLines, moon.cle);
                Assert.IsTrue(s.Deck.Any(c => c.Kind == CardKind.Transport && c.T.cle == "navette_lunaire"), "une navette en plus (main choisie : tout le deck est disponible ; la carte rare tirée peut en être une autre)");
                Assert.AreEqual("lun", s.Era.cas.First(c => c.id == "ES01").ville);
            }
            Assert.IsFalse(New(d, "VI").Era.troncons.Any(e => e.type == "space"), "pas d'espace hors de l'Ère spatiale");
        }

        // 30 nov. (bloc 5, et Sophie : « un ticket un tronçon » en 2020) : dans chaque monde et depuis chaque origine, chaque dossier
        // peut arriver à temps avec la bonne carte. Jours = somme, tronçon par tronçon, de longueur ÷ vitesse arrondi au-dessus ;
        // assez de places pour le groupe ; sans les lignes à acheter (celle de la semaine 1, offerte, comprise).
        static List<string> Impossible2020(EpoqueData e)
        {
            var bad = new List<string>();
            var edges = e.troncons.Where(t => t.lundiAchat == 0).ToList();
            foreach (var c in e.cas)
            {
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
                if (!dist.TryGetValue(c.ville, out var dd) || dd > c.fenetre) bad.Add(c.id + " (" + c.ville + ", " + (dist.ContainsKey(c.ville) ? dd + " j" : "injoignable") + " pour " + c.fenetre + ")");
            }
            return bad;
        }

        [Test]
        public void EveryDossierCanArriveInTimeInEachWorld()
        {
            var d = Data();
            var report = new List<string>();
            foreach (var m in d.Epoque("2020").mondes)
                foreach (var o in m.origines.Split('|'))
                {
                    var s = New(d, m.cle, o);
                    Assert.IsTrue(s.Era.unTronconParTicket, "2020 : un ticket, un tronçon");
                    var bad = Impossible2020(s.Era);
                    if (bad.Count > 0) report.Add(m.cle + " depuis " + o + " : " + string.Join(", ", bad));
                }
            Assert.IsEmpty(report, string.Join("\n", report));
        }

        [Test]
        public void NineWorldsWithTheirCardsAndDossiers()
        {
            var d = Data();
            var e = d.Epoque("2020");
            Assert.AreEqual(21, e.transports.Count);
            foreach (var m in e.mondes)
            {
                Assert.AreEqual(5, m.cartes.Count, m.nom);
                foreach (var o in m.origines.Split('|'))
                {
                    var s = New(d, m.cle, o);
                    Assert.AreEqual(o, s.Origin);
                    Assert.AreEqual(m.origines.Contains("|") ? 24 : 23, s.Era.cas.Count, m.nom + " depuis " + o + " : 23 ou 24 dossiers disponibles");
                    Assert.IsTrue(s.Era.cas.Any(c => c.id == "O" + o), m.nom + " depuis " + o + " : son dossier d'origine");
                    Assert.IsFalse(s.Era.cas.Any(c => c.id.StartsWith("O") && c.id != "O" + o), "pas le dossier d'une autre origine");
                    foreach (var c in s.Era.cas)
                        Assert.IsTrue(!string.IsNullOrEmpty(c.replique) && !string.IsNullOrEmpty(c.texteOk) && !string.IsNullOrEmpty(c.texteRetard)
                            && !string.IsNullOrEmpty(c.texteMauvaiseVille) && !string.IsNullOrEmpty(c.texteRefus) && !string.IsNullOrEmpty(c.texteBanc), m.nom + " " + c.id);
                    // les cartes ne roulent que sur leur terrain : chaque tronçon a au moins une carte du monde
                    Assert.IsTrue(s.Era.troncons.All(t => s.Era.transports.Any(x => x.type == t.type)), m.nom);
                }
            }
            // variantes de jeu : ville, places, fenêtre et texte changent ensemble
            var ah = New(d, "AH");
            var n04 = ah.Era.cas.First(c => c.id == "N04");
            Assert.AreEqual(1, n04.places); Assert.AreEqual(3, n04.fenetre); StringAssert.StartsWith("Je vais", n04.replique);
            var n21 = ah.Era.cas.First(c => c.id == "N21");
            Assert.AreEqual("lie", n21.ville); Assert.AreEqual(3, n21.fenetre); StringAssert.Contains("dans deux jours à la Forge", n21.replique);   // 30 nov. : les textes avec les lieux du monde
            var mm = New(d, "MM");
            Assert.AreEqual("par", mm.Era.cas.First(c => c.id == "N12").ville);
            StringAssert.Contains("à la Défense", mm.Era.cas.First(c => c.id == "N12").replique);
            Assert.AreEqual(3, New(d, "PJ").Era.cas.First(c => c.id == "N16").fenetre, "N16 en PJ : fenêtre 3");
            // phrase de mémoire selon l'origine
            StringAssert.Contains("industrie", New(d, "PJ", "A").Era.cas.First(c => c.id == "PJ02").contexte);
            StringAssert.Contains("sobriété", New(d, "PJ", "C").Era.cas.First(c => c.id == "PJ02").contexte);
            // tram et air aux couleurs de 2020, espace et galerie (les tickets ont leur dessin, provisoire ou de Melissa)
            CollectionAssert.AreEquivalent(new[] { "road", "rail", "sea", "air", "tram", "space", "gallery" }, e.transports.Select(t => t.type).Distinct().ToArray());
            Assert.AreEqual("rail", e.transports.First(t => t.cle == "monorail").type, "le monorail roule sur le rail");
            Assert.IsTrue(e.transports.All(t => t.image == t.cle));
        }

        // Section 07 : dossier exclusif au jour 1 ; N16, N17 en semaine 2 ; N18 en semaine 3 ; Lina au jour 9 ; le dossier de monde
        // partagé et le dossier d'origine toujours présents ; en MM, N21 avec MM01 au jour 1 ; 18 à 22 dossiers programmés.
        [Test]
        public void MandatoryProgramming()
        {
            var d = Data();
            var exclusive = new Dictionary<string, string> { ["VI"] = "V01", ["VE"] = "VE01", ["PJ"] = "PJ01", ["ES"] = "ES01", ["MM"] = "MM01", ["EM"] = "EM01", ["MV"] = "MV01", ["AH"] = "AH01", ["ST"] = "ST01" };
            var shared = new Dictionary<string, string> { ["PJ"] = "PJ02", ["ES"] = "ES02", ["MV"] = "MV02" };
            int lo = 99, hi = 0;
            foreach (var m in d.Epoque("2020").mondes)
            foreach (var o in m.origines.Split('|'))
            for (int seed = 1; seed <= 25; seed++)
            {
                var s = New(d, m.cle, o, seed);
                string tag = m.cle + " depuis " + o + " (" + seed + ")";
                Assert.IsTrue(s.Waiting.Any(t => t.Cas.id == exclusive[m.cle]), tag + " : dossier exclusif au jour 1");
                if (m.cle == "MM") Assert.IsTrue(s.Waiting.Any(t => t.Cas.id == "N21"), tag + " : Nina avec Félix au jour 1");
                RefuseAllUntil(s, x => false);
                Assert.AreEqual(Phase.End, s.Phase, tag);
                int Turn(string id) { Assert.IsTrue(s.Presented.TryGetValue(id, out var t), tag + " : " + id + " doit venir"); return t; }
                Assert.AreEqual(1, Turn(exclusive[m.cle]), tag);
                Assert.AreEqual(2, s.WeekOf(Turn("N16")), tag + " : N16 en semaine 2");
                Assert.AreEqual(2, s.WeekOf(Turn("N17")), tag + " : N17 en semaine 2");
                Assert.AreEqual(3, s.WeekOf(Turn("N18")), tag + " : N18 en semaine 3");
                Assert.AreEqual(9, Turn("N10"), tag + " : Lina au jour 9");
                Assert.LessOrEqual(Turn("O" + o), 6, tag + " : dossier d'origine au plus tard en fin de semaine 2");
                if (shared.ContainsKey(m.cle)) Assert.LessOrEqual(Turn(shared[m.cle]), 6, tag + " : dossier de monde partagé");
                if (m.cle == "MM") Assert.AreEqual(1, Turn("N21"));
                Assert.That(s.Presented.Count, Is.InRange(18, 22), tag + " : 18 à 22 dossiers programmés");
                for (int t = 1; t <= 9; t++) Assert.GreaterOrEqual(s.Presented.Values.Count(x => x == t), 2, tag + " : au moins 2 dossiers le jour " + t);
                lo = Mathf.Min(lo, s.Presented.Count); hi = Mathf.Max(hi, s.Presented.Count);
            }
            TestContext.WriteLine("dossiers programmés : de " + lo + " à " + hi);
        }

        // Section 05 : le tableau à 8 lignes (1 = arrivé à temps, 0 sinon).
        [Test]
        public void CorridorEightCases()
        {
            var d = Data();
            var table = new (string bits, string name, string text)[]
            {
                ("111", "Projet autorisé et financé", "Projet autorisé et financé, tracé modifié"),
                ("110", "Procédure ajournée, compromis déposé", "Compromis et engagement de financement déposés"),
                ("101", "Tracé révisé autorisé", "Tracé révisé autorisé ; travaux suspendus"),
                ("100", "Objections enregistrées", "Objections enregistrées"),
                ("011", "Projet initial autorisé et financé", "Projet initial autorisé et financé ; riverains non entendus"),
                ("010", "Financement enregistré", "Engagement de financement enregistré"),
                ("001", "Autorisé sur le principe", "Projet initial autorisé sur le principe"),
                ("000", "Dossier ajourné", "Dossier ajourné"),
            };
            var ids = new[] { "N16", "N17", "N18" };
            foreach (var row in table)
            {
                var s = New(d, "VE");
                for (int i = 0; i < 3; i++) s.Outcomes[ids[i]] = row.bits[i] == '1' ? Issue.ATemps : (i == 1 ? Issue.MauvaiseVille : Issue.EnRetard);
                Futures.ResolveArcs(s);
                Assert.AreEqual(row.name, s.ArcStates["corridor"], row.bits);
                StringAssert.StartsWith(row.text, Futures.ArcState(s, s.Era.arcs[0]).texte, row.bits);
            }
            // non présenté = 0
            var none = New(d, "VE");
            Futures.ResolveArcs(none);
            Assert.AreEqual("Dossier ajourné", none.ArcStates["corridor"]);
        }

        // Clôture du jour 9 : la file et le banc reçoivent REFUS ; un trajet en route va au bout, bonus compris s'il arrive dans le délai ;
        // le bilan attend cette arrivée.
        [Test]
        public void DayNineClosure()
        {
            var d = Data();
            var s = New(d, "VI", null, 7);
            RefuseAllUntil(s, x => x.Phase == Phase.Day && x.LastTurn);
            Assert.AreEqual(9, s.Turn);
            Assert.AreEqual(18, s.Day, "jeudi 26 mars 2020");
            var lina = s.Waiting.First(t => t.Cas.id == "N10");
            Assert.AreEqual(20, lina.Delai, "fenêtre 3, jours fermés compris : au plus tard samedi");
            Assert.IsTrue(s.Waiting.Count >= 2);
            // un voyageur pour Gand, à vélo (2 jours) : il arrive vendredi, après la clôture, dans son délai
            var cas = new CasData { cle = "test", id = "test", qui = "Un cycliste", ville = "gan", places = 1, fenetre = 2, prime = 10, billet = 2, texteOk = "Il arrive.", texteKo = "Il est en retard." };
            var rider = new Traveler { Uid = s.NextUid(), Cas = cas, Prime = cas.prime, Arrived = s.Day, Delai = cas.Echeance(s.Day) };
            Assert.AreEqual(19, rider.Delai);
            s.Waiting.Insert(0, rider);
            s.Money = 100;
            var velo = DayFlow.MakeCard(s, "velo"); s.Deck.Add(velo); s.Hand.Add(velo);
            Assert.IsTrue(RouteBuilder.Place(s, velo, s.Era.Troncon("bru-gan-r")).Ok);
            Assert.IsTrue(RouteBuilder.Board(s, rider, s.Routes[0]).Ok);
            Assert.IsTrue(WaitingRoom.ToBench(s, lina).Ok, "Lina sur le banc");
            var queue = s.Waiting.Where(t => !t.OnBench).ToList();
            DayFlow.Evening(s);
            Assert.AreEqual(Issue.Refuse, s.Outcomes["N10"], "le banc reçoit REFUS");
            foreach (var t in queue) Assert.AreEqual(Issue.Refuse, s.Outcomes[t.Cas.cle], "la file reçoit REFUS");
            Assert.AreEqual(0, s.Waiting.Count);
            Assert.IsFalse(s.Outcomes.ContainsKey(cas.cle), "le cycliste est encore en route");
            int before = s.Money;
            DayFlow.Night(s); // vendredi : l'atelier du deck ; le cycliste arrive ce soir-là
            if (s.Phase == Phase.Deck) DayFlow.Night(s);
            Assert.AreEqual(Phase.End, s.Phase);
            Assert.AreEqual(Issue.ATemps, s.Outcomes[cas.cle], "arrivé vendredi, dans son délai");
            Assert.AreEqual(before + cas.prime + cas.billet, s.Money, "le bonus et (30 nov.) le billet sont versés après la clôture, à l'arrivée");
            // l'épilogue de l'agence suit l'issue de Lina (refus : elle renonce)
            var lines = Epilogue.Lines(s);
            Assert.AreEqual("L’agence", lines[0].Titre);
            StringAssert.StartsWith("Lina renonce", lines[0].Texte);
            Assert.AreEqual(s.Era.arcs[0].nom, lines[1].Titre);
            StringAssert.StartsWith("Le corridor", lines[1].Titre, "30 nov. : l'arc porte le nom du lieu du monde");
            Assert.That(lines.Count, Is.InRange(4, 5), "Lina, le corridor, 2 ou 3 conséquences");
        }

        // Pénalité acceptée, à tester : −1 F par Suie restante sur le score final (2020 seulement).
        [Test]
        public void SootPenaltyOnTheFinalScore()
        {
            var d = Data();
            var s = New(d, "AH");
            int suie = s.SuieCount;
            Assert.AreEqual(s.Money - suie, Epilogue.Score(s));
            for (int i = 0; i < 3; i++) s.Gain(s.MakeSuie());
            Assert.AreEqual(3 + suie, Epilogue.Penalty(s));
            Assert.AreEqual(s.Money - 3 - suie, Epilogue.Score(s));
            var b = Bilan.From(s);
            Assert.AreEqual(b.argent - b.suie, b.score);
            var s60 = DayFlow.NewGame(d, "1960", "Le bureau", new Dictionary<string, string>(), 3, "sinon");
            s60.Gain(s60.MakeSuie());
            Assert.AreEqual(0, Epilogue.Penalty(s60), "pas de pénalité avant 2020");
        }

        // Les échos lisent les issues réellement enregistrées ; rien d'enregistré, rien n'est dit.
        [Test]
        public void EchoesReadOnlyRecordedOutcomes()
        {
            var d = Data();
            var s = New(d, "PJ", "A");
            var n01 = s.Era.cas.First(c => c.id == "N01");
            Assert.IsEmpty(Epilogue.Echoes(s, n01), "sans archives : rien");
            s.History["1840:D01"] = Issue.ATemps;
            var e = Epilogue.Echoes(s, n01);
            Assert.AreEqual(1, e.Count); StringAssert.Contains("devenu médecin", e[0]);
            s.History["1840:D01"] = Issue.EnRetard;
            s.History["1960:M01"] = Issue.Refuse;
            e = Epilogue.Echoes(s, n01);
            Assert.AreEqual(2, e.Count); StringAssert.Contains("fragile", e[0]); StringAssert.Contains("dossiers retrouvés", e[1]);
            // Gaston Pirard n'est cité que depuis C
            var pj01 = s.Era.cas.First(c => c.id == "PJ01");
            s.History["1960:C2"] = Issue.ATemps;
            Assert.IsEmpty(Epilogue.Echoes(s, pj01), "depuis A : aucune référence à Gaston");
            var c = New(d, "PJ", "C");
            c.History["1960:C2"] = Issue.ATemps;
            StringAssert.Contains("Gaston Pirard", Epilogue.Echoes(c, c.Era.cas.First(x => x.id == "PJ01"))[0]);
            // le corridor de 1960 (un état d'arc)
            s.History["1960:arc:corridor"] = "Sursis";
            Assert.IsEmpty(Epilogue.Echoes(s, s.Era.cas.First(x => x.id == "N16")), "Sursis : Agnès ne parle que des maisons actuelles");
            s.History["1960:arc:corridor"] = "Accord aménagé";
            Assert.AreEqual(1, Epilogue.Echoes(s, s.Era.cas.First(x => x.id == "N16")).Count);
        }

        // Une partie entière, de 1840 à la fin de 2020 : les archives ne gardent que ce qui a eu lieu.
        [Test]
        public void RobotPlaysFrom1840ToTheEndOf2020()
        {
            var d = Data();
            var worlds = new HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var p = DayFlow.NewGame(d, "1840", "Le bureau", new Dictionary<string, string>(), seed);
                Robot.Play(p);
                var m = DayFlow.NextEra(d, p, seed);
                Robot.Play(m);
                var s = DayFlow.NextEra(d, m, seed);
                Assert.AreEqual("2020", s.Era.id);
                Assert.AreEqual(m.Monde.futurs.First(f => f.nom == m.World).vers, s.Era.monde, "le monde du futur décidé en 1960");
                Assert.AreEqual(m.Monde.id, s.Origin);
                Assert.AreEqual(p.Outcomes.Count + m.Outcomes.Count + 1, s.History.Count, "les issues de 1840 et de 1960, et le corridor");
                Assert.IsTrue(s.History.Keys.All(k => k.StartsWith("1840:") || k.StartsWith("1960:")));
                Robot.Play(s);
                Assert.AreEqual(Phase.End, s.Phase, "2020 " + s.Monde.nom);
                Assert.AreEqual(0, s.Waiting.Count);
                Assert.IsTrue(s.ArcStates.ContainsKey("corridor"));
                var lines = Epilogue.Lines(s);
                Assert.AreEqual("L’agence", lines[0].Titre);
                var b = Bilan.From(s);
                Assert.AreEqual(b.argent - b.suie, b.score);
                worlds.Add(s.Monde.nom + " depuis " + s.Origin);
                TestContext.WriteLine(seed + " : " + p.World + " → " + m.Monde.nom + " → " + m.World + " → " + s.Monde.nom + " · " + s.Delivered + " à l'heure · score " + b.score + " · " + string.Join(" | ", lines.Select(l => l.Titre)));
            }
            TestContext.WriteLine(string.Join(", ", worlds));
        }
    }
}
