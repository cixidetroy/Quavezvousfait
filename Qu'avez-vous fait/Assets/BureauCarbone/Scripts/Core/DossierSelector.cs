using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    // Algorithme de sélection du GDD, à reproduire exactement :
    // 1. dossiers de l'époque, non vus, condition vraie, triés par order croissant ;
    // 2. on propose le premier ;
    // 3. époque suivante après "max" dossiers traités ou quand plus rien n'est éligible ;
    // 4. après 2020, première fin (par order) dont la condition est vraie.
    public static class DossierSelector
    {
        public static DossierData Next(TreeData data, string era, PlayerState st, ICollection<string> seen,
            int processed, ICollection<string> excluded = null)
        {
            if (processed >= data.Max) return null;
            return data.dossiers
                .Where(d => d.era == era && !seen.Contains(d.id)
                            && (excluded == null || !excluded.Contains(d.id))
                            && ConditionParser.Evaluate(d.cond, st))
                .OrderBy(d => d.order) // tri stable, comme dans l'arbre
                .FirstOrDefault();
        }

        public static FinData PickFin(TreeData data, PlayerState st)
        {
            var fin = data.fins.OrderBy(f => f.order).FirstOrDefault(f => ConditionParser.Evaluate(f.cond, st));
            return fin ?? new FinData { id = "fin-defaut", title = "Comme tout le monde", text = "" };
        }
    }
}
