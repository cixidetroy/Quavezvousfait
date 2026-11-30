using System.Collections.Generic;
using UnityEngine;

namespace BureauCarbone
{
    // Les sons du jeu (30 nov.), pris dans la banque d'Evan (« Sons - Evan », à la racine du dépôt) et la valse de Sophie.
    // Les fichiers sont dans Resources/Sons, nommés d'après leur rôle ; leur origine est écrite dans
    // Docs/sons-30-nov.md. Les volumes se règlent dans Reglages (bloc « les sons »). La touche M coupe et remet le son.
    public enum Son
    {
        Clic, Survol, Erreur,
        Page, PapierGlisse, VoyageurChoisi,
        TicketPrend, TicketRepose, TicketPose, VehiculeRoule, Retirer,
        Monter, Complet, Tampon, Piece, Crayon,
        Registre, Rideau, Suie, CartesDefausse, GuichetOuvre, Amelioration,
        FinSemaine, FinEpoque,
    }

    public static class Sons
    {
        // le fichier de chaque son (sans extension) ; plusieurs : l'un d'eux au hasard
        static readonly Dictionary<Son, string[]> Fichiers = new Dictionary<Son, string[]>
        {
            { Son.Clic, new[] { "clic" } },
            { Son.Survol, new[] { "survol_1", "survol_2", "survol_3" } },
            { Son.Erreur, new[] { "erreur" } },
            { Son.Page, new[] { "page" } },
            { Son.PapierGlisse, new[] { "papier_glisse" } },
            { Son.VoyageurChoisi, new[] { "voyageur_choisi" } },
            { Son.TicketPrend, new[] { "ticket_prend" } },
            { Son.TicketRepose, new[] { "ticket_repose" } },
            { Son.TicketPose, new[] { "ticket_pose" } },
            { Son.VehiculeRoule, new[] { "vehicule_roule" } },
            { Son.Retirer, new[] { "retirer" } },
            { Son.Monter, new[] { "monter" } },
            { Son.Complet, new[] { "complet" } },
            { Son.Tampon, new[] { "tampon" } },
            { Son.Piece, new[] { "piece" } },
            { Son.Crayon, new[] { "crayon_1", "crayon_2", "crayon_3", "crayon_4", "crayon_5" } },
            { Son.Registre, new[] { "registre" } },
            { Son.Rideau, new[] { "rideau" } },
            { Son.Suie, new[] { "suie" } },
            { Son.CartesDefausse, new[] { "cartes_defausse" } },
            { Son.GuichetOuvre, new[] { "guichet_ouvre" } },
            { Son.Amelioration, new[] { "amelioration" } },
            { Son.FinSemaine, new[] { "fin_semaine" } },
            { Son.FinEpoque, new[] { "fin_epoque" } },
        };

        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<Son, float> dernier = new Dictionary<Son, float>();
        static GameObject host;
        static AudioSource musique, horloge;
        static readonly List<AudioSource> voix = new List<AudioSource>();
        static int frameJoue = -1, frameClic = -1;
        static bool muet;

        // Pas de son pendant les tests en batch.
        static bool Actif => !Application.isBatchMode;

        static void Prepare()
        {
            if (host != null || !Actif) return;
            host = new GameObject("Sons");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<SonsRunner>();
            musique = host.AddComponent<AudioSource>();
            musique.loop = true;
            musique.playOnAwake = false;
            horloge = host.AddComponent<AudioSource>();
            horloge.loop = true;
            horloge.playOnAwake = false;
            for (int i = 0; i < 10; i++)
            {
                var a = host.AddComponent<AudioSource>();
                a.playOnAwake = false;
                voix.Add(a);
            }
        }

        static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Sons/" + name);
            if (c == null) Debug.LogWarning("[Bureau carbone] Son introuvable : Resources/Sons/" + name);
            clips[name] = c;
            return c;
        }

        static float Volume(Son s)
        {
            switch (s)
            {
                case Son.Clic: return Reglages.SonClic;
                case Son.Survol: return Reglages.SonSurvol;
                case Son.Erreur: return Reglages.SonErreur;
                case Son.Tampon: return Reglages.SonTampon;
                case Son.Piece: return Reglages.SonPiece;
                case Son.Crayon: return Reglages.SonCrayon;
                case Son.Rideau: return Reglages.SonRideau;
                case Son.FinSemaine: case Son.FinEpoque: return Reglages.SonJingle;
                default: return Reglages.SonBruitage;
            }
        }

        // Un son, tout de suite ou après « delai » secondes. Un même son n'est pas rejoué à moins de SonEcartMin s
        // (sauf s'il est retardé : les tampons et les pièces en série).
        public static void Jouer(Son s, float delai = 0f, float volume = 1f)
        {
            if (!Actif) return;
            Prepare();
            float now = Time.unscaledTime;
            if (delai <= 0 && dernier.TryGetValue(s, out var t) && now - t < Reglages.SonEcartMin) { frameJoue = Time.frameCount; return; }
            dernier[s] = now + Mathf.Max(0, delai);
            var names = Fichiers[s];
            var clip = Clip(names[Random.Range(0, names.Length)]);
            frameJoue = Time.frameCount;
            if (clip == null) return;
            var a = Libre();
            a.clip = clip;
            a.volume = Reglages.SonGeneral * Volume(s) * volume;
            a.pitch = s == Son.Tampon || s == Son.Piece || s == Son.Crayon ? Random.Range(0.94f, 1.06f) : 1f;
            a.mute = muet;
            if (delai > 0) a.PlayDelayed(delai); else a.Play();
        }

        static AudioSource Libre()
        {
            foreach (var a in voix) if (!a.isPlaying) return a;
            var oldest = voix[0];
            voix.RemoveAt(0);
            voix.Add(oldest);
            oldest.Stop();
            return oldest;
        }

        // Le petit clic d'un bouton : seulement si aucun autre son n'est joué pour la même action (vérifié en fin d'image).
        public static void Clic() { if (Actif) { Prepare(); frameClic = Time.frameCount; } }

        internal static void FinImage()
        {
            if (frameClic == Time.frameCount && frameJoue != Time.frameCount) Jouer(Son.Clic);
            frameClic = -1;
        }

        // La musique de fond, en boucle : la valse dès l'écran titre et en 1840 ; 30 nov. (Sophie) : en 1960,
        // « A Conversation with Saul » (musique_1960, copie de Assets/musiques). Elle change avec l'époque de la partie.
        public static void Musique(string epoque = null)
        {
            if (!Actif) return;
            Prepare();
            // 30 nov. (Sophie) : 1960 « Parisian » (Kevin MacLeod), 2020 « A cup of tea »
            string nom = epoque == "1960" && Clip("musique_1960") != null ? "musique_1960" : epoque == "2020" && Clip("musique_2020") != null ? "musique_2020" : "musique_valse";
            if (musique.isPlaying && musique.clip != null && musique.clip == Clip(nom)) return;
            musique.Stop();
            musique.clip = Clip(nom);
            if (musique.clip == null) return;
            musique.volume = Reglages.SonGeneral * Reglages.SonMusique;
            musique.mute = muet;
            musique.Play();
        }

        // Le tic-tac de l'horloge pendant que les véhicules avancent, la nuit.
        public static void Horloge(bool on)
        {
            if (!Actif) return;
            Prepare();
            if (on)
            {
                if (horloge.isPlaying) return;
                horloge.clip = Clip("horloge");
                if (horloge.clip == null) return;
                horloge.volume = Reglages.SonGeneral * Reglages.SonHorloge;
                horloge.mute = muet;
                horloge.Play();
            }
            else horloge.Stop();
        }

        public static void Muet()
        {
            if (!Actif) return;
            Prepare();
            muet = !muet;
            musique.mute = muet; horloge.mute = muet;
            foreach (var a in voix) a.mute = muet;
        }

        // Un résultat de règle : le son seulement s'il a réussi.
        public static Result SiOk(Result r, Son s)
        {
            if (r != null && r.Ok) Jouer(s);
            return r;
        }
    }

    public class SonsRunner : MonoBehaviour
    {
        void LateUpdate() => Sons.FinImage();
    }
}
