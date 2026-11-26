using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    public class FutureScore
    {
        public string Nom;
        public int Signatures;   // dossiers-signature arrivés à temps
        public int Semaines;     // semaines où le signal de pratique est vérifié
        public int Pratique => Math.Min(2, Semaines);
        public int Total => 2 * Signatures + Pratique;
    }

    public class FutureResult
    {
        public string Nom;
        public string Raison;    // la phrase factuelle de la transition
        public string Departage; // comment l'égalité a été tranchée (pour le bilan de test), vide sans égalité
        public readonly List<FutureScore> Scores = new List<FutureScore>();
    }

    // Le passage de 1960 à 2020 (récap du 26 nov., section 4 ; GDD 1960 v4, section 05). Les compteurs restent internes :
    // score d'un futur = 2 × dossiers-signature arrivés à temps + 1 point par semaine où son signal est vérifié (2 au plus).
    // Égalité : le futur du dernier dossier-signature arrivé à temps, puis celui du dernier signal, sinon l'inertie du monde.
    public static class Futures
    {
        static bool Active(GameState s) => s.Monde != null && s.Monde.futurs.Count > 0;

        static bool Foreign(GameState s, string city) => s.Era.Ville(city)?.etranger ?? false;

        static void Signal(GameState s, string signal, int week)
        {
            foreach (var f in s.Monde.futurs.Where(f => f.signal == signal)) Mark(s, f.nom, week);
        }

        static void Mark(GameState s, string futur, int week)
        {
            if (!s.SignalWeeks.TryGetValue(futur, out var weeks)) s.SignalWeeks[futur] = weeks = new HashSet<int>();
            if (weeks.Add(week)) s.SignalOrder.Add(futur);
        }

        // Réparer, Replanter : un trajet sans Suie ET une Suie retirée du deck, la même semaine.
        static void CheckClean(GameState s, int week)
        {
            if (s.CleanTripWeeks.Contains(week) && s.SuieOutWeeks.Contains(week)) Signal(s, "propre-epure", week);
        }

        // Une Suie quitte le deck (Ramoneur, épuration du vendredi…).
        public static void SuieRemoved(GameState s)
        {
            if (!Active(s)) return;
            s.SuieOutWeeks.Add(s.Week);
            CheckClean(s, s.Week);
        }

        // Le vendredi : une carte épurée. Un véhicule qui fume compte pour Démanteler.
        public static void Purged(GameState s, Card c)
        {
            if (!Active(s) || c == null || c.Kind != CardKind.Transport || c.Smoke <= 0) return;
            Signal(s, "epure-polluant", s.Week);
        }

        // Un trajet part le soir avec ses passagers (jamais un trajet vide). suie : les Suie qu'il ajoute ; tickets : billets encaissés.
        public static void Departed(GameState s, Route r, int suie, int tickets)
        {
            if (!Active(s) || r.Pax.Count == 0) return;
            int w = s.Week;
            if (suie == 0) { s.CleanTripWeeks.Add(w); CheckClean(s, w); }
            if (suie > 0 && r.Legs.Any(l => l.Card.Speed >= 3)) Signal(s, "rapide-suie", w);
            if (r.Legs.Any(l => l.Edge.type == "air")) Signal(s, "air", w);
            if (r.Legs.Any(l => l.Edge.type == "tram")) Signal(s, "tram", w);
            // tous les passagers montent au départ du trajet : à deux dossiers ou plus, ils partagent le premier véhicule
            if (r.Pax.Count >= 2)
            {
                Signal(s, "partage", w);
                if (!r.Cities().Any(c => Foreign(s, c))) Signal(s, "partage-interieur", w);
            }
            // un voyage international payant qui rapporte plus qu'il ne coûte (billets + bonus de ceux qui arriveront à temps)
            if (tickets > 0 && r.Cities().Any(c => Foreign(s, c)))
            {
                int bonus = 0;
                foreach (var p in r.Pax)
                {
                    if (!RouteBuilder.Serves(r, p)) continue;
                    int arrival = r.StartDay + r.Legs.Take(RouteBuilder.Stop(r, p)).Sum(l => l.Days) - 1;
                    if (arrival <= p.Delai) bonus += p.Prime;
                }
                if (tickets + bonus - r.Cost > 0) Signal(s, "international-rentable", w);
            }
        }

        // Une arrivée (pas une étape de correspondance).
        public static void Arrived(GameState s, Traveler p, string issue, string city)
        {
            if (!Active(s)) return;
            int w = s.Week;
            if (Foreign(s, city)) Signal(s, "etranger", w);
            if (issue != Issue.ATemps) return;
            if (!string.IsNullOrEmpty(p.Cas.signature)) s.SignatureOrder.Add(p.Cas);
            foreach (var f in s.Monde.futurs.Where(f => f.signal == "dossiers" && !string.IsNullOrEmpty(f.dossiers)))
                if (f.dossiers.Split('|').Contains(p.Cas.id)) Mark(s, f.nom, w);
        }

        // ---------------------------------------------------------------- la fin de 1960

        public static FutureResult Decide(GameState s)
        {
            if (!Active(s)) return null;
            var m = s.Monde;
            var res = new FutureResult();
            foreach (var f in m.futurs)
                res.Scores.Add(new FutureScore
                {
                    Nom = f.nom,
                    Signatures = s.SignatureOrder.Count(c => c.signature == f.nom),
                    Semaines = s.SignalWeeks.TryGetValue(f.nom, out var w) ? w.Count : 0
                });
            int best = res.Scores.Max(x => x.Total);
            var tied = res.Scores.Where(x => x.Total == best).Select(x => x.Nom).ToList();
            if (tied.Count == 1) res.Nom = tied[0];
            else
            {
                var lastSig = s.SignatureOrder.LastOrDefault(c => tied.Contains(c.signature));
                var lastSignal = s.SignalOrder.LastOrDefault(tied.Contains);
                if (lastSig != null) { res.Nom = lastSig.signature; res.Departage = "égalité : dernier dossier-signature arrivé à temps (" + lastSig.qui + ")"; }
                else if (lastSignal != null) { res.Nom = lastSignal; res.Departage = "égalité : dernier signal de pratique"; }
                else
                {
                    res.Nom = (m.futurs.FirstOrDefault(f => f.inertie && tied.Contains(f.nom)) ?? m.futurs.First(f => tied.Contains(f.nom))).nom;
                    res.Departage = "aucun indice : l’inertie du monde";
                }
            }
            res.Raison = Reason(s, m.futurs.First(f => f.nom == res.Nom));
            return res;
        }

        // « Vous avez mené à temps André Delcourt et Émile Halleux, et vous avez fait partir des trajets rapides qui fument (2 semaines). »
        static string Reason(GameState s, FuturData f)
        {
            var names = s.SignatureOrder.Where(c => c.signature == f.nom).Select(c => c.qui).Distinct().ToList();
            int weeks = s.SignalWeeks.TryGetValue(f.nom, out var w) ? w.Count : 0;
            // trois noms au plus, les derniers arrivés : la phrase doit rester lisible
            if (names.Count > 3)
            {
                int more = names.Count - 3;
                names = names.Skip(more).ToList();
                names.Add(more + (more > 1 ? " autres dossiers" : " autre dossier"));
            }
            string done = names.Count > 0 ? "mené à temps " + List(names) : null;
            string practice = weeks > 0 && !string.IsNullOrEmpty(f.phrase) ? f.phrase + " (" + weeks + (weeks > 1 ? " semaines)" : " semaine)") : null;
            if (done == null && practice == null) return "Aucun voyage n’a infléchi la trajectoire : la société a suivi sa pente.";
            return "Vous avez " + (done != null && practice != null ? done + ", et vous avez " + practice : done ?? practice) + ".";
        }

        static string List(List<string> l) =>
            l.Count == 1 ? l[0] : string.Join(", ", l.Take(l.Count - 1)) + " et " + l[l.Count - 1];

        // Les arcs à résolution commune (le corridor de Liège) : le premier état dont tous les dossiers sont arrivés à temps.
        public static void ResolveArcs(GameState s)
        {
            foreach (var arc in s.Era.arcs)
            {
                foreach (var e in arc.etats)
                {
                    var ids = string.IsNullOrEmpty(e.aTemps) ? new string[0] : e.aTemps.Split('|');
                    if (!ids.All(id => s.Era.cas.Any(c => c.id == id && s.Outcomes.TryGetValue(c.cle, out var o) && o == Issue.ATemps))) continue;
                    s.ArcStates[arc.cle] = e.nom;
                    break;
                }
            }
        }

        public static ArcEtatData ArcState(GameState s, ArcData arc) =>
            s.ArcStates.TryGetValue(arc.cle, out var n) ? arc.etats.Find(e => e.nom == n) : null;
    }
}
