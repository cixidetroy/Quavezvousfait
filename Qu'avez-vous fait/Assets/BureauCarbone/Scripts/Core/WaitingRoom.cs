using System.Collections.Generic;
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
            // 28 nov. (soir) : le courrier de la veille a déjà tiré les cas du jour hier soir
            var today = s.Tomorrow ?? (TirageData.Actif(s.Era) ? Draw(s, turn) : s.Era.cas.Where(c => c.jour == turn && c.Present(s.Variants)).ToList());
            s.Tomorrow = null;
            foreach (var c in today)
            {
                s.Presented[c.cle] = turn;
                var t = new Traveler { Uid = s.NextUid(), Cas = c, Prime = s.Era.sansPrimes ? 0 : c.prime, Arrived = s.Day, Delai = c.Echeance(s.Day) };
                s.Waiting.Add(t);
                s.AssignFace(t);
            }
        }

        // Le tirage du jour (GDD 1840 v5, section 03) : entre tirage.min et tirage.max nouveaux cas, au hasard parmi ceux qui peuvent
        // venir. Tous les cas ne viennent pas dans une partie. Conditions :
        //  - CONDITIONNEL (apres) : un des cas nommés s'est présenté un jour ouvert d'avant (Hélène après Peeters…) ;
        //  - PIVOT semaine : seulement cette semaine-là, et forcément (le dernier jour de la semaine s'il n'est pas encore venu) ;
        //  - PIVOT avecUrgence : seulement un jour où un autre cas du jour doit arriver le jour même (le baron).
        public static List<CasData> Draw(GameState s, int turn)
        {
            int week = s.WeekOf(turn);
            var pool = s.Era.cas.Where(c => !s.Presented.ContainsKey(c.cle) && c.Present(s.Variants)
                && (c.semaine <= 0 || c.semaine == week) && c.semaineMin <= week
                && (c.jourImpose <= 0 || c.jourImpose == turn)
                && (c.Apres.Length == 0 || c.Apres.Any(id => s.Era.cas.Any(o => o.id == id && s.Presented.TryGetValue(o.cle, out var t) && t < turn))))
                .ToList();
            s.Shuffle(pool);
            // 2020 : à partir du jour 2, un dossier obligatoire (monde partagé, origine) passe en tête du tirage chaque jour, pour
            // qu'ils ne s'entassent pas en fin de semaine 2
            var due = pool.FirstOrDefault(c => c.obligatoire);
            if (turn >= 2 && due != null) { pool.Remove(due); pool.Insert(0, due); }

            int min = System.Math.Max(0, s.Era.tirage.min), max = System.Math.Max(min, s.Era.tirage.max);
            int n = s.Rng.Next(min, max + 1);
            // garder au moins « min » cas pour chacun des jours qui restent, en ne comptant que ceux qui pourront venir à coup sûr
            // (pas les conditionnels dont aucun prérequis n'est venu, pas les pivots d'une semaine passée)
            int sure = s.Era.cas.Count(c => !s.Presented.ContainsKey(c.cle) && c.Present(s.Variants)
                && (c.semaine <= 0 || c.semaine >= week) && !c.avecUrgence && (c.jourImpose <= 0 || c.jourImpose >= turn)
                && (c.Apres.Length == 0 || c.Apres.Any(id => s.Era.cas.Any(o => o.id == id && s.Presented.ContainsKey(o.cle)))));
            n = System.Math.Min(n, System.Math.Max(min, sure - min * (s.Turns - turn)));
            // le dossier du monde vient le premier jour (1960 : A1, B1, C1 ; 2020 : V01… et N21 en MM) ; puis les dossiers à jour imposé
            // (Lina, jour 9), les pivots de la semaine pas encore venus et, en fin de semaine 2, les obligatoires pas encore venus
            var picks = pool.Where(c => c.premierJour && turn == 1).ToList();
            picks.AddRange(pool.Where(c => c.jourImpose == turn && !picks.Contains(c)));
            picks.AddRange(pool.Where(c => c.semaine == week && s.LastTurnOfWeek(turn) && !picks.Contains(c)));
            picks.AddRange(pool.Where(c => c.obligatoire && week >= 2 && s.LastTurnOfWeek(turn) && !picks.Contains(c)));
            // 2020 : au plus « total » dossiers dans la partie, en gardant la place de ceux qui viendront forcément plus tard et du
            // minimum de chaque jour qui reste (le jour 9, Lina n'est pas seule : une demande payante l'accompagne)
            if (s.Era.tirage.total > 0)
            {
                int later = s.Era.cas.Count(c => !s.Presented.ContainsKey(c.cle) && c.Present(s.Variants) && !picks.Contains(c) && Mandatory(c));
                int room = s.Era.tirage.total - s.Presented.Count - System.Math.Max(later, min * (s.Turns - turn));
                n = System.Math.Min(n, System.Math.Max(System.Math.Max(picks.Count, min), room));
            }
            bool wantsUrgencyPivot = false;
            foreach (var c in pool)
            {
                if (picks.Count >= n) break;
                if (picks.Contains(c)) continue;
                if (c.avecUrgence) { wantsUrgencyPivot = true; continue; } // décidé à la fin, selon les urgences du jour
                picks.Add(c);
            }
            if (wantsUrgencyPivot && picks.Any(Urgent))
            {
                var pivot = pool.First(c => c.avecUrgence);
                if (picks.Count >= max)
                {
                    var drop = picks.LastOrDefault(c => !Urgent(c) && !c.premierJour && !(c.semaine == week && s.LastTurnOfWeek(turn)));
                    if (drop != null) picks.Remove(drop);
                }
                if (picks.Count < max) picks.Add(pivot);
            }
            return picks;
        }

        // Vient forcément dans la partie (2020) : dossier du jour 1, à jour imposé, pivot de semaine, obligatoire.
        static bool Mandatory(CasData c) => c.premierJour || c.jourImpose > 0 || c.semaine > 0 || c.obligatoire;

        // Doit arriver le jour même de sa venue (fenêtre 1, J+1).
        static bool Urgent(CasData c) => c.fenetre == 1 && !c.avecUrgence;

        // Au guichet : la première personne de la file qui n'est pas sur le banc.
        public static Traveler Counter(GameState s) => s.Waiting.FirstOrDefault(t => !t.OnBench);

        // « Attendez un peu » : la personne retourne au bout de la file.
        public static Result Wait(GameState s, Traveler t)
        {
            if (!s.Waiting.Contains(t) || t.OnBench || s.Era.comptoirEntier) return Result.No(null);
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
            s.Declined.Add(t.Cas.cle);   // 28 nov. (soir) : un refus choisi
            Futures.Declined(s);         // 30 nov. (soir) : le signal « oust » de S'abriter
            bool hadOutcome = s.Outcomes.ContainsKey(t.Cas.cle), hadFate = t.Family && s.Fates.ContainsKey(t.Cas.fil);
            Close(s, t, Issue.Refuse);
            s.Refused++;
            s.OustToday.Add(t);
            oustUndo[t] = (hadOutcome, hadFate);
            return Result.Yes(t.Cas.Texte(Issue.Refuse) ?? t.Who + " s’en va.");
        }

        static void Close(GameState s, Traveler t, string issue)
        {
            s.Waiting.Remove(t);
            s.Settle(t, issue);
            s.Record(t, issue);
        }

        // 30 nov. (soir, Sophie) : changer d'avis le jour même : le voyageur renvoyé revient dans la file, comme si de rien n'était
        // (son refus, son issue, le compteur du signal « oust » de la semaine sont effacés). Seulement les renvoyés du jour.
        static readonly Dictionary<Traveler, (bool outcome, bool fate)> oustUndo = new Dictionary<Traveler, (bool, bool)>();
        public static Result Unrefuse(GameState s, Traveler t)
        {
            if (t == null || !s.OustToday.Contains(t) || s.Phase != Phase.Day) return Result.No(null);
            s.OustToday.Remove(t);
            s.Declined.Remove(t.Cas.cle);
            oustUndo.TryGetValue(t, out var before);
            oustUndo.Remove(t);
            if (!before.outcome) s.Outcomes.Remove(t.Cas.cle);
            if (t.Family && !before.fate) s.Fates.Remove(t.Cas.fil);
            s.Refused = System.Math.Max(0, s.Refused - 1);
            Futures.Undeclined(s);
            if (!s.Waiting.Contains(t)) s.Waiting.Add(t);
            return Result.Yes(t.Who + " revient au guichet.");
        }

        // Le soir d'un jour ouvert. Le dernier jour, tous ceux qui attendent encore (guichet, file, banc) sont « refusés ».
        // Sinon le banc reste (−pertePrimeBanc par nuit, compté pendant la nuit) ; la file suit le réglage fileLeSoir.
        public static void Evening(GameState s)
        {
            s.OustToday.Clear();   // (on ne change plus d'avis sur les renvoyés d'hier)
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
                // refonte de 1840 (comptoir entier) : qui ne peut plus arriver à l'heure part, refusé ; le banc reste un choix
                // (« Revenez demain » garde quelqu'un même en retard : son billet reste dû)
                if (!bench && s.Era.comptoirEntier && t.Delai < s.NextOpenDay(s.Day))
                {
                    Close(s, t, Issue.Refuse);
                    s.Refused++;
                    s.Night.Add(t.Who + " ne peut plus arriver à temps : refusé(e).");
                    continue;
                }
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
