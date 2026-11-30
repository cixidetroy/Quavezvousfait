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
        // la méthode mixte (30 nov., soir) : les critères comptés, ceux atteints, et leur part
        public int Criteres, Atteints;
        public double Mesure;
        public double Part => Criteres == 0 ? 0 : (double)Atteints / Criteres;
        public double Relatif;   // départage : Total ÷ moyenne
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

        // un compteur de la semaine (signaux comptés) : il augmente, et rend le nouveau nombre
        static int Count(GameState s, string name, int week)
        {
            if (!s.WeekCounts.TryGetValue(name, out var d)) s.WeekCounts[name] = d = new Dictionary<int, int>();
            d[week] = (d.TryGetValue(week, out var n) ? n : 0) + 1;
            return d[week];
        }

        // Un voyageur renvoyé par choix (« Oust ») : S'abriter, au moins 1 dans la semaine.
        public static void Declined(GameState s)
        {
            if (!Active(s)) return;
            if (Count(s, "oust", s.Week) >= 1) Signal(s, "oust", s.Week);
        }

        // Un renvoi annulé le jour même : le compteur de la semaine baisse ; à 0, la semaine ne compte plus pour S'abriter.
        public static void Undeclined(GameState s)
        {
            if (!Active(s) || !s.WeekCounts.TryGetValue("oust", out var d) || !d.TryGetValue(s.Week, out var n) || n <= 0) return;
            d[s.Week] = n - 1;
            if (n - 1 > 0) return;
            foreach (var f in s.Monde.futurs.Where(f => f.signal == "oust"))
                if (s.SignalWeeks.TryGetValue(f.nom, out var weeks)) weeks.Remove(s.Week);
        }

        // Les semaines de la partie (les semaines où il y a des jours ouverts).
        static IEnumerable<int> Weeks(GameState s) => Enumerable.Range(1, Math.Max(1, s.Turns)).Select(s.WeekOf).Distinct().OrderBy(w => w);

        // Démanteler : au plus 1 départ qui fume dans la semaine (0 compte) : vu à la fin de 1960, pour chaque semaine.
        static void CheckFewSmoke(GameState s)
        {
            foreach (int w in Weeks(s)) if (s.WeekCount("fume", w) <= 1) Signal(s, "peu-de-fumee", w);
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
            // 30 nov. (soir) : les départs qui fument (Démanteler) ; les trajets lents et propres (Préserver : au moins 5)
            if (suie > 0) Count(s, "fume", w);
            if (suie == 0 && r.Legs.All(l => l.Card.Speed <= 2) && Count(s, "lent-propre", w) >= 5) Signal(s, "lent-propre-5", w);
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
                if (tickets + bonus - r.Cost > 0)
                {
                    Signal(s, "international-rentable", w);
                    if (Count(s, "international-rentable", w) >= 3) Signal(s, "international-rentable-3", w);   // Commercer (30 nov., soir)
                }
            }
        }

        // Une arrivée (pas une étape de correspondance).
        public static void Arrived(GameState s, Traveler p, string issue, string city)
        {
            if (!Active(s)) return;
            int w = s.Week;
            if (Foreign(s, city))
            {
                Signal(s, "etranger", w);
                if (Count(s, "etranger", w) >= 4) Signal(s, "etranger-4", w);   // Conquérir (30 nov., soir) : au moins 4 dans la semaine
            }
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
            if (m.futurs.Any(f => f.moyenne > 0)) return DecideMixte(s);   // 30 nov. (soir) : la méthode mixte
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

        // ---- 30 nov. (soir, Sophie, « le choix du futur de 2020 ») : la méthode mixte, comme les 9 critères de 1960.
        // Pour chaque futur, jusqu'à 3 critères : (1) dossiers-signature à temps ≥ seuil ; (2) semaines de signal ≥ seuil ;
        // (3) une mesure de la partie de 1960. Un critère atteint = 1 point ; le futur qui atteint la plus grande part de ses
        // critères gagne. Égalité : le plus grand (total d'avant ÷ sa moyenne) ; puis l'inertie du monde. Seuils et moyennes : le JSON.
        public static FutureResult DecideMixte(GameState s)
        {
            var m = s.Monde;
            CheckFewSmoke(s);
            var res = new FutureResult();
            foreach (var f in m.futurs)
            {
                var sc = new FutureScore
                {
                    Nom = f.nom,
                    Signatures = s.SignatureOrder.Count(c => c.signature == f.nom),
                    Semaines = s.SignalWeeks.TryGetValue(f.nom, out var w) ? w.Count : 0
                };
                if (f.seuilSignatures >= 0) { sc.Criteres++; if (sc.Signatures >= f.seuilSignatures) sc.Atteints++; }
                if (f.seuilSemaines >= 0) { sc.Criteres++; if (sc.Semaines >= f.seuilSemaines) sc.Atteints++; }
                if (!string.IsNullOrEmpty(f.mesure))
                {
                    sc.Criteres++;
                    sc.Mesure = Mesure(s, f.mesure);
                    if (Compare(sc.Mesure, f.mesureSens, f.seuilMesure)) sc.Atteints++;
                }
                sc.Relatif = f.moyenne > 0 ? sc.Total / f.moyenne : sc.Total;
                res.Scores.Add(sc);
            }
            const double eps = 1e-9;
            double best = res.Scores.Max(x => x.Part);
            var tied = res.Scores.Where(x => x.Part > best - eps).ToList();
            if (tied.Count > 1)
            {
                double rel = tied.Max(x => x.Relatif);
                var tied2 = tied.Where(x => x.Relatif > rel - eps).ToList();
                if (tied2.Count == 1) { res.Departage = "égalité de critères : le plus au-dessus de sa moyenne"; tied = tied2; }
                else
                {
                    var names = tied2.Select(x => x.Nom).ToList();
                    var inert = m.futurs.FirstOrDefault(f => f.inertie && names.Contains(f.nom)) ?? m.futurs.First(f => names.Contains(f.nom));
                    res.Departage = "égalité : l’inertie du monde";
                    tied = tied2.Where(x => x.Nom == inert.nom).ToList();
                }
            }
            res.Nom = tied[0].Nom;
            res.Raison = Reason(s, m.futurs.First(f => f.nom == res.Nom));
            return res;
        }

        // Les mesures de la partie de 1960 (celles du simulateur : à l'heure = arrivés à temps ÷ voyageurs présentés).
        public static double Mesure(GameState s, string mesure)
        {
            switch (mesure)
            {
                case "suie": return s.SuieCount;
                case "aLheure": return s.Presented.Count == 0 ? 0 : (double)s.Delivered / s.Presented.Count;
                case "etranger": return s.ForeignServed;
                case "billets": return s.Ledgered(Caisse.Billets);
                case "frais": return -s.Ledgered(Caisse.Frais);
                case "renvoyes": return s.Declined.Count;
                default: return 0;
            }
        }

        static bool Compare(double v, string sens, double seuil)
        {
            const double eps = 1e-6;
            switch (sens)
            {
                case ">=": return v >= seuil - eps;
                case "<=": return v <= seuil + eps;
                case "=": return Math.Abs(v - seuil) < eps;
                default: return false;
            }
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
