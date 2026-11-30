using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace BureauCarbone.Tests
{
    // L'accueil de Melissa (consigne du 23 nov.) : le tampon ouvre les crédits, la tasse ne fait rien,
    // « Ouvrir le guichet » lance 1840 avec le deck « Le bureau ». Avec une vraie souris simulée.
    public class TitleScreenTests : InputTestFixture
    {
        Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        IEnumerator Click(Vector2 at)
        {
            // la souris simulée perd parfois un déplacement : on recommence jusqu'à ce qu'elle soit au bon endroit
            for (int i = 0; i < 10; i++)
            {
                currentTime += 1; // la nuit dure en temps réel : les événements de la souris simulée doivent rester récents
                Move(mouse.position, at);
                yield return null;
                yield return null;
                if ((mouse.position.ReadValue() - at).sqrMagnitude < 1) break;
            }
            Assert.Less((mouse.position.ReadValue() - at).sqrMagnitude, 1f, "la souris simulée est au bon endroit");
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
            yield return null;
        }

        // Point de la maquette 1920 x 1080 (depuis le haut à gauche) -> point de l'écran.
        static Vector2 Ref(RectTransform root, float x, float y)
        {
            var r = root.rect;
            return RectTransformUtility.WorldToScreenPoint(null, root.TransformPoint(new Vector3(r.xMin + x, r.yMax - y, 0)));
        }

        [UnityTest]
        public IEnumerator TitleScreenOpensCreditsAndStartsThe1840Game()
        {
            foreach (var c in Object.FindObjectsByType<GameController>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) Object.Destroy(es.gameObject);
            yield return null;
            var ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            yield return null;
            var v = ctl.View;
            var root = v.FindByName("Accueil 1920x1080");
            Assert.IsNotNull(root, "l'accueil s'affiche au lancement");
            Assert.IsNull(v.FindByName("Bouton Jouer"), "plus de bouton « Jouer »");
            Move(mouse.position, new Vector2(2, 2));
            yield return null;
            UiFlowTests.Shot("accueil-1");
            yield return null;
            UiFlowTests.Shot("accueil-c1", 1920, 1080);   // 29 nov. : à comparer avec la maquette C1
            Assert.IsNotNull(v.FindByName("Pancarte Ouvrir le guichet"), "29 nov. : la pancarte (C1)");
            Assert.IsNotNull(v.FindByName("Tampon Quitter"), "le tampon « QUITTER » (pas en WebGL)");
            yield return null; // la capture change le canevas jusqu'à l'image suivante

            // la tasse (hors du tampon) : rien
            yield return Click(Ref(root, 1775, 936));   // 29 nov. : la tasse de l'accueil illustré (C1)
            Assert.IsNull(v.FindByName("Fenêtre des crédits"));
            Assert.IsNull(v.State, "la tasse ne lance rien à l'accueil");

            // le tampon : les crédits, puis « Fermer »
            yield return Click(Ref(root, 1411, 755));   // le tampon « CRÉDITS »
            // 30 nov. (soir) : la même feuille qu'à la fin du jeu, avec le texte de Sophie ; un clic à côté la referme
            var sheet = v.FindByName("Feuille des crédits");
            Assert.IsNotNull(sheet, "le tampon ouvre les crédits");
            Assert.IsTrue(sheet.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains("Gabriel Sousa")), "les crédits de Sophie");
            UiFlowTests.Shot("accueil-2-credits");
            yield return null; // la capture change le canevas jusqu'à l'image suivante
            yield return Click(Ref(root, 60, 60));
            Assert.IsNull(v.FindByName("Feuille des crédits"), "un clic à côté referme les crédits");

            // survol de la pancarte : elle monte et se redresse ; clic : la partie de 1840
            Move(mouse.position, Ref(root, 1540, 609));
            yield return null;
            yield return null;
            UiFlowTests.Shot("accueil-3-survol");
            yield return null; // la capture change le canevas jusqu'à l'image suivante
            yield return Click(Ref(root, 1540, 609));
            // 29 nov. : le rideau de fer tombe d'abord sur l'accueil (environ 1 s), puis la partie commence
            for (float t0 = Time.unscaledTime; v.State == null && Time.unscaledTime - t0 < 4f;) yield return null;
            yield return null;   // l'accueil est détruit à la fin de l'image
            Assert.IsNotNull(v.State, "« Ouvrir le guichet » lance la partie");
            Assert.AreEqual("1840", v.State.Era.id);
            Assert.AreEqual("Le bureau", v.State.DeckName);
            Assert.IsNull(v.FindByName("Accueil 1920x1080"), "l'accueil a disparu");

            // le soir (24 nov.) : un billet parmi 3 ; un clic le choisit, « Passer » devient « Valider »
            var s = v.State;
            UiFlowTests.SkipMonday(v);   // 28 nov. (soir) : la partie commence par le lundi des achats
            if (v.ComposingHand) { DayFlow.FillHand(s); v.OpenCounterButton(); }   // main choisie (28 nov.) : ouvrir le guichet d'abord
            v.EndDay();
            // la nuit sur la carte, puis la page du choix (le carnet s'ouvre la première fois qu'un trajet arrive)
            bool bilanShot = false;
            for (int g = 0; !v.ChoiceShown && g < 20000; g++)
            {
                if (v.NightBilanOpen && !bilanShot) { bilanShot = true; for (int i = 0; i < 3; i++) yield return null; UiFlowTests.Shot("nuit-bilan"); }
                if (v.ModalOpen) v.Escape();
                yield return null;
            }
            while (v.Fading) yield return null; // le fondu bloque les clics
            yield return null;
            yield return null;
            Assert.AreEqual(3, s.EveningPicks.Count);
            Assert.IsNotNull(v.FindByName("Choix du soir"), "l'écran du choix du soir s'ouvre");
            Assert.IsNotNull(v.FindByName("Bouton Passer"));
            Assert.IsNull(v.FindByName("Bouton Valider"), "caché tant que rien n'est choisi");
            UiFlowTests.Shot("soir-1-choix");
            yield return null; // la capture change le canevas jusqu'à l'image suivante
            yield return null;
            yield return null;
            var first = s.EveningPicks[0];
            int deck = s.Deck.Count;
            yield return Click(GameView.ScreenCenter(v.FindByName("Billet du soir 1")));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsNotNull(v.FindByName("Bouton Valider"), "un billet choisi : « Valider »");
            Assert.IsNull(v.FindByName("Bouton Passer"));
            UiFlowTests.Shot("soir-2-choisi");
            yield return null; // la capture change le canevas jusqu'à l'image suivante
            yield return null;
            yield return null;
            yield return Click(GameView.ScreenCenter(v.FindByName("Bouton Valider")));
            Assert.AreEqual(deck + 1, s.Deck.Count, "le billet rejoint le deck");
            Assert.IsTrue(s.Deck.Contains(first));
            Assert.AreEqual(0, s.EveningPicks.Count);
            Assert.IsNull(v.FindByName("Choix du soir"), "puis le récit de la soirée");
        }
    }
}
