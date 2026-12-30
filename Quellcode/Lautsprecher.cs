using UnityEngine;

namespace PzbMod
{
    /// <summary>Hupton und Ansagen. Aus PzbGadget herausgeloest, damit Bedienteil und Festeinbau gleich klingen.</summary>
    internal sealed class Lautsprecher
    {
        private readonly AudioSource hupe;
        private float pause;

        internal Lautsprecher(Transform eltern, Vector3 ort, float nah, float weit) { hupe = Quelle(eltern, "PZB_Hupe", ort, nah, weit); }

        internal static AudioSource Quelle(Transform eltern, string name, Vector3 ort, float nah, float weit)
        {
            var o = new GameObject(name); o.transform.SetParent(eltern, false); o.transform.localPosition = ort;
            var q = o.AddComponent<AudioSource>();
            q.playOnAwake = false; q.spatialBlend = 1; q.dopplerLevel = 0; q.minDistance = nah; q.maxDistance = weit;
            if (AudioManager.Instance != null) q.outputAudioMixerGroup = AudioManager.Instance.cabGroup;
            return q;
        }

        /// <summary>Dauerton oder an seiner Stelle "Zugbeeinflussung" bzw. "Zwangsbremse", wiederholt, solange der Anlass besteht.</summary>
        internal void Ansagen(bool dauer, bool bremst, float laut)
        {
            if (hupe == null) return;
            if (laut <= 0 || Time.timeScale <= 0) { Still(); return; }
            hupe.volume = laut;
            bool stimme = Main.Einstellungen.Stimme;
            var clip = !stimme ? Modell.Hupe : bremst ? Modell.Zwangsbremse : Modell.Zugbeeinflussung;
            if (!dauer)
            {
                // Der Ton endet sofort, ein angefangenes Wort wird zu Ende gesprochen.
                pause = 0;
                if (hupe.isPlaying && hupe.clip == Modell.Hupe) hupe.Stop();
                return;
            }
            if (clip == null) return;
            if (hupe.clip != clip) { hupe.Stop(); hupe.clip = clip; hupe.loop = !stimme; pause = 0; }
            if (hupe.isPlaying || (pause -= Time.deltaTime) > 0) return;
            hupe.Play(); pause = .7f;
        }
        internal void Still() { if (hupe != null && hupe.isPlaying) hupe.Stop(); }
    }
}
