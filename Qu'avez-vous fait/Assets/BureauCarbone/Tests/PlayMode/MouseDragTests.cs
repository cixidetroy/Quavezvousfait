using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace BureauCarbone.Tests
{
    // Glisser-déposer avec une vraie souris (simulée par Input System) : les événements passent
    // par l'EventSystem et le module d'entrée, comme quand on joue.
    public class MouseDragTests : InputTestFixture
    {
        Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        IEnumerator Drag(Vector2 from, Vector2 to, string shotName = null)
        {
            Move(mouse.position, from);
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            for (int i = 1; i <= 12; i++)
            {
                Move(mouse.position, Vector2.Lerp(from, to, i / 12f));
                yield return null;
            }
            yield return null;
            if (shotName != null) UiFlowTests.Shot(shotName);
            Release(mouse.leftButton);
            yield return null;
            yield return null;
        }

        IEnumerator Click(Vector2 at)
        {
            Move(mouse.position, at);
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator DragCardTravelerAndBenchWithTheMouse()
        {
            // repart d'un jeu neuf, créé après la mise en place de la souris de test
            foreach (var c in Object.FindObjectsByType<GameController>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var es in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) Object.Destroy(es.gameObject);
            yield return null;
            var ctl = new GameObject("Bureau carbone").AddComponent<GameController>();
            yield return null;
            var v = ctl.View;
            v.Choose("1840", null);
            v.StartGame();
            yield return null;
            var s = v.State;

            // une diligence en main, pour que le test ne dépende pas de la pioche
            var dil = DayFlow.MakeCard(s, "diligence");
            s.Deck.Add(dil);
            s.Hand.Add(dil);
            v.Refresh();
            yield return null;

            // Marie (Anvers) : les cas du lundi sont tirés au hasard, on la fait venir si elle n'est pas là
            var marie = s.Waiting.FirstOrDefault(t => t.Cas.id == "D12");
            if (marie == null)
            {
                var c = s.Era.cas.First(x => x.id == "D12");
                marie = new Traveler { Uid = s.NextUid(), Cas = c, Prime = c.prime, Arrived = s.Day, Delai = c.Echeance(s.Day) };
                s.Waiting.Add(marie);
                v.Refresh();
                yield return null;
            }
            // au guichet, quelqu'un qui ne va pas à Anvers : sinon il monterait tout seul à la pose du ticket
            var other = s.Waiting.First(t => t != marie && t.Ville != "anv");
            WaitingRoom.Call(s, other);
            v.Refresh();
            yield return null;
            var edge = s.Era.Troncon("bru-anv-r");
            var mid = MapView.Along(MapView.EdgePts(s.Era, edge), 0.6f);

            // 1. la carte, de la main vers le tronçon Bruxelles–Anvers
            var cardUi = v.FindByName("Carte Diligence");
            Assert.IsNotNull(cardUi);
            yield return Drag(GameView.ScreenCenter(cardUi), v.MapToScreen(mid), "souris-1-carte");
            Assert.AreEqual(1, s.Routes.Count, "la carte est posée");
            Assert.AreEqual(edge, s.Routes[0].Legs[0].Edge, "sur le tronçon visé");
            Assert.AreEqual(dil.T.type, "road");
            Assert.IsFalse(s.Routes[0].Pax.Contains(other), "le trajet ne passe pas par sa ville : il reste au guichet");

            // 2. Marie, de la salle d'attente vers le trajet
            yield return Drag(GameView.ScreenCenter(v.FindByName(marie.Who)), v.MapToScreen(mid), "souris-2-voyageur");
            Assert.IsTrue(s.Routes[0].Pax.Contains(marie), "Marie est montée");
            Assert.IsFalse(s.Waiting.Contains(marie));

            // 3. l'autre voyageur, au guichet, va sur le banc avec le bouton « Revenez demain » (le X)
            v.Refresh();
            yield return null;
            yield return Click(GameView.ScreenCenter(v.FindByName("Revenez demain")));
            UiFlowTests.Shot("souris-3-banc");
            Assert.IsTrue(other.OnBench, other.Who + " est sur le banc");

            // 4. une carte lâchée hors de la carte ne fait rien
            var tele = DayFlow.MakeCard(s, "cavalier");
            s.Deck.Add(tele); s.Hand.Add(tele);
            v.Refresh();
            yield return null;
            yield return Drag(GameView.ScreenCenter(v.FindByName("Carte Cavalier")), GameView.ScreenCenter(v.FindByName("Caisse")));
            Assert.AreEqual(1, s.Routes.Count);
            Assert.AreEqual(1, s.Routes[0].Legs.Count);
            UiFlowTests.Shot("souris-4-fin");

            // 5. la bulle du guichet est courte ; le « + » déplie l'histoire
            other.OnBench = false;
            WaitingRoom.Call(s, other);
            v.Refresh();
            yield return null;
            var plus = v.FindByName("Bouton + son histoire");
            Assert.IsNotNull(plus, "bulle courte par défaut");
            yield return Click(GameView.ScreenCenter(plus));
            UiFlowTests.Shot("souris-5-histoire");
            Assert.IsNotNull(v.FindByName("Bouton − refermer"), "l'histoire est dépliée");
        }
    }
}
