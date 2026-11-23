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

        public string Name => Kind == CardKind.Transport ? T.nom : Kind == CardKind.Action ? A.nom : Kind == CardKind.Suie ? "Suie" : "Prime";
        public int Cost => Kind == CardKind.Transport ? T.cout : Kind == CardKind.Action ? A.cout : 0;
        public bool Playable => Kind == CardKind.Transport || Kind == CardKind.Action;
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
    }

    public class Route
    {
        public int Id;
        public int Color; // indice dans la palette de l'époque
        public readonly List<Leg> Legs = new List<Leg>();
        public readonly List<Traveler> Pax = new List<Traveler>();

        public List<string> Cities()
        {
            var c = new List<string> { "bru" };
            foreach (var l in Legs) c.Add(l.To);
            return c;
        }

        public string End => Legs.Count > 0 ? Legs[Legs.Count - 1].To : "bru";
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
        // Parti le soir du jour T0 : un trajet d'un jour arrive le soir même (la nuit compte pour ce jour-là),
        // un trajet de n jours arrive le jour T0 + n − 1. Les nuits de pause comptent.
        public int ArrivalDay => T0 + Total - 1;

        // Tronçon en cours et avancée (0..1) après « elapsed » jours de route.
        public int LegAt(float elapsed, out float progress)
        {
            float rest = elapsed;
            for (int i = 0; i < Legs.Count; i++)
            {
                var d = System.Math.Max(1, Legs[i].Days);
                if (rest < d || i == Legs.Count - 1) { progress = System.Math.Max(0f, System.Math.Min(1f, rest / d)); return i; }
                rest -= d;
            }
            progress = 1; return Legs.Count - 1;
        }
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
    public enum Phase { Day, Evening, Deck, End }

    public class Result
    {
        public bool Ok;
        public string Message;
        public static Result Yes(string m = null) => new Result { Ok = true, Message = m };
        public static Result No(string m) => new Result { Ok = false, Message = m };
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
        public bool ShopOpen;      // le comptoir est ouvert (le soir sans calendrier, le jeudi avec)
        public readonly List<Offer> Shop = new List<Offer>();
        public readonly List<string> Night = new List<string>(); // ce qui s'est passé ce soir

        public int Delivered, Late, Astray, Refused, Lost; // à l'heure, en retard, mauvaise ville, refusés, repartis seuls
        int uid;

        // À enregistrer pour le niveau 2 (proto v2) : ce qui est arrivé à chaque cas, les départs vers l'étranger, le monde de 1960.
        public readonly Dictionary<string, string> Outcomes = new Dictionary<string, string>(); // clé du cas → une des Issue
        public int ForeignServed;
        public string World;   // pollution, etranger, sinon (null : pas encore choisi)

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
        public int NextOpenDay(int after) { foreach (var d in OpenDays) if (d > after) return d; return -1; }
        public int PlannedCost => Routes.Sum(r => r.Cost);
        public int FreeMoney => Money - PlannedCost;
        public int SuieCount => Deck.Count(c => c.Kind == CardKind.Suie);
        public IEnumerable<Traveler> Bench => Waiting.Where(t => t.OnBench);
        public bool CardUsed(Card c) => Routes.Any(r => r.Legs.Any(l => l.Card == c));

        public Card MakeTransport(TransportData t) => new Card { Uid = NextUid(), Kind = CardKind.Transport, T = t };
        public Card MakeAction(ActionData a) => new Card { Uid = NextUid(), Kind = CardKind.Action, A = a };
        public Card MakeSuie() => new Card { Uid = NextUid(), Kind = CardKind.Suie };
        public Card MakePrime(string from) => new Card { Uid = NextUid(), Kind = CardKind.Prime, From = from };

        // Ajoute une carte neuve au deck : elle arrive dans la défausse.
        public void Gain(Card c)
        {
            Deck.Add(c);
            Discard.Add(c);
        }

        // Retire une carte du deck pour toujours, où qu'elle soit.
        public void Remove(Card c)
        {
            Deck.Remove(c); Draw.Remove(c); Discard.Remove(c); Hand.Remove(c);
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
            if (Draw.Count == 0)
            {
                if (Discard.Count == 0) return null;
                Draw.AddRange(Discard);
                Discard.Clear();
                Shuffle(Draw);
            }
            var c = Draw[Draw.Count - 1];
            Draw.RemoveAt(Draw.Count - 1);
            Hand.Add(c);
            if (c.Kind == CardKind.Prime) Money += P.primePiochee;
            return c;
        }

        // Le sort d'une famille (ou lignée) pour l'époque suivante : réussi seulement si la personne est arrivée à l'heure.
        public void Settle(Traveler t, string issue)
        {
            if (!t.Family || Fates.ContainsKey(t.Cas.fil)) return;
            Fates[t.Cas.fil] = new Fate { Ok = issue == Issue.ATemps, Text = t.Cas.Texte(issue), Who = t.Who };
        }

        public bool EdgeOpen(TronconData e) => e.amelioration <= 0 || Upgrades.Contains(e.cle);
    }
}
