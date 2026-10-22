using System;using System.Collections.Generic;using System.Linq;using AfterTheKnock;
public static class EnergyProgressionTests
{
 const string Root=".runtime/player-fixes-six-20261018/energy/";
 static int musicTiming;
 static void MusicSetup(GameModel m)
 {
  Do(m,"record_player_enable");
  foreach(string part in new[]{"needle","arm","power","disc"})Move(m,"record_player","record_player",part,0);
  Do(m,"story_record_begin",C.Obj("source","record_player","purpose","music"));
  foreach(string part in new[]{"disc","power","arm","needle"})Move(m,"record_player","record_player",part,1);
 }
 static void DrainOpening(GameModel m,bool beforeVera)
 {
  double reserve=beforeVera?4:3;int now=C.Now(m.State),paid=0;double start=m.Energy;
  for(int i=0;i<12;i++)
  {
   MusicSetup(m);double previous=m.Energy;var result=m.Perform("music");
   if(!result.Ok)break;
   paid++;Check(m.Energy==previous-1,"physical music retains its full energy price");
  }
  Check(m.Energy==reserve&&paid==start-reserve,"music preserves repair plus any unpaid essential Vera question");
  MusicSetup(m);string before=Json.Stringify(m.State);var denied=m.Perform("music");
  Check(!denied.Ok&&denied.Message.Contains("генератор")&&Json.Stringify(m.State)==before,"reserve refusal explains the compulsory repair and preserves state");
  Check(C.Now(m.State)==now,"music and reserve refusal do not advance minutes");
 }
 static GameModel MigrateLegacy(GameModel m)
 {
  // The old release could pay for seven plays and save before the first repair.
  // Preserve actual arrival, visitor, tool state and supplies in this old fixture.
  F(m).Remove("opening_generator_energy_version");F(m)["energy"]=2d;
  int now=C.Now(m.State);string supplies=Json.Stringify(C.M(m.State,"resources"));
  string path=Root+"legacy-stuck.json";Check(m.SaveGame(path),"legacy stuck opening fixture validates");
  var restored=new GameModel(GameContent.Load("Assets/StreamingAssets"),Root+"legacy-loaded");Check(restored.LoadGame(path),"legacy stuck opening loads");
  Check(restored.Energy==3&&C.Now(restored.State)==now&&Json.Stringify(C.M(restored.State,"resources"))==supplies,"legacy load restores only missing compulsory energy, without time or supplies");
  Check(C.L(restored.State,"log").Select(Convert.ToString).Any(x=>x.Contains("однократ")&&x.Contains("генератор")),"legacy restoration is explained in the journal");
  double energy=restored.Energy;Do(restored,"story_progression_enable");Check(restored.Energy==energy,"re-enabling progression cannot farm migration energy");
  path=Root+"migrated.json";Check(restored.SaveGame(path)&&restored.LoadGame(path)&&restored.Energy==energy,"reloading migrated opening cannot refill energy");
  return restored;
 }
 static int checks,failures,serial;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
 static bool Do(GameModel m,string a,Dictionary<string,object> p=null){var r=m.Perform(a,p);Check(r.Ok,a+": "+r.Message);return r.Ok;}
 static GameModel Fresh(bool physical=false){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Root+"profile-"+(++serial));m.NewGame();var p=C.Obj("manual_cycle",true,"story_progression",true);if(physical){p["night_preparation"]=true;foreach(string e in new[]{"radio","alarm","record","temperature","mirror","rats","window","neighbor","peephole","prayer","bolt","water","pump","hatch"})p[e+"_episodes"]=true;}Do(m,"opening_start",p);if(physical){Do(m,"opening_main_breaker_enable");Do(m,"opening_cistern_inspection_enable");Do(m,"opening_fuel_inspection_enable");}Do(m,"mainline_start",C.Obj("item_episodes",physical));return m;}
 static void Move(GameModel m,string type,string source,string part,double value)=>Do(m,type+"_move",C.Obj("source",source,"part",part,"value",value));
 static void Door(GameModel m,bool open)
 {if(StoryPeepholeSystem.Enabled(m.State))Do(m,"door_peek");if(!StoryBoltSystem.Enabled(m.State))return;Do(m,"story_bolt_begin",C.Obj("source","door_bolt"));Do(m,"story_bolt_catch",C.Obj("up",true));for(int i=0;i<5;i++)Do(m,"story_bolt_slide",C.Obj("delta",open?-.2:.2));Do(m,"story_bolt_catch",C.Obj("up",false));for(int i=0;i<31;i++)Do(m,"story_bolt_check",C.Obj("seconds",.1));}
 static void RadioPhysical(GameModel m,string episode)
 {Do(m,"story_radio_begin",C.Obj("episode",episode,"source","radio"));for(int i=0;i<400&&D.S(m.InteractionSnapshot(),"status")!="ready";i++){Do(m,"interaction_input",C.Obj("operation","tune","value",D.F(m.InteractionSnapshot(),"frequency")));Do(m,"interaction_tick",C.Obj("seconds",.1));}}
 static void PhysicalRepair(GameModel m)
 {Move(m,"main_breaker","main_breaker","lever",0);Do(m,"interaction_begin",C.Obj("kind","generator"));Do(m,"interaction_input",C.Obj("operation","diagnose","fault","fastening"));Do(m,"interaction_input",C.Obj("operation","isolate"));ToolboxTestFixture.Open(m);Do(m,"interaction_pickup_wrench",C.Obj("source","basement_tools"));foreach(string part in new[]{"tray","lid","right","left"})Do(m,"interaction_toolbox",C.Obj("source","basement_tools","part",part,"value",part=="left"||part=="right"?(object)false:0d));Do(m,"interaction_input",C.Obj("operation","tool","tool","wrench"));for(int i=0;i<6;i++){Do(m,"interaction_input",C.Obj("operation","turn","delta",45d));Do(m,"interaction_input",C.Obj("operation","regrip"));}for(int i=0;i<6;i++)Do(m,"interaction_input",C.Obj("operation","pump"));Do(m,"interaction_input",C.Obj("operation","start"));Do(m,"interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id")));Move(m,"main_breaker","main_breaker","lever",1);}
 static void BoundaryPhysical(GameModel m)
 {
  if(!D.B(F(m),"story_item_flow"))return;
  if(StoryPrayerSystem.CanBegin(m.State)&&!StoryPrayerSystem.Ready(m.State)){Do(m,"story_prayer_begin",C.Obj("source","prayer_book"));for(int i=0;i<3;i++)Do(m,"story_prayer_page",C.Obj("page",i));Do(m,"story_prayer_finish");}
  if(StoryHatchSystem.CanBegin(m.State)&&!StoryHatchSystem.Ready(m.State)){Do(m,"story_hatch_begin",C.Obj("source","basement_hatch"));foreach(string part in new[]{"upper","lower"})Do(m,"story_hatch_inspect",C.Obj("source","basement_hatch","part",part));for(int i=0;i<5;i++)Do(m,"story_hatch_move",C.Obj("source","basement_hatch","delta",.2));for(int i=0;i<31;i++)Do(m,"story_hatch_hold",C.Obj("source","basement_hatch","seconds",.1));for(int i=0;i<5;i++)Do(m,"story_hatch_move",C.Obj("source","basement_hatch","delta",-.2));Do(m,"story_hatch_record");}
  if(m.Phase()=="Вечер"||m.Phase()=="Ночь")Door(m,false);
  if(!StoryTemperatureSystem.Ready(m.State)){Do(m,"story_temperature_read",C.Obj("source","thermometer"));Do(m,"window");Do(m,"radio");Do(m,"story_temperature_compare",C.Obj("source","thermometer"));}
 }
 static GameModel NaturalMorning(bool physical=false)
 {
  var m=Fresh(physical);foreach(string op in new[]{"pin","turn","turn","slide"})Do(m,"prologue_latch",C.Obj("operation",op,"delta",55));Do(m,"prologue_open",C.Obj("delta",55));Do(m,"prologue_tune",C.Obj("value",.64));Do(m,"prologue_signal",C.Obj("seconds",1.5));Do(m,"prologue_reply");if(physical){Move(m,"main_breaker","main_breaker","cover",1);Move(m,"main_breaker","main_breaker","lever",1);}Do(m,"opening_arrive");if(musicTiming==1)DrainOpening(m,true);
  Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));if(musicTiming==2||musicTiming==3)DrainOpening(m,false);
  if(physical){Move(m,"cistern_inspection","cistern","lid",1);Do(m,"cistern_inspection_observe",C.Obj("source","cistern","value",1d));Move(m,"cistern_inspection","cistern","lid",0);}Do(m,"opening_check_water");
  if(physical){Move(m,"fuel_inspection","fuel_inspection","cap",1);Move(m,"fuel_inspection","fuel_inspection","rod",1);Move(m,"fuel_inspection","fuel_inspection","rod",0);Move(m,"fuel_inspection","fuel_inspection","cap",0);}Do(m,"opening_check_fuel");
  if(physical){Check(D.S(m.State,"visitor")=="lev","physical inspections bring Lev before the first night");Door(m,true);Do(m,"door_admit");if(musicTiming==3)m=MigrateLegacy(m);PhysicalRepair(m);Check(D.B(F(m),"first_night_generator_fixed"),"reserved energy completes the physical first repair");RadioPhysical(m,"opening_contact");}else Do(m,"opening_generator_start");Do(m,"opening_bunker_contact");Do(m,"radio");Do(m,"window");
  Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));
  if(physical)
  {
   Do(m,"story_pump_begin",C.Obj("source","pump"));for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","valve","delta",.2));for(int n=0;n<4;n++){for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","lever","delta",.2));for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","lever","delta",-.2));}for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","valve","delta",-.2));Do(m,"story_pump_finish");
   Do(m,"story_water_begin",C.Obj("source","water_canister"));Move(m,"story_water","water_canister","cap",1);Move(m,"story_water","water_canister","filter",1);Move(m,"story_water","water_canister","tilt",.5);for(int i=0;i<41;i++)Do(m,"story_water_tick",C.Obj("source","water_canister","tilt",.5,"dt",.1));Move(m,"story_water","water_canister","tilt",0);Move(m,"story_water","water_canister","cap",0);Do(m,"story_water_finish");
   // These are explicit authored refusal choices, not fabricated readiness.
   Do(m,"night_preparation_skip",C.Obj("kind","fuel"));Do(m,"night_preparation_skip",C.Obj("kind","rations"));
  }
  if(physical)BoundaryPhysical(m);Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch","player"));Do(m,"story_advance");
  Check(D.I(m.State,"day")==1&&m.Phase()=="Ночь"&&D.S(m.State,"visitor")== (physical?"nina":"lev"),"first story boundary retains the authored first-night visitors");
  if(physical){var entries=C.L(m.State,"journal").Select(D.Map).Select(x=>D.S(x,"id")).ToList();Check(new[]{"story_hatch_night_1","story_bolt_night_1","story_prayer_night_1","story_temperature_night_"+D.I(F(m),"story_temperature_serial")}.All(entries.Contains),"the actual first-night transition records every physically completed preparation without applying its effects twice");}
  if(!physical){Do(m,"door_admit");Check(D.S(m.State,"visitor")=="nina","Nina follows the actual guide decision without minute waiting");}else Door(m,true);Do(m,"door_admit");if(!physical)Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));if(physical)BoundaryPhysical(m);Do(m,"story_advance");
  Check(D.I(m.State,"day")==2&&m.Phase()=="Утро"&&!OpeningSystem.Active(m.State),"the explicit first morning completes the real opening");return m;
 }
 static bool Work(GameModel m,Dictionary<string,object> stage,Dictionary<string,object> action)
 {
  string sid=D.S(stage,"id"),aid=D.S(action,"id"),kind=MainlineWorkSystem.Kind(sid,aid);if(kind=="")return true;
  if(!Do(m,"mainline_work_begin",C.Obj("stage",sid,"action",aid,"room",D.S(action,"room",D.S(stage,"room")))))return false;
  if(kind=="walk"||kind=="door"||kind=="medicine")for(int i=0;i<31;i++)Do(m,"mainline_work_input",C.Obj("stage",sid,"action",aid,"input",kind=="walk"?"walk":"hold","value",.1));
  else if(kind=="radio")Do(m,"mainline_work_input",C.Obj("stage",sid,"action",aid,"input","tune","value",.68));
  else foreach(string piece in MainlineWorkSystem.Pieces(sid,kind))Do(m,"mainline_work_input",C.Obj("stage",sid,"action",aid,"input",piece,"value",1));return true;
 }
 static void PrepareStoryPhysical(GameModel m,string id)
 {
  if(D.B(F(m),"mainline_operation_active"))return;
  var stage=MainlineSystem.Stage(m.State,m.Content);var first=MainlineSystem.Options(m.State,stage).FirstOrDefault();if(first==null||StoryProgressionSystem.RequirementProblem(m.State,stage,first)!="")return;
  if(D.B(F(m),"mainline_host_waiting")){Door(m,false);return;}
  if(id=="bunker_windows"&&!StoryRadioSystem.Ready(m.State,"bunker_windows"))RadioPhysical(m,"bunker_windows");
  if(id=="early_facts"&&D.B(F(m),"mainline_clues_compared")&&!StoryItemSystem.Ready(m.State,"medicine"))
  {
   Do(m,"story_item_begin",C.Obj("stage",id,"kind","medicine","room","infirmary"));Do(m,"medicine_cabinet_enable");Move(m,"medicine_cabinet","medicine_cabinet","latch",1);Move(m,"medicine_cabinet","medicine_cabinet","door",1);int target=D.I(m.MedicineCabinetSnapshot(),"target_index");Do(m,"medicine_cabinet_pick",C.Obj("source","medicine_cabinet","index",target));Do(m,"medicine_cabinet_rotate",C.Obj("source","medicine_cabinet","index",target,"value",.5));Do(m,"medicine_cabinet_observe",C.Obj("source","medicine_cabinet","index",target,"angle",.5));Do(m,"medicine_cabinet_place",C.Obj("source","medicine_cabinet","index",target));Move(m,"medicine_cabinet","medicine_cabinet","door",0);Move(m,"medicine_cabinet","medicine_cabinet","latch",0);
  }
  if(id=="upper_route"||id=="delayed_departure")
  {
   Do(m,"window");Do(m,"neighbor");if(!D.B(m.NeighborObservationSnapshot(),"ready"))Do(m,"story_neighbor_wait",C.Obj("source","neighbor"));
   if(id=="upper_route"&&!StoryItemSystem.Ready(m.State,"map")){Do(m,"story_item_begin",C.Obj("stage",id,"kind","map","room","map"));Do(m,"map_inspection_enable");foreach(string part in new[]{"clip","first","second"})Move(m,"map_inspection","map_inspection",part,1);foreach(string point in new[]{"upper_trail","unchecked_supports"})Do(m,"story_map_mark",C.Obj("stage",id,"point",point,"source","map_inspection"));}
  }
  if(id=="delayed_departure"||id=="pavel_useful")
  {if(id=="delayed_departure")BoundaryPhysical(m);Do(m,"window");foreach(string area in new[]{"lower","upper"})Do(m,"story_rats_check",C.Obj("source","rats","area",area));Do(m,"rats");Do(m,"story_rats_compare",C.Obj("source","rats"));}
  if(id=="bandit_stand")BoundaryPhysical(m);
  if(id=="denis_recording"&&!StoryRecordPlayerSystem.Ready(m.State))
  {Do(m,"story_record_begin",C.Obj("source","record_player","purpose","host"));Do(m,"record_player_enable");foreach(string part in new[]{"disc","power","arm","needle"})Move(m,"record_player","record_player",part,1);Move(m,"record_player","record_player","volume",1);for(int i=0;i<21;i++)Do(m,"story_record_tick",C.Obj("source","record_player","dt",.1));}
 }
 static GameModel NaturalStage(string target)
 {
  bool physical=true,alternate=false,minimumRation=false;musicTiming=0;var m=NaturalMorning(physical);var worked=new HashSet<int>();int steps=0;
  if(minimumRation)Do(m,"ration",C.Obj("mode","minimum"));
  while(D.S(m.State,"ending")==""&&steps++<200)
  {
   if(D.S(m.State,"visitor")!=""){if(physical)Door(m,true);if(!Do(m,"door_admit"))break;continue;}
   var stage=m.MainlineSnapshot();string id=D.S(stage,"id");if(id==target)return m;
   if(m.Phase()=="Вечер"&&!D.B(F(m),"mainline_operation_active")&&worked.Add(D.I(m.State,"day")))
   {
    if(D.F(m.State,"generator")<45&&m.Energy>=6&&TaskSystem.Affordable(m.State,C.Obj("materials",2,"fuel",1)))Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
    var stock=C.M(m.State,"resources");var jobs=m.DayJobs().Where(j=>C.M(j,"reward").ContainsKey("food")||C.M(j,"reward").ContainsKey("water")).OrderBy(j=>C.M(j,"reward").ContainsKey("water")?D.F(stock,"water")/.5:D.F(stock,"food")/.385).ToList();
    if(jobs.Count>0&&m.Energy>=3)
    {
     string job=D.S(jobs[0],"id");if(physical&&RationCrateSystem.JobProblem(m.State,job)!=""){Do(m,"ration_crate_enable",C.Obj("id",job));foreach(string part in new[]{"latch_left","latch_right","lid"})Move(m,"ration_crate","ration_crate",part,1);for(int i=0;i<3;i++)Do(m,"ration_crate_place",C.Obj("source","ration_crate","index",i,"bin",i==2?"reject":"stock"));foreach(string part in new[]{"lid","latch_left","latch_right"})Move(m,"ration_crate","ration_crate",part,0);}Do(m,"day_job",C.Obj("id",job));
    }
   }
   if(id=="early_facts"&&m.Phase()=="Ночь")
   {foreach(string person in new[]{"lev","nina"})foreach(var clue in MainlineSystem.ClueOptions(m.State,stage,person))if(!D.B(F(m),D.S(clue,"flag")))Do(m,"mainline_clue",C.Obj("npc",person,"clue",D.S(clue,"id"),"room",D.S(C.Npc(m.State,person),"location")));if(!D.B(F(m),"mainline_clues_compared"))Do(m,"mainline_compare",C.Obj("room","infirmary"));}
   if(physical)PrepareStoryPhysical(m,id);
   stage=m.MainlineSnapshot();var options=C.L(stage,"actions").Select(D.Map).Where(a=>D.B(a,"available")).ToList();var action=alternate?options.LastOrDefault():options.FirstOrDefault();
   bool needEnergy=action!=null&&m.Energy<StoryProgressionSystem.ActionEnergy(m.State,C.Obj("stage",id,"action",D.S(action,"id")));
   if(action==null||needEnergy)
   {if(physical&&m.Phase()!="Утро"&&!D.B(F(m),"mainline_host_waiting"))BoundaryPhysical(m);var p=m.StoryProgressionSnapshot();if(!D.B(p,"can_advance")){Check(false,"full story blocked at "+id+" d"+D.I(m.State,"day")+" "+m.Phase()+": "+D.S(p,"hint")+" / "+Json.Stringify(C.L(stage,"actions")));break;}if(!Do(m,"story_advance"))break;continue;}
   if(id=="dated_evidence")
   {var p=C.Obj("stage",id,"action",D.S(action,"id"),"room","radio");Do(m,"story_evolution_begin",p);int slot=0;foreach(string doc in new[]{"journal","order","report","reply"}){p["document"]=doc;p["slot"]=slot++;Do(m,"story_evolution_inspect",p);Do(m,"story_evolution_place",p);}p["answer"]="old_and_known";Do(m,"story_evolution_conclude",p);}
   if(!Work(m,stage,action))break;
   int before=C.Now(m.State);bool returned=D.S(action,"operation")=="return";
   if(!Do(m,"mainline_action",C.Obj("stage",id,"action",D.S(action,"id"),"room",D.S(action,"room",D.S(stage,"room")))))break;
   Check(returned||C.Now(m.State)==before,"ordinary authored work cannot spend minutes: "+id);
   if(returned)Check(D.I(m.StoryProgressionSnapshot(),"next_day")==D.I(m.State,"day"),"the morning after an after-midnight return belongs to that same day");
  }
  Check(false,"natural story did not reach "+target);return m;
 }
 static void Prayer(GameModel m)
 {
  Do(m,"story_prayer_begin",C.Obj("source","prayer_book"));
  for(int i=0;i<3;i++)Do(m,"story_prayer_page",C.Obj("page",i));Do(m,"story_prayer_finish");
 }
 static void Hatch(GameModel m)
 {
  Do(m,"story_hatch_begin",C.Obj("source","basement_hatch"));
  foreach(string part in new[]{"upper","lower"})Do(m,"story_hatch_inspect",C.Obj("source","basement_hatch","part",part));
  for(int i=0;i<5;i++)Do(m,"story_hatch_move",C.Obj("source","basement_hatch","delta",.2));
  for(int i=0;i<31;i++)Do(m,"story_hatch_hold",C.Obj("source","basement_hatch","seconds",.1));
  for(int i=0;i<5;i++)Do(m,"story_hatch_move",C.Obj("source","basement_hatch","delta",-.2));Do(m,"story_hatch_record");
 }
 static void Gate(GameModel m,string word)
 {
  var plan=m.StoryProgressionSnapshot();string before=Json.Stringify(m.State);
  Check(!D.B(plan,"can_advance")&&D.S(plan,"problem").Contains(word)&&D.S(plan,"hint")==D.S(plan,"problem"),"mandatory "+word+" blocks the exhausted/shortage boundary and supplies its actual hint");
  Check(!m.Perform("story_advance").Ok&&Json.Stringify(m.State)==before,"refusing an unprepared boundary has no partial effects");
 }
 static void BoundaryRecovery(bool shortage)
 {
  var m=NaturalStage(shortage?"rescue_departure":"mark_body");
  if(shortage)C.M(m.State,"resources")["medicine"]=0d;
  else for(int i=0;i<12&&m.Energy>=1;i++){MusicSetup(m);Do(m,"music");}
  // Recover from the current night through the real free preparation controls.
  BoundaryPhysical(m);Do(m,"story_advance");Do(m,"story_advance");
  Check(m.Phase()=="Вечер","recovery reaches a new evening");
  if(!shortage)for(int i=0;i<12&&m.Energy>=1;i++){MusicSetup(m);Do(m,"music");}
  double energy=m.Energy;int now=C.Now(m.State);string supplies=Json.Stringify(C.M(m.State,"resources"));
  Check(shortage||energy==0,"the tired gate is exercised with no remaining energy");
  Gate(m,"молитвенник");Prayer(m);Gate(m,"термометр");
  Do(m,"story_temperature_read",C.Obj("source","thermometer"));Do(m,"window");Do(m,"radio");Do(m,"story_temperature_compare",C.Obj("source","thermometer"));
  Gate(m,"засов");Door(m,false);Gate(m,"лаза");Hatch(m);
  Check(D.B(m.StoryProgressionSnapshot(),"can_advance")&&m.Energy==energy&&C.Now(m.State)==now&&Json.Stringify(C.M(m.State,"resources"))==supplies,"all mandatory checks can be completed without energy, time, or supplies");
  string path=Root+(shortage?"shortage":"tired")+"-prepared.json";Check(m.SaveGame(path)&&m.LoadGame(path),"prepared exhausted/shortage state survives save/load");
  Do(m,"story_advance");Check(m.Phase()=="Ночь","prepared exhausted/shortage evening can start the night");
  BoundaryPhysical(m);Do(m,"story_advance");Check(m.Phase()=="Утро"&&m.Energy>=6,"mandatory night checks still allow real next-morning energy recovery");
 }
 public static int Main()
 {
  foreach(int timing in new[]{1,2,3})try{musicTiming=timing;NaturalMorning(true);}catch(Exception ex){Check(false,"opening timing "+timing+": "+ex);}
  foreach(bool shortage in new[]{false,true})try{BoundaryRecovery(shortage);}catch(Exception ex){Check(false,"boundary shortage="+shortage+": "+ex);}
  Console.WriteLine("Energy progression: "+checks+" checks; "+failures+" failures");return failures==0?0:1;
 }
}

