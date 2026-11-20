using System.Linq;

namespace BureauCarbone
{
    // La salle d'attente (maquette v2 de Sophie, 18 nov.) : un guichet, la file, le banc « Revenez demain ».
    // Pas d'urgence. L'ordre de s.Waiting est celui de la file ; le guichet est la première personne qui n'est pas sur le banc.
    public static class WaitingRoom
    {
        // Le matin : les nouveaux cas du jour entrent au bout de la file ; ceux du banc sont toujours là, devant.
        public static void Morning(GameState s)
        {
            foreach (var c in s.Era.cas)
            {
                if (c.jour != s.Day || !c.Present(s.Variants)) continue;
                s.Waiting.Add(new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime });
            }
        }

        // Au guichet : la première personne de la file qui n'est pas sur le banc.
        public static Traveler Counter(GameState s) => s.Waiting.FirstOrDefault(t => !t.OnBench);

        // « Attendez un peu » : la personne retourne au bout de la file.
        public static Result Wait(GameState s, Traveler t)
        {
            if (!s.Waiting.Contains(t) || t.OnBench) return Result.No(null);
            if (s.Waiting.Count(o => !o.OnBench) < 2) return Result.No("Personne d’autre n’attend dans la file.");
            s.Waiting.Remove(t);
            s.Waiting.Add(t);
            return Result.Yes(t.Who + " retourne dans la file.");
        }

        // Cliquer une bulle de la file appelle la personne au guichet.
        public static void Call(GameState s, Traveler t)
        {
            if (t.OnBench || !s.Waiting.Remove(t)) return;
            s.Waiting.Insert(0, t);
        }

        // Le banc : sans limite de places ni de nuits par défaut, mais seulement tant que le délai le permet
        // (attendre demain doit encore laisser une chance d'arriver à l'heure). Le délai continue de courir.
        public static bool CanBench(GameState s, Traveler t, out string why)
        {
            why = null;
            if (!s.Waiting.Contains(t)) { why = "Cette personne n’est plus dans la salle d’attente."; return false; }
            if (t.OnBench) return true;
            if (s.Day >= t.Delai) { why = t.Who + " doit arriver " + s.Era.Deadline(t.Delai) + " : son délai ne permet pas d’attendre demain."; return false; }
            if (s.P.nuitsMaxBanc > 0 && t.NightsOnBench >= s.P.nuitsMaxBanc) { why = t.Who + " a déjà passé " + t.NightsOnBench + " nuit(s) sur le banc : il faut la servir aujourd’hui."; return false; }
            if (s.Bench.Count() >= s.BenchSize) { why = "Le banc est plein (" + RouteBuilder.Places(s.BenchSize) + ")."; return false; }
            return true;
        }

        // « Revenez demain » : la personne passera la nuit sur le banc.
        public static Result ToBench(GameState s, Traveler t)
        {
            if (!CanBench(s, t, out var why)) return Result.No(why);
            t.OnBench = true;
            return Result.Yes(t.Who + " reviendra demain (bonus −" + s.P.pertePrimeBanc + " F par nuit, le délai continue de courir).");
        }

        public static Result FromBench(GameState s, Traveler t)
        {
            if (!t.OnBench) return Result.No(null);
            t.OnBench = false;
            return Result.Yes(t.Who + " retourne dans la file.");
        }

        // Le soir : la salle d'attente se vide, sauf le banc. Une famille qui s'en va compte comme échouée.
        public static void Evening(GameState s)
        {
            foreach (var t in s.Waiting.ToList())
            {
                if (t.OnBench || s.CalmTonight)
                {
                    t.NightsOnBench++;
                    if (!s.BenchKeepsPrime) t.Prime = System.Math.Max(0, t.Prime - s.P.pertePrimeBanc); // jamais moins de 0 F
                    t.OnBench = false; // le lendemain, dans la file avec le badge « Depuis hier »
                    continue;
                }
                s.Waiting.Remove(t);
                s.Lost++;
                s.Settle(t, false);
                s.Record(t, "parti");
                s.Night.Add(t.Who + " est reparti" + (t.Family ? " : la famille compte comme échouée." : "."));
            }
            s.CalmTonight = false;
            s.BenchKeepsPrime = false;
        }
    }
}
