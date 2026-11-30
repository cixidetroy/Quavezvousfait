using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Finitions de la jam (27 nov.), bloc 5 : la nuit, un moment de récompense. Dans l'ordre : les départs (avec la Suie),
    // les véhicules qui avancent, les arrivées (un tampon sur chaque dossier), les pièces qui volent jusqu'à la caisse, la
    // croix au crayon sur le jour qui se termine, puis le bilan de la nuit avant le billet du soir. Un clic passe l'étape en
    // cours ; le bouton « Passer la nuit » passe tout jusqu'au billet du soir.
    public partial class GameView
    {
        // Ce qu'il y avait avant « Finir la journée » : pour compter ce que la nuit a rapporté.
        class NightSnap
        {
            public int Money;
            public Dictionary<string, int> Ledger;
            public HashSet<string> Refused;
            public List<(Vector2 at, int net)> Departing;
        }

        NightSnap snap;
        bool skipNight, skipStep, bilanOpen;
        RectTransform skipButton, bilanPanel;
        float crossK = -1;          // la croix au crayon sur aujourd'hui (0..1 pendant qu'elle se trace)
        Text cashFigure;            // le chiffre de la caisse (pour le faire monter)
        Func<int, string> cashFormat;

        // Avant la règle du soir : la caisse, le registre, les refus, et d'où partiront les pièces des trajets.
        void TakeNightSnap()
        {
            snap = new NightSnap
            {
                Money = s.Money,
                Ledger = new Dictionary<string, int>(s.Ledger),
                Refused = new HashSet<string>(s.Outcomes.Where(kv => kv.Value == Issue.Refuse).Select(kv => kv.Key)),
                Departing = new List<(Vector2, int)>()
            };
            if (Instant || dragLayer == null) return;
            foreach (var r in s.Routes.Where(x => x.Pax.Count > 0))
            {
                var veh = FindByName("Véhicule du trajet " + r.Id);
                int net = r.Pax.Where(p => !p.TicketPaid).Sum(p => p.Cas.billet) - r.Cost;
                if (veh != null) snap.Departing.Add((LocalOf(veh), net));
            }
        }

        int Since(string kind) => s.Ledgered(kind) - (snap != null && snap.Ledger.TryGetValue(kind, out var v) ? v : 0);

        // Un clic pendant la nuit passe l'étape en cours.
        void SkipNightStep() { if (nightFlow) skipStep = true; }

        bool Skipping => skipNight || skipStep || Instant;

        // Le bouton « Passer la nuit », en bas à droite de la carte.
        void ShowSkipButton()
        {
            HideSkipButton();
            if (Instant || !Reglages.BoutonPasserNuit) return;   // 29 nov. (soir, Sophie : redondant ; un clic passe déjà)
            skipButton = UIKit.Place(UIKit.Node("Passer la nuit", board), MapX + MapW - 196, MapY + MapH - 54, 180, 40);
            UIKit.Stretch(UIKit.Rect(skipButton, "Ombre", new Color(0, 0, 0, 0.2f)).rectTransform, 3, 4, -3, -4);
            UIKit.Stretch(UIKit.Rect(skipButton, "Bord", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(skipButton, "Papier", EraTheme.Hex("#F6EFDF")).rectTransform, 2, 2, 2, 2);
            UIKit.Stretch(UIKit.Label(skipButton, "Passer la nuit »", Hand, 26, Ink, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            var hv = Hover.On(skipButton);
            hv.scale = 1.05f;
            hv.onClick = () => { skipNight = true; skipStep = true; CloseNightBilan(); };
            skipButton.SetAsLastSibling();
        }

        void HideSkipButton()
        {
            if (skipButton != null) UnityEngine.Object.Destroy(skipButton.gameObject);
            skipButton = null;
        }

        // ---------------------------------------------------------------- les véhicules avancent

        IEnumerator AdvanceFx()
        {
            int days = DayFlow.NightLength(s);
            hold.Anim = 0;
            skipStep = false;
            float t0 = Time.time, dur = days <= 1 ? 1.1f : 0.9f + 0.45f * days;
            Sons.Horloge(days > 0);
            while (days > 0)
            {
                hold.Anim = Skipping ? days : Mathf.Clamp01((Time.time - t0) / dur) * days;
                map.Render(s, th, hold);
                if (hold.Anim >= days) break;
                yield return null;
            }
            Sons.Horloge(false);
        }

        // ---------------------------------------------------------------- les tampons

        static string StampText(string issue) =>
            issue == Issue.ATemps ? "À l’heure" : issue == Issue.EnRetard ? "En retard" : issue == Issue.MauvaiseVille ? "Mauvaise ville" : "Voyage non réalisé";

        static Color StampInk(string issue) =>
            issue == Issue.ATemps ? EraTheme.Hex("#3E7A2E") : EraTheme.Hex("#A8322D");

        void StampArrivals(List<LogEntry> fresh)
        {
            if (Instant || map == null) return;
            for (int i = 0; i < fresh.Count; i++)
                map.Stamp(fresh[i].City, StampText(fresh[i].Issue), StampInk(fresh[i].Issue), Skipping ? 0 : 0.2f + i * 0.2f);
        }

        // « Oust » : un tampon « Voyage non réalisé » là où était son bordereau.
        void StampSlip(Traveler t)
        {
            if (Instant || t == null || dragLayer == null) return;
            // 29 nov. : posé sur le bordereau lui-même (avant : des coordonnées de l'ancien écran, il tombait ailleurs) ;
            // « Refusé » : c'est le choix du joueur, pas un voyage raté
            var slip = FindByName("Bordereau de " + t.Who);
            if (slip == null && !slots.ContainsKey(t)) return;
            var font = Hand;
            const string text = "Refusé";
            float w = UIKit.TextWidth(text, font, 24, FontStyle.Bold) + 22;
            var rt = UIKit.Place(UIKit.Node("Tampon " + text, dragLayer), 0, 0, w, 36);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            if (slip != null) rt.anchoredPosition = LocalOf(slip);
            else { var r = slots[t]; rt.anchoredPosition = new Vector2(r.center.x - SW / 2, SH / 2 - r.center.y); }
            rt.localEulerAngles = new Vector3(0, 0, -9);
            UIKit.Stretch(UIKit.Rect(rt, "Papier", new Color(0.97f, 0.94f, 0.87f, 0.95f)).rectTransform, 2, 2, 2, 2);
            var g = UIKit.Stretch(UIKit.Node("Cadre", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, w, 36);
            g.Box(2, 2, w - 4, 32, Color.clear, DueRed, 3f);
            g.raycastTarget = false;
            var tx = UIKit.Label(rt, text, font, 24, DueRed, TextAnchor.MiddleCenter, FontStyle.Bold);
            tx.horizontalOverflow = HorizontalWrapMode.Overflow;
            tx.raycastTarget = false;
            UIKit.Stretch(tx.rectTransform);
            rt.gameObject.AddComponent<StampPop>().hold = Reglages.TamponTenue;
        }

        // ---------------------------------------------------------------- les pièces

        Vector2 CityLocal(string city)
        {
            var c = MapView.City(s.Era, city);
            var r = map.Inner.rect;
            return dragLayer.InverseTransformPoint(map.Inner.TransformPoint(new Vector3(r.xMin + c.x, r.yMax - c.y, 0)));
        }

        // Les pièces des départs (billets − frais) et des arrivées (bonus) volent jusqu'à la caisse ; le chiffre monte.
        IEnumerator CoinsFx(List<LogEntry> fresh)
        {
            if (Instant || snap == null || cashFigure == null || dragLayer == null) yield break;
            var coins = new List<(Vector2 from, int amount)>();
            coins.AddRange(snap.Departing.Where(d => d.net != 0));
            foreach (var e in fresh) if (e.Bonus != 0) coins.Add((CityLocal(e.City), e.Bonus));
            if (coins.Count == 0) yield break;
            int shown = snap.Money;
            cashFigure.text = cashFormat(shown);
            var to = LocalOf(cashFigure.rectTransform);
            skipStep = false;
            var flying = new List<(RectTransform rt, Vector2 from, float delay, int amount)>();
            for (int i = 0; i < coins.Count; i++)
                flying.Add((Coin(coins[i].amount, coins[i].from), coins[i].from, i * Reglages.PieceEcart, coins[i].amount));
            float t0 = Time.unscaledTime, end = flying[flying.Count - 1].delay + Reglages.PieceDuree;
            while (Time.unscaledTime - t0 < end && !Skipping)
            {
                float now = Time.unscaledTime - t0;
                for (int i = 0; i < flying.Count; i++)
                {
                    var f = flying[i];
                    if (f.rt == null) continue;
                    float k = Mathf.Clamp01((now - f.delay) / Reglages.PieceDuree), e = k * k * (3 - 2 * k);
                    f.rt.anchoredPosition = Vector2.Lerp(f.from, to, e) + new Vector2(0, Mathf.Sin(e * Mathf.PI) * 60);
                    if (k >= 1)
                    {
                        UnityEngine.Object.Destroy(f.rt.gameObject);
                        shown += f.amount;
                        Sons.Jouer(Son.Piece);
                        if (cashFigure != null) { cashFigure.text = cashFormat(shown); if (cashFigure.GetComponent<Jolt>() == null) cashFigure.gameObject.AddComponent<Jolt>(); }
                    }
                }
                yield return null;
            }
            foreach (var f in flying) if (f.rt != null) UnityEngine.Object.Destroy(f.rt.gameObject);
            if (cashFigure != null) cashFigure.text = cashFormat(s.Money);
        }

        // Une pièce dorée (ou rouge et barrée pour des frais plus grands que les billets), avec son montant.
        RectTransform Coin(int amount, Vector2 at)
        {
            var rt = Float(UIKit.Node("Pièce qui vole", dragLayer));
            rt.sizeDelta = new Vector2(34, 34);
            rt.anchoredPosition = at;
            var g = UIKit.Stretch(UIKit.Node("Pièce", rt)).gameObject.AddComponent<ShapeGraphic>();
            g.viewBox = new Rect(0, 0, 34, 34);
            g.Disc(new Vector2(17, 17), 15, amount > 0 ? EraTheme.Hex("#E2B93B") : EraTheme.Hex("#C9C2B2"), Ink, 2f);
            var t = UIKit.Label(rt, (amount > 0 ? "+" : "−") + Mathf.Abs(amount), Hand, 18, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(t.rectTransform);
            return rt;
        }

        // ---------------------------------------------------------------- la croix au crayon

        IEnumerator CrossFx()
        {
            if (Instant) yield break;
            Sons.Jouer(Son.Crayon);
            skipStep = false;
            for (float t = 0; t < 1; )
            {
                t = Skipping ? 1 : Mathf.Min(1, t + Time.unscaledDeltaTime / Reglages.CroixDuree);
                crossK = t;
                RenderCash();
                yield return null;
            }
        }

        // ---------------------------------------------------------------- le bilan de la nuit

        IEnumerator NightBilanFx(List<LogEntry> fresh)
        {
            if (Instant || skipNight || snap == null || !Reglages.BilanNuit) yield break;   // 29 nov. (soir, Sophie : « ce post-it est inutile »)
            int billets = Since(Caisse.Billets), frais = Since(Caisse.Frais), bonus = Since(Caisse.Bonus);
            var refused = s.Outcomes.Where(kv => kv.Value == Issue.Refuse && !snap.Refused.Contains(kv.Key))
                .Select(kv => (who: s.Era.cas.FirstOrDefault(c => c.cle == kv.Key)?.qui ?? kv.Key, declined: s.Declined.Contains(kv.Key))).ToList();
            int departed = snap.Departing.Count;
            if (fresh.Count == 0 && billets == 0 && frais == 0 && refused.Count == 0 && s.Trips.Count == 0) yield break;

            // 29 nov. (Sophie : « beaucoup beaucoup trop de texte ») : 3 ou 4 lignes courtes ; le détail est au registre
            var lines = new List<(string label, string value, Color ink)>();
            int onTime = fresh.Count(e => e.Issue == Issue.ATemps);
            if (fresh.Count > 0) lines.Add(("Arrivés", fresh.Count + (onTime == fresh.Count ? ", à l’heure" : " (" + onTime + " à l’heure)"), Ink));
            if (departed > 0) lines.Add(("Partis", departed.ToString(), Ink));
            int declined = refused.Count(x => x.declined), failed = refused.Count - declined;
            if (declined > 0) lines.Add(("Refusés (ton choix)", declined.ToString(), Ink));
            if (failed > 0) lines.Add(("Non réalisés", failed.ToString(), DueRed));

            int size = Reglages.BilanNuitTaille, rowH = size + 10;
            float w = 640, h = 70 + rowH * lines.Count + 62;
            bilanPanel = UIKit.Place(UIKit.Node("Bilan de la nuit", board), MapX + (MapW - w) / 2, MapY + (MapH - h) / 2, w, h);
            bilanPanel.SetAsLastSibling();
            UIKit.Stretch(UIKit.Rect(bilanPanel, "Ombre", new Color(0, 0, 0, 0.3f)).rectTransform, 6, 8, -6, -8);
            UIKit.Stretch(UIKit.Rect(bilanPanel, "Bord", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(bilanPanel, "Papier", LetterPaper).rectTransform, 3, 3, 3, 3);
            bilanPanel.localEulerAngles = new Vector3(0, 0, -0.8f);
            UIKit.LabelAt(bilanPanel, "La nuit du " + s.Era.Date(s.Day), Hand, size + 6, Ink, 30, 14, w - 60, 44, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(UIKit.Rect(bilanPanel, "Trait", Ink).rectTransform, 30, 60, w - 60, 2);
            float y = 70;
            foreach (var (label, value, ink) in lines)
            {
                UIKit.LabelAt(bilanPanel, label, Hand, size, ink, 30, y, 260, rowH, TextAnchor.MiddleLeft, FontStyle.Bold);
                var v = UIKit.LabelAt(bilanPanel, value, Hand, size, ink, 250, y, w - 280, rowH, TextAnchor.MiddleRight, FontStyle.Bold);
                v.resizeTextForBestFit = true; v.resizeTextMinSize = 16; v.resizeTextMaxSize = size;
                UIKit.Place(UIKit.Rect(bilanPanel, "Filet", new Color(0, 0, 0, 0.12f)).rectTransform, 30, y + rowH - 2, w - 60, 1);
                y += rowH;
            }
            UIKit.Place(UIKit.Rect(bilanPanel, "Trait du total", Ink).rectTransform, 30, y + 6, w - 60, 2);
            // 29 nov. (soir, Sophie) : le transport se paie à la pose (la caisse l'a déjà montré) ; la nuit, seulement ce qui rentre
            int total = Ill ? billets + bonus : billets + bonus + frais;
            UIKit.LabelAt(bilanPanel, Ill ? "Billets encaissés" : "Argent", Hand, size + 4, Ink, 30, y + 12, 300, 44, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.LabelAt(bilanPanel, Signed(total) + " F", Hand, size + 10, total >= 0 ? EraTheme.Hex("#3E7A2E") : DueRed, 300, y + 10, w - 330, 46, TextAnchor.MiddleRight, FontStyle.Bold);
            Hover.On(bilanPanel).onClick = CloseNightBilan;
            bilanOpen = true;
            skipStep = false;
            float t0 = Time.unscaledTime;
            while (bilanOpen && Time.unscaledTime - t0 < Reglages.BilanNuitDuree && !skipNight) yield return null;
            CloseNightBilan();
        }

        void CloseNightBilan()
        {
            bilanOpen = false;
            if (bilanPanel != null) UnityEngine.Object.Destroy(bilanPanel.gameObject);
            bilanPanel = null;
        }
    }
}
