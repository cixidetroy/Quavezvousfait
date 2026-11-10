using UnityEngine;

namespace BureauCarbone
{
    // Dessins placeholder repris de la maquette (repère SVG). Les dessins de Sophie les remplaceront.
    public static class Illustrations
    {
        static Color H(string hex) => EraTheme.Hex(hex);

        static Color A(Color c, float a) { c.a *= a; return c; }

        // La rue vue de la fenêtre (300 x 108) : ciel, fumée, maisons, clocher, Atomium, grue, arbres.
        // Le ciel s'assombrit avec le palier ; les arbres disparaissent quand le monde s'abîme.
        public static void Window(ShapeGraphic g, EraTheme th, string era, int p, int monde, bool coal)
        {
            g.Clear();
            p = Mathf.Clamp(p, 0, 3);
            bool bw = era == "1840";
            bool smoke = p >= 1 || coal;
            Color ink = th.Ink;
            const float L = 1.4f;

            Color[] sky;
            switch (era)
            {
                case "1840": sky = new[] { H("#FFFFFF"), H("#EEEEEE"), H("#D9D9D9"), H("#B0B0B0") }; break;
                case "1960": sky = new[] { H("#7DB9E8"), H("#A9C3CF"), H("#A7A59B"), H("#706B60") }; break;
                default: sky = new[] { H("#4FC3F0"), H("#A2C6CE"), H("#B8AE8F"), H("#7C664A") }; break;
            }
            Color wallA = bw ? Color.white : era == "1960" ? H("#E9C07A") : H("#E7D9B8");
            Color wallB = bw ? Color.white : H("#D9775A");
            Color wallC = bw ? Color.white : H("#F1E3C2");
            Color win = bw ? Color.white : H("#2E4A6E");
            Color ground = bw ? Color.white : era == "1960" ? H("#C9B48A") : H("#BDBDBD");
            Color tree = bw ? Color.white : H("#5BA44B");
            Color smokeCol = bw ? H("#BDBDBD") : H("#8A8A86");

            g.Box(0, 0, 300, 108, sky[p], Color.clear, 0);
            if (p < 2 && !bw)
                g.Path("M118 22 q6 -10 16 -4 q8 -8 16 2 q8 0 6 8 h-40 q-6 -2 2 -6 z", Color.white, ink, L);
            if (smoke)
            {
                float o = 0.5f + p * 0.15f;
                g.Path("M70 38 q-6 -10 2 -16 q-2 -10 10 -10 q8 -6 14 4 q10 0 6 10 q4 8 -6 10 q-10 6 -16 0 q-10 4 -10 2 z", A(smokeCol, o), A(ink, o), L);
            }

            // Clocher
            g.Path("M146 96 V42 h4 l3 -24 l3 24 h4 V96 Z", wallC, ink, L);
            g.Box(149, 52, 8, 10, win, ink, L);

            Gable(g, 6, 36, 52, wallB, win, ink, L);
            Gable(g, 44, 30, 44, wallA, win, ink, L);
            Gable(g, 104, 34, 50, wallA, win, ink, L);
            Gable(g, 166, 30, 46, wallB, win, ink, L);
            if (era == "1840")
            {
                Gable(g, 204, 32, 40, wallA, win, ink, L);
                Gable(g, 258, 36, 48, wallB, win, ink, L);
            }
            else
            {
                // Atomium
                var atoms = new[] { new Vector2(252, 20), new Vector2(238, 32), new Vector2(266, 32), new Vector2(252, 46), new Vector2(238, 60), new Vector2(266, 60), new Vector2(252, 74), new Vector2(226, 46), new Vector2(278, 46) };
                g.Path("M243 96 L252 78 L261 96", Color.clear, ink, L);
                foreach (var q in atoms) g.Line(new Vector2(252, 46), q, L, ink);
                foreach (var q in atoms) g.Disc(q, 5, H("#DDE2E6"), ink, L);
            }
            if (era == "1960")
            {
                g.Box(198, 38, 22, 58, H("#F1E3C2"), ink, L);
                for (int r = 0; r < 4; r++) g.Box(201, 44 + r * 12, 16, 6, win, ink, L);
            }
            if (era == "2020")
            {
                g.Box(196, 12, 22, 84, H("#BFE7F3"), ink, L);
                g.Box(283, 26, 17, 70, H("#BFE7F3"), ink, L);
                g.Path("M86 96 V10 M86 14 H112 M106 14 V30", Color.clear, ink, L); // grue
            }
            if (smoke) g.Box(80, 56 - p * 6, 7, 40 + p * 6, bw ? Color.white : H("#9A5A40"), ink, L); // cheminée
            if (p >= 2) g.Box(0, 0, 300, 108, A(bw ? H("#7A7A7A") : H("#6E5B3E"), p == 2 ? 0.14f : 0.28f), Color.clear, 0);
            g.Box(0, 96, 300, 12, ground, ink, L);

            int trees = Mathf.Max(0, 4 - Mathf.FloorToInt(monde / 9f));
            float[] tx = { 26, 96, 186, 288 };
            for (int i = 0; i < trees; i++)
            {
                g.Box(tx[i] - 1.5f, 86, 3, 10, bw ? Color.white : H("#7A5230"), ink, L);
                g.Disc(new Vector2(tx[i], 80), 9, tree, ink, L);
            }
        }

        // Maison à pignon à gradins, avec ses fenêtres.
        static void Gable(ShapeGraphic g, float x, float w, float h, Color col, Color win, Color ink, float L)
        {
            float y = 96 - h, st = w / 6f;
            var pts = new[]
            {
                new Vector2(x, 96), new Vector2(x, y + 10), new Vector2(x + st, y + 10), new Vector2(x + st, y + 5),
                new Vector2(x + 2 * st, y + 5), new Vector2(x + 2 * st, y), new Vector2(x + 4 * st, y), new Vector2(x + 4 * st, y + 5),
                new Vector2(x + 5 * st, y + 5), new Vector2(x + 5 * st, y + 10), new Vector2(x + 6 * st, y + 10), new Vector2(x + 6 * st, 96)
            };
            g.Polygon(pts, col);
            g.Polyline(pts, L, ink, 0, 0, true);
            int rows = Mathf.FloorToInt((h - 18) / 12f);
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < 2; k++)
                    g.Box(x + w * (0.22f + k * 0.38f), y + 16 + r * 12, w * 0.18f, 7, win, ink, L);
        }

        // Le patron (76 x 100) : haut-de-forme en 1840, cravate et cigarette en 1960, téléphone en 2020.
        public static void Patron(ShapeGraphic g, EraTheme th, string era)
        {
            g.Clear();
            bool bw = era == "1840";
            Color ink = th.Ink;
            const float L = 1.6f;
            Color skin = bw ? Color.white : H("#F2CFA8");
            Color suit = bw ? Color.white : era == "1960" ? H("#33476B") : H("#6B7280");
            Color hair = era == "1960" ? H("#6B4226") : H("#2B2B2B");

            g.Path("M8 100 C10 66 20 52 38 52 C56 52 66 66 68 100 Z", suit, ink, L);
            g.Path("M30 53 L38 70 L46 53 Z", Color.white, ink, L);
            if (era == "1960") g.Path("M36 56 L40 56 L41 72 L38 76 L35 72 Z", H("#D8312C"), ink, L);
            if (bw)
            {
                g.Path("M32 56 q6 5 12 0", Color.clear, ink, L);
                g.Path("M38 80 v14 M30 84 h16", Color.clear, ink, L);
            }
            g.Box(33, 43, 10, 11, skin, ink, L);
            g.Ellipse(new Vector2(38, 31), 13, 15, skin, ink, L);
            g.Circle(new Vector2(33, 30), 1.6f, ink);
            g.Circle(new Vector2(43, 30), 1.6f, ink);
            g.Path("M38 32 q2.5 4 -1 5", Color.clear, ink, L);
            g.Path("M33 40 q5 2.5 10 0", Color.clear, ink, L);
            if (bw)
            {
                g.Path("M25.5 28 q-2 11 5 15 M50.5 28 q2 11 -5 15", Color.clear, ink, L); // favoris
                g.Box(23, 15, 30, 4, H("#141414"), ink, L);
                g.Box(28, 0, 20, 16, H("#141414"), ink, L);
            }
            else g.Path("M25 30 q-1 -17 14 -17 q13 0 13 15 q-6 -8 -16 -6 q-6 1 -11 8 z", hair, ink, L);
            if (era == "1960")
            {
                g.Path("M43 39 l12 -3", Color.clear, Color.white, 2.6f);
                g.Path("M58 33 q2 -4 -1 -8 q3 -3 1 -7", Color.clear, H("#8A8A8A"), 1.2f);
            }
            if (era == "2020")
            {
                g.Box(51, 62, 10, 17, H("#111111"), ink, L);
                g.Path("M49 74 q4 -6 9 -4", skin, ink, L);
            }
        }
    }
}
