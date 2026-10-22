using System;using System.Collections.Generic;using System.IO;using System.Linq;using AfterTheKnock;
public static class HorrorPhysicalResponseTests
{
 static int checks,failures;static Dictionary<string,object> content;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 static GameModel Fresh(string id)
 {
  var data=D.Clone(content);data["events"]=new List<object>();var m=new GameModel(data,".runtime/player-fixes-six-20261018/horror/profile");m.NewGame();var s=m.State;var f=C.M(s,"flags");
  f["opening_profile"]=true;f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["basement_unlocked"]=true;StoryProgressionSystem.Enable(s,data);
  s["day"]=9;s["minute"]=480;f["cycle_phase"]="morning";f["energy"]=10d;s["visitor"]="";s["pending_event"]=C.Obj();
  HorrorSystem.Initialize(s,data);var h=C.M(s,"horror_state");h["active"]=id;h["observed"]=true;h["pressure"]=30d;h["story_started_boundary"]="9:morning";return m;
 }
 static void Mirror()
 {
  var m=Fresh("reflection");Check(m.Perform("countermeasure",C.Obj("method","mirror")).Ok,"mirror countermeasure succeeds");
  Check(D.B(m.MirrorSnapshot(),"covered")&&D.B(C.M(m.State,"flags"),"opening_mirror_covered"),"successful mirror response covers the same physical mirror as the towel action");
  string path=Path.GetFullPath(".runtime/player-fixes-six-20261018/horror/mirror.save.json");
  var loaded=Fresh("echo");Check(m.SaveGame(path)&&loaded.LoadGame(path)&&D.B(loaded.MirrorSnapshot(),"covered"),"physical mirror cover survives SaveStore reload");
  Check(loaded.Perform("opening_uncover").Ok&&!D.B(loaded.MirrorSnapshot(),"covered"),"existing towel removal still restores the mirror");
  m=Fresh("echo");m.Perform("countermeasure",C.Obj("method","mirror"));Check(!D.B(m.MirrorSnapshot(),"covered"),"wrong mirror hypothesis does not claim a successful physical countermeasure");
 }
 static void CostsAndEffects()
 {
  foreach(string id in new[]{"water_voice","second_engine"})
  {
   var m=Fresh(id);string method=id=="water_voice"?"pump":"generator";string wrong=method=="pump"?"generator":"pump";int now=C.Now(m.State);
   Check(m.Perform("countermeasure",C.Obj("method",wrong)).Ok&&D.F(C.M(m.State,"flags"),"energy")==9&&D.S(C.M(m.State,"horror_state"),"active")==id&&D.F(C.M(m.State,"horror_state"),"pressure")==42,"wrong physical test spends one energy and retains evidence: "+id);
   Check(m.Perform("countermeasure",C.Obj("method",method)).Ok&&D.F(C.M(m.State,"flags"),"energy")==8&&D.S(C.M(m.State,"horror_state"),"active")==""&&D.B(C.M(m.State,"flags"),"house_rule_"+id)&&D.F(C.M(m.State,"horror_state"),"pressure")==24&&C.Now(m.State)==now,"right physical test spends one energy, resolves, records a rule and preserves calendar: "+id);
   Check(C.L(m.State,"journal").Select(D.Map).Any(e=>D.S(e,"id")=="house_rule_"+id),"learned physical rule remains in journal: "+id);
  }
 }
 static void HonestHints()
 {
  var m=Fresh("echo");C.M(m.State,"flags")["mainline_enabled"]=true;string hint=D.S(HorrorSystem.Snapshot(m.State,m.Content),"rule_hint");
  Check(hint.Contains("тревог")&&hint.Contains("журнал")&&!hint.Contains("новые решения"),"mainline explains actual pressure and journal effects without promising disabled event choices");
  C.M(m.State,"flags")["mainline_enabled"]=false;hint=D.S(HorrorSystem.Snapshot(m.State,m.Content),"rule_hint");Check(hint.Contains("новые решения"),"legacy mode retains its real event-choice promise");
 }
 public static int Main(){content=GameContent.Load("Assets/StreamingAssets");Mirror();CostsAndEffects();HonestHints();Console.WriteLine("Horror physical response checks: "+checks+"; failures: "+failures);return failures==0?0:1;}
}
