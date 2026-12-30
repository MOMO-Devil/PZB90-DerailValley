// Streckenverfolgung angelehnt an RouteLogic/NativeRoute aus "Railway Safety Gadgets"
// (c) 2026 Vlados-Ddos, MIT-Lizenz, siehe LICENSE-Railway-Safety-Gadgets.txt
using System;
using System.Collections.Generic;
using DV.ThingTypes;
using UnityEngine;

namespace PzbMod
{
    internal struct Ort { public RailTrack Gleis; public double Span; public int Richtung; }
    internal struct Abschnitt
    {
        public RailTrack Gleis; public int Richtung; public double Von, Bis, Weg;
        public double WegBei(double span) { return Weg + (span - Von) * Richtung; }
        public bool Enthaelt(double span) { return (span - Von) * Richtung >= -1e-4 && (Bis - span) * Richtung >= -1e-4; }
    }

    internal static class Strecke
    {
        private static readonly HashSet<RailTrack> besucht = new HashSet<RailTrack>();

        internal static double Laenge(RailTrack gleis)
        {
            if (gleis == null) return 0;
            var punkte = gleis.GetKinkedPointSet();
            return punkte == null ? 0 : punkte.span;
        }

        /// <summary>Folgt den gestellten Weichen in Fahrtrichtung.</summary>
        internal static void Voraus(Ort start, double weit, List<Abschnitt> ziel)
        {
            ziel.Clear(); besucht.Clear();
            var gleis = start.Gleis; double span = start.Span, weg = 0; int richtung = start.Richtung;
            while (ziel.Count < 64 && gleis != null && besucht.Add(gleis) && weg <= weit)
            {
                double laenge = Laenge(gleis);
                if (laenge <= 0) break;
                span = Math.Max(0, Math.Min(laenge, span));
                double frei = richtung > 0 ? laenge - span : span, schritt = Math.Min(frei, weit - weg);
                ziel.Add(new Abschnitt { Gleis = gleis, Richtung = richtung, Von = span, Bis = span + richtung * schritt, Weg = weg });
                weg += schritt;
                if (schritt < frei || weg >= weit) break;
                var zweig = richtung > 0 ? gleis.GetOutBranch() : gleis.GetInBranch();
                if (zweig == null || zweig.track == null) break;
                gleis = zweig.track; richtung = zweig.first ? 1 : -1;
                span = richtung > 0 ? 0 : Laenge(gleis);
            }
        }

        /// <summary>
        /// Vorderkante des Zuges, wenn diese Lok vorne ist. Ein Tender vor der Lok zaehlt zur Lok.
        /// Ist ein anderes Fahrzeug davor gekuppelt, ist die PZB dieser Lok unwirksam (geschoben, zweite Lok).
        /// </summary>
        internal static bool Zugspitze(TrainCar lok, int fahrtrichtung, out Ort ort)
        {
            ort = default(Ort);
            var wagen = lok; int seite = fahrtrichtung;
            for (int i = 0; i < 4; i++)
            {
                if (wagen.couplers == null || wagen.couplers.Length < 2) return false;
                var kupplung = seite > 0 ? wagen.frontCoupler : wagen.rearCoupler;
                var gegen = kupplung == null ? null : kupplung.coupledTo;
                if (gegen == null) return Spitze(wagen, seite, out ort);
                if (gegen.train == null || !CarTypes.IsTender(gegen.train.carLivery)) return false;
                wagen = gegen.train; seite = gegen.isFrontCoupler ? -1 : 1;
            }
            return false;
        }

        private static bool Spitze(TrainCar wagen, int seite, out Ort ort)
        {
            ort = default(Ort);
            if (wagen.derailed || wagen.Bogies == null || wagen.Bogies.Length == 0) return false;
            var drehgestell = seite > 0 ? wagen.FrontBogie : wagen.RearBogie;
            if (drehgestell == null || !drehgestell.fullyInitialized || drehgestell.HasDerailed ||
                drehgestell.traveller == null || drehgestell.track == null) return false;
            var tangente = drehgestell.traveller.curPoint.forward;
            int richtung = Vector3.Dot(tangente, wagen.transform.forward) >= 0 ? seite : -seite;
            float z = wagen.transform.InverseTransformPoint(drehgestell.transform.position).z;
            var grenzen = wagen.Bounds;
            double ueberhang = Math.Max(0, (grenzen.center.z + seite * grenzen.extents.z - z) * seite);
            Voraus(new Ort { Gleis = drehgestell.track, Span = drehgestell.traveller.Span, Richtung = richtung }, ueberhang, puffer);
            if (puffer.Count == 0) return false;
            var letzter = puffer[puffer.Count - 1];
            ort = new Ort { Gleis = letzter.Gleis, Span = letzter.Bis, Richtung = letzter.Richtung };
            return true;
        }
        private static readonly List<Abschnitt> puffer = new List<Abschnitt>();
    }
}
