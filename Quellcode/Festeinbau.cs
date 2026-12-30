using System;
using DV.Customization;
using DV.Simulation.Cars;
using HarmonyLib;
using LocoSim.Implementations;
using UnityEngine;

namespace PzbMod
{
    /// <summary>
    /// PZB, die fest in einer Lok eingebaut ist. Erkannt wird sie an ihren Anschluessen (Ports) in der Lok, nicht am Namen der Lok.
    /// Pflicht ist nur pzbEin. Alles andere darf fehlen, dann gehen Tasten, Ansagen und Bremse trotzdem.
    ///   Schalter und Hebel:  pzbEin, pzbBefehl, pzbFrei, pzbWachsam  (0 = Ruhe, 1 = ein oder gezogen), pzbZugart (0, 1/3, 2/3, 1 = A, O, M, U)
    ///   Leuchtmelder:        pzbLampe55, pzbLampe70, pzbLampe85, pzbLampeBefehl, pzbLampe500, pzbLampe1000
    ///   Fuer Loks mit nur einem blauen Leuchtmelder: pzbLampeBlau. Zugart als Anzeige: pzbZugartAnzeige (0 = dunkel, 1/3 = 55, 2/3 = 70, 1 = 85)
    /// In CCL ist jeder davon ein "External Control Definition" mit dieser ID.
    /// </summary>
    public sealed class Festeinbau : MonoBehaviour, IBedienteil
    {
        private static readonly string[] LampenNamen = { "pzbLampe55", "pzbLampe70", "pzbLampe85", "pzbLampeBefehl", "pzbLampe500", "pzbLampe1000" };
        private readonly Port[] lampen = new Port[6];
        private Port ein, befehl, frei, wachsam, zugart, blau, anzeige;
        private Fuse strom;
        private SimController rechner;
        private LokPzb lok;
        private Lautsprecher ton;
        private bool warEin;
        private int warWahl;

        internal static void Einbauen(Harmony h)
        {
            var ziel = AccessTools.Method(typeof(SimController), "Initialize");
            if (ziel == null) throw new MissingMethodException("SimController.Initialize");
            h.Patch(ziel, postfix: new HarmonyMethod(typeof(Festeinbau), nameof(Nachher)));
        }

        /// <summary>Laeuft einmal je Lok, sobald ihre Anschluesse stehen.</summary>
        private static void Nachher(SimController __instance, TrainCar trainCar)
        {
            try
            {
                Port p;
                if (trainCar == null || __instance.simFlow == null || !__instance.simFlow.TryGetPort("pzbEin.EXT_IN", out p)) return;
                // Das Spiel verwendet Fahrzeuge wieder: Dann gibt es das Bauteil schon, die Anschluesse sind aber neu.
                var f = trainCar.GetComponent<Festeinbau>();
                if (f == null) f = trainCar.gameObject.AddComponent<Festeinbau>();
                f.Verbinden(__instance, p);
            }
            catch (Exception ex) { Main.Fehler("festeinbau", ex); }
        }

        private void Verbinden(SimController sim, Port schalter)
        {
            rechner = sim; ein = schalter;
            befehl = Anschluss("pzbBefehl"); frei = Anschluss("pzbFrei"); wachsam = Anschluss("pzbWachsam"); zugart = Anschluss("pzbZugart");
            for (int i = 0; i < 6; i++) lampen[i] = Anschluss(LampenNamen[i]);
            blau = Anschluss("pzbLampeBlau"); anzeige = Anschluss("pzbZugartAnzeige");
            strom = null;
            var anbau = GetComponent<TrainCarCustomization>();
            if (anbau != null && !string.IsNullOrEmpty(anbau.electronicsFuseID)) sim.simFlow.TryGetFuse(anbau.electronicsFuseID, out strom);

            lok = LokPzb.Fuer(GetComponent<TrainCar>());
            lok.Eingeschaltet = warEin = Gezogen(ein);
            if (zugart != null) lok.Wahl = (ZugartWahl)Stufe(zugart);
            warWahl = (int)lok.Wahl;
            lok.Anmelden(this);
            if (ton == null) ton = new Lautsprecher(transform, new Vector3(0, 2.8f, 0), 4, 14);
        }
        private Port Anschluss(string name) { Port p; return rechner.simFlow.TryGetPort(name + ".EXT_IN", out p) ? p : null; }
        private void OnDestroy() { if (lok != null) lok.Abmelden(this); if (ton != null) ton.Still(); }

        private static bool Gezogen(Port p) { return p != null && p.Value > .5f; }
        private static int Stufe(Port p) { return Mathf.Clamp(Mathf.RoundToInt(p.Value * 3), 0, 3); }
        private static void Schreiben(Port p, float wert) { if (p != null && p.Value != wert) p.ExternalValueUpdate(wert); }

        public bool HatStrom { get { return strom == null || strom.State; } }
        public bool Befehl { get { return Gezogen(befehl); } }
        public bool Frei { get { return Gezogen(frei); } }
        public bool Wachsam { get { return Gezogen(wachsam); } }
        public BaseControlsOverrider Controls { get { return rechner == null ? null : rechner.controlsOverrider; } }

        private void Update()
        {
            if (lok == null || ein == null) return;
            SchalterAbgleichen();
            bool an = HatStrom && lok.Betriebsbereit;
            for (int i = 0; i < 6; i++) Schreiben(lampen[i], an && lok.Lampen[i] ? 1 : 0);
            Schreiben(blau, an && EinBlau() ? 1 : 0);
            Schreiben(anzeige, !an || !lok.AnDerSpitze ? 0 : lok.Kern.Zugart == Zugart.O ? 1 : lok.Kern.Zugart == Zugart.M ? 2 / 3f : 1 / 3f);
            // Steckt zusaetzlich ein Bedienteil aus dem Shop in der Lok, toent nur das zuerst angemeldete.
            ton.Ansagen(an && lok.Geraete.Count > 0 && ReferenceEquals(lok.Geraete[0], this) && lok.Kern.Hupe, lok.Kern.Bremst, Main.Einstellungen.Lautstaerke);
        }

        /// <summary>
        /// Loks mit einem einzigen blauen Leuchtmelder: Er zeigt, was der Leuchtmelder der eingestellten Zugart zeigt.
        /// Restriktiv blinken 70 und 85 im Wechsel, hier bleibt davon das Blinken im Takt von 85.
        /// </summary>
        private bool EinBlau()
        {
            var z = lok.Kern.Zugart; var l = lok.Lampen;
            if (z == Zugart.O) return l[2];
            if (l[2]) letztes85 = Time.time;
            return Time.time - letztes85 < 1.2f ? l[2] : z == Zugart.M ? l[1] : l[0];
        }
        private float letztes85 = -10;

        /// <summary>Der Schalter im Pult und die Taste stellen dasselbe. Es gilt, was sich zuletzt geaendert hat.</summary>
        private void SchalterAbgleichen()
        {
            if (Gezogen(ein) != warEin) { warEin = !warEin; if (lok.Eingeschaltet != warEin) lok.Umschalten(); }
            else if (lok.Eingeschaltet != warEin) { warEin = lok.Eingeschaltet; Schreiben(ein, warEin ? 1 : 0); }
            if (zugart == null) return;
            if (Stufe(zugart) != warWahl) { warWahl = Stufe(zugart); lok.Wahl = (ZugartWahl)warWahl; lok.ZugartNeu(); }
            else if ((int)lok.Wahl != warWahl) { warWahl = (int)lok.Wahl; Schreiben(zugart, warWahl / 3f); }
        }
    }
}
