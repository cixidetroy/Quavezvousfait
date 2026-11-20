using System;
using System.Collections.Generic;

namespace BureauCarbone
{
    // Données du jeu, telles qu'elles sont dans Resources/bureau-carbone-v0.json.
    // Noms de champs proches de ceux de l'éditeur. Tout chiffre est un paramètre, jamais une constante du code.

    [Serializable]
    public class GameData
    {
        public string version;
        public Parametres parametres;
        public List<EpoqueData> epoques = new List<EpoqueData>();

        public EpoqueData Epoque(string id) => epoques.Find(e => e.id == id);
    }

    [Serializable]
    public class Parametres
    {
        public int journees = 6;          // journées par époque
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
        public float zoneMorteDepart = 30; // pixels ignorés autour de la ville de départ pour l'aimantation
        public int tailleDeck = 8;        // taille d'un deck de départ (les decks provisoires peuvent différer)
        // Porte-voix : "prime" = cette nuit, le banc ne perd pas de prime (proposition du 18 nov.) ;
        // "salle" = personne ne quitte la salle ce soir ; "banc" = +1 place sur le banc ce soir
        public string effetPorteVoix = "prime";
        // Fin de 1840 (proto v2, 20 nov.) : le monde de 1960. Pollution si la Suie du deck atteint seuilPollution,
        // sinon Étranger si les voyageurs partis vers l'étranger atteignent seuilEtranger, sinon « sinon ». 0 = pas de choix.
        public int seuilPollution = 4;
        public int seuilEtranger = 3;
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
        public List<string> dates = new List<string>();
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

        public VilleData Ville(string cle) => villes.Find(v => v.cle == cle);
        public string NomVille(string cle) => Ville(cle)?.nom ?? cle;
        public TronconData Troncon(string cle) => troncons.Find(t => t.cle == cle);
        public DeckData Deck(string nom) => decks.Find(d => d.nom == nom) ?? (decks.Count > 0 ? decks[0] : null);
        public string Date(int jour) => jour >= 1 && jour <= dates.Count ? dates[jour - 1] : "";
        // « mardi » : le jour de la semaine, premier mot de la date
        public string Weekday(int jour) { var d = Date(jour); int i = d.IndexOf(' '); return i > 0 ? d.Substring(0, i) : "jour " + jour; }
        public string Deadline(int jour) => "au plus tard " + Weekday(jour);
    }

    [Serializable]
    public class VilleData
    {
        public string cle, nom;
        public float x, y;
        public bool etiquetteAGauche;
        public float decalageEtiquette;
    }

    [Serializable]
    public class TronconData
    {
        public string cle, a, b;
        public string type;        // road, rail, sea, air
        public int longueur;       // en étapes
        public float decalage;     // écart du tracé quand deux tronçons relient les mêmes villes
        public List<PointData> points = new List<PointData>(); // tracé courbe ; vide = ligne droite
        public int amelioration;   // > 0 : ligne à acheter au comptoir, à ce prix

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
        public string rarete;      // commune, peu commune, rare (tirage du comptoir)
    }

    [Serializable]
    public class ActionData
    {
        public string cle, nom;
        public string effet;       // draw, clean, plant, calm, express
        public string texte;
        public int cout, comptoir;
        public string rarete;
    }

    [Serializable]
    public class DeckData
    {
        public string nom, description;
        public bool provisoire;                       // en attendant les decks de Sophie
        public List<string> cartes = new List<string>(); // clés des cartes, avec les doublons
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
        public string fil;         // famille ou lignée (vdb, mar, del, lam) ; vide pour les autres
        public string variante;    // "ok" / "ko" : n'apparaît que si l'ancêtre a réussi / raté
        public string requiert;    // "fil:variante" : condition supplémentaire
        public string ville;
        public int jour, places, delai;
        public int prime;          // le bonus, versé si la personne arrive à l'heure (proto v2 : l'ancienne prime)
        public int billet;         // payé au guichet, encaissé le soir au départ du trajet, toutes places comprises
        public bool etranger;      // Paris, Lille, Londres : compte pour le monde « Étranger » de 1960
        public string replique, texteOk, texteKo;
        public string provisoire;  // ce qui reste à décider pour ce cas

        public bool EstFamille => !string.IsNullOrEmpty(fil);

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

    public static class TypeNames
    {
        public static string Nom(string type)
        {
            switch (type) { case "road": return "route"; case "rail": return "rail"; case "sea": return "mer"; case "air": return "air"; default: return type; }
        }

        public static string Par(string type)
        {
            switch (type) { case "road": return "la route"; case "rail": return "le rail"; case "sea": return "la mer"; case "air": return "les airs"; default: return type; }
        }
    }
}
