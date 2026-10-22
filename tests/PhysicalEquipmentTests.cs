using System;
using System.IO;
using System.Collections.Generic;
using AfterTheKnock;
public static class PhysicalEquipmentTests
{
 static int checks,failures;
 static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
 static GameModel New(){var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();var m=new GameModel(c,Path.Combine(Path.GetTempPath(),"physical-"+Guid.NewGuid().ToString("N")));m.NewGame();m.Perform("tutorial_start");return m;}
 static ActionResult Input(GameModel m,string op,params object[] values){var p=C.Obj("operation",op);for(int i=0;i<values.Length;i+=2)p[(string)values[i]]=values[i+1];return m.Perform("interaction_input",p);}
 public static int Main()
 {
  var m=New();m.Perform("interaction_begin",C.Obj("kind","generator"));Input(m,"isolate");
  Check(!Input(m,"tool","tool","wrench").Ok,"wrench cannot materialize at generator before table pickup");
  Check(!m.Perform("interaction_pickup_wrench",C.Obj("source","generator")).Ok,"pickup requires actual table source");
  foreach(string part in new[]{"left","right"})m.Perform("interaction_toolbox",C.Obj("source","basement_tools","part",part,"value",true));
  foreach(string part in new[]{"lid","tray"})m.Perform("interaction_toolbox",C.Obj("source","basement_tools","part",part,"value",1d));
  Check(m.Perform("interaction_pickup_wrench",C.Obj("source","basement_tools")).Ok&&Input(m,"tool","tool","wrench").Ok,"table pickup lets player install wrench back at generator");
  m.Perform("interaction_cancel");string save=Path.Combine(Path.GetTempPath(),"physical-save-"+Guid.NewGuid().ToString("N")+".json");
  try{m.SaveGame(save);var loaded=New();Check(loaded.LoadGame(save)&&D.B(C.M(loaded.State,"flags"),"generator_wrench_owned"),"picked-up wrench survives save and reload");loaded.Perform("interaction_begin",C.Obj("kind","generator"));Check(Input(loaded,"tool","tool","wrench").Ok,"saved wrench is usable after returning");}finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
  m=New();m.Perform("interaction_begin",C.Obj("kind","radio"));double station=D.F(m.InteractionSnapshot(),"frequency");Input(m,"tune","value",station);
  for(int i=0;i<240;i++)m.Perform("interaction_tick",C.Obj("seconds",.1d));
  Check(D.F(m.InteractionSnapshot(),"stability")>0,"stationary dial retains the clear portions of a drifting report");
  Check(Math.Abs(D.F(m.InteractionSnapshot(),"frequency")-station)>.001,"broadcast frequency drifts mildly");
  m.Perform("interaction_cancel");m=New();m.Perform("interaction_begin",C.Obj("kind","radio"));
  for(int i=0;i<200&&D.S(m.InteractionSnapshot(),"status")!="ready";i++){Input(m,"tune","value",D.F(m.InteractionSnapshot(),"frequency"));m.Perform("interaction_tick",C.Obj("seconds",.1d));}
  Check(D.S(m.InteractionSnapshot(),"status")=="ready","small left and right corrections track the full broadcast");
  m.State["day"]=2;m.State["minute"]=610;
  m.Perform("interaction_begin",C.Obj("kind","neighbor_signal"));Check(Input(m,"pulse","seconds",.65d).Ok&&Input(m,"pulse","seconds",.22d).Ok&&Input(m,"pulse","seconds",.65d).Ok,"rhythm actually taught by guide is accepted");
  m.Perform("interaction_cancel");m=New();m.State["day"]=2;m.State["minute"]=610;m.Perform("interaction_begin",C.Obj("kind","neighbor_signal"));
  Check(Input(m,"pulse","seconds",1.85d).Ok&&Input(m,"pulse","seconds",1.12d).Ok&&Input(m,"pulse","seconds",2.18d).Ok&&D.S(m.InteractionSnapshot(),"status")=="ready","2 1 2 second signal accepts human timing tolerance");
  C.M(m.State,"flags")["opening_profile"]=true;C.M(m.State,"flags")["generator_started"]=true;C.M(m.State,"flags")["opening_neighbor_seen"]=true;double signalFuel=D.F(C.M(m.State,"resources"),"fuel");
  Check(m.Perform("interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id"))).Ok&&D.B(C.M(m.State,"exterior"),"neighbor_signaled")&&D.F(C.M(m.State,"resources"),"fuel")<signalFuel,"real requested physical answer is recorded with visible fuel cost");
  for(int sample=0;sample<9;sample++){m=New();m.Perform("interaction_begin",C.Obj("kind","radio"));double fixedValue=D.F(m.InteractionSnapshot(),"frequency")+(sample-4)*.012d;Input(m,"tune","value",fixedValue);double previous=0;bool monotonic=true;for(int i=0;i<160;i++){m.Perform("interaction_tick",C.Obj("seconds",.1d));double progress=D.F(m.InteractionSnapshot(),"stability");monotonic&=progress>=previous;previous=progress;}Check(monotonic,"recorded broadcast remains cumulative through drift sample "+sample);}
  m=New();m.Perform("interaction_begin",C.Obj("kind","radio"));Input(m,"tune","value",0d);for(int i=0;i<60;i++)m.Perform("interaction_tick",C.Obj("seconds",5d));Check(D.S(m.InteractionSnapshot(),"status")!="ready"&&D.F(m.InteractionSnapshot(),"stability")==0,"long saved intervals do not receive a station with poor signal");
  Console.WriteLine("Physical equipment: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
 }
}

