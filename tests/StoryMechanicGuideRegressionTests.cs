using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AfterTheKnock;

public static class StoryMechanicGuideRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static MechanicChapter Chapter(GameModel m,string id)
    {
        var method=typeof(MechanicGuideSystem).GetMethod("Chapter",new[]{typeof(Dictionary<string,object>),typeof(string)});
        return method==null?MechanicGuideSystem.Chapter(id):(MechanicChapter)method.Invoke(null,new object[]{m.State,id});
    }
    public static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-guide-"+Guid.NewGuid().ToString("N"));
        try
        {
            var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();
            m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);
            m.Perform("opening_start",C.Obj("manual_cycle",true,"story_progression",true));m.Perform("mainline_start");
            var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]="evening";
            m.State["day"]=3;m.State["minute"]=980;m.State["visitor"]="";m.State["pending_event"]=C.Obj();
            C.M(m.State,"mainline_state")["stage"]="early_facts";
            var vera=C.Npc(m.State,"vera");vera["status"]="resident";vera["fatigue"]=0d;vera["health"]=100d;vera["location"]="kitchen";
            foreach(string key in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[key]=100d;
            string before=Json.Stringify(m.State);
            foreach(var original in MechanicGuideSystem.Chapters)
            {
                var chapter=Chapter(m,original.Id);string text=chapter.Purpose+chapter.Steps+chapter.Result;
                Check(!text.Contains("минут")&&!text.Contains("Длительность")&&!text.Contains("трёх часов")&&!text.Contains("число часов")&&!text.Contains("пока вы обходите")&&!text.Contains("Пока вы обходите")&&!text.Contains("прошедшего времени"),"story chapter has no obsolete timed promise: "+original.Id);
            }
            Check(before==Json.Stringify(m.State),"reading all story chapters is free and read-only");
            Check(Chapter(m,"generator").Result.Contains("энерги")&&Chapter(m,"generator").Result.Contains("заверш")&&Chapter(m,"generator").Result.Contains("утр"),"generator distinguishes physical completion cost from daily fuel and wear");
            Check(Chapter(m,"pump").Result.Contains("энерги")&&Chapter(m,"pump").Result.Contains("Заверш"),"pump explains confirmation and energy rather than elapsed minutes");
            Check(Chapter(m,"cooking").Steps.Contains("Завершить поручения"),"cook explains the actual explicit completion control");
            Check(Chapter(m,"medicine").Steps.Contains("Завершить поручения")&&Chapter(m,"expedition").Steps.Contains("Завершить поручения"),"other assignments explain explicit completion too");
            Check(Chapter(m,"expedition").Steps.Contains("Короткая вылазка за припасами")&&!Chapter(m,"expedition").Steps.Contains("пароль")&&!Chapter(m,"expedition").Result.Contains("через закрытую дверь"),"mainline handbook describes the available short supply trip instead of locked legacy expedition");
            Check(Chapter(m,"expedition").Steps.IndexOf("ноч",StringComparison.OrdinalIgnoreCase)>=0&&Chapter(m,"expedition").Result.Contains("1 еды")&&Chapter(m,"expedition").Result.Contains("1 воды"),"short supply trip gives the real night boundary and road cost");
            Check(Chapter(m,"clock").Result.Contains("подтвержд")&&Chapter(m,"clock").Result.Contains("энерги"),"clock explains phase confirmation and energy");
            Check(m.Perform("assign",C.Obj("npc","vera","task","cook","room","kitchen")).Ok,"actual cooking assignment starts");
            int now=C.Now(m.State);double energy=m.Energy;
            m.Perform("journal");Check(C.L(m.State,"tasks").Count==1&&C.Now(m.State)==now,"reading while walking around does not complete cooking");
            Check(m.Perform("story_advance").Ok&&C.L(m.State,"tasks").Count==0&&C.Now(m.State)==now&&m.Energy==energy,"advertised completion finishes cooking without a new phase or energy charge");
            f["story_pump_flow"]=true;m.State["day"]=1;
            Check(Chapter(m,"pump").Steps.Contains("клапан")&&Chapter(m,"pump").Steps.Contains("четыре полных хода"),"physical pump episode describes its own controls");
            f["story_progression"]=false;
            foreach(var original in MechanicGuideSystem.Chapters)
            {var legacy=Chapter(m,original.Id);Check(legacy.Purpose==original.Purpose&&legacy.Steps==original.Steps&&legacy.Result==original.Result,"legacy chapter is unchanged: "+original.Id);}
            string view=File.ReadAllText("Assets/Scripts/Presentation/ShelterGuideView.cs");
            Check(view.Contains("MechanicGuideSystem.Chapter(Model.State,kind)"),"actual handbook renders the tested state-aware chapters");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("Story mechanic guide: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
