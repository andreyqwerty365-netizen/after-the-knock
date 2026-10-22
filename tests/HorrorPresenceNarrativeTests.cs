using System;using System.Collections.Generic;using System.IO;using System.Linq;using AfterTheKnock;
public static class HorrorPresenceNarrativeTests
{
 static int checks,failures;static Dictionary<string,object> content;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 static Dictionary<string,object> H(GameModel m)=>C.M(m.State,"horror_state");
 static bool Neutral(string text)=>!text.Contains("Вера")&&!text.Contains("Вере")&&!text.Contains("Веры");
 static GameModel Fresh(string status,string room,string id,bool story=true)
 {
  var data=D.Clone(content);data["events"]=new List<object>();var m=new GameModel(data,".runtime/player-fixes-five-20261018/vera/profile");m.NewGame();
  if(story)StoryProgressionSystem.Enable(m.State,data);var f=C.M(m.State,"flags");f["opening_profile"]=true;f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]="night";
  m.State["day"]=4;m.State["minute"]=1200;m.State["visitor"]="";m.State["pending_event"]=C.Obj();
  C.Npc(m.State,"vera")["status"]=status;C.Npc(m.State,"vera")["location"]=room;
  HorrorSystem.Initialize(m.State,data);H(m)["active"]=id;H(m)["observed"]=false;H(m)["story_started_boundary"]="4:night";H(m)["expires_at"]=C.Now(m.State)+150;
  return m;
 }
 static void Investigate(string status,string room,string id,bool story)
 {
  var m=Fresh(status,room,id,story);var a=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).First(x=>D.S(x,"id")==id);
  string label=id+"/"+status+"/"+room+"/story:"+story,person=D.S(C.Npc(m.State,"vera"),"status")+"/"+D.S(C.Npc(m.State,"vera"),"location");int now=C.Now(m.State);double energy=m.Energy,sanity=D.F(m.State,"sanity"),pressure=D.F(H(m),"pressure");
  Check(Neutral(D.S(HorrorSystem.Snapshot(m.State,m.Content),"hint")),"hint never invents Vera's physical presence: "+label);
  var heard=m.Perform("listen");Check(heard.Ok&&Neutral(heard.Message),"real listen never invents Vera's presence or room: "+label+"; "+heard.Message);
  Check(D.S(HorrorSystem.Snapshot(m.State,m.Content),"clue")==heard.Message&&D.S(H(m),"observed_clue")==heard.Message,"listened clue remains the evidence shown on the card: "+label);
  Check(C.L(m.State,"journal").Select(D.Map).Any(x=>D.S(x,"text")==heard.Message),"journal records the same evidence: "+label);
  if(story)Check(m.Energy==energy&&D.F(m.State,"sanity")==sanity&&D.F(H(m),"pressure")==pressure,"listening preserves energy, sanity and pressure: "+label);
  string wrong=D.S(a,"method")=="radio"?"door":"radio";var guessed=m.Perform("countermeasure",C.Obj("method",wrong));
  Check(guessed.Ok&&Neutral(guessed.Message)&&D.S(H(m),"active")==id&&D.B(H(m),"observed")&&D.F(H(m),"pressure")==Math.Min(75,pressure+12),"wrong answer preserves clue, choice and pressure penalty: "+label);
  pressure=D.F(H(m),"pressure");var solved=m.Perform("countermeasure",C.Obj("method",D.S(a,"method")));
  Check(solved.Ok&&Neutral(solved.Message)&&D.S(H(m),"active")==""&&D.B(C.M(m.State,"flags"),"house_rule_"+id)&&D.F(H(m),"pressure")==Math.Max(0,pressure-18),"right answer preserves resolution, rule and pressure reward: "+label);
  Check(person==D.S(C.Npc(m.State,"vera"),"status")+"/"+D.S(C.Npc(m.State,"vera"),"location"),"investigation never relocates or changes Vera: "+label);
  if(story)Check(C.Now(m.State)==now&&m.Energy==energy-2&&D.F(m.State,"sanity")==sanity,"story investigation preserves phase, energy and sanity: "+label);
 }
 static void RiskyEcho(string status,string room)
 {
  var m=Fresh(status,room,"echo");string before=D.S(C.Npc(m.State,"vera"),"status")+"/"+D.S(C.Npc(m.State,"vera"),"location");int now=C.Now(m.State);double energy=m.Energy,sanity=D.F(m.State,"sanity"),pressure=D.F(H(m),"pressure");
  var result=m.Perform("risky_test",C.Obj("test","echo"));
  Check(result.Ok&&Neutral(result.Message),"real risky echo never invents Vera's location: "+status+"/"+room+"; "+result.Message);
  Check(m.Energy==energy-1&&D.F(m.State,"sanity")==sanity-2&&D.F(H(m),"pressure")==Math.Min(75,pressure+5),"risky echo retains 1E, 2 sanity and 5 pressure costs");
  Check(C.Now(m.State)==now&&before==D.S(C.Npc(m.State,"vera"),"status")+"/"+D.S(C.Npc(m.State,"vera"),"location")&&D.B(C.M(m.State,"flags"),"risk_echo"),"risky echo records its hypothesis without moving Vera or time");
 }
 static void OldObservedSave()
 {
  // A self-contained old observation must run even in a clean checkout without audit saves.
  var m=Fresh("resident","kitchen","echo");string historical="Три сухих удара, пауза, ещё один за обоями. Вера показывает на батарейную крышку, но не открывает её за вас.";
  H(m)["observed"]=true;H(m)["observed_clue"]=historical;
  JournalSystem.Add(m.State,"house_clue_"+D.I(H(m),"sequence"),"observation","Лишний удар",historical,"house_sound","echo");
  string path=Path.GetFullPath(".runtime/player-fixes-five-20261018/vera/historical-evidence.save.json");Check(m.SaveGame(path),"independent historical observation saves through normal validation");
  var loaded=Fresh("resident","bedroom","echo");Check(loaded.LoadGame(path),"independent historical observation loads without an external checkpoint");
  Check(D.S(HorrorSystem.Snapshot(loaded.State,loaded.Content),"clue")==historical&&D.S(H(loaded),"observed_clue")==historical,"loading does not rewrite already observed historical evidence");
  Check(C.L(loaded.State,"journal").Select(D.Map).Any(e=>D.S(e,"text")==historical)&&D.S(C.Npc(loaded.State,"vera"),"location")=="kitchen","historical journal and actual saved position are retained");
  Check(loaded.SaveGame(path)&&loaded.LoadGame(path)&&D.S(H(loaded),"observed_clue")==historical,"historical evidence survives repeated SaveStore reload");
 }
 public static int Main()
 {
  content=GameContent.Load("Assets/StreamingAssets");
  foreach(var pair in new[]{new[]{"away","pharmacy"},new[]{"resident","kitchen"},new[]{"resident","bedroom"},new[]{"isolated","storage"},new[]{"dead","outside"}})
  {
   foreach(string id in new[]{"echo","breath","reflection"})foreach(bool story in new[]{true,false})Investigate(pair[0],pair[1],id,story);
   RiskyEcho(pair[0],pair[1]);
  }
  foreach(string id in new[]{"echo","breath","reflection"})
  {
   var m=Fresh("resident","kitchen",id);string line=D.S(CharacterStorySystem.ContextualFallback(m.State,m.Content,"vera"),"opening");
   Check(!line.Contains("батарейный отсек")&&!line.Contains("видеть зеркала"),"fallback response does not put radio or mirror beside Vera in the kitchen: "+id);
  }
  OldObservedSave();Console.WriteLine("Horror presence narrative: "+checks+" checks; "+failures+" failures");return failures==0?0:1;
 }
}
