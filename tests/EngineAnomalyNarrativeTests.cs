using System;using System.Collections.Generic;using System.IO;using System.Linq;using AfterTheKnock;
public static class EngineAnomalyNarrativeTests
{
 static int checks,failures;static Dictionary<string,object> content;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 static Dictionary<string,object> H(GameModel m)=>C.M(m.State,"horror_state");
 static GameModel Fresh(bool running,double fuel=5,double condition=70,bool breaker=true)
 {
  var data=D.Clone(content);data["events"]=new List<object>();
  var m=new GameModel(data,".runtime/player-fixes-four-20261018/engine/profile");m.NewGame();
  StoryProgressionSystem.Enable(m.State,data);var f=C.M(m.State,"flags");
  f["opening_profile"]=true;f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["tutorial_active"]=true;f["generator_started"]=running;f["main_breaker_flow"]=true;f["main_breaker_version"]=1;f["main_breaker_lever"]=breaker?1d:0d;f["basement_unlocked"]=true;f["cycle_phase"]="night";
  m.State["day"]=9;m.State["minute"]=1200;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["generator"]=condition;C.M(m.State,"resources")["fuel"]=fuel;
  HorrorSystem.Initialize(m.State,m.Content);H(m)["active"]="second_engine";H(m)["observed"]=false;H(m)["story_started_boundary"]="9:night";
  return m;
 }
 static bool Stopped(string text)=>text.Contains("останов")||text.Contains("молчит");
 static void Scenario(bool running,double fuel,double condition,bool breaker)
 {
  var m=Fresh(running,fuel,condition,breaker);bool audible=running&&fuel>0&&condition>10;
  int now=C.Now(m.State);double generator=D.F(m.State,"generator"),beforeFuel=D.F(C.M(m.State,"resources"),"fuel");
  string label=running+"/"+fuel+"/"+condition+"/breaker:"+breaker;
  var snap=HorrorSystem.Snapshot(m.State,m.Content);
  Check(Stopped(D.S(snap,"hint"))!=audible,"hint matches actual engine operation: "+label);
  var heard=m.Perform("listen");Check(heard.Ok,"real listen succeeds: "+label);
  Check(Stopped(heard.Message)!=audible,"heard evidence matches actual engine operation: "+label);
  Check(D.S(HorrorSystem.Snapshot(m.State,m.Content),"clue")==heard.Message,"card and heard evidence agree: "+label);
  Check(C.L(m.State,"journal").Select(D.Map).Any(x=>D.S(x,"id").StartsWith("house_clue_")&&D.S(x,"text")==heard.Message),"journal records the actual evidence: "+label);
  double pressure=D.F(H(m),"pressure");var wrong=m.Perform("countermeasure",C.Obj("method","radio"));
  Check(wrong.Ok&&D.S(H(m),"active")=="second_engine"&&D.F(H(m),"pressure")>pressure,"wrong choice preserves investigation and penalty: "+label);
  pressure=D.F(H(m),"pressure");var solved=m.Perform("countermeasure",C.Obj("method","generator"));
  Check(solved.Ok&&D.S(H(m),"active")==""&&D.B(C.M(m.State,"flags"),"house_rule_second_engine")&&D.F(H(m),"pressure")<pressure,"correct method preserves resolution and learned rule: "+label);
  Check(Stopped(solved.Message)!=audible,"resolution does not invent an engine shutdown: "+label);
  Check(C.Now(m.State)==now&&D.F(m.State,"generator")==generator&&D.F(C.M(m.State,"resources"),"fuel")==beforeFuel,"investigation preserves the story calendar and engine resources: "+label);
 }
 static void NaturalSpawnAndSave()
 {
  var m=Fresh(true);C.M(m.Content,"horror")["anomalies"]=new List<object>{C.L(C.M(content,"horror"),"anomalies").Select(D.Map).First(a=>D.S(a,"id")=="second_engine")};
  H(m)["active"]="";H(m)["last_anomaly"]="echo";H(m)["story_closed_boundary"]="";H(m)["story_ward_until"]=-1;
  HorrorSystem.Tick(m.State,m.Content,false);
  Check(D.S(H(m),"active")=="second_engine","eligible anomaly spawns with a running engine; no extra time gate");
  Check(C.L(m.State,"log").Select(Convert.ToString).Any(x=>x.EndsWith(" — "+D.S(HorrorSystem.Snapshot(m.State,m.Content),"hint"))),"spawn log uses the same truthful hint as the card");
  Check(m.Perform("listen").Ok,"spawned anomaly is playable");
  string clue=D.S(HorrorSystem.Snapshot(m.State,m.Content),"clue"),path=Path.GetFullPath(".runtime/player-fixes-four-20261018/engine/investigation.save.json");
  Check(m.SaveGame(path),"active investigation saves");var restored=Fresh(true);
  Check(restored.LoadGame(path)&&D.S(HorrorSystem.Snapshot(restored.State,restored.Content),"clue")==clue,"actual clue and consequences survive SaveStore reload");
 }
 static void EvidenceAfterRepair()
 {
  var m=Fresh(true,5,10);C.M(m.State,"flags")["cycle_phase"]="evening";m.State["minute"]=980;H(m)["story_started_boundary"]="9:evening";
  var heard=m.Perform("listen");Check(heard.Ok&&Stopped(heard.Message),"broken engine yields stopped evidence before repair");
  Check(m.Perform("assign",C.Obj("npc","vera","task","repair","room","basement")).Ok,"real repair assignment after investigation");
  Check(m.Perform("story_advance").Ok&&D.F(m.State,"generator")>10,"task-only boundary repairs engine in the same story part");
  Check(D.B(H(m),"observed")&&D.S(HorrorSystem.Snapshot(m.State,m.Content),"clue")==heard.Message,"observed evidence stays consistent with its journal after engine state changes");
  string path=Path.GetFullPath(".runtime/player-fixes-four-20261018/engine/repaired.save.json");Check(m.SaveGame(path),"repaired investigated engine saves");var loaded=Fresh(true);
  Check(loaded.LoadGame(path)&&D.S(HorrorSystem.Snapshot(loaded.State,loaded.Content),"clue")==heard.Message,"reload retains originally heard evidence after repair");
 }
 public static int Main(){content=GameContent.Load("Assets/StreamingAssets");Scenario(true,5,70,true);Scenario(true,5,70,false);Scenario(false,5,70,true);Scenario(true,0,70,true);Scenario(true,5,10,true);NaturalSpawnAndSave();EvidenceAfterRepair();Console.WriteLine("Engine anomaly narrative checks: "+checks+"; failures: "+failures);return failures==0?0:1;}
}
