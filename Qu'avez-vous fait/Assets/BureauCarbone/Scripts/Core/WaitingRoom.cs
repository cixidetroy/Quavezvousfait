using System.Linq;

namespace BureauCarbone
{
    // La salle d'attente (maquette v2 de Sophie, 18 nov. ; règles du GDD 1840 v6) : un guichet, la file, le banc « Revenez demain ».
    // L'ordre de s.Waiting est celui de la file ; le guichet est la première personne qui n'est pas sur le banc.
    // Au guichet, une personne peut partir (monter dans un trajet), attendre (« Attendez un peu » : au bout de la file ;
    // « Revenez demain » : sur le banc) ou être refusée (« Refuser » ferme son dossier, billet 0, bonus 0).
    public static class WaitingRoom
    {
        // Le matin d'un jour ouvert : les nouveaux cas du jour entrent au bout de la file ; ceux d'hier sont toujours là, devant.
        public static void Morning(GameState s)
        {
            int turn = s.Turn;
            foreach (var c in s.Era.cas)
            {
                if (c.jour != turn || !c.Present(s.Variants)) continue;
                s.Waiting.Add(new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = c.Echeance(s.Day) });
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

        // Le banc : sans limite de places ni de nuits par défaut (réglages placesBanc, nuitsMaxBanc).
        // Le délai continue de courir, pause comprise : on peut y mettre quelqu'un qui arrivera en retard (le billet reste dû).
        public static bool CanBench(GameState s, Traveler t, out string why)
        {
            why = null;
            if (!s.Waiting.Contains(t)) { why = "Cette personne n’est plus dans la salle d’attente."; return false; }
            if (t.OnBench) return true;
            if (s.P.nuitsMaxBanc > 0 && t.NightsOnBench >= s.P.nuitsMaxBanc) { why = t.Who + " a déjà passé " + t.NightsOnBench + " nuit(s) sur le banc : il faut la servir ou la refuser aujourd’hui."; return false; }
            if (s.Bench.Count() >= s.BenchSize) { why = "Le banc est plein (" + RouteBuilder.Places(s.BenchSize) + ")."; return false; }
            return true;
        }

        // Quand revient-on du banc : demain, ou lundi si c'est le dernier jour ouvert de la semaine.
        public static string ComeBack(GameState s)
        {
            int next = s.NextOpenDay(s.Day);
            if (next < 0) return "jamais : c’est le dernier jour";
            return next == s.Day + 1 ? "demain" : s.Era.Weekday(next);
        }

        // « Revenez demain » : la personne passera la nuit (et la pause, le mercredi) sur le banc.
        public static Result ToBench(GameState s, Traveler t)
        {
            if (!CanBench(s, t, out var why)) return Result.No(why);
            t.OnBench = true;
            string line = string.IsNullOrEmpty(t.Cas.texteBanc) ? "" : t.Cas.texteBanc + " ";
            if (s.LastTurn) return Result.Yes(line + "C’est le dernier jour : ce soir, " + t.Who + " sera refusé(e).");
            return Result.Yes(line + "Retour " + ComeBack(s) + " · bonus −" + s.P.pertePrimeBanc + " F par nuit, le délai court (" + s.Era.Deadline(t.Delai) + ").");
        }

        public static Result FromBench(GameState s, Traveler t)
        {
            if (!t.OnBench) return Result.No(null);
            t.OnBench = false;
            return Result.Yes(t.Who + " retourne dans la file.");
        }

        // « Refuser » : sortie immédiate, billet 0, bonus 0, pas de banc.
        public static Result Refuse(GameState s, Traveler t)
        {
            if (!s.Waiting.Contains(t)) return Result.No(null);
            Close(s, t, Issue.Refuse);
            s.Refused++;
            return Result.Yes(t.Cas.Texte(Issue.Refuse) ?? t.Who + " s’en va.");
        }

        static void Close(GameState s, Traveler t, string issue)
        {
            s.Waiting.Remove(t);
            s.Settle(t, issue);
            s.Record(t, issue);
        }

        // Le soir d'un jour ouvert. Le dernier jour, tous ceux qui attendent encore (guichet, file, banc) sont « refusés ».
        // Sinon le banc reste (−pertePrimeBanc par nuit, compté pendant la nuit) ; la file suit le réglage fileLeSoir.
        public static void Evening(GameState s)
        {
            // le réglage fileLeSoir vaut pour une époque à calendrier (1840) ; 1960 et 2020 gardent la règle du proto v2
            string queue = DayFlow.HasCalendar(s) ? s.P.fileLeSoir : "part";
            foreach (var t in s.Waiting.ToList())
            {
                if (s.LastTurn)
                {
                    Close(s, t, Issue.Refuse);
                    s.Refused++;
                    s.Night.Add(t.Who + " attendait encore : refusé(e), fin du dernier jour.");
                    continue;
                }
                bool bench = t.OnBench || s.CalmTonight || queue == "banc";
                if (bench)
                {
                    t.NightsOnBench++;
                    t.BenchTonight = true;
                    t.OnBench = false; // le lendemain, dans la file avec le badge « Depuis hier »
                    continue;
                }
                if (queue == "part")
                {
                    Close(s, t, Issue.Parti);
                    s.Lost++;
                    s.Night.Add(t.Who + " est reparti" + (t.Family ? " : la famille compte comme échouée." : "."));
                }
                // "reste" : la personne revient au prochain jour ouvert, sans perte de bonus
            }
            s.CalmTonight = false;
        }

        // Une nuit passe (pause comprise) : le banc perd sa prime, jamais sous 0 F.
        // Le Porte-voix (réglage « prime ») protège la première nuit.
        public static void Night(GameState s)
        {
            if (s.BenchKeepsPrime) { s.BenchKeepsPrime = false; return; }
            foreach (var t in s.Waiting.Where(x => x.BenchTonight))
                t.Prime = System.Math.Max(0, t.Prime - s.P.pertePrimeBanc);
        }

        // Le matin : le banc de la veille est revenu.
        public static void Wake(GameState s)
        {
            foreach (var t in s.Waiting) t.BenchTonight = false;
            s.BenchKeepsPrime = false;
        }
    }
}
