using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DV.CabControls.Spec;
using DV.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

namespace PzbMod
{
    /// <summary>Laedt Gehaeuse, Texturen, Symbole und Toene aus dem Ordner "Daten".</summary>
    internal static class Modell
    {
        internal static Vector3 Groesse, GehaeuseMitte, GehaeuseGroesse;
        internal static AudioClip Hupe, Zugbeeinflussung, Zwangsbremse, Piep, Klick;
        internal static readonly string[] Hebel = { "Befehl", "Frei", "Wachsam" };
        /// <summary>Hebelwinkel in Ruhe (Spitze oben). Gezogen steht der Hebel um denselben Winkel nach unten.</summary>
        internal static float Ruhewinkel;
        /// <summary>Drehschalter: Automatik, O, M, U. Grad im Uhrzeigersinn, 0 = oben.</summary>
        internal static readonly float[] ZugartWinkel = { -60, -20, 20, 60 };
        internal const float KappeEin = 0, KappeAus = .0035f, UmschalterWinkel = 24;
        internal static Vector3 KappeOrt;
        internal static Sprite Symbol, SymbolLeer;
        private static GameObject vorlage;
        private static Mesh umriss;
        private static bool geladen;

        private static string Datei(string name) { return Path.Combine(Main.Pfad, "Daten", name); }

        internal static void Laden(Transform ablage)
        {
            if (geladen) return;
            Hupe = Ton("hupe.wav"); Zugbeeinflussung = Ton("zugbeeinflussung.wav"); Zwangsbremse = Ton("zwangsbremse.wav"); Piep = Ton("piep.wav"); Klick = Ton("klick.wav");
            Symbol = Bild("symbol.png"); SymbolLeer = Bild("symbol_leer.png");
            var shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("Standard-Shader fehlt");
            var stoffe = new Dictionary<string, Material>
            {
                { "gehaeuse", Stoff(shader, Color.white, 0, .38f) },
                { "kante", Stoff(shader, Color.white, 0, .35f) },
                { "gummi", Stoff(shader, new Color(.035f, .035f, .037f), 0, .15f) },
                { "rot", Stoff(shader, new Color(.62f, .035f, .03f), 0, .6f) },
                { "schild", Stoff(shader, Color.white, 0, .45f) },
                { "metall", Stoff(shader, new Color(.55f, .56f, .58f), .8f, .6f) },
                { "gelb", Stoff(shader, new Color(.90f, .62f, .05f), 0, .55f) },
                { "schwarz", Stoff(shader, new Color(.05f, .05f, .055f), 0, .55f) },
                { "weiss", Stoff(shader, new Color(.82f, .82f, .80f), 0, .55f) },
                { "front", Stoff(shader, Color.white, 0, .35f) },
                { "lampe", Stoff(shader, Color.white, 0, .7f) }
            };
            stoffe["front"].mainTexture = Textur("front.png", true);
            Relief(stoffe["front"], "front_relief.png"); Glanz(stoffe["front"], "front_glanz.png");
            stoffe["kante"].mainTexture = Textur("kante.png", true); Glanz(stoffe["kante"], "kante_glanz.png");
            stoffe["gehaeuse"].mainTexture = Textur("lack.png", true); Relief(stoffe["gehaeuse"], "lack_relief.png");
            stoffe["schild"].mainTexture = Textur("schild.png", true);
            foreach (var name in new[] { "gehaeuse", "kante" })
                foreach (var feld in new[] { "_MainTex", "_BumpMap", "_MetallicGlossMap" }) { var t = stoffe[name].GetTexture(feld); if (t != null) t.wrapMode = TextureWrapMode.Repeat; }
            stoffe["lampe"].mainTexture = Textur("lampen_aus.png", true);
            stoffe["lampe"].SetTexture("_EmissionMap", Textur("lampen_an.png", true));
            stoffe["lampe"].SetColor("_EmissionColor", Color.black);
            stoffe["lampe"].EnableKeyword("_EMISSION");
            stoffe["lampe"].globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

            vorlage = new GameObject("PZB_Modell"); vorlage.SetActive(false); vorlage.transform.SetParent(ablage, false);
            var teile = new List<CombineInstance>();
            using (var r = new BinaryReader(File.OpenRead(Datei("pzb.mesh")), Encoding.UTF8))
            {
                if (r.ReadInt32() != 0x31425A50) throw new InvalidDataException("pzb.mesh");
                Groesse = Vektor(r); GehaeuseMitte = Vektor(r); GehaeuseGroesse = Vektor(r);
                Ruhewinkel = r.ReadSingle();
                int anzahl = r.ReadInt32();
                for (int i = 0; i < anzahl; i++)
                {
                    string name = r.ReadString(), stoff = r.ReadString();
                    var ort = Vektor(r); int n = r.ReadInt32();
                    var punkte = new Vector3[n]; var normalen = new Vector3[n]; var uv = new Vector2[n];
                    for (int k = 0; k < n; k++) { punkte[k] = Vektor(r); normalen[k] = Vektor(r); uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                    var dreiecke = new int[r.ReadInt32()];
                    for (int k = 0; k < dreiecke.Length; k++) dreiecke[k] = r.ReadUInt16();
                    var mesh = new Mesh { name = "PZB_" + name, vertices = punkte, normals = normalen, uv = uv, triangles = dreiecke };
                    mesh.RecalculateBounds(); mesh.RecalculateTangents();
                    // "HebelFrei/Griff" haengt unter dem drehbaren Knoten "HebelFrei".
                    int trenn = name.IndexOf('/'); var eltern = vorlage.transform; var drehung = Quaternion.identity;
                    if (trenn > 0)
                    {
                        string knoten = name.Substring(0, trenn); eltern = vorlage.transform.Find(knoten);
                        // Ruhelage: Hebel oben, Knopf herausgesprungen, Zugart auf Automatik.
                        if (knoten.StartsWith("Hebel")) drehung = Quaternion.Euler(Ruhewinkel, 0, 0);
                        else if (knoten == "Zugart") drehung = Quaternion.Euler(0, 0, -ZugartWinkel[0]);
                        else if (knoten == "Schalter") { KappeOrt = ort; ort += Vector3.right * KappeAus; }
                        if (eltern == null)
                        {
                            eltern = new GameObject(knoten).transform; eltern.SetParent(vorlage.transform, false);
                            eltern.localPosition = ort; eltern.localRotation = drehung;
                        }
                    }
                    var teil = new GameObject(name.Substring(trenn + 1)); teil.transform.SetParent(eltern, false);
                    if (trenn < 0) teil.transform.localPosition = ort;
                    teil.AddComponent<MeshFilter>().sharedMesh = mesh;
                    teil.AddComponent<MeshRenderer>().sharedMaterial = stoffe[stoff];
                    teile.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(ort, drehung, Vector3.one) });
                }
            }
            umriss = new Mesh { name = "PZB_Umriss", indexFormat = IndexFormat.UInt32 };
            umriss.CombineMeshes(teile.ToArray(), true, true); umriss.RecalculateBounds();
            geladen = true;
        }

        internal static GameObject Neu(Transform eltern)
        {
            var g = UnityEngine.Object.Instantiate(vorlage, eltern, false);
            g.name = "PZB_Modell"; g.SetActive(true); return g;
        }
        internal static GameObject Vorschau(Transform eltern, bool sichtbar)
        {
            var wurzel = new GameObject("PZB_Vorschau"); wurzel.transform.SetParent(eltern, false);
            var g = new GameObject("Form"); g.transform.SetParent(wurzel.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = umriss;
            if (sichtbar) g.AddComponent<MeshRenderer>().sharedMaterial = vorlage.GetComponentInChildren<Renderer>(true).sharedMaterial;
            return wurzel;
        }

        /// <summary>
        /// Federhebel. Die Greifzone steht still, nur der sichtbare Hebel kippt. So bleibt der Hebel gezogen,
        /// solange die Maus oder Hand haelt, auch wenn er sich dabei unter dem Zeiger wegbewegt.
        /// </summary>
        internal static void HebelEinbauen(GameObject modell)
        {
            foreach (string name in Hebel)
            {
                var hebel = modell.transform.Find("Hebel" + name);
                var g = new GameObject("Griffzone" + name); g.SetActive(false);
                g.transform.SetParent(modell.transform, false); g.transform.localPosition = hebel.localPosition;
                var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, 0, -.0175f); c.size = new Vector3(.032f, .046f, .032f);
                var b = g.AddComponent<Button>();
                b.colliderGameObjects = new[] { g };
                b.isToggle = true; b.isTogglingBack = true;
                b.pushLocalOffset = Vector3.zero;
                // Eigener Rigidbody: Daran erkennt das Spiel, dass der Klick dem Hebel gilt und nicht dem Abnehmen des Geraets.
                b.createRigidbody = true; b.useJoints = false;
                b.handPosesOverride = new InteractionHandPoses();
                g.AddComponent<HighlightTag>().renderers = hebel.GetComponentsInChildren<Renderer>(true).ToList();
                g.SetActive(true);
            }
        }

        /// <summary>Ausschaltknopf, Zugartschalter und Umschalter Stimme/Ton: ein Klick schaltet jeweils weiter.</summary>
        internal static void SchalterEinbauen(GameObject modell)
        {
            Klickbar(modell, "EinAus", "Schalter", new Vector3(.007f, 0, 0), new Vector3(.016f, .021f, .021f));
            Klickbar(modell, "Zugart", "Zugart", new Vector3(0, 0, -.010f), new Vector3(.028f, .028f, .022f));
            Klickbar(modell, "Ton", "Umschalter", new Vector3(0, 0, -.009f), new Vector3(.024f, .015f, .018f));
        }
        private static void Klickbar(GameObject modell, string name, string knoten, Vector3 mitte, Vector3 groesse)
        {
            var teil = modell.transform.Find(knoten);
            var g = new GameObject("Griffzone" + name); g.SetActive(false);
            g.transform.SetParent(modell.transform, false); g.transform.localPosition = knoten == "Schalter" ? KappeOrt : teil.localPosition;
            var c = g.AddComponent<BoxCollider>(); c.center = mitte; c.size = groesse;
            var b = g.AddComponent<Button>();
            b.colliderGameObjects = new[] { g };
            b.isToggle = false; b.pushLocalOffset = Vector3.zero;
            b.createRigidbody = true; b.useJoints = false;
            b.handPosesOverride = new InteractionHandPoses();
            g.AddComponent<HighlightTag>().renderers = teil.GetComponentsInChildren<Renderer>(true).ToList();
            g.SetActive(true);
        }

        private static void Relief(Material m, string datei)
        {
            m.SetTexture("_BumpMap", Textur(datei, true, true)); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP");
        }
        /// <summary>Rot = Metall, Alpha = Glanz.</summary>
        private static void Glanz(Material m, string datei)
        {
            m.SetTexture("_MetallicGlossMap", Textur(datei, true, true)); m.SetFloat("_GlossMapScale", 1); m.EnableKeyword("_METALLICGLOSSMAP");
        }
        private static Material Stoff(Shader s, Color farbe, float metall, float glanz)
        {
            var m = new Material(s) { color = farbe };
            m.SetFloat("_Metallic", metall); m.SetFloat("_Glossiness", glanz); return m;
        }
        private static Vector3 Vektor(BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
        private static Texture2D Textur(string name, bool mips, bool linear = false)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips, linear) { name = "PZB_" + name, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp };
            if (!ImageConversion.LoadImage(t, File.ReadAllBytes(Datei(name)), true)) throw new InvalidDataException(name);
            return t;
        }
        private static Sprite Bild(string name)
        {
            var t = Textur(name, false);
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        }
        private static AudioClip Ton(string name)
        {
            int rate; var werte = Wav.Lesen(File.ReadAllBytes(Datei(name)), out rate);
            var c = AudioClip.Create("PZB_" + name, werte.Length, 1, rate, false); c.SetData(werte, 0); return c;
        }
    }
}
