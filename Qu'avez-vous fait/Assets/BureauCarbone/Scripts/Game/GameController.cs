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
        bool leftWasDown, rightWasDown;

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
            Sons.Musique();   // 30 nov. : la valse, dès l'écran titre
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
            // (on compare l'état du bouton d'une image à l'autre : wasPressedThisFrame peut manquer une pression)
            var mouse = Mouse.current;
            bool left = mouse != null && mouse.leftButton.isPressed, right = mouse != null && mouse.rightButton.isPressed;
            // un clic passe la petite séquence d'un voyageur qui monte (24 nov.)
            if (view != null && left && !leftWasDown) view.SkipFx();
            // clic droit : reposer le ticket soulevé (comme Échap)
            // 28 nov. : sur un véhicule posé, son ticket revient dans la main ; ailleurs, annuler
            if (view != null && right && !rightWasDown) view.RightClick(mouse.position.ReadValue());
            leftWasDown = left; rightWasDown = right;
            // ticket soulevé (deux clics) : l'aimant suit la souris
            view?.Tick();
            var kb = Keyboard.current;
            if (kb == null || view == null) return;
            if (kb.f5Key.wasPressedThisFrame) view.Restart();
            if (kb.escapeKey.wasPressedThisFrame) view.EscapeKey();   // 30 nov. : rien à refermer : le menu pause
            if (kb.mKey.wasPressedThisFrame) Sons.Muet();   // 30 nov. : M coupe et remet le son
            // triche (30 nov., Sophie) : F8 mène au panneau de fin d'époque (un second F8 : l'époque suivante) ; Maj+F8 : l'époque d'avant ;
            // F9 : le monde suivant de l'époque (Maj+F9 : le précédent)
            if (kb.f8Key.wasPressedThisFrame) { if (kb.shiftKey.isPressed) view.CheatEra(-1); else view.CheatToEnd(); }
            if (kb.f9Key.wasPressedThisFrame) view.CheatWorld(kb.shiftKey.isPressed ? -1 : 1);
            if (kb.f7Key.wasPressedThisFrame) view.OpenBilan();   // 30 nov. : le bilan des tests (n'est plus un bouton de l'écran de fin)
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
