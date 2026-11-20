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

        public static Bilan From(GameState s)
        {
            var b = new Bilan
            {
                epoque = s.Era.id, monde = s.World, deckDepart = s.DeckName, argent = s.Money, suie = s.SuieCount,
                voyageursEtranger = s.ForeignServed, seuilPollution = s.P.seuilPollution, seuilEtranger = s.P.seuilEtranger,
                deck = s.Deck.Select(c => c.Name).OrderBy(n => n).ToList()
            };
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
}
