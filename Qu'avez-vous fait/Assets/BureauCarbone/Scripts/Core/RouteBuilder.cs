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
            if (s.FreeMoney < card.Cost) return new CardFit { Why = "Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F)." };
            if (route != null && !prepend)
            {
                // ceux dont la ville n'est pas sur le trajet vont jusqu'au terminus : ils continuent sur le nouveau tronçon
                int through = route.Pax.Where(p => Stop(route, p) == route.Legs.Count).Sum(p => p.Places);
                if (through > card.Seats)
                    return new CardFit { Why = card.Name + " n’a que " + Places(card.Seats) + " : " + through + " voyageurs vont jusqu’au bout du trajet." };
            }

            int speed = card.Speed + (s.ExpressNext ? 1 : 0);
            bool transfer = (route == null || prepend) && from != "bru" && TransferCities(s).Contains(from);
            return new CardFit { Ok = true, Route = route, From = from, To = e.Autre(from), Dep = dep, Days = LegDays(e.longueur, speed),
                Transfer = transfer, Locked = !s.EdgeOpen(e), Prepend = prepend };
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
        static void Recompute(Route r)
        {
            int dep = r.StartDay;
            foreach (var l in r.Legs) { l.Dep = dep; dep += l.Days; }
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
                    if (b.Legs.Any(l => l.Card.Seats < through)) continue;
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

        public static Result Place(GameState s, Card card, TronconData e)
        {
            var f = Check(s, card, e);
            if (!f.Ok) return Result.No(f.Why);
            var route = f.Route;
            if (route == null)
            {
                route = new Route { Id = s.NextUid(), Color = FreeColor(s), Start = f.From, StartDay = f.Dep };
                s.Routes.Add(route);
            }
            var leg = new Leg { Edge = e, From = f.From, To = f.To, Card = card, Days = f.Days, Dep = f.Dep, Cost = card.Cost };
            if (f.Prepend)
            {
                // au début du trajet : il part maintenant de la nouvelle ville, et tous ses départs se décalent
                route.Legs.Insert(0, leg);
                route.Start = f.From;
                route.StartDay = f.Dep;
                Recompute(route);
            }
            else route.Legs.Add(leg);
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
        public static Result PlaceAndBoard(GameState s, Card card, TronconData e, Traveler who = null)
        {
            var res = Place(s, card, e);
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
                int cap = r.Legs[i].Card.Seats;
                if (Seats(r, i) + t.Places > cap)
                    return new PaxFit { Why = r.Legs[i].Card.Name + " est plein (" + Places(cap) + ")" + (t.Places > 1 ? " : il en faut " + t.Places + ", le groupe part entier." : ".") };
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
            // ceux dont la ville était sur la partie retirée retournent dans la salle ; ceux qui allaient au terminus restent
            var served = r.Pax.Where(p => Serves(r, p)).ToList();
            r.Legs.RemoveRange(legIndex, r.Legs.Count - legIndex);
            var back = r.Legs.Count == 0 ? r.Pax.ToList() : served.Where(p => !Serves(r, p)).ToList();
            foreach (var p in back) { r.Pax.Remove(p); SendBack(s, p); }
            if (r.Legs.Count == 0) s.Routes.Remove(r);
            return Result.Yes(back.Count > 0 ? back.Count + (back.Count > 1 ? " voyageurs retournent" : " voyageur retourne") + (r.FromBrussels ? " dans la salle d’attente." : " attendre leur correspondance.") : "Tronçon retiré.");
        }

        public static string Jours(int n) => n + " jour" + (n > 1 ? "s" : "");
        public static string Places(int n) => n + " place" + (n > 1 ? "s" : "");
    }
}
