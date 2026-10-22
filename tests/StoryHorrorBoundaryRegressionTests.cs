using System;using System.Collections.Generic;using System.IO;using System.Linq;using AfterTheKnock;
public static class StoryHorrorBoundaryRegressionTests
{
 static int checks,failures;static Dictionary<string,object> content;
 static void Check(bool ok,string label){checks++;Console.WriteLine((ok?"PASS: ":"FAIL: ")+label);if(!ok)failures++;}
 static Dictionary<string,object> H(Dictionary<string,object> s)=>C.M(s,"horror_state");
 static GameModel FreshModel(int day,int minute,string phase)
 {
  var m=new GameModel(D.Clone(content),".runtime/player-fixes-three-20261018/ward/unit-profile");m.NewGame();var s=m.State;
  StoryProgressionSystem.Enable(s,content);var f=C.M(s,"flags");f["opening_profile"]=true;f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]=phase;
  s["day"]=day;s["minute"]=minute;s["visitor"]="";s["pending_event"]=C.Obj();s["horror_state"]=C.Obj();HorrorSystem.Initialize(s,content);HorrorSystem.Tick(s,content,false);return m;
 }
 static Dictionary<string,object> Fresh(int day,int minute,string phase)=>FreshModel(day,minute,phase).State;
 static void Phase(Dictionary<string,object> s,int day,int minute,string phase)
 {s["day"]=day;s["minute"]=minute;C.M(s,"flags")["cycle_phase"]=phase;HorrorSystem.Tick(s,content,false);}
 static bool Active(Dictionary<string,object> s)=>D.B(HorrorSystem.Snapshot(s,content),"ward_active");
 static void Cast(Dictionary<string,object> s){HorrorSystem.Apply(s,content,"listen",C.Obj());HorrorSystem.Apply(s,content,"ward",C.Obj());}
 static void AfterMidnight()
 {
  var s=Fresh(14,60,"night");Cast(s);string clue=D.S(H(s),"observed_clue"),id=D.S(H(s),"active");int missed=D.I(H(s),"missed"),now=C.Now(s);
  Check(Active(s)&&D.S(H(s),"active")==id&&D.S(H(s),"observed_clue")==clue,"predawn cast preserves heard clue and protects current night");
  C.M(s,"flags")["story_transition_index"]=999;for(int i=0;i<3;i++)HorrorSystem.Tick(s,content,false);
  Check(Active(s)&&C.Now(s)==now&&D.I(H(s),"missed")==missed,"task-only boundaries cannot age the ward or clue");
  Phase(s,14,480,"morning");Check(Active(s),"predawn ward covers next actual part: morning of same day");
  Phase(s,14,980,"evening");Check(!Active(s)&&HorrorSystem.Problem(s,content,"ward",C.Obj())=="","predawn ward expires at evening of same day");
  Phase(s,14,1200,"night");Phase(s,15,60,"night");Phase(s,15,480,"morning");Check(!Active(s),"expired predawn ward never reactivates on a later morning");
 }
 static void SameNightReturn()
 {
  var s=Fresh(14,1200,"night");Cast(s);string key=D.S(H(s),"story_started_boundary"),clue=D.S(H(s),"observed_clue"),id=D.S(H(s),"active");int missed=D.I(H(s),"missed");
  Phase(s,15,60,"night");Check(Active(s),"predeparture ward survives return during the same real night");
  Check(D.S(H(s),"story_started_boundary")==key&&D.S(H(s),"active")==id&&D.S(H(s),"observed_clue")==clue&&D.I(H(s),"missed")==missed,"midnight rescue return preserves calendar boundary key and heard clue");
  Phase(s,15,480,"morning");Check(Active(s)&&D.I(H(s),"missed")==missed+1,"first actual boundary expires clue once and keeps ward for morning");
  Phase(s,15,980,"evening");Check(!Active(s),"predeparture ward ends at second actual boundary");
 }
 static void V1Migration()
 {
  foreach(string file in new[]{"ward-cast.json","ward-evening.json","ward-reactivation.json"})
  {
   string path="tests/fixtures/ward-boundaries/"+file;Check(File.Exists(path),"required natural v1 fixture exists: "+file);
   var saved=D.Map(Json.Parse(File.ReadAllText(path)));var s=C.M(saved,"state");
   string facts=Json.Stringify(C.M(s,"mainline_state")),resources=Json.Stringify(C.M(s,"resources")),journal=Json.Stringify(C.L(s,"journal"));int now=C.Now(s);
   HorrorSystem.Initialize(s,content);bool expected=file!="ward-evening.json";
   Check(Active(s)==expected,"v1 natural save migrates correct remaining actual parts: "+file);
   Check(D.I(H(s),"story_clock_version")==2&&C.Now(s)==now&&Json.Stringify(C.M(s,"mainline_state"))==facts&&Json.Stringify(C.M(s,"resources"))==resources&&Json.Stringify(C.L(s,"journal"))==journal,"migration preserves minutes, choices, resources and journal: "+file);
   string before=Json.Stringify(s);HorrorSystem.Initialize(s,content);Check(Json.Stringify(s)==before,"v1 migration is idempotent: "+file);
   if(file=="ward-cast.json")
   {
    string clue=D.S(H(s),"observed_clue"),id=D.S(H(s),"active");int missed=D.I(H(s),"missed");HorrorSystem.Tick(s,content,false);
    Check(D.S(H(s),"active")==id&&D.S(H(s),"observed_clue")==clue&&D.I(H(s),"missed")==missed,"v1 predawn boundary migration retains active evidence on load");
   }
  }
  var fallback=Fresh(14,60,"night");H(fallback)["story_clock_version"]=1;H(fallback)["story_ward_until"]=45;fallback["log"]=new List<object>();HorrorSystem.Initialize(fallback,content);
  Phase(fallback,14,480,"morning");Check(Active(fallback),"v1 without cast log conserves identifiable predawn protection");Phase(fallback,14,980,"evening");Check(!Active(fallback),"v1 without cast log does not extend identifiable predawn protection");
 }
 static void SaveStoreMigration()
 {
  var m=FreshModel(14,60,"night");var s=m.State;Cast(s);H(s)["story_clock_version"]=1;H(s)["story_ward_until"]=45;H(s)["story_started_boundary"]="14:night";
  C.L(s,"log").Add("День 14, 01:00 — Вы заклеиваете щели и вкладываете бумажки в дверные рамы.");
  string path=Path.GetFullPath(".runtime/player-fixes-three-20261018/ward/unit-v1.save.json");Check(m.SaveGame(path),"v1 predawn protection and heard clue save through normal validation");
  var loaded=FreshModel(14,60,"night");string clue=D.S(H(s),"observed_clue"),id=D.S(H(s),"active");int now=C.Now(s),missed=D.I(H(s),"missed");
  Check(loaded.LoadGame(path)&&Active(loaded.State)&&D.I(H(loaded.State),"story_ward_until")==42&&C.Now(loaded.State)==now&&D.S(H(loaded.State),"active")==id&&D.S(H(loaded.State),"observed_clue")==clue&&D.I(H(loaded.State),"missed")==missed,"SaveStore v1 load keeps current clue, effects and corrected protection");
  string before=Json.Stringify(H(loaded.State));Check(loaded.LoadGame(path)&&Json.Stringify(H(loaded.State))==before,"repeated v1 SaveStore loads are idempotent");
  string current=Path.GetFullPath(".runtime/player-fixes-three-20261018/ward/unit-v2.save.json");Check(loaded.SaveGame(current)&&loaded.LoadGame(current)&&Json.Stringify(H(loaded.State))==before,"migrated v2 SaveStore roundtrip keeps exact horror state");
  Phase(loaded.State,14,480,"morning");Phase(loaded.State,14,980,"evening");Check(!Active(loaded.State),"SaveStore-migrated predawn ward expires at second actual boundary");
 }
 public static int Main(){content=GameContent.Load("Assets/StreamingAssets");AfterMidnight();SameNightReturn();V1Migration();SaveStoreMigration();Console.WriteLine("Story horror boundary checks: "+checks+"; failures: "+failures);return failures==0?0:1;}
}
