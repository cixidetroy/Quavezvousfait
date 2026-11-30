using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Finitions de la jam (27 nov.), bloc 6 : l'atelier. Avant / après d'une amélioration : l'ancien chiffre barré au crayon,
    // le nouveau à côté ; une fois choisie, le ticket amélioré tressaute et son nouveau chiffre s'entoure.
    public partial class GameView
    {
        Card upgradeShown;   // le ticket dont l'amélioration a déjà été animée

        // La valeur d'une caractéristique, avec « delta » améliorations de ce type en plus (ou en moins).
        static int ModStat(Card c, string m, int delta)
        {
            int n = c.Mods.Count(x => x == m) + delta;
            switch (m)
            {
                case Mod.Vitesse: return c.T.vitesse + n;
                case Mod.Cout: return Mathf.Max(0, c.T.cout - n);
                case Mod.Places: return c.T.places + n;
                case Mod.Fumee: return Mathf.Max(0, c.T.fumee - n);
                default: return 0;
            }
        }

        static string ModStatText(string m, int v)
        {
            switch (m)
            {
                case Mod.Vitesse: return "vitesse " + v;
                case Mod.Cout: return v + " F";
                case Mod.Places: return RouteBuilder.Places(v);
                case Mod.Fumee: return v > 0 ? "fume " + v : "propre";
                default: return v.ToString();
            }
        }

        // « vitesse 2 → vitesse 3 », l'ancien chiffre barré. from / to : nombre d'améliorations de ce type en plus.
        RectTransform BeforeAfter(RectTransform root, Card c, string m, int from, int to, float x, float y, Color ink, bool ring)
        {
            string a = ModStatText(m, ModStat(c, m, from)), b = ModStatText(m, ModStat(c, m, to));
            var group = UIKit.Place(UIKit.Node("Avant après " + m, root), x, y, 320, 36);
            float wa = UIKit.TextWidth(a, Hand, 28, FontStyle.Bold), wb = UIKit.TextWidth(b, Hand, 28, FontStyle.Bold);
            var old = UIKit.LabelAt(group, a, Hand, 28, new Color(ink.r, ink.g, ink.b, 0.8f), 0, 0, wa + 4, 36, TextAnchor.MiddleLeft, FontStyle.Bold);
            old.horizontalOverflow = HorizontalWrapMode.Overflow;
            // le trait de crayon qui barre l'ancien chiffre, un peu penché
            var strike = UIKit.Rect(group, "Barré", DueRed);
            UIKit.Place(strike.rectTransform, -2, 17, wa + 8, 2.5f);
            strike.rectTransform.localEulerAngles = new Vector3(0, 0, 4);
            UIKit.LabelAt(group, "→", Hand, 28, ink, wa + 12, 0, 30, 36, TextAnchor.MiddleCenter, FontStyle.Bold);
            var now = UIKit.LabelAt(group, b, Hand, 30, ink, wa + 46, 0, wb + 10, 36, TextAnchor.MiddleLeft, FontStyle.Bold);
            now.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (ring)
            {
                // le nouveau chiffre entouré, comme sur le calendrier
                var g = UIKit.Shape(group, "Entouré", wa + 38, -4, wb + 26, 44, new Rect(0, 0, wb + 26, 44));
                g.Polyline(Oval(new Vector2((wb + 26) / 2, 22), (wb + 22) / 2, 19, 0.1f), 2.4f, EraTheme.Hex("#E2B93B"), 0, 0, false);
                g.raycastTarget = false;
            }
            return group;
        }

        // Une fois l'amélioration choisie : le ticket amélioré (il tressaute la première fois) et son avant / après.
        void UpgradeDone(RectTransform root, Workshop w, float x0, float y, Color light)
        {
            const float k = 0.6f;
            var t = Ticket(root, w.ToUpgrade, x0 + TicketW * k / 2 - TicketW / 2, y + TicketH * k / 2 - TicketH / 2, TicketW, TicketH, false, null);
            t.localScale = Vector3.one * k;
            if (upgradeShown != w.ToUpgrade && !Instant)
            {
                upgradeShown = w.ToUpgrade;
                Sons.Jouer(Son.Amelioration);
                t.gameObject.AddComponent<Jolt>();
            }
            float bx = x0 + TicketW * k + 30;
            UIKit.LabelAt(root, w.ToUpgrade.Name + " : " + Mod.Nom(w.Upgrade), Hand, 30, light, bx, y, 900, 40, TextAnchor.MiddleLeft, FontStyle.Bold);
            BeforeAfter(root, w.ToUpgrade, w.Upgrade, -1, 0, bx, y + 46, light, true);
        }
    }
}
