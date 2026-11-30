using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BureauCarbone
{
    // Lit le JSON des données et signale les erreurs probables (ville inconnue, tronçon sans carte possible…).
    public static class GameDataLoader
    {
        static readonly string[] Types = { "road", "rail", "sea", "air", "tram", "space", "gallery" };
        static readonly string[] Signals = { "", "rapide-suie", "epure-polluant", "propre-epure", "etranger", "international-rentable", "partage", "partage-interieur", "air", "tram", "dossiers",
            // 30 nov. (soir) : les signaux comptés dans la semaine (le choix du futur de 2020)
            "etranger-4", "peu-de-fumee", "international-rentable-3", "oust", "lent-propre-5" };
        static readonly string[] Effects = { "draw", "peek", "clean", "plant", "calm", "delay", "express", "rappel", "vitesse", "groupe", "raccourci", "requisition", "rationne" };

        // vide = pas encore donnée (comptée comme commune)
        static bool Rarete(string r) => string.IsNullOrEmpty(r) || r == "commune" || r == "peu commune" || r == "rare";

        public static GameData Parse(string json, out List<string> warnings)
        {
            var d = JsonUtility.FromJson<GameData>(json);
            if (d == null || d.epoques == null || d.epoques.Count == 0) throw new Exception("aucune époque dans le fichier.");
            if (d.parametres == null) d.parametres = new Parametres();
            warnings = Validate(d);
            return d;
        }

        public static List<string> Validate(GameData d)
        {
            var w = new List<string>();
            var pv = d.parametres.effetPorteVoix;
            if (pv != "prime" && pv != "salle" && pv != "banc") w.Add("réglage effetPorteVoix : « " + pv + " » inconnu (prime, salle ou banc).");
            // une époque à mondes (1960) se vérifie monde par monde, telle que le jeu la taille
            var eras = new List<EpoqueData>();
            foreach (var e in d.epoques)
            {
                if (e.mondes == null || e.mondes.Count == 0) { eras.Add(e); continue; }
                foreach (var m in e.mondes)
                {
                    string p = e.id + " " + m.nom + " : ";
                    foreach (var k in m.cartes) if (e.transports.All(t => t.cle != k)) w.Add(p + "carte inconnue « " + k + " ».");
                    foreach (var c in m.correspondances) if (!m.cartes.Contains(c.vers)) w.Add(p + c.de + " devient « " + c.vers + " », qui n’est pas une carte du monde.");
                    if (m.futurs.Count > 0 && m.futurs.Count(f => f.inertie) != 1) w.Add(p + "il faut un seul futur d’inertie.");
                    int ei = d.epoques.IndexOf(e);
                    var nextEra = ei + 1 < d.epoques.Count ? d.epoques[ei + 1] : null;
                    foreach (var f in m.futurs)
                        if (nextEra != null && nextEra.mondes.Count > 0 && nextEra.Monde(f.vers) == null) w.Add(p + f.nom + " : mène à un monde inconnu « " + f.vers + " ».");
                    foreach (var f in m.futurs) if (Array.IndexOf(Signals, f.signal ?? "") < 0) w.Add(p + f.nom + " : signal inconnu « " + f.signal + " ».");
                    foreach (var c in m.cas)
                        if (!string.IsNullOrEmpty(c.signature) && m.futurs.All(f => f.nom != c.signature)) w.Add(p + c.qui + " : futur inconnu « " + c.signature + " ».");
                    // 2020 : chaque origine possible du monde (ses dossiers d'origine changent)
                    var origins = string.IsNullOrEmpty(m.origines) ? new[] { (string)null } : m.origines.Split('|');
                    foreach (var o in origins)
                    {
                        var cut = DayFlow.ForWorld(e, m.cle, o);
                        cut.id = e.id + " " + m.nom + (o != null ? " depuis " + o : "");
                        eras.Add(cut);
                    }
                }
            }
            foreach (var e in eras)
            {
                string p = e.id + " : ";
                if (e.Ville("bru") == null) w.Add(p + "pas de Bruxelles, d'où partent tous les trajets.");
                var open = e.JoursOuverts(d.parametres.journees);
                int turns = open.Count, last = open.Count > 0 ? open.Max() : 0;
                if (e.dates.Count < last) w.Add(p + e.dates.Count + " dates pour un calendrier de " + last + " jours.");
                for (int i = 1; i < open.Count; i++) if (open[i] <= open[i - 1]) w.Add(p + "jours ouverts dans le désordre.");
                if (TirageData.Actif(e) && e.tirage.min > e.tirage.max) w.Add(p + "tirage : min plus grand que max.");
                foreach (var t in e.troncons)
                {
                    if (e.Ville(t.a) == null || e.Ville(t.b) == null) w.Add(p + "tronçon " + t.cle + " : ville inconnue.");
                    if (Array.IndexOf(Types, t.type) < 0) w.Add(p + "tronçon " + t.cle + " : type inconnu « " + t.type + " ».");
                    if (t.longueur <= 0) w.Add(p + "tronçon " + t.cle + " : longueur nulle.");
                }
                // 30 nov. (1960, réseau par monde) : un dossier vers une ville absente de ce monde
                foreach (var c in e.cas) if (!string.IsNullOrEmpty(c.ville) && e.Ville(c.ville) == null) w.Add(p + c.qui + " : va vers « " + c.ville + " », absente de ce monde.");
                foreach (var c in e.transports)
                {
                    if (Array.IndexOf(Types, c.type) < 0) w.Add(p + c.nom + " : type inconnu « " + c.type + " ».");
                    if (!e.troncons.Any(t => t.type == c.type)) w.Add(p + c.nom + " : aucun tronçon de type " + c.type + " sur la carte.");
                    if (!Rarete(c.rarete)) w.Add(p + c.nom + " : rareté inconnue « " + c.rarete + " ».");
                    foreach (var m in new[] { c.ameliorationA, c.ameliorationB })
                        if (!string.IsNullOrEmpty(m) && Array.IndexOf(Mod.All, m) < 0) w.Add(p + c.nom + " : amélioration inconnue « " + m + " ».");
                }
                foreach (var a in e.actions)
                {
                    if (Array.IndexOf(Effects, a.effet) < 0) w.Add(p + a.nom + " : effet inconnu « " + a.effet + " ».");
                    if (!Rarete(a.rarete)) w.Add(p + a.nom + " : rareté inconnue « " + a.rarete + " ».");
                }
                if (e.decks.Count == 0) w.Add(p + "aucun deck de départ.");
                foreach (var dk in e.decks)
                {
                    foreach (var k in dk.cartes)
                    {
                        var cands = DayFlow.Candidates(e, k);
                        if (cands.Count == 0) w.Add(p + "deck « " + dk.nom + " » : aucune carte pour le tirage « " + k + " ».");
                        foreach (var x in cands)
                            if (DayFlow.CardName(e, x) == null) w.Add(p + "deck « " + dk.nom + " » : carte inconnue « " + x + " ».");
                    }
                    // un deck provisoire (les anciens packs) peut ne pas avoir la bonne taille
                    if (!dk.provisoire && dk.cartes.Count != (e.tailleDeck > 0 ? e.tailleDeck : d.parametres.tailleDeck))
                        w.Add(p + "deck « " + dk.nom + " » : " + dk.cartes.Count + " cartes au lieu de " + (e.tailleDeck > 0 ? e.tailleDeck : d.parametres.tailleDeck) + ".");
                }
                if (e.cas.Select(c => c.cle).Distinct().Count() != e.cas.Count) w.Add(p + "deux dossiers ont la même clé.");
                foreach (var c in e.cas)
                {
                    if (c.semaineMin > 0 && c.premierJour) w.Add(p + c.qui + " : premier jour et semaine minimale à la fois.");
                    if (e.Ville(c.ville) == null) w.Add(p + c.qui + " : ville inconnue « " + c.ville + " ».");
                    if (c.jour < 1 || c.jour > turns) w.Add(p + c.qui + " : jour " + c.jour + " hors de l'époque (" + turns + " jours ouverts).");
                    else if (c.fenetre <= 0 && c.delai < open[c.jour - 1]) w.Add(p + c.qui + " : délai avant son jour d'arrivée.");
                    if (c.fenetre < 0) w.Add(p + c.qui + " : fenêtre négative.");
                    foreach (var id in c.Apres)
                        if (!e.cas.Any(o => o.id == id && o != c)) w.Add(p + c.qui + " : « après » " + id + ", cas inconnu.");
                    if (c.semaine > 0 && TirageData.Actif(e) && c.semaine > open.Count(x => !open.Contains(x - 1))) w.Add(p + c.qui + " : semaine " + c.semaine + " hors de l'époque.");
                    if (c.jourImpose > turns) w.Add(p + c.qui + " : jour imposé " + c.jourImpose + " hors de l'époque.");
                    if (!Reachable(e).Contains(c.ville)) w.Add(p + c.qui + " : " + e.NomVille(c.ville) + " ne peut être atteinte par aucune carte depuis Bruxelles.");
                    if (c.places > 1 && e.transports.Count > 0 && c.places > e.transports.Max(t => t.places)) w.Add(p + c.qui + " : groupe plus grand que tous les véhicules.");
                }
            }
            return w;
        }

        // Les villes qu'on peut atteindre depuis Bruxelles avec les cartes de l'époque (lignes du lundi et à acheter comprises).
        static HashSet<string> Reachable(EpoqueData e)
        {
            var types = new HashSet<string>(e.transports.Select(t => t.type));
            var seen = new HashSet<string> { "bru" };
            var todo = new Queue<string>(seen);
            while (todo.Count > 0)
            {
                var v = todo.Dequeue();
                foreach (var t in e.troncons.Where(x => types.Contains(x.type) && x.Touche(v)))
                    if (seen.Add(t.Autre(v))) todo.Enqueue(t.Autre(v));
            }
            return seen;
        }
    }
}
