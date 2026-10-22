using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class NightPlanTests
{
    static int checks,failures;
    static void Check(bool condition,string label){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Ready(string suffix)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/night-plan/"+suffix);m.NewGame();
        Check(m.Perform("opening_start").Ok,"start "+suffix);
        Check(!FirstDaysSystem.PowerOn(m.State)&&m.Perform("opening_check_water").Ok&&m.Perform("opening_check_fuel").Ok,"arrival checks precede power "+suffix);
        Check(m.Perform("opening_generator_start").Ok&&m.Perform("opening_bunker_contact").Ok,"shown startup and promised contact "+suffix);
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","sit")).Ok,"join Vera "+suffix);
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok,"plan "+suffix);
        Check(FirstDaysSystem.PowerOn(m.State),"arrival light "+suffix);
        Check(m.Perform("radio").Ok&&m.Perform("window").Ok,"weather "+suffix);
        Check(m.Perform("ration",C.Obj("mode","economy")).Ok,"rations "+suffix);return m;
    }
    static Dictionary<string,object> Assign(string task)=>C.Obj("npc","vera","task",task,"room","bedroom");
    static bool FirstKnock(GameModel m)
    {m.Perform("opening_arrive");if(D.S(m.State,"visitor")=="")m.Perform("wait",C.Obj("minutes",1));return D.S(m.State,"visitor")=="lev"&&D.B(F(m),"first_night_generator_failed");}
    public static int Main()
    {
        foreach(string task in new[]{"watch","rest"})
        {
            var m=Ready(task);Check(m.Perform("assign",Assign(task)).Ok,"ordinary assignment "+task);
            Check(D.B(F(m),"opening_prepared")&&D.B(F(m),"opening_player_watch")== (task=="rest"),"ordinary assignment completes preparation "+task);
            Check(OpeningSystem.Checklist(m.State).Any(s=>D.S(s,"id")=="opening_prepared"&&D.B(s,"done")),"checklist reflects ordinary assignment "+task);
            Check(FirstKnock(m),"ordinary assignment reaches first knock "+task);
        }
        var changed=Ready("replace");changed.Perform("assign",Assign("rest"));double fatigue=D.F(C.Npc(changed.State,"vera"),"fatigue");
        Check(changed.Perform("assign",Assign("watch")).Ok&&C.L(changed.State,"tasks").Count==1&&TaskSystem.HasWatch(changed.State),"watch replaces rest without duplicate assignments");
        Check(D.F(C.Npc(changed.State,"vera"),"fatigue")==fatigue&&!D.B(F(changed),"opening_player_watch"),"replacement grants no completed rest reward and updates duty");
        string before=Json.Stringify(changed.State);
        Check(!changed.Perform("assign",C.Obj("npc","vera","task","rest","room","kitchen")).Ok&&before==Json.Stringify(changed.State),"invalid replacement preserves current assignment atomically");
        Check(changed.Perform("opening_prepare",C.Obj("watch","player")).Ok&&D.S(C.Npc(changed.State,"vera"),"current_task")=="rest"&&D.B(F(changed),"opening_player_watch"),"explicit preparation can revise an existing watch");
        int at=C.Now(changed.State);Check(changed.Perform("opening_prepare",C.Obj("watch","player")).Ok&&C.Now(changed.State)==at,"same confirmed preparation is idempotent");
        C.Npc(changed.State,"vera")["trust"]=0d;before=Json.Stringify(changed.State);
        Check(!changed.Perform("assign",Assign("watch")).Ok&&before==Json.Stringify(changed.State),"refused watch replacement preserves existing rest atomically");C.Npc(changed.State,"vera")["trust"]=80d;
        Check(changed.Perform("cancel_task",C.Obj("npc","vera")).Ok&&!TaskSystem.Busy(changed.State,"vera")&&D.S(C.Npc(changed.State,"vera"),"current_task")=="","cancel frees resting Vera");
        Check(!D.B(F(changed),"opening_prepared"),"cancelling duty requires another night decision before first knock");
        string cancelledSave="tests/artifacts/night-plan/cancelled.json";Check(changed.SaveGame(cancelledSave),"cancelled plan saves");var cancelled=Ready("cancelled-load");
        Check(cancelled.LoadGame(cancelledSave)&&!D.B(F(cancelled),"opening_prepared")&&!TaskSystem.Busy(cancelled.State,"vera"),"loading cancellation does not restore an obsolete agreement");
        before=Json.Stringify(changed.State);Check(!changed.Perform("cancel_task",C.Obj("npc","vera")).Ok&&before==Json.Stringify(changed.State),"cancelling idle companion refuses atomically");
        Check(changed.Perform("opening_prepare",C.Obj("watch","vera")).Ok&&FirstKnock(changed),"cancelled plan can be confirmed again");
        var early=Ready("before-rations");F(early)["opening_ration"]=false;early.Perform("assign",Assign("rest"));
        Check(!D.B(F(early),"opening_prepared"),"assignment does not skip missing rations");
        Check(early.Perform("ration",C.Obj("mode","full")).Ok&&D.B(F(early),"opening_prepared"),"rations confirm a previously chosen rest plan");
        var slept=Ready("sleep");slept.Perform("opening_prepare",C.Obj("watch","vera"));slept.Perform("opening_arrive");int sleepAt=C.Now(slept.State);
        Check(slept.Perform("sleep",C.Obj("hours",8)).Ok&&C.Now(slept.State)==sleepAt+1&&D.S(slept.State,"visitor")=="lev","sleep stops at the first knock after arrival rather than skipping the encounter");
        before=Json.Stringify(slept.State);Check(!slept.Perform("sleep",C.Obj("hours",1)).Ok&&before==Json.Stringify(slept.State),"sleep refuses while the first visitor waits");
        Check(slept.Perform("door_admit").Ok&&slept.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&slept.Perform("next_morning").Ok&&D.B(F(slept),"opening_complete"),"ordinary sleep path continues through guide admission and generator repair to morning");
        var completed=Ready("completed-rest");C.M(C.M(completed.Content,"tasks"),"rest")["duration"]=30;completed.Perform("assign",Assign("rest"));completed.Perform("wait",C.Obj("minutes",30));
        Check(!TaskSystem.Busy(completed.State,"vera")&&D.B(F(completed),"opening_prepared")&&FirstKnock(completed),"completed rest keeps the agreed player watch");
        string save="tests/artifacts/night-plan/legacy.json";var legacy=Ready("legacy");legacy.Perform("assign",Assign("rest"));
        F(legacy).Remove("opening_prepared");F(legacy).Remove("opening_player_watch");F(legacy).Remove("opening_night_plan");
        Check(legacy.SaveGame(save),"legacy assigned rest saves without new flags");var restored=Ready("restored");
        Check(restored.LoadGame(save)&&D.B(F(restored),"opening_prepared")&&D.B(F(restored),"opening_player_watch"),"legacy save reconstructs first-night plan from the real assignment");
        Check(FirstKnock(restored),"legacy recovered plan reaches the first visitor");
        legacy=Ready("legacy-watch");legacy.Perform("assign",Assign("watch"));F(legacy).Remove("opening_prepared");F(legacy).Remove("opening_player_watch");F(legacy).Remove("opening_night_plan");
        Check(legacy.SaveGame(save)&&restored.LoadGame(save)&&D.B(F(restored),"opening_prepared")&&!D.B(F(restored),"opening_player_watch")&&TaskSystem.HasWatch(restored.State),"legacy watch assignment restores the companion duty");
        Console.WriteLine("NightPlan: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
