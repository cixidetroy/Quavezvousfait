using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace BureauCarbone.Tests
{
    public class DossierSelectorTests
    {
        static DossierData D(string id, string era, int order, string cond = "", params OptionData[] options) =>
            new DossierData { id = id, era = era, order = order, cond = cond, title = id, options = options.ToList() };

        static OptionData O(string label, int argent = 0, int monde = 0, string flags = "") =>
            new OptionData { label = label, argent = argent, monde = monde, flags = flags };

        static TreeData SmallTree() => new TreeData
        {
            config = new ConfigData { max = 2 },
            dossiers = new List<DossierData>
            {
                D("b", "1840", 2, "", O("x")),
                D("a", "1840", 1, "", O("adieu", 3, 2, "jan_adieu"), O("sans", 1, 0, "jan_sans_adieu")),
                D("c", "1840", 3, "", O("x")),
                D("mary-ok", "1960", 1, "flag:jan_adieu", O("x")),
                D("mary-colere", "1960", 1, "flag:jan_sans_adieu", O("x")),
            },
            fins = new List<FinData>
            {
                new FinData { id = "defaut", order = 9, cond = "" },
                new FinData { id = "riche", order = 1, cond = "argent >= 3" },
            }
        };

        [Test]
        public void PicksByOrderAndStopsAtMax()
        {
            var t = SmallTree();
            var st = new PlayerState(t.config);
            var seen = new HashSet<string>();
            Assert.AreEqual("a", DossierSelector.Next(t, "1840", st, seen, 0).id);
            seen.Add("a");
            Assert.AreEqual("b", DossierSelector.Next(t, "1840", st, seen, 1).id);
            seen.Add("b");
            Assert.IsNull(DossierSelector.Next(t, "1840", st, seen, 2), "max atteint");
        }

        [Test]
        public void ConditionsMakeSlotsExclusive()
        {
            var t = SmallTree();
            var s = new GameSession(t, 1);
            s.StartEra(0);
            s.Choose(s.NextDossier(), 1, false, 0); // sans adieu
            s.StartEra(1);
            Assert.AreEqual("mary-colere", s.NextDossier().id);
        }

        [Test]
        public void DeferredDossierComesBackWhenNothingElse()
        {
            var t = SmallTree();
            t.config.max = 4;
            var s = new GameSession(t, 1);
            s.StartEra(0);
            var a = s.NextDossier();
            s.Defer(a);
            Assert.AreEqual("b", s.NextDossier().id);
            s.Choose(s.NextDossier(), 0, false, 0);
            Assert.AreEqual("c", s.NextDossier().id);
            s.Choose(s.NextDossier(), 0, false, 0);
            Assert.AreEqual("a", s.NextDossier().id, "le dossier gardé revient");
        }

        [Test]
        public void FinByOrderWithDefault()
        {
            var t = SmallTree();
            var st = new PlayerState(t.config);
            Assert.AreEqual("defaut", DossierSelector.PickFin(t, st).id);
            st.argent = 3;
            Assert.AreEqual("riche", DossierSelector.PickFin(t, st).id);
        }

        [Test]
        public void WorstOptionIsTheMostPolluting()
        {
            var d = D("x", "2020", 1, "", O("visio", 0, 0), O("jet", 8, 8), O("avion", 3, 3));
            Assert.AreEqual(1, GameSession.WorstOption(d));
        }

        [Test]
        public void TransportFromLabel()
        {
            Assert.AreEqual(TransportType.Sea, Transport.Classify("Train et bateau à vapeur"));
            Assert.AreEqual(TransportType.Rail, Transport.Classify("Vélo-cargo et train"));
            Assert.AreEqual(TransportType.Air, Transport.Classify("Jet privé"));
            Assert.AreEqual(TransportType.Road, Transport.Classify("Le porter toi-même, de nuit"));
            Assert.AreEqual(TransportType.None, Transport.Classify("Visio, et rester avec ton fils malade"));
            Assert.AreEqual(TransportType.None, Transport.Classify("Refuser"));
        }
    }

    // Parcourt tous les choix possibles de l'arbre réel (Resources/bureau-carbone-arbre.json).
    // Si un test échoue après une modification de l'arbre, un dossier ou une fin est devenu inatteignable.
    public class TreeTests
    {
        TreeData tree;
        HashSet<string> reachedDossiers;
        Dictionary<string, int> reachedFins;

        [OneTimeSetUp]
        public void Load()
        {
            var asset = Resources.Load<TextAsset>("bureau-carbone-arbre");
            Assert.IsNotNull(asset, "bureau-carbone-arbre.json introuvable dans un dossier Resources");
            tree = JsonUtility.FromJson<TreeData>(asset.text);
            reachedDossiers = new HashSet<string>();
            reachedFins = new Dictionary<string, int>();
            Walk(0, new PlayerState(tree.config), new HashSet<string>(), 0);
        }

        void Walk(int era, PlayerState st, HashSet<string> seen, int processed)
        {
            if (era == Eras.Order.Length)
            {
                var f = DossierSelector.PickFin(tree, st);
                reachedFins[f.id] = reachedFins.TryGetValue(f.id, out var n) ? n + 1 : 1;
                return;
            }
            var d = DossierSelector.Next(tree, Eras.Order[era], st, seen, processed);
            if (d == null) { Walk(era + 1, st, seen, 0); return; }
            reachedDossiers.Add(d.id);
            foreach (var o in d.options)
            {
                var s2 = st.Clone();
                s2.Apply(o);
                Walk(era, s2, new HashSet<string>(seen) { d.id }, processed + 1);
            }
        }

        [Test]
        public void AllConditionsAreWellFormed()
        {
            var bad = tree.dossiers.SelectMany(d => ConditionParser.InvalidAtoms(d.cond).Select(a => d.id + " : " + a))
                .Concat(tree.fins.SelectMany(f => ConditionParser.InvalidAtoms(f.cond).Select(a => f.id + " : " + a)))
                .ToList();
            CollectionAssert.IsEmpty(bad);
        }

        [Test]
        public void EveryDossierIsReachable()
        {
            var missing = tree.dossiers.Select(d => d.id).Where(id => !reachedDossiers.Contains(id)).ToList();
            CollectionAssert.IsEmpty(missing, "Dossiers inatteignables");
        }

        [Test]
        public void EveryFinIsReachable()
        {
            var missing = tree.fins.Select(f => f.id).Where(id => !reachedFins.ContainsKey(id)).ToList();
            CollectionAssert.IsEmpty(missing, "Fins inatteignables");
        }
    }
}
