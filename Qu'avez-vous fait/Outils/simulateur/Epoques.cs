using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// 30 nov. (nuit) : les trois époques jouées par les 5 robots du grand test, avec les règles de 1840 partout.
// 1) À la suite : 1840, puis le monde de 1960 où mène la partie, puis le monde de 2020 (l'argent et le deck passent).
// 2) Chaque monde seul (1960 : 3 mondes ; 2020 : 9 mondes et leurs origines), en partant de zéro.
// Rien n'est écrit sous Assets/ : seulement des mesures. Lancer : sim-epoques.exe <json> <parties par robot>
namespace BureauCarbone.Sim
{
    public static class EpoquesMain
    {
        class Ligne
        {
            public string Cle;
            public readonly List<Partie> Parties = new List<Partie>();
            public readonly List<int> ArgentDebut = new List<int>();
        }

        static readonly Dictionary<string, Ligne> lignes = new Dictionary<string, Ligne>();
        static readonly object verrou = new object();

        static void Note(string cle, Partie p, int argentDebut)
        {
            lock (verrou)
            {
                if (!lignes.TryGetValue(cle, out var l)) lignes[cle] = l = new Ligne { Cle = cle };
                l.Parties.Add(p); l.ArgentDebut.Add(argentDebut);
            }
        }

        public static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Program.JsonPath = args[0];
            int n = args.Length > 1 ? int.Parse(args[1]) : 60;
            var d = GameDataLoader.Parse(File.ReadAllText(Program.JsonPath), out var warnings);
            foreach (var w in warnings) Console.WriteLine("avertissement : " + w);
            var robots = Mesures.Robots;

            // 1) les trois époques à la suite
            foreach (var st in robots)
                Parallel.For(0, n, i =>
                {
                    int seed = i + 1;
                    var era = d.Epoque("1840");
                    var s = DayFlow.NewGame(d, "1840", "Le bureau", era.familles.ToDictionary(f => f.cle, f => "ok"), seed);
                    int a0 = s.Money;
                    var p = new Agent(st).Play(s, seed);
                    Note("suite|1840|" + Agent.Nom(st), p, a0);
                    for (int k = 0; k < 2; k++)
                    {
                        s = DayFlow.NextEra(d, s, seed * 7 + k);
                        a0 = s.Money;
                        p = new Agent(st).Play(s, seed);
                        Note("suite|" + s.Era.id + " " + (s.Monde?.nom ?? s.Era.monde) + (s.Era.id == "2020" ? " (depuis " + s.Origin + ")" : "") + "|" + Agent.Nom(st), p, a0);
                    }
                });

            // 2) chaque monde seul
            foreach (var era in new[] { "1960", "2020" })
            {
                var e = d.Epoque(era);
                foreach (var m in e.mondes)
                    foreach (var o in string.IsNullOrEmpty(m.origines) ? new[] { (string)null } : m.origines.Split('|'))
                        foreach (var st in robots)
                            Parallel.For(0, n, i =>
                            {
                                var s = DayFlow.NewGame(d, era, "Le bureau", new Dictionary<string, string>(), i + 1, m.cle, o);
                                int a0 = s.Money;
                                var p = new Agent(st).Play(s, i + 1);
                                Note("seul|" + era + " " + m.nom + (o != null ? " (depuis " + o + ")" : "") + "|" + Agent.Nom(st), p, a0);
                            });
            }

            Ecrire(args.Length > 2 ? args[2] : "epoques.md");
        }

        static double Moy(IEnumerable<double> v) => v.Any() ? v.Average() : 0;

        static void Ecrire(string chemin)
        {
            var sb = new StringBuilder();
            void O(string t = "") { sb.AppendLine(t); Console.WriteLine(t); }
            O("# Les trois époques jouées par les robots (30 nov., nuit)");
            O();
            O("Règles de 1840 partout (un ticket = un tronçon). Billets de 2020 : ceux de test (2 F par place). Par ligne : moyenne par partie.");
            O();
            foreach (var mode in new[] { "suite", "seul" })
            {
                O(mode == "suite" ? "## 1. Les trois époques à la suite (l'argent et le deck passent)" : "## 2. Chaque monde seul (partie neuve)");
                O();
                O("| Époque et monde | Robot | Parties | Argent au début | Argent à la fin | Billets | Frais | Achats | À l'heure | En retard | Refus subis | Refus choisis | Suie à la fin | Blocages | dont faute d'argent |");
                O("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
                foreach (var l in lignes.Values.Where(x => x.Cle.StartsWith(mode + "|")).OrderBy(x => x.Cle))
                {
                    var k = l.Cle.Split('|');
                    var g = l.Parties;
                    double pres = g.Sum(p => p.Presentes);
                    string Pct(double a) => pres <= 0 ? "–" : (100.0 * a / pres).ToString("0") + " %";
                    double Led(Partie p, string key) => p.Ledger.TryGetValue(key, out var v) ? v : 0;
                    O("| " + k[1] + " | " + k[2] + " | " + g.Count
                        + " | " + Moy(l.ArgentDebut.Select(x => (double)x)).ToString("0") + " F"
                        + " | " + Moy(g.Select(p => (double)p.ArgentFin)).ToString("0") + " F"
                        + " | " + Moy(g.Select(p => Led(p, Caisse.Billets))).ToString("0")
                        + " | " + Moy(g.Select(p => Led(p, Caisse.Frais))).ToString("0")
                        + " | " + Moy(g.Select(p => (double)p.Depense)).ToString("0")
                        + " | " + Pct(g.Sum(p => p.AHeure)) + " | " + Pct(g.Sum(p => p.Retard))
                        + " | " + Moy(g.Select(p => (double)p.RefusSubi)).ToString("0.0") + " | " + Moy(g.Select(p => (double)p.RefusChoisi)).ToString("0.0")
                        + " | " + Moy(g.Select(p => (double)p.SuieFin)).ToString("0.0")
                        + " | " + Moy(g.Select(p => (double)p.Blocage.Sum())).ToString("0.0") + " | " + Moy(g.Select(p => (double)p.BlocageArgent)).ToString("0.0") + " |");
                }
                O();
            }
            File.WriteAllText(chemin, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
