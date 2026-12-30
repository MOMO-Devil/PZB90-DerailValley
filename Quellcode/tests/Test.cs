using System;using System.Collections.Generic;using System.IO;using System.Linq;using PzbMod;
static class T{
 static int fail; static void Ok(bool c,string n){ if(!c)fail++; Console.WriteLine((c?"ok   ":"FEHLER ")+n); }
 static void Run(PzbCore p,double sec,double kmh,bool w=false,bool f=false,bool b=false){ for(double t=0;t<sec-1e-9;t+=.02) p.Schritt(.02,kmh,kmh/3.6*.02,w,f,b); }
 static void Meter(PzbCore p,double m,double kmh,bool b=false){ Run(p,m/(kmh/3.6),kmh,false,false,b); }
 static PzbCore Neu(Zugart z,bool start=false){ var p=new PzbCore{Zugart=z}; p.Neustart(start); return p; }
 static void Ack(PzbCore p,double v){ Run(p,.1,v,true); Run(p,.1,v); }
 static bool[] L(PzbCore p){ var a=new bool[6]; p.Leuchtmelder(a); return a; }
 static int Main(string[] args){
  var p=Neu(Zugart.O); Run(p,10,120); Ok(!p.Bremst&&L(p)[2]&&!L(p)[5],"freie Fahrt, 85 leuchtet dauerhaft");
  p=Neu(Zugart.O); p.Magnet1000(); Run(p,3.8,80); Ok(!p.Bremst,"1000 Hz: vor Ablauf von 4 s keine Bremsung"); Run(p,.4,80); Ok(p.Zwangsbremsung==ZbGrund.Wachsamkeit,"1000 Hz ohne Wachsam: Zwangsbremsung nach 4 s");
  Run(p,2,60,false,true); Run(p,.1,60); Ok(p.Bremst,"Frei ueber 30 km/h loest nicht"); var l0=L(p); Run(p,.1,0); Ok(!l0[2]&&l0[4]==l0[5],"Zwangsbremsung: blau dunkel, rot und gelb blinken gemeinsam"); Run(p,.3,0,false,true); Ok(p.Bremst&&p.Hupe,"Frei gezogen: noch nicht geloest, Dauerton"); Run(p,.1,0); Ok(!p.Bremst&&!p.Hupe,"Frei losgelassen: geloest"); Ok(Math.Abs(p.Erlaubt-45)<.01,"danach restriktiv 45");
  p=Neu(Zugart.O); Run(p,1,80,true); p.Magnet1000(); Run(p,.5,80,true); Run(p,5,80); Ok(!p.Bremst,"Wachsam gehalten und nach dem Magneten losgelassen zaehlt");
  p=Neu(Zugart.O); Run(p,1,80,true); p.Magnet1000(); Run(p,6,80,true); Ok(p.Bremst,"dauerhaft gedrueckte Taste zaehlt nicht");
  foreach(var z in new[]{(Zugart.O,165.0,85.0,23.0),(Zugart.M,125,70,29),(Zugart.U,105,55,38)}){
    p=Neu(z.Item1); p.Magnet1000(); Ack(p,30); Ok(Math.Abs(p.Erlaubt-z.Item2)<.01,z.Item1+": Start bei "+z.Item2); Run(p,z.Item4-.2,30); Ok(Math.Abs(p.Erlaubt-z.Item3)<.3,z.Item1+": nach "+z.Item4+" s auf "+z.Item3+" ("+p.Erlaubt.ToString("0.0")+")"); }
  p=Neu(Zugart.O); p.Magnet1000(); Ack(p,100); Run(p,25,100); Ok(p.Zwangsbremsung==ZbGrund.Ueberwachung1000,"100 km/h nach 23 s: Zwangsbremsung");
  p=Neu(Zugart.O); p.Magnet1000(); Ack(p,80); Meter(p,600,80); Ok(L(p)[5],"1000 Hz leuchtet vor 700 m"); Run(p,.1,80,false,true); Ok(p.Erlaubt<=85.1,"Frei vor 700 m wirkungslos"); Run(p,.1,80); Meter(p,120,80); Ok(!L(p)[5]&&p.FreiMoeglich,"nach 700 m dunkel, Frei moeglich"); Run(p,.1,80,false,true); Ok(p.Erlaubt>160,"befreit: Hoechstgeschwindigkeit frei");
  p.Magnet500(); Ok(p.Zwangsbremsung==ZbGrund.Befreiung,"500 Hz innerhalb 1250 m nach Befreiung: Zwangsbremsung");
  p=Neu(Zugart.O); p.Magnet1000(); Ack(p,80); Meter(p,720,80); Run(p,.1,80,false,true); Meter(p,560,80); p.Magnet500(); Ok(!p.Bremst,"500 Hz nach mehr als 1250 m: keine unberechtigte Befreiung"); Ok(Math.Abs(p.Erlaubt-65)<.1,"500 Hz O beginnt bei 65"); 
  p=Neu(Zugart.O); p.Magnet500(); Meter(p,153,40); Ok(Math.Abs(p.Erlaubt-45)<.2,"500 Hz O nach 153 m auf 45"); Ok(L(p)[4]&&L(p)[2],"rot an, blau Dauerlicht"); Run(p,.1,40,false,true); Ok(p.Aktiv500,"Frei in 500 Hz wirkungslos"); Meter(p,100,40); Ok(!p.Aktiv500,"500 Hz endet nach 250 m");
  p=Neu(Zugart.U); p.Magnet500(); Run(p,.1,45); Ok(p.Zwangsbremsung==ZbGrund.Ueberwachung500,"U mit 45 km/h am 500er: Zwangsbremsung");
  p=Neu(Zugart.O); p.Magnet1000(); Ack(p,60); Meter(p,300,60); Run(p,14.8,0); Ok(p.Erlaubt>80,"14.8 s Halt: noch nicht restriktiv"); Run(p,.4,0); Ok(Math.Abs(p.Erlaubt-45)<.01,"15 s Halt: restriktiv 45"); bool a1=L(p)[1],a2=L(p)[2]; Ok(a1!=a2,"70/85 im Wechsel"); Run(p,.5,0); Ok(L(p)[1]!=a1&&L(p)[2]!=a2,"Wechsel nach halber Sekunde");
  p=Neu(Zugart.O); p.Magnet500(); Meter(p,50,30); Run(p,16,0); Ok(Math.Abs(p.Erlaubt-(45-20*50/153.0))<.3,"500 Hz restriktiv O"); Meter(p,145,20); Ok(p.Aktiv500,"kurz: bis 200 m aktiv"); Meter(p,8,20); Ok(!p.Aktiv500,"kurz: Ende bei 200 m");
  p=Neu(Zugart.O); p.Magnet2000(30,false); Run(p,.1,30); Ok(p.Zwangsbremsung==ZbGrund.Magnet2000&&p.Hupe,"2000 Hz ohne Befehl: Zwangsbremsung"); Run(p,.1,0); Run(p,.1,0,false,true); Run(p,.1,0); Ok(!p.Bremst&&Math.Abs(p.Erlaubt-45)<.01,"nach 2000 Hz geloest, 45 km/h");
  p=Neu(Zugart.O); Run(p,.1,40,false,false,true); p.Magnet2000(40,true); Run(p,1,40,false,false,true); Ok(!p.Bremst&&L(p)[3],"2000 Hz mit Befehl und 40 km/h: frei"); Run(p,.1,50,false,false,true); Ok(p.Zwangsbremsung==ZbGrund.Befehl,"mit Befehl ueber 45: Zwangsbremsung");
  p=Neu(Zugart.O,true); Run(p,1,40); Ok(Math.Abs(p.Erlaubt-45)<.01,"Startprogramm 45"); Run(p,.1,40,false,true); Ok(p.Erlaubt>160,"Startprogramm sofort befreibar"); Meter(p,100,40); p.Magnet500(); Ok(p.Zwangsbremsung==ZbGrund.Befreiung,"500 Hz im befreiten Startprogramm: Zwangsbremsung");
  p=Neu(Zugart.O,true); Meter(p,555,40); Ok(p.Erlaubt>160,"Startprogramm endet nach 550 m");
  p=Neu(Zugart.U); Run(p,.1,110); Ok(p.Hupe&&!p.Bremst,"U 110: Hupe"); Run(p,1.1,110); Ok(!p.Hupe,"nach 1 s still"); Run(p,.1,116); Ok(p.Bremst,"U 116: Zwangsbremsung"); Run(p,.1,104); Ok(!p.Bremst,"loest selbst unter 105");
  p=Neu(Zugart.O); p.Magnet1000(); Ack(p,60); Meter(p,400,60); p.Magnet1000(); Ack(p,60); Meter(p,320,60); Ok(!p.FreiMoeglich,"zweiter 1000er sperrt Frei weiter"); Meter(p,400,60); Ok(p.FreiMoeglich,"danach wieder moeglich");

  // Neu: amtliche Anzeige- und Loeseregeln
  p=Neu(Zugart.O); p.Magnet1000(); Run(p,1,80); var l=L(p); Ok(l[2]&&!l[5],"unbestaetigt: 85 Dauerlicht, 1000 Hz dunkel"); Run(p,.5,80,true); Ok(!L(p)[5]&&p.Hupe,"Hebel gezogen: Hupe, 1000 Hz noch dunkel"); Run(p,.1,80); Ok(L(p)[5]&&!p.Hupe,"losgelassen: 1000 Hz leuchtet");
  Meter(p,300,80); p.Magnet1000(); Run(p,.2,80,true); Run(p,.1,80); Ok(!L(p)[5],"zweiter Magnet: 1000 Hz geht kurz aus"); Run(p,.5,80); Ok(L(p)[5],"und wieder an");
  p=Neu(Zugart.O,true); Run(p,1,0); Ok(L(p)[2],"Startprogramm im Stand: 85 Dauerlicht"); Meter(p,10,20); Ok(L(p)[1]!=L(p)[2],"nach dem Anfahren Wechselblinken");
  p=Neu(Zugart.O); Run(p,.1,40,false,false,true); Ok(!L(p)[3],"Befehl gezogen, noch kein Magnet: Befehl 40 dunkel"); p.Magnet2000(40,true); Run(p,.1,40,false,false,true); Ok(L(p)[3],"ab 2000 Hz leuchtet Befehl 40"); Run(p,.1,40); Ok(!L(p)[3],"losgelassen: dunkel");
  p=Neu(Zugart.O); p.Magnet2000(60,false); for(int i=0;i<10;i++) p.Schritt(.02,25,.1,false,true,false,3.5); p.Schritt(.02,25,.1,false,false,false,3.5); Ok(p.Bremst,"ueber 3 bar loest Frei nicht"); Run(p,.2,25,false,true); Run(p,.1,25); Ok(!p.Bremst,"unter 30 km/h und 3 bar geloest"); Run(p,15,20); Ok(p.Bremst,"nach 15 s nicht gehalten: erneute Zwangsbremsung"); Run(p,.2,20,false,true); Run(p,.1,20); Ok(p.Bremst,"dann nur noch im Stand loesbar"); Run(p,.2,0,false,true); Run(p,.1,0); Ok(!p.Bremst,"im Stand geloest");
  p=Neu(Zugart.O); p.Magnet1000(); Ack(p,80); Meter(p,720,80); Run(p,.1,80,false,true); Run(p,.1,80); p.Magnet1000(); Ok(Math.Abs(p.Erlaubt-85)<.01,"1000 Hz nach Befreiung: sofort 85");
  p=Neu(Zugart.M); p.Magnet500(); Meter(p,20,20); Run(p,16,0); Meter(p,179,15); Ok(!p.Hupe,"500 Hz restriktiv laeuft"); Meter(p,3,15); Ok(p.Hupe,"Ende 500 Hz restriktiv: Hupton"); Run(p,1.1,15); Ok(!p.Hupe,"nach 1 s still");
  p=Neu(Zugart.O); p.Stoerschalter(); Run(p,1,50); Ok(p.Bremst,"Stoerschalter in Fahrt bremst"); Run(p,.1,0); Ok(!p.Bremst,"endet von selbst im Stand");
  // Signalbegriffe aus den drei installierten Paketen
  var halt=new HashSet<string>(); int unbekannt=0;
  foreach(var zeile in File.ReadAllLines(args[0])){ var t=zeile.Split('\t'); var r=Signalbegriff.Kuendigt(t[0]); bool erwartet=t[1]=="1"; if(r==null){unbekannt++;Console.WriteLine("  unbekannt: "+t[0]);} else if(r!=erwartet){ fail++; Console.WriteLine("FEHLER Begriff "+t[0]+" -> "+r); } }
  Ok(unbekannt==0,"alle Signalbegriffe erkannt");
  foreach(var d in args.Skip(1)){ int r; var w=Wav.Lesen(File.ReadAllBytes(d),out r); bool sprache=d.Contains("zug")||d.Contains("zwang"); Ok(r==(sprache?22050:44100)&&w.Length>2000,"Ton "+Path.GetFileName(d)+": "+w.Length+" Werte"); }
  Console.WriteLine(fail==0?"ALLE OK":fail+" FEHLER"); return fail; } }
