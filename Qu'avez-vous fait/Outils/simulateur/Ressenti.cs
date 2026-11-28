using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone.Sim
{
    // Ce que ressent le joueur (demande de Sophie, 28 nov.) : combien de fois il est bloqué alors qu'il voudrait agir, et
    // pourquoi (la pioche, la Suie, les places, la vitesse, l'argent, le terrain) ; combien de fois il regrette un choix ;
    // ce que donnent les trajets à plusieurs tronçons ; si l'argent pèse.
    public class Feel
    {
        public int Games, Days;
        // la main du matin
        public int HandSlots, SuieInHand, DaysWithSuie, DeadHands, DeckCards, SuieInDeck;
        // les voyageurs du jour
        public int Wants, ServedOnTime, Blocked, BlockedCanWait, BlockedForGood;
        public int ByDraw, ByDrawWithSuie, NoCardAnywhere, NoTerrain;
        public int WishPlaces, WishSpeed, WishCheaper;
        public int Conflicts, Regrets, Mulligans, MulliganHelped;
        // les jours
        public int DaysBlocked, DaysBlockedWithSuie, DaysWithSuieCount, DaysNothingToDo;
        // les trajets
        public int Routes, MultiLeg, MultiCard, Chains, FromTransfer, SeatsOffered, SeatsUsed;
        public readonly Dictionary<int, int[]> ByHops = new Dictionary<int, int[]>();   // tronçons depuis Bruxelles → [présentés, à l'heure]
        // les billets du soir
        public int EveningTaken, EveningNeverPlayed;
        // l'argent
        public int MoneyShort, MinMoneySum;
        public readonly int[] WeekBlocked = new int[4], WeekWants = new int[4], WeekSuie = new int[4], WeekSlots = new int[4];
        // main choisie (28 nov.) : les cartes tirées au hasard, le premier jour sans aucun choix, les tickets en route le matin
        public int RandomCards, NoChoiceGames, NoChoiceDaySum, AwayCards, ChosenDays;
        public int ChosenCards, ChosenUnused, RandomUsed;   // le soir : cartes choisies le matin jamais posées, cartes au hasard posées
        public readonly int[] WeekRandom = new int[4];
        // 28 nov. (soir), le lundi et le vendredi : la trésorerie de chaque jour ouvert, les achats
        public readonly double[] MoneyByTurn = new double[12];
        public int[] MoneyTurnCount = new int[12];
        public int FirstMondayCanBuy, Spent, LeftAtEnd, ShopGames;
        public readonly Dictionary<string, int> Bought = new Dictionary<string, int>();

        static string P(double a, double b) => b <= 0 ? "  –" : (100.0 * a / b).ToString("0") + " %";
        string G(double a) => (a / Games).ToString("0.0");

        public void Print(string name)
        {
            Console.WriteLine("== " + name);
            Console.WriteLine("  main du matin : " + P(SuieInHand, HandSlots) + " des cartes piochées sont des Suie ; "
                + P(DaysWithSuie, Days) + " des matins ont au moins une Suie ; deck moyen " + (DeckCards / (double)Days).ToString("0.0")
                + " cartes dont " + (SuieInDeck / (double)Days).ToString("0.0") + " Suie");
            Console.WriteLine("  Suie piochées par semaine : " + string.Join(" · ", Enumerable.Range(1, 3).Select(w => "S" + w + " " + P(WeekSuie[w], WeekSlots[w]))));
            Console.WriteLine("  voyageurs au guichet : " + G(Wants) + " par partie ; servis à l'heure le jour même " + P(ServedOnTime, Wants));
            Console.WriteLine("  BLOQUÉ (voulait partir à l'heure, impossible ce jour-là) : " + G(Blocked) + " fois par partie (" + P(Blocked, Wants) + " des demandes)"
                + " ; dont peut attendre demain " + G(BlockedCanWait) + ", sans lendemain " + G(BlockedForGood));
            Console.WriteLine("  bloqué par semaine : " + string.Join(" · ", Enumerable.Range(1, 3).Select(w => "S" + w + " " + P(WeekBlocked[w], WeekWants[w]))));
            Console.WriteLine("  jours avec au moins un blocage : " + P(DaysBlocked, Days) + " ; avec une Suie en main : " + P(DaysBlockedWithSuie, DaysWithSuieCount)
                + " ; sans Suie : " + P(DaysBlocked - DaysBlockedWithSuie, Days - DaysWithSuieCount) + " ; jours où aucun ticket ne sert à rien : " + P(DaysNothingToDo, Days));
            Console.WriteLine("  pourquoi bloqué (par partie) : la solution était dans la pioche " + G(ByDraw) + " (dont avec une Suie en main " + G(ByDrawWithSuie) + ")"
                + " · aucun ticket du deck ne le peut " + G(NoCardAnywhere) + " · pas le bon terrain en main " + G(NoTerrain));
            Console.WriteLine("  envies (un ticket de la main l'aurait fait avec…) : plus de places " + G(WishPlaces) + " · +1 vitesse " + G(WishSpeed) + " · moins cher " + G(WishCheaper));
            Console.WriteLine("  tiraillements (un ticket posé pour un autre l'aurait emmené) " + G(Conflicts) + " · regrets (et l'autre pouvait attendre demain) " + G(Regrets));
            Console.WriteLine("  trajets partis : " + G(Routes) + " ; à plusieurs tronçons " + P(MultiLeg, Routes) + " ; à plusieurs tickets " + P(MultiCard, Routes)
                + " (montés exprès en chaîne : " + G(Chains) + ") ; depuis une correspondance " + G(FromTransfer) + " ; places occupées " + P(SeatsUsed, SeatsOffered));
            Console.WriteLine("  à l'heure selon la distance (tronçons depuis Bruxelles) : " + string.Join(" · ", ByHops.OrderBy(k => k.Key).Select(k => k.Key + " tr. " + P(k.Value[1], k.Value[0]) + " (" + G(k.Value[0]) + "/partie)")));
            if (Mulligans > 0) Console.WriteLine("  défausser-repiocher : utilisé " + G(Mulligans) + " fois, a débloqué " + G(MulliganHelped) + " voyageurs");
            if (ChosenDays > 0)
                Console.WriteLine("  MAIN CHOISIE : cartes tirées au hasard par semaine (par partie) " + string.Join(" · ", Enumerable.Range(1, 3).Select(w => "S" + w + " " + G(WeekRandom[w])))
                    + " ; plus aucune carte au choix : " + P(NoChoiceGames, Games) + " des parties, à partir du jour ouvert " + (NoChoiceGames > 0 ? (NoChoiceDaySum / (double)NoChoiceGames).ToString("0.0") : "–") + " en moyenne (sur 9)"
                    + " ; tickets en route le matin " + (AwayCards / (double)ChosenDays).ToString("0.0"));
            if (ChosenDays > 0)
                Console.WriteLine("  REGRETS DU MATIN : cartes choisies jamais posées dans la journée " + P(ChosenUnused, ChosenCards) + " (" + G(ChosenUnused) + " par partie)"
                    + " ; cartes tirées au hasard qui ont servi " + P(RandomUsed, RandomCards));
            if (ShopGames > 0)
            {
                var avg = Enumerable.Range(1, 9).Where(t => MoneyTurnCount[t] > 0).Select(t => (t, m: MoneyByTurn[t] / MoneyTurnCount[t])).ToList();
                var low = avg.OrderBy(x => x.m).First();
                Console.WriteLine("  ARGENT : trésorerie au matin des jours ouverts " + string.Join(" · ", avg.Select(x => "J" + x.t + " " + x.m.ToString("0")))
                    + " F ; le plus bas : J" + low.t + " (" + low.m.ToString("0") + " F)");
                Console.WriteLine("  ACHATS : le premier lundi, un achat possible dans " + P(FirstMondayCanBuy, ShopGames) + " des parties ; dépensé " + G(Spent) + " F par partie, il reste " + G(LeftAtEnd) + " F à la fin");
                Console.WriteLine("  les plus achetés (part des parties) : " + string.Join(" · ", Bought.OrderByDescending(kv => kv.Value).Take(8).Select(kv => kv.Key + " " + P(kv.Value, ShopGames))));
            }
            Console.WriteLine("  billets du soir pris " + G(EveningTaken) + ", jamais posés ensuite " + G(EveningNeverPlayed)
                + " · jours où l'argent manque pour un ticket utile " + G(MoneyShort) + " · argent le plus bas de la partie " + (MinMoneySum / (double)Games).ToString("0") + " F");
        }
    }

    public class Ressenti : Robot
    {
        public Feel F;
        public bool TakeEvening = true;   // prendre le billet du soir (un vrai joueur le prend)
        public bool Chain = true;         // monter deux tickets à la suite pour un voyageur lointain
        public bool BuyClean;             // l'argent sert : retirer une Suie au jeudi (service, 5 F)
        public bool CleanEvening;         // au billet du soir, préférer un ticket qui ne fume pas
        public bool CleanHand;            // main choisie : prendre le ticket à l'heure qui fume le moins (joueur soigneux)
        public int Mulligan;              // une fois par jour : défausser une carte et en piocher une (1 : une Suie aussi ; 2 : jamais une Suie)
        public int Shop;                  // 28 nov. (soir) : 0 n'achète rien ; 1 pressé (tentations, Caisse en fer) ; 2 soigneux (contre la Suie, ramoneur)
        bool firstMonday = true;
        readonly HashSet<int> played = new HashSet<int>(), eveningCards = new HashSet<int>();
        readonly Dictionary<Card, Traveler> usedFor = new Dictionary<Card, Traveler>();
        int minMoney = 999;
        int noChoice;   // main choisie : le premier jour ouvert où toute la main est tirée au hasard

        public override void Play(GameState s, Stats st)
        {
            F.Games++;
            int guard = 0;
            if (Shop > 0) F.ShopGames++;
            while (s.Phase != Phase.End && guard++ < 100)
            {
                if (s.Phase == Phase.Monday)
                {
                    if (Shop > 0 && firstMonday && s.Proposals.Any(p => p.Price <= s.Money)) F.FirstMondayCanBuy++;
                    firstMonday = false;
                    if (Shop > 0) Boutique.AutoShop(s, Shop == 2);
                    DayFlow.Night(s);
                    continue;
                }
                if (s.Phase == Phase.Day && s.Turn < 12) { F.MoneyByTurn[s.Turn] += s.Money; F.MoneyTurnCount[s.Turn]++; }
                if (s.Phase == Phase.Day) Day(s, st);
                else if (s.Phase == Phase.Evening || s.Phase == Phase.Deck)
                {
                    if (TakeEvening && s.EveningPicks.Count > 0)
                    {
                        var pick = s.EveningPicks.OrderBy(c => CleanEvening ? c.Smoke : 0).ThenByDescending(c => c.Seats * c.Speed).First();
                        if (DayFlow.ChooseEvening(s, pick).Ok) { F.EveningTaken++; eveningCards.Add(pick.Uid); }
                    }
                    if (Shop > 0 && Boutique.Shopping(s)) Boutique.AutoShop(s, Shop == 2);
                    if (s.Atelier != null)
                    {
                        if (BuyClean && s.SuieCount > 0 && s.Money >= 5)
                        {
                            var su = s.Deck.First(c => c.Kind == CardKind.Suie);
                            s.Remove(su); s.Cash("achats", -5);
                        }
                        if (DayFlow.StartUpgrade(s).Ok) DayFlow.ApplyUpgrade(s, s.Atelier.ToUpgrade.ModChoices[0]);
                        if (s.Atelier.Picks.Count > 0) DayFlow.Pick(s, s.Atelier.Picks[0]);
                    }
                    DayFlow.Night(s);
                }
            }
            if (noChoice > 0) { F.NoChoiceGames++; F.NoChoiceDaySum += noChoice; }
            if (Shop > 0)
            {
                F.Spent += s.Purchases.Sum(p => p.price);
                F.LeftAtEnd += s.Money;
                foreach (var n in s.Purchases.Select(p => p.name.StartsWith("Ligne") ? "Ligne " + p.name.Substring(6) : p.name).Distinct())
                    F.Bought[n] = (F.Bought.TryGetValue(n, out var k) ? k : 0) + 1;
            }
            F.EveningNeverPlayed += eveningCards.Count(u => !played.Contains(u));
            F.MinMoneySum += Math.Max(0, minMoney);
            foreach (var kv in s.Outcomes)
            {
                var cas = s.Era.cas.FirstOrDefault(c => c.cle == kv.Key);
                if (cas == null) continue;
                int hops = Hops(s, cas.ville);
                if (!F.ByHops.TryGetValue(hops, out var a)) F.ByHops[hops] = a = new int[2];
                a[0]++;
                if (kv.Value == Issue.ATemps) a[1]++;
            }
        }

        void Day(GameState s, Stats st)
        {
            int week = Math.Min(3, s.WeekOf(s.Turn));
            minMoney = Math.Min(minMoney, s.Money);
            F.Days++;
            if (s.ChosenHand)
            {
                // le matin : les cartes tirées au hasard (Suie), puis le robot compose sa main après avoir lu les bordereaux
                F.ChosenDays++;
                F.RandomCards += s.AtRandom.Count; F.WeekRandom[week] += s.AtRandom.Count;
                F.AwayCards += s.Deck.Count(c => s.IsAway(c));
                if (!s.Composing && noChoice == 0) noChoice = s.Turn;
                DayFlow.AutoCompose(s, CleanHand);
            }
            int suie = s.ChosenHand ? s.AtRandom.Count : s.Hand.Count(c => c.Kind == CardKind.Suie);
            F.HandSlots += s.Hand.Count; F.SuieInHand += suie; if (suie > 0) F.DaysWithSuie++;
            F.WeekSuie[week] += suie; F.WeekSlots[week] += s.Hand.Count;
            F.DeckCards += s.Deck.Count; F.SuieInDeck += s.SuieCount;
            usedFor.Clear();

            var people = s.Waiting.Where(t => !t.OnBench).Concat(s.Transfers.Where(t => t.Ready <= s.Day))
                .OrderByDescending(t => t.Cas.billet + t.Prime).ToList();
            F.Wants += people.Count; F.WeekWants[week] += people.Count;
            bool anyUseful = people.Any(t => s.FreeHand.Any(c => c.Kind == CardKind.Transport && (RouteBuilder.OfferFor(s, c, t)?.Ok ?? false)));
            if (people.Count > 0 && !anyUseful) F.DaysNothingToDo++;

            var onTime = new HashSet<Traveler>();
            foreach (var t in people) if (Serve(s, t, false)) onTime.Add(t);
            if (Mulligan > 0 && people.Any(t => !onTime.Contains(t)))
            {
                var toss = Mulligan == 1 ? s.Hand.FirstOrDefault(c => c.Kind == CardKind.Suie) : null;
                toss = toss ?? s.FreeHand.Where(c => c.Kind == CardKind.Transport && !usedFor.ContainsKey(c)).OrderBy(c => c.Seats * c.Speed).FirstOrDefault();
                if (toss != null)
                {
                    s.Hand.Remove(toss); s.Discard.Add(toss); s.DrawOne(); F.Mulligans++;
                    foreach (var t in people.Where(t => !onTime.Contains(t)).ToList()) if (Serve(s, t, false)) { onTime.Add(t); F.MulliganHelped++; }
                }
            }
            F.ServedOnTime += onTime.Count;

            // ceux qui n'ont pas pu partir à l'heure aujourd'hui : pourquoi
            int blockedToday = 0;
            foreach (var t in people.Where(t => !onTime.Contains(t)))
            {
                blockedToday++;
                F.Blocked++; F.WeekBlocked[week]++;
                int next = s.NextOpenDay(s.Day);
                if (next > 0 && t.Delai >= next) F.BlockedCanWait++; else F.BlockedForGood++;
                Diagnose(s, t, suie > 0);
            }
            if (blockedToday > 0) F.DaysBlocked++;
            if (suie > 0) { F.DaysWithSuieCount++; if (blockedToday > 0) F.DaysBlockedWithSuie++; }

            // en retard plutôt que pas du tout, pour ceux qui n'ont plus de lendemain
            foreach (var t in people.Where(t => s.Waiting.Contains(t) || s.Transfers.Contains(t)))
                if (s.LastTurn || t.Delai < s.NextOpenDay(s.Day)) Serve(s, t, true);

            foreach (var r in s.Routes.Where(x => x.Pax.Count > 0))
            {
                F.Routes++;
                if (r.Legs.Count > 1) F.MultiLeg++;
                if (r.Legs.Select(l => l.Card).Distinct().Count() > 1) F.MultiCard++;
                if (r.Start != "bru") F.FromTransfer++;
                foreach (var l in r.Legs) played.Add(l.Card.Uid);
                for (int i = 0; i < r.Legs.Count; i++) { F.SeatsOffered += r.Legs[i].Card.Seats; F.SeatsUsed += RouteBuilder.Seats(r, i); }
            }
            if (s.ChosenHand)
            {
                var used = new HashSet<Card>(s.Routes.Where(x => x.Pax.Count > 0).SelectMany(x => x.Legs).Select(l => l.Card));
                var chosen = s.Hand.Concat(used).Distinct().Where(c => !s.AtRandom.Contains(c)).ToList();
                F.ChosenCards += chosen.Count;
                F.ChosenUnused += chosen.Count(c => !used.Contains(c) && !(c.Kind == CardKind.Action && !s.Hand.Contains(c)));
                F.RandomUsed += s.AtRandom.Count(c => used.Contains(c) || (c.Kind == CardKind.Action && !s.Hand.Contains(c)));
            }
            Count(s, st);
            DayFlow.Evening(s);
        }

        // Le joueur attentif (« le voyageur d'abord ») : un trajet posé, sinon le ticket de la main le moins cher qui l'emmène,
        // sinon deux tickets à la suite.
        bool Serve(GameState s, Traveler t, bool late)
        {
            var r = s.Routes.Select(x => (x, k: RouteBuilder.CheckPax(s, t, x)))
                .Where(p => p.k.Ok && !p.k.WrongCity && (late || p.k.OnTime)).Select(p => p.x).FirstOrDefault();
            if (r != null) { RouteBuilder.Board(s, t, r); return true; }
            var offers = s.FreeHand.Where(c => c.Kind == CardKind.Transport).Select(c => (c, o: RouteBuilder.OfferFor(s, c, t)))
                .Where(p => p.o != null && p.o.Ok && !p.o.Partial && (late || p.o.OnTime)).ToList();
            if (offers.Count > 0)
            {
                var best = offers.OrderBy(p => p.o.OnTime ? 0 : 1).ThenBy(p => p.c.Cost).ThenBy(p => p.o.Arrival).ThenByDescending(p => p.o.Spare).First();
                if (!best.o.OnTime && t.Cas.billet - best.c.Cost <= 0) return false;
                if (!RouteBuilder.PlaceFor(s, best.c, t).Ok) return false;
                usedFor[best.c] = t;
                return true;
            }
            return Chain && !late && TryChain(s, t);
        }

        // Deux tickets à la suite : le premier jusqu'à une ville d'étape, le second de là jusqu'à sa ville.
        bool TryChain(GameState s, Traveler t)
        {
            string here = t.At ?? "bru";
            var hand = s.FreeHand.Where(c => c.Kind == CardKind.Transport).ToList();
            foreach (var a in hand.OrderBy(c => c.Cost))
                foreach (var f in RouteBuilder.CityFits(s, a).Where(f => f.Ok && f.Route == null && !f.Prepend && f.From == here && f.To != t.Ville && !f.Locked).ToList())
                {
                    int routesBefore = s.Routes.Count;
                    if (!RouteBuilder.PlaceFit(s, a, f).Ok) continue;
                    var ra = s.Routes.FirstOrDefault(x => x.Legs.Any(l => l.Card == a));
                    foreach (var b in hand.Where(c => c != a))
                    {
                        var o = RouteBuilder.OfferFor(s, b, t);
                        if (o == null || !o.Ok || !o.OnTime || o.Fit.Route != ra) continue;
                        if (RouteBuilder.PlaceFor(s, b, t).Ok && s.Routes.Any(x => x.Pax.Contains(t)))
                        {
                            F.Chains++; usedFor[a] = t; usedFor[b] = t;
                            return true;
                        }
                    }
                    // on retire le premier ticket
                    if (ra != null)
                    {
                        int idx = ra.Legs.FindIndex(l => l.Card == a);
                        if (idx >= 0) RouteBuilder.Cut(s, ra, idx);
                    }
                }
            return false;
        }

        static Card Clone(GameState s, Card c, int dSeats = 0, int dSpeed = 0, bool free = false)
        {
            var t = c.T;
            var n = new TransportData { cle = t.cle, nom = t.nom, type = t.type, vitesse = t.vitesse + dSpeed, places = t.places + dSeats,
                cout = free ? 0 : t.cout, fumee = t.fumee, rarete = t.rarete, comptoir = t.comptoir };
            var k = new Card { Uid = -1, Kind = CardKind.Transport, T = n };
            if (!free) k.Mods.AddRange(c.Mods); else k.Mods.AddRange(c.Mods.Where(m => m != Mod.Cout));
            return k;
        }

        static bool Works(GameState s, Card c, Traveler t) { var o = RouteBuilder.OfferFor(s, c, t); return o != null && o.Ok && o.OnTime; }

        void Diagnose(GameState s, Traveler t, bool suieInHand)
        {
            var hand = s.FreeHand.Where(c => c.Kind == CardKind.Transport).ToList();
            var elsewhere = (s.ChosenHand ? s.Available : s.Draw.Concat(s.Discard)).Where(c => c.Kind == CardKind.Transport).ToList();
            if (elsewhere.Any(c => Works(s, c, t))) { F.ByDraw++; if (suieInHand) F.ByDrawWithSuie++; }
            else if (!hand.Concat(usedFor.Keys).Any(c => Works(s, Clone(s, c), t))) F.NoCardAnywhere++;
            if (!hand.Any(c => Reaches(s, c.T.type, t))) F.NoTerrain++;
            if (hand.Any(c => Works(s, Clone(s, c, dSeats: t.Places), t))) F.WishPlaces++;
            if (hand.Any(c => Works(s, Clone(s, c, dSpeed: 1), t))) F.WishSpeed++;
            if (hand.Any(c => c.Cost > 0 && s.FreeMoney < c.Cost) && hand.Any(c => Works(s, Clone(s, c, free: true), t))) { F.WishCheaper++; F.MoneyShort++; }
            // un ticket posé aujourd'hui pour un autre l'aurait emmené
            var rival = usedFor.FirstOrDefault(kv => kv.Value != t && Works(s, Clone(s, kv.Key), t));
            if (rival.Key != null)
            {
                F.Conflicts++;
                int next = s.NextOpenDay(s.Day);
                if (next > 0 && rival.Value.Delai >= next + 1) F.Regrets++;   // l'autre pouvait partir demain, encore à l'heure
            }
        }

        static bool Reaches(GameState s, string type, Traveler t)
        {
            string here = t.At ?? "bru";
            var seen = new HashSet<string> { here };
            var todo = new Queue<string>(); todo.Enqueue(here);
            while (todo.Count > 0)
            {
                var c = todo.Dequeue();
                foreach (var e in s.Era.troncons.Where(e => e.type == type && s.EdgeOpen(e) && e.Touche(c)))
                {
                    var o = e.Autre(c);
                    if (seen.Add(o)) todo.Enqueue(o);
                }
            }
            return seen.Contains(t.Ville);
        }

        // Le nombre de tronçons (tous terrains) entre Bruxelles et la ville.
        static int Hops(GameState s, string city)
        {
            var d = new Dictionary<string, int> { ["bru"] = 0 };
            var todo = new Queue<string>(); todo.Enqueue("bru");
            while (todo.Count > 0)
            {
                var c = todo.Dequeue();
                foreach (var e in s.Era.troncons.Where(e => e.Touche(c)))
                {
                    var o = e.Autre(c);
                    if (!d.ContainsKey(o)) { d[o] = d[c] + 1; todo.Enqueue(o); }
                }
            }
            return d.TryGetValue(city, out var r) ? r : 9;
        }
    }
}

namespace BureauCarbone.Sim
{
    public static class Ressentis
    {
        const int N = 150;

        static void NoPrimes(EpoqueData e) { foreach (var c in e.cas) c.prime = 0; }

        static void Go(string name, Action<EpoqueData, GameData> tweak, Action<Ressenti> setup = null)
        {
            var f = new Feel();
            var st = Program.Run(tweak, N, seed => { var r = new Ressenti { F = f }; setup?.Invoke(r); return r; });
            f.Print(name);
            Console.WriteLine("  " + st.Line("résultat"));
            Console.WriteLine("  caisse par partie : " + string.Join(", ", st.Ledger.OrderBy(k => k.Key).Select(k => k.Key + " " + (k.Value / (double)st.Games).ToString("+0;-0"))));
            Console.WriteLine();
        }

        public static void Run(string set)
        {
            switch (set)
            {
                case "ressenti":
                    Go("tel quel (avec primes)", null);
                    Go("tel quel, sans primes", (e, d) => NoPrimes(e));
                    Go("tel quel, sans primes, sans billet du soir", (e, d) => NoPrimes(e), r => r.TakeEvening = false);
                    Go("tel quel, sans primes, sans enchaîner deux tickets", (e, d) => NoPrimes(e), r => r.Chain = false);
                    break;
                case "ressenti2":
                    Go("P6, sans primes", (e, d) => { Proposals.P6(e, d); NoPrimes(e); });
                    Go("P6, sans primes, sans Suie (pour mesurer la Suie)", (e, d) => { Proposals.P6(e, d); NoPrimes(e); d.parametres.suieParFumee = 0; });
                    Go("P6, sans primes, main de 6", (e, d) => { Proposals.P6(e, d); NoPrimes(e); e.main = 6; });
                    Go("P6, sans primes, personne n'est refusé le soir", (e, d) => { Proposals.P6(e, d); NoPrimes(e); e.comptoirEntier = false; });
                    break;
                case "ressenti4":
                    Go("P6, sans primes, billet du soir qui ne fume pas", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => r.CleanEvening = true);
                    Go("P6, sans primes, défausser-repiocher 1 carte par jour (Suie comprise)", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => r.Mulligan = 1);
                    Go("P6, sans primes, défausser-repiocher 1 carte par jour (pas une Suie)", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => r.Mulligan = 2);
                    Go("P6, sans primes, main de 6 + défausser-repiocher (pas une Suie) + billet propre", (e, d) => { Proposals.P6(e, d); NoPrimes(e); e.main = 6; }, r => { r.Mulligan = 2; r.CleanEvening = true; });
                    break;
                case "main":
                    // 28 nov. : « choisir sa main » (bloc 4 du prompt), comparé à l'ancienne pioche
                    Go("valeurs actuelles, ancienne pioche", (e, d) => e.mainChoisie = false);
                    Go("valeurs actuelles, main choisie", null);
                    Go("P6, ancienne pioche", (e, d) => { Proposals.P6(e, d); e.mainChoisie = false; });
                    Go("P6, main choisie", (e, d) => Proposals.P6(e, d));
                    break;
                case "ressenti5":
                    // 28 nov. : les mesures du ressenti refaites avec la main choisie, sans primes
                    Go("valeurs actuelles, sans primes, joueur pressé", (e, d) => NoPrimes(e));
                    Go("valeurs actuelles, sans primes, joueur soigneux", (e, d) => NoPrimes(e), r => { r.CleanHand = true; r.CleanEvening = true; });
                    Go("P6, sans primes, joueur pressé", (e, d) => { Proposals.P6(e, d); NoPrimes(e); });
                    Go("P6, sans primes, joueur soigneux", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => { r.CleanHand = true; r.CleanEvening = true; });
                    Go("P6, sans primes, soigneux, personne n'est refusé le soir", (e, d) => { Proposals.P6(e, d); NoPrimes(e); e.comptoirEntier = false; }, r => { r.CleanHand = true; r.CleanEvening = true; });
                    ReglageMain.SuieParHasard = 2;
                    Go("P6, sans primes, soigneux, 1 carte au hasard pour 2 Suie", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => { r.CleanHand = true; r.CleanEvening = true; });
                    Go("P6, sans primes, pressé, 1 carte au hasard pour 2 Suie", (e, d) => { Proposals.P6(e, d); NoPrimes(e); });
                    ReglageMain.SuieParHasard = 1;
                    break;
                case "troncon":
                    // 28 nov. (soir) : un ticket par tronçon (le JSON est déjà en P6 ; sans primes), comparé à l'ancienne règle
                    Go("P6 en jeu, sans primes, pressé, un ticket fait plusieurs tronçons (avant)", (e, d) => { NoPrimes(e); e.unTronconParTicket = false; });
                    Go("P6 en jeu, sans primes, pressé, un ticket par tronçon", (e, d) => NoPrimes(e));
                    Go("P6 en jeu, sans primes, soigneux, un ticket fait plusieurs tronçons (avant)", (e, d) => { NoPrimes(e); e.unTronconParTicket = false; }, r => { r.CleanHand = true; r.CleanEvening = true; });
                    Go("P6 en jeu, sans primes, soigneux, un ticket par tronçon", (e, d) => NoPrimes(e), r => { r.CleanHand = true; r.CleanEvening = true; });
                    break;
                case "argent":
                    // 28 nov. (soir) : le lundi, le vendredi et l'argent, avec le deck modeste (le JSON tel quel)
                    Go("sans achats, joueur pressé", null);
                    Go("joueur pressé, achète (tentations, Caisse en fer)", null, r => r.Shop = 1);
                    Go("joueur soigneux, achète (contre la Suie, ramoneur)", null, r => { r.Shop = 2; r.CleanHand = true; r.CleanEvening = true; });
                    Go("joueur soigneux, achète, avec les primes (comparaison)", (e, d) => e.sansPrimes = false, r => { r.Shop = 2; r.CleanHand = true; r.CleanEvening = true; });
                    break;
                case "main2":
                    Go("valeurs actuelles, main choisie, joueur soigneux (tickets et billet du soir propres)", null, r => { r.CleanHand = true; r.CleanEvening = true; });
                    Go("P6, main choisie, joueur soigneux", (e, d) => Proposals.P6(e, d), r => { r.CleanHand = true; r.CleanEvening = true; });
                    ReglageMain.SuieParHasard = 2;
                    Go("P6, main choisie, joueur soigneux, 1 carte au hasard pour 2 Suie", (e, d) => Proposals.P6(e, d), r => { r.CleanHand = true; r.CleanEvening = true; });
                    ReglageMain.SuieParHasard = 1;
                    break;
                case "ressenti3":
                    Go("P6, sans primes, l'argent retire une Suie le jeudi (5 F)", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => r.BuyClean = true);
                    Go("P6, sans primes, sans billet du soir", (e, d) => { Proposals.P6(e, d); NoPrimes(e); }, r => r.TakeEvening = false);
                    break;
            }
        }
    }
}
