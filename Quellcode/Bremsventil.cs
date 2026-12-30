using System;
using System.Collections.Generic;
using DV.Simulation.Brake;
using HarmonyLib;

namespace PzbMod
{
    /// <summary>
    /// Das Zwangsbremsventil der PZB: ein eigenes Ventil an der Hauptluftleitung wie im Original.
    /// Der Bremshebel bleibt unberuehrt. Deshalb ist es egal, wie herum er in einer Lok steht
    /// oder ob eine andere Mod (AFB, ETCS, European Style Controls) ihn gerade selbst verstellt.
    /// </summary>
    internal static class Bremsventil
    {
        private static readonly List<BrakeSystem> offen = new List<BrakeSystem>();

        internal static void Einbauen(Harmony h)
        {
            var ziel = AccessTools.Method(typeof(BrakeSystem), "SimulateTrainBrake", new[] { typeof(float) });
            if (ziel == null) throw new MissingMethodException("BrakeSystem.SimulateTrainBrake");
            h.Patch(ziel, prefix: new HarmonyMethod(typeof(Bremsventil), nameof(Vorher)));
        }

        /// <summary>Nur Loks mit eigenem Fuehrerbremsventil und Luftpresser rechnen ihre Leitung selbst.</summary>
        internal static bool Moeglich(BrakeSystem b) { return b != null && b.brakeset != null && b.hasCompressor && b.hasTrainBrake; }
        internal static bool Offen(BrakeSystem b) { return offen.Contains(b); }

        internal static void Stellen(BrakeSystem b, bool auf)
        {
            if (ReferenceEquals(b, null)) return;
            if (!auf) offen.Remove(b);
            else if (!offen.Contains(b)) offen.Add(b);
        }

        private static bool Vorher(BrakeSystem __instance, float dt)
        {
            if (offen.Count == 0) return true;
            var leitung = __instance.brakeset;
            if (leitung == null || dt <= 0) return true;
            bool zu = false;
            for (int i = 0; i < offen.Count; i++)
            {
                if (ReferenceEquals(offen[i], __instance))
                {
                    // Gleiche Geschwindigkeit wie die Schnellbremsstellung des Spiels.
                    __instance.exhaustMassFlow += BrakeSystem.VentToAtmosphere(dt, ref leitung.pipePressure, leitung.pipeVolume, 150f) / dt;
                    return false;
                }
                zu |= ReferenceEquals(offen[i].brakeset, leitung);
            }
            // Andere Loks im selben Zug duerfen die Leitung waehrenddessen nicht nachfuellen.
            return !zu;
        }
    }
}
