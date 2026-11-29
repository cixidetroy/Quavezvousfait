using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

// Le grand test d'équilibrage de 1840 (29 nov.) : les variantes (appliquées en mémoire) et les jeux d'essai, bloc par bloc.
// Lancer : Outils/simulateur/sim.exe Assets/BureauCarbone/Resources/bureau-carbone-v0.json <jeu>
//   gt-etat (bloc 0), gt-verif, gt-ref (bloc 3), gt-delais (bloc 4), gt-essais (bloc 5), gt-rythme (bloc 6), gt-argent (bloc 7),
//   gt-carte, gt-tickets, gt-lignes (bloc 8), gt-cascade (bloc 9), gt-reglages (bloc 10).
// Les résultats vont dans Outils/simulateur/resultats/ (un .txt lisible et des .csv par jeu). GT_N=30 : essai rapide.
namespace BureauCarbone.Sim
{
    public static class GrandTest
    {
        internal static CasData C(EpoqueData e, string id) => e.cas.First(x => x.id == id);
        internal static TransportData T(EpoqueData e, string k) => e.transports.First(x => x.cle == k);
        internal static Action<EpoqueData, GameData> Plus(params Action<EpoqueData, GameData>[] a) => (e, d) => { foreach (var f in a) f?.Invoke(e, d); };

        // ---------------------------------------------------------------- bloc 4 : les profils de délais

        // Les 5 urgences gardées à 1 jour : le médecin, l'institutrice (le jour même), l'avocat et Madeleine, le baron.
        public static readonly string[] Urgents = { "D01", "D10", "D19", "D20", "D25" };

        // B : un jour de plus partout, sauf les 5 urgents.
        public static void ProfilB(EpoqueData e, GameData d) { foreach (var c in e.cas.Where(c => !Urgents.Contains(c.id))) c.fenetre++; }

        // E : tous les délais doublés, sauf les 5 urgents.
        public static void ProfilE(EpoqueData e, GameData d) { foreach (var c in e.cas.Where(c => !Urgents.Contains(c.id))) c.fenetre *= 2; }

        // C : selon la distance. Anvers, Gand : 2 jours (3 pour un groupe ou pour Paul) ; Namur, Lille, Liège : 3 jours (4 pour un
        // groupe) ; Ostende : 4 jours (5 pour un groupe) ; Paris, Londres : 6 à 10 jours, les groupes ont le plus de temps.
        public static readonly Dictionary<string, int> DelaisC = new Dictionary<string, int>
        {
            ["D02"] = 2, ["D03"] = 2, ["D12"] = 2, ["D27"] = 2, ["D06"] = 3, ["D11"] = 3,
            ["D07"] = 3, ["D23"] = 3, ["D29"] = 3, ["D24"] = 3, ["D21"] = 3, ["D17"] = 3, ["D22"] = 3, ["D26"] = 3, ["D18"] = 4,
            ["D16"] = 4, ["D28"] = 4, ["D14"] = 5,
            ["D13"] = 10, ["D08"] = 7, ["D09"] = 6, ["D04"] = 8, ["D05"] = 6, ["D15"] = 9,
        };
        public static void ProfilC(EpoqueData e, GameData d) { foreach (var kv in DelaisC) C(e, kv.Key).fenetre = kv.Value; }

        // D : trois sortes. 10 urgents (1 à 2 jours), 10 normaux (3 à 4 jours), 9 patients (6 à 10 jours : les groupes et les
        // villes lointaines). Les patients viennent en semaine 1 ou 2 : le jeu n'a pas de champ « semaines 1 et 2 », seulement
        // « semaine » (cette semaine-là, et forcément) ; chaque patient reçoit donc sa semaine.
        public static readonly Dictionary<string, int> DelaisD = new Dictionary<string, int>
        {
            ["D02"] = 2, ["D03"] = 2, ["D12"] = 2, ["D27"] = 2, ["D07"] = 2,
            ["D11"] = 3, ["D21"] = 3, ["D23"] = 3, ["D17"] = 3, ["D24"] = 3, ["D26"] = 3, ["D22"] = 4, ["D16"] = 4, ["D29"] = 4, ["D28"] = 4,
            ["D13"] = 10, ["D04"] = 8, ["D15"] = 9, ["D08"] = 7, ["D09"] = 6, ["D05"] = 6, ["D06"] = 6, ["D14"] = 6, ["D18"] = 7,
        };
        public static readonly Dictionary<string, int> SemainesD = new Dictionary<string, int>
        {
            ["D13"] = 1, ["D04"] = 1, ["D08"] = 1, ["D14"] = 1, ["D05"] = 2, ["D09"] = 2, ["D06"] = 2, ["D15"] = 2, ["D18"] = 2,
        };
        public static void ProfilD(EpoqueData e, GameData d)
        {
            foreach (var kv in DelaisD) C(e, kv.Key).fenetre = kv.Value;
            foreach (var kv in SemainesD) C(e, kv.Key).semaine = kv.Value;
        }

        // Le profil retenu après le bloc 4 (voir le rapport) : les blocs 5 à 8 partent de lui.
        public const string NomMeilleur = "Profil C (selon la distance)";
        public static void Meilleur(EpoqueData e, GameData d) => ProfilC(e, d);

        // ---------------------------------------------------------------- bloc 5 : les demandes d'essai

        // Le billet des cas existants : un prix par place selon la ville (Gand 2, Anvers 2, Lille 3, Namur 3, Liège 4, Ostende 4,
        // Londres 5, Paris 8), multiplié par les places.
        public static readonly Dictionary<string, int> PrixParPlace = new Dictionary<string, int>
            { ["gan"] = 2, ["anv"] = 2, ["lil"] = 3, ["nam"] = 3, ["lie"] = 4, ["ost"] = 4, ["lon"] = 5, ["par"] = 8 };

        public static readonly (string id, string ville, int places, int jour, int delai)[] Essais =
        {
            ("E1", "par", 4, 1, 10), ("E2", "lon", 3, 2, 8), ("E3", "par", 1, 4, 7), ("E4", "lie", 5, 3, 6),
            ("E5", "lon", 2, 1, 12), ("E6", "ost", 3, 5, 5), ("E7", "nam", 1, 2, 9), ("E8", "par", 6, 4, 9),
        };

        // Les n premières demandes d'essai, sans texte. Leur jour d'apparition passe par « jourImpose » (vient ce jour ouvert-là,
        // forcément) : avec le tirage, le champ « jour » des cas n'est pas lu par le jeu.
        public static Action<EpoqueData, GameData> AvecEssais(int n) => (e, d) =>
        {
            foreach (var x in Essais.Take(n))
                e.cas.Add(new CasData { cle = x.id, id = x.id, qui = "Essai " + x.id.Substring(1), ville = x.ville, places = x.places, jour = x.jour, jourImpose = x.jour,
                    fenetre = x.delai, billet = PrixParPlace[x.ville] * x.places, etranger = e.Ville(x.ville).etranger, fil = "", variante = "", requiert = "", apres = "" });
        };

        // Seulement les demandes d'essai nommées (bloc 10 : celles qu'on garde).
        public static Action<EpoqueData, GameData> AvecEssais(params string[] ids) => (e, d) =>
        {
            foreach (var x in Essais.Where(x => ids.Contains(x.id)))
                e.cas.Add(new CasData { cle = x.id, id = x.id, qui = "Essai " + x.id.Substring(1), ville = x.ville, places = x.places, jour = x.jour, jourImpose = x.jour,
                    fenetre = x.delai, billet = PrixParPlace[x.ville] * x.places, etranger = e.Ville(x.ville).etranger, fil = "", variante = "", requiert = "", apres = "" });
        };

        // ---------------------------------------------------------------- blocs 6 à 8 : les autres variantes

        internal static Action<EpoqueData, GameData> Tirage(int min, int max) => (e, d) => { e.tirage.min = min; e.tirage.max = max; };

        // Les 6 cas de Paris et de Londres avancés en semaine 1 (champ « semaine » : seulement cette semaine-là, et forcément).
        internal static void LointainsSemaine1(EpoqueData e, GameData d) { foreach (var c in e.cas.Where(c => c.ville == "par" || c.ville == "lon")) c.semaine = 1; }

        internal static Action<EpoqueData, GameData> Matin(int f) => (e, d) => e.argentMatin = f;
        internal static Action<EpoqueData, GameData> Depart(int f) => (e, d) => e.argentDepart = f;
        internal static int Monte(int prix) => (int)Math.Ceiling(prix * 1.5);
        internal static void BilletsPlus50(EpoqueData e, GameData d) { foreach (var c in e.cas) c.billet = Monte(c.billet); }

        // Les prix du 28 nov. (commit 8cb2d5a) : objets, améliorations, cartes spéciales, lignes. Le ramoneur est testé à part.
        internal static readonly Dictionary<string, int> Prix28 = new Dictionary<string, int>
        {
            ["brosse_ramoneur"] = 12, ["fougere"] = 10, ["piece_porte_bonheur"] = 8, ["balance"] = 8, ["grand_tiroir"] = 15, ["indicateur_horaires"] = 10,
            ["courrier_veille"] = 8, ["carnet_groupe"] = 10, ["chronometre"] = 10, ["harnais"] = 12, ["boussole"] = 8, ["caisse_fer"] = 10, ["chaudiere"] = 8,
            ["contrat_charbon"] = 6, ["wagon"] = 8, ["exclusivite"] = 6,
            ["telegraphe"] = 2, ["express"] = 3, ["billet_groupe"] = 3, ["raccourci"] = 3, ["requisition"] = 2, ["charbon_rationne"] = 4,
            ["bru-lie-t"] = 12, ["gan-ost-s"] = 10, ["anv-ost-s"] = 10,
        };
        internal static void PrixDu28(EpoqueData e, GameData d)
        {
            foreach (var o in e.objets) if (Prix28.TryGetValue(o.cle, out var p)) o.prix = p;
            foreach (var u in e.ameliorations) u.prix = 8;
            foreach (var a in e.actions) if (Prix28.TryGetValue(a.cle, out var p)) a.comptoir = p;
            foreach (var t in e.troncons) if (Prix28.TryGetValue(t.cle, out var p)) t.amelioration = p;
        }
        internal static void PrixPlus50(EpoqueData e, GameData d)
        {
            foreach (var o in e.objets) o.prix = Monte(o.prix);
            foreach (var u in e.ameliorations) u.prix = Monte(u.prix);
            foreach (var a in e.actions.Where(a => e.speciales.Contains(a.cle))) a.comptoir = Monte(a.comptoir);
            foreach (var t in e.troncons.Where(t => t.lundiAchat > 0)) t.amelioration = Monte(t.amelioration);
        }
        internal static Action<EpoqueData, GameData> Ramoneur(int f) => (e, d) => e.prixRamoneur = f;

        internal static void Len(EpoqueData e, string cle, int n) { e.troncons.First(t => t.cle == cle).longueur = n; }
        internal static void ParisLondresPlusLoin(EpoqueData e, GameData d) { Len(e, "lil-par-r", 6); Len(e, "nam-par-r", 8); Len(e, "ost-lon-s", 3); Len(e, "anv-lon-s", 3); }
        internal static void ToutPlus1(EpoqueData e, GameData d) { foreach (var t in e.troncons) t.longueur++; }

        // Le deck du 28 nov. : 8 tickets (un messager et une malle-poste de plus).
        internal static void Deck8(EpoqueData e, GameData d)
        {
            e.decks.First().cartes = new List<string> { "messager", "messager", "cavalier", "cavalier", "malle", "malle", "diligence", "voilier" };
            e.tailleDeck = 8;
        }

        // Hors cahier des charges, pour comprendre : un deck de 8 avec plus de tickets lents et propres (2 Messagers, 2 Voiliers).
        internal static void Deck8Lent(EpoqueData e, GameData d)
        {
            e.decks.First().cartes = new List<string> { "messager", "messager", "cavalier", "cavalier", "malle", "diligence", "voilier", "voilier" };
            e.tailleDeck = 8;
        }

        // Les lignes du lundi : aucune (les 3 tronçons retirés), ou une ligne ouverte d'office (gratuite) le lundi de sa semaine.
        internal static void SansLignes(EpoqueData e, GameData d) { e.troncons.RemoveAll(t => t.lundiAchat > 0); }
        internal static Action<EpoqueData, GameData> LigneOuverte(string cle, int semaine) => (e, d) =>
        {
            var t = e.troncons.First(x => x.cle == cle);
            t.lundi = semaine; t.lundiAchat = 0;
        };

        // ---------------------------------------------------------------- un bloc : ses réglages, ses tableaux, ses CSV

        internal static void Bloc(string jeu, string titre, bool detail, bool cascade, params Reglage[] regs)
        {
            Mesures.Ouvrir(jeu);
            Mesures.Out("# " + titre + " — " + Mesures.N + " parties par réglage et par robot");
            Mesures.Out();
            var lignes = new List<string>();
            using (var sortie = new Mesures.Sortie(jeu))
            {
                var casc = cascade ? Mesures.CsvCascade(jeu) : null;
                foreach (var r in regs)
                {
                    var sw = Stopwatch.StartNew();
                    var res = Mesures.JouerTous(r, out var d);
                    var era = d.Epoque("1840");
                    // garde-fou : le monde noté par le jeu est bien celui de la cascade refaite ici (comptage par cas)
                    foreach (var p in res.Values.SelectMany(x => x))
                        if (Mesures.Monde(p, d.parametres.seuilPollution, d.parametres.seuilEtranger, false) != p.Monde)
                            throw new Exception("cascade : le monde du jeu et le monde recalculé diffèrent, graine " + p.Seed);
                    sortie.Ecrire(r.Nom, era, res);
                    Mesures.Tableaux(r.Nom, era, res, detail);
                    if (casc != null) Mesures.Cascade(jeu, r.Nom, res, casc);
                    lignes.Add(Mesures.LigneBloc(r.Nom, res));
                    Console.Error.WriteLine(r.Nom + " : " + sw.Elapsed.TotalSeconds.ToString("0") + " s");
                }
                casc?.Dispose();
            }
            Mesures.Out("## " + titre + " : une ligne par réglage (les 5 robots ensemble)");
            Mesures.Out();
            Mesures.Out(Mesures.EnteteBloc);
            foreach (var l in lignes) Mesures.Out(l);
            Mesures.Out();
            Mesures.Fermer();
        }

        internal static Reglage R(string nom, params Action<EpoqueData, GameData>[] a) => new Reglage(nom, Plus(a));
        internal static Reglage Base(string nom = null) => new Reglage(nom ?? NomMeilleur, Meilleur);

        public static bool Run(string set)
        {
            switch (set)
            {
                case "gt-etat": Etat(); return true;
                case "gt-verif": Verif(); return true;
                case "gt-ref":
                    Bloc(set, "Bloc 3 — la référence (le jeu d'aujourd'hui)", true, false, new Reglage("Référence (le jeu d'aujourd'hui)"));
                    return true;
                case "gt-delais":
                    Bloc(set, "Bloc 4 — les délais", true, false,
                        new Reglage("A · Aujourd'hui"), R("B · Un jour de plus", ProfilB), R("C · Selon la distance", ProfilC),
                        R("D · Trois sortes", ProfilD), R("E · Tout long", ProfilE));
                    return true;
                case "gt-essais":
                    Bloc(set, "Bloc 5 — les demandes d'essai", true, false,
                        Base(), R(NomMeilleur + " + 4 demandes d'essai", Meilleur, AvecEssais(4)), R(NomMeilleur + " + 8 demandes d'essai", Meilleur, AvecEssais(8)));
                    return true;
                case "gt-rythme":
                    Bloc(set, "Bloc 6 — le rythme", false, false,
                        Base(NomMeilleur + " (3 à 4 demandes par jour, main de 4)"),
                        R("2 à 3 demandes par jour", Meilleur, Tirage(2, 3)), R("4 à 5 demandes par jour", Meilleur, Tirage(4, 5)),
                        R("Paris et Londres avancés en semaine 1", Meilleur, LointainsSemaine1),
                        new Reglage("Main de 5", Meilleur, 5), new Reglage("Main de 6", Meilleur, 6));
                    return true;
                case "gt-argent":
                    Bloc(set, "Bloc 7 — l'argent (sans primes)", false, false,
                        Base(NomMeilleur + " (3 F le matin, prix du 29 nov., ramoneur 15 F)"),
                        R("Matin : 0 F", Meilleur, Matin(0)), R("Matin : 6 F", Meilleur, Matin(6)),
                        R("Billets + 50 %", Meilleur, BilletsPlus50),
                        R("Prix des achats du 28 nov.", Meilleur, PrixDu28), R("Prix des achats + 50 % encore", Meilleur, PrixPlus50),
                        R("Ramoneur à 10 F", Meilleur, Ramoneur(10)), R("Ramoneur à 20 F", Meilleur, Ramoneur(20)),
                        R("Départ : 5 F au lieu de 0 (hors cahier des charges)", Meilleur, Depart(5)));
                    return true;
                case "gt-carte":
                    Bloc(set, "Bloc 8 — les distances et le deck de départ", false, false,
                        Base(NomMeilleur + " (distances et deck d'aujourd'hui)"),
                        R("Paris et Londres plus loin", Meilleur, ParisLondresPlusLoin), R("Toutes les distances + 1", Meilleur, ToutPlus1),
                        R("Deck de départ de 8 (28 nov.)", Meilleur, Deck8),
                        R("Deck de 8 avec 2 Messagers et 2 Voiliers (hors cahier des charges)", Meilleur, Deck8Lent));
                    return true;
                case "gt-tickets":
                    Bloc(set, "Bloc 8 — les tickets", false, false,
                        Base(NomMeilleur + " (tickets d'aujourd'hui)"),
                        R("Diligence à 4 places", Meilleur, (e, d) => T(e, "diligence").places = 4),
                        R("Voilier à 2 F", Meilleur, (e, d) => T(e, "voilier").cout = 2),
                        R("Train et Vapeur à 3 F de frais", Meilleur, (e, d) => { T(e, "train").cout = 3; T(e, "vapeur").cout = 3; }),
                        R("Train et Vapeur à 3 de fumée", Meilleur, (e, d) => { T(e, "train").fumee = 3; T(e, "vapeur").fumee = 3; }));
                    return true;
                case "gt-lignes":
                    Bloc(set, "Bloc 8 — les lignes du lundi", false, false,
                        Base(NomMeilleur + " (lignes à acheter le lundi)"),
                        R("Aucune ligne du lundi", Meilleur, SansLignes),
                        R("Bruxelles–Liège (rail) ouverte d'office en semaine 2", Meilleur, LigneOuverte("bru-lie-t", 2)),
                        R("Anvers–Ostende (mer) ouverte d'office en semaine 3", Meilleur, LigneOuverte("anv-ost-s", 3)),
                        R("Gand–Ostende (mer) ouverte d'office en semaine 1", Meilleur, LigneOuverte("gan-ost-s", 1)));
                    return true;
                case "gt-cascade":
                    Bloc(set, "Bloc 9 — la cascade", false, true, GrandTestReglages.PourCascade());
                    return true;
                case "gt-reglages":
                    Bloc(set, "Bloc 10 — trois réglages complets", true, true, GrandTestReglages.Trois());
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- vérification du simulateur

        // Les parties jouées plusieurs à la fois, sur des données lues une seule fois, donnent-elles exactement les mêmes
        // résultats que des parties jouées une par une, chacune sur des données fraîchement lues ?
        internal static void Verif()
        {
            var r = new Reglage("référence");
            var d = Mesures.Donnees(r);
            int n = 40, ecarts = 0;
            foreach (var st in Mesures.Robots)
            {
                var ensemble = Mesures.Jouer(d, st, n);
                for (int i = 0; i < n; i++)
                {
                    var frais = Mesures.Donnees(r);
                    var era = frais.Epoque("1840");
                    var s = DayFlow.NewGame(frais, "1840", "Le bureau", era.familles.ToDictionary(f => f.cle, f => "ok"), i + 1);
                    var p = new Agent(st).Play(s, i + 1);
                    var q = ensemble[i];
                    if (p.Monde != q.Monde || p.SuieFin != q.SuieFin || p.ArgentFin != q.ArgentFin || p.AHeure != q.AHeure || p.RefusSubi != q.RefusSubi || p.Voyages != q.Voyages) ecarts++;
                }
                Console.WriteLine(Agent.Nom(st) + " : " + n + " parties comparées");
            }
            Console.WriteLine(ecarts == 0 ? "Vérification : aucun écart." : "Vérification : " + ecarts + " ÉCARTS.");
        }

        // ---------------------------------------------------------------- bloc 0 : l'état des lieux, lu dans les données

        // Jours du plus court voyage vers chaque ville avec ces tickets (un ticket par tronçon, jours = longueur ÷ vitesse arrondi
        // au-dessus), pour un groupe de « places » ; lignes du lundi comprises ou non.
        internal static Dictionary<string, int> Jours(EpoqueData e, IEnumerable<TransportData> tickets, int places, bool lent, bool lignes)
        {
            var list = tickets.Where(t => t.places >= places).ToList();
            var d = new Dictionary<string, int> { ["bru"] = 0 };
            var todo = new List<string> { "bru" };
            while (todo.Count > 0)
            {
                var c = todo.OrderBy(x => d[x]).First();
                todo.Remove(c);
                foreach (var t in e.troncons.Where(t => t.Touche(c) && (lignes || (t.lundi <= 0 && t.lundiAchat <= 0))))
                {
                    var ok = list.Where(x => x.type == t.type).ToList();
                    if (ok.Count == 0) continue;
                    int v = lent ? ok.Min(x => x.vitesse) : ok.Max(x => x.vitesse);
                    int nd = d[c] + RouteBuilder.LegDays(t.longueur, v);
                    var o = t.Autre(c);
                    if (!d.TryGetValue(o, out var cur) || nd < cur) { d[o] = nd; todo.Add(o); }
                }
            }
            return d;
        }

        internal static void Etat()
        {
            Mesures.Ouvrir("gt-etat");
            var O = (Action<string>)Mesures.Out;
            var d = Mesures.Donnees(new Reglage("référence"));
            var e = d.Epoque("1840");
            var p = d.parametres;
            var deck = e.decks.First().cartes.Select(k => T(e, k)).ToList();
            var vite = Jours(e, e.transports, 1, false, false);
            var lentement = Jours(e, e.transports.Where(t => t.fumee == 0), 1, true, false);
            var dist = Agent.Distances(e);

            O("# Bloc 0 — l'état des lieux de 1840 (lu dans bureau-carbone-v0.json et dans le code)");
            O("");
            O("## Les 29 cas");
            O("");
            O("| Cas | Qui | Ville | Places | Jour (champ « jour », pas lu avec le tirage) | Condition d'apparition | Délai (fenetre) | Billet | Étranger | Au plus vite, tous tickets | Au plus vite, deck de départ | Profil C | Profil D |");
            O("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var c in e.cas)
            {
                var tous = Jours(e, e.transports, c.places, false, false);
                var depart = Jours(e, deck, c.places, false, false);
                string cond = string.Join(" ; ", new[] { string.IsNullOrEmpty(c.apres) ? null : "après " + c.apres.Replace("|", " ou "), c.semaine > 0 ? "semaine " + c.semaine + " (forcément)" : null,
                    c.avecUrgence ? "un jour où un autre cas est à 1 jour" : null }.Where(x => x != null));
                O("| " + c.id + " | " + c.qui + " | " + e.NomVille(c.ville) + " | " + c.places + " | " + c.jour + " | " + (cond == "" ? "–" : cond) + " | " + c.fenetre + " j | " + c.billet + " F | "
                    + (c.etranger ? "oui" : "non") + " | " + (tous.TryGetValue(c.ville, out var a) ? a + " j" : "impossible") + " | " + (depart.TryGetValue(c.ville, out var b) ? b + " j" : "impossible")
                    + " | " + (Urgents.Contains(c.id) ? "1" : DelaisC.TryGetValue(c.id, out var dc) ? dc.ToString() : "?") + " | "
                    + (Urgents.Contains(c.id) ? "1" : DelaisD.TryGetValue(c.id, out var dd) ? dd + (SemainesD.TryGetValue(c.id, out var sd) ? " (sem. " + sd + ")" : "") : "?") + " |");
            }
            O("");
            O("Délais d'aujourd'hui : " + string.Join(", ", e.cas.GroupBy(c => c.fenetre).OrderBy(g => g.Key).Select(g => g.Count() + " cas à " + g.Key + " j")) + ".");
            O("Réglé dans : `epoques[1840].cas[]` (ville, places, apres, semaine, avecUrgence, fenetre, billet, etranger).");
            O("");
            O("## Les villes");
            O("");
            O("| Ville | Étranger | Longueur du plus court chemin | Jours au plus vite | Jours au plus lent sans fumée (Messager, Voilier) |");
            O("|---|---|---|---|---|");
            foreach (var v in e.villes.Where(v => v.cle != "bru"))
                O("| " + v.nom + " | " + (v.etranger ? "oui" : "non") + " | " + dist[v.cle] + " | " + vite[v.cle] + " | " + lentement[v.cle] + " |");
            O("");
            O("## Les " + e.troncons.Count + " tronçons");
            O("");
            O("| Tronçon | De | À | Terrain | Longueur | Ligne du lundi |");
            O("|---|---|---|---|---|---|");
            foreach (var t in e.troncons)
                O("| " + t.cle + " | " + e.NomVille(t.a) + " | " + e.NomVille(t.b) + " | " + TypeNames.Nom(t.type) + " | " + t.longueur + " | "
                    + (t.lundiAchat > 0 ? "à acheter le lundi de la semaine " + t.lundiAchat + ", " + t.amelioration + " F" : t.lundi > 0 ? "gratuite, semaine " + t.lundi : "–") + " |");
            O("");
            O("Réglé dans : `epoques[1840].troncons[]` (type, longueur, lundiAchat, amelioration).");
            O("");
            O("## Les 7 tickets");
            O("");
            O("| Ticket | Terrain | Vitesse | Places | Frais | Fumée | Rareté | Dans le deck de départ |");
            O("|---|---|---|---|---|---|---|---|");
            foreach (var t in e.transports)
                O("| " + t.nom + " | " + TypeNames.Nom(t.type) + " | " + t.vitesse + " | " + t.places + " | " + t.cout + " F | " + t.fumee + " | " + t.rarete + " | " + deck.Count(x => x == t) + " |");
            O("");
            O("Deck de départ (« " + e.decks.First().nom + " », " + deck.Count + " tickets) : " + string.Join(", ", deck.GroupBy(t => t.nom).Select(g => g.Count() + " " + g.Key)) + ". Réglé dans `epoques[1840].decks[0].cartes`, `tailleDeck` = " + e.tailleDeck + ".");
            O("Billet du soir : " + p.choixSoir + " tickets proposés, dont " + p.raresSoir + " rares, un seul à prendre, gratuit (`parametres.choixSoir`, `raresSoir`) ; pas le dernier soir.");
            O("");
            O("## L'argent");
            O("");
            O("- Départ : " + (e.argentDepart >= 0 ? e.argentDepart : p.argentDepart) + " F (`epoques[1840].argentDepart`). Matin : " + (e.argentMatin >= 0 ? e.argentMatin : p.argentMatin) + " F (`argentMatin`). Primes : " + (e.sansPrimes ? "enlevées (`sansPrimes`)" : "actives") + ".");
            O("- Ramoneur du vendredi : " + e.prixRamoneur + " F (`prixRamoneur`). Objets proposés chaque lundi : " + e.objetsLundi + " (`objetsLundi`).");
            O("- Les " + e.objets.Count + " objets (`objets[].prix`) : " + string.Join(" · ", e.objets.Select(o => o.nom + " " + o.prix + " F")) + ".");
            O("- Les " + e.ameliorations.Count + " améliorations (`ameliorations[].prix`) : " + string.Join(" · ", e.ameliorations.Select(o => o.nom + " " + o.prix + " F")) + ".");
            O("- Les " + e.speciales.Count + " cartes spéciales (`actions[].comptoir`) : " + string.Join(" · ", e.speciales.Select(k => e.actions.Find(a => a.cle == k)).Select(a => a.nom + " " + a.comptoir + " F")) + ".");
            O("");
            O("## Le rythme et la fin");
            O("");
            O("- Nouvelles demandes par jour ouvert : " + e.tirage.min + " à " + e.tirage.max + " (`epoques[1840].tirage`).");
            O("- Taille de la main : " + ReglageMain.Taille + " (`ReglageMain.Taille`, dans Core/GameState.cs : une valeur du code, pas du JSON ; le champ JSON `main` = " + e.main + " n'est pas lu quand la main est choisie).");
            O("- Suie par ticket au hasard : " + ReglageMain.SuieParHasard + " Suie = 1 ticket tiré au hasard (`ReglageMain.SuieParHasard`, dans le code) ; " + p.suieParFumee + " Suie par point de fumée (`parametres.suieParFumee`).");
            O("- Jours ouverts : " + string.Join(", ", e.ouverts) + " (`ouverts`).");
            O("- Fin : `parametres.seuilPollution` = " + p.seuilPollution + ", `parametres.seuilEtranger` = " + p.seuilEtranger + ".");
            O("");
            Mesures.Fermer();
        }
    }

    // Les réglages de la cascade (bloc 9) et les 3 réglages complets (bloc 10), composés après les blocs 3 à 8.
    public static class GrandTestReglages
    {
        // Bloc 10 : trois réglages complets, nettement différents (voir le rapport pour les raisons).
        // 1. « Les longs courriers » : des voyageurs patients qui vont loin, des tickets lents, Paris et Londres plus loin.
        // Les délais de Paris suivent la nouvelle distance (9 étapes : 9 jours avec deux Messagers) : 10 à 12 jours.
        public static readonly Dictionary<string, int> DelaisParisLoin = new Dictionary<string, int> { ["D13"] = 12, ["D08"] = 10, ["D09"] = 10, ["E3"] = 10 };
        public static Reglage LongsCourriers() => new Reglage("1 · Les longs courriers",
            GrandTest.Plus(GrandTest.ProfilD, GrandTest.AvecEssais("E2", "E3", "E5", "E7"),
                (e, d) => { foreach (var kv in DelaisParisLoin) e.cas.First(c => c.id == kv.Key).fenetre = kv.Value; },
                GrandTest.ParisLondresPlusLoin, GrandTest.Deck8Lent, GrandTest.Depart(5), GrandTest.PrixPlus50), 5);

        // 2. « Tout est plus loin » : toutes les distances + 1, tous les délais doublés (sauf les 5 urgents), le reste comme aujourd'hui.
        public static Reglage ToutPlusLoin() => new Reglage("2 · Tout est plus loin", GrandTest.Plus(GrandTest.ProfilE, GrandTest.ToutPlus1));

        // 3. « Le guichet débordé » : 4 à 5 demandes par jour, un jour de délai en plus, Train et Vapeur à 3 F, achats + 50 %.
        public static Reglage GuichetDeborde() => new Reglage("3 · Le guichet débordé",
            GrandTest.Plus(GrandTest.ProfilB, GrandTest.Tirage(4, 5), (e, d) => { GrandTest.T(e, "train").cout = 3; GrandTest.T(e, "vapeur").cout = 3; }, GrandTest.PrixPlus50));

        public static Reglage[] Trois() => new[] { LongsCourriers(), ToutPlusLoin(), GuichetDeborde() };

        // Bloc 9 : la référence et le profil de délais retenu (les 3 réglages complets ont aussi leur cascade, dans gt-reglages).
        public static Reglage[] PourCascade() => new[] { new Reglage("Référence (le jeu d'aujourd'hui)"), new Reglage(GrandTest.NomMeilleur, GrandTest.Meilleur) };
    }
}
