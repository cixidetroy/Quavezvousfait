using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    public enum CardKind { Transport, Action, Suie, Prime }

    public class Card
    {
        public int Uid;
        public CardKind Kind;
        public TransportData T;   // si Transport
        public ActionData A;      // si Action
        public string From;       // Prime : la famille qui l'a donnée

        // Améliorations du jeudi (Mod.Vitesse, Cout, Places, Fumee), 2 au plus ; le même effet peut revenir.
        public readonly List<string> Mods = new List<string>();
        // 28 nov. (soir) : la partie à laquelle la carte appartient (ses objets posés sur le bureau changent ses chiffres) ;
        // les bonus du jour (Carnet de groupe, Chronomètre de poche), remis à 0 le soir.
        public GameState Owner;
        public int DaySeats, DaySpeed;
        bool Has(string o) => Owner != null && Owner.HasObject(o);
        public bool IsTrain => Kind == CardKind.Transport && T.type == "rail";
        public bool IsSteam => Kind == CardKind.Transport && (T.type == "rail" || (T.type == "sea" && T.fumee > 0));   // trains et vapeurs
        bool IsRoad => Kind == CardKind.Transport && T.type == "road";
        bool IsSail => Kind == CardKind.Transport && T.type == "sea" && T.fumee == 0;

        public string Name => Kind == CardKind.Transport ? T.nom : Kind == CardKind.Action ? A.nom : Kind == CardKind.Suie ? "Suie" : "Prime";
        int ModCount(string m) => Mods.Count(x => x == m);
        public int Paid;       // 30 nov. : ce qui a été payé ce matin pour ses frais (remboursé le soir s'il n'est pas parti)
        // 30 nov. (soir, Sophie : « il les a payés, il avait zéro, il ne pouvait plus les placer ») : payé à l'ouverture du guichet,
        // même pour 0 F (un ticket imposé par la Suie quand la caisse était vide) : il se pose sans plus regarder l'argent
        public bool PaidToday;
        public bool Prepaid => PaidToday;
        public int Cost => Kind == CardKind.Transport ? Math.Max(0, T.cout - ModCount(Mod.Cout)
                - (IsSteam && Has(Objet.ContratCharbon) ? 1 : 0) - (IsTrain && Has(Objet.Exclusivite) ? 1 : 0) + (IsRoad && Has(Objet.Exclusivite) ? 1 : 0))
            : Kind == CardKind.Action ? A.cout : 0;
        public int Speed => Kind == CardKind.Transport ? T.vitesse + ModCount(Mod.Vitesse) + DaySpeed
            + (IsSail && Has(Objet.Boussole) ? 1 : 0) + (IsSteam && Has(Objet.Chaudiere) ? 1 : 0) : 0;
        public int Seats => Kind == CardKind.Transport ? T.places + ModCount(Mod.Places) + DaySeats
            + (IsRoad && Has(Objet.Harnais) ? 1 : 0) + (IsTrain && Has(Objet.Wagon) ? 2 : 0) : 0;
        public int Smoke => SmokeTicket + SmokeObjects;
        // la fumée du ticket lui-même (moins ses améliorations), et celle qu'ajoutent les objets du bureau (chaudière, wagon)
        public int SmokeTicket => Kind == CardKind.Transport ? Math.Max(0, T.fumee - ModCount(Mod.Fumee)) : 0;
        public int SmokeObjects => Kind == CardKind.Transport ? (IsSteam && Has(Objet.Chaudiere) ? 1 : 0) + (IsTrain && Has(Objet.Wagon) ? 1 : 0) : 0;
        public bool Playable => Kind == CardKind.Transport || Kind == CardKind.Action;

        // Les 2 améliorations que propose la carte (vides pour une action ou une Suie).
        public string[] ModChoices => Kind != CardKind.Transport ? new string[0]
            : new[] { T.ameliorationA, T.ameliorationB }.Where(m => !string.IsNullOrEmpty(m)).ToArray();
    }

    // Le jeudi d'une époque à calendrier : épurer OU améliorer, puis ajouter une carte parmi 3.
    public class Workshop
    {
        public string Choice;          // null (pas encore choisi), "epurer" ou "ameliorer"
        public Card Removed;           // la carte épurée
        public Card ToUpgrade;         // la carte tirée au hasard pour l'amélioration
        public string Upgrade;         // l'effet choisi (null tant qu'il n'est pas choisi)
        public readonly List<Card> Picks = new List<Card>(); // les 3 cartes proposées
        public Card Added;             // celle qui a été prise
        public bool RefineDone => Removed != null || Upgrade != null || (Choice == "ameliorer" && ToUpgrade == null);
    }

    public class Traveler
    {
        public int Uid;
        public CasData Cas;
        public int Prime;          // baisse d'1 F par nuit passée sur le banc
        public bool OnBench;       // posé sur le banc « Depuis hier » aujourd'hui
        public int NightsOnBench;  // nuits déjà passées sur le banc
        public bool BenchTonight;  // passe la nuit (ou la pause) sur le banc : −pertePrimeBanc par nuit
        public int Arrived;        // jour du calendrier où la personne s'est présentée
        public int Delai;          // dernier jour à l'heure, en jour du calendrier (apparition + fenêtre − 1)
        public int Visage;         // dessin de Melissa (1 à 12), choisi à l'arrivée ; 0 = pas encore choisi
        public bool TicketPaid;    // billet encaissé au premier départ (une correspondance ne le paie pas deux fois)
        public int Fee;            // sa part des frais des trajets qu'il a pris (pour le carnet), au prorata des places
        // Correspondance : un trajet l'a déposé (ou va le déposer) dans cette ville, qui n'est pas la sienne. Il y attend la suite.
        public string At;
        public int Ready;          // jour (soir) où il arrive dans cette ville

        public string Ville => Cas.ville;
        public int Places => Math.Max(1, Cas.places);
        public bool Family => Cas.EstFamille;
        public string Who => Cas.qui;
    }

    public class Leg
    {
        public TronconData Edge;
        public string From, To;
        public Card Card;
        public int Days;  // jours de trajet de ce tronçon
        public int Dep;   // jour de départ de ce tronçon
        public int Cost;
        // 28 nov. (soir) : les cartes spéciales jouées sur ce tronçon
        public int Boost;        // + vitesse (Express, Réquisition)
        public int ExtraSeats;   // + places (Billet de groupe)
        public int ExtraSmoke;   // + Suie au départ (Réquisition)
        public bool NoSmoke;     // pas de Suie au départ (Charbon rationné)
        public bool Shortcut;    // −1 jour (Raccourci)
        public int Seats => (Card != null ? Card.Seats : 0) + ExtraSeats;
    }

    public class Route
    {
        public int Id;
        public int Color; // indice dans la palette de l'époque
        public readonly List<Leg> Legs = new List<Leg>();
        public readonly List<Traveler> Pax = new List<Traveler>();
        // Départ : Bruxelles, ou la ville d'une correspondance (on n'y prend que ceux qui y attendent).
        public string Start = "bru";
        public int StartDay;   // jour (soir) du départ du premier tronçon

        public List<string> Cities()
        {
            var c = new List<string> { Start };
            foreach (var l in Legs) c.Add(l.To);
            return c;
        }

        public bool FromBrussels => Start == "bru";
        public string End => Legs.Count > 0 ? Legs[Legs.Count - 1].To : Start;
        public int Cost => Legs.Sum(l => l.Cost);
    }

    public class Trip
    {
        public Traveler P;
        public List<Leg> Legs;
        public int T0;     // jour de départ
        public int Total;  // jours de trajet
        public int Color;  // couleur du trajet d'origine, pour la carte
        public string Dest;     // ville où la personne descend : la sienne, ou le terminus si le trajet n'y passe pas
        public bool WrongCity;  // le trajet ne passait pas par sa ville : billet gardé, pas de bonus
        public bool Transfer;   // il descend avant sa ville et y attend une correspondance (pas encore d'issue)
        // Parti le soir du jour T0 : un trajet d'un jour arrive le soir même (la nuit compte pour ce jour-là),
        // un trajet de n jours arrive le jour T0 + n − 1. Les nuits de pause comptent.
        public int ArrivalDay => T0 + Total - 1;

        // Tronçon en cours et avancée (0..1) après « elapsed » jours de route.
        public int LegAt(float elapsed, out float progress)
        {
            float rest = elapsed;
            for (int i = 0; i < Legs.Count; i++)
            {
                // un tronçon de 0 jour (24 nov. : plusieurs tronçons courts d'un même ticket dans la journée) est déjà fait
                if (Legs[i].Days <= 0 && i < Legs.Count - 1) continue;
                var d = System.Math.Max(1, Legs[i].Days);
                if (rest < d || i == Legs.Count - 1) { progress = System.Math.Max(0f, System.Math.Min(1f, rest / d)); return i; }
                rest -= d;
            }
            progress = 1; return Legs.Count - 1;
        }
    }

    // Une ligne du carnet de compte rendu (23 nov.) : la demande, ce qui s'est passé, l'argent.
    public class LogEntry
    {
        public Traveler P;
        public string Issue;       // à l'heure, en retard, mauvaise ville
        public string City;        // la ville où il est arrivé (la sienne, ou le terminus)
        public int Day;            // jour (soir) de l'arrivée
        public int Billet, Fee, Bonus;
        public int Total => Billet - Fee + Bonus;
        public string Text;        // ce qui lui est arrivé (texte du dossier)
        public bool Shown;         // le petit papier a déjà volé jusqu'au carnet
        public bool Read;          // le joueur a ouvert le carnet depuis
    }

    public class Fate
    {
        public bool Ok;
        public string Text, Who;
    }

    public class Offer
    {
        public Card Card;
        public int Price;
        public bool Sold;
    }

    // Day : guichet ouvert ; Evening : le soir d'un jour ouvert ; Deck : le jeudi, réaménagement du deck ; End : fin de l'époque.
    public enum Phase { Day, Evening, Deck, End, Monday }   // Monday (28 nov. soir) : le lundi, avant le premier matin de la semaine

    public class Result
    {
        public bool Ok;
        public string Message;
        public static Result Yes(string m = null) => new Result { Ok = true, Message = m };
        public static Result No(string m) => new Result { Ok = false, Message = m };
    }

    // Les natures des mouvements de caisse (GameState.Cash).
    public static class Caisse
    {
        public const string Matin = "matin", Billets = "billets", Frais = "frais", Bonus = "bonus",
            Actions = "actions", Achats = "achats", Prime = "prime";
    }

    // Tout l'état d'une partie (une époque, 6 journées). Les règles sont dans DayFlow, RouteBuilder et WaitingRoom.
    public class GameState
    {
        public GameData Data;
        public EpoqueData Era;
        public Parametres P;
        public Random Rng;

        public Phase Phase;
        public int Day = 1;        // jour du calendrier (1 = lundi 2 mars 1840), pause comprise
        public readonly List<int> OpenDays = new List<int>(); // jours du calendrier où le guichet est ouvert
        public int Money;
        public string DeckName;
        public Dictionary<string, string> Variants = new Dictionary<string, string>();

        public readonly List<Card> Deck = new List<Card>();     // toutes les cartes possédées
        public readonly List<Card> Draw = new List<Card>();     // pioche (on tire par la fin)
        public readonly List<Card> Discard = new List<Card>();
        public readonly List<Card> Hand = new List<Card>();

        public readonly List<Traveler> Waiting = new List<Traveler>(); // salle d'attente, banc compris
        public readonly List<Route> Routes = new List<Route>();         // trajets en préparation
        public readonly List<Trip> Trips = new List<Trip>();            // voyages en route
        // En correspondance (arrivés ou en route vers une ville qui n'est pas la leur), pas encore sur un nouveau trajet.
        public readonly List<Traveler> Transfers = new List<Traveler>();
        public readonly Dictionary<string, Fate> Fates = new Dictionary<string, Fate>();
        public readonly HashSet<string> Upgrades = new HashSet<string>(); // lignes achetées
        public readonly Dictionary<string, int> Smoke = new Dictionary<string, int>(); // fumée par ville de départ

        public bool ExpressNext;   // carte Express jouée : +1 de vitesse au prochain tronçon posé
        public bool CalmTonight;   // carte Porte-voix jouée : la salle d'attente patiente ce soir
        public int BenchBonus;     // carte Porte-voix (réglage « banc ») : places en plus sur le banc ce soir
        public bool BenchKeepsPrime; // carte Porte-voix (réglage « prime ») : cette nuit, le banc ne perd pas de prime
        public int BenchSize => P.placesBanc <= 0 ? int.MaxValue : P.placesBanc + BenchBonus;
        public bool BenchUnlimited => P.placesBanc <= 0;
        public bool ServiceUsed;   // service anti-Suie du comptoir, une fois par soir
        public bool ShopOpen;      // le comptoir est ouvert (le soir sans calendrier ; plus le jeudi, voir Atelier)
        public readonly List<Offer> Shop = new List<Offer>();
        public Workshop Atelier;   // le jeudi d'une époque à calendrier ; null sinon
        // Télégraphe de 1840 (effet "peek") : les 2 cartes regardées, dont on garde une ; vide sinon.
        public readonly List<Card> Peek = new List<Card>();
        public readonly List<Card> EveningPicks = new List<Card>(); // le soir d'un jour ouvert (1840) : un billet parmi 3, ou passer
        public readonly List<string> Night = new List<string>(); // ce qui s'est passé ce soir

        public int Delivered, Late, Astray, Refused, Lost; // à l'heure, en retard, mauvaise ville, refusés, repartis seuls
        int uid;

        // À enregistrer pour le niveau 2 (proto v2) : ce qui est arrivé à chaque cas, les départs vers l'étranger, le monde de 1960.
        public readonly Dictionary<string, string> Outcomes = new Dictionary<string, string>(); // clé du cas → une des Issue
        public readonly List<LogEntry> Carnet = new List<LogEntry>(); // les arrivées, dans l'ordre
        public int ForeignServed;
        // Les cas déjà venus au guichet dans cette partie : clé du cas → jour ouvert de sa venue (1 à 9 en 1840).
        public readonly Dictionary<string, int> Presented = new Dictionary<string, int>();
        public string World;   // pollution, etranger, sinon (null : pas encore choisi) ; à la fin de 1960, le futur de 2020

        // 1960 : le monde joué, et ce qui décidera du futur de 2020 (compteurs internes, jamais affichés pendant la partie).
        public MondeData Monde => Era.MondeJoue;
        public readonly List<string> NewLines = new List<string>();     // lignes ouvertes ce lundi (pour l'annonce du matin)
        public readonly Dictionary<string, HashSet<int>> SignalWeeks = new Dictionary<string, HashSet<int>>(); // futur → semaines où son signal est vérifié
        public readonly List<string> SignalOrder = new List<string>();  // futurs, dans l'ordre où leurs signaux ont été vérifiés
        public readonly List<CasData> SignatureOrder = new List<CasData>(); // dossiers-signature arrivés à temps, dans l'ordre
        public readonly HashSet<int> CleanTripWeeks = new HashSet<int>();   // semaines avec un trajet parti sans Suie
        public readonly HashSet<int> SuieOutWeeks = new HashSet<int>();     // semaines où une Suie a quitté le deck
        // 30 nov. (soir) : des compteurs par semaine pour les signaux comptés (arrivées à l'étranger, départs qui fument, voyages
        // internationaux rentables, voyageurs renvoyés, trajets lents et propres) : nom → semaine → nombre
        public readonly Dictionary<string, Dictionary<int, int>> WeekCounts = new Dictionary<string, Dictionary<int, int>>();
        public int WeekCount(string name, int week) => WeekCounts.TryGetValue(name, out var d) && d.TryGetValue(week, out var n) ? n : 0;
        public FutureResult Future;  // calculé à la fin de 1960
        public readonly Dictionary<string, string> ArcStates = new Dictionary<string, string>(); // arc → état (corridor : ACCORD_AMÉNAGÉ…)
        // Les archives des époques jouées avant celle-ci (pour les échos de 2020) : « 1840:D01 » → issue, « 1960:arc:corridor » → état.
        // Seulement ce qui a réellement été enregistré : un dossier jamais venu n'y est pas.
        public readonly Dictionary<string, string> History = new Dictionary<string, string>();
        // 30 nov. (Sophie : la Suie repart à 0 à chaque époque) : la Suie de fin de chaque époque jouée, gardée pour l'écran de fin
        // du jeu (vitrines claires ou enfumées) ; la Suie elle-même ne passe plus d'une époque à l'autre
        public readonly Dictionary<string, int> SuieFin = new Dictionary<string, int>();
        public string Origin => Era.origine;   // 2020 : A, B ou C
        // Semaine en cours (les jours fermés comptent pour la semaine du dernier jour ouvert ; le lundi, pour la semaine qui commence).
        public int Week => WeekOf(Math.Max(1, Turn));

        // 28 nov. (soir) : les voyageurs refusés par choix (« Oust »), à part des refus faute de solution : un refus n'est pas un échec
        public readonly HashSet<string> Declined = new HashSet<string>();
        // 30 nov. (soir, Sophie : « en cliquant sur la montre, voir les oust du jour pour changer d'avis ») : les renvoyés du jour
        public readonly List<Traveler> OustToday = new List<Traveler>();
        public int UnusedTonight;
        // 30 nov. (soir) : le passage d'une époque à l'autre : chaque carte de l'ancien deck et ce qu'elle devient (null : elle s'efface)
        public readonly List<(Card from, Card to)> Passage = new List<(Card, Card)>();   // 30 nov. (soir) : les tickets payés ce matin qui ne sont pas partis (remboursés ce soir)

        public void Record(Traveler t, string outcome)
        {
            if (!Outcomes.ContainsKey(t.Cas.cle)) Outcomes[t.Cas.cle] = outcome;
        }

        public int NextUid() => ++uid;

        // ---- le calendrier
        public int Turns => OpenDays.Count;                         // jours ouverts dans l'époque (9 en 1840)
        public int Days => Turns;                                   // ancien nom
        public int LastDay => OpenDays.Count > 0 ? OpenDays[OpenDays.Count - 1] : Day;
        public bool IsOpen(int day) => OpenDays.Contains(day);
        // jours ouverts déjà commencés : le jour ouvert en cours, ou le dernier passé pendant la pause
        public int Turn => OpenDays.Count(d => d <= Day);
        public bool LastTurn => Day >= LastDay;
        // Le jeudi : le lendemain du dernier jour ouvert d'une semaine, s'il est fermé. Seulement avec un calendrier.
        public bool IsDeckDay(int day) => Era.ouverts != null && Era.ouverts.Count > 0 && !IsOpen(day) && IsOpen(day - 1);
        // Le lundi : la veille du premier jour ouvert d'une semaine, s'il est fermé. Les lignes du lundi s'y ouvrent.
        public bool IsLineDay(int day) => Era.ouverts != null && Era.ouverts.Count > 0 && day >= 1 && !IsOpen(day) && IsOpen(day + 1);
        public int NextOpenDay(int after) { foreach (var d in OpenDays) if (d > after) return d; return -1; }
        // Semaines : suites de jours ouverts qui se suivent (1840 : jours ouverts 1-3 = semaine 1, 4-6 = semaine 2, 7-9 = semaine 3).
        public int WeekOf(int turn)
        {
            int w = 1;
            for (int i = 1; i < turn && i < OpenDays.Count; i++) if (OpenDays[i] - OpenDays[i - 1] > 1) w++;
            return w;
        }
        public bool LastTurnOfWeek(int turn) => turn >= OpenDays.Count || OpenDays[turn] - OpenDays[turn - 1] > 1;
        // Le journal de la caisse (playtest du 26 nov.) : chaque franc qui entre ou sort, par nature, pour que le registre
        // explique la caisse au franc près. Tout changement de Money passe par Cash.
        public readonly Dictionary<string, int> Ledger = new Dictionary<string, int>();
        public void Cash(string kind, int amount)
        {
            if (amount == 0) return;
            Money += amount;
            Ledger[kind] = Ledgered(kind) + amount;
        }
        public int Ledgered(string kind) => Ledger.TryGetValue(kind, out var v) ? v : 0;
        public int StartMoney => Money - Ledger.Values.Sum();

        // Refonte de 1840 (essai 1) : la main du matin, les cartes gardées pour le lendemain (trombone).
        public int HandSize => ChosenHand ? ReglageMain.Taille + (HasObject(Objet.GrandTiroir) ? 1 : 0) : Era.main > 0 ? Era.main : P.pioche;
        public readonly HashSet<Card> Kept = new HashSet<Card>();
        public IEnumerable<Card> FreeHand => Hand.Where(c => !CardUsed(c));

        // ---- « choisir sa main » (28 nov., 1840) : le matin, la main se compose dans tout le deck.
        public bool ChosenHand => Era != null && Era.mainChoisie;
        public bool OneLegPerTicket => Era != null && Era.unTronconParTicket;
        public int MorningMoney => Era != null && Era.argentMatin >= 0 ? Era.argentMatin : P.argentMatin;   // 29 nov.
        public bool Composing;                                     // le matin, guichet fermé : le joueur compose sa main
        public readonly HashSet<Card> AtRandom = new HashSet<Card>(); // les cartes tirées au hasard ce matin (à cause de la Suie)
        // Un ticket parti avec son véhicule : le jour où il redevient disponible (le matin qui suit l'arrivée du véhicule).
        public readonly Dictionary<Card, int> Away = new Dictionary<Card, int>();
        public bool IsAway(Card c) => Away.TryGetValue(c, out var d) && d > Day;
        public int BackDay(Card c) => Away.TryGetValue(c, out var d) ? d : 0;
        // Les cartes qu'on peut prendre ce matin : tout le deck jouable, sauf la main et les tickets en route.
        public IEnumerable<Card> Available => Deck.Where(c => c.Playable && !Hand.Contains(c) && !IsAway(c));
        // Cartes tirées au hasard ce matin : une par ReglageMain.SuieParHasard Suie, sans plafond (au plus la main entière).
        public int RandomCount => Math.Min(HandSize, SuieCount / Math.Max(1, HasObject(Objet.Brosse) ? 2 : ReglageMain.SuieParHasard));
        // La main complète : 5 cartes, ou moins s'il n'y a pas assez de cartes disponibles.
        public int HandTarget => Math.Min(HandSize, Hand.Count + Available.Count());

        public int PlannedCost => ReglageMain.PaiementLeMatin ? Routes.SelectMany(r => r.Legs).Select(l => l.Card).Where(c => c != null && !c.Prepaid).Distinct().Sum(c => c.Cost) : Routes.Sum(r => r.Cost);
        // 30 nov. : ce que coûtent les tickets de la main pas encore payés (paiement le matin)
        public int HandCost => Hand.Where(c => c.Kind == CardKind.Transport && !c.Prepaid).Sum(c => c.Cost);
        public int FreeMoney => Money - PlannedCost;
        public int SuieCount => Deck.Count(c => c.Kind == CardKind.Suie);
        public IEnumerable<Traveler> Bench => Waiting.Where(t => t.OnBench);
        public bool CardUsed(Card c) => Routes.Any(r => r.Legs.Any(l => l.Card == c));

        // 30 nov. (Sophie : « quand on améliore un ticket, on améliore tous ceux du même type ») : l'amélioration de chaque type de
        // ticket, appliquée aussi aux tickets de ce type gagnés ensuite (ReglageMain.AmeliorationParType)
        public readonly Dictionary<string, string> TypeMods = new Dictionary<string, string>();
        public Card MakeTransport(TransportData t)
        {
            var c = new Card { Uid = NextUid(), Kind = CardKind.Transport, T = t, Owner = this };
            if (ReglageMain.AmeliorationParType && t != null && TypeMods.TryGetValue(t.cle, out var m)) c.Mods.Add(m);
            return c;
        }
        public Card MakeAction(ActionData a) => new Card { Uid = NextUid(), Kind = CardKind.Action, A = a, Owner = this };
        public Card MakeSuie() => new Card { Uid = NextUid(), Kind = CardKind.Suie };
        public Card MakePrime(string from) => new Card { Uid = NextUid(), Kind = CardKind.Prime, From = from };

        // Ajoute une carte neuve au deck : elle arrive dans la défausse.
        public void Gain(Card c)
        {
            Deck.Add(c);
            if (!ChosenHand) Discard.Add(c);   // main choisie : pas de défausse, la carte est dans le deck, disponible
        }

        // Retire une carte du deck pour toujours, où qu'elle soit.
        public void Remove(Card c)
        {
            bool owned = Deck.Remove(c);
            Draw.Remove(c); Discard.Remove(c); Hand.Remove(c); Peek.Remove(c); Kept.Remove(c); AtRandom.Remove(c); Away.Remove(c);
            if (owned && c.Kind == CardKind.Suie) Futures.SuieRemoved(this);
        }

        public void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // Pioche une carte ; remélange la défausse quand la pioche est vide.
        public Card DrawOne()
        {
            var c = TakeTop();
            if (c == null) return null;
            Hand.Add(c);
            if (c.Kind == CardKind.Prime) Cash(Caisse.Prime, P.primePiochee);
            return c;
        }

        // Prend la carte du dessus de la pioche, sans la mettre en main (remélange la défausse si besoin).
        public Card TakeTop()
        {
            if (Draw.Count == 0)
            {
                if (Discard.Count == 0) return null;
                Draw.AddRange(Discard);
                Discard.Clear();
                Shuffle(Draw);
            }
            var c = Draw[Draw.Count - 1];
            Draw.RemoveAt(Draw.Count - 1);
            return c;
        }

        public Card AddToHand(Card c)
        {
            Hand.Add(c);
            if (c.Kind == CardKind.Prime) Cash(Caisse.Prime, P.primePiochee);
            return c;
        }

        // Le sort d'une famille (ou lignée) pour l'époque suivante : réussi seulement si la personne est arrivée à l'heure.
        public void Settle(Traveler t, string issue)
        {
            if (!t.Family || Fates.ContainsKey(t.Cas.fil)) return;
            Fates[t.Cas.fil] = new Fate { Ok = issue == Issue.ATemps, Text = t.Cas.Texte(issue), Who = t.Who };
        }

        // Choisit le visage d'une personne qui arrive : un dessin de son type (femme, homme, fille, garçon) que personne d'autre
        // dans la salle, sur le banc ou sur un trajet du jour n'a déjà. Faute de mieux : un visage proche, puis n'importe lequel de libre.
        public int AssignFace(Traveler t)
        {
            if (t.Visage > 0) return t.Visage;
            bool eraFaces = !string.IsNullOrEmpty(Era.dossierVisages) && Era.visages != null;   // 30 nov. : les visages de l'époque (1960)
            var v = eraFaces ? Era.visages : (P.visages ?? new VisagesData());
            string type = t.Cas.visage ?? "";
            if (int.TryParse(type, out var fixedFace) && fixedFace >= 1) return t.Visage = fixedFace;
            // (un visage fixé est un dessin de Melissa : il ne réserve rien dans les visages propres à l'époque)
            var reserved = eraFaces ? new HashSet<int>() : new HashSet<int>(Era.cas.Select(c => int.TryParse(c.visage ?? "", out var f) ? f : 0).Where(f => f > 0));
            var used = new HashSet<int>(Waiting.Concat(Transfers).Concat(Routes.SelectMany(r => r.Pax)).Where(o => o != t).Select(o => o.Visage));
            var all = Enumerable.Range(1, Math.Max(1, v.nombre)).ToList();
            var tries = new List<IEnumerable<int>>();
            if (v.Liste(type) != null) tries.Add(v.Liste(type));
            if (v.Proche(type) != null) tries.Add(v.Proche(type));
            if (v.Liste(type) == null) tries.Add(all.Where(n => !v.Enfant(n))); // sans type : plutôt un adulte
            tries.Add(all);
            foreach (var pool in tries)
            {
                // un visage attribué à un dossier précis (Peeters : 11, 26 nov.) n'est pas tiré au hasard pour les autres
                var free = pool.Where(n => n >= 1 && n <= v.nombre && !used.Contains(n) && !reserved.Contains(n)).ToList();
                if (free.Count > 0) return t.Visage = free[Rng.Next(free.Count)];
            }
            // sinon, plutôt un visage réservé (son dossier n'est pas dans la salle) qu'un double
            var spare = all.Where(n => !used.Contains(n)).ToList();
            if (spare.Count > 0) return t.Visage = spare[Rng.Next(spare.Count)];
            var own = v.Liste(type) ?? all; // tout est pris : on accepte un double
            return t.Visage = own[Rng.Next(own.Count)];
        }

        // Une ligne du lundi n'existe pas avant son lundi (ni sur la carte, ni pour poser un ticket) ; une ligne à acheter existe,
        // mais reste fermée tant qu'elle n'est pas achetée. Les deux, une fois ouvertes, sont dans Upgrades.
        public bool EdgeExists(TronconData e) => (e.lundi <= 0 && e.lundiAchat <= 0) || Upgrades.Contains(e.cle);
        public bool EdgeOpen(TronconData e) => (e.amelioration <= 0 && e.lundi <= 0 && e.lundiAchat <= 0) || Upgrades.Contains(e.cle);

        // ---- le lundi et le vendredi (28 nov. soir, Core/Boutique.cs)
        public readonly List<string> Objects = new List<string>();                  // les objets posés sur le bureau, dans l'ordre d'achat
        public readonly Dictionary<string, int> ObjectUsed = new Dictionary<string, int>(); // objet « une fois par jour » → jour d'usage
        public bool HasObject(string o) => Objects.Contains(o);
        public bool ObjectReady(string o) => HasObject(o) && !(ObjectUsed.TryGetValue(o, out var d) && d == Day);
        public readonly List<Proposal> Proposals = new List<Proposal>();             // les 3 propositions du lundi ou du vendredi
        public AmeliorationData PendingUpgrade;                                      // achetée, le joueur choisit son ticket
        public bool WeekSmoked;                                                      // un départ a fumé cette semaine (Balance)
        public readonly List<(string name, int price)> Purchases = new List<(string name, int price)>();   // « Caisse en fer : −10 F » (le registre)
        public List<CasData> Tomorrow;                                               // Courrier de la veille : les cas du lendemain

    }

    // « Choisir sa main » (28 nov., 1840, réglage d'époque mainChoisie) : les valeurs de la règle, à un seul endroit.
    public static class ReglageMain
    {
        public static int Taille = 4;          // RÉGLAGE : cartes dans la main (29 nov. : 4, avant 5)
        public static int SuieParHasard = 1;   // RÉGLAGE : nombre de Suie pour une carte tirée au hasard (1 Suie = 1 carte)
        // RÉGLAGE (30 nov., Sophie) : un ticket parti ne revient qu'au premier matin de la semaine suivante (false : le lendemain de son arrivée)
        public static bool RetourFinSemaine = true;
        // RÉGLAGE (30 nov., Sophie : « toujours 1 ») : un ticket qui fume donne 1 Suie par trajet, quelle que soit sa fumée (false : sa fumée)
        public static bool SuieUneParTrajet = true;
        // RÉGLAGE (30 nov., Sophie : « on paie avant le début de la journée, quitte à être remboursé ; on gagne de l'argent quand
        // la personne arrive ») : les frais des tickets choisis se paient à l'ouverture du guichet, ceux qui ne sont pas partis sont
        // remboursés le soir ; le billet de chaque voyageur est encaissé à son arrivée (false : frais et billet au départ)
        public static bool PaiementLeMatin = true;
        // RÉGLAGE (30 nov., Sophie) : une amélioration vaut pour tous les tickets du même type, ceux du deck et ceux gagnés ensuite
        public static bool AmeliorationParType = true;
    }
}
