using System;
using System.Collections.Generic;

namespace PzbMod
{
    public enum Zugart { O, M, U }
    public enum ZbGrund { Keine, Wachsamkeit, Ueberwachung1000, Ueberwachung500, Magnet2000, Befehl, Befreiung, Hoechstgeschwindigkeit, Stoerschalter }

    /// <summary>
    /// PZB 90 als reine Rechenlogik, ohne Unity. Zahlen, Leuchtmelder, Toene und das Loesen nach
    /// OeBB-Regelwerk 50.02.07 "Anforderungen an das Class B System PZB 90" und DB-Richtlinie 483.0101.
    /// </summary>
    public sealed class PzbCore
    {
        public const double WachsamZeit = 4, UmschaltZeit = 15, Toleranz = 1.5;
        public const double BefehlTempo = 45, RestriktivTempo = 45, StartWeg = 550;
        public const double LoeseTempo = 30, LoeseDruck = 3, HaltFrist = 15;

        private enum Art { Start, Hz1000 }
        private sealed class Ueberwachung
        {
            public Art Art; public double Weg, Zeit;
            /// <summary>Angezeigt wird erst, wenn Wachsam bedient und wieder losgelassen ist.</summary>
            public bool Restriktiv, Befreit, Angezeigt, OhneKurve;
            public double Ende { get { return Art == Art.Start ? StartWeg : 1250; } }
            public double FreiAb { get { return Art == Art.Start ? 0 : 700; } }
        }

        private readonly List<Ueberwachung> liste = new List<Ueberwachung>();
        private bool hz500, hz500Restriktiv;
        private double hz500Weg, hz500Ende;
        private double wachsamRest = -1, langsam, zeit, hupZeit, gelbPause, haltRest = -1;
        private bool warSchnell, wachsamVorher, freiVorher, bestaetigt, loesenBereit, nurImStand, zuSchnell;
        private ZbGrund letzterGrund;

        public Zugart Zugart = Zugart.O;
        public ZbGrund Zwangsbremsung { get; private set; }
        public bool Bremst { get { return Zwangsbremsung != ZbGrund.Keine; } }
        /// <summary>Dauerton bei Zwangsbremsung und gezogenem Hebel, 1 s bei Hoechstgeschwindigkeit und Ende von 500 Hz restriktiv.</summary>
        public bool Hupe { get; private set; }
        /// <summary>Befehl 40 leuchtet ab dem 2000-Hz-Magneten bis zum Loslassen des Hebels.</summary>
        public bool BefehlAktiv { get; private set; }
        public bool WartetAufWachsam { get { return wachsamRest >= 0; } }
        public bool Aktiv500 { get { return hz500; } }

        public static double VMax(Zugart z) { return z == Zugart.O ? 165 : z == Zugart.M ? 125 : 105; }
        public static double V1000(Zugart z) { return z == Zugart.O ? 85 : z == Zugart.M ? 70 : 55; }
        public static double T1000(Zugart z) { return z == Zugart.O ? 23 : z == Zugart.M ? 29 : 38; }
        public static double V500(Zugart z, double weg)
        {
            double a = z == Zugart.O ? 65 : z == Zugart.M ? 50 : 40, b = z == Zugart.O ? 45 : z == Zugart.M ? 35 : 25;
            return Linear(a, b, weg / 153);
        }
        public static double V500Restriktiv(Zugart z, double weg) { return z == Zugart.O ? Linear(45, 25, weg / 153) : 25; }
        private static double Linear(double a, double b, double t) { return t <= 0 ? a : t >= 1 ? b : a + (b - a) * t; }

        /// <summary>Einschalten oder Richtungswechsel: alles vergessen, Startprogramm mit 45 km/h ueber 550 m.</summary>
        public void Neustart(bool startprogramm)
        {
            liste.Clear(); hz500 = hz500Restriktiv = false; wachsamRest = haltRest = -1; langsam = hupZeit = gelbPause = 0;
            warSchnell = bestaetigt = loesenBereit = nurImStand = zuSchnell = false;
            Zwangsbremsung = ZbGrund.Keine; Hupe = BefehlAktiv = false;
            if (startprogramm) liste.Add(NeuesStartprogramm());
        }
        private static Ueberwachung NeuesStartprogramm() { return new Ueberwachung { Art = Art.Start, Restriktiv = true, Angezeigt = true }; }

        public void Magnet1000()
        {
            if (Bremst) return;
            // Nach einer Befreiung laeuft die alte Ueberwachung verdeckt weiter: Dann gilt sofort die niedrige Geschwindigkeit.
            bool verdeckt = false;
            foreach (var u in liste) verdeckt |= u.Befreit && u.Art == Art.Hz1000;
            liste.Add(new Ueberwachung { Art = Art.Hz1000, OhneKurve = verdeckt });
            wachsamRest = WachsamZeit; bestaetigt = false;
        }

        public void Magnet500()
        {
            if (Bremst || hz500) return;
            foreach (var u in liste)
                if (u.Befreit)
                {
                    // Unberechtigt befreit: sofort Zwangsbremsung, danach kurze restriktive 500-Hz-Ueberwachung.
                    hz500 = hz500Restriktiv = true; hz500Weg = 0; hz500Ende = 200;
                    Ausloesen(ZbGrund.Befreiung); return;
                }
            bool restriktiv = false;
            foreach (var u in liste) restriktiv |= u.Restriktiv;
            hz500 = true; hz500Weg = 0; hz500Restriktiv = restriktiv; hz500Ende = 250;
        }

        public void Magnet2000(double kmh, bool befehl)
        {
            if (Bremst) return;
            if (!befehl) { Ausloesen(ZbGrund.Magnet2000); return; }
            BefehlAktiv = true;
            if (kmh > BefehlTempo + Toleranz) Ausloesen(ZbGrund.Befehl);
        }

        /// <summary>Stoerschalter waehrend der Fahrt: Zwangsbremsung bis zum Halt.</summary>
        public void Stoerschalter() { if (!Bremst) Ausloesen(ZbGrund.Stoerschalter); }

        private void Ausloesen(ZbGrund grund)
        {
            Zwangsbremsung = letzterGrund = grund; wachsamRest = haltRest = -1; loesenBereit = BefehlAktiv = false; Hupe = true;
        }

        /// <summary>Aktuell erlaubte Geschwindigkeit in km/h.</summary>
        public double Erlaubt { get { double v; Grenze(out v); return v; } }

        private ZbGrund Grenze(out double v)
        {
            v = VMax(Zugart); var grund = ZbGrund.Hoechstgeschwindigkeit;
            foreach (var u in liste)
            {
                if (u.Befreit) continue;
                double w = Tempo(u);
                if (w < v) { v = w; grund = ZbGrund.Ueberwachung1000; }
            }
            if (hz500)
            {
                double w = hz500Restriktiv ? V500Restriktiv(Zugart, hz500Weg) : V500(Zugart, hz500Weg);
                if (w < v) { v = w; grund = ZbGrund.Ueberwachung500; }
            }
            if (BefehlAktiv && BefehlTempo < v) { v = BefehlTempo; grund = ZbGrund.Befehl; }
            return grund;
        }

        private double Tempo(Ueberwachung u)
        {
            if (u.Restriktiv) return RestriktivTempo;
            double vmax = VMax(Zugart), v2 = V1000(Zugart);
            if (u.OhneKurve || u.Weg >= 700) return v2;
            return Linear(vmax, v2, (u.Zeit - 2.5) / (T1000(Zugart) - 2.5));
        }

        public bool FreiMoeglich
        {
            get
            {
                if (hz500 || Bremst || WartetAufWachsam) return false;
                bool etwas = false;
                foreach (var u in liste)
                {
                    if (u.Befreit) continue;
                    if (u.Weg < u.FreiAb) return false;
                    etwas = true;
                }
                return etwas;
            }
        }

        /// <param name="kmh">Betrag der Geschwindigkeit</param>
        /// <param name="meter">zurueckgelegter Weg seit dem letzten Aufruf</param>
        /// <param name="druck">Hauptluftleitung in bar Ueberdruck</param>
        public void Schritt(double dt, double kmh, double meter, bool wachsam, bool frei, bool befehl, double druck = 0)
        {
            zeit += dt; hupZeit -= dt; gelbPause -= dt;
            bool wachsamFlanke = wachsam != wachsamVorher, freiGedrueckt = frei && !freiVorher, freiLos = !frei && freiVorher;
            wachsamVorher = wachsam; freiVorher = frei;
            if (!befehl) BefehlAktiv = false;

            for (int i = liste.Count - 1; i >= 0; i--)
            {
                var u = liste[i]; u.Weg += meter; u.Zeit += dt;
                if (u.Weg >= u.Ende) liste.RemoveAt(i);
            }
            if (hz500 && (hz500Weg += meter) >= hz500Ende)
            {
                if (hz500Restriktiv && !Bremst) hupZeit = 1;
                hz500 = hz500Restriktiv = false;
            }

            if (Bremst) { Loesen(kmh, druck, frei, freiLos); Hupe = Bremst || frei; return; }

            // Nach dem Loesen muss der Zug innerhalb von 15 s stehen, sonst bremst die PZB erneut bis zum Halt.
            if (haltRest >= 0)
            {
                if (kmh < .5) haltRest = -1;
                else if ((haltRest -= dt) < 0) { nurImStand = true; Ausloesen(letzterGrund); return; }
            }

            // Umschaltkriterium: 15 s unter der Umschaltgeschwindigkeit, nachdem der Zug schneller war.
            double um = hz500 && Zugart == Zugart.O ? Linear(30, 10, hz500Weg / 153) : 10;
            if (kmh > um) { warSchnell = true; langsam = 0; }
            else if (warSchnell && (langsam += dt) >= UmschaltZeit) { Restriktiv(); warSchnell = false; langsam = 0; }

            // Gezogen halten und erst nach dem Magneten loslassen zaehlt auch als Bestaetigung.
            if (wachsamRest >= 0)
            {
                if (wachsamFlanke) { wachsamRest = -1; bestaetigt = true; }
                else if ((wachsamRest -= dt) < 0) { Ausloesen(ZbGrund.Wachsamkeit); return; }
            }
            if (bestaetigt && !wachsam)
            {
                // Erst beim Loslassen leuchtet 1000 Hz. War es schon an, geht es kurz aus.
                bestaetigt = false;
                foreach (var u in liste) { if (u.Angezeigt && u.Art == Art.Hz1000 && u.Weg < 700) gelbPause = .4; u.Angezeigt = true; }
            }
            if (freiGedrueckt && FreiMoeglich) foreach (var u in liste) u.Befreit = true;

            double grenze; var grund = Grenze(out grenze);
            if (grund == ZbGrund.Hoechstgeschwindigkeit)
            {
                bool drueber = kmh > grenze + Toleranz;
                if (drueber && !zuSchnell) hupZeit = 1;
                zuSchnell = drueber;
                if (kmh > grenze + 10) Ausloesen(grund);
            }
            else { zuSchnell = false; if (kmh > grenze + Toleranz) Ausloesen(grund); }
            Hupe = Bremst || wachsam || frei || befehl || hupZeit > 0;
        }

        private void Loesen(double kmh, double druck, bool frei, bool freiLos)
        {
            bool ende;
            if (Zwangsbremsung == ZbGrund.Hoechstgeschwindigkeit) ende = kmh < VMax(Zugart);
            else if (Zwangsbremsung == ZbGrund.Stoerschalter) ende = kmh < .5;
            else
            {
                // Unter 30 km/h und unter 3 bar mit Frei quittieren, wirksam erst beim Loslassen.
                if (frei && (nurImStand ? kmh < .5 : kmh < LoeseTempo) && druck < LoeseDruck) loesenBereit = true;
                ende = loesenBereit && freiLos;
            }
            if (!ende) return;
            var grund = Zwangsbremsung; Zwangsbremsung = ZbGrund.Keine; loesenBereit = nurImStand = false;
            if (grund == ZbGrund.Hoechstgeschwindigkeit || grund == ZbGrund.Stoerschalter) return;
            haltRest = HaltFrist;
            foreach (var u in liste) u.Angezeigt = true;
            Restriktiv();
            if ((grund == ZbGrund.Magnet2000 || grund == ZbGrund.Befehl) && !Startet()) liste.Add(NeuesStartprogramm());
        }

        private bool Startet() { foreach (var u in liste) if (u.Art == Art.Start && !u.Befreit) return true; return false; }

        private void Restriktiv()
        {
            foreach (var u in liste) if (!u.Befreit) u.Restriktiv = true;
            if (hz500 && !hz500Restriktiv) { hz500Restriktiv = true; hz500Ende = hz500Weg <= 100 ? 200 : 250; }
        }

        /// <summary>Leuchtmelder als fertiges An/Aus inklusive Blinktakt: 55, 70, 85, Befehl 40, 500 Hz, 1000 Hz.</summary>
        public void Leuchtmelder(bool[] an)
        {
            bool takt = zeit % 1.0 < .5, ueberwacht = false, restriktiv = hz500 && hz500Restriktiv, gelb = false;
            for (int i = 0; i < 6; i++) an[i] = false;
            if (Bremst && Zwangsbremsung != ZbGrund.Hoechstgeschwindigkeit) { an[4] = an[5] = takt; return; }
            foreach (var u in liste)
            {
                // Das Startprogramm zeigt sich erst nach dem Anfahren.
                if (u.Befreit || !u.Angezeigt || u.Art == Art.Start && u.Weg < 3) continue;
                ueberwacht = true; if (!hz500) restriktiv |= u.Restriktiv;
                if (u.Art == Art.Hz1000 && u.Weg < 700) gelb = true;
            }
            int blau = Zugart == Zugart.U ? 0 : Zugart == Zugart.M ? 1 : 2;
            if (restriktiv) { an[2] = takt; an[1] = !takt; }
            else an[blau] = hz500 || !ueberwacht || takt;
            an[3] = BefehlAktiv;
            an[4] = hz500;
            an[5] = gelb && !hz500 && gelbPause <= 0;
        }

        public string Status
        {
            get
            {
                if (Bremst) return "Zwangsbremsung: " + Text(Zwangsbremsung);
                if (WartetAufWachsam) return "1000 Hz: Wachsam ziehen!";
                if (haltRest >= 0) return "gelöst, in " + haltRest.ToString("0") + " s anhalten!";
                if (hz500) return hz500Restriktiv ? "500 Hz restriktiv" : "500 Hz";
                double rest = -1; bool restriktiv = false, start = false;
                foreach (var u in liste)
                {
                    if (u.Befreit) continue;
                    if (u.Art == Art.Start) start = true;
                    else { rest = Math.Max(rest, 700 - u.Weg); restriktiv |= u.Restriktiv; }
                }
                if (rest > 0) return (restriktiv ? "1000 Hz restriktiv" : "1000 Hz") + ", Frei in " + rest.ToString("0") + " m";
                if (FreiMoeglich) return (start ? "Startprogramm" : restriktiv ? "1000 Hz restriktiv" : "1000 Hz") + ", Frei möglich";
                return "keine Beeinflussung";
            }
        }
        public static string Text(ZbGrund g)
        {
            switch (g)
            {
                case ZbGrund.Wachsamkeit: return "Wachsam nicht gezogen";
                case ZbGrund.Ueberwachung1000: return "zu schnell nach 1000 Hz";
                case ZbGrund.Ueberwachung500: return "zu schnell nach 500 Hz";
                case ZbGrund.Magnet2000: return "Halt zeigendes Signal überfahren";
                case ZbGrund.Befehl: return "zu schnell mit Befehl";
                case ZbGrund.Befreiung: return "zu früh befreit";
                case ZbGrund.Hoechstgeschwindigkeit: return "Höchstgeschwindigkeit überschritten";
                case ZbGrund.Stoerschalter: return "während der Fahrt ausgeschaltet";
                default: return "";
            }
        }
    }

    /// <summary>Uebersetzt Signalbegriffe der Signalpakete in "kuendigt Halt oder Langsamfahrt an".</summary>
    public static class Signalbegriff
    {
        public const int AnkuendigungBis = 70;

        /// <returns>null = unbekannter Begriff, dann entscheidet das naechste Hauptsignal</returns>
        public static bool? Kuendigt(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (id.Contains("NEXT_STOP") || id == "WARNUNG" || id.EndsWith("_W", StringComparison.Ordinal)) return true;
            if (id.Contains("NEXT_RESTRICTED") || id.Contains("NEXT_SLOW")) return true;
            // Schweizer Pakete: ANK_60, NV_A40, N80_A60 ... Ankuendigung mit Geschwindigkeit
            int i = id.StartsWith("ANK_", StringComparison.Ordinal) ? 4 : id.LastIndexOf("_A", StringComparison.Ordinal) is int p && p >= 0 ? p + 2 : -1;
            if (i > 0)
            {
                int v;
                if (int.TryParse(id.Substring(i), out v)) return v <= AnkuendigungBis;
                if (id == "ANK_FAHRT") return false;
            }
            if (id == "CLEAR" || id == "RESTRICTED" || id == "RESTRICTED_ENTRY" || id.StartsWith("STOP", StringComparison.Ordinal)) return false;
            if (id.EndsWith("_E", StringComparison.Ordinal)) return false;
            if (id.Length == 3 && id.StartsWith("FB", StringComparison.Ordinal)) return false;
            return null;
        }
    }
}
