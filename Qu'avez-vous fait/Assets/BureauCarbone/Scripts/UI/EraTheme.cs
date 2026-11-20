using UnityEngine;

namespace BureauCarbone
{
    // Couleurs et polices de chaque époque (reprises des maquettes 1840, 1960 et 2020).
    public class EraTheme
    {
        public Color Ink, Paper, Soft, Muted, Accent, AccentInk, Sea, Land, TopBg, TopInk;
        public Color Hi, Gold, Good, Bad, Panel, ActionBg, Tree, RecitBg, RecitInk;
        public Color Road, Rail, RailInner, Air, SeaLine, Label, Bru;
        public Color[] RouteColors;
        public Color[] Bodies; // vêtements des personnages de la salle d'attente
        // Écran de jeu (consignes du 20 nov., « Les couleurs par époque ») : fond, trame, bulle, personnages.
        public Color Screen, Dots, BubbleBg;
        public string Portraits; // dessins de Melissa : "NB" (encre) ou "C" (couleur)
        public float Stroke, Radius;
        public Font TitleFont, UiFont, TextFont;

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static Color[] Hexes(params string[] h)
        {
            var r = new Color[h.Length];
            for (int i = 0; i < h.Length; i++) r[i] = Hex(h[i]);
            return r;
        }

        // Familles : se distinguent par la couleur (GDD), assises avec tout le monde.
        public static Color Family(string fil)
        {
            switch (fil)
            {
                case "vdb": return Hex("#C2410C");
                case "mar": return Hex("#1D4ED8");
                case "del": return Hex("#15803D");
                case "lam": return Hex("#7E22CE");
                default: return Hex("#6B6B6B");
            }
        }

        public static EraTheme For(string era)
        {
            switch (era)
            {
                case "1960":
                    return new EraTheme
                    {
                        Ink = Hex("#1C1C1C"), Paper = Hex("#FBF5E6"), Soft = Hex("#F1E6C8"), Muted = Hex("#5A5246"),
                        Accent = Hex("#D8312C"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#7EBEDE"), Land = Hex("#EEE2B2"),
                        Screen = Hex("#CDE8DC"), Dots = Color.clear, BubbleBg = Color.white, Portraits = "C",
                        TopBg = Hex("#2E5FA8"), TopInk = Hex("#FFFFFF"), Hi = Hex("#D8312C"), Gold = Hex("#B8860B"),
                        Good = Hex("#2F7A3E"), Bad = Hex("#B42318"), Panel = Hex("#FFFDF6"), ActionBg = Hex("#FCE6DA"),
                        Tree = Hex("#5BA44B"), RecitBg = Hex("#F5D33B"), RecitInk = Hex("#1C1C1C"),
                        Road = Hex("#B5651D"), Rail = Hex("#1C1C1C"), RailInner = Hex("#FFFFFF"), Air = Hex("#2E5FA8"), SeaLine = Hex("#1E3A5F"),
                        Label = Hex("#8A6F3A"), Bru = Hex("#D8312C"),
                        RouteColors = Hexes("#D8312C", "#2E5FA8", "#2F7A3E", "#7E22CE", "#E3A21A", "#8A5A2B"),
                        Bodies = Hexes("#2E5FA8", "#D8312C", "#2F7A3E", "#E3A21A", "#6B4E9B", "#8A5A2B"),
                        Stroke = 2.5f, Radius = 8,
                        TitleFont = FontLib.Get(FontLib.PatrickHandSC), UiFont = FontLib.Get(FontLib.Inter), TextFont = FontLib.Get(FontLib.PatrickHand)
                    };
                case "2020":
                    return new EraTheme
                    {
                        Ink = Hex("#111111"), Paper = Hex("#FFFFFF"), Soft = Hex("#FFF3A0"), Muted = Hex("#333333"),
                        Accent = Hex("#E6007E"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#00BEFF"), Land = Hex("#96EB3C"),
                        Screen = Hex("#FFDE28"), Dots = Hex("#FF9628"), BubbleBg = Color.white, Portraits = "C",
                        TopBg = Hex("#FFE600"), TopInk = Hex("#111111"), Hi = Hex("#E6007E"), Gold = Hex("#C08A00"),
                        Good = Hex("#2F9E44"), Bad = Hex("#D7263D"), Panel = Hex("#FFFFFF"), ActionBg = Hex("#FFE3F1"),
                        Tree = Hex("#3FBF4A"), RecitBg = Hex("#FFE600"), RecitInk = Hex("#111111"),
                        Road = Hex("#E07A00"), Rail = Hex("#111111"), RailInner = Hex("#FFFFFF"), Air = Hex("#E6007E"), SeaLine = Hex("#005B96"),
                        Label = Hex("#B8A63A"), Bru = Hex("#E6007E"),
                        RouteColors = Hexes("#E6007E", "#00A3E0", "#2F9E44", "#7B61FF", "#FF8A00", "#222222"),
                        Bodies = Hexes("#E6007E", "#00A3E0", "#FFB000", "#222222", "#7AC943", "#7B61FF"),
                        Stroke = 3f, Radius = 6,
                        TitleFont = FontLib.Get(FontLib.Bangers), UiFont = FontLib.Get(FontLib.Inter), TextFont = FontLib.Get(FontLib.ComicNeue)
                    };
                default: // 1840 : noir et blanc, encre
                    return new EraTheme
                    {
                        Ink = Hex("#141414"), Paper = Hex("#FFFFFF"), Soft = Hex("#ECECEC"), Muted = Hex("#4A4A4A"),
                        Accent = Hex("#141414"), AccentInk = Hex("#FFFFFF"), Sea = Hex("#B4B4B0"), Land = Hex("#D8D0BD"),
                        Screen = Hex("#D8D0BD"), Dots = Color.clear, BubbleBg = Hex("#D8D0BD"), Portraits = "NB",
                        TopBg = Hex("#FFFFFF"), TopInk = Hex("#141414"), Hi = Hex("#C2410C"), Gold = Hex("#8A6A1E"),
                        Good = Hex("#2F7A3E"), Bad = Hex("#B42318"), Panel = Hex("#FFFFFF"), ActionBg = Hex("#FBF1EC"),
                        Tree = Hex("#FFFFFF"), RecitBg = Hex("#FFFFFF"), RecitInk = Hex("#141414"),
                        Road = Hex("#6B5A3E"), Rail = Hex("#141414"), RailInner = Hex("#FFFFFF"), Air = Hex("#3E4A5A"), SeaLine = Hex("#3E4A5A"),
                        Label = Hex("#8A8A8A"), Bru = Hex("#141414"),
                        RouteColors = Hexes("#C2410C", "#1D4ED8", "#15803D", "#7E22CE", "#B45309", "#141414"),
                        Bodies = Hexes("#2B2B2B", "#555555", "#7A7A7A", "#9A9A9A", "#3E3E3E", "#666666"),
                        Stroke = 2.5f, Radius = 3,
                        TitleFont = FontLib.Get(FontLib.IMFell), UiFont = FontLib.Get(FontLib.Inter), TextFont = FontLib.Get(FontLib.Caveat)
                    };
            }
        }

        public Color Route(int i) => RouteColors[((i % RouteColors.Length) + RouteColors.Length) % RouteColors.Length];
    }

    // Polices : fichiers .ttf dans Assets/BureauCarbone/Resources/Fonts/ (Google Fonts, licence OFL).
    // Sans eux, la police intégrée de Unity est utilisée.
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
