using System;
using System.Text.RegularExpressions;

namespace BureauCarbone
{
    public enum TransportType { None, Air, Sea, Rail, Road, Bike }

    public class Trip
    {
        public string DossierId;
        public string Title;
        public string From, To;
        public TransportType Type;
        public float Duration;  // jours (1840, 1960) ou heures (2020)
        public float Sent;      // instant d'envoi, dans la même unité
        public int Monde;
        public bool Arrived;
        public bool Stained;

        public float Progress(float t) => Duration <= 0 ? 1f : Math.Max(0f, Math.Min(1f, (t - Sent) / Duration));
        public float ArrivalTime => Sent + Duration;
    }

    // Déduit le transport et la durée du libellé de l'option, comme la maquette.
    // À remplacer par les fourchettes min-max quand elles seront dans l'arbre (questions ouvertes du GDD).
    public static class Transport
    {
        static bool Has(string l, string pattern) => Regex.IsMatch(l, pattern);

        public static TransportType Classify(string label)
        {
            var l = (label ?? "").ToLowerInvariant();
            if (Has(l, "visio")) return TransportType.None;
            if (Has(l, "jet|hélico|helico|avion|montgolfi")) return TransportType.Air;
            if (Has(l, "paquebot|vapeur|voilier")) return TransportType.Sea;
            if (Has(l, "train|tgv")) return TransportType.Rail;
            if (Has(l, "vélo|velo")) return TransportType.Bike;
            if (Has(l, "diligence|cavalier|camion|voiture|ambulance|covoiturage|bus|scooter|porter|livrer|à pied")) return TransportType.Road;
            return TransportType.None;
        }

        public static float Duration(string era, TransportType type, string label, string dossierId)
        {
            var l = (label ?? "").ToLowerInvariant();
            if (era == "2020") // heures
            {
                if (Has(l, "jet")) return 1.6f;
                if (Has(l, "hélico")) return 1.5f;
                if (type == TransportType.Air) return dossierId == "2020-amina" ? 9f : 3f;
                if (type == TransportType.Rail) return dossierId == "2020-noah" ? 28f : Has(l, "nuit") ? 12f : dossierId == "2020-greffon" ? 2.6f : 6f;
                if (type == TransportType.Bike) return dossierId == "2020-potager" ? 20f : 1f;
                return dossierId == "2020-noah" ? 32f : 8f;
            }
            if (era == "1960")
            {
                if (type == TransportType.Air) return 1f;
                if (type == TransportType.Sea) return 9f;
                if (type == TransportType.Rail) return Has(l, "nuit|rapide") ? 1f : 3f;
                return 3f;
            }
            // 1840
            if (type == TransportType.Air) return 2f;
            if (type == TransportType.Sea) return Has(l, "voilier") ? 12f : 4f;
            if (type == TransportType.Rail) return 1f;
            return Has(l, "cavalier|porter") ? 1f : 3f;
        }
    }
}
