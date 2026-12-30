using System;
using System.Collections.Generic;
using System.Linq;
using custom_item_mod;
using DV.CabControls.Spec;
using DV.Customization;
using DV.Customization.Gadgets;
using DV.Items;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace PzbMod
{
    public sealed class Einstellungen : UnityModManager.ModSettings
    {
        public KeyBinding TasteWachsam = new KeyBinding { keyCode = KeyCode.PageDown };
        public KeyBinding TasteFrei = new KeyBinding { keyCode = KeyCode.End };
        public KeyBinding TasteBefehl = new KeyBinding { keyCode = KeyCode.Delete };
        public KeyBinding TasteZugart = new KeyBinding { keyCode = KeyCode.PageDown, modifiers = 2 };
        public KeyBinding TasteEinAus = new KeyBinding { keyCode = KeyCode.End, modifiers = 2 };
        public bool Startprogramm = true, Magnet500 = true, AlteSignale = true;
        /// <summary>Stimme ("Zugbeeinflussung", "Zwangsbremse") oder Hupton. Schalter am Geraet oder Menue.</summary>
        public bool Stimme = true;
        public bool HinweisTon = false, StoerschalterBremst = false;
        public bool Rangiersignale = false, Einblendung = false, F4Feld = true;
        /// <summary>Lage des Bedienfelds im F4-Menue, als Anteil des Bildschirms.</summary>
        public float F4X = .985f, F4Y = .45f;
        public float Lautstaerke = 1, Helligkeit = 1.6f;
        public override void Save(UnityModManager.ModEntry entry) { Save(this, entry); }
    }

    public static class Main
    {
        internal static UnityModManager.ModEntry Eintrag;
        internal static Einstellungen Einstellungen;
        internal static string Pfad;
        private static GameObject ablage;
        private static readonly HashSet<string> gemeldet = new HashSet<string>();

        public static bool Load(UnityModManager.ModEntry entry)
        {
            Eintrag = entry; Pfad = entry.Path;
            Einstellungen = UnityModManager.ModSettings.Load<Einstellungen>(entry) ?? new Einstellungen();
            entry.OnGUI = Oberflaeche;
            entry.OnSaveGUI = e => Einstellungen.Save(e);
            entry.OnUpdate = (e, dt) => Tasten();
            entry.OnFixedGUI = e => { Einblendung(); if (!UnloadWatcher.isUnloading) F4Feld.Zeichnen(Aktuell()); };
            try
            {
                ablage = new GameObject("PZB_Ablage"); ablage.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(ablage);
                CustomGadgetBaseMap.RegisterGadgetImplementation(typeof(PzbVorlage), typeof(PzbGadget), Einrichten);
                var harmony = new Harmony(entry.Info.Id);
                Bremsventil.Einbauen(harmony);
                Festeinbau.Einbauen(harmony);
                harmony.Patch(AccessTools.Method(typeof(ItemModsFinder), "InitializeItems"),
                    postfix: new HarmonyMethod(typeof(Main), nameof(Registrieren)));
                return true;
            }
            catch (Exception ex) { Fehler("laden", ex); return false; }
        }

        private static void Einrichten(custom_item_components.GadgetBase quelle, ref GadgetBase ziel)
        {
            Setzen(ziel, "requirements", new TrainCarCustomization.TrainCarCustomizerBase.TrainCarRequirements
            {
                trainCarPresence = TrainCarCustomization.TrainCarCustomizerBase.CustomizerTrainCarRequirements.RequireInterior,
                baseControls = true, cabin = true,
                simPorts = new TrainCarCustomization.TrainCarCustomizerBase.TrainCarRequirements.PortRequirement[0]
            });
            // Ohne Loeten: Strom kommt ueber die Bordelektronik, bei Loks ohne Elektronik ist das Geraet immer an.
            Setzen(ziel, "requireSoldering", false);
            // In VR soll der Griff an einen Hebel nicht das ganze Geraet abnehmen.
            Setzen(ziel, "vrIgnoreColliders", ziel.GetComponentsInChildren<Collider>(true).Where(c => c.name.StartsWith("Griffzone")).ToArray());
        }
        private static void Setzen(object ziel, string feld, object wert)
        {
            var f = AccessTools.Field(ziel.GetType(), feld);
            if (f == null) throw new MissingFieldException(ziel.GetType().FullName, feld);
            f.SetValue(ziel, wert);
        }

        /// <summary>Laeuft bei jedem Laden eines Spielstands, nachdem Custom Item Mod seine Liste neu aufgebaut hat.</summary>
        private static void Registrieren()
        {
            try
            {
                Modell.Laden(ablage.transform);
                var alt = ablage.transform.Find("PZB_Artikel");
                if (alt != null) UnityEngine.Object.Destroy(alt.gameObject);
                var wurzel = new GameObject("PZB_Artikel"); wurzel.SetActive(false); wurzel.transform.SetParent(ablage.transform, false);
                var g = Modell.Groesse; const string schluessel = "pzb90_bedienteil_v1";

                var artikel = Neu(schluessel, wurzel);
                artikel.AddComponent<Rigidbody>().mass = 1.5f;
                Modell.Neu(artikel.transform);
                artikel.AddComponent<BoxCollider>().size = g;
                var hand = artikel.AddComponent<FovBasedNonVRGrabAnchor>();
                hand.localPosition = new Vector3(.16f, -.025f, 0);
                hand.fovRotationXOffset = AnimationCurve.Linear(30, 0, 120, 0);
                hand.fovDistanceOffset = AnimationCurve.Linear(30, .25f, 120, 0);
                foreach (int seite in new[] { -1, 1 })
                {
                    var griff = new GameObject(seite < 0 ? "[left anchor]" : "[right anchor]").transform;
                    griff.SetParent(artikel.transform, false); griff.localPosition = new Vector3(seite * g.x / 2, 0, 0);
                }

                var geraet = Neu(schluessel + "_gadget", wurzel);
                var modell = Modell.Neu(geraet.transform);
                // Das Gehaeuse endet an der Frontplatte, sonst faengt es die Klicks auf die Hebel ab.
                var c = geraet.AddComponent<BoxCollider>(); c.center = Modell.GehaeuseMitte; c.size = Modell.GehaeuseGroesse;
                Modell.HebelEinbauen(modell); Modell.SchalterEinbauen(modell);
                var vorlage = geraet.AddComponent<PzbVorlage>();
                vorlage.boundsCenter = Vector3.zero; vorlage.boundsSize = g;
                vorlage.highlightMeshes = Modell.Vorschau(geraet.transform, false).GetComponentsInChildren<MeshFilter>(true);
                // Frei platzierbar wie das R.A.T.-Tablet, ohne Halterung. 3 = mit dem Werkzeug (1) oder von Hand (2) abnehmbar.
                vorlage.removalMethod = (custom_item_components.GadgetBase.GadgetRemovalMethod)3;
                vorlage.requiredMountPoints = 0;
                artikel.AddComponent<custom_item_components.GadgetItem>().gadget = vorlage;

                // Im Regal liegt das Geraet mit der Front nach oben, Vorderkante bei z = 0.
                var regal = Neu(schluessel + "_regal", wurzel);
                var ausstellung = Modell.Neu(regal.transform);
                ausstellung.transform.localRotation = Quaternion.Euler(90, 180, 0);
                ausstellung.transform.localPosition = new Vector3(0, g.z / 2, -g.y / 2 - .01f);
                regal.SetActive(true);

                var item = new CustomItem(new CustomItemInfo
                {
                    Name = schluessel, Price = 15000, Amount = 20,
                    Description = "Punktförmige Zugbeeinflussung mit Hebeln für Befehl, Frei und Wachsam, Zugartschalter und Sprachausgabe. Überwacht 1000, 500 und 2000 Hz an den Signalen und bremst, wenn du es nicht tust. Lässt sich in der Lok auf jede Fläche setzen, ohne Halterung.",
                    ShelfBounds = new Vector3(g.x + .02f, g.y + .02f, g.z), PreviewRotation = new Vector3(90, 0, 0)
                }, artikel, Modell.Symbol, Modell.SymbolLeer, regal);
                item.Name = "PZB 90 Bedienteil";
                item.ShopData.shelfItem.height = g.z;
                var teil = item.ItemPrefab.GetComponent<DV.Customization.Gadgets.GadgetItem>();
                Setzen(teil, "onlyPlaceInOneAxis", true); Setzen(teil, "placingAxis", Vector3.back); Setzen(teil, "placingUp", Vector3.up);
                item.ItemPrefab.transform.parent.SetParent(wurzel.transform, false);
                item.ItemPrefab.GetComponent<Item>().rigidbodyMass = 1.5f;
                item.ItemSpec.PreviewBounds = new Bounds(Vector3.zero, g);
                item.ItemSpec.PreviewPrefab = Modell.Vorschau(wurzel.transform, true);
                item.ItemPrefab.SetActive(true); geraet.SetActive(true);
                ItemModsFinder.CustomItems.Add(item);
                Log("PZB 90 Bedienteil steht im Shop.");
            }
            catch (Exception ex) { Fehler("registrieren", ex); }
        }
        private static GameObject Neu(string name, GameObject eltern)
        {
            var o = new GameObject(name); o.SetActive(false); o.transform.SetParent(eltern.transform, false); return o;
        }

        private static LokPzb Aktuell()
        {
            var lok = PlayerManager.Car;
            return lok == null ? null : LokPzb.Alle.FirstOrDefault(p => p != null && p.Lok == lok && p.Geraete.Count > 0);
        }
        private static void Tasten()
        {
            bool zugart = Einstellungen.TasteZugart.Down(), schalter = Einstellungen.TasteEinAus.Down();
            if (!zugart && !schalter) return;
            var p = Aktuell();
            if (p == null || !Eingabe.Erlaubt(p.Lok)) return;
            if (zugart) p.ZugartWeiter(); else p.Umschalten();
        }

        private static string Anzeige(LokPzb p)
        {
            if (!p.Betriebsbereit) return p.Eingeschaltet ? "PZB: kein Strom" : "PZB: ausgeschaltet";
            if (!p.AnDerSpitze && !p.Kern.Bremst) return "PZB: unwirksam, Lok führt nicht";
            return "PZB " + p.Kern.Zugart + "  |  " + p.Kern.Erlaubt.ToString("0") + " km/h  |  " + p.Kern.Status;
        }
        private static GUIStyle stil;
        private static void Einblendung()
        {
            if (!Einstellungen.Einblendung || UnloadWatcher.isUnloading) return;
            var p = Aktuell();
            if (p == null) return;
            if (stil == null) stil = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width / 2f - 260, 12, 520, 30), Anzeige(p), stil);
        }

        private static void Oberflaeche(UnityModManager.ModEntry entry)
        {
            var e = Einstellungen; var p = Aktuell();
            GUILayout.Label(p == null ? "Keine PZB in der Lok, in der du stehst." : Anzeige(p) + "  |  Zugart " + p.Wahl + ", Bremshundertstel " + p.Bremshundertstel.ToString("0"));
            Taste(e.TasteWachsam, "Wachsam"); Taste(e.TasteFrei, "Frei"); Taste(e.TasteBefehl, "Befehl (halten)");
            Taste(e.TasteZugart, "Zugart wechseln: Automatik, O, M, U"); Taste(e.TasteEinAus, "PZB ein/aus");
            GUILayout.BeginHorizontal(); GUILayout.Label("Ansage", GUILayout.Width(300));
            e.Stimme = GUILayout.Toolbar(e.Stimme ? 0 : 1, new[] { "Stimme", "Ton" }, GUILayout.Width(200)) == 0; GUILayout.EndHorizontal();
            e.Startprogramm = GUILayout.Toggle(e.Startprogramm, " Startprogramm: nach Einschalten und Richtungswechsel 45 km/h, bis du Frei ziehst");
            e.Magnet500 = GUILayout.Toggle(e.Magnet500, " 500-Hz-Magnet 250 m vor Halt zeigenden Hauptsignalen");
            e.Rangiersignale = GUILayout.Toggle(e.Rangiersignale, " 2000 Hz auch an Rangiersignalen");
            e.AlteSignale = GUILayout.Toggle(e.AlteSignale, " Auch an alten Signalen (Formsignale)");
            e.HinweisTon = GUILayout.Toggle(e.HinweisTon, " Hilfe: kurzer Piep bei jeder Beeinflussung (im Original stumm)");
            e.StoerschalterBremst = GUILayout.Toggle(e.StoerschalterBremst, " Ausschalten über 5 km/h löst eine Zwangsbremsung bis zum Halt aus (wie im Original)");
            e.Einblendung = GUILayout.Toggle(e.Einblendung, " Erlaubte Geschwindigkeit und Zustand oben einblenden");
            e.F4Feld = GUILayout.Toggle(e.F4Feld, " Bedienfeld im F4-Menü: Leuchtmelder, Befehl, Frei, Wachsam, Ein/Aus und Zugart");
            e.Lautstaerke = Regler("Lautstärke", e.Lautstaerke, 0, 1);
            float hell = Regler("Helligkeit der Leuchtmelder", e.Helligkeit, .3f, 4);
            if (hell != e.Helligkeit) { e.Helligkeit = hell; foreach (var l in LokPzb.Alle) foreach (var g in l.Geraete.OfType<PzbGadget>()) if (g != null) g.NeuZeichnen(); }
        }
        /// <summary>Schaut in der Tastenbelegung des Spiels nach, damit z. B. Bild ab nicht zusaetzlich etwas anderes bedient.</summary>
        private static bool Belegt(KeyBinding taste)
        {
            if (taste.modifiers != 0 || taste.keyCode == KeyCode.None || !Rewired.ReInput.isReady) return false;
            try
            {
                foreach (var karte in DV.Interaction.Inputs.InputManager.NewPlayer.controllers.maps.GetAllMaps())
                    if (karte.controllerType == Rewired.ControllerType.Keyboard)
                        foreach (var b in karte.AllMaps) if (b.keyCode == taste.keyCode) return true;
            }
            catch (Exception ex) { Fehler("tasten", ex); }
            return false;
        }
        private static void Taste(KeyBinding taste, string name)
        {
            GUILayout.BeginHorizontal(); GUILayout.Label(name, GUILayout.Width(300));
            UnityModManager.UI.DrawKeybindingSmart(taste, name, (GUIStyle)null, GUILayout.ExpandWidth(false));
            if (Belegt(taste)) GUILayout.Label("  Achtung: Diese Taste ist im Spiel auch belegt.");
            GUILayout.EndHorizontal();
        }
        private static float Regler(string name, float wert, float von, float bis)
        {
            GUILayout.Label(name + ": " + wert.ToString("0.0")); return GUILayout.HorizontalSlider(wert, von, bis, GUILayout.Width(300));
        }

        internal static void Log(string text) { if (Eintrag != null) Eintrag.Logger.Log(text); }
        internal static void Fehler(string stelle, Exception ex) { if (gemeldet.Add(stelle)) Eintrag.Logger.Error(stelle + ": " + ex); }
    }
}
