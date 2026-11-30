using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
        // Pour un ticket : la case de gauche (où s'écrivent les caractéristiques) et le début du dessin du véhicule, dans le fichier
        // d'origine. Valeurs des tickets de Melissa (1920 x 1080) ; mesurées sur l'image pour un ticket provisoire.
        public Rect Info = new Rect(256, 302, 430, 484);
        public float PictureX = 740;
        public bool Provisoire;  // image provisoire (IA), en attendant le dessin de Melissa
        // 28 nov. : pour un portrait, le centre de la tête dans la zone dessinée (fractions, depuis le haut à gauche) : les
        // médaillons de la carte se cadrent dessus. Calculé au chargement (le milieu des pixels dessinés vers 30-50 % de la hauteur).
        public Vector2 Head = new Vector2(0.5f, 0.45f);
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

        // Le ticket d'un transport de 1960 ou de 2020 (26 nov.) : le dessin de Melissa (Resources/Melissa/tickets <année>/<nom>) s'il
        // existe, sinon l'image provisoire du même nom (Resources/Provisoire/tickets <année>/<nom>). Quand Melissa ajoute un dessin,
        // il remplace le provisoire sans rien changer au code. Les deux dossiers restent séparés.
        public static Art Ticket(string year, string name)
        {
            string key = "ticket|" + year + "|" + name;
            if (cache.TryGetValue(key, out var a)) return a;
            var tex = Load("Melissa/tickets " + year, name);
            if (tex != null) a = Crop(tex);
            else
            {
                tex = Load("Provisoire/tickets " + year, name);
                if (tex != null) a = Crop(tex, null, true);
            }
            if (a == null) Debug.LogWarning("[Bureau carbone] Ticket introuvable : " + name + " (tickets " + year + ", ni chez Melissa ni en provisoire)");
            cache[key] = a;
            return a;
        }

        // Un visuel d'époque (1960 : carte, bureau/<monde>/…, vitre, vehicules, objets) : Resources/Melissa/<année>/<chemin> s'il
        // existe, sinon Resources/Provisoire/<année>/<chemin>. Même règle que les tickets ; les deux dossiers restent séparés.
        public static Art Decor(string year, string path)
        {
            string key = "decor|" + year + "|" + path;
            if (cache.TryGetValue(key, out var a)) return a;
            int slash = path.LastIndexOf('/');
            string dir = slash >= 0 ? "/" + path.Substring(0, slash) : "", name = path.Substring(slash + 1);
            var tex = Load("Melissa/" + year + dir, name) ?? Load("Provisoire/" + year + dir, name);
            a = tex != null ? Crop(tex) : null;
            if (a == null) Debug.LogWarning("[Bureau carbone] Visuel introuvable : " + year + "/" + path + " (ni chez Melissa ni en provisoire)");
            cache[key] = a;
            return a;
        }

        // 1840 illustré (28 nov.) : Resources/Provisoire/1840-illustre/<chemin>. Null tant que Sophie ne l'a pas encore généré :
        // l'écran dessine alors une forme de remplacement (GameView.Illu). Le fond, la carte, le comptoir et les bandes des
        // trajets remplissent leur fichier : pris tels quels. Les objets (posés sur un fond blanc) : fond rendu transparent, recadrés.
        // 30 nov. (1960 illustré) : l'époque et le monde dont on prend les images. En 1960 : Provisoire/1960-illustre/ d'abord
        // (mêmes chemins qu'en 1840, sauf quelques noms propres à l'époque, voir Remap), puis 1840-illustre pour ce qui manque.
        public static string IlluEpoque = "1840", IlluMonde = null;

        public static void SetIllustre(string era, string monde)
        {
            IlluEpoque = era == "1960" || era == "2020" ? era : "1840";
            IlluMonde = monde;
        }

        // 30 nov. (2020) : 2020 reprend la disposition de 1960 (Moderne) ; seules les images changent
        public static bool Moderne => IlluEpoque == "1960" || IlluEpoque == "2020";

        // 2020 : les noms propres à l'époque (le registre du monde à la place de la machine à écrire de 1960)
        static string Remap2020(string path)
        {
            string m = IlluMonde ?? "ve";
            switch (path)
            {
                case "carte/carte_1840": return "carte/carte_" + m;
                case "interface/ruban_1840": return "interface/ruban_2020";
                case "interface/vue/vue_1840_claire": return "interface/vue/vue_" + m + "_claire";
                case "interface/vue/vue_1840_fumee": return "interface/vue/vue_" + m + "_fumee";
                case "interface/deco/montre": return "interface/deco/horloge";
                case "interface/deco/encrier": return "interface/deco/registre";
                default: return path;
            }
        }

        static Texture2D LoadPath(string root, string path)
        {
            int slash = path.LastIndexOf('/');
            string dir = slash >= 0 ? "/" + path.Substring(0, slash) : "", name = path.Substring(slash + 1);
            return Load(root + dir, name);
        }

        static string Remap(string path)
        {
            if (IlluEpoque != "1960") return path;
            string m = IlluMonde ?? "essor";
            switch (path)
            {
                case "carte/carte_1840": return "carte/carte_" + m;
                case "interface/ruban_1840": return "interface/ruban_1960";
                case "interface/vue/vue_1840_claire": return "interface/vue/vue_" + m + "_claire";
                case "interface/vue/vue_1840_fumee": return "interface/vue/vue_" + m + "_fumee";
                case "interface/deco/montre": return "interface/deco/horloge";
                case "interface/deco/encrier": return "interface/deco/machine_a_ecrire";
                default: return path;
            }
        }

        public static Art Illustre(string path)
        {
            string key = "illustre|" + IlluEpoque + "|" + IlluMonde + "|" + path;
            if (cache.TryGetValue(key, out var a)) return a;
            string real = Remap(path);
            int slash = real.LastIndexOf('/');
            string dir = slash >= 0 ? "/" + real.Substring(0, slash) : "", name = real.Substring(slash + 1);
            Texture2D tex = IlluEpoque == "1960" ? Load("Provisoire/1960-illustre" + dir, name) : null;
            // 30 nov. (2020) : le guichet du monde, puis les images communes de 2020 (cartes, vues), puis celles de 1960 en attendant
            if (IlluEpoque == "2020")
            {
                string r20 = Remap2020(path);
                if (!string.IsNullOrEmpty(IlluMonde)) tex = LoadPath("Provisoire/2020-illustre/" + IlluMonde, r20);
                if (tex == null) tex = LoadPath("Provisoire/2020-illustre", r20);
                if (tex == null && path == "interface/deco/encrier") tex = LoadPath("Provisoire/1960-illustre", "interface/deco/machine_a_ecrire");
                if (tex == null && !r20.StartsWith("carte/carte_") && !r20.StartsWith("interface/vue/")) { string IlluSave = IlluEpoque; IlluEpoque = "1960"; tex = LoadPath("Provisoire/1960-illustre", Remap(path)); IlluEpoque = IlluSave; }
            }
            if (tex == null)
            {
                slash = path.LastIndexOf('/');
                dir = slash >= 0 ? "/" + path.Substring(0, slash) : ""; name = path.Substring(slash + 1);
                tex = Load("Provisoire/1840-illustre" + dir, name);
            }
            // pris tels quels : la carte (sauf les monuments, détourés et rognés, voir Art.Src), les vues, le fond, le mur du hall
            bool full = (path.StartsWith("carte/") && !path.StartsWith("carte/monuments/")) || path.StartsWith("interface/vue/")
                || path == "fond_bureau" || path == "interface/fond_bureau" || path == "interface/comptoir/mur_hall" || path == "accueil/sous_main";
            if (tex != null) a = full ? new Art { Tex = tex, Src = new Rect(0, 0, tex.width, tex.height), Provisoire = true } : Crop(tex, null, true);
            cache[key] = a;
            return a;
        }

        // 28 nov. (écran final de 1840) : la vue derrière les vitres de la fenêtre. Les vitres sont les zones transparentes du
        // cadre qui ne touchent pas son bord (l'extérieur de l'arche, lui, touche le bord) : la vue n'est gardée que là.
        // 30 nov. (1960) : la vitrine a des vitres blanches opaques : le blanc franc compte comme vitre (whiteGlass).
        static bool Glass(Color32 c, bool whiteGlass) => c.a < 250 || (whiteGlass && c.r >= 244 && c.g >= 244 && c.b >= 244);

        // 30 nov. (1960) : le cadre sans ses vitres blanches (rendues transparentes), pour voir la vue dessous.
        public static Art WithoutWhiteGlass(Art frame)
        {
            if (frame == null) return null;
            string key = "sansvitres|" + frame.Tex.GetInstanceID();
            if (cache.TryGetValue(key, out var a)) return a;
            int w = frame.Tex.width, h = frame.Tex.height;
            var fp = ReadAll(frame.Tex, w, h);
            for (int i = 0; i < fp.Length; i++) if (fp[i].a >= 250 && Glass(fp[i], true)) fp[i] = new Color32(0, 0, 0, 0);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Cadre sans vitres", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(fp);
            tex.Apply(true, true);
            a = new Art { Tex = tex, Src = frame.Src, Provisoire = true };
            cache[key] = a;
            return a;
        }

        // 30 nov. (1960) : recouvre le rectangle [x0, x1] × [y0, y1] de l'image (pixels, y vers le bas) avec le motif de carreaux pris à
        // partir de la colonne srcX (période period) : chaque pixel prend celui de la même ligne, à la même place dans le motif.
        public static Art TilesOver(Art a, int x0, int x1, int y0, int y1, int period, int srcX)
        {
            if (a == null) return null;
            string key = "carreaux|" + a.Tex.GetInstanceID() + "|" + x0 + "|" + x1 + "|" + y0 + "|" + y1;
            if (cache.TryGetValue(key, out var done)) return done;
            int w = a.Tex.width, h = a.Tex.height;
            var px = ReadAll(a.Tex, w, h);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
            {
                int row = (h - 1 - y) * w;   // la texture part du bas
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++) px[row + x] = px[row + srcX + (x % period)];
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = a.Tex.name + " (sans affiches)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            done = new Art { Tex = tex, Src = a.Src, Provisoire = true };
            cache[key] = done;
            return done;
        }

        public static Art Through(Art frame, Art view, bool whiteGlass = false)
        {
            if (frame == null || view == null) return null;
            string key = "vitres|" + frame.Tex.GetInstanceID() + "|" + view.Tex.GetInstanceID() + "|" + whiteGlass + "|" + ViewBand;
            if (cache.TryGetValue(key, out var a)) return a;
            int w = frame.Tex.width, h = frame.Tex.height;
            var fp = ReadAll(frame.Tex, w, h);
            var outside = new bool[fp.Length];
            var todo = new Queue<int>();
            void Seed(int i) { if (!outside[i] && fp[i].a < 128) { outside[i] = true; todo.Enqueue(i); } }
            for (int x = 0; x < w; x++) { Seed(x); Seed((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { Seed(y * w); Seed(y * w + w - 1); }
            while (todo.Count > 0)
            {
                int i = todo.Dequeue(), x = i % w;
                if (x > 0) Seed(i - 1);
                if (x < w - 1) Seed(i + 1);
                if (i >= w) Seed(i - w);
                if (i < (h - 1) * w) Seed(i + w);
            }
            // 29 nov. (Sophie : « les dessins sont étendus vers le haut ») : la vue n'est plus étirée à la taille du cadre. Elle
            // couvre le rectangle des vitres en gardant ses proportions (le milieu de la rue, rogné sur les côtés).
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int i = 0; i < fp.Length; i++)
            {
                if (outside[i] || !Glass(fp[i], whiteGlass)) continue;
                int x = i % w, y = i / w;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            var px = new Color32[fp.Length];
            if (maxX >= minX)
            {
                int bw = maxX - minX + 1, bh = maxY - minY + 1;
                var band = ViewBand;
                float part = band.y - band.x, ra = view.Tex.width / (view.Tex.height * part), ba = bw / (float)bh;
                float su = 1, sv = part;
                if (ra > ba) su = ba * part * view.Tex.height / view.Tex.width;   // vue plus large : rognée à gauche et à droite
                else sv = view.Tex.width / (ba * view.Tex.height);                  // vue plus haute : rognée en haut et en bas
                var vp = ReadRegion(view.Tex, bw, bh, new Vector2(su, sv), new Vector2((1 - su) / 2, 1 - band.y + (part - sv) / 2));
                for (int i = 0; i < px.Length; i++)
                {
                    if (outside[i] || !Glass(fp[i], whiteGlass)) continue;
                    int x = i % w, y = i / w;
                    px[i] = vp[(y - minY) * bw + (x - minX)];
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Vue par la fenêtre", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            a = new Art { Tex = tex, Src = frame.Src, Provisoire = true };
            cache[key] = a;
            return a;
        }

        // 28 nov. (écran final de 1840) : en attendant les images vehicules/<transport>.png, le véhicule détouré dans l'illustration
        // du ticket. Le fond (ciel, nuages, sol) est effacé de proche en proche depuis les bords de l'illustration : le remplissage
        // passe d'un pixel à son voisin s'ils se ressemblent et qu'il n'est pas sombre ; les traits d'encre du dessin l'arrêtent.
        // Null si presque rien ne reste (le jeu garde alors la vignette du ticket).
        public static Art Cutout(Art ticket)
        {
            if (ticket == null || ticket.Tex == null) return null;
            string key = "detoure|" + ticket.Tex.GetInstanceID();
            if (cache.TryGetValue(key, out var a)) return a;
            float u0 = Mathf.Clamp01((ticket.PictureX - ticket.Src.x) / ticket.Src.width), u1 = 0.97f, v0 = 0.12f, v1 = 0.88f;
            float pw = (u1 - u0) * ticket.Tex.width, ph = (v1 - v0) * ticket.Tex.height;
            float scale = Mathf.Min(1f, 360f / Mathf.Max(1, pw));
            int w = Mathf.Max(8, Mathf.RoundToInt(pw * scale)), h = Mathf.Max(8, Mathf.RoundToInt(ph * scale));
            var px = ReadRegion(ticket.Tex, w, h, new Vector2(u1 - u0, v1 - v0), new Vector2(u0, v0));
            int Lum(Color32 c) => (c.r * 3 + c.g * 6 + c.b) / 10;
            var gone = new bool[px.Length];
            var todo = new Queue<int>();
            void Seed(int i) { if (!gone[i] && Lum(px[i]) > 70) { gone[i] = true; todo.Enqueue(i); } }
            for (int x = 0; x < w; x++) { Seed(x); Seed((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { Seed(y * w); Seed(y * w + w - 1); }
            while (todo.Count > 0)
            {
                int i = todo.Dequeue(), x = i % w;
                void Spread(int j) { if (!gone[j] && Lum(px[j]) > 70 && Dist(px[i], px[j]) < 46) { gone[j] = true; todo.Enqueue(j); } }
                if (x > 0) Spread(i - 1);
                if (x < w - 1) Spread(i + 1);
                if (i >= w) Spread(i - w);
                if (i < (h - 1) * w) Spread(i + w);
            }
            int minX = w, minY = h, maxX = -1, maxY = -1, kept = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (gone[i] || px[i].a < 16) { px[i] = new Color32(0, 0, 0, 0); continue; }
                kept++;
                int x = i % w, y = i / w;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            if (kept < px.Length * 0.04f || maxX < 0) { cache[key] = null; return null; }
            int cw = maxX - minX + 1, ch = maxY - minY + 1;
            var sub = new Color32[cw * ch];
            for (int y = 0; y < ch; y++) System.Array.Copy(px, (minY + y) * w + minX, sub, y * cw, cw);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, true) { name = "Véhicule détouré", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(sub);
            tex.Apply(true, true);
            a = new Art { Tex = tex, Src = new Rect(0, 0, cw, ch), Provisoire = true };
            cache[key] = a;
            return a;
        }

        // Une partie d'une texture (scale, offset en coordonnées de texture, origine en bas à gauche), à la taille demandée.
        static Color32[] ReadRegion(Texture src, int w, int h, Vector2 scale, Vector2 offset)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt, scale, offset);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32();
            Object.Destroy(t);
            return px;
        }

        // Les pixels d'une texture (lisible ou non), à la taille demandée (copie par le GPU).
        // Les vues (interface/vue/*) : la fenêtre occupe le haut de l'image (69 %), le mur crème est dessous.
        public const float ViewWindowPart = 0.69f;
        // 30 nov. (2020) : la bande de la vitrine dans la vue, du haut (x) au bas (y), en fraction de la hauteur. En 2020, chaque monde
        // a la sienne (VI, VE, PJ, MV, AH : le tiers du haut seulement) ; ailleurs, le haut de l'image jusqu'à ViewWindowPart.
        public static Vector2 ViewBand => BandFor(IlluEpoque, IlluMonde);

        public static Vector2 BandFor(string epoque, string monde)
        {
            {
                if (epoque != "2020") return new Vector2(0, ViewWindowPart);
                switch (monde)
                {
                    case "vi": return new Vector2(0.04f, 0.36f); case "ve": return new Vector2(0.02f, 0.31f); case "pj": return new Vector2(0.02f, 0.36f);
                    case "es": return new Vector2(0.09f, 0.67f); case "mm": return new Vector2(0.11f, 0.69f); case "em": return new Vector2(0.10f, 0.70f);
                    case "mv": return new Vector2(0.07f, 0.38f); case "ah": return new Vector2(0.07f, 0.44f); case "st": return new Vector2(0.09f, 0.71f);
                    default: return new Vector2(0, ViewWindowPart);
                }
            }
        }

        static Color32[] ReadAll(Texture src, int w, int h, float topPart = 1f)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt, new Vector2(1, topPart), new Vector2(0, 1 - topPart));
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply(false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32();
            Object.Destroy(t);
            return px;
        }

        // 30 nov. (écran de fin du jeu) : une image par son chemin dans Resources (« Provisoire/1960-illustre/... »), telle quelle,
        // sans la redirection d'époque de Illustre. Null si elle manque.
        public static Art Raw(string resPath)
        {
            string key = "raw|" + resPath;
            if (cache.TryGetValue(key, out var a)) return a;
            int slash = resPath.LastIndexOf('/');
            var tex = Load(resPath.Substring(0, Mathf.Max(0, slash)), resPath.Substring(slash + 1));
            a = tex != null ? new Art { Tex = tex, Src = new Rect(0, 0, tex.width, tex.height), Provisoire = true } : null;
            cache[key] = a;
            return a;
        }

        // 30 nov. (Gabriel) : un morceau d'une image de Resources (rectangle en pixels, origine en haut à gauche), son fond clair
        // rendu transparent, recadré. Par ex. les rails et la clé dessinés sur le semainier de 1840, posés sous le lundi et le
        // vendredi. Null si l'image manque.
        public static Art Piece(string resPath, RectInt px)
        {
            string key = "piece|" + resPath + "|" + px;
            if (cache.TryGetValue(key, out var a)) return a;
            var src = Raw(resPath);
            if (src != null)
            {
                int w = src.Tex.width, h = src.Tex.height;
                int x0 = Mathf.Clamp(px.x, 0, w - 1), y0 = Mathf.Clamp(h - px.yMax, 0, h - 1);   // les lignes partent du bas
                int cw = Mathf.Min(px.width, w - x0), ch = Mathf.Min(px.height, h - y0);
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src.Tex, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var part = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
                part.ReadPixels(new Rect(x0, y0, cw, ch), 0, 0);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                var pixels = part.GetPixels32();
                ClearBackground(pixels, cw, ch);
                part.SetPixels32(pixels);
                part.Apply(false);
                a = Crop(part);
                Object.Destroy(part);
            }
            cache[key] = a;
            return a;
        }

        // 30 nov. (fin du jeu) : un médaillon rond (taille × taille) pris dans la zone uv d'une image (origine en bas à gauche).
        public static Art Disc(Art src, Rect uv, int size)
        {
            if (src == null || src.Tex == null) return null;
            string key = "disque|" + src.Tex.GetInstanceID() + "|" + uv + "|" + size;
            if (cache.TryGetValue(key, out var a)) return a;
            var px = ReadRegion(src.Tex, size, size, uv.size, uv.position);
            float c = (size - 1) / 2f, r = size / 2f - 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    var p = px[y * size + x];
                    p.a = (byte)(p.a * Mathf.Clamp01(r - d + 0.5f));
                    px[y * size + x] = p;
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Médaillon", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            a = new Art { Tex = tex, Src = new Rect(0, 0, size, size), Provisoire = true };
            cache[key] = a;
            return a;
        }

        static Texture2D Load(string folder, string name)
        {
            var tex = Resources.Load<Texture2D>(folder + "/" + name);
            if (tex != null) return tex;
            string k = Key(name);
            foreach (var t in Resources.LoadAll<Texture2D>(folder))
                if (Key(t.name) == k) return t;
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

        static Art Crop(Texture2D src, (Color from, Color to)[] repaint = null, bool provisional = false)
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
            // une image provisoire a un fond clair opaque : on le rend transparent depuis les bords
            if (provisional) ClearBackground(px, w, h);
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
            var art = new Art { Tex = tex, Src = new Rect(minX, h - 1 - maxY, cw, ch), Provisoire = provisional };
            art.Head = HeadOf(sub, cw, ch);
            if (provisional)
            {
                var info = FindInfoBox(sub, cw, ch);
                art.Info = new Rect(art.Src.x + info.x, art.Src.y + info.y, info.width, info.height);
                art.PictureX = art.Info.xMax + 0.08f * cw;
            }
            return art;
        }

        // Le centre de la tête d'un buste : horizontalement, le milieu des pixels dessinés dans la bande à 30-50 % de la hauteur
        // (la tête, sous un chignon ou un chapeau) ; verticalement, à 45 % (RÉGLAGE : MedaillonTete dans Reglages.cs).
        static Vector2 HeadOf(Color32[] sub, int cw, int ch)
        {
            double sum = 0; int n = 0;
            for (int f = 30; f <= 50; f += 2)
            {
                int row = ch - 1 - (int)(f / 100f * ch);
                if (row < 0 || row >= ch) continue;
                int lo = -1, hi = -1;
                for (int x = 0; x < cw; x++)
                    if (sub[row * cw + x].a > 8) { if (lo < 0) lo = x; hi = x; }
                if (lo < 0) continue;
                sum += (lo + hi) / 2.0; n++;
            }
            float hx = (n > 0 ? (float)(sum / n / cw) : 0.5f) + Reglages.MedaillonDecalage;
            return new Vector2(Mathf.Clamp01(hx), Reglages.MedaillonTete);
        }

        // Le visage d'un portrait dans un médaillon rond de diamètre m (parent : le masque), cadré sur la tête.
        public static RawImage FaceIn(Transform mask, Art face, float m)
        {
            float ih = m / Reglages.MedaillonHauteurVue, iw = ih * face.Src.width / face.Src.height;
            return Image(mask, face, m / 2 - face.Head.x * iw, m / 2 - face.Head.y * ih, iw, ih, "Visage");
        }

        static int Dist(Color32 a, Color32 b) => System.Math.Abs(a.r - b.r) + System.Math.Abs(a.g - b.g) + System.Math.Abs(a.b - b.b);

        // Le fond (la couleur des coins, claire) devient transparent, de proche en proche depuis les bords : le contour sombre du
        // ticket arrête le remplissage, l'intérieur du ticket reste tel quel.
        static void ClearBackground(Color32[] px, int w, int h)
        {
            var corners = new[] { px[0], px[w - 1], px[(h - 1) * w], px[h * w - 1] };
            // déjà détourée (coins transparents) : rien à faire
            if (corners.All(c => c.a < 16)) return;
            var bg = new Color32((byte)corners.Average(c => c.r), (byte)corners.Average(c => c.g), (byte)corners.Average(c => c.b), 255);
            if (bg.r + bg.g + bg.b < 3 * 170) return; // fond sombre : on ne touche à rien
            const int tol = 72;
            var seen = new bool[px.Length];
            var todo = new Queue<int>();
            void Seed(int i) { if (!seen[i] && Dist(px[i], bg) < tol) { seen[i] = true; todo.Enqueue(i); } }
            for (int x = 0; x < w; x++) { Seed(x); Seed((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { Seed(y * w); Seed(y * w + w - 1); }
            while (todo.Count > 0)
            {
                int i = todo.Dequeue(), x = i % w, y = i / w;
                px[i] = new Color32(px[i].r, px[i].g, px[i].b, 0);
                if (x > 0) Seed(i - 1);
                if (x < w - 1) Seed(i + 1);
                if (y > 0) Seed(i - w);
                if (y < h - 1) Seed(i + w);
            }
        }

        // La case de gauche d'un ticket provisoire : la plus longue plage de couleur unie sur la ligne du milieu, dans la moitié
        // gauche, puis sa hauteur sur la colonne du milieu de cette plage. Repère : haut à gauche de l'image recadrée.
        static Rect FindInfoBox(Color32[] px, int w, int h)
        {
            var fallback = new Rect(0.06f * w, 0.1f * h, 0.26f * w, 0.8f * h);
            Color32 At(int x, int yTop) => px[(h - 1 - yTop) * w + x];
            int mid = h / 2, bestX = -1, bestLen = 0;
            for (int x = 0; x < w / 2;)
            {
                var c0 = At(x, mid);
                int e = x + 1;
                while (e < w / 2 && At(e, mid).a > 0 && Dist(At(e, mid), c0) < 30) e++;
                if (c0.a > 0 && e - x > bestLen) { bestLen = e - x; bestX = x; }
                x = e;
            }
            if (bestX < 0 || bestLen < 0.12f * w) return fallback;
            int cx = bestX + bestLen / 2;
            var col = At(cx, mid);
            int top = mid, bottom = mid;
            while (top > 0 && Dist(At(cx, top - 1), col) < 30) top--;
            while (bottom < h - 1 && Dist(At(cx, bottom + 1), col) < 30) bottom++;
            if (bottom - top < 0.4f * h) return fallback;
            return new Rect(bestX, top, bestLen, bottom - top + 1);
        }
    }
}
