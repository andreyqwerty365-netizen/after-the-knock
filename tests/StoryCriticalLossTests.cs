using System;using System.Collections.Generic;using System.Linq;using AfterTheKnock;
public static class StoryCriticalLossTests
{
 static int checks,failures,serial;
 static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
 static GameModel Fresh(string stage="rescue_ready")
 {
  var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/no-minutes-fixes-20261018/critical/profile-"+(++serial));m.NewGame();
  Check(m.Perform("opening_start",C.Obj("manual_cycle",true,"story_progression",true)).Ok,"start story opening");Check(m.Perform("mainline_start").Ok,"start mainline");
  C.M(m.State,"flags")["opening_complete"]=true;C.M(m.State,"mainline_state")["stage"]=stage;return m;
 }
 public static int Main()
 {
  var m=Fresh();var nina=C.Npc(m.State,"nina");nina["health"]=0d;nina["status"]="dead";
  int day=D.I(m.State,"day"),minute=D.I(m.State,"minute");double stock=D.F(C.M(m.State,"resources"),"food");
  Check(m.Perform("clock").Ok,"an ordinary inspection resolves old stuck state");
  Check(D.S(m.State,"ending")=="house_lost"&&D.S(m.State,"ending_text").Contains("Нина"),"unrecoverable mandatory death gives explicit named loss instead of an active deadlock");
  Check(D.S(nina,"status")=="dead"&&D.F(nina,"health")==0&&D.I(m.State,"day")==day&&D.I(m.State,"minute")==minute&&D.F(C.M(m.State,"resources"),"food")==stock,"loss preserves the death, calendar and supplies");
  Check(!m.Perform("story_advance").Ok,"loss prevents further campaign actions");
  string path=".runtime/no-minutes-fixes-20261018/critical/ended.json";Check(m.SaveGame(path),"loss save validates");var reload=Fresh();Check(reload.LoadGame(path)&&D.S(reload.State,"ending")=="house_lost","explicit loss survives reload");
  var old=Fresh();C.Npc(old.State,"nina")["status"]="dead";C.Npc(old.State,"nina")["health"]=0d;
  string oldPath=".runtime/no-minutes-fixes-20261018/critical/old-stuck.json";Check(old.SaveGame(oldPath),"old stuck state remains readable");
  var migrated=Fresh();Check(migrated.LoadGame(oldPath)&&D.S(migrated.State,"ending")=="house_lost","loading an existing deadlocked save resolves it immediately");
  var healthy=Fresh();C.Npc(healthy.State,"nina")["health"]=1d;C.Npc(healthy.State,"nina")["status"]="resident";healthy.Perform("clock");Check(D.S(healthy.State,"ending")=="","weak but living participant still has a recovery route");
  var optional=Fresh("upper_route");C.Npc(optional.State,"pavel")["status"]="dead";C.Npc(optional.State,"pavel")["health"]=0d;optional.Perform("clock");Check(D.S(optional.State,"ending")=="","unrelated death does not arbitrarily end a stage");
  var alternative=Fresh();var stage=MainlineSystem.Stage(alternative.State,alternative.Content);C.L(stage,"actions").Add(C.Obj("id","surviving_alternative","residents",new List<object>{"lev"}));C.Npc(alternative.State,"nina")["status"]="dead";C.Npc(alternative.State,"nina")["health"]=0d;alternative.Perform("clock");Check(D.S(alternative.State,"ending")=="","an authored surviving alternative is preserved");
  Console.WriteLine("Critical story loss: "+checks+" checks; "+failures+" failures");return failures==0?0:1;
 }
}
