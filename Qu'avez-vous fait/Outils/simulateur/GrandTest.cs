using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Le grand test d'équilibrage de 1840 (demande de Sophie, 29 nov.) : 5 robots, les mesures de variété, de choix, d'argent,
// de Suie et de monde, et l'enregistrement des résultats (CSV). Les jeux d'essai sont dans GrandTestJeux.cs.
// Rien n'est changé dans le jeu : les variantes sont appliquées en mémoire aux données chargées.
namespace BureauCarbone.Sim
{
    // Les 5 façons de jouer (bloc 1 du cahier des charges).
    public enum Style { Presse, Soigneux, Casanier, Scrupuleux, Voyageur }

    // Ce qui est arrivé à un cas dans une partie.
    public class CasRec
    {
        public int Tour;            // jour ouvert de sa venue (1 à 9)
        public string Issue = "";   // à l'heure, en retard, refusé, mauvaise ville
        public bool Choisi;         // refusé par choix du robot (sinon : refus subi)
        public string Tickets = ""; // les tickets de son voyage (« cavalier+messager »)
        public int Jours;           // jours de voyage
        public int Arrivee;         // jour du calendrier de son arrivée (0 : pas parti)
        public bool VraiChoix;      // le jour de sa pose, au moins deux solutions différentes à l'heure
    }

    // Tout ce qu'on note d'une partie.
    public class Partie
    {
        public int Seed;
        public string Monde = "";
        public int SuieFin, EtrangerCas, EtrangerPlaces, ArgentFin, Depense, BilletsSoir;
        public int Presentes, AHeure, Retard, RefusChoisi, RefusSubi, MauvaiseVille;
        public readonly int[] RefusRaison = new int[4];         // loin, Suie, moral, proche (main pleine)
        public readonly int[] RefusChoisiJour = new int[12], RefusSubiJour = new int[12], Blocage = new int[12];
        public int Occasions, VraisChoix, AttenteVoulue, BlocageArgent;   // BlocageArgent : bloqué seulement parce que la caisse ne peut pas avancer les frais
        public readonly int[] Duree = new int[4];               // 1 jour, 2 à 3, 4 à 6, 7 et plus
        public int Voyages, DureeSomme, DureeMax, JoursPlaces;
        public readonly int[] ArriveeJour = new int[7];         // lundi … dimanche
        public readonly int[] Reste = new int[5];               // délai restant à la pose : déjà en retard, 0, 1, 2 à 3, 4 et plus
        public readonly Dictionary<string, int> Poses = new Dictionary<string, int>(), Places = new Dictionary<string, int>(), Pax = new Dictionary<string, int>();
        public int Jours, JoursRien, JoursDeborde, MatinsSansChoix;
        public readonly int[] EnRoute = new int[12], Libres = new int[12], Hasard = new int[12], SuieMatin = new int[12], Caisse = new int[12];
        // les 5 moments d'achat : vendredi 1, lundi 2, vendredi 2, lundi 3, vendredi 3
        public readonly int[] BoutiqueArgent = new int[5], BoutiquePayables = new int[5], BoutiqueProps = new int[5], BoutiqueAchats = new int[5];
        public readonly bool[] BoutiqueVue = new bool[5];
        public readonly Dictionary<string, int> Ledger = new Dictionary<string, int>();
        public readonly List<string> Achats = new List<string>();
        public readonly Dictionary<string, CasRec> Cas = new Dictionary<string, CasRec>();

        public static void Add(Dictionary<string, int> d, string k, int n) { d.TryGetValue(k, out var v); d[k] = v + n; }
    }

    // Une façon d'emmener un voyageur : monter dans un trajet posé, un ticket, ou deux tickets à la suite.
    public class Sol
    {
        public Route Route;      // un trajet déjà posé (sans ticket de plus)
        public Card A, B;        // un ticket (A), ou deux à la suite (A jusqu'à Via, puis B)
        public string Via;
        public int Arrival, Cost, Smoke, Spare, Seats;
        public bool OnTime;
        public IEnumerable<Card> Cards { get { if (A != null) yield return A; if (B != null) yield return B; } }
    }

    // Le robot du grand test. Parti du joueur attentif de Ressenti.cs : il lit les bordereaux avant de composer sa main, prend
    // le billet du soir, sait monter deux tickets à la suite, achète le lundi et le vendredi (Boutique.AutoShop).
    // Ce qui change d'un robot à l'autre : l'ordre où il sert, le ticket qu'il préfère, et ce qu'il refuse.
    public class Agent
    {
        public readonly Style St;
        public readonly Partie P = new Partie();
        public static readonly string[] Moraux = { "D06", "D17", "D18", "D20" };   // les fileuses, l'huissier, le sergent, le baron
        Dictionary<string, int> dist;

        public Agent(Style st) { St = st; }

        // Soigneux et Scrupuleux : seulement des tickets qui ne fument pas, et les achats « contre la Suie ».
        bool Propre => St == Style.Soigneux || St == Style.Scrupuleux;

        public static string Nom(Style s)
        {
            switch (s) { case Style.Presse: return "Pressé"; case Style.Soigneux: return "Soigneux"; case Style.Casanier: return "Casanier";
                case Style.Scrupuleux: return "Scrupuleux"; default: return "Voyageur"; }
        }

        // ---------------------------------------------------------------- la partie

        public Partie Play(GameState s, int seed)
        {
            P.Seed = seed;
            dist = Distances(s);
            int guard = 0;
            while (s.Phase != Phase.End && guard++ < 300)
            {
                if (s.Phase == Phase.Monday) { Acheter(s); DayFlow.Night(s); continue; }
                if (s.Phase == Phase.Day) { Jour(s); continue; }
                // le soir d'un jour ouvert : le billet du soir ; le vendredi : les achats
                if (s.EveningPicks.Count > 0)
                {
                    var pick = BilletDuSoir(s);
                    if (pick != null && DayFlow.ChooseEvening(s, pick).Ok) P.BilletsSoir++;
                }
                if (Boutique.Shopping(s)) Acheter(s);
                DayFlow.Night(s);
            }
            if (s.Phase != Phase.End) throw new Exception("partie non finie, graine " + seed);
            Fin(s);
            return P;
        }

        // Le billet du soir : le Pressé prend le plus rapide ; le Soigneux et le Scrupuleux, un ticket qui ne fume pas ;
        // les deux autres font comme le joueur attentif (le plus gros : places × vitesse).
        Card BilletDuSoir(GameState s)
        {
            if (St == Style.Presse) return s.EveningPicks.OrderByDescending(c => c.Speed).ThenByDescending(c => c.Seats).First();
            return s.EveningPicks.OrderBy(c => Propre ? c.Smoke : 0).ThenByDescending(c => c.Seats * c.Speed).First();
        }

        // Le lundi ou le vendredi : on note ce qu'on pourrait payer, puis le robot achète (règle du jeu : Boutique.AutoShop).
        void Acheter(GameState s)
        {
            int i = s.Phase == Phase.Monday ? (s.Day <= 8 ? 1 : 3) : (s.Day <= 5 ? 0 : s.Day <= 12 ? 2 : 4);
            var props = s.Proposals.Where(p => !p.Sold && !(p.Kind == Proposal.Ramoneur && s.SuieCount == 0)).OrderBy(p => p.Price).ToList();
            int reste = s.Money, payables = 0;
            foreach (var p in props) { if (p.Price > reste) break; reste -= p.Price; payables++; }
            P.BoutiqueVue[i] = true; P.BoutiqueArgent[i] = s.Money; P.BoutiquePayables[i] = payables; P.BoutiqueProps[i] = props.Count;
            int avant = s.Purchases.Count;
            Boutique.AutoShop(s, Propre);
            P.BoutiqueAchats[i] = s.Purchases.Count - avant;
        }

        // ---------------------------------------------------------------- la journée

        void Jour(GameState s)
        {
            int tour = s.Turn;
            P.Jours++;
            // le matin, avant de composer : la caisse, la Suie, les tickets tirés au hasard, en route, libres
            P.Caisse[tour] = s.Money; P.SuieMatin[tour] = s.SuieCount; P.Hasard[tour] = s.AtRandom.Count;
            P.EnRoute[tour] = s.Deck.Count(c => s.IsAway(c));
            int libres = s.Deck.Count(c => c.Kind == CardKind.Transport && !s.IsAway(c));
            P.Libres[tour] = libres;
            if (libres <= s.HandSize) P.MatinsSansChoix++;   // tous les tickets libres tiennent dans la main : rien à choisir
            Composer(s);

            int tickets = s.Hand.Count(c => c.Kind == CardKind.Transport);
            var people = s.Waiting.Where(t => !t.OnBench).Concat(s.Transfers.Where(t => t.Ready <= s.Day)).ToList();
            foreach (var t in people) Rec(s, t);
            if (people.Count > tickets) P.JoursDeborde++;

            // 1. les refus de principe, dès que le voyageur se présente
            foreach (var t in people.ToList())
            {
                int raison = RefusDePrincipe(t);
                if (raison >= 0 && Refuser(s, t, raison, tour)) people.Remove(t);
            }

            // 2. servir, dans l'ordre du robot
            var attente = new List<Traveler>();
            foreach (var t in Priorite(people))
            {
                var main = s.FreeHand.Where(c => c.Kind == CardKind.Transport).ToList();
                var aLHeure = Options(s, t, main, true, false).Where(o => o.OnTime).ToList();
                // un vrai choix : au moins deux solutions de la main, à l'heure, qui diffèrent par le coût, le jour d'arrivée ou la Suie
                bool vrai = aLHeure.Where(o => o.Route == null).Select(o => (o.Cost, o.Arrival, o.Smoke)).Distinct().Count() >= 2;
                P.Occasions++;
                if (vrai) P.VraisChoix++;
                var best = Meilleure(aLHeure.Where(Accepte));
                if (best != null && Appliquer(s, t, best))
                {
                    if (vrai) Rec(s, t).VraiChoix = true;
                    NotePose(s, t);
                    continue;
                }
                if (aLHeure.Count == 0)
                {
                    P.Blocage[tour]++;   // bloqué : aucun ticket de la main ne l'amène à l'heure
                    // la caisse seule le bloque-t-elle ? (les frais se paient avant d'encaisser le billet) : même essai, caisse pleine
                    int caisse = s.Money;
                    s.Money += 1000;
                    if (Options(s, t, main, true, false).Any(o => o.OnTime)) P.BlocageArgent++;
                    s.Money = caisse;
                }
                else P.AttenteVoulue++;                       // un ticket le pourrait, mais le robot n'en veut pas (il fume)
                attente.Add(t);
            }

            // 3. ceux qui restent : attendre demain si c'est encore possible, refuser, ou partir en retard
            int next = s.NextOpenDay(s.Day);
            foreach (var t in attente)
            {
                bool peutAttendre = !s.LastTurn && next > 0 && t.Delai >= next;
                // le Voyageur : une ville proche, et tous les tickets de la main sont partis pour d'autres
                if (St == Style.Voyageur && Proche(t) && tickets > 0 && !s.FreeHand.Any(c => c.Kind == CardKind.Transport))
                { Refuser(s, t, 3, tour); continue; }
                if (Propre)
                {
                    // le Soigneux : ce qui ne peut arriver à l'heure qu'en fumant, il le refuse. Même en partant ce soir, aucun
                    // ticket sans fumée du jeu (assez grand) n'arrive à temps, alors qu'un Train ou un Vapeur le pourrait ;
                    // et aucun de ses propres tickets libres ne le peut non plus (objets et améliorations compris).
                    int propre = JoursAuPlusVite(s, t, true), tous = JoursAuPlusVite(s, t, false);
                    if (s.Day + propre - 1 > t.Delai && s.Day + tous - 1 <= t.Delai)
                    {
                        var dispo = s.FreeHand.Concat(s.Available).Where(c => c.Kind == CardKind.Transport).ToList();
                        if (!Options(s, t, dispo, true, false).Any(o => o.OnTime && Accepte(o))) { Refuser(s, t, 1, tour); continue; }
                    }
                }
                if (peutAttendre) continue;
                // en retard plutôt que pas du tout, si le billet paie les frais
                var main = s.FreeHand.Where(c => c.Kind == CardKind.Transport).ToList();
                var tard = Options(s, t, main, true, false).Where(o => Accepte(o) && t.Cas.billet - o.Cost > 0)
                    .OrderBy(o => o.Cost).ThenBy(o => o.Arrival).FirstOrDefault();
                if (tard != null && Appliquer(s, t, tard)) NotePose(s, t);
            }

            // le soir : ce qui part
            bool depart = false;
            foreach (var r in s.Routes.Where(x => x.Pax.Count > 0))
            {
                depart = true;
                for (int i = 0; i < r.Legs.Count; i++)
                {
                    string k = r.Legs[i].Card.T.cle;
                    Partie.Add(P.Poses, k, 1); Partie.Add(P.Places, k, r.Legs[i].Seats); Partie.Add(P.Pax, k, RouteBuilder.Seats(r, i));
                }
                foreach (var p in r.Pax.Where(p => RouteBuilder.Serves(r, p)))
                {
                    int stop = RouteBuilder.Stop(r, p);
                    int jours = r.Legs.Take(stop).Sum(l => l.Days), arrivee = r.StartDay + jours - 1;
                    P.Voyages++; P.DureeSomme += jours; P.DureeMax = Math.Max(P.DureeMax, jours);
                    P.Duree[jours <= 1 ? 0 : jours <= 3 ? 1 : jours <= 6 ? 2 : 3]++;
                    P.ArriveeJour[(arrivee - 1) % 7]++;
                    P.JoursPlaces += jours * p.Places;
                    if (p.Cas.etranger) P.EtrangerPlaces += p.Places;
                    var rec = Rec(s, p);
                    rec.Tickets = string.Join("+", r.Legs.Take(stop).Select(l => l.Card.T.cle));
                    rec.Jours = jours; rec.Arrivee = arrivee;
                }
            }
            if (!depart) P.JoursRien++;
            var avant = new HashSet<string>(s.Outcomes.Where(kv => kv.Value == Issue.Refuse).Select(kv => kv.Key));
            DayFlow.Evening(s);
            // les refus subis ce soir : encore là le dernier soir, ou plus aucun moyen d'arriver à l'heure
            P.RefusSubiJour[tour] += s.Outcomes.Count(kv => kv.Value == Issue.Refuse && !avant.Contains(kv.Key) && !s.Declined.Contains(kv.Key));
        }

        CasRec Rec(GameState s, Traveler t)
        {
            if (!P.Cas.TryGetValue(t.Cas.id, out var r)) P.Cas[t.Cas.id] = r = new CasRec { Tour = s.Presented.TryGetValue(t.Cas.cle, out var j) ? j : s.Turn };
            return r;
        }

        void NotePose(GameState s, Traveler t)
        {
            int reste = t.Delai - s.Day;
            P.Reste[reste < 0 ? 0 : reste == 0 ? 1 : reste == 1 ? 2 : reste <= 3 ? 3 : 4]++;
        }

        bool Refuser(GameState s, Traveler t, int raison, int tour)
        {
            if (!s.Waiting.Contains(t) || !WaitingRoom.Refuse(s, t).Ok) return false;
            P.RefusRaison[raison]++; P.RefusChoisiJour[tour]++;
            return true;
        }

        // ---------------------------------------------------------------- les règles de chaque robot

        // -1 : il sert ; 0 : refusé parce que c'est loin (Casanier : Paris, Londres) ; 2 : refus moral (Scrupuleux).
        int RefusDePrincipe(Traveler t)
        {
            if (St == Style.Casanier && (t.Ville == "par" || t.Ville == "lon")) return 0;
            if (St == Style.Scrupuleux && Moraux.Contains(t.Cas.id)) return 2;
            return -1;
        }

        int Dist(Traveler t) => dist.TryGetValue(t.Ville, out var d) ? d : 99;
        bool Proche(Traveler t) => Dist(t) <= 2;   // Anvers, Gand

        // L'ordre où le robot sert : le Casanier, les villes proches d'abord ; le Voyageur, Paris, Lille et Londres d'abord
        // (les plus lointaines en premier) ; les autres, les plus pressés d'abord, puis les mieux payés.
        List<Traveler> Priorite(IEnumerable<Traveler> people)
        {
            switch (St)
            {
                case Style.Casanier: return people.OrderBy(Dist).ThenBy(t => t.Delai).ThenByDescending(t => t.Cas.billet).ToList();
                case Style.Voyageur: return people.OrderBy(t => t.Cas.etranger ? 0 : 1).ThenByDescending(t => t.Cas.etranger ? Dist(t) : 0)
                    .ThenBy(t => t.Delai).ThenByDescending(t => t.Cas.billet).ToList();
                default: return people.OrderBy(t => t.Delai).ThenByDescending(t => t.Cas.billet).ToList();
            }
        }

        bool Accepte(Sol o) => !Propre || o.Smoke == 0;

        // Le ticket préféré, parmi les solutions données : le Pressé, l'arrivée la plus tôt ; les autres, le moins cher.
        Sol Meilleure(IEnumerable<Sol> opts)
        {
            if (St == Style.Presse) return opts.OrderBy(o => o.Arrival).ThenBy(o => o.Cost).ThenByDescending(o => o.Spare).FirstOrDefault();
            return opts.OrderBy(o => o.Cost).ThenBy(o => o.Arrival).ThenByDescending(o => o.Spare).FirstOrDefault();
        }

        // Les tickets pour compléter la main : le Pressé, les plus rapides ; le Soigneux, ceux qui ne fument pas, les moins chers.
        IEnumerable<Card> Complement(IEnumerable<Card> cards)
        {
            var tr = cards.OrderBy(c => c.Kind == CardKind.Transport ? 0 : 1);
            if (Propre) return tr.ThenBy(c => c.Smoke).ThenBy(c => c.Cost).ThenByDescending(c => c.Speed);
            return tr.ThenByDescending(c => c.Speed).ThenByDescending(c => c.Seats);
        }

        // ---------------------------------------------------------------- composer sa main, le matin

        class Plan { public string Ville; public int Left, Arrival; }

        // Après avoir lu les bordereaux : pour chaque voyageur, dans l'ordre du robot, les tickets (un, ou deux à la suite) de sa
        // solution préférée entrent dans la main ; deux voyageurs pour la même ville partagent un ticket s'il a la place.
        // Le reste de la main : les tickets que le robot préfère. Puis le guichet ouvre.
        void Composer(GameState s)
        {
            if (!s.Composing) return;
            var plans = new List<Plan>();
            var pris = new HashSet<Card>();
            int budget = s.Money;
            foreach (var t in Priorite(s.Waiting.Where(x => !x.OnBench)))
            {
                if (RefusDePrincipe(t) >= 0) continue;
                var deja = plans.FirstOrDefault(p => p.Ville == t.Ville && p.Left >= t.Places && p.Arrival <= t.Delai);
                if (deja != null) { deja.Left -= t.Places; continue; }
                var pool = s.Hand.Concat(s.Available).Where(c => c.Kind == CardKind.Transport && !pris.Contains(c)).ToList();
                var sol = Meilleure(Options(s, t, pool, false, true).Where(o => o.OnTime && o.Cost <= budget && Accepte(o)));
                if (sol == null) continue;
                var manque = sol.Cards.Where(c => !s.Hand.Contains(c)).ToList();
                if (s.Hand.Count + manque.Count > s.HandSize) continue;
                foreach (var c in manque) DayFlow.TakeInHand(s, c);
                foreach (var c in sol.Cards) pris.Add(c);
                budget -= sol.Cost;
                plans.Add(new Plan { Ville = t.Ville, Left = sol.Seats - t.Places, Arrival = sol.Arrival });
            }
            foreach (var c in Complement(s.Available).ToList())
            {
                if (s.Hand.Count >= s.HandTarget) break;
                DayFlow.TakeInHand(s, c);
            }
            DayFlow.OpenCounter(s);
        }

        // ---------------------------------------------------------------- les solutions pour un voyageur

        static string Sig(Card c) => c.T.cle + "/" + string.Join(",", c.Mods) + "/" + c.DaySeats + "/" + c.DaySpeed;

        // Toutes les façons d'emmener « t » avec ces tickets, selon les vraies règles (RouteBuilder) : un trajet déjà posé, un
        // ticket seul, deux tickets à la suite (le premier est posé pour essayer, puis retiré). Deux tickets pareils ne sont
        // essayés qu'une fois. paresseux : les enchaînements seulement si aucun ticket seul n'arrive à l'heure (plus rapide).
        List<Sol> Options(GameState s, Traveler t, List<Card> cards, bool routes, bool paresseux)
        {
            var list = new List<Sol>();
            if (routes)
                foreach (var r in s.Routes)
                {
                    var k = RouteBuilder.CheckPax(s, t, r);
                    if (k.Ok && !k.WrongCity) list.Add(new Sol { Route = r, Arrival = k.Arrival, OnTime = k.OnTime });
                }
            var types = cards.Where(c => !s.CardUsed(c)).GroupBy(Sig).Select(g => g.First()).ToList();
            foreach (var c in types)
            {
                var o = RouteBuilder.OfferFor(s, c, t);
                if (o != null && o.Ok && !o.Partial)
                    list.Add(new Sol { A = c, Arrival = o.Arrival, OnTime = o.OnTime, Cost = c.Cost, Smoke = c.Smoke, Spare = o.Spare, Seats = c.Seats });
            }
            if (paresseux && list.Any(o => o.OnTime && Accepte(o))) return list;
            string here = t.At ?? "bru";
            foreach (var a in types)
            {
                if (a.Seats < t.Places) continue;
                foreach (var f in RouteBuilder.CityFits(s, a).Where(f => f.Ok && f.Route == null && !f.Prepend && f.From == here && f.To != t.Ville && !f.Locked).ToList())
                {
                    if (!RouteBuilder.PlaceFit(s, a, f).Ok) continue;
                    var ra = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == a));
                    if (ra != null)
                        foreach (var b in cards.Where(c => c != a && !s.CardUsed(c)).GroupBy(Sig).Select(g => g.First()))
                        {
                            var o = RouteBuilder.OfferFor(s, b, t);
                            if (o == null || !o.Ok || o.Partial || o.Fit.Route != ra) continue;
                            list.Add(new Sol { A = a, B = b, Via = f.To, Arrival = o.Arrival, OnTime = o.OnTime, Cost = a.Cost + b.Cost, Smoke = a.Smoke + b.Smoke,
                                Spare = o.Spare, Seats = Math.Min(a.Seats, b.Seats) });
                        }
                    Retirer(s, a);
                }
            }
            return list;
        }

        static void Retirer(GameState s, Card c)
        {
            var r = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == c));
            if (r == null) return;
            int i = r.Legs.FindIndex(l => l.Card == c);
            if (i >= 0) RouteBuilder.Cut(s, r, i);
        }

        // Poser la solution et faire monter le voyageur. Si ça échoue en route, tout est retiré.
        bool Appliquer(GameState s, Traveler t, Sol o)
        {
            if (o.Route != null) return RouteBuilder.Board(s, t, o.Route).Ok;
            if (o.B == null)
            {
                if (!RouteBuilder.PlaceFor(s, o.A, t).Ok) return false;
                if (s.Routes.Any(x => x.Pax.Contains(t))) return true;
                Retirer(s, o.A);
                return false;
            }
            string here = t.At ?? "bru";
            var f = RouteBuilder.CityFits(s, o.A).FirstOrDefault(x => x.Ok && x.Route == null && !x.Prepend && x.From == here && x.To == o.Via && !x.Locked);
            if (f == null || !RouteBuilder.PlaceFit(s, o.A, f).Ok) return false;
            if (RouteBuilder.PlaceFor(s, o.B, t).Ok && s.Routes.Any(x => x.Pax.Contains(t))) return true;
            Retirer(s, o.B); Retirer(s, o.A);
            return false;
        }

        // Les jours du plus court voyage pour ce voyageur avec les tickets du jeu (pas seulement ceux du deck) qui ont assez de
        // places, un ticket par tronçon, sur les lignes ouvertes ; sansFumee : seulement les tickets qui ne fument pas.
        static int JoursAuPlusVite(GameState s, Traveler t, bool sansFumee)
        {
            var list = s.Era.transports.Where(x => x.places >= t.Places && (!sansFumee || x.fumee == 0)).ToList();
            string from = t.At ?? "bru";
            var d = new Dictionary<string, int> { [from] = 0 };
            var todo = new List<string> { from };
            while (todo.Count > 0)
            {
                var c = todo.OrderBy(x => d[x]).First();
                todo.Remove(c);
                foreach (var e in s.Era.troncons.Where(e => e.Touche(c) && s.EdgeOpen(e)))
                {
                    var ok = list.Where(x => x.type == e.type).ToList();
                    if (ok.Count == 0) continue;
                    int nd = d[c] + RouteBuilder.LegDays(e.longueur, ok.Max(x => x.vitesse));
                    var o = e.Autre(c);
                    if (!d.TryGetValue(o, out var cur) || nd < cur) { d[o] = nd; todo.Add(o); }
                }
            }
            return d.TryGetValue(t.Ville, out var r) ? r : 9999;
        }

        // La longueur du plus court chemin depuis Bruxelles (tous terrains, sans les lignes du lundi).
        public static Dictionary<string, int> Distances(GameState s) => Distances(s.Era);
        public static Dictionary<string, int> Distances(EpoqueData era)
        {
            var d = new Dictionary<string, int> { ["bru"] = 0 };
            var todo = new List<string> { "bru" };
            while (todo.Count > 0)
            {
                var c = todo.OrderBy(x => d[x]).First();
                todo.Remove(c);
                foreach (var e in era.troncons.Where(e => e.Touche(c) && e.lundi <= 0 && e.lundiAchat <= 0))
                {
                    var o = e.Autre(c);
                    int nd = d[c] + e.longueur;
                    if (!d.TryGetValue(o, out var cur) || nd < cur) { d[o] = nd; todo.Add(o); }
                }
            }
            return d;
        }

        // ---------------------------------------------------------------- la fin

        void Fin(GameState s)
        {
            P.Monde = s.World ?? "";
            P.SuieFin = s.SuieCount; P.EtrangerCas = s.ForeignServed; P.ArgentFin = s.Money;
            P.Depense = s.Purchases.Sum(p => p.price);
            foreach (var kv in s.Ledger) P.Ledger[kv.Key] = kv.Value;
            foreach (var p in s.Purchases) P.Achats.Add(p.name);
            P.Presentes = s.Presented.Count;
            foreach (var kv in s.Presented)
            {
                var cas = s.Era.cas.FirstOrDefault(c => c.cle == kv.Key);
                if (cas == null) continue;
                if (!P.Cas.TryGetValue(cas.id, out var r)) P.Cas[cas.id] = r = new CasRec { Tour = kv.Value };
                s.Outcomes.TryGetValue(kv.Key, out var issue);
                r.Issue = issue ?? "";
                if (issue == Issue.ATemps) P.AHeure++;
                else if (issue == Issue.EnRetard) P.Retard++;
                else if (issue == Issue.MauvaiseVille) P.MauvaiseVille++;
                else if (issue == Issue.Refuse)
                {
                    r.Choisi = s.Declined.Contains(kv.Key);
                    if (r.Choisi) P.RefusChoisi++; else P.RefusSubi++;
                }
            }
        }
    }

    // ==================================================================== un réglage, ses parties, ses chiffres

    public class Reglage
    {
        public string Nom;
        public Action<EpoqueData, GameData> Tweak;
        public int Main;   // taille de la main (ReglageMain.Taille, une valeur du code) ; 0 : celle du jeu
        public Reglage(string nom, Action<EpoqueData, GameData> tweak = null, int main = 0) { Nom = nom; Tweak = tweak; Main = main; }
    }

    public static class Mesures
    {
        public static readonly Style[] Robots = { Style.Presse, Style.Soigneux, Style.Casanier, Style.Scrupuleux, Style.Voyageur };
        public static readonly string[] Tickets = { "messager", "cavalier", "malle", "diligence", "voilier", "vapeur", "train" };
        public static readonly string[] JoursSemaine = { "lun", "mar", "mer", "jeu", "ven", "sam", "dim" };
        public static readonly string[] Moments = { "ven1", "lun2", "ven2", "lun3", "ven3" };
        static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR"), Inv = CultureInfo.InvariantCulture;

        // Nombre de parties par réglage et par robot : 300 ; GT_N=30 pour un essai rapide.
        public static int N => int.TryParse(Environment.GetEnvironmentVariable("GT_N"), out var n) && n > 0 ? n : 300;

        public static string Dossier
        {
            get
            {
                var d = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "resultats");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        static StreamWriter log;
        public static void Ouvrir(string jeu) { log = new StreamWriter(Path.Combine(Dossier, jeu + ".txt"), false, new UTF8Encoding(false)); }
        public static void Fermer() { log?.Dispose(); log = null; }
        public static void Out(string line = "") { Console.WriteLine(line); log?.WriteLine(line); log?.Flush(); }

        // Les données du jeu, lues une fois par réglage ; la variante est appliquée en mémoire (le fichier n'est jamais écrit).
        public static GameData Donnees(Reglage r)
        {
            var d = GameDataLoader.Parse(File.ReadAllText(Program.JsonPath), out _);
            r.Tweak?.Invoke(d.Epoque("1840"), d);
            return d;
        }

        // N parties d'un robot avec ces données (graines 1 à N, plusieurs parties à la fois : les données ne sont que lues).
        public static List<Partie> Jouer(GameData d, Style st, int n)
        {
            var era = d.Epoque("1840");
            var variants = era.familles.ToDictionary(f => f.cle, f => "ok");
            var res = new Partie[n];
            Parallel.For(0, n, i =>
            {
                var s = DayFlow.NewGame(d, "1840", "Le bureau", variants, i + 1);
                res[i] = new Agent(st).Play(s, i + 1);
            });
            return res.ToList();
        }

        public static Dictionary<Style, List<Partie>> JouerTous(Reglage r, out GameData d)
        {
            int avant = ReglageMain.Taille;
            if (r.Main > 0) ReglageMain.Taille = r.Main;
            try
            {
                d = Donnees(r);
                var res = new Dictionary<Style, List<Partie>>();
                foreach (var st in Robots) res[st] = Jouer(d, st, N);
                return res;
            }
            finally { ReglageMain.Taille = avant; }
        }

        // ---------------------------------------------------------------- les chiffres d'un lot de parties

        static double Moy(IEnumerable<Partie> g, Func<Partie, double> f) => g.Average(f);
        static double Part(double a, double b) => b <= 0 ? 0 : 100.0 * a / b;

        // Toutes les mesures du bloc 2, dans l'ordre des colonnes du CSV.
        public static List<KeyValuePair<string, double>> Resume(List<Partie> g)
        {
            var r = new List<KeyValuePair<string, double>>();
            void A(string k, double v) => r.Add(new KeyValuePair<string, double>(k, v));
            double n = g.Count;
            A("parties", n);
            // les voyageurs
            double pres = g.Sum(p => p.Presentes);
            A("venus", pres / n); A("a_l_heure", g.Sum(p => p.AHeure) / n); A("en_retard", g.Sum(p => p.Retard) / n);
            A("refus_choisis", g.Sum(p => p.RefusChoisi) / n); A("refus_subis", g.Sum(p => p.RefusSubi) / n); A("mauvaise_ville", g.Sum(p => p.MauvaiseVille) / n);
            A("pct_a_l_heure", Part(g.Sum(p => p.AHeure), pres)); A("pct_en_retard", Part(g.Sum(p => p.Retard), pres));
            A("pct_refus_choisis", Part(g.Sum(p => p.RefusChoisi), pres)); A("pct_refus_subis", Part(g.Sum(p => p.RefusSubi), pres));
            A("a_l_heure_min", g.Min(p => p.AHeure)); A("a_l_heure_max", g.Max(p => p.AHeure));
            A("refus_loin", g.Sum(p => p.RefusRaison[0]) / n); A("refus_suie", g.Sum(p => p.RefusRaison[1]) / n);
            A("refus_moral", g.Sum(p => p.RefusRaison[2]) / n); A("refus_proche", g.Sum(p => p.RefusRaison[3]) / n);
            // la variété
            double voy = g.Sum(p => p.Voyages);
            A("voyages", voy / n);
            A("pct_duree_1", Part(g.Sum(p => p.Duree[0]), voy)); A("pct_duree_2_3", Part(g.Sum(p => p.Duree[1]), voy));
            A("pct_duree_4_6", Part(g.Sum(p => p.Duree[2]), voy)); A("pct_duree_7_plus", Part(g.Sum(p => p.Duree[3]), voy));
            A("duree_moyenne", voy > 0 ? g.Sum(p => p.DureeSomme) / voy : 0); A("duree_max", g.Max(p => p.DureeMax));
            for (int i = 0; i < 7; i++) { int k = i; A("pct_arrivee_" + JoursSemaine[i], Part(g.Sum(p => p.ArriveeJour[k]), voy)); }
            A("pct_arrivee_week_end", Part(g.Sum(p => p.ArriveeJour[5] + p.ArriveeJour[6]), voy));
            A("pct_arrivee_jour_ferme", Part(g.Sum(p => p.ArriveeJour[0] + p.ArriveeJour[4] + p.ArriveeJour[5] + p.ArriveeJour[6]), voy));
            double poses = g.Sum(p => p.Reste.Sum());
            string[] rn = { "deja_en_retard", "0", "1", "2_3", "4_plus" };
            for (int i = 0; i < 5; i++) { int k = i; A("pct_reste_" + rn[i], Part(g.Sum(p => p.Reste[k]), poses)); }
            // les tickets
            double tous = g.Sum(p => p.Poses.Values.Sum());
            A("tickets_poses", tous / n);
            foreach (var t in Tickets)
            {
                double po = g.Sum(p => p.Poses.TryGetValue(t, out var v) ? v : 0), pl = g.Sum(p => p.Places.TryGetValue(t, out var v) ? v : 0),
                    px = g.Sum(p => p.Pax.TryGetValue(t, out var v) ? v : 0);
                A("poses_" + t, po / n); A("pct_remplissage_" + t, Part(px, pl));
            }
            A("pct_poses_lents_propres", Part(g.Sum(p => (p.Poses.TryGetValue("messager", out var a) ? a : 0) + (p.Poses.TryGetValue("voilier", out var b) ? b : 0)), tous));
            A("pct_poses_qui_fument", Part(g.Sum(p => (p.Poses.TryGetValue("train", out var a) ? a : 0) + (p.Poses.TryGetValue("vapeur", out var b) ? b : 0)), tous));
            // les choix
            A("blocages", g.Sum(p => p.Blocage.Sum()) / n); A("blocages_faute_d_argent", g.Sum(p => p.BlocageArgent) / n); A("attentes_voulues", g.Sum(p => p.AttenteVoulue) / n);
            A("occasions", g.Sum(p => p.Occasions) / n); A("vrais_choix", g.Sum(p => p.VraisChoix) / n);
            A("pct_vrais_choix", Part(g.Sum(p => p.VraisChoix), g.Sum(p => p.Occasions)));
            A("jours_sans_depart", g.Sum(p => p.JoursRien) / n); A("jours_qui_debordent", g.Sum(p => p.JoursDeborde) / n);
            // les tickets immobilisés
            A("en_route_matin", g.Sum(p => p.EnRoute.Sum()) / (9.0 * n)); A("libres_matin", g.Sum(p => p.Libres.Sum()) / (9.0 * n));
            A("matins_sans_choix", g.Sum(p => p.MatinsSansChoix) / n);
            // l'argent
            double L(string k) => g.Sum(p => p.Ledger.TryGetValue(k, out var v) ? v : 0) / n;
            A("f_billets", L(Caisse.Billets)); A("f_matin", L(Caisse.Matin)); A("f_frais", L(Caisse.Frais)); A("f_achats", L(Caisse.Achats));
            A("f_reste_fin", g.Sum(p => p.ArgentFin) / n); A("f_reste_min", g.Min(p => p.ArgentFin)); A("f_reste_max", g.Max(p => p.ArgentFin));
            A("achats", g.Sum(p => p.Achats.Count) / n); A("billets_du_soir", g.Sum(p => p.BilletsSoir) / n);
            A("jours_x_places", g.Sum(p => p.JoursPlaces) / n);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                var vus = g.Where(p => p.BoutiqueVue[k]).ToList();
                A("f_caisse_" + Moments[i], vus.Count > 0 ? vus.Average(p => p.BoutiqueArgent[k]) : 0);
                A("payables_" + Moments[i], vus.Count > 0 ? vus.Average(p => p.BoutiquePayables[k]) : 0);
                A("achetes_" + Moments[i], vus.Count > 0 ? vus.Average(p => p.BoutiqueAchats[k]) : 0);
            }
            double moments = g.Sum(p => p.BoutiqueVue.Count(v => v));
            for (int k = 0; k <= 3; k++) { int kk = k; A("pct_moments_" + k + "_payable", Part(g.Sum(p => Enumerable.Range(0, 5).Count(i => p.BoutiqueVue[i] && p.BoutiquePayables[i] == kk)), moments)); }
            A("pct_moments_tout_payable", Part(g.Sum(p => Enumerable.Range(0, 5).Count(i => p.BoutiqueVue[i] && p.BoutiquePayables[i] >= p.BoutiqueProps[i])), moments));
            // la Suie
            A("suie_fin", g.Sum(p => p.SuieFin) / n); A("suie_fin_min", g.Min(p => p.SuieFin)); A("suie_fin_max", g.Max(p => p.SuieFin));
            A("tires_au_hasard_par_matin", g.Sum(p => p.Hasard.Sum()) / (9.0 * n));
            // le monde de 1960
            A("pct_essor", Part(g.Count(p => p.Monde == "pollution"), n)); A("pct_ouverture", Part(g.Count(p => p.Monde == "etranger"), n));
            A("pct_enracinement", Part(g.Count(p => p.Monde == "sinon"), n));
            A("etranger_cas", g.Sum(p => p.EtrangerCas) / n); A("etranger_places", g.Sum(p => p.EtrangerPlaces) / n);
            // jour par jour
            for (int t = 1; t <= 9; t++) { int k = t; A("f_caisse_j" + t, g.Sum(p => p.Caisse[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("suie_j" + t, g.Sum(p => p.SuieMatin[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("hasard_j" + t, g.Sum(p => p.Hasard[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("en_route_j" + t, g.Sum(p => p.EnRoute[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("libres_j" + t, g.Sum(p => p.Libres[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("blocages_j" + t, g.Sum(p => p.Blocage[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("refus_choisis_j" + t, g.Sum(p => p.RefusChoisiJour[k]) / n); }
            for (int t = 1; t <= 9; t++) { int k = t; A("refus_subis_j" + t, g.Sum(p => p.RefusSubiJour[k]) / n); }
            return r;
        }

        public static Dictionary<string, double> Dico(List<Partie> g) => Resume(g).ToDictionary(k => k.Key, k => k.Value);

        // ---------------------------------------------------------------- les fichiers CSV

        static string Csv(string s) => s.Contains(",") || s.Contains("\"") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        static string Num(double v) => Math.Round(v, 2).ToString(Inv);

        public class Sortie : IDisposable
        {
            public StreamWriter Resume, Cas, Parties, Achats;
            bool entete;
            public Sortie(string jeu)
            {
                StreamWriter W(string suffixe) => new StreamWriter(Path.Combine(Dossier, jeu + "-" + suffixe + ".csv"), false, new UTF8Encoding(true));
                Resume = W("resume"); Cas = W("cas"); Parties = W("parties"); Achats = W("achats");
                Cas.WriteLine("reglage,robot,cas,ville,places,delai,pct_venu,jour_ouvert_moyen,pct_a_l_heure,pct_en_retard,pct_refus_choisi,pct_refus_subi,pct_mauvaise_ville,pct_vrai_choix,jours_voyage_moyen,ticket_le_plus_frequent,pct_ce_ticket,arr_lun,arr_mar,arr_mer,arr_jeu,arr_ven,arr_sam,arr_dim");
                Parties.WriteLine("reglage,robot,graine,monde,suie_fin,etranger_cas,etranger_places,venus,a_l_heure,en_retard,refus_choisis,refus_subis,argent_fin,depense,voyages,duree_max");
                Achats.WriteLine("reglage,robot,achat,pct_parties");
            }

            public void Ecrire(string reglage, EpoqueData era, Dictionary<Style, List<Partie>> res)
            {
                foreach (var st in Robots.Concat(new[] { (Style)(-1) }))
                {
                    var g = (int)st < 0 ? res.Values.SelectMany(x => x).ToList() : res[st];
                    string robot = (int)st < 0 ? "Tous" : Agent.Nom(st);
                    var r = Mesures.Resume(g);
                    if (!entete) { Resume.WriteLine("reglage,robot," + string.Join(",", r.Select(k => k.Key))); entete = true; }
                    Resume.WriteLine(Csv(reglage) + "," + robot + "," + string.Join(",", r.Select(k => Num(k.Value))));
                    foreach (var c in era.cas)
                    {
                        var v = g.Where(p => p.Cas.ContainsKey(c.id)).Select(p => p.Cas[c.id]).ToList();
                        if (v.Count == 0) { Cas.WriteLine(string.Join(",", Csv(reglage), robot, c.id, c.ville, c.places, c.fenetre, "0")); continue; }
                        var partis = v.Where(x => x.Arrivee > 0).ToList();
                        var top = partis.GroupBy(x => x.Tickets).OrderByDescending(x => x.Count()).FirstOrDefault();
                        var arr = Enumerable.Range(0, 7).Select(i => Num(Part(partis.Count(x => (x.Arrivee - 1) % 7 == i), partis.Count)));
                        Cas.WriteLine(string.Join(",", Csv(reglage), robot, c.id, c.ville, c.places, c.fenetre, Num(Part(v.Count, g.Count)), Num(v.Average(x => x.Tour)),
                            Num(Part(v.Count(x => x.Issue == Issue.ATemps), v.Count)), Num(Part(v.Count(x => x.Issue == Issue.EnRetard), v.Count)),
                            Num(Part(v.Count(x => x.Issue == Issue.Refuse && x.Choisi), v.Count)), Num(Part(v.Count(x => x.Issue == Issue.Refuse && !x.Choisi), v.Count)),
                            Num(Part(v.Count(x => x.Issue == Issue.MauvaiseVille), v.Count)), Num(Part(v.Count(x => x.VraiChoix), v.Count)),
                            Num(partis.Count > 0 ? partis.Average(x => x.Jours) : 0), top != null ? top.Key : "", Num(top != null ? Part(top.Count(), partis.Count) : 0),
                            string.Join(",", arr)));
                    }
                    if ((int)st < 0) continue;
                    foreach (var p in g)
                        Parties.WriteLine(string.Join(",", Csv(reglage), robot, p.Seed, p.Monde, p.SuieFin, p.EtrangerCas, p.EtrangerPlaces, p.Presentes, p.AHeure, p.Retard,
                            p.RefusChoisi, p.RefusSubi, p.ArgentFin, p.Depense, p.Voyages, p.DureeMax));
                    foreach (var a in g.SelectMany(p => p.Achats.Distinct()).GroupBy(x => x).OrderByDescending(x => x.Count()))
                        Achats.WriteLine(string.Join(",", Csv(reglage), robot, Csv(a.Key), Num(Part(a.Count(), g.Count))));
                }
                Resume.Flush(); Cas.Flush(); Parties.Flush(); Achats.Flush();
            }

            public void Dispose() { Resume.Dispose(); Cas.Dispose(); Parties.Dispose(); Achats.Dispose(); }
        }

        // ---------------------------------------------------------------- les tableaux (Markdown, pour le rapport)

        public static string F0(double v) => Math.Round(v).ToString("0", Fr);
        public static string F1(double v) => v.ToString("0.0", Fr);
        public static string Pc(double v) => Math.Round(v).ToString("0", Fr) + " %";

        // Les tableaux complets d'un réglage, un robot par ligne.
        public static void Tableaux(string nom, EpoqueData era, Dictionary<Style, List<Partie>> res, bool detail)
        {
            var m = Robots.ToDictionary(st => st, st => Dico(res[st]));
            var tous = res.Values.SelectMany(x => x).ToList();
            Out("### " + nom);
            Out();
            Out("Voyageurs, Suie et monde de 1960 (par partie) :");
            Out();
            Out("| Robot | Venus | À l'heure | En retard | Refus choisis (loin · Suie · moral · proche) | Refus subis | Étranger servi (cas · places) | Suie à la fin (min–max) | Essor | Ouverture | Enracinement |");
            Out("|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var st in Robots)
            {
                var d = m[st];
                Out("| " + Agent.Nom(st) + " | " + F1(d["venus"]) + " | " + F1(d["a_l_heure"]) + " (" + Pc(d["pct_a_l_heure"]) + ") | " + F1(d["en_retard"]) + " | " + F1(d["refus_choisis"])
                    + " (" + F1(d["refus_loin"]) + " · " + F1(d["refus_suie"]) + " · " + F1(d["refus_moral"]) + " · " + F1(d["refus_proche"]) + ") | " + F1(d["refus_subis"])
                    + " | " + F1(d["etranger_cas"]) + " · " + F1(d["etranger_places"]) + " | " + F1(d["suie_fin"]) + " (" + F0(d["suie_fin_min"]) + "–" + F0(d["suie_fin_max"]) + ") | " + Pc(d["pct_essor"]) + " | " + Pc(d["pct_ouverture"]) + " | " + Pc(d["pct_enracinement"]) + " |");
            }
            Out();
            Out("La variété des voyages :");
            Out();
            Out("| Robot | Voyages | 1 jour | 2–3 j | 4–6 j | 7 j et + | Le plus long | lun | mar | mer | jeu | ven | sam | dim | Délai restant à la pose : 0 | 1 | 2–3 | 4 et + |");
            Out("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var st in Robots)
            {
                var d = m[st];
                Out("| " + Agent.Nom(st) + " | " + F1(d["voyages"]) + " | " + Pc(d["pct_duree_1"]) + " | " + Pc(d["pct_duree_2_3"]) + " | " + Pc(d["pct_duree_4_6"]) + " | " + Pc(d["pct_duree_7_plus"])
                    + " | " + F0(d["duree_max"]) + " j | " + string.Join(" | ", JoursSemaine.Select(j => Pc(d["pct_arrivee_" + j])))
                    + " | " + Pc(d["pct_reste_0"]) + " | " + Pc(d["pct_reste_1"]) + " | " + Pc(d["pct_reste_2_3"]) + " | " + Pc(d["pct_reste_4_plus"]) + " |");
            }
            Out();
            Out("Les tickets (poses par partie · places occupées) :");
            Out();
            Out("| Robot | " + string.Join(" | ", Tickets.Select(t => era.transports.Find(x => x.cle == t)?.nom ?? t)) + " |");
            Out("|---|" + string.Join("", Tickets.Select(t => "---|")));
            foreach (var st in Robots)
            {
                var d = m[st];
                Out("| " + Agent.Nom(st) + " | " + string.Join(" | ", Tickets.Select(t => d["poses_" + t] <= 0 ? "jamais" : F1(d["poses_" + t]) + " · " + Pc(d["pct_remplissage_" + t]))) + " |");
            }
            Out();
            Out("Les choix et les tickets immobilisés (par partie de 9 jours ouverts) :");
            Out();
            Out("| Robot | Blocages (dont faute d'argent en caisse) | Attentes voulues | Vrais choix | Jours sans départ | Jours où le guichet déborde | Tickets en route le matin | Tickets libres le matin | Matins sans choix de main |");
            Out("|---|---|---|---|---|---|---|---|---|");
            foreach (var st in Robots)
            {
                var d = m[st];
                Out("| " + Agent.Nom(st) + " | " + F1(d["blocages"]) + " (" + F1(d["blocages_faute_d_argent"]) + ") | " + F1(d["attentes_voulues"]) + " | " + F1(d["vrais_choix"]) + " (" + Pc(d["pct_vrais_choix"]) + ") | " + F1(d["jours_sans_depart"])
                    + " | " + F1(d["jours_qui_debordent"]) + " | " + F1(d["en_route_matin"]) + " | " + F1(d["libres_matin"]) + " | " + F1(d["matins_sans_choix"]) + " |");
            }
            Out();
            Out("L'argent (F par partie) :");
            Out();
            Out("| Robot | Billets | Matin | Frais | Achats | Reste à la fin (min–max) | Propositions payables : ven. 1 | lun. 2 | ven. 2 | lun. 3 | ven. 3 | Moments où rien n'est payable | où tout est payable |");
            Out("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var st in Robots)
            {
                var d = m[st];
                Out("| " + Agent.Nom(st) + " | " + F0(d["f_billets"]) + " | " + F0(d["f_matin"]) + " | " + F0(d["f_frais"]) + " | " + F0(d["f_achats"]) + " | " + F0(d["f_reste_fin"])
                    + " (" + F0(d["f_reste_min"]) + "–" + F0(d["f_reste_max"]) + ") | " + string.Join(" | ", Moments.Select(x => F1(d["payables_" + x]) + " (" + F0(d["f_caisse_" + x]) + " F)"))
                    + " | " + Pc(d["pct_moments_0_payable"]) + " | " + Pc(d["pct_moments_tout_payable"]) + " |");
            }
            Out();
            if (!detail) return;
            Out("Jour par jour (matin des 9 jours ouverts) :");
            Out();
            Out("| Robot | Mesure | J1 | J2 | J3 | J4 | J5 | J6 | J7 | J8 | J9 |");
            Out("|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var st in Robots)
            {
                var d = m[st];
                string Ligne(string titre, string cle, Func<double, string> f) => "| " + Agent.Nom(st) + " | " + titre + " | " + string.Join(" | ", Enumerable.Range(1, 9).Select(t => f(d[cle + t]))) + " |";
                Out(Ligne("caisse (F)", "f_caisse_j", F0));
                Out(Ligne("Suie dans le deck", "suie_j", F1));
                Out(Ligne("tickets tirés au hasard", "hasard_j", F1));
                Out(Ligne("tickets en route", "en_route_j", F1));
                Out(Ligne("tickets libres", "libres_j", F1));
                Out(Ligne("blocages", "blocages_j", F1));
                Out(Ligne("refus choisis", "refus_choisis_j", F1));
                Out(Ligne("refus subis", "refus_subis_j", F1));
            }
            Out();
            Out("Les 5 achats les plus fréquents (part des parties) :");
            Out();
            foreach (var st in Robots)
            {
                var g = res[st];
                var a = g.SelectMany(p => p.Achats.Distinct()).GroupBy(x => x).OrderByDescending(x => x.Count()).ToList();
                Out("- " + Agent.Nom(st) + " : " + string.Join(" · ", a.Take(5).Select(x => x.Key + " " + Pc(Part(x.Count(), g.Count))))
                    + (a.Count > 5 ? " ; les moins pris : " + string.Join(" · ", a.Skip(Math.Max(5, a.Count - 3)).Select(x => x.Key + " " + Pc(Part(x.Count(), g.Count)))) : ""));
            }
            Out();
            Out("Cas par cas (les 5 robots ensemble ; refus choisis à part) :");
            Out();
            Out("| Cas | Ville | Places | Délai | Vient | À l'heure | En retard | Refus choisi | Refus subi | Jours de voyage | Ticket le plus fréquent | Arrive sam.–dim. |");
            Out("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var c in era.cas)
            {
                var v = tous.Where(p => p.Cas.ContainsKey(c.id)).Select(p => p.Cas[c.id]).ToList();
                if (v.Count == 0) { Out("| " + c.id + " | " + era.NomVille(c.ville) + " | " + c.places + " | " + c.fenetre + " j | jamais | | | | | | | |"); continue; }
                var partis = v.Where(x => x.Arrivee > 0).ToList();
                var top = partis.GroupBy(x => x.Tickets).OrderByDescending(x => x.Count()).FirstOrDefault();
                Out("| " + c.id + " | " + era.NomVille(c.ville) + " | " + c.places + " | " + c.fenetre + " j | " + Pc(Part(v.Count, tous.Count)) + " | " + Pc(Part(v.Count(x => x.Issue == Issue.ATemps), v.Count))
                    + " | " + Pc(Part(v.Count(x => x.Issue == Issue.EnRetard), v.Count)) + " | " + Pc(Part(v.Count(x => x.Issue == Issue.Refuse && x.Choisi), v.Count))
                    + " | " + Pc(Part(v.Count(x => x.Issue == Issue.Refuse && !x.Choisi), v.Count)) + " | " + (partis.Count > 0 ? F1(partis.Average(x => x.Jours)) : "–")
                    + " | " + (top != null ? top.Key + " (" + Pc(Part(top.Count(), partis.Count)) + ")" : "–")
                    + " | " + (partis.Count > 0 ? Pc(Part(partis.Count(x => (x.Arrivee - 1) % 7 >= 5), partis.Count)) : "–") + " |");
            }
            Out();
        }

        // Une ligne par réglage, les 5 robots ensemble : le tableau d'un bloc.
        public static string EnteteBloc =
            "| Réglage | 1 jour | 2–3 j | 4–6 j | 7 j et + | Arrivées sam.–dim. | Poses Messager + Voilier | Poses Train + Vapeur | Blocages (dont faute d'argent) | Vrais choix | Refus choisis | Refus subis | À l'heure | En route le matin | Matins sans choix | Suie à la fin | Reste (F) | Rien de payable | Tout payable | Essor · Ouverture · Enracinement |\n"
            + "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|";

        public static string LigneBloc(string nom, Dictionary<Style, List<Partie>> res)
        {
            var d = Dico(res.Values.SelectMany(x => x).ToList());
            return "| " + nom + " | " + Pc(d["pct_duree_1"]) + " | " + Pc(d["pct_duree_2_3"]) + " | " + Pc(d["pct_duree_4_6"]) + " | " + Pc(d["pct_duree_7_plus"]) + " | " + Pc(d["pct_arrivee_week_end"])
                + " | " + Pc(d["pct_poses_lents_propres"]) + " | " + Pc(d["pct_poses_qui_fument"]) + " | " + F1(d["blocages"]) + " (" + F1(d["blocages_faute_d_argent"]) + ") | " + F1(d["vrais_choix"]) + " | " + F1(d["refus_choisis"]) + " | " + F1(d["refus_subis"])
                + " | " + Pc(d["pct_a_l_heure"]) + " | " + F1(d["en_route_matin"]) + " | " + F1(d["matins_sans_choix"]) + " | " + F1(d["suie_fin"]) + " | " + F0(d["f_reste_fin"])
                + " | " + Pc(d["pct_moments_0_payable"]) + " | " + Pc(d["pct_moments_tout_payable"]) + " | " + F0(d["pct_essor"]) + " · " + F0(d["pct_ouverture"]) + " · " + F0(d["pct_enracinement"]) + " |";
        }

        // Une ligne par robot pour une mesure : « Pressé 12 · Soigneux 3 · … »
        public static string ParRobot(Dictionary<Style, List<Partie>> res, string cle, Func<double, string> f) =>
            string.Join(" · ", Robots.Select(st => Agent.Nom(st) + " " + f(Dico(res[st])[cle])));

        // ---------------------------------------------------------------- la cascade (bloc 9)

        // Le monde de 1960 selon les seuils : la règle du jeu (DayFlow.ChooseWorld), refaite sur les parties jouées.
        // parPlaces : l'étranger compté en places au lieu de cas — CE COMPTAGE N'EXISTE PAS DANS LE JEU (il compte les cas).
        public static string Monde(Partie p, int seuilPollution, int seuilEtranger, bool parPlaces)
        {
            if (p.SuieFin >= seuilPollution) return "pollution";
            if ((parPlaces ? p.EtrangerPlaces : p.EtrangerCas) >= seuilEtranger) return "etranger";
            return "sinon";
        }

        public static void Cascade(string jeu, string nom, Dictionary<Style, List<Partie>> res, StreamWriter csv)
        {
            Out("### Cascade — " + nom);
            Out();
            Out("Dans chaque case : Essor · Ouverture · Enracinement (les 5 robots ensemble), puis le lien = moyenne de (Pressé en Essor, Voyageur en Ouverture, Soigneux en Enracinement).");
            Out();
            var tous = res.Values.SelectMany(x => x).ToList();
            var meilleurs = new List<(double score, string texte)>();
            foreach (bool places in new[] { false, true })
            {
                Out("Étranger compté " + (places ? "par places (pas dans le jeu aujourd'hui)" : "par cas (la règle du jeu)") + " :");
                Out();
                Out("| Seuil Suie ↓ / seuil étranger → | 2 | 3 | 4 | 5 | 6 |");
                Out("|---|---|---|---|---|---|");
                for (int sp = 3; sp <= 8; sp++)
                {
                    var cells = new List<string>();
                    for (int se = 2; se <= 6; se++)
                    {
                        double Sh(IEnumerable<Partie> g, string w) => Part(g.Count(p => Monde(p, sp, se, places) == w), g.Count());
                        double e = Sh(tous, "pollution"), o = Sh(tous, "etranger"), r = Sh(tous, "sinon");
                        double lien = (Sh(res[Style.Presse], "pollution") + Sh(res[Style.Voyageur], "etranger") + Sh(res[Style.Soigneux], "sinon")) / 3;
                        cells.Add(F0(e) + " · " + F0(o) + " · " + F0(r) + " — " + F0(lien));
                        var line = new List<string> { Csv(nom), places ? "places" : "cas", sp.ToString(), se.ToString(), Num(e), Num(o), Num(r), Num(lien) };
                        foreach (var st in Robots) { line.Add(Num(Sh(res[st], "pollution"))); line.Add(Num(Sh(res[st], "etranger"))); line.Add(Num(Sh(res[st], "sinon"))); }
                        csv.WriteLine(string.Join(",", line));
                        meilleurs.Add((lien + Math.Min(e, Math.Min(o, r)), "Suie " + sp + ", étranger " + se + (places ? " places" : " cas") + " : " + F0(e) + " · " + F0(o) + " · " + F0(r)
                            + ", lien " + F0(lien) + " (" + string.Join(" ; ", Robots.Select(st => Agent.Nom(st) + " " + F0(Sh(res[st], "pollution")) + "·" + F0(Sh(res[st], "etranger")) + "·" + F0(Sh(res[st], "sinon")))) + ")"));
                    }
                    Out("| " + sp + " | " + string.Join(" | ", cells) + " |");
                }
                Out();
            }
            Out("Les 5 meilleurs couples (lien + part du monde le plus rare) :");
            Out();
            foreach (var x in meilleurs.OrderByDescending(x => x.score).Take(5)) Out("- " + x.texte);
            Out();
            csv.Flush();
        }

        public static StreamWriter CsvCascade(string jeu)
        {
            var w = new StreamWriter(Path.Combine(Dossier, jeu + "-cascade.csv"), false, new UTF8Encoding(true));
            w.WriteLine("reglage,comptage,seuil_pollution,seuil_etranger,pct_essor,pct_ouverture,pct_enracinement,lien," + string.Join(",", Robots.SelectMany(st =>
                new[] { "essor_", "ouverture_", "enracinement_" }.Select(x => x + Agent.Nom(st)))));
            return w;
        }
    }
}
