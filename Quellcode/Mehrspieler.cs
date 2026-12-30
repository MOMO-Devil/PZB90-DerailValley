using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PzbMod
{
    /// <summary>
    /// Fragt die Multiplayer-Mod ueber ihre Schnittstelle (MPAPI), ohne sie vorauszusetzen.
    /// Verbunden heisst: echte Sitzung mit anderen, kein Einzelspieler.
    /// </summary>
    internal static class Mehrspieler
    {
        private static PropertyInfo instanz, verbunden, einzeln, host;
        private static bool gesucht, wert, gast;
        private static float naechstes;

        /// <summary>Mitspieler, aber nicht Host: Die Bremsen rechnet dann ein anderer Rechner.</summary>
        internal static bool Gast { get { return Verbunden && gast; } }
        internal static bool Verbunden
        {
            get
            {
                if (Time.unscaledTime < naechstes) return wert;
                naechstes = Time.unscaledTime + 1; wert = gast = false;
                try
                {
                    if (!gesucht)
                    {
                        gesucht = true;
                        var api = AccessTools.TypeByName("MPAPI.MultiplayerAPI");
                        instanz = api == null ? null : api.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                        verbunden = instanz == null ? null : instanz.PropertyType.GetProperty("IsConnected");
                        einzeln = instanz == null ? null : instanz.PropertyType.GetProperty("IsSinglePlayer");
                        host = instanz == null ? null : instanz.PropertyType.GetProperty("IsHost");
                    }
                    var mp = verbunden == null || einzeln == null ? null : instanz.GetValue(null);
                    if (mp != null) wert = (bool)verbunden.GetValue(mp) && !(bool)einzeln.GetValue(mp);
                    gast = wert && host != null && !(bool)host.GetValue(mp);
                }
                catch (Exception ex) { Main.Fehler("multiplayer", ex); }
                return wert;
            }
        }
    }
}
