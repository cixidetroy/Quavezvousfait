using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    // 28 nov. (soir), « 1840 : le lundi, le vendredi et l'argent » (réglage d'époque lundiVendredi). Deux moments par semaine
    // où l'on dépense : le lundi (le monde change : des objets posés sur le bureau, la ligne de la semaine) et le vendredi
    // (l'agence change : une carte spéciale, une amélioration de ticket, le ramoneur). On voit 3 propositions et on achète
    // autant qu'on peut payer, chacune une seule fois. Toutes les valeurs sont dans le JSON (champ "reglage").

    [Serializable]
    public class ObjetData
    {
        public string cle, nom, fichier, texte;
        public int prix;
        public bool parJour;   // « une fois par jour » : se clique, puis se grise jusqu'au lendemain
    }

    [Serializable]
    public class AmeliorationData
    {
        public string mod, nom, macaron, texte;
        public int prix;
        public bool trainsEtVapeurs;   // seulement les tickets qui fument (Combustion améliorée)
    }

    public class Proposal
    {
        public string Kind;            // Proposal.Objet, Ligne, Speciale, Amelioration, Ramoneur
        public string Name, Text;
        public int Price;
        public bool Sold;
        public ObjetData Obj;
        public TronconData Edge;
        public Card Card;
        public AmeliorationData Up;
        public const string Objet = "objet", Ligne = "ligne", Speciale = "speciale", Amelioration = "amelioration", Ramoneur = "ramoneur";
    }

    // Les clés des objets (les effets sont codés ici et dans Card).
    public static class Objet
    {
        public const string Brosse = "brosse_ramoneur", Fougere = "fougere", Piece = "piece_porte_bonheur", Balance = "balance",
            GrandTiroir = "grand_tiroir", Indicateur = "indicateur_horaires", Courrier = "courrier_veille", Carnet = "carnet_groupe",
            Chronometre = "chronometre", Harnais = "harnais", Boussole = "boussole", CaisseFer = "caisse_fer", Chaudiere = "chaudiere",
            ContratCharbon = "contrat_charbon", Wagon = "wagon", Exclusivite = "exclusivite";
    }

    public static class Boutique
    {
        public static bool On(GameState s) => s.Era != null && s.Era.lundiVendredi;

        // ---------------------------------------------------------------- le lundi

        // La semaine qui commence ce lundi.
        public static int MondayWeek(GameState s) => s.WeekOf(s.Turn + 1);

        public static void OpenMonday(GameState s)
        {
            s.Phase = Phase.Monday;
            s.Proposals.Clear();
            s.WeekSmoked = false;
            var pool = s.Era.objets.Where(o => !s.HasObject(o.cle)).ToList();
            s.Shuffle(pool);
            foreach (var o in pool.Take(Math.Max(0, s.Era.objetsLundi)))
                s.Proposals.Add(new Proposal { Kind = Proposal.Objet, Name = o.nom, Text = o.texte, Price = o.prix, Obj = o });
            int week = MondayWeek(s);
            foreach (var e in s.Era.troncons.Where(e => e.lundiAchat == week && !s.Upgrades.Contains(e.cle)))
                s.Proposals.Add(new Proposal { Kind = Proposal.Ligne, Name = "Ligne " + s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b),
                    Text = TypeNames.Nom(e.type) + ", " + e.longueur + " étapes. Elle s’ouvre tout de suite.", Price = e.amelioration, Edge = e });
        }

        // « Ouvrir la semaine » : du lundi au premier matin.
        public static void OpenWeek(GameState s)
        {
            if (s.Phase != Phase.Monday) return;
            s.Proposals.Clear();
            int next = s.NextOpenDay(s.Day);
            if (next < 0) { DayFlow.Finish(s); return; }
            DayFlow.PassDays(s, next);
            DayFlow.Morning(s);
        }

        // ---------------------------------------------------------------- le vendredi

        public static void OpenFriday(GameState s)
        {
            s.Phase = Phase.Deck;
            s.Proposals.Clear();
            s.PendingUpgrade = null;
            // les objets du vendredi : la fougère, la balance
            if (s.HasObject(Objet.Fougere) && RemoveSuie(s, 1) > 0) s.Night.Add("La fougère : −1 Suie.");
            if (s.HasObject(Objet.Balance) && !s.WeekSmoked && RemoveSuie(s, 2) > 0) s.Night.Add("La balance : une semaine sans fumée, −2 Suie.");
            s.WeekSmoked = false;
            // 1. une carte spéciale
            var specials = s.Era.speciales.Select(k => s.Era.actions.Find(a => a.cle == k)).Where(a => a != null && !a.desactivee).ToList();
            if (specials.Count > 0)
            {
                var a = specials[s.Rng.Next(specials.Count)];
                var c = s.MakeAction(a);
                s.Proposals.Add(new Proposal { Kind = Proposal.Speciale, Name = a.nom, Text = a.texte, Price = a.comptoir, Card = c });
            }
            // 2. une amélioration, parmi celles qui s'appliquent à au moins un ticket du deck
            var ups = s.Era.ameliorations.Where(u => Upgradable(s, u).Any()).ToList();
            if (ups.Count > 0)
            {
                var u = ups[s.Rng.Next(ups.Count)];
                s.Proposals.Add(new Proposal { Kind = Proposal.Amelioration, Name = u.nom, Text = u.texte, Price = u.prix, Up = u });
            }
            // 3. le ramoneur, toujours
            s.Proposals.Add(new Proposal { Kind = Proposal.Ramoneur, Name = "Le ramoneur", Text = "−1 Suie.", Price = s.Era.prixRamoneur });
        }

        // Les tickets qui peuvent recevoir cette amélioration : une seule par ticket ; Combustion : trains et vapeurs.
        // L'amélioration sur ce ticket, et (30 nov.) sur tous les tickets du même type pas encore améliorés ; elle vaudra aussi pour
        // ceux de ce type gagnés plus tard. Le nombre de tickets améliorés.
        static int Apply(GameState s, AmeliorationData u, Card c)
        {
            if (!ReglageMain.AmeliorationParType) { c.Mods.Add(u.mod); return 1; }
            var same = Upgradable(s, u).Where(x => x.T.cle == c.T.cle).ToList();
            if (!same.Contains(c)) same.Add(c);
            foreach (var x in same) x.Mods.Add(u.mod);
            s.TypeMods[c.T.cle] = u.mod;
            return same.Count;
        }

        public static IEnumerable<Card> Upgradable(GameState s, AmeliorationData u) =>
            s.Deck.Where(c => c.Kind == CardKind.Transport && c.Mods.Count == 0 && (!u.trainsEtVapeurs || c.IsSteam));

        // ---------------------------------------------------------------- acheter

        public static bool Shopping(GameState s) => On(s) && (s.Phase == Phase.Monday || (s.Phase == Phase.Deck && s.Proposals.Count > 0));

        public static Result Buy(GameState s, Proposal p)
        {
            if (!Shopping(s) || p == null || p.Sold || !s.Proposals.Contains(p)) return Result.No(null);
            if (s.PendingUpgrade != null) return Result.No("Choisis d’abord le ticket à améliorer.");
            if (s.Money < p.Price) return Result.No("Il manque " + (p.Price - s.Money) + " F.");
            if (p.Kind == Proposal.Ramoneur && s.SuieCount == 0) return Result.No("Il n’y a pas de Suie à retirer.");
            s.Cash(Caisse.Achats, -p.Price);
            p.Sold = true;
            s.Purchases.Add((p.Name, p.Price));
            switch (p.Kind)
            {
                case Proposal.Objet:
                    s.Objects.Add(p.Obj.cle);
                    return Result.Yes(p.Name + " est posé sur ton bureau.");
                case Proposal.Ligne:
                    s.Upgrades.Add(p.Edge.cle);
                    s.NewLines.Add(p.Edge.cle);
                    return Result.Yes(p.Name + " est ouverte.");
                case Proposal.Speciale:
                    s.Gain(p.Card);
                    return Result.Yes(p.Name + " rejoint ton deck.");
                case Proposal.Amelioration:
                    s.PendingUpgrade = p.Up;
                    return Result.Yes(p.Name + " : choisis le ticket.");
                default:
                    RemoveSuie(s, 1);
                    return Result.Yes("Le ramoneur retire une Suie.");
            }
        }

        // L'amélioration achetée va sur ce ticket (un seul exemplaire).
        public static Result Improve(GameState s, Card c)
        {
            var u = s.PendingUpgrade;
            if (u == null || c == null || !Upgradable(s, u).Contains(c)) return Result.No(null);
            int n = Apply(s, u, c);
            s.PendingUpgrade = null;
            return Result.Yes((n > 1 ? "Tous les tickets " + c.Name + " (" + n + ")" : c.Name) + " : " + u.nom + ".");
        }

        // En partant sans choisir : le premier ticket possible (rien n'est perdu).
        public static void SettlePending(GameState s)
        {
            if (s.PendingUpgrade == null) return;
            var c = Upgradable(s, s.PendingUpgrade).FirstOrDefault();
            if (c != null) Apply(s, s.PendingUpgrade, c);
            s.PendingUpgrade = null;
        }

        public static int RemoveSuie(GameState s, int n)
        {
            int done = 0;
            for (; done < n; done++)
            {
                var su = s.Deck.FirstOrDefault(c => c.Kind == CardKind.Suie);
                if (su == null) break;
                s.Remove(su);
            }
            return done;
        }

        // ---------------------------------------------------------------- les objets « une fois par jour »

        public static ObjetData Info(GameState s, string key) => s.Era.objets.Find(o => o.cle == key);

        // Carnet de groupe (+1 place) ou Chronomètre de poche (+1 vitesse, ticket qui ne fume pas) : sur un ticket de la main, pour la journée.
        public static Result UseOnTicket(GameState s, string key, Card c)
        {
            if (s.Phase != Phase.Day || !s.ObjectReady(key) || c == null || !s.Hand.Contains(c) || c.Kind != CardKind.Transport) return Result.No(null);
            if (s.CardUsed(c)) return Result.No(c.Name + " est déjà posé : choisis un ticket de la main.");
            if (key == Objet.Carnet) c.DaySeats++;
            else if (key == Objet.Chronometre)
            {
                if (c.Smoke > 0) return Result.No("Le chronomètre ne sert qu’à un ticket qui ne fume pas.");
                c.DaySpeed++;
            }
            else return Result.No(null);
            s.ObjectUsed[key] = s.Day;
            return Result.Yes(c.Name + (key == Objet.Carnet ? " : +1 place aujourd’hui." : " : +1 vitesse aujourd’hui."));
        }

        // Indicateur des horaires : un ticket de la main (pas encore posé) contre un ticket libre du casier.
        public static Result Swap(GameState s, Card fromHand, Card fromRack)
        {
            if (s.Phase != Phase.Day || !s.ObjectReady(Objet.Indicateur)) return Result.No(null);
            if (fromHand == null || !s.Hand.Contains(fromHand) || s.CardUsed(fromHand)) return Result.No(null);
            if (fromRack == null || !s.Available.Contains(fromRack)) return Result.No(null);
            s.Hand.Remove(fromHand);
            s.AtRandom.Remove(fromHand);
            s.AddToHand(fromRack);
            s.ObjectUsed[Objet.Indicateur] = s.Day;
            return Result.Yes(fromHand.Name + " retourne au casier, " + fromRack.Name + " entre dans ta main.");
        }

        // Pièce porte-bonheur : le matin, un ticket tiré au hasard repart, un autre est tiré à sa place.
        public static Result Reroll(GameState s, Card c)
        {
            if (s.Phase != Phase.Day || !s.Composing || !s.ObjectReady(Objet.Piece) || c == null || !s.AtRandom.Contains(c)) return Result.No(null);
            var pool = s.Available.Where(x => x != c).ToList();
            if (pool.Count == 0) return Result.No("Il n’y a pas d’autre carte à tirer.");
            var n = pool[s.Rng.Next(pool.Count)];
            s.Hand.Remove(c); s.AtRandom.Remove(c);
            s.AddToHand(n); s.AtRandom.Add(n);
            s.ObjectUsed[Objet.Piece] = s.Day;
            return Result.Yes(c.Name + " repart ; la pièce tire " + n.Name + ".");
        }

        // ---------------------------------------------------------------- les cartes spéciales (usage unique)

        // Les cartes qui se jouent sur un trajet posé aujourd'hui (clic sur la carte, puis sur le véhicule).
        public static bool OnRoute(Card c) => c != null && c.Kind == CardKind.Action
            && (c.A.effet == "vitesse" || c.A.effet == "groupe" || c.A.effet == "raccourci" || c.A.effet == "requisition" || c.A.effet == "rationne");

        public static Result PlayOnRoute(GameState s, Card card, Route r)
        {
            if (s.Phase != Phase.Day || !OnRoute(card) || !s.Hand.Contains(card) || r == null || !s.Routes.Contains(r)) return Result.No(null);
            if (s.FreeMoney < card.Cost) return Result.No("Pas assez d’argent pour " + card.Name + " (" + card.Cost + " F).");
            string msg;
            switch (card.A.effet)
            {
                case "vitesse":
                    foreach (var l in r.Legs) l.Boost++;
                    msg = "+1 vitesse sur ce trajet";
                    break;
                case "groupe":
                    foreach (var l in r.Legs) l.ExtraSeats += 2;
                    msg = "+2 places sur ce trajet";
                    break;
                case "raccourci":
                {
                    var l = r.Legs.FirstOrDefault(x => x.Edge.type == "road" && !x.Shortcut && x.Days > 1);
                    if (l == null) return Result.No(card.Name + " : il faut un tronçon de route de plus d’un jour.");
                    l.Shortcut = true;
                    msg = "un jour de moins sur la route " + s.Era.NomVille(l.From) + "–" + s.Era.NomVille(l.To);
                    break;
                }
                case "requisition":
                {
                    var legs = r.Legs.Where(x => x.Card.IsSteam).ToList();
                    if (legs.Count == 0) return Result.No(card.Name + " : seulement sur un train ou un vapeur.");
                    foreach (var l in legs) { l.Boost += 2; l.ExtraSmoke += 2; }
                    msg = "+2 vitesse, +2 Suie au départ";
                    break;
                }
                default:   // rationne
                {
                    var legs = r.Legs.Where(x => x.Card.IsSteam).ToList();
                    if (legs.Count == 0) return Result.No(card.Name + " : seulement sur un train ou un vapeur.");
                    foreach (var l in legs) l.NoSmoke = true;
                    msg = "ce départ ne fait pas de Suie";
                    break;
                }
            }
            RouteBuilder.Retime(r);
            Used(s, card);
            return Result.Yes(card.Name + " : " + msg + ".");
        }

        // Télégraphe : le véhicule en route qui reviendrait le plus tard rentre tout de suite ; son ticket entre dans la main.
        public static Result Recall(GameState s, Card card)
        {
            if (s.Phase != Phase.Day || card == null || !s.Hand.Contains(card)) return Result.No(null);
            if (s.Away.Count == 0) return Result.No(card.Name + " : aucun véhicule en route.");
            var c = s.Away.OrderByDescending(kv => kv.Value).First().Key;
            s.Away.Remove(c);
            Used(s, card);
            s.AddToHand(c);
            return Result.Yes(card.Name + " : " + c.Name + " rentre tout de suite (le voyage continue).");
        }

        // Une carte spéciale jouée quitte le deck (usage unique) ; une ancienne carte action revient au deck comme avant.
        static void Used(GameState s, Card card)
        {
            s.Cash(Caisse.Actions, -card.Cost);
            s.Hand.Remove(card);
            s.AtRandom.Remove(card);
            if (card.A.usageUnique) s.Remove(card);
            else if (!s.ChosenHand) s.Discard.Add(card);
        }

        // ---------------------------------------------------------------- le robot (simulateur, tests)

        // Achète ce qu'il peut, dans l'ordre de ses préférences (clés d'objets, "ligne", "speciale", "amelioration", "ramoneur").
        public static void AutoShop(GameState s, bool careful)
        {
            if (!Shopping(s)) return;
            string[] order = careful
                ? new[] { Objet.Brosse, Objet.Fougere, Objet.Balance, Objet.Chronometre, Objet.Boussole, Proposal.Ramoneur, Objet.GrandTiroir, Objet.Harnais,
                    Proposal.Ligne, Proposal.Amelioration, Objet.CaisseFer, Objet.Carnet, Objet.Indicateur, Objet.Piece, Objet.Courrier, Proposal.Speciale }
                : new[] { Objet.CaisseFer, Objet.Chaudiere, Objet.Wagon, Objet.ContratCharbon, Objet.Exclusivite, Objet.GrandTiroir, Proposal.Ligne,
                    Proposal.Amelioration, Objet.Harnais, Objet.Carnet, Objet.Boussole, Proposal.Speciale, Objet.Brosse, Proposal.Ramoneur };
            int Rank(Proposal p)
            {
                string k = p.Kind == Proposal.Objet ? p.Obj.cle : p.Kind;
                // le soigneux n'achète pas une ligne de train
                if (careful && p.Kind == Proposal.Ligne && p.Edge.type == "rail") return -1;
                if (careful && p.Kind == Proposal.Amelioration && p.Up.mod == Mod.Vitesse) return -1;
                int i = Array.IndexOf(order, k);
                return i;
            }
            foreach (var p in s.Proposals.Where(p => !p.Sold).Select(p => (p, r: Rank(p))).Where(x => x.r >= 0).OrderBy(x => x.r).Select(x => x.p).ToList())
            {
                if (s.Money < p.Price) continue;
                if (!Buy(s, p).Ok) continue;
                if (s.PendingUpgrade != null)
                {
                    // le ticket le plus utile : le soigneux, un ticket propre ; le pressé, le plus rapide
                    var pick = Upgradable(s, s.PendingUpgrade).OrderBy(c => careful ? c.Smoke : 0).ThenByDescending(c => c.Speed).ThenByDescending(c => c.Seats).FirstOrDefault();
                    if (pick != null) Improve(s, pick);
                    SettlePending(s);
                }
            }
        }
    }
}
