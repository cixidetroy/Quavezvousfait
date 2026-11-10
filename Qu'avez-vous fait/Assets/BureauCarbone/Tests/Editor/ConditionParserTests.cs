using NUnit.Framework;

namespace BureauCarbone.Tests
{
    public class ConditionParserTests
    {
        PlayerState st;

        [SetUp]
        public void SetUp()
        {
            st = new PlayerState(new ConfigData { argent = 10, enfants = 5, monde = -2 });
            st.flags.Add("jan_adieu");
        }

        [TestCase("", true)]
        [TestCase("   ", true)]
        [TestCase("argent >= 10", true)]
        [TestCase("argent > 10", false)]
        [TestCase("argent<=10", true)]
        [TestCase("enfants = 5", true)]
        [TestCase("enfants == 5", true)]
        [TestCase("enfants != 5", false)]
        [TestCase("monde < 0", true)]
        [TestCase("monde >= -2", true)]
        [TestCase("flag:jan_adieu", true)]
        [TestCase("flag:jan_sans_adieu", false)]
        [TestCase("!flag:jan_adieu", false)]
        [TestCase("non flag:jan_sans_adieu", true)]
        [TestCase("argent >= 10 et flag:jan_adieu", true)]
        [TestCase("argent >= 11 et flag:jan_adieu", false)]
        [TestCase("argent >= 11 ou flag:jan_adieu", true)]
        [TestCase("argent >= 11 ou enfants = 4", false)]
        [TestCase("argent > 50 et enfants = 5 ou flag:jan_adieu et monde < 0", true)] // "et" prioritaire
        [TestCase("argent > 50 et enfants = 5 ou flag:jan_adieu et monde > 0", false)]
        [TestCase("ARGENT >= 10 ET FLAG:jan_adieu", true)]
        [TestCase("n'importe quoi", false)]
        public void Evaluate(string cond, bool expected)
        {
            Assert.AreEqual(expected, ConditionParser.Evaluate(cond, st), cond);
        }

        [Test]
        public void InvalidAtomsAreReported()
        {
            CollectionAssert.IsEmpty(ConditionParser.InvalidAtoms("flag:a et argent >= 3 ou non flag:b"));
            CollectionAssert.AreEqual(new[] { "argant >= 3" }, ConditionParser.InvalidAtoms("flag:a et argant >= 3"));
        }

        [Test]
        public void FlagsAreTrimmedAndSplit()
        {
            st.Apply(new OptionData { argent = 3, enfants = -1, monde = 4, flags = "maison_vue, mary_pardon ,," });
            Assert.AreEqual(13, st.argent);
            Assert.AreEqual(4, st.enfants);
            Assert.AreEqual(2, st.monde);
            Assert.IsTrue(st.flags.Contains("maison_vue"));
            Assert.IsTrue(st.flags.Contains("mary_pardon"));
            Assert.AreEqual(3, st.flags.Count);
        }
    }
}
