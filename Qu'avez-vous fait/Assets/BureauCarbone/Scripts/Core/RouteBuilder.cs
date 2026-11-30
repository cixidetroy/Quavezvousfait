using System;
using System.Linq;

namespace BureauCarbone
{
    public class CardFit
    {
        public bool Ok;
        public string Why;
        public Route Route;   // trajet prolongé, ou null pour un nouveau trajet
        public string From, To;
        public int Dep, Days;
        public bool Transfer;  // nouveau trajet depuis une correspondance (pas depuis Bruxelles)
        public bool Locked;    // ligne pas encore achetée (seulement avec Check(..., ignoreLock: true)) : visée, pas posée
        public bool Prepend;   // le tronçon s'ajoute au début d'un trajet qui ne part pas encore de Bruxelles
        // 24 nov. : un ticket va jusqu'à « vitesse » tronçons de son type. Le chemin (dans le sens du voyage), les villes
        // traversées (From compris) et les jours de chaque tronçon (le total : longueur totale ÷ vitesse, arrondi au-dessus).
        public System.Collections.Generic.List<TronconData> Path;
        public System.Collections.Generic.List<string> Stops;
        public System.Collections.Generic.List<int> LegDays;
        public TronconData LastEdge => Path != null && Path.Count > 0 ? Path[Path.Count - 1] : null;
        public string Target => Prepend ? From : To;  // la ville qu'on vise sur la carte : celle que le tronçon ajoute
    }

    public class PaxFit
    {
        public bool Ok;
        public string Why;
        public int Arrival;
        public bool OnTime;
        public bool WrongCity;  // le trajet ne passe pas par sa ville : elle descendra au terminus
        public string Dest;
    }

    // Ce qu'un ticket ferait pour le voyageur choisi (27 nov., le voyageur d'abord) : écrit sur le ticket dans la main.
    public class TicketOffer
    {
        public bool Ok;
        public string Why;     // s'il ne peut pas : « 1 place : il en faut 2 », « pas d'eau vers Paris », « trop lent : 2 tronçons »
        public CardFit Fit;    // le chemin, jusqu'à la ville du voyageur
        public int Arrival;    // le soir où il arrive
        public bool OnTime;
        public int Spare;      // places qui restent après lui
        // 28 nov. (un ticket par tronçon) : le ticket ne va que jusqu'à une gare sur le chemin (Station), pas jusqu'à sa ville
        public bool Partial;
        public string Station; // la gare d'arrivée du ticket (sa ville, ou l'étape)
    }

    // Pose des cartes sur la carte et montée des voyageurs. On pose un ticket sur n'importe quel tronçon, dans l'ordre qu'on
    // veut (24 nov.) : les morceaux qui se touchent se raccordent. Les voyageurs montent à Bruxelles (ou à leur correspondance) :
    // un trajet ne part le soir que s'il a des passagers, donc s'il est relié à l'endroit où ils attendent.
    public static class RouteBuilder
    {
        // jours = longueur ÷ vitesse, arrondi au-dessus (vitesse 1 au minimum)
        public static int LegDays(int length, int speed) => (int)Math.Ceiling(Math.Max(1, length) / (double)Math.Max(1, speed));

        // ignoreLock : la carte montre aussi les lignes à acheter (« à acheter · 8 F »), sans qu'on puisse y poser le ticket.
        public static CardFit Check(GameState s, Card card, TronconData e, bool ignoreLock = false)
        {
            if (card == null || card.Kind != CardKind.Transport) return new CardFit { Why = "Seule une carte de transport se pose sur la carte." };
            if (s.CardUsed(card)) return new CardFit { Why = "Cette carte est déjà sur un trajet." };
            if (e.type != card.T.type) return new CardFit { Why = card.Name + " ne va que par " + TypeNames.Par(card.T.type) + "." };
            if (!s.EdgeExists(e)) return new CardFit { Why = "Cette ligne n’est pas encore ouverte : elle ouvrira un lundi." };
            if (!s.EdgeOpen(e) && !ignoreLock) return new CardFit { Why = "Cette ligne n’existe pas encore : elle s’achète au comptoir, le soir (" + e.amelioration + " F)." };

            // d'abord : prolonger un trajet qui finit à un bout du tronçon, vers une ville où il n'est pas encore passé
            Route route = null;
            for (int i = s.Routes.Count - 1; i >= 0; i--)
            {
                var r = s.Routes[i];
                var o = e.Autre(r.End);
                if (o != null && !r.Cities().Contains(o)) { route = r; break; }
            }
            // sinon : allonger par son début un morceau de trajet sans passager qui ne part ni de Bruxelles ni d'une correspondance
            bool prepend = false;
            if (route == null)
                for (int i = s.Routes.Count - 1; i >= 0; i--)
                {
                    var r = s.Routes[i];
                    if (r.Pax.Count > 0 || r.Start == "bru" || TransferCities(s).Contains(r.Start)) continue;
                    var o = e.Autre(r.Start);
                    if (o != null && !r.Cities().Contains(o)) { route = r; prepend = true; break; }
                }
            // sinon : un nouveau trajet, depuis Bruxelles, une correspondance, ou le bout le plus proche de Bruxelles
            string from = route != null ? (prepend ? e.Autre(route.Start) : route.End)
                : e.Touche("bru") ? "bru" : TransferCities(s).FirstOrDefault(e.Touche) ?? NearerToBrussels(s, e);

            // pas de limite de date : un trajet parti va toujours jusqu'au bout, même après le dernier jour (GDD 1840 v6)
            int dep = route != null && !prepend ? NextDeparture(s, route) : StartDay(s, from);
            if (!card.Prepaid && s.FreeMoney < card.Cost) return new CardFit { Why = "Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F)." };
            if (route != null && !prepend)
            {
                // ceux dont la ville n'est pas sur le trajet vont jusqu'au terminus : ils continuent sur le nouveau tronçon
                int through = route.Pax.Where(p => Stop(route, p) == route.Legs.Count).Sum(p => p.Places);
                if (through > card.Seats)
                    return new CardFit { Why = card.Name + " n’a que " + Places(card.Seats) + " : " + through + " voyageurs vont jusqu’au bout du trajet." };
            }

            int speed = card.Speed + (s.ExpressNext ? 1 : 0);
            bool transfer = (route == null || prepend) && from != "bru" && TransferCities(s).Contains(from);
            int days = LegDays(e.longueur, speed);
            return new CardFit { Ok = true, Route = route, From = from, To = e.Autre(from), Dep = dep, Days = days,
                Transfer = transfer, Locked = !s.EdgeOpen(e), Prepend = prepend,
                Path = new System.Collections.Generic.List<TronconData> { e }, Stops = new System.Collections.Generic.List<string> { from, e.Autre(from) },
                LegDays = new System.Collections.Generic.List<int> { days } };
        }

        // ---------------------------------------------------------------- un ticket sur plusieurs tronçons (24 nov.)

        // Les points d'où un ticket peut partir, du plus naturel au moins naturel : le bout d'un trajet (prolonger),
        // Bruxelles, une correspondance, le début d'un morceau sans passager (allonger par l'avant).
        class Anchor { public Route Route; public bool Prepend; public string From; public System.Collections.Generic.HashSet<string> Blocked; }

        static System.Collections.Generic.List<Anchor> Anchors(GameState s)
        {
            var list = new System.Collections.Generic.List<Anchor>();
            for (int i = s.Routes.Count - 1; i >= 0; i--)
                list.Add(new Anchor { Route = s.Routes[i], From = s.Routes[i].End, Blocked = new System.Collections.Generic.HashSet<string>(s.Routes[i].Cities()) });
            list.Add(new Anchor { From = "bru", Blocked = new System.Collections.Generic.HashSet<string> { "bru" } });
            foreach (var c in TransferCities(s)) list.Add(new Anchor { From = c, Blocked = new System.Collections.Generic.HashSet<string> { c } });
            for (int i = s.Routes.Count - 1; i >= 0; i--)
            {
                var r = s.Routes[i];
                if (r.Pax.Count > 0 || r.Start == "bru" || TransferCities(s).Contains(r.Start)) continue;
                list.Add(new Anchor { Route = r, Prepend = true, From = r.Start, Blocked = new System.Collections.Generic.HashSet<string>(r.Cities()) });
            }
            return list;
        }

        // Le plus court chemin (en tronçons ouverts du type) depuis « from » vers chaque ville atteignable en « max » tronçons au plus.
        static System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<TronconData>> Reach(GameState s, string from, string type, int max, System.Collections.Generic.HashSet<string> blocked)
        {
            var paths = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<TronconData>> { [from] = new System.Collections.Generic.List<TronconData>() };
            var queue = new System.Collections.Generic.Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (paths[c].Count >= max) continue;
                foreach (var e in s.Era.troncons)
                {
                    if (e.type != type || !s.EdgeOpen(e)) continue;
                    var o = e.Autre(c);
                    if (o == null || paths.ContainsKey(o) || (blocked.Contains(o) && o != from)) continue;
                    paths[o] = new System.Collections.Generic.List<TronconData>(paths[c]) { e };
                    queue.Enqueue(o);
                }
            }
            return paths;
        }

        // Un chemin depuis un point de départ → la pose complète (départ, jours, places, argent).
        static CardFit FromPath(GameState s, Card card, Anchor a, System.Collections.Generic.List<TronconData> path)
        {
            if (!card.Prepaid && s.FreeMoney < card.Cost) return new CardFit { Why = "Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F)." };
            var edges = new System.Collections.Generic.List<TronconData>(path);
            var stops = new System.Collections.Generic.List<string> { a.From };
            foreach (var e in edges) stops.Add(e.Autre(stops[stops.Count - 1]));
            if (a.Prepend) { edges.Reverse(); stops.Reverse(); }   // on part de la nouvelle ville vers le début du morceau
            string from = stops[0];
            if (a.Route != null && !a.Prepend)
            {
                int through = a.Route.Pax.Where(p => Stop(a.Route, p) == a.Route.Legs.Count).Sum(p => p.Places);
                if (through > card.Seats) return new CardFit { Why = card.Name + " n’a que " + Places(card.Seats) + " : " + through + " voyageurs vont jusqu’au bout du trajet." };
            }
            int speed = card.Speed + (s.ExpressNext ? 1 : 0);
            var days = new System.Collections.Generic.List<int>();
            int cum = 0, before = 0;
            foreach (var e in edges)
            {
                cum += Math.Max(1, e.longueur);
                int upTo = (int)Math.Ceiling(cum / (double)Math.Max(1, speed));
                days.Add(upTo - before);
                before = upTo;
            }
            int dep = a.Route != null && !a.Prepend ? NextDeparture(s, a.Route) : StartDay(s, from);
            bool transfer = (a.Route == null || a.Prepend) && from != "bru" && TransferCities(s).Contains(from);
            return new CardFit { Ok = true, Route = a.Route, Prepend = a.Prepend, From = from, To = stops[stops.Count - 1], Dep = dep, Days = before,
                Transfer = transfer, Locked = edges.Any(e => !s.EdgeOpen(e)), Path = edges, Stops = stops, LegDays = days };
        }

        static bool Usable(GameState s, Card card) => card != null && card.Kind == CardKind.Transport && !s.CardUsed(card);
        // Combien de tronçons un ticket fait d'un coup : sa vitesse ; en 1840 (unTronconParTicket, 28 nov.), un seul.
        static int Reachable(GameState s, Card card) => s.OneLegPerTicket ? 1 : Math.Max(1, card.Speed + (s.ExpressNext ? 1 : 0));

        // Les villes qu'on peut viser avec ce ticket : pour chacune, le plus court chemin depuis le point de départ le plus naturel.
        public static System.Collections.Generic.List<CardFit> CityFits(GameState s, Card card)
        {
            var list = new System.Collections.Generic.List<CardFit>();
            if (!Usable(s, card)) return list;
            // le plus court chemin gagne ; à égalité, le départ le plus naturel (l'ordre des points de départ)
            var best = new System.Collections.Generic.Dictionary<string, CardFit>();
            foreach (var a in Anchors(s))
                foreach (var kv in Reach(s, a.From, card.T.type, Reachable(s, card), a.Blocked))
                {
                    if (kv.Value.Count == 0) continue;
                    var f = FromPath(s, card, a, kv.Value);
                    if (!f.Ok) continue;
                    if (!best.TryGetValue(f.Target, out var b) || f.Path.Count < b.Path.Count) best[f.Target] = f;
                }
            list.AddRange(best.Values);
            return list;
        }

        // Viser un tronçon : le chemin jusqu'à son bout le plus proche du départ, plus ce tronçon (une ligne à acheter compris,
        // pour montrer son prix). Sinon, le tronçon seul, posé à part (pose libre).
        public static CardFit EdgeFit(GameState s, Card card, TronconData e, bool ignoreLock = false)
        {
            if (!Usable(s, card) || e.type != card.T.type || !s.EdgeExists(e)) return Check(s, card, e, ignoreLock);
            if (!s.EdgeOpen(e) && !ignoreLock) return Check(s, card, e, ignoreLock);
            CardFit shortest = null;
            foreach (var a in Anchors(s))
            {
                var reach = Reach(s, a.From, card.T.type, Reachable(s, card) - 1, a.Blocked);
                System.Collections.Generic.List<TronconData> best = null;
                foreach (var end in new[] { e.a, e.b })
                {
                    if (!reach.TryGetValue(end, out var p) || p.Any(x => x == e)) continue;
                    var other = e.Autre(end);
                    if (a.Blocked.Contains(other) || p.Any(x => x.Touche(other))) continue;
                    if (best == null || p.Count < best.Count) best = new System.Collections.Generic.List<TronconData>(p) { e };
                }
                if (best == null) continue;
                var f = FromPath(s, card, a, best);
                if (f.Ok && (shortest == null || f.Path.Count < shortest.Path.Count)) shortest = f;
            }
            return shortest ?? Check(s, card, e, ignoreLock);
        }

        public static Result PlaceFit(GameState s, Card card, CardFit f) => Apply(s, card, f);

        // ---------------------------------------------------------------- le voyageur d'abord (27 nov.)

        // Ce ticket peut-il emmener ce voyageur jusqu'à sa ville ? Il part d'où le voyageur attend (Bruxelles, ou sa
        // correspondance) : un nouveau trajet, ou le bout d'un trajet posé qui part de là, s'il y a de la place sur tout le
        // chemin. Le plus court chemin (en tronçons) jusqu'à sa ville ; entre deux départs possibles, l'arrivée la plus tôt.
        // Sinon, Why dit pourquoi en quelques mots, pour l'écrire sur le ticket.
        public static TicketOffer OfferFor(GameState s, Card card, Traveler t)
        {
            if (!Usable(s, card) || t == null) return null;
            string here = t.At ?? "bru", type = card.T.type;
            TicketOffer best = null;
            string lastWhy = null;
            foreach (var a in Anchors(s))
            {
                if (a.Prepend) continue;
                if (a.Route == null ? a.From != here : a.Route.Start != here) continue;
                var reach = Reach(s, a.From, type, Reachable(s, card), a.Blocked);
                bool partial = false;
                if (!reach.TryGetValue(t.Ville, out var path) || path.Count == 0)
                {
                    // un ticket par tronçon (1840) : le premier tronçon du plus court chemin de son type vers sa ville
                    if (!s.OneLegPerTicket) continue;
                    var far = Reach(s, a.From, type, 99, a.Blocked);
                    if (!far.TryGetValue(t.Ville, out var whole) || whole.Count == 0) continue;
                    path = whole.Take(Reachable(s, card)).ToList();
                    partial = true;
                }
                var f = FromPath(s, card, a, path);
                if (!f.Ok) { lastWhy = f.Why; continue; }
                int through = a.Route == null ? 0 : a.Route.Pax.Where(p => Stop(a.Route, p) == a.Route.Legs.Count).Sum(p => p.Places);
                if (through + t.Places > card.Seats) { lastWhy = "plus de place sur le trajet"; continue; }
                if (a.Route != null && Enumerable.Range(0, a.Route.Legs.Count).Any(i => Seats(a.Route, i) + t.Places > a.Route.Legs[i].Seats))
                { lastWhy = "plus de place sur le trajet"; continue; }
                int arrival = f.Dep + f.Days - 1;
                // jusqu'à sa ville d'abord ; puis l'arrivée la plus tôt ; puis le moins de tronçons
                bool better = best == null || (best.Partial && !partial)
                    || (best.Partial == partial && (arrival < best.Arrival || (arrival == best.Arrival && f.Path.Count < best.Fit.Path.Count)));
                if (better)
                    best = new TicketOffer { Ok = true, Fit = f, Arrival = arrival, OnTime = !partial && arrival <= t.Delai, Spare = card.Seats - through - t.Places,
                        Partial = partial, Station = f.To };
            }
            if (best != null) return best;

            // pourquoi pas : pas de chemin de son type, pas assez de places, trop lent, pas assez d'argent
            var all = Reach(s, here, type, 99, new System.Collections.Generic.HashSet<string> { here });
            string why = !all.ContainsKey(t.Ville) ? TypeNames.Pas(type) + " vers " + s.Era.NomVille(t.Ville)
                : card.Seats < t.Places ? Places(card.Seats) + " : il en faut " + t.Places
                : all[t.Ville].Count > Reachable(s, card) ? "trop lent : " + all[t.Ville].Count + " tronçons"
                : !card.Prepaid && s.FreeMoney < card.Cost ? "pas assez d’argent : " + card.Cost + " F"
                : lastWhy ?? "pas de chemin libre";
            return new TicketOffer { Why = why };
        }

        // 29 nov. (Sophie) : « Embarquer les passagers ». Chaque voyageur qui attend (pas sur le banc) et pour qui un seul trajet
        // posé va jusqu'à sa ville à l'heure y monte : le choix évident. S'il y a deux trajets possibles, ou aucun, il attend.
        public static System.Collections.Generic.List<(Traveler t, Route r)> ObviousBoardings(GameState s)
        {
            var list = new System.Collections.Generic.List<(Traveler, Route)>();
            foreach (var t in s.Waiting.Concat(s.Transfers).Where(x => !x.OnBench).ToList())
            {
                var fits = s.Routes.Where(r => { var k = CheckPax(s, t, r); return k.Ok && !k.WrongCity && k.OnTime; }).ToList();
                if (fits.Count == 1) list.Add((t, fits[0]));
            }
            return list;
        }

        public static int BoardObvious(GameState s)
        {
            int n = 0;
            // un par un : une place prise peut changer le choix des suivants
            for (int guard = 0; guard < 50; guard++)
            {
                var next = ObviousBoardings(s).FirstOrDefault();
                if (next.t == null || !Board(s, next.t, next.r).Ok) break;
                n++;
            }
            return n;
        }

        // Un clic sur un ticket possible : il se pose sur le chemin de l'offre et le voyageur monte.
        public static Result PlaceFor(GameState s, Card card, Traveler t)
        {
            var o = OfferFor(s, card, t);
            if (o == null || !o.Ok) return Result.No(o?.Why);
            var res = Apply(s, card, o.Fit);
            if (!res.Ok) return res;
            if (o.Partial) return res;   // une étape : il montera quand le trajet ira jusqu'à sa ville
            var r = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == card));
            if (r == null || r.Pax.Contains(t)) return res;   // une correspondance : il est déjà monté avec les autres
            var b = Board(s, t, r);
            return b.Ok ? Result.Yes(res.Message + " " + b.Message) : res;
        }

        // 28 nov. (le joueur fait monter) : le ticket se pose sur le chemin de l'offre, sans faire monter le voyageur.
        public static Result PlaceOffer(GameState s, Card card, Traveler t)
        {
            var o = OfferFor(s, card, t);
            if (o == null || !o.Ok) return Result.No(o?.Why);
            return Apply(s, card, o.Fit);
        }

        // Le bout du tronçon le plus proche de Bruxelles (en nombre de tronçons) : le sens du morceau de trajet posé à part.
        static string NearerToBrussels(GameState s, TronconData e)
        {
            var dist = new System.Collections.Generic.Dictionary<string, int> { ["bru"] = 0 };
            var queue = new System.Collections.Generic.Queue<string>();
            queue.Enqueue("bru");
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var x in s.Era.troncons)
                {
                    var o = x.Autre(c);
                    if (o != null && !dist.ContainsKey(o)) { dist[o] = dist[c] + 1; queue.Enqueue(o); }
                }
            }
            int da = dist.TryGetValue(e.a, out var a) ? a : 99, db = dist.TryGetValue(e.b, out var b) ? b : 99;
            return db < da ? e.b : e.a;
        }

        // Les départs de chaque tronçon, à la suite, depuis le départ du trajet.
        public static void Recompute(Route r)
        {
            int dep = r.StartDay;
            foreach (var l in r.Legs) { l.Dep = dep; dep += l.Days; }
        }

        // 28 nov. (soir) : après une carte spéciale (Express, Réquisition, Raccourci), les jours des tronçons touchés sont refaits.
        public static void Retime(Route r)
        {
            foreach (var l in r.Legs)
                if (l.Boost != 0 || l.Shortcut)
                    l.Days = Math.Max(1, LegDays(l.Edge.longueur, l.Card.Speed + l.Boost) - (l.Shortcut ? 1 : 0));
            Recompute(r);
        }

        // Deux morceaux qui se touchent (la fin de l'un est le début de l'autre, sans passager) n'en font plus qu'un.
        static void MergeTouching(GameState s)
        {
            for (bool merged = true; merged; )
            {
                merged = false;
                foreach (var a in s.Routes)
                {
                    var b = s.Routes.FirstOrDefault(x => x != a && x.Start == a.End && x.Pax.Count == 0 && x.Start != "bru"
                        && !x.Cities().Skip(1).Any(c => a.Cities().Contains(c)));
                    if (b == null) continue;
                    // ceux qui vont au bout de « a » continueront sur « b » : il faut qu'ils y tiennent
                    int through = a.Pax.Where(p => Stop(a, p) == a.Legs.Count).Sum(p => p.Places);
                    if (b.Legs.Any(l => l.Seats < through)) continue;
                    a.Legs.AddRange(b.Legs);
                    s.Routes.Remove(b);
                    Recompute(a);
                    merged = true;
                    break;
                }
            }
        }

        // Un tronçon qui prolonge un trajet part quand le précédent arrive.
        public static int NextDeparture(GameState s, Route r) => r.StartDay + r.Legs.Sum(l => l.Days);

        // ---------------------------------------------------------------- correspondances

        // Les villes où quelqu'un attend (ou va attendre) sa correspondance, sans être déjà sur un nouveau trajet.
        public static System.Collections.Generic.IEnumerable<string> TransferCities(GameState s) => s.Transfers.Select(t => t.At).Distinct();

        public static System.Collections.Generic.IEnumerable<Traveler> WaitingAt(GameState s, string city) => s.Transfers.Where(t => t.At == city);

        // Départ d'un nouveau trajet : ce soir depuis Bruxelles ; depuis une correspondance, le soir qui suit l'arrivée
        // du premier voyageur qui y attend (comme un tronçon qui en prolonge un autre), et jamais avant ce soir.
        public static int StartDay(GameState s, string city)
        {
            if (city == "bru") return s.Day;
            var here = WaitingAt(s, city).ToList();
            return here.Count == 0 ? s.Day : Math.Max(s.Day, here.Min(t => t.Ready) + 1);
        }

        // Remet un voyageur là d'où il est monté : sa correspondance, ou la salle d'attente.
        static void SendBack(GameState s, Traveler p)
        {
            if (p.At != null) { if (!s.Transfers.Contains(p)) s.Transfers.Add(p); }
            else s.Waiting.Add(p);
        }

        public static Result Place(GameState s, Card card, TronconData e) => Apply(s, card, Check(s, card, e));

        // La pose d'un ticket sur son chemin : un tronçon de trajet par tronçon de carte, tous du même ticket
        // (son prix est payé une fois, sur le premier).
        static Result Apply(GameState s, Card card, CardFit f)
        {
            if (f == null || !f.Ok) return Result.No(f?.Why);
            if (f.Locked) return Result.No("Cette ligne n’existe pas encore : elle s’achète le vendredi.");
            if (!Usable(s, card)) return Result.No("Cette carte est déjà sur un trajet.");
            var route = f.Route;
            if (route == null)
            {
                route = new Route { Id = s.NextUid(), Color = FreeColor(s), Start = f.From, StartDay = f.Dep };
                s.Routes.Add(route);
            }
            var legs = new System.Collections.Generic.List<Leg>();
            for (int i = 0; i < f.Path.Count; i++)
                legs.Add(new Leg { Edge = f.Path[i], From = f.Stops[i], To = f.Stops[i + 1], Card = card, Days = f.LegDays[i], Cost = i == 0 ? card.Cost : 0 });
            var leg = legs[0];
            if (f.Prepend)
            {
                // au début du trajet : il part maintenant de la nouvelle ville, et tous ses départs se décalent
                route.Legs.InsertRange(0, legs);
                route.Start = f.From;
                route.StartDay = f.Dep;
            }
            else route.Legs.AddRange(legs);
            Recompute(route);
            s.ExpressNext = false;
            MergeTouching(s);
            route = s.Routes.FirstOrDefault(x => x.Legs.Contains(leg)) ?? route;
            string head = card.Name + " : " + s.Era.NomVille(f.From) + " → " + s.Era.NomVille(f.To) + ", arrive " + s.Era.Weekday(f.Dep + f.Days - 1) + " soir";
            if (!f.Transfer) return Result.Yes(head + "." + GlissePax);

            // une correspondance : ceux qui attendent dans cette ville montent, tant qu'il y a de la place
            var boarded = new System.Collections.Generic.List<string>();
            foreach (var t in WaitingAt(s, f.From).ToList())
                if (CheckPax(s, t, route).Ok) { s.Transfers.Remove(t); route.Pax.Add(t); boarded.Add(t.Who); }
            return Result.Yes(head + ", départ " + s.Era.Weekday(f.Dep) + " soir. Correspondance : "
                + (boarded.Count > 0 ? string.Join(", ", boarded) + " monte" + (boarded.Count > 1 ? "nt." : ".") : "personne ne tient dans " + card.Name + "."));
        }

        const string GlissePax = ""; // plus de consigne après la pose (23 nov.) : le tuto sera repensé, sans texte

        // Pose d'un ticket, puis la personne au guichet (ou celle choisie) monte d'elle-même si le trajet part de Bruxelles,
        // passe par sa ville et a de la place (demande du 23 nov.). Sinon, la pose seule.
        public static Result PlaceAndBoard(GameState s, Card card, TronconData e, Traveler who = null) => PlaceAndBoard(s, card, Check(s, card, e), who);

        public static Result PlaceAndBoard(GameState s, Card card, CardFit f, Traveler who = null)
        {
            var res = Apply(s, card, f);
            if (!res.Ok) return res;
            var r = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == card));
            var t = who ?? WaitingRoom.Counter(s);
            if (r == null || !r.FromBrussels || t == null || t.At != null || !s.Waiting.Contains(t)) return res;
            var k = CheckPax(s, t, r);
            if (!k.Ok || k.WrongCity) return res;
            var b = Board(s, t, r);
            return b.Ok ? Result.Yes(res.Message + " " + b.Message) : res;
        }

        static int FreeColor(GameState s)
        {
            for (int c = 0; c < 8; c++) if (!s.Routes.Any(r => r.Color == c)) return c;
            return 0;
        }

        // Où descend un voyageur : à sa ville si le trajet y passe (indice dans Cities()), sinon au terminus.
        public static int Stop(Route r, Traveler p)
        {
            int idx = r.Cities().IndexOf(p.Ville);
            return idx >= 1 ? idx : r.Legs.Count;
        }

        public static string StopCity(Route r, Traveler p) => r.Cities()[Stop(r, p)];
        public static bool Serves(Route r, Traveler p) => r.Cities().IndexOf(p.Ville) >= 1;

        // Places occupées sur le tronçon i : chaque voyageur occupe une place sur chaque tronçon jusqu'à là où il descend.
        // Un groupe occupe toutes ses places : il part entier ou pas du tout.
        public static int Seats(Route r, int legIndex) => r.Pax.Where(p => Stop(r, p) > legIndex).Sum(p => p.Places);

        // Jour d'arrivée : parti le soir du jour J, arrivé le jour J + (somme des jours des tronçons) − 1.
        // Un trajet d'un jour arrive donc le soir même ; les nuits de pause comptent.
        public static int Arrival(GameState s, Route r, string city)
        {
            int idx = r.Cities().IndexOf(city);
            if (idx < 1) return -1;
            return ArrivalAt(s, r, idx);
        }

        static int ArrivalAt(GameState s, Route r, int idx) => r.StartDay + r.Legs.Take(idx).Sum(l => l.Days) - 1;

        // Un trajet qui ne passe pas par sa ville est accepté : la personne descend au terminus et y attend une correspondance.
        // Si personne ne vient la chercher avant la fin, c'est la « mauvaise ville » du GDD v6 (billet gardé, pas de bonus).
        // On ne monte que là où l'on est : à Bruxelles depuis la salle d'attente, ou dans la ville de sa correspondance.
        public static PaxFit CheckPax(GameState s, Traveler t, Route r)
        {
            string here = t.At ?? "bru";
            if (here != r.Start)
                return new PaxFit { Why = t.At != null
                    ? t.Who + " attend sa correspondance à " + s.Era.NomVille(t.At) + " : pose un ticket sur un tronçon qui part de " + s.Era.NomVille(t.At) + "."
                    : "Ce trajet part de " + s.Era.NomVille(r.Start) + " : seuls ceux qui y attendent leur correspondance peuvent y monter." };
            int idx = Stop(r, t);
            for (int i = 0; i < idx; i++)
            {
                int cap = r.Legs[i].Seats;
                if (Seats(r, i) + t.Places > cap)
                {
                    // 30 nov. (soir, Sophie : « pas « … est plein », plutôt « il faut 3 places, Cavalier n'en a qu'une » »)
                    int free = Math.Max(0, cap - Seats(r, i));
                    string reste = free == 0 ? "n’en a plus de libre"
                        : free == cap ? (free == 1 ? "n’en a qu’une" : "n’en a que " + free)
                        : (free == 1 ? "n’en a plus qu’une" : "n’en a plus que " + free);
                    return new PaxFit { Why = "Il faut " + Places(t.Places) + ", " + r.Legs[i].Card.Name + " " + reste + "." };
                }
            }
            int a = ArrivalAt(s, r, idx);
            bool wrong = !Serves(r, t);
            return new PaxFit { Ok = true, Arrival = a, OnTime = !wrong && a <= t.Delai, WrongCity = wrong, Dest = r.Cities()[idx] };
        }

        public static Result Board(GameState s, Traveler t, Route r)
        {
            if (!s.Waiting.Contains(t) && !s.Transfers.Contains(t)) return Result.No("Cette personne n’est plus dans la salle d’attente.");
            if (!s.Routes.Contains(r)) return Result.No("Un trajet parti ne peut plus être annulé.");
            var k = CheckPax(s, t, r);
            if (!k.Ok) return Result.No(k.Why);
            s.Waiting.Remove(t);
            s.Transfers.Remove(t);
            t.OnBench = false;
            r.Pax.Add(t);
            if (k.WrongCity)
                return Result.Yes("CORRESPONDANCE : ce trajet ne va pas jusqu’à " + s.Era.NomVille(t.Ville) + ". " + t.Who + " descendra à " + s.Era.NomVille(k.Dest)
                    + ", " + s.Era.Weekday(k.Arrival) + " soir, et y attendra un autre trajet.");
            return Result.Yes(t.Who + " monte : " + s.Era.NomVille(t.Ville) + ", " + s.Era.Weekday(k.Arrival) + " soir" + (k.OnTime ? ", à l’heure." : ", EN RETARD."));
        }

        // Cliquer l'étiquette d'un passager le renvoie dans la salle d'attente.
        public static Result Unboard(GameState s, Route r, Traveler t)
        {
            if (!s.Routes.Contains(r)) return Result.No("Un trajet parti ne peut plus être annulé.");
            if (!r.Pax.Remove(t)) return Result.No(null);
            SendBack(s, t);
            return Result.Yes(t.At != null ? t.Who + " attend de nouveau à " + s.Era.NomVille(t.At) + "." : t.Who + " retourne dans la salle d’attente.");
        }

        // Cliquer l'étiquette d'un tronçon le retire, avec tous ceux qui le suivent.
        public static Result Cut(GameState s, Route r, int legIndex)
        {
            if (!s.Routes.Contains(r)) return Result.No("Un trajet parti ne peut plus être annulé.");
            if (legIndex < 0 || legIndex >= r.Legs.Count) return Result.No(null);
            // un ticket couvre parfois plusieurs tronçons (24 nov.) : on le retire en entier
            while (legIndex > 0 && r.Legs[legIndex - 1].Card == r.Legs[legIndex].Card) legIndex--;
            // ceux dont la ville était sur la partie retirée retournent dans la salle ; ceux qui allaient au terminus restent
            var served = r.Pax.Where(p => Serves(r, p)).ToList();
            r.Legs.RemoveRange(legIndex, r.Legs.Count - legIndex);
            var back = r.Legs.Count == 0 ? r.Pax.ToList() : served.Where(p => !Serves(r, p)).ToList();
            foreach (var p in back) { r.Pax.Remove(p); SendBack(s, p); }
            if (r.Legs.Count == 0) s.Routes.Remove(r);
            return Result.Yes(back.Count > 0 ? back.Count + (back.Count > 1 ? " voyageurs retournent" : " voyageur retourne") + (r.FromBrussels ? " dans la salle d’attente." : " attendre leur correspondance.") : "Tronçon retiré.");
        }

        // Finitions du 27 nov. (bloc 3) : le bénéfice prévu d'un trajet posé, selon les règles de la caisse : au départ,
        // les billets pas encore payés entrent et les frais des tickets sortent (une fois par ticket) ; à l'arrivée, le bonus
        // s'il est à l'heure (primeRetard s'il est en retard, rien s'il descend avant sa ville).
        public static int Profit(GameState s, Route r, out int billets, out int bonus, out int frais)
        {
            billets = r.Pax.Where(p => !p.TicketPaid).Sum(p => p.Cas.billet);
            bonus = r.Pax.Sum(p => !Serves(r, p) ? 0 : Arrival(s, r, p.Ville) <= p.Delai ? p.Prime : s.P.primeRetard);
            frais = r.Cost;
            return billets + bonus - frais;
        }

        public static string Jours(int n) => n + " jour" + (n > 1 ? "s" : "");
        public static string Places(int n) => n + " place" + (n > 1 ? "s" : "");
    }
}
