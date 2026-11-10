using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BureauCarbone
{
    // Grammaire des conditions (GDD) :
    //   vide                      -> toujours vraie
    //   argent >= 6               -> comparaison sur argent, enfants ou monde (>= <= > < = == !=)
    //   flag:x / !flag:x / non flag:x
    //   A et B, A ou B            -> "et" prioritaire sur "ou", pas de parenthèses
    public static class ConditionParser
    {
        static readonly Regex OrSplit = new Regex(@"\s+ou\s+", RegexOptions.IgnoreCase);
        static readonly Regex AndSplit = new Regex(@"\s+et\s+", RegexOptions.IgnoreCase);
        static readonly Regex FlagAtom = new Regex(@"^(!|non\s+)?flag:([A-Za-z0-9_\-]+)$", RegexOptions.IgnoreCase);
        static readonly Regex CmpAtom = new Regex(@"^(argent|enfants|monde)\s*(>=|<=|!=|==|=|>|<)\s*(-?\d+(?:\.\d+)?)$", RegexOptions.IgnoreCase);

        public static bool Evaluate(string cond, PlayerState st)
        {
            if (string.IsNullOrWhiteSpace(cond)) return true;
            foreach (var group in OrSplit.Split(cond.Trim()))
            {
                bool all = true;
                foreach (var atom in AndSplit.Split(group))
                {
                    if (!EvaluateAtom(atom.Trim(), st)) { all = false; break; }
                }
                if (all) return true;
            }
            return false;
        }

        // Un terme non reconnu vaut faux (comme dans l'éditeur de l'arbre).
        public static bool EvaluateAtom(string atom, PlayerState st)
        {
            var m = FlagAtom.Match(atom);
            if (m.Success)
            {
                bool has = st.flags.Contains(m.Groups[2].Value);
                return m.Groups[1].Success && m.Groups[1].Length > 0 ? !has : has;
            }
            m = CmpAtom.Match(atom);
            if (!m.Success) return false;
            st.TryGet(m.Groups[1].Value, out int x);
            double n = double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            switch (m.Groups[2].Value)
            {
                case ">=": return x >= n;
                case "<=": return x <= n;
                case ">": return x > n;
                case "<": return x < n;
                case "!=": return x != n;
                default: return x == n; // "=" et "=="
            }
        }

        // Liste les termes mal écrits, pour prévenir quand l'arbre change.
        public static List<string> InvalidAtoms(string cond)
        {
            var bad = new List<string>();
            if (string.IsNullOrWhiteSpace(cond)) return bad;
            foreach (var group in OrSplit.Split(cond.Trim()))
                foreach (var raw in AndSplit.Split(group))
                {
                    var atom = raw.Trim();
                    if (!FlagAtom.IsMatch(atom) && !CmpAtom.IsMatch(atom)) bad.Add(atom);
                }
            return bad;
        }
    }
}
