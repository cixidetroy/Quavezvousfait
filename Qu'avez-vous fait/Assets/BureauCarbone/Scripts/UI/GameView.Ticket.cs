using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 29 nov. (Sophie, lisibilité) : les quatre informations d'un ticket de transport, chacune à sa place.
    //   les frais : une pastille pièce dans le coin en haut à droite du ticket ;
    //   les places : une silhouette par place sur le talon, en haut (au-delà de 4 : une silhouette et le chiffre) ;
    //   la vitesse : des chevrons sur le talon, en bas, un par point de vitesse, sans chiffre ;
    //   la fumée : un nuage de Suie par point, dans le coin en bas à droite de l'illustration, rien s'il ne fume pas.
    // Les valeurs sont celles du moment (améliorations et objets du bureau compris) ; une valeur améliorée est en vert.
    // Le nuage de Suie est partout le même dessin que celui du compteur (interface/icones/suie).
    public partial class GameView
    {
        static readonly Color StatAmeliore = EraTheme.Hex("#2E7D32");
        const string SuieIcon = "interface/icones/suie";

        // 30 nov. (Sophie, « le talon des billets ») : trois cases fixes sur le talon, de haut en bas — places, vitesse, fumée —
        // chacune un pictogramme à gauche et un chiffre à droite, à l'encre brune ; un filet fin entre les cases. La fumée à zéro
        // garde sa case : nuage pâli et « — ». Une valeur modifiée par un objet ou une amélioration est dorée. Le prix reste la
        // pièce en haut à droite. (Reglages.TalonCases : false pour revenir aux silhouettes et chevrons.)
        void TicketStats(RectTransform rt, Card c, Rect info, Rect pic, float w)
        {
            CostCoin(rt, c.Cost, c.Mods.Contains(Mod.Cout), w);
            if (ticketCour) { TicketStatsCour(rt, c, info, pic); return; }   // 30 nov. (soir, disposition C) : les billets de la cour
            if (!Reglages.TalonCases) { TicketStatsOld(rt, c, info, pic, w); return; }
            var talon = UIKit.Shape(rt, "Talon", info.x, info.y, info.width, info.height, new Rect(0, 0, info.width, info.height));
            talon.raycastTarget = false;
            float pad = info.height * 0.05f, ch = (info.height - 2 * pad) / 3f;
            var ink = TalonInk;
            for (int k = 1; k < 3; k++)
                talon.Line(new Vector2(info.width * 0.08f, pad + k * ch), new Vector2(info.width * 0.92f, pad + k * ch), 1.4f, new Color(0, 0, 0, 0.22f));
            bool seatsUp = c.Mods.Contains(Mod.Places) || c.DaySeats > 0, speedUp = c.Mods.Contains(Mod.Vitesse) || c.DaySpeed > 0;
            TalonCase(rt, talon, info, new Rect(0, pad, info.width, ch), 0, c.Seats.ToString(), seatsUp ? Reglages.Dore : ink, true);
            TalonCase(rt, talon, info, new Rect(0, pad + ch, info.width, ch), 1, c.Speed.ToString(), speedUp ? Reglages.Dore : ink, true);
            TalonCase(rt, talon, info, new Rect(0, pad + 2 * ch, info.width, ch), 2, c.Smoke > 0 ? c.Smoke.ToString() : "—", ink, c.Smoke > 0);
        }

        static readonly Color TalonInk = EraTheme.Hex("#2B211B");   // l'encre des pictogrammes

        // Une case : le pictogramme (0 places, 1 vitesse, 2 fumée) dans la moitié gauche, le chiffre dans la droite.
        void TalonCase(RectTransform rt, ShapeGraphic g, Rect info, Rect cell, int kind, string value, Color ink, bool strong)
        {
            float s = Mathf.Min(cell.height * 0.78f, cell.width * 0.42f);
            float px = cell.x + cell.width * 0.27f - s / 2, py = cell.y + (cell.height - s) / 2;
            var faded = new Color(TalonInk.r, TalonInk.g, TalonInk.b, 0.35f);
            // 30 nov. : les pictogrammes de Sophie (interface/icones/picto_*.png) ; mes dessins seulement s'ils manquent
            var picto = MelissaArt.Illustre("interface/icones/" + (kind == 0 ? "picto_places" : kind == 1 ? (Reglages.TalonEtapes ? "picto_etapes" : "picto_vitesse") : "picto_fumee"));
            if (picto != null)
            {
                var img = DrawAt(rt, picto, Fit(picto, info.x + px, info.y + py, s, s), "Picto " + (kind == 0 ? "places" : kind == 1 ? "vitesse" : "fumée"));
                img.raycastTarget = false;
                if (!strong) img.color = new Color(1, 1, 1, 0.35f);
            }
            else switch (kind)
            {
                case 0: Silhouette(g, px + s * 0.18f, py + s * 0.04f, s * 0.64f, s * 0.92f, TalonInk); break;
                case 1: SpeedArrow(g, px, py, s, TalonInk); break;
                default: SootCloud(g, px, py, s, strong ? TalonInk : faded, strong); break;
            }
            var t = UIKit.LabelAt(rt, value, FontLib.Get(FontLib.Inter), Mathf.RoundToInt(cell.height * 0.7f), strong ? ink : faded,   // un « 1 » à drapeau, qui ne se lit pas « l »
                info.x + cell.x + cell.width * 0.5f, info.y + cell.y, cell.width * 0.46f, cell.height, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.name = kind == 0 ? "Places" : kind == 1 ? "Vitesse" : "Fumée";
            t.raycastTarget = false;
        }

        // La vitesse : une flèche vers la droite, trois traits de vitesse derrière.
        static void SpeedArrow(ShapeGraphic g, float x, float y, float s, Color ink)
        {
            float cy = y + s / 2, st = Mathf.Max(2.2f, s * 0.11f);
            g.Line(new Vector2(x + s * 0.34f, cy), new Vector2(x + s * 0.78f, cy), st, ink);
            g.Polygon(new[] { new Vector2(x + s * 0.98f, cy), new Vector2(x + s * 0.66f, cy - s * 0.24f), new Vector2(x + s * 0.66f, cy + s * 0.24f) }, ink);
            g.Line(new Vector2(x + s * 0.04f, cy - s * 0.22f), new Vector2(x + s * 0.26f, cy - s * 0.22f), st * 0.7f, ink);
            g.Line(new Vector2(x + s * 0.0f, cy), new Vector2(x + s * 0.26f, cy), st * 0.7f, ink);
            g.Line(new Vector2(x + s * 0.04f, cy + s * 0.22f), new Vector2(x + s * 0.26f, cy + s * 0.22f), st * 0.7f, ink);
        }

        // La fumée : un nuage de suie, gris plein au contour brun (ou seulement le contour, pâli, quand le billet ne fume pas).
        static void SootCloud(ShapeGraphic g, float x, float y, float s, Color ink, bool filled)
        {
            var puffs = new[] { (0.5f, 0.56f, 0.24f), (0.27f, 0.62f, 0.18f), (0.73f, 0.62f, 0.18f), (0.38f, 0.4f, 0.17f), (0.62f, 0.38f, 0.19f) };
            float st = Mathf.Max(1.6f, s * 0.06f);
            foreach (var (fx, fy, fr) in puffs) g.Circle(new Vector2(x + fx * s, y + fy * s), fr * s + st, ink);
            var fill = filled ? EraTheme.Hex("#8C8A86") : EraTheme.Hex("#E9E4D6");
            foreach (var (fx, fy, fr) in puffs) g.Circle(new Vector2(x + fx * s, y + fy * s), fr * s, fill);
        }

        // Avant le 30 nov. : silhouettes et chevrons sur le talon, nuages sur l'illustration.
        void TicketStatsOld(RectTransform rt, Card c, Rect info, Rect pic, float w)
        {
            var talon = UIKit.Shape(rt, "Talon", info.x, info.y, info.width, info.height, new Rect(0, 0, info.width, info.height));
            talon.raycastTarget = false;
            float half = info.height / 2;
            SeatsRow(rt, talon, c.Seats, c.Mods.Contains(Mod.Places) || c.DaySeats > 0 ? StatAmeliore : Ink, info, new Rect(0, 4, info.width, half - 6));
            SpeedRow(rt, talon, c.Speed, c.Mods.Contains(Mod.Vitesse) || c.DaySpeed > 0 ? StatAmeliore : Ink, info, new Rect(0, half + 2, info.width, half - 6));
            SmokeClouds(rt, c.Smoke, pic);
        }

        // Les silhouettes, centrées dans la rangée (repère du talon).
        void SeatsRow(RectTransform rt, ShapeGraphic g, int n, Color ink, Rect info, Rect row)
        {
            float sh = row.height * 0.92f, sw = sh * 0.62f, gap = sw * 0.18f;
            int drawn = n <= 4 ? n : 1;
            float total = drawn * sw + (drawn - 1) * gap + (n > 4 ? sw * 1.3f : 0);
            float x0 = row.x + (row.width - total) / 2, y0 = row.y + (row.height - sh) / 2;
            for (int i = 0; i < drawn; i++) Silhouette(g, x0 + i * (sw + gap), y0, sw, sh, ink);
            if (n > 4)
            {
                var t = UIKit.LabelAt(rt, n.ToString(), Title, Mathf.RoundToInt(sh * 0.95f), ink,
                    info.x + x0 + sw + gap * 0.5f, info.y + row.y, sw * 1.4f, row.height, TextAnchor.MiddleCenter);
                t.name = "Places"; t.raycastTarget = false;
            }
        }

        // Une silhouette : la tête et les épaules, dans le cadre (x, y, w, h).
        static void Silhouette(ShapeGraphic g, float x, float y, float w, float h, Color ink)
        {
            float r = w * 0.27f;
            g.Circle(new Vector2(x + w / 2, y + r + h * 0.02f), r, ink);
            float top = y + h * 0.5f, b = y + h;
            g.Path("M " + F(x) + " " + F(b) + " C " + F(x) + " " + F(top + h * 0.08f) + " " + F(x + w * 0.2f) + " " + F(top) + " " + F(x + w / 2) + " " + F(top)
                + " C " + F(x + w * 0.8f) + " " + F(top) + " " + F(x + w) + " " + F(top + h * 0.08f) + " " + F(x + w) + " " + F(b) + " Z", ink, ink, 0);
        }

        static string F(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        // Les chevrons de la vitesse : un par point (au-delà de 5 : un chevron et le chiffre).
        void SpeedRow(RectTransform rt, ShapeGraphic g, int n, Color ink, Rect info, Rect row)
        {
            float ch = row.height * 0.78f, cw = ch * 0.5f, step = cw * 0.95f, stroke = Mathf.Max(3f, ch * 0.16f);
            int drawn = n <= 5 ? Mathf.Max(1, n) : 1;
            float total = cw + (drawn - 1) * step + (n > 5 ? cw * 2.2f : 0);
            float x0 = row.x + (row.width - total) / 2, y0 = row.y + (row.height - ch) / 2;
            for (int i = 0; i < drawn; i++)
            {
                float x = x0 + i * step;
                g.Polyline(new[] { new Vector2(x, y0), new Vector2(x + cw, y0 + ch / 2), new Vector2(x, y0 + ch) }, stroke, ink);
            }
            if (n > 5)
            {
                var t = UIKit.LabelAt(rt, n.ToString(), Title, Mathf.RoundToInt(ch * 1.1f), ink,
                    info.x + x0 + cw * 1.3f, info.y + row.y, cw * 2.2f, row.height, TextAnchor.MiddleCenter);
                t.name = "Vitesse"; t.raycastTarget = false;
            }
        }

        // La pastille des frais, seule dans le coin en haut à droite du ticket.
        void CostCoin(RectTransform rt, int cost, bool improved, float w)
        {
            const float d = 66;
            var node = UIKit.Place(UIKit.Node("Frais " + cost + " F", rt), w - d - 10, 8, d, d);
            var g = UIKit.Shape(node, "Pièce", 0, 0, d, d, new Rect(0, 0, d, d));
            g.Disc(new Vector2(d / 2 + 2, d / 2 + 3), d / 2 - 2, new Color(0, 0, 0, 0.25f), Color.clear, 0);
            g.Disc(new Vector2(d / 2, d / 2), d / 2 - 2, EraTheme.Hex("#E9B93A"), Ink, 3);
            g.Ring(new Vector2(d / 2, d / 2), d / 2 - 9, EraTheme.Hex("#A87A16"), 1.6f);
            g.raycastTarget = false;
            var t = UIKit.LabelAt(node, cost + " F", Title, 32, improved ? StatAmeliore : Ink, 0, 0, d, d, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
        }

        // Un nuage de Suie par point de fumée, en bas à droite de l'illustration ; rien si le ticket ne fume pas.
        void SmokeClouds(RectTransform rt, int n, Rect pic)
        {
            if (n <= 0) return;
            const float d = 46, gap = 2;
            for (int i = 0; i < n; i++)
            {
                float x = pic.xMax - 8 - (i + 1) * d - i * gap, y = pic.yMax - d - 6;
                var node = UIKit.Place(UIKit.Node("Fumée " + (i + 1), rt), x, y, d, d);
                SuieCloud(node, d, d);
            }
        }

        // Le nuage de Suie (le dessin du compteur), sinon des ronds gris dessinés.
        void SuieCloud(RectTransform node, float w, float h)
        {
            var a = MelissaArt.Illustre(SuieIcon);
            if (a != null) { DrawAt(node, a, Fit(a, 0, 0, w, h), "Nuage").raycastTarget = false; return; }
            var g = UIKit.Shape(node, "Nuage dessiné", 0, 0, w, h, new Rect(0, 0, 46, 46));
            foreach (var (dx, dy, rr) in new[] { (0f, 0f, 12f), (-11f, 4f, 9f), (11f, 5f, 9f), (-4f, -9f, 8f), (7f, -8f, 7f) })
                g.Disc(new Vector2(23 + dx, 26 + dy), rr, EraTheme.Hex("#8A8A8A"), Color.clear, 0);
            g.raycastTarget = false;
        }

        // 29 nov. (bloc 3) : un ticket imposé par la Suie porte un grand nuage, à cheval sur le bord du haut, au milieu,
        // comme un tampon (plus grand que les nuages de fumée, et ailleurs, pour ne pas confondre « imposé » et « fume »).
        void SuieStamp(RectTransform ticket)
        {
            const float w = 128, h = 104;
            var node = UIKit.Place(UIKit.Node("Imposé par la Suie", ticket), TicketW / 2 - w / 2, -h * 0.42f, w, h);
            node.localEulerAngles = new Vector3(0, 0, -6);
            SuieCloud(node, w, h);
        }

        // ---- l'étiquette en mots, au survol d'un ticket

        // Les mots d'un ticket : « Diligence · 2 F de frais · 3 places · ne fume pas », puis ce que fait la vitesse.
        string TicketWords(Card c, bool random)
        {
            var lines = new List<string>();
            if (random) lines.Add("Tiré au hasard à cause de la Suie");
            if (c.Kind != CardKind.Transport) return random ? lines[0] : null;
            string smoke = c.Smoke <= 0 ? "ne fume pas" : "fume : +" + c.Smoke + " Suie au départ";
            lines.Add(c.Name + " · " + c.Cost + " F de frais · " + RouteBuilder.Places(c.Seats) + " · " + smoke);
            lines.Add(SpeedWords(c.Speed));
            return string.Join("\n", lines);
        }

        // La règle réellement dans le code (RouteBuilder.LegDays, Reachable) : en 1840 (unTronconParTicket), un ticket fait un
        // seul tronçon, qui dure sa longueur ÷ vitesse, arrondi au-dessus (1 jour au moins) ; sinon, un ticket va jusqu'à
        // « vitesse » tronçons de son type, et chaque tronçon dure sa longueur ÷ vitesse, arrondi au-dessus.
        string SpeedWords(int v)
        {
            v = Mathf.Max(1, v);
            string ex = "un tronçon de longueur 4 dure " + RouteBuilder.LegDays(4, v) + (RouteBuilder.LegDays(4, v) > 1 ? " jours" : " jour");
            if (s != null && s.OneLegPerTicket)
                return v == 1 ? "Lent : chaque tronçon dure autant de jours que sa longueur (" + ex + ")."
                    : "Vitesse " + v + " : la longueur du tronçon ÷ " + v + ", arrondie au-dessus (" + ex + ").";
            return "Va jusqu’à " + v + " tronçon" + (v > 1 ? "s" : "") + " ; chaque tronçon dure sa longueur ÷ " + v + ", arrondie au-dessus (" + ex + ").";
        }

        // Le même papier pour une case du casier (à gauche de l'écran) : à droite de la case.
        GameObject CasierTip(RectTransform cell, Card c, float cw)
        {
            string text = TicketWords(c, false);
            if (text == null) return null;
            const int size = 22;
            float tw = 0;
            foreach (var line in text.Split('\n')) tw = Mathf.Max(tw, UIKit.TextWidth(line, Hand, size, HandStyle));
            float w = tw + 28, h = text.Split('\n').Length * 26 + 12;
            var box = UIKit.MakeBox(cell, "Mots du ticket", cw + 14, 0, w, h, EraTheme.Hex("#F6EFDF"), EraTheme.Hex("#7A5A3A"), 1.5f, 0, Ink);
            var t = UIKit.Label(box.Content, text, Hand, size, Ink, TextAnchor.MiddleLeft, HandStyle);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.lineSpacing = 0.9f;
            UIKit.Stretch(t.rectTransform, 12, 4, 12, 4);
            foreach (var g in box.Root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            Hover.AboveAll(box.Root.gameObject);
            box.Root.gameObject.SetActive(false);
            return box.Root.gameObject;
        }

        // L'étiquette sur papier crème, à gauche du ticket (vers la carte), à taille d'écran quelle que soit l'échelle k du ticket.
        GameObject TicketTip(RectTransform ticket, Card c, float k, bool random)
        {
            string text = TicketWords(c, random);
            if (text == null) return null;
            const int size = 22;
            float tw = 0;
            foreach (var line in text.Split('\n')) tw = Mathf.Max(tw, UIKit.TextWidth(line, Hand, size, HandStyle));
            int nl = text.Split('\n').Length;
            float w = tw + 28, h = nl * 26 + 12, inv = 1f / Mathf.Max(0.05f, k);
            // 30 nov. (disposition « la cour ») : un ticket de la main, au bord gauche, a ses mots à sa droite (côté carte)
            bool right = Ill && HandLeft && hand != null && ticket.IsChildOf(hand);
            var box = UIKit.MakeBox(ticket, "Mots du ticket", right ? TicketW + 10 : -w * inv - 10,TicketH / 2 - h * inv / 2, w, h,
                EraTheme.Hex("#F6EFDF"), EraTheme.Hex("#7A5A3A"), 1.5f, 0, Ink);
            box.Root.localScale = Vector3.one * inv;
            var t = UIKit.Label(box.Content, text, Hand, size, Ink, TextAnchor.MiddleLeft, HandStyle);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.lineSpacing = 0.9f;
            UIKit.Stretch(t.rectTransform, 12, 4, 12, 4);
            foreach (var g in box.Root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            Hover.AboveAll(box.Root.gameObject);
            box.Root.gameObject.SetActive(false);
            return box.Root.gameObject;
        }
    }
}
