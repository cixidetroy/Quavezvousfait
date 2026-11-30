using System;
using System.Collections.Generic;
using System.Linq;

namespace BureauCarbone
{
    // Données du jeu, telles qu'elles sont dans Resources/bureau-carbone-v0.json.
    // Noms de champs proches de ceux de l'éditeur. Tout chiffre est un paramètre, jamais une constante du code.

    [Serializable]
    public class GameData
    {
        public string version;
        public string credits = "";   // texte du panneau « Crédits » de l'accueil (à écrire)
        public Parametres parametres;
        public List<EpoqueData> epoques = new List<EpoqueData>();

        public EpoqueData Epoque(string id) => epoques.Find(e => e.id == id);
    }

    [Serializable]
    public class Parametres
    {
        public int journees = 6;          // journées par époque, pour une époque sans calendrier (voir EpoqueData.ouverts)
        public int argentDepart = 0;      // F dans la caisse au début de la partie
        public int argentMatin = 6;       // F reçus chaque matin
        public int pioche = 4;            // cartes piochées chaque matin
        public int placesBanc = 0;        // places sur le banc « Depuis hier » (0 = sans limite)
        public int nuitsMaxBanc = 0;      // nuits sur le banc par personne (0 = sans limite, tant que le délai le permet)
        public int pertePrimeBanc = 1;    // F perdus sur la prime par nuit passée sur le banc (jamais moins de 0 F)
        public int primeRetard = 1;       // F payés par un voyageur en retard
        public int suieParFumee = 1;      // cartes Suie ajoutées au deck par point de fumée d'un trajet parti
        public bool cartePrime;           // une famille à l'heure ajoute-t-elle une carte Prime au deck ? (retirée le 18 nov.)
        public int primePiochee = 2;      // F gagnés quand on pioche une carte Prime
        public int cartesComptoir = 3;    // cartes proposées au comptoir du soir
        public PoidsRarete poidsRarete = new PoidsRarete(); // tirage des cartes du comptoir selon leur rareté
        public float zoneMorteDepart = 12; // pixels ignorés autour de la ville de départ pour l'aimantation (ancien geste sur le trait)
        public float aimantVille = 60;     // 23 nov. : un ticket tenu s'accroche à la ville possible la plus proche, à moins de N px (scène 1600 x 900)
        public int tailleDeck = 8;        // taille d'un deck de départ (les decks provisoires peuvent différer)
        // Porte-voix : "prime" = cette nuit, le banc ne perd pas de prime (proposition du 18 nov.) ;
        // "salle" = personne ne quitte la salle ce soir ; "banc" = +1 place sur le banc ce soir
        public string effetPorteVoix = "prime";
        // Fin de 1840 (proto v2, 20 nov.) : le monde de 1960. Pollution si la Suie du deck atteint seuilPollution,
        // sinon Étranger si les voyageurs partis vers l'étranger atteignent seuilEtranger, sinon « sinon ». 0 = pas de choix.
        public int seuilPollution = 4;
        public int seuilEtranger = 3;
        // Ceux qui sont encore dans la file le soir (ni servis, ni refusés, ni sur le banc), GDD 1840 v6 :
        // "reste" = ils reviennent le lendemain, sans perte de bonus ; "banc" = ils passent la nuit sur le banc (−pertePrimeBanc par nuit) ;
        // "part" = ils s'en vont (règle du proto v2, toujours utilisée par les époques sans calendrier : 1960, 2020).
        public string fileLeSoir = "reste";
        // Les 12 visages de Melissa (Resources/Melissa/perso/1NB.png… 12C.png), rangés par type (voir CasData.visage).
        public VisagesData visages = new VisagesData();
        // Le jeudi d'une époque à calendrier (deck de 1840, 23 nov.) : l'atelier du deck remplace le comptoir.
        public int emplacementsAmelioration = 2; // améliorations par carte (le même effet peut être pris 2 fois)
        public int choixJeudi = 3;               // cartes proposées le jeudi (on en prend une, gratuitement)
        public int raresJeudi = 2;               // dont rares ; les autres sont communes
        public int choixSoir = 3;                // le soir d'un jour ouvert (24 nov.) : billets proposés
        public int raresSoir = 2;                // dont rares ; les autres sont communes
    }

    [Serializable]
    public class VisagesData
    {
        // 29 nov. (soir, Sophie : « il faut vraiment faire attention comment tu mets les persos ») : les visages âgés (4, 5) et
        // celui du jeune homme (12) ont leur propre type ; les femmes et les hommes adultes n'en tirent plus au hasard
        public List<int> f = new List<int> { 1, 2, 3, 10 };
        public List<int> m = new List<int> { 8, 9 };
        public List<int> jeune_h = new List<int> { 12, 9, 8 };
        public List<int> vieux = new List<int> { 4 };
        public List<int> vieille = new List<int> { 5 };
        public List<int> fille = new List<int> { 6 };
        public List<int> garcon = new List<int> { 7 };
        public int nombre = 12;  // visages dessinés, de 1 à nombre

        public List<int> Liste(string type)
        {
            switch (type)
            {
                case "f": return f; case "m": return m; case "fille": return fille; case "garcon": return garcon;
                case "jeune_h": return jeune_h; case "vieux": return vieux; case "vieille": return vieille;
                default: return null;
            }
        }

        // Faute de visage libre du bon type : un visage proche du même genre. Un enfant peut prendre un visage plus âgé, pas
        // l'inverse ; un homme adulte prend l'homme mûr, puis le jeune homme ; une femme adulte, la femme âgée (il manque des dessins).
        public List<int> Proche(string type)
        {
            switch (type)
            {
                case "fille": return f;
                case "garcon": return jeune_h;
                case "jeune_h": return m;
                case "m": return vieux.Concat(jeune_h.Where(n => !m.Contains(n))).ToList();
                case "f": return vieille;
                case "vieux": return m;
                case "vieille": return f;
                default: return null;
            }
        }
        public bool Enfant(int n) => fille.Contains(n) || garcon.Contains(n);
    }

    [Serializable]
    public class PoidsRarete
    {
        public int commune = 6, peuCommune = 3, rare = 1;

        public int Poids(string rarete)
        {
            switch (rarete)
            {
                case "rare": return rare;
                case "peu commune": return peuCommune;
                default: return commune; // "commune", ou rareté pas encore donnée
            }
        }
    }

    [Serializable]
    public class EpoqueData
    {
        public string id;
        public string titre;
        public string style;
        public string intro;
        public List<string> dates = new List<string>();     // une date par jour du calendrier (jour 1 = dates[0]), pause comprise
        // Calendrier (26 nov.) : les jours du calendrier où le guichet est ouvert (mardi, mercredi, jeudi), dans l'ordre. La veille du
        // premier jour ouvert d'une semaine (le lundi), les lignes du lundi s'ouvrent ; le lendemain du dernier (le vendredi), c'est
        // l'événement de deck ; le week-end est fermé.
        // Vide : tous les jours de 1 à parametres.journees sont ouverts, sans pause (1960, 2020).
        public List<int> ouverts = new List<int>();
        // Tirage des cas (GDD 1840 v5, section 03 « aucun planning imposé ») : chaque jour ouvert, entre min et max nouveaux cas
        // tirés au hasard parmi ceux qui peuvent venir (voir CasData.apres, semaine, avecUrgence). Absent ou max = 0 :
        // chaque cas vient le jour ouvert donné par son champ « jour » (1960, 2020, et les tests).
        public TirageData tirage;
        public List<VilleData> villes = new List<VilleData>();
        public List<TronconData> troncons = new List<TronconData>();
        public List<TransportData> transports = new List<TransportData>();
        public List<ActionData> actions = new List<ActionData>();
        public List<DeckData> decks = new List<DeckData>(); // decks de départ proposés à l'accueil
        public ServiceData service;
        public List<CasData> cas = new List<CasData>();
        public List<FamilleData> familles = new List<FamilleData>();
        // dessin de la carte (repère 838 x 488 des maquettes)
        public List<string> terres = new List<string>();
        public List<string> frontieres = new List<string>();
        public List<EtiquetteData> etiquettes = new List<EtiquetteData>();
        public List<PointData> arbres = new List<PointData>();
        // 1960 (26 nov.) : les 3 mondes choisis par la fin de 1840. Chacun garde ses cartes, ses tronçons en plus (tram, lignes
        // du lundi), son deck de départ et ses 29 dossiers ; le reste (villes, carte de base, calendrier) est commun. Vide : 1840, 2020.
        public List<MondeData> mondes = new List<MondeData>();
        // Les arcs à résolution commune (1960 : le corridor de Liège, dossiers 22 à 24), lus à la fin de l'époque.
        public List<ArcData> arcs = new List<ArcData>();
        public string monde;       // le monde joué (clé de MondeData), une fois l'époque taillée pour lui ; vide sinon
        public string origine;     // 2020 : le monde de 1960 d'où l'on vient (A, B, C), une fois l'époque taillée ; vide sinon
        // 2020 (V4.1, section 07) : le dossier dont l'issue fait l'épilogue de l'agence (Lina, N10) ; vide : pas d'épilogue.
        public string epilogue;
        // 2020 : F retirés au score final par Suie restante (« pénalité acceptée, à tester ») ; 0 = pas de pénalité.
        public int penaliteSuie;
        // Refonte du gameplay de 1840, essai 1 (26 nov.) : des réglages propres à l'époque. 0 ou false : la règle commune.
        public int main;              // D : cartes en main chaque matin (on pioche jusqu'à ce nombre) ; 0 = parametres.pioche
        public int cartesGardees;     // D : cartes qu'on peut garder le soir pour le lendemain (trombone)
        public bool trajetsRestent;   // D : un trajet posé sans passager reste sur la carte au lieu d'être annulé le soir
        // 28 nov. (« choisir sa main ») : le matin, on choisit sa main dans tout son deck ; chaque Suie tire une carte au hasard.
        // Plus de pioche ni de défausse ; la Suie ne prend plus de place dans la main. Réglages : ReglageMain (GameState.cs).
        public bool mainChoisie;
        // 28 nov. (soir) : un ticket ne se pose que sur un seul tronçon ; la vitesse ne donne plus que les jours du tronçon.
        public bool unTronconParTicket;
        // 28 nov. (soir, « le lundi, le vendredi et l'argent ») : le lundi, on achète des objets et la ligne de la semaine ; le
        // vendredi, une carte spéciale, une amélioration ou un ramonage (à la place de l'atelier). Voir Core/Boutique.cs.
        public bool lundiVendredi;
        public bool sansPrimes;          // plus de bonus à l'heure (Sophie, 28 nov.) : Prime = 0
        public int argentDepart = -1;    // F au début de la partie dans cette époque ; -1 : parametres.argentDepart
        public int argentMatin = -1;     // F reçus chaque matin dans cette époque ; -1 : parametres.argentMatin (29 nov. : 3 en 1840)
        public int tailleDeck;           // taille du deck de départ de cette époque ; 0 : parametres.tailleDeck (29 nov. : 6 en 1840)
        public int objetsLundi = 2;      // objets proposés chaque lundi
        public int prixRamoneur = 10;    // le ramoneur du vendredi : −1 Suie
        public List<ObjetData> objets = new List<ObjetData>();
        public List<AmeliorationData> ameliorations = new List<AmeliorationData>();
        public List<string> speciales = new List<string>();   // les cartes spéciales proposées le vendredi (clés d'actions)
        // A : toute la journée au comptoir. Tous les bordereaux côte à côte, « Attendez un peu » retiré ; le soir, ceux qui ne
        // peuvent plus arriver à l'heure partent (refusés), les autres restent pour le lendemain.
        public bool comptoirEntier;
        // 28 nov. : l'écran de 1840. "melissa" (l'écran d'avant) ou "illustre" (fond, carte, comptoir et panneaux illustrés,
        // images dans Resources/Provisoire/1840-illustre/). Vide : "melissa".
        public string style1840;
        public bool Illustre => style1840 == "illustre";
        // 30 nov. (1960) : les visages propres à l'époque (Resources/Provisoire/<dossierVisages>/<n>C.png) et leurs types ;
        // vide : les 12 visages de Melissa (parametres.visages). Un visage fixé (un numéro) reste celui de Melissa.
        public string dossierVisages;
        // 30 nov. (2020) : le réseau repart de zéro ; les lignes ouvertes à l'époque d'avant ne passent pas
        public bool lignesRepartent;
        public VisagesData visages;

        public VilleData Ville(string cle) => villes.Find(v => v.cle == cle);
        public MondeData Monde(string cle) => mondes.Find(m => m.cle == cle || m.id == cle || m.nom == cle);
        public MondeData MondeJoue => string.IsNullOrEmpty(monde) ? null : Monde(monde);
        public string NomVille(string cle) => Ville(cle)?.nom ?? cle;
        public TronconData Troncon(string cle) => troncons.Find(t => t.cle == cle);
        public DeckData Deck(string nom) => decks.Find(d => d.nom == nom) ?? (decks.Count > 0 ? decks[0] : null);
        public string Date(int jour) => jour >= 1 && jour <= dates.Count ? dates[jour - 1] : "";
        // « mardi » : le jour de la semaine, premier mot de la date
        public string Weekday(int jour) { var d = Date(jour); int i = d.IndexOf(' '); return i > 0 ? d.Substring(0, i) : "jour " + jour; }
        public string Deadline(int jour) => "au plus tard " + Weekday(jour);

        // Les jours ouverts, en jours du calendrier.
        public List<int> JoursOuverts(int journees)
        {
            if (ouverts != null && ouverts.Count > 0) return new List<int>(ouverts);
            var l = new List<int>();
            for (int d = 1; d <= journees; d++) l.Add(d);
            return l;
        }
    }

    [Serializable]
    public class TirageData
    {
        public int min = 2, max = 4;   // nouveaux cas par jour ouvert
        public int total;              // 2020 : dossiers programmés dans la partie, au plus (22) ; 0 = sans limite

        public static bool Actif(EpoqueData e) => e.tirage != null && e.tirage.max > 0 && e.ouverts != null && e.ouverts.Count > 0;
    }

    [Serializable]
    public class VilleData
    {
        public string cle, nom;
        public float x, y;
        public bool etiquetteAGauche;
        public float decalageEtiquette;
        public bool etranger;      // Lille, Paris, Londres : hors de Belgique (signaux de 2020)
        // 1840 illustré (28 nov.) : le centre de sa place ronde sur carte_1840.png, en fraction de la largeur et de la hauteur
        // de l'image (0,61 = 61 %). 0 : pas de place sur la carte illustrée.
        public float xIllustre, yIllustre;
        // écran final (28 nov.) : xIllustre, yIllustre est le centre du pied du monument, où se pose l'étiquette ; le calque du
        // monument (carte/monuments/<monument>.png) a son coin haut-gauche en (xMonument, yMonument), en fraction de l'image
        public string monument;
        public float xMonument, yMonument;
        [NonSerialized] public float zoneX0, zoneY0, zoneX1, zoneY1;   // le monument et son étiquette, repère du plateau (l'aimant les vise)
    }

    // Un monde de 1960 (récap du 26 nov.) : Essor (A), Ouverture (B), Enracinement (C).
    // Un monde de 2020 (V4.1, 26 nov.) : VI, VE, PJ, ES, MM, EM, MV, AH, ST, atteint depuis une origine A, B ou C.
    [Serializable]
    public class MondeData
    {
        public string cle;         // 1960 : le monde choisi par la fin de 1840 (pollution, etranger, sinon) ; 2020 : le code (VI…)
        public string id, nom;     // A, Essor ; VI, Ville insatiable
        public string intro;
        public List<string> cartes = new List<string>();               // les transports du monde (clés)
        // carte de l'époque d'avant → carte du monde ; en 2020, selon l'origine (champ « origine » de chaque correspondance)
        public List<CorrespondanceData> correspondances = new List<CorrespondanceData>();
        public List<VilleData> villes = new List<VilleData>();         // 2020 : villes propres au monde (colonie lunaire, sortie…)
        public List<TronconData> troncons = new List<TronconData>();   // en plus de la carte de base (tram, lignes du lundi)
        // 30 nov. (1960, une carte et un réseau par monde) : true → ses villes et ses tronçons REMPLACENT ceux de l'époque (les clés de
        // ville gardent le rôle de 1840 : bru, lie, gan…) ; false → ils s'y ajoutent (2020 : colonie lunaire, sortie…)
        public bool reseauPropre;
        // 30 nov. : des cartes renommées dans ce monde (même clé, même chiffres : Enracinement, « Train omnibus »)
        public List<TransportData> transportsPropres = new List<TransportData>();
        public DeckData deck;                                          // deck de départ, pour une partie qui commence dans ce monde
        public List<FuturData> futurs = new List<FuturData>();         // 1960 : les 4 futurs de 2020
        public List<CasData> cas = new List<CasData>();                // ses dossiers (1960 : 29 ; 2020 : de 23 à 25, origines comprises)
        public string origines;    // 2020 : les origines possibles, séparées par « | » (PJ : A|C) ; la première sert sans 1960
        // 2020, ES : la carte posée en haut de la pioche le lundi de la semaine 1 (la navette lunaire), en plus du deck
        public string carteDessus;
        // 30 nov. (2020) : les arcs de ce monde, s'ils changent de nom (« Le corridor de la Fonderie ») ; vide : ceux de l'époque
        public List<ArcData> arcs = new List<ArcData>();

        public string Vers(string cle, string origine = null) =>
            correspondances.Find(c => c.de == cle && (string.IsNullOrEmpty(c.origine) || c.origine == origine))?.vers;
    }

    [Serializable]
    public class CorrespondanceData
    {
        public string de, vers;
        public string origine;     // 2020 : A, B ou C ; vide = quelle que soit l'origine
    }

    // Un futur de 2020 et son signal de pratique (GDD 1960 v4, section 05). Signaux :
    // "rapide-suie" (un trajet rapide, vitesse ≥ 3, qui fait de la Suie), "epure-polluant" (un véhicule qui fume épuré le vendredi),
    // "propre-epure" (un trajet sans Suie ET une Suie retirée du deck), "etranger" (un voyageur arrivé dans une ville étrangère),
    // "international-rentable" (un trajet vers l'étranger qui rapporte plus qu'il ne coûte), "partage" (deux dossiers dans un même
    // véhicule), "partage-interieur" (pareil, sans quitter la Belgique), "air" (un trajet en avion parti), "tram" (un tram parti
    // avec des passagers), "dossiers" (un des dossiers listés arrivé à temps). Vide : pas de signal.
    // 30 nov. (soir, Sophie, « le choix du futur de 2020 ») : 5 signaux comptés dans la semaine : "etranger-4" (au moins 4 arrivées
    // à l'étranger), "peu-de-fumee" (au plus 1 départ qui fume ; 0 compte), "international-rentable-3" (au moins 3 voyages
    // internationaux rentables), "oust" (au moins 1 voyageur renvoyé par choix), "lent-propre-5" (au moins 5 trajets lents et
    // propres : tous les tickets à vitesse 2 ou moins, sans Suie). Et la méthode mixte (Futures.Decide) : jusqu'à 3 critères.
    [Serializable]
    public class FuturData
    {
        // la méthode mixte : -1 (ou une mesure vide) : ce critère n'est pas compté pour ce futur
        public int seuilSignatures = -1;   // 1. dossiers-signature arrivés à temps ≥ seuil
        public int seuilSemaines = -1;     // 2. semaines où le signal est vérifié ≥ seuil (sur les 3 semaines)
        public string mesure;              // 3. suie | aLheure | etranger | billets | frais | renvoyes (la partie de 1960)
        public string mesureSens;          // ">=", "<=" ou "="
        public float seuilMesure;
        public float moyenne;              // départage : le total d'avant divisé par cette moyenne (0 : pas de méthode mixte)
        public string nom;
        public string signal;
        public string dossiers;    // pour "dossiers" : ids séparés par « | »
        public string phrase;      // ce que le joueur a fait, pour l'explication de la transition (« fait rouler le tram »)
        public bool inertie;       // le futur que le monde suit sans autre indice
        public string vers;        // le monde de 2020 où mène ce futur (VI, VE, PJ…)
    }

    // 2020 : une phrase de mémoire qui lit une issue réellement enregistrée dans une époque passée (V4.1, section 05).
    // si : « 1840:D01 » (un dossier de 1840), « 1960:M15 », ou « 1960:arc:corridor » (l'état d'un arc).
    // issue : « ok » (arrivé à temps), « ko » (enregistré, mais pas à temps), ou l'état exact d'un arc.
    // Rien d'enregistré (le dossier n'est jamais venu) : rien n'est dit.
    [Serializable]
    public class EchoData
    {
        public string si, issue, texte;
        public string origine;     // seulement depuis cette origine (A, B, C) ; vide = toujours
    }

    // 2020 : une phrase qui change selon l'origine (PJ, ES, MV : « mémoire A », « mémoire C »).
    [Serializable]
    public class TexteOrigineData
    {
        public string origine, texte;
    }

    // Un arc à résolution commune : le premier état dont tous les dossiers sont arrivés à temps l'emporte ; le dernier sert de défaut.
    [Serializable]
    public class ArcData
    {
        public string cle, nom;
        public List<ArcEtatData> etats = new List<ArcEtatData>();
    }

    [Serializable]
    public class ArcEtatData
    {
        public string nom;
        public string aTemps;      // ids des dossiers qui doivent être arrivés à temps, séparés par « | » ; vide = toujours
        public string texte;
    }

    [Serializable]
    public class TronconData
    {
        public string cle, a, b;
        public string type;        // road, rail, sea, air, tram ; 2020 : space (espace), gallery (galerie)
        public int longueur;       // en étapes
        public bool provisoire;    // tronçon de la carte de test de 2020, en attendant la vraie carte
        public float decalage;     // écart du tracé quand deux tronçons relient les mêmes villes
        public List<PointData> points = new List<PointData>(); // tracé courbe ; vide = ligne droite
        // 1840 illustré (28 nov.) : le creux de la courbe, en fraction de la longueur, d'un côté (+) ou de l'autre (−) ;
        // 0 : le réglage commun, côté alterné (MapView.Courbe)
        public float courbe;
        // 1840 illustré, écran final (28 nov.) : la courbe dessinée sur carte_1840.png (départ x, y ; contrôle x, y ; arrivée x, y,
        // en % de l'image, dans le sens a → b), le monument (clé de la ville) devant lequel il passe, et l'écart du point de
        // contrôle (px de l'image) entre deux tronçons qui partagent leur courbe. Vide : la courbe automatique (MapView.Curve).
        public List<float> bezierIllustre = new List<float>();
        public string derriere;
        public float decalageIllustre;
        public int amelioration;   // > 0 : ligne à acheter au comptoir, à ce prix
        public int lundi;          // > 0 : ligne du lundi (26 nov.), ouverte le lundi de cette semaine, gratuite ; avant, elle n'existe pas
        public int lundiAchat;     // > 0 (28 nov. soir) : ligne proposée à l'achat le lundi de cette semaine (prix : amelioration) ; pas achetée : elle n'existe pas

        public string Autre(string ville) => a == ville ? b : (b == ville ? a : null);
        public bool Touche(string ville) => a == ville || b == ville;
    }

    [Serializable]
    public class PointData
    {
        public float x, y;
    }

    [Serializable]
    public class TransportData
    {
        public string cle, nom, type;
        public int vitesse, places, cout, fumee;
        public int comptoir;       // prix au comptoir (0 = pas en vente)
        public string rarete;      // commune, peu commune, rare (tirage du comptoir, et des 3 cartes du jeudi)
        // Le jeudi (deck de 1840, 23 nov.) : les 2 améliorations possibles de la carte, au choix du joueur.
        // "vitesse" (+1 vitesse : −1 jour), "cout" (−1 F), "places" (+1 place), "fumee" (−1 fumée). Vide : pas d'amélioration.
        public string ameliorationA, ameliorationB;
        // 1960, 2020 : le nom du dessin du ticket, cherché dans Resources/Melissa/tickets <année>/ puis Resources/Provisoire/tickets <année>/
        public string image;
    }

    // Les améliorations d'une carte (le jeudi) et leur nom à l'écran.
    public static class Mod
    {
        public const string Vitesse = "vitesse", Cout = "cout", Places = "places", Fumee = "fumee";
        public static readonly string[] All = { Vitesse, Cout, Places, Fumee };

        public static string Nom(string m)
        {
            switch (m)
            {
                case Vitesse: return "−1 jour (+1 vitesse)";
                case Cout: return "−1 sou (−1 F)";
                case Places: return "+1 personne (+1 place)";
                case Fumee: return "−1 polluant (−1 fumée)";
                default: return m;
            }
        }

        public static string Court(string m)
        {
            switch (m) { case Vitesse: return "+1 vitesse"; case Cout: return "−1 F"; case Places: return "+1 place"; case Fumee: return "−1 fumée"; default: return m; }
        }
    }

    [Serializable]
    public class ActionData
    {
        public string cle, nom;
        // draw (pioche 2), peek (regarde 2 cartes, en garde 1), clean, plant, calm (Porte-voix, réglage effetPorteVoix),
        // delay (Porte-voix de 1840 : une personne gagne un jour de délai), express
        public string effet;
        public string texte;
        public int cout, comptoir;
        public string rarete;
        public bool usageUnique;   // 28 nov. (soir) : carte spéciale ; jouée, elle quitte le deck
        public bool desactivee;    // 28 nov. (soir) : ancienne carte action, plus proposée (code gardé)
    }

    [Serializable]
    public class DeckData
    {
        public string nom, description;
        public bool provisoire;                       // en attendant les decks de Sophie
        // Clés des cartes, avec les doublons. Une carte tirée au hasard à chaque partie : "?rare" ou "?commune" (un transport
        // de cette rareté), "?action" (une action), ou "?clé1|clé2|…" (une de ces cartes).
        public List<string> cartes = new List<string>();

        public static bool Hasard(string k) => !string.IsNullOrEmpty(k) && k[0] == '?';
    }

    [Serializable]
    public class ServiceData
    {
        public string nom;         // Ramonage, Replanter, Compenser
        public int prix;
    }

    [Serializable]
    public class CasData
    {
        public string cle, qui;
        public string metier;      // écrit sur la lettre après le nom (« Thomas Régnier, mineur ») ; vide = le nom seul
        public string fil;        // famille ou lignée (vdb, mar, del, lam) ; vide pour les autres
        public string variante;    // "ok" / "ko" : n'apparaît que si l'ancêtre a réussi / raté
        public string requiert;    // "fil:variante" : condition supplémentaire
        public string ville;
        public string id;          // identifiant stable du GDD (D01 à D29 en 1840)
        public string arc;         // fil narratif du GDD (martens, filature, dumont…), pour les retours à venir
        public int jour;           // jour OUVERT où la personne se présente, sans tirage (1 à 9 en 1840 : jour 4 = lundi de la semaine 2)
        // Avec tirage (GDD 1840 v5, section 03) :
        public string apres;       // CONDITIONNEL : ids séparés par « | » ; vient seulement après qu'UN d'eux s'est présenté un jour d'avant
        public int semaine;        // PIVOT : ne vient que cette semaine-là (1, 2, 3), et vient forcément (au plus tard son dernier jour)
        public bool avecUrgence;   // PIVOT : ne vient qu'un jour où un autre cas doit arriver le jour même (fenêtre 1)
        public int semaineMin;     // 1960 : pas avant cette semaine (05 Verbruggen en Ouverture : 2 ; 11 Wouters en Enracinement : 3)
        public bool premierJour;   // 1960 : vient forcément le premier jour ouvert (A1, B1, C1)
        public string signature;   // 1960 : le futur de 2020 que pousse ce dossier s'il arrive à temps ; vide = neutre
        public string contexte;    // 1960 : la phrase du monde, dite au guichet après la demande
        // 2020 (V4.1, section 07) :
        public int jourImpose;     // vient forcément ce jour ouvert-là, et pas un autre (Lina : 9)
        public bool obligatoire;   // vient forcément dans la partie (dossiers de monde partagé et d'origine : au plus tard en fin de semaine 2)
        public string origine;     // seulement depuis ces origines, séparées par « | » (OA : A) ; vide = toujours
        public List<TexteOrigineData> parOrigine = new List<TexteOrigineData>(); // phrase de mémoire selon l'origine
        public List<EchoData> echos = new List<EchoData>();                       // phrases d'archives, selon les issues passées

        public string[] Apres => string.IsNullOrEmpty(apres) ? new string[0] : apres.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
        public int places;
        public int fenetre;        // GDD v6 : N jours du calendrier, apparition et pause comprises (J+1 = le jour même)
        public int delai;          // sans fenêtre (1960, 2020) : dernier jour à l'heure, en jour du calendrier
        public int prime;          // le bonus, versé si la personne arrive à l'heure (proto v2 : l'ancienne prime)
        public int billet;         // payé au guichet, encaissé le soir au départ du trajet, toutes places comprises
        public bool etranger;      // Paris, Lille, Londres : compte pour le monde « Étranger » de 1960
        public string replique, texteOk, texteKo;
        // issues courtes du GDD v6 (une phrase) ; texteOk = à temps. Vide : texteKo à la place.
        public string texteRetard, texteMauvaiseVille, texteRefus, texteBanc, echo1960;
        public string provisoire;  // ce qui reste à décider pour ce cas
        // Visage : "f", "m", "fille", "garcon", un numéro de dessin ("7") pour l'imposer, ou vide (n'importe lequel).
        public string visage;
        // 30 nov. (2020) : un portrait fixé, dans le dossier illustré de l'époque (Lina : « perso/lina ») ; vide : tiré au hasard
        public string portrait;

        public bool EstFamille => !string.IsNullOrEmpty(fil);

        // Dernier jour à l'heure, pour une personne arrivée le jour « apparition » du calendrier :
        // apparition + fenêtre − 1 (la pause compte). Sans fenêtre : le délai du JSON.
        public int Echeance(int apparition) => fenetre > 0 ? apparition + fenetre - 1 : delai;

        public string Texte(string issue)
        {
            string t = null;
            switch (issue)
            {
                case Issue.ATemps: t = texteOk; break;
                case Issue.EnRetard: t = texteRetard; break;
                case Issue.MauvaiseVille: t = texteMauvaiseVille; break;
                case Issue.Refuse: t = texteRefus; break;
            }
            return !string.IsNullOrEmpty(t) ? t : issue == Issue.ATemps ? texteOk : texteKo;
        }

        public bool Present(IDictionary<string, string> variantes)
        {
            if (!string.IsNullOrEmpty(variante) && !string.IsNullOrEmpty(fil))
            {
                if (!variantes.TryGetValue(fil, out var v) || v != variante) return false;
            }
            if (!string.IsNullOrEmpty(requiert))
            {
                var p = requiert.Split(':');
                if (p.Length == 2 && (!variantes.TryGetValue(p[0], out var v2) || v2 != p[1])) return false;
            }
            return true;
        }
    }

    [Serializable]
    public class FamilleData
    {
        public string cle, nom, question;
    }

    [Serializable]
    public class EtiquetteData
    {
        public string texte;
        public float x, y, taille;
        public bool italique;
    }

    // Les issues d'un dossier (GDD 1840 v6), telles qu'elles sont enregistrées dans le bilan.
    public static class Issue
    {
        public const string ATemps = "à l’heure";
        public const string EnRetard = "en retard";
        public const string MauvaiseVille = "mauvaise ville";
        public const string Refuse = "refusé";             // « Refuser », ou encore là à la fin du dernier jour
        public const string Parti = "parti";               // réglage fileLeSoir = "part" : reparti seul le soir
    }

    public static class TypeNames
    {
        public static string Nom(string type)
        {
            switch (type) { case "road": return "route"; case "rail": return "rail"; case "sea": return "mer"; case "air": return "air"; case "tram": return "tram"; case "space": return "espace"; case "gallery": return "galerie"; default: return type; }
        }

        public static string Par(string type)
        {
            switch (type) { case "road": return "la route"; case "rail": return "le rail"; case "sea": return "la mer"; case "air": return "les airs"; case "tram": return "les voies du tram"; case "space": return "l’espace"; case "gallery": return "les galeries"; default: return type; }
        }

        // « pas d'eau vers Paris » (27 nov., le voyageur d'abord) : le début de la raison écrite sur un ticket qui ne va pas.
        public static string Pas(string type)
        {
            switch (type) { case "road": return "pas de route"; case "rail": return "pas de rail"; case "sea": return "pas d’eau"; case "air": return "pas de ligne aérienne"; case "tram": return "pas de tram"; case "space": return "pas de ligne spatiale"; case "gallery": return "pas de galerie"; default: return "pas de " + type; }
        }
    }
}
