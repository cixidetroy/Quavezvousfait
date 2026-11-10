using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    public class LogEntry
    {
        public string Title, From, Label, Result;
        public bool Auto;   // 2020 : le client a choisi à ta place
        public bool Lost;   // le bureau a fermé avant ta réponse
    }

    public class Stain
    {
        public float X, Y, R;
        public string Era;
    }

    // L'état du monde à la fin d'une époque (mini-cartes de la transition et de la fin).
    public class EraSnapshot
    {
        public string Era;
        public int Monde;
        public int Palier;
        public List<Stain> Stains;
    }

    // Les règles d'une partie, sans Unity : testable seule.
    public class GameSession
    {
        public readonly TreeData Data;
        public PlayerState State;
        public int EraIndex = -1;
        public readonly HashSet<string> Seen = new HashSet<string>();
        public readonly HashSet<string> Deferred = new HashSet<string>();
        public readonly List<string> History = new List<string>();
        public readonly List<LogEntry> EraLog = new List<LogEntry>();
        public readonly List<Trip> Trips = new List<Trip>();
        public readonly List<Stain> Stains = new List<Stain>(); // traces qui s'accumulent d'une époque à l'autre
        public readonly List<EraSnapshot> Snapshots = new List<EraSnapshot>();
        public int Processed;
        public int EraStartMoney;
        public int LastDelta;
        public float MapT; // temps de la carte : jours (1840, 1960) ou heures (2020)

        readonly Random rng;

        public GameSession(TreeData data, int seed = 0)
        {
            Data = data;
            rng = seed == 0 ? new Random() : new Random(seed);
            State = new PlayerState(data.config);
        }

        public string Era => EraIndex >= 0 && EraIndex < Eras.Order.Length ? Eras.Order[EraIndex] : null;
        public EraInfo Info => Eras.Get(Era);
        public bool HasNextEra => EraIndex < Eras.Order.Length - 1;
        public int Palier => State.Palier;
        public int EraGain => State.argent - EraStartMoney;

        public void StartEra(int index)
        {
            EraIndex = index;
            Processed = 0;
            MapT = 0;
            LastDelta = 0;
            EraStartMoney = State.argent;
            Trips.Clear();
            EraLog.Clear();
            Deferred.Clear();
        }

        public DossierData NextDossier()
        {
            var d = DossierSelector.Next(Data, Era, State, Seen, Processed, Deferred);
            if (d == null && Deferred.Count > 0)
            {
                // Plus rien d'autre : les dossiers gardés pour plus tard reviennent.
                Deferred.Clear();
                d = DossierSelector.Next(Data, Era, State, Seen, Processed);
            }
            return d;
        }

        public void Defer(DossierData d) => Deferred.Add(d.id);

        public void Choose(DossierData d, int optionIndex, bool auto, float sentTime)
        {
            var o = d.options[optionIndex];
            State.Apply(o);
            Seen.Add(d.id);
            Deferred.Remove(d.id);
            Processed++;
            LastDelta = o.argent;
            History.Add(Era + " · " + d.title + " → " + o.label + (auto ? " (sans réponse)" : ""));
            EraLog.Add(new LogEntry { Title = d.title, From = d.from, Label = o.label, Result = o.result, Auto = auto });

            var type = Transport.Classify(o.label);
            if (type != TransportType.None && Eras.Routes.TryGetValue(d.id, out var route))
            {
                Trips.Add(new Trip
                {
                    DossierId = d.id, Title = d.title, From = route[0], To = route[1], Type = type,
                    Duration = Transport.Duration(Era, type, o.label, d.id), Sent = sentTime, Monde = o.monde
                });
            }
        }

        public void MarkLost(DossierData d)
        {
            Seen.Add(d.id);
            Deferred.Remove(d.id);
            EraLog.Add(new LogEntry { Title = d.title, From = d.from, Label = "Reporté", Result = "Le bureau a fermé avant ta réponse.", Lost = true });
        }

        // Les dossiers gardés pour plus tard et jamais repris sont perdus à la fermeture.
        public void LoseDeferred()
        {
            foreach (var id in Deferred.ToList())
            {
                var d = Data.dossiers.FirstOrDefault(x => x.id == id);
                if (d != null) MarkLost(d);
            }
            Deferred.Clear();
        }

        // Le client qui choisit à ta place prend l'option la plus polluante.
        public static int WorstOption(DossierData d)
        {
            int best = 0;
            for (int i = 1; i < d.options.Count; i++)
                if (d.options[i].monde > d.options[best].monde) best = i;
            return best;
        }

        // Fait arriver les voyages et pose les taches des voyages très polluants.
        public void UpdateTrips()
        {
            foreach (var t in Trips)
            {
                if (t.Arrived || t.Progress(MapT) < 1f) continue;
                t.Arrived = true;
                if (t.Monde >= 3 && !t.Stained && Eras.Cities.TryGetValue(t.To, out var p))
                {
                    t.Stained = true;
                    Stains.Add(new Stain
                    {
                        X = p.x + (float)(rng.NextDouble() * 10 - 5),
                        Y = p.y + (float)(rng.NextDouble() * 10 - 5),
                        R = 5 + t.Monde * 1.3f,
                        Era = Era
                    });
                }
            }
        }

        public void TakeSnapshot()
        {
            Snapshots.Add(new EraSnapshot { Era = Era, Monde = State.monde, Palier = Palier, Stains = new List<Stain>(Stains) });
        }

        public EraSnapshot LastSnapshot => Snapshots.Count > 0 ? Snapshots[Snapshots.Count - 1] : null;

        public float LastArrival => Trips.Count == 0 ? 0 : Trips.Max(t => t.ArrivalTime);

        public FinData PickFin() => DossierSelector.PickFin(Data, State);

        public string KidsLine()
        {
            int e = State.enfants;
            return Info.Kids[e >= 7 ? 2 : e >= 4 ? 1 : 0];
        }

        public bool WideMap => Trips.Any(t => t.From == "chi" || t.To == "nyc");
    }
}
