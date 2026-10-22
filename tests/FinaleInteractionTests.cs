using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class FinaleInteractionTests
{
    static int checks,failures;
    static void Check(bool ok,string text){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+text);}}
    static GameModel Fresh()
    {
        var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);
        content["campaign"]=C.Obj("chapters",new List<object>(),"rules",C.Obj(),"daily_work",new List<object>(),"finale",C.Obj("start_day",14,"end_day",16,"routes",new List<object>{C.Obj("id","boardwalk","title","Настил","description","Вы идёте по настилу.","requirements",C.Obj("resources",C.Obj("materials",2))),C.Obj("id","service_hatch","title","Лаз","description","Вы идёте через лаз.","requirements",C.Obj("resources",C.Obj("fuel",1)))}));
        content["modernization"]=C.Obj("finale",C.Obj("routes",new List<object>{C.Obj("id","boardwalk","epilogue","Дождь больше не повторяет ваши голоса.","stages",new List<object>{C.Obj("id","route","title","Опоры","text","Проверьте следы.","action","mark_route","hint","Обойдите третью справа.","completion","Маршрут отмечен."),C.Obj("id","group","title","Группа","text","Соберите людей.","action","coordinate","hint","Последний отвечает.","completion","Все ответили."),C.Obj("id","cross","title","Выход","text","Двигайтесь вместе.","action","cross","hint","Идите на голос рядом.","completion","Вы вышли.")}),C.Obj("id","service_hatch","epilogue","Свет остаётся у вас.","stages",new List<object>{C.Obj("id","light","title","Свет","text","Распределите фонари.","action","share_light","completion","Фонари у всех."),C.Obj("id","order","title","Очередь","text","Выберите порядок.","action","set_order","completion","Очередь согласована.")})}),"character_epilogues",new List<object>{C.Obj("npc","vera","care","Вера хранит чашку.","action","Вера сверяет маршрут.","unresolved","Вера пока молчит.")});
        var model=new GameModel(content,"tests/artifacts/finale/"+Guid.NewGuid().ToString("N"));model.NewGame();model.State["day"]=14;model.State["minute"]=480;return model;
    }
    static Dictionary<string,object> Snapshot(GameModel model)
    {var method=typeof(GameModel).GetMethod("FinaleSnapshot");return method==null?C.Obj():D.Map(method.Invoke(model,null));}
    public static int Main()
    {
        try
        {
            var model=Fresh();model.State["day"]=1;string before=Json.Stringify(model.State);Check(!model.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&before==Json.Stringify(model.State),"before-window begin rejects atomically");model.State["day"]=14;
            double materials=D.F(C.M(model.State,"resources"),"materials");Check(model.Perform("finale_begin",C.Obj("route","boardwalk")).Ok&&D.F(C.M(model.State,"resources"),"materials")==materials,"begin reserves presentation without charging departure cost");
            Check(D.S(Snapshot(model),"route")=="boardwalk"&&D.S(C.M(Snapshot(model),"stage"),"id")=="route","snapshot shows current authored stage");
            before=Json.Stringify(model.State);Check(!model.Perform("finale_step",C.Obj("stage","group","action","coordinate")).Ok&&before==Json.Stringify(model.State),"out-of-order finale step rejected atomically");
            Check(model.Perform("finale_step",C.Obj("stage","route","action","mark_route")).Ok,"first stage completes");
            int minute=C.Now(model.State);Check(model.Perform("finale_step",C.Obj("stage","route","action","mark_route")).Ok&&C.Now(model.State)==minute,"duplicate stage does not charge time twice");
            string path="tests/artifacts/finale/active.save.json";Check(model.SaveGame(path),"partial finale saves");var restored=Fresh();Check(restored.LoadGame(path)&&D.S(C.M(Snapshot(restored),"stage"),"id")=="group","partial finale resumes same stage");
            C.M(model.State,"flags")["story_path_vera_care"]=true;Check(model.Perform("finale_step",C.Obj("stage","group","action","coordinate")).Ok,"second stage completes");Check(model.Perform("finale_step",C.Obj("stage","cross","action","cross")).Ok&&D.S(model.State,"ending")=="evacuation","last stage commits existing departure");
            Check(D.F(C.M(model.State,"resources"),"materials")==materials-2,"departure charges resource cost exactly once");
            Check(D.S(model.State,"ending_text").Contains("Вера хранит чашку.")&&D.S(model.State,"ending_text").Contains("Дождь больше не повторяет ваши голоса."),"route and character epilogues included");
            Check(model.Perform("finale_step",C.Obj("stage","cross","action","cross")).Ok&&D.F(C.M(model.State,"resources"),"materials")==materials-2,"duplicate final commit is idempotent after ending");
            var hatch=Fresh();Check(hatch.Perform("finale_begin",C.Obj("route","service_hatch")).Ok&&D.S(C.M(Snapshot(hatch),"stage"),"action")=="share_light","hatch uses different prepared actions");
            before=Json.Stringify(hatch.State);Check(!hatch.Perform("finale_step",C.Obj("stage","light","action","cross")).Ok&&before==Json.Stringify(hatch.State),"incorrect stage action rejected atomically");
            Check(hatch.Perform("finale_cancel").Ok&&Snapshot(hatch).Count==0,"preparation can be cancelled safely");
            var distinct=Fresh();var copy=D.Clone(C.Npc(distinct.State,"vera"));copy["id"]="copy_vera_epilogue";copy["entity_id"]="copy_vera_epilogue";copy["character_id"]="vera";copy["origin"]="copy";copy["status"]="resident";C.M(distinct.State,"entities")["copy_vera_epilogue"]=copy;
            C.M(distinct.State,"flags")["story_path_vera_care"]=true;C.M(distinct.State,"flags")["story_path_copy_vera_epilogue_action"]=true;
            Check(distinct.Perform("leave",C.Obj("route","service_hatch")).Ok,"original and same-looking entity can depart independently");
            string epilogue=D.S(distinct.State,"ending_text");Check(epilogue.Contains("Вера хранит чашку.")&&epilogue.Contains("Вера сверяет маршрут.")&&epilogue.Split(new[]{"Вера хранит чашку."},StringSplitOptions.None).Length==2,"each entity receives its own story ending instead of borrowing the original outcome");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        Console.WriteLine("Finale interaction checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
