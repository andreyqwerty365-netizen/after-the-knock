using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class FirstNightRevisionTests
{
    static int checks,failures,serial;
    static void Check(bool value,string message){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh(){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/first-night-revision/"+(++serial));m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("opening_arrive");Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","sit")).Ok&&m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok,"Vera introduces the mandatory evening checks");Check(!FirstDaysSystem.PowerOn(m.State),"engine is stopped before the shown arrival sequence");Check(m.Perform("opening_check_water").Ok&&m.Perform("opening_check_fuel").Ok,"water and fuel are checked before startup");Check(m.Perform("opening_generator_start").Ok&&m.Perform("opening_bunker_contact").Ok,"startup and promised radio window are shown");return m;}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    public static int Main()
    {
        var m=Fresh();Check(FirstDaysSystem.PowerOn(m.State)&&D.F(m.State,"generator")>10,"shown arrival checks and startup leave a running generator");
        string unprepared=Json.Stringify(m.State);Check(!m.Perform("read_book").Ok&&Json.Stringify(m.State)==unprepared,"night cannot skip mandatory evening preparation");
        m.Perform("radio");m.Perform("window");m.Perform("window_close",C.Obj("view","window"));m.Perform("window_close",C.Obj("view","neighbor"));m.Perform("ration",C.Obj("mode","economy"));m.Perform("opening_prepare",C.Obj("watch","player"));
        Check(m.Perform("read_book").Ok&&D.S(m.State,"visitor")=="lev","Lev is first after actual preparation");
        Check(FirstDaysSystem.Goal(m.State).Contains("Стук")&&!FirstDaysSystem.Goal(m.State).Contains("поговорить с Верой"),"first knock takes precedence over completed evening preparation");
        Check(!FirstDaysSystem.PowerOn(m.State)&&D.B(F(m),"first_night_generator_failed"),"first night breaks the generator exactly at nightfall");
        foreach(string action in new[]{"door_refuse","door_isolate","door_supply"}){string before=Json.Stringify(m.State);Check(!m.Perform(action).Ok&&Json.Stringify(m.State)==before,"first guide cannot be dismissed via "+action);}
        var admission=m.Perform("door_admit");Check(admission.Ok&&C.IsResident(C.Npc(m.State,"lev")),"first guide enters as an ally");
        Check(admission.Message.Contains("гаечный ключ")&&admission.Message.Contains("рубильник"),"mandatory welcome includes practical repair advice");
        Check(D.S(m.State,"visitor")=="nina","second visitor follows the guide");
        Check(NarrativeSystem.VisitorName(m.State,"nina")=="Незнакомая женщина","unidentified female visitor has correct gender");
        m.Perform("door_refuse");Check(D.S(m.State,"visitor")=="","later visitors allow refusal");
        Check(FirstDaysSystem.Goal(m.State).Contains("Лев")&&FirstDaysSystem.Goal(m.State).Contains("подвал"),"night repair guidance replaces unfinished daytime conversation");
        Check(m.Perform("interaction_begin",C.Obj("kind","generator")).Ok,"guided repair can begin during the first night");
        double energy=m.Energy;
        m.Perform("interaction_input",C.Obj("operation","diagnose","fault","fastening"));m.Perform("interaction_input",C.Obj("operation","isolate"));
        Check(!m.Perform("interaction_input",C.Obj("operation","tool","tool","wrench")).Ok,"repair discovers the missing wrench after diagnosis and isolation");
        m.Perform("interaction_cancel");ToolboxTestFixture.Open(m).Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));m.Perform("interaction_begin",C.Obj("kind","generator"));
        Check(D.B(m.InteractionSnapshot(),"diagnosed")&&D.B(m.InteractionSnapshot(),"isolated"),"searching for the tool preserves completed repair steps");
        m.Perform("interaction_input",C.Obj("operation","tool","tool","wrench"));
        for(int i=0;i<6;i++){m.Perform("interaction_input",C.Obj("operation","turn","delta",45d));m.Perform("interaction_input",C.Obj("operation","regrip"));}
        for(int i=0;i<6;i++)m.Perform("interaction_input",C.Obj("operation","pump"));m.Perform("interaction_input",C.Obj("operation","start"));
        Check(m.Perform("interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id"))).Ok&&FirstDaysSystem.PowerOn(m.State)&&D.F(m.State,"generator")==100&&m.Energy==energy-3,"physical first-night repair commits once and restores power");
        m.State["pending_event"]=C.Obj();m.Perform("sleep_until",C.Obj("target","morning"));
        Check(m.Phase()=="Утро"&&!FirstDaysSystem.Goal(m.State).Contains("молитвенник"),"morning goal never repeats yesterday's book");
        Check(FirstDaysSystem.Checklist(m.State).Any(t=>D.S(t,"id")=="fresh_radio"&&!D.B(t,"done")),"morning checklist includes the fresh bulletin");
        Console.WriteLine("FirstNightRevisionTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
