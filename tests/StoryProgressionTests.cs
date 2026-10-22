using System;using System.Collections.Generic;using System.Linq;using AfterTheKnock;
public static class StoryProgressionTests
{
 static int checks,failures,serial;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
 static bool Do(GameModel m,string a,Dictionary<string,object> p=null){var r=m.Perform(a,p);Check(r.Ok,a+": "+r.Message);return r.Ok;}
 static GameModel Fresh(bool physical=false){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/profile-"+(++serial));m.NewGame();var p=C.Obj("manual_cycle",true,"story_progression",true);if(physical){p["night_preparation"]=true;foreach(string e in new[]{"radio","alarm","record","temperature","mirror","rats","window","neighbor","peephole","prayer","bolt","water","pump","hatch"})p[e+"_episodes"]=true;}Do(m,"opening_start",p);if(physical){Do(m,"opening_main_breaker_enable");Do(m,"opening_cistern_inspection_enable");Do(m,"opening_fuel_inspection_enable");}Do(m,"mainline_start",C.Obj("item_episodes",physical));return m;}
 static void NewModeDoesNotTick()
 {
  var m=Fresh();Check(D.B(F(m),"story_progression"),"the new opening explicitly enables story progression");
  F(m)["opening_prologue_finished"]=true;F(m)["opening_complete"]=true;m.State["day"]=2;m.State["minute"]=480;F(m)["cycle_phase"]="morning";F(m)["energy_day"]=2;
  int now=C.Now(m.State);string stock=Json.Stringify(C.M(m.State,"resources"));
  Do(m,"mainline_action",C.Obj("stage","bunker_windows","action","bunker_truth","room","radio"));
  Check(C.Now(m.State)==now,"an authored action never spends calendar minutes");Check(Json.Stringify(C.M(m.State,"resources"))==stock,"authored radio action causes no hidden hourly consumption");
  var before=Json.Stringify(m.State);Check(!m.Perform("wait",C.Obj("minutes",360)).Ok&&Json.Stringify(m.State)==before,"arbitrary waiting cannot bypass a pending story stage");
 }
 static void PhaseAndTasks()
 {
  var m=Fresh();F(m)["opening_prologue_finished"]=true;F(m)["opening_complete"]=true;m.State["day"]=2;m.State["minute"]=980;F(m)["cycle_phase"]="evening";F(m)["energy_day"]=2;
  var vera=C.Npc(m.State,"vera");vera["location"]="kitchen";vera["fatigue"]=10d;vera["health"]=100d;vera["hunger"]=70d;
  int now=C.Now(m.State);Do(m,"assign",C.Obj("npc","vera","task","cook","room","kitchen"));Check(C.Now(m.State)==now&&TaskSystem.Busy(m.State,"vera"),"NPC work begins without consuming time");
  double food=D.F(C.M(m.State,"resources"),"food");Do(m,"story_advance");Check(!TaskSystem.Busy(m.State,"vera")&&D.B(F(m),"warm_meal")&&D.F(vera,"hunger")<70,"NPC work finishes at an explicit stage boundary");Check(D.F(C.M(m.State,"resources"),"food")==food,"finishing cooking does not secretly charge a timed meal");
 }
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
  var m=Fresh(physical);foreach(string op in new[]{"pin","turn","turn","slide"})Do(m,"prologue_latch",C.Obj("operation",op,"delta",55));Do(m,"prologue_open",C.Obj("delta",55));Do(m,"prologue_tune",C.Obj("value",.64));Do(m,"prologue_signal",C.Obj("seconds",1.5));Do(m,"prologue_reply");if(physical){Move(m,"main_breaker","main_breaker","cover",1);Move(m,"main_breaker","main_breaker","lever",1);}Do(m,"opening_arrive");
  Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
  if(physical){Move(m,"cistern_inspection","cistern","lid",1);Do(m,"cistern_inspection_observe",C.Obj("source","cistern","value",1d));Move(m,"cistern_inspection","cistern","lid",0);}Do(m,"opening_check_water");
  if(physical){Move(m,"fuel_inspection","fuel_inspection","cap",1);Move(m,"fuel_inspection","fuel_inspection","rod",1);Move(m,"fuel_inspection","fuel_inspection","rod",0);Move(m,"fuel_inspection","fuel_inspection","cap",0);}Do(m,"opening_check_fuel");
  if(physical){Check(D.S(m.State,"visitor")=="lev","physical inspections bring Lev before the first night");Door(m,true);Do(m,"door_admit");PhysicalRepair(m);RadioPhysical(m,"opening_contact");}else Do(m,"opening_generator_start");Do(m,"opening_bunker_contact");Do(m,"radio");Do(m,"window");
  Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));
  if(physical)
  {
   Do(m,"story_pump_begin",C.Obj("source","pump"));for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","valve","delta",.2));for(int n=0;n<4;n++){for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","lever","delta",.2));for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","lever","delta",-.2));}for(int i=0;i<5;i++)Do(m,"story_pump_move",C.Obj("source","pump","part","valve","delta",-.2));Do(m,"story_pump_finish");
   Do(m,"story_water_begin",C.Obj("source","water_canister"));Move(m,"story_water","water_canister","cap",1);Move(m,"story_water","water_canister","filter",1);Move(m,"story_water","water_canister","tilt",.5);for(int i=0;i<41;i++)Do(m,"story_water_tick",C.Obj("source","water_canister","tilt",.5,"dt",.1));Move(m,"story_water","water_canister","tilt",0);Move(m,"story_water","water_canister","cap",0);Do(m,"story_water_finish");
   // These are explicit authored refusal choices, not fabricated readiness.
   Do(m,"night_preparation_skip",C.Obj("kind","fuel"));Do(m,"night_preparation_skip",C.Obj("kind","rations"));
  }
  if(physical)BoundaryPhysical(m);Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch","player"));if(physical)NewModeOpeningGoals(m);Do(m,"story_advance");
  Check(D.I(m.State,"day")==1&&m.Phase()=="Ночь"&&D.S(m.State,"visitor")== (physical?"nina":"lev"),"first story boundary retains the authored first-night visitors");
  if(physical){var entries=C.L(m.State,"journal").Select(D.Map).Select(x=>D.S(x,"id")).ToList();Check(new[]{"story_hatch_night_1","story_bolt_night_1","story_prayer_night_1","story_temperature_night_"+D.I(F(m),"story_temperature_serial")}.All(entries.Contains),"the actual first-night transition records every physically completed preparation without applying its effects twice");}
  if(!physical){Do(m,"door_admit");Check(D.S(m.State,"visitor")=="nina","Nina follows the actual guide decision without minute waiting");}else Door(m,true);Do(m,"door_admit");if(!physical)Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));if(physical)BoundaryPhysical(m);Do(m,"story_advance");
  Check(D.I(m.State,"day")==2&&m.Phase()=="Утро"&&!OpeningSystem.Active(m.State),"the explicit first morning completes the real opening");return m;
 }
 static void NewModeOpeningGoals(GameModel m)
 {
  Check(OpeningSystem.NextStep(m.State)=="night_start"&&!StoryAlarmSystem.Ready(m.State,"morning"),"actual physical opening reaches the night-start goal without configuring the optional alarm");
  string goal=OpeningSystem.Goal(m.State);Check(!goal.Contains("08:00")&&goal.Contains("молитвенник"),"new-mode opening points to the real prayer book instead of the inaccessible legacy alarm setting");
  string arrival=C.L(m.State,"log").Select(Convert.ToString).First(x=>x.Contains("Солнце уже село"));string text=arrival.Substring(arrival.IndexOf(" — ")+3);
  Check(text.StartsWith("Вечер.")&&!text.Contains("20:20"),"new-mode arrival describes the evening rather than a minute deadline");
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
 static void FullFlow(bool physical=false,bool alternate=false,bool minimumRation=false)
 {
  var m=NaturalMorning(physical);var worked=new HashSet<int>();int steps=0;
  if(minimumRation)Do(m,"ration",C.Obj("mode","minimum"));
  while(D.S(m.State,"ending")==""&&steps++<200)
  {
   if(D.S(m.State,"visitor")!=""){if(physical)Door(m,true);if(!Do(m,"door_admit"))break;continue;}
   var stage=m.MainlineSnapshot();string id=D.S(stage,"id");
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
   if(new[]{"early_facts","mark_departure","rescue_contract","rescue_return"}.Contains(id))
   {string route=(minimumRation?"minimum-":"")+(physical?"physical-":"");string path=".runtime/story-progression-20261018/natural-"+route+id+".json";Check(m.SaveGame(path),"natural save "+id);var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/restored-"+route+id);Check(loaded.LoadGame(path)&&loaded.StoryProgressionEnabled,"natural load "+id);m=loaded;}
  }
  if(minimumRation)
  {
   Check(D.S(m.State,"ending")=="house_lost"&&D.S(m.State,"ending_text").Contains("Нина"),"natural minimum-ration route ends explicitly on critical death instead of deadlocking, steps="+steps);
   Check(D.S(C.Npc(m.State,"nina"),"status")=="dead"&&D.F(C.Npc(m.State,"nina"),"health")==0&&D.F(C.M(m.State,"player"),"health")>0,"the loss preserves ration consequences and identifies the critical participant, not player starvation");
   string path=".runtime/no-minutes-fixes-20261018/critical/natural-minimum.json";Check(m.SaveGame(path),"natural critical-loss save validates");
   var reload=Fresh();Check(reload.LoadGame(path)&&D.S(reload.State,"ending")=="house_lost"&&!reload.Perform("story_advance").Ok,"natural critical loss stays terminal after reload");
  }
  else Check(D.S(m.State,"ending")=="mainline_round","new mode naturally reaches the authored ending with physical mainline work and real supplies, steps="+steps);
  Check(D.I(C.M(m.State,"horror_state"),"sequence")>0&&D.I(C.M(m.State,"horror_state"),"missed")>0,"real story routes produce optional house anomalies and account for ignored investigations at story boundaries");
  Console.WriteLine("STORY_PLAYTHROUGH physical="+physical+" alternate="+alternate+" day="+D.I(m.State,"day")+" phase="+m.Phase()+" ending="+D.S(m.State,"ending")+" steps="+steps+" supplies="+Json.Stringify(C.M(m.State,"resources")));
 }
 static void LegacyOperationRecovery()
 {
  var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/old-operation");Check(m.LoadGame(".runtime/story-progression-20261018/natural-rescue_contract.json"),"migration begins from actual story history and its rescue evidence");
  Do(m,"mainline_action",C.Obj("stage","rescue_departure","action","begin_rescue","room","map"));
  F(m)["story_progression"]=false;F(m)["energy"]=0d;
  foreach(string r in new[]{"food","water","medicine"})C.M(m.State,"resources")[r]=0d;
  Do(m,"story_progression_enable");Check(m.Energy==6&&D.F(C.M(m.State,"resources"),"food")==2&&D.F(C.M(m.State,"resources"),"water")==2&&D.F(C.M(m.State,"resources"),"medicine")==2,"an old already-active operation gets its complete remaining essential reserve once");
  string state=Json.Stringify(m.State);Do(m,"story_progression_enable");Check(Json.Stringify(m.State)==state,"enabling twice cannot farm the migration reserve");
  for(int step=0;step<10&&D.S(C.M(m.State,"mainline_state"),"stage")!="enforce_contract";step++)
  {var stage=MainlineSystem.Stage(m.State,m.Content);var a=MainlineSystem.Options(m.State,stage)[0];if(!Work(m,stage,a))break;if(!Do(m,"mainline_action",C.Obj("stage",D.S(stage,"id"),"action",D.S(a,"id"),"room",D.S(a,"room",D.S(stage,"room")))))break;}
  Check(D.S(C.M(m.State,"mainline_state"),"stage")=="enforce_contract"&&!D.B(F(m),"mainline_operation_active"),"the migrated formerly stuck operation can physically return and treat Nina");
  var returned=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/old-returned-operation");Check(returned.LoadGame(".runtime/story-progression-20261018/natural-rescue_return.json"),"post-return migration retains the actual completed rescue history");
  F(returned)["story_progression"]=false;F(returned)["energy"]=0d;foreach(string resource in new[]{"food","water","medicine"})C.M(returned.State,"resources")[resource]=0d;
  Check(!D.B(F(returned),"mainline_operation_active"),"the returned legacy operation is already inactive");Do(returned,"story_progression_enable");
  var stock=C.M(returned.State,"resources");Check(returned.Energy==1&&D.F(stock,"food")==1&&D.F(stock,"water")==1&&D.F(stock,"medicine")==2,"post-return migration restores only remaining treatment and expulsion costs, even after the operation flag closed");
 }
 static void ShortageAndMigration()
 {
  var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/shortage");
  Check(m.LoadGame(".runtime/story-progression-20261018/natural-rescue_contract.json"),"rescue edge cases use the actual natural story checkpoint");
  F(m)["energy"]=1d;string before=Json.Stringify(m.State);var s=m.MainlineSnapshot();var a=C.L(s,"actions").Select(D.Map).First();
  Check(!D.B(a,"available")&&!m.Perform("mainline_action",C.Obj("stage",D.S(s,"id"),"action",D.S(a,"id"),"room",D.S(a,"room",D.S(s,"room")))).Ok&&Json.Stringify(m.State)==before,"insufficient total rescue energy is refused before leaving, with no partial state");
  Check(D.B(m.StoryProgressionSnapshot(),"can_advance"),"insufficient rescue energy offers a safe explicit recovery");double energy=m.Energy;int day=D.I(m.State,"day");
  Do(m,"story_advance");Check(m.Phase()=="Утро"&&D.I(m.State,"day")==day+1&&m.Energy>energy,"a new story morning restores energy once instead of trapping departure");
  energy=m.Energy;Do(m,"story_advance");Check(m.Energy==energy,"moving from morning to evening cannot refill the daily allocation again");
  F(m)["energy"]=10d;C.M(m.State,"resources")["food"]=0d;C.M(m.State,"resources")["water"]=0d;C.M(m.State,"resources")["medicine"]=0d;
  Check(D.B(m.StoryProgressionSnapshot(),"can_advance"),"empty supplies do not forbid advancing to household recovery");
  // The legacy non-manual profile must migrate without resetting its stock or choices.
  var old=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/nonmanual");old.NewGame();Do(old,"opening_start");Do(old,"mainline_start");F(old)["opening_complete"]=true;old.State["day"]=2;old.State["minute"]=1199;string stock=Json.Stringify(C.M(old.State,"resources"));
  Do(old,"story_progression_enable");Check(old.StoryProgressionEnabled&&old.TimeCycleEnabled&&old.Phase()=="Вечер"&&Json.Stringify(C.M(old.State,"resources"))==stock,"a pre-manual mainline save gets the new mode without losing stock");
  var nina=C.Npc(old.State,"nina");nina["status"]="isolated";nina["location"]="storage";F(old)["residence_agreement_nina"]="isolated";Do(old,"entity_release",C.Obj("entity","nina"));Do(old,"mainline_action",C.Obj("stage","bunker_windows","action","bunker_truth","room","radio"));Check(D.S(nina,"status")=="resident"&&D.S(F(old),"residence_agreement_nina")=="resident","explicit release remains resident after a real authored action");
 }
 static void MinimumRescue()
 {
  var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/minimum-rescue");Check(m.LoadGame(".runtime/story-progression-20261018/natural-physical-rescue_contract.json"),"minimum rescue starts at the naturally played departure checkpoint with every physical feature enabled");
  F(m)["energy"]=6d;foreach(string r in new[]{"food","water","medicine"})C.M(m.State,"resources")[r]=1d;
  Check(!D.B(D.Map(C.L(m.MainlineSnapshot(),"actions")[0]),"available"),"one of each supply cannot strand the mandatory expulsion after the return");
  foreach(string r in new[]{"food","water","medicine"})C.M(m.State,"resources")[r]=2d;
  int steps=0;while(D.S(m.State,"ending")==""&&steps++<40)
  {
   var s=m.MainlineSnapshot();string id=D.S(s,"id");if(D.S(m.State,"visitor")!=""){Door(m,true);if(!Do(m,"door_admit"))break;continue;}
   if(!D.B(F(m),"mainline_operation_active"))PrepareStoryPhysical(m,id);
   s=m.MainlineSnapshot();var a=C.L(s,"actions").Select(D.Map).FirstOrDefault(x=>D.B(x,"available"));
   if(a==null){if(m.Phase()!="Утро"&&!D.B(F(m),"mainline_host_waiting"))BoundaryPhysical(m);if(!Do(m,"story_advance"))break;continue;}
   if(!Work(m,s,a)||!Do(m,"mainline_action",C.Obj("stage",id,"action",D.S(a,"id"),"room",D.S(a,"room",D.S(s,"room")))))break;
  }
  Check(D.S(m.State,"ending")=="mainline_round","exactly 6 energy and two of each reserve can reach the final scene, including the next morning's ration, steps="+steps);
  var supply=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/departure-supply");Check(supply.LoadGame(".runtime/story-progression-20261018/natural-physical-rescue_contract.json"),"departure recovery reloads the actual physical checkpoint");C.M(supply.State,"resources")["food"]=20d;C.M(supply.State,"resources")["water"]=20d;C.M(supply.State,"resources")["medicine"]=0d;
  // The natural checkpoint's courier is tired: complete a real rest task,
  // retaining actual health/trust and the departure's required-resident rule.
  Do(supply,"assign",C.Obj("npc","pavel","task","rest","room","bedroom"));Do(supply,"story_advance");
  for(int trip=0;trip<2;trip++)
  {
   Do(supply,"supply_trip_start",C.Obj("npc","pavel"));Check(D.S(C.Npc(supply.State,"pavel"),"status")=="away","a needed courier may collect the missing reserve before the irreversible departure");
   Check(!supply.Perform("mainline_action",C.Obj("stage","rescue_departure","action","begin_rescue","room","map")).Ok,"departure still refuses while its courier is absent");
   int day=D.I(supply.State,"day");Do(supply,"story_advance");Check(D.I(supply.State,"day")==day&&D.S(C.Npc(supply.State,"pavel"),"status")=="resident"&&D.F(C.M(supply.State,"resources"),"medicine")==trip+1,"the task boundary returns the real courier and one medicine without another day");
   if(trip==0)for(int i=0;i<3;i++){if(supply.Phase()!="Утро")BoundaryPhysical(supply);Do(supply,"story_advance");}
  }
  var departure=MainlineSystem.Stage(supply.State,supply.Content);var begin=MainlineSystem.Options(supply.State,departure).First();Work(supply,departure,begin);Do(supply,"mainline_action",C.Obj("stage","rescue_departure","action","begin_rescue","room","map"));Check(D.B(F(supply),"mainline_operation_active"),"after collecting the real missing reserve, the same required courier can join the real departure");
 }
 static void CompletedActionIsFree()
 {
  var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/story-progression-20261018/repeated-action");Check(m.LoadGame(".runtime/story-progression-20261018/natural-mark_departure.json"),"idempotence uses a naturally completed physical action");
  double energy=m.Energy;int now=C.Now(m.State);string stock=Json.Stringify(C.M(m.State,"resources")),stage=D.S(C.M(m.State,"mainline_state"),"stage");
  for(int i=0;i<2;i++)Do(m,"mainline_action",C.Obj("stage","mark_departure","action","send_mark_for_supplies","room","door"));
  Check(m.Energy==energy&&C.Now(m.State)==now&&Json.Stringify(C.M(m.State,"resources"))==stock&&D.S(C.M(m.State,"mainline_state"),"stage")==stage,"repeating a completed authored action spends neither energy, supplies, time nor story progress");
 }
 public static int Main(){try{NewModeDoesNotTick();PhaseAndTasks();FullFlow();LegacyOperationRecovery();FullFlow(true);ShortageAndMigration();FullFlow(false,true);FullFlow(true,false,true);MinimumRescue();CompletedActionIsFree();}catch(Exception e){Check(false,e.ToString());}Console.WriteLine("Story progression: "+checks+" checks; "+failures+" failures");return failures==0?0:1;}
}


