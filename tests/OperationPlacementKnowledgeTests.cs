using System;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class OperationPlacementKnowledgeTests {
 static int checks,failures;
 static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
 public static int Main(){
  var content=GameContent.Load("Assets/StreamingAssets");var model=new GameModel(content,Path.Combine(Path.GetTempPath(),"operation-placement-"+Guid.NewGuid()));model.NewGame();MainlineSystem.Begin(model.State,content);
  foreach(string id in new[]{"vera","nina","lev","pavel"}){var p=C.Npc(model.State,id);p["status"]="resident";p["current_task"]="";}
  var stage=C.L(C.M(content,"mainline"),"stages").Select(D.Map).Single(s=>D.S(s,"id")=="rescue_departure");var action=C.L(stage,"actions").Select(D.Map).Single(a=>D.S(a,"id")=="begin_rescue");
  MainlineSystem.Apply(model.State,content,stage,action);RoomPlacementSystem.Normalize(model.State,content);
  Check(D.S(C.Npc(model.State,"vera"),"location")=="upper_route"&&D.S(C.Npc(model.State,"nina"),"location")=="upper_route","outbound companions remain on authored route");
  Check(D.S(C.Npc(model.State,"lev"),"location")=="kitchen_post"&&D.S(C.Npc(model.State,"pavel"),"location")=="hall_radio","home posts retain authored positions");
  Check(new[]{"bedroom","infirmary","kitchen","storage"}.All(r=>!C.L(RoomPlacementSystem.Snapshot(model.State,content,r),"occupants").Select(D.Map).Any(p=>new[]{"vera","nina","lev","pavel"}.Contains(D.S(p,"entity_id",D.S(p,"id"))))),"operation participants do not appear in ordinary room slots");
  var save=Path.Combine(Path.GetTempPath(),"operation-placement-save-"+Guid.NewGuid()+".json");try{Check(model.SaveGame(save)&&model.LoadGame(save),"operation save reloads");Check(D.S(C.Npc(model.State,"vera"),"location")=="upper_route"&&D.S(C.Npc(model.State,"lev"),"location")=="kitchen_post","loading does not move route and post participants to bedroom");}finally{if(File.Exists(save))File.Delete(save);}
  foreach(string location in new[]{"upper_route","kitchen_post","hall_radio","bunker","pump_house"}){var person=C.Npc(model.State,"vera");person["location"]=location;person["room_slot"]="old_slot";Check(RoomPlacementSystem.PreserveStoryPlacement(model.State,person)&&D.S(person,"location")==location&&!person.ContainsKey("room_slot"),"story position is preserved: "+location);}
  foreach(string id in new[]{"vera","nina","lev","pavel"})C.Npc(model.State,id)["location"]="bedroom";RoomPlacementSystem.RestoreStoryPlacements(model.State,content);
  Check(D.S(C.Npc(model.State,"vera"),"location")=="upper_route"&&D.S(C.Npc(model.State,"pavel"),"location")=="hall_radio","old normalized save recovers positions from completed authored action");
  var enter=C.L(C.M(content,"mainline"),"stages").Select(D.Map).Single(s=>D.S(s,"id")=="bunker_entrance");MainlineSystem.Apply(model.State,content,enter,C.L(enter,"actions").Select(D.Map).First());RoomPlacementSystem.Normalize(model.State,content);
  Check(D.S(C.Npc(model.State,"vera"),"location")=="bunker"&&D.S(C.Npc(model.State,"nina"),"location")=="bunker","later authored movement replaces route position at bunker");
  C.M(model.State,"flags")["mainline_operation_active"]=false;foreach(string id in new[]{"vera","nina","lev","pavel"})C.Npc(model.State,id)["location"]="hall";RoomPlacementSystem.Normalize(model.State,content);
  Check(new[]{"vera","nina","lev","pavel"}.All(id=>D.S(C.Npc(model.State,id),"room_slot")!=""),"after return residents resume ordinary placement");
  model.NewGame();MainlineSystem.Begin(model.State,content);var stages=C.L(C.M(content,"mainline"),"stages").Select(D.Map).ToList();
  foreach(string id in new[]{"pavel","viktor"}){var target=stages.Single(s=>D.S(s,"id")== (id=="pavel"?"pavel_useful":"viktor_visit"));string literal=D.S(target,"objective");Check(MainlineSystem.Objective(model.State,target)!=literal,"live objective hides visitor before introduction: "+id);Check(MainlineKnowledgeSystem.Objective(model.State,target,literal)!=literal&&!MainlineKnowledgeSystem.Known(model.State,id),"objective hides unidentified visitor: "+id);C.M(model.State,"flags")["mainline_contact_"+id]=true;Check(!MainlineKnowledgeSystem.Known(model.State,id),"scheduled contact does not reveal identity: "+id);C.M(model.State,"flags")["visitor_identified_"+id]=true;Check(MainlineKnowledgeSystem.Objective(model.State,target,literal)==literal&&MainlineKnowledgeSystem.Known(model.State,id),"identified visitor retains authored objective: "+id);}
  model.NewGame();MainlineSystem.Begin(model.State,content);C.L(C.M(model.State,"mainline_state"),"completed").Add("viktor_visit:meet_viktor");Check(MainlineKnowledgeSystem.Known(model.State,"viktor"),"old completed meeting establishes identity without new flag");
  Console.WriteLine("Operation placement: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
 }
}
