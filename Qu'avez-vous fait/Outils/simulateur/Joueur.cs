using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone.Sim
{
    // Un robot plus proche d'un joueur attentif : pour chaque voyageur (les mieux payés d'abord), un trajet posé où il monte à
    // l'heure ; sinon le ticket de la main qui l'amène à l'heure (le moins cher, puis celui qui laisse le plus de places), posé
    // comme au clic (« le voyageur d'abord ») ; sinon, s'il peut encore attendre demain, il attend ; sinon un trajet en retard
    // s'il rapporte quelque chose. Les voyageurs de la succursale attendent dans sa ville et partent de là.
    public class Joueur : Robot
    {
        public string Branch;            // ville de la succursale (null : pas de succursale)
        public double Part = 0.33;       // part des nouveaux voyageurs qui partent de la succursale
        public int BranchCost = 10;
        public int BranchFromWeek = 2;   // ouverte au premier atelier : ses voyageurs arrivent à partir de la semaine 2
        public bool Near;                // de proximité : seulement les voyageurs dont la ville est plus proche de la succursale que de Bruxelles
        readonly Random rng;
        readonly HashSet<string> seen = new HashSet<string>();
        bool open;

        public Joueur(int seed) { rng = new Random(seed * 7919 + 13); }

        public override void Play(GameState s, Stats st)
        {
            if (Branch != null) Origin = new Dictionary<string, string>();
            int guard = 0;
            while (s.Phase != Phase.End && guard++ < 100)
            {
                if (s.Phase == Phase.Day)
                {
                    DayFlow.AutoCompose(s);   // main choisie (28 nov.)
                    Arrivals(s);
                    var people = s.Waiting.Where(t => !t.OnBench).Concat(s.Transfers.Where(t => t.Ready <= s.Day))
                        .OrderByDescending(t => t.Cas.billet + t.Prime).ToList();
                    foreach (var t in people) Serve(s, t, late: false);
                    // second passage : ceux qui ne pourront plus être à l'heure demain partent en retard plutôt que pas du tout
                    foreach (var t in people.Where(t => s.Waiting.Contains(t) || s.Transfers.Contains(t)))
                        if (s.LastTurn || t.Delai < s.NextOpenDay(s.Day)) Serve(s, t, late: true);
                    Count(s, st);
                    DayFlow.Evening(s);
                }
                else if (s.Phase == Phase.Evening || s.Phase == Phase.Deck)
                {
                    var o = s.Shop.Where(x => x.Price <= s.Money - 4).OrderBy(x => x.Price).FirstOrDefault();
                    if (o != null) DayFlow.Buy(s, o);
                    if (s.Atelier != null)
                    {
                        if (Branch != null && !open && s.Money >= BranchCost) { s.Cash("succursale", -BranchCost); open = true; }
                        if (DayFlow.StartUpgrade(s).Ok) DayFlow.ApplyUpgrade(s, s.Atelier.ToUpgrade.ModChoices[0]);
                        if (s.Atelier.Picks.Count > 0) DayFlow.Pick(s, s.Atelier.Picks[0]);
                    }
                    DayFlow.Night(s);
                }
            }
        }

        // Succursale : une part des nouveaux voyageurs (sauf ceux qui vont dans sa ville) attendent à la succursale.
        void Arrivals(GameState s)
        {
            foreach (var t in s.Waiting.ToList())
            {
                if (!seen.Add(t.Cas.cle)) continue;
                if (Branch == null || !open || s.Week < BranchFromWeek || t.Ville == Branch) continue;
                if (Near && Dist(s, Branch, t.Ville) >= Dist(s, "bru", t.Ville)) continue;
                if (rng.NextDouble() >= Part) continue;
                s.Waiting.Remove(t);
                t.At = Branch;
                t.Ready = s.Day;
                s.Transfers.Add(t);
                Origin[t.Cas.cle] = Branch;
            }
        }

        // Distance (somme des longueurs) entre deux villes par les tronçons ouverts, tous terrains confondus.
        static int Dist(GameState s, string a, string b)
        {
            var d = new Dictionary<string, int> { [a] = 0 };
            var todo = new List<string> { a };
            while (todo.Count > 0)
            {
                var c = todo.OrderBy(x => d[x]).First();
                todo.Remove(c);
                foreach (var e in s.Era.troncons.Where(e => e.Touche(c) && s.EdgeExists(e)))
                {
                    var o = e.Autre(c);
                    int nd = d[c] + e.longueur;
                    if (!d.TryGetValue(o, out var cur) || nd < cur) { d[o] = nd; todo.Add(o); }
                }
            }
            return d.TryGetValue(b, out var r) ? r : 999;
        }

        void Serve(GameState s, Traveler t, bool late)
        {
            // un trajet déjà posé
            var r = s.Routes.Where(x => x.Pax.Count >= 0).Select(x => (x, k: RouteBuilder.CheckPax(s, t, x)))
                .Where(p => p.k.Ok && !p.k.WrongCity && (late || p.k.OnTime)).Select(p => p.x).FirstOrDefault();
            if (r != null) { RouteBuilder.Board(s, t, r); return; }
            // un ticket de la main
            var offers = s.FreeHand.Where(c => c.Kind == CardKind.Transport).Select(c => (c, o: RouteBuilder.OfferFor(s, c, t)))
                .Where(p => p.o != null && p.o.Ok && !p.o.Partial && (late || p.o.OnTime)).ToList();
            if (offers.Count == 0) return;
            var best = offers.OrderBy(p => p.o.OnTime ? 0 : 1).ThenBy(p => p.c.Cost).ThenBy(p => p.o.Arrival).ThenByDescending(p => p.o.Spare).First();
            // en retard : seulement si ça rapporte (billet moins frais)
            if (!best.o.OnTime && t.Cas.billet - best.c.Cost <= 0) return;
            RouteBuilder.PlaceFor(s, best.c, t);
        }
    }
}
