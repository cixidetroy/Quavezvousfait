using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BureauCarbone
{
    // Machine à états : Prologue → (Carte d'époque → Bureau → Fermeture → Rapport) × 3 → Fin.
    // Se crée tout seul au lancement (voir Bootstrap). Pour régler le rythme dans l'Inspector,
    // ajoute ce composant à un GameObject de la scène : il sera utilisé à la place.
    public class GameController : MonoBehaviour
    {
        [Tooltip("Export JSON de l'arbre des dossiers. Vide : Resources/bureau-carbone-arbre.json")]
        public TextAsset treeJson;

        [Header("Horloge (minutes de jeu par seconde réelle, de 8 h à 18 h)")]
        public float speed = 4f;
        public float speed2020 = 3f;

        [Header("2020 : le client qui choisit à ta place")]
        public float answerMinutes = 100f;
        public float relanceMinutes = 25f;

        [Header("Patron")]
        [Tooltip("Secondes réelles avant que le patron souffle derrière toi (1840, 1960)")]
        public float patronWaitSeconds = 14f;

        [Tooltip("0 = aléatoire")]
        public int seed;

        enum Phase { Intro, EraCard, Desk, Closing, Report, Final, Error }

        const float DayMinutes = 600f; // 8 h → 18 h

        Phase phase;
        TreeData data;
        GameSession s;
        GameView view;
        readonly DeskModel desk = new DeskModel();
        float clock, curOpenedAt, curAt;
        string relanceId;
        bool flash1, flash2, showGauges;
        int gen;

        void Start()
        {
            view = new GameView(this);
            data = LoadTree(out string error);
            if (data == null)
            {
                phase = Phase.Error;
                view.ShowError(error);
                return;
            }
            Boot();
        }

        TreeData LoadTree(out string error)
        {
            error = null;
            var asset = treeJson != null ? treeJson : Resources.Load<TextAsset>("bureau-carbone-arbre");
            if (asset == null)
            {
                error = "Fichier introuvable : place l'export de l'arbre dans Assets/BureauCarbone/Resources/bureau-carbone-arbre.json";
                return null;
            }
            TreeData d;
            try { d = JsonUtility.FromJson<TreeData>(asset.text); }
            catch (Exception ex)
            {
                error = "Le JSON de l'arbre est illisible : " + ex.Message;
                return null;
            }
            if (d == null || d.dossiers == null || d.dossiers.Count == 0)
            {
                error = "Le JSON de l'arbre ne contient aucun dossier.";
                return null;
            }
            Validate(d);
            return d;
        }

        // Prévient dans la Console quand l'arbre contient une erreur probable.
        static void Validate(TreeData d)
        {
            var sb = new StringBuilder();
            foreach (var x in d.dossiers)
            {
                if (Array.IndexOf(Eras.Order, x.era) < 0) sb.AppendLine($"Dossier {x.id} : époque inconnue « {x.era} »");
                if (x.options == null || x.options.Count == 0) sb.AppendLine($"Dossier {x.id} : aucune option");
                foreach (var bad in ConditionParser.InvalidAtoms(x.cond)) sb.AppendLine($"Dossier {x.id} : condition mal écrite « {bad} »");
            }
            foreach (var f in d.fins)
                foreach (var bad in ConditionParser.InvalidAtoms(f.cond)) sb.AppendLine($"Fin {f.id} : condition mal écrite « {bad} »");
            if (sb.Length > 0) Debug.LogWarning("[Bureau carbone] Vérifie l'arbre :\n" + sb);
            else Debug.Log($"[Bureau carbone] Arbre chargé : {d.dossiers.Count} dossiers, {d.fins.Count} fins.");
        }

        // ---------------------------------------------------------------- déroulé

        public void Boot()
        {
            if (data == null) return;
            ClearTimers();
            s = new GameSession(data, seed);
            phase = Phase.Intro;
            view.ShowIntro();
        }

        public void Begin()
        {
            if (phase == Phase.Intro) StartEra(0);
        }

        void StartEra(int index)
        {
            ClearTimers();
            s.StartEra(index);
            clock = 0;
            desk.Cur = null;
            desk.Busy = false;
            desk.Closing = false;
            desk.Bubble = "";
            desk.Flash = null;
            desk.ClearStamp();
            flash1 = flash2 = false;
            relanceId = null;
            phase = Phase.EraCard;
            view.ShowEraCard(s);
        }

        public void OpenDesk()
        {
            if (phase != Phase.EraCard) return;
            phase = Phase.Desk;
            desk.Bubble = s.Info.PatronMorning;
            view.BuildDesk(s, desk);
            Later(5f, () => { desk.Bubble = ""; view.SetBubble(""); });
            Later(1.4f, Arrive);
        }

        void Arrive()
        {
            if (phase != Phase.Desk) return;
            var d = s.NextDossier();
            if (d == null) { CloseDesk(); return; }
            desk.Cur = d;
            desk.ClearStamp();
            curOpenedAt = Time.time;
            curAt = clock;
            view.RefreshDesk(s, desk);
        }

        public void Choose(int optionIndex) => Choose(optionIndex, false);

        void Choose(int optionIndex, bool auto)
        {
            if (desk.Cur == null || desk.Busy || phase != Phase.Desk) return;
            var d = desk.Cur;
            desk.Busy = true;

            void Finish()
            {
                s.Choose(d, optionIndex, auto, s.Info.Live ? clock / 60f : s.MapT);
                desk.StampLabel = d.options[optionIndex].label;
                desk.StampGhost = false;
                desk.StampAuto = auto;
                view.RefreshDesk(s, desk);
                if (s.Era == "1960") AnimateMap(s.MapT, s.MapT + 3f, 0.9f, null); // la carte avance de quelques jours
                Later(auto ? 1.8f : 1.1f, () =>
                {
                    desk.Busy = false;
                    desk.Cur = null;
                    desk.ClearStamp();
                    view.RefreshDesk(s, desk);
                    Later(0.9f, Arrive);
                });
            }

            // Palier 2 et plus : le tampon colle (petit délai, impression fantôme).
            if (s.Palier >= 2 && !auto)
            {
                desk.StampLabel = "…";
                desk.StampGhost = true;
                view.RefreshDesk(s, desk);
                Later(0.75f, Finish);
            }
            else Finish();
        }

        public void Defer()
        {
            if (desk.Cur == null || desk.Busy || phase != Phase.Desk || !s.Info.CanDefer) return;
            s.Defer(desk.Cur);
            desk.Cur = null;
            view.RefreshDesk(s, desk);
            Later(0.6f, Arrive);
        }

        void CloseDesk()
        {
            if (phase != Phase.Desk) return;
            bool live = s.Info.Live;
            if (desk.Cur != null && (desk.StampLabel == null || desk.StampGhost))
            {
                if (live) s.Choose(desk.Cur, GameSession.WorstOption(desk.Cur), true, clock / 60f); // ne rien faire coûte aussi
                else s.MarkLost(desk.Cur);
            }
            s.LoseDeferred();
            ClearTimers();
            desk.Cur = null;
            desk.Busy = false;
            desk.Closing = true;
            desk.Bubble = "";
            desk.ClearStamp();
            phase = Phase.Closing;
            view.RefreshDesk(s, desk);
            float end = Mathf.Max(live ? 10f : 30f, s.LastArrival);
            float duration = live ? 3.2f : s.Era == "1840" ? 4.2f : 2.6f;
            AnimateMap(s.MapT, end, duration, () =>
            {
                s.TakeSnapshot(); // le monde tel que tu le laisses
                phase = Phase.Report;
                view.ShowReport(s);
            });
        }

        public void NextEra()
        {
            if (phase != Phase.Report) return;
            if (s.HasNextEra) StartEra(s.EraIndex + 1);
            else
            {
                phase = Phase.Final;
                view.ShowFinal(s, s.PickFin());
            }
        }

        // ---------------------------------------------------------------- temps

        void Update()
        {
            HandleDebugKeys();
            if (s == null) return;
            view.UpdateCursor(phase == Phase.Desk && s.Palier >= 3);
            if (phase != Phase.Desk) return;

            bool live = s.Info.Live;
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            float sp = live ? speed2020 : speed;
            if (s.Palier >= 3 && Mathf.Sin(Time.time / 1.7f) > 0.82f) sp *= 4f; // l'horloge s'emballe
            clock = Mathf.Min(DayMinutes, clock + dt * sp);

            if (live)
            {
                s.MapT = clock / 60f;
                UpdateFlashes();
                UpdateDeadline();
            }
            else if (desk.Cur != null && desk.StampLabel == null && Time.time - curOpenedAt > patronWaitSeconds && desk.Bubble != s.Info.PatronWait)
            {
                desk.Bubble = s.Info.PatronWait;
                view.SetBubble(desk.Bubble);
            }

            view.UpdateClock(clock);
            if (live && desk.Cur != null && desk.StampLabel == null)
            {
                float left = Mathf.Max(0, Mathf.Round(answerMinutes - (clock - curAt)));
                view.UpdateTimer("Réponse attendue dans " + left + " min", left <= relanceMinutes);
            }
            else view.UpdateTimer("", false);
            if (live) view.RefreshMap(s, desk);
            if (showGauges) view.SetGauges(true, s);

            if (clock >= DayMinutes) CloseDesk();
        }

        // Imprévus de 2020 : ils allongent les voyages en cours.
        void UpdateFlashes()
        {
            if (!flash1 && clock >= 210)
            {
                flash1 = true;
                desk.Flash = new FlashInfo { Title = "FLASH INFO !", Text = "Grève surprise des trains en France : +2 h sur les trajets en train." };
                foreach (var t in s.Trips) if (t.Type == TransportType.Rail && !t.Arrived) t.Duration += 2f;
                Later(9f, () => desk.Flash = null);
            }
            if (!flash2 && clock >= 390)
            {
                flash2 = true;
                desk.Flash = new FlashInfo { Title = "ALERTE TEMPÊTE !", Text = "Vents violents sur la Manche : +1 h 30 sur les vols." };
                foreach (var t in s.Trips) if (t.Type == TransportType.Air && !t.Arrived) t.Duration += 1.5f;
                Later(9f, () => desk.Flash = null);
            }
        }

        // 2020 : relance du client, puis il choisit lui-même l'option la plus polluante.
        void UpdateDeadline()
        {
            if (desk.Cur == null || desk.StampLabel != null || desk.Busy) return;
            float left = answerMinutes - (clock - curAt);
            if (left <= relanceMinutes && relanceId != desk.Cur.id)
            {
                relanceId = desk.Cur.id;
                desk.Bubble = s.Info.PatronWait;
                view.SetBubble(desk.Bubble);
            }
            if (left <= 0)
            {
                relanceId = null;
                desk.Bubble = "";
                view.SetBubble("");
                Choose(GameSession.WorstOption(desk.Cur), true);
            }
        }

        void AnimateMap(float from, float to, float seconds, Action done)
        {
            StartCoroutine(AnimateMapCo(gen, from, to, seconds, done));
        }

        IEnumerator AnimateMapCo(int g, float from, float to, float seconds, Action done)
        {
            float t0 = Time.time;
            while (true)
            {
                if (g != gen) yield break;
                float k = Mathf.Clamp01((Time.time - t0) / Mathf.Max(0.01f, seconds));
                s.MapT = Mathf.Lerp(from, to, k);
                view.RefreshMap(s, desk);
                if (k >= 1f) break;
                yield return null;
            }
            done?.Invoke();
        }

        void Later(float seconds, Action action) => StartCoroutine(LaterCo(gen, seconds, action));

        IEnumerator LaterCo(int g, float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            if (g == gen) action();
        }

        void ClearTimers()
        {
            gen++;
            StopAllCoroutines();
        }

        // ---------------------------------------------------------------- outils de test

        void HandleDebugKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame)
            {
                showGauges = !showGauges;
                view.SetGauges(showGauges, s);
            }
            if (kb.f2Key.wasPressedThisFrame && phase == Phase.Desk) CloseDesk();
            if (kb.f5Key.wasPressedThisFrame) Boot();
        }

        void OnDisable()
        {
            Cursor.visible = true;
        }
    }

    static class Bootstrap
    {
        // Lance le jeu dans n'importe quelle scène : il suffit d'appuyer sur Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (UnityEngine.Object.FindFirstObjectByType<GameController>() != null) return;
            new GameObject("Bureau carbone").AddComponent<GameController>();
        }
    }
}
