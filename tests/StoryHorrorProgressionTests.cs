using System;using System.Collections.Generic;using System.IO;using System.Linq;using AfterTheKnock;
public static class StoryHorrorProgressionTests
{
 static int checks,failures;static Dictionary<string,object> content;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 static Dictionary<string,object> H(Dictionary<string,object> s)=>C.M(s,"horror_state");
 static GameModel FreshModel()
 {
  var data=D.Clone(content);data["events"]=new List<object>();var m=new GameModel(data,".runtime/no-minutes-fixes-20261018/anomalies/profile");m.NewGame();var s=m.State;
  StoryProgressionSystem.Enable(s,content);C.M(s,"flags")["opening_profile"]=true;C.M(s,"flags")["opening_complete"]=true;C.M(s,"flags")["opening_prologue_finished"]=true;
  s["day"]=2;s["minute"]=480;C.M(s,"flags")["cycle_phase"]="morning";s["visitor"]="";s["pending_event"]=C.Obj();
  H(s)["expires_at"]=C.Now(s)+10000;HorrorSystem.Tick(s,content,false);return m;
 }
 static Dictionary<string,object> Fresh()=>FreshModel().State;
 static void Phase(Dictionary<string,object> s,string phase,int day=2)
 {s["day"]=day;C.M(s,"flags")["cycle_phase"]=phase;s["minute"]=phase=="morning"?480:phase=="evening"?980:1200;HorrorSystem.Tick(s,content,false);}
 static void Solve(Dictionary<string,object> s)
 {HorrorSystem.Apply(s,content,"listen",C.Obj());var a=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).First(x=>D.S(x,"id")==D.S(H(s),"active"));HorrorSystem.Apply(s,content,"countermeasure",C.Obj("method",D.S(a,"method")));}
 static void Progression()
 {
  var s=Fresh();Solve(s);int sequence=D.I(H(s),"sequence");HorrorSystem.Tick(s,content,false);Check(D.S(H(s),"active")=="","resolution cannot respawn in the same calendar part");
  Phase(s,"evening");Check(D.S(H(s),"active")!=""&&D.I(H(s),"sequence")>sequence,"next story part spawns without waiting minutes");
  if(D.S(H(s),"active")=="")return;
  HorrorSystem.Apply(s,content,"listen",C.Obj());string id=D.S(H(s),"active");int missed=D.I(H(s),"missed"),now=C.Now(s);
  var a=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).First(x=>D.S(x,"id")==id);string wrong=D.S(a,"method")=="radio"?"mirror":"radio";
  HorrorSystem.Apply(s,content,"countermeasure",C.Obj("method",wrong));C.M(s,"flags")["story_transition_index"]=99;C.M(s,"mainline_state")["stage"]="another_stage";
  for(int i=0;i<6;i++)HorrorSystem.Tick(s,content,false);
  Check(D.S(H(s),"active")==id&&D.B(H(s),"observed")&&D.I(H(s),"missed")==missed&&C.Now(s)==now,"listening, a wrong guess, tasks and mainline actions preserve the clue and calendar");
  Phase(s,"night");Check(D.I(H(s),"missed")==missed+1&&D.S(H(s),"active")!="","ignored evidence expires once at the next calendar part");
  string stable=Json.Stringify(H(s));for(int i=0;i<5;i++)HorrorSystem.Tick(s,content,false);Check(Json.Stringify(H(s))==stable,"repeated ticks cannot farm encounters or penalties");
 }
 static void Ward()
 {
  var s=Fresh();C.M(s,"resources")["materials"]=3d;HorrorSystem.Apply(s,content,"listen",C.Obj());string id=D.S(H(s),"active");
  string text=HorrorSystem.Apply(s,content,"ward",C.Obj());Check(D.S(H(s),"active")==id&&D.B(H(s),"observed"),"ward retains already heard evidence");
  Check(text.Contains("следующей части суток")&&!text.Contains("часа")&&!text.Contains("часов")&&!text.Contains("минут"),"ward describes its story boundary rather than hours");
  Check(HorrorSystem.Problem(s,content,"ward",C.Obj())!="","ward cannot stack during current part");Solve(s);Phase(s,"evening");
  Check(D.S(H(s),"active")==""&&HorrorSystem.Problem(s,content,"ward",C.Obj())!="","ward protects the entire next story part");
  Phase(s,"night");Check(D.S(H(s),"active")!=""&&HorrorSystem.Problem(s,content,"ward",C.Obj())=="","ward ends at the following actual calendar boundary");
 }
 static void Migration()
 {
  var s=Fresh();foreach(string key in H(s).Keys.Where(k=>k.StartsWith("story_")).ToArray())H(s).Remove(key);
  H(s)["active"]="echo";H(s)["observed"]=true;H(s)["expires_at"]=1;H(s)["sequence"]=17;H(s)["pressure"]=39d;
  HorrorSystem.Initialize(s,content);HorrorSystem.Tick(s,content,false);
  Check(D.S(H(s),"active")=="echo"&&D.B(H(s),"observed")&&D.I(H(s),"sequence")==17&&D.F(H(s),"pressure")==39,"migration preserves an active overdue minute-based clue");
  var restored=D.Map(Json.Parse(Json.Stringify(s)));string before=Json.Stringify(H(restored));HorrorSystem.Initialize(restored,content);HorrorSystem.Tick(restored,content,false);
  Check(Json.Stringify(H(restored))==before,"reload neither loses migrated evidence nor generates rewards");
 }
 static void Deferred()
 {
  foreach(string blocker in new[]{"visitor","pending_event","mainline_operation_active","mainline_host_waiting","ending","opening"})
  {
   var s=Fresh();Solve(s);int sequence=D.I(H(s),"sequence");
   if(blocker=="pending_event")s[blocker]=C.Obj("id","test");else if(blocker=="opening")C.M(s,"flags")["opening_complete"]=false;else if(blocker.StartsWith("mainline_"))C.M(s,"flags")[blocker]=true;else s[blocker]="test";
   Phase(s,"evening");Check(D.S(H(s),"active")==""&&D.I(H(s),"sequence")==sequence,"deferred during "+blocker);
   if(blocker=="pending_event")s[blocker]=C.Obj();else if(blocker=="opening")C.M(s,"flags")["opening_complete"]=true;else if(blocker.StartsWith("mainline_"))C.M(s,"flags")[blocker]=false;else s[blocker]="";
   HorrorSystem.Tick(s,content,false);Check(D.S(H(s),"active")!="","deferred encounter starts after "+blocker+" clears");
  }
 }
 static void IntegratedActionsAndSaves()
 {
  var m=FreshModel();int now=C.Now(m.State);Check(m.Perform("listen").Ok,"real listening action reveals story evidence");
  var a=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).First(x=>D.S(x,"id")==D.S(H(m.State),"active"));
  var solved=m.Perform("countermeasure",C.Obj("method",D.S(a,"method")));Check(solved.Ok&&D.S(H(m.State),"active")==""&&C.Now(m.State)==now,"real solution preserves the calendar and cannot respawn through Success: "+solved.Message);
  m.State["minute"]=980;C.M(m.State,"flags")["cycle_phase"]="evening";
  var reading=m.Perform("clock");Check(reading.Ok&&D.S(H(m.State),"active")!="","ordinary successful actions release a deferred stage encounter: "+reading.Message);
  var heard=m.Perform("listen");Check(heard.Ok,"new evidence remains listenable through the real action path: "+heard.Message);
  string before=Json.Stringify(m.State);Check(!m.Perform("listen").Ok&&Json.Stringify(m.State)==before,"repeated real listening is atomic and cannot farm clues");
  string active=D.S(H(m.State),"active");int sequence=D.I(H(m.State),"sequence"),missed=D.I(H(m.State),"missed");now=C.Now(m.State);
  var vera=C.Npc(m.State,"vera");vera["location"]="kitchen";vera["fatigue"]=10d;vera["health"]=100d;
  var assigned=m.Perform("assign",C.Obj("npc","vera","task","cook","room","kitchen"));var completed=m.Perform("story_advance");
  Check(assigned.Ok&&completed.Ok&&D.S(H(m.State),"active")==active&&D.B(H(m.State),"observed")&&D.I(H(m.State),"sequence")==sequence&&D.I(H(m.State),"missed")==missed&&C.Now(m.State)==now,"real task completion preserves the current anomaly and clue: "+assigned.Message+"; "+completed.Message);
  string path=Path.GetFullPath(".runtime/no-minutes-fixes-20261018/anomalies/story.save.json");
  Check(m.SaveGame(path),"story anomaly saves through SaveStore validation");var loaded=FreshModel();
  before=Json.Stringify(H(m.State));Check(loaded.LoadGame(path)&&Json.Stringify(H(loaded.State))==before,"SaveStore reload retains the exact active clue and stage keys");
  Check(loaded.LoadGame(path)&&Json.Stringify(H(loaded.State))==before,"repeated SaveStore reload cannot farm or expire evidence");
  foreach(string key in H(m.State).Keys.Where(k=>k.StartsWith("story_")).ToArray())H(m.State).Remove(key);
  H(m.State)["expires_at"]=1;Check(m.SaveGame(path)&&loaded.LoadGame(path)&&D.S(H(loaded.State),"active")==D.S(H(m.State),"active")&&D.B(H(loaded.State),"observed"),"real legacy-save migration retains an overdue investigated anomaly");
 }
 public static int Main(){content=GameContent.Load("Assets/StreamingAssets");Progression();Ward();Migration();Deferred();IntegratedActionsAndSaves();Console.WriteLine("Story horror checks: "+checks+"; failures: "+failures);return failures==0?0:1;}
}
