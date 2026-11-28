using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone.Sim
{
    // Le robot des tests (RulesTests.Robot), avec des compteurs : pour chaque voyageur, un trajet direct depuis Bruxelles avec le
    // ticket le plus rapide de la main, sinon un trajet en plusieurs tronçons ; le soir, le moins cher du comptoir ; le vendredi,
    // la première amélioration et la première carte proposée.
    public class Robot
    {
        public Dictionary<string, string> Origin;   // succursale : cas → ville de départ (null sans succursale)

        public virtual void Play(GameState s, Stats st)
        {
            int guard = 0;
            while (s.Phase != Phase.End && guard++ < 100)
            {
                if (s.Phase == Phase.Day)
                {
                    DayFlow.AutoCompose(s);   // main choisie (28 nov.)
                    foreach (var a in s.Hand.Where(c => c.Kind == CardKind.Action && c.A.effet == "draw").ToList()) DayFlow.PlayAction(s, a);
                    foreach (var t in s.Waiting.OrderByDescending(x => x.Prime).ToList())
                    {
                        var r = s.Routes.FirstOrDefault(x => RouteBuilder.Serves(x, t) && RouteBuilder.CheckPax(s, t, x).Ok);
                        if (r == null)
                        {
                            var edge = s.Era.troncons.FirstOrDefault(e => e.Touche("bru") && e.Autre("bru") == t.Ville &&
                                s.Hand.Any(c => RouteBuilder.Check(s, c, e).Ok));
                            if (edge != null)
                            {
                                var card = s.Hand.Where(c => RouteBuilder.Check(s, c, edge).Ok).OrderByDescending(c => c.T.vitesse).First();
                                RouteBuilder.Place(s, card, edge);
                                r = s.Routes.Last();
                            }
                            else
                            {
                                var best = s.FreeHand.Where(c => c.Kind == CardKind.Transport).SelectMany(c => RouteBuilder.CityFits(s, c)
                                        .Where(f => f.Route == null && f.From == "bru" && f.To == t.Ville && !f.Locked).Select(f => (c, f)))
                                    .OrderBy(x => x.f.Dep + x.f.Days).FirstOrDefault();
                                if (best.c != null && RouteBuilder.PlaceFit(s, best.c, best.f).Ok)
                                    r = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == best.c));
                            }
                            if (r == null)
                            {
                                if (!s.Era.comptoirEntier || t.Delai < s.NextOpenDay(s.Day)) WaitingRoom.ToBench(s, t);
                                continue;
                            }
                        }
                        RouteBuilder.Board(s, t, r);
                    }
                    var keep = s.FreeHand.Where(c => c.Kind == CardKind.Transport).OrderByDescending(c => c.Speed).FirstOrDefault();
                    if (keep != null) DayFlow.Keep(s, keep);
                    Count(s, st);
                    DayFlow.Evening(s);
                }
                else if (s.Phase == Phase.Evening || s.Phase == Phase.Deck)
                {
                    var o = s.Shop.Where(x => x.Price <= s.Money - 4).OrderBy(x => x.Price).FirstOrDefault();
                    if (o != null) DayFlow.Buy(s, o);
                    if (s.Atelier != null)
                    {
                        if (DayFlow.StartUpgrade(s).Ok) DayFlow.ApplyUpgrade(s, s.Atelier.ToUpgrade.ModChoices[0]);
                        if (s.Atelier.Picks.Count > 0) DayFlow.Pick(s, s.Atelier.Picks[0]);
                    }
                    DayFlow.Night(s);
                }
            }
        }

        // Les trajets du soir : chaque ticket posé, ses places offertes et occupées.
        protected static void Count(GameState s, Stats st)
        {
            foreach (var r in s.Routes.Where(x => x.Pax.Count > 0))
            {
                foreach (var l in r.Legs) Stats.Add(st.CardLegs, l.Card.T.cle, 1);
                var c = r.Legs[0].Card;
                Stats.Add(st.CardSeats, c.T.cle, c.Seats);
                Stats.Add(st.CardPax, c.T.cle, r.Pax.Sum(p => p.Places));
            }
        }
    }
}
