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
        // Une époque à mondes (1960) est d'abord taillée pour le monde demandé (pollution, etranger, sinon ; A, B, C ; ou son nom).
        public static GameState NewGame(GameData data, string eraId, string deckName, IDictionary<string, string> variants, int seed = 0, string world = null, string origin = null)
        {
            var era = data.Epoque(eraId) ?? throw new ArgumentException("Époque inconnue : " + eraId);
            if (era.mondes.Count > 0) era = ForWorld(era, world, origin);
            var deck = era.Deck(deckName) ?? throw new ArgumentException("Aucun deck pour " + eraId);
            var s = new GameState
            {
                Data = data, Era = era, P = data.parametres ?? new Parametres(), DeckName = deck.nom,
                Rng = seed != 0 ? new Random(seed) : new Random()
            };
            if (variants != null) foreach (var kv in variants) s.Variants[kv.Key] = kv.Value;
            foreach (var k in deck.cartes) { var c = MakeCard(s, Resolve(s, k)); if (c != null) s.Deck.Add(c); }
            Start(s);
            return s;
        }

        // Le premier matin : pioche mélangée, calendrier, lignes du premier lundi, argent de départ.
        static void Start(GameState s)
        {
            // main choisie (28 nov.) : pas de pioche, tout le deck reste disponible
            if (!s.ChosenHand) { s.Draw.AddRange(s.Deck); s.Shuffle(s.Draw); }
            s.OpenDays.AddRange(s.Era.JoursOuverts(s.P.journees));
            if (s.OpenDays.Count == 0) s.OpenDays.Add(1);
            s.Day = s.OpenDays[0];
            if (HasCalendar(s)) OpenLines(s, 1);
            // 2020, ES : le lundi de la semaine 1, une navette lunaire est posée en haut de la pioche (en plus du deck)
            var top = s.Era.MondeJoue?.carteDessus;
            if (!string.IsNullOrEmpty(top))
            {
                var c = MakeCard(s, top);
                if (c != null) { s.Deck.Add(c); if (!s.ChosenHand) s.Draw.Add(c); } // on pioche par la fin : c'est la première carte tirée
            }
            s.Money = s.Era.argentDepart >= 0 ? s.Era.argentDepart : s.P.argentDepart;
            // 29 nov. (Sophie) : pas d'achats le premier lundi ; la partie commence au premier matin, les achats au lundi de la semaine 2
            Morning(s);
        }

        // ---------------------------------------------------------------- les mondes de 1960 (26 nov.)

        // L'époque telle que la voit un monde : ses cartes seulement, la carte de base plus ses tronçons (tram, lignes du lundi), sans
        // les tronçons qu'aucune de ses cartes ne peut prendre (pas de mer en Enracinement…), ses dossiers et son deck. Une copie.
        // 2020 : aussi l'origine (A, B, C) — ses dossiers d'origine (OA, OB, OC) et ses phrases de mémoire ; sans origine donnée
        // (partie commencée en 2020), la première possible du monde.
        public static EpoqueData ForWorld(EpoqueData era, string world, string origin = null)
        {
            var e = UnityEngine.JsonUtility.FromJson<EpoqueData>(UnityEngine.JsonUtility.ToJson(era));
            var m = (string.IsNullOrEmpty(world) ? null : e.Monde(world)) ?? e.mondes[0];
            e.monde = m.cle;
            if (!string.IsNullOrEmpty(m.origines))
            {
                var possible = m.origines.Split('|');
                e.origine = !string.IsNullOrEmpty(origin) && possible.Contains(origin) ? origin : possible[0];
            }
            // 30 nov. : un monde à réseau propre remplace les villes et les tronçons de l'époque ; sinon ils s'ajoutent
            if (m.reseauPropre && m.villes.Count > 0) e.villes = new List<VilleData>(m.villes); else e.villes.AddRange(m.villes);
            e.transports = e.transports.Where(t => m.cartes.Contains(t.cle)).ToList();
            foreach (var own in m.transportsPropres)
            {
                int i = e.transports.FindIndex(t => t.cle == own.cle);
                if (i >= 0) e.transports[i] = own;
            }
            if (m.reseauPropre && m.troncons.Count > 0) e.troncons = new List<TronconData>(m.troncons); else e.troncons.AddRange(m.troncons);
            var types = new HashSet<string>(e.transports.Select(t => t.type));
            e.troncons = e.troncons.Where(t => types.Contains(t.type)).ToList();
            e.cas = m.cas.Where(c => string.IsNullOrEmpty(c.origine) || c.origine.Split('|').Contains(e.origine)).ToList();
            foreach (var c in e.cas)
            {
                var o = c.parOrigine?.Find(x => x.origine == e.origine);
                if (o != null && !string.IsNullOrEmpty(o.texte)) c.contexte = string.IsNullOrEmpty(c.contexte) ? o.texte : c.contexte + " " + o.texte;
            }
            if (m.deck != null && m.deck.cartes.Count > 0) e.decks = new List<DeckData> { m.deck };
            if (!string.IsNullOrEmpty(m.intro)) e.intro = m.intro;
            if (m.arcs != null && m.arcs.Count > 0) e.arcs = new List<ArcData>(m.arcs);
            return e;
        }

        // Le passage à l'époque suivante (fin de 1840 → 1960) : le monde choisi par la cascade, le deck transformé carte par carte
        // (améliorations, Suie, Primes et actions passent telles quelles), les lignes ouvertes, le sort des familles.
        // L’argent passe (29 nov., Sophie) : la caisse de la fin de l’époque s’ajoute à l’argent de départ de la suivante.
        // 1960 → 2020 : le monde est celui du futur décidé à la fin de 1960, l'origine est le monde de 1960 (A, B, C) ; le deck
        // passe par la table de l'origine (passage_deck_1960_2020).
        public static GameState NextEra(GameData data, GameState prev, int seed = 0)
        {
            int i = data.epoques.FindIndex(x => x.id == prev.Era.id);
            if (i < 0 || i + 1 >= data.epoques.Count) throw new ArgumentException("Pas d’époque après " + prev.Era.id);
            var era = data.epoques[i + 1];
            string world, origin = null;
            var pm = prev.Monde;
            if (pm != null)
            {
                var future = prev.World ?? (prev.Future ?? Futures.Decide(prev))?.Nom;
                world = pm.futurs.Find(f => f.nom == future)?.vers ?? future;
                origin = pm.id;
            }
            else world = prev.World ?? ChooseWorld(prev);
            if (era.mondes.Count > 0) era = ForWorld(era, world, origin);
            var s = new GameState
            {
                Data = data, Era = era, P = data.parametres ?? new Parametres(), DeckName = "Le deck de " + prev.Era.id,
                Rng = seed != 0 ? new Random(seed) : new Random()
            };
            foreach (var f in prev.Fates) s.Variants[f.Key] = f.Value.Ok ? "ok" : "ko";
            // les archives : ce qui a été enregistré dans les époques jouées (jamais ce qui n'a pas eu lieu)
            foreach (var h in prev.History) s.History[h.Key] = h.Value;
            foreach (var o in prev.Outcomes) s.History[prev.Era.id + ":" + (prev.Era.cas.Find(c => c.cle == o.Key)?.id ?? o.Key)] = o.Value;
            foreach (var a in prev.ArcStates) s.History[prev.Era.id + ":arc:" + a.Key] = a.Value;
            // la Suie de fin de chaque époque jouée (pour les vitrines de l'écran de fin du jeu), avant qu'elle ne s'efface
            foreach (var kv in prev.SuieFin) s.SuieFin[kv.Key] = kv.Value;
            s.SuieFin[prev.Era.id] = prev.SuieCount;
            // les lignes ouvertes restent sur la carte
            foreach (var e in prev.Era.troncons.Where(x => !era.lignesRepartent && (x.amelioration > 0 || x.lundi > 0 || x.lundiAchat > 0) && prev.EdgeOpen(x)))
            {
                var same = era.Troncon(e.cle);
                if (same != null) { s.Upgrades.Add(e.cle); continue; }
                if (!era.transports.Any(t => t.type == e.type)) continue;
                era.troncons.Add(new TronconData { cle = e.cle, a = e.a, b = e.b, type = e.type, longueur = e.longueur, decalage = e.decalage });
            }
            var m = era.MondeJoue;
            foreach (var c in prev.Deck)
            {
                Card n = null;
                switch (c.Kind)
                {
                    case CardKind.Transport:
                    {
                        var key = m?.Vers(c.T.cle, origin) ?? c.T.cle;
                        var t = era.transports.Find(x => x.cle == key);
                        if (t == null) { s.Passage.Add((c, null)); continue; } // pas de correspondance dans ce monde
                        n = s.MakeTransport(t);
                        // 28 nov. (soir) : l'amélioration suit son ticket ; « moins de fumée » sur un transport qui ne fume pas disparaît
                        n.Mods.AddRange(c.Mods.Where(md => md != Mod.Fumee || t.fumee > 0));
                        break;
                    }
                    case CardKind.Action: n = s.MakeAction(era.actions.Find(a => a.cle == c.A.cle) ?? c.A); break;
                    case CardKind.Suie: s.Passage.Add((c, null)); continue;   // 30 nov. (Sophie) : la Suie repart à 0 au début de chaque époque
                    case CardKind.Prime: n = s.MakePrime(c.From); break;
                }
                s.Deck.Add(n);
                s.Passage.Add((c, n));   // 30 nov. (soir) : pour l'écran du passage (affichage seulement)
            }
            Start(s);
            // 29 nov. (Sophie : « il faut bien garder son argent d'une époque sur l'autre ») : la caisse passe à l'époque suivante,
            // en plus de son argent de départ (0 aujourd'hui)
            s.Money += Math.Max(0, prev.Money);
            return s;
        }

        // ---------------------------------------------------------------- les lignes du lundi (26 nov.)

        // Le lundi de la semaine « week » : ses lignes s'ouvrent, gratuites, pour la suite de la partie.
        public static void OpenLines(GameState s, int week)
        {
            var opened = s.Era.troncons.Where(e => e.lundi == week && !s.Upgrades.Contains(e.cle)).ToList();
            if (opened.Count == 0) return;
            foreach (var e in opened) { s.Upgrades.Add(e.cle); s.NewLines.Add(e.cle); }
            s.Night.Add("Lundi : nouvelle ligne " + LinesName(s, opened) + ".");
        }

        // « Bruxelles–Lille et Lille–Paris (rail) »
        public static string LinesName(GameState s, List<TronconData> lines)
        {
            if (lines.Count == 0) return "";
            string Name(TronconData e) => s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b);
            var parts = lines.GroupBy(e => e.type).Select(g =>
            {
                var n = g.Select(Name).ToList();
                return (n.Count == 1 ? n[0] : string.Join(", ", n.Take(n.Count - 1)) + " et " + n[n.Count - 1]) + " (" + TypeNames.Nom(g.Key) + ")";
            });
            return string.Join(" ; ", parts);
        }

        // Les cartes possibles pour une clé de deck : la clé elle-même, ou celles d'un tirage ("?rare", "?commune", "?action", "?a|b").
        public static List<string> Candidates(EpoqueData era, string k)
        {
            if (!DeckData.Hasard(k)) return new List<string> { k };
            var spec = k.Substring(1);
            if (spec == "action") return era.actions.Select(a => a.cle).ToList();
            if (spec == "rare" || spec == "commune" || spec == "peu commune")
                return era.transports.Where(t => (string.IsNullOrEmpty(t.rarete) ? "commune" : t.rarete) == spec).Select(t => t.cle).ToList();
            return spec.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        static string Resolve(GameState s, string k)
        {
            var c = Candidates(s.Era, k);
            return c.Count == 0 ? null : c[s.Rng.Next(c.Count)];
        }

        // Pour l'accueil : « Cavalier », ou « 1 rare au hasard » pour un tirage.
        public static string DeckEntryName(EpoqueData era, string k)
        {
            if (!DeckData.Hasard(k)) return CardName(era, k) ?? k;
            var spec = k.Substring(1);
            if (spec == "action") return "une action au hasard";
            if (spec == "rare" || spec == "commune" || spec == "peu commune") return "une " + spec + " au hasard";
            return string.Join(" ou ", Candidates(era, k).Select(x => CardName(era, x) ?? x));
        }

        // Le matin : +6 F, on pioche 4 cartes, les voyageurs du jour arrivent.
        public static void Morning(GameState s)
        {
            s.Phase = Phase.Day;
            s.Cash(Caisse.Matin, s.MorningMoney);
            if (s.HasObject(Objet.CaisseFer)) s.Cash(Caisse.Matin, 2);   // 28 nov. (soir) : la caisse en fer
            s.ExpressNext = false;
            s.CalmTonight = false;
            s.BenchBonus = 0;
            WaitingRoom.Wake(s);
            if (s.ChosenHand) { DealAtRandom(s); WaitingRoom.Morning(s); return; }
            // on pioche jusqu'à avoir une main pleine (refonte de 1840 : 5 cartes) ; la carte gardée hier compte, pas les tickets
            // restés sur la carte
            for (int guard = 0; s.FreeHand.Count() < s.HandSize && guard < 50; guard++)
                if (s.DrawOne() == null) break;
            // les trajets restés sur la carte (refonte de 1840) partiront ce soir s'ils ont un passager
            foreach (var r in s.Routes) { r.StartDay = Math.Max(r.StartDay, RouteBuilder.StartDay(s, r.Start)); RouteBuilder.Recompute(r); }
            WaitingRoom.Morning(s);
        }

        // ---------------------------------------------------------------- choisir sa main (28 nov., 1840)

        // Le matin : la main est vide (le soir, tout est revenu au deck) ; une carte au hasard par Suie, parmi les cartes
        // disponibles ; puis, guichet fermé, le joueur choisit les autres (TakeInHand, PutBack) et ouvre le guichet (OpenCounter).
        static void DealAtRandom(GameState s)
        {
            s.Hand.Clear();
            s.AtRandom.Clear();
            foreach (var c in s.Away.Where(kv => kv.Value <= s.Day).Select(kv => kv.Key).ToList()) s.Away.Remove(c);
            var pool = s.Available.ToList();
            s.Shuffle(pool);
            int n = Math.Min(s.RandomCount, pool.Count);
            for (int i = 0; i < n; i++) { s.AddToHand(pool[i]); s.AtRandom.Add(pool[i]); }
            s.Composing = s.Hand.Count < s.HandTarget;
        }

        // Prendre une carte disponible dans sa main (le matin, guichet fermé).
        public static Result TakeInHand(GameState s, Card c)
        {
            if (!s.Composing || c == null || !s.Available.Contains(c)) return Result.No(null);
            if (s.Hand.Count >= s.HandSize) return Result.No("Ta main est complète : repose un ticket pour en prendre un autre.");
            // 30 nov. : on paie les tickets à l'ouverture du guichet : pas plus de tickets que la caisse ne peut payer
            if (ReglageMain.PaiementLeMatin && c.Kind == CardKind.Transport && s.Money < s.HandCost + c.Cost)
                return Result.No("Pas assez d’argent pour " + c.Name + " (" + c.Cost + " F) : la caisse paie les tickets à l’ouverture du guichet.");
            s.AddToHand(c);
            return Result.Yes(null);
        }

        // Reposer une carte choisie (pas une carte tirée au hasard).
        public static Result PutBack(GameState s, Card c)
        {
            if (!s.Composing || c == null || !s.Hand.Contains(c)) return Result.No(null);
            if (s.AtRandom.Contains(c)) return Result.No("Une carte tirée au hasard (Suie) reste dans la main.");
            s.Hand.Remove(c);
            return Result.Yes(null);
        }

        // Ouvrir le guichet : la journée commence. 29 nov. (soir, Sophie) : on peut ouvrir avec moins de tickets que la main pleine,
        // pourvu qu'il y en ait au moins un (avant : seulement avec une main complète).
        public static Result OpenCounter(GameState s)
        {
            if (!s.Composing) return Result.No(null);
            if (s.Hand.Count == 0) return Result.No("Choisis au moins un ticket.");
            if (ReglageMain.PaiementLeMatin)
            {
                // 30 nov. : les frais de tous les tickets de la main, payés maintenant (les tickets imposés par la Suie aussi ; s'ils
                // coûtent plus que la caisse, elle se vide sans passer sous 0)
                int cost = s.HandCost;
                if (cost > s.Money && s.Hand.Any(c => c.Kind == CardKind.Transport && !s.AtRandom.Contains(c)))
                    return Result.No("Pas assez d’argent : ces tickets coûtent " + cost + " F. Repose-en un.");
                int left = Math.Max(0, s.Money), paid = 0;
                foreach (var c in s.Hand.Where(c => c.Kind == CardKind.Transport && !c.Prepaid))
                {
                    int p = Math.Min(c.Cost, left);
                    c.Paid = p; c.PaidToday = true; left -= p; paid += p;
                }
                s.Cash(Caisse.Frais, -paid);
            }
            s.Composing = false;
            return Result.Yes(null);
        }

        // Pour les robots (tests, simulateur) : composer la main après avoir lu les bordereaux. Pour chaque voyageur, du plus
        // pressé au moins pressé, le ticket disponible qui le fait arriver à l'heure (le plus tôt, puis le plus petit) ; les
        // places qui restent : les tickets les plus rapides, puis les plus grands. Puis le guichet s'ouvre.
        public static void AutoCompose(GameState s, bool clean = false)
        {
            if (!s.Composing) return;
            FillHand(s, clean);
            OpenCounter(s);
        }

        // Remplir la main comme AutoCompose, sans ouvrir le guichet (tests de l'interface). clean : un joueur soigneux, qui prend
        // le ticket à l'heure qui fume le moins (puis le plus tôt arrivé), et complète avec les plus propres.
        public static void FillHand(GameState s, bool clean = false)
        {
            if (!s.Composing) return;
            foreach (var t in s.Waiting.OrderBy(x => x.Delai).ToList())
            {
                if (s.Hand.Count >= s.HandTarget) break;
                if (s.Hand.Any(c => c.Kind == CardKind.Transport && (RouteBuilder.OfferFor(s, c, t)?.OnTime ?? false))) continue;
                var best = s.Available.Where(c => c.Kind == CardKind.Transport)
                    .Select(c => (c, o: RouteBuilder.OfferFor(s, c, t))).Where(x => x.o != null && x.o.Ok && x.o.OnTime)
                    .OrderBy(x => clean ? x.c.Smoke : 0).ThenBy(x => x.o.Arrival).ThenBy(x => x.o.Spare).Select(x => x.c).FirstOrDefault();
                if (best != null) TakeInHand(s, best);
            }
            foreach (var c in s.Available.OrderBy(c => clean ? c.Smoke : 0).ThenByDescending(c => c.Kind == CardKind.Transport ? c.Speed : 0)
                         .ThenByDescending(c => c.Kind == CardKind.Transport ? c.Seats : 0).ToList())
            {
                if (s.Hand.Count >= s.HandTarget) break;
                TakeInHand(s, c);
            }
        }

        // Le jour où un ticket posé sur ce trajet redevient disponible : le matin qui suit l'arrivée de son véhicule au bout de
        // ses tronçons (proposé le 28 nov., accepté par Sophie).
        // Le matin où le ticket revient : le lendemain de l'arrivée de son véhicule ; 30 nov. (Sophie : « les transports ne reviennent
        // qu'à la fin de la semaine ») : pas avant le premier matin de la semaine suivante (ReglageMain.RetourFinSemaine).
        static int BackDayOf(GameState s, Route r, Card c)
        {
            int back = Math.Max(r.StartDay, r.Legs.Where(l => l.Card == c).Select(l => l.Dep + l.Days - 1).DefaultIfEmpty(r.StartDay).Max()) + 1;
            if (!ReglageMain.RetourFinSemaine) return back;
            int t = s.OpenDays.IndexOf(r.StartDay) + 1;
            if (t <= 0) return back;
            int w = s.WeekOf(t);
            for (int j = t; j < s.OpenDays.Count; j++) if (s.WeekOf(j + 1) > w) return Math.Max(back, s.OpenDays[j]);
            return back;   // la dernière semaine : l'époque finit avant
        }

        // Le trombone (refonte de 1840) : garder une carte de la main pour le lendemain. Un nouveau clic l'enlève ; au-delà du
        // nombre permis, le trombone passe sur la nouvelle carte. Main choisie : plus de trombone.
        public static Result Keep(GameState s, Card c)
        {
            if (s.ChosenHand || s.Era.cartesGardees <= 0 || s.Phase != Phase.Day || c == null || !s.Hand.Contains(c) || s.CardUsed(c)) return Result.No(null);
            if (s.Kept.Remove(c)) return Result.Yes(c.Name + " partira à la défausse ce soir.");
            if (!c.Playable) return Result.No("On ne garde qu’un ticket ou une action.");
            while (s.Kept.Count >= s.Era.cartesGardees) s.Kept.Remove(s.Kept.First());
            s.Kept.Add(c);
            return Result.Yes(c.Name + " reste dans ta main pour demain.");
        }

        // ---------------------------------------------------------------- cartes action

        // Une action qui vise quelqu'un (Porte-voix de 1840) : il faut cliquer la personne après la carte.
        public static bool NeedsTarget(Card c) => c != null && c.Kind == CardKind.Action && c.A.effet == "delay";

        // Ceux qui n'ont pas encore quitté Bruxelles ou leur correspondance : salle d'attente, banc, correspondances, trajets du jour.
        public static bool NotYetGone(GameState s, Traveler t) =>
            t != null && (s.Waiting.Contains(t) || s.Transfers.Contains(t) || s.Routes.Any(r => r.Pax.Contains(t)));

        public static Result PlayAction(GameState s, Card card, Traveler target = null)
        {
            if (s.Phase != Phase.Day || card == null || card.Kind != CardKind.Action || !s.Hand.Contains(card)) return Result.No(null);
            if (s.FreeMoney < card.Cost) return Result.No("Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F).");
            if (s.Peek.Count > 0) return Result.No("Choisis d’abord la carte du Télégraphe.");
            if (Boutique.OnRoute(card)) return Result.No(card.Name + " : clique ensuite le véhicule d’un trajet posé aujourd’hui.");
            if (card.A.effet == "rappel") return Boutique.Recall(s, card);
            string msg;
            switch (card.A.effet)
            {
                case "draw":
                    Spend(s, card);
                    s.DrawOne(); s.DrawOne();
                    return Result.Yes(card.Name + " : tu pioches 2 cartes.");
                case "peek":
                {
                    if (s.Draw.Count + s.Discard.Count == 0) return Result.No("Il n’y a plus de carte à regarder.");
                    Spend(s, card);
                    for (int i = 0; i < 2; i++) { var c = s.TakeTop(); if (c != null) s.Peek.Add(c); }
                    return Result.Yes(card.Name + " : choisis la carte que tu gardes" + (s.Peek.Count > 1 ? " ; l’autre va à la défausse." : "."));
                }
                case "delay":
                    if (!NotYetGone(s, target)) return Result.No(card.Name + " : clique la personne qui peut attendre un jour de plus.");
                    Spend(s, card);
                    target.Delai++;
                    return Result.Yes(card.Name + " : " + target.Who + " peut arriver un jour plus tard, " + s.Era.Deadline(target.Delai) + ".");
                case "clean":
                {
                    var suie = s.Hand.FirstOrDefault(c => c.Kind == CardKind.Suie) ?? s.Deck.FirstOrDefault(c => c.Kind == CardKind.Suie);
                    if (suie == null) return Result.No("Il n’y a aucune Suie à retirer.");
                    Spend(s, card);
                    s.Remove(suie);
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
            s.Cash(Caisse.Actions, -card.Cost);
            s.Hand.Remove(card);
            if (card.A != null && card.A.usageUnique) { s.Remove(card); return; }   // 28 nov. (soir) : usage unique
            if (!s.ChosenHand) s.Discard.Add(card);
        }

        // Télégraphe : la carte gardée va en main, l'autre à la défausse.
        public static Result ChoosePeek(GameState s, Card card)
        {
            if (!s.Peek.Contains(card)) return Result.No(null);
            foreach (var c in s.Peek) if (c != card) s.Discard.Add(c);
            s.Peek.Clear();
            s.AddToHand(card);
            return Result.Yes(card.Name + " rejoint ta main.");
        }

        static void DropPeek(GameState s)
        {
            s.Discard.AddRange(s.Peek);
            s.Peek.Clear();
        }

        // ---------------------------------------------------------------- le soir

        // Fin de la journée : départs, arrivées du jour, salle d'attente (le dernier jour : ceux qui attendent sont refusés), défausse.
        // Sans calendrier (1960, 2020), le comptoir ouvre chaque soir ; avec un calendrier (1840), seulement le jeudi.
        public static void Evening(GameState s)
        {
            if (s.Phase != Phase.Day) return;
            s.Night.Clear();
            Dispatch(s);
            Arrivals(s);
            WaitingRoom.Evening(s);
            DropPeek(s);
            // la main va à la défausse, sauf la carte gardée (trombone) et les tickets des trajets restés sur la carte
            // main choisie (28 nov.) : les cartes non jouées reviennent simplement dans le deck (pas de défausse)
            s.Composing = false;
            var stay = s.LastTurn ? new HashSet<Card>() : new HashSet<Card>(s.Hand.Where(c => s.Kept.Contains(c) || s.CardUsed(c)));
            if (!s.ChosenHand) s.Discard.AddRange(s.Hand.Where(c => !stay.Contains(c)));
            s.Hand.RemoveAll(c => !stay.Contains(c));
            s.Kept.Clear();
            s.Phase = Phase.Evening;
            foreach (var c in s.Deck) { c.DaySeats = 0; c.DaySpeed = 0; }
            // 28 nov. (soir) : le courrier de la veille, les cas du prochain jour ouvert tirés dès ce soir
            s.Tomorrow = null;
            int nextTurn = s.Turn + 1;
            if (s.HasObject(Objet.Courrier) && !s.LastTurn && TirageData.Actif(s.Era)) s.Tomorrow = WaitingRoom.Draw(s, nextTurn);
            s.ShopOpen = false;
            s.Shop.Clear();
            if (!HasCalendar(s) && !s.LastTurn) OpenShop(s);
            // 1840 : chaque soir de jour ouvert, un billet parmi 3 (24 nov.) ; pas encore le soir du dernier jour
            if (HasCalendar(s) && !s.LastTurn) OpenEveningChoice(s);
        }

        // ---------------------------------------------------------------- le billet du soir (24 nov.)

        // 3 transports différents : 2 rares et 1 commune (réglages choixSoir, raresSoir). Pas d'action pour l'instant.
        public static void OpenEveningChoice(GameState s)
        {
            s.EveningPicks.Clear();
            s.EveningPicks.AddRange(DrawPicks(s, s.P.choixSoir, s.P.raresSoir));
        }

        // Le joueur prend un billet (gratuit, il rejoint le deck par la défausse) ou passe (card = null).
        public static Result ChooseEvening(GameState s, Card card)
        {
            if (s.Phase != Phase.Evening || s.EveningPicks.Count == 0) return Result.No(null);
            if (card != null && !s.EveningPicks.Contains(card)) return Result.No(null);
            s.EveningPicks.Clear();
            if (card == null) return Result.Yes("Aucun billet ce soir.");
            s.Gain(card);
            return Result.Yes(card.Name + " rejoint ton deck.");
        }

        // n transports différents, dont « rares » rares et le reste parmi les autres ; s'il en manque, n'importe lesquels.
        static List<Card> DrawPicks(GameState s, int n, int rares)
        {
            var picks = new List<Card>();
            var used = new HashSet<string>();
            string Rar(TransportData t) => string.IsNullOrEmpty(t.rarete) ? "commune" : t.rarete;
            void Take(Func<TransportData, bool> ok, int k)
            {
                var pool = s.Era.transports.Where(t => ok(t) && !used.Contains(t.cle)).ToList();
                s.Shuffle(pool);
                foreach (var t in pool.Take(Math.Max(0, k))) { used.Add(t.cle); picks.Add(s.MakeTransport(t)); }
            }
            Take(t => Rar(t) == "rare", Math.Min(rares, n));
            Take(t => Rar(t) != "rare", n - picks.Count);
            Take(t => true, n - picks.Count);
            // l'ordre à l'écran ne trahit pas la rareté
            s.Shuffle(picks);
            return picks;
        }

        public static bool HasCalendar(GameState s) => s.Era.ouverts != null && s.Era.ouverts.Count > 0;
        static bool InShop(GameState s) => s.ShopOpen && (s.Phase == Phase.Deck || s.Phase == Phase.Evening);

        // 1. Les trajets qui ont au moins un passager partent : on encaisse le billet de chaque passager, on paie leurs cartes,
        //    chaque point de fumée ajoute une Suie. Les trajets vides sont annulés sans rien payer.
        public static void Dispatch(GameState s)
        {
            int empty = 0;
            foreach (var r in s.Routes)
            {
                if (r.Pax.Count == 0) { empty++; continue; }
                // le billet est encaissé une seule fois, au premier départ (pas à la correspondance)
                // 30 nov. (paiement le matin) : le billet n'est plus encaissé au départ, mais à l'arrivée ; les frais ont été payés le matin
                int tickets = ReglageMain.PaiementLeMatin ? 0 : r.Pax.Where(p => !p.TicketPaid).Sum(p => p.Cas.billet);
                // 30 nov. (soir) : ce que les billets rapporteront (encaissés maintenant, ou à l'arrivée) : pour le signal « international
                // rentable » de Commercer, qui ne s'allumait plus jamais depuis le paiement le matin (tickets = 0)
                int billetsDus = r.Pax.Where(p => !p.TicketPaid).Sum(p => p.Cas.billet);
                if (!ReglageMain.PaiementLeMatin) foreach (var p in r.Pax) p.TicketPaid = true;
                var cards = r.Legs.Select(l => l.Card).Where(c => c != null).Distinct().ToList();
                int frais = ReglageMain.PaiementLeMatin ? cards.Where(c => !c.Prepaid).Sum(c => c.Cost) : r.Cost;
                int routeFee = ReglageMain.PaiementLeMatin ? cards.Sum(c => c.Prepaid ? c.Paid : c.Cost) : r.Cost;   // ce que le trajet a vraiment coûté
                foreach (var c in cards) { c.Paid = 0; c.PaidToday = false; }   // payé, et parti
                // pour le carnet : les frais du trajet, partagés entre les passagers au prorata de leurs places
                int seats = r.Pax.Sum(p => p.Places), left = routeFee;
                for (int i = 0; i < r.Pax.Count; i++)
                {
                    int share = i == r.Pax.Count - 1 ? left : routeFee * r.Pax[i].Places / Math.Max(1, seats);
                    r.Pax[i].Fee += share;
                    left -= share;
                }
                s.Cash(Caisse.Billets, tickets);
                s.Cash(Caisse.Frais, -frais);
                if (tickets > 0) s.Night.Add("Billets encaissés : +" + tickets + " F · cartes du trajet : −" + frais + " F.");
                s.ForeignServed += r.Pax.Count(p => p.Cas.etranger && RouteBuilder.Serves(r, p));
                var smoked = new HashSet<Card>(); // un ticket fume une fois, même sur plusieurs tronçons (24 nov.)
                int routeSuie = 0;
                foreach (var l in r.Legs)
                {
                    // main choisie : le ticket part avec son véhicule et revient le matin qui suit son arrivée
                    if (s.Hand.Remove(l.Card)) { if (s.ChosenHand) s.Away[l.Card] = BackDayOf(s, r, l.Card); else s.Discard.Add(l.Card); }
                    // 30 nov. (Sophie : « toujours 1 ») : un ticket qui fume donne 1 Suie par trajet, quelle que soit sa fumée (ReglageMain.SuieUneParTrajet)
                    // (le +1 des objets, chaudière et wagon, s'ajoute par-dessus : « +1 Suie à chaque départ »)
                    int fume = (ReglageMain.SuieUneParTrajet ? Math.Min(1, l.Card.SmokeTicket) + l.Card.SmokeObjects : l.Card.Smoke) * s.P.suieParFumee;
                    int suie = l.NoSmoke ? 0 : (smoked.Add(l.Card) ? fume : 0) + l.ExtraSmoke;
                    if (suie > 0) s.WeekSmoked = true;
                    for (int k = 0; k < suie; k++) s.Gain(s.MakeSuie());
                    if (suie > 0) s.Smoke[l.From] = (s.Smoke.TryGetValue(l.From, out var n) ? n : 0) + suie;
                    routeSuie += suie;
                }
                Futures.Departed(s, r, routeSuie, billetsDus);
                foreach (var p in r.Pax)
                {
                    var legs = r.Legs.Take(RouteBuilder.Stop(r, p)).ToList();
                    // sa ville n'est pas sur le trajet : il descend au terminus et y attend une correspondance
                    bool transfer = !RouteBuilder.Serves(r, p);
                    var trip = new Trip { P = p, Legs = legs, T0 = r.StartDay, Total = legs.Sum(l => l.Days), Color = r.Color,
                        Dest = RouteBuilder.StopCity(r, p), Transfer = transfer };
                    s.Trips.Add(trip);
                    if (transfer) { p.At = trip.Dest; p.Ready = trip.ArrivalDay; s.Transfers.Add(p); }
                    else { p.At = null; }
                    string when = r.StartDay > s.Day ? "départ " + s.Era.Weekday(r.StartDay) + " soir, " : "";
                    if (transfer) s.Night.Add(p.Who + " part pour " + s.Era.NomVille(trip.Dest) + " (correspondance pour " + s.Era.NomVille(p.Ville) + "), " + when + "arrivée " + s.Era.Weekday(trip.ArrivalDay) + " soir.");
                    else if (trip.ArrivalDay > s.Day) s.Night.Add(p.Who + " part pour " + s.Era.NomVille(trip.Dest) + ", " + when + "arrivée " + s.Era.Weekday(trip.ArrivalDay) + " soir.");
                }
            }
            // refonte de 1840 : un trajet sans passager reste sur la carte, sans rien payer, et attend des voyageurs
            // (pas après le dernier jour : il n'y en aura plus)
            bool stay = s.Era.trajetsRestent && !s.LastTurn;
            if (empty > 0)
                s.Night.Add(stay ? empty + (empty > 1 ? " trajets sans voyageur restent" : " trajet sans voyageur reste") + " sur la carte (rien n’est payé)."
                    : empty + (empty > 1 ? " trajets vides annulés" : " trajet vide annulé") + " (rien n’est payé).");
            if (stay) s.Routes.RemoveAll(r => r.Pax.Count > 0);
            else
            {
                // 30 nov. (paiement le matin) : les tickets payés ce matin qui ne sont pas partis sont remboursés
                if (ReglageMain.PaiementLeMatin)
                {
                    int back = 0;
                    s.UnusedTonight = 0;
                    foreach (var c in s.Hand.Where(c => c.Prepaid && !s.Routes.Any(r => r.Pax.Count > 0 && r.Legs.Any(l => l.Card == c))).ToList()) { back += c.Paid; c.Paid = 0; c.PaidToday = false; s.UnusedTonight++; }
                    if (back > 0) { s.Cash(Caisse.Frais, back); s.Night.Add("Tickets restés au guichet : +" + back + " F remboursés."); }
                }
                // les tickets des trajets annulés quittent la main (le dernier soir, tout part à la défausse)
                foreach (var c in s.Routes.SelectMany(r => r.Legs).Select(l => l.Card).Distinct().ToList())
                    if (s.Hand.Remove(c) && !s.ChosenHand) s.Discard.Add(c);
                s.Routes.Clear();
            }
        }

        // 2. Les voyageurs dont le trajet se termine ce jour-là arrivent : le bonus s'ils sont à l'heure (jour réel d'arrivée
        //    ≤ dernier jour de leur fenêtre), sinon primeRetard (0 F depuis le proto v2 : le billet reste acquis).
        //    Mauvaise ville : le billet reste acquis, pas de bonus. Une famille à l'heure ajoute une carte Prime au deck (réglage).
        public static void Arrivals(GameState s)
        {
            foreach (var tr in s.Trips.ToList())
            {
                if (tr.ArrivalDay > s.Day) continue;
                s.Trips.Remove(tr);
                var p = tr.P;
                if (tr.Transfer)
                {
                    if (s.Transfers.Contains(p))
                        s.Night.Add(p.Who + " arrive à " + s.Era.NomVille(tr.Dest) + " et attend sa correspondance pour " + s.Era.NomVille(p.Ville) + ".");
                    continue;
                }
                string issue = tr.WrongCity ? Issue.MauvaiseVille : tr.ArrivalDay <= p.Delai ? Issue.ATemps : Issue.EnRetard;
                int pay = issue == Issue.ATemps ? p.Prime : issue == Issue.EnRetard ? s.P.primeRetard : 0;
                s.Cash(Caisse.Bonus, pay);
                // 30 nov. (Sophie : « on gagne de l'argent quand la personne arrive ») : le billet, à l'arrivée
                if (ReglageMain.PaiementLeMatin && !p.TicketPaid) { p.TicketPaid = true; s.Cash(Caisse.Billets, p.Cas.billet); }
                if (issue == Issue.ATemps) s.Delivered++; else if (issue == Issue.EnRetard) s.Late++; else s.Astray++;
                s.Settle(p, issue);
                s.Record(p, issue);
                Futures.Arrived(s, p, issue, tr.Dest);
                if (issue == Issue.ATemps && p.Family && s.P.cartePrime) s.Gain(s.MakePrime(p.Who)); // carte Prime retirée le 18 nov. (réglage)
                string head = issue == Issue.ATemps ? " : à l’heure, bonus +" + pay + " F"
                    : issue == Issue.EnRetard ? " : en retard" + (pay > 0 ? ", +" + pay + " F" : ", pas de bonus")
                    : " : mauvaise ville (" + s.Era.NomVille(tr.Dest) + "), billet gardé, pas de bonus";
                var text = p.Cas.Texte(issue);
                s.Night.Add(p.Who + head + (string.IsNullOrEmpty(text) ? "." : ". " + text));
                s.Carnet.Add(new LogEntry { P = p, Issue = issue, City = tr.Dest, Day = tr.ArrivalDay, Billet = p.Cas.billet, Fee = p.Fee, Bonus = pay, Text = text });
            }
        }

        // ---------------------------------------------------------------- le comptoir

        public static void OpenShop(GameState s)
        {
            s.Shop.Clear();
            s.ServiceUsed = false;
            s.ShopOpen = true;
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
            if (!InShop(s) || o == null || o.Sold) return Result.No(null);
            if (s.Money < o.Price) return Result.No("Pas assez d’argent.");
            s.Cash(Caisse.Achats, -o.Price);
            o.Sold = true;
            s.Gain(o.Card);
            return Result.Yes(o.Card.Name + " rejoint ton deck.");
        }

        // Le service du comptoir (Ramonage, Replanter, Compenser) retire une Suie du deck.
        public static Result Service(GameState s)
        {
            if (!InShop(s) || s.ServiceUsed) return Result.No(null);
            var su = s.Deck.FirstOrDefault(c => c.Kind == CardKind.Suie);
            if (su == null) return Result.No("Aucune Suie dans ton deck.");
            int price = s.Era.service != null ? s.Era.service.prix : 5;
            if (s.Money < price) return Result.No("Pas assez d’argent.");
            s.Cash(Caisse.Achats, -price);
            s.ServiceUsed = true;
            s.Remove(su);
            return Result.Yes("Une Suie quitte ton deck.");
        }

        // Améliorations : une ligne (Bruxelles–Liège en 1840…) qui n'existe qu'une fois achetée. Prix provisoire.
        public static IEnumerable<TronconData> UpgradesForSale(GameState s) => s.Era.troncons.Where(e => e.amelioration > 0 && e.lundiAchat <= 0 && !s.Upgrades.Contains(e.cle));

        // ---------------------------------------------------------------- le jeudi : l'atelier du deck (deck de 1840, 23 nov.)

        // 1. Épurer OU améliorer (une seule des deux). 2. Ajouter une carte parmi 3 (2 rares, 1 commune), gratuitement.
        public static void OpenWorkshop(GameState s)
        {
            var w = s.Atelier = new Workshop();
            var p = s.P;
            var used = new HashSet<string>();
            string Rar(TransportData t) => string.IsNullOrEmpty(t.rarete) ? "commune" : t.rarete;
            void Take(Func<TransportData, bool> ok, int n)
            {
                var pool = s.Era.transports.Where(t => ok(t) && !used.Contains(t.cle)).ToList();
                s.Shuffle(pool);
                foreach (var t in pool.Take(n)) { used.Add(t.cle); w.Picks.Add(s.MakeTransport(t)); }
            }
            int rares = Math.Min(p.raresJeudi, p.choixJeudi);
            Take(t => Rar(t) == "rare", rares);
            Take(t => Rar(t) != "rare", p.choixJeudi - w.Picks.Count);
            Take(t => true, p.choixJeudi - w.Picks.Count); // s'il manque une rareté
        }

        static bool InWorkshop(GameState s) => s.Phase == Phase.Deck && s.Atelier != null;

        // Les cartes qu'on peut améliorer : les transports du deck qui ont encore un emplacement libre.
        public static List<Card> Upgradable(GameState s) =>
            s.Deck.Where(c => c.ModChoices.Length > 0 && c.Mods.Count < s.P.emplacementsAmelioration).ToList();

        public static Result Purge(GameState s, Card c)
        {
            if (!InWorkshop(s) || s.Atelier.Choice != null) return Result.No(null);
            if (c == null || !s.Deck.Contains(c)) return Result.No(null);
            if (s.CardUsed(c)) return Result.No(c.Name + " est posé sur un trajet qui attend des voyageurs : retire-le d’abord de la carte.");
            if (s.Deck.Count <= s.HandSize) return Result.No("Ton deck n’a plus que " + s.Deck.Count + " cartes : garde de quoi remplir ta main.");
            s.Atelier.Choice = "epurer";
            s.Atelier.Removed = c;
            s.Remove(c);
            Futures.Purged(s, c);
            return Result.Yes(c.Name + " quitte ton deck pour toujours.");
        }

        // Améliorer : une carte du deck est tirée au hasard, puis le joueur choisit l'un de ses 2 effets.
        public static Result StartUpgrade(GameState s)
        {
            if (!InWorkshop(s) || s.Atelier.Choice != null) return Result.No(null);
            var pool = Upgradable(s);
            if (pool.Count == 0) return Result.No("Aucune carte de ton deck ne peut encore être améliorée.");
            s.Atelier.Choice = "ameliorer";
            s.Atelier.ToUpgrade = pool[s.Rng.Next(pool.Count)];
            return Result.Yes("Le sort désigne : " + s.Atelier.ToUpgrade.Name + ". Choisis son amélioration.");
        }

        public static Result ApplyUpgrade(GameState s, string mod)
        {
            if (!InWorkshop(s) || s.Atelier.Choice != "ameliorer" || s.Atelier.Upgrade != null) return Result.No(null);
            var c = s.Atelier.ToUpgrade;
            if (c == null || !c.ModChoices.Contains(mod)) return Result.No(null);
            c.Mods.Add(mod);
            s.Atelier.Upgrade = mod;
            return Result.Yes(c.Name + " : " + Mod.Nom(mod) + ".");
        }

        public static Result Pick(GameState s, Card c)
        {
            if (!InWorkshop(s) || s.Atelier.Added != null || c == null || !s.Atelier.Picks.Contains(c)) return Result.No(null);
            s.Atelier.Added = c;
            s.Gain(c);
            return Result.Yes(c.Name + " rejoint ton deck.");
        }

        public static Result BuyUpgrade(GameState s, TronconData e)
        {
            // les lignes s'achètent au comptoir du soir (sans calendrier) ou le jeudi
            if ((!InShop(s) && !InWorkshop(s)) || e == null || e.amelioration <= 0 || s.Upgrades.Contains(e.cle)) return Result.No(null);
            if (s.Money < e.amelioration) return Result.No("Pas assez d’argent.");
            s.Cash(Caisse.Achats, -e.amelioration);
            s.Upgrades.Add(e.cle);
            return Result.Yes("Nouvelle ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " ouverte.");
        }

        // ---------------------------------------------------------------- la nuit, la fin

        // Jusqu'où va la prochaine nuit : le jeudi (réaménagement du deck), sinon le prochain jour ouvert ;
        // après le dernier jour, jusqu'à l'arrivée du dernier trajet en route (la fin de l'époque).
        public static int NightTarget(GameState s)
        {
            if (s.Phase == Phase.Evening && s.IsDeckDay(s.Day + 1)) return s.Day + 1;
            int next = s.NextOpenDay(s.Day);
            // 28 nov. (soir) : depuis le vendredi, on s'arrête au lundi des achats
            if (Boutique.On(s) && s.Phase == Phase.Deck && next > 0 && s.IsLineDay(next - 1) && next - 1 > s.Day) return next - 1;
            if (next > 0) return next;
            return Math.Max(s.Day, s.Trips.Count > 0 ? s.Trips.Max(t => t.ArrivalDay) : s.Day);
        }

        // Nombre de jours que la nuit fait passer (pour l'animation des véhicules) : 1 en semaine, plus pendant la pause.
        public static int NightLength(GameState s) => NightTarget(s) - s.Day;

        // Au lit (depuis le soir ou le jeudi) : les jours passent un par un jusqu'au prochain arrêt. Chaque nuit, le banc perd
        // sa prime ; chaque jour fermé, les trajets qui arrivent ce jour-là arrivent (bonus s'ils sont à l'heure).
        // Puis : le matin d'un jour ouvert, le jeudi du deck, ou la fin de l'époque. s.Night garde ce qui s'est passé.
        public static void Night(GameState s)
        {
            if (s.Phase == Phase.Monday) { Boutique.OpenWeek(s); return; }   // 28 nov. (soir) : depuis le lundi, la semaine s'ouvre
            if (s.Phase != Phase.Evening && s.Phase != Phase.Deck) return;
            int target = NightTarget(s);
            s.ShopOpen = false;
            s.Atelier = null;
            s.EveningPicks.Clear(); // aller au lit sans choisir, c'est passer
            bool ending = s.NextOpenDay(s.Day) < 0 && !(s.Phase == Phase.Evening && s.IsDeckDay(s.Day + 1));
            s.Shop.Clear();
            s.Night.Clear();
            s.NewLines.Clear();
            if (s.Phase == Phase.Deck) Boutique.SettlePending(s);
            s.Proposals.Clear();
            PassDays(s, target);
            if (ending) { Finish(s); return; }
            if (Boutique.On(s) && s.IsLineDay(s.Day)) { Boutique.OpenMonday(s); return; }   // 28 nov. (soir) : le lundi des achats
            if (s.IsOpen(s.Day)) { Morning(s); return; }
            s.Phase = Phase.Deck; // le jeudi : l'atelier du deck (on n'achète plus de cartes)
            if (Boutique.On(s)) Boutique.OpenFriday(s);   // 28 nov. (soir) : le vendredi des achats, à la place de l'atelier
            else OpenWorkshop(s);
        }

        // Les jours passent un par un jusqu'à « target » : le banc, les arrivées des jours fermés, les lignes gratuites du lundi.
        public static void PassDays(GameState s, int target)
        {
            while (s.Day < target)
            {
                WaitingRoom.Night(s);
                s.Day++;
                if (!s.IsOpen(s.Day)) Arrivals(s);
                // le lundi : une ligne s'ouvre pour la semaine qui commence
                if (s.IsLineDay(s.Day)) OpenLines(s, s.WeekOf(s.Turn + 1));
            }
        }

        // Après le dernier jour et l'arrivée de tous les trajets. Par sécurité, ce qui resterait est clos.
        public static void Finish(GameState s)
        {
            while (s.Trips.Count > 0) { s.Day = s.Trips.Min(t => t.ArrivalDay); Arrivals(s); }
            s.Routes.Clear();
            foreach (var t in s.Waiting.ToList()) { s.Waiting.Remove(t); s.Settle(t, Issue.Refuse); s.Record(t, Issue.Refuse); s.Refused++; }
            // ceux qui attendent encore leur correspondance sont restés dans une autre ville : mauvaise ville (billet gardé, pas de bonus)
            foreach (var t in s.Transfers.ToList()) { s.Transfers.Remove(t); s.Settle(t, Issue.MauvaiseVille); s.Record(t, Issue.MauvaiseVille); s.Astray++; }
            Futures.ResolveArcs(s);
            // 1960 : le futur de 2020 ; avant, le monde de 1960 par la cascade
            s.Future = Futures.Decide(s);
            s.World = s.Future != null ? s.Future.Nom : ChooseWorld(s);
            s.Phase = Phase.End;
        }

        // Le monde de 1960, par une cascade de deux questions : la première réponse « oui » décide.
        public static string ChooseWorld(GameState s)
        {
            if (s.Monde != null) return null; // 1960 : le futur de 2020 se décide autrement (Futures)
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
