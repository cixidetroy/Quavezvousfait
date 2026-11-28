using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BureauCarbone.Sim
{
    // Simulateur d'équilibrage de 1840 : les vraies règles du jeu (Scripts/Core), jouées par le robot des tests, hors d'Unity.
    public class Stats
    {
        public int Games;
        public double Presented, OnTime, Late, Refused, Astray, Lost, Money, Suie;
        public readonly Dictionary<string, int> CardLegs = new Dictionary<string, int>();     // tronçons posés par type de ticket
        public readonly Dictionary<string, int> CardSeats = new Dictionary<string, int>();    // places offertes
        public readonly Dictionary<string, int> CardPax = new Dictionary<string, int>();      // places occupées
        public readonly Dictionary<string, int[]> City = new Dictionary<string, int[]>();     // ville → [présentés, à l'heure, en retard, ratés]
        public readonly Dictionary<string, int> Ledger = new Dictionary<string, int>();      // la caisse, par nature

        public static void Add(Dictionary<string, int> d, string k, int n) { d.TryGetValue(k, out var v); d[k] = v + n; }

        public string Line(string name) =>
            string.Format("{0,-34} {1,4:0}% à l'heure  {2,4:0}% servis  {3,5:0.0} F  {4,4:0.0} Suie  {5,4:0.0} voyageurs  {6,4:0.0} refusés",
                name, 100 * OnTime / Presented, 100 * (OnTime + Late) / Presented, Money / Games, Suie / Games, Presented / Games, Refused / Games);
    }

    public static class Program
    {
        public static string JsonPath;

        public static GameData Load()
        {
            var d = GameDataLoader.Parse(File.ReadAllText(JsonPath), out var warnings);
            if (warnings.Count > 0) Console.WriteLine("avertissements : " + string.Join(" / ", warnings));
            return d;
        }

        // Joue « games » parties avec la variante « tweak » appliquée aux données.
        public static Stats Run(Action<EpoqueData, GameData> tweak, int games = 200, Func<int, Robot> robot = null)
        {
            var st = new Stats { Games = games };
            var baseJson = File.ReadAllText(JsonPath);
            for (int seed = 1; seed <= games; seed++)
            {
                var d = GameDataLoader.Parse(baseJson, out _);
                var era = d.Epoque("1840");
                tweak?.Invoke(era, d);
                var s = DayFlow.NewGame(d, "1840", "Le bureau", era.familles.ToDictionary(f => f.cle, f => "ok"), seed);
                var r = robot != null ? robot(seed) : new Robot();
                r.Play(s, st);
                if (s.Phase != Phase.End) throw new Exception("partie non finie, graine " + seed);
                st.Presented += s.Presented.Count;
                st.OnTime += s.Delivered; st.Late += s.Late; st.Refused += s.Refused; st.Astray += s.Astray; st.Lost += s.Lost;
                st.Money += s.Money; st.Suie += s.SuieCount;
                foreach (var kv in s.Ledger) Stats.Add(st.Ledger, kv.Key, kv.Value);
                foreach (var kv in s.Outcomes)
                {
                    var cas = era.cas.FirstOrDefault(c => c.cle == kv.Key);
                    if (cas == null) continue;
                    string city = (r.Origin != null && r.Origin.TryGetValue(cas.cle, out var o) ? o + "→" : "") + cas.ville;
                    if (!st.City.TryGetValue(city, out var a)) st.City[city] = a = new int[4];
                    a[0]++;
                    if (kv.Value == Issue.ATemps) a[1]++; else if (kv.Value == Issue.EnRetard) a[2]++; else a[3]++;
                }
            }
            return st;
        }

        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            JsonPath = args[0];
            Experiments.All(args.Length > 1 ? args[1] : "base");
        }
    }
}
