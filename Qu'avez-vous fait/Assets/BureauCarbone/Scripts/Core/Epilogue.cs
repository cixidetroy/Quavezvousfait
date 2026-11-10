using System.Collections.Generic;

namespace BureauCarbone
{
    // Épilogue de 2100 : ce que tes choix sont devenus (repris de la maquette).
    // Mêmes conditions que l'arbre. À déplacer dans l'export JSON plus tard.
    public static class Epilogue
    {
        public const int MaxLines = 6;

        static readonly (string cond, string text)[] Lines =
        {
            ("flag:mary_pardon", "Chaque printemps, les Vandenberghe de Chicago reviennent à Bruxelles."),
            ("flag:jan_adieu et !flag:mary_pardon", "Rue Haute, une plaque rappelle l'adieu de Marie et de Jan, en 1840."),
            ("flag:jan_sans_adieu et !flag:mary_pardon", "Rue Haute, un immeuble de bureaux. Plus personne ne se souvient de Jan."),
            ("flag:yanis_sauve", "Yanis, sauvé en 2020, dirige aujourd'hui la clinique Martens."),
            ("flag:yanis_attente", "La clinique Martens a fermé. Gand n'a plus d'hôpital pour enfants."),
            ("flag:martens_fragile et !flag:clinique_ouverte", "Chez les Martens, on naît toujours fragile."),
            ("flag:delcourt_empire", "Le groupe Delcourt possède des aéroports sur trois continents."),
            ("flag:potager", "Sur la friche Delcourt, le potager nourrit tout le quartier."),
            ("flag:ligne_charbon", "La ligne de charbon de 1840 est devenue une autoroute à huit voies."),
            ("flag:amina_ecoutee", "Les digues de 2100 portent le nom d'Amina Diallo."),
            ("flag:faculte_lambert et !flag:amina_ecoutee", "La bourse Claire-Lambert existe toujours."),
            ("flag:lambert_oublie", "Personne ne se souvient d'Émile Lambert."),
            ("flag:fortune", "La fortune de la famille dort dans une compagnie aérienne en faillite."),
            ("flag:don", "Ton nom est gravé sur une plaque, rue Haute."),
            ("enfants >= 8", "Tes descendants se retrouvent chaque année autour d'une même table."),
            ("enfants <= 3", "Tes descendants ne se parlent plus."),
        };

        public static List<string> For(PlayerState st)
        {
            var output = new List<string>();
            foreach (var (cond, text) in Lines)
                if (output.Count < MaxLines && ConditionParser.Evaluate(cond, st)) output.Add(text);
            int m = st.monde;
            output.Add(m >= 30 ? "Bruxelles a les pieds dans l'eau." : m >= 18 ? "Les étés sont devenus dangereux." : "Autour de Bruxelles, les forêts ont tenu.");
            return output;
        }
    }
}
