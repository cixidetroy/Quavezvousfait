using System.Collections.Generic;

namespace BureauCarbone
{
    // Textes d'ambiance et géographie, repris de la maquette jouable.
    // Ils ne sont pas (encore) dans l'export de l'arbre : à déplacer dans le JSON plus tard.
    public class EraInfo
    {
        public string Id;
        public string Date;
        public string Month;
        public string Intro;
        public string ReportTitle;
        public string NextLabel;
        public string Kind;          // format des dossiers (en-tête de la lettre)
        public string PatronMorning;
        public string PatronWait;
        public string[] Kids;        // 0 : enfants distants, 1 : moyen, 2 : proches
        public int StartDay;
        public bool Live;            // 2020 : journée en direct (heures), sinon pile du mois (jours)
        public bool CanDefer;        // bouton « Garder pour plus tard »
    }

    public struct P2
    {
        public float x, y;
        public P2(float x, float y) { this.x = x; this.y = y; }
    }

    public static class Eras
    {
        public static readonly string[] Order = { "1840", "1960", "2020" };

        public static readonly Dictionary<string, EraInfo> Info = new Dictionary<string, EraInfo>
        {
            ["1840"] = new EraInfo
            {
                Id = "1840", Date = "Lundi 2 mars 1840", Month = "Mars 1840", StartDay = 2, CanDefer = true,
                Intro = "Le chemin de fer vient d'arriver en Belgique. Il va vite, et il brûle du charbon. Ta famille compte sur ta paie.",
                ReportTitle = "Fin du mois de mars 1840", NextLabel = "Passer en 1960", Kind = "LETTRE",
                PatronMorning = "La pile est pleine. Le chemin de fer, c'est l'avenir : servez-vous-en.",
                PatronWait = "Hm hm. Le client attend, vous savez.",
                Kids = new[]
                {
                    "Rose ne t'a pas attendue pour dîner. Elle a laissé un mot : « Bonne nuit quand même. »",
                    "Paul demande si tu rentreras tôt dimanche.",
                    "Rose et Paul t'ont fait un dessin : toi au bureau, avec un grand sourire."
                }
            },
            ["1960"] = new EraInfo
            {
                Id = "1960", Date = "Lundi 7 mars 1960", Month = "Mars 1960", StartDay = 7, CanDefer = true,
                Intro = "Cent vingt ans plus tard, l'agence existe toujours. Les noms de la pile te disent quelque chose.",
                ReportTitle = "Fin du mois de mars 1960", NextLabel = "Passer en 2020", Kind = "TÉLÉGRAMME · LETTRE",
                PatronMorning = "On est en 1960, plus en 1840. Les clients veulent de la vitesse.",
                PatronWait = "Alors, ce dossier ? Il y a un avion qui part à midi.",
                Kids = new[]
                {
                    "Ils sont sortis. Personne n'a laissé de mot.",
                    "Un mot sur la table : « Le dîner est dans le four. »",
                    "Une carte postale collée sur le frigo : « Pour la meilleure. »"
                }
            },
            ["2020"] = new EraInfo
            {
                Id = "2020", Date = "Lundi 10 février 2020", Month = "10 février 2020", StartDay = 10, Live = true,
                Intro = "Les voyages se comptent en heures. Les dossiers tombent toute la journée, et la carte vit en direct.",
                ReportTitle = "Fin de la journée du 10 février 2020", NextLabel = "Voir 2100", Kind = "SMS · MAIL",
                PatronMorning = "Grosse journée. Le groupe Delcourt est un client prioritaire.",
                PatronWait = "Allô ? Ils relancent. Tu réponds ?",
                Kids = new[]
                {
                    "Vu à 19 h 42. Pas de réponse.",
                    "Un SMS : « Tu rentres à quelle heure ? »",
                    "Un message vocal de Théo : « On t'attend pour la pizza ! »"
                }
            }
        };

        // Coordonnées dans le repère de la carte de la maquette (SVG 520 x 620).
        public static readonly Dictionary<string, P2> Cities = new Dictionary<string, P2>
        {
            ["bru"] = new P2(346, 214), ["anv"] = new P2(354, 197), ["gan"] = new P2(331, 207), ["ost"] = new P2(318, 200),
            ["lon"] = new P2(306, 188), ["par"] = new P2(326, 252), ["lyo"] = new P2(352, 296), ["nic"] = new P2(380, 342),
            ["mil"] = new P2(402, 303), ["rom"] = new P2(450, 386), ["bar"] = new P2(305, 370), ["lis"] = new P2(250, 368),
            ["chi"] = new P2(32, 188), ["nyc"] = new P2(80, 214)
        };

        public static readonly Dictionary<string, string> CityNames = new Dictionary<string, string>
        {
            ["bru"] = "Bruxelles", ["anv"] = "Anvers", ["gan"] = "Gand", ["ost"] = "Ostende", ["lon"] = "Londres",
            ["par"] = "Paris", ["lyo"] = "Lyon", ["nic"] = "Nice", ["mil"] = "Milan", ["rom"] = "Rome",
            ["bar"] = "Barcelone", ["lis"] = "Lisbonne", ["chi"] = "Chicago", ["nyc"] = "New York"
        };

        // Trajet de chaque dossier (départ, arrivée). Un dossier absent ne trace rien sur la carte.
        public static readonly Dictionary<string, string[]> Routes = new Dictionary<string, string[]>
        {
            ["1840-marie"] = new[] { "bru", "anv" }, ["1840-remede"] = new[] { "bru", "gan" },
            ["1840-draps"] = new[] { "bru", "lon" }, ["1840-lambert"] = new[] { "bru", "par" },
            ["1960-mary"] = new[] { "chi", "bru" }, ["1960-mary-colere"] = new[] { "chi", "bru" },
            ["1960-clinique"] = new[] { "gan", "par" }, ["1960-fragile"] = new[] { "gan", "par" },
            ["1960-delcourt"] = new[] { "bru", "mil" }, ["1960-atelier"] = new[] { "bru", "lyo" },
            ["1960-vacances"] = new[] { "bru", "bar" }, ["1960-lambert"] = new[] { "bru", "rom" },
            ["1960-mariage"] = new[] { "bru", "nic" },
            ["2020-noah"] = new[] { "bru", "lis" }, ["2020-greffon"] = new[] { "par", "gan" },
            ["2020-jet"] = new[] { "bru", "nic" }, ["2020-potager"] = new[] { "bru", "mil" },
            ["2020-marche"] = new[] { "bru", "par" }, ["2020-amina"] = new[] { "bru", "nyc" },
            ["2020-seminaire"] = new[] { "bru", "bar" }
        };

        public static readonly EraInfo Epilogue = new EraInfo { Id = "2100" };

        public static EraInfo Get(string era) => era != null && Info.TryGetValue(era, out var e) ? e : Epilogue;
    }
}
