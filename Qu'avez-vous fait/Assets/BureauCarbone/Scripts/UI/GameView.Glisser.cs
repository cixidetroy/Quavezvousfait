using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BureauCarbone
{
    // 28 nov. (1840 illustré, bloc 4) : glisser le véhicule. On attrape un ticket : son petit véhicule se détache et suit la
    // souris. Lâché sur une ville ou un tronçon, le trajet se pose (même règle qu'avant), puis le véhicule roule le long de la
    // courbe jusqu'à sa place (passable d'un clic) ; lâché ailleurs, il revient se ranger dans son ticket.
    // Clic droit sur un véhicule posé : son ticket revient dans la main ; ailleurs, le clic droit annule.
    public partial class GameView
    {
        RectTransform ghostHome;   // le ticket d'où vient le véhicule tenu (il y revient s'il est lâché ailleurs)
        bool rolling, skipRoll;

        // Le petit véhicule du ticket (vehicules/<nom>.png en illustré, le dessin du monde en 1960), sinon la vignette du ticket.
        RectTransform VehicleGhost(Card c)
        {
            var art = map != null ? map.VehicleArtOf?.Invoke(c) : null;
            if (art == null) return Vignette(c);
            const float h = 44;
            float w = Mathf.Min(84, h * art.Src.width / art.Src.height);
            var rt = Float(UIKit.Node("Véhicule " + c.Name, dragLayer));
            rt.sizeDelta = new Vector2(w, h);
            var img = MelissaArt.Image(rt, art, 0, 0, w, h, "Dessin");
            UIKit.Stretch(img.rectTransform);
            return rt;
        }

        // Le véhicule tenu est lâché : sur une cible, le trajet se pose et le véhicule roule jusqu'à sa place ; sinon il rentre.
        void DropVehicle(Card card, CityTarget target)
        {
            var g = ghost;
            var home = ghostHome;
            Vector2? homeAt = home != null ? LocalOf(home) : (Vector2?)null;
            ghost = null;   // il survit au glisser : c'est lui qui roule (ou qui rentre)
            ghostHome = null;
            EndDrag();
            if (target == null)
            {
                RenderAll();
                if (g != null) ctl.StartCoroutine(GoHome(g, homeAt));
                return;
            }
            nopeCard = card;
            var res = PlaceOn(card, target);
            var route = res.Ok ? s.Routes.FirstOrDefault(r => r.Legs.Any(l => l.Card == card)) : null;
            if (route != null && g != null && !Instant)
            {
                map.HiddenVehicle = route;
                Apply(res);
                ctl.StartCoroutine(RollFx(g, route));
                return;
            }
            Apply(res);
            if (g == null) return;
            if (res.Ok) Object.Destroy(g.gameObject);
            else ctl.StartCoroutine(GoHome(g, homeAt));
        }

        // Le véhicule rentre dans son ticket (0,25 s) et disparaît.
        IEnumerator GoHome(RectTransform g, Vector2? to)
        {
            if (g == null) yield break;
            if (Instant || to == null) { Object.Destroy(g.gameObject); yield break; }
            Vector2 from = g.anchoredPosition;
            float s0 = g.localScale.x;
            for (float t = 0; t < 1 && g != null; t += Time.unscaledDeltaTime / Reglages.VehiculeRentre)
            {
                float k = t * t * (3 - 2 * t);
                g.anchoredPosition = Vector2.Lerp(from, to.Value, k);
                g.localScale = Vector3.one * Mathf.Lerp(s0, s0 * 0.5f, k);
                yield return null;
            }
            if (g != null) Object.Destroy(g.gameObject);
        }

        // Le véhicule va se poser à la ville de départ, puis roule le long de son premier tronçon jusqu'à sa place sur le trajet,
        // tourné dans le sens de la marche. Un clic passe l'animation.
        IEnumerator RollFx(RectTransform g, Route r)
        {
            rolling = true; skipRoll = false;
            Sons.Jouer(Son.VehiculeRoule);
            var leg = r.Legs[0];
            var pts = MapView.LegPts(s.Era, leg);
            // jusqu'à sa place : là où MapView.Convoy le dessine (Reglages.VehiculePlace du premier tronçon)
            var path = new List<Vector2>();
            float stop = Ill ? Reglages.VehiculePlace : 0.3f;
            for (int i = 0; i <= 12; i++) path.Add(MapView.Along(pts, stop * i / 12f));
            var local = path.Select(p => map.PlateauTo(dragLayer, p)).ToList();
            Vector2 from = g.anchoredPosition;
            float d1 = Reglages.VehiculeRoule * 0.3f, d2 = Reglages.VehiculeRoule * 0.7f;
            for (float t = 0; t < 1 && !skipRoll && g != null; t += Time.unscaledDeltaTime / d1)
            {
                float k = t * t * (3 - 2 * t);
                g.anchoredPosition = Vector2.Lerp(from, local[0], k);
                yield return null;
            }
            for (float t = 0; t < 1 && !skipRoll && g != null; t += Time.unscaledDeltaTime / d2)
            {
                float k = 1 - (1 - t) * (1 - t);
                g.anchoredPosition = MapView.Along(local, k);
                if (Ill)
                {
                    var p = MapView.Along(path, k);
                    float a = MapView.HeadingAngle(MapView.TangentAt(path, p), out bool mirrored);
                    g.localEulerAngles = new Vector3(0, 0, a);
                    g.localScale = new Vector3(mirrored ? -1 : 1, 1, 1);
                }
                yield return null;
            }
            if (g != null) Object.Destroy(g.gameObject);
            rolling = false;
            if (map != null && map.HiddenVehicle == r) { map.HiddenVehicle = null; if (s != null) RenderMap(); }
        }

        // Clic droit : sur le véhicule d'un trajet du jour, son (dernier) ticket revient dans la main ; ailleurs, annuler.
        public void RightClick(Vector2 screen)
        {
            if (Playing && ghost == null && map != null && s.Phase == Phase.Day)
            {
                var r = map.VehicleAt(screen);
                if (r != null && s.Routes.Contains(r) && r.Legs.Count > 0)
                {
                    Apply(Sons.SiOk(RouteBuilder.Cut(s, r, r.Legs.Count - 1), Son.Retirer));
                    return;
                }
            }
            Escape();
        }
    }
}
