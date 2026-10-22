using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AfterTheKnock;

public static class ResidenceResultTextTests
{
    static int checks,failures;
    static void Check(bool ok,string message){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+message);}}
    static string Adapt(Dictionary<string,object> state,string stage,string text)
    {
#if BASELINE
        return text;
#else
        return ResidenceAgreementSystem.ResultText(state,stage,text);
#endif
    }
    static string Reconcile(Dictionary<string,object> state,string stage,string text)
    {
#if BASELINE
        return Adapt(state,stage,text);
#else
        return ResidenceAgreementSystem.ReconcileResult(state,stage,text);
#endif
    }
    static GameModel New()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"reports/design-review-2026-10-12/residence-result-tests/profiles/isolated");m.NewGame();MainlineSystem.Begin(m.State,m.Content);
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"}){var n=C.Npc(m.State,id);n["status"]="resident";n["location"]="bedroom";ResidenceAgreementSystem.RecordDecision(m.State,id,"door_admit");}
        return m;
    }
    static string Apply(GameModel model,string stageId,string actionId)
    {
        C.M(model.State,"mainline_state")["stage"]=stageId;var stage=MainlineSystem.Stage(model.State,model.Content);var action=MainlineSystem.Options(model.State,stage).First(x=>D.S(x,"id")==actionId);
        ResidenceAgreementSystem.Capture(model.State);MainlineSystem.Apply(model.State,model.Content,stage,action);ResidenceAgreementSystem.Restore(model.State,stageId,actionId);return MainlineSystem.ResultText(model.State,action);
    }
    static bool FalseHousing(string text)=>new[]{"В доме остаются пятеро","В доме остаёмся пятеро","В доме теперь восемь с героем","в доме теперь восемь человек","в доме теперь семь человек","на шестерых рядом","Расчёт на шестерых","В доме остаются семь с героем"}.Any(text.Contains);
    static bool HasClock(string text)=>Regex.IsMatch(text,@"\b\d{1,2}:\d{2}\b");
    static void Persistence()
    {
        var m=New();foreach(string id in new[]{"lev","nina","pavel"}){C.Npc(m.State,id)["status"]="outside";ResidenceAgreementSystem.RecordDecision(m.State,id,"door_supply");}
        string raw=Apply(m,"mark_confirm","record_mark_death"),text=Reconcile(m.State,"mark_confirm",raw);
        var progress=C.M(m.State,"mainline_state");var entry=C.L(m.State,"journal").Select(D.Map).First(x=>D.S(x,"id")=="mainline_mark_confirm:record_mark_death");
        Check(!FalseHousing(D.S(progress,"last_text"))&&D.S(progress,"last_text")==text,"previous decision uses reconciled placement");
        Check(D.S(entry,"text")==text&&D.S(entry,"content")==text&&!FalseHousing(D.S(entry,"text")),"journal text and mirrored content preserve corrected decision");
        string path="reports/design-review-2026-10-12/residence-result-tests/placement.save.json";bool saved=m.SaveGame(path);var loaded=New();bool restored=loaded.LoadGame(path);
        Check(saved&&restored&&D.S(C.M(loaded.State,"mainline_state"),"last_text")==text,"corrected decision persists through real save/load");
        Check(restored&&C.L(loaded.State,"journal").Select(D.Map).Where(x=>D.S(x,"id")=="mainline_mark_confirm:record_mark_death").All(x=>D.S(x,"text")==text&&D.S(x,"content")==text),"journal mirrors persist through real save/load");
        m=loaded;raw=Apply(m,"rescue_return","return_with_three");Reconcile(m.State,"rescue_return",raw);Check(!D.B(C.M(m.State,"flags"),"mainline_seven_in_house"),"five physical occupants after external assistance are not seven");
        Apply(m,"pavel_exile","expel_pavel");raw=Apply(m,"morning_recovery","redistribute_after_rescue");Reconcile(m.State,"morning_recovery",raw);Check(!D.B(C.M(m.State,"flags"),"mainline_seven_in_house"),"morning authored headcount flag is reconciled too");
        raw=Apply(m,"after_round","hear_next_round");text=Reconcile(m.State,"after_round",raw);Check(D.S(m.State,"ending_text")==text&&!FalseHousing(D.S(m.State,"ending_text")),"ending screen uses actual housing agreement");
        Check(!D.B(C.M(m.State,"flags"),"mainline_seven_in_house"),"final round records actual physical headcount");
        saved=m.SaveGame(path);loaded=New();restored=loaded.LoadGame(path);Check(saved&&restored&&D.S(loaded.State,"ending_text")==text&&!D.B(C.M(loaded.State,"flags"),"mainline_seven_in_house"),"ending and factual headcount persist together");
        foreach(string id in new[]{"lev","nina"})Check(D.S(C.Npc(loaded.State,id),"status")=="outside","reconciliation never admits external helper: "+id);
        var protectedEntry=C.Obj("id","unrelated_document","text",raw,"content",raw);C.L(loaded.State,"journal").Add(protectedEntry);progress=C.M(loaded.State,"mainline_state");progress["last_text"]="собственная запись";loaded.State["ending_text"]="собственный финал";
        var exactEntry=C.L(loaded.State,"journal").Select(D.Map).First(x=>D.S(x,"id")=="mainline_after_round:hear_next_round");exactEntry["text"]="уточнённый текст";exactEntry["content"]="уточнённое содержание";
        Reconcile(loaded.State,"after_round",raw);Check(D.S(progress,"last_text")=="собственная запись"&&D.S(loaded.State,"ending_text")=="собственный финал"&&D.S(exactEntry,"text")=="уточнённый текст"&&D.S(exactEntry,"content")=="уточнённое содержание","only exact raw matches are replaced");Check(D.S(protectedEntry,"text")==raw&&D.S(protectedEntry,"content")==raw,"same text in unrelated journal source is preserved");
        var isolated=New();foreach(string id in new[]{"lev","nina"}){C.Npc(isolated.State,id)["status"]="isolated";ResidenceAgreementSystem.RecordDecision(isolated.State,id,"door_isolate");}Apply(isolated,"mark_confirm","record_mark_death");Apply(isolated,"rescue_return","return_with_three");Apply(isolated,"pavel_exile","expel_pavel");raw=Apply(isolated,"after_round","hear_next_round");text=Reconcile(isolated.State,"after_round",raw);
        Check(D.B(C.M(isolated.State,"flags"),"mainline_seven_in_house")&&text.Contains("остаётся в изоляции"),"isolated occupants count physically without ordinary admission");
        var delayed=New();C.Npc(delayed.State,"lev")["status"]="outside";ResidenceAgreementSystem.RecordDecision(delayed.State,"lev","door_supply");Apply(delayed,"mark_confirm","record_mark_death");
        raw=Apply(delayed,"rescue_return","return_with_three");var delayedProgress=C.M(delayed.State,"mainline_state");var delayedEntry=C.L(delayed.State,"journal").Select(D.Map).First(x=>D.S(x,"id")=="mainline_rescue_return:return_with_three");
        // Historical saves may contain their own clock-prefixed transcript. The
        // current response and the archived decision must keep separate timestamps.
        string archived="01:48. "+raw,current="01:55. "+raw;delayedProgress["last_text"]=archived;delayedEntry["text"]=archived;delayedEntry["content"]=archived;
        text=Reconcile(delayed.State,"rescue_return",current);
        Check(text.Contains("01:55")&&!FalseHousing(text),"current timed ActionResult is adapted separately");
        Check(D.S(delayedProgress,"last_text").Contains("01:48")&&!FalseHousing(D.S(delayedProgress,"last_text")),"stored decision keeps its own timestamp while correcting placement");
        Check(D.S(delayedEntry,"text")==D.S(delayedProgress,"last_text")&&D.S(delayedEntry,"content")==D.S(delayedProgress,"last_text"),"journal matches independently reconciled stored decision");
        saved=delayed.SaveGame(path);loaded=New();restored=loaded.LoadGame(path);Check(saved&&restored&&D.S(C.M(loaded.State,"mainline_state"),"last_text").Contains("01:48")&&!FalseHousing(D.S(C.M(loaded.State,"mainline_state"),"last_text")),"time-aware stored decision persists through save/load");
        var rescheduled=New();C.Npc(rescheduled.State,"lev")["status"]="outside";ResidenceAgreementSystem.RecordDecision(rescheduled.State,"lev","door_supply");Apply(rescheduled,"mark_confirm","record_mark_death");Apply(rescheduled,"rescue_return","return_with_three");Apply(rescheduled,"pavel_exile","expel_pavel");
        C.M(rescheduled.State,"flags")["mainline_rescue_appointment_at"]=13*1440+1320;rescheduled.State["day"]=15;rescheduled.State["minute"]=1200;raw=Apply(rescheduled,"after_round","hear_next_round");text=Reconcile(rescheduled.State,"after_round",raw);
        Check(D.I(rescheduled.State,"day")==15&&D.S(rescheduled.State,"ending")=="mainline_round"&&D.S(rescheduled.State,"ending_text")==text
            &&text.Contains("Сергей и Раиса")&&text.Contains("усадьба остаётся за ним")&&!HasClock(text)&&!FalseHousing(text),"rescheduled final keeps the actual day, canonical outcome and housing without a clock appointment");
        // Retain the older date-reconciliation branch using an explicit archived
        // template rather than requiring modern authored prose to contain clocks.
        var historical=D.Clone(rescheduled.State);string historicalRaw="20:00 четырнадцатого дня. "+raw,historicalCurrent=historicalRaw.Replace("четырнадцатого дня","15-го дня");
        C.M(historical,"mainline_state")["last_text"]=historicalCurrent;historical["ending_text"]=historicalRaw;
        var historicalEntry=C.L(historical,"journal").Select(D.Map).First(x=>D.S(x,"id")=="mainline_after_round:hear_next_round");historicalEntry["text"]=historicalCurrent;historicalEntry["content"]=historicalCurrent;
        string historicalResult=Reconcile(historical,"after_round",historicalCurrent);
        Check(D.S(historical,"ending_text")==historicalResult&&historicalResult.StartsWith("20:00 15-го дня.")&&!FalseHousing(historicalResult)
            &&D.S(historicalEntry,"text")==historicalResult&&D.S(historicalEntry,"content")==historicalResult,"known legacy date transformation preserves its archived clock and reconciles housing in ending and journal mirrors");
    }
    public static int Main()
    {
        foreach(string helper in new[]{"lev","nina","pavel"})foreach(string agreement in new[]{"outside","isolated"})
        {
            var m=New();C.Npc(m.State,helper)["status"]=agreement;ResidenceAgreementSystem.RecordDecision(m.State,helper,agreement=="outside"?"door_supply":"door_isolate");
            string accounts=Apply(m,"pavel_useful","put_pavel_on_accounts");string accountsText=Adapt(m.State,"pavel_useful",accounts);Check(!FalseHousing(accountsText)&&accountsText.Contains("Дежурным добавка будет?"),"Pavel ration count follows participation without rewriting banter: "+helper+"/"+agreement);
            string raw=Apply(m,"mark_confirm","record_mark_death"),before=Json.Stringify(m.State);string text=Adapt(m.State,"mark_confirm",raw);
            Check(!FalseHousing(text),"Mark result does not count unadmitted helper as resident: "+helper+"/"+agreement);
            Check(text.Contains(agreement=="outside"?"жильё не обещано":"остаётся в изоляции"),"Mark result states actual housing agreement: "+helper+"/"+agreement);
            Check(Json.Stringify(m.State)==before,"text adapter never changes gameplay state");
            Check(text.Contains("Марк погиб на дороге")&&text.Contains("Место Марка в сменах вычёркнуто"),"Mark canonical evidence and consequence remain");
            raw=Apply(m,"rescue_return","return_with_three");text=Adapt(m.State,"rescue_return",raw);
            Check(!FalseHousing(text),"Rescue result does not silently admit helper: "+helper+"/"+agreement);
            Check(text.Contains("Денис, Михаил и Ольга")&&text.Contains("передышку до следующей ночной смены")&&!HasClock(text),"three rescued and earned rest remain canonical without a clock appointment");
            raw=Apply(m,"morning_recovery","redistribute_after_rescue");Check(Adapt(m.State,"morning_recovery",raw)==raw,"current morning result contains no false admission and stays exact");
            raw=Apply(m,"pavel_exile","expel_pavel");text=Adapt(m.State,"pavel_exile",raw);Check(helper=="pavel"?text==raw:!FalseHousing(text),"Pavel exile count follows remaining agreement: "+helper+"/"+agreement);
            raw=Apply(m,"after_round","hear_next_round");text=Adapt(m.State,"after_round",raw);
            Check(helper=="pavel"?text==raw:!FalseHousing(text),"final count follows the remaining housing agreement: "+helper+"/"+agreement);
            Check(text.Contains("Сергей и Раиса")&&text.Contains("усадьба остаётся за ним"),"final canonical outcome remains");
        }
        var resident=New();foreach(var stage in new[]{new {Id="pavel_useful",Action="put_pavel_on_accounts"},new {Id="mark_confirm",Action="record_mark_death"},new {Id="rescue_return",Action="return_with_three"},new {Id="pavel_exile",Action="expel_pavel"},new {Id="morning_recovery",Action="redistribute_after_rescue"},new {Id="after_round",Action="hear_next_round"}})
        {string raw=Apply(resident,stage.Id,stage.Action);Check(Adapt(resident.State,stage.Id,raw)==raw,"fully admitted group keeps authored result: "+stage.Id);}
        var outside=New();foreach(string id in new[]{"lev","nina","pavel"}){C.Npc(outside.State,id)["status"]="outside";ResidenceAgreementSystem.RecordDecision(outside.State,id,"door_supply");}
        string all=Apply(outside,"mark_confirm","record_mark_death");all=Adapt(outside.State,"mark_confirm",all);Check(!FalseHousing(all)&&new[]{"Лев","Нина","Павел"}.All(all.Contains),"all three external helpers stay participants without promised admission");
        string authored="Кроме трёх приготовленных мест остаются ещё два запасных. Здесь поместились бы все пятеро.";Check(Adapt(outside.State,"rescue_ready",authored)==authored,"five bunker survivors remain the canonical capacity statement");
        Check(Adapt(outside.State,"unrelated","В доме остаются пятеро")=="В доме остаются пятеро","unrelated stages are not rewritten");
        C.M(outside.State,"flags")["mainline_enabled"]=false;Check(Adapt(outside.State,"mark_confirm","В доме остаются пятеро")=="В доме остаются пятеро","legacy campaign remains unchanged");
        Persistence();Console.WriteLine("Residence result text: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
