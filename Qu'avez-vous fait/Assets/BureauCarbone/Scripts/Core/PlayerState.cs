using System;
using System.Collections.Generic;

namespace BureauCarbone
{
    // L'état du joueur traverse les trois époques sans remise à zéro.
    [Serializable]
    public class PlayerState
    {
        public int argent;
        public int enfants;
        public int monde;
        public HashSet<string> flags = new HashSet<string>();

        public PlayerState(ConfigData config)
        {
            config = config ?? new ConfigData();
            argent = config.argent;
            enfants = config.enfants;
            monde = config.monde;
        }

        public PlayerState Clone()
        {
            var c = (PlayerState)MemberwiseClone();
            c.flags = new HashSet<string>(flags);
            return c;
        }

        public bool TryGet(string variable, out int value)
        {
            switch (variable.ToLowerInvariant())
            {
                case "argent": value = argent; return true;
                case "enfants": value = enfants; return true;
                case "monde": value = monde; return true;
                default: value = 0; return false;
            }
        }

        public void Apply(OptionData o)
        {
            argent += o.argent;
            enfants += o.enfants;
            monde += o.monde;
            foreach (var f in SplitFlags(o.flags)) flags.Add(f);
        }

        public static IEnumerable<string> SplitFlags(string s)
        {
            if (string.IsNullOrEmpty(s)) yield break;
            foreach (var part in s.Split(','))
            {
                var f = part.Trim();
                if (f.Length > 0) yield return f;
            }
        }

        // Palier de dégradation de l'interface (GDD, « Dégradation de l'interface »).
        public int Palier => monde >= 30 ? 3 : monde >= 18 ? 2 : monde >= 8 ? 1 : 0;
    }
}
