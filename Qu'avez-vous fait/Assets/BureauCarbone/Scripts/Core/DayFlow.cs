using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    // Le déroulé d'une époque : Matin → Journée → Soir (départs, arrivées, salle d'attente, défausse, comptoir) → Nuit, × 6 → Fin.
    public static class DayFlow
    {
        public static string CardName(EpoqueData era, string key) =>
            era.transports.Find(t => t.cle == key)?.nom ?? era.actions.Find(a => a.cle == key)?.nom;

        public static Card MakeCard(GameState s, string key)
        {
            var t = s.Era.transports.Find(x => x.cle == key);
            if (t != null) return s.MakeTransport(t);
            var a = s.Era.actions.Find(x => x.cle == key);
            return a != null ? s.MakeAction(a) : null;
        }

        // Deck de départ : le joueur choisit un deck parmi ceux de l'époque (liste dans le JSON).
        public static GameState NewGame(GameData data, string eraId, string deckName, IDictionary<string, string> variants, int seed = 0)
        {
            var era = data.Epoque(eraId) ?? throw new ArgumentException("Époque inconnue : " + eraId);
            var deck = era.Deck(deckName) ?? throw new ArgumentException("Aucun deck pour " + eraId);
            var s = new GameState
            {
                Data = data, Era = era, P = data.parametres ?? new Parametres(), DeckName = deck.nom,
                Rng = seed != 0 ? new Random(seed) : new Random()
            };
            if (variants != null) foreach (var kv in variants) s.Variants[kv.Key] = kv.Value;
            foreach (var k in deck.cartes) { var c = MakeCard(s, k); if (c != null) s.Deck.Add(c); }
            s.Draw.AddRange(s.Deck);
            s.Shuffle(s.Draw);
            s.Day = 1;
            s.Money = s.P.argentDepart;
            Morning(s);
            return s;
        }

        // Le matin : +6 F, on pioche 4 cartes, les voyageurs du jour arrivent.
        public static void Morning(GameState s)
        {
            s.Phase = Phase.Day;
            s.Money += s.P.argentMatin;
            s.ExpressNext = false;
            s.CalmTonight = false;
            s.BenchBonus = 0;
            s.BenchKeepsPrime = false;
            for (int i = 0; i < s.P.pioche; i++) s.DrawOne();
            WaitingRoom.Morning(s);
        }

        // ---------------------------------------------------------------- cartes action

        public static Result PlayAction(GameState s, Card card)
        {
            if (s.Phase != Phase.Day || card == null || card.Kind != CardKind.Action || !s.Hand.Contains(card)) return Result.No(null);
            if (s.FreeMoney < card.Cost) return Result.No("Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F).");
            string msg;
            switch (card.A.effet)
            {
                case "draw":
                    Spend(s, card);
                    s.DrawOne(); s.DrawOne();
                    return Result.Yes(card.Name + " : tu pioches 2 cartes.");
                case "clean":
                {
                    var target = s.Hand.FirstOrDefault(c => c.Kind == CardKind.Suie) ?? s.Deck.FirstOrDefault(c => c.Kind == CardKind.Suie);
                    if (target == null) return Result.No("Il n’y a aucune Suie à retirer.");
                    Spend(s, card);
                    s.Remove(target);
                    return Result.Yes(card.Name + " : une Suie quitte ton deck pour toujours.");
                }
                case "plant":
                {
                    var targets = s.Hand.Where(c => c.Kind == CardKind.Suie).Take(2).ToList();
                    if (targets.Count == 0) return Result.No("Il n’y a aucune Suie dans ta main.");
                    Spend(s, card);
                    foreach (var t in targets) s.Remove(t);
                    return Result.Yes(card.Name + " : " + targets.Count + " Suie quitte" + (targets.Count > 1 ? "nt" : "") + " ton deck pour toujours.");
                }
                case "express":
                    Spend(s, card);
                    s.ExpressNext = true;
                    return Result.Yes(card.Name + " : le prochain tronçon que tu poses aura +1 de vitesse.");
                case "calm":
                    // Provisoire : sans urgence, le Porte-voix est à redéfinir (GDD). Son effet est un réglage du JSON.
                    if (s.P.effetPorteVoix == "prime")
                    {
                        Spend(s, card);
                        s.BenchKeepsPrime = true;
                        msg = card.Name + " : cette nuit, les personnes sur le banc ne perdent pas de prime.";
                    }
                    else if (s.P.effetPorteVoix == "banc")
                    {
                        Spend(s, card);
                        s.BenchBonus++;
                        msg = card.Name + " : ce soir, le banc a une place de plus.";
                    }
                    else
                    {
                        Spend(s, card);
                        s.CalmTonight = true;
                        msg = card.Name + " : ce soir, personne ne quitte la salle d’attente.";
                    }
                    return Result.Yes(msg);
                default:
                    return Result.No("Effet inconnu : " + card.A.effet);
            }
        }

        static void Spend(GameState s, Card card)
        {
            s.Money -= card.Cost;
            s.Hand.Remove(card);
            s.Discard.Add(card);
        }

        // ---------------------------------------------------------------- le soir

        // Fin de la journée : les quatre premiers temps du soir, puis le comptoir (ou la fin au 6e jour).
        public static void Evening(GameState s)
        {
            if (s.Phase != Phase.Day) return;
            s.Night.Clear();
            Dispatch(s);
            Arrivals(s);
            WaitingRoom.Evening(s);
            s.Discard.AddRange(s.Hand);
            s.Hand.Clear();
            if (s.Day >= s.Days) { Finish(s); return; }
            s.Phase = Phase.Evening;
            OpenShop(s);
        }

        // 1. Les trajets qui ont au moins un passager partent : on encaisse le billet de chaque passager, on paie leurs cartes,
        //    chaque point de fumée ajoute une Suie. Les trajets vides sont annulés sans rien payer.
        public static void Dispatch(GameState s)
        {
            int empty = 0;
            foreach (var r in s.Routes)
            {
                if (r.Pax.Count == 0) { empty++; continue; }
                int tickets = r.Pax.Sum(p => p.Cas.billet);
                s.Money += tickets - r.Cost;
                if (tickets > 0) s.Night.Add("Billets encaissés : +" + tickets + " F · cartes du trajet : −" + r.Cost + " F.");
                s.ForeignServed += r.Pax.Count(p => p.Cas.etranger);
                foreach (var l in r.Legs)
                {
                    if (s.Hand.Remove(l.Card)) s.Discard.Add(l.Card);
                    int suie = l.Card.T.fumee * s.P.suieParFumee;
                    for (int k = 0; k < suie; k++) s.Gain(s.MakeSuie());
                    if (suie > 0) s.Smoke[l.From] = (s.Smoke.TryGetValue(l.From, out var n) ? n : 0) + suie;
                }
                var c = r.Cities();
                foreach (var p in r.Pax)
                {
                    var legs = r.Legs.Take(c.IndexOf(p.Ville)).ToList();
                    var trip = new Trip { P = p, Legs = legs, T0 = s.Day, Total = legs.Sum(l => l.Days), Color = r.Color };
                    s.Trips.Add(trip);
                    if (trip.ArrivalDay > s.Day) s.Night.Add(p.Who + " part pour " + s.Era.NomVille(p.Ville) + ", arrivée " + s.Era.Weekday(trip.ArrivalDay) + " soir.");
                }
            }
            if (empty > 0) s.Night.Add(empty + (empty > 1 ? " trajets vides annulés" : " trajet vide annulé") + " (rien n’est payé).");
            s.Routes.Clear();
        }

        // 2. Les voyageurs dont le trajet se termine ce soir arrivent : le bonus s'ils sont à l'heure, sinon primeRetard
        //    (0 F depuis le proto v2 : le billet reste acquis). Une famille à l'heure ajoute une carte Prime au deck (réglage).
        public static void Arrivals(GameState s)
        {
            foreach (var tr in s.Trips.ToList())
            {
                if (tr.ArrivalDay > s.Day) continue;
                s.Trips.Remove(tr);
                var p = tr.P;
                bool onTime = tr.ArrivalDay <= p.Delai;
                int pay = onTime ? p.Prime : s.P.primeRetard;
                s.Money += pay;
                if (onTime) s.Delivered++; else s.Late++;
                s.Settle(p, onTime);
                s.Record(p, onTime ? "à l’heure" : "en retard");
                if (onTime && p.Family && s.P.cartePrime) s.Gain(s.MakePrime(p.Who)); // carte Prime retirée le 18 nov. (réglage)
                s.Night.Add(p.Who + (onTime ? " : à l’heure, bonus +" + pay + " F" : " : en retard" + (pay > 0 ? ", +" + pay + " F" : ", pas de bonus")));
            }
        }

        // ---------------------------------------------------------------- le comptoir

        public static void OpenShop(GameState s)
        {
            s.Shop.Clear();
            s.ServiceUsed = false;
            // 3 cartes différentes, tirées selon leur rareté (commune ×6, peu commune ×3, rare ×1)
            var pool = new List<(string key, int price, int weight)>();
            var w = s.P.poidsRarete ?? new PoidsRarete();
            foreach (var t in s.Era.transports) if (t.comptoir > 0) pool.Add((t.cle, t.comptoir, w.Poids(t.rarete)));
            foreach (var a in s.Era.actions) if (a.comptoir > 0) pool.Add((a.cle, a.comptoir, w.Poids(a.rarete)));
            pool.RemoveAll(x => x.weight <= 0);
            for (int n = 0; n < s.P.cartesComptoir && pool.Count > 0; n++)
            {
                int total = pool.Sum(x => x.weight), r = s.Rng.Next(total), i = 0;
                while (r >= pool[i].weight) { r -= pool[i].weight; i++; }
                s.Shop.Add(new Offer { Card = MakeCard(s, pool[i].key), Price = pool[i].price });
                pool.RemoveAt(i);
            }
        }

        public static Result Buy(GameState s, Offer o)
        {
            if (s.Phase != Phase.Evening || o == null || o.Sold) return Result.No(null);
            if (s.Money < o.Price) return Result.No("Pas assez d’argent.");
            s.Money -= o.Price;
            o.Sold = true;
            s.Gain(o.Card);
            return Result.Yes(o.Card.Name + " rejoint ton deck.");
        }

        // Le service du comptoir (Ramonage, Replanter, Compenser) retire une Suie du deck.
        public static Result Service(GameState s)
        {
            if (s.Phase != Phase.Evening || s.ServiceUsed) return Result.No(null);
            var su = s.Deck.FirstOrDefault(c => c.Kind == CardKind.Suie);
            if (su == null) return Result.No("Aucune Suie dans ton deck.");
            int price = s.Era.service != null ? s.Era.service.prix : 5;
            if (s.Money < price) return Result.No("Pas assez d’argent.");
            s.Money -= price;
            s.ServiceUsed = true;
            s.Remove(su);
            return Result.Yes("Une Suie quitte ton deck.");
        }

        // Améliorations : une ligne (Bruxelles–Liège en 1840…) qui n'existe qu'une fois achetée. Prix provisoire.
        public static IEnumerable<TronconData> UpgradesForSale(GameState s) => s.Era.troncons.Where(e => e.amelioration > 0 && !s.Upgrades.Contains(e.cle));

        public static Result BuyUpgrade(GameState s, TronconData e)
        {
            if (s.Phase != Phase.Evening || e == null || e.amelioration <= 0 || s.Upgrades.Contains(e.cle)) return Result.No(null);
            if (s.Money < e.amelioration) return Result.No("Pas assez d’argent.");
            s.Money -= e.amelioration;
            s.Upgrades.Add(e.cle);
            return Result.Yes("Nouvelle ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " ouverte.");
        }

        // ---------------------------------------------------------------- la nuit, la fin

        // Au lit : les véhicules avancent d'un jour (leur position se calcule à partir du jour), puis le matin suivant.
        public static void Night(GameState s)
        {
            if (s.Phase != Phase.Evening) return;
            s.Shop.Clear();
            s.Day++;
            Morning(s);
        }

        // Après le soir du 6e jour : les familles encore en route ou en attente comptent comme échouées.
        public static void Finish(GameState s)
        {
            foreach (var tr in s.Trips) { s.Settle(tr.P, false); s.Record(tr.P, "en route"); }
            foreach (var t in s.Waiting) { s.Settle(t, false); s.Record(t, "parti"); }
            s.World = ChooseWorld(s);
            s.Phase = Phase.End;
        }

        // Le monde de 1960, par une cascade de deux questions : la première réponse « oui » décide.
        public static string ChooseWorld(GameState s)
        {
            if (s.P.seuilPollution <= 0 && s.P.seuilEtranger <= 0) return null;
            if (s.P.seuilPollution > 0 && s.SuieCount >= s.P.seuilPollution) return "pollution";
            if (s.P.seuilEtranger > 0 && s.ForeignServed >= s.P.seuilEtranger) return "etranger";
            return "sinon";
        }

        // Familles (et lignée Lambert) présentes dans cette partie, pour l'écran de fin.
        public static List<string> FamiliesInPlay(GameState s) =>
            s.Era.cas.Where(c => c.EstFamille && c.Present(s.Variants)).Select(c => c.fil).Distinct().ToList();
    }
}
