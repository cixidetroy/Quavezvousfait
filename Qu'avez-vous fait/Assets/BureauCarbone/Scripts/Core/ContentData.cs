using System;
using System.Collections.Generic;

namespace BureauCarbone
{
    // Classes qui miroitent le JSON exporté par l'arbre des dossiers.
    // Les noms de champs doivent rester identiques aux clés du JSON (JsonUtility).

    [Serializable]
    public class ConfigData
    {
        public int argent = 0;
        public int enfants = 5;
        public int monde = 0;
        public int max = 4;
    }

    [Serializable]
    public class OptionData
    {
        public string label;
        public int argent;
        public int enfants;
        public int monde;
        public string flags;   // plusieurs flags séparés par des virgules
        public string result;
    }

    [Serializable]
    public class DossierData
    {
        public string id;
        public string era;     // "1840", "1960" ou "2020"
        public int order;
        public string title;
        public string from;
        public string text;
        public string cond;
        public List<OptionData> options = new List<OptionData>();
    }

    [Serializable]
    public class FinData
    {
        public string id;
        public int order;
        public string title;
        public string cond;
        public string text;
    }

    [Serializable]
    public class TreeData
    {
        public ConfigData config = new ConfigData();
        public List<DossierData> dossiers = new List<DossierData>();
        public List<FinData> fins = new List<FinData>();

        public int Max => config != null && config.max > 0 ? config.max : 4;
    }
}
