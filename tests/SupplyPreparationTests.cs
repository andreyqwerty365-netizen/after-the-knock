using System;
using System.Linq;
using AfterTheKnock;
public static class SupplyPreparationTests
{
    static int checks,failures;static void Check(bool ok,string text){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+text);}}
    public static int Main(){var c=GameContent.Load("Assets/StreamingAssets");var m=new GameModel(c,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"supply-prep-"+Guid.NewGuid().ToString("N")));m.NewGame();MainlineSystem.Begin(m.State,c);m.State["day"]=7;m.State["minute"]=1250;var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["mainline_pharmacy_verified"]=true;f["cycle_phase"]="night";f["visitor_identified_lev"]=true;f["mainline_host_waiting"]=false;C.M(m.State,"mainline_state")["stage"]="recording_dispute";var lev=C.Npc(m.State,"lev");lev["status"]="resident";lev["health"]=90d;lev["fatigue"]=10d;lev["trust"]=70d;lev["current_task"]="";
        Check(m.Perform("story_evolution_supply_plan",C.Obj("plan","careful")).Ok,"protective kit can be selected");
        C.M(m.State,"resources")["materials"]=0d;string before=Json.Stringify(m.State);Check(!m.Perform("supply_trip_start",C.Obj("npc","lev")).Ok&&Json.Stringify(m.State)==before,"unaffordable protective kit is rejected atomically");
        C.M(m.State,"resources")["materials"]=2d;Check(m.Perform("supply_trip_start",C.Obj("npc","lev")).Ok,"protected supply run starts");Check(D.F(C.M(m.State,"resources"),"materials")==1,"gear is charged exactly once at departure");
        var task=C.L(m.State,"tasks").Select(D.Map).FirstOrDefault(SupplyTripSystem.IsSupplyTrip);Check(task!=null&&D.S(task,"supply_plan")=="careful","kit travels with its task rather than mutable current selection");
        Check(SupplyTripSystem.Validate(m.State),"prepared task saves under strict validation");double water=D.F(C.M(m.State,"resources"),"water");SupplyTripSystem.Finish(m.State,task);Check(D.F(C.M(m.State,"resources"),"water")==water+3,"protected container adds one water to safe base loot");
        var old=C.Obj("npc","lev");double food=D.F(C.M(m.State,"resources"),"food");SupplyTripSystem.Finish(m.State,old);Check(D.F(C.M(m.State,"resources"),"food")==food+3,"legacy and minimal run retain reliable base loot");
        Console.WriteLine("Supply preparation: "+checks+" checks, "+failures+" failures");return failures==0?0:1;}
}
