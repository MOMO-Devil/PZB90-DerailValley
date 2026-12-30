using System;
using System.Collections.Generic;
using DV.CabControls;
using DV.Customization.Gadgets;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PzbMod
{
    /// <summary>Platzhalter fuer Custom Item Mod, wird beim Registrieren gegen PzbGadget getauscht.</summary>
    public sealed class PzbVorlage : custom_item_components.GadgetBase { }

    /// <summary>Das Bedienteil im Fuehrerstand: sechs Leuchtmelder, drei Federhebel, Zugartschalter, Lautsprecher und Ausschaltknopf an der Seite.</summary>
    public sealed class PzbGadget : GadgetBase, IBedienteil
    {
        private static readonly int Leuchten = Shader.PropertyToID("_EmissionColor");
        private readonly Renderer[] lampen = new Renderer[6];
        private readonly float[] glut = new float[6], gezeichnet = new float[6];
        private Transform kappe, zugart, umschalter;
        private float kappeWeg = Modell.KappeAus, zugartWinkel = Modell.ZugartWinkel[0], umschalterWinkel;
        private MaterialPropertyBlock block;
        private ButtonBase wachsam, frei, befehl;
        // Reihenfolge wie Modell.Hebel: Befehl, Frei, Wachsam
        private readonly Transform[] hebel = new Transform[3];
        private readonly float[] winkel = new float[3];
        private readonly bool[] gezogen = new bool[3];
        private readonly float[] untenBis = new float[3], ohneHand = new float[3];
        private LokPzb lok;
        private AudioSource ton;
        private Lautsprecher hupe;

        public bool HatStrom { get { return IsLinked && PowerState; } }
        public bool Wachsam { get { return Gedrueckt(wachsam); } }
        public bool Frei { get { return Gedrueckt(frei); } }
        public bool Befehl { get { return Gedrueckt(befehl); } }
        private static bool Gedrueckt(ButtonBase b) { return b != null && b.isActiveAndEnabled && b.IsOn; }

        protected override void Awake()
        {
            base.Awake();
            block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                for (int i = 0; i < 6; i++) if (r.name == "Lampe" + i) lampen[i] = r;
            NeuZeichnen(); for (int i = 0; i < 6; i++) Setzen(i, false);
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Schalter") kappe = t; else if (t.name == "Zugart") zugart = t; else if (t.name == "Umschalter") umschalter = t;
                for (int i = 0; i < 3; i++) if (t.name == "Hebel" + Modell.Hebel[i]) hebel[i] = t;
            }
            for (int i = 0; i < 3; i++) winkel[i] = Modell.Ruhewinkel;
            hupe = new Lautsprecher(transform, Vector3.zero, .8f, 12);
            ton = Lautsprecher.Quelle(transform, "PZB_Ton", Vector3.zero, .8f, 12);
        }

        private void Start()
        {
            // Die eigentliche Bedienung legt das Spiel erst beim Aktivieren an.
            foreach (var b in GetComponentsInChildren<ButtonBase>(true))
            {
                if (b.name == "GriffzoneWachsam") wachsam = b;
                else if (b.name == "GriffzoneFrei") frei = b;
                else if (b.name == "GriffzoneBefehl") befehl = b;
                else if (b.name == "GriffzoneEinAus") b.Used += EinAus;
                else if (b.name == "GriffzoneZugart") b.Used += ZugartDrehen;
                else if (b.name == "GriffzoneTon") b.Used += TonWechseln;
            }
            if (wachsam == null || frei == null || befehl == null) Main.Log("Hinweis: Hebel am Gerät nicht greifbar, die Tastatur geht trotzdem.");
        }

        private void EinAus() { if (lok != null) { Klick(); lok.Umschalten(); } }
        private void ZugartDrehen() { if (lok != null) { Klick(); lok.ZugartWeiter(); } }
        private void TonWechseln()
        {
            Klick(); var e = Main.Einstellungen; e.Stimme = !e.Stimme; e.Save(Main.Eintrag);
        }
        private void Klick()
        {
            float laut = Main.Einstellungen.Lautstaerke;
            if (laut > 0) { ton.volume = laut; ton.PlayOneShot(Modell.Klick); }
        }

        /// <summary>Von Hand nur ausgeschaltet oder stromlos abnehmbar, sonst nimmt man es beim Bedienen versehentlich mit.</summary>
        public override GadgetRemovalMethod GetValidRemovalMethodsMask()
        {
            var maske = base.GetValidRemovalMethodsMask();
            return lok != null && lok.Eingeschaltet && HatStrom ? maske & ~GadgetRemovalMethod.EmptyHand : maske;
        }

        protected override void OnAfterLinked()
        {
            base.OnAfterLinked();
            if (TrainCar == null || !TrainCar.IsLoco) return;
            lok = LokPzb.Fuer(TrainCar); lok.Anmelden(this);
            if (geladeneWahl.HasValue) { lok.Wahl = geladeneWahl.Value; lok.Eingeschaltet = geladenEin; geladeneWahl = null; }
        }
        protected override void OnBeforeUnlinked()
        {
            if (lok != null) lok.Abmelden(this);
            lok = null; Still(); base.OnBeforeUnlinked();
        }
        private new void OnDestroy() { if (lok != null) lok.Abmelden(this); lok = null; base.OnDestroy(); }
        private void OnDisable() { Still(); }

        private void Update()
        {
            HebelBewegen(); SchalterBewegen();
            bool an = lok != null && HatStrom && lok.Betriebsbereit;
            for (int i = 0; i < 6; i++) Setzen(i, an && lok.Lampen[i]);
            float laut = Main.Einstellungen.Lautstaerke;
            if (!an || laut <= 0 || Time.timeScale <= 0) { Still(); return; }
            // Bei mehreren Bedienteilen in einer Lok toent nur das erste.
            bool erstes = lok.Geraete.Count > 0 && ReferenceEquals(lok.Geraete[0], this);
            hupe.Ansagen(erstes && lok.Kern.Hupe, lok.Kern.Bremst, laut);
            if (erstes && lok.Beeinflusst && Main.Einstellungen.HinweisTon) { ton.volume = laut; ton.PlayOneShot(Modell.Piep); }
        }

        /// <summary>Hebel folgen Hand, Maus und Tastatur, auch wenn das Geraet stromlos ist.</summary>
        private void HebelBewegen()
        {
            Zurueckstellen(0, befehl); Zurueckstellen(1, frei); Zurueckstellen(2, wachsam);
            bool tastatur = lok != null && Eingabe.Erlaubt(lok.Lok); var e = Main.Einstellungen;
            for (int i = 0; i < 3; i++)
            {
                bool zug = i == 0 ? Befehl || tastatur && e.TasteBefehl.Pressed() : i == 1 ? Frei || tastatur && e.TasteFrei.Pressed() : Wachsam || tastatur && e.TasteWachsam.Pressed();
                if (zug != gezogen[i])
                {
                    gezogen[i] = zug; Klick();
                }
                // Auch bei einem kurzen Klick sichtbar durchziehen, danach federt der Hebel immer in die Ausgangslage zurueck.
                if (zug) untenBis[i] = Time.time + .16f;
                float ziel = Time.time < untenBis[i] ? -Modell.Ruhewinkel : Modell.Ruhewinkel;
                if (hebel[i] == null || winkel[i] == ziel) continue;
                winkel[i] = Mathf.MoveTowards(winkel[i], ziel, 600 * Time.deltaTime);
                hebel[i].localRotation = Quaternion.Euler(winkel[i], 0, 0);
            }
        }

        /// <summary>Knopf, Drehschalter und Umschalter zeigen immer den wirklichen Zustand, auch nach Tastendruck, Menue oder Laden.</summary>
        private void SchalterBewegen()
        {
            float dt = Time.deltaTime;
            // Eingerastet = ein, herausgesprungen = aus.
            float soll = lok != null && lok.Eingeschaltet ? Modell.KappeEin : Modell.KappeAus;
            if (kappe != null && kappeWeg != soll)
            { kappeWeg = Mathf.MoveTowards(kappeWeg, soll, .05f * dt); kappe.localPosition = Modell.KappeOrt + Vector3.right * kappeWeg; }
            soll = Modell.ZugartWinkel[lok == null ? 0 : (int)lok.Wahl];
            if (zugart != null && zugartWinkel != soll)
            { zugartWinkel = Mathf.MoveTowards(zugartWinkel, soll, 500 * dt); zugart.localRotation = Quaternion.Euler(0, 0, -zugartWinkel); }
            soll = Main.Einstellungen.Stimme ? -Modell.UmschalterWinkel : Modell.UmschalterWinkel;
            if (umschalter != null && umschalterWinkel != soll)
            { umschalterWinkel = Mathf.MoveTowards(umschalterWinkel, soll, 500 * dt); umschalter.localRotation = Quaternion.Euler(0, umschalterWinkel, 0); }
        }

        /// <summary>Sicherung am Bildschirm: haelt niemand den Hebel, darf er nicht unten haengen bleiben.</summary>
        private void Zurueckstellen(int i, ButtonBase b)
        {
            // Im Mehrspieler kann ein anderer den Hebel halten, das sieht man hier nicht.
            if (b == null || !b.IsOn || VRManager.IsVREnabled() || Mehrspieler.Verbunden || b.IsGrabbed()) { ohneHand[i] = 0; return; }
            if ((ohneHand[i] += Time.deltaTime) > .3f) { ohneHand[i] = 0; b.Use(); }
        }

        private void Still() { if (hupe != null) hupe.Still(); }

        /// <summary>Gluehlampen gehen nicht schlagartig an und aus, sondern glimmen kurz auf und nach.</summary>
        private void Setzen(int i, bool an)
        {
            if (lampen[i] == null) return;
            glut[i] = Mathf.MoveTowards(glut[i], an ? 1 : 0, Time.deltaTime / (an ? .05f : .11f));
            if (gezeichnet[i] == glut[i]) return;
            gezeichnet[i] = glut[i];
            lampen[i].GetPropertyBlock(block);
            block.SetColor(Leuchten, Color.white * (Main.Einstellungen.Helligkeit * glut[i] * glut[i]));
            lampen[i].SetPropertyBlock(block);
        }
        internal void NeuZeichnen() { for (int i = 0; i < 6; i++) gezeichnet[i] = -1; }

        private ZugartWahl? geladeneWahl;
        private bool geladenEin = true;
        public override void SaveDataRequested(JObject dst)
        {
            base.SaveDataRequested(dst);
            if (lok == null) return;
            dst["pzbZugart"] = (int)lok.Wahl; dst["pzbEin"] = lok.Eingeschaltet;
        }
        public override void SaveDataLoaded(JObject src)
        {
            base.SaveDataLoaded(src);
            int wahl = (int?)src["pzbZugart"] ?? 0;
            var w = wahl >= 0 && wahl <= 3 ? (ZugartWahl)wahl : ZugartWahl.Automatik;
            bool ein = (bool?)src["pzbEin"] ?? true;
            if (lok != null) { lok.Wahl = w; lok.Eingeschaltet = ein; }
            else { geladeneWahl = w; geladenEin = ein; }
        }
    }
}
