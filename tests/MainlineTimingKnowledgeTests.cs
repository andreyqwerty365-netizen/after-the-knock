using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;
public static class MainlineTimingKnowledgeTests
{
    static int checks,failures;
    static void Check(bool ok,string message){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh(string stage,int minute)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-timing/"+Guid.NewGuid().ToString("N"));m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        m.State["day"]=13;m.State["minute"]=minute;m.State["visitor"]="";m.State["tasks"]=new List<object>();var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]="night";
        C.M(m.State,"mainline_state")["stage"]=stage;
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"}){var n=C.Npc(m.State,id);n["status"]="resident";n["current_task"]="";n["location"]="bedroom";}
        foreach(string key in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[key]=100d;
        foreach(var arrival in C.L(MainlineSystem.Definition(m.Content),"arrivals")){var a=D.Map(arrival);f["event_"+D.S(a,"id")]=true;f["campaign_arrival_"+D.S(a,"id")]=true;C.L(C.M(m.State,"campaign_state"),"claimed_arrivals").Add(D.S(a,"id"));}
        var s=MainlineSystem.Stage(m.State,m.Content);foreach(var required in C.L(s,"requires"))f[Convert.ToString(required)]=true;
        f["mainline_return_deadline"]=13*1440+120;
        return m;
    }
    static ActionResult Apply(GameModel m)
    {
        var s=MainlineSystem.Stage(m.State,m.Content);var a=MainlineSystem.Options(m.State,s)[0];
        return m.Perform("mainline_action",C.Obj("stage",D.S(s,"id"),"action",D.S(a,"id"),"room",D.S(a,"room",D.S(s,"room"))));
    }
    public static int Main()
    {
        try{
            foreach(int delay in new[]{0,1,12}){
                var m=Fresh("rescue_departure",1320+delay);int start=C.Now(m.State);var r=Apply(m);
                Check(r.Ok,"departure at 22:"+delay.ToString("00")+" remains available: "+r.Message);
                Check(C.Now(m.State)==start,"departure never rewinds the actual clock");
                if(r.Ok){
                    Check(D.I(C.M(m.State,"flags"),"mainline_rescue_departure_minute")==1320+delay,"record actual departure minute");
                    Check(Apply(m).Ok&&C.Now(m.State)==start+60,"late departure preserves a full hour of travel");
                    if(delay>0)Check(!D.S(m.LastSceneResult,"text").Contains("23:00")&&!D.S(m.LastSceneResult,"text").Contains("остаются три часа"),"late arrival does not claim the on-time clock or remaining allowance");
                    C.M(m.State,"mainline_state")["stage"]="rescue_return";var returnStage=MainlineSystem.Stage(m.State,m.Content);foreach(var key in C.L(returnStage,"requires"))C.M(m.State,"flags")[Convert.ToString(key)]=true;
                    Check(Apply(m).Ok&&C.Now(m.State)==13*1440+108+delay,"return preserves elapsed operation time");
                    string actual=(D.I(m.State,"minute")/60).ToString("00")+":"+(D.I(m.State,"minute")%60).ToString("00");
                    Check(D.S(m.LastSceneResult,"text").Contains("Все согласившиеся дошли до дома")&&D.S(m.LastSceneResult,"text").Contains("до следующей ночной смены")&&!System.Text.RegularExpressions.Regex.IsMatch(D.S(m.LastSceneResult,"text"),@"\b\d{1,2}:\d\d\b"),"authored return confirms the complete group and earned rest without a minute deadline");
                    Check(MainlineSystem.ResultText(m.State,C.Obj("result","Отметка 01:48.")).Contains(actual),"later evidence quotes the actual recorded return time");
                    Check(D.I(C.M(m.State,"flags"),"mainline_return_deadline")==13*1440+120,"late departure never extends the agreed deadline");
                }
            }
            var late=Fresh("rescue_departure",1333);string before=Json.Stringify(late.State);var result=Apply(late);
            Check(!result.Ok&&before==Json.Stringify(late.State),"insufficient time is refused before any operation effects");
            Check(result.Message.Contains("двух"),"missed departure explains the real return deadline");
            var waiting=Fresh("rescue_departure",1319);before=Json.Stringify(waiting.State);Check(!Apply(waiting).Ok&&before==Json.Stringify(waiting.State),"early departure remains blocked without state changes");
            var missing=Fresh("rescue_departure",1321);C.M(missing.State,"flags")["mainline_rescue_contract_agreed"]=false;before=Json.Stringify(missing.State);Check(!Apply(missing).Ok&&before==Json.Stringify(missing.State),"late departure still needs the signed agreement");
            var early=Fresh("early_facts",1250);early.State["day"]=2;var flags=C.M(early.State,"flags");flags["mainline_clue_lev"]=true;flags["mainline_clue_nina"]=true;C.Npc(early.State,"mark")["status"]="outside";flags["visitor_identified_mark"]=false;
            result=early.Perform("mainline_compare",C.Obj("room","infirmary"));
            Check(result.Ok&&D.B(flags,"mainline_clues_compared"),"two available facts can be compared before Mark arrives");
            Check(!result.Message.Contains("Марк")&&!result.Message.Contains("рану"),"comparison cannot reveal an unknown guest or injury");
            Check(result.Message.Contains("памятки")&&result.Message.Contains("носилки"),"comparison reports only the two collected facts");
        }catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Mainline timing/knowledge: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
