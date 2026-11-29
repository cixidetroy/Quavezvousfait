using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone.Sim
{
    public static class Experiments
    {
        const int N = 150;

        static TransportData T(EpoqueData e, string k) => e.transports.First(x => x.cle == k);
        static void Deck(EpoqueData e, params string[] cards) { var d = e.decks.First(); d.cartes = cards.ToList(); }
        static void Len(EpoqueData e, string cle, int n) { var t = e.troncons.FirstOrDefault(x => x.cle == cle); if (t != null) t.longueur = n; }

        // Sans Messager : il sort du deck (remplacé) et du tirage (comptoir du soir, atelier).
        static void NoMessager(EpoqueData e, params string[] replace)
        {
            var d = e.decks.First();
            var cards = d.cartes.ToList();
            int i = 0;
            for (int k = 0; k < cards.Count; k++) if (cards[k] == "messager") cards[k] = replace[Math.Min(i++, replace.Length - 1)];
            d.cartes = cards;
            e.transports.RemoveAll(x => x.cle == "messager");
        }

        public static void All(string set)
        {
            switch (set)
            {
                case "base":
                    Show("tel quel · robot des tests", Program.Run(null, N));
                    Show("tel quel · joueur attentif", Program.Run(null, N, seed => new Joueur(seed)));
                    break;
                case "messager":
                    Show("sans messager (→ 2 cavaliers)", Program.Run((e, d) => NoMessager(e, "cavalier", "cavalier"), N, seed => new Joueur(seed)));
                    Show("sans messager (→ cavalier + malle-poste)", Program.Run((e, d) => NoMessager(e, "cavalier", "malle"), N, seed => new Joueur(seed)));
                    Show("sans messager (→ cavalier + diligence)", Program.Run((e, d) => NoMessager(e, "cavalier", "diligence"), N, seed => new Joueur(seed)));
                    break;
                default:
                    if (set.StartsWith("succ:"))
                    {
                        string city = set.Substring(5);
                        Show("succursale à " + city, Program.Run(null, N, seed => new Joueur(seed) { Branch = city }));
                    }
                    else if (set.StartsWith("near:"))
                    {
                        string city = set.Substring(5);
                        Show("succursale de proximité à " + city, Program.Run(null, N, seed => new Joueur(seed) { Branch = city, Near = true, Part = 1 }));
                    }
                    else if (set.StartsWith("p5near:"))
                    {
                        string city = set.Substring(7);
                        Show("P5 + succursale de proximité à " + city, Program.Run((e, d) => Proposals.Proposition(e, 1, 6, d), N, seed => new Joueur(seed) { Branch = city, Near = true, Part = 1 }));
                    }
                    else if (set.StartsWith("gt-"))
                    {
                        // 29 nov. : le grand test d'équilibrage (GrandTest.cs, GrandTestJeux.cs)
                        if (!GrandTest.Run(set)) Console.WriteLine("jeu inconnu : " + set);
                    }
                    else if (set.StartsWith("ressenti") || set.StartsWith("main") || set == "troncon" || set == "argent")
                        Ressentis.Run(set);
                    else if (set.StartsWith("prop"))
                        Proposals.Run(set);
                    break;
            }
        }

        public static void Show(string name, Stats st)
        {
            Console.WriteLine(st.Line(name));
            Console.WriteLine("  caisse par partie : " + string.Join(", ", st.Ledger.OrderBy(k => k.Key).Select(k => k.Key + " " + (k.Value / (double)st.Games).ToString("+0;-0"))));
            Console.WriteLine("  tickets (tronçons posés par partie · remplissage) :");
            foreach (var k in st.CardLegs.Keys.OrderByDescending(k => st.CardLegs[k]))
            {
                st.CardSeats.TryGetValue(k, out var seats); st.CardPax.TryGetValue(k, out var pax);
                Console.WriteLine(string.Format("    {0,-10} {1,5:0.0} tronçons  {2,4:0}% des places", k, st.CardLegs[k] / (double)st.Games, seats > 0 ? 100.0 * pax / seats : 0));
            }
            Console.WriteLine("  destinations (présentés par partie · à l'heure · en retard · ratés) :");
            foreach (var kv in st.City.OrderBy(k => k.Key))
                Console.WriteLine(string.Format("    {0,-10} {1,4:0.0}  {2,4:0}%  {3,4:0}%  {4,4:0}%", kv.Key, kv.Value[0] / (double)st.Games,
                    100.0 * kv.Value[1] / kv.Value[0], 100.0 * kv.Value[2] / kv.Value[0], 100.0 * kv.Value[3] / kv.Value[0]));
            Console.WriteLine();
        }
    }

    public static class Proposals
    {
        const int N = 150;
        static TransportData T(EpoqueData e, string k) => e.transports.First(x => x.cle == k);
        static CasData C(EpoqueData e, string id) => e.cas.First(x => x.id == id);
        static void Len(EpoqueData e, string cle, int n) { foreach (var t in e.troncons.Where(x => x.cle == cle)) t.longueur = n; }
        static void Set(TransportData t, int vit, int pl, int cout) { t.vitesse = vit; t.places = pl; t.cout = cout; }

        // P1, la carte : les trajets trop longs pour leurs délais
        public static void Carte(EpoqueData e)
        {
            Len(e, "gan-ost-r", 2);   // Ostende : 3 → 2 par la route depuis Gand
            Len(e, "anv-lon-s", 2);   // Londres : 3 → 2 depuis Anvers
            Len(e, "lil-par-r", 4);   // Paris : 5 → 4 depuis Lille
        }

        // P2, les demandes : places et délais impossibles avec les tickets
        public static void Demandes(EpoqueData e)
        {
            C(e, "D06").places = 4;    // 6 places : seul le train les avait
            C(e, "D10").fenetre = 2;   // 3 places pour Gand en 1 jour : impossible avec la diligence
            C(e, "D04").fenetre = 4; C(e, "D05").fenetre = 4; C(e, "D15").fenetre = 5;   // Londres : un jour de plus
        }

        // P3, les tickets sans messager : le cavalier devient le rapide léger, la malle-poste le moyen, la diligence le lent chargé
        public static void SansMessager(EpoqueData e)
        {
            Set(T(e, "cavalier"), 3, 1, 3);
            Set(T(e, "malle"), 2, 2, 3);
            Set(T(e, "diligence"), 1, 4, 2);
            Set(T(e, "voilier"), 2, 4, 3);
            Set(T(e, "vapeur"), 3, 6, 2);
            T(e, "malle").rarete = "commune";
            e.transports.RemoveAll(x => x.cle == "messager");
            e.decks.First().cartes = new List<string> { "cavalier", "cavalier", "malle", "malle", "voilier", "diligence", "?rare", "?telegraphe|portevoix|express" };
        }

        // P3b, on garde le messager, le cavalier devient le ticket bon marché
        public static void CavalierBonMarche(EpoqueData e)
        {
            Set(T(e, "cavalier"), 2, 1, 1);
            Set(T(e, "diligence"), 1, 4, 2);
            Set(T(e, "voilier"), 2, 4, 3);
        }

        // P4, l'argent compte : moins d'argent du matin
        public static void ArgentSerre(EpoqueData e, GameData d) { d.parametres.argentMatin = 2; }

        // P5, la proposition : sans messager, le cavalier devient le rapide ; la malle-poste le moyen ; le voilier reste lent
        public static void Proposition(EpoqueData e, int voilierVitesse = 1, int matin = 6, GameData d = null)
        {
            Carte(e); Demandes(e);
            Set(T(e, "cavalier"), 3, 1, 3);
            Set(T(e, "malle"), 2, 2, 2);
            Set(T(e, "diligence"), 1, 4, 2);
            Set(T(e, "voilier"), voilierVitesse, 4, 2);
            Set(T(e, "vapeur"), 2, 6, 2);
            Set(T(e, "train"), 3, 6, 2);
            T(e, "malle").rarete = "commune"; T(e, "diligence").rarete = "commune";
            e.transports.RemoveAll(x => x.cle == "messager");
            e.decks.First().cartes = new List<string> { "cavalier", "cavalier", "malle", "malle", "voilier", "voilier", "?rare", "?telegraphe|portevoix|express" };
            Len(e, "bru-anv-s", 1);   // le canal Bruxelles–Anvers : 2 → 1 (Londres par Anvers en 3)
            if (d != null) d.parametres.argentMatin = matin;
        }

        public static void P6(EpoqueData e, GameData d)
        {
            Proposition(e, 1, 6, d);
            Set(T(e, "vapeur"), 2, 4, 2);
            Set(T(e, "train"), 3, 6, 3);
        }

        public static void Run(string set)
        {
            switch (set)
            {
                case "prop":
                    Experiments.Show("P1 carte", Program.Run((e, d) => Carte(e), N, s => new Joueur(s)));
                    Experiments.Show("P1 + P2 demandes", Program.Run((e, d) => { Carte(e); Demandes(e); }, N, s => new Joueur(s)));
                    break;
                case "prop3":
                    Experiments.Show("P1 + P2 + P3 sans messager", Program.Run((e, d) => { Carte(e); Demandes(e); SansMessager(e); }, N, s => new Joueur(s)));
                    Experiments.Show("P1 + P2 + P3b cavalier à 1 F", Program.Run((e, d) => { Carte(e); Demandes(e); CavalierBonMarche(e); }, N, s => new Joueur(s)));
                    break;
                case "prop5":
                    Experiments.Show("P5 proposition (voilier 1, matin 6)", Program.Run((e, d) => Proposition(e, 1, 6, d), N, s => new Joueur(s)));
                    Experiments.Show("P5 avec voilier 2", Program.Run((e, d) => Proposition(e, 2, 6, d), N, s => new Joueur(s)));
                    break;
                case "prop5m":
                    Experiments.Show("P5 avec matin 3", Program.Run((e, d) => Proposition(e, 1, 3, d), N, s => new Joueur(s)));
                    Experiments.Show("P5 · robot des tests", Program.Run((e, d) => Proposition(e, 1, 6, d), N));
                    break;
                case "prop6":
                    Experiments.Show("P6 = P5, vapeur 4 places, train 3 F", Program.Run((e, d) => P6(e, d), N, s => new Joueur(s)));
                    Experiments.Show("P6 · robot des tests", Program.Run((e, d) => P6(e, d), N));
                    break;
                case "prop6s":
                    Experiments.Show("P6 + succursale de proximité à Anvers", Program.Run((e, d) => P6(e, d), N, s => new Joueur(s) { Branch = "anv", Near = true, Part = 1 }));
                    Experiments.Show("P6 + succursale de proximité à Ostende", Program.Run((e, d) => P6(e, d), N, s => new Joueur(s) { Branch = "ost", Near = true, Part = 1 }));
                    break;
                case "prop6l":
                    Experiments.Show("P6 + succursale de proximité à Liège", Program.Run((e, d) => P6(e, d), N, s => new Joueur(s) { Branch = "lie", Near = true, Part = 1 }));
                    Experiments.Show("P6 + succursale au hasard (1/3) à Anvers", Program.Run((e, d) => P6(e, d), N, s => new Joueur(s) { Branch = "anv" }));
                    break;
                case "prop4":
                    Experiments.Show("P1 + P2 + P3 + P4 argent serré", Program.Run((e, d) => { Carte(e); Demandes(e); SansMessager(e); ArgentSerre(e, d); }, N, s => new Joueur(s)));
                    Experiments.Show("tel quel + P4 argent serré", Program.Run((e, d) => ArgentSerre(e, d), N, s => new Joueur(s)));
                    break;
            }
        }
    }
}
