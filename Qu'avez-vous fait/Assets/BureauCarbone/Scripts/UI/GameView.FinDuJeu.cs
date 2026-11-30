using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 30 nov. (maquette validée : Docs/maquette-fin-du-jeu.png) : l'écran de fin du jeu, à la fin de 2020. « La même vitrine, cent
    // quatre-vingts ans plus tard » : les trois vitrines de la partie (1840, le monde de 1960 joué, le monde de 2020 joué) reliées par
    // un fil doré ; dessous une feuille crème : Lina en médaillon, « La dernière clef » (son épilogue), le corridor, deux ou trois
    // conséquences, et le registre de l'agence (caisse, Suie, total), « Rejouer depuis 1840 », « Crédits ».
    // Affichage seulement : les textes viennent d'Epilogue.Lines, Score, Penalty.
    public partial class GameView
    {
        GameState fdjFor;     // l'apparition a été jouée pour cette fin
        bool fdjAll;          // un clic : tout s'affiche
        RectTransform credits;

        static readonly Color FdjCream = EraTheme.Hex("#F6ECD2"), FdjMuted = EraTheme.Hex("#E1CDA5"), FdjGold = EraTheme.Hex("#DEB23C"),
            FdjRule = EraTheme.Hex("#BEAA87"), FdjBrick = EraTheme.Hex("#A84432");

        // La bande de la vitrine dans chaque vue (fraction de la hauteur, du haut vers le bas), mesurée sur les images de 1536 × 1024.
        static Vector2 FdjBand(string era, string world) =>
            era == "1840" ? new Vector2(0f, 0.667f)
            : era == "1960" ? new Vector2(0.02f, 0.74f)
            : MelissaArt.BandFor("2020", world);

        static string World1960Folder(string origin) => origin == "A" ? "essor" : origin == "B" ? "ouverture" : origin == "C" ? "enracinement" : "essor";

        void EndOfGame()
        {
            bool first = fdjFor != s;
            if (first) { fdjFor = s; fdjAll = Instant; }
            var fell = FontLib.Get(FontLib.IMFell);
            var root = UIKit.Place(UIKit.Node("Fin du jeu", overlay), 0, 0, SW, SH);
            root.localScale = Vector3.one * (W / SW);
            var anim = new List<(RectTransform rt, int kind)>();   // 0 : fondu ; 1 : vitrine (fondu + glissement) ; 2 : point du fil ; 3 : la feuille

            // ---- le fond : les boiseries de 1840, assombries
            var wall = UIKit.Rect(root, "Fond", new Color(0.18f, 0.11f, 0.07f), true);
            UIKit.Place(wall.rectTransform, -20, -20, SW + 40, SH + 40);
            var fond = MelissaArt.Raw("Provisoire/1840-illustre/fond_bureau");
            if (fond != null) MelissaArt.Image(root, fond, 0, 0, SW, SH, "Boiseries").raycastTarget = false;
            UIKit.Place(UIKit.Rect(root, "Ombre", new Color(0, 0, 0, 0.6f)).rectTransform, 0, 0, SW, SH);   // RÉGLAGE : ≈ 40 % de lumière
            Pointer.On(wall.gameObject).Click = _ => { fdjAll = true; CloseCredits(); };

            // ---- le titre et la phrase
            var titre = MelissaArt.Raw("Provisoire/1840-illustre/accueil/titre_hd");
            float ty = 8;
            if (titre != null)
            {
                float tw = 392, th = tw * titre.Src.height / titre.Src.width;
                MelissaArt.Image(root, titre, (SW - tw) / 2, ty, tw, th, "Titre").raycastTarget = false;
                ty += th;
            }
            UIKit.LabelAt(root, "La même vitrine, cent quatre-vingts ans plus tard.", Hand, 34, FdjCream, 0, ty, SW, 42, TextAnchor.MiddleCenter).raycastTarget = false;

            // ---- les trois vitrines
            string w60 = World1960Folder(s.Origin), w20 = (s.Era.monde ?? "ve").ToLowerInvariant();
            string fum20 = s.SuieCount >= Reglages.VueFumeeSeuil ? "fumee" : "claire";
            // 30 nov. : 1840 et 1960 selon leur Suie de fin (gardée au passage, avant qu'elle ne s'efface)
            string Fum(string era) => s.SuieFin.TryGetValue(era, out var n) && n >= Reglages.VueFumeeSeuil ? "fumee" : "claire";
            var shows = new[]
            {
                ("1840", "Provisoire/1840-illustre/interface/vue/vue_1840_" + Fum("1840"), FdjBand("1840", null), "Bruxelles · l’agence Vandermeulen"),
                ("1960", "Provisoire/1960-illustre/interface/vue/vue_" + w60 + "_" + Fum("1960"), FdjBand("1960", w60),
                    data.Epoque("1960")?.mondes.Find(m => m.id == s.Origin)?.nom ?? ""),
                ("2020", "Provisoire/2020-illustre/interface/vue/vue_" + w20 + "_" + fum20, FdjBand("2020", w20), WorldName(s.Era.monde)),
            };
            float vh = 193, gap = 72, vy = ty + 44;
            var arts = shows.Select(x => MelissaArt.Raw(x.Item2)).ToArray();
            var widths = shows.Select((x, i) => arts[i] == null ? vh * 1.5f : vh * arts[i].Src.width / (arts[i].Src.height * (x.Item3.y - x.Item3.x))).ToArray();
            float total = widths.Sum() + gap * 2, k = Mathf.Min(1, (SW - 60) / total);
            vh *= k; gap *= k; for (int i = 0; i < 3; i++) widths[i] *= k;
            float vx = (SW - (widths.Sum() + gap * 2)) / 2;
            float[] tilt = { -1.6f, 1f, -1f };
            for (int i = 0; i < 3; i++)
            {
                var (year, _, band, sub) = shows[i];
                var box = UIKit.Place(UIKit.Node("Vitrine " + year, root), vx, vy, widths[i], vh + 96);
                var pic = UIKit.Place(UIKit.Node("Vue", box), 0, 0, widths[i], vh);
                pic.localEulerAngles = new Vector3(0, 0, tilt[i]);
                if (arts[i] != null)
                {
                    var img = MelissaArt.Image(pic, arts[i], 0, 0, widths[i], vh, "Dessin");
                    img.uvRect = new Rect(0, 1 - band.y, 1, band.y - band.x);
                    img.raycastTarget = false;
                }
                else UIKit.Stretch(UIKit.Rect(pic, "Cadre vide", new Color(1, 1, 1, 0.12f)).rectTransform);
                UIKit.LabelAt(box, year, fell, 48, FdjCream, -40, vh + 6, widths[i] + 80, 52, TextAnchor.MiddleCenter).raycastTarget = false;
                var st = UIKit.LabelAt(box, sub, Hand, 28, FdjMuted, -60, vh + 54, widths[i] + 120, 36, TextAnchor.MiddleCenter);
                st.raycastTarget = false;
                anim.Add((box, 1));
                // le fil de points dorés vers la vitrine suivante
                if (i < 2)
                {
                    float x0 = vx + widths[i] + 10, x1 = vx + widths[i] + gap - 10, y = vy + vh / 2;
                    for (float x = x0; x < x1 - 14; x += 14)
                    {
                        var dot = UIKit.Shape(root, "Fil", x, y - 4, 8, 8, new Rect(0, 0, 8, 8));
                        dot.Disc(new Vector2(4, 4), 3, FdjGold, Color.clear, 0);
                        dot.raycastTarget = false;
                        anim.Add((dot.rectTransform, 2));
                    }
                    var tip = UIKit.Shape(root, "Pointe", x1 - 12, y - 7, 12, 14, new Rect(0, 0, 12, 14));
                    tip.Polygon(new[] { new Vector2(0, 0), new Vector2(12, 7), new Vector2(0, 14) }, FdjGold);
                    tip.raycastTarget = false;
                    anim.Add((tip.rectTransform, 2));
                }
                vx += widths[i] + gap;
            }

            // ---- la feuille crème
            float sw = 1300, sh = 342, sx = (SW - sw) / 2, sy = SH - 23 - sh;
            var sheet = UIKit.Place(UIKit.Node("Feuille", root), sx, sy, sw, sh);
            sheet.localEulerAngles = new Vector3(0, 0, 0.6f);
            UIKit.Stretch(UIKit.Rect(sheet, "Filet", EraTheme.Hex("#D9C9A6"), true).rectTransform);
            UIKit.Stretch(UIKit.Rect(sheet, "Papier", LetterPaper).rectTransform, 2, 2, 2, 2);
            Pointer.On(sheet.gameObject).Click = _ => { fdjAll = true; CloseCredits(); };
            anim.Add((sheet, 3));

            var lines = Epilogue.Lines(s);
            var agency = lines.FirstOrDefault(l => l.Titre == "L’agence");
            bool lina = agency != null;
            // à gauche : Lina en médaillon
            float mx = lina ? 270 : 40;
            if (lina)
            {
                var face = MelissaArt.Raw("Provisoire/2020-illustre/perso/lina");
                var disc = MelissaArt.Disc(face, new Rect(700f / 1920, 1 - 670f / 1080, 420f / 1920, 420f / 1080), 256);
                float d = 208, dx = 34, dy = 34;
                var ring = UIKit.Shape(sheet, "Médaillon", dx - 5, dy - 5, d + 10, d + 10, new Rect(0, 0, d + 10, d + 10));
                ring.Disc(new Vector2(d / 2 + 5, d / 2 + 5), d / 2 + 2, EraTheme.Hex("#EFE3C6"), LetterInk, 5);
                ring.raycastTarget = false;
                if (disc != null) MelissaArt.Image(sheet, disc, dx + 2, dy + 2, d - 4, d - 4, "Lina").raycastTarget = false;
                var cap = UIKit.LabelAt(sheet, "Lina, petite-fille d’Étienne", Hand, 26, LetterInk, 0, dy + d + 12, dx * 2 + d, 34, TextAnchor.MiddleCenter);
                cap.raycastTarget = false;
                anim.Add((ring.rectTransform, 0));
            }
            // au milieu : la conclusion
            float cw = 1000 - mx - 30, y0 = 14;
            var col = UIKit.Place(UIKit.Node("Conclusion", sheet), mx, 0, cw, sh);
            if (lina)
            {
                anim.Add((UIKit.LabelAt(col, "La dernière clef", fell, 42, FdjBrick, 0, y0, cw, 50, TextAnchor.MiddleLeft).rectTransform, 0));
                y0 += 52;
                var lt = UIKit.LabelAt(col, agency.Texte, fell, 24, LetterInk, 0, y0, cw, 100, TextAnchor.UpperLeft);
                anim.Add((lt.rectTransform, 0));
                y0 += Mathf.Min(100, UIKit.FitHeight(lt, cw)) + 4;
            }
            var orn = MelissaArt.Raw("Provisoire/1840-illustre/interface/arrivees/fioriture");
            if (orn != null)
            {
                float ow = 350, oh = Mathf.Min(34, ow * orn.Src.height / orn.Src.width);
                var oi = MelissaArt.Image(col, orn, (cw - ow) / 2, y0, ow, oh, "Fioriture");
                oi.raycastTarget = false;
                anim.Add((oi.rectTransform, 0));
                y0 += oh + 4;
            }
            foreach (var l in lines.Where(l => l != agency).Take(1))   // le corridor
            {
                anim.Add((UIKit.LabelAt(col, l.Titre, fell, 28, FdjBrick, 0, y0, cw, 34, TextAnchor.MiddleLeft).rectTransform, 0));
                y0 += 34;
                var at = UIKit.LabelAt(col, l.Texte, fell, 21, LetterInk, 0, y0, cw, 60, TextAnchor.UpperLeft);
                anim.Add((at.rectTransform, 0));
                y0 += Mathf.Min(60, UIKit.FitHeight(at, cw)) + 4;
            }
            // deux ou trois conséquences, une ligne chacune (s'il reste la place)
            foreach (var l in lines.Where(l => l != agency).Skip(1).Take(3))
            {
                if (y0 + 24 > sh - 10) break;
                var ct = UIKit.LabelAt(col, "<color=#A84432>" + l.Titre + "</color> : " + l.Texte, fell, 19, LetterInk, 0, y0, cw, 24, TextAnchor.MiddleLeft);
                ct.supportRichText = true;
                ct.horizontalOverflow = HorizontalWrapMode.Wrap; ct.verticalOverflow = VerticalWrapMode.Truncate;
                anim.Add((ct.rectTransform, 0));
                y0 += 25;
            }
            // le trait vertical
            UIKit.Place(UIKit.Rect(sheet, "Trait", FdjRule).rectTransform, 1010, 24, 2, sh - 48);

            // à droite : le registre de l'agence
            float rx = 1034, rw = sw - rx - 26, ry = 16;
            var reg = UIKit.Place(UIKit.Node("Registre de l’agence", sheet), rx, 0, rw, sh);
            anim.Add((UIKit.LabelAt(reg, "Le registre de l’agence", Hand, 28, LetterInk, 0, ry, rw, 36, TextAnchor.MiddleLeft).rectTransform, 0));
            ry += 46;
            void Row(string icon, string text)
            {
                var row = UIKit.Place(UIKit.Node(text, reg), 0, ry, rw, 42);
                var ic = MelissaArt.Raw("Provisoire/1840-illustre/interface/icones/" + icon);
                if (ic != null) DrawAt(row, ic, Fit(ic, 0, 2, 46, 38), "Icône");
                UIKit.LabelAt(row, text, fell, 28, LetterInk, 54, 0, rw - 54, 42, TextAnchor.MiddleLeft).raycastTarget = false;
                anim.Add((row, 0));
                ry += 46;
            }
            Row("pieces", "Caisse : " + s.Money + " F");
            Row("suie", "Suie : " + s.SuieCount + "  (-" + Epilogue.Penalty(s) + " F)");   // IM Fell n'a pas le « − »
            UIKit.Place(UIKit.Rect(reg, "Trait", LetterInk).rectTransform, 0, ry + 2, rw, 1.5f);
            ry += 8;
            anim.Add((UIKit.LabelAt(reg, "Total : " + Epilogue.Score(s) + " F", fell, 37, FdjBrick, 0, ry, rw, 50, TextAnchor.MiddleLeft).rectTransform, 0));
            ry += 62;
            // « Rejouer depuis 1840 » : l'étiquette rouge brique, un peu penchée, le seul bouton plein de l'écran
            float gw = Mathf.Min(rw, 262), gh = 52;
            var go = UIKit.Place(UIKit.Node("Bouton Rejouer depuis 1840", reg), (rw - gw) / 2, ry, gw, gh);
            UIKit.Stretch(UIKit.Rect(go, "Ombre", new Color(0, 0, 0, 0.25f)).rectTransform, 3, 4, -3, -4);
            UIKit.Stretch(UIKit.Rect(go, "Contour", Ink, true).rectTransform);
            UIKit.Stretch(UIKit.Rect(go, "Étiquette", FdjBrick).rectTransform, 3, 3, 3, 3);
            UIKit.Stretch(UIKit.Label(go, "Rejouer depuis 1840", fell, 27, Cream, TextAnchor.MiddleCenter).rectTransform);
            var gh2 = Hover.On(go);
            gh2.restAngle = -2; gh2.angle = -2;
            gh2.scale = 1.05f;
            gh2.onClick = RestartFrom1840;
            go.localEulerAngles = new Vector3(0, 0, -2);
            anim.Add((go, 0));
            ry += gh + 8;
            var cr = UIKit.LabelAt(reg, "Crédits", Hand, 26, LetterInk, (rw - 120) / 2, ry, 120, 32, TextAnchor.MiddleCenter);
            cr.raycastTarget = true;
            float uw = UIKit.TextWidth("Crédits", Hand, 26);
            UIKit.Place(UIKit.Rect(reg, "Souligné", LetterInk).rectTransform, (rw - uw) / 2, ry + 28, uw, 1.5f);
            var crh = Hover.On(cr.rectTransform);
            crh.scale = 1.06f;
            crh.onClick = () => OpenCredits(root);
            anim.Add((cr.rectTransform, 0));

            if (!fdjAll && first) ctl.StartCoroutine(RevealEndOfGame(anim));
        }

        IEnumerator RevealEndOfGame(List<(RectTransform rt, int kind)> items)
        {
            var groups = items.Select(it => (it.rt, it.kind, g: Group(it.rt.gameObject), pos: it.rt.anchoredPosition)).ToList();
            foreach (var x in groups) x.g.alpha = 0;
            IEnumerator Fade((RectTransform rt, int kind, CanvasGroup g, Vector2 pos) x, float dur)
            {
                float slide = x.kind == 1 ? 18 : x.kind == 3 ? -120 : 0;
                for (float t = 0; t < dur && !fdjAll; t += Time.unscaledDeltaTime)
                {
                    if (x.g == null) yield break;
                    float k = t / dur;
                    x.g.alpha = k;
                    x.rt.anchoredPosition = x.pos + new Vector2(0, slide * (1 - k));
                    yield return null;
                }
                if (x.g == null) yield break;
                x.g.alpha = 1; x.rt.anchoredPosition = x.pos;
            }
            foreach (var x in groups)
            {
                if (fdjAll) break;
                float dur = x.kind == 1 ? 0.5f : x.kind == 2 ? 0.06f : x.kind == 3 ? 0.4f : 0.3f;
                yield return Fade(x, dur);
            }
            fdjAll = true;
            foreach (var x in groups) if (x.g != null) { x.g.alpha = 1; x.rt.anchoredPosition = x.pos; }
        }

        // Une nouvelle partie depuis 1840 (comme depuis l'accueil), pas un « rejouer 2020 ».
        void RestartFrom1840()
        {
            var era = data.Epoque("1840");
            if (era == null) { ShowWelcome(); return; }
            wEra = era.id; wWorld = null; wOrigin = null;
            if (era.decks.Count > 0 && (wDeck == null || era.decks.All(dk => dk.nom != wDeck))) wDeck = era.decks[0].nom;
            foreach (var f in VariantFamilies(era)) if (!wVariants.ContainsKey(wEra + f)) wVariants[wEra + f] = rnd.Next(2) == 0 ? "ok" : "ko";
            StartGame();
        }

        // Les crédits : une petite feuille crème par-dessus ; un clic ailleurs la referme. Texte provisoire : Sophie le complétera.
        void OpenCredits(Transform root)
        {
            CloseCredits();
            var fell = FontLib.Get(FontLib.IMFell);
            credits = UIKit.Place(UIKit.Node("Crédits", root), 0, 0, SW, SH);
            var veil = UIKit.Rect(credits, "Voile", new Color(0, 0, 0, 0.35f), true);
            UIKit.Stretch(veil.rectTransform);
            Pointer.On(veil.gameObject).Click = _ => CloseCredits();
            // (30 nov. soir, Sophie : « un bouton fermer ; les crédits mieux présentés et un peu plus petits »)
            float w = 640, h = 600;
            var p = UIKit.Place(UIKit.Node("Feuille des crédits", credits), (SW - w) / 2, (SH - h) / 2, w, h);
            p.localEulerAngles = new Vector3(0, 0, -0.6f);
            UIKit.Stretch(UIKit.Rect(p, "Filet", EraTheme.Hex("#D9C9A6"), true).rectTransform);
            UIKit.Stretch(UIKit.Rect(p, "Papier", LetterPaper).rectTransform, 2, 2, 2, 2);
            UIKit.LabelAt(p, "Crédits", fell, 34, FdjBrick, 0, 16, w, 42, TextAnchor.MiddleCenter);
            // la croix, en haut à droite
            var x = UIKit.LabelAt(p, "×", fell, 34, LetterInk, w - 50, 10, 40, 40, TextAnchor.MiddleCenter);
            Pointer.On(x.gameObject).Click = _ => CloseCredits();
            var body = UIKit.LabelAt(p, CreditsTexte, fell, 17, LetterInk, 36, 66, w - 72, h - 150, TextAnchor.UpperCenter);
            body.supportRichText = true;
            body.lineSpacing = 1.05f;
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 12; body.resizeTextMaxSize = 17;
            // « Fermer »
            float bw = 150, bh = 44;
            var b = UIKit.Place(UIKit.Node("Bouton Fermer", p), (w - bw) / 2, h - bh - 22, bw, bh);
            var bg = UIKit.Shape(b, "Fond", 0, 0, bw, bh, new Rect(0, 0, bw, bh));
            FrPill(bg, 1, 1, bw - 2, bh - 2, 10, FdjBrick, Ink, 2f);
            bg.raycastTarget = true;
            UIKit.LabelAt(b, "Fermer", Title, 28, Cream, 0, 0, bw, bh, TextAnchor.MiddleCenter).raycastTarget = false;
            var hv = Hover.On(b);
            hv.scale = 1.06f;
            hv.onClick = CloseCredits;
        }

        // 30 nov. (soir) : le texte de Sophie, le même pour la fin du jeu et l'écran titre (Gabriel ajouté)
        const string CreditsTexte =
                "<b>Game design et histoires</b>\nSophie Pagès\n\n" +
                "<b>Dessins</b>\nMelissa (1840)\nChat GPT (1960 et 2020, en attendant d’être remplacés)\n\n" +
                "<b>Programmation</b>\nSophie Pagès, avec Claude AI\nGabriel Sousa\n\n" +
                "<b>Musique</b>\n" +
                "« Waltz », Peter Eastman · opengameart.org/content/waltz · CC BY 3.0\n" +
                "« Parisian », Kevin MacLeod (incompetech.com) · CC BY 4.0\n" +
                "« A cup of tea », TAD · opengameart.org/content/lofi-compilation · CC0\n\n" +
                "<i>Fait pour la Indie Game Jam, sur le thème « Voyage ».</i>";

        void CloseCredits()
        {
            if (credits != null) Object.Destroy(credits.gameObject);
            credits = null;
        }
    }
}
