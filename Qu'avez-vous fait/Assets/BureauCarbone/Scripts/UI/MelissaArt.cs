using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // Un dessin de Melissa, recadré sur sa partie visible.
    public class Art
    {
        public Texture2D Tex;
        public Rect Src;   // zone dessinée dans le fichier d'origine (px, origine en haut à gauche)
    }

    // Les dessins de Melissa sont des fichiers 1920 x 1080 où l'élément est posé quelque part sur un fond
    // transparent. On les recadre au chargement : elle peut remplacer un fichier sans toucher au code.
    // Dossier : Assets/BureauCarbone/Resources/Melissa
    public static class MelissaArt
    {
        static readonly Dictionary<string, Art> cache = new Dictionary<string, Art>();

        public static Art Get(string path)
        {
            if (cache.TryGetValue(path, out var a)) return a;
            var tex = Resources.Load<Texture2D>("Melissa/" + path) ?? FindByKey(path);
            a = tex != null ? Crop(tex) : null;
            if (a == null) Debug.LogWarning("[Bureau carbone] Dessin introuvable : Resources/Melissa/" + path);
            cache[path] = a;
            return a;
        }

        // Nom simplifié : sans accents, espaces ni signes (« finirlajournée », quelle que soit la façon dont l'accent
        // est écrit dans le nom du fichier, devient « finirlajournee » ; « trainvapeur` » devient « trainvapeur »).
        static string Key(string name)
        {
            var sb = new StringBuilder();
            foreach (char ch in name.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return Regex.Replace(sb.ToString().ToLowerInvariant(), "[^a-z0-9]", "");
        }

        // Si le nom exact ne marche pas (accents écrits autrement, espace en trop…), on cherche par nom simplifié.
        static Texture2D FindByKey(string path)
        {
            int slash = path.LastIndexOf('/');
            string folder = slash >= 0 ? "Melissa/" + path.Substring(0, slash) : "Melissa", key = Key(path.Substring(slash + 1));
            foreach (var tex in Resources.LoadAll<Texture2D>(folder))
                if (Key(tex.name) == key) return tex;
            return null;
        }

        // Tous les dessins d'un dossier, par nom simplifié.
        public static Dictionary<string, Art> All(string folder)
        {
            var result = new Dictionary<string, Art>();
            foreach (var tex in Resources.LoadAll<Texture2D>("Melissa/" + folder))
            {
                string key = Key(tex.name);
                if (result.ContainsKey(key)) continue;
                string path = folder + "/" + tex.name;
                if (!cache.TryGetValue(path, out var a)) cache[path] = a = Crop(tex);
                if (a != null) result[key] = a;
            }
            return result;
        }

        // Le même dessin, ses aplats repeints (ex. carte de 1840 : terre couleur papier, mer grise).
        // Chaque paire (avant, après) remplace un aplat, y compris là où il se mélange au trait noir.
        public static Art Recolored(string path, params (Color from, Color to)[] pairs)
        {
            string key = path + "|" + string.Join(";", System.Array.ConvertAll(pairs, p => ColorUtility.ToHtmlStringRGB(p.from) + ">" + ColorUtility.ToHtmlStringRGB(p.to)));
            if (cache.TryGetValue(key, out var a)) return a;
            var tex = Resources.Load<Texture2D>("Melissa/" + path) ?? FindByKey(path);
            a = tex != null ? Crop(tex, pairs) : null;
            cache[key] = a;
            return a;
        }

        static void Repaint(Color32[] px, (Color from, Color to)[] pairs)
        {
            for (int i = 0; i < px.Length; i++)
            {
                var p = px[i];
                if (p.a == 0) continue;
                Color c = p;
                foreach (var (from, to) in pairs)
                {
                    // le pixel est-il l'aplat « from » plus ou moins assombri par le trait ? c ≈ k × from
                    float k = (c.r * from.r + c.g * from.g + c.b * from.b) / (from.r * from.r + from.g * from.g + from.b * from.b);
                    if (k < 0 || k > 1.08f) continue;
                    float dr = c.r - k * from.r, dg = c.g - k * from.g, db = c.b - k * from.b;
                    if (dr * dr + dg * dg + db * db > 0.004f) continue;
                    k = Mathf.Min(1, k);
                    px[i] = new Color32((byte)(to.r * k * 255), (byte)(to.g * k * 255), (byte)(to.b * k * 255), p.a);
                    break;
                }
            }
        }

        public static RawImage Image(Transform parent, Art a, float x, float y, float w, float h, string name = "Dessin")
        {
            var rt = UIKit.Place(UIKit.Node(name, parent), x, y, w, h);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            if (a != null) img.texture = a.Tex;
            else img.color = new Color(1, 0, 1, 0.3f); // dessin manquant
            return img;
        }

        // Point du fichier d'origine -> point de l'écran, pour un dessin affiché dans le cadre (x, y, w, h).
        public static Vector2 Map(Art a, Vector2 src, float x, float y, float w, float h) =>
            new Vector2(x + (src.x - a.Src.x) * w / a.Src.width, y + (src.y - a.Src.y) * h / a.Src.height);

        static Art Crop(Texture2D src, (Color from, Color to)[] repaint = null)
        {
            int w = src.width, h = src.height;
            // La texture importée n'est pas lisible : on la recopie via le GPU.
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var full = new Texture2D(w, h, TextureFormat.RGBA32, false);
            full.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            full.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var px = full.GetPixels32();
            Object.Destroy(full);
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[row + x].a <= 8) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < 0) return null; // fichier vide

            int cw = maxX - minX + 1, ch = maxY - minY + 1;
            var sub = new Color32[cw * ch];
            for (int y = 0; y < ch; y++) System.Array.Copy(px, (minY + y) * w + minX, sub, y * cw, cw);
            if (repaint != null && repaint.Length > 0) Repaint(sub, repaint);

            // Avec mipmaps : les dessins sont affichés 3 à 4 fois plus petits que l'original.
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, true) { name = src.name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(sub);
            tex.Apply(true, true);
            // Les lignes de texture partent du bas : on remet l'origine en haut à gauche.
            return new Art { Tex = tex, Src = new Rect(minX, h - 1 - maxY, cw, ch) };
        }
    }
}
