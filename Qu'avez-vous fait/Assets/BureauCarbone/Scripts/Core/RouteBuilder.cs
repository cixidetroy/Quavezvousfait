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
    }

    public class PaxFit
    {
        public bool Ok;
        public string Why;
        public int Arrival;
        public bool OnTime;
    }

    // Pose des cartes sur la carte et montée des voyageurs. Un trajet part toujours de Bruxelles.
    public static class RouteBuilder
    {
        // jours = longueur ÷ vitesse, arrondi au-dessus (vitesse 1 au minimum)
        public static int LegDays(int length, int speed) => (int)Math.Ceiling(Math.Max(1, length) / (double)Math.Max(1, speed));

        public static CardFit Check(GameState s, Card card, TronconData e)
        {
            if (card == null || card.Kind != CardKind.Transport) return new CardFit { Why = "Seule une carte de transport se pose sur la carte." };
            if (s.CardUsed(card)) return new CardFit { Why = "Cette carte est déjà sur un trajet." };
            if (e.type != card.T.type) return new CardFit { Why = card.Name + " ne va que par " + TypeNames.Par(card.T.type) + "." };
            if (!s.EdgeOpen(e)) return new CardFit { Why = "Cette ligne n’existe pas encore : elle s’achète au comptoir, le soir (" + e.amelioration + " F)." };

            // d'abord : prolonger un trajet qui finit à un bout du tronçon, vers une ville où il n'est pas encore passé
            Route route = null;
            for (int i = s.Routes.Count - 1; i >= 0; i--)
            {
                var r = s.Routes[i];
                var o = e.Autre(r.End);
                if (o != null && !r.Cities().Contains(o)) { route = r; break; }
            }
            string from = route != null ? route.End : (e.Touche("bru") ? "bru" : null);
            if (from == null) return new CardFit { Why = "Un trajet part de Bruxelles : pose d’abord une carte sur un tronçon qui touche Bruxelles, ou au bout d’un trajet." };

            int dep = route != null ? NextDeparture(s, route) : s.Day;
            if (dep > s.Days) return new CardFit { Why = "L’époque se termine avant ce départ." };
            if (s.FreeMoney < card.Cost) return new CardFit { Why = "Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F)." };

            int speed = card.T.vitesse + (s.ExpressNext ? 1 : 0);
            return new CardFit { Ok = true, Route = route, From = from, To = e.Autre(from), Dep = dep, Days = LegDays(e.longueur, speed) };
        }

        // Un tronçon qui prolonge un trajet part quand le précédent arrive.
        public static int NextDeparture(GameState s, Route r) => s.Day + r.Legs.Sum(l => l.Days);

        public static Result Place(GameState s, Card card, TronconData e)
        {
            var f = Check(s, card, e);
            if (!f.Ok) return Result.No(f.Why);
            var route = f.Route;
            if (route == null)
            {
                route = new Route { Id = s.NextUid(), Color = FreeColor(s) };
                s.Routes.Add(route);
            }
            route.Legs.Add(new Leg { Edge = e, From = f.From, To = f.To, Card = card, Days = f.Days, Dep = f.Dep, Cost = card.Cost });
            s.ExpressNext = false;
            return Result.Yes(card.Name + " : " + s.Era.NomVille(f.From) + " → " + s.Era.NomVille(f.To) + ", " + Jours(f.Days)
                + ". Glisse maintenant des voyageurs sur ce trajet.");
        }

        static int FreeColor(GameState s)
        {
            for (int c = 0; c < 8; c++) if (!s.Routes.Any(r => r.Color == c)) return c;
            return 0;
        }

        // Places occupées sur le tronçon i : chaque voyageur occupe une place sur chaque tronçon jusqu'à sa ville.
        public static int Seats(Route r, int legIndex)
        {
            var c = r.Cities();
            return r.Pax.Where(p => c.IndexOf(p.Ville) > legIndex).Sum(p => p.Places);
        }

        // Jour d'arrivée : parti le jour J, arrivé le soir du jour J + (somme des jours des tronçons) − 1.
        public static int Arrival(GameState s, Route r, string city)
        {
            int idx = r.Cities().IndexOf(city);
            if (idx < 1) return -1;
            return s.Day + r.Legs.Take(idx).Sum(l => l.Days) - 1;
        }

        public static PaxFit CheckPax(GameState s, Traveler t, Route r)
        {
            int idx = r.Cities().IndexOf(t.Ville);
            if (idx < 1) return new PaxFit { Why = "Ce trajet ne passe pas par " + s.Era.NomVille(t.Ville) + "." };
            for (int i = 0; i < idx; i++)
            {
                int cap = r.Legs[i].Card.T.places;
                if (Seats(r, i) + t.Places > cap)
                    return new PaxFit { Why = r.Legs[i].Card.Name + " est plein (" + Places(cap) + ")" + (t.Places > 1 ? " : il en faut " + t.Places + "." : ".") };
            }
            int a = Arrival(s, r, t.Ville);
            return new PaxFit { Ok = true, Arrival = a, OnTime = a <= t.Delai };
        }

        public static Result Board(GameState s, Traveler t, Route r)
        {
            if (!s.Waiting.Contains(t)) return Result.No("Cette personne n’est plus dans la salle d’attente.");
            if (!s.Routes.Contains(r)) return Result.No("Un trajet parti ne peut plus être annulé.");
            var k = CheckPax(s, t, r);
            if (!k.Ok) return Result.No(k.Why);
            s.Waiting.Remove(t);
            t.OnBench = false;
            r.Pax.Add(t);
            return Result.Yes(t.Who + " monte : " + s.Era.NomVille(t.Ville) + ", " + s.Era.Weekday(k.Arrival) + " soir" + (k.OnTime ? ", à l’heure." : ", EN RETARD."));
        }

        // Cliquer l'étiquette d'un passager le renvoie dans la salle d'attente.
        public static Result Unboard(GameState s, Route r, Traveler t)
        {
            if (!s.Routes.Contains(r)) return Result.No("Un trajet parti ne peut plus être annulé.");
            if (!r.Pax.Remove(t)) return Result.No(null);
            s.Waiting.Add(t);
            return Result.Yes(t.Who + " retourne dans la salle d’attente.");
        }

        // Cliquer l'étiquette d'un tronçon le retire, avec tous ceux qui le suivent.
        public static Result Cut(GameState s, Route r, int legIndex)
        {
            if (!s.Routes.Contains(r)) return Result.No("Un trajet parti ne peut plus être annulé.");
            if (legIndex < 0 || legIndex >= r.Legs.Count) return Result.No(null);
            r.Legs.RemoveRange(legIndex, r.Legs.Count - legIndex);
            var c = r.Cities();
            var back = r.Pax.Where(p => c.IndexOf(p.Ville) < 1).ToList();
            foreach (var p in back) { r.Pax.Remove(p); s.Waiting.Add(p); }
            if (r.Legs.Count == 0) s.Routes.Remove(r);
            return Result.Yes(back.Count > 0 ? back.Count + (back.Count > 1 ? " voyageurs retournent" : " voyageur retourne") + " dans la salle d’attente." : "Tronçon retiré.");
        }

        public static string Jours(int n) => n + " jour" + (n > 1 ? "s" : "");
        public static string Places(int n) => n + " place" + (n > 1 ? "s" : "");
    }
}
