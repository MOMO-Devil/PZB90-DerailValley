using System;
using System.Collections.Generic;
using DV.HUD;
using DV.Simulation.Cars;
using DV.ThingTypes;
using DV.Utils;
using Signals.Game.Controllers;
using UnityEngine;

namespace PzbMod
{
    public enum ZugartWahl { Automatik, O, M, U }

    /// <summary>Eine PZB-Fahrzeugeinrichtung je Lok, geteilt von allen darin montierten Bedienteilen.</summary>
    public sealed class LokPzb : MonoBehaviour
    {
        private const double Abstand500 = 250;
        internal static readonly List<LokPzb> Alle = new List<LokPzb>();

        internal readonly PzbCore Kern = new PzbCore();
        internal readonly bool[] Lampen = new bool[6];
        internal readonly List<IBedienteil> Geraete = new List<IBedienteil>();
        internal TrainCar Lok { get; private set; }
        /// <summary>Unwirksam: geschobener Zug oder zweite Lok, Spitze steht woanders.</summary>
        internal bool AnDerSpitze { get; private set; }
        internal bool Betriebsbereit { get; private set; }
        internal double Bremshundertstel { get; private set; }
        internal bool Beeinflusst { get; private set; }
        internal ZugartWahl Wahl = ZugartWahl.Automatik;
        internal bool Eingeschaltet = true;
        /// <summary>Im Fahren ausgeschaltet (Original-Verhalten): bremst noch bis zum Halt und geht dann aus.</summary>
        private bool ausNachHalt;
        private ZbGrund gemeldet;

        private readonly List<Abschnitt> weg = new List<Abschnitt>(), voraus = new List<Abschnitt>();
        private Dictionary<BasicSignalController, Signalbild> bilder = new Dictionary<BasicSignalController, Signalbild>(), bilderNeu = new Dictionary<BasicSignalController, Signalbild>();
        private readonly List<KeyValuePair<double, BasicSignalController>> ueberfahren = new List<KeyValuePair<double, BasicSignalController>>();
        private Ort letzterOrt;
        private bool ortBekannt;
        private int richtung = 1;
        private float gegenZeit, bremsTakt, zugartTakt;
        private BasicSignalController vor500;
        private double vor500Weg;
        private float naechsteVorschau;
        private Vector3 letztePosition;

        internal static LokPzb Fuer(TrainCar lok)
        {
            var p = lok.GetComponent<LokPzb>();
            return p != null ? p : lok.gameObject.AddComponent<LokPzb>();
        }
        private void Awake() { Lok = GetComponent<TrainCar>(); Alle.Add(this); }
        private void OnDestroy() { Alle.Remove(this); Ventil(false); }
        private void OnDisable() { Ventil(false); }
        private void Ventil(bool auf) { if (!ReferenceEquals(Lok, null)) Bremsventil.Stellen(Lok.brakeSystem, auf); }

        /// <summary>Ausschaltknopf an der Seite oder Taste.</summary>
        internal void Umschalten()
        {
            Eingeschaltet = !Eingeschaltet; ausNachHalt = false;
            if (!Eingeschaltet && Main.Einstellungen.StoerschalterBremst && Betriebsbereit && AnDerSpitze && Mathf.Abs(Lok.GetForwardSpeed()) * 3.6f > 5)
            { ausNachHalt = true; Kern.Stoerschalter(); }
            Main.Log(Eingeschaltet ? "PZB ein" : "PZB aus");
        }

        internal void Anmelden(IBedienteil g) { if (!Geraete.Contains(g)) Geraete.Add(g); enabled = true; }
        internal void Abmelden(IBedienteil g)
        {
            Geraete.Remove(g);
            if (Geraete.Count == 0) { Betriebsbereit = false; enabled = false; }
        }
        internal void ZugartWeiter()
        {
            Wahl = (ZugartWahl)(((int)Wahl + 1) % 4); ZugartNeu();
        }
        /// <summary>Nach einer Aenderung von Wahl aufrufen.</summary>
        internal void ZugartNeu()
        {
            ZugartBestimmen();
            Main.Log("Zugart " + Wahl + " > " + Kern.Zugart);
        }

        private BaseControlsOverrider Steuerung
        {
            get { foreach (var g in Geraete) if (g != null && g.Controls != null) return g.Controls; return null; }
        }

        private void LateUpdate()
        {
            Beeinflusst = false;
            if (UnloadWatcher.isUnloading || Lok == null || Lok.rb == null) { Ventil(false); return; }
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            try
            {
                bool strom = false;
                foreach (var g in Geraete) if (g != null && g.HatStrom) { strom = true; break; }
                if (ausNachHalt && !Kern.Bremst) ausNachHalt = false;
                bool bereit = strom && (Eingeschaltet || ausNachHalt);
                if (bereit != Betriebsbereit)
                {
                    Betriebsbereit = bereit;
                    if (bereit) { ZugartBestimmen(); Neustart(); }
                }
                if (!bereit) { Array.Clear(Lampen, 0, 6); Ventil(false); gemeldet = ZbGrund.Keine; return; }
                Fahren(dt);
            }
            catch (Exception ex) { ortBekannt = false; Ventil(false); Main.Fehler("lok", ex); }
        }

        private void Neustart()
        {
            Kern.Neustart(Main.Einstellungen.Startprogramm);
            ortBekannt = false; vor500 = null; bilder.Clear();
        }

        private void Fahren(float dt)
        {
            float v = Lok.GetForwardSpeed(), kmh = Mathf.Abs(v) * 3.6f;
            bool wachsam = false, frei = false, befehl = false;
            foreach (var g in Geraete) if (g != null) { wachsam |= g.Wachsam; frei |= g.Frei; befehl |= g.Befehl; }
            if (Eingabe.Erlaubt(Lok))
            {
                wachsam |= Main.Einstellungen.TasteWachsam.Pressed();
                frei |= Main.Einstellungen.TasteFrei.Pressed();
                befehl |= Main.Einstellungen.TasteBefehl.Pressed();
            }
            if (PlayerManager.Car == Lok) { befehl |= F4Feld.Gehalten(0); frei |= F4Feld.Gehalten(1); wachsam |= F4Feld.Gehalten(2); }

            if (kmh < .5f && (zugartTakt += dt) > 2) { zugartTakt = 0; if (!Kern.Bremst) ZugartBestimmen(); }

            // Richtungswechsel erst nach zwei Sekunden Fahrt in die Gegenrichtung, damit Zurueckrollen nichts ausloest.
            if (v * richtung < -.3f)
            {
                if ((gegenZeit += dt) > 2 && !Kern.Bremst) { richtung = -richtung; gegenZeit = 0; Neustart(); }
            }
            else gegenZeit = 0;
            if (kmh < .5f && !Kern.Bremst)
            {
                // Im Stand gibt der Richtungsschalter die Fahrtrichtung vor (0 rueckwaerts, 0,5 neutral, 1 vorwaerts).
                var s = Steuerung; float r = s == null || s.Reverser == null ? .5f : s.Reverser.Value;
                int neu = r > .6f ? 1 : r < .4f ? -1 : richtung;
                if (neu != richtung) { richtung = neu; Neustart(); }
            }

            Signale.Aktualisieren();
            Ort jetzt;
            // Mehrspieler: Nur wer in der Lok ist, darf bremsen. Der Host lehnt Befehle von anderen ab,
            // und niemand soll ueber sein eigenes Geraet in einen fremden Zug eingreifen.
            bool zustaendig = !Mehrspieler.Verbunden || PlayerManager.Car == Lok;
            AnDerSpitze = Strecke.Zugspitze(Lok, richtung, out jetzt) && zustaendig;
            var position = Lok.transform.position - DV.OriginShift.OriginShift.currentMove;
            if (AnDerSpitze && Signale.Bereit) Magnete(jetzt, v * richtung, dt, position, befehl);
            else { ortBekannt = false; vor500 = null; }
            letztePosition = position;

            if (!AnDerSpitze && (!Kern.Bremst || !zustaendig))
            {
                // Nicht fuehrend: keine Ueberwachung, Anzeige dunkel.
                Kern.Neustart(false); Array.Clear(Lampen, 0, 6); Ventil(false); gemeldet = ZbGrund.Keine; return;
            }
            // Gast im Mehrspieler: Die Luft rechnet der Host, hier geht nur der Hebel.
            var luft = Lok.brakeSystem; bool direkt = Bremsventil.Moeglich(luft) && !Mehrspieler.Gast;
            double druck = direkt ? luft.brakeset.pipePressure - 1 : 0;
            Kern.Schritt(dt, kmh, kmh / 3.6 * dt, wachsam, frei, befehl, druck);
            Kern.Leuchtmelder(Lampen);
            Ventil(Kern.Bremst && direkt);
            if (Kern.Bremst) Bremsen(dt, !direkt);
            if (Kern.Zwangsbremsung == gemeldet) return;
            gemeldet = Kern.Zwangsbremsung;
            Main.Log((Kern.Bremst ? "Zwangsbremsung: " + PzbCore.Text(gemeldet) : "Zwangsbremsung geloest") + " | " + Lok.ID + " " + Lok.carLivery.id + ", " + kmh.ToString("0") + " km/h, Leitung " +
                druck.ToString("0.0") + " bar, " + (direkt ? "eigenes Ventil" : "ueber Bremshebel"));
        }

        private void Magnete(Ort jetzt, float vorwaerts, float dt, Vector3 position, bool befehl)
        {
            double hoechstens = Math.Abs(vorwaerts) * dt * 2 + 1;
            // Teleport, Laden oder Aufgleisen: neu ansetzen statt "ueberfahren" zu melden.
            if (ortBekannt && (position - letztePosition).magnitude > hoechstens + 5) { ortBekannt = false; vor500 = null; }
            if (ortBekannt && vorwaerts > 0)
            {
                Strecke.Voraus(letzterOrt, hoechstens + 5, weg);
                double gefahren = -1;
                foreach (var a in weg)
                    if (a.Gleis == jetzt.Gleis && a.Richtung == jetzt.Richtung && a.Enthaelt(jetzt.Span)) { gefahren = a.WegBei(jetzt.Span); break; }
                if (gefahren > 0)
                {
                    ueberfahren.Clear();
                    foreach (var a in weg)
                        foreach (var s in Signale.Auf(a)) if (s.Key >= 0 && s.Key < gefahren) ueberfahren.Add(s);
                    foreach (var s in ueberfahren) Ueberfahren(s.Value, vorwaerts, befehl);
                }
            }
            letzterOrt = jetzt; ortBekannt = true;

            // Im Stand reicht vier Mal pro Sekunde.
            if (vorwaerts < .05f && Time.time < naechsteVorschau) return;
            naechsteVorschau = Time.time + .25f;
            Strecke.Voraus(jetzt, 400, voraus);
            bilderNeu.Clear();
            BasicSignalController haupt = null; double hauptWeg = 0;
            foreach (var a in voraus)
                foreach (var s in Signale.Auf(a))
                {
                    var bild = Signale.Lesen(s.Value);
                    bilderNeu[s.Value] = bild;
                    if (bild.Hauptsignal && (haupt == null || s.Key < hauptWeg)) { haupt = s.Value; hauptWeg = s.Key; }
                }
            var tausch = bilder; bilder = bilderNeu; bilderNeu = tausch;

            // Der 500-Hz-Magnet liegt 250 m vor dem Hauptsignal und ist nur bei Halt wirksam.
            if (haupt != null && haupt == vor500 && vor500Weg > Abstand500 && hauptWeg <= Abstand500 && bilder[haupt].Halt && Main.Einstellungen.Magnet500)
            { Kern.Magnet500(); Beeinflusst = true; Main.Log("500 Hz vor " + bilder[haupt].Name); }
            vor500 = haupt; vor500Weg = hauptWeg;
        }

        private void Ueberfahren(BasicSignalController c, float v, bool befehl)
        {
            // Bild aus dem Frame vor der Vorbeifahrt: direkt danach faellt das Signal durch den eigenen Zug auf Halt.
            Signalbild bild;
            if (!bilder.TryGetValue(c, out bild)) bild = Signale.Lesen(c);
            if (bild.Halt) { Kern.Magnet2000(v * 3.6, befehl); Beeinflusst = true; Main.Log("2000 Hz an " + bild.Name + (befehl ? " mit Befehl" : "")); }
            else if (bild.Ankuendigung) { Kern.Magnet1000(); Beeinflusst = true; Main.Log("1000 Hz an " + bild.Name); }
        }

        /// <summary>Leistung wegnehmen. Gebremst wird ueber das eigene Ventil, der Bremshebel dient nur als Ersatz.</summary>
        private void Bremsen(float dt, bool mitHebel)
        {
            if ((bremsTakt -= dt) > 0) return;
            bremsTakt = .1f;
            var s = Steuerung;
            if (s == null) return;
            if (s.Throttle != null && s.Throttle.Value > 0 && !CarTypes.IsSteamLocomotive(Lok.carLivery))
            { Loslassen(InteriorControlsManager.ControlType.Throttle); s.Throttle.Set(0); }
            if (mitHebel && s.Brake != null && s.Brake.Value < 1)
            { Loslassen(InteriorControlsManager.ControlType.TrainBrake); s.Brake.Set(1); }
        }
        private void Loslassen(InteriorControlsManager.ControlType art)
        {
            InteriorControlsManager m; InteriorControlsManager.ControlReference r;
            if (Lok.loadedInterior != null && Lok.loadedInterior.TryGetComponent(out m) && m.TryGetControl(art, out r) &&
                r.controlImplBase != null && r.controlImplBase.IsGrabbed()) r.controlImplBase.ForceEndInteraction();
        }

        private void ZugartBestimmen()
        {
            Bremshundertstel = Berechnen();
            if (Wahl != ZugartWahl.Automatik) Kern.Zugart = Wahl == ZugartWahl.O ? Zugart.O : Wahl == ZugartWahl.M ? Zugart.M : Zugart.U;
            else Kern.Zugart = Bremshundertstel > 110 ? Zugart.O : Bremshundertstel > 65 ? Zugart.M : Zugart.U;
        }
        /// <summary>Bremskraft durch Zuggewicht, umgerechnet in Bremshundertstel (rund 0,8 m/s2 entsprechen 100).</summary>
        private double Berechnen()
        {
            double kraft = 0, masse = 0;
            var zug = Lok.trainset;
            if (zug == null || zug.cars == null) return 100;
            foreach (var w in zug.cars)
            {
                if (w == null || w.massController == null || w.Bogies == null) continue;
                masse += w.massController.TotalMass;
                if (w.brakeSystem == null) continue;
                foreach (var d in w.Bogies) if (d != null && d.rb != null) kraft += d.maxBrakingForcePerKg * d.rb.mass;
            }
            if (masse <= 0 || double.IsNaN(kraft)) return 100;
            return Math.Max(0, (kraft / masse - .06) / .0075);
        }
    }

    internal static class Eingabe
    {
        internal static bool Erlaubt(TrainCar lok)
        {
            if (PlayerManager.Car != lok || Time.timeScale <= 0) return false;
            var fokus = SingletonBehaviour<InputFocusManager>.Instance;
            return fokus == null || !fokus.hasKeyboardFocus;
        }
    }
}
