using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    public class EpilogueLine
    {
        public string Titre, Texte;
    }

    // La fin de 2020 (V4.1, sections 05 et 07) : les échos des époques passées, les épilogues, le score final.
    public static class Epilogue
    {
        // Les phrases d'archives d'un dossier, selon ce qui a réellement été enregistré en 1840 et en 1960.
        // Un dossier jamais venu, une issue absente : rien n'est dit. Jamais de réussite ancienne inventée.
        public static List<string> Echoes(GameState s, CasData c)
        {
            var l = new List<string>();
            if (c?.echos == null) return l;
            foreach (var e in c.echos)
            {
                if (!string.IsNullOrEmpty(e.origine) && e.origine != s.Origin) continue;
                if (string.IsNullOrEmpty(e.si) || !s.History.TryGetValue(e.si, out var v)) continue;
                bool match = e.issue == "ok" ? v == Issue.ATemps : e.issue == "ko" ? v != Issue.ATemps : v == e.issue;
                if (match && !string.IsNullOrEmpty(e.texte)) l.Add(e.texte);
            }
            return l;
        }

        // Le score final : l'argent, moins la pénalité par Suie restante (2020 : 1 F, « acceptée, à tester »).
        public static int Penalty(GameState s) => s.Era.penaliteSuie * s.SuieCount;
        public static int Score(GameState s) => s.Money - Penalty(s);

        // Après les dernières arrivées : l'agence (Lina, selon son issue), le corridor, puis 2 ou 3 conséquences de dossiers rencontrés
        // (le dossier du monde, ceux de monde partagé et d'origine d'abord, puis les autres dans l'ordre de leurs issues).
        public static List<EpilogueLine> Lines(GameState s, int consequences = 3)
        {
            var l = new List<EpilogueLine>();
            if (string.IsNullOrEmpty(s.Era.epilogue)) return l; // seulement à la fin de 2020
            var agency = s.Era.cas.Find(c => c.id == s.Era.epilogue);
            if (agency != null && s.Outcomes.TryGetValue(agency.cle, out var issue))
                l.Add(new EpilogueLine { Titre = "L’agence", Texte = agency.Texte(issue) });
            var arcIds = new HashSet<string>();
            foreach (var arc in s.Era.arcs)
            {
                foreach (var e in arc.etats) if (!string.IsNullOrEmpty(e.aTemps)) foreach (var id in e.aTemps.Split('|')) arcIds.Add(id);
                var st = Futures.ArcState(s, arc);
                if (st != null) l.Add(new EpilogueLine { Titre = arc.nom, Texte = st.texte });
            }
            var met = s.Era.cas.Where(c => c.id != s.Era.epilogue && !arcIds.Contains(c.id) && s.Outcomes.ContainsKey(c.cle)).ToList();
            var order = s.Carnet.Select(e => e.P.Cas).Concat(met).Distinct().Where(met.Contains).ToList();
            var first = order.Where(c => c.premierJour || c.obligatoire).ToList();
            foreach (var c in first.Concat(order.Except(first)).Take(consequences))
                l.Add(new EpilogueLine { Titre = c.qui, Texte = c.Texte(s.Outcomes[c.cle]) });
            return l;
        }
    }
}
