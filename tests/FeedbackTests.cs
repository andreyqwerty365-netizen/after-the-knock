using System;
using System.IO;
using AfterTheKnock;
public static class FeedbackTests
{
    public static int Main()
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"feedback-"+Guid.NewGuid().ToString("N")));model.NewGame();
        C.M(model.State,"flags")["radio_checked"]=false;
        string objective=D.S(CampaignSystem.Finale(model.State,model.Campaign),"objective");
        if(objective.Contains("четырнадцат")){Console.WriteLine("FAIL: map invents a broadcast before the player received it");return 1;}
        C.M(model.State,"flags")["radio_checked"]=true;
        if(!D.S(CampaignSystem.Finale(model.State,model.Campaign),"objective").Contains("четырнадцат")){Console.WriteLine("FAIL: received forecast should remain available");return 1;}
        C.M(model.State,"flags")["radio_checked"]=false;
        C.M(model.State,"flags")["generator_started"]=true;model.State["generator"]=75;C.M(model.State,"resources")["fuel"]=8;
        var heard=model.Perform("radio");bool forecastRecorded=false;
        foreach(var entry in C.L(model.State,"journal"))
            if(D.S(D.Map(entry),"source").StartsWith("Радио")&&D.S(D.Map(entry),"text").Contains("четырнадцат"))forecastRecorded=true;
        if(!heard.Ok||!D.B(C.M(model.State,"flags"),"radio_checked")||!forecastRecorded){Console.WriteLine("FAIL: the working manor radio must actually deliver the flood forecast: "+heard.Message+", received="+D.B(C.M(model.State,"flags"),"radio_checked")+", recorded="+forecastRecorded);return 1;}
        var guided=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"feedback-guided-"+Guid.NewGuid().ToString("N")));guided.NewGame();guided.Perform("opening_start");
        if(!guided.Perform("opening_check_water").Ok||!guided.Perform("opening_check_fuel").Ok||!guided.Perform("opening_generator_start").Ok||!guided.Perform("radio").Ok||!D.B(C.M(guided.State,"flags"),"radio_checked")){Console.WriteLine("FAIL: introductory local broadcast must be received after the shown generator startup");return 1;}guided.Perform("opening_skip");
        if(D.S(CampaignSystem.Finale(guided.State,guided.Campaign),"objective").Contains("четырнадцат")){Console.WriteLine("FAIL: introductory local broadcast must not reveal an unheard flood forecast after onboarding");return 1;}
        guided.Perform("radio");
        if(!D.B(C.M(guided.State,"flags"),"flood_forecast_received")||!D.S(CampaignSystem.Finale(guided.State,guided.Campaign),"objective").Contains("четырнадцат")){Console.WriteLine("FAIL: later radio forecast must unlock its matching route briefing");return 1;}
        var type=typeof(GameModel).Assembly.GetType("AfterTheKnock.DialoguePages");
        if(type==null){Console.WriteLine("FAIL: long dialogue has no staged pages");return 1;}
        string source="Первая короткая реплика.\n\n"+new string('я',600)+"\n\nПоследняя реплика.";
        var pages=(System.Collections.Generic.List<string>)type.GetMethod("Split").Invoke(null,new object[]{source,240});
        if(pages.Count<4||pages.Exists(p=>p.Length>240)||string.Concat(pages).Replace(" ","").Replace("\n","")!=source.Replace(" ","").Replace("\n","")){Console.WriteLine("FAIL: dialogue paging loses or overflows text");return 1;}
        string edge=string.Join(" ",new string[23]).Replace(" ","наблюдение ")+"ожог.";
        var balanced=DialoguePages.Split(edge,240);
        if(balanced.Count<2||balanced[balanced.Count-1].Length<60||balanced.Exists(p=>p.Length>240)||string.Concat(balanced).Replace(" ","")!=edge.Replace(" ","")){Console.WriteLine("FAIL: a single-word dialogue tail must be balanced without losing text");return 1;}
        Console.WriteLine("FEEDBACK_CORE_OK: route briefing only reveals received radio information");return 0;
    }
}
