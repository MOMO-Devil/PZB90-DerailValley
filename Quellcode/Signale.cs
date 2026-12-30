using System.Collections.Generic;
using Signals.Game;
using Signals.Game.Aspects;
using Signals.Game.Controllers;
using Signals.Game.Railway;
using UnityEngine;

namespace PzbMod
{
    internal struct Signalbild { public bool Halt, Ankuendigung, Hauptsignal; public string Name; }

    /// <summary>Liest DV Signals. Unabhaengig vom Signalpaket, weil nur Bedeutungen und keine Lampen ausgewertet werden.</summary>
    internal static class Signale
    {
        private static readonly Dictionary<RailTrack, List<BasicSignalController>> amGleis = new Dictionary<RailTrack, List<BasicSignalController>>();
        private static SignalManager verwalter;
        private static int anzahl = -1;
        private static float naechstes;

        internal static bool Bereit { get { return verwalter != null && anzahl > 0; } }

        internal static void Aktualisieren()
        {
            var jetzt = !UnloadWatcher.isUnloading && SignalManager.Running ? SignalManager.Instance : null;
            if (jetzt == null) { verwalter = null; anzahl = -1; amGleis.Clear(); return; }
            var alle = jetzt.AllControllers;
            if (jetzt == verwalter && alle.Count == anzahl && Time.unscaledTime < naechstes) return;
            naechstes = Time.unscaledTime + 10; verwalter = jetzt; anzahl = alle.Count; amGleis.Clear();
            foreach (var c in alle)
            {
                if (c == null || !c.Exists || !c.PlacementInfo.HasValue || !Zustaendig(c)) continue;
                var gleis = c.PlacementInfo.Value.Track;
                if (gleis == null) continue;
                List<BasicSignalController> liste;
                if (!amGleis.TryGetValue(gleis, out liste)) amGleis[gleis] = liste = new List<BasicSignalController>();
                liste.Add(c);
            }
        }

        private static bool IstHauptsignal(BasicSignalController c)
        {
            return c.Type == SignalType.Mainline || c.Type == SignalType.Entry || c.Type == SignalType.Exit ||
                c.Type == SignalType.ExitPax || c.Type == SignalType.ExitMainline;
        }
        private static bool Zustaendig(BasicSignalController c)
        {
            // Vorsignalwiederholer haben keinen Gleismagneten.
            var vorsignal = c as DistantSignalController;
            if (vorsignal != null) return !vorsignal.IsRepeater;
            return IstHauptsignal(c) || c.Type == SignalType.Shunting;
        }

        internal static IEnumerable<KeyValuePair<double, BasicSignalController>> Auf(Abschnitt a)
        {
            List<BasicSignalController> liste;
            if (!amGleis.TryGetValue(a.Gleis, out liste)) yield break;
            foreach (var c in liste)
            {
                if (!c.Exists || !c.PlacementInfo.HasValue) continue;
                if (c.Type == SignalType.Shunting && !Main.Einstellungen.Rangiersignale) continue;
                if (c.IsOld && !Main.Einstellungen.AlteSignale) continue;
                var platz = c.PlacementInfo.Value;
                // "Out" steht fuer Zuege, die gegen die Zaehlrichtung des Gleises fahren.
                if ((platz.Direction == TrackDirection.Out ? -1 : 1) != a.Richtung) continue;
                var punkte = platz.Track.GetKinkedPointSet().points;
                if (platz.PointIndex < 0 || platz.PointIndex >= punkte.Length) continue;
                double span = punkte[platz.PointIndex].span;
                if (a.Enthaelt(span)) yield return new KeyValuePair<double, BasicSignalController>(a.WegBei(span), c);
            }
        }

        internal static Signalbild Lesen(BasicSignalController c)
        {
            var bild = new Signalbild { Hauptsignal = IstHauptsignal(c), Name = c.Name };
            var signal = c.Type == SignalType.Shunting ? c.GetControllerShuntingSignal() : c.GetControllerSignal();
            var begriff = signal == null ? null : signal.CurrentAspect;
            if (begriff == null) return bild;
            bool vorsignal = c is DistantSignalController;
            bild.Halt = !vorsignal && begriff.DisallowPassing;
            if (bild.Halt || c.Type == SignalType.Shunting) return bild;
            bild.Ankuendigung = Kuendigt(begriff, c, vorsignal);
            // Schweizer Einfahrsignale tragen das Vorsignal als eigenen Schirm am selben Mast.
            var schirm = signal.DistantSignal == null ? null : signal.DistantSignal.CurrentAspect;
            if (schirm != null) bild.Ankuendigung |= Kuendigt(schirm, c, true);
            return bild;
        }

        private static bool Kuendigt(IAspect begriff, BasicSignalController c, bool vorsignal)
        {
            bool? bekannt = Signalbegriff.Kuendigt(begriff.Id);
            if (bekannt.HasValue) return bekannt.Value;
            // Fremdes Signalpaket: am naechsten Hauptsignal nachsehen.
            if (!vorsignal && !c.ActingAsDistant) return false;
            var naechstesSignal = c.GetNextController();
            var haupt = naechstesSignal == null ? null : naechstesSignal.GetControllerSignal();
            var ziel = haupt == null ? null : haupt.CurrentAspect;
            if (ziel == null) return false;
            if (ziel.DisallowPassing) return true;
            var def = ziel.GetDefinition();
            return def != null && def.UsePassingSpeed && def.PassingSpeed <= Signalbegriff.AnkuendigungBis;
        }
    }
}
