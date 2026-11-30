using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 29 nov. (Sophie) : le rideau de fer du bureau. Il tombe sur le menu puis se lève sur le premier jour (et sur chaque nouvelle
    // époque) ; il descend à la fin de la semaine (la date s'écrit dessus) avant l'écran de fin de semaine, et se lève quand on
    // ouvre la semaine suivante. Dessiné dans le code (pas encore d'image) : des lames d'acier, une barre basse à poignées, un
    // coffre en haut où il s'enroule. Rien pour les tests (Instant). Le rideau qui monte ne bloque pas les clics.
    public partial class GameView
    {
        RectTransform shutter, apron;
        CanvasGroup shutterCg;
        RawImage shutterHit;
        Text shutterCap;
        bool shutterFromTitle;
        static Texture2D ribsTex;
        const float RibH = 26f, BarH = 30f, CasingH = 30f;
        const float ShutterOpen = -(SH + 18);   // le tablier enroulé (ombre comprise) au-dessus de la scène

        static Texture2D Ribs()
        {
            if (ribsTex != null) return ribsTex;
            const int h = 32;
            ribsTex = new Texture2D(2, h, TextureFormat.RGBA32, false) { name = "Lames du rideau", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            Color shadow = EraTheme.Hex("#2C2B27"), dark = EraTheme.Hex("#4A4842"), low = EraTheme.Hex("#6C695F"),
                high = EraTheme.Hex("#8E8B80"), shine = EraTheme.Hex("#ABA89C"), edge = EraTheme.Hex("#7B786E");
            for (int y = 0; y < h; y++)   // y = 0 en bas de la lame
            {
                Color c;
                if (y < 2) c = shadow;
                else if (y < 5) c = dark;
                else if (y < 25) c = Color.Lerp(low, high, (y - 5) / 20f);
                else if (y < 29) c = shine;
                else c = edge;
                ribsTex.SetPixel(0, y, c); ribsTex.SetPixel(1, y, c);
            }
            ribsTex.Apply();
            return ribsTex;
        }

        void BuildShutter()
        {
            if (shutter != null) return;
            shutter = UIKit.Stretch(UIKit.Node("Rideau de fer", stage));
            shutterCg = shutter.gameObject.AddComponent<CanvasGroup>();
            apron = UIKit.Place(UIKit.Node("Tablier", shutter), 0, 0, SW, SH);
            // l'ombre portée sous la barre, sur le bureau
            UIKit.Place(UIKit.Rect(apron, "Ombre", new Color(0, 0, 0, 0.3f)).rectTransform, 0, SH, SW, 16);
            var ribs = UIKit.Place(UIKit.Node("Lames", apron), 0, 0, SW, SH - BarH);
            shutterHit = ribs.gameObject.AddComponent<RawImage>();
            shutterHit.texture = Ribs();
            shutterHit.uvRect = new Rect(0, 0, 1, (SH - BarH) / RibH);
            // la barre basse, ses deux poignées et le cadenas
            UIKit.Place(UIKit.Rect(apron, "Barre", EraTheme.Hex("#2F2D29")).rectTransform, 0, SH - BarH, SW, BarH);
            UIKit.Place(UIKit.Rect(apron, "Arête", EraTheme.Hex("#5E5B52")).rectTransform, 0, SH - BarH, SW, 3);
            foreach (float fx in new[] { 0.22f, 0.78f })
            {
                UIKit.Place(UIKit.Rect(apron, "Poignée", EraTheme.Hex("#181715")).rectTransform, SW * fx - 44, SH - BarH + 10, 88, 11);
                UIKit.Place(UIKit.Rect(apron, "Poignée (reflet)", EraTheme.Hex("#6E6A60")).rectTransform, SW * fx - 44, SH - BarH + 10, 88, 2);
            }
            UIKit.Place(UIKit.Rect(apron, "Cadenas (anse)", EraTheme.Hex("#4A3A1C")).rectTransform, SW / 2 - 9, SH - BarH - 6, 18, 14);
            UIKit.Place(UIKit.Rect(apron, "Cadenas", EraTheme.Hex("#9C7A34")).rectTransform, SW / 2 - 14, SH - BarH + 4, 28, 22);
            UIKit.Place(UIKit.Rect(apron, "Serrure", EraTheme.Hex("#3A2C12")).rectTransform, SW / 2 - 2, SH - BarH + 11, 4, 8);
            // la date, écrite sur le rideau baissé
            shutterCap = UIKit.Label(apron, "", TitleScreen.Font("Caveat-Bold", FontLib.Caveat), 64, EveningChoiceView.Light, TextAnchor.MiddleCenter);
            UIKit.Place(shutterCap.rectTransform, 0, SH * 0.42f - 60, SW, 120);
            var sh = shutterCap.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.55f);
            sh.effectDistance = new Vector2(2, -3);
            // le coffre, en haut, où le rideau s'enroule
            var casing = UIKit.Place(UIKit.Node("Coffre", shutter), 0, 0, SW, CasingH);
            UIKit.Stretch(UIKit.Rect(casing, "Tôle", EraTheme.Hex("#3B3934")).rectTransform);
            UIKit.Place(UIKit.Rect(casing, "Lèvre", EraTheme.Hex("#22211D")).rectTransform, 0, CasingH - 5, SW, 5);
            UIKit.Place(UIKit.Rect(casing, "Reflet", EraTheme.Hex("#57544C")).rectTransform, 0, 4, SW, 2);
            shutter.gameObject.SetActive(false);
        }

        void ApronAt(float y) => apron.anchoredPosition = new Vector2(0, -y);

        void ShowShutter(float y, string caption)
        {
            BuildShutter();
            shutter.SetAsLastSibling();
            shutter.gameObject.SetActive(true);
            shutterCg.alpha = 1;
            shutterCap.text = caption ?? "";
            ApronAt(y);
        }

        void HideShutter()
        {
            if (shutter != null) { shutter.gameObject.SetActive(false); shutterCap.text = ""; }
            shutterFromTitle = false;
        }

        // Le rideau tombe (il accélère, rebondit deux fois) et reste baissé ; la date s'y écrit. Les clics sont bloqués.
        IEnumerator ShutterDown(string caption = null)
        {
            fading = true;
            Sons.Jouer(Son.Rideau);
            ShowShutter(ShutterOpen, null);
            shutterHit.raycastTarget = true;
            for (float t = 0; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.7f);
                ApronAt(Mathf.Lerp(ShutterOpen, 0, t * t));
                yield return null;
            }
            yield return Bounce(16f, 0.2f);
            yield return Bounce(5f, 0.12f);
            ApronAt(0);
            if (caption != null)
            {
                shutterCap.text = caption;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime) yield return null;
            }
        }

        IEnumerator Bounce(float height, float dur)
        {
            for (float t = 0; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / dur);
                ApronAt(-height * Mathf.Sin(Mathf.PI * t));
                yield return null;
            }
        }

        // Le rideau baissé se lève : un petit à-coup, puis il monte dans le coffre. Les clics passent dessous.
        IEnumerator ShutterUp()
        {
            Sons.Jouer(Son.Rideau);
            ShowShutter(0, shutterCap != null ? shutterCap.text : null);
            shutterHit.raycastTarget = false;
            fading = false;
            for (float t = 0; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.12f);
                ApronAt(Mathf.Lerp(0, -14, t));
                yield return null;
            }
            for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 1.05f);
                ApronAt(Mathf.Lerp(-14, ShutterOpen, t * t * (3f - 2f * t)));
                yield return null;
            }
            HideShutter();
        }

        // Le rideau baissé apparaît (ou s'efface) en fondu : vers l'écran de fin de semaine, ou depuis l'écran du lundi.
        IEnumerator ShutterFade(float from, float to, float dur)
        {
            if (shutter == null || !shutter.gameObject.activeSelf) ShowShutter(0, null);
            shutterHit.raycastTarget = true;
            for (float t = 0; t < 1f;)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / dur);
                shutterCg.alpha = Mathf.Lerp(from, to, t * t * (3f - 2f * t));
                yield return null;
            }
            if (to <= 0) HideShutter();
        }

        // Depuis le menu : le rideau tombe sur l'accueil, la partie se prépare derrière, puis il se lève (Begin).
        void StartFromTitle()
        {
            if (shutterFromTitle) return;
            if (Instant) { StartGame(); return; }
            shutterFromTitle = true;
            ctl.StartCoroutine(FromTitleFlow());
        }

        IEnumerator FromTitleFlow()
        {
            yield return ShutterDown();
            StartGame();
        }

        // Le premier matin d'une partie ou d'une époque : le rideau baissé se lève, puis la date s'annonce.
        IEnumerator LiftOnBegin(string toast, float hold)
        {
            yield return ShutterUp();
            Toast(toast, hold);
        }
    }
}
