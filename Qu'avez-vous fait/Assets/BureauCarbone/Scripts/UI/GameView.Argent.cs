using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Finitions de la jam (27 nov.), bloc 3 : l'argent qu'on va gagner. Les mêmes règles que la caisse (DayFlow.Dispatch et
    // Arrivals) : au départ, les billets pas encore payés entrent et les frais des tickets sortent (une fois par ticket) ;
    // à l'arrivée, le bonus s'il est à l'heure (primeRetard s'il est en retard, rien dans une mauvaise ville).
    public partial class GameView
    {
        // Le bénéfice prévu d'un trajet posé : billets + bonus (si à l'heure) − frais.
        int RouteProfit(Route r, out int billets, out int bonus, out int frais) => RouteBuilder.Profit(s, r, out billets, out bonus, out frais);

        int RouteProfit(Route r) => RouteProfit(r, out _, out _, out _);

        // Ce que rapporteront les trajets préparés (ceux qui ont des voyageurs : les autres ne partent pas).
        int PlannedGain() => s.Routes.Where(r => r.Pax.Count > 0).Sum(RouteProfit);

        // Les bonus encore à venir des voyageurs en route (le billet est déjà dans la caisse).
        int EnRouteGain() => s.Trips.Where(tr => !tr.Transfer && !tr.WrongCity)
            .Sum(tr => tr.ArrivalDay <= tr.P.Delai ? tr.P.Prime : s.P.primeRetard);

        // Le détail, au survol du véhicule : « billets 6 F + bonus 7 F − frais 2 F = +11 F ».
        string ProfitDetail(Route r)
        {
            int n = RouteProfit(r, out int b, out int bo, out int f);
            return "billets " + b + " F + bonus " + bo + " F − frais " + f + " F = " + Signed(n) + " F";
        }

        // À côté de la caisse, au crayon : l'argent attendu (trajets préparés, voyages en route) et ce qui reste pour poser.
        void PencilMoney(float x, float y, float w, float step, int size, TextAnchor align)
        {
            var pencil = EraTheme.Hex("#6E6E6E");
            void Shrink(Text t) { t.horizontalOverflow = HorizontalWrapMode.Overflow; }   // sur une ligne
            bool any = s.Routes.Any(r => r.Pax.Count > 0);
            int enRoute = EnRouteGain();
            if (any)
            {
                var t = UIKit.LabelAt(cash, "trajets : " + Signed(PlannedGain()) + " F", Hand, size, pencil, x, y, w, size + 4, align, FontStyle.Bold);
                t.name = "Attendu des trajets";
                Shrink(t);
                y += step;
            }
            if (enRoute > 0)
            {
                var t = UIKit.LabelAt(cash, "en route : +" + enRoute + " F", Hand, size, pencil, x, y, w, size + 4, align, FontStyle.Bold);
                t.name = "Attendu des voyages en route";
                Shrink(t);
                y += step;
            }
            if (s.PlannedCost > 0)
            {
                PencilRest(x, y, w, align);
            }
        }
    }
}
