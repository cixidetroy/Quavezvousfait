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
        public Color[] Sky; // par palier de dégradation 0..3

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
                        Sky = new[] { Hex("#FFFFFF"), Hex("#E2E2E2"), Hex("#B8B8B8"), Hex("#6E6E6E") }
                    };
                case "1960":
                    return new EraTheme
                    {
                        Ink = Hex("#1C1C1C"), Paper = Hex("#FBF5E6"), Soft = Hex("#EFE4C9"), Muted = Hex("#5A5246"),
                        Accent = Hex("#C9372C"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#9FD0EE"), Land = Hex("#F3E2B3"),
                        TopBg = Hex("#2E5FA8"), TopInk = Hex("#FFFFFF"), Delta = Hex("#FFE08A"), Stroke = 2f,
                        TitleFont = FontLib.Get(FontLib.PatrickHand), UiFont = FontLib.Get(FontLib.PatrickHand),
                        LetterFont = FontLib.Get(FontLib.SpecialElite), LetterSize = 19,
                        Sky = new[] { Hex("#8FC9F0"), Hex("#A8C2D2"), Hex("#9AA0A3"), Hex("#4E4E4C") }
                    };
                case "2020":
                    return new EraTheme
                    {
                        Ink = Hex("#111111"), Paper = Hex("#FFFFFF"), Soft = Hex("#FFF3A0"), Muted = Hex("#333333"),
                        Accent = Hex("#E6007E"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#7FD3EF"), Land = Hex("#FFF3A0"),
                        TopBg = Hex("#FFE600"), TopInk = Hex("#111111"), Delta = Hex("#E6007E"), Stroke = 3f,
                        TitleFont = FontLib.Get(FontLib.Bangers), UiFont = FontLib.Get(FontLib.ComicNeue),
                        LetterFont = FontLib.Get(FontLib.ComicNeue), LetterSize = 19,
                        Sky = new[] { Hex("#5CC8F0"), Hex("#9DB8C2"), Hex("#8C8C86"), Hex("#3B3632") }
                    };
                default: // 2100 : prologue et fin
                    return new EraTheme
                    {
                        Ink = Hex("#EDEAE2"), Paper = Hex("#1A1D22"), Soft = Hex("#262A31"), Muted = Hex("#A7A49B"),
                        Accent = Hex("#E6B450"), AccentInk = Hex("#1A1D22"), Sea = Hex("#2B3A46"), Land = Hex("#3A3A36"),
                        TopBg = Hex("#1A1D22"), TopInk = Hex("#EDEAE2"), Delta = Hex("#E6B450"), Stroke = 1.6f,
                        TitleFont = FontLib.Get(FontLib.IMFell), UiFont = FontLib.Get(FontLib.Inter),
                        LetterFont = FontLib.Get(FontLib.Caveat), LetterSize = 24,
                        Sky = new[] { Hex("#2B3A46"), Hex("#2B3A46"), Hex("#2B3A46"), Hex("#2B3A46") }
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
        public const string SpecialElite = "SpecialElite-Regular";
        public const string Bangers = "Bangers-Regular";
        public const string ComicNeue = "ComicNeue-Regular";
        public const string Inter = "Inter-Regular";

        static Font builtin;
        static readonly System.Collections.Generic.Dictionary<string, Font> cache = new System.Collections.Generic.Dictionary<string, Font>();

        public static Font Get(string name)
        {
            if (cache.TryGetValue(name, out var f) && f != null) return f;
            f = Resources.Load<Font>("Fonts/" + name);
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
