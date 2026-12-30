using System;
using System.IO;

namespace PzbMod
{
    internal static class Wav
    {
        /// <summary>PCM, 16 Bit, mono. Liest nur den data-Block, denn dahinter koennen Zusatzbloecke wie ein Herkunftsvermerk stehen.</summary>
        internal static float[] Lesen(byte[] b, out int rate)
        {
            rate = 0;
            for (int i = 12; i + 8 <= b.Length;)
            {
                int kennung = BitConverter.ToInt32(b, i), n = BitConverter.ToInt32(b, i + 4);
                if (n < 0 || i + 8 + n > b.Length) break;
                if (kennung == 0x20746D66) rate = BitConverter.ToInt32(b, i + 12);      // "fmt "
                else if (kennung == 0x61746164 && rate > 0)                             // "data"
                {
                    var werte = new float[n / 2];
                    for (int k = 0; k < werte.Length; k++) werte[k] = BitConverter.ToInt16(b, i + 8 + k * 2) / 32768f;
                    return werte;
                }
                i += 8 + n + (n & 1);
            }
            throw new InvalidDataException("Keine brauchbare WAV-Datei");
        }
    }
}
