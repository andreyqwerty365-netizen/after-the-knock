using System;
using System.IO;
using System.Collections.Generic;
using AfterTheKnock;
public static class MechanicGuideTests
{
    static int checks, failures;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"guide-"+Guid.NewGuid()));model.NewGame();
        string before=Json.Stringify(model.State);
        Check(MechanicGuideSystem.NeedsIntroduction(model.State,"radio"),"first radio interaction needs introduction");
        Check(before==Json.Stringify(model.State),"checking guide does not mutate game");
        int time=C.Now(model.State);string resources=Json.Stringify(C.M(model.State,"resources"));
        MechanicGuideSystem.Read(model.State,"radio");
        Check(!MechanicGuideSystem.NeedsIntroduction(model.State,"radio")&&MechanicGuideSystem.NeedsIntroduction(model.State,"mirror"),"learning is per mechanic");
        Check(C.Now(model.State)==time&&resources==Json.Stringify(C.M(model.State,"resources")),"learning costs no game time or supplies");
        string path=Path.Combine(Path.GetTempPath(),"guide-save-"+Guid.NewGuid()+".json");
        try{model.SaveGame(path);var loaded=new GameModel(model.Content,Path.GetTempPath());Check(loaded.LoadGame(path)&&!MechanicGuideSystem.NeedsIntroduction(loaded.State,"radio"),"read chapters survive save and load");}finally{if(File.Exists(path))File.Delete(path);if(File.Exists(path+".bak"))File.Delete(path+".bak");}
        foreach(string key in new[]{"radio","generator","pump","mirror","cooking","rest","watch","medicine","rations","supplies","evidence","expedition","door","window","neighbor","clock","thermometer","hatch"})
        {var chapter=MechanicGuideSystem.Chapter(key);Check(chapter!=null&&chapter.Purpose.Length>30&&chapter.Steps.Length>50&&chapter.Result.Length>30,"chapter explains why, how and consequence: "+key);}
        Check(MechanicGuideSystem.Key("kitchen","Печь")=="cooking"&&MechanicGuideSystem.Key("infirmary","Кушетка")=="rest"&&MechanicGuideSystem.Key("bedroom","Зеркало")=="mirror","physical objects map to their mechanics");
        model.NewGame();OpeningSystem.Begin(model.State,model.Content);
        string arrival=Json.Stringify(model.State);
        foreach(string key in new[]{"radio","generator","pump","mirror","cooking","rest","watch","medicine","rations","supplies","expedition","door","window","neighbor"})
            Check(!MechanicGuideSystem.NeedsIntroduction(model.State,key),"arrival does not introduce a future mechanic: "+key);
        Check(arrival==Json.Stringify(model.State),"checking an untimely introduction never marks a chapter as read");
        var flags=C.M(model.State,"flags");flags["opening_prologue_finished"]=true;flags["opening_vera"]=true;flags["opening_water_checked"]=true;flags["opening_fuel_checked"]=true;
        Check(MechanicGuideSystem.NeedsIntroduction(model.State,"generator")&&!MechanicGuideSystem.NeedsIntroduction(model.State,"radio"),"repair teaches only the current generator step");
        flags["generator_started"]=true;
        Check(!MechanicGuideSystem.NeedsIntroduction(model.State,"radio"),"the promised bunker conversation does not teach the later tuning lesson");
        flags["opening_arrival_reported"]=true;
        Check(MechanicGuideSystem.NeedsIntroduction(model.State,"radio")&&!MechanicGuideSystem.NeedsIntroduction(model.State,"mirror"),"after power the current radio lesson becomes available without future lessons");
        Console.WriteLine("Mechanic guide: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
