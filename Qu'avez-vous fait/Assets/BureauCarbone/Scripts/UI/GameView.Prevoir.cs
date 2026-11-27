using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    // Finitions de la jam (27 nov.), bloc 2 : connaître les conséquences avant de valider. Des étiquettes en papier, une seule
    // à la fois : l'arrivée d'un voyageur à bord, ce que coûtent « Revenez demain » et « Oust », et une mise en garde (sans
    // rien interdire) quand un voyageur monte dans un trajet qui ne va pas jusqu'à sa ville, ou qui arrivera trop tard.
    public partial class GameView
    {
        Traveler pendingWarn;   // il vient de monter : sa mise en garde s'affiche une fois l'écran redessiné

        // Au survol d'un véhicule (p null) ou d'un médaillon : quand il arrive, et s'il sera à l'heure.
        string TripTip(List<Leg> legs, Traveler p)
        {
            if (s == null || legs == null) return null;
            var r = s.Routes.FirstOrDefault(x => x.Legs == legs);
            if (p != null)
            {
                int day = StopDay(p);
                if (day < 0) return null;
                bool wrong = r != null ? !RouteBuilder.Serves(r, p) : s.Trips.Any(tr => tr.P == p && (tr.WrongCity || tr.Transfer));
                string city = r != null ? RouteBuilder.StopCity(r, p) : s.Trips.FirstOrDefault(tr => tr.P == p)?.Dest;
                return "arrive " + s.Era.Weekday(day) + " soir" + (wrong ? " à " + s.Era.NomVille(city) + " · " + Late("pas à " + s.Era.NomVille(p.Ville))
                    : day <= p.Delai ? " · à l’heure" : " · " + Late("en retard"));
            }
            if (r != null)
            {
                string end = "arrive " + s.Era.Weekday(RouteBuilder.Arrival(s, r, r.End)) + " soir à " + s.Era.NomVille(r.End);
                int late = r.Pax.Count(x => !RouteBuilder.Serves(r, x) || RouteBuilder.Arrival(s, r, RouteBuilder.StopCity(r, x)) > x.Delai);
                return end + (r.Pax.Count == 0 ? "" : late == 0 ? " · tous à l’heure" : " · " + Late(late + " en retard"))
                    + "\n" + ProfitDetail(r);   // bloc 3 : le détail du bénéfice prévu
            }
            var trip = s.Trips.FirstOrDefault(tr => tr.Legs == legs);
            return trip != null ? "arrive " + s.Era.Weekday(trip.ArrivalDay) + " soir à " + s.Era.NomVille(trip.Dest) : null;
        }

        static string Late(string text) => "<color=#" + UnityEngine.ColorUtility.ToHtmlStringRGB(DueRed) + ">" + text + "</color>";

        // « Revenez demain » : le jour où il revient, le bonus perdu, et s'il risque d'arriver en retard.
        string BenchTip(Traveler t)
        {
            if (t == null) return null;
            if (!WaitingRoom.CanBench(s, t, out var why)) return why;
            int next = s.NextOpenDay(s.Day);
            if (next < 0) return "le bureau ferme : il ne reviendra pas";
            int loss = s.BenchKeepsPrime ? 0 : System.Math.Min(t.Prime, s.P.pertePrimeBanc);
            string text = "revient " + DayAndDate(next) + (loss > 0 ? " · bonus −" + loss + " F" : "");
            if (next > t.Delai) text += " · il sera en retard";
            else if (next == t.Delai) text += " · risque d’être en retard";
            return text;
        }

        // « Oust » : il s'en va, et son billet est perdu.
        string OustTip(Traveler t) => t == null ? null : "billet perdu : " + t.Cas.billet + " F" + (t.Prime > 0 ? " · bonus " + t.Prime + " F" : "");

        // Après une montée : une mise en garde à côté de la ville où il descend, s'il n'y arrive pas ou s'il sera en retard.
        void WarnBoarding(Traveler t)
        {
            if (t == null || map == null || s == null) return;
            var r = s.Routes.FirstOrDefault(x => x.Pax.Contains(t));
            if (r == null) return;
            string stop = RouteBuilder.StopCity(r, t);
            int day = RouteBuilder.Arrival(s, r, stop);
            if (!RouteBuilder.Serves(r, t)) map.Warn("descendra à " + s.Era.NomVille(stop) + " · " + Late("pas à " + s.Era.NomVille(t.Ville)), stop);
            else if (day > t.Delai) map.Warn("arrive " + s.Era.Weekday(day) + " soir · " + Late("en retard"), stop);
        }
    }
}
