using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;

public static class MainlineGameplayTests
{
    static int checks, failures;
    static void Check(bool ok,string text){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+text);}}
    static GameModel Fresh()
    {
        var content=GameContent.Load("Assets/StreamingAssets");
        content["mainline"]=C.Obj("version",1,"start","prepare","arrivals",new List<object>(),"stages",new List<object>{
            C.Obj("id","prepare","title","Проверить путь","room","map","day_min",2,"night_only",true,"actions",new List<object>{
                C.Obj("id","check","text","Проверить","result","Верхняя тропа проходима.","duration",20,"cost",C.Obj("food",2),"flags",C.Obj("mainline_route_checked",true),"next","depart")}),
            C.Obj("id","depart","title","Выход","room","map","night_only",true,"requires",new List<object>{"mainline_route_checked"},"actions",new List<object>{
                C.Obj("id","go","text","Идти","duration",10,"operation","begin","next","return")}),
            C.Obj("id","return","title","Возвращение","room","map","night_only",true,"actions",new List<object>{
                C.Obj("id","home","text","Вернуться","duration",10,"operation","return","npcs",C.Obj("denis",C.Obj("name","Денис","status","resident","location","bedroom","health",35)),"next","done")}),
            C.Obj("id","done","title","Передышка","room","door","actions",new List<object>{C.Obj("id","end","text","Дождаться стука","finish",true,"result","Хозяин вернулся после передышки.")})
        });
        var m=new GameModel(content,"tests/artifacts/mainline/profile");m.NewGame();m.Perform("opening_start");return m;
    }
    static Dictionary<string,object> P(string stage,string action,string room="map")=>C.Obj("stage",stage,"action",action,"room",room);
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(m.Perform("mainline_start").Ok,"new mainline can start in the prologue");
            if(!D.B(C.M(m.State,"flags"),"mainline_enabled")){Check(false,"mainline progress is persisted");return 1;}
            var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;
            string before=Json.Stringify(m.State);
            Check(!m.Perform("mainline_action",P("prepare","check")).Ok&&before==Json.Stringify(m.State),"day gate rejects action atomically");
            m.State["day"]=2;m.State["minute"]=600;before=Json.Stringify(m.State);
            Check(!m.Perform("mainline_action",P("prepare","check")).Ok&&before==Json.Stringify(m.State),"sunlight prevents outdoor actions");
            m.State["minute"]=1200;C.M(m.State,"resources")["food"]=1d;before=Json.Stringify(m.State);
            Check(!m.Perform("mainline_action",P("prepare","check")).Ok&&before==Json.Stringify(m.State),"missing supplies cannot partially apply step");
            C.M(m.State,"resources")["food"]=10d;before=Json.Stringify(m.State);
            Check(!m.Perform("mainline_action",P("prepare","check","radio")).Ok&&before==Json.Stringify(m.State),"actions belong to their physical point");
            Check(m.Perform("mainline_action",P("prepare","check")).Ok&&D.B(C.M(m.State,"flags"),"mainline_route_checked"),"checking trail creates persistent evidence");
            int now=C.Now(m.State);double stock=D.F(C.M(m.State,"resources"),"food");
            Check(m.Perform("mainline_action",P("prepare","check")).Ok&&C.Now(m.State)==now&&D.F(C.M(m.State,"resources"),"food")==stock,"duplicate action never charges resources or time twice");
            Check(m.SaveGame("tests/artifacts/mainline/partial.save.json"),"progress saves");var loaded=Fresh();
            Check(loaded.LoadGame("tests/artifacts/mainline/partial.save.json")&&D.S(C.M(loaded.State,"mainline_state"),"stage")=="depart","load resumes next action");
            Check(loaded.Perform("mainline_action",P("depart","go")).Ok&&D.B(C.M(loaded.State,"flags"),"mainline_operation_active"),"operation locks the shelter loop");
            before=Json.Stringify(loaded.State);Check(!loaded.Perform("day_job",C.Obj("id","water")).Ok&&before==Json.Stringify(loaded.State),"house chores cannot be performed from the bunker route");
            Check(loaded.Perform("mainline_action",P("return","home")).Ok&&!D.B(C.M(loaded.State,"flags"),"mainline_operation_active"),"return completes actual mission");
            Check(loaded.Entities().Any(e=>D.S(e,"entity_id")=="denis"&&D.S(e,"status")=="resident"),"rescued friend participates in the ordinary resident system");
            Check(loaded.SaveGame("tests/artifacts/mainline/rescued.save.json"),"rescued roster saves");
            TimeCycleSystem.Begin(loaded.State,loaded.Content);
            Check(loaded.Perform("mainline_action",P("done","end","door")).Ok&&D.S(loaded.State,"ending")=="mainline_round","chapter ends as limited victory");
            Check(loaded.SaveGame("tests/artifacts/mainline/completed.save.json"),"new ending survives validation");
            var completed=Fresh();Check(completed.LoadGame("tests/artifacts/mainline/completed.save.json")&&D.S(completed.State,"ending")=="mainline_round","completed chapter with collection reloads");
            var meal=Fresh();meal.Perform("mainline_start");C.M(meal.State,"flags")["opening_complete"]=true;C.M(meal.State,"flags")["opening_prologue_finished"]=true;
            meal.State["day"]=2;meal.State["minute"]=1430;C.M(meal.State,"resources")["food"]=2d;C.M(meal.State,"resources")["water"]=10d;
            Check(meal.Perform("mainline_action",P("prepare","check")).Ok&&D.F(C.M(meal.State,"player"),"health")==80,"reserved supplies are spent before the midnight meal rather than silently discounted");
            var dawn=Fresh();dawn.Perform("mainline_start");C.M(dawn.State,"flags")["opening_complete"]=true;C.M(dawn.State,"flags")["opening_prologue_finished"]=true;dawn.State["day"]=2;dawn.State["minute"]=470;before=Json.Stringify(dawn.State);
            Check(!dawn.Perform("mainline_action",P("prepare","check")).Ok&&before==Json.Stringify(dawn.State),"outdoor route must finish before dangerous sunrise");
            dawn.State["visitor"]="nina";before=Json.Stringify(dawn.State);Check(!dawn.Perform("door_refuse").Ok&&before==Json.Stringify(dawn.State),"door encounter still requires a valid night window");
            dawn.State["minute"]=1200;var refusal=dawn.Perform("door_refuse");Check(refusal.Ok&&D.S(dawn.State,"visitor")==""&&D.S(C.Npc(dawn.State,"nina"),"status")=="refused","post-tutorial companion refusal is an actual decision: "+refusal.Message);
            var sideTrip=Fresh();sideTrip.Perform("mainline_start");C.M(sideTrip.State,"flags")["opening_complete"]=true;C.M(sideTrip.State,"flags")["opening_prologue_finished"]=true;before=Json.Stringify(sideTrip.State);
            Check(!sideTrip.Perform("assign",C.Obj("npc","vera","task","expedition","room","storage")).Ok&&before==Json.Stringify(sideTrip.State),"generic assignment cannot bypass the authored night expedition");
        }
        catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Mainline gameplay checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
