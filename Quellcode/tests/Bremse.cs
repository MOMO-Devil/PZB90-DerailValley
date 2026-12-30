// Prueft das Zwangsbremsventil am echten Bremscode des Spiels (Harmony-Patch, ohne laufendes Spiel).
using System;using System.IO;using System.Reflection;using System.Runtime.Serialization;
static class B{ const BindingFlags F=(BindingFlags)62;
 static int Main(string[] a){
  AppDomain.CurrentDomain.AssemblyResolve+=(c,n)=>{ for(int i=1;i<a.Length;i++){ var p=Path.Combine(a[i],new AssemblyName(n.Name).Name+".dll"); if(File.Exists(p)) return Assembly.LoadFrom(p);} return null; };
  Assembly L(string n){ for(int i=1;i<a.Length;i++){ var p=Path.Combine(a[i],n); if(File.Exists(p)) return Assembly.LoadFrom(p);} throw new Exception(n); }
  var pzb=Assembly.LoadFrom(Path.GetFullPath(a[0])); var bs=L("DV.BrakeSystem.dll").GetType("DV.Simulation.Brake.BrakeSystem"); var bt=bs.GetField("brakeset",F).FieldType; var h=L("0Harmony.dll").GetType("HarmonyLib.Harmony");
  var v=pzb.GetType("PzbMod.Bremsventil"); v.GetMethod("Einbauen",F).Invoke(null,new[]{Activator.CreateInstance(h,"test")});
  var sim=bs.GetMethod("SimulateTrainBrake",F); int fehler=0;
  foreach(bool selbst in new[]{false,true}) foreach(float hebel in new[]{0f,.3f,1f}){
   object Neu(object set){ var o=FormatterServices.GetUninitializedObject(bs); void S(string n,object w)=>bs.GetField(n,F).SetValue(o,w); S("brakeset",set); S("hasCompressor",true); S("hasTrainBrake",true); S("trainBrakeCutout",true); S("selfLappingController",selbst); S("trainBrakePosition",hebel); S("mainReservoirPressureUnsmoothed",9f); S("mainResVolume",1000f); return o; }
   var satz=FormatterServices.GetUninitializedObject(bt); var dr=bt.GetField("pipePressure",F); dr.SetValue(satz,6f); bt.GetField("pipeVolume",F).SetValue(satz,400f);
   var lok=Neu(satz); var zweite=Neu(satz); double t3=-1; float Druck()=>(float)dr.GetValue(satz);
   v.GetMethod("Stellen",F).Invoke(null,new object[]{lok,true});
   for(int i=0;i<1500;i++){ sim.Invoke(lok,new object[]{.02f}); sim.Invoke(zweite,new object[]{.02f}); if(t3<0&&Druck()<4) t3=i*.02; }
   float unten=Druck(); v.GetMethod("Stellen",F).Invoke(null,new object[]{lok,false});
   for(int i=0;i<3000;i++) sim.Invoke(lok,new object[]{.02f}); float danach=Druck();
   bool ok=unten<1.2f&&t3>=0&&t3<15&&(hebel>0||danach>5.8f); if(!ok)fehler++;
   Console.WriteLine($"{(ok?"ok    ":"FEHLER")} {(selbst?"selbstregelnd":"einfach      ")} Hebel {hebel:0.0}: unter 3 bar nach {t3:0.0} s, am Ende {unten-1:0.0} bar; nach dem Loesen {danach-1:0.0} bar");
  } return fehler; } }
