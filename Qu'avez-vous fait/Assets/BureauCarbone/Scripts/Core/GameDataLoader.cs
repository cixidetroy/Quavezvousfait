using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BureauCarbone
{
    // Lit le JSON des données et signale les erreurs probables (ville inconnue, tronçon sans carte possible…).
    public static class GameDataLoader
    {
        static readonly string[] Types = { "road", "rail", "sea", "air" };
        static readonly string[] Effects = { "draw", "peek", "clean", "plant", "calm", "delay", "express" };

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
            foreach (var e in d.epoques)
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
                    if (!dk.provisoire && dk.cartes.Count != d.parametres.tailleDeck)
                        w.Add(p + "deck « " + dk.nom + " » : " + dk.cartes.Count + " cartes au lieu de " + d.parametres.tailleDeck + ".");
                }
                foreach (var c in e.cas)
                {
                    if (e.Ville(c.ville) == null) w.Add(p + c.qui + " : ville inconnue « " + c.ville + " ».");
                    if (c.jour < 1 || c.jour > turns) w.Add(p + c.qui + " : jour " + c.jour + " hors de l'époque (" + turns + " jours ouverts).");
                    else if (c.fenetre <= 0 && c.delai < open[c.jour - 1]) w.Add(p + c.qui + " : délai avant son jour d'arrivée.");
                    if (c.fenetre < 0) w.Add(p + c.qui + " : fenêtre négative.");
                    foreach (var id in c.Apres)
                        if (!e.cas.Any(o => o.id == id && o != c)) w.Add(p + c.qui + " : « après » " + id + ", cas inconnu.");
                    if (c.semaine > 0 && TirageData.Actif(e) && c.semaine > open.Count(x => !open.Contains(x - 1))) w.Add(p + c.qui + " : semaine " + c.semaine + " hors de l'époque.");
                    if (c.places > 1 && e.transports.Count > 0 && c.places > e.transports.Max(t => t.places)) w.Add(p + c.qui + " : groupe plus grand que tous les véhicules.");
                }
            }
            return w;
        }
    }
}
