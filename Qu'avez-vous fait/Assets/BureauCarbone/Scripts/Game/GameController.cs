using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BureauCarbone
{
    // Point d'entrée : charge les données, puis Accueil → une époque (6 journées) → Fin.
    // Se crée tout seul au lancement (voir Bootstrap) : il suffit d'appuyer sur Play.
    public class GameController : MonoBehaviour
    {
        [Tooltip("Données du jeu. Vide : Resources/bureau-carbone-v0.json")]
        public TextAsset dataJson;

        GameView view;
        public GameView View => view;

        void Start()
        {
            var data = Load(out var error);
            if (data == null)
            {
                view = new GameView(this, new GameData { parametres = new Parametres() });
                view.ShowError(error);
                return;
            }
            view = new GameView(this, data);
            view.ShowTitle();
        }

        GameData Load(out string error)
        {
            error = null;
            var asset = dataJson != null ? dataJson : Resources.Load<TextAsset>("bureau-carbone-v0");
            if (asset == null)
            {
                error = "Fichier introuvable : Assets/BureauCarbone/Resources/bureau-carbone-v0.json";
                return null;
            }
            try
            {
                var d = GameDataLoader.Parse(asset.text, out var warnings);
                if (warnings.Count > 0) Debug.LogWarning("[Bureau carbone] Vérifie les données :\n" + string.Join("\n", warnings));
                else Debug.Log("[Bureau carbone] Données chargées : " + d.version + ", " + d.epoques.Count + " époques.");
                return d;
            }
            catch (Exception ex)
            {
                error = "Les données sont illisibles : " + ex.Message;
                return null;
            }
        }

        void Update()
        {
            // la lettre ouverte se replie au premier clic, où qu'il soit (le clic sert aussi à ce qu'il y a dessous)
            var mouse = Mouse.current;
            if (view != null && mouse != null && mouse.leftButton.wasPressedThisFrame) view.PointerPressed();
            var kb = Keyboard.current;
            if (kb == null || view == null) return;
            if (kb.f5Key.wasPressedThisFrame) view.Restart();
            if (kb.escapeKey.wasPressedThisFrame) view.Escape();
            if (kb.f8Key.wasPressedThisFrame) view.CheatEra(kb.shiftKey.isPressed ? -1 : 1); // triche : époque suivante / précédente
        }
    }

    static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (UnityEngine.Object.FindFirstObjectByType<GameController>() != null) return;
            new GameObject("Bureau carbone").AddComponent<GameController>();
        }
    }
}
