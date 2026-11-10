using UnityEngine;

namespace BureauCarbone
{
    // Couleurs et polices de chaque époque (reprises de la maquette).
    public class EraTheme
    {
        public Color Ink, Paper, Soft, Muted, Accent, AccentInk, Sea, Land, TopBg, TopInk, Delta;
        public float Stroke;
        public Font TitleFont, UiFont, LetterFont;
        public int LetterSize;
        public Color Tree, RecitBg, RecitInk; // arbres de la carte, cases de récitatif

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static EraTheme For(string era)
        {
            switch (era)
            {
                case "1840":
                    return new EraTheme
                    {
                        Ink = Hex("#141414"), Paper = Hex("#FFFFFF"), Soft = Hex("#EDEDED"), Muted = Hex("#4A4A4A"),
                        Accent = Hex("#141414"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#E8E8E8"), Land = Hex("#FFFFFF"),
                        TopBg = Hex("#FFFFFF"), TopInk = Hex("#141414"), Delta = Hex("#141414"), Stroke = 1.6f,
                        TitleFont = FontLib.Get(FontLib.IMFell), UiFont = FontLib.Get(FontLib.IMFell),
                        LetterFont = FontLib.Get(FontLib.Caveat), LetterSize = 25,
                        Tree = Hex("#FFFFFF"), RecitBg = Hex("#FFFFFF"), RecitInk = Hex("#141414")
                    };
                case "1960":
                    return new EraTheme
                    {
                        Ink = Hex("#1C1C1C"), Paper = Hex("#FBF5E6"), Soft = Hex("#EFE4C9"), Muted = Hex("#5A5246"),
                        Accent = Hex("#D8312C"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#8CC4E8"), Land = Hex("#F2DFA7"),
                        TopBg = Hex("#2E5FA8"), TopInk = Hex("#FFFFFF"), Delta = Hex("#FFE08A"), Stroke = 2f,
                        TitleFont = FontLib.Get(FontLib.PatrickHandSC), UiFont = FontLib.Get(FontLib.PatrickHandSC),
                        LetterFont = FontLib.Get(FontLib.SpecialElite), LetterSize = 19,
                        Tree = Hex("#5BA44B"), RecitBg = Hex("#F5D33B"), RecitInk = Hex("#1C1C1C")
                    };
                case "2020":
                    return new EraTheme
                    {
                        Ink = Hex("#111111"), Paper = Hex("#FFFFFF"), Soft = Hex("#FFF3A0"), Muted = Hex("#333333"),
                        Accent = Hex("#E6007E"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#7FD3EF"), Land = Hex("#FFF3A0"),
                        TopBg = Hex("#FFE600"), TopInk = Hex("#111111"), Delta = Hex("#E6007E"), Stroke = 3f,
                        TitleFont = FontLib.Get(FontLib.Bangers), UiFont = FontLib.Get(FontLib.ComicNeue),
                        LetterFont = FontLib.Get(FontLib.ComicNeue), LetterSize = 19,
                        Tree = Hex("#3BB54A"), RecitBg = Hex("#FFE600"), RecitInk = Hex("#111111")
                    };
                default: // 2100 : prologue et fin
                    return new EraTheme
                    {
                        Ink = Hex("#EDEAE2"), Paper = Hex("#1A1D22"), Soft = Hex("#262A31"), Muted = Hex("#A7A49B"),
                        Accent = Hex("#E6B450"), AccentInk = Hex("#1A1D22"), Sea = Hex("#2B3A46"), Land = Hex("#3A3A36"),
                        TopBg = Hex("#1A1D22"), TopInk = Hex("#EDEAE2"), Delta = Hex("#E6B450"), Stroke = 1.6f,
                        TitleFont = FontLib.Get(FontLib.IMFell), UiFont = FontLib.Get(FontLib.Inter),
                        LetterFont = FontLib.Get(FontLib.Caveat), LetterSize = 24,
                        Tree = Hex("#55704A"), RecitBg = Hex("#E6B450"), RecitInk = Hex("#1A1D22")
                    };
            }
        }

        // Papier qui jaunit avec le palier (le prologue et la fin ne bougent pas).
        public Color LetterPaper(int palier, string era)
        {
            if (era == "2100" || era == null) return Paper;
            switch (palier)
            {
                case 1: return Hex("#F6EEDC");
                case 2: return Hex("#EFE3C4");
                case 3: return Hex("#E3D3AC");
                default: return Paper;
            }
        }
    }

    // Polices : dépose les fichiers .ttf dans Assets/BureauCarbone/Resources/Fonts/
    // avec ces noms exacts (Google Fonts). Sans eux, la police intégrée de Unity est utilisée.
    public static class FontLib
    {
        public const string IMFell = "IMFellEnglish-Regular";
        public const string Caveat = "Caveat-Regular";
        public const string PatrickHand = "PatrickHand-Regular";
        public const string PatrickHandSC = "PatrickHandSC-Regular";
        public const string SpecialElite = "SpecialElite-Regular";
        public const string Bangers = "Bangers-Regular";
        public const string ComicNeue = "ComicNeue-Regular";
        public const string Inter = "Inter-Regular";

        static Font builtin;
        static readonly System.Collections.Generic.Dictionary<string, Font> cache = new System.Collections.Generic.Dictionary<string, Font>();

        // Patrick Hand SC retombe sur Patrick Hand s'il manque, comme dans la maquette.
        static readonly System.Collections.Generic.Dictionary<string, string> fallbacks =
            new System.Collections.Generic.Dictionary<string, string> { [PatrickHandSC] = PatrickHand };

        public static Font Get(string name)
        {
            if (cache.TryGetValue(name, out var f) && f != null) return f;
            f = Resources.Load<Font>("Fonts/" + name);
            if (f == null && fallbacks.TryGetValue(name, out var alt)) f = Get(alt);
            if (f == null)
            {
                if (builtin == null) builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                f = builtin;
            }
            cache[name] = f;
            return f;
        }
    }
}
