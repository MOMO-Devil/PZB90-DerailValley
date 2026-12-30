using DV.Common;
using DV.UI;
using DV.UIFramework;
using DV.Utils;
using UnityEngine;

namespace PzbMod
{
    /// <summary>
    /// Kleines Bedienfeld fuer alle, die mit dem F4-Menue fahren: Leuchtmelder, Zugart, Ein/Aus und die drei Hebel.
    /// Es erscheint nur, wenn das F4-Menue offen ist und die Lok eine PZB hat, egal ob Bedienteil oder Festeinbau.
    /// Verschieben an der Kopfzeile, die Lage wird mit den Einstellungen der Mod gespeichert.
    /// </summary>
    internal static class F4Feld
    {
        private static readonly string[] Namen = { "Befehl", "Frei", "Wachsam" }, Lampen = { "55", "70", "85", "Befehl\n40", "500\nHz", "1000\nHz" };
        private static readonly Color[] An = { new Color(.15f, .5f, 1), new Color(.15f, .5f, 1), new Color(.15f, .5f, 1), new Color(.95f, .95f, .9f), new Color(1, .15f, .1f), new Color(1, .8f, .1f) };
        private static readonly float[] zuletzt = { -1, -1, -1 };
        private static GUIStyle taste, melder;
        private static bool verschoben;

        /// <summary>0 = Befehl, 1 = Frei, 2 = Wachsam. Gilt, solange die Maustaste auf dem Knopf gehalten wird.</summary>
        internal static bool Gehalten(int i) { return Time.unscaledTime - zuletzt[i] < .12f; }

        private static bool Offen()
        {
            var c = SingletonBehaviour<ACanvasController<CanvasController.ElementType>>.Instance;
            return c != null && c.IsOn(CanvasController.ElementType.HUD);
        }

        internal static void Zeichnen(LokPzb p)
        {
            if (p == null || !Main.Einstellungen.F4Feld || !Offen()) return;
            if (taste == null)
            {
                taste = new GUIStyle(GUI.skin.button) { fontSize = 14 };
                melder = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
                melder.normal.background = Texture2D.whiteTexture;
            }
            var alt = GUI.matrix; float s = Mathf.Max(.75f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            var e = Main.Einstellungen; float breite = Screen.width / s, hoehe = Screen.height / s, h = p.Eingeschaltet ? 160 : 62;
            // Lage als Anteil des Bildschirms, damit sie bei anderer Aufloesung noch passt
            var r = new Rect(e.F4X * (breite - 340), e.F4Y * (hoehe - 160), 340, h);
            string kopf = !p.Eingeschaltet ? "PZB 90: aus" : p.Betriebsbereit && p.AnDerSpitze ? "PZB 90: " + p.Kern.Zugart + ", " + p.Kern.Erlaubt.ToString("0") + " km/h" : "PZB 90: nicht wirksam";
            var neu = GUI.Window(0x505A42, r, n => Inhalt(p), kopf);
            if (neu.position != r.position)
            {
                e.F4X = Mathf.Clamp01(neu.x / (breite - 340)); e.F4Y = Mathf.Clamp01(neu.y / (hoehe - 160)); verschoben = true;
            }
            if (verschoben && !Input.GetMouseButton(0)) { verschoben = false; e.Save(Main.Eintrag); }
            GUI.matrix = alt;
        }

        private static void Inhalt(LokPzb p)
        {
            if (p.Eingeschaltet)
            {
                var farbe = GUI.backgroundColor; var schrift = GUI.contentColor;
                for (int i = 0; i < 6; i++)
                {
                    bool an = p.Betriebsbereit && p.Lampen[i]; var f = an ? An[i] : An[i] * .28f; f.a = 1;
                    GUI.backgroundColor = f; GUI.contentColor = an ? Color.black : new Color(.75f, .75f, .75f);
                    GUI.Box(new Rect(10 + i * 54, 26, 50, 40), Lampen[i], melder);
                }
                GUI.backgroundColor = farbe; GUI.contentColor = schrift;
                for (int i = 0; i < 3; i++) if (GUI.RepeatButton(new Rect(10 + i * 108, 74, 104, 38), Namen[i], taste)) zuletzt[i] = Time.unscaledTime;
                if (GUI.Button(new Rect(172, 120, 158, 30), "Zugart: " + (p.Wahl == ZugartWahl.Automatik ? "Automatik" : p.Wahl.ToString()), taste)) p.ZugartWeiter();
                if (GUI.Button(new Rect(10, 120, 158, 30), "PZB ausschalten", taste)) p.Umschalten();
            }
            else if (GUI.Button(new Rect(10, 24, 320, 30), "PZB einschalten", taste)) p.Umschalten();
            GUI.DragWindow(new Rect(0, 0, 340, 22));
        }
    }
}
