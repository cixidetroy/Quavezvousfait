using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BureauCarbone
{
    // Ce que la fin d'une époque transmet au niveau suivant (proto 1840 v2) : le monde choisi, le sort de chaque cas,
    // la Suie, l'argent et le deck final, les départs vers l'étranger. Affiché sur l'écran de fin et enregistré en JSON.
    [Serializable]
    public class Bilan
    {
        public string epoque, monde, deckDepart;
        public int argent, suie, voyageursEtranger, seuilPollution, seuilEtranger;
        public List<string> deck = new List<string>();
        public List<BilanCas> cas = new List<BilanCas>();
        // 1960 : le monde joué, le futur de 2020 (dans « monde »), sa raison, les scores, l'état des arcs, les lignes ouvertes
        public string mondeJoue, raison, departage;
        public List<BilanFutur> futurs = new List<BilanFutur>();
        public List<string> arcs = new List<string>();
        public List<string> lignes = new List<string>();
        // 2020 : l'origine, les épilogues, la pénalité de Suie et le score final (argent − pénalité)
        public string origine;
        public int penaliteSuie, score;
        public List<string> epilogues = new List<string>();

        public static Bilan From(GameState s)
        {
            var b = new Bilan
            {
                epoque = s.Era.id, monde = s.World, deckDepart = s.DeckName, argent = s.Money, suie = s.SuieCount,
                voyageursEtranger = s.ForeignServed, seuilPollution = s.P.seuilPollution, seuilEtranger = s.P.seuilEtranger,
                deck = s.Deck.Select(c => c.Name).OrderBy(n => n).ToList(),
                mondeJoue = s.Monde?.nom, raison = s.Future?.Raison, departage = s.Future?.Departage,
                origine = s.Origin, penaliteSuie = Epilogue.Penalty(s), score = Epilogue.Score(s)
            };
            foreach (var l in Epilogue.Lines(s)) b.epilogues.Add(l.Titre + " : " + l.Texte);
            if (s.Future != null)
                foreach (var f in s.Future.Scores)
                    b.futurs.Add(new BilanFutur { nom = f.Nom, signatures = f.Signatures, semaines = f.Semaines, total = f.Total });
            foreach (var a in s.Era.arcs) { var e = Futures.ArcState(s, a); if (e != null) b.arcs.Add(a.nom + " : " + e.nom + ". " + e.texte); }
            b.lignes = s.Upgrades.Select(k => s.Era.Troncon(k)).Where(e => e != null)
                .Select(e => s.Era.NomVille(e.a) + "–" + s.Era.NomVille(e.b) + " (" + TypeNames.Nom(e.type) + ")").ToList();
            foreach (var c in s.Era.cas)
            {
                if (!c.Present(s.Variants)) continue;
                b.cas.Add(new BilanCas { cle = c.cle, qui = c.qui, resultat = s.Outcomes.TryGetValue(c.cle, out var o) ? o : "pas venu" });
            }
            return b;
        }

        // Enregistré dans le dossier de sauvegarde du jeu (sur itch.io, celui du navigateur). Renvoie le chemin, ou null.
        public string Save()
        {
            try
            {
                var path = Path.Combine(Application.persistentDataPath, "bilan-" + epoque + ".json");
                File.WriteAllText(path, JsonUtility.ToJson(this, true));
                return path;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Bureau carbone] Bilan non enregistré : " + ex.Message);
                return null;
            }
        }
    }

    [Serializable]
    public class BilanCas
    {
        public string cle, qui, resultat;
    }

    [Serializable]
    public class BilanFutur
    {
        public string nom;
        public int signatures, semaines, total;
    }
}
