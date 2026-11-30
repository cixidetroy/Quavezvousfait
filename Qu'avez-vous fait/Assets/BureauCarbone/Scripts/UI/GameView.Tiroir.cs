using System.Collections.Generic;
using UnityEngine;

namespace BureauCarbone
{
    // 30 nov. (Gabriel, d'après la piste 3 de Sophie, « la remise des véhicules ») : le tiroir des billets.
    // En 1840 illustré, les tickets se rangent contre le bord droit de l'écran : on n'en voit plus qu'une lisière, qui respire
    // doucement. Quand la souris s'approche, ils se penchent vers elle ; quand elle arrive sur la colonne, ils sortent l'un
    // après l'autre (de haut en bas), sur un ressort qui dépasse un peu et revient, en penchant selon leur vitesse.
    // La souris partie, ils rentrent (de bas en haut) après un petit temps. Le tiroir reste ouvert tant qu'un ticket est tenu,
    // soulevé ou armé, et le matin pendant qu'on compose sa main.
    // Chaque ticket est posé dans son « rail », un calque de la taille de l'écran : c'est le rail qui glisse et penche, le
    // ticket garde son survol (Hover) à lui. (Reglages.Tiroir : false pour revenir à la colonne toujours ouverte.)
    // 30 nov. (soir, disposition « la cour », Reglages.Cour) : le tiroir reste au bord droit et s'ouvre par-dessus la cour ; le
    // code sait aussi le mettre au bord gauche (HandLeft), si la colonne IlHand y passe un jour.
    public partial class GameView
    {
        // le ressort de chaque rail, par rang dans la main (gardé d'un rendu à l'autre : un nouveau rendu ne remet rien à zéro)
        class Rail { public float x, v, goal, phase; }
        readonly List<Rail> rails = new List<Rail>();
        readonly List<RectTransform> railRts = new List<RectTransform>();
        bool tiroirOuvert;            // ce que le tiroir veut (ouvert ou rangé)
        float tiroirDepuis = -10;     // quand il a changé d'avis (les rails suivent l'un après l'autre)
        float tiroirQuitte = -10;     // quand la souris a quitté la colonne
        float tiroirPenche;           // 0 à 1 : la souris approche, les tickets se penchent vers elle
        float tiroirBas = SH;         // le bas du dernier ticket de la main (pixels de la scène, depuis le haut)
        bool? tiroirForce;           // pour les captures des tests : ouvert ou rangé, quoi que fasse la souris

        bool TiroirActif => Ill && Reglages.Tiroir && hand != null && s != null && s.Phase != Phase.End;

        // Pour les tests (captures) : forcer le tiroir ouvert (true), rangé (false), ou rendre la main à la souris (null).
        public void ForceTiroir(bool? ouvert) { tiroirForce = ouvert; }
        public bool TiroirOuvert => tiroirOuvert;

        // De combien un rail rangé glisse vers son bord : il ne reste que Reglages.TiroirLisiere pixels de ticket à l'écran.
        // (30 nov., disposition « la cour » : le tiroir est au bord gauche, il glisse vers la gauche, d'où le signe)
        float TiroirRange => HandLeft ? -(IlHand.xMax - Reglages.TiroirLisiere) : SW - IlHand.x - Reglages.TiroirLisiere;

        // Appelé à la fin de chaque rendu de la main : chaque enfant de la main passe dans son rail.
        void TiroirRails()
        {
            railRts.Clear();
            if (!TiroirActif) return;
            var kids = new List<RectTransform>();
            // 30 nov. (soir, Gabriel : « chaque billet choisi rejoue l'arrivée de tous les tickets ») : les rails du rendu d'avant
            // sont encore là (Destroy attend la fin de l'image) ; on les saute, sinon les tickets prenaient les rangs suivants,
            // tout neufs, et ressortaient tous du bord
            foreach (Transform t in hand) if (!t.name.StartsWith("Rail ")) kids.Add((RectTransform)t);
            for (int i = 0; i < kids.Count; i++)
            {
                var kid = kids[i];
                var rail = UIKit.Stretch(UIKit.Node("Rail " + (i + 1), hand));
                // le rail penche autour du centre de son ticket
                Vector2 c = rail.InverseTransformPoint(kid.TransformPoint(kid.rect.center));
                var r = rail.rect;
                if (r.width > 0 && r.height > 0) rail.pivot = new Vector2((c.x - r.xMin) / r.width, (c.y - r.yMin) / r.height);
                rail.anchoredPosition = Vector2.zero;
                kid.SetParent(rail, false);
                // le bas du dernier ticket (en pixels de la scène, depuis le haut) : rangé, le tiroir ne s'ouvre qu'au-dessus
                var corners = new Vector3[4];
                kid.GetWorldCorners(corners);
                float bas = hand.rect.yMax - hand.InverseTransformPoint(corners[0]).y;
                if (i == 0 || bas > tiroirBas) tiroirBas = bas;
                // au survol, c'est le rail qui passe devant les autres (le ticket seul ne sortirait pas de son rail)
                var hv = kid.GetComponent<Hover>();
                if (hv != null) hv.front = rail;
                while (rails.Count <= i) rails.Add(new Rail { x = TiroirRange, goal = TiroirRange, phase = rails.Count * 1.7f });
                railRts.Add(rail);
            }
            TiroirPose();
        }

        // Le tiroir doit-il être ouvert ? (et la souris, à quelle distance ?)
        bool TiroirVeut(out float penche)
        {
            penche = 0;
            if (tiroirForce.HasValue) return tiroirForce.Value;
            // ce qui le garde ouvert, souris ou pas
            if (Choosing || selCard != null || ghost != null || hold.Card != null || armed != null) return true;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hand, m.position.ReadValue(), null, out var local)) return false;
            var r = hand.rect;
            float mx = local.x - r.xMin, my = r.yMax - local.y;   // en pixels de la scène, depuis le coin en haut à gauche
            // rangé : seulement à la hauteur des tickets ; ouvert : toute la colonne, avec un peu de marge
            // 30 nov. (soir, Gabriel : « plus facile à refermer ») : ouvert aussi, seulement à la hauteur des tickets (+ TiroirGarde)
            bool dansLaHauteur = tiroirOuvert ? my > IlHand.y - Reglages.TiroirGarde && my < Mathf.Min(IlHand.yMax, tiroirBas) + Reglages.TiroirGarde : my > IlHand.y && my < Mathf.Min(IlHand.yMax, tiroirBas);
            if (!dansLaHauteur) return false;
            // déjà ouvert : on le garde un peu plus loin (sinon il hésite au bord)
            // 30 nov. (soir, Gabriel : « trop sensible ») : rangé, il faut être sur la lisière visible des tickets ; ouvert, il reste
            // ouvert tant que la souris est sur la colonne (ou à Reglages.TiroirGarde pixels)
            float bord = tiroirOuvert
                ? (HandLeft ? IlHand.xMax + Reglages.TiroirGarde : IlHand.x - Reglages.TiroirGarde)
                : (HandLeft ? Reglages.TiroirLisiere : SW - Reglages.TiroirLisiere);
            // la distance de la souris à ce bord (0 ou moins : dessus), du côté du tiroir
            float loin = HandLeft ? mx - bord : bord - mx;
            if (loin <= 0) return true;
            // en approche : les tickets se penchent vers la souris
            penche = Mathf.Clamp01(1 - loin / Reglages.TiroirApproche);
            penche *= penche;
            return false;
        }

        // À chaque image : le tiroir décide, puis chaque rail suit son ressort.
        void TickTiroir()
        {
            if (!TiroirActif || railRts.Count == 0) return;
            float now = Time.unscaledTime;
            bool veut = TiroirVeut(out float penche);
            if (veut) tiroirQuitte = now;
            // la souris partie : il attend un peu avant de rentrer (un aller-retour rapide ne le fait pas claquer)
            bool ouvert = veut || (tiroirOuvert && now - tiroirQuitte < Reglages.TiroirAttente && !tiroirForce.HasValue);
            if (ouvert != tiroirOuvert)
            {
                tiroirOuvert = ouvert;
                tiroirDepuis = now;
                if (ouvert && !Instant) Sons.Jouer(Son.PapierGlisse);
            }
            tiroirPenche = Mathf.MoveTowards(tiroirPenche, ouvert ? 0 : penche, Time.unscaledDeltaTime * 4f);
            int n = railRts.Count;
            float range = TiroirRange;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 30f);
            for (int i = 0; i < n; i++)
            {
                var rl = rails[i];
                // de haut en bas à l'ouverture, de bas en haut au rangement
                int rang = ouvert ? i : n - 1 - i;
                if (Instant || now - tiroirDepuis >= rang * Reglages.TiroirDecalage)
                    rl.goal = ouvert ? 0 : range * (1 - Reglages.TiroirPenche * tiroirPenche);
                if (Instant) { rl.x = rl.goal; rl.v = 0; continue; }
                // le ressort : il dépasse un peu sa place, revient, se pose
                float a = Reglages.TiroirRaideur * (rl.goal - rl.x) - Reglages.TiroirAmorti * rl.v;
                rl.v += a * dt;
                rl.x += rl.v * dt;
            }
            TiroirPose();
        }

        // ---- 30 nov. (soir, Gabriel) : le casier du matin, à gauche, se range comme les tickets (TiroirPanneau, plus bas),
        // pour voir la carte pendant qu'on choisit ses billets. Son état survit aux rendus (le casier est redessiné à chaque choix).
        readonly TiroirPanneau.Etat casierEtat = new TiroirPanneau.Etat();
        bool? casierForce;   // pour les captures des tests

        public void ForceCasier(bool? ouvert) { casierForce = ouvert; }
        public bool CasierOuvert => casierEtat.ouvert;

        void CasierTiroir(RectTransform root, Rect r)
        {
            if (!Reglages.CasierTiroir) return;
            var t = root.gameObject.AddComponent<TiroirPanneau>();
            t.Init(casierEtat, room, r, () => casierForce, () => Instant);
        }

        // Place et penche chaque rail d'après son ressort (et la respiration des tickets rangés).
        void TiroirPose()
        {
            float now = Time.unscaledTime, range = TiroirRange;
            for (int i = 0; i < railRts.Count; i++)
            {
                var rt = railRts[i];
                if (rt == null) continue;
                var rl = rails[i];
                // rangé (ou presque), le ticket respire : il avance et recule d'un souffle, et se balance un peu
                float repos = Mathf.Abs(range) < 1 ? 0 : Mathf.Clamp01(rl.x / range);
                float souffle = Instant ? 0 : Mathf.Sin(now * 1.6f + rl.phase) * Reglages.TiroirSouffle * repos * Mathf.Sign(range);
                float balance = Instant ? 0 : Mathf.Sin(now * 1.1f + rl.phase * 0.7f) * 1.2f * repos;
                // en mouvement, il penche selon sa vitesse : le haut traîne derrière
                float vitesse = Mathf.Clamp(rl.v * Reglages.TiroirInclinaison, -Reglages.TiroirInclinaisonMax, Reglages.TiroirInclinaisonMax);
                rt.anchoredPosition = new Vector2(rl.x - souffle, 0);
                rt.localEulerAngles = new Vector3(0, 0, vitesse + balance);
            }
        }
    }

    // 30 nov. (soir, Gabriel) : un panneau entier rangé contre le bord GAUCHE de l'écran, comme le tiroir des billets : il n'en
    // reste qu'une lisière qui respire ; la souris SUR la lisière le fait sortir, sur un ressort, en penchant selon sa vitesse ;
    // la souris partie du panneau (Reglages.CasierGarde), il rentre aussitôt (Reglages.CasierAttente).
    // Sert au casier du matin. L'état (Etat) est gardé par GameView : le panneau est redessiné à chaque billet choisi.
    public class TiroirPanneau : MonoBehaviour
    {
        // epingle (30 nov., Sophie : « le laisser ouvert quand on clique dessus ») : un clic sur le panneau le garde sorti ; un clic ailleurs le libère
        public class Etat { public float x = float.NaN, v; public bool ouvert, epingle; public float quitte = -10; }

        Etat etat;
        RectTransform zone;           // un calque de la taille de la scène (pour lire la souris en pixels de la scène)
        Rect place;                   // la place du panneau ouvert, en pixels de la scène depuis le haut à gauche
        System.Func<bool?> force;
        System.Func<bool> instant;
        Vector2 basePos;
        float phase;

        float Range => -(place.xMax - Reglages.TiroirLisiere);

        public void Init(Etat e, RectTransform zone, Rect place, System.Func<bool?> force, System.Func<bool> instant)
        {
            etat = e; this.zone = zone; this.place = place; this.force = force; this.instant = instant;
            var rt = (RectTransform)transform;
            // il penche autour de son centre (pas de son coin en haut à gauche)
            var size = rt.sizeDelta;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2(size.x / 2, -size.y / 2);
            basePos = rt.anchoredPosition;
            phase = Random.value * 6f;
            if (float.IsNaN(etat.x)) { etat.x = Range; etat.v = 0; }
            Lueur(size);
            Pose();
        }

        // 30 nov. (soir, Gabriel : « qu'il brille un peu, pour montrer quoi faire ») : un halo doré qui palpite autour du panneau
        // tant qu'il est rangé ; il s'éteint quand le panneau sort. (Reglages.CasierLueur : 0, pas de halo.)
        CanvasGroup lueur;
        void Lueur(Vector2 size)
        {
            if (Reglages.CasierLueur <= 0) return;
            const float m = 16;
            var node = UIKit.Stretch(UIKit.Node("Lueur", transform), -m, -m, -m, -m);
            node.SetAsFirstSibling();
            var g = node.gameObject.AddComponent<ShapeGraphic>();
            float W = size.x + 2 * m, H = size.y + 2 * m;
            g.viewBox = new Rect(0, 0, W, H);
            for (int i = 0; i < 4; i++)
            {
                float k = i * 4;
                var c = Reglages.Dore;
                g.Box(k, k, W - 2 * k, H - 2 * k, Color.clear, new Color(c.r, c.g, c.b, 0.18f + 0.22f * i), 4.5f);
            }
            g.raycastTarget = false;
            lueur = node.gameObject.AddComponent<CanvasGroup>();
            lueur.blocksRaycasts = false;
            lueur.alpha = 0;
        }

        bool Veut()
        {
            var f = force?.Invoke();
            if (f.HasValue) return f.Value;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null || zone == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, m.position.ReadValue(), null, out var local)) return false;
            var r = zone.rect;
            float mx = local.x - r.xMin, my = r.yMax - local.y;
            // 30 nov. (soir, Gabriel : « il doit rentrer dès que la souris n'est plus dessus ») : ouvert, seulement sur le panneau lui-même
            if (my < place.y || my > place.yMax) return false;
            return etat.ouvert ? mx <= place.xMax + Reglages.CasierGarde : mx <= Reglages.TiroirLisiere;
        }

        void Update()
        {
            if (etat == null) return;
            float now = Time.unscaledTime;
            // un clic : sur le panneau (ou sa lisière), il reste sorti ; ailleurs, il retrouve son comportement (il rentre)
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && zone != null
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, mouse.position.ReadValue(), null, out var lp))
            {
                var zr = zone.rect;
                float cx = lp.x - zr.xMin, cy = zr.yMax - lp.y;
                bool dessus = cy >= place.y && cy <= place.yMax && cx <= (etat.ouvert ? place.xMax : Reglages.TiroirLisiere);
                etat.epingle = dessus;
            }
            bool veut = Veut() || (etat.epingle && !(force?.Invoke()).HasValue);
            if (veut) etat.quitte = now;
            bool ouvert = veut || (etat.ouvert && now - etat.quitte < Reglages.CasierAttente && !(force?.Invoke()).HasValue);
            if (ouvert && !etat.ouvert && !(instant?.Invoke() ?? false)) Sons.Jouer(Son.PapierGlisse);
            etat.ouvert = ouvert;
            float goal = ouvert ? 0 : Range;
            if (instant?.Invoke() ?? false) { etat.x = goal; etat.v = 0; }
            else
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 30f);
                float a = Reglages.TiroirRaideur * (goal - etat.x) - Reglages.TiroirAmorti * etat.v;
                etat.v += a * dt;
                etat.x += etat.v * dt;
            }
            Pose();
        }

        void Pose()
        {
            var rt = (RectTransform)transform;
            bool calme = instant?.Invoke() ?? false;
            float repos = Mathf.Clamp01(etat.x / Range);
            float now = Time.unscaledTime;
            float souffle = calme ? 0 : Mathf.Sin(now * 1.6f + phase) * Reglages.TiroirSouffle * repos;
            float balance = calme ? 0 : Mathf.Sin(now * 1.1f + phase) * 0.6f * repos;
            // un grand panneau penche moins qu'un ticket
            float vitesse = Mathf.Clamp(etat.v * Reglages.TiroirInclinaison * 0.4f, -4f, 4f);
            rt.anchoredPosition = basePos + new Vector2(etat.x + souffle, 0);
            rt.localEulerAngles = new Vector3(0, 0, vitesse + balance);
            // le halo palpite tant qu'il est rangé (en photo : à mi-force, sans palpiter)
            if (lueur != null)
                lueur.alpha = Reglages.CasierLueur * repos * (calme ? 0.8f : 0.55f + 0.45f * Mathf.Sin(now * 3.2f));
        }
    }
}
